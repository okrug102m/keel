using Example.ViewModels;
using Keel.Abstractions;
using Keel.ViewModels;

namespace Example
{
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
}
