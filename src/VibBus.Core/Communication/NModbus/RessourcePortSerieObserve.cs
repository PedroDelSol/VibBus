using System;
using System.IO.Ports;
using NModbus.IO;
using VibBus.Core.Journalisation;
using VibBus.Core.Types;

namespace VibBus.Core.Communication.NModbus
{
    internal sealed class RessourcePortSerieObserve : IStreamResource
    {
        private readonly SerialPort _port;
        private readonly JournalTrames _journal;

        public RessourcePortSerieObserve(SerialPort port, JournalTrames journal)
        {
            _port = port ?? throw new ArgumentNullException(nameof(port));
            _journal = journal ?? throw new ArgumentNullException(nameof(journal));
        }

        public int InfiniteTimeout => SerialPort.InfiniteTimeout;

        public int ReadTimeout { get => _port.ReadTimeout; set => _port.ReadTimeout = value; }

        public int WriteTimeout { get => _port.WriteTimeout; set => _port.WriteTimeout = value; }

        public void DiscardInBuffer()
        {
            if (_port.IsOpen) _port.DiscardInBuffer();
        }

        public int Read(byte[] buffer, int offset, int count)
        {
            var nombreLu = _port.Read(buffer, offset, count);
            if (nombreLu > 0)
            {
                var copie = new byte[nombreLu];
                Buffer.BlockCopy(buffer, offset, copie, 0, nombreLu);
                _journal.Ajouter(DirectionTrame.Rx, copie, false);
            }

            return nombreLu;
        }

        public void Write(byte[] buffer, int offset, int count)
        {
            var copie = new byte[count];
            Buffer.BlockCopy(buffer, offset, copie, 0, count);
            _journal.Ajouter(DirectionTrame.Tx, copie, false);
            _port.Write(buffer, offset, count);
        }

        public void Dispose()
        {
            _port.Dispose();
        }
    }
}
