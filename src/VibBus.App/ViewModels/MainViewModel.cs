using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using VibBus.App.Localisation;
using VibBus.App.Services;
using VibBus.Core.Export;
using VibBus.Core.Journalisation;
using VibBus.Core.Persistance;
using VibBus.Core.Types;

namespace VibBus.App.ViewModels
{
    public sealed class MainViewModel : ViewModelBase, IDisposable
    {
        private readonly SessionVibBus _session;
        private readonly IServiceDialogue _dialogues;
        private readonly ServiceProjetVibBus _projets = new ServiceProjetVibBus();
        private readonly ServicePreferencesVibBus _servicePreferences;
        private readonly PreferencesVibBus _preferences;
        private readonly JournalApplication _journalApplication;
        private string _statutApplication;

        public MainViewModel()
        {
            // La langue doit être connue avant la création des vues-modèles, qui
            // mémorisent leurs premiers libellés.
            try
            {
                _servicePreferences = new ServicePreferencesVibBus();
                _preferences = _servicePreferences.Charger();
            }
            catch
            {
                _preferences = new PreferencesVibBus();
            }

            RessourcesTextes.ChangerCulture(_preferences.Langue);

            _session = new SessionVibBus();
            _dialogues = new ServiceDialogueWpf();
            Connexion = new ConnexionViewModel(_session, _dialogues);
            Scanner = new ScannerViewModel(_session, _dialogues);
            Analyse = new AnalyseViewModel(_session);
            Monitoring = new MonitoringViewModel(_session, _dialogues);
            Console = new ConsoleViewModel(_session);
            Calculatrice = new CalculatriceViewModel();

            NouveauCommande = new CommandeAsynchrone(NouveauAsync, () => !_session.OperationActive);
            OuvrirCommande = new CommandeAsynchrone(OuvrirAsync, () => !_session.OperationActive);
            EnregistrerCommande = new CommandeDelegate(Enregistrer, () => !_session.OperationActive);
            EnregistrerSousCommande = new CommandeDelegate(EnregistrerSous, () => !_session.OperationActive);
            ExporterCsvCommande = new CommandeDelegate(ExporterCsv, () => _session.Resultats.Count > 0 && !_session.OperationActive);
            ExporterExcelCommande = new CommandeDelegate(ExporterExcel, () => _session.Resultats.Count > 0 && !_session.OperationActive);
            QuitterCommande = new CommandeDelegate(() => Application.Current.Shutdown());
            OuvrirRecentCommande = new CommandeDelegate(async parametre => await OuvrirCheminAsync(parametre as string));

            ProjetsRecents = new ObservableCollection<string>(
                (_preferences.ProjetsRecents ?? new System.Collections.Generic.List<string>()).Where(File.Exists));

            ChangerFrancaisCommande = new CommandeDelegate(() => ChangerLangue("fr"));
            ChangerAnglaisCommande = new CommandeDelegate(() => ChangerLangue("en"));

            _journalApplication = _session.JournalApplication;
            try { _journalApplication?.Information("Démarrage de VibBus 1.0.0"); } catch { }

            StatutApplication = RessourcesTextes.Obtenir("Pret");
            _session.PropertyChanged += (_, __) => ActualiserCommandes();
            _session.Resultats.CollectionChanged += (_, e) =>
            {
                // Pendant un scan, seul le premier registre peut changer l'état des commandes.
                if (e.Action != NotifyCollectionChangedAction.Add || _session.Resultats.Count == 1) ActualiserCommandes();
            };
        }

        public ConnexionViewModel Connexion { get; }
        public ScannerViewModel Scanner { get; }
        public AnalyseViewModel Analyse { get; }
        public MonitoringViewModel Monitoring { get; }
        public ConsoleViewModel Console { get; }
        public CalculatriceViewModel Calculatrice { get; }
        public ObservableCollection<string> ProjetsRecents { get; }
        public CommandeAsynchrone NouveauCommande { get; }
        public CommandeAsynchrone OuvrirCommande { get; }
        public CommandeDelegate EnregistrerCommande { get; }
        public CommandeDelegate EnregistrerSousCommande { get; }
        public CommandeDelegate ExporterCsvCommande { get; }
        public CommandeDelegate ExporterExcelCommande { get; }
        public CommandeDelegate QuitterCommande { get; }
        public CommandeDelegate OuvrirRecentCommande { get; }
        public CommandeDelegate ChangerFrancaisCommande { get; }
        public CommandeDelegate ChangerAnglaisCommande { get; }

        public string StatutApplication
        {
            get => _statutApplication;
            private set => Definir(ref _statutApplication, value);
        }

        public string VersionApplication => "v1.0.0";

        public string TitreFenetre => string.IsNullOrEmpty(_session.CheminProjet)
            ? RessourcesTextes.Obtenir("TitreNouveauProjet")
            : "VibBus — " + Path.GetFileName(_session.CheminProjet);

        public void Dispose()
        {
            try
            {
                _journalApplication?.Information("Fermeture de VibBus");
                _servicePreferences?.Sauvegarder(_preferences);
            }
            catch
            {
                // La fermeture doit rester sûre même si le stockage local est indisponible.
            }

            _session.Dispose();
        }

        private async Task NouveauAsync()
        {
            await _session.DeconnecterAsync();
            AppliquerProjet(new ProjetVibBus());
            _session.CheminProjet = null;
            StatutApplication = RessourcesTextes.Obtenir("NouveauProjet");
            NotifierChangement(nameof(TitreFenetre));
        }

        private async Task OuvrirAsync()
        {
            var dialogue = new OpenFileDialog
            {
                Title = "Ouvrir un projet VibBus",
                Filter = "Projet VibBus (*.vibbus)|*.vibbus|Tous les fichiers (*.*)|*.*",
                DefaultExt = ".vibbus"
            };
            if (dialogue.ShowDialog() == true) await OuvrirCheminAsync(dialogue.FileName);
        }

        private async Task OuvrirCheminAsync(string chemin)
        {
            if (string.IsNullOrWhiteSpace(chemin) || !File.Exists(chemin)) return;
            try
            {
                await _session.DeconnecterAsync();
                var projet = _projets.Charger(chemin);
                AppliquerProjet(projet);
                _session.CheminProjet = chemin;
                AjouterRecent(chemin);
                StatutApplication = RessourcesTextes.Obtenir("ProjetOuvert");
                NotifierChangement(nameof(TitreFenetre));
            }
            catch (Exception exception)
            {
                _journalApplication?.Erreur("Ouverture du projet impossible", exception);
                _dialogues.AfficherErreur("Projet VibBus", exception.Message);
            }
        }

        private void Enregistrer()
        {
            if (string.IsNullOrWhiteSpace(_session.CheminProjet))
            {
                EnregistrerSous();
                return;
            }

            SauvegarderChemin(_session.CheminProjet);
        }

        private void EnregistrerSous()
        {
            var dialogue = new SaveFileDialog
            {
                Title = "Enregistrer le projet VibBus",
                Filter = "Projet VibBus (*.vibbus)|*.vibbus",
                DefaultExt = ".vibbus",
                AddExtension = true
            };
            if (dialogue.ShowDialog() == true) SauvegarderChemin(dialogue.FileName);
        }

        private void SauvegarderChemin(string chemin)
        {
            try
            {
                _projets.Sauvegarder(chemin, ConstruireProjet());
                _session.CheminProjet = chemin;
                AjouterRecent(chemin);
                StatutApplication = RessourcesTextes.Obtenir("ProjetEnregistre");
                NotifierChangement(nameof(TitreFenetre));
            }
            catch (Exception exception)
            {
                _journalApplication?.Erreur("Enregistrement du projet impossible", exception);
                _dialogues.AfficherErreur("Projet VibBus", exception.Message);
            }
        }

        private void ExporterCsv()
        {
            var dialogue = new SaveFileDialog { Title = "Exporter la cartographie", Filter = "CSV UTF-8 (*.csv)|*.csv", DefaultExt = ".csv", AddExtension = true };
            if (dialogue.ShowDialog() != true) return;
            try
            {
                new ServiceExportCsv().Exporter(dialogue.FileName, _session.Resultats);
                StatutApplication = RessourcesTextes.Obtenir("ExportCsvTermine");
            }
            catch (Exception exception)
            {
                _dialogues.AfficherErreur("Export CSV", exception.Message);
            }
        }

        private void ExporterExcel()
        {
            var dialogue = new SaveFileDialog { Title = "Exporter la cartographie", Filter = "Classeur Excel (*.xlsx)|*.xlsx", DefaultExt = ".xlsx", AddExtension = true };
            if (dialogue.ShowDialog() != true) return;
            try
            {
                new ServiceExportExcel().Exporter(dialogue.FileName, _session.Resultats);
                StatutApplication = RessourcesTextes.Obtenir("ExportExcelTermine");
            }
            catch (Exception exception)
            {
                _dialogues.AfficherErreur("Export Excel", exception.Message);
            }
        }

        private ProjetVibBus ConstruireProjet()
        {
            return new ProjetVibBus
            {
                ModeConnexion = _session.ModeConnexion,
                ConfigurationTcp = Copier(_session.ConfigurationTcp),
                ConfigurationRtu = Copier(_session.ConfigurationRtu),
                ParametresScan = Copier(_session.ParametresScan),
                Resultats = _session.Resultats.ToList(),
                Affichage = Scanner.ConstruireConfigurationAffichage(),
                AdressesMonitoring = Monitoring.Adresses.ToList(),
                PeriodeMonitoringMillisecondes = Monitoring.PeriodeMillisecondes
            };
        }

        private void AppliquerProjet(ProjetVibBus projet)
        {
            _session.ModeConnexion = projet.ModeConnexion;
            CopierDans(projet.ConfigurationTcp ?? new ConfigurationTcp(), _session.ConfigurationTcp);
            CopierDans(projet.ConfigurationRtu ?? new ConfigurationRtu(), _session.ConfigurationRtu);
            CopierDans(projet.ParametresScan ?? new ParametresScan(), _session.ParametresScan);
            _session.RemplacerResultats(projet.Resultats);
            Monitoring.ChargerAdresses(projet.AdressesMonitoring);
            Monitoring.PeriodeMillisecondes = projet.PeriodeMonitoringMillisecondes < 50 ? 500 : projet.PeriodeMonitoringMillisecondes;
            Scanner.AppliquerConfigurationAffichage(projet.Affichage);
            Connexion.ActualiserDepuisSession();
            Scanner.ActualiserDepuisSession();
            Scanner.InitialiserReferenceDepuisSession();
        }

        private void AjouterRecent(string chemin)
        {
            var existant = ProjetsRecents.FirstOrDefault(item => string.Equals(item, chemin, StringComparison.OrdinalIgnoreCase));
            if (existant != null) ProjetsRecents.Remove(existant);
            ProjetsRecents.Insert(0, chemin);
            while (ProjetsRecents.Count > 10) ProjetsRecents.RemoveAt(ProjetsRecents.Count - 1);
            _preferences.ProjetsRecents = ProjetsRecents.ToList();
            try { _servicePreferences?.Sauvegarder(_preferences); } catch { }
        }

        private void ChangerLangue(string codeLangue)
        {
            _preferences.Langue = codeLangue;
            RessourcesTextes.ChangerCulture(codeLangue);
            Connexion.ActualiserLangue();
            Monitoring.ActualiserLangue();
            StatutApplication = RessourcesTextes.Obtenir("Pret");
            NotifierChangement(nameof(TitreFenetre));
            try { _servicePreferences?.Sauvegarder(_preferences); } catch { }
        }

        private void ActualiserCommandes()
        {
            NouveauCommande.Actualiser();
            OuvrirCommande.Actualiser();
            EnregistrerCommande.Actualiser();
            EnregistrerSousCommande.Actualiser();
            ExporterCsvCommande.Actualiser();
            ExporterExcelCommande.Actualiser();
        }

        private static ConfigurationTcp Copier(ConfigurationTcp source) => new ConfigurationTcp { AdresseIp = source.AdresseIp, Port = source.Port, UnitId = source.UnitId };
        private static ConfigurationRtu Copier(ConfigurationRtu source) => new ConfigurationRtu { PortSerie = source.PortSerie, Baudrate = source.Baudrate, BitsDonnees = source.BitsDonnees, Parite = source.Parite, BitsArret = source.BitsArret, SlaveId = source.SlaveId };
        private static ParametresScan Copier(ParametresScan source) => new ParametresScan { CodeFonction = source.CodeFonction, AdresseDebut = source.AdresseDebut, AdresseFin = source.AdresseFin, TailleTrame = source.TailleTrame, TimeoutMillisecondes = source.TimeoutMillisecondes, NombreRetries = source.NombreRetries, DelaiInterTrameMillisecondes = source.DelaiInterTrameMillisecondes };

        private static void CopierDans(ConfigurationTcp source, ConfigurationTcp destination) { destination.AdresseIp = source.AdresseIp; destination.Port = source.Port; destination.UnitId = source.UnitId; }
        private static void CopierDans(ConfigurationRtu source, ConfigurationRtu destination) { destination.PortSerie = source.PortSerie; destination.Baudrate = source.Baudrate; destination.BitsDonnees = source.BitsDonnees; destination.Parite = source.Parite; destination.BitsArret = source.BitsArret; destination.SlaveId = source.SlaveId; }
        private static void CopierDans(ParametresScan source, ParametresScan destination) { destination.CodeFonction = source.CodeFonction; destination.AdresseDebut = source.AdresseDebut; destination.AdresseFin = source.AdresseFin; destination.TailleTrame = source.TailleTrame; destination.TimeoutMillisecondes = source.TimeoutMillisecondes; destination.NombreRetries = source.NombreRetries; destination.DelaiInterTrameMillisecondes = source.DelaiInterTrameMillisecondes; }
    }
}
