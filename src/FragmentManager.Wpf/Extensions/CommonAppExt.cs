using System;
using System.Collections.Generic;
using System.Reflection;

namespace FragmentManager.Extensions
{
  public static class CommonAppExt
  {
    /// <summary>
    /// Loads assemblies referenced by the assemblies already loaded in the domain, so that
    /// container scanning sees view models from projects that are not touched at startup yet.
    /// Assemblies that cannot be loaded are skipped.
    /// </summary>
    public static void ForceLoadAssemblies(this ConfigurableApplication app)
    {
      var appDomain = AppDomain.CurrentDomain;
      var loaded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

      foreach (var assembly in appDomain.GetAssemblies())
      {
        var name = assembly.GetName().Name;
        if (name != null)
          loaded.Add(name);
      }

      foreach (var assembly in appDomain.GetAssemblies())
      {
        AssemblyName[] references;
        try
        {
          references = assembly.GetReferencedAssemblies();
        }
        catch (Exception)
        {
          continue;
        }

        foreach (var reference in references)
        {
          if (reference.Name == null || loaded.Contains(reference.Name))
            continue;

          try
          {
            appDomain.Load(reference);
            loaded.Add(reference.Name);
          }
          catch (Exception)
          {
            // Optional or missing dependency: registration will skip it as well.
          }
        }
      }
    }
  }
}
