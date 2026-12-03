namespace Keel.Attributes;

/// <summary>
/// Declares a module: a class that registers its screens, fragments and services through
/// <c>IKeelModuleBuilder</c>, or an assembly that gets a generated <c>Add&lt;Name&gt;Module</c> extension.
/// The name is unique in the application and is not a route.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class KeelModuleAttribute : Attribute
{
    /// <summary>Declares a module with a name.</summary>
    /// <param name="name">Unique name of the module.</param>
    public KeelModuleAttribute(string name)
    {
        Name = name;
    }

    /// <summary>Unique name of the module.</summary>
    public string Name { get; }

    /// <summary>Names of modules this one needs; they are configured first.</summary>
    public string[] DependsOn { get; set; } = [];
}
