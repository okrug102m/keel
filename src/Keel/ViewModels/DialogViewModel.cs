
namespace Keel.ViewModels;

/// <summary>
/// Base for a dialog: <c>IDialogService</c> shows it, the dialog closes itself through
/// <c>Close</c> and the caller gets the typed result.
/// </summary>
/// <typeparam name="TResult">Type the caller receives; <c>null</c> means cancelled.</typeparam>
public abstract class DialogViewModel<TResult> : ViewModel, IDialogResultSource, IDialogResultSource<TResult>, IDialogResultCompletion
{
    private readonly TaskCompletionSource<TResult?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task<object?>? _boxedResult;

    /// <summary>
    /// Completes when the dialog closes; the value is <c>null</c> when it was cancelled.
    /// </summary>
    public Task<TResult?> Result => _result.Task;

    Task IDialogResultSource.Result => Result;

    Task<object?> IDialogResultSource.BoxedResult => _boxedResult ??= BoxAsync(Result);

    /// <summary>
    /// Closes the dialog with <paramref name="result"/>; the first call wins.
    /// </summary>
    protected void Close(TResult? result) => _result.TrySetResult(result);

    /// <summary>
    /// Closes the dialog without a result.
    /// </summary>
    protected void Cancel() => _result.TrySetResult(default);

    void IDialogResultCompletion.CompleteWithoutResult() => _result.TrySetResult(default);

    private static async Task<object?> BoxAsync(Task<TResult?> result) => await result.ConfigureAwait(false);
}
