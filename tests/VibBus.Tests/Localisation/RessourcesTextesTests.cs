using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.App.Localisation;

namespace VibBus.Tests.Localisation
{
    [TestClass]
    [DoNotParallelize]
    public sealed class RessourcesTextesTests
    {
        [TestMethod]
        public void Anglais_ChargeLesLibellesMetier()
        {
            try
            {
                RessourcesTextes.ChangerCulture("en");

                Assert.AreEqual("File", RessourcesTextes.Obtenir("Fichier"));
                Assert.AreEqual("Start address", RessourcesTextes.Obtenir("AdresseDebut"));
                Assert.AreEqual("Changed only", RessourcesTextes.Obtenir("UniquementModifies"));
                Assert.AreEqual("Final format", RessourcesTextes.Obtenir("FormatFinal"));
                Assert.AreEqual("DINT / INT32", RessourcesTextes.Obtenir("FormatInt32"));
                Assert.AreEqual("Read-only — no Modbus write command is exposed.", RessourcesTextes.Obtenir("LectureSeule"));
            }
            finally
            {
                RessourcesTextes.ChangerCulture("fr");
            }
        }

        [TestMethod]
        public void Francais_ResteLaLangueParDefautDuProduit()
        {
            RessourcesTextes.ChangerCulture("fr");

            Assert.AreEqual("Fichier", RessourcesTextes.Obtenir("Fichier"));
            Assert.AreEqual("Adresse de début", RessourcesTextes.Obtenir("AdresseDebut"));
            Assert.AreEqual("Uniquement modifiés", RessourcesTextes.Obtenir("UniquementModifies"));
            Assert.AreEqual("Format final", RessourcesTextes.Obtenir("FormatFinal"));
            Assert.AreEqual("Byte + Word Swap", RessourcesTextes.Obtenir("OrdreByteEtWordSwap"));
        }
    }
}
