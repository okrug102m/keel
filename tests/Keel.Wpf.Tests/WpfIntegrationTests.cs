using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Wpf.Tests;

/// <summary>
/// Covers the WPF layer: the composition root, the templates built from <c>[View]</c> and the two controls
/// that render fragments. Everything runs on one STA thread, see <see cref="UiThread"/>.
/// </summary>
public class WpfIntegrationTests
{
    [Fact]
    public void Startup_BuildsTheContainerAndFindsTheViewModels()
    {
        UiThread.Run(() =>
        {
            var app = App();

            Assert.NotNull(app.AppContainer);
            Assert.Contains(typeof(HomeViewModel), app.ViewModels);
            Assert.Contains(typeof(SampleFragment), app.ViewModels);
        });
    }

    [Fact]
    public void Templates_ComeFromTheViewAttribute()
    {
        UiThread.Run(() =>
        {
            var home = Assert.IsType<DataTemplate>(App().Resources[new DataTemplateKey(typeof(HomeViewModel))]);
            var details = Assert.IsType<DataTemplate>(App().Resources[new DataTemplateKey(typeof(DetailsViewModel))]);

            Assert.Equal(typeof(HomeViewModel), home.DataType);
            Assert.Equal(typeof(DetailsViewModel), details.DataType);
        });
    }

    [Fact]
    public void Screen_RendersItsView()
    {
        UiThread.Run(() =>
        {
            var host = new ContentControl { Content = Current(), Width = 400, Height = 300 };

            LayOut(host);

            Assert.Single(Descendants<HomeView>(host));
        });
    }

    [Fact]
    public void TypeContent_RendersTheFragmentFoundByType()
    {
        UiThread.Run(() =>
        {
            var screen = Current();
            var content = new TypeContent { DataContext = screen, Data = typeof(SampleFragment) };

            var fragment = Assert.IsType<SampleFragment>(content.Content);

            Assert.Equal(1, fragment.Created);
            Assert.Same(fragment, screen.Services.GetRequiredService<ITypedFragments>().Require<SampleFragment>());
        });
    }

    [Fact]
    public void TypeContent_RendersNothing_WhenTheDataContextIsNotAFrameworkObject()
    {
        UiThread.Run(() =>
        {
            var content = new TypeContent { DataContext = new object(), Data = typeof(SampleFragment) };

            Assert.Null(content.Content);
        });
    }

    [Fact]
    public void KeyContent_ShowsTwoInstancesOfOneType_WithDifferentData()
    {
        UiThread.Run(() =>
        {
            var screen = Current();
            var slots = screen.Services.GetRequiredService<IFragmentSlots>();

            var left = slots.CreateFragment<TitledFragment>("Left", "left");
            var right = slots.CreateFragment<TitledFragment>("Right", "right");

            var leftContent = new KeyContent { DataContext = screen, Key = "Left" };
            var rightContent = new KeyContent { DataContext = screen, Key = "Right" };

            Assert.Same(left, leftContent.Content);
            Assert.Same(right, rightContent.Content);
            Assert.NotSame(leftContent.Content, rightContent.Content);
        });
    }

    [Fact]
    public void KeyContent_ReRenders_WhenTheSlotIsReplaced()
    {
        UiThread.Run(() =>
        {
            var screen = Current();
            var slots = screen.Services.GetRequiredService<IFragmentSlots>();
            var content = new KeyContent { DataContext = screen, Key = "Late" };

            Assert.Null(content.Content);

            var first = slots.CreateFragment<TitledFragment>("Late", "first");
            Assert.Same(first, content.Content);

            var second = slots.CreateFragment<TitledFragment>("Late", "second");
            Assert.Same(second, content.Content);

            slots.RemoveFragment("Late");
            Assert.Null(content.Content);
        });
    }

    private static TestApp App() => (TestApp)Application.Current!;

    private static IViewModel Current()
    {
        var app = App();
        var navigation = app.AppContainer!.GetRequiredService<INavigationService>();
        navigation.NavigateTo<HomeViewModel>();

        return app.AppContainer!.GetRequiredService<ShellViewModel>().Current!;
    }

    private static void LayOut(FrameworkElement element)
    {
        element.Measure(new Size(element.Width, element.Height));
        element.Arrange(new Rect(0, 0, element.Width, element.Height));
        element.UpdateLayout();
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);

            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in Descendants<T>(child))
            {
                yield return nested;
            }
        }
    }
}
