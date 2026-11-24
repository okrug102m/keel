using System.Buffers;
using System.Reflection;

namespace Keel.Runtime;

/// <summary>
/// The name of the application that prefixes every folder Keel creates, and the rules such a name follows.
/// </summary>
internal static class ApplicationNameRules
{
    /// <summary>Name used when the entry assembly has none, which is normal for a test host or a container.</summary>
    internal const string Fallback = "Keel";

    // The union of the Windows and the Unix rules: a name chosen on one system has to open on the other.
    private static readonly SearchValues<char> InvalidChars = SearchValues.Create("<>:\"/\\|?*");

    internal static string Resolve(Assembly? assembly)
    {
        var name = assembly?.GetName().Name;

        return string.IsNullOrWhiteSpace(name) ? Fallback : name;
    }

    internal static string ResolveEntryAssembly() => Resolve(Assembly.GetEntryAssembly());

    internal static string? Validate(string? name, string paramName)
    {
        if (name is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(name) || !string.Equals(name, name.Trim(), StringComparison.Ordinal))
        {
            throw new ArgumentException(
              "The application name must not be empty or surrounded by whitespace.",
              paramName);
        }

        if (name is "." or "..")
        {
            throw new ArgumentException("The application name cannot be \".\" or \"..\".", paramName);
        }

        if (name.AsSpan().IndexOfAny(InvalidChars) >= 0 || name.Any(char.IsControl))
        {
            throw new ArgumentException(
              $"The application name \"{name}\" contains a path separator or a character that a folder name cannot contain.",
              paramName);
        }

        return name;
    }
}
