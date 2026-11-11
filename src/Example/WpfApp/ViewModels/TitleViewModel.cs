using System.Diagnostics;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;
using WpfApp.Models;
using WpfApp.Views;

namespace WpfApp.ViewModels;

[View(typeof(TitleView))]
public class TitleViewModel : ViewModel
{
    private readonly IFragmentService fragments;
    private readonly IMessengerService messenger;

    public TitleViewModel(IFragmentService fragments, IMessengerService messenger)
    {
        this.fragments = fragments;
        this.messenger = messenger;
        messenger.Subscribe<TestData>(Update);
    }

    public override void OnCreated()
    {
        // Slots are filled explicitly: one type, two instances, different data.
        fragments.CreateFragment<BadgeViewModel>("Left", "left");
        fragments.CreateFragment<BadgeViewModel>("Right", "right");

        base.OnCreated();
    }

    public override void OnDestroy()
    {
        messenger.Unsubscribe<TestData>(Update);
        base.OnDestroy();
    }

    private void Update(TestData data)
    {
        Debug.WriteLine(data.ProgressValue);
    }
}
