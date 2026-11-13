using Avalonia;
using Avalonia.Controls;
using Keel.Views;

namespace Keel.Avalonia.Tests;

/// <summary>
/// One screen, three shapes: the control picks the body from the width it is arranged into, so the same view
/// works on a phone and on a desktop.
/// </summary>
public class ResponsiveContentTests
{
    [Fact]
    public void PicksTheBodyOfItsWidth() => AvaloniaTestHost.Run(() =>
    {
        var compact = new Border();
        var normal = new Border();
        var wide = new Border();
        var control = new ResponsiveContent
        {
            CompactContent = compact,
            NormalContent = normal,
            WideContent = wide,
        };

        Arrange(control, 500);
        Assert.Same(compact, control.Content);
        Assert.Equal(SizeClass.Compact, control.SizeClass);

        Arrange(control, 800);
        Assert.Same(normal, control.Content);
        Assert.Equal(SizeClass.Normal, control.SizeClass);

        Arrange(control, 1200);
        Assert.Same(wide, control.Content);
        Assert.Equal(SizeClass.Wide, control.SizeClass);
    });

    [Theory]
    [InlineData(599, SizeClass.Compact)]
    [InlineData(600, SizeClass.Normal)]
    [InlineData(1023, SizeClass.Normal)]
    [InlineData(1024, SizeClass.Wide)]
    public void Thresholds_AreTheDocumentedOnes(int width, SizeClass expected) => AvaloniaTestHost.Run(() =>
    {
        var control = new ResponsiveContent { CompactContent = new Border() };

        Arrange(control, width);

        Assert.Equal(expected, control.SizeClass);
    });

    [Fact]
    public void FallsBackToTheNarrowerBody() => AvaloniaTestHost.Run(() =>
    {
        var compact = new Border();
        var wide = new Border();
        var control = new ResponsiveContent { CompactContent = compact, WideContent = wide };

        Arrange(control, 800);
        Assert.Same(compact, control.Content);

        Arrange(control, 1200);
        Assert.Same(wide, control.Content);
    });

    [Fact]
    public void FollowsAResize() => AvaloniaTestHost.Run(() =>
    {
        var compact = new Border();
        var normal = new Border();
        var wide = new Border();
        var control = new ResponsiveContent
        {
            CompactContent = compact,
            NormalContent = normal,
            WideContent = wide,
        };

        Arrange(control, 1200);
        Assert.Same(wide, control.Content);

        Arrange(control, 400);
        Assert.Same(compact, control.Content);

        Arrange(control, 900);
        Assert.Same(normal, control.Content);
    });

    private static void Arrange(Control control, double width)
    {
        var size = new Size(width, 200);

        control.Measure(size);
        control.Arrange(new Rect(size));
    }
}
