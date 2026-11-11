using System.Diagnostics.CodeAnalysis;
using AvaloniaApp.Models;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Commands;
using Keel.Models;

namespace AvaloniaApp.ViewModels;

[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable",
    Justification = "The CancellationTokenSource is disposed in OnDestroy, which is a framework hook rather than IDisposable")]
[View(typeof(TestView))]
public partial class TestViewModel : Fragment
{
    private readonly IMessengerService _messenger;
    private readonly CancellationTokenSource _cancellation = new();

    public TestViewModel(IMessengerService messenger)
    {
        _messenger = messenger;

        Data = new TestData();
    }

    public TestData Data { get; }

    public override void OnCreated()
    {
        _ = PublishProgressAsync(_cancellation.Token);
    }

    public override void OnDestroy()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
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
                    _messenger.Publish(Data);
                }

                // The loop starts on the UI thread (OnCreated); keeping the context means the bound
                // properties are raised on the dispatcher, as both WPF and Avalonia expect.
                await Task.Delay(100, token).ConfigureAwait(true);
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
