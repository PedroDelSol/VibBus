using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using VibBus.App.Localisation;
using VibBus.App.Services;
using VibBus.Core.Analyse;
using VibBus.Core.Fonctions;
using VibBus.Core.Types;

namespace VibBus.App.ViewModels
{
    public sealed class AnalyseViewModel : ViewModelBase
    {
        private readonly SessionVibBus _session;
        private const int NombreMaximalSuggestions = 5000;
        private const int IndexOngletRecherche = 3;
        private int _indexOnglet;
        private string _resumeRecherche = string.Empty;
        private string _brut = "—";
        private string _hexadecimal = "—";
        private string _binaire = "—";
        private string _int16 = "—";
        private string _uint16 = "—";

        public AnalyseViewModel(SessionVibBus session)
        {
            _session = session;
            Analyses32 = new ObservableCollection<LigneAnalyse32>();
            Analyses64 = new ObservableCollection<LigneAnalyse64>();
            Bits = new ObservableCollection<BitViewModel>();
            Suggestions = new ObservableCollection<SuggestionAnalyse>();
            Rechercher32Commande = new CommandeAsynchrone(() => RechercherAsync(AnalyseAutomatique.Rechercher32Bits));
            Rechercher64Commande = new CommandeAsynchrone(() => RechercherAsync(AnalyseAutomatique.Rechercher64Bits));
            RechercherRealCommande = new CommandeAsynchrone(() => RechercherAsync(AnalyseAutomatique.RechercherReal));
            RechercherCompteursCommande = new CommandeAsynchrone(() => RechercherAsync(AnalyseAutomatique.RechercherCompteurs));
            _session.PropertyChanged += Session_PropertyChanged;
        }

        public ObservableCollection<RegistreModbus> Registres => _session.Resultats;
        public ObservableCollection<LigneAnalyse32> Analyses32 { get; }
        public ObservableCollection<LigneAnalyse64> Analyses64 { get; }
        public ObservableCollection<BitViewModel> Bits { get; }
        public ObservableCollection<SuggestionAnalyse> Suggestions { get; }
        public CommandeAsynchrone Rechercher32Commande { get; }
        public CommandeAsynchrone Rechercher64Commande { get; }
        public CommandeAsynchrone RechercherRealCommande { get; }
        public CommandeAsynchrone RechercherCompteursCommande { get; }

        public RegistreModbus RegistreSelectionne
        {
            get => _session.RegistreSelectionne;
            set
            {
                _session.RegistreSelectionne = value;
                NotifierChangement();
                Recalculer();
            }
        }

        /// <summary>Onglet de résultats affiché ; une recherche ouvre le dernier.</summary>
        public int IndexOnglet { get => _indexOnglet; set => Definir(ref _indexOnglet, value); }
        public string ResumeRecherche { get => _resumeRecherche; private set => Definir(ref _resumeRecherche, value); }

        public string Brut { get => _brut; private set => Definir(ref _brut, value); }
        public string Hexadecimal { get => _hexadecimal; private set => Definir(ref _hexadecimal, value); }
        public string Binaire { get => _binaire; private set => Definir(ref _binaire, value); }
        public string Int16 { get => _int16; private set => Definir(ref _int16, value); }
        public string UInt16 { get => _uint16; private set => Definir(ref _uint16, value); }

        private void Session_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(SessionVibBus.RegistreSelectionne))
            {
                NotifierChangement(nameof(RegistreSelectionne));
                Recalculer();
            }
        }

        private void Recalculer()
        {
            Analyses32.Clear();
            Analyses64.Clear();
            Bits.Clear();
            var registre = RegistreSelectionne;
            if (registre == null || !registre.ValeurActuelle.HasValue)
            {
                Brut = Hexadecimal = Binaire = Int16 = UInt16 = "—";
                return;
            }

            var analyse16 = AnalyseurRegistre.Analyser16Bits(registre.ValeurActuelle.Value);
            Brut = analyse16.ValeurBrute.ToString(CultureInfo.InvariantCulture);
            Hexadecimal = analyse16.Hexadecimal;
            Binaire = analyse16.Binaire;
            Int16 = analyse16.Int16.ToString(CultureInfo.InvariantCulture);
            UInt16 = analyse16.UInt16.ToString(CultureInfo.InvariantCulture);
            for (var index = 0; index < analyse16.Bits.Count; index++) Bits.Add(new BitViewModel { Index = index, Valeur = analyse16.Bits[index] });

            var mot2 = registre.Adresse <= 65534 ? ValeurA((ushort)(registre.Adresse + 1)) : null;
            if (mot2.HasValue)
            {
                foreach (OrdreOctets ordre in Enum.GetValues(typeof(OrdreOctets)))
                {
                    var real = ConversionNumerique.VersReal(registre.ValeurActuelle.Value, mot2.Value, ordre);
                    Analyses32.Add(new LigneAnalyse32
                    {
                        Ordre = ordre,
                        Int32 = ConversionNumerique.VersInt32(registre.ValeurActuelle.Value, mot2.Value, ordre),
                        UInt32 = ConversionNumerique.VersUInt32(registre.ValeurActuelle.Value, mot2.Value, ordre),
                        Real = FormaterFlottant(real)
                    });
                }
            }

            var mot3 = registre.Adresse <= 65533 ? ValeurA((ushort)(registre.Adresse + 2)) : null;
            var mot4 = registre.Adresse <= 65532 ? ValeurA((ushort)(registre.Adresse + 3)) : null;
            if (mot2.HasValue && mot3.HasValue && mot4.HasValue)
            {
                foreach (OrdreOctets ordre in Enum.GetValues(typeof(OrdreOctets)))
                {
                    var lreal = ConversionNumerique.VersLReal(registre.ValeurActuelle.Value, mot2.Value, mot3.Value, mot4.Value, ordre);
                    Analyses64.Add(new LigneAnalyse64
                    {
                        Ordre = ordre,
                        Int64 = ConversionNumerique.VersInt64(registre.ValeurActuelle.Value, mot2.Value, mot3.Value, mot4.Value, ordre),
                        UInt64 = ConversionNumerique.VersUInt64(registre.ValeurActuelle.Value, mot2.Value, mot3.Value, mot4.Value, ordre),
                        LReal = FormaterFlottant(lreal)
                    });
                }
            }
        }

        private ushort? ValeurA(ushort adresse)
        {
            return _session.Resultats.FirstOrDefault(item => item.Adresse == adresse)?.ValeurActuelle;
        }

        private async Task RechercherAsync(Func<System.Collections.Generic.IEnumerable<RegistreModbus>, System.Collections.Generic.IReadOnlyList<SuggestionAnalyse>> recherche)
        {
            var copie = _session.Resultats.ToList();
            var resultats = await Task.Run(() => recherche(copie));
            Suggestions.Clear();
            foreach (var suggestion in resultats.Take(NombreMaximalSuggestions)) Suggestions.Add(suggestion);
            ResumeRecherche = resultats.Count > NombreMaximalSuggestions
                ? string.Format(RessourcesTextes.Obtenir("ResultatsTronques"), resultats.Count, NombreMaximalSuggestions)
                : string.Format(RessourcesTextes.Obtenir("ResultatsNombre"), resultats.Count);
            IndexOnglet = IndexOngletRecherche;
        }

        private static string FormaterFlottant(double valeur)
        {
            if (double.IsNaN(valeur)) return "NaN";
            if (double.IsPositiveInfinity(valeur)) return "+Infinity";
            if (double.IsNegativeInfinity(valeur)) return "-Infinity";
            return valeur.ToString("G12", CultureInfo.InvariantCulture);
        }
    }
}
