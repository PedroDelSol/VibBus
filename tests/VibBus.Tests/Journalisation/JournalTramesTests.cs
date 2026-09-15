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
