using System.Collections.Specialized;
using Avalonia;


namespace Keel.Content;

/// <summary>
/// Renders whatever sits under a key: <c>&lt;keel:KeyContent Key="Left" /&gt;</c>. A filled slot wins; when
/// the slot is empty and a pair is declared with the same key (<c>[View(..., Key = "Left")]</c>), the control
/// creates that pair in the screen scope. <c>CreateFragment</c> and <c>SetFragment</c> still replace the slot
/// from code, so two slots can show two instances of the same view model type with different data.
/// </summary>
public sealed class KeyContent : FragmentContent
{
    public static readonly StyledProperty<string?> KeyProperty =
      AvaloniaProperty.Register<KeyContent, string?>(nameof(Key));

    private IFragmentSlots? _subscribed;

    /// <summary>
    /// Key of the slot this control shows.
    /// </summary>
    public string? Key
    {
        get => GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    protected override void Update()
    {
        if (Key is null)
        {
            Detach();
            Content = null;
            return;
        }

        var slots = FindService<IFragmentSlots>();
        Subscribe(slots);

        Content = Read(slots) ?? CreateFromKey(slots);
    }

    protected override void Detach()
    {
        Subscribe(null);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == KeyProperty)
        {
            Update();
        }
    }

    private object? CreateFromKey(IFragmentSlots? slots)
    {
        if (Key is not { } key)
        {
            return null;
        }

        var table = FindService<IKeyedViewTable>();

        if (table is null || !table.TryResolve(key, out var viewModelType, out _))
        {
            return null;
        }

        if (typeof(IFragment).IsAssignableFrom(viewModelType))
        {
            return slots?.CreateFragment(key, viewModelType);
        }

        return FindService<IKeyedViewStore>()?.GetOrCreate(key, viewModelType);
    }

    private IFragment? Read(IFragmentSlots? slots)
    {
        return slots is not null && Key is { } key && slots.Fragments.TryGetValue(key, out var fragment)
          ? fragment
          : null;
    }

    private void Subscribe(IFragmentSlots? slots)
    {
        if (ReferenceEquals(slots, _subscribed))
        {
            return;
        }

        if (_subscribed?.Fragments is INotifyCollectionChanged previous)
        {
            previous.CollectionChanged -= OnSlotChanged;
        }

        _subscribed = slots;

        if (_subscribed?.Fragments is INotifyCollectionChanged current)
        {
            current.CollectionChanged += OnSlotChanged;
        }
    }

    private void OnSlotChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        Content = Read(_subscribed);
    }
}
