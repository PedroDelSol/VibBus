using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Scanner;
using VibBus.Core.Types;

namespace VibBus.Tests.Scanner
{
    [TestClass]
    public sealed class DetecteurZonesContiguesTests
    {
        [TestMethod]
        public void Detecter_RegroupeLesEtatsContigus()
        {
            var zones = DetecteurZonesContigues.Detecter(new[]
            {
                Registre(0, EtatLecture.IllegalDataAddress),
                Registre(1, EtatLecture.IllegalDataAddress),
                Registre(2, EtatLecture.ValideZero),
                Registre(3, EtatLecture.ValideNonZero),
                Registre(4, EtatLecture.Timeout)
            });

            Assert.AreEqual(3, zones.Count);
            Assert.AreEqual(TypeZoneContigue.Invalide, zones[0].Type);
            Assert.AreEqual((ushort)1, zones[0].AdresseFin);
            Assert.AreEqual(TypeZoneContigue.Valide, zones[1].Type);
            Assert.AreEqual(TypeZoneContigue.Erreur, zones[2].Type);
        }

        private static RegistreModbus Registre(ushort adresse, EtatLecture etat)
        {
            return new RegistreModbus { Adresse = adresse, EtatLecture = etat };
        }
    }
}
