using Avalonia.Controls;
using Avalonia.Layout;
using Keel.Behaviors;
using Keel.Views;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The shape of the host — its size class and its orientation — reaches the controls below through the tree,
/// so a view reads one value instead of measuring itself section by section.
/// </summary>
public class AdaptiveTests
{
    [Fact]
    public void Root_PublishesTheShapeOfItsSize() => AvaloniaTestHost.Run(() =>
    {
        var child = new Border();
        var root = new ApplicationRoot { Content = child };

        var window = AvaloniaTestHost.Show(root, 500, 800);

        Assert.Equal(SizeClass.Compact, Adaptive.GetClass(child));
        Assert.Equal(Orientation.Vertical, Adaptive.GetOrientation(child));

        window.Width = 1200;
        AvaloniaTestHost.Relay();

        Assert.Equal(SizeClass.Wide, Adaptive.GetClass(child));
        Assert.Equal(Orientation.Horizontal, Adaptive.GetOrientation(child));

        window.Close();
    });

    [Fact]
    public void VisibleWhen_HidesThePartOfAnotherClass() => AvaloniaTestHost.Run(() =>
    {
        var part = new Border();
        VisibleWhen.SetClass(part, SizeClass.Wide);
        var root = new ApplicationRoot { Content = part };

        var window = AvaloniaTestHost.Show(root, 500, 800);

        Assert.False(part.IsVisible);

        window.Width = 1200;
        AvaloniaTestHost.Relay();

        Assert.True(part.IsVisible);

        window.Close();
    });

    [Fact]
    public void VisibleWhen_KeepsTheConditionAndTheClassTogether() => AvaloniaTestHost.Run(() =>
    {
        var part = new Border();
        VisibleWhen.SetClass(part, SizeClass.Wide);
        VisibleWhen.SetValue(part, false);
        var root = new ApplicationRoot { Content = part };

        var window = AvaloniaTestHost.Show(root, 1200, 800);

        Assert.False(part.IsVisible);

        VisibleWhen.SetValue(part, true);

        Assert.True(part.IsVisible);

        window.Close();
    });

    [Fact]
    public void AControlWithoutAClass_KeepsItsOwnVisibility() => AvaloniaTestHost.Run(() =>
    {
        var hidden = new Border { IsVisible = false };
        var root = new ApplicationRoot { Content = hidden };

        var window = AvaloniaTestHost.Show(root, 500, 800);
        window.Width = 1200;
        AvaloniaTestHost.Relay();

        Assert.False(hidden.IsVisible);

        window.Close();
    });
}
