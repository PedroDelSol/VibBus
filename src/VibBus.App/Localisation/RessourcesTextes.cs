using System;
using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Threading;

namespace VibBus.App.Localisation
{
    /// <summary>
    /// Expose les ressources localisées aux liaisons XAML.
    /// Le français est la langue neutre et reste donc la langue par défaut.
    /// </summary>
    public sealed class RessourcesTextes : INotifyPropertyChanged
    {
        private static readonly ResourceManager Gestionnaire =
            new ResourceManager("VibBus.App.Resources.Textes", typeof(RessourcesTextes).Assembly);

        // La culture du thread ne suffit pas : WPF la restaure après chaque opération du
        // Dispatcher, ce qui ferait réapparaître des textes dans la langue précédente.
        private static CultureInfo _culture;

        public RessourcesTextes()
        {
            CultureModifiee += CultureModifieeInterne;
        }

        public static event EventHandler CultureModifiee;

        public event PropertyChangedEventHandler PropertyChanged;

        public static void ChangerCulture(string codeLangue)
        {
            var culture = new CultureInfo(string.Equals(codeLangue, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "fr");
            _culture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureModifiee?.Invoke(null, EventArgs.Empty);
        }

        private static string Lire(string cle)
        {
            return Gestionnaire.GetString(cle, _culture ?? CultureInfo.CurrentUICulture) ?? cle;
        }

        public string this[string cle] => Lire(cle);

        public static string Obtenir(string cle) => Lire(cle);

        private void CultureModifieeInterne(object sender, EventArgs e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        }

        public string Slogan => Lire(nameof(Slogan));
        public string Pret => Lire(nameof(Pret));
        public string OngletConnexion => Lire(nameof(OngletConnexion));
        public string OngletScanner => Lire(nameof(OngletScanner));
        public string OngletAnalyse => Lire(nameof(OngletAnalyse));
        public string OngletMonitoring => Lire(nameof(OngletMonitoring));
        public string OngletConsole => Lire(nameof(OngletConsole));
        public string OngletCalculatrice => Lire(nameof(OngletCalculatrice));
        public string OngletAPropos => Lire(nameof(OngletAPropos));
        public string Mode => Lire(nameof(Mode));
        public string AdresseIp => Lire(nameof(AdresseIp));
        public string Port => Lire(nameof(Port));
        public string UnitId => Lire(nameof(UnitId));
        public string Connecter => Lire(nameof(Connecter));
        public string Deconnecter => Lire(nameof(Deconnecter));
        public string EtatConnexion => Lire(nameof(EtatConnexion));
        public string NonConnecte => Lire(nameof(NonConnecte));
        public string CodeFonction => Lire(nameof(CodeFonction));
        public string AdresseDebut => Lire(nameof(AdresseDebut));
        public string AdresseFin => Lire(nameof(AdresseFin));
        public string TailleTrame => Lire(nameof(TailleTrame));
        public string Timeout => Lire(nameof(Timeout));
        public string Retries => Lire(nameof(Retries));
        public string DelaiInterTrame => Lire(nameof(DelaiInterTrame));
        public string Demarrer => Lire(nameof(Demarrer));
        public string Pause => Lire(nameof(Pause));
        public string Reprendre => Lire(nameof(Reprendre));
        public string Stop => Lire(nameof(Stop));
        public string TitreConnexion => Lire(nameof(TitreConnexion));
        public string TitreScanner => Lire(nameof(TitreScanner));
        public string TitreAnalyse => Lire(nameof(TitreAnalyse));
        public string TitreMonitoring => Lire(nameof(TitreMonitoring));
        public string TitreConsole => Lire(nameof(TitreConsole));
        public string TitreCalculatrice => Lire(nameof(TitreCalculatrice));
        public string TitreAPropos => Lire(nameof(TitreAPropos));
        public string LectureSeule => Lire(nameof(LectureSeule));
        public string Auteur => Lire(nameof(Auteur));
        public string Licence => Lire(nameof(Licence));
        public string Version => Lire(nameof(Version));
    }
}
