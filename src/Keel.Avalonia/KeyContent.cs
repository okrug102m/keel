using Avalonia;
using Keel.Abstractions;

namespace Keel;

/// <summary>
/// Renders whatever sits under a key: <c>&lt;keel:KeyContent Key="Left" /&gt;</c>. The key is filled and
/// replaced from code (<c>CreateFragment</c>, <c>SetFragment</c>), so two slots can show two instances
/// of the same view model type with different data.
/// </summary>
public class KeyContent : FragmentContent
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
        if (Key is not { } key)
        {
            Detach();
            return;
        }

        var service = FindService<IFragmentSlots>();
        Subscribe(service);
        Content = service?.Find(key);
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

    private void Subscribe(IFragmentSlots? service)
    {
        if (ReferenceEquals(service, _subscribed))
        {
            return;
        }

        if (_subscribed != null)
        {
            _subscribed.KeyChanged -= OnSlotChanged;
        }

        _subscribed = service;

        if (_subscribed != null)
        {
            _subscribed.KeyChanged += OnSlotChanged;
        }
    }

    private void OnSlotChanged(object? sender, FragmentKeyChangedEventArgs args)
    {
        if (string.Equals(args.Key, Key, StringComparison.Ordinal))
        {
            Content = args.Fragment;
        }
    }
}
