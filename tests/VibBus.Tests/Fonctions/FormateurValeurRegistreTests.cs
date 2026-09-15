using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Fonctions;
using VibBus.Core.Types;

namespace VibBus.Tests.Fonctions
{
    [TestClass]
    [DoNotParallelize]
    public sealed class FormateurValeurRegistreTests
    {
        [TestMethod]
        public void Formats_UtilisentLeNombreDeMotsAttendu()
        {
            Assert.AreEqual(1, FormateurValeurRegistre.ObtenirNombreMots(FormatValeurRegistre.Int16));
            Assert.AreEqual(2, FormateurValeurRegistre.ObtenirNombreMots(FormatValeurRegistre.Real));
            Assert.AreEqual(4, FormateurValeurRegistre.ObtenirNombreMots(FormatValeurRegistre.LReal));
        }

        [TestMethod]
        public void FormatsEntiersEtSwaps_SontFormates()
        {
            Assert.AreEqual("-1", FormateurValeurRegistre.Formater(FormatValeurRegistre.Int16, OrdreOctets.Normal, 0xFFFF));
            Assert.AreEqual("13330", FormateurValeurRegistre.Formater(FormatValeurRegistre.UInt16, OrdreOctets.ByteSwap, 0x1234));
            Assert.AreEqual("305419896", FormateurValeurRegistre.Formater(FormatValeurRegistre.UInt32, OrdreOctets.Normal, 0x1234, 0x5678));
            Assert.AreEqual("1450709556", FormateurValeurRegistre.Formater(FormatValeurRegistre.UInt32, OrdreOctets.WordSwap, 0x1234, 0x5678));
            Assert.AreEqual("1234", FormateurValeurRegistre.Formater(FormatValeurRegistre.Hexadecimal, OrdreOctets.Normal, 0x1234));
            Assert.AreEqual("0001001000110100", FormateurValeurRegistre.Formater(FormatValeurRegistre.Binaire, OrdreOctets.Normal, 0x1234));
        }

        [TestMethod]
        public void RealEtLReal_SontFormatesSansPerteUtile()
        {
            var culturePrecedente = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                Assert.AreEqual("123.5", FormateurValeurRegistre.Formater(FormatValeurRegistre.Real, OrdreOctets.Normal, 0x42F7, 0x0000));
                Assert.AreEqual("123.5", FormateurValeurRegistre.Formater(FormatValeurRegistre.LReal, OrdreOctets.Normal, 0x405E, 0xE000, 0x0000, 0x0000));
            }
            finally
            {
                CultureInfo.CurrentCulture = culturePrecedente;
            }
        }

        [TestMethod]
        public void MotManquant_NeProduitPasDeValeurPartielle()
        {
            Assert.AreEqual(string.Empty, FormateurValeurRegistre.Formater(FormatValeurRegistre.UInt32, OrdreOctets.Normal, 0x1234));
            Assert.AreEqual(string.Empty, FormateurValeurRegistre.Formater(FormatValeurRegistre.UInt64, OrdreOctets.Normal, 0x1234, 0x5678));
        }
    }
}
