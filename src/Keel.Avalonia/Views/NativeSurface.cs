using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;

namespace Keel.Views;

/// <summary>
/// Place where a screen shows a native view — a video surface, a map, a camera preview — and, when the platform
/// or the screen has none, ordinary Avalonia content instead of it.
/// </summary>
/// <remarks>
/// <para>
/// The platform decides what is cheap: a phone shows video on a native surface with hardware decoding, while the
/// desktop draws frames into an ordinary control. The screen supplies both and the control only chooses:
/// <see cref="Surface"/> wins when it is set, <see cref="Content"/> is what the user sees everywhere else,
/// including the designer and the tests.
/// </para>
/// <para>
/// The native view itself is created by the application, usually in a <c>NativeControlHost</c> of its own, so
/// this control carries no interop and no platform package. The framework never draws over the native view: an
/// overlay above it belongs to the application, exactly as with any other native child.
/// </para>
/// </remarks>
public class NativeSurface : Panel
{
    /// <summary>
    /// Identifies the <see cref="Content"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> ContentProperty =
      AvaloniaProperty.Register<NativeSurface, object?>(nameof(Content));

    /// <summary>
    /// Identifies the <see cref="Surface"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> SurfaceProperty =
      AvaloniaProperty.Register<NativeSurface, object?>(nameof(Surface));

    private readonly ContentPresenter _content = new();
    private readonly ContentPresenter _surface = new();

    /// <summary>
    /// Creates the control with the two layers and shows the fallback content until a surface arrives.
    /// </summary>
    public NativeSurface()
    {
        _content.Bind(ContentPresenter.ContentProperty, this.GetObservable(ContentProperty));
        _surface.Bind(ContentPresenter.ContentProperty, this.GetObservable(SurfaceProperty));
        _surface.IsVisible = false;

        Children.Add(_content);
        Children.Add(_surface);
    }

    /// <summary>
    /// What the user sees when there is no native surface: the frames of the desktop, a placeholder, a preview.
    /// </summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>
    /// Native view of the platform, usually a <c>NativeControlHost</c> of the application; <c>null</c> keeps
    /// <see cref="Content"/> on screen.
    /// </summary>
    public object? Surface
    {
        get => GetValue(SurfaceProperty);
        set => SetValue(SurfaceProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SurfaceProperty)
        {
            var hasSurface = Surface is not null;

            _surface.IsVisible = hasSurface;
            _content.IsVisible = !hasSurface;
        }
    }
}
