using System;
using System.Linq;

namespace VibBus.Core.Types
{
    public sealed class TrameModbus
    {
        public DateTime Horodatage { get; set; } = DateTime.Now;

        public DirectionTrame Direction { get; set; }

        public byte[] Octets { get; set; } = Array.Empty<byte>();

        public string Decodage { get; set; } = string.Empty;

        public double? TempsReponseMillisecondes { get; set; }

        public string Erreur { get; set; } = string.Empty;

        public string Hexadecimal => string.Join(" ", Octets.Select(octet => octet.ToString("X2")));
    }
}
