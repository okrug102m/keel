# Hosting, DI and startup

**Use when** creating `App.axaml.cs`, choosing `AddKeel*`, registering screens and services, setting
`ApplicationName`, `KeelOptions` or `[DesignData]`.

**Packages:** `Keel.Avalonia` and the head package. **README:** `#install`, `#first-screen`,
`#dependency-injection`, `#startup-settings`, `#design-time-data`.

## Shape

```csharp
public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();   // AppContainer exists only after this call
        this.UseKeelDataTemplates();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow { DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>() };
    }

    protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

    protected override void ConfigureServices(IServiceCollection services) =>
        services.AddKeelAvalonia(options =>
        {
            options.ApplicationName = "MyApp";
            options.ErrorText = ex => ex is TimeoutException ? "No answer" : "Something went wrong";
            options.UnhandledError = ex => Trace.TraceError(ex.ToString());
        });
}
```

- `Registration` replaces the assembly scan with the compile-time table: required for trimming and NativeAOT.
  Leave it alone to keep the scan; pass `PluginAssemblies` or `AddKeelAvalonia(registration, assembly)` for plugins.
- `ConfigureKeel(options)` applies runtime settings when the registration is generated; it registers nothing.
- Lifetimes: navigation, dispatcher, dialog/window services and the view factory are singletons; the messenger and
  the four fragment interfaces are scoped per screen; screens are scoped, fragments transient, window view models
  singleton.
- `UseKeelDataTemplates()` adds a template per `[View]` and a catch-all selector. Resolution is the generated
  `IViewTable`: a type without `[View]` (or a custom table entry) gets `FallbackView`. An opt-in
  `BindByName<T>()` adds the `FooViewModel` → `FooView` convention; a module-based app calls the generated
  `Add<Name>Module` instead of `AddKeel(assemblies)`. See `23-modules-view-binding.md`.
- `[DesignData(nameof(Factory))]` on a view model generates `DesignInstance`; the factory must be `static`, take no
  parameters and return the type (`KEEL040` otherwise).

**Platforms:** every head. `AddKeelAndroid(activity)`, `AddKeelIos([layer])`, `AddKeelWeb(registration, assemblies)`
each add their ports; the order against `AddKeelAvalonia` does not matter.

**Sample:** `samples/AvaloniaApp/App.axaml.cs`, `MainWindow.axaml`, `ViewModels/MainWindowViewModel.cs`;
mobile `samples/AvaloniaMobile/App.axaml.cs`, `MainActivity.cs`.

**Traps:** calling `AppContainer` before `base.OnFrameworkInitializationCompleted()`; a non-static or
service-dependent design factory; `ApplicationName` with a path separator (throws at startup); two different
assemblies with one name unless the option names them apart.

**Verify:** `dotnet build <project>`, then run the app and confirm the first screen renders.
