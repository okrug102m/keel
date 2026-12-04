# Controls, layout and attached properties

**Use when** assembling the root, a busy panel, an empty placeholder, a form row, a master/detail pane, or an
adaptive layout without duplicating views.

**README:** `#controls`, `#adaptive-layout`, `#design-time-data`.

## Controls

| Control | Use |
|---|---|
| `ApplicationRoot` | Screen + overlays + back request + safe area. `Content="{Binding Current}"`, `Backdrop` under a modal overlay |
| `OverlayHost` | A local overlay container: `<views:OverlayHost><ScrollViewer>…</ScrollViewer></views:OverlayHost>` |
| `BusyHost` | `State="{Binding Busy}"`, `RetryCommand`, `BusyContent`, `ErrorTemplate`, `HideContentWhileBusy`; marshals by itself |
| `AsyncContent` | Busy, error and empty in one control: `State`, `IsEmpty`, `EmptyContent`, `RetryCommand`, `BusyContent`, `ErrorTemplate` |
| `PagedList` | A `PagedSource` list with first-page auto-load, load-more near the end, `ItemTemplate`, `SelectedItem`, empty/busy/error |
| `EmptyState` | `Title`, `Description`, `Command`, `CommandContent`, `IsActive`; the look comes from the application template |
| `Field` | Caption + editor + validation message: `Member="Number" Label="Number" Required="True"`; `Field.FocusFirstInvalid(form)` |
| `NativeSurface` | `Surface` for a native view (video/map), `Content` everywhere else |
| `MasterDetail` | `Master`, `Detail`, `MasterWidth`, `TryGoBack` |
| `NavigationHost` | A nested stack: `Service="{Binding Workspace}"` |

## Adaptive

`ResponsiveContent` picks `CompactContent` / `NormalContent` / `WideContent` by width (`Compact` < 600,
`Normal` 600–1023, `Wide` ≥ 1024); a missing body falls back to the narrower one. `ApplicationRoot` publishes the
class and orientation as `Adaptive` attached properties; `VisibleWhen.Class="Wide"` hides a part of one markup.

## Attached properties

`VisibleWhen.Value`, `CollapsedWhen.Value`, `FocusWhen.Value` (+`SelectAll`), `ScrollToEnd.OnlyWhenAtBottom`,
`ScrollToEnd.Tolerance`, `KeyGesture.Key/Modifiers/Command/Scope` (`Element` or `Window`). No global hotkeys.

## State-carrying properties

`[StyledProperty]`, `[DirectProperty]`, `[AttachedProperty]` generate Avalonia properties from partial
declarations; the sample control is `samples/AvaloniaApp/Controls/ScoreControl.cs`.

**Platforms:** Avalonia layer — desktop, Android, iOS, Web.

**Sample:** `samples/AvaloniaApp/Views/FormsView.axaml` (`Field`), `LayoutView.axaml` (`ResponsiveContent`,
`VisibleWhen.Class`), `FeedView.axaml` (`BusyHost`), `DetailView.axaml` (`MasterDetail`), `MainWindow.axaml`
(`ApplicationRoot`); `samples/AvaloniaMobile/MainView.axaml`.

**Traps:** re-implementing a busy panel or empty state; `Field` without an `INotifyDataErrorInfo` data context;
expecting `VisibleWhen` to work on a non-Avalonia property; a `KeyGesture` with `Scope="Window"` on a phone (no
keyboard).

**Verify:** build the XAML (`AVLN` diagnostics are errors with `TreatWarningsAsErrors`), run the sample route.
