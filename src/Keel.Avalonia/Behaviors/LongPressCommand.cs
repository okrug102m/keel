using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Keel.Tasks;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command after the pointer has been held down for <see cref="DelayProperty"/> milliseconds:
/// <c>keel:LongPressCommand.Command="{Binding Pin}" keel:LongPressCommand.Delay="600"</c>. Releasing the pointer
/// early cancels the command, so a normal click never triggers it.
/// </summary>
public static class LongPressCommand
{
    /// <summary>Command executed after the delay.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    /// <summary>How long the pointer must stay down, in milliseconds; 500 by default.</summary>
    public static readonly AttachedProperty<int> DelayProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, int>("Delay", 500);

    /// <summary>Parameter passed to the command; the data context of the control when not set.</summary>
    public static readonly AttachedProperty<object?> CommandParameterProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("CommandParameter");

    static LongPressCommand()
    {
        CommandProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        DelayProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(AvaloniaObject target) => target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(AvaloniaObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the delay.</summary>
    public static int GetDelay(AvaloniaObject target) => target.GetValue(DelayProperty);

    /// <summary>Sets the delay.</summary>
    public static void SetDelay(AvaloniaObject target, int value) => target.SetValue(DelayProperty, value);

    /// <summary>Reads the parameter.</summary>
    public static object? GetCommandParameter(AvaloniaObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the parameter.</summary>
    public static void SetCommandParameter(AvaloniaObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    private static void Rewire(Control control)
    {
        BehaviorSupport.Replace(control, typeof(LongPressCommand), () =>
        {
            if (GetCommand(control) is null)
            {
                return null;
            }

            CancellationTokenSource? pending = null;

            void cancel()
            {
                pending?.Cancel();
                pending?.Dispose();
                pending = null;
            }

            void pointerReleased(object? sender, PointerReleasedEventArgs args)
            {
                _ = sender;
                _ = args;

                cancel();
            }

            void captureLost(object? sender, PointerCaptureLostEventArgs args)
            {
                _ = sender;
                _ = args;

                cancel();
            }

            void pointerPressed(object? sender, PointerPressedEventArgs args)
            {
                _ = sender;

                pressAsync(args).FireAndForget();
            }

            async Task pressAsync(PointerPressedEventArgs args)
            {
                pending?.Cancel();

                using var source = new CancellationTokenSource();
                pending = source;

                try
                {
                    await Task.Delay(
                      TimeSpan.FromMilliseconds(Math.Max(GetDelay(control), 1)),
                      KeelRuntime.TimeProvider,
                      source.Token).ConfigureAwait(true);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                var command = GetCommand(control);
                var parameter = GetCommandParameter(control) ?? control.DataContext;

                if (command?.CanExecute(parameter) == true)
                {
                    command.Execute(parameter);
                    args.Handled = true;
                }

                if (ReferenceEquals(pending, source))
                {
                    pending = null;
                }
            }

            control.PointerPressed += pointerPressed;
            control.PointerReleased += pointerReleased;
            control.PointerCaptureLost += captureLost;

            return new ActionSubscription(() =>
            {
                control.PointerPressed -= pointerPressed;
                control.PointerReleased -= pointerReleased;
                control.PointerCaptureLost -= captureLost;
                cancel();
            });
        });
    }
}
