using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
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
                if (app.AppContainer is null)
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
    public void Container_RejectsAScopedServiceAskedFromTheRoot()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;

            // The application root is not a scope: a scoped service reached from it would live as long as the
            // application, so the container says so instead of handing out the root instance.
            Assert.Throws<InvalidOperationException>(() => app.AppContainer!.GetRequiredService<DetailsViewModel>());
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
            var fragments = scope.ServiceProvider.GetRequiredService<ITypedFragments>();
            var store = scope.ServiceProvider.GetRequiredService<IFragmentStore>();

            var first = fragments.GetOrCreate<SampleFragment>();
            var second = fragments.GetOrCreate<SampleFragment>();

            Assert.Same(first, second);
            Assert.Equal(1, first.Created);
            Assert.Same(first, fragments.Require<SampleFragment>());
            Assert.Single(store.Instances);

            Assert.True(fragments.Remove<SampleFragment>());
            Assert.Equal(1, first.Destroyed);
            Assert.Empty(store.Instances);
        });
    }

    [Fact]
    public void TypeContent_RendersTheFragmentFoundByType()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;
            var navigation = app.AppContainer!.GetRequiredService<INavigationService>();
            _ = app.AppContainer!.GetRequiredService<ShellViewModel>();

            navigation.NavigateTo<HomeViewModel>();

            var content = new TypeContent { Data = typeof(SampleFragment) };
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
            Assert.Same(fragment, GetCurrent()!.Services.GetRequiredService<ITypedFragments>().Require<SampleFragment>());
        });
    }

    [Fact]
    public void TypeContent_ClearsTheContent_WhenTheDataTypeIsRemoved()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;
            var navigation = app.AppContainer!.GetRequiredService<INavigationService>();
            _ = app.AppContainer!.GetRequiredService<ShellViewModel>();
            navigation.NavigateTo<HomeViewModel>();

            var content = new TypeContent { DataContext = GetCurrent(), Data = typeof(SampleFragment) };

            Assert.NotNull(content.Content);

            content.Data = null;

            Assert.Null(content.Content);
        });
    }

    [Fact]
    public void KeyContent_ShowsTwoInstancesOfOneType_WithDifferentData()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;
            var navigation = app.AppContainer!.GetRequiredService<INavigationService>();
            _ = app.AppContainer!.GetRequiredService<ShellViewModel>();

            navigation.NavigateTo<HomeViewModel>();
            var screen = GetCurrent()!;
            var fragments = screen.Services.GetRequiredService<IFragmentSlots>();

            var left = fragments.CreateFragment<TitledFragment>("Left", "left");
            var right = fragments.CreateFragment<TitledFragment>("Right", "right");

            Assert.NotSame(left, right);
            Assert.Equal("left", fragments.Require<TitledFragment>("Left").Title);

            var leftContent = new KeyContent { Key = "Left" };
            var rightContent = new KeyContent { Key = "Right" };
            var panel = new StackPanel();
            panel.Children.Add(leftContent);
            panel.Children.Add(rightContent);

            var window = new Window
            {
                Content = panel,
                DataContext = screen,
                Width = 400,
                Height = 300,
            };

            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Same(left, leftContent.Content);
            Assert.Same(right, rightContent.Content);
            Assert.Equal(2, window.GetVisualDescendants().OfType<TitledFragmentView>().Count());
        });
    }

    [Fact]
    public void KeyContent_ReRenders_WhenTheSlotIsReplaced()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;
            var navigation = app.AppContainer!.GetRequiredService<INavigationService>();
            _ = app.AppContainer!.GetRequiredService<ShellViewModel>();

            navigation.NavigateTo<HomeViewModel>();
            var screen = GetCurrent()!;
            var fragments = screen.Services.GetRequiredService<IFragmentSlots>();

            var content = new KeyContent { Key = "Late" };
            var window = new Window
            {
                Content = content,
                DataContext = screen,
                Width = 400,
                Height = 300,
            };

            window.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.Null(content.Content);

            var first = fragments.CreateFragment<TitledFragment>("Late", "first");
            Dispatcher.UIThread.RunJobs();
            Assert.Same(first, content.Content);

            var second = fragments.CreateFragment<TitledFragment>("Late", "second");
            Dispatcher.UIThread.RunJobs();
            Assert.Same(second, content.Content);

            fragments.RemoveFragment("Late");
            Dispatcher.UIThread.RunJobs();
            Assert.Null(content.Content);
        });
    }

    [Fact]
    public void KeyContent_RendersNothing_WhenTheDataContextIsNotAFrameworkObject()
    {
        Run(() =>
        {
            // The control takes the store from its own data context and does not look at its ancestors,
            // so a slot inside a template with another data context needs the binding form instead.
            var content = new KeyContent { Key = "Late" };
            var window = new Window
            {
                Content = content,
                DataContext = new object(),
                Width = 400,
                Height = 300,
            };

            window.Show();
            Dispatcher.UIThread.RunJobs();

            Assert.Null(content.Content);
        });
    }

    [Fact]
    public void NavigationDisposedFromBackground_DestroysTheFragmentWithoutTouchingKeyContentOffThread()
    {
        Run(() =>
        {
            var app = (TestApp)Application.Current!;
            using var containerScope = app.AppContainer!.CreateScope();
            var navigation = new NavigationService(
              containerScope.ServiceProvider.GetRequiredService<IServiceScopeFactory>(),
              new UiDispatcher());

            navigation.NavigateTo<HomeViewModel>();
            var screen = Assert.IsType<HomeViewModel>(navigation.Current);
            var fragment = screen.Services.GetRequiredService<IFragmentSlots>()
              .CreateFragment<SampleFragment>("Left");

            var content = new KeyContent { Key = "Left", DataContext = screen };
            var window = new Window
            {
                Content = content,
                Width = 400,
                Height = 300,
            };

            window.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.Same(fragment, content.Content);

            Exception? failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    navigation.Dispose();
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
            });

            thread.Start();
            thread.Join();

            Assert.Null(failure);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, fragment.Destroyed);
            window.Close();
        });
    }

    private static IViewModel? GetCurrent()
    {
        return ((TestApp)Application.Current!).AppContainer!
            .GetRequiredService<ShellViewModel>()
            .Current;
    }
}
