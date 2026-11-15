using AvaloniaApp.Code;
using AvaloniaApp.Controls;
using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.Collections;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Code gallery: one topic at a time, in C# or in XAML, with the same colouring an editor would give it. The
/// snippets are the features of the neighbouring sections, so the gallery is a map of the demo as well.
/// </summary>
[View(typeof(CodeView))]
[Route("code")]
public partial class CodeViewModel : ViewModel
{
    /// <summary>Creates the gallery with the first topic open.</summary>
    public CodeViewModel()
    {
        Samples =
        [
            new("[Command]", Strings.Get("L0030"), Snippets.Commands, null, Select),
            new("[Observable] / [DependsOn]", Strings.Get("L0357"), Snippets.Properties, null, Select),
            new("Field", Strings.Get("L0024"), Snippets.FormModel, Snippets.FormMarkup, Select),
            new("PagedSource", Strings.Get("L0018"), Snippets.Paging, null, Select),
            new("[Overlay]", Strings.Get("L0017"), Snippets.Overlay, null, Select),
            new("MasterDetail", Strings.Get("L0014"), null, Snippets.MasterDetail, Select),
            new("ResponsiveContent", Strings.Get("L0006"), null, Snippets.Responsive, Select),
            new("INavigationGuard", Strings.Get("L0012"), Snippets.Guard, null, Select),
            new("[MessageHandler]", Strings.Get("L0020"), Snippets.Messaging, null, Select),
            new("[Route]", Strings.Get("L0359"), Snippets.Routing, null, Select),
            new("ApplicationRoot", Strings.Get("L0358"), null, Snippets.Root, Select),
        ];

        Selected = Samples[0];
        Selected.IsActive = true;
    }

    /// <summary>Topics of the gallery, in the order of the rail.</summary>
    public ObservableRangeCollection<CodeSample> Samples { get; }

    /// <summary>Open topic; its snippets are what the panel on the right shows.</summary>
    [Observable]
    public partial CodeSample? Selected { get; set; }

    /// <summary>Whether the panel shows the markup form; a topic without one keeps the C# form.</summary>
    [Observable]
    public partial bool ShowXaml { get; set; }

    /// <summary>Snippet of the open topic in the form the switch picked.</summary>
    [DependsOn(nameof(Selected), nameof(ShowXaml))]
    public string? Source => ShowXaml
      ? Selected?.Xaml ?? Selected?.CSharp
      : Selected?.CSharp ?? Selected?.Xaml;

    /// <summary>Language the snippet is written in; the control colours it accordingly.</summary>
    [DependsOn(nameof(Selected), nameof(ShowXaml))]
    public CodeSyntax Syntax =>
      ShowXaml && Selected?.Xaml is not null ? CodeSyntax.Xaml : CodeSyntax.CSharp;

    /// <summary>Whether the open topic has a C# form, so the switch can offer it.</summary>
    [DependsOn(nameof(Selected))]
    public bool HasCSharp => Selected?.HasCSharp == true;

    /// <summary>Whether the open topic has a markup form, so the switch can offer it.</summary>
    [DependsOn(nameof(Selected))]
    public bool HasXaml => Selected?.HasXaml == true;

    [Command]
    private void UseCSharp() => ShowXaml = false;

    [Command]
    private void UseXaml()
    {
        if (HasXaml)
        {
            ShowXaml = true;
        }
    }

    private void Select(CodeSample sample)
    {
        if (Selected is { } previous)
        {
            previous.IsActive = false;
        }

        sample.IsActive = true;
        Selected = sample;
        ShowXaml = !sample.HasCSharp;
    }
}
