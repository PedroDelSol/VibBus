using System;

namespace VibBus.Core.Types
{
    public sealed class RegistreModbus
    {
        public ushort Adresse { get; set; }

        public string Reference { get; set; } = string.Empty;

        public CodeFonctionModbus CodeFonction { get; set; }

        public EtatLecture EtatLecture { get; set; } = EtatLecture.NonLu;

        public ushort? ValeurActuelle { get; set; }

        public ushort? ValeurPrecedente { get; set; }

        public string Commentaire { get; set; } = string.Empty;

        public long TempsReponseMillisecondes { get; set; }

        public DateTime? Horodatage { get; set; }

        public string MessageErreur { get; set; } = string.Empty;

        public int? Delta => ValeurActuelle.HasValue && ValeurPrecedente.HasValue
            ? ValeurActuelle.Value - ValeurPrecedente.Value
            : (int?)null;

        public double? VariationPourcentage => ValeurActuelle.HasValue && ValeurPrecedente.HasValue && ValeurPrecedente.Value != 0
            ? (ValeurActuelle.Value - ValeurPrecedente.Value) * 100D / ValeurPrecedente.Value
            : (double?)null;

        public string Hexadecimal => ValeurActuelle.HasValue ? ValeurActuelle.Value.ToString("X4") : string.Empty;

        public short? Int16 => ValeurActuelle.HasValue ? unchecked((short)ValeurActuelle.Value) : (short?)null;

        public bool EstModifie => ValeurActuelle.HasValue && ValeurPrecedente.HasValue && ValeurActuelle.Value != ValeurPrecedente.Value;
    }
}
