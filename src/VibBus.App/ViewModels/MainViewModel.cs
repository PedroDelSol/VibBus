using VibBus.App.Localisation;

namespace VibBus.App.ViewModels
{
    public sealed class MainViewModel : ViewModelBase
    {
        public string StatutApplication => new RessourcesTextes().Pret;

        public string VersionApplication => "v0.1.0";
    }
}
