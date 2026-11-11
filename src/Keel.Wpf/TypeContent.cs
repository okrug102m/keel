using System.Windows;
using Keel.Abstractions;

namespace Keel;

/// <summary>
/// Renders the fragment of a type: <c>&lt;keel:TypeContent Data="{x:Type vm:ChartViewModel}" /&gt;</c>.
/// One instance per type per screen, which is what a unique part of a screen needs.
/// </summary>
public class TypeContent : FragmentContent
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
      nameof(Data),
      typeof(Type),
      typeof(TypeContent),
      new PropertyMetadata(null, OnDataChanged));

    /// <summary>
    /// Fragment type to render, usually written as <c>{x:Type vm:ChartViewModel}</c>.
    /// </summary>
    public Type? Data
    {
        get => (Type?)GetValue(DataProperty);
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

    private static void OnDataChanged(DependencyObject obj, DependencyPropertyChangedEventArgs args)
    {
        ((TypeContent)obj).Update();
    }
}
