namespace VibBus.Core.Types
{
    /// <summary>
    /// Ordre d'interprétation des octets et des mots Modbus.
    /// </summary>
    public enum OrdreOctets
    {
        Normal,
        ByteSwap,
        WordSwap,
        ByteEtWordSwap
    }
}
