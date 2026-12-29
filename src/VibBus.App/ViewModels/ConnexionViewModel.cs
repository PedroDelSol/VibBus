using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO.Ports;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VibBus.App.Localisation;
using VibBus.App.Services;
using VibBus.Core.Types;

namespace VibBus.App.ViewModels
{
    public sealed class ConnexionViewModel : ViewModelBase
    {
        private readonly SessionVibBus _session;
        private readonly IServiceDialogue _dialogues;
        private string _etatConnexion = RessourcesTextes.Obtenir("NonConnecte");
        private string _messageErreur = string.Empty;

        public ConnexionViewModel(SessionVibBus session, IServiceDialogue dialogues)
        {
            _session = session;
            _dialogues = dialogues;
            PortsSerie = new ObservableCollection<string>();
            Baudrates = new ObservableCollection<int>(new[] { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200 });
            BitsDonneesDisponibles = new ObservableCollection<int>(new[] { 7, 8 });
            Parites = new ObservableCollection<Parity>((Parity[])Enum.GetValues(typeof(Parity)));
            BitsArretDisponibles = new ObservableCollection<StopBits>(new[] { StopBits.One, StopBits.OnePointFive, StopBits.Two });
            ConnecterCommande = new CommandeAsynchrone(ConnecterAsync, () => !_session.EstConnecte && !_session.OperationActive);
            DeconnecterCommande = new CommandeAsynchrone(DeconnecterAsync, () => _session.EstConnecte && !_session.OperationActive);
            ActualiserPortsCommande = new CommandeDelegate(ActualiserPorts);
            _session.EtatConnexionModifie += (_, __) => SessionConnexionModifiee();
            _session.PropertyChanged += Session_PropertyChanged;
            ActualiserPorts();
        }

        public ObservableCollection<string> PortsSerie { get; }
        public ObservableCollection<int> Baudrates { get; }
        public ObservableCollection<int> BitsDonneesDisponibles { get; }
        public ObservableCollection<Parity> Parites { get; }
        public ObservableCollection<StopBits> BitsArretDisponibles { get; }
        public CommandeAsynchrone ConnecterCommande { get; }
        public CommandeAsynchrone DeconnecterCommande { get; }
        public CommandeDelegate ActualiserPortsCommande { get; }

        public ModeConnexion ModeConnexion
        {
            get => _session.ModeConnexion;
            set
            {
                if (_session.ModeConnexion == value) return;
                _session.ModeConnexion = value;
                NotifierChangement();
                NotifierChangement(nameof(EstTcp));
                NotifierChangement(nameof(EstRtu));
            }
        }

        public bool EstTcp => ModeConnexion == ModeConnexion.Tcp;
        public bool EstRtu => ModeConnexion == ModeConnexion.Rtu;
        public string AdresseIp { get => _session.ConfigurationTcp.AdresseIp; set { _session.ConfigurationTcp.AdresseIp = value; NotifierChangement(); } }
        public int PortTcp { get => _session.ConfigurationTcp.Port; set { _session.ConfigurationTcp.Port = value; NotifierChangement(); } }
        public byte UnitId { get => _session.ConfigurationTcp.UnitId; set { _session.ConfigurationTcp.UnitId = value; NotifierChangement(); } }
        public string PortSerie { get => _session.ConfigurationRtu.PortSerie; set { _session.ConfigurationRtu.PortSerie = value; NotifierChangement(); } }
        public int Baudrate { get => _session.ConfigurationRtu.Baudrate; set { _session.ConfigurationRtu.Baudrate = value; NotifierChangement(); } }
        public int BitsDonnees { get => _session.ConfigurationRtu.BitsDonnees; set { _session.ConfigurationRtu.BitsDonnees = value; NotifierChangement(); } }
        public Parity Parite { get => _session.ConfigurationRtu.Parite; set { _session.ConfigurationRtu.Parite = value; NotifierChangement(); } }
        public StopBits BitsArret { get => _session.ConfigurationRtu.BitsArret; set { _session.ConfigurationRtu.BitsArret = value; NotifierChangement(); } }
        public byte SlaveId { get => _session.ConfigurationRtu.SlaveId; set { _session.ConfigurationRtu.SlaveId = value; NotifierChangement(); } }
        public bool EstConnecte => _session.EstConnecte;

        public string EtatConnexion
        {
            get => _etatConnexion;
            private set => Definir(ref _etatConnexion, value);
        }

        public string MessageErreur
        {
            get => _messageErreur;
            private set => Definir(ref _messageErreur, value);
        }

        public void ActualiserDepuisSession()
        {
            NotifierTout();
            ActualiserEtat();
        }

        private async Task ConnecterAsync()
        {
            MessageErreur = string.Empty;
            EtatConnexion = RessourcesTextes.Obtenir("ConnexionEnCours");
            _session.OperationActive = true;
            ActualiserEtat();
            try
            {
                await _session.ConnecterAsync(CancellationToken.None);
                EtatConnexion = DecrireConnexion();
            }
            catch (Exception exception)
            {
                EtatConnexion = RessourcesTextes.Obtenir("NonConnecte");
                MessageErreur = exception.Message;
                _dialogues.AfficherErreur("Connexion Modbus", exception.Message);
            }
            finally
            {
                _session.OperationActive = false;
                ActualiserEtat();
            }
        }

        private async Task DeconnecterAsync()
        {
            _session.OperationActive = true;
            ActualiserEtat();
            try
            {
                await _session.DeconnecterAsync();
                EtatConnexion = RessourcesTextes.Obtenir("NonConnecte");
            }
            finally
            {
                _session.OperationActive = false;
                ActualiserEtat();
            }
        }

        private void SessionConnexionModifiee()
        {
            // Hors opération de cet écran, la session a été déconnectée par Nouveau ou Ouvrir.
            if (!_session.OperationActive && !_session.EstConnecte)
            {
                EtatConnexion = RessourcesTextes.Obtenir("NonConnecte");
            }

            ActualiserEtat();
        }

        private void Session_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SessionVibBus.OperationActive)) return;

            // Une coupure n'est détectée que par une lecture : elle est donc connue
            // au plus tard à la fin du scan ou du monitoring.
            if (!_session.OperationActive && _session.ConnexionPerdue)
            {
                EtatConnexion = RessourcesTextes.Obtenir("ConnexionPerdue");
            }

            ActualiserEtat();
        }

        private void ActualiserPorts()
        {
            var selection = PortSerie;
            PortsSerie.Clear();
            foreach (var port in SerialPort.GetPortNames().OrderBy(nom => nom)) PortsSerie.Add(port);
            if (!string.IsNullOrEmpty(selection) && PortsSerie.Contains(selection)) PortSerie = selection;
            else if (PortsSerie.Count > 0) PortSerie = PortsSerie[0];
        }

        private void ActualiserEtat()
        {
            NotifierChangement(nameof(EstConnecte));
            ConnecterCommande.Actualiser();
            DeconnecterCommande.Actualiser();
        }

        public void ActualiserLangue()
        {
            EtatConnexion = EstConnecte
                ? DecrireConnexion()
                : RessourcesTextes.Obtenir(_session.ConnexionPerdue ? "ConnexionPerdue" : "NonConnecte");
        }

        private string DecrireConnexion()
        {
            return ModeConnexion == ModeConnexion.Tcp
                ? string.Format(RessourcesTextes.Obtenir("ConnecteTcp"), AdresseIp, PortTcp, UnitId)
                : string.Format(RessourcesTextes.Obtenir("ConnecteRtu"), PortSerie, SlaveId);
        }
    }
}
