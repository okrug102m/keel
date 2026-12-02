# Validation

**Use when** adding data annotations, showing per-field messages, disabling submit on errors, or localizing
validation text.

**README:** `#validation`, `#controls` (the `Field` row).

## Replace

```csharp
public sealed partial class FormViewModel : ValidatableBase
{
    [Observable]
    [Required(ErrorMessageResourceType = typeof(AppResources),
              ErrorMessageResourceName = nameof(AppResources.ValidationNameRequired))]
    [StringLength(12, MinimumLength = 2)]
    public partial string? Name { get; set; }

    [Observable]
    public partial string? Password { get; set; }

    [Observable]
    [CompareWith(nameof(Password), ErrorMessage = "Passwords do not match")]
    public partial string? Confirmation { get; set; }

    public IReadOnlyList<string> Errors => GetErrors(null).Cast<string>().ToArray();
}
```

- `ValidatableBase` implements `INotifyDataErrorInfo`; the generated setter validates the property,
  `ValidateAllProperties()` validates everything, `ErrorsChanged` drives `[Command(RequiresValid = true)]`.
- A validation attribute must sit on the partial property: on an `[Observable]` field it never runs (`KEEL023`).
  An unknown `[CompareWith]` name is `KEEL035`.
- Messages: the framework localizes only its own text (the default `[CompareWith]` message and the
  `ValidatableBase` fallback) from `KeelResources` by `CurrentUICulture`. An application message or resource pair
  always wins. A language switch needs one `ValidateAllProperties()` because errors keep their text.
- `Field` draws caption + editor + the message from `INotifyDataErrorInfo`; `Field.FocusFirstInvalid(form)` focuses
  and scrolls to the first invalid row. `Required="True"` marks the caption; the control does not reflect over
  attributes (trimming).

**Platforms:** everywhere; `Field` is in the Avalonia layer.

**Sample:** `samples/AvaloniaApp/ViewModels/FormsViewModel.cs`, `BookingForm.cs`, `Views/FormsView.axaml`.

**Traps:** duplicates of the same model for the form and the DTO; copying error text into a `TextBlock` instead of
`Field`; calling `Validate()` in every setter; assuming messages re-localize themselves.

**Verify:** test `HasErrors`, `GetErrors` per member, and the command's `CanExecute` after a failed
`ValidateAllProperties()`.
