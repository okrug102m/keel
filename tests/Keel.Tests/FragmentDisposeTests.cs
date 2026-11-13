using Keel.Models;

namespace Keel.Tests;

/// <summary>
/// A fragment owns disposable fields (a debouncer, a timer), so it is <see cref="IDisposable"/>: disposing it is
/// the same hook the framework uses when the screen is gone.
/// </summary>
public class FragmentDisposeTests
{
    [Fact]
    public void DisposedFragment_RunsItsDestroyHook()
    {
        var fragment = new DisposableFragment();

        fragment.Dispose();

        Assert.True(fragment.Destroyed);
    }

    [Fact]
    public void FragmentIsDisposable_ForTheAnalyzers()
    {
        using var fragment = new DisposableFragment();
        var disposable = fragment as IDisposable;

        Assert.NotNull(disposable);
    }
}

public sealed class DisposableFragment : Fragment
{
    public bool Destroyed { get; private set; }

    public override void OnDestroy()
    {
        Destroyed = true;
        base.OnDestroy();
    }
}
