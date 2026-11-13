using System.Windows;
using System.Windows.Controls;

namespace Keel.Views;

/// <summary>
/// Shows the body of the current <see cref="SizeClass"/>: a screen declares a compact, a normal and a wide
/// layout and the control picks one from its own width.
/// </summary>
/// <remarks>
/// <para>
/// The width is the one the control is arranged into, so the same view works in a narrow window and on a full
/// desktop window without a single property in the view model.
/// </para>
/// <para>
/// A class without its own body falls back to the next narrower one, so an application that needs two shapes
/// sets two: no <c>WideContent</c> means the wide window shows <c>NormalContent</c>.
/// </para>
/// </remarks>
public class ResponsiveContent : ContentControl
{
    /// <summary>
    /// Identifies the <see cref="CompactContent"/> property.
    /// </summary>
    public static readonly DependencyProperty CompactContentProperty = DependencyProperty.Register(
      nameof(CompactContent),
      typeof(object),
      typeof(ResponsiveContent),
      new PropertyMetadata(null, OnContentChanged));

    /// <summary>
    /// Identifies the <see cref="NormalContent"/> property.
    /// </summary>
    public static readonly DependencyProperty NormalContentProperty = DependencyProperty.Register(
      nameof(NormalContent),
      typeof(object),
      typeof(ResponsiveContent),
      new PropertyMetadata(null, OnContentChanged));

    /// <summary>
    /// Identifies the <see cref="WideContent"/> property.
    /// </summary>
    public static readonly DependencyProperty WideContentProperty = DependencyProperty.Register(
      nameof(WideContent),
      typeof(object),
      typeof(ResponsiveContent),
      new PropertyMetadata(null, OnContentChanged));

    private static readonly DependencyPropertyKey SizeClassPropertyKey = DependencyProperty.RegisterReadOnly(
      nameof(SizeClass),
      typeof(SizeClass),
      typeof(ResponsiveContent),
      new PropertyMetadata(SizeClass.Compact));

    /// <summary>
    /// Identifies the <see cref="SizeClass"/> property.
    /// </summary>
    public static readonly DependencyProperty SizeClassProperty = SizeClassPropertyKey.DependencyProperty;

    private bool _applied;

    /// <summary>Body for a host narrower than 600.</summary>
    public object? CompactContent
    {
        get => GetValue(CompactContentProperty);
        set => SetValue(CompactContentProperty, value);
    }

    /// <summary>Body for a host from 600 to 1024.</summary>
    public object? NormalContent
    {
        get => GetValue(NormalContentProperty);
        set => SetValue(NormalContentProperty, value);
    }

    /// <summary>Body for a host 1024 and wider.</summary>
    public object? WideContent
    {
        get => GetValue(WideContentProperty);
        set => SetValue(WideContentProperty, value);
    }

    /// <summary>
    /// Class of the width the control was arranged into; a style or a trigger can bind to it.
    /// </summary>
    public SizeClass SizeClass => (SizeClass)GetValue(SizeClassProperty);

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        Apply(arrangeBounds.Width);

        return base.ArrangeOverride(arrangeBounds);
    }

    private static void OnContentChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var control = (ResponsiveContent)sender;
        _ = args;

        // Класс мог не измениться, но тело для него — да.
        control.Apply(control.ActualWidth);
    }

    private void Apply(double width)
    {
        var size = SizeClassCalculator.For(width);
        var content = ContentFor(size);

        if (_applied && size == SizeClass && ReferenceEquals(content, Content))
        {
            return;
        }

        _applied = true;
        SetValue(SizeClassPropertyKey, size);
        Content = content;
    }

    private object? ContentFor(SizeClass size)
    {
        return size switch
        {
            SizeClass.Wide => WideContent ?? NormalContent ?? CompactContent,
            SizeClass.Normal => NormalContent ?? CompactContent,
            _ => CompactContent,
        };
    }
}
