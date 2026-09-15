namespace VibBus.Core.Types
{
    public sealed class ZoneContigue
    {
        public ushort AdresseDebut { get; set; }

        public ushort AdresseFin { get; set; }

        public TypeZoneContigue Type { get; set; }

        public int NombreAdresses => AdresseFin - AdresseDebut + 1;
    }
}
