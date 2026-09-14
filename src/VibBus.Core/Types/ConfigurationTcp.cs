namespace VibBus.Core.Types
{
    public sealed class ConfigurationTcp
    {
        public string AdresseIp { get; set; } = "192.168.1.10";

        public int Port { get; set; } = 502;

        public byte UnitId { get; set; } = 1;
    }
}
