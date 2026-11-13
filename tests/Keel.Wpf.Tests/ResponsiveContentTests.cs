using System.Windows;
using System.Windows.Controls;
using Keel.Views;

namespace Keel.Wpf.Tests;

/// <summary>
/// One screen, three shapes: the control picks the body from the width it is arranged into, so the same view
/// works in a narrow window and on a full desktop.
/// </summary>
public class ResponsiveContentTests
{
    [Fact]
    public void PicksTheBodyOfItsWidth() => UiThread.Run(() =>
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

    [Fact]
    public void FallsBackToTheNarrowerBody() => UiThread.Run(() =>
    {
        var compact = new Border();
        var wide = new Border();
        var control = new ResponsiveContent { CompactContent = compact, WideContent = wide };

        Arrange(control, 800);
        Assert.Same(compact, control.Content);

        Arrange(control, 1200);
        Assert.Same(wide, control.Content);
    });

    private static void Arrange(Control control, double width)
    {
        var size = new Size(width, 200);

        control.Measure(size);
        control.Arrange(new Rect(size));
    }
}
