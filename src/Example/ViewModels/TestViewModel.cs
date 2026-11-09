using System;
using System.Threading;
using System.Threading.Tasks;
using Example.Models;
using Example.Views;
using FragmentManager.Abstractions;
using FragmentManager.Attributes;
using FragmentManager.Commands;
using FragmentManager.Models;

namespace Example.ViewModels
{
    [View(typeof(TestView))]
    public class TestViewModel : Fragment
    {
        private readonly IMessengerService messenger;
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();

        public TestViewModel(IMessengerService messenger)
        {
            this.messenger = messenger;

            Data = new TestData();
            StartCommand = new RelayCommand(() => Data.IsActiv = true);
            StopCommand = new RelayCommand(() => Data.IsActiv = false);
        }

        public TestData Data { get; }

        public RelayCommand StartCommand { get; }

        public RelayCommand StopCommand { get; }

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

                    await Task.Delay(100, token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
