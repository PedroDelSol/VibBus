using System;
using VibBus.Core.Fonctions;
using VibBus.Core.Types;

namespace VibBus.Core.Analyse
{
    public static class AnalyseurRegistre
    {
        public static ResultatAnalyseNumerique Analyser16Bits(ushort valeur)
        {
            return new ResultatAnalyseNumerique
            {
                ValeurBrute = valeur,
                Hexadecimal = valeur.ToString("X4"),
                Binaire = Convert.ToString(valeur, 2).PadLeft(16, '0'),
                Int16 = ConversionNumerique.VersInt16(valeur),
                UInt16 = valeur,
                Bits = ConversionBool.IntToBool(valeur)
            };
        }
    }
}
