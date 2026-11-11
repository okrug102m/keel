using System.Diagnostics;
using AvaloniaApp.Models;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

[View(typeof(TitleView))]
public partial class TitleViewModel : ViewModel, INavigationAware
{
    private readonly IFragmentService _fragments;
    private readonly IMessengerService _messenger;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;

    public TitleViewModel(
      IFragmentService fragments,
      IMessengerService messenger,
      IDialogService dialogs,
      INavigationService navigation)
    {
        _fragments = fragments;
        _messenger = messenger;
        _dialogs = dialogs;
        _navigation = navigation;
        _messenger.Subscribe<TestData>(Update);
    }

    [Observable]
    public partial string? Greeting { get; set; }

    [Observable]
    public partial int Score { get; set; }

    [Observable]
    public partial string? Result { get; set; }

    [RelayCommand]
    private void AddScore() => Score += 5;

    [RelayCommand]
    private void OpenFeatures() => _navigation.NavigateTo<FeaturesViewModel>("from Title", saveHistory: true);

    [RelayCommand]
    private async Task RenameAsync()
    {
        var name = await _dialogs.ShowAsync<GreetingDialogViewModel, string>();

        if (!string.IsNullOrWhiteSpace(name))
        {
            Greeting = $"Привет, {name}!";
        }
    }

    public override void OnCreated()
    {
        // Keyed fragments are filled explicitly: one type, two instances, different data.
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Left", "left");
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Right", "right");

        base.OnCreated();
    }

    public override void OnDestroy()
    {
        _messenger.Unsubscribe<TestData>(Update);
        base.OnDestroy();
    }

    public void OnNavigatedTo(object? parameter)
    {
        _ = parameter;
    }

    public void OnNavigatedFrom()
    {
    }

    public void OnNavigatedBack(object? result) => Result = result as string;

    private void Update(TestData data)
    {
        Debug.WriteLine(data.ProgressValue);
    }
}
