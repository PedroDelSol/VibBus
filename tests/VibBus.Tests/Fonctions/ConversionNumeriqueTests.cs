using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Fonctions;
using VibBus.Core.Types;

namespace VibBus.Tests.Fonctions
{
    [TestClass]
    public sealed class ConversionNumeriqueTests
    {
        [TestMethod]
        public void Int16_Ffff_DonneMoinsUn()
        {
            Assert.AreEqual((short)-1, ConversionNumerique.VersInt16(0xFFFF));
        }

        [TestMethod]
        public void UInt32_RespecteLesQuatreOrdres()
        {
            Assert.AreEqual(0x12345678U, ConversionNumerique.VersUInt32(0x1234, 0x5678, OrdreOctets.Normal));
            Assert.AreEqual(0x34127856U, ConversionNumerique.VersUInt32(0x1234, 0x5678, OrdreOctets.ByteSwap));
            Assert.AreEqual(0x56781234U, ConversionNumerique.VersUInt32(0x1234, 0x5678, OrdreOctets.WordSwap));
            Assert.AreEqual(0x78563412U, ConversionNumerique.VersUInt32(0x1234, 0x5678, OrdreOctets.ByteEtWordSwap));
        }

        [TestMethod]
        public void UInt64_RespecteLesQuatreOrdres()
        {
            Assert.AreEqual(0x1122334455667788UL, ConversionNumerique.VersUInt64(0x1122, 0x3344, 0x5566, 0x7788, OrdreOctets.Normal));
            Assert.AreEqual(0x2211443366558877UL, ConversionNumerique.VersUInt64(0x1122, 0x3344, 0x5566, 0x7788, OrdreOctets.ByteSwap));
            Assert.AreEqual(0x7788556633441122UL, ConversionNumerique.VersUInt64(0x1122, 0x3344, 0x5566, 0x7788, OrdreOctets.WordSwap));
            Assert.AreEqual(0x8877665544332211UL, ConversionNumerique.VersUInt64(0x1122, 0x3344, 0x5566, 0x7788, OrdreOctets.ByteEtWordSwap));
        }

        [TestMethod]
        public void Real_123Point5_EstInterprete()
        {
            Assert.AreEqual(123.5F, ConversionNumerique.VersReal(0x42F7, 0x0000, OrdreOctets.Normal), 0.0001F);
        }

        [TestMethod]
        public void LReal_123Point5_EstInterprete()
        {
            Assert.AreEqual(123.5D, ConversionNumerique.VersLReal(0x405E, 0xE000, 0x0000, 0x0000, OrdreOctets.Normal), 0.0000001D);
        }

        [TestMethod]
        public void Real_NaNEtInfini_SontConserves()
        {
            Assert.IsTrue(float.IsPositiveInfinity(ConversionNumerique.VersReal(0x7F80, 0x0000, OrdreOctets.Normal)));
            Assert.IsTrue(float.IsNaN(ConversionNumerique.VersReal(0x7FC0, 0x0000, OrdreOctets.Normal)));
        }

        [TestMethod]
        public void ConversionReal_AllerRetour_RestitueLesMots()
        {
            foreach (OrdreOctets ordre in Enum.GetValues(typeof(OrdreOctets)))
            {
                var mots = ConversionNumerique.RealVersMots(12.75F, ordre);
                Assert.AreEqual(12.75F, ConversionNumerique.VersReal(mots[0], mots[1], ordre), 0.0001F);
            }
        }
    }
}
