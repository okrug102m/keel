using FragmentManager.Abstractions;

namespace FragmentManager.Tests;

public class WindowViewModelTests
{
    [Fact]
    public void Current_IsNullBeforeNavigation()
    {
        var viewModel = new TestWindowViewModel(new FakeNavigationService());

        Assert.Null(viewModel.Current);
    }

    [Fact]
    public void Current_FollowsNavigatedEvent()
    {
        var navigation = new FakeNavigationService();
        var viewModel = new TestWindowViewModel(navigation);
        var screen = new TestScreen();

        navigation.RaiseNavigated(screen);

        Assert.Same(screen, viewModel.Current);
    }

    [Fact]
    public void OnDestroy_UnsubscribesFromNavigation()
    {
        var navigation = new FakeNavigationService();
        var viewModel = new TestWindowViewModel(navigation);

        viewModel.OnDestroy();

        Assert.False(navigation.HasSubscribers);
        Assert.Equal(1, viewModel.Destroyed);
    }
}
