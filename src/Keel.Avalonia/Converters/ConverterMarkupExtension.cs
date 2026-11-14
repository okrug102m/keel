using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;

namespace Keel.Converters;

/// <summary>
/// Markup extension base for the converters: <c>IsVisible="{Binding IsBusy, Converter={conv:BoolToVisibility}}"</c>
/// without declaring the converter in resources first.
/// </summary>
/// <typeparam name="TConverter">Converter created for every use.</typeparam>
public abstract class ConverterMarkupExtension<TConverter> : MarkupExtension
  where TConverter : IValueConverter, new()
{
    /// <inheritdoc />
    public override object ProvideValue(IServiceProvider serviceProvider) => new TConverter();
}
