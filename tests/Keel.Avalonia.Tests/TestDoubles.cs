using Avalonia.Controls;
using Avalonia.Themes.Fluent;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Extensions;
using Keel.Models;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

public sealed class TestApp : ConfigurableApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<DetailsViewModel>();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();

        // Тема нужна поведениям, которые работают через шаблон контрола: без неё у ScrollViewer нет ни
        // содержимого, ни extent/viewport.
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
