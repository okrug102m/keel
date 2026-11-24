namespace Keel.Abstractions.Hosts;

/// <summary>
/// Internal contract: the framework passes the creating scope to a managed object.
/// </summary>
internal interface IServiceProviderHost
{
    void AttachServices(IServiceProvider provider);
}
