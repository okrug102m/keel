# Документация Keel

[English](../en/index.md) · **Русский**

Keel — небольшой MVVM-фреймворк для WPF и Avalonia: экраны со стеком навигации, фрагменты, живущие в
scope своего экрана, канал глобальных событий, уведомления об изменениях и команды. API в обоих
платформенных пакетах одинаковый; различаются только точка входа и атрибуты генераторов свойств.

## С чего начать

| Страница | О чём |
|---|---|
| [Начало работы](getting-started.md) | Пакеты, корень приложения, DI, первый экран |
| [Ядро](core.md) | Модели, уведомления, команды, валидация, коллекции, busy, debounce/throttle |
| [Навигация и фрагменты](navigation-fragments.md) | Стек, параметры, результаты, async-lifecycle, typed/keyed фрагменты |
| [События, диалоги, окна](messaging-dialogs-windows.md) | Глобальные события, request/response, диалоги, окна |
| [Platforms](platforms.md) | Точки входа WPF/Avalonia, связывание View и ViewModel, различия |
| [Behaviors, триггеры, конвертеры](behaviors-triggers-converters.md) | Все XAML-помощники и различия платформ |
| [Тесты и упаковка](testing-packaging.md) | `Keel.Testing`, тестовые проекты, NuGet, CI |
| [Матрица фич](feature-matrix.md) | Все фичи, статус и где показаны |

## Примеры

Оба примера — запускаемые галереи фич:

* `src/Example/WpfApp` — WPF; галерея открывается с титульного экрана или сразу через
  `WpfApp.exe --smoke`.
* `src/Example/AvaloniaApp` — Avalonia; то же самое, `AvaloniaApp --smoke`.

В галерее показаны команды, валидация, `BusyState`, `Debouncer`, `Throttler`, messenger, конвертеры,
behaviors, триггеры, фрагменты, диалоги, окна и навигация с параметром и результатом.
