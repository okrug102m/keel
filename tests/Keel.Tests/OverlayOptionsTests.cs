using Keel.Abstractions;
using Keel.Attributes;
using Keel.Models;
using Keel.ViewModels;

namespace Keel.Tests;

public class OverlayOptionsTests
{
    [Fact]
    public void OverlayAttribute_FillsTheOptionsSource()
    {
        var viewModel = new DeclaredOverlayViewModel();

        var options = ((IOverlayOptionsSource)viewModel).Options;

        Assert.Equal(OverlayPlacement.Fill, options.Placement);
        Assert.Equal(320, options.Width);
        Assert.False(options.Modal);
        Assert.True(options.CloseOnEscape);
        Assert.Null(options.Height);
    }

    [Fact]
    public void OverlayAttribute_WithoutArguments_KeepsTheDefaults()
    {
        var viewModel = new DefaultOverlayViewModel();

        var options = ((IOverlayOptionsSource)viewModel).Options;

        Assert.Equal(OverlayPlacement.Center, options.Placement);
        Assert.True(options.Modal);
        Assert.Equal(OverlayOptions.DefaultInset, options.Inset);
    }
}

[Overlay(Placement = OverlayPlacement.Fill, Width = 320, Modal = false)]
public sealed partial class DeclaredOverlayViewModel : ViewModel
{
}

[Overlay]
public sealed partial class DefaultOverlayViewModel : ViewModel
{
}
