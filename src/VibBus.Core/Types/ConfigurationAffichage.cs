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

        public string FormatAffichageValeur { get; set; } = nameof(FormatValeurRegistre.UInt16);

        public string OrdreAffichageOctets { get; set; } = nameof(OrdreOctets.Normal);

        /// <summary>
        /// Nullable afin de distinguer un ancien projet (propriété absente) d'un
        /// projet récent dans lequel l'utilisateur a volontairement masqué la colonne.
        /// </summary>
        public bool? AfficherValeurInterpretee { get; set; }

        public List<string> ColonnesVisibles { get; set; } = new List<string>();

        public List<string> OrdreColonnes { get; set; } = new List<string>();
    }
}
