using System.Diagnostics.CodeAnalysis;
using AvaloniaApp.Models;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Commands;
using Keel.Models;

namespace AvaloniaApp.ViewModels;

[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable",
    Justification = "CancellationTokenSource освобождается в OnDestroy — это хук каркаса, а не IDisposable")]
[View(typeof(TestView))]
public partial class TestViewModel : Fragment
{
    private readonly IMessengerService messenger;
    private readonly CancellationTokenSource cancellation = new CancellationTokenSource();

    public TestViewModel(IMessengerService messenger)
    {
        this.messenger = messenger;

        Data = new TestData();
    }

    public TestData Data { get; }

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
                if (Data.IsActive)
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

    [RelayCommand]
    private void Start() => Data.IsActive = true;

    [RelayCommand]
    private void Stop() => Data.IsActive = false;
}
