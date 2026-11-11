using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Keel.Abstractions;
using Keel.Behaviors;
using Keel.Triggers;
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
            var home = Assert.IsAssignableFrom<DataTemplate>(App().Resources[new DataTemplateKey(typeof(HomeViewModel))]);
            var details = Assert.IsAssignableFrom<DataTemplate>(App().Resources[new DataTemplateKey(typeof(DetailsViewModel))]);

            Assert.IsType<HomeView>(home.LoadContent());
            Assert.IsType<DetailsView>(details.LoadContent());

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
            var window = new Window { Content = host, Width = 400, Height = 300 };

            window.Show();
            try
            {
                LayOut(window);

                var descendants = Descendants<HomeView>(host).ToArray();
                Assert.True(
                  descendants.Length == 1,
                  $"Content={host.Content?.GetType().Name}; Template={host.ContentTemplate?.GetType().Name}; " +
                  $"Visual={string.Join(", ", Descendants<DependencyObject>(host).Select(item => item.GetType().Name))}");
            }
            finally
            {
                window.Close();
            }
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
    public void TypeContent_ClearsTheContent_WhenTheDataTypeIsRemoved()
    {
        UiThread.Run(() =>
        {
            var content = new TypeContent { DataContext = Current(), Data = typeof(SampleFragment) };

            Assert.NotNull(content.Content);

            content.Data = null;

            Assert.Null(content.Content);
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

    [Fact]
    public void EventToCommand_IsNotDuplicated_WhenTheCommandChanges()
    {
        UiThread.Run(() =>
        {
            var button = new Button();
            var first = new CountingCommand();
            var second = new CountingCommand();

            EventToCommand.SetEvent(button, "Click");
            EventToCommand.SetCommand(button, first);
            EventToCommand.SetCommand(button, second);

            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.Equal(0, first.Executions);
            Assert.Equal(1, second.Executions);
        });
    }

    [Fact]
    public void PropertyTrigger_DoesNotDetachEventToCommand()
    {
        UiThread.Run(() =>
        {
            var button = new Button();
            var command = new CountingCommand();

            EventToCommand.SetEvent(button, "Click");
            EventToCommand.SetCommand(button, command);

            PropertyTrigger.SetProperty(button, "IsMouseOver");
            PropertyTrigger.SetEqual(button, true);
            PropertyTrigger.SetStyle(button, new Style(typeof(Button)));

            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.Equal(1, command.Executions);
        });
    }

    private static TestApp App() => (TestApp)Application.Current!;

    private static IViewModel Current()
    {
        var app = App();
        var navigation = app.AppContainer!.GetRequiredService<INavigationService>();

        // The shell subscribes to Navigated in its constructor, so it has to exist before navigation.
        var shell = app.AppContainer!.GetRequiredService<ShellViewModel>();
        navigation.NavigateTo<HomeViewModel>();

        return shell.Current!;
    }

    private static void LayOut(FrameworkElement element)
    {
        element.Measure(new Size(element.Width, element.Height));
        element.Arrange(new Rect(0, 0, element.Width, element.Height));
        element.UpdateLayout();

        // The implicit data template is applied by a dispatcher operation, not by Measure alone.
        element.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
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

    private sealed class CountingCommand : ICommand
    {
        public int Executions { get; private set; }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => Executions++;
    }
}
