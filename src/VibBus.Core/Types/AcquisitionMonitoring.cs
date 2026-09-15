using System;

namespace VibBus.Core.Types
{
    public sealed class AcquisitionMonitoring
    {
        public ushort Adresse { get; set; }

        public ushort? Valeur { get; set; }

        public ushort? ValeurPrecedente { get; set; }

        public int? Delta => Valeur.HasValue && ValeurPrecedente.HasValue
            ? Valeur.Value - ValeurPrecedente.Value
            : (int?)null;

        public DateTime Horodatage { get; set; } = DateTime.Now;

        public EtatLecture Etat { get; set; }

        public string MessageErreur { get; set; } = string.Empty;
    }
}
