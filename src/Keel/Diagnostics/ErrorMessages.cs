using System.Text;

namespace Keel.Diagnostics;

/// <summary>
/// Texts of the exceptions the framework throws. They address the developer reading a stack trace, not the user,
/// so they stay English and out of the resources: a translated exception message is harder to search for and
/// makes the failure depend on the culture of whoever hit it.
/// </summary>
/// <remarks>
/// The texts are constants rather than literals at the call sites (CS-413): the same failure is raised from more
/// than one place, and one file now lists every message the framework can produce. A message with holes is a
/// parsed <see cref="CompositeFormat"/>, because a failure inside a loop would otherwise parse the same template
/// again on every round (CA1863).
/// </remarks>
internal static class ErrorMessages
{
    /// <summary>Handlers of a published message failed; the failures are the inner exceptions.</summary>
    internal const string HandlersFailed = "One or more message handlers failed.";

    /// <summary>A synchronous delivery reached a subscription that only has an asynchronous handler.</summary>
    internal const string AsyncSubscriptionNeedsInvokeAsync =
      "An asynchronous subscription is delivered through InvokeAsync.";

    /// <summary>A fragment key is required.</summary>
    internal const string FragmentKeyEmpty = "A fragment key must not be empty.";

    /// <summary>Back was called on the first screen of the history.</summary>
    internal const string NoPreviousScreen = "There is no previous screen in the navigation history.";

    /// <summary>Disposables of a bag failed; the failures are the inner exceptions.</summary>
    internal const string DisposablesFailed = "One or more disposables failed.";

    /// <summary>The resource is missing; <c>{0}</c> is its key.</summary>
    internal static readonly CompositeFormat ResourceMissing =
      CompositeFormat.Parse("The resource '{0}' is missing.");

    /// <summary>The fragment does not exist yet; <c>{0}</c> is its type, <c>{1}</c> the factory to call.</summary>
    internal static readonly CompositeFormat FragmentNotCreated =
      CompositeFormat.Parse("Fragment '{0}' has not been created yet. Use {1}<T>().");

    /// <summary>The fragment is not cached; <c>{0}</c> is its type, <c>{1}</c> the key.</summary>
    internal static readonly CompositeFormat FragmentNotCached =
      CompositeFormat.Parse("Fragment '{0}' is not cached under key '{1}'.");

    /// <summary>The container resolved something else; <c>{0}</c> is the type, <c>{1}</c> the required one.</summary>
    internal static readonly CompositeFormat NotAFragment =
      CompositeFormat.Parse("The resolved instance of '{0}' is not an {1}.");

    /// <summary>The type cannot be a fragment; <c>{0}</c> is the type, <c>{1}</c> the required interface.</summary>
    internal static readonly CompositeFormat NotAFragmentType =
      CompositeFormat.Parse("Type '{0}' does not implement {1}.");

    /// <summary>The command argument has another type; <c>{0}</c> is the expected one.</summary>
    internal static readonly CompositeFormat WrongCommandParameter =
      CompositeFormat.Parse("Command parameter must be of type {0}.");

    /// <summary>The collection already holds the key; <c>{0}</c> is the key.</summary>
    internal static readonly CompositeFormat DuplicateKey =
      CompositeFormat.Parse("An item with the key '{0}' has already been added.");
}
