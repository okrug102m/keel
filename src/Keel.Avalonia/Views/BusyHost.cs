using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Metadata;
using Avalonia.Threading;
using Keel.Models;

namespace Keel.Views;

/// <summary>
/// Content with the state of its operation drawn on top: a busy layer while <c>State.IsBusy</c> and an error
/// panel while <c>State.Error</c> is set, so no screen writes its own <c>IsBusy</c> and <c>Error</c> layout.
/// </summary>
/// <remarks>
/// The screen is the <see cref="Content"/> of the control, which is what the markup writes inside it. It
/// lives in a layer of its own, so hiding it while an operation runs never touches the visibility the screen
/// sets for its own parts. The framework supplies no texts, icons or colours: the prompt comes from
/// <see cref="BusyContent"/> and the error panel from <see cref="ErrorTemplate"/>, whose data context is
/// <see cref="State"/>.
/// </remarks>
public class BusyHost : Decorator
{
    /// <summary>Screen drawn under the busy and error layers.</summary>
    public static readonly StyledProperty<object?> ContentProperty =
      AvaloniaProperty.Register<BusyHost, object?>(nameof(Content));

    /// <summary>State of the operation; <c>null</c> leaves the control a plain host of its content.</summary>
    public static readonly StyledProperty<BusyState?> StateProperty =
      AvaloniaProperty.Register<BusyHost, BusyState?>(nameof(State));

    /// <summary>Command of the retry button; the button is hidden while it is not set.</summary>
    public static readonly StyledProperty<ICommand?> RetryCommandProperty =
      AvaloniaProperty.Register<BusyHost, ICommand?>(nameof(RetryCommand));

    /// <summary>Caption of the retry button, supplied by the application.</summary>
    public static readonly StyledProperty<object?> RetryContentProperty =
      AvaloniaProperty.Register<BusyHost, object?>(nameof(RetryContent));

    /// <summary>What the busy layer shows; a plain progress bar when it is not set.</summary>
    public static readonly StyledProperty<object?> BusyContentProperty =
      AvaloniaProperty.Register<BusyHost, object?>(nameof(BusyContent));

    /// <summary>Template of the error panel; its data context is <see cref="State"/>.</summary>
    public static readonly StyledProperty<IDataTemplate?> ErrorTemplateProperty =
      AvaloniaProperty.Register<BusyHost, IDataTemplate?>(nameof(ErrorTemplate));

    /// <summary>Hides the content while the operation runs.</summary>
    public static readonly StyledProperty<bool> HideContentWhileBusyProperty =
      AvaloniaProperty.Register<BusyHost, bool>(nameof(HideContentWhileBusy));

    private readonly Panel _layers = new();
    private readonly ContentPresenter _screen = new();
    private readonly ContentControl _busy = new();
    private readonly ContentControl _errorView = new();
    private readonly TextBlock _errorText = new();
    private readonly Button _retry = new();
    private readonly StackPanel _error = new() { Orientation = Orientation.Vertical };
    private readonly ProgressBar _indicator = new() { IsIndeterminate = true };
    private BusyState? _observed;

    /// <summary>
    /// Creates the host: the screen layer, then the busy layer, then the error layer, so the two last are
    /// always above the content.
    /// </summary>
    public BusyHost()
    {
        _screen.Bind(ContentPresenter.ContentProperty, this.GetObservable(ContentProperty));

        _busy.HorizontalAlignment = HorizontalAlignment.Center;
        _busy.VerticalAlignment = VerticalAlignment.Center;

        _error.HorizontalAlignment = HorizontalAlignment.Center;
        _error.VerticalAlignment = VerticalAlignment.Center;
        _retry.IsVisible = false;
        _retry.HorizontalAlignment = HorizontalAlignment.Center;
        _error.Children.Add(_errorView);
        _error.Children.Add(_retry);

        _busy.IsVisible = false;
        _error.IsVisible = false;

        _layers.Children.Add(_screen);
        _layers.Children.Add(_busy);
        _layers.Children.Add(_error);
        Child = _layers;

        StateProperty.Changed.AddClassHandler<BusyHost>((host, args) => host.OnStateChanged(args.GetNewValue<BusyState?>()));
        RetryCommandProperty.Changed.AddClassHandler<BusyHost>((host, _) => host.Refresh());
        RetryContentProperty.Changed.AddClassHandler<BusyHost>((host, _) => host.Refresh());
        BusyContentProperty.Changed.AddClassHandler<BusyHost>((host, _) => host.Refresh());
        ErrorTemplateProperty.Changed.AddClassHandler<BusyHost>((host, _) => host.Refresh());
        HideContentWhileBusyProperty.Changed.AddClassHandler<BusyHost>((host, _) => host.Refresh());
    }

    /// <summary>
    /// Screen drawn under the layers; it is what the markup writes inside the control.
    /// </summary>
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

        // The state may have changed while the control was out of the tree: it followed nothing then.
        Subscribe(State);
        Refresh();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // The state usually outlives the control (a cached view model, a dialog drawn again), so the
        // subscription would keep the control and its layers alive. The state is read again on attach.
        Subscribe(null);

        base.OnDetachedFromVisualTree(e);
    }

    private void OnStateChanged(BusyState? state)
    {
        Subscribe(state);
        Refresh();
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

        // The control changes its own visual, so it needs the dispatcher of its platform rather than the
        // IUiDispatcher seam: that one exists for models that do not know where they live.
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(Refresh);
            return;
        }

        Refresh();
    }

    private void Refresh()
    {
        var state = State;
        var busy = state?.IsBusy == true;
        var failed = state?.Error is not null;

        _busy.Content = BusyContent ?? _indicator;
        _busy.IsVisible = busy;

        _errorView.ContentTemplate = ErrorTemplate;
        _errorView.Content = ErrorTemplate is not null ? state : _errorText;
        _errorText.Text = state?.Error ?? string.Empty;

        _retry.Content = RetryContent;
        _retry.Command = RetryCommand;
        _retry.IsVisible = RetryCommand is not null;
        _error.IsVisible = failed;

        // Only the layer of the screen is hidden: the parts inside it keep the visibility the screen gave them.
        _screen.IsVisible = !(HideContentWhileBusy && busy);
    }
}
