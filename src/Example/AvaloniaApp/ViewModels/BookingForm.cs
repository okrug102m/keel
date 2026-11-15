using System.ComponentModel.DataAnnotations;
using Keel.Attributes;
using Keel.Models;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// The form itself: every rule is an attribute on the member, so the generated setter judges the value and
/// <see cref="ValidatableBase"/> reports the message. It is a model of its own, because a screen is a
/// <c>ViewModel</c> and the form is what carries the errors.
/// </summary>
public sealed partial class BookingForm : ValidatableBase
{
    /// <summary>Creates the form with a valid number of seats and a hint under the fields.</summary>
    public BookingForm()
    {
        Seats = 3;
        Status = "Заполните поля — кнопка оживёт, когда форма станет валидной.";
        ErrorsChanged += (_, _) => OnPropertyChanged(nameof(Errors));
    }

    /// <summary>Name of the guest; the screen reader announces it from the attribute, not from the caption.</summary>
    [Observable]
    [Accessible("Имя")]
    [Required(ErrorMessage = "Имя обязательно")]
    public partial string? Name { get; set; }

    /// <summary>Address with a format rule.</summary>
    [Observable]
    [Accessible("Электронная почта")]
    [Required(ErrorMessage = "Почта обязательна")]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Похоже на адрес: name@example.com")]
    public partial string? Email { get; set; }

    /// <summary>Seats booked; the range is checked on every assignment.</summary>
    [Observable]
    [Accessible("Мест")]
    [Range(1, 100, ErrorMessage = "От 1 до 100")]
    public partial int Seats { get; set; }

    /// <summary>First field of the pair.</summary>
    [Observable]
    public partial string? Password { get; set; }

    /// <summary>
    /// Second field of the pair: typing in either one revalidates this member, so the message disappears as soon
    /// as the two match.
    /// </summary>
    [Observable]
    [CompareWith(nameof(Password), ErrorMessage = "Пароли не совпадают")]
    public partial string? Confirmation { get; set; }

    /// <summary>Line under the form: what the last submit did.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Every message of the form, for the pill that shows the state.</summary>
    public IReadOnlyList<string> Errors => GetErrors(null).Cast<string>().ToArray();

    /// <summary>
    /// Enabled only while the form is valid: the generator subscribes the command to the errors of the model.
    /// </summary>
    [Command(RequiresValid = true)]
    private void Submit() => Status = "Форма валидна, команда выполнена.";

    [Command]
    private void Reset()
    {
        ClearErrors();
        Name = null;
        Email = null;
        Password = null;
        Confirmation = null;
        Seats = 3;
        Status = "Поля очищены, ошибки сброшены.";
    }
}
