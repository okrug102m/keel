namespace Keel.Attributes;

/// <summary>
/// Binds a view model to the view used to render it.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public sealed class ViewAttribute : Attribute
{
    public ViewAttribute(Type viewType)
    {
        ViewType = viewType ?? throw new ArgumentNullException(nameof(viewType));
    }

    public Type ViewType { get; }

    /// <summary>
    /// Optional key that names this view model and view pair, for <c>KeyContent</c> and for
    /// <c>Screen("key")</c>/<c>Fragment("key")</c>. Without a key the pair is known by type only.
    /// </summary>
    public string? Key { get; set; }
}
