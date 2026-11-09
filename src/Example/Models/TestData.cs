using FragmentManager.Models;

namespace Example.Models
{
    public class TestData : BindableBase
    {
        private double progressValue;
        private double progressValueSecond;
        private bool isActiv;

        public double ProgressValue
        {
            get => progressValue;
            set => SetProperty(ref progressValue, value);
        }

        public double ProgressValueSecond
        {
            get => progressValueSecond;
            set => SetProperty(ref progressValueSecond, value);
        }

        public bool IsActiv
        {
            get => isActiv;
            set => SetProperty(ref isActiv, value);
        }
    }
}
