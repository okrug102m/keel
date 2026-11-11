# Platforms

[English](platforms.md) · [Русский](../ru/platforms.md)

`Keel.Wpf` and `Keel.Avalonia` expose the same types under the same namespaces, so the same C# and XAML
works in either. The differences are the entry point, the property-generator attributes and a few input
types.

| Area | WPF | Avalonia |
|---|---|---|
| DI entry point | `AddKeelWpf()` | `AddKeelAvalonia()` |
| Application root | `Keel.ConfigurableApplication` | same |
| Templates | `UseKeelDataTemplates()` | same |
| Templates for late view models | `ViewModelTemplateSelector` on `ContentTemplateSelector` | render-time `IDataTemplate`, no extra setup |
| Property generators | `[DependencyProperty]`, `[AttachedProperty]` | `[StyledProperty]`, `[DirectProperty]`, `[AttachedProperty]` |
| Password | `PasswordBoxBinding.BoundPassword` | `TextBox` with `PasswordChar` |
| Key gesture type | `System.Windows.Input.KeyGesture` | `Avalonia.Input.KeyGesture` |
| Visibility | `Visibility` + `BoolToVisibility`/`NullToVisibility` | `IsVisible` + the same converters returning `bool` |
| Hover state | `IsMouseOver` | `IsPointerOver` |
| Hover event | `MouseEnter` | `PointerEnter` |

## Binding views to view models

`IViewFactory` resolves `[View]` first, then the `FooViewModel` → `FooView` convention, then
`FallbackView`. `UseKeelDataTemplates()` registers a template for every view model found by the scan;
`TypeContent`/`KeyContent` render fragments through the same factory.

## Same names in both packages

* `Keel.Services`: `ViewFactory`, `WindowService`, `DialogHost`, `UiDispatcher`, `ViewModelTemplateSelector`
* `Keel.Views`: `FallbackView`, `WindowView`, `ViewDataTemplate`
* `Keel.Extensions`: `UseKeelDataTemplates()`
* `Keel.Behaviors`, `Keel.Triggers`, `Keel.Converters`: the same attached property names and accessors

`tests/Keel.Parity.Tests` reads both packages' sources and fails when a name, an attached property or an
accessor drifts.

## Trimming and NativeAOT

The core is annotated as AOT compatible; the generators run at compile time. Assembly scanning is the one
place that reflects over types the framework did not create, so a trimmed application has to root its view
models and fragments explicitly. `AddKeel` accepts the assemblies explicitly for that reason.
