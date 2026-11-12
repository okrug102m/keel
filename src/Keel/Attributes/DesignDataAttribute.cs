namespace Keel.Attributes;

/// <summary>
/// Names the factory that builds a sample of the class for the XAML designer, so a view can bind to real data
/// without a host application.
/// </summary>
/// <remarks>
/// The generator adds <c>public static T DesignInstance</c> filled from the factory; the markup uses
/// <c>d:DataContext="{x:Static vm:InboxViewModel.DesignInstance}"</c>. The factory must be <c>static</c>, take
/// no parameters and return the type itself; the instance is created once, so it must not do network or file
/// work.
/// </remarks>
/// <example>
/// <code>
/// [DesignData(nameof(CreateDesign))]
/// public sealed partial class InboxViewModel : ViewModel
/// {
///     public static InboxViewModel CreateDesign() => new();
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class DesignDataAttribute : Attribute
{
    /// <summary>
    /// Creates the attribute for the named factory.
    /// </summary>
    /// <param name="factoryName">Name of the static method that builds the sample.</param>
    public DesignDataAttribute(string factoryName)
    {
        ArgumentException.ThrowIfNullOrEmpty(factoryName);

        FactoryName = factoryName;
    }

    /// <summary>
    /// Name of the static method that returns the sample.
    /// </summary>
    public string FactoryName { get; }
}
