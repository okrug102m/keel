using System.Diagnostics;
using Example.Models;
using Example.Views;
using FragmentManager.Abstractions;
using FragmentManager.Attributes;
using FragmentManager.Shuriken;

namespace Example.ViewModels
{
    [View(typeof(TitleView))]
    public class TitleViewModel : ObservableViewModel
    {
        private readonly IMessengerService messenger;

        public TitleViewModel(IFragmentService fragmentService, IMessengerService messenger)
        {
            this.messenger = messenger;

            FragmentService = fragmentService;
            FragmentService.CreateFragment<TestViewModel>("First");

            messenger.Subscribe<TestData>(Update);
        }

        public IFragmentService FragmentService { get; }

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
}
