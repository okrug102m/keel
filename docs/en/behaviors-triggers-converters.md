# Behaviors, triggers, converters

[English](behaviors-triggers-converters.md) · [Русский](../ru/behaviors-triggers-converters.md)

All helpers are attached properties with the same names in `Keel.Wpf` and `Keel.Avalonia`:

```xml
xmlns:behaviors="clr-namespace:Keel.Behaviors;assembly=Keel.Wpf"
xmlns:triggers="clr-namespace:Keel.Triggers;assembly=Keel.Wpf"
xmlns:conv="clr-namespace:Keel.Converters;assembly=Keel.Wpf"
```

Replace `Keel.Wpf` with `Keel.Avalonia` on Avalonia. Every behavior keeps one subscription per control,
keyed by the behavior itself: re-applying it replaces only its own subscription, and leaving the visual
tree releases all of them. Several behaviors on one control do not interfere.

## Behaviors

| Behavior | XAML | Notes |
|---|---|---|
| `EventToCommand` | `behaviors:EventToCommand.Event="Click"` + `Command` | any CLR or routed event by name; the event arguments are the default parameter |
| `KeyBinding` | `behaviors:KeyBinding.Gesture="Ctrl+S"` + `Command` | platform `KeyGesture` |
| `Focus` | `behaviors:Focus.OnAttach="True"` | focuses when the element loads |
| `SelectAllOnFocus` | `behaviors:SelectAllOnFocus.Enabled="True"` | text boxes |
| `ScrollToEnd` | `behaviors:ScrollToEnd.Enabled="True"` | follows the items collection and the scroll viewer |
| `EnterKeyCommand` | `behaviors:EnterKeyCommand.Command="{Binding Save}"` | the text box text is the default parameter |
| `DoubleClickCommand` | `behaviors:DoubleClickCommand.Command="{Binding Open}"` | `ClickCount == 2` |
| `LongPressCommand` | `behaviors:LongPressCommand.Command="{Binding Pin}" Delay="600"` | releasing early cancels |
| `DropFilesCommand` | `behaviors:DropFilesCommand.Command="{Binding AddFiles}"` | the command receives `string[]` |
| `PasswordBoxBinding` | `behaviors:PasswordBoxBinding.BoundPassword="{Binding Password, Mode=TwoWay}"` | WPF only; Avalonia uses `PasswordChar` |

```xml
<Button Content="Save"
        behaviors:KeyBinding.Gesture="Ctrl+S"
        behaviors:KeyBinding.Command="{Binding SaveCommand}" />

<Border Background="AliceBlue"
        behaviors:DropFilesCommand.Command="{Binding AddFilesCommand}"
        behaviors:DoubleClickCommand.Command="{Binding OpenCommand}" />
```

## Triggers

| Trigger | XAML | Effect |
|---|---|---|
| `When` | `triggers:When.Condition="{Binding IsActive}"` + `Style` | applies the style while the condition is on |
| `DataTrigger` | `triggers:DataTrigger.Value="{Binding State}" Equal="Failed"` + `Style` | equality; enums compare by name |
| `MultiDataTrigger` | `First`, `Second`, optional `Third` + `Style` | all conditions must be on |
| `PropertyTrigger` | `Property="IsMouseOver" Equal="True"` + `Style` | watches a property of the element itself |
| `EventTrigger` | `Event="MouseEnter"` + `Style` + `Duration` | applies the style for a moment |
| `ConditionalStyle` | a `Style` with a `Condition` property | keeps setters and condition together in XAML |

```xml
<Border triggers:When.Condition="{Binding IsPositive}"
        triggers:When.Style="{StaticResource Positive}">
    <TextBlock Text="positive" />
</Border>
```

Truthiness: `false`, `null`, empty strings, zero and empty collections are off. WPF swaps `FrameworkElement.Style`
and restores the original when the trigger goes off; Avalonia adds and removes the style from `Control.Styles`.

## Converters

| Converter | Markup extension | Result |
|---|---|---|
| `InverseBoolConverter` | `{conv:InverseBool}` | negates a bool |
| `NullToBoolConverter` | `{conv:NullToBool}` | `null → true`; `Invert` → `not null` |
| `StringEmptyToBoolConverter` | `{conv:StringEmptyToBool}` | empty/whitespace → true; `Invert` → has text |
| `EnumToBoolConverter` | `{conv:EnumToBool}` | equality with the parameter, by name |
| `CompareConverter` | `{conv:Compare}` | `ConverterParameter='>=5'` or the `Operator` property |
| `ByteSizeConverter` | `{conv:ByteSize}` | `1536 → 1.5 KB`; parameter sets decimals |
| `BoolToVisibilityConverter` | `{conv:BoolToVisibility}` | WPF `Visibility`, Avalonia `bool` |
| `NullToVisibilityConverter` | `{conv:NullToVisibility}` | WPF `Visibility`, Avalonia `bool` |

```xml
<TextBlock Text="{Binding Bytes, Converter={conv:ByteSize}}" />
<TextBlock Text="placeholder" Visibility="{Binding Name, Converter={conv:NullToVisibility}, ConverterParameter=Invert}" />
<RadioButton Content="Advanced"
             IsChecked="{Binding Mode, Converter={conv:EnumToBool}, ConverterParameter=Advanced, Mode=TwoWay}" />
```

On Avalonia use `IsVisible` instead of `Visibility`.
