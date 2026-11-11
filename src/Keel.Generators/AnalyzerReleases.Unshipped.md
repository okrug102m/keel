; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
KEEL001 | Keel.Generators | Error | The containing type must be partial
KEEL002 | Keel.Generators | Error | The property must be partial
KEEL003 | Keel.Generators | Error | The property must have a getter and a setter
KEEL004 | Keel.Generators | Error | The type does not derive from BindableBase
KEEL010 | Keel.Generators | Error | The command method must be parameterless
KEEL011 | Keel.Generators | Error | The command method must return void or Task
KEEL012 | Keel.Generators | Error | The CanExecute member must be a parameterless bool method or a bool property
