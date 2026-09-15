namespace VibBus.Core.Types
{
    public sealed class SuggestionAnalyse
    {
        public ushort Adresse { get; set; }

        public string Type { get; set; } = string.Empty;

        public OrdreOctets Ordre { get; set; }

        public string Valeur { get; set; } = string.Empty;

        public string Detail { get; set; } = string.Empty;
    }
}
