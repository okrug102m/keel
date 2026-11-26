namespace Keel.Models.Overlays;

/// <summary>
/// The single order of the overlay layers: a layer marked <see cref="OverlayOptions.TopMost"/> stays above every
/// layer opened after it, and the rest follow the order they were opened in.
/// </summary>
/// <remarks>
/// The service that owns the stack, the host that draws it and the test double all place their layers with this
/// rule, so the system back button, Escape and the drawing never pick a different layer.
/// </remarks>
internal static class OverlayStack
{
    /// <summary>
    /// Index a new layer takes: above every layer that is open, but under the top-most ones.
    /// </summary>
    /// <param name="layers">Layers that are open, bottom to top.</param>
    /// <param name="topMost">Reads the flag of a layer.</param>
    /// <param name="isTopMost">Whether the layer being placed stays above the ones opened after it.</param>
    /// <returns>Position the layer belongs to.</returns>
    public static int InsertIndex<T>(IReadOnlyList<T> layers, Func<T, bool> topMost, bool isTopMost)
    {
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentNullException.ThrowIfNull(topMost);

        if (isTopMost)
        {
            return layers.Count;
        }

        for (var index = layers.Count - 1; index >= 0; index--)
        {
            if (!topMost(layers[index]))
            {
                return index + 1;
            }
        }

        return 0;
    }

    /// <summary>
    /// Adds a layer that has just been opened: above the layers that are already there, under the top-most ones.
    /// </summary>
    /// <param name="layers">Layers that are open, bottom to top.</param>
    /// <param name="layer">Layer being opened.</param>
    /// <param name="topMost">Reads the flag of a layer.</param>
    public static void Add<T>(List<T> layers, T layer, Func<T, bool> topMost)
    {
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentNullException.ThrowIfNull(topMost);

        layers.Insert(InsertIndex(layers, topMost, topMost(layer)), layer);
    }

    /// <summary>
    /// Puts <paramref name="layer"/> back where its current options say it belongs once its
    /// <see cref="OverlayOptions.TopMost"/> changed. A layer whose flag stayed as it was keeps the place it was
    /// opened in: an update must not reshuffle the stack.
    /// </summary>
    /// <param name="layers">Layers that are open, bottom to top.</param>
    /// <param name="layer">Layer to place again.</param>
    /// <param name="topMost">Reads the flag of a layer.</param>
    /// <param name="wasTopMost">Whether the layer stayed above the ones opened after it before the update.</param>
    public static void Place<T>(List<T> layers, T layer, Func<T, bool> topMost, bool wasTopMost)
    {
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentNullException.ThrowIfNull(topMost);

        var index = layers.IndexOf(layer);

        if (index < 0 || topMost(layer) == wasTopMost)
        {
            return;
        }

        layers.RemoveAt(index);

        // A layer that stops staying on top goes under the top-most ones; one that starts staying on top goes
        // above everything that is open.
        layers.Insert(topMost(layer) ? layers.Count : TopMostStart(layers, topMost), layer);
    }

    /// <summary>
    /// Index of the first layer marked <see cref="OverlayOptions.TopMost"/>, which is the end of the stack when
    /// none is marked.
    /// </summary>
    private static int TopMostStart<T>(List<T> layers, Func<T, bool> topMost)
    {
        for (var index = 0; index < layers.Count; index++)
        {
            if (topMost(layers[index]))
            {
                return index;
            }
        }

        return layers.Count;
    }
}
