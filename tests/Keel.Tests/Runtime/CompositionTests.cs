using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class CompositionTests
{
    [Fact]
    public void TwoRegistrations_ComposeViewsRoutesAndDialogs()
    {
        var services = new ServiceCollection();
        services.AddKeel(FirstRegistration.Instance);
        services.AddKeel(SecondRegistration.Instance);

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });

        var views = provider.GetRequiredService<IViewTable>();
        Assert.True(views.TryResolve(typeof(FirstScreen), out var firstView));
        Assert.Equal(typeof(FirstView), firstView);
        Assert.True(views.TryResolve(typeof(SecondScreen), out var secondView));
        Assert.Equal(typeof(SecondView), secondView);

        var routes = provider.GetRequiredService<IRouteTable>();
        Assert.True(routes.TryResolve("first", out var firstScreen));
        Assert.Equal(typeof(FirstScreen), firstScreen);
        Assert.True(routes.TryResolve("second", out var secondScreen));
        Assert.Equal(typeof(SecondScreen), secondScreen);

        var dialogs = provider.GetRequiredService<IDialogTable>();
        Assert.True(dialogs.TryResolve("first-dialog", out var firstDialog));
        Assert.Equal(typeof(FirstDialog), firstDialog);
        Assert.True(dialogs.TryResolve("second-dialog", out var secondDialog));
        Assert.Equal(typeof(SecondDialog), secondDialog);
    }

    [Fact]
    public void TwoRegistrations_AggregateRenderableTypes()
    {
        var services = new ServiceCollection();
        var first = services.AddKeel(FirstRegistration.Instance);
        var second = services.AddKeel(SecondRegistration.Instance);

        Assert.Contains(typeof(FirstScreen), first);
        Assert.Contains(typeof(FirstScreen), second);
        Assert.Contains(typeof(SecondScreen), second);
        Assert.Equal(second.Count, second.Distinct().Count());
    }

    [Fact]
    public void SingleRegistration_KeepsTheRegisteredTableView()
    {
        var services = new ServiceCollection();
        services.AddKeel(FirstRegistration.Instance);

        using var provider = services.BuildServiceProvider();

        Assert.Same(FirstViews.Instance, provider.GetRequiredService<IViewTable>());
        Assert.Same(FirstRoutes.Instance, provider.GetRequiredService<IRouteTable>());
        Assert.Same(FirstDialogs.Instance, provider.GetRequiredService<IDialogTable>());
    }

    [Fact]
    public void ATableRegisteredAfterAddKeel_StillWins()
    {
        var services = new ServiceCollection();
        services.AddKeel();
        services.AddSingleton<IViewTable>(ClosingViews.Instance);

        using var provider = services.BuildServiceProvider();

        Assert.Same(ClosingViews.Instance, provider.GetRequiredService<IViewTable>());
    }

    [Fact]
    public void AnExternalTableAndAGeneratedTable_AreComposedWithTheSameLastWinsRule()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IViewTable>(ExternalViews.Instance);
        services.AddKeel(FirstRegistration.Instance);

        using var provider = services.BuildServiceProvider();
        var views = provider.GetRequiredService<IViewTable>();

        // The generated table is registered last, exactly as before: it wins for a duplicate type.
        Assert.True(views.TryResolve(typeof(FirstScreen), out var firstView));
        Assert.Equal(typeof(FirstView), firstView);

        // The external table still contributes the type only it knows.
        Assert.True(views.TryResolve(typeof(ExternalScreen), out var externalView));
        Assert.Equal(typeof(ExternalView), externalView);
    }

    [Fact]
    public void AddKeelWithoutTables_LeavesTheEmptyTable()
    {
        var services = new ServiceCollection();
        services.AddKeel();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<NoViews>(provider.GetRequiredService<IViewTable>());
        Assert.IsType<NoRoutes>(provider.GetRequiredService<IRouteTable>());
        Assert.IsType<NoDialogs>(provider.GetRequiredService<IDialogTable>());
    }

    [Fact]
    public void TheSameRegistrationTwice_DoesNotDuplicateTheSource()
    {
        var services = new ServiceCollection();
        services.AddKeel(FirstRegistration.Instance);
        services.AddKeel(FirstRegistration.Instance);

        using var provider = services.BuildServiceProvider();

        Assert.Same(FirstViews.Instance, provider.GetRequiredService<IViewTable>());
        Assert.Single(provider.GetServices<IViewTable>(), table => table is not NoViews);
    }

    private sealed class FirstRegistration : IKeelRegistration
    {
        public static FirstRegistration Instance { get; } = new();

        public IReadOnlyList<Type> Register(IServiceCollection services)
        {
            services.AddSingleton<IViewTable>(FirstViews.Instance);
            services.AddSingleton<IRouteTable>(FirstRoutes.Instance);
            services.AddSingleton<IDialogTable>(FirstDialogs.Instance);
            services.AddScoped<FirstScreen>();

            return [typeof(FirstScreen), typeof(FirstDialog)];
        }
    }

    private sealed class SecondRegistration : IKeelRegistration
    {
        public static SecondRegistration Instance { get; } = new();

        public IReadOnlyList<Type> Register(IServiceCollection services)
        {
            services.AddSingleton<IViewTable>(SecondViews.Instance);
            services.AddSingleton<IRouteTable>(SecondRoutes.Instance);
            services.AddSingleton<IDialogTable>(SecondDialogs.Instance);
            services.AddScoped<SecondScreen>();

            return [typeof(SecondScreen), typeof(SecondDialog)];
        }
    }

    public sealed class FirstScreen : ViewModel;
    public sealed class SecondScreen : ViewModel;
    public sealed class ExternalScreen : ViewModel;
    public sealed class FirstView;
    public sealed class SecondView;
    public sealed class ExternalView;
    public sealed class FirstDialog : DialogViewModel<object>;
    public sealed class SecondDialog : DialogViewModel<object>;

    private sealed class FirstViews : IViewTable
    {
        public static FirstViews Instance { get; } = new();

        public bool TryResolve(
          Type viewModelType,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
        {
            if (viewModelType == typeof(FirstScreen))
            {
                viewType = typeof(FirstView);

                return true;
            }

            viewType = null!;

            return false;
        }
    }

    private sealed class SecondViews : IViewTable
    {
        public static SecondViews Instance { get; } = new();

        public bool TryResolve(
          Type viewModelType,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
        {
            if (viewModelType == typeof(SecondScreen))
            {
                viewType = typeof(SecondView);

                return true;
            }

            viewType = null!;

            return false;
        }
    }

    private sealed class ExternalViews : IViewTable
    {
        public static ExternalViews Instance { get; } = new();

        public bool TryResolve(
          Type viewModelType,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
        {
            if (viewModelType == typeof(ExternalScreen))
            {
                viewType = typeof(ExternalView);

                return true;
            }

            if (viewModelType == typeof(FirstScreen))
            {
                viewType = typeof(ExternalView);

                return true;
            }

            viewType = null!;

            return false;
        }
    }

    private sealed class ClosingViews : IViewTable
    {
        public static ClosingViews Instance { get; } = new();

        public bool TryResolve(
          Type viewModelType,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
        {
            viewType = null!;

            return false;
        }
    }

    private sealed class FirstRoutes : IRouteTable
    {
        public static FirstRoutes Instance { get; } = new();

        public bool TryResolve(
          string route,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType)
        {
            if (route == "first")
            {
                viewModelType = typeof(FirstScreen);

                return true;
            }

            viewModelType = null!;

            return false;
        }
    }

    private sealed class SecondRoutes : IRouteTable
    {
        public static SecondRoutes Instance { get; } = new();

        public bool TryResolve(
          string route,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType)
        {
            if (route == "second")
            {
                viewModelType = typeof(SecondScreen);

                return true;
            }

            viewModelType = null!;

            return false;
        }
    }

    private sealed class FirstDialogs : IDialogTable
    {
        public static FirstDialogs Instance { get; } = new();

        public bool TryResolve(
          string route,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type dialogType)
        {
            if (route == "first-dialog")
            {
                dialogType = typeof(FirstDialog);

                return true;
            }

            dialogType = null!;

            return false;
        }
    }

    private sealed class SecondDialogs : IDialogTable
    {
        public static SecondDialogs Instance { get; } = new();

        public bool TryResolve(
          string route,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type dialogType)
        {
            if (route == "second-dialog")
            {
                dialogType = typeof(SecondDialog);

                return true;
            }

            dialogType = null!;

            return false;
        }
    }
}
