using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace AvaloniaApp.Controls;

/// <summary>
/// A snippet that reads like an editor: the line numbers in the gutter, one coloured run per token, and a
/// background that follows the theme of the application.
/// </summary>
/// <remarks>
/// The control keeps no copy of the text it draws: <see cref="Source"/> is a snippet, and every change of the
/// text, of the language or of the theme redraws it from scratch, which for a sample is cheaper than a diff.
/// </remarks>
public partial class CodeBlock : UserControl
{
    /// <summary>Registers the snippet the control draws.</summary>
    public static readonly StyledProperty<string?> SourceProperty =
      AvaloniaProperty.Register<CodeBlock, string?>(nameof(Source));

    /// <summary>Registers the language of the snippet.</summary>
    public static readonly StyledProperty<CodeSyntax> SyntaxProperty =
      AvaloniaProperty.Register<CodeBlock, CodeSyntax>(nameof(Syntax));

    // Brush keys follow the order of CodeTokenKind, so a token kind and its colour share one index.
    private static readonly string[] BrushKeys =
    [
        "CodeText", "CodeKeyword", "CodeType", "CodeString", "CodeNumber",
        "CodeComment", "CodeTag", "CodeAttribute", "CodeMarkup",
    ];

    /// <summary>Creates the control with an empty snippet.</summary>
    public CodeBlock()
    {
        InitializeComponent();

        ActualThemeVariantChanged += (_, _) => Render();
        Render();
    }

    /// <summary>Snippet the control draws; line breaks separate the lines.</summary>
    public string? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Language of the snippet: C# colours keywords, XAML colours tags.</summary>
    public CodeSyntax Syntax
    {
        get => GetValue(SyntaxProperty);
        set => SetValue(SyntaxProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SourceProperty || change.Property == SyntaxProperty)
        {
            Render();
        }
    }

    private void Render()
    {
        if (Body.Inlines is not { } inlines)
        {
            return;
        }

        var lines = CodeLexer.Tokenize(Source, Syntax);
        var brushes = CreateBrushes();

        inlines.Clear();

        for (var index = 0; index < lines.Count; index++)
        {
            if (index > 0)
            {
                inlines.Add(new LineBreak());
            }

            foreach (var token in lines[index])
            {
                inlines.Add(new Run { Text = token.Text, Foreground = brushes[(int)token.Kind] });
            }
        }

        Numbers.Text = string.Join("\n", Enumerable.Range(1, lines.Count));
    }

    private IBrush[] CreateBrushes()
    {
        var brushes = new IBrush[BrushKeys.Length];

        for (var index = 0; index < BrushKeys.Length; index++)
        {
            brushes[index] = this.TryFindResource(BrushKeys[index], ActualThemeVariant, out var value)
              && value is IBrush brush
                ? brush
                : Brushes.Gray;
        }

        return brushes;
    }
}
