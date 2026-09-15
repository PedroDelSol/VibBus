using System;
using System.IO.Ports;
using System.Threading;
using System.Threading.Tasks;
using VibBus.Core.Journalisation;
using VibBus.Core.Types;

namespace VibBus.Core.Communication.NModbus
{
    internal sealed class ClientModbusRtuNModbus : ClientModbusNModbusBase
    {
        private readonly ConfigurationRtu _configuration;
        private SerialPort _portSerie;
        private RessourcePortSerieObserve _ressource;

        public ClientModbusRtuNModbus(ConfigurationRtu configuration, JournalTrames journal)
            : base(journal)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        public override async Task ConnecterAsync(CancellationToken jetonAnnulation)
        {
            if (EstConnecte) return;
            ValiderConfiguration();

            _portSerie = new SerialPort(
                _configuration.PortSerie,
                _configuration.Baudrate,
                _configuration.Parite,
                _configuration.BitsDonnees,
                _configuration.BitsArret)
            {
                ReadTimeout = TimeoutMillisecondes,
                WriteTimeout = TimeoutMillisecondes,
                Handshake = Handshake.None
            };

            try
            {
                await Task.Run(() => _portSerie.Open(), jetonAnnulation).ConfigureAwait(false);
                _ressource = new RessourcePortSerieObserve(_portSerie, Journal);
                var fabrique = new global::NModbus.ModbusFactory();
                var transport = fabrique.CreateRtuTransport(_ressource);
                DefinirMaitre(fabrique.CreateMaster(transport));
            }
            catch
            {
                _portSerie?.Dispose();
                _portSerie = null;
                throw;
            }
        }

        protected override void LibererTransport()
        {
            _ressource = null;
            if (_portSerie != null)
            {
                if (_portSerie.IsOpen) _portSerie.Close();
                _portSerie.Dispose();
                _portSerie = null;
            }
        }

        private void ValiderConfiguration()
        {
            if (string.IsNullOrWhiteSpace(_configuration.PortSerie))
            {
                throw new ArgumentException("Aucun port série n'est sélectionné.");
            }

            if (_configuration.SlaveId == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(_configuration), "Le Slave ID RTU doit être compris entre 1 et 255.");
            }

            if (_configuration.Baudrate <= 0 || _configuration.BitsDonnees < 5 || _configuration.BitsDonnees > 8)
            {
                throw new ArgumentException("La configuration du port série est invalide.");
            }
        }
    }
}
