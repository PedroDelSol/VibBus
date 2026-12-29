using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Journalisation;
using VibBus.Core.Types;

namespace VibBus.Tests.Journalisation
{
    [TestClass]
    public sealed class JournalTramesTests
    {
        [TestMethod]
        public void Journal_BorneLeNombreDentrees()
        {
            var journal = new JournalTrames(100);

            for (var index = 0; index < 110; index++)
            {
                journal.Ajouter(DirectionTrame.Tx, new byte[] { 1, 3, 0, (byte)index, 0, 1, 0, 0 }, false);
            }

            Assert.AreEqual(100, journal.ObtenirInstantane().Count);
            Assert.AreEqual(110L, journal.NombreTx);
        }

        [TestMethod]
        public void Journal_DecodeUnRequeteRtuDeLecture()
        {
            var journal = new JournalTrames();

            journal.Ajouter(DirectionTrame.Tx, new byte[] { 7, 3, 0, 100, 0, 2, 0, 0 }, false);

            var ligne = journal.ObtenirInstantane().Single();
            StringAssert.Contains(ligne.Decodage, "Unité : 7");
            StringAssert.Contains(ligne.Decodage, "FC : 03");
            StringAssert.Contains(ligne.Decodage, "Adresse : 100");
            StringAssert.Contains(ligne.Decodage, "Quantité : 2");
        }

        [TestMethod]
        public void Journal_DecodeUneExceptionTcpSansInventerDAdresse()
        {
            var journal = new JournalTrames();

            journal.Ajouter(DirectionTrame.Rx, new byte[] { 0, 1, 0, 0, 0, 3, 5, 0x83, 2 }, true);
            journal.Ajouter(DirectionTrame.Rx, new byte[] { 0, 2, 0, 0, 0, 7, 5, 3, 4, 0, 1, 0, 2 }, true);

            var lignes = journal.ObtenirInstantane();
            Assert.AreEqual("Unité : 5 | FC : 83 | Exception : 02", lignes[0].Decodage);
            Assert.AreEqual("Unité : 5 | FC : 03", lignes[1].Decodage);
        }

        [TestMethod]
        public void Journal_EffacerReinitialiseEntreesEtCompteurs()
        {
            var journal = new JournalTrames();
            journal.Ajouter(DirectionTrame.Tx, new byte[] { 1, 3 }, false);
            journal.AjouterErreur("Timeout");

            journal.Effacer();

            Assert.AreEqual(0, journal.ObtenirInstantane().Count);
            Assert.AreEqual(0L, journal.NombreTx);
            Assert.AreEqual(0L, journal.NombreErreurs);
        }
    }
}
