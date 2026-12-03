using Keel.Extensions.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests.Views;

public class BindByNameTests
{
    [Fact]
    public void ConventionPair_ComesFromTheGeneratedResolver()
    {
        var services = new ServiceCollection();
        services.AddKeel(Keel.Generated.KeelRegistration.Instance);
        services.BindByName<ConventionViewModel>();

        using var provider = services.BuildServiceProvider();

        Assert.True(provider.GetRequiredService<IViewTable>().TryResolve(typeof(ConventionViewModel), out var viewType));
        Assert.Equal(typeof(ConventionView), viewType);
    }

    [Fact]
    public void ExplicitPair_WinsOverTheAttribute()
    {
        var services = new ServiceCollection();
        services.AddKeel(Keel.Generated.KeelRegistration.Instance);
        services.BindByName<AttributeViewModel, ExplicitAttributeView>();

        using var provider = services.BuildServiceProvider();

        Assert.True(provider.GetRequiredService<IViewTable>().TryResolve(typeof(AttributeViewModel), out var viewType));
        Assert.Equal(typeof(ExplicitAttributeView), viewType);
    }

    [Fact]
    public void StringName_ResolvesThroughTheGeneratedResolver()
    {
        var services = new ServiceCollection();
        services.AddKeel(Keel.Generated.KeelRegistration.Instance);
        services.BindByName("FirstViewModel");

        using var provider = services.BuildServiceProvider();

        Assert.True(provider.GetRequiredService<IViewTable>().TryResolve(typeof(FirstViewModel), out var viewType));
        Assert.Equal(typeof(FirstView), viewType);
    }

    [Fact]
    public void UnknownStringName_FailsWithTheKnownNames()
    {
        var services = new ServiceCollection();
        services.AddKeel(Keel.Generated.KeelRegistration.Instance);
        services.BindByName("NoSuchViewModel");

        using var provider = services.BuildServiceProvider();

        var table = provider.GetRequiredService<IViewTable>();
        var error = Assert.Throws<InvalidOperationException>(() => table.TryResolve(typeof(FirstViewModel), out _));
        Assert.Contains("FirstViewModel", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void KeyedPair_IsAvailableFromTheKeyedTable()
    {
        var services = new ServiceCollection();
        services.AddKeel(Keel.Generated.KeelRegistration.Instance);
        services.Bind("first", typeof(FirstViewModel), typeof(FirstView));

        using var provider = services.BuildServiceProvider();
        var table = provider.GetRequiredService<IKeyedViewTable>();

        Assert.Contains("first", table.Keys);
        Assert.True(table.TryResolve("first", out var viewModelType, out var viewType));
        Assert.Equal(typeof(FirstViewModel), viewModelType);
        Assert.Equal(typeof(FirstView), viewType);
    }

    [Fact]
    public void SecondPairForTheSameType_IsRejected()
    {
        var services = new ServiceCollection();
        services.BindByName<FirstViewModel, FirstView>();

        var error = Assert.Throws<InvalidOperationException>(() => services.BindByName<FirstViewModel, OtherFirstView>());

        Assert.Contains("Replace", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingResolver_FailsWhenTheTableIsResolved()
    {
        var services = new ServiceCollection();
        services.BindByName<ConventionViewModel>();

        using var provider = services.BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IViewTable>());
    }
}

public sealed class FirstViewModel : ViewModel;
public sealed class FirstView;
public sealed class OtherFirstView;

[View(typeof(AttributeView))]
public sealed class AttributeViewModel : ViewModel;
public sealed class AttributeView;
public sealed class ExplicitAttributeView;

public sealed class ConventionViewModel : ViewModel;
public sealed class ConventionView;
