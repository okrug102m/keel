using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;

namespace Keel.Converters;

/// <summary>
/// Markup extension base for the converters: <c>Visibility="{Binding IsBusy, Converter={conv:BoolToVisibility}}"</c>
/// without declaring the converter in resources first.
/// </summary>
/// <typeparam name="TConverter">Converter created for every use.</typeparam>
public abstract class ConverterMarkupExtension<TConverter> : MarkupExtension
  where TConverter : IValueConverter, new()
{
    /// <inheritdoc />
    public override object ProvideValue(IServiceProvider serviceProvider) => new TConverter();
}


/// <summary><c>{conv:InverseBool}</c>.</summary>
public sealed class InverseBool : ConverterMarkupExtension<InverseBoolConverter>;

/// <summary><c>{conv:BoolToVisibility}</c>.</summary>
public sealed class BoolToVisibility : ConverterMarkupExtension<BoolToVisibilityConverter>;

/// <summary><c>{conv:NullToBool}</c>.</summary>
public sealed class NullToBool : ConverterMarkupExtension<NullToBoolConverter>;

/// <summary><c>{conv:NullToVisibility}</c>.</summary>
public sealed class NullToVisibility : ConverterMarkupExtension<NullToVisibilityConverter>;

/// <summary><c>{conv:StringEmptyToBool}</c>.</summary>
public sealed class StringEmptyToBool : ConverterMarkupExtension<StringEmptyToBoolConverter>;

/// <summary><c>{conv:EnumToBool}</c>.</summary>
public sealed class EnumToBool : ConverterMarkupExtension<EnumToBoolConverter>;

/// <summary><c>{conv:Compare}</c>.</summary>
public sealed class Compare : ConverterMarkupExtension<CompareConverter>;

/// <summary><c>{conv:ByteSize}</c>.</summary>
public sealed class ByteSize : ConverterMarkupExtension<ByteSizeConverter>;
