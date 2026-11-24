namespace Keel.Extensions.Application;

public static class CommonAppExt
{
    /// <summary>
    /// Loads assemblies referenced by the assemblies already loaded in the domain, so that the scan
    /// sees view models from projects that are not touched at startup yet.
    /// </summary>
    public static void ForceLoadAssemblies(this ConfigurableApplication app)
    {
        AssemblyLoader.ForceLoadReferencedAssemblies();
    }
}
