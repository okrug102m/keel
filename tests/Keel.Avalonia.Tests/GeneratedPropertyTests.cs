using Avalonia;
using Avalonia.Controls;
using Keel.Attributes;

namespace Keel.Avalonia.Tests;

public class GeneratedPropertyTests
{
    [Fact]
    public void StyledProperty_UsesTheDefaultValue() => AvaloniaTestHost.Run(() =>
    {
        var control = new BadgeControl();

        Assert.Equal(18d, control.FontSize);
    });

    [Fact]
    public void StyledProperty_RunsTheChangedCallbackAndCoercion() => AvaloniaTestHost.Run(() =>
    {
        var control = new BadgeControl();

        control.FontSize = 4;

        Assert.Equal(10d, control.FontSize);
        Assert.Equal(10d, control.LastSize);
    });

    [Fact]
    public void StyledProperty_RegistersAsAStyledPropertyWithTheDeclaredDefault() => AvaloniaTestHost.Run(() =>
    {
        Assert.Equal(18d, BadgeControl.FontSizeProperty.GetDefaultValue(typeof(BadgeControl)));
        Assert.False(BadgeControl.FontSizeProperty.Inherits);
    });

    [Fact]
    public void DirectProperty_RaisesAndKeepsTheValue() => AvaloniaTestHost.Run(() =>
    {
        var control = new BadgeControl { Count = 3 };

        Assert.Equal(3, control.Count);
        Assert.Equal(3, control.SeenCount);
    });

    [Fact]
    public void AttachedProperty_ReadsAndWrites() => AvaloniaTestHost.Run(() =>
    {
        var target = new Border();

        BadgeControl.SetIsPinned(target, true);

        Assert.True(BadgeControl.GetIsPinned(target));
        Assert.False(BadgeControl.GetIsPinned(new Border()));
    });

    [Fact]
    public void AttachedProperty_RunsTheChangedCallback() => AvaloniaTestHost.Run(() =>
    {
        var target = new Border();
        BadgeControl.ChangedCalls = 0;

        BadgeControl.SetIsPinned(target, true);

        Assert.Equal(1, BadgeControl.ChangedCalls);
    });
}

/// <summary>
/// Control whose properties come from the generator: a styled property with default, coercion and a change
/// callback, a direct property, and an attached pair declared as a partial method.
/// </summary>
public partial class BadgeControl : Control
{
    public static int ChangedCalls { get; set; }

    [StyledProperty(DefaultValue = 18d, AffectsMeasure = true, Changed = nameof(OnFontSizeChanged), Coerce = nameof(CoerceFontSize))]
    public partial double FontSize { get; set; }

    [DirectProperty(Changed = nameof(OnCountChanged))]
    public partial int Count { get; set; }

    public double LastSize { get; private set; }

    public int SeenCount { get; private set; }

    [AttachedProperty(Changed = nameof(OnIsPinnedChanged))]
    public static partial bool GetIsPinned(AvaloniaObject target);

    private static double CoerceFontSize(AvaloniaObject sender, double value)
    {
        _ = sender;

        return Math.Max(value, 10d);
    }

    private void OnFontSizeChanged(AvaloniaPropertyChangedEventArgs args) => LastSize = args.GetNewValue<double>();

    private void OnCountChanged(AvaloniaPropertyChangedEventArgs args)
    {
        _ = args;
        SeenCount = Count;
    }

    private static void OnIsPinnedChanged(AvaloniaObject target, AvaloniaPropertyChangedEventArgs args)
    {
        _ = target;
        _ = args;

        ChangedCalls++;
    }
}
