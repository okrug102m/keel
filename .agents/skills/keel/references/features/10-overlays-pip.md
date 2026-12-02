# Overlays and picture-in-picture

**Use when** drawing a layer over the screen, showing a call in a corner, switching full screen ↔ corner without
recreating the view, or entering system PiP.

**README:** `#overlays`, `#overlays` (PiP part).

## Replace

```csharp
var task = _overlays.ShowAsync<CallViewModel, object>(call, new OverlayOptions
{
    Placement = OverlayPlacement.Fill, Modal = true, CloseOnEscape = true,
});

_overlays.Update(call, new OverlayOptions
{
    Placement = OverlayPlacement.BottomRight, Width = 220, Height = 140,
    Draggable = true, TopMost = true, Modal = false,
});

_overlays.CloseTop();                 // system back
_overlays.Close(call, result);

if (pip.IsSupported && pip.TryEnter(call)) { /* the system shows it; switch the app view */ }
```

- `Placement`: `Fill`, `Center`, `Bottom`, `Right`, `Left`, four corners. `Inset`, `Modal`, `CloseOnEscape`,
  `CloseOnClickOutside`, `Draggable`, `TopMost`, `IgnoreSafeArea`, `Width`, `Height`.
- `Update` keeps the container, the `DataContext` and the view state: one view model is a full-screen layer and a
  corner window at once. A dragged layer stays inside the host and snaps to the nearest corner.
- Declare options once on the model with `[Overlay(...)]`; explicit options win.
- `OverlayHost` finds the container through `IKeelApplication`; with a custom container call
  `overlayHost.Attach(overlays)`. `ApplicationRoot` embeds the host and the backdrop.
- `IPictureInPictureHost`: `IsSupported`, `TryEnter(viewModel)`, `Exit`. Core and desktop are stubs (`false`).

**Platforms:** overlays everywhere; system PiP Android ✅, iOS ◐ (video call only), desktop ◐ (stub), Web ✖.
The corner overlay works everywhere — keep one code path and ask the system only when `IsSupported`.

**Sample:** `samples/AvaloniaApp/ViewModels/OverlaysViewModel.cs`, `CallOverlayViewModel.cs`,
`Views/OverlaysView.axaml`, `CallOverlayView.axaml`.

**Traps:** creating a second view model for PiP (loses the state; use `Update`); assuming `TryEnter` switches the
UI (the application does that); a modal overlay over the whole window with `Modal = true` by accident
(`Modal` defaults to `true`); `CloseOnClickOutside` defaulting to `false`.

**Verify:** `TestOverlayService` for placement/update/close; headless test for the clamp; device check for system
PiP.
