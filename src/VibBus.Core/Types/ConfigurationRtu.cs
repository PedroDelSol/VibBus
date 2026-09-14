using System.IO.Ports;

namespace VibBus.Core.Types
{
    public sealed class ConfigurationRtu
    {
        public string PortSerie { get; set; } = string.Empty;

        public int Baudrate { get; set; } = 9600;

        public int BitsDonnees { get; set; } = 8;

        public Parity Parite { get; set; } = Parity.None;

        public StopBits BitsArret { get; set; } = StopBits.One;

        public byte SlaveId { get; set; } = 1;
    }
}
