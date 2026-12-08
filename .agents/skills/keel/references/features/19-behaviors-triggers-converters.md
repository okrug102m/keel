# Behaviors, triggers, converters

**Use when** a view needs an event → command, a key gesture, focus, scroll, drag-and-drop, a conditional style or a
value converter.

**README:** `#behaviors-triggers-converters`.

## Namespaces

```xml
xmlns:behaviors="clr-namespace:Keel.Behaviors;assembly=Keel.Avalonia"
xmlns:triggers="clr-namespace:Keel.Triggers;assembly=Keel.Avalonia"
xmlns:conv="clr-namespace:Keel.Converters;assembly=Keel.Avalonia"
```

| Need | Behavior |
|---|---|
| Event → command | `behaviors:EventToCommand.Event="Click"` + `Command` (args as parameter) |
| Shortcut inside an element | `behaviors:KeyBinding.Gesture="Ctrl+S"` + `Command` |
| Focus on attach / on condition | `behaviors:Focus.OnAttach="True"`, `behaviors:FocusWhen.Value`, `FocusWhen.SelectAll` |
| Select all text on focus | `behaviors:SelectAllOnFocus.Enabled="True"` |
| Scroll to last / to an item | `behaviors:ScrollToEnd.Enabled="True"`, `behaviors:ScrollToItem.Value="{Binding Selected}"` |
| Press and release (push to talk) | `behaviors:HoldCommand.Command` + `ReleaseCommand` |
| Press outside closes | `behaviors:DismissOnClick.Command` |
| Enter / double click / long press | `EnterKeyCommand`, `DoubleClickCommand`, `LongPressCommand` (`Delay`) |
| Files | `DropFilesCommand` (`string[]`), `PasteFiles.Command` |
| Horizontal strip | `HorizontalScroll.Direction` + `Target` |
| Repeat focus request | `behaviors:FocusTrigger.Value="{Binding FocusRequest}"` |

Triggers: `When.Condition`, `DataTrigger.Value/Equal`, `MultiDataTrigger.First/Second/Third`,
`PropertyTrigger.Property/Equal`, `EventTrigger.Event` (+`Duration`), `ConditionalStyle`.
Truthiness: `false`, `null`, empty/whitespace, zero, empty collection are off.

`EventToCommand` and `EventTrigger` name the event in XAML, so the hook resolves it by reflection at runtime and
accepts only the `(sender, args)` shape with `EventArgs`-derived arguments (every Avalonia event qualifies). The
forwarder is created normally, so the pair works on trimmed and AOT builds too.

Converters: `{conv:InverseBool}`, `{conv:NullToBool}`, `{conv:StringEmptyToBool}`, `{conv:EnumToBool}`,
`{conv:Compare}` (`ConverterParameter='>=5'`), `{conv:ByteSize}` (1536 → 1.5 KB),
`{conv:BoolToVisibility}`, `{conv:NullToVisibility}` (bind to `IsVisible`; Avalonia has no `Visibility`).

**Platforms:** Avalonia layer — desktop, Android, iOS, Web. `EnterKeyCommand`, `KeyBinding`, `PasteFiles` are
meaningless without a keyboard; use `LongPressCommand`/`HoldCommand` for touch.

**Sample:** `samples/AvaloniaApp/Views/BehaviorsView.axaml`, `ViewModels/BehaviorsViewModel.cs`.

**Traps:** writing a code-behind handler where a behavior exists; `PasteFiles` on a container without
`Focusable="True"`; a `KeyBinding` on the window when a text box swallows the key (scope it); a converter that
returns `Visibility` (this framework returns `bool`).

**Verify:** build the XAML; run the `behaviors` smoke route.
