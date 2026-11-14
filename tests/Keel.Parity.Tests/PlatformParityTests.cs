using System.Text.RegularExpressions;
using Xunit;

namespace Keel.Parity.Tests;

/// <summary>
/// The two platform packages must offer the same API: the same class names, the same attached properties and
/// the same accessors. The packages cannot reference each other (Avalonia and WPF do not load together), so the
/// comparison reads the sources instead: that catches a renaming or a forgotten property on either side.
/// </summary>
public partial class PlatformParityTests
{
    private static readonly string[] AvaloniaOnly = ["PasswordBoxBinding"];

    private static readonly string[] SharedTypes =
    [
        "ConfigurableApplication",
        "DataTemplatesBuilderExt",
        "ViewFactory",
        "WindowService",
        "DialogHost",
        "OverlayService",
        "OverlayDialogHost",
        "OverlayHost",
        "VisibleWhen",
        "CollapsedWhen",
        "FocusWhen",
        "KeyGesture",
        "UiDispatcher",
        "ViewModelTemplateSelector",
        "FallbackView",
        "WindowView",
        "ViewDataTemplate",
        "FragmentContent",
        "KeyContent",
        "TypeContent",
        "ConverterBase",
        "ConverterMarkupExtension",
        "BoolToVisibilityConverter",
        "NullToVisibilityConverter",
        "InverseBoolConverter",
        "NullToBoolConverter",
        "StringEmptyToBoolConverter",
        "EnumToBoolConverter",
        "CompareConverter",
        "ByteSizeConverter",
        "EventToCommand",
        "KeyBinding",
        "Focus",
        "SelectAllOnFocus",
        "ScrollToEnd",
        "ScrollToItem",
        "HorizontalScroll",
        "HorizontalScrollDirection",
        "HoldCommand",
        "DismissOnClick",
        "FocusTrigger",
        "EnterKeyCommand",
        "DoubleClickCommand",
        "LongPressCommand",
        "DropFilesCommand",
        "PasteFiles",
        "When",
        "DataTrigger",
        "MultiDataTrigger",
        "PropertyTrigger",
        "EventTrigger",
        "ConditionalStyle",
    ];

    [Theory]
    [InlineData("Keel.Avalonia")]
    [InlineData("Keel.Wpf")]
    public void BothPackagesExposeTheSameTypes(string package)
    {
        var types = Types(Path.Combine(RepositoryRoot(), "src", package))
          .Concat(Types(Path.Combine(RepositoryRoot(), "src", "Keel.Platform.Shared")))
          .ToHashSet(StringComparer.Ordinal);

        foreach (var expected in SharedTypes)
        {
            Assert.Contains(expected, types);
        }
    }

    [Fact]
    public void BehaviorsAndTriggersHaveTheSameAttachedProperties()
    {
        var avalonia = AttachedProperties(Path.Combine(RepositoryRoot(), "src", "Keel.Avalonia"));
        var wpf = AttachedProperties(Path.Combine(RepositoryRoot(), "src", "Keel.Wpf"));

        foreach (var type in avalonia.Keys)
        {
            Assert.True(wpf.ContainsKey(type), $"'{type}' exists in Avalonia but not in WPF.");
            Assert.True(
              avalonia[type] == wpf[type],
              $"'{type}' differs:{Environment.NewLine}  Avalonia: {avalonia[type]}{Environment.NewLine}  WPF     : {wpf[type]}");
        }

        foreach (var type in wpf.Keys.Except(avalonia.Keys))
        {
            Assert.Contains(type, AvaloniaOnly);
        }
    }

    [Fact]
    public void PlatformOnlyTypesAreDeclaredAsSuch()
    {
        var wpf = Types(Path.Combine(RepositoryRoot(), "src", "Keel.Wpf"))
          .Concat(Types(Path.Combine(RepositoryRoot(), "src", "Keel.Platform.Shared"))).ToHashSet(StringComparer.Ordinal);
        var avalonia = Types(Path.Combine(RepositoryRoot(), "src", "Keel.Avalonia"))
          .Concat(Types(Path.Combine(RepositoryRoot(), "src", "Keel.Platform.Shared"))).ToHashSet(StringComparer.Ordinal);

        Assert.Empty(avalonia.Except(wpf).Except([
            "AttachedPropertyAttribute",
            "DirectPropertyAttribute",
            "StyledPropertyAttribute",
            // Корень приложения и нативная поверхность: single view и нативные вьюхи есть только в Avalonia,
            // у WPF нет ни того, ни другого.
            "ApplicationRoot",
            "NativeSurface",
        ]));
        Assert.Empty(wpf.Except(avalonia).Except(["AttachedPropertyAttribute", "DependencyPropertyAttribute", "PasswordBoxBinding"]));
    }

    [Fact]
    public void ConfigurableApplicationExposesTheSameMembers()
    {
        var avalonia = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Keel.Avalonia", "ConfigurableApplication.cs"));
        var wpf = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Keel.Wpf", "ConfigurableApplication.cs"));

        // The lifecycle override differs by platform; the contract the applications use must not.
        foreach (var member in new[] { "AppContainer", "ViewModels", "ConfigureServices", "BuildContainer" })
        {
            Assert.Contains(member, avalonia);
            Assert.Contains(member, wpf);
        }
    }

    private static HashSet<string> Types(string root)
    {
        return Files(root)
          .SelectMany(path => TypeRegex().Matches(File.ReadAllText(path)).Select(match => match.Groups[1].Value))
          .ToHashSet(StringComparer.Ordinal);
    }

    private static Dictionary<string, string> AttachedProperties(string root)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);

        // Only the behaviors and triggers carry attached properties; the attribute types mention them in docs.
        foreach (var path in Files(root).Where(IsBehaviorOrTrigger))
        {
            var text = File.ReadAllText(path);
            var type = TypeRegex().Match(text);

            if (!type.Success)
            {
                continue;
            }

            var properties = AttachedRegex().Matches(text).Select(match => match.Groups[1].Value).OrderBy(name => name, StringComparer.Ordinal);
            var accessors = AccessorRegex().Matches(text)
              .Concat(SetterRegex().Matches(text))
              .Select(match => match.Groups[1].Value)
              .OrderBy(name => name, StringComparer.Ordinal);
            var shape = string.Join(", ", properties.Concat(accessors));

            if (shape.Length > 0)
            {
                result[type.Groups[1].Value] = shape;
            }
        }

        return result;
    }

    private static bool IsBehaviorOrTrigger(string path)
    {
        return path.Contains($"{Path.DirectorySeparatorChar}Behaviors{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
          || path.Contains($"{Path.DirectorySeparatorChar}Triggers{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }

    private static IEnumerable<string> Files(string root)
    {
        return Directory
          .EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
          .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Keel.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Keel.sln was not found above the test directory.");
    }

    [GeneratedRegex(@"public (?:sealed |static |abstract |partial )*(?:class|enum) (\w+)")]
    private static partial Regex TypeRegex();

    [GeneratedRegex(@"public (?:static )?[\w?<>,\. ]+ (Get\w+)\((?:AvaloniaObject|DependencyObject)")]
    private static partial Regex AccessorRegex();

    [GeneratedRegex(@"public static void (Set\w+)\((?:AvaloniaObject|DependencyObject)")]
    private static partial Regex SetterRegex();

    [GeneratedRegex(@"RegisterAttached[^(]*\(\s*""(\w+)""")]
    private static partial Regex AttachedRegex();
}
