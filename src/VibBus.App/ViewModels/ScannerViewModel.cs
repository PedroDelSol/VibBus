using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using VibBus.App.Localisation;
using VibBus.App.Services;
using VibBus.Core.Scanner;
using VibBus.Core.Types;

namespace VibBus.App.ViewModels
{
    public sealed class ScannerViewModel : ViewModelBase
    {
        private readonly SessionVibBus _session;
        private readonly IServiceDialogue _dialogues;
        private readonly ScannerModbus _scanner = new ScannerModbus();
        private string _signatureDernierScan;
        private string _recherche = string.Empty;
        private string _filtreEtat = "Tous";
        private bool _uniquementModifies;
        private bool _uniquementNonZero;
        private string _statut = "Prêt";
        private double _progression;
        private int _nombreValides;
        private int _nombreNonZero;
        private int _nombreInvalides;
        private int _nombreErreurs;
        private TimeSpan? _tempsRestant;
        private string _champFiltreNumerique = "Aucun";
        private string _operateurFiltreNumerique = "Aucun";
        private long _valeurFiltre1;
        private long _valeurFiltre2;
        private List<string> _colonnesVisibles = new List<string>();
        private List<string> _ordreColonnes = new List<string>();

        public ScannerViewModel(SessionVibBus session, IServiceDialogue dialogues)
        {
            _session = session;
            _dialogues = dialogues;
            CodesFonction = new ObservableCollection<OptionCodeFonction>
            {
                new OptionCodeFonction(CodeFonctionModbus.LectureCoils, "FC01 — Coils"),
                new OptionCodeFonction(CodeFonctionModbus.LectureEntreesDiscretes, "FC02 — Discrete Inputs"),
                new OptionCodeFonction(CodeFonctionModbus.LectureRegistresMaintien, "FC03 — Holding Registers"),
                new OptionCodeFonction(CodeFonctionModbus.LectureRegistresEntree, "FC04 — Input Registers")
            };
            EtatsFiltres = new ObservableCollection<OptionFiltre>(new[]
            {
                new OptionFiltre("Tous", "FiltreTous"),
                new OptionFiltre("Valide", "FiltreValide"),
                new OptionFiltre("Zero", "FiltreZero"),
                new OptionFiltre("NonZero", "FiltreNonZero"),
                new OptionFiltre("Modifie", "FiltreModifie"),
                new OptionFiltre("Invalide", "FiltreInvalide"),
                new OptionFiltre("Timeout", "FiltreTimeout"),
                new OptionFiltre("Erreur", "FiltreErreur")
            });
            ChampsFiltresNumeriques = new ObservableCollection<OptionFiltre>(new[]
            {
                new OptionFiltre("Aucun", "Aucun"),
                new OptionFiltre("Adresse", "Adresse"),
                new OptionFiltre("Valeur", "Valeur"),
                new OptionFiltre("INT16", "INT16"),
                new OptionFiltre("UINT16", "UINT16")
            });
            OperateursFiltresNumeriques = new ObservableCollection<OptionFiltre>(new[]
            {
                new OptionFiltre("Aucun", "Aucun"),
                new OptionFiltre("=", "="),
                new OptionFiltre("<>", "<>"),
                new OptionFiltre(">", ">"),
                new OptionFiltre("<", "<"),
                new OptionFiltre(">=", ">="),
                new OptionFiltre("<=", "<="),
                new OptionFiltre("Entre", "Entre")
            });
            Zones = new ObservableCollection<ZoneContigue>();
            ResultatsVue = CollectionViewSource.GetDefaultView(_session.Resultats);
            ResultatsVue.Filter = FiltrerRegistre;
            DemarrerCommande = new CommandeAsynchrone(DemarrerAsync, () => _session.EstConnecte && !_session.OperationActive);
            PauseCommande = new CommandeDelegate(_scanner.MettreEnPause, () => _scanner.EstEnCours && _scanner.Etat != EtatScanner.Pause);
            ReprendreCommande = new CommandeDelegate(_scanner.Reprendre, () => _scanner.EstEnCours);
            StopCommande = new CommandeDelegate(_scanner.DemanderArret, () => _scanner.EstEnCours);
            ReinitialiserFiltresCommande = new CommandeDelegate(ReinitialiserFiltres);
            _session.EtatConnexionModifie += (_, __) => ActualiserCommandes();
            _session.PropertyChanged += (_, __) => ActualiserCommandes();
            RessourcesTextes.CultureModifiee += (_, __) => ActualiserLibellesFiltres();
        }

        public ObservableCollection<OptionCodeFonction> CodesFonction { get; }
        public ObservableCollection<OptionFiltre> EtatsFiltres { get; }
        public ObservableCollection<OptionFiltre> ChampsFiltresNumeriques { get; }
        public ObservableCollection<OptionFiltre> OperateursFiltresNumeriques { get; }
        public ObservableCollection<ZoneContigue> Zones { get; }
        public ICollectionView ResultatsVue { get; }
        public CommandeAsynchrone DemarrerCommande { get; }
        public CommandeDelegate PauseCommande { get; }
        public CommandeDelegate ReprendreCommande { get; }
        public CommandeDelegate StopCommande { get; }
        public CommandeDelegate ReinitialiserFiltresCommande { get; }

        public CodeFonctionModbus CodeFonction
        {
            get => _session.ParametresScan.CodeFonction;
            set { _session.ParametresScan.CodeFonction = value; NotifierChangement(); }
        }

        public ushort AdresseDebut { get => _session.ParametresScan.AdresseDebut; set { _session.ParametresScan.AdresseDebut = value; NotifierChangement(); } }
        public ushort AdresseFin { get => _session.ParametresScan.AdresseFin; set { _session.ParametresScan.AdresseFin = value; NotifierChangement(); } }
        public ushort TailleTrame { get => _session.ParametresScan.TailleTrame; set { _session.ParametresScan.TailleTrame = value; NotifierChangement(); } }
        public int TimeoutMillisecondes { get => _session.ParametresScan.TimeoutMillisecondes; set { _session.ParametresScan.TimeoutMillisecondes = value; NotifierChangement(); } }
        public int NombreRetries { get => _session.ParametresScan.NombreRetries; set { _session.ParametresScan.NombreRetries = value; NotifierChangement(); } }
        public int DelaiInterTrameMillisecondes { get => _session.ParametresScan.DelaiInterTrameMillisecondes; set { _session.ParametresScan.DelaiInterTrameMillisecondes = value; NotifierChangement(); } }

        public RegistreModbus RegistreSelectionne
        {
            get => _session.RegistreSelectionne;
            set { _session.RegistreSelectionne = value; NotifierChangement(); }
        }

        public string Recherche
        {
            get => _recherche;
            set { if (Definir(ref _recherche, value ?? string.Empty)) ResultatsVue.Refresh(); }
        }

        public string FiltreEtat
        {
            get => _filtreEtat;
            set { if (Definir(ref _filtreEtat, NormaliserFiltreEtat(value))) ResultatsVue.Refresh(); }
        }

        public bool UniquementModifies
        {
            get => _uniquementModifies;
            set { if (Definir(ref _uniquementModifies, value)) ResultatsVue.Refresh(); }
        }

        public bool UniquementNonZero
        {
            get => _uniquementNonZero;
            set { if (Definir(ref _uniquementNonZero, value)) ResultatsVue.Refresh(); }
        }

        public string ChampFiltreNumerique
        {
            get => _champFiltreNumerique;
            set { if (Definir(ref _champFiltreNumerique, value ?? "Aucun")) ResultatsVue.Refresh(); }
        }

        public string OperateurFiltreNumerique
        {
            get => _operateurFiltreNumerique;
            set { if (Definir(ref _operateurFiltreNumerique, value ?? "Aucun")) ResultatsVue.Refresh(); }
        }

        public long ValeurFiltre1
        {
            get => _valeurFiltre1;
            set { if (Definir(ref _valeurFiltre1, value)) ResultatsVue.Refresh(); }
        }

        public long ValeurFiltre2
        {
            get => _valeurFiltre2;
            set { if (Definir(ref _valeurFiltre2, value)) ResultatsVue.Refresh(); }
        }

        public string Statut { get => _statut; private set => Definir(ref _statut, value); }
        public double Progression { get => _progression; private set => Definir(ref _progression, value); }
        public int NombreValides { get => _nombreValides; private set => Definir(ref _nombreValides, value); }
        public int NombreNonZero { get => _nombreNonZero; private set => Definir(ref _nombreNonZero, value); }
        public int NombreInvalides { get => _nombreInvalides; private set => Definir(ref _nombreInvalides, value); }
        public int NombreErreurs { get => _nombreErreurs; private set => Definir(ref _nombreErreurs, value); }
        public TimeSpan? TempsRestant { get => _tempsRestant; private set => Definir(ref _tempsRestant, value); }

        public IReadOnlyList<string> ColonnesVisibles => _colonnesVisibles;

        public IReadOnlyList<string> OrdreColonnes => _ordreColonnes;

        public void ActualiserDepuisSession()
        {
            NotifierTout();
            ResultatsVue.Refresh();
        }

        public void InitialiserReferenceDepuisSession()
        {
            _signatureDernierScan = _session.Resultats.Count > 0 ? ConstruireSignature() : null;
        }

        public ConfigurationAffichage ConstruireConfigurationAffichage()
        {
            return new ConfigurationAffichage
            {
                FiltreEtat = FiltreEtat,
                Recherche = Recherche,
                UniquementModifies = UniquementModifies,
                UniquementNonZero = UniquementNonZero,
                ChampFiltreNumerique = ChampFiltreNumerique,
                OperateurFiltreNumerique = OperateurFiltreNumerique,
                ValeurFiltre1 = ValeurFiltre1,
                ValeurFiltre2 = ValeurFiltre2,
                ColonnesVisibles = _colonnesVisibles.ToList(),
                OrdreColonnes = _ordreColonnes.ToList()
            };
        }

        public void AppliquerConfigurationAffichage(ConfigurationAffichage configuration)
        {
            configuration = configuration ?? new ConfigurationAffichage();
            FiltreEtat = configuration.FiltreEtat ?? "Tous";
            Recherche = configuration.Recherche ?? string.Empty;
            UniquementModifies = configuration.UniquementModifies;
            UniquementNonZero = configuration.UniquementNonZero;
            ChampFiltreNumerique = configuration.ChampFiltreNumerique ?? "Aucun";
            OperateurFiltreNumerique = configuration.OperateurFiltreNumerique ?? "Aucun";
            ValeurFiltre1 = configuration.ValeurFiltre1;
            ValeurFiltre2 = configuration.ValeurFiltre2;
            _colonnesVisibles = configuration.ColonnesVisibles?.Distinct().ToList() ?? new List<string>();
            _ordreColonnes = configuration.OrdreColonnes?.Distinct().ToList() ?? new List<string>();
            NotifierChangement(nameof(ColonnesVisibles));
            NotifierChangement(nameof(OrdreColonnes));
        }

        public void MemoriserColonnes(IEnumerable<string> colonnesVisibles, IEnumerable<string> ordreColonnes)
        {
            _colonnesVisibles = (colonnesVisibles ?? Enumerable.Empty<string>()).Distinct().ToList();
            _ordreColonnes = (ordreColonnes ?? Enumerable.Empty<string>()).Distinct().ToList();
        }

        private async Task DemarrerAsync()
        {
            IReadOnlyDictionary<ushort, RegistreModbus> precedents = null;
            var signature = ConstruireSignature();
            if (string.Equals(signature, _signatureDernierScan, StringComparison.Ordinal))
            {
                precedents = _session.ObtenirResultatsParAdresse();
            }

            _session.Resultats.Clear();
            Zones.Clear();
            Progression = 0;
            _session.OperationActive = true;
            ActualiserCommandes();
            try
            {
                var progression = new Progress<ProgressionScan>(MettreAJourProgression);
                var contexte = new ContexteExecutionScan
                {
                    RegistresPrecedents = precedents,
                    Progression = progression,
                    ResultatMisAJour = registre => Application.Current.Dispatcher.BeginInvoke(new Action(() => AjouterOuRemplacer(registre))),
                    DemanderSubdivisionAsync = DemanderSubdivisionAsync
                };

                var resultat = await _scanner.ExecuterAsync(
                    _session.Client,
                    _session.IdentifiantUnite,
                    _session.ParametresScan,
                    contexte,
                    CancellationToken.None);

                _session.RemplacerResultats(resultat.Registres);
                foreach (var zone in DetecteurZonesContigues.Detecter(resultat.Registres)) Zones.Add(zone);
                ResultatsVue.Refresh();
                _signatureDernierScan = signature;
                Statut = resultat.EtatFinal == EtatScanner.Termine
                    ? string.Format(RessourcesTextes.Obtenir("ScanTermine"), resultat.Duree.ToString(@"hh\:mm\:ss"))
                    : (string.IsNullOrEmpty(resultat.MessageErreur) ? RessourcesTextes.Obtenir("ScanArrete") : resultat.MessageErreur);
            }
            catch (Exception exception)
            {
                Statut = RessourcesTextes.Obtenir("Erreur");
                _dialogues.AfficherErreur("Scanner Modbus", exception.Message);
            }
            finally
            {
                _session.OperationActive = false;
                ActualiserCommandes();
            }
        }

        private Task<DecisionSubdivision> DemanderSubdivisionAsync(DemandeSubdivision demande)
        {
            var dispatcher = Application.Current.Dispatcher;
            var decision = dispatcher.CheckAccess()
                ? _dialogues.DemanderSubdivision(demande)
                : dispatcher.Invoke(() => _dialogues.DemanderSubdivision(demande));
            return Task.FromResult(decision);
        }

        private void MettreAJourProgression(ProgressionScan progression)
        {
            Progression = progression.Pourcentage;
            NombreValides = progression.NombreValides;
            NombreNonZero = progression.NombreNonZero;
            NombreInvalides = progression.NombreInvalides;
            NombreErreurs = progression.NombreErreurs;
            TempsRestant = progression.TempsRestantEstime;
            Statut = string.Format(
                RessourcesTextes.Obtenir("ProgressionScan"),
                progression.Etat,
                progression.AdresseCourante,
                progression.NombreTraite,
                progression.NombreTotal);
            ActualiserCommandes();
        }

        private void AjouterOuRemplacer(RegistreModbus registre)
        {
            var existant = _session.Resultats.FirstOrDefault(item => item.Adresse == registre.Adresse);
            if (existant == null) _session.Resultats.Add(registre);
            ResultatsVue.Refresh();
        }

        private bool FiltrerRegistre(object objet)
        {
            if (!(objet is RegistreModbus registre)) return false;
            if (UniquementModifies && !registre.EstModifie) return false;
            if (UniquementNonZero && registre.EtatLecture != EtatLecture.ValideNonZero) return false;

            switch (FiltreEtat)
            {
                case "Valide": if (registre.EtatLecture != EtatLecture.ValideZero && registre.EtatLecture != EtatLecture.ValideNonZero) return false; break;
                case "Zero": if (registre.EtatLecture != EtatLecture.ValideZero) return false; break;
                case "NonZero": if (registre.EtatLecture != EtatLecture.ValideNonZero) return false; break;
                case "Modifie": if (!registre.EstModifie) return false; break;
                case "Invalide": if (registre.EtatLecture != EtatLecture.IllegalDataAddress && registre.EtatLecture != EtatLecture.IllegalFunction) return false; break;
                case "Timeout": if (registre.EtatLecture != EtatLecture.Timeout) return false; break;
                case "Erreur": if (registre.EtatLecture == EtatLecture.ValideZero || registre.EtatLecture == EtatLecture.ValideNonZero || registre.EtatLecture == EtatLecture.NonLu) return false; break;
            }

            if (!AppliquerFiltreNumerique(registre)) return false;

            if (string.IsNullOrWhiteSpace(Recherche)) return true;
            var recherche = Recherche.Trim();
            return registre.Adresse.ToString().IndexOf(recherche, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (registre.Reference ?? string.Empty).IndexOf(recherche, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (registre.ValeurActuelle?.ToString() ?? string.Empty).IndexOf(recherche, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (registre.Commentaire ?? string.Empty).IndexOf(recherche, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void ReinitialiserFiltres()
        {
            _recherche = string.Empty;
            _filtreEtat = "Tous";
            _uniquementModifies = false;
            _uniquementNonZero = false;
            _champFiltreNumerique = "Aucun";
            _operateurFiltreNumerique = "Aucun";
            _valeurFiltre1 = 0;
            _valeurFiltre2 = 0;
            NotifierChangement(nameof(Recherche));
            NotifierChangement(nameof(FiltreEtat));
            NotifierChangement(nameof(UniquementModifies));
            NotifierChangement(nameof(UniquementNonZero));
            NotifierChangement(nameof(ChampFiltreNumerique));
            NotifierChangement(nameof(OperateurFiltreNumerique));
            NotifierChangement(nameof(ValeurFiltre1));
            NotifierChangement(nameof(ValeurFiltre2));
            ResultatsVue.Refresh();
        }

        private bool AppliquerFiltreNumerique(RegistreModbus registre)
        {
            if (ChampFiltreNumerique == "Aucun" || OperateurFiltreNumerique == "Aucun") return true;
            long? valeur = null;
            switch (ChampFiltreNumerique)
            {
                case "Adresse": valeur = registre.Adresse; break;
                case "Valeur":
                case "UINT16": valeur = registre.ValeurActuelle; break;
                case "INT16": valeur = registre.Int16; break;
            }

            if (!valeur.HasValue) return false;
            switch (OperateurFiltreNumerique)
            {
                case "=": return valeur.Value == ValeurFiltre1;
                case "<>": return valeur.Value != ValeurFiltre1;
                case ">": return valeur.Value > ValeurFiltre1;
                case "<": return valeur.Value < ValeurFiltre1;
                case ">=": return valeur.Value >= ValeurFiltre1;
                case "<=": return valeur.Value <= ValeurFiltre1;
                case "Entre": return valeur.Value >= Math.Min(ValeurFiltre1, ValeurFiltre2) && valeur.Value <= Math.Max(ValeurFiltre1, ValeurFiltre2);
                default: return true;
            }
        }

        private string ConstruireSignature()
        {
            var cible = _session.ModeConnexion == ModeConnexion.Tcp
                ? $"TCP|{_session.ConfigurationTcp.AdresseIp}|{_session.ConfigurationTcp.Port}|{_session.ConfigurationTcp.UnitId}"
                : $"RTU|{_session.ConfigurationRtu.PortSerie}|{_session.ConfigurationRtu.Baudrate}|{_session.ConfigurationRtu.Parite}|{_session.ConfigurationRtu.BitsDonnees}|{_session.ConfigurationRtu.BitsArret}|{_session.ConfigurationRtu.SlaveId}";
            return $"{cible}|{CodeFonction}|{AdresseDebut}|{AdresseFin}";
        }

        private void ActualiserLibellesFiltres()
        {
            foreach (var option in EtatsFiltres.Concat(ChampsFiltresNumeriques).Concat(OperateursFiltresNumeriques))
            {
                option.ActualiserLangue();
            }
        }

        private static string NormaliserFiltreEtat(string valeur)
        {
            switch (valeur)
            {
                case "Zéro":
                case "Zero":
                    return "Zero";
                case "Modifié":
                case "Changed":
                case "Modifie":
                    return "Modifie";
                default:
                    return string.IsNullOrWhiteSpace(valeur) ? "Tous" : valeur;
            }
        }

        private void ActualiserCommandes()
        {
            DemarrerCommande.Actualiser();
            PauseCommande.Actualiser();
            ReprendreCommande.Actualiser();
            StopCommande.Actualiser();
        }
    }
}
