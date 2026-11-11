using System.Windows;
using System.Windows.Controls;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Extensions;
using Keel.Models;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Wpf.Tests;

public sealed class TestApp : ConfigurableApplication
{
    /// <summary>
    /// Creates the single application instance of the test assembly and runs the startup path of
    /// <see cref="ConfigurableApplication"/>: the container, the scan and the data templates.
    /// </summary>
    public static TestApp Start()
    {
        var app = new TestApp
        {
            // The test assembly owns one application for the whole run; closing a test window must not
            // shut it down and clear Application.Current for the tests that follow.
            ShutdownMode = ShutdownMode.OnExplicitShutdown,
        };
        app.BuildContainer();
        app.UseDataTemplatesBuilderByAttributes();
        return app;
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<DetailsViewModel>();
    }
}

[View(typeof(HomeView))]
public sealed class HomeViewModel : ViewModel
{
    public int Destroyed { get; private set; }

    public override void OnDestroy() => Destroyed++;
}

[View(typeof(DetailsView))]
public sealed class DetailsViewModel : ViewModel
{
}

public sealed class HomeView : UserControl
{
}

public sealed class DetailsView : UserControl
{
}

[View(typeof(SampleFragmentView))]
public sealed class SampleFragment : Fragment
{
    public int Created { get; private set; }

    public int Destroyed { get; private set; }

    public override void OnCreated() => Created++;

    public override void OnDestroy() => Destroyed++;
}

public sealed class SampleFragmentView : UserControl
{
}

[View(typeof(TitledFragmentView))]
public sealed class TitledFragment : Fragment
{
    public TitledFragment(string title) => Title = title;

    public string Title { get; }
}

public sealed class TitledFragmentView : UserControl
{
}

public sealed class ShellViewModel : WindowViewModel
{
    public ShellViewModel(INavigationService navigationService)
        : base(navigationService)
    {
    }
}
