# Тесты и упаковка

[English](../en/testing-packaging.md) · **Русский**

## Тесты

`Keel.Testing` даёт тесту модели три шва без оконной системы:

| Тип | Назначение |
|---|---|
| `RecordingUiDispatcher` | ставит работу в очередь; тест сам решает, когда «UI-поток» выполнится; `RunPending()` разбирает очередь |
| `DelegateDialogHost` | отвечает на диалог делегатом или заранее подготовленным диалогом |
| `NavigationRecorder` | записывает `NavigateTo`/`Back` и по требованию поднимает `Navigated` |

```csharp
var navigation = new NavigationRecorder();
var viewModel = new DetailsViewModel(navigation);

viewModel.OpenCommand.Execute(null);

Assert.Equal([typeof(OrderViewModel)], navigation.Navigations);
```

В репозитории шесть тестовых проектов:

```bash
dotnet test tests/Keel.Tests/Keel.Tests.csproj                              # ядро, любая ОС
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj            # headless Avalonia, любая ОС
dotnet test tests/Keel.Wpf.Tests/Keel.Wpf.Tests.csproj                      # WPF-слой, только Windows
dotnet test tests/Keel.Parity.Tests/Keel.Parity.Tests.csproj                # паритет исходников WPF/Avalonia
dotnet test tests/Keel.Wpf.Generators.Tests/Keel.Wpf.Generators.Tests.csproj
dotnet test tests/Keel.Avalonia.Generators.Tests/Keel.Avalonia.Generators.Tests.csproj
```

У примеров есть детерминированный smoke-режим, который сразу открывает галерею:

```bash
dotnet src/Example/WpfApp/bin/Release/net10.0-windows/WpfApp.dll --smoke
dotnet src/Example/AvaloniaApp/bin/Release/net10.0/AvaloniaApp.dll --smoke
```

## Упаковка

Версия у всех пакетов одна, в `build/Version.props`. Собрать пакеты одной командой:

```bash
./scripts/pack.sh          # Linux, macOS, Git Bash
pwsh ./build/pack.ps1      # Windows PowerShell 7; для 5.1: powershell -NoProfile -File ./build/pack.ps1
```

Оба скрипта запускают `dotnet pack -c Release -o artifacts` для `Keel`, `Keel.Wpf`, `Keel.Avalonia`,
`Keel.Testing` и `Keel.Analyzers`, а затем проверяют содержимое пакетов.

В каждом пакете:

* `lib/<tfm>/<assembly>.dll` и XML-документация;
* `README.md` и `icon.png`;
* `analyzers/dotnet/cs` с нужным генератором или анализатором:
  `Keel.Generators.dll` в `Keel`, `Keel.Wpf.Generators.dll` в `Keel.Wpf`,
  `Keel.Avalonia.Generators.dll` в `Keel.Avalonia`, анализатор и code fix в `Keel.Analyzers`.

`Keel.Generators`, `Keel.Wpf.Generators` и `Keel.Avalonia.Generators` отдельно не публикуются: это
детали реализации пакета, который их использует.

## CI

* `.forgejo/workflows/build.yml` и `.github/workflows/build.yml` — restore, `dotnet format
  --verify-no-changes`, сборка, тесты ядра и headless Avalonia, упаковка и выгрузка артефактов.
* `.forgejo/workflows/windows.yml` и `.github/workflows/windows.yml` — сборка и WPF-тесты на
  `windows-latest`.

Репозиторий зеркалится между Forgejo и GitHub, поэтому обе копии каждого workflow должны совпадать.
