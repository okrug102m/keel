using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Keel.ApiParity.Tests;

/// <summary>
/// The two packages promise one API. This test reads the public surface of both source trees and fails when a
/// type or a member exists in one and not in the other, so "same API on both platforms" is checked instead of
/// assumed.
/// </summary>
/// <remarks>
/// <para>
/// Signatures are not compared: a control is a <c>Control</c> in Avalonia and a <c>UIElement</c> in WPF, and
/// that difference is the reason the platform packages exist. What is compared is presence — a type, a method,
/// a property by name — which is what actually drifts when a member is added to one package and forgotten in
/// the other.
/// </para>
/// <para>
/// Overrides are skipped: a <c>protected override OnKeyDown</c> exists because the platform base class demands
/// it, and the platform bases are different. Declarations that exist for one platform only are listed in
/// <see cref="PlatformOnly"/> with a reason, and a stale entry fails the test as well.
/// </para>
/// </remarks>
public class ApiParityTests
{
    private const string Wpf = "Keel.Wpf";
    private const string Avalonia = "Keel.Avalonia";

    /// <summary>
    /// Types and members that deliberately exist in one package only. A type entry covers all its members.
    /// </summary>
    private static readonly Dictionary<string, string> PlatformOnly = new(StringComparer.Ordinal)
    {
        ["T:Keel.Attributes.DependencyPropertyAttribute"] =
          "the WPF property generator writes [DependencyProperty]; the Avalonia one writes [StyledProperty] and [DirectProperty]",
        ["T:Keel.Attributes.StyledPropertyAttribute"] =
          "the Avalonia property generator attribute; WPF has no styled properties",
        ["T:Keel.Attributes.DirectPropertyAttribute"] =
          "the Avalonia property generator attribute; WPF has no direct properties",
        ["T:Keel.Behaviors.PasswordBoxBinding"] =
          "WPF cannot bind PasswordBox.Password; Avalonia binds it natively, so no behavior is needed there",
        ["M:Keel.Extensions.ServiceCollectionExtensions.AddKeelWpf"] =
          "the composition method of the package itself",
        ["M:Keel.Extensions.ServiceCollectionExtensions.AddKeelAvalonia"] =
          "the composition method of the package itself",
        ["M:Keel.Services.ViewModelTemplateSelector.Match"] =
          "the Avalonia selector implements IDataTemplate; the WPF one derives from DataTemplateSelector",
        ["M:Keel.Services.ViewModelTemplateSelector.Build"] =
          "the Avalonia selector implements IDataTemplate; the WPF one derives from DataTemplateSelector",
        ["T:Keel.Views.ViewDataTemplate"] =
          "the WPF namespace; Avalonia has Keel.ViewDataTemplate — unify in 4.0, moving a type is breaking",
        ["T:Keel.ViewDataTemplate"] =
          "the Avalonia namespace; WPF has Keel.Views.ViewDataTemplate — unify in 4.0, moving a type is breaking",
    };

    [Fact]
    public void PublicSurface_IsTheSameInBothPackages()
    {
        var root = FindRepositoryRoot();
        var wpf = Collect(Path.Combine(root, "src", Wpf));
        var avalonia = Collect(Path.Combine(root, "src", Avalonia));

        // A broken path would leave both sets empty and pass the comparison; the surfaces are much larger.
        Assert.True(
          wpf.Count > 100 && avalonia.Count > 100,
          $"The source trees were not read: {Wpf} has {wpf.Count} entries, {Avalonia} has {avalonia.Count}.");

        var missingInAvalonia = Missing(wpf, avalonia);
        var missingInWpf = Missing(avalonia, wpf);

        Assert.True(
          missingInAvalonia.Count == 0 && missingInWpf.Count == 0,
          Describe(missingInAvalonia, missingInWpf));
    }

    [Fact]
    public void PlatformOnly_HasNoStaleEntries()
    {
        var root = FindRepositoryRoot();
        var wpf = Collect(Path.Combine(root, "src", Wpf));
        var avalonia = Collect(Path.Combine(root, "src", Avalonia));

        var stale = PlatformOnly
          .Where(pair => wpf.Contains(pair.Key) == avalonia.Contains(pair.Key))
          .Select(pair => $"{pair.Key} — {pair.Value}")
          .ToArray();

        Assert.True(stale.Length == 0, "These entries are no longer one-sided:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
    }

    private static List<string> Missing(SortedSet<string> expected, SortedSet<string> actual)
    {
        return expected
          .Where(key => !actual.Contains(key) && !IsAllowed(key))
          .ToList();
    }

    /// <summary>
    /// A member is allowed when it is listed itself or when its type is: one entry then covers the type and
    /// every member of it.
    /// </summary>
    private static bool IsAllowed(string key)
    {
        if (PlatformOnly.ContainsKey(key))
        {
            return true;
        }

        var separator = key.LastIndexOf('.');

        return separator > 2 && PlatformOnly.ContainsKey("T:" + key[2..separator]);
    }

    private static string Describe(List<string> missingInAvalonia, List<string> missingInWpf)
    {
        var message = new System.Text.StringBuilder();
        message.AppendLine("The public surface of the two platform packages differs.");

        Append(message, $"{Avalonia} does not declare:", missingInAvalonia);
        Append(message, $"{Wpf} does not declare:", missingInWpf);

        message.AppendLine("Add the member to both packages, or list it in PlatformOnly with the reason.");

        return message.ToString();
    }

    private static void Append(System.Text.StringBuilder message, string title, List<string> keys)
    {
        if (keys.Count == 0)
        {
            return;
        }

        message.AppendLine();
        message.AppendLine(title);

        foreach (var key in keys)
        {
            message.Append("  ").AppendLine(key);
        }
    }

    private static SortedSet<string> Collect(string directory)
    {
        var api = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
        {
            if (IsBuildOutput(file))
            {
                continue;
            }

            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot();
            AddTypes(root, @namespace: null, container: null, api);
        }

        return api;
    }

    private static bool IsBuildOutput(string file)
    {
        var separator = Path.DirectorySeparatorChar.ToString();

        return file.Contains(separator + "obj" + separator, StringComparison.Ordinal)
          || file.Contains(separator + "bin" + separator, StringComparison.Ordinal);
    }

    private static void AddTypes(SyntaxNode node, string? @namespace, string? container, ISet<string> api)
    {
        foreach (var child in node.ChildNodes())
        {
            switch (child)
            {
                case BaseNamespaceDeclarationSyntax declaration:
                    AddTypes(declaration, Qualify(@namespace, declaration.Name.ToString()), container, api);
                    break;
                case TypeDeclarationSyntax type:
                    AddType(type, @namespace, container, api);
                    break;
                case EnumDeclarationSyntax @enum:
                    AddTypeDeclaration(@enum.Modifiers, @enum.Identifier, @namespace, container, api);
                    break;
                case DelegateDeclarationSyntax @delegate:
                    AddTypeDeclaration(@delegate.Modifiers, @delegate.Identifier, @namespace, container, api);
                    break;
            }
        }
    }

    private static void AddTypeDeclaration(
      SyntaxTokenList modifiers,
      SyntaxToken identifier,
      string? @namespace,
      string? container,
      ISet<string> api)
    {
        if (!IsVisible(modifiers))
        {
            return;
        }

        api.Add("T:" + Qualify(container ?? @namespace, identifier.ValueText));
    }

    private static void AddType(TypeDeclarationSyntax type, string? @namespace, string? container, ISet<string> api)
    {
        if (!IsVisible(type.Modifiers))
        {
            return;
        }

        var fullName = Qualify(container ?? @namespace, type.Identifier.ValueText);
        api.Add("T:" + fullName);

        foreach (var member in type.Members)
        {
            AddMember(member, fullName, api);
        }

        foreach (var nested in type.Members)
        {
            switch (nested)
            {
                case TypeDeclarationSyntax nestedType:
                    AddType(nestedType, @namespace, fullName, api);
                    break;
                case EnumDeclarationSyntax nestedEnum:
                    AddTypeDeclaration(nestedEnum.Modifiers, nestedEnum.Identifier, @namespace, fullName, api);
                    break;
                case DelegateDeclarationSyntax nestedDelegate:
                    AddTypeDeclaration(nestedDelegate.Modifiers, nestedDelegate.Identifier, @namespace, fullName, api);
                    break;
            }
        }
    }

    private static void AddMember(MemberDeclarationSyntax member, string owner, ISet<string> api)
    {
        // A protected override exists because the platform base class demands it; the bases are different.
        if (member.Modifiers.Any(SyntaxKind.OverrideKeyword) || !IsVisible(member.Modifiers))
        {
            return;
        }

        switch (member)
        {
            // Constructors are not compared: an implicit one is not in the source, and its parameters are
            // platform types anyway.
            case MethodDeclarationSyntax method:
                api.Add("M:" + owner + "." + method.Identifier.ValueText);
                break;
            case PropertyDeclarationSyntax property:
                api.Add("P:" + owner + "." + property.Identifier.ValueText);
                break;
            case EventDeclarationSyntax @event:
                api.Add("E:" + owner + "." + @event.Identifier.ValueText);
                break;
            case EventFieldDeclarationSyntax eventField:
                AddVariables("E:", owner, eventField.Declaration, api);
                break;
            case FieldDeclarationSyntax field:
                AddVariables("F:", owner, field.Declaration, api);
                break;
                // Nested types are collected by the caller, which knows the containing name.
        }
    }

    private static void AddVariables(string prefix, string owner, VariableDeclarationSyntax declaration, ISet<string> api)
    {
        foreach (var variable in declaration.Variables)
        {
            api.Add(prefix + owner + "." + variable.Identifier.ValueText);
        }
    }

    /// <summary>
    /// A declaration is part of the promise when it is visible outside the assembly: <c>public</c>, or
    /// <c>protected</c> and meant for an inheritor of the package type.
    /// </summary>
    private static bool IsVisible(SyntaxTokenList modifiers)
    {
        return modifiers.Any(SyntaxKind.PublicKeyword)
          || modifiers.Any(SyntaxKind.ProtectedKeyword);
    }

    private static string Qualify(string? prefix, string name)
    {
        return string.IsNullOrEmpty(prefix) ? name : prefix + "." + name;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Keel.sln")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"Keel.sln was not found above '{AppContext.BaseDirectory}'.");
    }
}
