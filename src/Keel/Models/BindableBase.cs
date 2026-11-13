using System.Collections.Specialized;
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
    private readonly List<SourceSubscription> _sourceSubscriptions = [];
    private PropertyChangedEventHandler? _propertyChanged;
    private bool _sourceSubscriptionsReady;
    private int _dependentDepth;
    private HashSet<string>? _dependentNotified;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add
        {
            _propertyChanged += value;

            // Привязка подписывается до первого чтения значений — самое раннее место, где можно
            // подключиться к источникам [DependsOn] без участия приложения.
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

        EnsureDependentSources();
        _propertyChanged?.Invoke(this, args);
        NotifyDependents(args.PropertyName);
    }

    /// <summary>
    /// Подписывается на члены, объявленные в <c>[DependsOn]</c>, которые сами реализуют
    /// <see cref="INotifyPropertyChanged"/>; повторный вызов ничего не делает.
    /// </summary>
    protected void EnsureDependentSources()
    {
        if (_sourceSubscriptionsReady)
        {
            return;
        }

        _sourceSubscriptionsReady = true;
        SubscribeDependentSources();
    }

    /// <summary>
    /// Переопределяется генератором: подписывает объект на вложенные источники из <c>[DependsOn]</c>.
    /// Базовая реализация ничего не делает.
    /// </summary>
    protected virtual void SubscribeDependentSources()
    {
    }

    /// <summary>
    /// Подписывает объект на изменения <paramref name="source"/> и связывает их с именем члена
    /// <paramref name="sourceName"/> в <c>[DependsOn]</c>.
    /// </summary>
    /// <param name="sourceName">Имя члена-источника, как оно записано в <c>[DependsOn]</c>.</param>
    /// <param name="source">
    /// Вложенный объект; <c>null</c> пропускается, чтобы подписка не падала.
    /// </param>
    /// <remarks>
    /// Коллекция наблюдается по <see cref="INotifyCollectionChanged"/>, а не по
    /// <see cref="INotifyPropertyChanged"/>: одна операция — одно уведомление зависимого члена, а не два
    /// (коллекция поднимает и <c>Count</c>, и <c>Item[]</c>). Ссылка на владельца слабая: подписка не
    /// удерживает экран живым, даже если объект уничтожен без <see cref="ReleaseDependentSources"/>.
    /// </remarks>
    protected void SubscribeToSource(string sourceName, object? source)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourceName);

        if (source == null)
        {
            return;
        }

        if (source is INotifyCollectionChanged || source is INotifyPropertyChanged)
        {
            _sourceSubscriptions.Add(new SourceSubscription(this, sourceName, source));
        }
    }

    /// <summary>
    /// Снимает подписки на вложенные источники; вызывается при уничтожении объекта.
    /// </summary>
    protected void ReleaseDependentSources()
    {
        foreach (var subscription in _sourceSubscriptions)
        {
            subscription.Detach();
        }

        _sourceSubscriptions.Clear();
        _sourceSubscriptionsReady = false;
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

        _dependentNotified ??= new HashSet<string>(StringComparer.Ordinal);

        return _dependentNotified.Add(memberName);
    }

    private void NotifyDependents(string? propertyName)
    {
        if (_dependentDepth == 0)
        {
            _dependentNotified ??= new HashSet<string>(StringComparer.Ordinal);
            _dependentNotified.Clear();

            // Источник уже уведомлён: это защищает от пары «A зависит от B, B зависит от A».
            if (!string.IsNullOrEmpty(propertyName))
            {
                _dependentNotified.Add(propertyName);
            }
        }

        _dependentDepth++;

        try
        {
            RaiseDependentNotifications(propertyName);
        }
        finally
        {
            _dependentDepth--;
        }
    }

    /// <summary>
    /// Принимает изменение вложенного источника: любое уведомление от него означает, что изменился член,
    /// названный в <c>[DependsOn]</c>, даже если источник сообщил пустое имя.
    /// </summary>
    /// <param name="sourceName">Имя члена-источника из <c>[DependsOn]</c>.</param>
    private void OnSourceChanged(string sourceName)
    {
        NotifyDependents(sourceName);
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

    /// <summary>
    /// One subscription to a nested source: it holds the owner weakly, so a screen that forgot to release its
    /// subscriptions is still collected.
    /// </summary>
    private sealed class SourceSubscription
    {
        private readonly WeakReference<BindableBase> _owner;
        private readonly string _sourceName;
        private readonly object _source;

        public SourceSubscription(BindableBase owner, string sourceName, object source)
        {
            _owner = new WeakReference<BindableBase>(owner);
            _sourceName = sourceName;
            _source = source;

            if (source is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged += OnSourceChanged;
                return;
            }

            ((INotifyPropertyChanged)source).PropertyChanged += OnSourcePropertyChanged;
        }

        public void Detach()
        {
            if (_source is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged -= OnSourceChanged;
            }

            if (_source is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged -= OnSourcePropertyChanged;
            }
        }

        private void OnSourcePropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            _ = sender;
            _ = args;

            Forward();
        }

        private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            _ = sender;
            _ = args;

            Forward();
        }

        private void Forward()
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.OnSourceChanged(_sourceName);
                return;
            }

            Detach();
        }
    }
}
