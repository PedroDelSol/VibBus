using System;
using System.IO;
using NModbus.IO;
using VibBus.Core.Journalisation;
using VibBus.Core.Types;

namespace VibBus.Core.Communication.NModbus
{
    internal sealed class RessourceFluxObserve : IStreamResource
    {
        private readonly Stream _flux;
        private readonly JournalTrames _journal;
        private readonly bool _tcp;
        private int _timeoutLecture = 500;
        private int _timeoutEcriture = 500;

        public RessourceFluxObserve(Stream flux, JournalTrames journal, bool tcp)
        {
            _flux = flux ?? throw new ArgumentNullException(nameof(flux));
            _journal = journal ?? throw new ArgumentNullException(nameof(journal));
            _tcp = tcp;
        }

        public int InfiniteTimeout => System.Threading.Timeout.Infinite;

        public int ReadTimeout
        {
            get => _flux.CanTimeout ? _flux.ReadTimeout : _timeoutLecture;
            set
            {
                _timeoutLecture = value;
                if (_flux.CanTimeout) _flux.ReadTimeout = value;
            }
        }

        public int WriteTimeout
        {
            get => _flux.CanTimeout ? _flux.WriteTimeout : _timeoutEcriture;
            set
            {
                _timeoutEcriture = value;
                if (_flux.CanTimeout) _flux.WriteTimeout = value;
            }
        }

        public void DiscardInBuffer()
        {
            // Un NetworkStream ne possède pas de tampon applicatif à vider.
        }

        public int Read(byte[] buffer, int offset, int count)
        {
            var nombreLu = _flux.Read(buffer, offset, count);
            if (nombreLu > 0)
            {
                var copie = new byte[nombreLu];
                Buffer.BlockCopy(buffer, offset, copie, 0, nombreLu);
                _journal.Ajouter(DirectionTrame.Rx, copie, _tcp);
            }

            return nombreLu;
        }

        public void Write(byte[] buffer, int offset, int count)
        {
            var copie = new byte[count];
            Buffer.BlockCopy(buffer, offset, copie, 0, count);
            _journal.Ajouter(DirectionTrame.Tx, copie, _tcp);
            _flux.Write(buffer, offset, count);
        }

        public void Dispose()
        {
            _flux.Dispose();
        }
    }
}
