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
    private readonly IMessengerService _messenger;

    public TitleViewModel(IFragmentSlots slots, IMessengerService messenger)
    {
        Slots = slots;
        _messenger = messenger;
        _messenger.Subscribe<TestData>(Update);
    }

    /// <summary>
    /// Slot store of this screen. Exposed so the view can bind <c>Fragments[key]</c> directly.
    /// </summary>
    public IFragmentSlots Slots { get; }

    public override void OnCreated()
    {
        // Slots are filled explicitly: one type, two instances, different data.
        Slots.CreateFragment<BadgeViewModel>("Left", "left");
        Slots.CreateFragment<BadgeViewModel>("Right", "right");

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
