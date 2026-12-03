using System.Diagnostics.CodeAnalysis;
using Keel.Abstractions.Modules;
using Keel.Abstractions.Navigation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Services.Modules;

internal sealed class ModuleBuilder(
  IServiceCollection services,
  KeelComposition composition,
  ModuleRouteTable routes,
  ScreenFilterRegistry filters) : IKeelModuleBuilder
{
    private string? _lastScreenKey;
    private string? _lastScreenDefaultRoute;
    private string? _lastScreenRoute;
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    private Type? _lastScreenType;

    public IServiceCollection Services => services;

    public IKeelModuleBuilder Screen<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel>()
      where TViewModel : class, IViewModel
    {
        RegisterScoped<TViewModel>();
        _lastScreenKey = null;
        _lastScreenDefaultRoute = null;
        _lastScreenRoute = null;
        _lastScreenType = typeof(TViewModel);

        return this;
    }

    public IKeelModuleBuilder Fragment<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TFragment>()
      where TFragment : class, IFragment
    {
        services.TryAdd(
          ServiceDescriptor.Transient(
            typeof(TFragment),
            provider => RegistrationHelpers.CreateFragment(provider, typeof(TFragment))));
        composition.AddTypes([typeof(TFragment)]);
        ClearScreen();

        return this;
    }

    public IKeelModuleBuilder Dialog<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TDialog, TResult>()
      where TDialog : DialogViewModel<TResult>
    {
        RegisterScoped<TDialog>();
        ClearScreen();

        return this;
    }

    public IKeelModuleBuilder Overlay<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel, TResult>()
      where TViewModel : DialogViewModel<TResult>
    {
        RegisterScoped<TViewModel>();
        ClearScreen();

        return this;
    }

    public IKeelModuleBuilder Screen(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        routes.AddRoute(key, key);
        _lastScreenKey = key;
        _lastScreenDefaultRoute = key;
        _lastScreenRoute = key;
        _lastScreenType = null;

        return this;
    }

    public IKeelModuleBuilder Fragment(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        routes.AddFragment(key);
        ClearScreen();

        return this;
    }

    public IKeelModuleBuilder MapGroup(string prefix, Action<IScreenGroupBuilder> configure)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
        ArgumentNullException.ThrowIfNull(configure);
        configure(new ScreenGroupBuilder(this, prefix, filters));
        return this;
    }

    public IKeelModuleBuilder UseFilter<TFilter>() where TFilter : class, IScreenFilter
    {
        if (_lastScreenType is not null)
        {
            filters.AddScreen(_lastScreenType, _lastScreenRoute ?? _lastScreenDefaultRoute ?? string.Empty, typeof(TFilter));
        }
        else
        {
            filters.AddGlobal(typeof(TFilter));
        }
        return this;
    }

    public IKeelModuleBuilder Route(string route)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);

        if (_lastScreenKey is not null)
        {
            if (_lastScreenDefaultRoute is not null && !string.Equals(route, _lastScreenDefaultRoute, StringComparison.Ordinal))
            {
                routes.RemoveRoute(_lastScreenDefaultRoute);
            }

            routes.AddRoute(route, _lastScreenKey);
            _lastScreenDefaultRoute = null;
            _lastScreenRoute = route;
        }
        else if (_lastScreenType is not null)
        {
            routes.AddRoute(route, _lastScreenType);
            _lastScreenRoute = route;
        }
        else
        {
            throw new InvalidOperationException("Route follows Screen(...) only.");
        }

        return this;
    }

    private void ClearScreen()
    {
        _lastScreenKey = null;
        _lastScreenDefaultRoute = null;
        _lastScreenRoute = null;
        _lastScreenType = null;
    }

    internal void RouteFromGroup(string prefix, string? relative = null)
    {
        if (relative is null)
        {
            Route(prefix);

            return;
        }

        if (string.Equals(_lastScreenRoute, prefix, StringComparison.Ordinal))
        {
            routes.RemoveRoute(prefix);
        }

        Route(prefix + "/" + relative);
    }

    private void RegisterScoped<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] T>()
      where T : class
    {
        services.TryAddScoped<T>();
        composition.AddTypes([typeof(T)]);
    }
}
