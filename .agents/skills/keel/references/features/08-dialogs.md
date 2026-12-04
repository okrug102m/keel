# Dialogs

**Use when** replacing a callback-based modal, returning a typed result, or showing a dialog on a phone.

**README:** `#dialogs`.

## Replace

```csharp
[View(typeof(GreetingDialogView))]
public partial class GreetingDialogViewModel : DialogViewModel<string>
{
    [Observable] public partial string? Name { get; set; }

    [Command] private void Accept() => Close(Name ?? string.Empty);
    [Command] private void Decline() => Cancel();
}

var name = await _dialogs.ShowAsync<GreetingDialogViewModel, string>();
```

- `DialogViewModel<TResult>` exposes `Result`; first `Close`/`Cancel` wins; `Cancel()` and a cancelled wait return
  `null`.
- `DialogHost` marshals window creation, the close subscription and `Show`/`ShowDialog` through `IUiDispatcher`;
  `IDialogService.ShowAsync` is safe from a background thread.
- `DialogService` resolves from a fresh scope, runs `OnCreated`/`OnDestroy` and shows through `IDialogHost`:
  a `WindowView` on the desktop, `OverlayDialogHost` on Android, iOS and Web.
- On a phone replace the host once: `services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>())`.
- A dialog opened by type (`[Dialog]`) or with `IDialogTable` uses the same contract.

**Platforms:** every head; the host differs, the view model does not.

**Sample:** `samples/AvaloniaApp/ViewModels/DialogsViewModel.cs`, `GreetingDialogViewModel.cs`,
`Views/GreetingDialogView.axaml`; mobile `samples/AvaloniaMobile/ViewModels/DialogViewModel.cs`.

**Traps:** a callback plus an event on top of `Result`; setting `Result` directly instead of `Close`; keeping the
dialog view model alive after the await; expecting a window on a phone.

**Verify:** a `DelegateDialogHost` test: show, answer, assert the awaited value and `OnDestroy` ran.
