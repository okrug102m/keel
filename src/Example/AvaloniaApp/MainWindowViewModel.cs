using AvaloniaApp.ViewModels;
using Keel.Abstractions;
using Keel.ViewModels;

namespace AvaloniaApp;

public class MainWindowViewModel : WindowViewModel
{
    public MainWindowViewModel(INavigationService navigationService)
        : base(navigationService)
    {
    }

    public override void OnCreated()
    {
        NavigationService.NavigateTo<TitleViewModel>();
    }
}
