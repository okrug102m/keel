using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The application name: where it comes from, what it rejects and how the registration applies it.
/// </summary>
[Collection(KeelRuntimeSharedState.Name)]
public class ApplicationNameTests
{
    [Fact]
    public void AddKeel_AppliesTheNameFromTheOptions()
    {
        using var scope = RuntimeScope.With();

        _ = new ServiceCollection().AddKeel(
          options => options.ApplicationName = "Knot",
          typeof(ApplicationNameTests).Assembly);

        Assert.Equal("Knot", KeelRuntime.ApplicationName);
    }

    [Fact]
    public void ConfigureKeel_AppliesTheNameFromTheOptions()
    {
        using var scope = RuntimeScope.With();

        _ = new ServiceCollection().ConfigureKeel(options => options.ApplicationName = "Knot");

        Assert.Equal("Knot", KeelRuntime.ApplicationName);
    }

    [Fact]
    public void MissingAssembly_FallsBackToKeel()
    {
        Assert.Equal("Keel", ApplicationNameRules.Resolve(null));
    }

    [Fact]
    public void AssemblyName_IsTakenFromTheAssembly()
    {
        Assert.Equal("Keel.Tests", ApplicationNameRules.Resolve(typeof(ApplicationNameTests).Assembly));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" two ")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("a:b")]
    [InlineData("a*b")]
    [InlineData(".")]
    [InlineData("..")]
    public void InvalidName_IsRejectedWithAClearError(string name)
    {
        var options = new KeelOptions();

        var exception = Assert.Throws<ArgumentException>(() => options.ApplicationName = name);

        Assert.Contains("application name", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
