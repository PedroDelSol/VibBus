using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VibBus.App.ViewModels;
using VibBus.Core.Communication;
using VibBus.Core.Journalisation;
using VibBus.Core.Types;

namespace VibBus.App.Services
{
    public sealed class SessionVibBus : ViewModelBase, IDisposable
    {
        private IClientModbusLecture _client;
        private bool _operationActive;
        private RegistreModbus _registreSelectionne;
        private string _cheminProjet;

        public SessionVibBus()
        {
            JournalTrames = new JournalTrames();
            try { JournalApplication = new JournalApplication(); } catch { }
            Resultats = new ObservableCollection<RegistreModbus>();
            ConfigurationTcp = new ConfigurationTcp();
            ConfigurationRtu = new ConfigurationRtu();
            ParametresScan = new ParametresScan();
        }

        public event EventHandler EtatConnexionModifie;

        public JournalTrames JournalTrames { get; }

        public JournalApplication JournalApplication { get; }

        public ObservableCollection<RegistreModbus> Resultats { get; }

        public ConfigurationTcp ConfigurationTcp { get; }

        public ConfigurationRtu ConfigurationRtu { get; }

        public ParametresScan ParametresScan { get; }

        public ModeConnexion ModeConnexion { get; set; }

        public IClientModbusLecture Client => _client;

        public bool EstConnecte => _client?.EstConnecte == true;

        /// <summary>
        /// La connexion a été coupée pendant une lecture, sans déconnexion demandée.
        /// </summary>
        public bool ConnexionPerdue => _client != null && !_client.EstConnecte;

        public byte IdentifiantUnite => ModeConnexion == ModeConnexion.Tcp
            ? ConfigurationTcp.UnitId
            : ConfigurationRtu.SlaveId;

        public bool OperationActive
        {
            get => _operationActive;
            set => Definir(ref _operationActive, value);
        }

        public RegistreModbus RegistreSelectionne
        {
            get => _registreSelectionne;
            set => Definir(ref _registreSelectionne, value);
        }

        public string CheminProjet
        {
            get => _cheminProjet;
            set => Definir(ref _cheminProjet, value);
        }

        public async Task ConnecterAsync(CancellationToken jetonAnnulation)
        {
            await DeconnecterAsync();
            _client = ModeConnexion == ModeConnexion.Tcp
                ? FactoryClientModbus.CreerTcp(ConfigurationTcp, JournalTrames)
                : FactoryClientModbus.CreerRtu(ConfigurationRtu, JournalTrames);
            try
            {
                _client.ConfigurerTimeout(ParametresScan.TimeoutMillisecondes);
                await _client.ConnecterAsync(jetonAnnulation);
                try
                {
                    JournalApplication?.Information(ModeConnexion == ModeConnexion.Tcp
                        ? $"Connexion TCP établie vers {ConfigurationTcp.AdresseIp}:{ConfigurationTcp.Port}, Unit ID {ConfigurationTcp.UnitId}"
                        : $"Connexion RTU établie sur {ConfigurationRtu.PortSerie}, Slave ID {ConfigurationRtu.SlaveId}");
                }
                catch { }
            }
            catch (Exception exception)
            {
                try { JournalApplication?.Erreur("Connexion Modbus impossible", exception); } catch { }
                _client.Dispose();
                _client = null;
                EtatConnexionModifie?.Invoke(this, EventArgs.Empty);
                throw;
            }

            EtatConnexionModifie?.Invoke(this, EventArgs.Empty);
            NotifierChangement(nameof(EstConnecte));
        }

        public async Task DeconnecterAsync()
        {
            if (_client != null)
            {
                var mode = ModeConnexion;
                await _client.DeconnecterAsync();
                _client.Dispose();
                _client = null;
                try { JournalApplication?.Information($"Déconnexion Modbus {mode}"); } catch { }
            }

            EtatConnexionModifie?.Invoke(this, EventArgs.Empty);
            NotifierChangement(nameof(EstConnecte));
        }

        public IReadOnlyDictionary<ushort, RegistreModbus> ObtenirResultatsParAdresse()
        {
            return Resultats.ToDictionary(registre => registre.Adresse);
        }

        public void RemplacerResultats(IEnumerable<RegistreModbus> registres)
        {
            Resultats.Clear();
            foreach (var registre in registres ?? Enumerable.Empty<RegistreModbus>()) Resultats.Add(registre);
            RegistreSelectionne = Resultats.FirstOrDefault();
        }

        public void Dispose()
        {
            _client?.Dispose();
            _client = null;
        }
    }
}
