using System.Globalization;
using System.Resources;
using Keel.Diagnostics;

namespace Keel.Localization;

/// <summary>
/// The text the framework itself shows to the user: validation messages the application did not supply.
/// </summary>
/// <remarks>
/// The key is the contract, the text is data: the neutral file is English and every other language is a satellite
/// assembly, so an untranslated culture falls back to English instead of failing. The culture comes from
/// <see cref="CultureInfo.CurrentUICulture"/>, which the application owns — the framework never sets it.
/// </remarks>
internal static class KeelResources
{
    /// <summary>A pair of members that must be equal; both are named in the message.</summary>
    private const string CompareWithKey = "Validation.CompareWith";

    /// <summary>A member a validator rejected without a message of its own.</summary>
    private const string FieldInvalidKey = "Validation.FieldInvalid";

    /// <summary>A view model the locator could not map to a view.</summary>
    private const string ViewMissingKey = "View.Missing";

    /// <summary>The fallback view of a control that has neither a type nor a data context yet.</summary>
    private const string ViewMissingAnyKey = "View.MissingAny";

    private static readonly ResourceManager Manager =
      new("Keel.Localization.KeelResources", typeof(KeelResources).Assembly);

    /// <summary>
    /// The message of a pair that does not match. The names of both members are part of it: a default from
    /// DataAnnotations would say "the field is invalid" and leave the user guessing which pair broke.
    /// </summary>
    internal static string CompareWith(string displayName, string otherProperty) =>
      Format(CompareWithKey, displayName, otherProperty);

    /// <summary>The message of a member the validators rejected without giving their own text.</summary>
    internal static string FieldInvalid(string propertyName) => Format(FieldInvalidKey, propertyName);

    /// <summary>The text of the fallback view: the type that has no view is part of it.</summary>
    internal static string ViewMissing(string viewModelType) => Format(ViewMissingKey, viewModelType);

    /// <summary>The text of a fallback view that does not know its type yet.</summary>
    internal static string ViewMissingAny() => Text(ViewMissingAnyKey);

    private static string Format(string key, object argument) =>
      string.Format(CultureInfo.CurrentCulture, Text(key), argument);

    private static string Format(string key, object argument0, object argument1) =>
      string.Format(CultureInfo.CurrentCulture, Text(key), argument0, argument1);

    private static string Text(string key) =>
      Manager.GetString(key, CultureInfo.CurrentUICulture)
      ?? throw new InvalidOperationException(
        string.Format(CultureInfo.InvariantCulture, ErrorMessages.ResourceMissing, key));
}
