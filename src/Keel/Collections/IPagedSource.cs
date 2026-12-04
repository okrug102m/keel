using System.Collections;
using System.ComponentModel;

namespace Keel.Collections;

/// <summary>
/// Non-generic surface of <see cref="PagedSource{T}"/> for a view: a control can bind the rows and ask for
/// the next page without knowing the row type.
/// </summary>
/// <remarks>
/// The interface is read-only for the view except for <see cref="LoadMoreAsync"/> and
/// <see cref="RefreshAsync"/>. The source owns the loading state and the collection; a control only reflects
/// them. <see cref="Items"/> is the collection a list binds to, and <see cref="HasLoaded"/> tells "the first
/// page arrived" from "nothing was requested yet", which is what an empty state needs.
/// </remarks>
public interface IPagedSource : INotifyPropertyChanged
{
    /// <summary>Rows loaded so far: what a view binds to.</summary>
    IEnumerable Items { get; }

    /// <summary>Rows asked for at a time.</summary>
    int PageSize { get; }

    /// <summary>Whether the source may have another page.</summary>
    bool HasMore { get; }

    /// <summary>Whether a page is being loaded right now.</summary>
    bool IsLoading { get; }

    /// <summary>Whether at least one page has arrived, including an empty first page.</summary>
    bool HasLoaded { get; }

    /// <summary>Asks for the next page and adds the rows that are new.</summary>
    /// <param name="cancellationToken">Cancels the call; the rows of a cancelled page are not added.</param>
    /// <returns><c>true</c> when the page added at least one row.</returns>
    Task<bool> LoadMoreAsync(CancellationToken cancellationToken = default);

    /// <summary>Empties the collection and loads the first page again.</summary>
    /// <param name="cancellationToken">Cancels the call; the rows of a cancelled page are not added.</param>
    /// <returns><c>true</c> when the first page added at least one row.</returns>
    Task<bool> RefreshAsync(CancellationToken cancellationToken = default);
}
