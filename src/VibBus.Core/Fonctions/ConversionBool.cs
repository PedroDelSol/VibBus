using System.Collections.Generic;

namespace VibBus.Core.Fonctions
{
    public static class ConversionBool
    {
        /// <summary>
        /// Retourne les bits du LSB (bit 0) vers le MSB (bit 15).
        /// </summary>
        public static IReadOnlyList<bool> IntToBool(ushort valeur)
        {
            var bits = new bool[16];
            for (var index = 0; index < bits.Length; index++)
            {
                bits[index] = (valeur & (1 << index)) != 0;
            }

            return bits;
        }
    }
}
