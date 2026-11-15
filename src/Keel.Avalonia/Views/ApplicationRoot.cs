using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Media;
using Keel.Abstractions;

namespace Keel.Views;

/// <summary>
/// Root of an application: the current screen, the overlays drawn on top of it and the system back request,
/// in one control. The same control is the content of a <see cref="Window"/> on the desktop and of the single
/// view of a mobile application, so the markup is the same in both cases.
/// </summary>
/// <remarks>
/// <para>
/// An application that inherits <c>ConfigurableApplication</c> writes no code: the control finds the container
/// through <see cref="IKeelApplication"/> and connects itself when it joins the visual tree. An application
/// with a container of its own calls <see cref="Attach"/>, and calls it again after the container changes —
/// the control is not recreated, only reconnected.
/// </para>
/// <para>
/// The screen area keeps clear of the notch and the system bars through <see cref="SafeArea"/>, which reads the
/// insets of the platform and is zero on the desktop. The overlays place themselves inside the same insets, so
/// a dialog is not cut by a punch hole.
/// </para>
/// </remarks>
public class ApplicationRoot : Panel
{
    /// <summary>
    /// Identifies the <see cref="Content"/> property.
    /// </summary>
    public static readonly StyledProperty<object?> ContentProperty =
      AvaloniaProperty.Register<ApplicationRoot, object?>(nameof(Content));

    /// <summary>
    /// Identifies the <see cref="SafeArea"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> SafeAreaProperty =
      AvaloniaProperty.Register<ApplicationRoot, bool>(nameof(SafeArea), defaultValue: true);

    /// <summary>
    /// Identifies the <see cref="Backdrop"/> property.
    /// </summary>
    public static readonly StyledProperty<IBrush?> BackdropProperty =
      AvaloniaProperty.Register<ApplicationRoot, IBrush?>(nameof(Backdrop));

    private readonly Border _content;
    private readonly OverlayHost _overlays = new();
    private readonly BackRequestHandler _back = new();
    private bool _attachedManually;

    /// <summary>
    /// Creates the root with the three layers: the screen, the overlays over it and the back handler.
    /// </summary>
    public ApplicationRoot()
    {
        _content = new Border { Child = new ContentPresenter() };

        ((ContentPresenter)_content.Child).Bind(
          ContentPresenter.ContentProperty,
          this.GetObservable(ContentProperty));

        Children.Add(_content);
        Children.Add(_overlays);
        Children.Add(_back);
    }

    /// <summary>
    /// What the root shows: the current screen of the application.
    /// </summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>
    /// Whether the screen keeps clear of the notch, the punch hole and the system bars; <c>true</c> by default,
    /// and the insets are zero on the desktop.
    /// </summary>
    public bool SafeArea
    {
        get => GetValue(SafeAreaProperty);
        set => SetValue(SafeAreaProperty, value);
    }

    /// <summary>
    /// Brush of the layer under a modal overlay, forwarded to the overlay host; transparent by default, so the
    /// application or its theme decides whether dialogs dim the screen.
    /// </summary>
    public IBrush? Backdrop
    {
        get => GetValue(BackdropProperty);
        set => SetValue(BackdropProperty, value);
    }

    /// <summary>
    /// Host that draws the overlays; exposed so an application can reach its properties without a style.
    /// </summary>
    public OverlayHost Overlays => _overlays;

    /// <summary>
    /// Handler of the system back request; exposed so an application can connect it to its own router.
    /// </summary>
    public BackRequestHandler Back => _back;

    /// <summary>
    /// Area of the screen covered by the notch or by system bars; zero on the desktop. A test host supplies
    /// its own, because the insets come from the platform.
    /// </summary>
    protected virtual Thickness SafeAreaPadding => TopLevel.GetTopLevel(this)?.InsetsManager?.SafeAreaPadding ?? default;

    /// <summary>
    /// Connects the root to the services of an application that keeps its own container. Call it again after
    /// the container has been replaced: the control stays, only the services change.
    /// </summary>
    /// <param name="services">Container of the application.</param>
    public void Attach(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // An explicit attach beats an automatic one: an application with its own container decides when
        // to change the services, and re-entering the tree does not override them.
        _attachedManually = true;

        if (services.GetService(typeof(IOverlayService)) is IOverlayService overlays)
        {
            _overlays.Attach(overlays);
        }

        if (services.GetService(typeof(IBackRouter)) is IBackRouter router)
        {
            _back.Attach(router);
        }

        if (services.GetService(typeof(ICapabilityService)) is ICapabilityService capabilities)
        {
            Capabilities.SetSupported(this, capabilities.Supported);
        }
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // The composition root is reached through the contract: the markup needs neither code nor a name.
        if (!_attachedManually && Application.Current is IKeelApplication { Services: { } services })
        {
            Attach(services);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BackdropProperty)
        {
            _overlays.Backdrop = Backdrop;
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        // The insets change what the screen measures, so they are applied before the children are measured:
        // writing them during arrange would invalidate the measure that has just finished.
        _content.Padding = SafeArea ? SafeAreaPadding : default;

        Publish(availableSize);

        return base.MeasureOverride(availableSize);
    }

    private void Publish(Size availableSize)
    {
        // Published before the children measure, so a style that reads the shape decides the first layout
        // instead of the second one. Only a changed value is written: the class is a property like any other.
        var width = double.IsInfinity(availableSize.Width) ? Bounds.Width : availableSize.Width;

        Adaptive.SetClass(this, SizeClassCalculator.For(width));
        Adaptive.SetOrientation(
          this,
          availableSize.Height > width ? Orientation.Vertical : Orientation.Horizontal);
    }
}
