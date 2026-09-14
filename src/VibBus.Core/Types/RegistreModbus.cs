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

        public int? Delta => ValeurActuelle.HasValue && ValeurPrecedente.HasValue
            ? ValeurActuelle.Value - ValeurPrecedente.Value
            : (int?)null;
    }
}
