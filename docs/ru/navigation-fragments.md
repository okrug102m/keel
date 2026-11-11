# Навигация и фрагменты

[English](../en/navigation-fragments.md) · **Русский**

## Стек навигации

`INavigationService` держит стек экранов. Каждый экран создаётся в своём DI-scope; scope умирает вместе
с экраном, поэтому scoped-сервисы и фрагменты живут ровно столько же, сколько экран.

```csharp
navigation.NavigateTo<HomeViewModel>();                    // заменить историю
navigation.NavigateTo<DetailsViewModel>(saveHistory: true); // приостановить Home и оставить в стеке
navigation.Back();
```

```csharp
await navigation.NavigateToAsync<OrderViewModel>("42", saveHistory: true);
var result = await navigation.BackAsync(result: "saved");
```

Синхронные методы блокируются на асинхронных хуках. Экран, который ждёт UI-работу, надо открывать
асинхронными методами.

## Lifecycle

| Хук | Когда вызывается |
|---|---|
| `OnNavigatedTo(parameter)` | экран стал текущим, до `OnCreated` |
| `OnCreated` / `OnCreatedAsync` | экран уже в стеке; async-часть ждёт `NavigateToAsync` |
| `OnPause` / `OnPauseAsync` | сверху положили другой экран |
| `OnResume` | `Back()` вернулся на экран |
| `OnNavigatedBack(result)` | `Back(result)` закрыл экран сверху |
| `OnDestroy` / `OnDestroyAsync` | экран уходит из стека или приложение завершается |

`LifetimeToken` отменяется после `OnDestroyAsync`, поэтому фоновая работа экрана останавливается вместе
с ним. Если `OnCreated`/`OnCreatedAsync` бросил исключение, навигация откатывается: недостроенный экран
и его scope уничтожаются, предыдущий экран возобновляется, исключение уходит вызывающему.

## Фрагменты

Фрагменты — переиспользуемые части, которые кешируются в scope экрана, который их показывает.

```csharp
public sealed class DetailsViewModel : ViewModel
{
    private readonly IFragmentService _fragments;

    public DetailsViewModel(IFragmentService fragments) => _fragments = fragments;

    public void Show()
    {
        _fragments.TypeFragment.GetOrCreate<ChartViewModel>();
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Left", "left");
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Right", "right");
    }
}
```

* **Typed** (`ITypedFragments`): один экземпляр на тип на экран.
* **Keyed** (`IFragmentSlots`): именованные слоты; один тип может быть показан несколько раз с разными
  данными. `Fragments` — наблюдаемый словарь, поэтому замена или удаление слота обновляет привязанный
  контрол.
* Аргументы конструктора передаются в `CreateFragment`, зависимости приходят из DI.
* Фрагменты ставятся на паузу и возобновляются вместе с экраном и уничтожаются при dispose scope.

## Фрагменты в XAML

```xml
<keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
<keel:KeyContent Key="Left" />
```

Контрол берёт сервис фрагментов из своего `DataContext`, унаследованного от экрана. Два keyed-контрола —
два экземпляра одного типа; typed-контент — один экземпляр на весь экран.
