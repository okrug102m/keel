namespace Keel.Abstractions;

/// <summary>
/// Raised when the fragment stored under a key is created, replaced or removed.
/// </summary>
public sealed class FragmentKeyChangedEventArgs : EventArgs
{
    public FragmentKeyChangedEventArgs(string key, IFragment? fragment)
    {
        Key = key;
        Fragment = fragment;
    }

    /// <summary>
    /// Key whose content changed.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// New content, or <c>null</c> when the key was removed.
    /// </summary>
    public IFragment? Fragment { get; }
}
