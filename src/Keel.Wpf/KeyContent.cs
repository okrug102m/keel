using System.Collections.Specialized;
using System.Windows;
using Keel.Abstractions;

namespace Keel;

/// <summary>
/// Renders whatever sits under a key: <c>&lt;keel:KeyContent Key="Left" /&gt;</c>. The key is filled and
/// replaced from code (<c>CreateFragment</c>, <c>SetFragment</c>), so two slots can show two instances
/// of the same view model type with different data. Same as binding <c>Content</c> to
/// <c>Fragments[key]</c>, but the key lives in the view instead of the view model.
/// </summary>
public class KeyContent : FragmentContent
{
    public static readonly DependencyProperty KeyProperty = DependencyProperty.Register(
      nameof(Key),
      typeof(string),
      typeof(KeyContent),
      new PropertyMetadata(null, OnKeyPropertyChanged));

    private IFragmentSlots? _subscribed;

    /// <summary>
    /// Key of the slot this control shows.
    /// </summary>
    public string? Key
    {
        get => (string?)GetValue(KeyProperty);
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
        Content = Read(slots);
    }

    protected override void Detach()
    {
        Subscribe(null);
    }

    private static void OnKeyPropertyChanged(DependencyObject obj, DependencyPropertyChangedEventArgs args)
    {
        ((KeyContent)obj).Update();
    }

    private IFragment? Read(IFragmentSlots? slots)
    {
        return slots != null && Key is { } key && slots.Fragments.TryGetValue(key, out var fragment)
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
