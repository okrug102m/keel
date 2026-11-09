using System.Windows;
using FragmentManager.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Example
{
    /// <summary>Логика взаимодействия для App.xaml</summary>
    public partial class App
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            this.UseDataTemplatesBuilderByAttributes();

            var container = AppContainer!;
            MainWindow = container.GetRequiredService<MainWindow>();
            MainWindow.DataContext = container.GetRequiredService<MainFragmentViewModel>();
            MainWindow.Show();
        }

        protected override void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(_ => new MainWindow());
        }
    }
}
