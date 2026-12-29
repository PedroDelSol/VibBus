using System;
using System.Collections;
using System.Globalization;
using System.IO.Ports;
using System.Linq;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.App.Localisation;
using VibBus.Core.Types;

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

        [TestMethod]
        public void LesDeuxLangues_DefinissentLesMemesCles()
        {
            var gestionnaire = new ResourceManager("VibBus.App.Resources.Textes", typeof(RessourcesTextes).Assembly);
            var francais = Cles(gestionnaire, CultureInfo.InvariantCulture);
            var anglais = Cles(gestionnaire, new CultureInfo("en"));

            CollectionAssert.AreEquivalent(francais, anglais);
        }

        [TestMethod]
        [DataRow(typeof(EtatLecture))]
        [DataRow(typeof(EtatScanner))]
        [DataRow(typeof(TypeZoneContigue))]
        [DataRow(typeof(CodeFonctionModbus))]
        [DataRow(typeof(OrdreOctets))]
        [DataRow(typeof(Parity))]
        [DataRow(typeof(StopBits))]
        public void ToutesLesValeursAffichees_OntUnLibelle(Type type)
        {
            // StopBits.None n'est pas proposé : SerialPort le refuse.
            foreach (var valeur in Enum.GetValues(type).Cast<object>().Where(item => !StopBits.None.Equals(item)))
            {
                var texte = ConvertisseurTexteEtat.Traduire(valeur);
                Assert.IsFalse(texte.StartsWith(type.Name + "_", StringComparison.Ordinal), texte);
            }
        }

        private static string[] Cles(ResourceManager gestionnaire, CultureInfo culture)
        {
            return gestionnaire.GetResourceSet(culture, true, false)
                .Cast<DictionaryEntry>()
                .Select(entree => (string)entree.Key)
                .ToArray();
        }
    }
}
