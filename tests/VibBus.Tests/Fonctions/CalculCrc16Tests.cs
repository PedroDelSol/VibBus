using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Fonctions;

namespace VibBus.Tests.Fonctions
{
    [TestClass]
    public sealed class CalculCrc16Tests
    {
        [TestMethod]
        public void RequeteLectureDixRegistres_DonneCrcConnu()
        {
            var crc = CalculCrc16.Calculer(new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x0A });
            Assert.AreEqual((ushort)0xCDC5, crc);
            CollectionAssert.AreEqual(new byte[] { 0xC5, 0xCD }, CalculCrc16.CalculerOctets(new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x0A }));
        }

        [TestMethod]
        public void RequeteSpecificationModbus_DonneCrcConnu()
        {
            var crc = CalculCrc16.Calculer(new byte[] { 0x11, 0x03, 0x00, 0x6B, 0x00, 0x03 });
            Assert.AreEqual((ushort)0x8776, crc);
        }
    }
}
