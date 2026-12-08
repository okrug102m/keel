using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Keel.Triggers;

/// <summary>
/// Applies the style on every event and takes it away after the duration, restarting the timer each time.
/// </summary>
internal sealed class StyleForwarder : IEventForwarder
{
    private readonly Control _control;
    private readonly Style _style;
    private DispatcherTimer? _timer;

    public StyleForwarder(Control control, Style style)
    {
        _control = control;
        _style = style;
    }

    public void Forward(object? sender, EventArgs args)
    {
        _ = sender;
        _ = args;

        TriggerSupport.Apply(_control, _style, active: true);

        // One timer per forwarder: an event that comes often must not allocate a timer per event.
        _timer ??= CreateTimer();

        var duration = TimeSpan.FromMilliseconds(Math.Max(EventTrigger.GetDuration(_control), 1));

        if (_timer.Interval != duration)
        {
            _timer.Interval = duration;
        }

        // Restarting is what keeps the style while the events keep coming.
        _timer.Stop();
        _timer.Start();
    }

    /// <summary>Stops the timer, so a detached trigger does not keep the control alive.</summary>
    public void Stop()
    {
        _timer?.Stop();
        _timer = null;
    }

    private DispatcherTimer CreateTimer()
    {
        var timer = new DispatcherTimer();
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            TriggerSupport.Apply(_control, _style, active: false);
        };

        return timer;
    }
}
