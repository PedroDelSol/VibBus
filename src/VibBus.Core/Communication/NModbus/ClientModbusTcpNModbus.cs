using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using VibBus.Core.Journalisation;
using VibBus.Core.Types;

namespace VibBus.Core.Communication.NModbus
{
    internal sealed class ClientModbusTcpNModbus : ClientModbusNModbusBase
    {
        private readonly ConfigurationTcp _configuration;
        private TcpClient _clientTcp;
        private RessourceFluxObserve _ressource;

        public ClientModbusTcpNModbus(ConfigurationTcp configuration, JournalTrames journal)
            : base(journal)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        public override async Task ConnecterAsync(CancellationToken jetonAnnulation)
        {
            if (EstConnecte) return;
            if (!IPAddress.TryParse(_configuration.AdresseIp, out var adresseIp))
            {
                throw new ArgumentException("L'adresse IP Modbus TCP est invalide.", nameof(_configuration));
            }

            if (_configuration.Port < 1 || _configuration.Port > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(_configuration), "Le port TCP doit être compris entre 1 et 65535.");
            }

            if (_configuration.UnitId == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(_configuration), "Le Unit ID TCP doit être compris entre 1 et 255.");
            }

            _clientTcp = new TcpClient();
            try
            {
                var connexion = _clientTcp.ConnectAsync(adresseIp, _configuration.Port);
                var delai = Task.Delay(TimeoutMillisecondes, jetonAnnulation);
                var terminee = await Task.WhenAny(connexion, delai).ConfigureAwait(false);
                if (terminee != connexion)
                {
                    _clientTcp.Close();
                    jetonAnnulation.ThrowIfCancellationRequested();
                    throw new TimeoutException($"Connexion impossible à {_configuration.AdresseIp}:{_configuration.Port} après {TimeoutMillisecondes} ms.");
                }

                await connexion.ConfigureAwait(false);
                _clientTcp.NoDelay = true;
                _ressource = new RessourceFluxObserve(_clientTcp.GetStream(), Journal, true);
                var fabrique = new global::NModbus.ModbusFactory();
                var transport = fabrique.CreateIpTransport(_ressource);
                DefinirMaitre(new global::NModbus.Device.ModbusIpMaster(transport));
            }
            catch
            {
                _clientTcp?.Close();
                _clientTcp = null;
                throw;
            }
        }

        protected override void LibererTransport()
        {
            _ressource = null;
            _clientTcp?.Close();
            _clientTcp = null;
        }
    }
}
