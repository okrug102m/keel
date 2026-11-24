using System.Diagnostics.CodeAnalysis;
using System.Reflection;


namespace Keel.Extensions.Loading;

public static class AssemblyLoader
{
    /// <summary>
    /// Loads assemblies referenced by the assemblies already in the domain, so assembly scanning sees
    /// view models from projects that nothing has touched yet. Assemblies that cannot be loaded are
    /// skipped: they are skipped by the scan as well.
    /// </summary>
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "Loading referenced assemblies by name is the point of this helper; a trimmed app keeps the assemblies it uses.")]
    public static void ForceLoadReferencedAssemblies()
    {
        var domain = AppDomain.CurrentDomain;
        var loaded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var assembly in domain.GetAssemblies())
        {
            var name = assembly.GetName().Name;
            if (name is not null)
            {
                loaded.Add(name);
            }
        }

        foreach (var assembly in domain.GetAssemblies())
        {
            AssemblyName[] references;
            try
            {
                references = assembly.GetReferencedAssemblies();
            }
            catch (Exception exception) when (exception is FileNotFoundException or FileLoadException or BadImageFormatException)
            {
                // A reference that cannot be read is not a reference that can be loaded.
                continue;
            }

            foreach (var reference in references)
            {
                if (reference.Name is null || loaded.Contains(reference.Name))
                {
                    continue;
                }

                try
                {
                    domain.Load(reference);
                    loaded.Add(reference.Name);
                }
                catch (Exception exception) when (exception is FileNotFoundException or FileLoadException or BadImageFormatException)
                {
                    // Optional or missing dependency: the scan skips it as well.
                }
            }
        }
    }
}
