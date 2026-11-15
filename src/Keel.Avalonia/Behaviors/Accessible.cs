using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Keel.Abstractions;

namespace Keel.Behaviors;

/// <summary>
/// Names a control for a screen reader: a fixed text with <c>keel:Accessible.Name="Open"</c>, or the member of
/// the data context with <c>keel:Accessible.Member="Number"</c> when the view model implements
/// <see cref="IAccessibleNames"/>.
/// </summary>
/// <remarks>
/// <para>
/// The member form is what makes <c>[Accessible]</c> reach a control that has no caption of its own: the text
/// lives in the view model once, and a button, an input and the row that holds them announce the same words.
/// The name is applied again when the data context changes, so a recycled row or a new screen announces the
/// member of the model it now shows.
/// </para>
/// <para>
/// <c>keel:Accessible.Help</c> becomes the help text and <c>keel:Accessible.Required</c> marks the control as
/// mandatory for the reader.
/// </para>
/// </remarks>
public static class Accessible
{
    /// <summary>Text a screen reader announces; wins over <see cref="MemberProperty"/>.</summary>
    public static readonly AttachedProperty<string?> NameProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, string?>("Name");

    /// <summary>Member of the data context that names the control.</summary>
    public static readonly AttachedProperty<string?> MemberProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, string?>("Member");

    /// <summary>Text a screen reader announces after the name.</summary>
    public static readonly AttachedProperty<string?> HelpProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, string?>("Help");

    /// <summary>Whether the reader announces the control as mandatory.</summary>
    public static readonly AttachedProperty<bool> RequiredProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("Required");

    static Accessible()
    {
        NameProperty.Changed.AddClassHandler<Control>((control, _) => Apply(control));
        MemberProperty.Changed.AddClassHandler<Control>((control, _) => Apply(control));
        HelpProperty.Changed.AddClassHandler<Control>((control, _) => Apply(control));
        RequiredProperty.Changed.AddClassHandler<Control>((control, _) => Apply(control));
    }

    /// <summary>Reads the announced text.</summary>
    public static string? GetName(AvaloniaObject target) => target.GetValue(NameProperty);

    /// <summary>Sets the announced text.</summary>
    public static void SetName(AvaloniaObject target, string? value) => target.SetValue(NameProperty, value);

    /// <summary>Reads the member that names the control.</summary>
    public static string? GetMember(AvaloniaObject target) => target.GetValue(MemberProperty);

    /// <summary>Sets the member that names the control.</summary>
    public static void SetMember(AvaloniaObject target, string? value) => target.SetValue(MemberProperty, value);

    /// <summary>Reads the announced help text.</summary>
    public static string? GetHelp(AvaloniaObject target) => target.GetValue(HelpProperty);

    /// <summary>Sets the announced help text.</summary>
    public static void SetHelp(AvaloniaObject target, string? value) => target.SetValue(HelpProperty, value);

    /// <summary>Reads whether the control is announced as mandatory.</summary>
    public static bool GetRequired(AvaloniaObject target) => target.GetValue(RequiredProperty);

    /// <summary>Sets whether the control is announced as mandatory.</summary>
    public static void SetRequired(AvaloniaObject target, bool value) => target.SetValue(RequiredProperty, value);

    private static void Apply(Control control)
    {
        AutomationProperties.SetName(control, GetName(control) ?? FromModel(control));
        AutomationProperties.SetHelpText(control, GetHelp(control));
        AutomationProperties.SetIsRequiredForForm(control, GetRequired(control));

        if (!string.IsNullOrEmpty(GetMember(control)))
        {
            BehaviorSupport.Replace(control, typeof(Accessible), () => Follow(control));
        }
    }

    private static string? FromModel(Control control)
    {
        return GetMember(control) is { Length: > 0 } member && control.DataContext is IAccessibleNames names
          ? names.NameFor(member)
          : null;
    }

    private static ActionSubscription Follow(Control control)
    {
        void onDataContextChanged(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;

            AutomationProperties.SetName(control, GetName(control) ?? FromModel(control));
        }

        control.DataContextChanged += onDataContextChanged;

        return new ActionSubscription(() => control.DataContextChanged -= onDataContextChanged);
    }
}
