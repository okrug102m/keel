using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;

namespace Keel.Views;

/// <summary>
/// Two panes of one screen: the master — a list, usually — and the detail of what it holds. A wide or a normal
/// place shows them next to each other, a compact one shows the detail alone, so one markup serves a phone and
/// a desktop window without a second view model.
/// </summary>
/// <remarks>
/// <para>
/// The control owns the layout, not the data: <see cref="Detail"/> is whatever the view model puts there, and a
/// compact place is back to the master when it is <c>null</c>. <see cref="TryGoBack"/> reports that the compact
/// place has a detail to close instead of clearing it, so a one-way bound detail is never overwritten by a
/// control.
/// </para>
/// <para>
/// The shape is read from the width the control is arranged into, not from the platform: a phone in landscape,
/// a narrow window and a tablet in split screen are the same case.
/// </para>
/// </remarks>
public class MasterDetail : Panel
{
    /// <summary>Identifies the <see cref="Master"/> property.</summary>
    public static readonly StyledProperty<object?> MasterProperty =
      AvaloniaProperty.Register<MasterDetail, object?>(nameof(Master));

    /// <summary>Identifies the <see cref="Detail"/> property.</summary>
    public static readonly StyledProperty<object?> DetailProperty =
      AvaloniaProperty.Register<MasterDetail, object?>(nameof(Detail));

    /// <summary>Identifies the <see cref="MasterWidth"/> property.</summary>
    public static readonly StyledProperty<double> MasterWidthProperty =
      AvaloniaProperty.Register<MasterDetail, double>(nameof(MasterWidth), 320);

    /// <summary>Identifies the <see cref="SizeClass"/> property.</summary>
    public static readonly DirectProperty<MasterDetail, SizeClass> SizeClassProperty =
      AvaloniaProperty.RegisterDirect<MasterDetail, SizeClass>(nameof(SizeClass), control => control.SizeClass);

    /// <summary>Identifies the <see cref="CanGoBack"/> property.</summary>
    public static readonly DirectProperty<MasterDetail, bool> CanGoBackProperty =
      AvaloniaProperty.RegisterDirect<MasterDetail, bool>(nameof(CanGoBack), control => control.CanGoBack);

    private readonly ContentPresenter _master = new();
    private readonly ContentPresenter _detail = new();
    private SizeClass _sizeClass = SizeClass.Compact;
    private bool _canGoBack;

    /// <summary>Creates the control with its two panes.</summary>
    public MasterDetail()
    {
        _master.Bind(ContentPresenter.ContentProperty, this.GetObservable(MasterProperty));
        _detail.Bind(ContentPresenter.ContentProperty, this.GetObservable(DetailProperty));

        Children.Add(_master);
        Children.Add(_detail);
    }

    /// <summary>Raises when the compact place asks for the detail to be closed; the view model decides how.</summary>
    public event EventHandler? GoBackRequested;

    /// <summary>The pane that is always there: the list of the screen.</summary>
    public object? Master
    {
        get => GetValue(MasterProperty);
        set => SetValue(MasterProperty, value);
    }

    /// <summary>Pane of the selection; <c>null</c> means nothing is selected and the compact place shows the master.</summary>
    public object? Detail
    {
        get => GetValue(DetailProperty);
        set => SetValue(DetailProperty, value);
    }

    /// <summary>Width of the master pane when the two are next to each other.</summary>
    public double MasterWidth
    {
        get => GetValue(MasterWidthProperty);
        set => SetValue(MasterWidthProperty, value);
    }

    /// <summary>Class of the width the control was arranged into.</summary>
    public SizeClass SizeClass
    {
        get => _sizeClass;
        private set => SetAndRaise(SizeClassProperty, ref _sizeClass, value);
    }

    /// <summary>Whether the detail covers the master, which is the case only in a compact place.</summary>
    public bool CanGoBack
    {
        get => _canGoBack;
        private set => SetAndRaise(CanGoBackProperty, ref _canGoBack, value);
    }

    /// <summary>
    /// Asks the view model to close the detail; a wide place, and a compact one without a selection, do nothing.
    /// </summary>
    /// <returns><c>true</c> when the detail covers the master and the request was raised.</returns>
    public bool TryGoBack()
    {
        if (!CanGoBack)
        {
            return false;
        }

        GoBackRequested?.Invoke(this, EventArgs.Empty);

        return true;
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        // The panes depend on the width, so the shape is chosen before they are measured: a write during
        // arrange would leave the new panes unmeasured and cost another pass.
        var width = double.IsInfinity(availableSize.Width) ? Bounds.Width : availableSize.Width;

        Apply(width);

        var stacked = Stacked;
        var height = 0d;

        if (_master.IsVisible)
        {
            _master.Measure(new Size(stacked ? MasterWidth : availableSize.Width, availableSize.Height));
            height = Math.Max(height, _master.DesiredSize.Height);
        }

        if (_detail.IsVisible)
        {
            var rest = stacked ? Math.Max(0, availableSize.Width - MasterWidth) : availableSize.Width;

            _detail.Measure(new Size(rest, availableSize.Height));
            height = Math.Max(height, _detail.DesiredSize.Height);
        }

        var desiredWidth = stacked
          ? MasterWidth + _detail.DesiredSize.Width
          : Math.Max(_master.DesiredSize.Width, _detail.DesiredSize.Width);

        return new Size(desiredWidth, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        // The arranged width is the authority; after the measure above this is a comparison, not a write.
        Apply(finalSize.Width);

        if (Stacked)
        {
            var masterWidth = Math.Min(MasterWidth, finalSize.Width);

            if (_master.IsVisible)
            {
                _master.Arrange(new Rect(0, 0, masterWidth, finalSize.Height));
            }

            if (_detail.IsVisible)
            {
                _detail.Arrange(new Rect(masterWidth, 0, Math.Max(0, finalSize.Width - masterWidth), finalSize.Height));
            }
        }
        else
        {
            (_detail.IsVisible ? _detail : _master).Arrange(new Rect(finalSize));
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DetailProperty || change.Property == MasterProperty)
        {
            // The width may not have changed, but what the place shows has.
            Apply(Bounds.Width);
        }
    }

    private bool Stacked => _sizeClass != SizeClass.Compact;

    private void Apply(double width)
    {
        var size = SizeClassCalculator.For(width);
        var stacked = size != SizeClass.Compact;

        SizeClass = size;
        _master.IsVisible = stacked || Detail is null;
        _detail.IsVisible = Detail is not null;
        CanGoBack = !stacked && Detail is not null;
    }
}
