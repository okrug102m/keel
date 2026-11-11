# Behaviors, триггеры, конвертеры

[English](../en/behaviors-triggers-converters.md) · **Русский**

Все помощники — attached-свойства с одинаковыми именами в `Keel.Wpf` и `Keel.Avalonia`:

```xml
xmlns:behaviors="clr-namespace:Keel.Behaviors;assembly=Keel.Wpf"
xmlns:triggers="clr-namespace:Keel.Triggers;assembly=Keel.Wpf"
xmlns:conv="clr-namespace:Keel.Converters;assembly=Keel.Wpf"
```

На Avalonia замените `Keel.Wpf` на `Keel.Avalonia`. Каждый behavior держит одну подписку на контрол с
ключом самого behavior: повторное применение заменяет только свою подписку, а уход из дерева освобождает
все. Несколько behaviors на одном контроле не мешают друг другу.

## Behaviors

| Behavior | XAML | Заметки |
|---|---|---|
| `EventToCommand` | `behaviors:EventToCommand.Event="Click"` + `Command` | любое CLR/routed-событие по имени; аргументы события — параметр по умолчанию |
| `KeyBinding` | `behaviors:KeyBinding.Gesture="Ctrl+S"` + `Command` | платформенный `KeyGesture` |
| `Focus` | `behaviors:Focus.OnAttach="True"` | фокус при загрузке |
| `SelectAllOnFocus` | `behaviors:SelectAllOnFocus.Enabled="True"` | текстовые поля |
| `ScrollToEnd` | `behaviors:ScrollToEnd.Enabled="True"` | следит за коллекцией и scroll viewer |
| `EnterKeyCommand` | `behaviors:EnterKeyCommand.Command="{Binding Save}"` | текст бокса — параметр по умолчанию |
| `DoubleClickCommand` | `behaviors:DoubleClickCommand.Command="{Binding Open}"` | `ClickCount == 2` |
| `LongPressCommand` | `behaviors:LongPressCommand.Command="{Binding Pin}" Delay="600"` | ранний отпуск отменяет |
| `DropFilesCommand` | `behaviors:DropFilesCommand.Command="{Binding AddFiles}"` | команда получает `string[]` |
| `PasswordBoxBinding` | `behaviors:PasswordBoxBinding.BoundPassword="{Binding Password, Mode=TwoWay}"` | только WPF; в Avalonia — `PasswordChar` |

```xml
<Button Content="Save"
        behaviors:KeyBinding.Gesture="Ctrl+S"
        behaviors:KeyBinding.Command="{Binding SaveCommand}" />

<Border Background="AliceBlue"
        behaviors:DropFilesCommand.Command="{Binding AddFilesCommand}"
        behaviors:DoubleClickCommand.Command="{Binding OpenCommand}" />
```

## Триггеры

| Триггер | XAML | Эффект |
|---|---|---|
| `When` | `triggers:When.Condition="{Binding IsActive}"` + `Style` | стиль, пока условие включено |
| `DataTrigger` | `triggers:DataTrigger.Value="{Binding State}" Equal="Failed"` + `Style` | равенство; enum сравнивается по имени |
| `MultiDataTrigger` | `First`, `Second`, опциональный `Third` + `Style` | все условия включены |
| `PropertyTrigger` | `Property="IsMouseOver" Equal="True"` + `Style` | следит за свойством самого элемента |
| `EventTrigger` | `Event="MouseEnter"` + `Style` + `Duration` | стиль на время |
| `ConditionalStyle` | `Style` с `Condition` | сеттеры и условие рядом в XAML |

```xml
<Border triggers:When.Condition="{Binding IsPositive}"
        triggers:When.Style="{StaticResource Positive}">
    <TextBlock Text="positive" />
</Border>
```

Truthiness: `false`, `null`, пустые строки, ноль и пустые коллекции — выключено. WPF подменяет
`FrameworkElement.Style` и восстанавливает исходный стиль; Avalonia добавляет и убирает стиль из
`Control.Styles`.

## Конвертеры

| Конвертер | Markup extension | Результат |
|---|---|---|
| `InverseBoolConverter` | `{conv:InverseBool}` | инверсия bool |
| `NullToBoolConverter` | `{conv:NullToBool}` | `null → true`; `Invert` → «не null» |
| `StringEmptyToBoolConverter` | `{conv:StringEmptyToBool}` | пусто/пробелы → true; `Invert` → «есть текст» |
| `EnumToBoolConverter` | `{conv:EnumToBool}` | равенство с параметром по имени |
| `CompareConverter` | `{conv:Compare}` | `ConverterParameter='>=5'` или свойство `Operator` |
| `ByteSizeConverter` | `{conv:ByteSize}` | `1536 → 1.5 KB`; параметр задаёт знаки |
| `BoolToVisibilityConverter` | `{conv:BoolToVisibility}` | WPF `Visibility`, Avalonia `bool` |
| `NullToVisibilityConverter` | `{conv:NullToVisibility}` | WPF `Visibility`, Avalonia `bool` |

```xml
<TextBlock Text="{Binding Bytes, Converter={conv:ByteSize}}" />
<TextBlock Text="placeholder" Visibility="{Binding Name, Converter={conv:NullToVisibility}, ConverterParameter=Invert}" />
<RadioButton Content="Advanced"
             IsChecked="{Binding Mode, Converter={conv:EnumToBool}, ConverterParameter=Advanced, Mode=TwoWay}" />
```

В Avalonia используйте `IsVisible` вместо `Visibility`.
