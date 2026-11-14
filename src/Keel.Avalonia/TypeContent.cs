using Avalonia;
using Keel.Abstractions;

namespace Keel;

/// <summary>
/// Renders the fragment of a type: <c>&lt;keel:TypeContent Data="{x:Type vm:ChartViewModel}" /&gt;</c>.
/// One instance per type per screen, which is what a unique part of a screen needs.
/// </summary>
public sealed class TypeContent : FragmentContent
{
    public static readonly StyledProperty<Type?> DataProperty =
      AvaloniaProperty.Register<TypeContent, Type?>(nameof(Data));

    /// <summary>
    /// Fragment type to render, usually written as <c>{x:Type vm:ChartViewModel}</c>.
    /// </summary>
    public Type? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    protected override void Update()
    {
        if (Data is not { } fragmentType)
        {
            Content = null;
            return;
        }

        Content = FindService<ITypedFragments>()?.GetOrCreate(fragmentType);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DataProperty)
        {
            Update();
        }
    }
}
