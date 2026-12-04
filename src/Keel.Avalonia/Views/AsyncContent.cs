using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Metadata;
using Avalonia.Threading;

namespace Keel.Views;

/// <summary>
/// Content with the busy, error and empty states of an operation drawn on top: one control for the four
/// branches a screen usually writes by hand.
/// </summary>
/// <remarks>
/// <para>
/// The busy and error layers are the ones of <see cref="BusyHost"/>, so the behaviour is the same: the
/// content stays alive, a failure keeps the screen and the retry command is supplied by the application. The
/// empty layer is shown only while <see cref="IsEmpty"/> is set and the operation is neither busy nor failed;
/// an error wins over "nothing here", and a run in progress wins over both.
/// </para>
/// <para>
/// The framework supplies no texts, icons or colours. A screen passes an <c>EmptyState</c> (or any control)
/// as <see cref="EmptyContent"/> and a busy prompt as <see cref="BusyContent"/>. <see cref="IsEmpty"/> is the
/// application's decision: for an <c>AsyncState&lt;T&gt;</c> it is usually
/// <c>State.HasValue &amp;&amp; value is empty</c>, which the state itself cannot know.
/// </para>
/// </remarks>
public class AsyncContent : Decorator
{
    /// <summary>Screen drawn under the busy, error and empty layers.</summary>
    public static readonly StyledProperty<object?> ContentProperty =
      AvaloniaProperty.Register<AsyncContent, object?>(nameof(Content));

    /// <summary>State of the operation; <c>null</c> leaves the control a plain host of its content.</summary>
    public static readonly StyledProperty<BusyState?> StateProperty =
      AvaloniaProperty.Register<AsyncContent, BusyState?>(nameof(State));

    /// <summary>Whether the empty layer is shown while the operation is neither busy nor failed.</summary>
    public static readonly StyledProperty<bool> IsEmptyProperty =
      AvaloniaProperty.Register<AsyncContent, bool>(nameof(IsEmpty));

    /// <summary>What the empty layer shows; the application supplies the placeholder.</summary>
    public static readonly StyledProperty<object?> EmptyContentProperty =
      AvaloniaProperty.Register<AsyncContent, object?>(nameof(EmptyContent));

    /// <summary>Template of the empty layer; it renders <see cref="EmptyContent"/>.</summary>
    public static readonly StyledProperty<IDataTemplate?> EmptyTemplateProperty =
      AvaloniaProperty.Register<AsyncContent, IDataTemplate?>(nameof(EmptyTemplate));

    /// <summary>What the busy layer shows; a plain progress bar when it is not set.</summary>
    public static readonly StyledProperty<object?> BusyContentProperty =
      AvaloniaProperty.Register<AsyncContent, object?>(nameof(BusyContent));

    /// <summary>Template of the error panel; its data context is <see cref="State"/>.</summary>
    public static readonly StyledProperty<IDataTemplate?> ErrorTemplateProperty =
      AvaloniaProperty.Register<AsyncContent, IDataTemplate?>(nameof(ErrorTemplate));

    /// <summary>Command of the retry button; the button is hidden while it is not set.</summary>
    public static readonly StyledProperty<ICommand?> RetryCommandProperty =
      AvaloniaProperty.Register<AsyncContent, ICommand?>(nameof(RetryCommand));

    /// <summary>Caption of the retry button, supplied by the application.</summary>
    public static readonly StyledProperty<object?> RetryContentProperty =
      AvaloniaProperty.Register<AsyncContent, object?>(nameof(RetryContent));

    /// <summary>Hides the content while the operation runs.</summary>
    public static readonly StyledProperty<bool> HideContentWhileBusyProperty =
      AvaloniaProperty.Register<AsyncContent, bool>(nameof(HideContentWhileBusy));

    private readonly Grid _layers = new();
    private readonly BusyHost _busy = new();
    private readonly ContentControl _empty = new();
    private BusyState? _observed;

    /// <summary>
    /// Creates the control: the busy and error layers, then the empty layer above them.
    /// </summary>
    public AsyncContent()
    {
        _busy.Bind(BusyHost.ContentProperty, this.GetObservable(ContentProperty));
        _busy.Bind(BusyHost.StateProperty, this.GetObservable(StateProperty));
        _busy.Bind(BusyHost.BusyContentProperty, this.GetObservable(BusyContentProperty));
        _busy.Bind(BusyHost.ErrorTemplateProperty, this.GetObservable(ErrorTemplateProperty));
        _busy.Bind(BusyHost.RetryCommandProperty, this.GetObservable(RetryCommandProperty));
        _busy.Bind(BusyHost.RetryContentProperty, this.GetObservable(RetryContentProperty));
        _busy.Bind(BusyHost.HideContentWhileBusyProperty, this.GetObservable(HideContentWhileBusyProperty));

        _empty.Bind(ContentControl.ContentProperty, this.GetObservable(EmptyContentProperty));
        _empty.Bind(ContentControl.ContentTemplateProperty, this.GetObservable(EmptyTemplateProperty));
        _empty.IsVisible = false;

        _layers.Children.Add(_busy);
        _layers.Children.Add(_empty);
        Child = _layers;

        StateProperty.Changed.AddClassHandler<AsyncContent>(
          (control, args) => control.OnStateChanged(args.GetNewValue<BusyState?>()));
        IsEmptyProperty.Changed.AddClassHandler<AsyncContent>((control, _) => control.RefreshEmpty());
    }

    /// <summary>Screen drawn under the layers; it is what the markup writes inside the control.</summary>
    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <inheritdoc cref="StateProperty" />
    public BusyState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    /// <inheritdoc cref="IsEmptyProperty" />
    public bool IsEmpty
    {
        get => GetValue(IsEmptyProperty);
        set => SetValue(IsEmptyProperty, value);
    }

    /// <inheritdoc cref="EmptyContentProperty" />
    public object? EmptyContent
    {
        get => GetValue(EmptyContentProperty);
        set => SetValue(EmptyContentProperty, value);
    }

    /// <inheritdoc cref="EmptyTemplateProperty" />
    public IDataTemplate? EmptyTemplate
    {
        get => GetValue(EmptyTemplateProperty);
        set => SetValue(EmptyTemplateProperty, value);
    }

    /// <inheritdoc cref="BusyContentProperty" />
    public object? BusyContent
    {
        get => GetValue(BusyContentProperty);
        set => SetValue(BusyContentProperty, value);
    }

    /// <inheritdoc cref="ErrorTemplateProperty" />
    public IDataTemplate? ErrorTemplate
    {
        get => GetValue(ErrorTemplateProperty);
        set => SetValue(ErrorTemplateProperty, value);
    }

    /// <inheritdoc cref="RetryCommandProperty" />
    public ICommand? RetryCommand
    {
        get => GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }

    /// <inheritdoc cref="RetryContentProperty" />
    public object? RetryContent
    {
        get => GetValue(RetryContentProperty);
        set => SetValue(RetryContentProperty, value);
    }

    /// <inheritdoc cref="HideContentWhileBusyProperty" />
    public bool HideContentWhileBusy
    {
        get => GetValue(HideContentWhileBusyProperty);
        set => SetValue(HideContentWhileBusyProperty, value);
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        Subscribe(State);
        RefreshEmpty();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // The state usually outlives the control: the subscription would keep the layers alive.
        Subscribe(null);

        base.OnDetachedFromVisualTree(e);
    }

    private void OnStateChanged(BusyState? state)
    {
        Subscribe(state);
        RefreshEmpty();
    }

    private void Subscribe(BusyState? state)
    {
        if (ReferenceEquals(_observed, state))
        {
            return;
        }

        if (_observed is not null)
        {
            _observed.PropertyChanged -= OnStatePropertyChanged;
        }

        _observed = state;

        if (_observed is not null)
        {
            _observed.PropertyChanged += OnStatePropertyChanged;
        }
    }

    private void OnStatePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        _ = sender;
        _ = args;

        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(RefreshEmpty);
            return;
        }

        RefreshEmpty();
    }

    private void RefreshEmpty()
    {
        var busy = State?.IsBusy == true;
        var failed = State?.Error is not null;

        _empty.IsVisible = IsEmpty && !busy && !failed;
    }
}
