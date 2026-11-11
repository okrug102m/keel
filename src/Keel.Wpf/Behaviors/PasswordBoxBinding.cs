using System.Windows;
using System.Windows.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Two-way binding for <see cref="PasswordBox.Password"/>, which is not a dependency property:
/// <c>keel:PasswordBoxBinding.BoundPassword="{Binding Password, Mode=TwoWay}"</c>. The box never stores the
/// text in a dependency property of its own, and a re-entrancy guard keeps the two sides from fighting.
/// </summary>
public static class PasswordBoxBinding
{
    /// <summary>Password mirrored into the view model.</summary>
    public static readonly DependencyProperty BoundPasswordProperty =
      DependencyProperty.RegisterAttached(
        "BoundPassword",
        typeof(string),
        typeof(PasswordBoxBinding),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnBoundPasswordChanged));

    private static readonly DependencyProperty UpdatingProperty =
      DependencyProperty.RegisterAttached("Updating", typeof(bool), typeof(PasswordBoxBinding), new PropertyMetadata(false));

    /// <summary>Reads the bound password.</summary>
    public static string GetBoundPassword(DependencyObject target) => target.GetValue(BoundPasswordProperty) as string ?? string.Empty;

    /// <summary>Sets the bound password.</summary>
    public static void SetBoundPassword(DependencyObject target, string? value) => target.SetValue(BoundPasswordProperty, value ?? string.Empty);

    private static void OnBoundPasswordChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not PasswordBox box)
        {
            return;
        }

        box.PasswordChanged -= OnPasswordChanged;

        if (args.NewValue is string password && !(bool)box.GetValue(UpdatingProperty))
        {
            box.Password = password;
        }

        box.PasswordChanged += OnPasswordChanged;
    }

    private static void OnPasswordChanged(object sender, RoutedEventArgs args)
    {
        _ = args;

        if (sender is not PasswordBox box)
        {
            return;
        }

        box.SetValue(UpdatingProperty, true);
        SetBoundPassword(box, box.Password);
        box.SetValue(UpdatingProperty, false);
    }
}
