using Avalonia.Controls;
using Keel.Abstractions;
using Keel.Views;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The work-area host: it shows the current screen of the stack it is given and holds no subscription once it
/// leaves the tree.
/// </summary>
public class NavigationHostTests
{
    [Fact]
    public void ShowsTheCurrentScreenAndFollowsNavigation() => AvaloniaTestHost.Run(() =>
    {
        var service = new TestNavigationService();
        var host = new NavigationHost { Service = service };
        var window = new Window { Content = host };
        window.Show();

        var home = new HomeViewModel();
        service.Show(home);

        Assert.Same(home, host.Content);
    });

    [Fact]
    public void StartsWithTheScreenThatIsAlreadyOpen() => AvaloniaTestHost.Run(() =>
    {
        var service = new TestNavigationService();
        var home = new HomeViewModel();
        service.Show(home);

        var host = new NavigationHost { Service = service };
        var window = new Window { Content = host };
        window.Show();

        Assert.Same(home, host.Content);
    });

    [Fact]
    public void UnsubscribesWhenDetached() => AvaloniaTestHost.Run(() =>
    {
        var service = new TestNavigationService();
        var host = new NavigationHost { Service = service };
        var window = new Window { Content = host };
        window.Show();

        Assert.True(service.HasSubscribers);

        window.Content = null;

        Assert.False(service.HasSubscribers);
    });

    [Fact]
    public void ResubscribesToANewService() => AvaloniaTestHost.Run(() =>
    {
        var first = new TestNavigationService();
        var second = new TestNavigationService();
        var host = new NavigationHost { Service = first };
        var window = new Window { Content = host };
        window.Show();

        host.Service = second;

        Assert.False(first.HasSubscribers);
        Assert.True(second.HasSubscribers);
    });

    /// <summary>
    /// Minimal stack: the host only needs <see cref="Navigated"/> and <see cref="Current"/>.
    /// </summary>
    private sealed class TestNavigationService : INavigationService
    {
        public event Action<IViewModel>? Navigated;

        public bool CanGoBack => false;

        public IViewModel? Current { get; private set; }

        public bool HasSubscribers => Navigated is not null;

        public void NavigateTo<T>(bool saveHistory = false) where T : IViewModel
        {
        }

        public void Back()
        {
        }

        public void Show(IViewModel viewModel)
        {
            Current = viewModel;
            Navigated?.Invoke(viewModel);
        }
    }
}
