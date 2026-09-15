using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using VibBus.Core.Types;

namespace VibBus.Core.Persistance
{
    public sealed class ServiceProjetVibBus
    {
        private readonly JsonSerializerSettings _parametresJson = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            TypeNameHandling = TypeNameHandling.None,
            MetadataPropertyHandling = MetadataPropertyHandling.Ignore
        };

        public void Sauvegarder(string chemin, ProjetVibBus projet)
        {
            if (string.IsNullOrWhiteSpace(chemin)) throw new ArgumentException("Le chemin du projet est vide.", nameof(chemin));
            if (projet == null) throw new ArgumentNullException(nameof(projet));

            projet.EnregistreLe = DateTime.Now;
            var json = JsonConvert.SerializeObject(projet, _parametresJson);
            File.WriteAllText(chemin, json, new UTF8Encoding(true));
        }

        public ProjetVibBus Charger(string chemin)
        {
            if (string.IsNullOrWhiteSpace(chemin)) throw new ArgumentException("Le chemin du projet est vide.", nameof(chemin));
            var json = File.ReadAllText(chemin, Encoding.UTF8);
            var projet = JsonConvert.DeserializeObject<ProjetVibBus>(json, _parametresJson);
            if (projet == null)
            {
                throw new InvalidDataException("Le fichier VibBus ne contient pas de projet valide.");
            }

            if (!string.Equals(projet.VersionFormat, "1.0", StringComparison.Ordinal))
            {
                throw new InvalidDataException("La version du fichier VibBus n'est pas prise en charge.");
            }

            // Charger un projet ne déclenche volontairement aucune connexion.
            return projet;
        }
    }
}
