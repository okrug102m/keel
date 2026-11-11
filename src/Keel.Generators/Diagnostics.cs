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
        messageFormat: "Type '{0}' must be partial: the generator adds the implementation of its [Observable] and [RelayCommand] members to it",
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
        messageFormat: "Method '{0}' has parameters: [RelayCommand] supports no parameter or a single one, plus an optional CancellationToken",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CanExecuteMember = new(
        id: "KEEL012",
        title: "The CanExecute member must be a parameterless bool method or a bool property",
        messageFormat: "'{0}' is not a parameterless bool member: [RelayCommand(CanExecute = ...)] needs one",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CommandReturnType = new(
        id: "KEEL011",
        title: "The command method must return void, Task, Task<T> or a ValueTask",
        messageFormat: "Method '{0}' returns '{1}': [RelayCommand] supports 'void' and 'Task'",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
