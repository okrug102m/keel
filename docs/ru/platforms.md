# Платформы

[English](../en/platforms.md) · **Русский**

`Keel.Wpf` и `Keel.Avalonia` дают одинаковые типы в одинаковых пространствах имён, поэтому один и тот же
C# и XAML работает в обоих. Различаются точка входа, атрибуты генераторов свойств и несколько типов
ввода.

| Область | WPF | Avalonia |
|---|---|---|
| Точка входа DI | `AddKeelWpf()` | `AddKeelAvalonia()` |
| Корень приложения | `Keel.ConfigurableApplication` | то же |
| Шаблоны | `UseKeelDataTemplates()` | то же |
| Шаблоны для поздних моделей | `ViewModelTemplateSelector` в `ContentTemplateSelector` | `IDataTemplate` на этапе рендера, настройка не нужна |
| Генераторы свойств | `[DependencyProperty]`, `[AttachedProperty]` | `[StyledProperty]`, `[DirectProperty]`, `[AttachedProperty]` |
| Пароль | `PasswordBoxBinding.BoundPassword` | `TextBox` с `PasswordChar` |
| Тип жеста | `System.Windows.Input.KeyGesture` | `Avalonia.Input.KeyGesture` |
| Видимость | `Visibility` + `BoolToVisibility`/`NullToVisibility` | `IsVisible` + те же конвертеры, возвращающие `bool` |
| Состояние наведения | `IsMouseOver` | `IsPointerOver` |
| Событие наведения | `MouseEnter` | `PointerEnter` |

## Связывание View и ViewModel

`IViewFactory` сначала смотрит `[View]`, затем соглашение `FooViewModel` → `FooView`, затем
`FallbackView`. `UseKeelDataTemplates()` регистрирует шаблон для каждой модели из сканера;
`TypeContent`/`KeyContent` рисуют фрагменты через ту же фабрику.

## Одинаковые имена в обоих пакетах

* `Keel.Services`: `ViewFactory`, `WindowService`, `DialogHost`, `UiDispatcher`, `ViewModelTemplateSelector`
* `Keel.Views`: `FallbackView`, `WindowView`, `ViewDataTemplate`
* `Keel.Extensions`: `UseKeelDataTemplates()`
* `Keel.Behaviors`, `Keel.Triggers`, `Keel.Converters`: одинаковые attached-свойства и аксессоры

`tests/Keel.Parity.Tests` читает исходники обоих пакетов и падает, если имя, attached-свойство или
аксессор начинают расходиться.

## Trimming и NativeAOT

Ядро размечено как AOT-совместимое; генераторы работают на компиляции. Сканирование сборок — единственное
место, где фреймворк рефлексирует по чужим типам, поэтому trimmed-приложение должно явно укоренять свои
модели и фрагменты. Для этого `AddKeel` принимает сборки явно.
