# Windows

**Use when** the application opens a separate window, remembers its placement, or needs a desktop-only surface
that must degrade on a phone.

**README:** `#windows`.

## Replace

```csharp
await _windows.ShowAsync<AboutViewModel>();
await _windows.ShowAsync(new AboutViewModel(), new WindowOptions
{
    Id = "about-options",
    Width = 420, Height = 220,
    RememberPlacement = true,
    Placement = WindowPlacement.CenterOwner,
});

var result = await _windows.ShowDialogAsync<SettingsViewModel, bool>();
_windows.Close(viewModel, true);
var open = _windows.OpenWindows;
```

- `WindowOptions`: `Id` (re-opening raises the same window), `Title` (or `IWindowTitle`), `Modal`, `Resizable`,
  `SizeToContent`, size bounds, `Placement`, `RememberPlacement`.
- The view model gets its own scope: scoped services live exactly as long as the window; `IWindowViewModel` is
  owned by the container.
- `RememberPlacement` uses `IWindowPlacementStore` (JSON, per application name); restored coordinates are clamped
  into the working area.
- `IsSupported` is `false` off the desktop and the call throws `NotSupportedException`. The supported replacement
  is a modal overlay:

```csharp
if (windows.IsSupported) await windows.ShowAsync<AboutViewModel>();
else await overlays.ShowAsync<AboutViewModel, object>(new OverlayOptions { Modal = true });
```

**Platforms:** Desktop ✅; Android/iOS/Web ✖.

**Sample:** `samples/AvaloniaApp/ViewModels/DialogsViewModel.cs` (`OpenWindowCommand`,
`OpenOptionsWindowCommand`), `AboutViewModel.cs`, `Views/AboutView.axaml`.

**Traps:** branching on the platform instead of `IsSupported`; forgetting `Id` and opening a second copy; a window
view model registered as scoped (it is owned by the container); expecting placement to be restored on a phone.

**Verify:** desktop run, close/reopen with `RememberPlacement`; headless test for `IsSupported` per lifetime.
