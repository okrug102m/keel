using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Autofac;
using FragmentManager.Abstractions;
using FragmentManager.Services;

namespace FragmentManager.Extensions
{
  internal static class FragmentManagerContainerBuilderExt
  {
    internal static void BuildContainer(
      this ConfigurableApplication app,
      Action<ContainerBuilder> configure)
    {
      var builder = new ContainerBuilder();
      configure(builder);
      RegisterFragmentManagerDependencies(builder);
      app.AppContainer = builder.Build();
    }

    private static void RegisterFragmentManagerDependencies(ContainerBuilder builder)
    {
      builder.RegisterType<NavigationService>().As<INavigationService>().SingleInstance();
      builder.RegisterType<FragmentService>().As<IFragmentService>().InstancePerLifetimeScope();
      builder.RegisterType<MessageService>().As<IMessengerService>().InstancePerLifetimeScope();

      var assemblies = CandidateAssemblies();
      builder.RegisterAssemblyTypes(assemblies).AssignableTo<IViewModel>().InstancePerLifetimeScope();
      builder.RegisterAssemblyTypes(assemblies).AssignableTo<IFragment>();
      builder.RegisterAssemblyTypes(assemblies)
        .AssignableTo<IWindowViewModel>()
        .OnActivated(args => (args.Instance as IWindowViewModel)?.OnCreated())
        .OnRelease(instance => (instance as IWindowViewModel)?.OnDestroy());
    }

    private static Assembly[] CandidateAssemblies()
    {
      var assemblies = new HashSet<Assembly>();
      var entryAssembly = Assembly.GetEntryAssembly();
      if (entryAssembly != null)
        assemblies.Add(entryAssembly);

      foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
      {
        if (assembly.IsDynamic || string.IsNullOrEmpty(assembly.Location))
          continue;

        assemblies.Add(assembly);
      }

      return assemblies.ToArray();
    }
  }
}
