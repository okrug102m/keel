using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Example.ViewModels;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Example
{
    public partial class App : Keel.ConfigurableApplication
    {
        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            base.OnFrameworkInitializationCompleted();

            this.UseDataTemplatesBuilderByAttributes();

            var window = new MainWindow
            {
                DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
            };

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                desktop.MainWindow = window;
        }

        protected override void ConfigureServices(IServiceCollection services)
        {
        }
    }
}
