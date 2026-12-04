using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Keel.Views;

/// <summary>
/// List bound to a <see cref="IPagedSource"/>: it shows the rows, asks for the next page near the end and
/// carries the empty, busy and error states in the same control.
/// </summary>
/// <remarks>
/// <para>
/// The list is a real <see cref="ListBox"/>, so selection, virtualization and the item template are the ones
/// of Avalonia. The source owns the rows and the loading state; the control only reflects them and calls
/// <see cref="LoadMoreAsync"/> when the last page is close. <see cref="AutoLoad"/> requests the first page
/// when the source has not loaded one yet.
/// </para>
/// <para>
/// The busy and error layers are the ones of <see cref="BusyHost"/>: the rows stay alive, the retry command
/// comes from the application, and the empty layer is shown only after a page arrived, it is not loading and
/// it is not failed. The framework supplies no texts.<see cref="EmptyContent"/> and
/// <see cref="BusyContent"/> are the application's.
/// </para>
/// </remarks>
public class PagedList : Decorator
{
    /// <summary>Source of the rows and of the loading state.</summary>
    public static readonly StyledProperty<IPagedSource?> SourceProperty =
      AvaloniaProperty.Register<PagedList, IPagedSource?>(nameof(Source));

    /// <summary>Template of one row; the same template a <see cref="ListBox"/> would use.</summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
      AvaloniaProperty.Register<PagedList, IDataTemplate?>(nameof(ItemTemplate));

    /// <summary>Selected row; two-way with the inner list.</summary>
    public static readonly StyledProperty<object?> SelectedItemProperty =
      AvaloniaProperty.Register<PagedList, object?>(nameof(SelectedItem), defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    /// <summary>Requests the first page when the source has not loaded one yet.</summary>
    public static readonly StyledProperty<bool> AutoLoadProperty =
      AvaloniaProperty.Register<PagedList, bool>(nameof(AutoLoad), defaultValue: true);

    /// <summary>Distance in pixels from the end at which the next page is requested.</summary>
    public static readonly StyledProperty<double> LoadMoreThresholdProperty =
      AvaloniaProperty.Register<PagedList, double>(nameof(LoadMoreThreshold), defaultValue: 200d);

    /// <summary>What the empty layer shows; the application supplies the placeholder.</summary>
    public static readonly StyledProperty<object?> EmptyContentProperty =
      AvaloniaProperty.Register<PagedList, object?>(nameof(EmptyContent));

    /// <summary>Template of the empty layer; it renders <see cref="EmptyContent"/>.</summary>
    public static readonly StyledProperty<IDataTemplate?> EmptyTemplateProperty =
      AvaloniaProperty.Register<PagedList, IDataTemplate?>(nameof(EmptyTemplate));

    /// <summary>What the busy layer shows; a plain progress bar when it is not set.</summary>
    public static readonly StyledProperty<object?> BusyContentProperty =
      AvaloniaProperty.Register<PagedList, object?>(nameof(BusyContent));

    /// <summary>Template of the error panel; its data context is the internal busy state.</summary>
    public static readonly StyledProperty<IDataTemplate?> ErrorTemplateProperty =
      AvaloniaProperty.Register<PagedList, IDataTemplate?>(nameof(ErrorTemplate));

    /// <summary>Command of the retry button; the button is hidden while it is not set.</summary>
    public static readonly StyledProperty<ICommand?> RetryCommandProperty =
      AvaloniaProperty.Register<PagedList, ICommand?>(nameof(RetryCommand));

    /// <summary>Caption of the retry button, supplied by the application.</summary>
    public static readonly StyledProperty<object?> RetryContentProperty =
      AvaloniaProperty.Register<PagedList, object?>(nameof(RetryContent));

    /// <summary>Hides the rows while a page is being loaded.</summary>
    public static readonly StyledProperty<bool> HideContentWhileBusyProperty =
      AvaloniaProperty.Register<PagedList, bool>(nameof(HideContentWhileBusy));

    /// <summary>Whether a page is being loaded right now.</summary>
    public static readonly DirectProperty<PagedList, bool> IsLoadingProperty =
      AvaloniaProperty.RegisterDirect<PagedList, bool>(nameof(IsLoading), control => control.IsLoading);

    /// <summary>Whether the source may have another page.</summary>
    public static readonly DirectProperty<PagedList, bool> HasMoreProperty =
      AvaloniaProperty.RegisterDirect<PagedList, bool>(nameof(HasMore), control => control.HasMore);

    /// <summary>Whether a page arrived, it is not loading and it is not failed, and the source is empty.</summary>
    public static readonly DirectProperty<PagedList, bool> IsEmptyProperty =
      AvaloniaProperty.RegisterDirect<PagedList, bool>(nameof(IsEmpty), control => control.IsEmpty);

    private readonly Grid _layers = new();
    private readonly BusyHost _busy = new();
    private readonly ContentControl _empty = new();
    private readonly ListBox _list = new();
    private readonly BusyState _state = new();
    private IPagedSource? _observedSource;
    private ScrollViewer? _scroll;
    private bool _attached;
    private bool _scrollAttachPosted;
    private bool _syncingSelection;
    private bool _isLoading;
    private bool _hasMore;
    private bool _isEmpty;

    /// <summary>
    /// Creates the control: the list inside the busy/error host, the empty layer above it.
    /// </summary>
    public PagedList()
    {
        _list.Bind(ItemsControl.ItemTemplateProperty, this.GetObservable(ItemTemplateProperty));
        _list.SelectionChanged += OnListSelectionChanged;

        _busy.Content = _list;
        _busy.State = _state;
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

        SourceProperty.Changed.AddClassHandler<PagedList>(
          (control, args) => control.OnSourceChanged(args.GetNewValue<IPagedSource?>()));
        SelectedItemProperty.Changed.AddClassHandler<PagedList>(
          (control, args) => control.OnSelectedItemChanged(args.GetNewValue<object?>()));
    }

    /// <inheritdoc cref="SourceProperty" />
    public IPagedSource? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <inheritdoc cref="ItemTemplateProperty" />
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <inheritdoc cref="SelectedItemProperty" />
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <inheritdoc cref="AutoLoadProperty" />
    public bool AutoLoad
    {
        get => GetValue(AutoLoadProperty);
        set => SetValue(AutoLoadProperty, value);
    }

    /// <inheritdoc cref="LoadMoreThresholdProperty" />
    public double LoadMoreThreshold
    {
        get => GetValue(LoadMoreThresholdProperty);
        set => SetValue(LoadMoreThresholdProperty, value);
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

    /// <inheritdoc cref="IsLoadingProperty" />
    public bool IsLoading
    {
        get => _isLoading;
        private set => SetAndRaise(IsLoadingProperty, ref _isLoading, value);
    }

    /// <inheritdoc cref="HasMoreProperty" />
    public bool HasMore
    {
        get => _hasMore;
        private set => SetAndRaise(HasMoreProperty, ref _hasMore, value);
    }

    /// <inheritdoc cref="IsEmptyProperty" />
    public bool IsEmpty
    {
        get => _isEmpty;
        private set => SetAndRaise(IsEmptyProperty, ref _isEmpty, value);
    }

    /// <summary>
    /// Asks the source for the next page and reflects its busy and error state; a page that already runs is
    /// left to its owner.
    /// </summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>true</c> when the page completed without an exception.</returns>
    public async Task<bool> LoadMoreAsync(CancellationToken cancellationToken = default)
    {
        var source = Source;

        if (source is null || source.IsLoading || !source.HasMore)
        {
            return false;
        }

        var loaded = await _state.RunAsync(
          async token => { _ = await source.LoadMoreAsync(token).ConfigureAwait(true); },
          cancellationToken).ConfigureAwait(true);

        RefreshState();

        return loaded;
    }

    /// <summary>Starts the source over and reflects its busy and error state.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>true</c> when the first page completed without an exception.</returns>
    public async Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var source = Source;

        if (source is null)
        {
            return false;
        }

        var refreshed = await _state.RunAsync(
          async token => { _ = await source.RefreshAsync(token).ConfigureAwait(true); },
          cancellationToken).ConfigureAwait(true);

        RefreshState();

        return refreshed;
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _attached = true;
        _state.PropertyChanged += OnStatePropertyChanged;
        SubscribeSource(Source);
        TryAttachScrollViewer();
        RefreshState();
        TryAutoLoad();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        _state.PropertyChanged -= OnStatePropertyChanged;
        SubscribeSource(null);
        SubscribeScroll(null);

        base.OnDetachedFromVisualTree(e);
    }

    private void OnSourceChanged(IPagedSource? source)
    {
        SubscribeSource(_attached ? source : null);
        _list.ItemsSource = source?.Items;
        _state.ClearError();

        RefreshState();
        TryAutoLoad();
    }

    private void OnListSelectionChanged(object? sender, SelectionChangedEventArgs args)
    {
        _ = sender;
        _ = args;

        if (_syncingSelection)
        {
            return;
        }

        SetCurrentValue(SelectedItemProperty, _list.SelectedItem);
    }

    private void OnSelectedItemChanged(object? item)
    {
        if (_syncingSelection)
        {
            return;
        }

        _syncingSelection = true;

        try
        {
            _list.SelectedItem = item;
        }
        finally
        {
            _syncingSelection = false;
        }
    }

    private void SubscribeSource(IPagedSource? source)
    {
        if (ReferenceEquals(_observedSource, source))
        {
            return;
        }

        if (_observedSource is not null)
        {
            _observedSource.PropertyChanged -= OnSourcePropertyChanged;

            if (_observedSource.Items is INotifyCollectionChanged previous)
            {
                previous.CollectionChanged -= OnItemsChanged;
            }
        }

        _observedSource = source;

        if (_observedSource is not null)
        {
            _observedSource.PropertyChanged += OnSourcePropertyChanged;

            if (_observedSource.Items is INotifyCollectionChanged current)
            {
                current.CollectionChanged += OnItemsChanged;
            }
        }
    }

    private void OnSourcePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        _ = sender;

        if (args.PropertyName == nameof(IPagedSource.IsLoading) && Source?.IsLoading == true)
        {
            // A refresh started outside the control is also a retry: the old error no longer applies.
            _state.ClearError();
        }

        RefreshStateOnUiThread();
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        _ = sender;
        _ = args;

        RefreshStateOnUiThread();
    }

    private void OnStatePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        _ = sender;
        _ = args;

        RefreshStateOnUiThread();
    }

    private void RefreshStateOnUiThread()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(RefreshState);
            return;
        }

        RefreshState();
    }

    private void RefreshState()
    {
        var source = Source;
        var loading = source?.IsLoading == true || _state.IsBusy;
        var failed = _state.Error is not null;
        var empty = source is { HasLoaded: true, IsLoading: false } && !failed && !HasItems(source);

        IsLoading = loading;
        HasMore = source?.HasMore == true;
        IsEmpty = empty;
        _empty.IsVisible = empty;
    }

    private static bool HasItems(IPagedSource source) =>
      source.Items is ICollection collection
        ? collection.Count > 0
        : source.Items.GetEnumerator().MoveNext();

    private void TryAutoLoad()
    {
        if (!_attached
          || !AutoLoad
          || Source is not { HasLoaded: false, IsLoading: false, HasMore: true })
        {
            return;
        }

        _ = LoadMoreAsync();
    }

    private void TryAttachScrollViewer()
    {
        if (!_attached)
        {
            return;
        }

        _list.ApplyTemplate();

        var viewer = _list.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();

        if (ReferenceEquals(viewer, _scroll))
        {
            return;
        }

        SubscribeScroll(null);
        _scroll = viewer;

        if (_scroll is not null)
        {
            _scroll.ScrollChanged += OnScrollChanged;

            return;
        }

        if (_scrollAttachPosted)
        {
            return;
        }

        _scrollAttachPosted = true;
        Dispatcher.UIThread.Post(
          () =>
          {
              _scrollAttachPosted = false;
              TryAttachScrollViewer();
          },
          DispatcherPriority.Loaded);
    }

    private void SubscribeScroll(ScrollViewer? viewer)
    {
        if (_scroll is not null)
        {
            _scroll.ScrollChanged -= OnScrollChanged;
        }

        _scroll = viewer;

        if (_scroll is not null)
        {
            _scroll.ScrollChanged += OnScrollChanged;
        }
    }

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs args)
    {
        _ = sender;
        _ = args;

        if (_scroll is null || Source is not { IsLoading: false, HasMore: true })
        {
            return;
        }

        var remaining = _scroll.Extent.Height - (_scroll.Offset.Y + _scroll.Viewport.Height);

        if (remaining <= LoadMoreThreshold)
        {
            _ = LoadMoreAsync();
        }
    }
}
