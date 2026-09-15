using System;
using System.Globalization;
using VibBus.Core.Types;

namespace VibBus.Core.Fonctions
{
    /// <summary>
    /// Produit l'affichage d'une valeur en prenant le premier WORD à l'adresse N.
    /// Les formats 32 bits utilisent N et N+1 ; les formats 64 bits utilisent
    /// N à N+3. Un Word Swap n'a volontairement aucun effet sur un format 16 bits.
    /// </summary>
    public static class FormateurValeurRegistre
    {
        public static int ObtenirNombreMots(FormatValeurRegistre format)
        {
            switch (format)
            {
                case FormatValeurRegistre.UInt32:
                case FormatValeurRegistre.Int32:
                case FormatValeurRegistre.Real:
                    return 2;
                case FormatValeurRegistre.UInt64:
                case FormatValeurRegistre.Int64:
                case FormatValeurRegistre.LReal:
                    return 4;
                default:
                    return 1;
            }
        }

        public static string Formater(FormatValeurRegistre format, OrdreOctets ordre, params ushort[] mots)
        {
            var nombreMots = ObtenirNombreMots(format);
            if (mots == null || mots.Length < nombreMots) return string.Empty;

            var mot16 = AppliquerByteSwap16(mots[0], ordre);
            switch (format)
            {
                case FormatValeurRegistre.UInt16:
                    return mot16.ToString(CultureInfo.CurrentCulture);
                case FormatValeurRegistre.Int16:
                    return ConversionNumerique.VersInt16(mot16).ToString(CultureInfo.CurrentCulture);
                case FormatValeurRegistre.UInt32:
                    return ConversionNumerique.VersUInt32(mots[0], mots[1], ordre).ToString(CultureInfo.CurrentCulture);
                case FormatValeurRegistre.Int32:
                    return ConversionNumerique.VersInt32(mots[0], mots[1], ordre).ToString(CultureInfo.CurrentCulture);
                case FormatValeurRegistre.Real:
                    return FormaterFlottant(ConversionNumerique.VersReal(mots[0], mots[1], ordre));
                case FormatValeurRegistre.UInt64:
                    return ConversionNumerique.VersUInt64(mots[0], mots[1], mots[2], mots[3], ordre).ToString(CultureInfo.CurrentCulture);
                case FormatValeurRegistre.Int64:
                    return ConversionNumerique.VersInt64(mots[0], mots[1], mots[2], mots[3], ordre).ToString(CultureInfo.CurrentCulture);
                case FormatValeurRegistre.LReal:
                    return FormaterFlottant(ConversionNumerique.VersLReal(mots[0], mots[1], mots[2], mots[3], ordre));
                case FormatValeurRegistre.Hexadecimal:
                    return mot16.ToString("X4", CultureInfo.InvariantCulture);
                case FormatValeurRegistre.Binaire:
                    return Convert.ToString(mot16, 2).PadLeft(16, '0');
                default:
                    throw new ArgumentOutOfRangeException(nameof(format), format, "Format d'affichage inconnu.");
            }
        }

        private static ushort AppliquerByteSwap16(ushort valeur, OrdreOctets ordre)
        {
            return ordre == OrdreOctets.ByteSwap || ordre == OrdreOctets.ByteEtWordSwap
                ? ConversionNumerique.InverserOctets(valeur)
                : valeur;
        }

        private static string FormaterFlottant(float valeur)
        {
            return valeur.ToString("G9", CultureInfo.CurrentCulture);
        }

        private static string FormaterFlottant(double valeur)
        {
            return valeur.ToString("G17", CultureInfo.CurrentCulture);
        }
    }
}
