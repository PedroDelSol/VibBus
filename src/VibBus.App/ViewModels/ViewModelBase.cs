using System.ComponentModel;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace VibBus.App.ViewModels
{
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void NotifierChangement([CallerMemberName] string nomPropriete = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nomPropriete));
        }

        protected bool Definir<T>(ref T champ, T valeur, [CallerMemberName] string nomPropriete = null)
        {
            if (EqualityComparer<T>.Default.Equals(champ, valeur)) return false;
            champ = valeur;
            NotifierChangement(nomPropriete);
            return true;
        }

        protected void NotifierTout()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        }
    }
}
