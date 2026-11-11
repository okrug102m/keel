# События, диалоги, окна

[English](../en/messaging-dialogs-windows.md) · **Русский**

## Канал глобальных событий

`IMessengerService` — один канал на scope экрана. Тип сообщения — единственный контракт между
отправителем и подписчиком.

```csharp
_messenger.Subscribe<Saved>(OnSaved);                          // weak, method group
_subscriptions.Add(_messenger.Subscribe<Saved>(OnSavedStrong,
    new MessageSubscription { Weak = false, DispatchToUi = true }));
_subscriptions.Add(_messenger.Subscribe<Saved>(
    async (message, token) => await ReloadAsync(message, token)));
```

| Опция | Смысл |
|---|---|
| `Weak` | цель держится слабо (по умолчанию для `Action<T>`); мёртвые подписки вычищаются при публикации |
| `Filter` | обработчик получает только прошедшие предикат сообщения |
| `DispatchToUi` | обработчик выполняется на UI-потоке через `IUiDispatcher` |
| `Errors` | `Throw` собирает ошибки; `Ignore` не даёт одному сломанному подписчику уронить остальных |

Слабые подписки не принимают замыкания: нужен method group, иначе состояние сразу соберётся. Async-
обработчики по умолчанию сильные и должны освобождаться.

Request/response:

```csharp
_subscriptions.Add(_messenger.Respond<LoadRequest, Order>(request => _repository.Get(request.Id)));
var order = await _messenger.RequestAsync<LoadRequest, Order>(new LoadRequest(42));
```

Без responder'а — `InvalidOperationException`; исключение responder'а приходит как faulted task.

## Диалоги

```csharp
public partial class NameDialogViewModel : DialogViewModel<string>
{
    [Observable] public partial string? Name { get; set; }

    [RelayCommand] private void Accept() => Close(Name ?? string.Empty);
    [RelayCommand] private void Decline() => Cancel();
}

var result = await _dialogs.ShowAsync<NameDialogViewModel, string>();
```

`DialogViewModel<TResult>` отдаёт `Result`; первый `Close`/`Cancel` побеждает. `DialogService` создаёт
диалог в своём scope, вызывает `OnCreated`/`OnDestroy`, показывает его через платформенный `IDialogHost`
и возвращает `null`, если диалог отменён или ожидание отменено. Отмена до показа окна закрывает его
сразу после открытия, а не оставляет висеть.

## Окна

```csharp
await _windows.ShowAsync<AboutViewModel>(modal: true, cancellationToken);
```

`IWindowService` создаёт модель в своём scope, показывает `WindowView` вокруг её вьюхи и завершается при
закрытии окна. Управляемая модель (всё, кроме `IWindowViewModel`, которым владеет контейнер) получает
`OnCreated`/`OnDestroy` и сервисы scope. Scope уничтожается вместе с окном.
