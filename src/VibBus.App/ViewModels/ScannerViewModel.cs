using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using VibBus.App.Localisation;
using VibBus.App.Services;
using VibBus.Core.Fonctions;
using VibBus.Core.Scanner;
using VibBus.Core.Types;

namespace VibBus.App.ViewModels
{
    public sealed class ScannerViewModel : ViewModelBase
    {
        private readonly SessionVibBus _session;
        private readonly IServiceDialogue _dialogues;
        private readonly ScannerModbus _scanner = new ScannerModbus();
        private readonly Dictionary<ushort, RegistreModbus> _registresParAdresse = new Dictionary<ushort, RegistreModbus>();
        private readonly Queue<RegistreModbus> _registresRecus = new Queue<RegistreModbus>();
        private const int TailleLotReception = 500;
        private bool _receptionPlanifiee;
        private bool _actualisationEnAttente;
        private string _messageVide = string.Empty;
        private string _resumeAffichage = string.Empty;
        private string _signatureDernierScan;
        private string _recherche = string.Empty;
        private string _filtreEtat = "Tous";
        private bool _uniquementModifies;
        private bool _uniquementNonZero;
        private string _statut = RessourcesTextes.Obtenir("Pret");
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
        private string _formatAffichageValeur = nameof(FormatValeurRegistre.UInt16);
        private string _ordreAffichageOctets = nameof(OrdreOctets.Normal);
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
            FormatsAffichage = new ObservableCollection<OptionFiltre>(new[]
            {
                new OptionFiltre(nameof(FormatValeurRegistre.UInt16), "FormatUInt16"),
                new OptionFiltre(nameof(FormatValeurRegistre.Int16), "FormatInt16"),
                new OptionFiltre(nameof(FormatValeurRegistre.UInt32), "FormatUInt32"),
                new OptionFiltre(nameof(FormatValeurRegistre.Int32), "FormatInt32"),
                new OptionFiltre(nameof(FormatValeurRegistre.Real), "FormatReal"),
                new OptionFiltre(nameof(FormatValeurRegistre.UInt64), "FormatUInt64"),
                new OptionFiltre(nameof(FormatValeurRegistre.Int64), "FormatInt64"),
                new OptionFiltre(nameof(FormatValeurRegistre.LReal), "FormatLReal"),
                new OptionFiltre(nameof(FormatValeurRegistre.Hexadecimal), "FormatHexadecimal"),
                new OptionFiltre(nameof(FormatValeurRegistre.Binaire), "FormatBinaire")
            });
            OrdresAffichage = new ObservableCollection<OptionFiltre>(new[]
            {
                new OptionFiltre(nameof(OrdreOctets.Normal), "OrdreNormal"),
                new OptionFiltre(nameof(OrdreOctets.ByteSwap), "OrdreByteSwap"),
                new OptionFiltre(nameof(OrdreOctets.WordSwap), "OrdreWordSwap"),
                new OptionFiltre(nameof(OrdreOctets.ByteEtWordSwap), "OrdreByteEtWordSwap")
            });
            Zones = new ObservableCollection<ZoneContigue>();
            ResultatsVue = CollectionViewSource.GetDefaultView(_session.Resultats);
            ResultatsVue.Filter = FiltrerRegistre;
            foreach (var registre in _session.Resultats) _registresParAdresse[registre.Adresse] = registre;
            _session.Resultats.CollectionChanged += Resultats_CollectionChanged;
            DemarrerCommande = new CommandeAsynchrone(DemarrerAsync, () => _session.EstConnecte && !_session.OperationActive);
            PauseCommande = new CommandeDelegate(_scanner.MettreEnPause, () => _scanner.EstEnCours && !_scanner.PauseDemandee && !_scanner.ArretDemande);
            ReprendreCommande = new CommandeDelegate(_scanner.Reprendre, () => _scanner.EstEnCours && _scanner.PauseDemandee && !_scanner.ArretDemande);
            StopCommande = new CommandeDelegate(_scanner.DemanderArret, () => _scanner.EstEnCours && !_scanner.ArretDemande);
            ReinitialiserFiltresCommande = new CommandeDelegate(ReinitialiserFiltres);
            _scanner.EtatModifie += Scanner_EtatModifie;
            _session.EtatConnexionModifie += (_, __) => { ActualiserCommandes(); ActualiserResume(); };
            _session.PropertyChanged += (_, __) => { ActualiserCommandes(); ActualiserResume(); };
            RessourcesTextes.CultureModifiee += (_, __) => ActualiserLibellesFiltres();
            ActualiserResume();
        }

        public ObservableCollection<OptionCodeFonction> CodesFonction { get; }
        public ObservableCollection<OptionFiltre> EtatsFiltres { get; }
        public ObservableCollection<OptionFiltre> ChampsFiltresNumeriques { get; }
        public ObservableCollection<OptionFiltre> OperateursFiltresNumeriques { get; }
        public ObservableCollection<OptionFiltre> FormatsAffichage { get; }
        public ObservableCollection<OptionFiltre> OrdresAffichage { get; }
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
            set { if (Definir(ref _recherche, value ?? string.Empty)) ActualiserVue(); }
        }

        public string FiltreEtat
        {
            get => _filtreEtat;
            set { if (Definir(ref _filtreEtat, NormaliserFiltreEtat(value))) ActualiserVue(); }
        }

        public bool UniquementModifies
        {
            get => _uniquementModifies;
            set { if (Definir(ref _uniquementModifies, value)) ActualiserVue(); }
        }

        public bool UniquementNonZero
        {
            get => _uniquementNonZero;
            set { if (Definir(ref _uniquementNonZero, value)) ActualiserVue(); }
        }

        public string ChampFiltreNumerique
        {
            get => _champFiltreNumerique;
            set { if (Definir(ref _champFiltreNumerique, value ?? "Aucun")) ActualiserVue(); }
        }

        public string OperateurFiltreNumerique
        {
            get => _operateurFiltreNumerique;
            set { if (Definir(ref _operateurFiltreNumerique, value ?? "Aucun")) ActualiserVue(); }
        }

        public long ValeurFiltre1
        {
            get => _valeurFiltre1;
            set { if (Definir(ref _valeurFiltre1, value)) ActualiserVue(); }
        }

        public long ValeurFiltre2
        {
            get => _valeurFiltre2;
            set { if (Definir(ref _valeurFiltre2, value)) ActualiserVue(); }
        }

        public string FormatAffichageValeur
        {
            get => _formatAffichageValeur;
            set
            {
                if (Definir(ref _formatAffichageValeur, NormaliserFormatAffichage(value)))
                {
                    ActualiserValeursAffichees();
                }
            }
        }

        public string OrdreAffichageOctets
        {
            get => _ordreAffichageOctets;
            set
            {
                if (Definir(ref _ordreAffichageOctets, NormaliserOrdreAffichage(value)))
                {
                    ActualiserValeursAffichees();
                }
            }
        }

        public string Statut { get => _statut; private set => Definir(ref _statut, value); }
        public double Progression { get => _progression; private set => Definir(ref _progression, value); }
        public int NombreValides { get => _nombreValides; private set => Definir(ref _nombreValides, value); }
        public int NombreNonZero { get => _nombreNonZero; private set => Definir(ref _nombreNonZero, value); }
        public int NombreInvalides { get => _nombreInvalides; private set => Definir(ref _nombreInvalides, value); }
        public int NombreErreurs { get => _nombreErreurs; private set => Definir(ref _nombreErreurs, value); }
        public TimeSpan? TempsRestant { get => _tempsRestant; private set => Definir(ref _tempsRestant, value); }

        /// <summary>Explique pourquoi la grille est vide ; chaîne vide dès qu'une ligne est affichée.</summary>
        public string MessageVide { get => _messageVide; private set => Definir(ref _messageVide, value); }

        public string ResumeAffichage { get => _resumeAffichage; private set => Definir(ref _resumeAffichage, value); }

        public IReadOnlyList<string> ColonnesVisibles => _colonnesVisibles;

        public IReadOnlyList<string> OrdreColonnes => _ordreColonnes;

        public void ActualiserDepuisSession()
        {
            NotifierTout();
            ActualiserValeursAffichees();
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
                FormatAffichageValeur = FormatAffichageValeur,
                OrdreAffichageOctets = OrdreAffichageOctets,
                AfficherValeurInterpretee = _colonnesVisibles.Count == 0 || _colonnesVisibles.Contains("ValeurAffichee"),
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
            FormatAffichageValeur = configuration.FormatAffichageValeur;
            OrdreAffichageOctets = configuration.OrdreAffichageOctets;
            _colonnesVisibles = configuration.ColonnesVisibles?.Distinct().ToList() ?? new List<string>();
            if (!configuration.AfficherValeurInterpretee.HasValue &&
                _colonnesVisibles.Count > 0 &&
                !_colonnesVisibles.Contains("ValeurAffichee"))
            {
                _colonnesVisibles.Add("ValeurAffichee");
            }
            _ordreColonnes = configuration.OrdreColonnes?.Distinct().ToList() ?? new List<string>();
            if (!_ordreColonnes.Contains("ValeurAffichee")) _ordreColonnes.Add("ValeurAffichee");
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
            var parametresExecution = CopierParametresScan(_session.ParametresScan);
            var client = _session.Client;
            var identifiantUnite = _session.IdentifiantUnite;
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
                    ResultatMisAJour = RecevoirRegistre,
                    DemanderSubdivisionAsync = DemanderSubdivisionAsync
                };

                var resultat = await Task.Run(() => _scanner.ExecuterAsync(
                        client,
                        identifiantUnite,
                        parametresExecution,
                        contexte,
                        CancellationToken.None));

                // Les registres reçus sont déjà affichés : seuls les non lus restent à ajouter.
                // La sélection, le défilement et une saisie en cours sont ainsi conservés.
                TraiterRegistresRecus(int.MaxValue);
                foreach (var registre in resultat.Registres)
                {
                    if (!_registresParAdresse.ContainsKey(registre.Adresse)) _session.Resultats.Add(registre);
                }

                if (RegistreSelectionne == null) RegistreSelectionne = _session.Resultats.FirstOrDefault();
                foreach (var zone in DetecteurZonesContigues.Detecter(resultat.Registres)) Zones.Add(zone);
                ActualiserValeursAffichees();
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
                TempsRestant = null;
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
                ConvertisseurTexteEtat.Traduire(progression.Etat),
                progression.AdresseCourante,
                progression.NombreTraite,
                progression.NombreTotal);
            if (progression.TempsRestantEstime.HasValue)
            {
                Statut += " — " + string.Format(
                    RessourcesTextes.Obtenir("TempsRestant"),
                    progression.TempsRestantEstime.Value.ToString(@"hh\:mm\:ss"));
            }

            ActualiserCommandes();
        }

        /// <summary>
        /// Appelé par le thread de scan : les registres sont mis en file, puis affichés
        /// par lots pour que l'interface reste disponible sur les grandes plages.
        /// </summary>
        private void RecevoirRegistre(RegistreModbus registre)
        {
            lock (_registresRecus)
            {
                _registresRecus.Enqueue(registre);
                if (_receptionPlanifiee) return;
                _receptionPlanifiee = true;
            }

            PlanifierReception();
        }

        private void PlanifierReception()
        {
            Application.Current.Dispatcher.BeginInvoke(
                new Action(() => TraiterRegistresRecus(TailleLotReception)),
                DispatcherPriority.Background);
        }

        private void TraiterRegistresRecus(int tailleMaximale)
        {
            var lot = new List<RegistreModbus>();
            bool resteDesRegistres;
            lock (_registresRecus)
            {
                while (_registresRecus.Count > 0 && lot.Count < tailleMaximale) lot.Add(_registresRecus.Dequeue());
                resteDesRegistres = _registresRecus.Count > 0;
                _receptionPlanifiee = resteDesRegistres;
            }

            foreach (var registre in lot)
            {
                if (_registresParAdresse.ContainsKey(registre.Adresse)) registre.SignalerModification();
                else _session.Resultats.Add(registre);
                ActualiserValeursAfficheesAutour(registre.Adresse);
            }

            if (lot.Count > 0) ActualiserResume();
            if (resteDesRegistres) PlanifierReception();
        }

        private void Resultats_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                foreach (RegistreModbus registre in e.NewItems) _registresParAdresse[registre.Adresse] = registre;
                return;
            }

            _registresParAdresse.Clear();
            foreach (var registre in _session.Resultats) _registresParAdresse[registre.Adresse] = registre;
        }

        /// <summary>
        /// WPF interdit de rafraîchir la vue pendant la saisie d'un commentaire. La demande
        /// est alors différée jusqu'à la fin de l'édition de la ligne.
        /// </summary>
        private void ActualiserVue()
        {
            if (ResultatsVue is IEditableCollectionView vueEditable && vueEditable.IsEditingItem)
            {
                _actualisationEnAttente = true;
                return;
            }

            _actualisationEnAttente = false;
            ResultatsVue.Refresh();
            ActualiserResume();
        }

        public void TerminerEdition()
        {
            if (_actualisationEnAttente) ActualiserVue();
        }

        private void ActualiserResume()
        {
            var nombreAffiches = (ResultatsVue as CollectionView)?.Count ?? 0;
            var nombreTotal = _session.Resultats.Count;
            ResumeAffichage = nombreTotal == 0
                ? string.Empty
                : string.Format(RessourcesTextes.Obtenir("ResumeAffichage"), nombreAffiches, nombreTotal);

            string cle = null;
            if (nombreTotal == 0)
            {
                cle = !_session.EstConnecte ? "VideNonConnecte" : (_scanner.EstEnCours ? "VideScanEnCours" : "VidePretAScanner");
            }
            else if (nombreAffiches == 0)
            {
                cle = "VideFiltres";
            }

            MessageVide = cle == null ? string.Empty : RessourcesTextes.Obtenir(cle);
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
                   (registre.ValeurAffichee ?? string.Empty).IndexOf(recherche, StringComparison.OrdinalIgnoreCase) >= 0 ||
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
            ActualiserVue();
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
            foreach (var option in EtatsFiltres
                .Concat(ChampsFiltresNumeriques)
                .Concat(OperateursFiltresNumeriques)
                .Concat(FormatsAffichage)
                .Concat(OrdresAffichage))
            {
                option.ActualiserLangue();
            }

            if (_session.Resultats.Count == 0 && !_scanner.EstEnCours) Statut = RessourcesTextes.Obtenir("Pret");
            CollectionViewSource.GetDefaultView(Zones).Refresh();
            ActualiserValeursAffichees();
        }

        private void ActualiserValeursAffichees()
        {
            foreach (var registre in _session.Resultats)
            {
                registre.ValeurAffichee = FormaterValeur(registre.Adresse, _registresParAdresse);
            }

            ActualiserVue();
        }

        private void ActualiserValeursAfficheesAutour(ushort adresseRecue)
        {
            var format = ObtenirFormatAffichage();
            var nombreMots = FormateurValeurRegistre.ObtenirNombreMots(format);
            var premiereAdresse = Math.Max(0, adresseRecue - nombreMots + 1);
            for (var adresse = premiereAdresse; adresse <= adresseRecue; adresse++)
            {
                if (_registresParAdresse.TryGetValue((ushort)adresse, out var registre))
                {
                    registre.ValeurAffichee = FormaterValeur((ushort)adresse, _registresParAdresse);
                }
            }
        }

        private string FormaterValeur(ushort adresse, IReadOnlyDictionary<ushort, RegistreModbus> registres)
        {
            var format = ObtenirFormatAffichage();
            var nombreMots = FormateurValeurRegistre.ObtenirNombreMots(format);
            var mots = new ushort[nombreMots];
            for (var index = 0; index < nombreMots; index++)
            {
                var adresseMot = (long)adresse + index;
                if (adresseMot > ushort.MaxValue ||
                    !registres.TryGetValue((ushort)adresseMot, out var registre) ||
                    !registre.ValeurActuelle.HasValue ||
                    !EstLectureValide(registre.EtatLecture))
                {
                    return string.Empty;
                }

                mots[index] = registre.ValeurActuelle.Value;
            }

            return FormateurValeurRegistre.Formater(format, ObtenirOrdreAffichage(), mots);
        }

        private FormatValeurRegistre ObtenirFormatAffichage()
        {
            return Enum.TryParse(FormatAffichageValeur, true, out FormatValeurRegistre format)
                ? format
                : FormatValeurRegistre.UInt16;
        }

        private OrdreOctets ObtenirOrdreAffichage()
        {
            return Enum.TryParse(OrdreAffichageOctets, true, out OrdreOctets ordre)
                ? ordre
                : OrdreOctets.Normal;
        }

        private static bool EstLectureValide(EtatLecture etat)
        {
            return etat == EtatLecture.ValideZero || etat == EtatLecture.ValideNonZero;
        }

        private static string NormaliserFormatAffichage(string valeur)
        {
            return Enum.TryParse(valeur, true, out FormatValeurRegistre format)
                ? format.ToString()
                : FormatValeurRegistre.UInt16.ToString();
        }

        private static string NormaliserOrdreAffichage(string valeur)
        {
            return Enum.TryParse(valeur, true, out OrdreOctets ordre)
                ? ordre.ToString()
                : OrdreOctets.Normal.ToString();
        }

        private static ParametresScan CopierParametresScan(ParametresScan source)
        {
            return new ParametresScan
            {
                CodeFonction = source.CodeFonction,
                AdresseDebut = source.AdresseDebut,
                AdresseFin = source.AdresseFin,
                TailleTrame = source.TailleTrame,
                TimeoutMillisecondes = source.TimeoutMillisecondes,
                NombreRetries = source.NombreRetries,
                DelaiInterTrameMillisecondes = source.DelaiInterTrameMillisecondes
            };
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

        private void Scanner_EtatModifie(object sender, EventArgs e)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess())
            {
                ActualiserCommandes();
                return;
            }

            dispatcher.BeginInvoke(new Action(ActualiserCommandes));
        }
    }
}
