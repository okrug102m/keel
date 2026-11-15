using Avalonia;
using Avalonia.Controls;

namespace Keel.Views;

/// <summary>
/// Shows the body of the current <see cref="SizeClass"/>: a screen declares a compact, a normal and a wide
/// layout and the control picks one from its own width.
/// </summary>
/// <remarks>
/// <para>
/// The width is the one the control is arranged into, so the same view works on a phone, in a narrow window
/// and on a full desktop window without a single property in the view model.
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
    public static readonly StyledProperty<object?> CompactContentProperty =
      AvaloniaProperty.Register<ResponsiveContent, object?>(nameof(CompactContent));

    /// <summary>
    /// Identifies the <see cref="NormalContent"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> NormalContentProperty =
      AvaloniaProperty.Register<ResponsiveContent, object?>(nameof(NormalContent));

    /// <summary>
    /// Identifies the <see cref="WideContent"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> WideContentProperty =
      AvaloniaProperty.Register<ResponsiveContent, object?>(nameof(WideContent));

    /// <summary>
    /// Identifies the <see cref="SizeClass"/> property.
    /// </summary>
    public static readonly DirectProperty<ResponsiveContent, SizeClass> SizeClassProperty =
      AvaloniaProperty.RegisterDirect<ResponsiveContent, SizeClass>(nameof(SizeClass), control => control.SizeClass);

    private SizeClass _sizeClass = SizeClass.Compact;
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
    public SizeClass SizeClass
    {
        get => _sizeClass;
        private set => SetAndRaise(SizeClassProperty, ref _sizeClass, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        // The body depends on the width, so it is chosen before the children are measured: a write during
        // arrange would leave the new body unmeasured and cost another pass.
        Apply(double.IsInfinity(availableSize.Width) ? Bounds.Width : availableSize.Width);

        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        // The arranged width is the authority; after the measure above this is a comparison, not a write.
        Apply(finalSize.Width);

        return base.ArrangeOverride(finalSize);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CompactContentProperty
          || change.Property == NormalContentProperty
          || change.Property == WideContentProperty)
        {
            // The class may not have changed, but the body for it has.
            Apply(Bounds.Width);
        }
    }

    private void Apply(double width)
    {
        var size = SizeClassCalculator.For(width);
        var content = ContentFor(size);

        if (_applied && size == _sizeClass && ReferenceEquals(content, Content))
        {
            return;
        }

        _applied = true;
        SizeClass = size;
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
