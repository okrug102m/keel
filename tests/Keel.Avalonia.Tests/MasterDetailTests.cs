using Avalonia;
using Avalonia.Controls;
using Keel.Views;

namespace Keel.Avalonia.Tests;

/// <summary>
/// One screen, two shapes: side by side where the width allows it, the detail over the master where it does
/// not — the same markup on a phone and on the desktop.
/// </summary>
public class MasterDetailTests
{
    [Fact]
    public void Wide_PutsThePanesNextToEachOther() => AvaloniaTestHost.Run(() =>
    {
        var control = Arrange(1200, new Border(), new Border());

        Assert.Equal(SizeClass.Wide, control.SizeClass);
        Assert.True(control.Children[0].IsVisible);
        Assert.True(control.Children[1].IsVisible);
        Assert.Equal(new Rect(0, 0, 320, 600), control.Children[0].Bounds);
        Assert.Equal(new Rect(320, 0, 880, 600), control.Children[1].Bounds);
        Assert.False(control.CanGoBack);
    });

    [Fact]
    public void Compact_ShowsTheMasterUntilSomethingIsSelected() => AvaloniaTestHost.Run(() =>
    {
        var control = Arrange(400, new Border(), null);

        Assert.Equal(SizeClass.Compact, control.SizeClass);
        Assert.True(control.Children[0].IsVisible);
        Assert.False(control.Children[1].IsVisible);
        Assert.Equal(new Rect(0, 0, 400, 600), control.Children[0].Bounds);
        Assert.False(control.CanGoBack);
    });

    [Fact]
    public void Compact_ShowsTheDetailOverTheMaster() => AvaloniaTestHost.Run(() =>
    {
        var control = Arrange(400, new Border(), new Border());

        Assert.False(control.Children[0].IsVisible);
        Assert.True(control.Children[1].IsVisible);
        Assert.Equal(new Rect(0, 0, 400, 600), control.Children[1].Bounds);
        Assert.True(control.CanGoBack);
    });

    [Fact]
    public void TryGoBack_AsksTheViewModelOnlyWhereTheDetailCovers() => AvaloniaTestHost.Run(() =>
    {
        var narrow = Arrange(400, new Border(), new Border());
        var raised = 0;
        narrow.GoBackRequested += (_, _) => raised++;

        Assert.True(narrow.TryGoBack());
        Assert.Equal(1, raised);

        Resize(narrow, 1200);

        Assert.False(narrow.TryGoBack());
        Assert.Equal(1, raised);
        Assert.False(narrow.CanGoBack);
    });

    [Fact]
    public void ClearingTheDetail_ReturnsTheCompactPlaceToTheMaster() => AvaloniaTestHost.Run(() =>
    {
        var control = Arrange(400, new Border(), new Border());

        control.Detail = null;

        Assert.True(control.Children[0].IsVisible);
        Assert.False(control.Children[1].IsVisible);
        Assert.False(control.CanGoBack);
    });

    private static MasterDetail Arrange(double width, object? master, object? detail)
    {
        var control = new MasterDetail { Master = master, Detail = detail };

        Resize(control, width);

        return control;
    }

    private static void Resize(MasterDetail control, double width)
    {
        control.InvalidateMeasure();
        control.Measure(new Size(width, 600));
        control.Arrange(new Rect(0, 0, width, 600));
    }
}
