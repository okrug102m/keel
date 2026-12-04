; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
KEEL001 | Keel.Generators | Error | The containing type must be partial
KEEL002 | Keel.Generators | Error | The property must be partial
KEEL003 | Keel.Generators | Error | The property must have a getter and a setter
KEEL004 | Keel.Generators | Error | The type does not derive from BindableBase
KEEL005 | Keel.Generators | Error | The observable field must be a private instance field
KEEL006 | Keel.Generators | Error | The generated property name is already used
KEEL007 | Keel.Generators | Error | The attribute needs a non-static class
KEEL008 | Keel.Generators | Error | The attribute cannot be used in a file-local type
KEEL009 | Keel.Generators | Error | An outer type must be partial
KEEL010 | Keel.Generators | Error | The command method takes too many parameters
KEEL011 | Keel.Generators | Error | The command method must return void, Task, Task<T>, ValueTask or ValueTask<T>
KEEL012 | Keel.Generators | Error | The CanExecute member must be a bool member with the same signature
KEEL013 | Keel.Generators | Error | [Command(RequiresValid)] needs a type that implements INotifyDataErrorInfo
KEEL014 | Keel.Generators | Error | [Overlay] needs a partial type
KEEL015 | Keel.Generators | Error | [MessageHandler] needs a partial type
KEEL016 | Keel.Generators | Error | A [MessageHandler] method takes one message and returns void or Task
KEEL017 | Keel.Generators | Error | An asynchronous [MessageHandler] cannot be weak
KEEL018 | Keel.Generators | Error | [Publishes] needs a type that derives from ManagedObject
KEEL019 | Keel.Generators | Error | The [Command] option belongs to an asynchronous command
KEEL020 | Keel.Generators | Error | The generated command name is already used
KEEL021 | Keel.Generators | Error | A partial property cannot have an initializer
KEEL022 | Keel.Generators | Error | An init-only setter cannot be generated
KEEL023 | Keel.Generators | Error | A validation attribute on an [Observable] field is ignored
KEEL030 | Keel.Generators | Error | [DependsOn] names a member that does not exist
KEEL031 | Keel.Generators | Error | [DependsOn] names no sources
KEEL032 | Keel.Generators | Error | [DependsOn] on a method requires [Command]
KEEL033 | Keel.Generators | Error | [Notifies] names a member that does not exist
KEEL034 | Keel.Generators | Error | [DependsOn] names a field that never raises a notification
KEEL035 | Keel.Generators | Error | [CompareWith] names a member that does not exist
KEEL040 | Keel.Generators | Error | The [DesignData] factory must be a static parameterless method of the type
KEEL050 | Keel.Generators | Error | [Route] text is used by two screens
KEEL051 | Keel.Generators | Error | [Route] needs a screen
KEEL052 | Keel.Generators | Error | [Dialog] text is used by two dialogs
KEEL053 | Keel.Generators | Error | [Dialog] needs a dialog view model
KEEL064 | Keel.Generators | Error | [View] key is used by two pairs
KEEL063 | Keel.Generators | Error | The module refers to an unknown key
KEEL066 | Keel.Generators | Error | The module refers to a key of the wrong role
KEEL070 | Keel.Generators | Error | [KeelModule] dependencies form a cycle
KEEL071 | Keel.Generators | Error | [KeelModule] depends on an unknown module
KEEL072 | Keel.Generators | Error | [KeelModule] name is used by two modules
KEEL073 | Keel.Generators | Error | [KeelModule] needs a type that implements IKeelModule
KEEL074 | Keel.Generators | Error | [KeelModule] needs a parameterless constructor
