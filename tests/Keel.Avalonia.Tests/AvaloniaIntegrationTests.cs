using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

[assembly: AvaloniaTestApplication(typeof(Keel.Avalonia.Tests.TestApp))]

namespace Keel.Avalonia.Tests;

/// <summary>
/// Runs the Avalonia layer headless: no windowing system, no UI thread of the test runner.
/// The session owns a single application instance per test assembly and marshals every call to it.
/// </summary>
public class AvaloniaIntegrationTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(AvaloniaIntegrationTests).Assembly);

    private static T Run<T>(Func<T> action)
    {
        return Session.Dispatch(
            () =>
            {
                var app = (TestApp)Application.Current!;
                if (app.AppContainer == null)
                {
                    app.OnFrameworkInitializationCompleted();
                }

                return action();
            },
            CancellationToken.None).GetAwaiter().GetResult();
    }

    private static void Run(Action action) => Run(() =>
    {
        action();
        return true;
    });

    [Fact]
    public void Templates_ComeFromTheViewAttribute()
    {
        Run(() =>
        {
            var templates = ((Application)Application.Current!).DataTemplates.OfType<ViewDataTemplate>().ToList();

            Assert.Contains(templates, t => t.ViewModelType == typeof(HomeViewModel) && t.ViewType == typeof(HomeView));
            Assert.Contains(templates, t => t.ViewModelType == typeof(DetailsViewModel) && t.ViewType == typeof(DetailsView));
        });
    }

    [Fact]
    public void Navigation_RendersTheScreenWithItsView()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;
            var navigation = app.AppContainer!.GetRequiredService<INavigationService>();

            var content = new ContentControl();
            content.Bind(ContentControl.ContentProperty, new Binding(nameof(ShellViewModel.Current))
            {
                Source = app.AppContainer!.GetRequiredService<ShellViewModel>()
            });

            var window = new Window { Content = content, Width = 400, Height = 300 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            navigation.NavigateTo<HomeViewModel>();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            Assert.Single(window.GetVisualDescendants().OfType<HomeView>());
            Assert.NotNull(content.Content);
        });
    }

    [Fact]
    public void Back_DestroysTheScreenAndReturnsToThePreviousOne()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;
            var navigation = app.AppContainer!.GetRequiredService<INavigationService>();
            _ = app.AppContainer!.GetRequiredService<ShellViewModel>();   // subscribes to Navigated

            navigation.NavigateTo<HomeViewModel>(saveHistory: true);
            navigation.NavigateTo<DetailsViewModel>(saveHistory: true);
            var details = Assert.IsType<DetailsViewModel>(GetCurrent());

            navigation.Back();

            Assert.Equal(1, details.Destroyed);
            Assert.IsType<HomeViewModel>(GetCurrent());
        });
    }

    [Fact]
    public void Fragments_AreCachedPerScope_ByType()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;
            using var scope = app.AppContainer!.CreateScope();
            var fragments = scope.ServiceProvider.GetRequiredService<IFragmentService>();

            var first = fragments.GetOrCreate<SampleFragment>();
            var second = fragments.GetOrCreate<SampleFragment>();

            Assert.Same(first, second);
            Assert.Equal(1, first.Created);
            Assert.Same(first, fragments.Require<SampleFragment>());
            Assert.Single(fragments.Fragments);

            Assert.True(fragments.Remove<SampleFragment>());
            Assert.Equal(1, first.Destroyed);
            Assert.Empty(fragments.Fragments);
        });
    }

    [Fact]
    public void KeelContent_RendersTheFragmentFoundByType()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;
            var navigation = app.AppContainer!.GetRequiredService<INavigationService>();
            _ = app.AppContainer!.GetRequiredService<ShellViewModel>();

            navigation.NavigateTo<HomeViewModel>();

            var content = new KeelContent { Data = typeof(SampleFragment) };
            var window = new Window
            {
                Content = content,
                DataContext = GetCurrent(),
                Width = 400,
                Height = 300,
            };

            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var fragment = Assert.IsType<SampleFragment>(content.Content);
            Assert.Single(window.GetVisualDescendants().OfType<SampleFragmentView>());
            Assert.Same(fragment, GetCurrent()!.Services.GetRequiredService<IFragmentService>().Require<SampleFragment>());
        });
    }

    private static IViewModel? GetCurrent()
    {
        return ((TestApp)Application.Current!).AppContainer!
            .GetRequiredService<ShellViewModel>()
            .Current;
    }
}
