using Keel.Abstractions;
using Keel.Models;
using Keel.ViewModels;

namespace Keel.Tests;

public class TestFragment : Fragment
{
    public int Created { get; private set; }

    public int Paused { get; private set; }

    public int Resumed { get; private set; }

    public int Destroyed { get; private set; }

    public override void OnCreated() => Created++;

    public override void OnPause() => Paused++;

    public override void OnResume() => Resumed++;

    public override void OnDestroy() => Destroyed++;
}

public class OtherTestFragment : TestFragment
{
}

public class TestScreen : ViewModel
{
    public int Created { get; private set; }

    public int Paused { get; private set; }

    public int Resumed { get; private set; }

    public int Destroyed { get; private set; }

    public override void OnCreated() => Created++;

    public override void OnPause() => Paused++;

    public override void OnResume() => Resumed++;

    public override void OnDestroy() => Destroyed++;
}

public class OtherScreen : TestScreen
{
}

public sealed class FakeNavigationService : INavigationService
{
    public event Action<IViewModel>? Navigated;

    public bool CanGoBack { get; set; }

    public List<Type> NavigatedTo { get; } = new List<Type>();

    public int BackCalls { get; private set; }

    public bool HasSubscribers => Navigated != null;

    public void NavigateTo<T>(bool saveHistory = false) where T : IViewModel => NavigatedTo.Add(typeof(T));

    public void Back() => BackCalls++;

    public void RaiseNavigated(IViewModel viewModel) => Navigated?.Invoke(viewModel);
}

public sealed class TestWindowViewModel : WindowViewModel
{
    public TestWindowViewModel(INavigationService navigationService)
        : base(navigationService)
    {
    }

    public int Created { get; private set; }

    public int Destroyed { get; private set; }

    public override void OnCreated() => Created++;

    public override void OnDestroy()
    {
        Destroyed++;
        base.OnDestroy();
    }
}
