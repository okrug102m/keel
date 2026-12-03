using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Keel.Models.Common;

/// <summary>
/// Base class for everything that raises change notifications: <see cref="INotifyPropertyChanged"/> and
/// <see cref="INotifyPropertyChanging"/>. A setter raises the changing event before it writes the value
/// and the changed event after, and only when the value actually differs.
/// </summary>
public abstract class BindableBase : INotifyPropertyChanged, INotifyPropertyChanging
{
    private DependentSources? _sources;
    private PropertyChangedEventHandler? _propertyChanged;
    private bool _sourcesReady;

    /// <summary>
    /// Whether this type has members that depend on another member through <c>[DependsOn]</c>. The generator
    /// overrides it with <c>true</c> only for such types, so a plain property set does not create the
    /// <see cref="DependentSources"/> bookkeeping.
    /// </summary>
    protected virtual bool HasDependents => false;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add
        {
            _propertyChanged += value;

            // A binding subscribes before it reads the first value, the earliest point where the
            // [DependsOn] sources can be hooked up without the application taking part.
            EnsureDependentSources();
        }

        remove => _propertyChanged -= value;
    }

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
    /// Raises <see cref="PropertyChanged"/> with a ready event argument and then, through
    /// <see cref="RaiseDependentNotifications"/>, the notifications of the members marked with
    /// <c>[DependsOn]</c>.
    /// </summary>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        UiThreadGuard.Verify(args.PropertyName);

        var hasDependents = HasDependents;

        if (hasDependents)
        {
            // Keep the old order: subscriptions exist before a handler observes the source change.
            EnsureDependentSources();
        }

        _propertyChanged?.Invoke(this, args);

        if (hasDependents)
        {
            NotifyDependents(args.PropertyName);
        }
    }

    /// <summary>
    /// Subscribes to the members declared in <c>[DependsOn]</c> that implement
    /// <see cref="INotifyPropertyChanged"/> themselves; a second call does nothing.
    /// </summary>
    protected void EnsureDependentSources()
    {
        if (_sourcesReady)
        {
            return;
        }

        _sourcesReady = true;
        SubscribeDependentSources();
    }

    /// <summary>
    /// Overridden by the generator: subscribes this object to the nested <c>[DependsOn]</c> sources.
    /// The base implementation does nothing.
    /// </summary>
    protected virtual void SubscribeDependentSources()
    {
    }

    /// <summary>
    /// Subscribes this object to the changes of <paramref name="source"/> and ties them to the member
    /// name <paramref name="sourceName"/> of <c>[DependsOn]</c>.
    /// </summary>
    /// <param name="sourceName">Name of the source member as it is written in <c>[DependsOn]</c>.</param>
    /// <param name="source">
    /// The nested object; <c>null</c> is skipped so the subscription does not fail.
    /// </param>
    /// <remarks>
    /// A collection is watched through <c>INotifyCollectionChanged</c> rather than
    /// <see cref="INotifyPropertyChanged"/>: one operation is one notification of the dependent member, not two
    /// (the collection raises both <c>Count</c> and <c>Item[]</c>). When the collection implements
    /// <see cref="Keel.Abstractions.Models.IItemChangeSource"/>, the dependent member also follows the properties of its items.
    /// The reference to the owner is weak: the subscription does not keep a screen alive even when the object
    /// is destroyed without <see cref="ReleaseDependentSources"/>.
    /// </remarks>
    protected void SubscribeToSource(string sourceName, object? source)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourceName);

        if (source is null)
        {
            return;
        }

        (_sources ??= new DependentSources(this)).Add(sourceName, source);
    }

    /// <summary>
    /// Removes the subscriptions to the nested sources; called when the object is destroyed.
    /// </summary>
    protected void ReleaseDependentSources()
    {
        _sources?.Release();
        _sources = null;
        _sourcesReady = false;
    }

    /// <summary>
    /// Raises the notifications of the members that depend on <paramref name="propertyName"/>; the
    /// generator emits the override from the <c>[DependsOn]</c> attributes of the type. The default
    /// implementation does nothing.
    /// </summary>
    /// <param name="propertyName">
    /// Name of the source that just changed; <c>null</c> or empty means "everything changed" and notifies
    /// every dependent member of the type.
    /// </param>
    /// <remarks>
    /// Notifications run on the thread that raised the change, so a view model that is bound to a view keeps
    /// them on the UI thread; the recursion guard is per instance and is not thread-safe.
    /// </remarks>
    protected virtual void RaiseDependentNotifications(string? propertyName)
    {
    }

    /// <summary>
    /// Registers that the dependent member is about to be notified and reports whether this is the first
    /// time in the current change: the guard turns a cycle of dependencies into a single notification per
    /// member.
    /// </summary>
    /// <param name="memberName">Name of the dependent property or generated command.</param>
    /// <returns><c>true</c> when the member has not been notified yet.</returns>
    protected bool MarkDependentNotified(string memberName)
    {
        ArgumentException.ThrowIfNullOrEmpty(memberName);

        return (_sources ??= new DependentSources(this)).Mark(memberName);
    }

    /// <summary>
    /// Runs the generated override; the helper that owns the subscriptions calls it.
    /// </summary>
    internal void RaiseDependentNotificationsCore(string? propertyName) => RaiseDependentNotifications(propertyName);

    private void NotifyDependents(string? propertyName)
    {
        (_sources ??= new DependentSources(this)).Notify(propertyName);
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
