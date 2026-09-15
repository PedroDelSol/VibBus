using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Types;

namespace VibBus.Tests.Scanner
{
    [TestClass]
    public sealed class ParametresScanTests
    {
        [TestMethod]
        public void Fc03_Accepte125Registres()
        {
            new ParametresScan { CodeFonction = CodeFonctionModbus.LectureRegistresMaintien, TailleTrame = 125 }.Valider();
        }

        [TestMethod]
        public void Fc03_Refuse126Registres()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
                new ParametresScan { CodeFonction = CodeFonctionModbus.LectureRegistresMaintien, TailleTrame = 126 }.Valider());
        }

        [TestMethod]
        public void Fc01_Accepte2000Bits()
        {
            new ParametresScan { CodeFonction = CodeFonctionModbus.LectureCoils, TailleTrame = 2000 }.Valider();
        }

        [TestMethod]
        public void AdresseFinInferieure_EstRefusee()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new ParametresScan { AdresseDebut = 10, AdresseFin = 9 }.Valider());
        }
    }
}
