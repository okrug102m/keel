using Example.ViewModels;
using Keel.Abstractions;
using Keel.ViewModels;

namespace Example
{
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
}
