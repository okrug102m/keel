using Keel.Abstractions;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// Registration paths: the compile-time one the generator writes, and the assembly scan kept for plugins.
/// </summary>
[Collection(KeelRuntimeSharedState.Name)]
public class RegistrationTests
{
    [Fact]
    public void AddKeel_WithARegistration_UsesItsTypes()
    {
        var services = new ServiceCollection();
        var registration = new TestRegistration();

        var types = services.AddKeel(registration);

        Assert.True(registration.Called);
        Assert.Equal([typeof(RegisteredScreen)], types);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<RegisteredScreen>(scope.ServiceProvider.GetRequiredService<RegisteredScreen>());
    }

    [Fact]
    public void AddKeel_WithARegistration_StillScansThePluginAssemblies()
    {
        var services = new ServiceCollection();
        var registration = new TestRegistration();

        var types = services.AddKeel(registration, typeof(TestScreen).Assembly);

        Assert.Contains(typeof(RegisteredScreen), types);
        Assert.Contains(typeof(TestScreen), types);
    }

    [Fact]
    public void ConfigureKeel_AppliesTheRuntimeSettings()
    {
        using var scope = RuntimeScope.With();

        _ = new ServiceCollection().ConfigureKeel(options => options.UnhandledError = _ => { });

        Assert.NotNull(KeelRuntime.UnhandledError);
    }

    /// <summary>
    /// Stands in for the code the generator writes: registers one screen and reports it as renderable.
    /// </summary>
    private sealed class TestRegistration : IKeelRegistration
    {
        public bool Called { get; private set; }

        public IReadOnlyList<Type> Register(IServiceCollection services)
        {
            Called = true;
            services.AddScoped<RegisteredScreen>();

            return [typeof(RegisteredScreen)];
        }
    }
}

/// <summary>
/// Screen the fake registration knows about; it is not found by the scan of the test assembly because the
/// fake registers it itself.
/// </summary>
public sealed class RegisteredScreen : Keel.ViewModels.ViewModel
{
}
