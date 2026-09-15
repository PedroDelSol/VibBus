using System.Collections.Generic;

namespace VibBus.Core.Types
{
    public sealed class PreferencesVibBus
    {
        public string Langue { get; set; } = "fr";

        public List<string> ProjetsRecents { get; set; } = new List<string>();
    }
}
