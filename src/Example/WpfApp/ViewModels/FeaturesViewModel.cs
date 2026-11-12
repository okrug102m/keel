using System.ComponentModel.DataAnnotations;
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
    private readonly DisposableBag _subscriptions = new();
    private readonly Debouncer _search = new();
    private readonly Throttler _refresh = new();

    public FeaturesViewModel(
      INavigationService navigation,
      IMessengerService messenger,
      IDialogService dialogs,
      IWindowService windows)
    {
        _navigation = navigation;
        _messenger = messenger;
        _dialogs = dialogs;
        _windows = windows;

        Form = new FormViewModel();
        Form.ErrorsChanged += (_, _) => SaveCommand.NotifyCanExecuteChanged();
        Items.AddRange(["alpha", "beta", "gamma"]);

        _subscriptions.Add(_messenger.Subscribe<FeatureMessage>(OnMessage));
        _subscriptions.Add(
          _messenger.Subscribe<FeatureMessage>(
            OnFilteredMessage,
            new MessageSubscription { Filter = message => ((FeatureMessage)message).Value % 2 == 0 }));
        _subscriptions.Add(
          _messenger.Subscribe<FeatureMessage>(
            OnMessageAsync,
            new MessageSubscription { Weak = false, DispatchToUi = true }));
        _subscriptions.Add(_messenger.Respond<FeatureRequest, string>(request => $"pong: {request.Text}"));
    }

    public FormViewModel Form { get; }

    public BusyState Busy { get; } = new(exception => $"Operation failed: {exception.Message}");

    public ObservableRangeCollection<string> Items { get; } = [];

    [Observable]
    [NotifyPropertyChangedFor(nameof(IsPositive))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial int Count { get; set; }

    public bool IsPositive => Count > 0;

    /// <summary>
    /// Зависимое свойство: [DependsOn] объявляет зависимость один раз и здесь, а не на каждом источнике,
    /// и срабатывает также для изменений мимо сеттера.
    /// </summary>
    [DependsOn(nameof(Count), nameof(Status))]
    public bool HasActivity => Count > 0 || !string.IsNullOrEmpty(Status);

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

    [RelayCommand]
    private void Increment() => Count++;

    [RelayCommand]
    private void Decrement() => Count = Math.Max(0, Count - 1);

    [RelayCommand]
    private void AddItem()
    {
        if (string.IsNullOrWhiteSpace(NewItem))
        {
            return;
        }

        Items.Add(NewItem);
        NewItem = null;
    }

    [RelayCommand(CanExecute = nameof(CanSave), IncludeCancelCommand = true)]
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

    [RelayCommand]
    private void Refresh() => _refresh.Throttle(TimeSpan.FromSeconds(1), () => Status = "refreshed");

    [RelayCommand]
    private Task<bool> FailAsync() => Busy.RunAsync(() => throw new InvalidOperationException("the service is unreachable"));

    /// <summary>
    /// Зависимая команда: CanExecute пересчитывается по [DependsOn], без ручного вызова
    /// NotifyCanExecuteChanged из сеттера.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanClearFiles))]
    [DependsOn(nameof(FileList))]
    private void ClearFiles() => FileList = null;

    /// <summary>
    /// Фоновая работа без ожидания: исключение уходит в приёмник, а не теряется.
    /// </summary>
    [RelayCommand]
    private void RunInBackground() =>
      FailInBackgroundAsync().FireAndForget(exception => Background = $"background failed: {exception.Message}");

    [RelayCommand]
    private void Ping()
    {
        Status = "published";
        _messenger.Publish(new FeatureMessage(Count));
    }

    [RelayCommand]
    private async Task RequestAsync()
    {
        var response = await _messenger.RequestAsync<FeatureRequest, string>(new FeatureRequest(Query ?? "?"));
        Status = response;
    }

    [RelayCommand]
    private async Task OpenDialogAsync()
    {
        var name = await _dialogs.ShowAsync<GreetingDialogViewModel, string>();
        Status = name is null ? "dialog cancelled" : $"dialog: {name}";
    }

    [RelayCommand]
    private async Task OpenWindowAsync()
    {
        await _windows.ShowAsync<AboutViewModel>();
        Status = "window closed";
    }

    [RelayCommand]
    private void BackWithResult() => _navigation.Back(Result ?? $"count={Count}");

    [RelayCommand]
    private void AddFiles(string[]? paths)
    {
        if (paths is not { Length: > 0 })
        {
            return;
        }

        FileList = string.Join(", ", paths);
        Status = $"dropped {paths.Length} file(s)";
    }

    [RelayCommand]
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

        base.OnCreated();
    }

    public override void OnDestroy()
    {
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
        [Required]
        [StringLength(12, MinimumLength = 2)]
        public partial string? Name { get; set; }

        public IReadOnlyList<string> Errors => GetErrors(null).Cast<string>().ToArray();
    }
}
