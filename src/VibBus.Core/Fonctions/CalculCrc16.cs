using System;

namespace VibBus.Core.Fonctions
{
    public static class CalculCrc16
    {
        /// <summary>
        /// Calcule le CRC16 Modbus (polynôme 0xA001, valeur initiale 0xFFFF).
        /// </summary>
        public static ushort Calculer(byte[] trame)
        {
            if (trame == null)
            {
                throw new ArgumentNullException(nameof(trame));
            }

            ushort crc = 0xFFFF;
            foreach (var octet in trame)
            {
                crc ^= octet;
                for (var bit = 0; bit < 8; bit++)
                {
                    var poidsFaibleActif = (crc & 0x0001) != 0;
                    crc >>= 1;
                    if (poidsFaibleActif)
                    {
                        crc ^= 0xA001;
                    }
                }
            }

            return crc;
        }

        public static byte[] CalculerOctets(byte[] trame)
        {
            var crc = Calculer(trame);
            return new[] { (byte)(crc & 0xFF), (byte)(crc >> 8) };
        }
    }
}
