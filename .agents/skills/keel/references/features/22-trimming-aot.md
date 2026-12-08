# Trimming and NativeAOT

**Use when** publishing trimmed or AOT, the app is a single file, or a view/setting fails only in Release.

**README:** `#trimming-and-nativeaot`.

## Rules

- Use the generated registration: `protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;`.
  It replaces the reflection scan for `IViewModel`, `IFragment` and `IWindowViewModel`.
- Mark every view with `[View]`. The generator writes `DynamicDependency` for the types it knows; a view without
  `[View]` (or a custom `IViewTable` entry) is invisible to the compiler and is not resolved.
- Pass your own `JsonSerializerContext` to settings/storage when they serialize application types:
  `new FileSettingsStore(storage, AppJsonContext.Default)`. `AppJsonContext` here is user-defined, not a Keel type.
- Plugins loaded at runtime: pass their assemblies to `AddKeelAvalonia(registration, assembly)` or set
  `PluginAssemblies` on the application root; `ForceLoadAssemblies()` covers late loads.
- The framework is annotated AOT-compatible and never reflects over property names; the generators run at compile
  time.
- `EventToCommand` and `EventTrigger` resolve the event name by reflection, because the name lives in XAML. The
  forwarder is an ordinary object, so no type or constructor is built at runtime and dynamic code is not required:
  both work under trimming and AOT. The handler has to be `(sender, args)` with `EventArgs`-derived arguments. A
  trimmed event that disappeared fails with a message naming the type and the event.

**Platforms:** every head. Web additionally needs `[View]` because the view factory constructs views by reflection
only where a `DynamicDependency` was emitted.

**Sample:** `samples/AvaloniaApp/App.axaml.cs` uses the generated registration.

**Traps:** `IL2026` warnings ignored until publish; a view without `[View]` missing after trimming; a
settings type without a source-generated context; `Assembly.GetEntryAssembly()` being `null` in a single-file or
test host (Keel then uses `"Keel"` as the folder name — set `ApplicationName`); an event wired by name that a
trimmed build dropped (the message names the type and the event).

**Verify:** `dotnet publish -c Release` with trimming/AOT enabled, then run the published binary and open the
screens that were not in the startup path.
