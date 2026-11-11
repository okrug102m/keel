using System.Diagnostics;
using AvaloniaApp.Models;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

[View(typeof(TitleView))]
public class TitleViewModel : ViewModel
{
    private readonly IFragmentService _fragments;
    private readonly IMessengerService _messenger;

    public TitleViewModel(IFragmentService fragments, IMessengerService messenger)
    {
        _fragments = fragments;
        _messenger = messenger;
        _messenger.Subscribe<TestData>(Update);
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
