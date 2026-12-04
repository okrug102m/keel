using Microsoft.CodeAnalysis;

namespace Keel.Generators.Infrastructure;

/// <summary>
/// Diagnostics the generators report instead of emitting code that cannot compile.
/// </summary>
internal static class Diagnostics
{
    public static readonly DiagnosticDescriptor UnsupportedOwner = new(
        id: "KEEL007",
        title: "The attribute needs a non-static class",
        messageFormat: "Type '{0}' must be a non-static, non-file-local class: the generator adds instance members to a partial class",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor FileLocalOwner = new(
        id: "KEEL008",
        title: "The attribute cannot be used in a file-local type",
        messageFormat: "Type '{0}' is file-local: the generated partial is another type, so the members would not compile",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ContainingTypeMustBePartial = new(
        id: "KEEL009",
        title: "An outer type must be partial",
        messageFormat: "Outer type '{0}' must be partial: the generator emits it as part of the declaration chain",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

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
        messageFormat: "Type '{0}' must derive from Keel.Models.Common.BindableBase to use [Observable]",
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
        title: "The command method must return void, Task, Task<T>, ValueTask or ValueTask<T>",
        messageFormat: "Method '{0}' returns '{1}': [Command] supports 'void', 'Task', 'Task<T>', 'ValueTask' and 'ValueTask<T>'",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CommandOptionNeedsAsync = new(
        id: "KEEL019",
        title: "The [Command] option belongs to an asynchronous command",
        messageFormat: "[Command({0} = true)] on '{1}' needs a method returning Task or ValueTask: the option controls an asynchronous command",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor CommandNameTaken = new(
        id: "KEEL020",
        title: "The generated command name is already used",
        messageFormat: "The command '{0}' for method '{1}' collides with another member or command: rename the method",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InitSetterNotSupported = new(
        id: "KEEL022",
        title: "An init-only setter cannot be generated",
        messageFormat: "Property '{0}' has an init setter: an [Observable] property needs a settable 'set'",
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

    public static readonly DiagnosticDescriptor ValidationAttributeOnField = new(
        id: "KEEL023",
        title: "A validation attribute on an [Observable] field is ignored",
        messageFormat: "Field '{0}' carries a validation attribute, but validation runs on the generated property: move the attribute to a partial property instead, which produces '{1}'",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnknownCompareTarget = new(
        id: "KEEL035",
        title: "[CompareWith] names a member that does not exist",
        messageFormat: "'{0}' is not a property or a field of type '{1}': [CompareWith] takes the name of another property to compare with",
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

    public static readonly DiagnosticDescriptor RequiresValidNeedsValidation = new(
        id: "KEEL013",
        title: "[Command(RequiresValid)] needs a validating type",
        messageFormat: "'{0}' has [Command(RequiresValid = true)] but type '{1}' does not implement INotifyDataErrorInfo: derive from ValidatableBase or drop the flag",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor OverlayTypeMustBePartial = new(
        id: "KEEL014",
        title: "[Overlay] needs a partial type",
        messageFormat: "Type '{0}' must be partial: the generator adds the options of its [Overlay] attribute to it",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor HandlerTypeMustBePartial = new(
        id: "KEEL015",
        title: "[MessageHandler] needs a partial type",
        messageFormat: "Type '{0}' must be partial: the generator adds the subscriptions of its [MessageHandler] methods to it",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor HandlerSignature = new(
        id: "KEEL016",
        title: "A [MessageHandler] method takes one message and returns void or Task",
        messageFormat: "'{0}' must take exactly one message parameter, optionally followed by CancellationToken, and return void or Task",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor AsyncHandlerCannotBeWeak = new(
        id: "KEEL017",
        title: "An asynchronous [MessageHandler] cannot be weak",
        messageFormat: "'{0}' returns a task, so it cannot be held weakly: drop Weak = true, the subscription is released with the screen",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RouteIsRepeated = new(
        id: "KEEL050",
        title: "[Route] text is used by two screens",
        messageFormat: "Route '{0}' is already declared by '{1}': a route names one screen",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor RouteIsNotAScreen = new(
        id: "KEEL051",
        title: "[Route] needs a screen",
        messageFormat: "[Route(\"{0}\")] is on '{1}', which does not implement IViewModel: a route navigates to a screen",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DialogRouteIsRepeated = new(
        id: "KEEL052",
        title: "[Dialog] text is used by two dialogs",
        messageFormat: "Dialog route '{0}' is already declared by '{1}': a route names one dialog",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DialogIsNotADialog = new(
        id: "KEEL053",
        title: "[Dialog] needs a dialog view model",
        messageFormat: "[Dialog(\"{0}\")] is on '{1}', which does not implement IDialogResultSource<TResult>: a dialog carries its result",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ViewKeyIsRepeated = new(
        id: "KEEL064",
        title: "[View] key is used by two pairs",
        messageFormat: "View key '{0}' is already declared by '{1}': a key names one view model and view pair",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ModuleKeyIsMissing = new(
        id: "KEEL063",
        title: "The module refers to an unknown key",
        messageFormat: "Module key '{0}' is not declared: add [View(..., Key = \"{0}\")]",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ModuleKeyHasWrongRole = new(
        id: "KEEL066",
        title: "The module refers to a key of the wrong role",
        messageFormat: "Module key '{0}' names '{1}', which is not a {2}",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ModuleNameIsRepeated = new(
        id: "KEEL072",
        title: "[KeelModule] name is used by two modules",
        messageFormat: "Module name '{0}' is already declared by '{1}': a module name is unique",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ModuleDependencyMissing = new(
        id: "KEEL071",
        title: "[KeelModule] depends on an unknown module",
        messageFormat: "Module '{0}' depends on '{1}', which is not declared in this assembly",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ModuleDependencyCycle = new(
        id: "KEEL070",
        title: "[KeelModule] dependencies form a cycle",
        messageFormat: "Module '{0}' is part of a dependency cycle: {1}",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ModuleIsNotAModule = new(
        id: "KEEL073",
        title: "[KeelModule] needs a type that implements IKeelModule",
        messageFormat: "Module '{0}' is declared on '{1}', which does not implement IKeelModule",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ModuleNeedsParameterlessConstructor = new(
        id: "KEEL074",
        title: "[KeelModule] needs a parameterless constructor",
        messageFormat: "Module '{0}' must have a public parameterless constructor: AddKeelModule creates it without reflection",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor PublishesNeedsManagedObject = new(
        id: "KEEL018",
        title: "[Publishes] needs a managed object",
        messageFormat: "'{0}' has [Publishes] but type '{1}' does not derive from ManagedObject: the generated command takes the channel from the scope the object was created from",
        category: "Keel.Generators",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
