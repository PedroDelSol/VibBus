using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VibBus.App.Localisation;
using VibBus.App.Services;
using VibBus.Core.Monitoring;
using VibBus.Core.Types;

namespace VibBus.App.ViewModels
{
    public sealed class MonitoringViewModel : ViewModelBase
    {
        private readonly SessionVibBus _session;
        private readonly IServiceDialogue _dialogues;
        private readonly MonitoringModbus _monitoring = new MonitoringModbus();
        private ushort _adresseAAjouter;
        private ushort? _adresseSelectionnee;
        private int _periodeMillisecondes = 500;
        private const int TailleHistorique = 1000;
        private string _messageVide = string.Empty;
        private string _statut = RessourcesTextes.Obtenir("Arrete");

        public MonitoringViewModel(SessionVibBus session, IServiceDialogue dialogues)
        {
            _session = session;
            _dialogues = dialogues;
            Adresses = new ObservableCollection<ushort>();
            ValeursActuelles = new ObservableCollection<AcquisitionMonitoring>();
            Historique = new ObservableCollection<AcquisitionMonitoring>();
            AjouterAdresseCommande = new CommandeDelegate(AjouterAdresse);
            AjouterSelectionCommande = new CommandeDelegate(AjouterSelection, () => _session.RegistreSelectionne != null);
            RetirerAdresseCommande = new CommandeDelegate(RetirerAdresse, () => AdresseSelectionnee.HasValue);
            DemarrerCommande = new CommandeAsynchrone(DemarrerAsync, () => _session.EstConnecte && !_session.OperationActive && Adresses.Count > 0);
            PauseCommande = new CommandeDelegate(Pause, () => _monitoring.EstEnCours && !_monitoring.EstEnPause);
            ReprendreCommande = new CommandeDelegate(Reprendre, () => _monitoring.EstEnCours && _monitoring.EstEnPause);
            StopCommande = new CommandeDelegate(_monitoring.DemanderArret, () => _monitoring.EstEnCours);
            EffacerHistoriqueCommande = new CommandeDelegate(EffacerHistorique);
            _session.EtatConnexionModifie += (_, __) => ActualiserCommandes();
            _session.PropertyChanged += (_, __) => ActualiserCommandes();
            Adresses.CollectionChanged += (_, __) => ActualiserCommandes();
            ActualiserMessageVide();
        }

        public ObservableCollection<ushort> Adresses { get; }
        public ObservableCollection<AcquisitionMonitoring> ValeursActuelles { get; }
        public ObservableCollection<AcquisitionMonitoring> Historique { get; }
        public CommandeDelegate AjouterAdresseCommande { get; }
        public CommandeDelegate AjouterSelectionCommande { get; }
        public CommandeDelegate RetirerAdresseCommande { get; }
        public CommandeAsynchrone DemarrerCommande { get; }
        public CommandeDelegate PauseCommande { get; }
        public CommandeDelegate ReprendreCommande { get; }
        public CommandeDelegate StopCommande { get; }
        public CommandeDelegate EffacerHistoriqueCommande { get; }

        public ushort AdresseAAjouter { get => _adresseAAjouter; set => Definir(ref _adresseAAjouter, value); }

        public ushort? AdresseSelectionnee
        {
            get => _adresseSelectionnee;
            set
            {
                if (Definir(ref _adresseSelectionnee, value))
                {
                    ChargerHistorique();
                    ActualiserCommandes();
                }
            }
        }

        public int PeriodeMillisecondes { get => _periodeMillisecondes; set => Definir(ref _periodeMillisecondes, value); }
        public string Statut { get => _statut; private set => Definir(ref _statut, value); }

        public string MessageVide { get => _messageVide; private set => Definir(ref _messageVide, value); }

        public void ActualiserLangue()
        {
            Statut = RessourcesTextes.Obtenir(!_monitoring.EstEnCours
                ? "Arrete"
                : (_monitoring.EstEnPause ? "MonitoringPause" : "MonitoringEnCours"));
            ActualiserMessageVide();
        }

        public void ChargerAdresses(System.Collections.Generic.IEnumerable<ushort> adresses)
        {
            Adresses.Clear();
            foreach (var adresse in (adresses ?? Enumerable.Empty<ushort>()).Distinct().OrderBy(valeur => valeur)) Adresses.Add(adresse);
        }

        private void AjouterAdresse()
        {
            if (!Adresses.Contains(AdresseAAjouter)) Adresses.Add(AdresseAAjouter);
            AdresseSelectionnee = AdresseAAjouter;
        }

        private void AjouterSelection()
        {
            if (_session.RegistreSelectionne == null) return;
            AdresseAAjouter = _session.RegistreSelectionne.Adresse;
            AjouterAdresse();
        }

        private void RetirerAdresse()
        {
            if (!AdresseSelectionnee.HasValue) return;
            Adresses.Remove(AdresseSelectionnee.Value);
            AdresseSelectionnee = Adresses.Count > 0 ? Adresses[0] : (ushort?)null;
        }

        private async Task DemarrerAsync()
        {
            _session.OperationActive = true;
            ValeursActuelles.Clear();
            Statut = RessourcesTextes.Obtenir("MonitoringEnCours");
            ActualiserCommandes();
            try
            {
                var parametres = new ParametresMonitoring
                {
                    CodeFonction = _session.ParametresScan.CodeFonction,
                    Adresses = Adresses.ToList(),
                    PeriodeMillisecondes = PeriodeMillisecondes,
                    TailleHistoriqueParRegistre = TailleHistorique
                };
                var execution = _monitoring.ExecuterAsync(
                    _session.Client,
                    _session.IdentifiantUnite,
                    parametres,
                    new Progress<AcquisitionMonitoring>(MettreAJourAcquisition),
                    CancellationToken.None);
                // Pause et Stop ne sont disponibles qu'une fois le moteur réellement démarré.
                ActualiserCommandes();
                await execution;
                Statut = RessourcesTextes.Obtenir("Arrete");
            }
            catch (Exception exception)
            {
                Statut = RessourcesTextes.Obtenir("ErreurMonitoring");
                _dialogues.AfficherErreur("Monitoring Modbus", exception.Message);
            }
            finally
            {
                _session.OperationActive = false;
                ActualiserCommandes();
            }
        }

        private void MettreAJourAcquisition(AcquisitionMonitoring acquisition)
        {
            var existante = ValeursActuelles.FirstOrDefault(item => item.Adresse == acquisition.Adresse);
            if (existante == null)
            {
                ValeursActuelles.Add(acquisition);
            }
            else
            {
                ValeursActuelles[ValeursActuelles.IndexOf(existante)] = acquisition;
            }

            ActualiserMessageVide();
            if (AdresseSelectionnee != acquisition.Adresse) return;

            // Le dernier relevé est en tête. Un relevé déjà présent vient d'un chargement complet.
            if (Historique.Count > 0 && acquisition.Horodatage <= Historique[0].Horodatage) return;
            Historique.Insert(0, acquisition);
            while (Historique.Count > TailleHistorique) Historique.RemoveAt(Historique.Count - 1);
        }

        private void Pause()
        {
            _monitoring.MettreEnPause();
            Statut = RessourcesTextes.Obtenir("MonitoringPause");
            ActualiserCommandes();
        }

        private void Reprendre()
        {
            _monitoring.Reprendre();
            Statut = RessourcesTextes.Obtenir("MonitoringEnCours");
            ActualiserCommandes();
        }

        private void EffacerHistorique()
        {
            _monitoring.EffacerHistorique();
            Historique.Clear();
        }

        private void ChargerHistorique()
        {
            Historique.Clear();
            if (!AdresseSelectionnee.HasValue) return;
            foreach (var acquisition in _monitoring.ObtenirHistorique(AdresseSelectionnee.Value).Reverse()) Historique.Add(acquisition);
        }

        private void ActualiserMessageVide()
        {
            MessageVide = ValeursActuelles.Count > 0 || _monitoring.EstEnCours
                ? string.Empty
                : RessourcesTextes.Obtenir(_session.EstConnecte || Adresses.Count == 0 ? "VideMonitoring" : "VideMonitoringNonConnecte");
        }

        private void ActualiserCommandes()
        {
            ActualiserMessageVide();
            AjouterSelectionCommande.Actualiser();
            RetirerAdresseCommande.Actualiser();
            DemarrerCommande.Actualiser();
            PauseCommande.Actualiser();
            ReprendreCommande.Actualiser();
            StopCommande.Actualiser();
        }
    }
}
