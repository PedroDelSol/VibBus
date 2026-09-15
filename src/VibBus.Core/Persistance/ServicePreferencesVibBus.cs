using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using VibBus.Core.Types;

namespace VibBus.Core.Persistance
{
    public sealed class ServicePreferencesVibBus
    {
        private readonly string _chemin;

        public ServicePreferencesVibBus(string dossierRacine = null)
        {
            var racine = dossierRacine ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VibBus",
                "Config");
            Directory.CreateDirectory(racine);
            _chemin = Path.Combine(racine, "preferences.json");
        }

        public PreferencesVibBus Charger()
        {
            if (!File.Exists(_chemin)) return new PreferencesVibBus();
            try
            {
                return JsonConvert.DeserializeObject<PreferencesVibBus>(File.ReadAllText(_chemin, Encoding.UTF8)) ?? new PreferencesVibBus();
            }
            catch
            {
                return new PreferencesVibBus();
            }
        }

        public void Sauvegarder(PreferencesVibBus preferences)
        {
            if (preferences == null) throw new ArgumentNullException(nameof(preferences));
            preferences.ProjetsRecents = preferences.ProjetsRecents
                .Where(File.Exists)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(10)
                .ToList();
            File.WriteAllText(_chemin, JsonConvert.SerializeObject(preferences, Formatting.Indented), new UTF8Encoding(true));
        }
    }
}
