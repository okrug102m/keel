using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Keel.Abstractions;
using Keel.Models;

namespace Keel.Views;

/// <summary>
/// Content with the state of its operation drawn on top: a busy layer while <c>State.IsBusy</c> and an error
/// panel while <c>State.Error</c> is set, so no screen writes its own <c>IsBusy</c> and <c>Error</c> layout.
/// </summary>
/// <remarks>
/// The application content is the ordinary children of the control, the same way <see cref="OverlayHost"/>
/// works; the layers are added last, so they cover the content. The framework supplies no texts, icons or
/// colours: the prompt comes from <see cref="BusyContent"/> and the error panel from
/// <see cref="ErrorTemplate"/>, whose data context is <see cref="State"/>.
/// </remarks>
public class BusyHost : Panel
{
    /// <summary>State of the operation; <c>null</c> leaves the control a plain panel of its children.</summary>
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
      nameof(State),
      typeof(BusyState),
      typeof(BusyHost),
      new PropertyMetadata(null, OnStateChanged));

    /// <summary>Command of the retry button; the button is hidden while it is not set.</summary>
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(
      nameof(RetryCommand),
      typeof(ICommand),
      typeof(BusyHost),
      new PropertyMetadata(null, OnOtherChanged));

    /// <summary>Caption of the retry button, supplied by the application.</summary>
    public static readonly DependencyProperty RetryContentProperty = DependencyProperty.Register(
      nameof(RetryContent),
      typeof(object),
      typeof(BusyHost),
      new PropertyMetadata(null, OnOtherChanged));

    /// <summary>What the busy layer shows; a plain progress bar when it is not set.</summary>
    public static readonly DependencyProperty BusyContentProperty = DependencyProperty.Register(
      nameof(BusyContent),
      typeof(object),
      typeof(BusyHost),
      new PropertyMetadata(null, OnOtherChanged));

    /// <summary>Template of the error panel; its data context is <see cref="State"/>.</summary>
    public static readonly DependencyProperty ErrorTemplateProperty = DependencyProperty.Register(
      nameof(ErrorTemplate),
      typeof(DataTemplate),
      typeof(BusyHost),
      new PropertyMetadata(null, OnOtherChanged));

    /// <summary>Hides the content while the operation runs.</summary>
    public static readonly DependencyProperty HideContentWhileBusyProperty = DependencyProperty.Register(
      nameof(HideContentWhileBusy),
      typeof(bool),
      typeof(BusyHost),
      new PropertyMetadata(false, OnOtherChanged));

    private readonly ContentControl _busy = new();
    private readonly ContentControl _errorView = new();
    private readonly TextBlock _errorText = new();
    private readonly Button _retry = new();
    private readonly StackPanel _error = new();
    private readonly ProgressBar _indicator = new() { IsIndeterminate = true };
    private BusyState? _observed;
    private IUiDispatcher? _dispatcher;

    /// <summary>
    /// Creates the host and its two layers.
    /// </summary>
    public BusyHost()
    {
        _busy.HorizontalAlignment = HorizontalAlignment.Center;
        _busy.VerticalAlignment = VerticalAlignment.Center;

        _error.HorizontalAlignment = HorizontalAlignment.Center;
        _error.VerticalAlignment = VerticalAlignment.Center;
        _retry.Visibility = Visibility.Collapsed;
        _retry.HorizontalAlignment = HorizontalAlignment.Center;
        _ = _error.Children.Add(_errorView);
        _ = _error.Children.Add(_retry);

        _busy.Visibility = Visibility.Collapsed;
        _error.Visibility = Visibility.Collapsed;

        Loaded += (_, _) => ResolveDispatcher();
    }

    /// <inheritdoc cref="StateProperty" />
    public BusyState? State
    {
        get => (BusyState?)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    /// <inheritdoc cref="RetryCommandProperty" />
    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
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
    public DataTemplate? ErrorTemplate
    {
        get => (DataTemplate?)GetValue(ErrorTemplateProperty);
        set => SetValue(ErrorTemplateProperty, value);
    }

    /// <inheritdoc cref="HideContentWhileBusyProperty" />
    public bool HideContentWhileBusy
    {
        get => (bool)GetValue(HideContentWhileBusyProperty);
        set => SetValue(HideContentWhileBusyProperty, value);
    }

    /// <summary>
    /// Measures the content and both layers into the same box.
    /// </summary>
    /// <param name="availableSize">Size offered by the parent.</param>
    /// <returns>The largest desired size of the children.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = default(Size);

        foreach (UIElement child in Children)
        {
            child.Measure(availableSize);

            desired = new Size(
              Math.Max(desired.Width, child.DesiredSize.Width),
              Math.Max(desired.Height, child.DesiredSize.Height));
        }

        return desired;
    }

    /// <summary>
    /// Arranges the content and both layers into the whole host.
    /// </summary>
    /// <param name="finalSize">Size the parent gave.</param>
    /// <returns>The arranged size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (UIElement child in Children)
        {
            child.Arrange(new Rect(finalSize));
        }

        return finalSize;
    }

    private static void OnStateChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not BusyHost host)
        {
            return;
        }

        if (host._observed != null)
        {
            host._observed.PropertyChanged -= host.OnStatePropertyChanged;
        }

        host._observed = args.NewValue as BusyState;

        if (host._observed != null)
        {
            host._observed.PropertyChanged += host.OnStatePropertyChanged;
        }

        host.Refresh();
    }

    private static void OnOtherChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is BusyHost host)
        {
            host.Refresh();
        }
    }

    private void ResolveDispatcher()
    {
        _dispatcher ??= Application.Current is ConfigurableApplication application
          ? application.AppContainer?.GetService(typeof(IUiDispatcher)) as IUiDispatcher
          : null;
    }

    private void OnStatePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        _ = sender;
        _ = args;

        if (_dispatcher is { IsOnUiThread: false } dispatcher)
        {
            dispatcher.Post(Refresh);
            return;
        }

        if (_dispatcher == null && !Dispatcher.CheckAccess())
        {
            // Хост ещё не подключён к контейнеру: берём диспетчер платформы, чтобы не менять UI из чужого потока.
            _ = Dispatcher.InvokeAsync(Refresh);
            return;
        }

        Refresh();
    }

    private void Refresh()
    {
        var state = State;
        var busy = state?.IsBusy == true;
        var failed = state?.Error != null;

        _busy.Content = BusyContent ?? _indicator;
        _busy.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;

        _errorView.ContentTemplate = ErrorTemplate;
        _errorView.Content = ErrorTemplate != null ? state : _errorText;
        _errorText.Text = state?.Error ?? string.Empty;

        _retry.Content = RetryContent;
        _retry.Command = RetryCommand;
        _retry.Visibility = RetryCommand != null ? Visibility.Visible : Visibility.Collapsed;
        _error.Visibility = failed ? Visibility.Visible : Visibility.Collapsed;

        foreach (UIElement child in Children)
        {
            if (ReferenceEquals(child, _busy) || ReferenceEquals(child, _error))
            {
                continue;
            }

            child.Visibility = HideContentWhileBusy && busy ? Visibility.Collapsed : Visibility.Visible;
        }

        EnsureOnTop();
    }

    private void EnsureOnTop()
    {
        Children.Remove(_busy);
        Children.Remove(_error);
        Children.Add(_busy);
        Children.Add(_error);
    }
}
