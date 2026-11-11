using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Keel.Models;

/// <summary>
/// Base class for everything that raises change notifications: <see cref="INotifyPropertyChanged"/> and
/// <see cref="INotifyPropertyChanging"/>. A setter raises the changing event before it writes the value
/// and the changed event after, and only when the value actually differs.
/// </summary>
public abstract class BindableBase : INotifyPropertyChanged, INotifyPropertyChanging
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public event PropertyChangingEventHandler? PropertyChanging;

    /// <summary>
    /// Writes <paramref name="value"/> into <paramref name="storage"/> and raises the notifications when
    /// the value differs, comparing with <see cref="EqualityComparer{T}.Default"/>.
    /// </summary>
    /// <returns><c>true</c> when the value changed and the notifications were raised.</returns>
    protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        return SetProperty(ref storage, value, null, null, null, propertyName);
    }

    /// <summary>
    /// Same as <see cref="SetProperty{T}(ref T,T,string?)"/> with a custom comparison.
    /// </summary>
    protected bool SetProperty<T>(
      ref T storage,
      T value,
      IEqualityComparer<T>? comparer,
      [CallerMemberName] string? propertyName = null)
    {
        return SetProperty(ref storage, value, comparer, null, null, propertyName);
    }

    /// <summary>
    /// Same as <see cref="SetProperty{T}(ref T,T,string?)"/> and runs <paramref name="onChanged"/> after
    /// the notifications, which is where dependent properties and commands are raised.
    /// </summary>
    protected bool SetProperty<T>(
      ref T storage,
      T value,
      Action? onChanged,
      [CallerMemberName] string? propertyName = null)
    {
        return SetProperty(ref storage, value, null, null, onChanged, propertyName);
    }

    /// <summary>
    /// Same as <see cref="SetProperty{T}(ref T,T,string?)"/> and runs <paramref name="onChanging"/> before
    /// the value is written, when the change is already known to happen.
    /// </summary>
    protected bool SetProperty<T>(
      ref T storage,
      T value,
      Action<T>? onChanging,
      Action? onChanged,
      [CallerMemberName] string? propertyName = null)
    {
        return SetProperty(ref storage, value, null, onChanging, onChanged, propertyName);
    }

    /// <summary>
    /// Full form: comparer, a callback with the new value before the write and a callback after it.
    /// </summary>
    protected bool SetProperty<T>(
      ref T storage,
      T value,
      IEqualityComparer<T>? comparer,
      Action<T>? onChanging,
      Action? onChanged,
      [CallerMemberName] string? propertyName = null)
    {
        var equality = comparer ?? EqualityComparer<T>.Default;

        if (equality.Equals(storage, value))
        {
            return false;
        }

        OnPropertyChanging(propertyName);
        onChanging?.Invoke(value);
        storage = value;
        OnPropertyChanged(propertyName);
        onChanged?.Invoke();

        return true;
    }

    /// <summary>
    /// Raises <see cref="PropertyChanged"/> for <paramref name="propertyName"/>, usually a property
    /// computed from the one that just changed.
    /// </summary>
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Raises <see cref="PropertyChanged"/> with a ready event argument.
    /// </summary>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        PropertyChanged?.Invoke(this, args);
    }

    /// <summary>
    /// Raises <see cref="PropertyChanging"/> for <paramref name="propertyName"/>.
    /// </summary>
    protected void OnPropertyChanging([CallerMemberName] string? propertyName = null)
    {
        OnPropertyChanging(new PropertyChangingEventArgs(propertyName));
    }

    /// <summary>
    /// Raises <see cref="PropertyChanging"/> with a ready event argument.
    /// </summary>
    protected virtual void OnPropertyChanging(PropertyChangingEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        PropertyChanging?.Invoke(this, args);
    }
}
