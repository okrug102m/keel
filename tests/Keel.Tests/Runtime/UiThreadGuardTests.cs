
namespace Keel.Tests;

[Collection(KeelRuntimeSharedState.Name)]
public class UiThreadGuardTests
{
    [Fact]
    public void ReportsTheFirstViolationOfEachMember()
    {
        var reported = new List<Exception>();

        using var scope = RuntimeScope.With(unhandledError: reported.Add);
        var previous = UiThreadGuard.IsUiThread;
        var enabled = UiThreadGuard.Enabled;

        UiThreadGuard.IsUiThread = static () => false;
        UiThreadGuard.Enabled = true;
        UiThreadGuard.Reset();

        try
        {
            var model = new Probe();

            model.Value = 1;
            model.Value = 2;
            model.Other = "one";

            Assert.Equal(2, reported.Count);
            Assert.Contains(nameof(Probe.Value), reported[0].Message, StringComparison.Ordinal);
            Assert.Contains(nameof(Probe.Other), reported[1].Message, StringComparison.Ordinal);
        }
        finally
        {
            UiThreadGuard.Enabled = enabled;
            UiThreadGuard.IsUiThread = previous;
            UiThreadGuard.Reset();
        }
    }

    [Fact]
    public void StaysSilentOffTheUiThreadWhileDisabled()
    {
        var reported = new List<Exception>();

        using var scope = RuntimeScope.With(unhandledError: reported.Add);
        var previous = UiThreadGuard.IsUiThread;
        var enabled = UiThreadGuard.Enabled;

        UiThreadGuard.IsUiThread = static () => false;
        UiThreadGuard.Enabled = false;

        try
        {
            new Probe().Value = 1;

            Assert.Empty(reported);
        }
        finally
        {
            UiThreadGuard.Enabled = enabled;
            UiThreadGuard.IsUiThread = previous;
        }
    }

    [Fact]
    public void AThrowingReceiver_DoesNotEscapeTheGuard()
    {
        using var scope = RuntimeScope.With(unhandledError: _ => throw new InvalidOperationException("receiver"));
        var previous = UiThreadGuard.IsUiThread;
        var enabled = UiThreadGuard.Enabled;

        UiThreadGuard.IsUiThread = static () => false;
        UiThreadGuard.Enabled = true;
        UiThreadGuard.Reset();

        try
        {
            var exception = Record.Exception(() => new Probe().Value = 1);

            Assert.Null(exception);
        }
        finally
        {
            UiThreadGuard.Enabled = enabled;
            UiThreadGuard.IsUiThread = previous;
            UiThreadGuard.Reset();
        }
    }

    [Fact]
    public void StaysSilentOnTheUiThread()
    {
        var reported = new List<Exception>();

        using var scope = RuntimeScope.With(unhandledError: reported.Add);
        var previous = UiThreadGuard.IsUiThread;
        var enabled = UiThreadGuard.Enabled;

        UiThreadGuard.IsUiThread = static () => true;
        UiThreadGuard.Enabled = true;
        UiThreadGuard.Reset();

        try
        {
            new Probe().Value = 1;

            Assert.Empty(reported);
        }
        finally
        {
            UiThreadGuard.Enabled = enabled;
            UiThreadGuard.IsUiThread = previous;
            UiThreadGuard.Reset();
        }
    }

    private sealed class Probe : BindableBase
    {
        private int _value;
        private string? _other;

        public int Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }

        public string? Other
        {
            get => _other;
            set => SetProperty(ref _other, value);
        }
    }
}
