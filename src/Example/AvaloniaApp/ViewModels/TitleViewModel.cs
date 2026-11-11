using System.Diagnostics;
using AvaloniaApp.Models;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

[View(typeof(TitleView))]
public partial class TitleViewModel : ViewModel
{
    private readonly IFragmentService _fragments;
    private readonly IMessengerService _messenger;
    private readonly IDialogService _dialogs;

    public TitleViewModel(IFragmentService fragments, IMessengerService messenger, IDialogService dialogs)
    {
        _fragments = fragments;
        _messenger = messenger;
        _dialogs = dialogs;
        _messenger.Subscribe<TestData>(Update);
    }

    [Observable]
    public partial string? Greeting { get; set; }

    [Observable]
    public partial int Score { get; set; }

    [RelayCommand]
    private void AddScore() => Score += 5;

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

    private void Update(TestData data)
    {
        Debug.WriteLine(data.ProgressValue);
    }
}
