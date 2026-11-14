using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Collections;
using Keel.Models;
using Keel.Services;
using Keel.Tasks;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using WpfApp.Models;
using WpfApp.Views;

namespace WpfApp.ViewModels;

/// <summary>
/// One screen that exercises the framework features in a real application: commands, validation, busy
/// state, debouncing, throttling, messenger, converters, behaviors, triggers, fragments, dialogs,
/// windows and navigation with a parameter and a result.
/// </summary>
[View(typeof(FeaturesView))]
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable",
    Justification = "The subscriptions and the debouncer are released in OnDestroy, the framework hook")]
public partial class FeaturesViewModel : ViewModel, INavigationAware
{
    private readonly INavigationService _navigation;
    private readonly IMessengerService _messenger;
    private readonly IDialogService _dialogs;
    private readonly IWindowService _windows;
    private readonly IOverlayService _overlays;
    private readonly DisposableBag _subscriptions = new();
    private readonly Debouncer _search = new();
    private readonly Throttler _refresh = new();
    private AboutViewModel? _overlay;
    private AboutViewModel? _call;
    private bool _callInPip;
    private INavigationService? _workspace;

    public FeaturesViewModel(
      INavigationService navigation,
      IMessengerService messenger,
      IDialogService dialogs,
      IWindowService windows,
      IOverlayService overlays)
    {
        _navigation = navigation;
        _messenger = messenger;
        _dialogs = dialogs;
        _windows = windows;
        _overlays = overlays;

        Form = new FormViewModel();
        Form.ErrorsChanged += (_, _) => SaveCommand.NotifyCanExecuteChanged();
        Items.AddRange(["alpha", "beta", "gamma"]);

        _subscriptions.Add(_messenger.Subscribe<FeatureMessage>(OnMessage));
        _subscriptions.Add(
          _messenger.Subscribe<FeatureMessage>(
            OnFilteredMessage,
            new MessageSubscription<FeatureMessage> { Filter = message => message.Value % 2 == 0 }));
        _subscriptions.Add(
          _messenger.Subscribe<FeatureMessage>(
            OnMessageAsync,
            new MessageSubscription { Weak = false, DispatchToUi = true }));
        _subscriptions.Add(_messenger.Respond<FeatureRequest, string>(request => $"pong: {request.Text}"));
    }

    public FormViewModel Form { get; }

    /// <summary>
    /// Вложенный стек рабочей области: у него своя история и свой кэш, поэтому переключение разделов не
    /// трогает корневую навигацию и не теряет состояние раздела.
    /// </summary>
    public INavigationService? Workspace
    {
        get => _workspace;
        private set => SetProperty(ref _workspace, value);
    }

    /// <summary>
    /// Состояние операции с двумя хуками: форматтер даёт текст для вью, приёмник — точку логирования.
    /// Без <c>onError</c> в каждом методе пришлось бы оставлять <c>catch</c> только ради записи в лог.
    /// </summary>
    public BusyState Busy { get; } = new(
      exception => $"Operation failed: {exception.Message}",
      exception => Trace.WriteLine($"busy failure: {exception.Message}"));

    public ObservableRangeCollection<string> Items { get; } = [];

    /// <summary>
    /// Строки со своим состоянием: счётчик и команда ниже следуют и за составом, и за элементами.
    /// </summary>
    public ObservableRangeCollection<SelectableRow> Rows { get; } = [];

    [DependsOn(nameof(Rows))]
    public int SelectedRows => Rows.Count(row => row.IsSelected);

    [DependsOn(nameof(Rows))]
    private bool HasSelectedRows => Rows.Any(row => row.IsSelected);

    [Command(CanExecute = nameof(HasSelectedRows))]
    [DependsOn(nameof(Rows))]
    private void ClearSelection()
    {
        // Батч: на весь цикл одно уведомление, а не по одному на строку.
        using (Rows.Batch())
        {
            foreach (var row in Rows)
            {
                row.IsSelected = false;
            }
        }
    }

    [Command]
    private void SelectAllRows()
    {
        using (Rows.Batch())
        {
            foreach (var row in Rows)
            {
                row.IsSelected = true;
            }
        }
    }

    [Observable]
    [Notifies(nameof(IsPositive))]
    [Notifies(nameof(SaveCommand))]
    public partial int Count { get; set; }

    public bool IsPositive => Count > 0;

    /// <summary>
    /// Зависимое свойство: [DependsOn] объявляет зависимость один раз и здесь, а не на каждом источнике,
    /// и срабатывает также для изменений мимо сеттера.
    /// </summary>
    [DependsOn(nameof(Count), nameof(Status))]
    public bool HasActivity => Count > 0 || !string.IsNullOrEmpty(Status);

    /// <summary>
    /// Зависимость от вложенного <see cref="BusyState"/>: он сам реализует
    /// <see cref="System.ComponentModel.INotifyPropertyChanged"/>, поэтому [DependsOn] подписывается на
    /// него, и свойство обновляется при смене <c>IsBusy</c> и <c>Error</c> без ручной подписки.
    /// </summary>
    [DependsOn(nameof(Busy))]
    public bool IsIdle => !Busy.IsBusy;

    [Observable]
    public partial string? Status { get; set; }

    [Observable]
    public partial string? Query { get; set; }

    [Observable]
    public partial string? Parameter { get; set; }

    [Observable]
    public partial string? Result { get; set; }

    [Observable]
    public partial string? NewItem { get; set; }

    [Observable]
    public partial string? FileList { get; set; }

    [Observable]
    public partial string? Password { get; set; }

    [Observable]
    public partial FeatureMode Mode { get; set; }

    [Observable]
    public partial int Bytes { get; set; }

    [Observable]
    public partial bool IsPinned { get; set; }

    [Observable]
    public partial string? Background { get; set; }

    /// <summary>
    /// Счётчик запросов фокуса: каждое изменение возвращает фокус в поле (FocusTrigger).
    /// </summary>
    [Observable]
    public partial int FocusRequest { get; set; }

    [Command]
    private void Increment() => Count++;

    [Command]
    private void Decrement() => Count = Math.Max(0, Count - 1);

    [Command]
    private void RequestFocus() => FocusRequest++;

    [Command]
    private void AddItem()
    {
        if (string.IsNullOrWhiteSpace(NewItem))
        {
            return;
        }

        Items.Add(NewItem);
        NewItem = null;
    }

    [Command(CanExecute = nameof(CanSave), WithCancelCommand = true)]
    private async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        return await Busy.RunAsync(
          async token =>
          {
              await Task.Delay(700, token);
              Status = $"saved {Form.Name}";
          },
          cancellationToken);
    }

    [Command]
    private void Refresh() => _refresh.Throttle(TimeSpan.FromSeconds(1), () => Status = "refreshed");

    [Command]
    private Task<bool> FailAsync() => Busy.RunAsync(() => throw new InvalidOperationException("the service is unreachable"));

    /// <summary>
    /// Зависимая команда: CanExecute пересчитывается по [DependsOn], без ручного вызова
    /// NotifyCanExecuteChanged из сеттера.
    /// </summary>
    [Command(CanExecute = nameof(CanClearFiles))]
    [DependsOn(nameof(FileList))]
    private void ClearFiles() => FileList = null;

    /// <summary>
    /// Фоновая работа без ожидания: исключение уходит в приёмник, а не теряется.
    /// </summary>
    [Command]
    private void RunInBackground() =>
      FailInBackgroundAsync().FireAndForget(exception => Background = $"background failed: {exception.Message}");

    /// <summary>
    /// Окно с опциями: свой размер, заголовок из модели и запоминание позиции между запусками.
    /// </summary>
    [Command]
    private Task OpenOptionsWindowAsync() => _windows.ShowAsync(
      new AboutViewModel { Text = "WindowOptions: size, title and placement." },
      new WindowOptions
      {
          Id = "about-options",
          Modal = false,
          Width = 420,
          Height = 220,
          RememberPlacement = true,
          Placement = WindowPlacement.CenterOwner,
      });

    /// <summary>
    /// Оверлей поверх окна: место и закрытие даёт фреймворк, оформление — шаблон приложения.
    /// </summary>
    [Command]
    private Task<object?> ShowOverlayAsync()
    {
        _overlay = new AboutViewModel { Text = "Overlay at the bottom of the window." };

        return _overlays.ShowAsync<AboutViewModel, object>(
          _overlay,
          new OverlayOptions { Placement = OverlayPlacement.Bottom, Modal = false });
    }

    [Command]
    private void CloseOverlay()
    {
        if (_overlay != null)
        {
            _overlays.Close(_overlay);
        }
    }

    /// <summary>
    /// Полноэкранный слой и PiP в углу: <c>Update</c> меняет только раскладку, поэтому вьюха и её модель
    /// остаются теми же — кнопка переключает режимы на живом слое.
    /// </summary>
    [Command]
    private async Task ToggleCallAsync()
    {
        if (_call != null)
        {
            _callInPip = !_callInPip;
            _overlays.Update(_call, CallOptions());
            return;
        }

        _call = new AboutViewModel { Text = "Call layer: the button switches between full screen and a corner PiP." };
        _callInPip = false;

        try
        {
            await _overlays.ShowAsync<AboutViewModel, object>(_call, CallOptions());
        }
        finally
        {
            _call = null;
            _callInPip = false;
        }
    }

    [Command]
    private void CloseCall()
    {
        if (_call != null)
        {
            _overlays.Close(_call);
        }
    }

    /// <summary>
    /// Кэшированный раздел: повторный переход возвращает тот же экземпляр с его счётчиком.
    /// </summary>
    [Command]
    private void OpenChats() => Workspace?.NavigateToCached<ChatsSectionViewModel>();

    [Command]
    private void OpenContacts() => Workspace?.NavigateToCached<ContactsSectionViewModel>();

    [Command]
    private void OpenSettings() => Workspace?.NavigateToCached<SettingsSectionViewModel>();

    [Command]
    private void Ping()
    {
        Status = "published";
        _messenger.Publish(new FeatureMessage(Count));
    }

    [Command]
    private async Task RequestAsync()
    {
        var response = await _messenger.RequestAsync<FeatureRequest, string>(new FeatureRequest(Query ?? "?"));
        Status = response;
    }

    [Command]
    private async Task OpenDialogAsync()
    {
        var name = await _dialogs.ShowAsync<GreetingDialogViewModel, string>();
        Status = name is null ? "dialog cancelled" : $"dialog: {name}";
    }

    [Command]
    private async Task OpenWindowAsync()
    {
        await _windows.ShowAsync<AboutViewModel>();
        Status = "window closed";
    }

    [Command]
    private void BackWithResult() => _navigation.Back(Result ?? $"count={Count}");

    [Command]
    private void AddFiles(string[]? paths)
    {
        if (paths is not { Length: > 0 })
        {
            return;
        }

        FileList = string.Join(", ", paths);
        Status = $"dropped {paths.Length} file(s)";
    }

    [Command]
    private void SelectMode(string? mode)
    {
        if (Enum.TryParse<FeatureMode>(mode, out var parsed))
        {
            Mode = parsed;
        }
    }

    public override void OnCreated()
    {
        var slots = Services.GetRequiredService<IFragmentService>().KeyFragment;

        slots.CreateFragment<BadgeViewModel>("Left", "left");
        slots.CreateFragment<BadgeViewModel>("Right", "right");

        // Оболочка уже на стеке: только теперь вложенный стек привязывается к ней.
        Workspace = _navigation.CreateScope();
        Workspace.NavigateToCached<ChatsSectionViewModel>();

        Rows.ReplaceAll(
        [
            new SelectableRow { Name = "Ada" },
            new SelectableRow { Name = "Grace" },
            new SelectableRow { Name = "Linus" },
        ]);

        base.OnCreated();
    }

    public override void OnDestroy()
    {
        (_workspace as IDisposable)?.Dispose();
        _subscriptions.Dispose();
        _search.Dispose();
        base.OnDestroy();
    }

    public void OnNavigatedTo(object? parameter) => Parameter = parameter as string ?? "(none)";

    public void OnNavigatedFrom()
    {
    }

    public void OnNavigatedBack(object? result) => Result = result as string ?? "(none)";

    partial void OnQueryChanged(string? value)
    {
        _search.Debounce(TimeSpan.FromMilliseconds(300), () => Status = $"search: {value}");
    }

    /// <summary>
    /// Полный экран или PiP в углу: угловой слой перетаскивается и остаётся выше остальных.
    /// </summary>
    private OverlayOptions CallOptions()
    {
        return _callInPip
          ? new OverlayOptions
          {
              Placement = OverlayPlacement.BottomRight,
              Width = 220,
              Height = 140,
              Draggable = true,
              TopMost = true,
              Modal = false,
          }
          : new OverlayOptions { Placement = OverlayPlacement.Fill, CloseOnEscape = true };
    }

    private bool CanSave() => !Form.HasErrors && !string.IsNullOrWhiteSpace(Form.Name);

    private bool CanClearFiles() => !string.IsNullOrEmpty(FileList);

    private static async Task FailInBackgroundAsync()
    {
        await Task.Delay(150);

        throw new InvalidOperationException("nobody awaited this task");
    }

    private void OnMessage(FeatureMessage message) => Status = $"message: {message.Value}";

    private void OnFilteredMessage(FeatureMessage message) => Status = $"filtered: {message.Value}";

    private Task OnMessageAsync(FeatureMessage message, CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        Status = $"async message: {message.Value}";
        return Task.CompletedTask;
    }

    /// <summary>
    /// Validated form shown by the gallery; the generated setter feeds <see cref="ValidatableBase"/>.
    /// </summary>
    public sealed partial class FormViewModel : ValidatableBase
    {
        public FormViewModel() => ErrorsChanged += (_, _) => OnPropertyChanged(nameof(Errors));

        [Observable]
        [Required(ErrorMessage = "Enter a name")]
        [StringLength(12, MinimumLength = 2, ErrorMessage = "From 2 to 12 characters")]
        public partial string? Name { get; set; }

        [Observable]
        public partial string? Password { get; set; }

        /// <summary>
        /// Сообщение пары: атрибут перепроверяется при изменении любой из сторон.
        /// </summary>
        [Observable]
        [CompareWith(nameof(Password), ErrorMessage = "Passwords do not match")]
        public partial string? Confirmation { get; set; }

        public IReadOnlyList<string> Errors => GetErrors(null).Cast<string>().ToArray();
    }
}
