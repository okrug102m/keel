using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The desktop head keeps the no-op background session: a window and a page end with the work, and no platform
/// package below Avalonia replaces the port.
/// </summary>
public class BackgroundSessionRegistrationTests
{
    [Fact]
    public void AddKeelAvalonia_LeavesTheNoopSession()
    {
        var services = new ServiceCollection();
        services.AddKeelAvalonia();

        using var provider = services.BuildServiceProvider();
        var session = provider.GetRequiredService<IBackgroundSession>();

        Assert.IsType<NoopBackgroundSession>(session);
        Assert.False(session.IsSupported);
    }
}
