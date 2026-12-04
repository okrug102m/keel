; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
KEEL200 | Keel.Avalonia | Error | Property generator needs a partial type
KEEL201 | Keel.Avalonia | Error | Default value cannot be written in generated code
KEEL202 | Keel.Avalonia | Error | Property generator supports plain classes only
KEEL203 | Keel.Avalonia | Error | Property generator supports top-level owners only
KEEL204 | Keel.Avalonia | Error | The property must be partial
KEEL205 | Keel.Avalonia | Error | The Avalonia property must have a settable setter
KEEL206 | Keel.Avalonia | Error | The attached property accessor must be partial
