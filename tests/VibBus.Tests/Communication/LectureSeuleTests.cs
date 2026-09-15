using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Communication;
using VibBus.Core.Journalisation;
using VibBus.Core.Types;

namespace VibBus.Tests.Communication
{
    [TestClass]
    public sealed class LectureSeuleTests
    {
        [TestMethod]
        public void InterfacePublique_NExposeAucuneEcriture()
        {
            var motsInterdits = new[] { "Write", "Ecrire", "Set", "Force" };
            var methodesInterdites = typeof(IClientModbusLecture)
                .GetMethods()
                .Where(methode => motsInterdits.Any(mot => methode.Name.IndexOf(mot, StringComparison.OrdinalIgnoreCase) >= 0))
                .Select(methode => methode.Name)
                .ToArray();

            Assert.AreEqual(0, methodesInterdites.Length, "Méthodes interdites : " + string.Join(", ", methodesInterdites));
        }

        [TestMethod]
        public async Task ClientTcp_RefuseLeUnitIdZeroAvantTouteConnexion()
        {
            using (var client = FactoryClientModbus.CreerTcp(
                       new ConfigurationTcp { AdresseIp = "127.0.0.1", Port = 502, UnitId = 0 },
                       new JournalTrames()))
            {
                try
                {
                    await client.ConnecterAsync(CancellationToken.None);
                    Assert.Fail("Le Unit ID 0 aurait dû être refusé.");
                }
                catch (System.ArgumentOutOfRangeException)
                {
                    // Résultat attendu avant toute ouverture de socket.
                }
            }
        }
    }
}
