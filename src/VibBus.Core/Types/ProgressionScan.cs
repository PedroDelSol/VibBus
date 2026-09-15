using System;

namespace VibBus.Core.Types
{
    public sealed class ProgressionScan
    {
        public EtatScanner Etat { get; set; }

        public ushort AdresseCourante { get; set; }

        public ushort AdresseDebut { get; set; }

        public ushort AdresseFin { get; set; }

        public int NombreTraite { get; set; }

        public int NombreTotal { get; set; }

        public int NombreValides { get; set; }

        public int NombreNonZero { get; set; }

        public int NombreInvalides { get; set; }

        public int NombreErreurs { get; set; }

        public TimeSpan TempsEcoule { get; set; }

        public TimeSpan? TempsRestantEstime { get; set; }

        public double Pourcentage => NombreTotal == 0 ? 0 : NombreTraite * 100D / NombreTotal;
    }
}
