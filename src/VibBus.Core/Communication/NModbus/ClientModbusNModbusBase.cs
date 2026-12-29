using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using VibBus.Core.Journalisation;

namespace VibBus.Core.Communication.NModbus
{
    internal abstract class ClientModbusNModbusBase : IClientModbusLecture
    {
        private bool _estConnecte;
        private bool _estLibere;

        protected ClientModbusNModbusBase(JournalTrames journal)
        {
            Journal = journal ?? throw new ArgumentNullException(nameof(journal));
        }

        protected global::NModbus.IModbusMaster Maitre { get; private set; }

        protected JournalTrames Journal { get; }

        protected int TimeoutMillisecondes { get; private set; } = 500;

        public bool EstConnecte => _estConnecte;

        public abstract Task ConnecterAsync(CancellationToken jetonAnnulation);

        public void ConfigurerTimeout(int timeoutMillisecondes)
        {
            if (timeoutMillisecondes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(timeoutMillisecondes));
            }

            TimeoutMillisecondes = timeoutMillisecondes;
            if (Maitre != null)
            {
                Maitre.Transport.ReadTimeout = timeoutMillisecondes;
                Maitre.Transport.WriteTimeout = timeoutMillisecondes;
                Maitre.Transport.Retries = 0;
            }
        }

        public virtual Task DeconnecterAsync()
        {
            LibererConnexion();
            return Task.CompletedTask;
        }

        public async Task<bool[]> LireCoilsAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation)
        {
            VerifierLecture(jetonAnnulation);
            return await ExecuterLecture(() => Maitre.ReadCoilsAsync(identifiantUnite, adresseDebut, quantite)).ConfigureAwait(false);
        }

        public async Task<bool[]> LireEntreesDiscretesAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation)
        {
            VerifierLecture(jetonAnnulation);
            return await ExecuterLecture(() => Maitre.ReadInputsAsync(identifiantUnite, adresseDebut, quantite)).ConfigureAwait(false);
        }

        public async Task<ushort[]> LireRegistresMaintienAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation)
        {
            VerifierLecture(jetonAnnulation);
            return await ExecuterLecture(() => Maitre.ReadHoldingRegistersAsync(identifiantUnite, adresseDebut, quantite)).ConfigureAwait(false);
        }

        public async Task<ushort[]> LireRegistresEntreeAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation)
        {
            VerifierLecture(jetonAnnulation);
            return await ExecuterLecture(() => Maitre.ReadInputRegistersAsync(identifiantUnite, adresseDebut, quantite)).ConfigureAwait(false);
        }

        protected void DefinirMaitre(global::NModbus.IModbusMaster maitre)
        {
            Maitre = maitre ?? throw new ArgumentNullException(nameof(maitre));
            Maitre.Transport.ReadTimeout = TimeoutMillisecondes;
            Maitre.Transport.WriteTimeout = TimeoutMillisecondes;
            // Les retries sont gérés par ScannerModbus pour rester testables et déterministes.
            Maitre.Transport.Retries = 0;
            // Sans ce réglage, NModbus réessaie sans fin sur l'exception 06 (équipement occupé).
            Maitre.Transport.SlaveBusyUsesRetryCount = true;
            _estConnecte = true;
        }

        protected abstract void LibererTransport();

        protected void SignalerConnexionPerdue(string message)
        {
            _estConnecte = false;
            Journal.AjouterErreur(message);
        }

        private async Task<T> ExecuterLecture<T>(Func<Task<T>> operation)
        {
            try
            {
                return await operation().ConfigureAwait(false);
            }
            catch (global::NModbus.SlaveException exception)
                when (exception.SlaveExceptionCode == global::NModbus.SlaveExceptionCodes.SlaveDeviceBusy)
            {
                const string message = "L'équipement est occupé (exception Modbus 06).";
                Journal.AjouterErreur(message);
                throw new ExceptionLectureModbus(Types.EtatLecture.ErreurProtocole, message, false, exception, true);
            }
            catch (global::NModbus.SlaveException exception)
            {
                var etat = ConvertirExceptionEsclave(exception.SlaveExceptionCode);
                Journal.AjouterErreur(exception.Message);
                throw new ExceptionLectureModbus(etat, exception.Message, false, exception);
            }
            catch (TimeoutException exception)
            {
                Journal.AjouterErreur(exception.Message);
                throw new ExceptionLectureModbus(Types.EtatLecture.Timeout, exception.Message, false, exception);
            }
            catch (SocketException exception)
            {
                SignalerConnexionPerdue(exception.Message);
                throw new ExceptionLectureModbus(Types.EtatLecture.ErreurConnexion, exception.Message, true, exception);
            }
            catch (IOException exception)
            {
                if (EstErreurCrc(exception.Message))
                {
                    Journal.AjouterErreur(exception.Message);
                    throw new ExceptionLectureModbus(Types.EtatLecture.ErreurCrc, exception.Message, false, exception);
                }

                SignalerConnexionPerdue(exception.Message);
                throw new ExceptionLectureModbus(Types.EtatLecture.ErreurConnexion, exception.Message, true, exception);
            }
            catch (Exception exception)
            {
                Journal.AjouterErreur(exception.Message);
                throw new ExceptionLectureModbus(Types.EtatLecture.ErreurProtocole, exception.Message, false, exception);
            }
        }

        private static Types.EtatLecture ConvertirExceptionEsclave(byte code)
        {
            switch (code)
            {
                case global::NModbus.SlaveExceptionCodes.IllegalFunction:
                    return Types.EtatLecture.IllegalFunction;
                case global::NModbus.SlaveExceptionCodes.IllegalDataAddress:
                    return Types.EtatLecture.IllegalDataAddress;
                default:
                    return Types.EtatLecture.ErreurProtocole;
            }
        }

        private static bool EstErreurCrc(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return false;
            return message.IndexOf("CRC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("checksum", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("somme de contrôle", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void VerifierLecture(CancellationToken jetonAnnulation)
        {
            jetonAnnulation.ThrowIfCancellationRequested();
            if (!EstConnecte || Maitre == null)
            {
                throw new InvalidOperationException("Le client Modbus n'est pas connecté.");
            }
        }

        private void LibererConnexion()
        {
            if (!_estConnecte && Maitre == null)
            {
                return;
            }

            _estConnecte = false;
            try
            {
                Maitre?.Dispose();
            }
            finally
            {
                Maitre = null;
                LibererTransport();
            }
        }

        public void Dispose()
        {
            if (_estLibere) return;
            _estLibere = true;
            LibererConnexion();
        }
    }
}
