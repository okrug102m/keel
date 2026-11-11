# Keel documentation

**English** · [Русский](../ru/index.md)

Keel is a small MVVM framework for WPF and Avalonia: screens with a navigation stack, fragments cached in
the scope of their screen, a global event channel, change notification and commands. The API is the same
in both platform packages; only the entry point and the property-generator attributes differ.

## Start here

| Page | What it covers |
|---|---|
| [Getting started](getting-started.md) | Packages, application root, DI, first screen |
| [Core](core.md) | View models, change notification, commands, validation, collections, busy state, debounce/throttle |
| [Navigation and fragments](navigation-fragments.md) | Stack, parameters, results, async lifecycle, typed and keyed fragments |
| [Messaging, dialogs, windows](messaging-dialogs-windows.md) | Global events, request/response, dialogs, windows |
| [Platforms](platforms.md) | WPF and Avalonia entry points, view model ↔ view binding, differences |
| [Behaviors, triggers, converters](behaviors-triggers-converters.md) | Every XAML helper, with the platform differences |
| [Testing and packaging](testing-packaging.md) | Test doubles, test projects, NuGet packing and publishing, CI |
| [Feature matrix](feature-matrix.md) | Every feature, its status and where it is demonstrated |

## Samples

Both samples are runnable feature galleries:

* `src/Example/WpfApp` — WPF; the gallery is reachable from the title screen, or directly with
  `WpfApp.exe --smoke`.
* `src/Example/AvaloniaApp` — Avalonia; same, `AvaloniaApp --smoke`.

The gallery demonstrates commands, validation, `BusyState`, `Debouncer`, `Throttler`, messenger,
converters, behaviors, triggers, fragments, dialogs, windows and navigation with a parameter and a result.
