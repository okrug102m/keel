using Microsoft.CodeAnalysis;

namespace Keel.Generators;

/// <summary>
/// Diagnostics the generators report instead of emitting code that cannot compile.
/// </summary>
internal static class Diagnostics
{
    public static readonly DiagnosticDescriptor TypeMustBePartial = new(
        id: "KEEL001",
        title: "The containing type must be partial",
        messageFormat: "Type '{0}' must be partial: the generator adds the implementation of its [Observable] and [Command] members to it",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor PropertyMustBePartial = new(
        id: "KEEL002",
        title: "The property must be partial",
        messageFormat: "Property '{0}' must be declared as 'public partial T Name {{ get; set; }}' to receive an [Observable] implementation",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor PropertyNeedsGetAndSet = new(
        id: "KEEL003",
        title: "The property must have a getter and a setter",
        messageFormat: "Property '{0}' must declare both 'get' and 'set': an observable property needs a setter to raise the notification",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TypeHasNoSetProperty = new(
        id: "KEEL004",
        title: "The type does not derive from BindableBase",
        messageFormat: "Type '{0}' must derive from Keel.Models.BindableBase to use [Observable]",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor FieldMustBePrivateInstance = new(
        id: "KEEL005",
        title: "The observable field must be a private instance field",
        messageFormat: "'{0}' must be a private, mutable, instance field: [Observable] turns it into a property and keeps its initializer",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor FieldPropertyNameTaken = new(
        id: "KEEL006",
        title: "The generated property name is already used",
        messageFormat: "Field '{0}' would generate property '{1}', which already exists: rename the field or drop [Observable] from it",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CommandMustBeParameterless = new(
        id: "KEEL010",
        title: "The command method takes too many parameters",
        messageFormat: "Method '{0}' has parameters: [Command] supports no parameter or a single one, plus an optional CancellationToken",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CanExecuteMember = new(
        id: "KEEL012",
        title: "The CanExecute member must be a parameterless bool method or a bool property",
        messageFormat: "'{0}' is not a parameterless bool member: [Command(CanExecute = ...)] needs one",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CommandReturnType = new(
        id: "KEEL011",
        title: "The command method must return void, Task, Task<T> or a ValueTask",
        messageFormat: "Method '{0}' returns '{1}': [Command] supports 'void' and 'Task'",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor PartialPropertyHasInitializer = new(
        id: "KEEL021",
        title: "A partial property cannot have an initializer",
        messageFormat: "Partial property '{0}' cannot have an initializer: declare it as the field '[Observable] private <type> {1} = ...;', which generates property '{0}' and keeps the value",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnknownDependencySource = new(
        id: "KEEL030",
        title: "[DependsOn] names a member that does not exist",
        messageFormat: "'{0}' is not a property or a field of type '{1}': [DependsOn] takes the names of the members this one depends on",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DependencyListIsEmpty = new(
        id: "KEEL031",
        title: "[DependsOn] names no sources",
        messageFormat: "[DependsOn] on '{0}' lists no sources: name at least one member, or drop the attribute",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DependencyTargetIsNotACommand = new(
        id: "KEEL032",
        title: "[DependsOn] on a method requires [Command]",
        messageFormat: "Method '{0}' has [DependsOn] but no [Command]: a dependent method is the command it generates, so mark it as a command",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnknownNotifiesTarget = new(
        id: "KEEL033",
        title: "[Notifies] names a member that does not exist",
        messageFormat: "'{0}' is not a property of type '{1}' and not a command generated by [Command]: [Notifies] takes the name of the member to notify",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DependencySourceIsNotObservable = new(
        id: "KEEL034",
        title: "[DependsOn] names a field that never raises a notification",
        messageFormat: "'{0}' is a plain field of type '{1}': nothing raises a change for it, so a member that depends on it never updates — mark the field with [Observable] or depend on the generated property",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DesignFactoryIsInvalid = new(
        id: "KEEL040",
        title: "The [DesignData] factory must be a static parameterless method of the type",
        messageFormat: "'{0}' is not a static parameterless method of '{1}' that returns '{1}': [DesignData] needs such a factory to build the sample",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
