using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

public class KeyedContentTests
{
    [Fact]
    public void KeyContent_CreatesTheFragmentOfAKeyedPair()
    {
        AvaloniaTestHost.Run(() =>
        {
            var services = new ServiceCollection();
            services.AddKeel();
            services.AddSingleton<IKeyedViewTable>(KeyedTable.Instance);

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var screen = new Screen();
            ((IServiceProviderHost)screen).AttachServices(scope.ServiceProvider);

            var content = new KeyContent { Key = "keyed", DataContext = screen };
            var window = AvaloniaTestHost.Show(content);

            Assert.IsType<KeyedFragment>(content.Content);

            var slots = scope.ServiceProvider.GetRequiredService<IFragmentSlots>();
            Assert.Same(content.Content, slots.Find("keyed"));

            window.Close();
        });
    }

    [Fact]
    public void KeyContent_CreatesOneViewModelForTwoSlotsAndDestroysItWithTheScope()
    {
        AvaloniaTestHost.Run(() =>
        {
            var services = new ServiceCollection();
            services.AddKeel();
            services.AddSingleton<IKeyedViewTable>(KeyedTable.Instance);

            using var provider = services.BuildServiceProvider();
            var scope = provider.CreateScope();
            var screen = new Screen();
            ((IServiceProviderHost)screen).AttachServices(scope.ServiceProvider);

            var first = new KeyContent { Key = "screen", DataContext = screen };
            var second = new KeyContent { Key = "screen", DataContext = screen };
            var panel = new StackPanel { DataContext = screen };
            panel.Children.Add(first);
            panel.Children.Add(second);

            var window = AvaloniaTestHost.Show(panel);

            var created = Assert.IsType<Screen>(first.Content);
            Assert.Same(created, second.Content);
            Assert.Equal(1, created.Created);

            window.Close();
            scope.Dispose();

            Assert.Equal(1, created.Destroyed);
        });
    }

    private sealed class Screen : ViewModel
    {
        public int Created { get; private set; }

        public int Destroyed { get; private set; }

        public override void OnCreated() => Created++;

        public override void OnDestroy() => Destroyed++;
    }

    private sealed class KeyedFragment : Fragment;

    private sealed class KeyedTable : IKeyedViewTable
    {
        public static KeyedTable Instance { get; } = new();

        public IReadOnlyCollection<string> Keys { get; } = ["keyed", "screen"];

        public bool TryResolve(
          string key,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
        {
            if (key == "keyed")
            {
                viewModelType = typeof(KeyedFragment);
                viewType = typeof(SampleFragmentView);

                return true;
            }

            if (key == "screen")
            {
                viewModelType = typeof(Screen);
                viewType = typeof(SampleFragmentView);

                return true;
            }

            viewModelType = null!;
            viewType = null!;

            return false;
        }
    }
}
