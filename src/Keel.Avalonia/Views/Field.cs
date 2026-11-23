using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Metadata;
using Avalonia.VisualTree;
using Keel.Abstractions;

namespace Keel.Views;

/// <summary>
/// One form row: the caption, the editor and the message the view model reports for that member, so a screen
/// declares a field once instead of five controls and a copy of the error text:
/// <c>&lt;keel:Field Member="Number" Label="Number"&gt;&lt;TextBox/&gt;&lt;/keel:Field&gt;</c>.
/// </summary>
/// <remarks>
/// <para>
/// The message is read from <see cref="System.ComponentModel.INotifyDataErrorInfo"/> of the data context —
/// <c>ValidatableBase</c> is such a context — so the view does not decide what is wrong, it only shows it. The
/// caption gets a mark when <see cref="Required"/> is set: the control does not reflect over the attributes of
/// the member, because reflection is the first thing a trimmed mobile build loses.
/// </para>
/// <para>
/// The look belongs to the application: the caption and the message carry the <c>keel-field-label</c> and
/// <c>keel-field-error</c> classes, which a style reaches without a template of its own.
/// </para>
/// </remarks>
public class Field : Panel
{
    /// <summary>Identifies the <see cref="Editor"/> property.</summary>
    public static readonly StyledProperty<object?> EditorProperty =
      AvaloniaProperty.Register<Field, object?>(nameof(Editor));

    /// <summary>Identifies the <see cref="Label"/> property.</summary>
    public static readonly StyledProperty<string?> LabelProperty =
      AvaloniaProperty.Register<Field, string?>(nameof(Label));

    /// <summary>Identifies the <see cref="Member"/> property.</summary>
    public static readonly StyledProperty<string?> MemberProperty =
      AvaloniaProperty.Register<Field, string?>(nameof(Member));

    /// <summary>Identifies the <see cref="Required"/> property.</summary>
    public static readonly StyledProperty<bool> RequiredProperty =
      AvaloniaProperty.Register<Field, bool>(nameof(Required));

    /// <summary>Identifies the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty =
      AvaloniaProperty.Register<Field, double>(nameof(Spacing), 4);

    /// <summary>Identifies the <see cref="HasError"/> property.</summary>
    public static readonly DirectProperty<Field, bool> HasErrorProperty =
      AvaloniaProperty.RegisterDirect<Field, bool>(nameof(HasError), field => field.HasError);

    /// <summary>Identifies the <see cref="Error"/> property.</summary>
    public static readonly DirectProperty<Field, string?> ErrorProperty =
      AvaloniaProperty.RegisterDirect<Field, string?>(nameof(Error), field => field.Error);

    private readonly TextBlock _label = new();
    private readonly ContentPresenter _presenter = new();
    private readonly TextBlock _error = new();
    private System.ComponentModel.INotifyDataErrorInfo? _observed;
    private bool _hasError;
    private string? _errorText;

    /// <summary>Creates the row with its three parts.</summary>
    public Field()
    {
        _label.Classes.Add("keel-field-label");
        _error.Classes.Add("keel-field-error");

        _presenter.Bind(ContentPresenter.ContentProperty, this.GetObservable(EditorProperty));

        Children.Add(_label);
        Children.Add(_presenter);
        Children.Add(_error);

        // The caption labels the row: a screen reader announces the caption of the group it enters.
        AutomationProperties.SetLabeledBy(this, _label);
    }

    /// <summary>The editor of the row: the control the user types into.</summary>
    [Content]
    public object? Editor
    {
        get => GetValue(EditorProperty);
        set => SetValue(EditorProperty, value);
    }

    /// <summary>Caption of the row.</summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>Name of the member the row shows, as the data context reports it in its errors.</summary>
    public string? Member
    {
        get => GetValue(MemberProperty);
        set => SetValue(MemberProperty, value);
    }

    /// <summary>Whether the caption carries the mark of a mandatory field.</summary>
    public bool Required
    {
        get => GetValue(RequiredProperty);
        set => SetValue(RequiredProperty, value);
    }

    /// <summary>Gap between the parts of the row.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>Whether the data context reports a message for <see cref="Member"/>.</summary>
    public bool HasError
    {
        get => _hasError;
        private set => SetAndRaise(HasErrorProperty, ref _hasError, value);
    }

    /// <summary>First message the data context reports for <see cref="Member"/>; <c>null</c> when it is valid.</summary>
    public string? Error
    {
        get => _errorText;
        private set => SetAndRaise(ErrorProperty, ref _errorText, value);
    }

    /// <summary>
    /// Puts the keyboard into the editor of the first row that reports a message, the way a submit handler
    /// wants it; the row is scrolled into view before the focus moves.
    /// </summary>
    /// <param name="scope">Container whose rows are searched, in the order they are drawn.</param>
    /// <returns><c>true</c> when a row with a message took the focus.</returns>
    public static bool FocusFirstInvalid(Control scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        foreach (var field in scope.GetVisualDescendants().OfType<Field>())
        {
            if (field.HasError && field.FocusEditor())
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // The data context may have changed while the row was out of the tree: it followed nothing then.
        Subscribe(DataContext);
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // A view model outlives its view, so the row lets go of it together with the tree.
        Subscribe(null);

        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (this.IsAttachedToVisualTree())
        {
            Subscribe(DataContext);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == MemberProperty || change.Property == RequiredProperty || change.Property == LabelProperty)
        {
            Refresh();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var spacing = Spacing;

        _label.Measure(availableSize);
        _presenter.Measure(availableSize);

        var height = _label.DesiredSize.Height + spacing + _presenter.DesiredSize.Height;
        var width = Math.Max(_label.DesiredSize.Width, _presenter.DesiredSize.Width);

        if (HasError)
        {
            _error.Measure(availableSize);
            height += spacing + _error.DesiredSize.Height;
            width = Math.Max(width, _error.DesiredSize.Width);
        }

        return new Size(width, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var spacing = Spacing;
        var top = 0d;

        _label.Arrange(new Rect(0, top, finalSize.Width, _label.DesiredSize.Height));
        top += _label.DesiredSize.Height + spacing;

        var editorHeight = finalSize.Height - top - (HasError ? _error.DesiredSize.Height + spacing : 0);

        _presenter.Arrange(new Rect(0, top, finalSize.Width, Math.Max(0, editorHeight)));
        top += Math.Max(0, editorHeight) + spacing;

        if (HasError)
        {
            _error.Arrange(new Rect(0, top, finalSize.Width, _error.DesiredSize.Height));
        }

        return finalSize;
    }

    private void Subscribe(object? dataContext)
    {
        var state = dataContext as System.ComponentModel.INotifyDataErrorInfo;

        if (ReferenceEquals(_observed, state))
        {
            return;
        }

        if (_observed is not null)
        {
            _observed.ErrorsChanged -= OnErrorsChanged;
        }

        _observed = state;

        if (_observed is not null)
        {
            _observed.ErrorsChanged += OnErrorsChanged;
        }

        Refresh();
    }

    private void OnErrorsChanged(object? sender, System.ComponentModel.DataErrorsChangedEventArgs args)
    {
        if (string.IsNullOrEmpty(Member) || string.Equals(args.PropertyName, Member, StringComparison.Ordinal))
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        _label.Text = Required && !string.IsNullOrEmpty(Label) ? $"{Label} *" : Label;
        Error = FirstMessage();
        HasError = Error is not null;
        _error.Text = Error;
        _error.IsVisible = HasError;
        Announce();
        InvalidateMeasure();
    }

    private void Announce()
    {
        // The view model may name the member for a screen reader; otherwise the caption is the name, and the
        // message the data context reports becomes the help text, so the two never drift apart.
        AutomationProperties.SetName(this, AccessibleName() ?? Label);
        AutomationProperties.SetHelpText(this, Error);
        AutomationProperties.SetIsRequiredForForm(this, Required);
    }

    private string? AccessibleName()
    {
        return DataContext is IAccessibleNames names && !string.IsNullOrEmpty(Member)
          ? names.NameFor(Member)
          : null;
    }

    private string? FirstMessage()
    {
        if (_observed is null || string.IsNullOrEmpty(Member))
        {
            return null;
        }

        foreach (var message in _observed.GetErrors(Member))
        {
            if (message is not null)
            {
                return message.ToString();
            }
        }

        return null;
    }

    private bool FocusEditor()
    {
        foreach (var control in _presenter.GetVisualDescendants().OfType<Control>())
        {
            if (control is not InputElement { Focusable: true } || !control.IsEffectivelyVisible)
            {
                continue;
            }

            control.BringIntoView();
            control.Focus();

            return true;
        }

        return false;
    }
}
