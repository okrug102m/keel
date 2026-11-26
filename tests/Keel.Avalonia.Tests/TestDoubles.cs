using Avalonia.Controls;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

public sealed class TestApp : ConfigurableApplication
{
    public TestApp()
    {
        // The headless dispatcher prints an unhandled exception and keeps pumping; a test run would stay
        // green while the UI thread was broken. Killing the host makes the run fail instead.
        Dispatcher.UIThread.UnhandledException += (_, args) =>
        {
            args.Handled = false;
            Environment.FailFast("Unhandled exception on the Avalonia UI thread.", args.Exception);
        };
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IViewTable>(TestViewTable.Instance);
        services.AddScoped<DetailsViewModel>();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();

        // Behaviors that work through a control template need a theme: without one a ScrollViewer has
        // neither content nor extent/viewport.
        Styles.Add(new FluentTheme());

        this.UseDataTemplatesBuilderByAttributes();
    }
}

[View(typeof(HomeView))]
public sealed class HomeViewModel : ViewModel
{
    public int Created { get; private set; }

    public int Destroyed { get; private set; }

    public override void OnCreated() => Created++;

    public override void OnDestroy() => Destroyed++;
}

[View(typeof(DetailsView))]
public sealed class DetailsViewModel : ViewModel
{
    public int Destroyed { get; private set; }

    public override void OnDestroy() => Destroyed++;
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
    public TitledFragment(string title)
    {
        Title = title;
    }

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

[View(typeof(NeedsServiceView))]
public sealed class NeedsServiceViewModel : ViewModel
{
}

public sealed class ViewDependency
{
    public ViewDependency(string value)
    {
        Value = value;
    }

    public string Value { get; }
}

public sealed class NeedsServiceView : UserControl
{
    public NeedsServiceView(ViewDependency dependency)
    {
        Dependency = dependency;
    }

    public ViewDependency Dependency { get; }
}
