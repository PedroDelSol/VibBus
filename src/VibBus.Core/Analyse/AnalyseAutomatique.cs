using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using VibBus.Core.Fonctions;
using VibBus.Core.Types;

namespace VibBus.Core.Analyse
{
    /// <summary>
    /// Recherche manuelle d'interprétations possibles. Les résultats sont des
    /// suggestions techniques et ne prétendent jamais identifier la fonction métier.
    /// </summary>
    public static class AnalyseAutomatique
    {
        public static IReadOnlyList<SuggestionAnalyse> Rechercher32Bits(IEnumerable<RegistreModbus> registres)
        {
            var valeurs = Indexer(registres);
            var resultats = new List<SuggestionAnalyse>();
            foreach (var paire in valeurs.OrderBy(item => item.Key))
            {
                if (paire.Key == ushort.MaxValue || !valeurs.TryGetValue((ushort)(paire.Key + 1), out var second)) continue;
                foreach (OrdreOctets ordre in Enum.GetValues(typeof(OrdreOctets)))
                {
                    resultats.Add(new SuggestionAnalyse
                    {
                        Adresse = paire.Key,
                        Type = "INT32 / UINT32",
                        Ordre = ordre,
                        Valeur = ConversionNumerique.VersInt32(paire.Value, second, ordre).ToString(CultureInfo.InvariantCulture),
                        Detail = ConversionNumerique.VersUInt32(paire.Value, second, ordre).ToString(CultureInfo.InvariantCulture)
                    });
                }
            }

            return resultats;
        }

        public static IReadOnlyList<SuggestionAnalyse> Rechercher64Bits(IEnumerable<RegistreModbus> registres)
        {
            var valeurs = Indexer(registres);
            var resultats = new List<SuggestionAnalyse>();
            foreach (var paire in valeurs.OrderBy(item => item.Key))
            {
                if (paire.Key > ushort.MaxValue - 3 ||
                    !valeurs.TryGetValue((ushort)(paire.Key + 1), out var mot2) ||
                    !valeurs.TryGetValue((ushort)(paire.Key + 2), out var mot3) ||
                    !valeurs.TryGetValue((ushort)(paire.Key + 3), out var mot4)) continue;
                foreach (OrdreOctets ordre in Enum.GetValues(typeof(OrdreOctets)))
                {
                    resultats.Add(new SuggestionAnalyse
                    {
                        Adresse = paire.Key,
                        Type = "INT64 / UINT64",
                        Ordre = ordre,
                        Valeur = ConversionNumerique.VersInt64(paire.Value, mot2, mot3, mot4, ordre).ToString(CultureInfo.InvariantCulture),
                        Detail = ConversionNumerique.VersUInt64(paire.Value, mot2, mot3, mot4, ordre).ToString(CultureInfo.InvariantCulture)
                    });
                }
            }

            return resultats;
        }

        public static IReadOnlyList<SuggestionAnalyse> RechercherReal(IEnumerable<RegistreModbus> registres)
        {
            var valeurs = Indexer(registres);
            var resultats = new List<SuggestionAnalyse>();
            foreach (var paire in valeurs.OrderBy(item => item.Key))
            {
                if (paire.Key == ushort.MaxValue || !valeurs.TryGetValue((ushort)(paire.Key + 1), out var second)) continue;
                foreach (OrdreOctets ordre in Enum.GetValues(typeof(OrdreOctets)))
                {
                    var valeur = ConversionNumerique.VersReal(paire.Value, second, ordre);
                    var absolue = Math.Abs(valeur);
                    if (float.IsNaN(valeur) || float.IsInfinity(valeur) || (absolue > 0 && absolue < 0.000001F) || absolue > 1000000000F) continue;
                    resultats.Add(new SuggestionAnalyse
                    {
                        Adresse = paire.Key,
                        Type = "REAL",
                        Ordre = ordre,
                        Valeur = valeur.ToString("G9", CultureInfo.InvariantCulture),
                        Detail = "Interprétation IEEE-754 plausible"
                    });
                }
            }

            return resultats;
        }

        public static IReadOnlyList<SuggestionAnalyse> RechercherCompteurs(IEnumerable<RegistreModbus> registres)
        {
            return (registres ?? Enumerable.Empty<RegistreModbus>())
                .Where(registre => registre.ValeurActuelle.HasValue && registre.ValeurPrecedente.HasValue && registre.ValeurActuelle > registre.ValeurPrecedente)
                .Select(registre => new SuggestionAnalyse
                {
                    Adresse = registre.Adresse,
                    Type = "Compteur possible",
                    Ordre = OrdreOctets.Normal,
                    Valeur = registre.ValeurActuelle.Value.ToString(CultureInfo.InvariantCulture),
                    Detail = "+" + registre.Delta?.ToString(CultureInfo.InvariantCulture)
                })
                .ToList();
        }

        private static Dictionary<ushort, ushort> Indexer(IEnumerable<RegistreModbus> registres)
        {
            return (registres ?? Enumerable.Empty<RegistreModbus>())
                .Where(registre => registre.ValeurActuelle.HasValue &&
                                   (registre.EtatLecture == EtatLecture.ValideZero || registre.EtatLecture == EtatLecture.ValideNonZero))
                .ToDictionary(registre => registre.Adresse, registre => registre.ValeurActuelle.Value);
        }
    }
}
