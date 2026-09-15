using System;
using System.Collections.Generic;
using System.Linq;
using VibBus.Core.Types;

namespace VibBus.Core.Scanner
{
    public static class DetecteurZonesContigues
    {
        public static IReadOnlyList<ZoneContigue> Detecter(IEnumerable<RegistreModbus> registres)
        {
            if (registres == null) throw new ArgumentNullException(nameof(registres));
            var liste = registres.OrderBy(registre => registre.Adresse).ToList();
            var zones = new List<ZoneContigue>();
            if (liste.Count == 0) return zones;

            var zone = NouvelleZone(liste[0]);
            for (var index = 1; index < liste.Count; index++)
            {
                var registre = liste[index];
                var type = ConvertirType(registre.EtatLecture);
                if (type == zone.Type && registre.Adresse == zone.AdresseFin + 1)
                {
                    zone.AdresseFin = registre.Adresse;
                }
                else
                {
                    zones.Add(zone);
                    zone = NouvelleZone(registre);
                }
            }

            zones.Add(zone);
            return zones;
        }

        private static ZoneContigue NouvelleZone(RegistreModbus registre)
        {
            return new ZoneContigue
            {
                AdresseDebut = registre.Adresse,
                AdresseFin = registre.Adresse,
                Type = ConvertirType(registre.EtatLecture)
            };
        }

        private static TypeZoneContigue ConvertirType(EtatLecture etat)
        {
            switch (etat)
            {
                case EtatLecture.ValideZero:
                case EtatLecture.ValideNonZero:
                    return TypeZoneContigue.Valide;
                case EtatLecture.IllegalDataAddress:
                case EtatLecture.IllegalFunction:
                    return TypeZoneContigue.Invalide;
                case EtatLecture.NonLu:
                    return TypeZoneContigue.NonLue;
                default:
                    return TypeZoneContigue.Erreur;
            }
        }
    }
}
