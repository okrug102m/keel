using Keel.Attributes;
using Keel.Models;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// One topic of the code gallery: the name of the feature, the line that explains it and the snippet in the
/// languages the topic has.
/// </summary>
public partial class CodeSample : BindableBase
{
    private readonly Action<CodeSample> _select;

    /// <summary>Creates a topic.</summary>
    /// <param name="title">Name of the feature, as it is written in code.</param>
    /// <param name="description">One line about what the feature does.</param>
    /// <param name="csharp">Snippet in C#; <c>null</c> when the topic is markup only.</param>
    /// <param name="xaml">Snippet in XAML; <c>null</c> when the topic is code only.</param>
    /// <param name="select">Callback that makes this topic the open one.</param>
    public CodeSample(
      string title,
      string description,
      string? csharp,
      string? xaml,
      Action<CodeSample> select)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(select);

        if (csharp is null && xaml is null)
        {
            throw new ArgumentException("A topic needs a snippet in at least one language.", nameof(csharp));
        }

        Title = title;
        Description = description;
        CSharp = csharp;
        Xaml = xaml;
        _select = select;
    }

    /// <summary>Name of the feature, as it is written in code.</summary>
    public string Title { get; }

    /// <summary>One line about what the feature does.</summary>
    public string Description { get; }

    /// <summary>Snippet in C#, when the topic has one.</summary>
    public string? CSharp { get; }

    /// <summary>Snippet in XAML, when the topic has one.</summary>
    public string? Xaml { get; }

    /// <summary>Whether the topic has a C# form.</summary>
    public bool HasCSharp => CSharp is not null;

    /// <summary>Whether the topic has a markup form.</summary>
    public bool HasXaml => Xaml is not null;

    /// <summary>Whether this is the open topic; the list highlights it.</summary>
    [Observable]
    public partial bool IsActive { get; set; }

    [Command]
    private void Open() => _select(this);
}
