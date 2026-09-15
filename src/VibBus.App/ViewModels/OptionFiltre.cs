using System.ComponentModel;
using VibBus.App.Localisation;

namespace VibBus.App.ViewModels
{
    public sealed class OptionFiltre : INotifyPropertyChanged
    {
        private readonly string _cleRessource;

        public OptionFiltre(string code, string cleRessource)
        {
            Code = code;
            _cleRessource = cleRessource;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public string Code { get; }

        public string Libelle => RessourcesTextes.Obtenir(_cleRessource);

        public void ActualiserLangue()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Libelle)));
        }
    }
}
