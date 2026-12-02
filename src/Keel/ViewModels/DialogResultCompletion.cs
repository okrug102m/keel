namespace Keel.ViewModels;

/// <summary>
/// Internal hook of a dialog that carries a result: the host can end the task when the dialog is closed
/// without one, so a caller awaiting the result does not wait forever.
/// </summary>
internal interface IDialogResultCompletion
{
    void CompleteWithoutResult();
}

/// <summary>
/// Completes the result task of a known dialog view model when its host closed without one. A custom
/// <see cref="IDialogResultSource"/> that is not a <see cref="DialogViewModel{TResult}"/> owns its task.
/// </summary>
internal static class DialogResultCompletion
{
    public static void Complete(object viewModel)
    {
        if (viewModel is IDialogResultCompletion completion)
        {
            completion.CompleteWithoutResult();
        }
    }
}
