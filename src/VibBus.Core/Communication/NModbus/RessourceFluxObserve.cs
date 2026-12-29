using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using NModbus.IO;
using VibBus.Core.Journalisation;
using VibBus.Core.Types;

namespace VibBus.Core.Communication.NModbus
{
    /// <summary>
    /// Flux Modbus TCP qui ne remet à NModbus que des trames complètes répondant
    /// à la dernière requête. Une réponse arrivée après son timeout est écartée
    /// ici, afin de ne jamais être attribuée à une autre adresse.
    /// </summary>
    internal sealed class RessourceFluxObserve : IStreamResource
    {
        private const int TailleIdentifiants = 6;
        private const int LongueurMaximale = 254;

        private readonly NetworkStream _flux;
        private readonly JournalTrames _journal;
        private readonly byte[] _reception = new byte[TailleIdentifiants + LongueurMaximale];
        private int _nombreRecus;
        private byte[] _trame = Array.Empty<byte>();
        private int _positionTrame;
        private int _transactionAttendue;

        public RessourceFluxObserve(NetworkStream flux, JournalTrames journal)
        {
            _flux = flux ?? throw new ArgumentNullException(nameof(flux));
            _journal = journal ?? throw new ArgumentNullException(nameof(journal));
        }

        public int InfiniteTimeout => System.Threading.Timeout.Infinite;

        public int ReadTimeout { get; set; } = 500;

        public int WriteTimeout { get => _flux.WriteTimeout; set => _flux.WriteTimeout = value; }

        public void DiscardInBuffer()
        {
            // Les réponses périmées sont écartées par leur identifiant de transaction.
        }

        public int Read(byte[] buffer, int offset, int count)
        {
            if (_positionTrame >= _trame.Length)
            {
                _trame = RecevoirReponseAttendue();
                _positionTrame = 0;
            }

            var nombre = Math.Min(count, _trame.Length - _positionTrame);
            Buffer.BlockCopy(_trame, _positionTrame, buffer, offset, nombre);
            _positionTrame += nombre;
            return nombre;
        }

        public void Write(byte[] buffer, int offset, int count)
        {
            var copie = new byte[count];
            Buffer.BlockCopy(buffer, offset, copie, 0, count);
            _trame = Array.Empty<byte>();
            _positionTrame = 0;
            _transactionAttendue = LireMot(copie, 0);
            _journal.Ajouter(DirectionTrame.Tx, copie, true);
            _flux.Write(buffer, offset, count);
        }

        public void Dispose()
        {
            _flux.Dispose();
        }

        private byte[] RecevoirReponseAttendue()
        {
            var chronometre = Stopwatch.StartNew();
            while (true)
            {
                // Une trame interrompue par un timeout reste dans _reception et se
                // termine à la lecture suivante : le flux ne perd pas sa synchronisation.
                CompleterReception(TailleIdentifiants, chronometre);
                var longueur = LireMot(_reception, 4);
                if (LireMot(_reception, 2) != 0 || longueur < 2 || longueur > LongueurMaximale)
                {
                    throw new IOException("Flux Modbus TCP invalide : l'en-tête reçu n'est pas une trame Modbus.");
                }

                CompleterReception(TailleIdentifiants + longueur, chronometre);
                var trame = new byte[_nombreRecus];
                Buffer.BlockCopy(_reception, 0, trame, 0, _nombreRecus);
                _nombreRecus = 0;

                var attendue = LireMot(trame, 0) == _transactionAttendue;
                _journal.Ajouter(DirectionTrame.Rx, trame, true, !attendue);
                if (attendue) return trame;
            }
        }

        private void CompleterReception(int total, Stopwatch chronometre)
        {
            while (_nombreRecus < total)
            {
                var restant = ReadTimeout - chronometre.ElapsedMilliseconds;
                if (restant <= 0) throw CreerTimeout(null);

                int nombreLu;
                try
                {
                    _flux.ReadTimeout = (int)restant;
                    nombreLu = _flux.Read(_reception, _nombreRecus, total - _nombreRecus);
                }
                catch (IOException exception) when (EstTimeout(exception))
                {
                    throw CreerTimeout(exception);
                }

                if (nombreLu == 0) throw new IOException("La connexion Modbus TCP a été fermée par l'équipement.");
                _nombreRecus += nombreLu;
            }
        }

        private TimeoutException CreerTimeout(Exception cause)
        {
            return new TimeoutException($"Aucune réponse complète de l'équipement après {ReadTimeout} ms.", cause);
        }

        private static bool EstTimeout(IOException exception)
        {
            return exception.InnerException is SocketException socket &&
                   (socket.SocketErrorCode == SocketError.TimedOut || socket.SocketErrorCode == SocketError.WouldBlock);
        }

        private static int LireMot(byte[] octets, int index) => (octets[index] << 8) | octets[index + 1];
    }
}
