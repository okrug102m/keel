using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Keel.Views;

/// <summary>
/// Placeholder of "nothing here yet": carries the title, the explanation and the command that fills the
/// emptiness, and has no look of its own.
/// </summary>
/// <remarks>
/// The look comes from the <see cref="Control.Template"/> of the application, which binds to these properties;
/// the framework ships no text, icon or colour. <see cref="IsActive"/> follows <see cref="Title"/> until the
/// application sets it explicitly.
/// </remarks>
public class EmptyState : ContentControl
{
    /// <summary>Headline of the placeholder.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
      nameof(Title),
      typeof(string),
      typeof(EmptyState),
      new PropertyMetadata(null, OnTitleChanged));

    /// <summary>Explanation under the headline.</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
      nameof(Description),
      typeof(string),
      typeof(EmptyState),
      new PropertyMetadata(null));

    /// <summary>Command that fills the emptiness.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
      nameof(Command),
      typeof(ICommand),
      typeof(EmptyState),
      new PropertyMetadata(null));

    /// <summary>Caption of the button that runs <see cref="Command"/>.</summary>
    public static readonly DependencyProperty CommandContentProperty = DependencyProperty.Register(
      nameof(CommandContent),
      typeof(object),
      typeof(EmptyState),
      new PropertyMetadata(null));

    /// <summary>Whether the placeholder is shown; follows <see cref="Title"/> until set by the application.</summary>
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
      nameof(IsActive),
      typeof(bool),
      typeof(EmptyState),
      new PropertyMetadata(false, OnIsActiveChanged));

    private bool _explicit;
    private bool _updating;

    /// <inheritdoc cref="TitleProperty" />
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <inheritdoc cref="DescriptionProperty" />
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <inheritdoc cref="CommandProperty" />
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <inheritdoc cref="CommandContentProperty" />
    public object? CommandContent
    {
        get => GetValue(CommandContentProperty);
        set => SetValue(CommandContentProperty, value);
    }

    /// <inheritdoc cref="IsActiveProperty" />
    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    private static void OnTitleChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        _ = args;

        if (target is not EmptyState state || state._explicit)
        {
            return;
        }

        state._updating = true;

        try
        {
            state.IsActive = !string.IsNullOrEmpty(state.Title);
        }
        finally
        {
            state._updating = false;
        }
    }

    private static void OnIsActiveChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not EmptyState state)
        {
            return;
        }

        if (!state._updating)
        {
            state._explicit = true;
        }

        state.Visibility = args.NewValue is true ? Visibility.Visible : Visibility.Collapsed;
    }
}
