using Keel.Abstractions;

namespace Keel.Testing;

/// <summary>
/// <see cref="IDialogHost"/> without a window: the test answers the dialog itself, either through a delegate
/// or synchronously when it constructs the host.
/// </summary>
public sealed class DelegateDialogHost : IDialogHost
{
    private readonly Func<object, CancellationToken, Task> _answer;

    /// <summary>
    /// Creates a host that calls <paramref name="answer"/> with the dialog view model.
    /// </summary>
    public DelegateDialogHost(Func<object, CancellationToken, Task> answer)
    {
        ArgumentNullException.ThrowIfNull(answer);

        _answer = answer;
    }

    /// <summary>
    /// Creates a host that answers every dialog with <paramref name="dialog"/> and closes it.
    /// </summary>
    public static DelegateDialogHost Answering(object dialog)
    {
        return new DelegateDialogHost((_, _) =>
        {
            _ = dialog;
            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// Last dialog passed to <see cref="ShowAsync"/>.
    /// </summary>
    public object? Shown { get; private set; }

    /// <inheritdoc />
    public Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dialog);

        Shown = dialog;

        return _answer(dialog, cancellationToken);
    }
}
