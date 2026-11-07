using System.Windows;
using Autofac;
using FragmentManager.Extensions;
using FragmentManager.Shuriken;

namespace Example
{
    /// <summary>Логика взаимодействия для App.xaml</summary>
    public partial class App
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            this.UseDataTemplatesBuilderByAttributes();
            this.UseShuriken();

            var container = AppContainer!;
            MainWindow = container.Resolve<MainWindow>();
            MainWindow.DataContext = container.Resolve<MainFragmentViewModel>();
            MainWindow.Show();
        }

        protected override void ConfigureContainer(ContainerBuilder builder)
        {
            builder.Register(context => new MainWindow()).SingleInstance();
        }
    }
}
