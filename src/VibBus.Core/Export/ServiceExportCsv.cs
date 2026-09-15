using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using VibBus.Core.Types;

namespace VibBus.Core.Export
{
    public sealed class ServiceExportCsv
    {
        private const string Entete = "Adresse;Reference;FC;EtatLecture;ValeurN;ValeurNMoins1;Delta;Variation;HEX;INT16;UINT16;Commentaire;TempsReponse";

        public void Exporter(string chemin, IEnumerable<RegistreModbus> registres)
        {
            if (string.IsNullOrWhiteSpace(chemin)) throw new ArgumentException("Le chemin d'export CSV est vide.", nameof(chemin));
            if (registres == null) throw new ArgumentNullException(nameof(registres));

            using (var writer = new StreamWriter(chemin, false, new UTF8Encoding(true)))
            {
                writer.WriteLine(Entete);
                foreach (var registre in registres)
                {
                    writer.WriteLine(string.Join(";", new[]
                    {
                        registre.Adresse.ToString(CultureInfo.InvariantCulture),
                        Echappement(registre.Reference),
                        ((byte)registre.CodeFonction).ToString("D2", CultureInfo.InvariantCulture),
                        registre.EtatLecture.ToString(),
                        Formater(registre.ValeurActuelle),
                        Formater(registre.ValeurPrecedente),
                        Formater(registre.Delta),
                        registre.VariationPourcentage?.ToString("0.####", CultureInfo.InvariantCulture) ?? string.Empty,
                        registre.Hexadecimal,
                        registre.Int16?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                        registre.ValeurActuelle?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                        Echappement(registre.Commentaire),
                        registre.TempsReponseMillisecondes.ToString(CultureInfo.InvariantCulture)
                    }));
                }
            }
        }

        private static string Formater<T>(T? valeur) where T : struct, IFormattable
        {
            return valeur.HasValue ? valeur.Value.ToString(null, CultureInfo.InvariantCulture) : string.Empty;
        }

        private static string Echappement(string valeur)
        {
            valeur = valeur ?? string.Empty;
            return valeur.IndexOfAny(new[] { ';', '"', '\r', '\n' }) >= 0
                ? "\"" + valeur.Replace("\"", "\"\"") + "\""
                : valeur;
        }
    }
}
