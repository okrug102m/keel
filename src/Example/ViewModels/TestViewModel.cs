using System;
using System.Threading;
using System.Threading.Tasks;
using Example.Models;
using Example.Views;
using FragmentManager.Abstractions;
using FragmentManager.Attributes;
using FragmentManager.Shuriken;
using Shuriken;

namespace Example.ViewModels
{
    [View(typeof(TestView))]
    public class TestViewModel : ObservableFragment
    {
        private readonly IMessengerService messenger;
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();

        public TestViewModel(IMessengerService messenger)
        {
            this.messenger = messenger;

            Data = new TestData();
            StartCommand = new Command(() => Data.IsActiv = true);
            StopCommand = new Command(() => Data.IsActiv = false);
        }

        [Observable]
        public TestData Data { get; private set; }

        public Command StartCommand { get; }

        public Command StopCommand { get; }

        public override void OnCreated()
        {
            _ = PublishProgressAsync(cancellation.Token);
        }

        public override void OnDestroy()
        {
            cancellation.Cancel();
            cancellation.Dispose();
            base.OnDestroy();
        }

        private async Task PublishProgressAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    if (Data.IsActiv)
                    {
                        Data.ProgressValue++;
                        Data.ProgressValueSecond += 1.3;
                        messenger.Publish(Data);
                    }

                    await Task.Delay(100, token);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
