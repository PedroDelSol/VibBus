using System;
using VibBus.Core.Types;

namespace VibBus.Core.Fonctions
{
    /// <summary>
    /// Conversions numériques explicites, indépendantes de l'endianness de Windows.
    /// Les mots entrants sont ceux reçus dans l'ordre du protocole Modbus.
    /// </summary>
    public static class ConversionNumerique
    {
        public static short VersInt16(ushort valeur)
        {
            return unchecked((short)valeur);
        }

        public static ushort VersUInt16(short valeur)
        {
            return unchecked((ushort)valeur);
        }

        public static ushort InverserOctets(ushort valeur)
        {
            return (ushort)((valeur >> 8) | (valeur << 8));
        }

        public static int VersInt32(ushort motN, ushort motNPlus1, OrdreOctets ordre)
        {
            return unchecked((int)VersUInt32(motN, motNPlus1, ordre));
        }

        public static uint VersUInt32(ushort motN, ushort motNPlus1, OrdreOctets ordre)
        {
            var octets = Reordonner(new[] { motN, motNPlus1 }, ordre);
            return ((uint)octets[0] << 24) |
                   ((uint)octets[1] << 16) |
                   ((uint)octets[2] << 8) |
                   octets[3];
        }

        public static float VersReal(ushort motN, ushort motNPlus1, OrdreOctets ordre)
        {
            var octets = Reordonner(new[] { motN, motNPlus1 }, ordre);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(octets);
            }

            return BitConverter.ToSingle(octets, 0);
        }

        public static long VersInt64(ushort motN, ushort motNPlus1, ushort motNPlus2, ushort motNPlus3, OrdreOctets ordre)
        {
            return unchecked((long)VersUInt64(motN, motNPlus1, motNPlus2, motNPlus3, ordre));
        }

        public static ulong VersUInt64(ushort motN, ushort motNPlus1, ushort motNPlus2, ushort motNPlus3, OrdreOctets ordre)
        {
            var octets = Reordonner(new[] { motN, motNPlus1, motNPlus2, motNPlus3 }, ordre);
            ulong resultat = 0;
            foreach (var octet in octets)
            {
                resultat = (resultat << 8) | octet;
            }

            return resultat;
        }

        public static double VersLReal(ushort motN, ushort motNPlus1, ushort motNPlus2, ushort motNPlus3, OrdreOctets ordre)
        {
            var octets = Reordonner(new[] { motN, motNPlus1, motNPlus2, motNPlus3 }, ordre);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(octets);
            }

            return BitConverter.ToDouble(octets, 0);
        }

        public static ushort[] RealVersMots(float valeur, OrdreOctets ordre)
        {
            var octets = BitConverter.GetBytes(valeur);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(octets);
            }

            return OctetsOrdonnesVersMots(InverserOrdre(octets, ordre));
        }

        public static ushort[] LRealVersMots(double valeur, OrdreOctets ordre)
        {
            var octets = BitConverter.GetBytes(valeur);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(octets);
            }

            return OctetsOrdonnesVersMots(InverserOrdre(octets, ordre));
        }

        private static byte[] Reordonner(ushort[] mots, OrdreOctets ordre)
        {
            var octets = new byte[mots.Length * 2];
            for (var i = 0; i < mots.Length; i++)
            {
                octets[i * 2] = (byte)(mots[i] >> 8);
                octets[(i * 2) + 1] = (byte)(mots[i] & 0xFF);
            }

            return AppliquerOrdre(octets, ordre);
        }

        private static byte[] InverserOrdre(byte[] octets, OrdreOctets ordre)
        {
            // Les quatre permutations sont involutives : les appliquer deux fois
            // restitue l'ordre initial.
            return AppliquerOrdre(octets, ordre);
        }

        private static byte[] AppliquerOrdre(byte[] source, OrdreOctets ordre)
        {
            var resultat = (byte[])source.Clone();

            if (ordre == OrdreOctets.WordSwap || ordre == OrdreOctets.ByteEtWordSwap)
            {
                var nombreMots = resultat.Length / 2;
                for (var i = 0; i < nombreMots / 2; i++)
                {
                    var oppose = nombreMots - 1 - i;
                    Echanger(resultat, i * 2, oppose * 2);
                    Echanger(resultat, (i * 2) + 1, (oppose * 2) + 1);
                }
            }

            if (ordre == OrdreOctets.ByteSwap || ordre == OrdreOctets.ByteEtWordSwap)
            {
                for (var i = 0; i < resultat.Length; i += 2)
                {
                    Echanger(resultat, i, i + 1);
                }
            }

            return resultat;
        }

        private static ushort[] OctetsOrdonnesVersMots(byte[] octets)
        {
            var mots = new ushort[octets.Length / 2];
            for (var i = 0; i < mots.Length; i++)
            {
                mots[i] = (ushort)((octets[i * 2] << 8) | octets[(i * 2) + 1]);
            }

            return mots;
        }

        private static void Echanger(byte[] octets, int indexA, int indexB)
        {
            var temporaire = octets[indexA];
            octets[indexA] = octets[indexB];
            octets[indexB] = temporaire;
        }
    }
}
