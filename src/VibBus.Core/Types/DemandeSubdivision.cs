namespace VibBus.Core.Types
{
    public sealed class DemandeSubdivision
    {
        public ushort AdresseDebut { get; set; }

        public ushort Quantite { get; set; }

        public CodeFonctionModbus CodeFonction { get; set; }
    }
}
