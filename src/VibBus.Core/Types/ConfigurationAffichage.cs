using System.Collections.Generic;

namespace VibBus.Core.Types
{
    public sealed class ConfigurationAffichage
    {
        public string FiltreEtat { get; set; } = "Tous";

        public string Recherche { get; set; } = string.Empty;

        public bool UniquementModifies { get; set; }

        public bool UniquementNonZero { get; set; }

        public string ChampFiltreNumerique { get; set; } = "Aucun";

        public string OperateurFiltreNumerique { get; set; } = "Aucun";

        public long ValeurFiltre1 { get; set; }

        public long ValeurFiltre2 { get; set; }

        public List<string> ColonnesVisibles { get; set; } = new List<string>();

        public List<string> OrdreColonnes { get; set; } = new List<string>();
    }
}
