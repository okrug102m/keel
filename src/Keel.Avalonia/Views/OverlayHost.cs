using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Keel.Abstractions;
using Keel.Models;
using Keel.Services;

namespace Keel.Views;

/// <summary>
/// Root of a window or of the single view that can show overlays: the application content is its ordinary
/// children, and the overlays opened through <c>IOverlayService</c> are added on top of them.
/// </summary>
/// <remarks>
/// The host finds the service through the container of the application and registers itself, so the markup
/// needs no name and the service needs no reference to the view. It knows nothing about windows: the same
/// control works in a window and in the single view of a mobile application, where there are no windows at
/// all. Escape is handled while the key travels down the tree, so a text field inside an overlay cannot
/// swallow it.
/// </remarks>
public class OverlayHost : Panel
{
    private const double DragThreshold = 3;

    /// <summary>
    /// Identifies the <see cref="Backdrop"/> property.
    /// </summary>
    public static readonly StyledProperty<IBrush?> BackdropProperty =
      AvaloniaProperty.Register<OverlayHost, IBrush?>(nameof(Backdrop));

    private readonly List<Entry> _entries = [];
    private IOverlayService? _service;
    private Entry? _dragEntry;
    private Point _dragStart;
    private OverlayBox _dragStartBox;
    private bool _dragMoved;

    /// <summary>
    /// Creates the host and starts listening for Escape.
    /// </summary>
    public OverlayHost()
    {
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(PointerCaptureLostEvent, OnPointerCaptureLost, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>
    /// Brush of the layer under a modal overlay — the place where the application dims what is behind a dialog.
    /// </summary>
    /// <remarks>
    /// The framework supplies no colours: the default is transparent, so the look is unchanged unless the
    /// application or its theme sets a brush. The layer still takes the input of a modal overlay when it draws
    /// nothing at all.
    /// </remarks>
    public IBrush? Backdrop
    {
        get => GetValue(BackdropProperty);
        set => SetValue(BackdropProperty, value);
    }

    /// <summary>
    /// Part of the host covered by a notch, a punch hole or a system bar; the overlay keeps clear of it unless
    /// <see cref="OverlayOptions.IgnoreSafeArea"/> is set. The default reads the insets of the platform, which
    /// are zero on the desktop, and a test host can supply its own.
    /// </summary>
    protected virtual Thickness SafeAreaPadding => TopLevel.GetTopLevel(this)?.InsetsManager?.SafeAreaPadding ?? default;

    /// <summary>
    /// Connects the host to the overlay service of the application; the host calls it itself when it joins the
    /// visual tree, so only an application with its own container needs this.
    /// </summary>
    /// <param name="overlays">Service that draws its overlays in this host.</param>
    public void Attach(IOverlayService overlays)
    {
        ArgumentNullException.ThrowIfNull(overlays);

        // A repeated attach to another container: the previous service releases this host first, otherwise it
        // would stay in its stack and could receive an overlay nobody sees.
        if (_service is { } previous && !ReferenceEquals(previous, overlays))
        {
            previous.DetachHost(this);
        }

        _service = overlays;
        overlays.AttachHost(this);
    }

    /// <summary>
    /// Takes the host back when it leaves the visual tree, so a host that is gone never receives an overlay
    /// opened later; the service keeps the previous host.
    /// </summary>
    /// <param name="overlays">Service this host was attached to.</param>
    public void Detach(IOverlayService overlays)
    {
        ArgumentNullException.ThrowIfNull(overlays);

        overlays.DetachHost(this);
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        AttachService();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        if (_service is { } service)
        {
            Detach(service);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BackdropProperty)
        {
            foreach (var entry in _entries)
            {
                if (entry.Backdrop is not null)
                {
                    entry.Backdrop.Background = BackdropBrush;
                }
            }
        }
    }

    /// <summary>
    /// Adds <paramref name="overlay"/> on top of everything already in the host and arranges it into the whole
    /// host, which is the plain form of <see cref="Show(Control, OverlayOptions, Action)"/>.
    /// </summary>
    /// <param name="overlay">Ready container produced by the service.</param>
    /// <param name="closeOnEscape">Whether Escape closes this overlay.</param>
    /// <param name="closeOnOutsideClick">Whether a press outside its content closes it.</param>
    /// <param name="close">Action that closes the overlay.</param>
    public void Show(Control overlay, bool closeOnEscape, bool closeOnOutsideClick, Action close)
    {
        ArgumentNullException.ThrowIfNull(overlay);
        ArgumentNullException.ThrowIfNull(close);

        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.Fill,
            CloseOnEscape = closeOnEscape,
            CloseOnClickOutside = closeOnOutsideClick,
        };

        Show(overlay, options, close, legacy: true);
    }

    /// <summary>
    /// Adds <paramref name="content"/> on top of everything already in the host and places it according to
    /// <paramref name="options"/>.
    /// </summary>
    /// <param name="content">View of the overlay.</param>
    /// <param name="options">Placement, size and dismissal flags.</param>
    /// <param name="close">Action that closes the overlay.</param>
    public void Show(Control content, OverlayOptions options, Action close)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(close);

        Show(content, options, close, legacy: false);
    }

    /// <summary>
    /// Removes <paramref name="overlay"/> from the host; an overlay that is not open is ignored.
    /// </summary>
    /// <param name="overlay">Content that was passed to <see cref="Show(Control, OverlayOptions, Action)"/>.</param>
    public void Hide(Control overlay)
    {
        ArgumentNullException.ThrowIfNull(overlay);

        var entry = Find(overlay);

        if (entry is null)
        {
            return;
        }

        // Read before the content leaves the tree: afterwards the focused element is already gone.
        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        var focusWasInside = focused is not null
          && (ReferenceEquals(focused, entry.Content) || (focused is Visual visual && IsInside(entry.Content, visual)));

        _entries.Remove(entry);

        if (ReferenceEquals(_dragEntry, entry))
        {
            _dragEntry = null;
        }

        if (entry.Backdrop is not null)
        {
            Children.Remove(entry.Backdrop);
        }

        Children.Remove(entry.Content);

        RestoreFocus(entry, focusWasInside);
    }

    /// <summary>
    /// Applies new parameters to an open overlay without recreating its content, which is how a full-screen
    /// layer becomes a corner picture-in-picture and back again.
    /// </summary>
    /// <param name="overlay">Content that was passed to <see cref="Show(Control, OverlayOptions, Action)"/>.</param>
    /// <param name="options">New placement, size and dismissal flags.</param>
    /// <returns><c>true</c> when the overlay is open and the parameters were applied.</returns>
    public bool Update(Control overlay, OverlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(overlay);
        ArgumentNullException.ThrowIfNull(options);

        var entry = Find(overlay);

        if (entry is null)
        {
            return false;
        }

        entry.Options = options;
        entry.Placement = options.Placement;
        entry.DraggedBox = null;
        ApplyBackdrop(entry);

        if (options.TopMost)
        {
            MoveToEnd(entry);
        }

        RaiseTopMost();
        InvalidateMeasure();
        InvalidateArrange();

        return true;
    }

    /// <summary>
    /// Measures the content and every overlay into the same box.
    /// </summary>
    /// <param name="availableSize">Size offered by the parent.</param>
    /// <returns>The largest desired size of the children.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = default(Size);

        foreach (var child in Children)
        {
            child.Measure(availableSize);

            desired = new Size(
              Math.Max(desired.Width, child.DesiredSize.Width),
              Math.Max(desired.Height, child.DesiredSize.Height));
        }

        return desired;
    }

    /// <summary>
    /// Arranges the application content into the whole host and every overlay into its own box.
    /// </summary>
    /// <param name="finalSize">Size the parent gave.</param>
    /// <returns>The arranged size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            child.Arrange(new Rect(finalSize));
        }

        var safe = ToSafeArea(SafeAreaPadding);

        foreach (var entry in _entries)
        {
            var box = OverlayLayout.Place(
              entry.Placement,
              finalSize.Width,
              finalSize.Height,
              entry.Options.IgnoreSafeArea ? default : safe,
              entry.Options.Inset,
              entry.Content.DesiredSize.Width,
              entry.Content.DesiredSize.Height,
              entry.Options.Width,
              entry.Options.Height,
              entry.DraggedBox);

            entry.Box = box;
            entry.Content.Arrange(new Rect(box.X, box.Y, box.Width, box.Height));
        }

        return finalSize;
    }

    private void Show(Control content, OverlayOptions options, Action close, bool legacy)
    {
        var entry = new Entry(content, options, close, legacy ? null : CreateBackdrop(options));

        _entries.Add(entry);

        if (entry.Backdrop is not null)
        {
            Children.Add(entry.Backdrop);
        }

        Children.Add(content);

        if (options.TopMost)
        {
            MoveToEnd(entry);
        }

        if (options.Modal)
        {
            Focus(entry);
        }

        RaiseTopMost();
        InvalidateMeasure();
        InvalidateArrange();
    }

    /// <summary>
    /// Gives the keys to the overlay and keeps Tab inside it, which is what a modal layer owes the user:
    /// the first field is ready for typing, the screen behind it is not reachable, and the focus goes back
    /// where it was when the layer closes.
    /// </summary>
    private void Focus(Entry entry)
    {
        var manager = TopLevel.GetTopLevel(this)?.FocusManager;

        entry.PreviousFocus = manager?.GetFocusedElement();
        entry.TabNavigation = KeyboardNavigation.GetTabNavigation(entry.Content);
        KeyboardNavigation.SetTabNavigation(entry.Content, KeyboardNavigationMode.Cycle);

        if (FirstFocusable(entry.Content) is { } target)
        {
            _ = target.Focus();
            return;
        }

        // Nothing focusable inside yet: the content itself takes the keys, so Escape and the shortcuts work.
        if (!entry.Content.Focusable)
        {
            entry.Content.Focusable = true;
            entry.MadeFocusable = true;
        }

        _ = entry.Content.Focus();
    }

    private static void RestoreFocus(Entry entry, bool focusWasInside)
    {
        if (entry.TabNavigation is { } tabNavigation)
        {
            KeyboardNavigation.SetTabNavigation(entry.Content, tabNavigation);
            entry.TabNavigation = null;
        }

        if (entry.MadeFocusable)
        {
            entry.Content.Focusable = false;
            entry.MadeFocusable = false;
        }

        if (!focusWasInside
          || entry.PreviousFocus is not InputElement { Focusable: true } previous
          || previous is not Visual visual
          || !visual.IsAttachedToVisualTree())
        {
            return;
        }

        _ = previous.Focus();
    }

    private static InputElement? FirstFocusable(Visual root)
    {
        return root.GetVisualDescendants()
          .OfType<InputElement>()
          .FirstOrDefault(element => element.Focusable && element.IsEffectivelyEnabled && element.IsEffectivelyVisible);
    }

    private Border CreateBackdrop(OverlayOptions options)
    {
        var backdrop = new Border { Background = BackdropBrush };
        backdrop.AddHandler(PointerPressedEvent, OnBackdropPressed, RoutingStrategies.Bubble);
        ApplyBackdrop(backdrop, options);

        return backdrop;
    }

    private IBrush BackdropBrush => Backdrop ?? Brushes.Transparent;

    private static void ApplyBackdrop(Entry entry)
    {
        if (entry.Backdrop is not null)
        {
            ApplyBackdrop(entry.Backdrop, entry.Options);
        }
    }

    private static void ApplyBackdrop(Border backdrop, OverlayOptions options)
    {
        // The backdrop catches input while the layer is modal; otherwise clicks reach the content under it.
        backdrop.IsHitTestVisible = options.Modal || options.CloseOnClickOutside;
    }

    private void OnBackdropPressed(object? sender, PointerPressedEventArgs args)
    {
        _ = args;

        if (sender is not Border backdrop
          || Find(backdrop) is not { Options.CloseOnClickOutside: true } entry)
        {
            return;
        }

        entry.Close();
    }

    /// <summary>
    /// Keeps every overlay marked <see cref="OverlayOptions.TopMost"/> above the ones opened after it, in the
    /// stack order used by Escape and by <c>CloseTop</c>.
    /// </summary>
    private void RaiseTopMost()
    {
        foreach (var entry in _entries.Where(candidate => candidate.Options.TopMost).ToArray())
        {
            _entries.Remove(entry);
            _entries.Add(entry);
            MoveToEnd(entry);
        }
    }

    private void MoveToEnd(Entry entry)
    {
        MoveToEnd(entry.Backdrop);
        MoveToEnd(entry.Content);
    }

    private void MoveToEnd(Control? child)
    {
        if (child is null)
        {
            return;
        }

        var index = Children.IndexOf(child);

        if (index >= 0 && index != Children.Count - 1)
        {
            Children.RemoveAt(index);
            Children.Add(child);
        }
    }

    private Entry? Find(Control content)
    {
        return _entries.Find(candidate => ReferenceEquals(candidate.Content, content));
    }

    private Entry? Find(Border backdrop)
    {
        return _entries.Find(candidate => ReferenceEquals(candidate.Backdrop, backdrop));
    }

    private Entry? FindDraggable(object? source)
    {
        if (source is not Visual visual)
        {
            return null;
        }

        foreach (var entry in _entries)
        {
            if (entry.Options.Draggable && IsInside(entry.Content, visual))
            {
                return entry;
            }
        }

        return null;
    }

    private static bool IsInside(Visual root, Visual? node)
    {
        for (var current = node; current is not null; current = current.GetVisualParent())
        {
            if (ReferenceEquals(current, root))
            {
                return true;
            }
        }

        return false;
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs args)
    {
        _ = sender;

        var entry = FindDraggable(args.Source);

        if (entry?.Box is not { } box)
        {
            return;
        }

        _dragEntry = entry;
        _dragStart = args.GetPosition(this);
        _dragStartBox = box;
        _dragMoved = false;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs args)
    {
        _ = sender;

        if (_dragEntry is not { } entry)
        {
            return;
        }

        var point = args.GetPosition(this);
        var deltaX = point.X - _dragStart.X;
        var deltaY = point.Y - _dragStart.Y;

        if (!_dragMoved)
        {
            if (Math.Abs(deltaX) < DragThreshold && Math.Abs(deltaY) < DragThreshold)
            {
                return;
            }

            _dragMoved = true;
            args.Pointer.Capture(entry.Content);
        }

        entry.DraggedBox = new OverlayBox(
          _dragStartBox.X + deltaX,
          _dragStartBox.Y + deltaY,
          _dragStartBox.Width,
          _dragStartBox.Height);

        InvalidateArrange();
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs args)
    {
        _ = sender;

        if (_dragEntry is not { } entry)
        {
            return;
        }

        args.Pointer.Capture(null);
        ReleaseDrag(entry);
    }

    private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs args)
    {
        _ = sender;
        _ = args;

        if (_dragEntry is { } entry)
        {
            ReleaseDrag(entry);
        }
    }

    private void ReleaseDrag(Entry entry)
    {
        if (_dragMoved && entry.DraggedBox is { } box)
        {
            // A released PiP snaps to the nearest corner and behaves as a corner overlay from then on.
            entry.Placement = OverlayLayout.NearestCorner(box, Bounds.Width, Bounds.Height);
        }

        entry.DraggedBox = null;
        _dragEntry = null;
        _dragMoved = false;
        InvalidateArrange();
    }

    private static SafeArea ToSafeArea(Thickness padding)
    {
        return new SafeArea(padding.Left, padding.Top, padding.Right, padding.Bottom);
    }

    private void AttachService()
    {
        if (_service is not null)
        {
            return;
        }

        // The composition root is reached through the contract, not through a concrete application class.
        if (Application.Current is IKeelApplication { Services: { } services }
          && services.GetService(typeof(IOverlayService)) is IOverlayService overlays)
        {
            Attach(overlays);
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        _ = sender;

        if (args.Key != Key.Escape)
        {
            return;
        }

        var target = _entries.LastOrDefault(entry => entry.Options.CloseOnEscape);

        if (target is null)
        {
            return;
        }

        args.Handled = true;
        target.Close();
    }

    /// <summary>
    /// One overlay on the stack: what it shows, where it sits and how it is dismissed.
    /// </summary>
    private sealed class Entry
    {
        public Entry(Control content, OverlayOptions options, Action close, Border? backdrop)
        {
            Content = content;
            Options = options;
            Close = close;
            Backdrop = backdrop;
            Placement = options.Placement;
        }

        public Control Content { get; }

        /// <summary>Element that had the focus when the overlay opened; it gets the focus back on close.</summary>
        public IInputElement? PreviousFocus { get; set; }

        /// <summary>Tab navigation of the content before the overlay forced the cycle; <c>null</c> when it did not.</summary>
        public KeyboardNavigationMode? TabNavigation { get; set; }

        /// <summary>Whether the content had to be made focusable to receive the keys.</summary>
        public bool MadeFocusable { get; set; }

        public Action Close { get; }

        public Border? Backdrop { get; }

        public OverlayOptions Options { get; set; }

        public OverlayPlacement Placement { get; set; }

        public OverlayBox? DraggedBox { get; set; }

        public OverlayBox? Box { get; set; }
    }
}
