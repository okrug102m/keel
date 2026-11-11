using Keel.Abstractions;
using Keel.ViewModels;
using WpfApp.ViewModels;

namespace WpfApp;

public class MainFragmentViewModel : WindowViewModel
{
    public MainFragmentViewModel(INavigationService navigationService)
        : base(navigationService)
    {
    }

    public override void OnCreated()
    {
        NavigationService.NavigateTo<TitleViewModel>();
    }
}
