using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace Keel.Views;

/// <summary>
/// Placeholder of "nothing here yet": carries the title, the explanation and the command that fills the
/// emptiness, and has no look of its own.
/// </summary>
/// <remarks>
/// The look comes from the <c>Control.Template</c> of the application, which binds to these
/// properties; the framework ships no text, icon or colour. <see cref="IsActive"/> follows
/// <see cref="Title"/> until the application sets it explicitly.
/// </remarks>
public class EmptyState : ContentControl
{
    /// <summary>Headline of the placeholder.</summary>
    public static readonly StyledProperty<string?> TitleProperty =
      AvaloniaProperty.Register<EmptyState, string?>(nameof(Title));

    /// <summary>Explanation under the headline.</summary>
    public static readonly StyledProperty<string?> DescriptionProperty =
      AvaloniaProperty.Register<EmptyState, string?>(nameof(Description));

    /// <summary>Command that fills the emptiness.</summary>
    public static readonly StyledProperty<ICommand?> CommandProperty =
      AvaloniaProperty.Register<EmptyState, ICommand?>(nameof(Command));

    /// <summary>Caption of the button that runs <see cref="Command"/>.</summary>
    public static readonly StyledProperty<object?> CommandContentProperty =
      AvaloniaProperty.Register<EmptyState, object?>(nameof(CommandContent));

    /// <summary>Whether the placeholder is shown; follows <see cref="Title"/> until set by the application.</summary>
    public static readonly StyledProperty<bool> IsActiveProperty =
      AvaloniaProperty.Register<EmptyState, bool>(nameof(IsActive));

    private bool _explicit;
    private bool _updating;

    /// <summary>
    /// Creates the placeholder and makes its visibility follow <see cref="IsActive"/>.
    /// </summary>
    public EmptyState()
    {
        TitleProperty.Changed.AddClassHandler<EmptyState>((state, _) => state.OnTitleChanged());
        IsActiveProperty.Changed.AddClassHandler<EmptyState>((state, args) => state.OnIsActiveChanged(args.GetNewValue<bool>()));
        IsVisible = false;
    }

    /// <inheritdoc cref="TitleProperty" />
    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <inheritdoc cref="DescriptionProperty" />
    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <inheritdoc cref="CommandProperty" />
    public ICommand? Command
    {
        get => GetValue(CommandProperty);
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
        get => GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    private void OnTitleChanged()
    {
        if (_explicit)
        {
            return;
        }

        _updating = true;

        try
        {
            SetCurrentValue(IsActiveProperty, !string.IsNullOrEmpty(Title));
        }
        finally
        {
            _updating = false;
        }
    }

    private void OnIsActiveChanged(bool active)
    {
        if (!_updating)
        {
            _explicit = true;
        }

        IsVisible = active;
    }
}
