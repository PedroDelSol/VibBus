using System;
using System.Globalization;
using System.Text.RegularExpressions;
using VibBus.Core.Types;

namespace VibBus.Core.Fonctions
{
    public static class ConversionAdresseModbus
    {
        private static readonly Regex ReferenceExplicite = new Regex(
            @"^(COIL|DI|IR|HR)\[(\d{1,5})\]$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static string VersReference(CodeFonctionModbus codeFonction, ushort adresse)
        {
            if (adresse <= 9998)
            {
                var prefixe = PrefixeHistorique(codeFonction);
                return prefixe + (adresse + 1).ToString("D4", CultureInfo.InvariantCulture);
            }

            return PrefixeExplicite(codeFonction) + "[" + adresse.ToString(CultureInfo.InvariantCulture) + "]";
        }

        public static ReferenceModbus DepuisReference(string reference)
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                throw new FormatException("La référence Modbus est vide.");
            }

            var texte = reference.Trim().ToUpperInvariant();
            var correspondance = ReferenceExplicite.Match(texte);
            if (correspondance.Success)
            {
                var adresse = LireAdresse(correspondance.Groups[2].Value);
                return new ReferenceModbus
                {
                    CodeFonction = CodeDepuisPrefixeExplicite(correspondance.Groups[1].Value),
                    Adresse = adresse
                };
            }

            if (texte.Length != 5 || !int.TryParse(texte.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out var position) || position < 1)
            {
                throw new FormatException("La référence Modbus doit utiliser 00001, 10001, 30001, 40001 ou la notation explicite HR[adresse].");
            }

            return new ReferenceModbus
            {
                CodeFonction = CodeDepuisPrefixeHistorique(texte[0]),
                Adresse = checked((ushort)(position - 1))
            };
        }

        private static ushort LireAdresse(string texte)
        {
            if (!ushort.TryParse(texte, NumberStyles.None, CultureInfo.InvariantCulture, out var adresse))
            {
                throw new FormatException("L'adresse Modbus doit être comprise entre 0 et 65535.");
            }

            return adresse;
        }

        private static string PrefixeHistorique(CodeFonctionModbus codeFonction)
        {
            switch (codeFonction)
            {
                case CodeFonctionModbus.LectureCoils: return "0";
                case CodeFonctionModbus.LectureEntreesDiscretes: return "1";
                case CodeFonctionModbus.LectureRegistresEntree: return "3";
                case CodeFonctionModbus.LectureRegistresMaintien: return "4";
                default: throw new ArgumentOutOfRangeException(nameof(codeFonction));
            }
        }

        private static string PrefixeExplicite(CodeFonctionModbus codeFonction)
        {
            switch (codeFonction)
            {
                case CodeFonctionModbus.LectureCoils: return "COIL";
                case CodeFonctionModbus.LectureEntreesDiscretes: return "DI";
                case CodeFonctionModbus.LectureRegistresEntree: return "IR";
                case CodeFonctionModbus.LectureRegistresMaintien: return "HR";
                default: throw new ArgumentOutOfRangeException(nameof(codeFonction));
            }
        }

        private static CodeFonctionModbus CodeDepuisPrefixeHistorique(char prefixe)
        {
            switch (prefixe)
            {
                case '0': return CodeFonctionModbus.LectureCoils;
                case '1': return CodeFonctionModbus.LectureEntreesDiscretes;
                case '3': return CodeFonctionModbus.LectureRegistresEntree;
                case '4': return CodeFonctionModbus.LectureRegistresMaintien;
                default: throw new FormatException("Le préfixe de la référence Modbus est inconnu.");
            }
        }

        private static CodeFonctionModbus CodeDepuisPrefixeExplicite(string prefixe)
        {
            switch (prefixe)
            {
                case "COIL": return CodeFonctionModbus.LectureCoils;
                case "DI": return CodeFonctionModbus.LectureEntreesDiscretes;
                case "IR": return CodeFonctionModbus.LectureRegistresEntree;
                case "HR": return CodeFonctionModbus.LectureRegistresMaintien;
                default: throw new FormatException("Le préfixe de la référence Modbus est inconnu.");
            }
        }
    }
}
