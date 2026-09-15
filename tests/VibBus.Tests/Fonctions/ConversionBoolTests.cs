using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Fonctions;

namespace VibBus.Tests.Fonctions
{
    [TestClass]
    public sealed class ConversionBoolTests
    {
        [TestMethod]
        public void IntToBool_CommenceParLeLsb()
        {
            var bits = ConversionBool.IntToBool(0x8001);
            Assert.IsTrue(bits[0]);
            Assert.IsFalse(bits[1]);
            Assert.IsTrue(bits[15]);
        }
    }
}
