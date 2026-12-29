using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Communication;
using VibBus.Core.Journalisation;
using VibBus.Core.Scanner;
using VibBus.Core.Types;

namespace VibBus.Tests.Communication
{
    /// <summary>
    /// Scans complets à travers le vrai client TCP et une vraie socket locale.
    /// </summary>
    [TestClass]
    public sealed class ScanTcpTests
    {
        private const ushort AdresseParticuliere = 2;

        [TestMethod]
        [Timeout(10000)]
        public async Task AdresseMuette_EpuiseLesRetriesPuisPoursuitLeScan()
        {
            using (var automate = Automate((adresse, _) => ComportementAutomate.Ignorer))
            using (var client = await ConnecterAsync(automate))
            {
                var resultat = await new ScannerModbus().ExecuterAsync(client, 1, Parametres(retries: 2));

                Assert.AreEqual(EtatScanner.Termine, resultat.EtatFinal);
                Assert.IsTrue(client.EstConnecte);
                Assert.AreEqual(3, automate.NombreRequetes(AdresseParticuliere));
                Assert.AreEqual(EtatLecture.Timeout, resultat.Registres[AdresseParticuliere].EtatLecture);
                VerifierValeurs(resultat, AdresseParticuliere);
            }
        }

        [TestMethod]
        [Timeout(10000)]
        public async Task ReponseTardive_NEstJamaisAttribueeAUneAutreRequete()
        {
            using (var automate = Automate((_, tentative) => tentative == 1
                       ? ComportementAutomate.RepondreEnRetard
                       : ComportementAutomate.Repondre))
            using (var client = await ConnecterAsync(automate))
            {
                // Sans retry, la réponse en retard arrive pendant la lecture d'une adresse suivante.
                var resultat = await new ScannerModbus().ExecuterAsync(client, 1, Parametres(retries: 0, timeout: 200));

                Assert.AreEqual(EtatScanner.Termine, resultat.EtatFinal);
                Assert.AreEqual(EtatLecture.Timeout, resultat.Registres[AdresseParticuliere].EtatLecture);
                VerifierValeurs(resultat, AdresseParticuliere);
            }
        }

        [TestMethod]
        [Timeout(10000)]
        public async Task ReponseFragmentee_EstLueEtJournaliseeEnUneSeuleTrame()
        {
            var journal = new JournalTrames();
            using (var automate = Automate((_, __) => ComportementAutomate.RepondreParFragments))
            using (var client = await ConnecterAsync(automate, journal))
            {
                var resultat = await new ScannerModbus().ExecuterAsync(client, 1, Parametres(retries: 0, timeout: 1000));

                VerifierValeurs(resultat);
                Assert.AreEqual(journal.NombreTx, journal.NombreRx);
                var reponse = journal.ObtenirInstantane().First(trame => trame.Direction == DirectionTrame.Rx);
                StringAssert.Contains(reponse.Decodage, "Unité : 1 | FC : 03");
            }
        }

        [TestMethod]
        [Timeout(10000)]
        public async Task AutomateOccupe_EstBorneParLesRetriesPuisPoursuitLeScan()
        {
            using (var automate = Automate((_, __) => ComportementAutomate.RepondreOccupe))
            using (var client = await ConnecterAsync(automate))
            {
                var resultat = await new ScannerModbus().ExecuterAsync(client, 1, Parametres(retries: 1));

                Assert.AreEqual(EtatScanner.Termine, resultat.EtatFinal);
                Assert.AreEqual(2, automate.NombreRequetes(AdresseParticuliere));
                Assert.AreEqual(EtatLecture.ErreurProtocole, resultat.Registres[AdresseParticuliere].EtatLecture);
                StringAssert.Contains(resultat.Registres[AdresseParticuliere].MessageErreur, "occupé");
                VerifierValeurs(resultat, AdresseParticuliere);
            }
        }

        [TestMethod]
        [Timeout(10000)]
        public async Task AutomateOccupe_StopInterromptLesEssais()
        {
            using (var automate = Automate((_, __) => ComportementAutomate.RepondreOccupe))
            using (var client = await ConnecterAsync(automate))
            {
                var scanner = new ScannerModbus();
                var execution = scanner.ExecuterAsync(client, 1, Parametres(retries: 1000));
                while (automate.NombreRequetes(AdresseParticuliere) == 0) await Task.Delay(10);

                scanner.DemanderArret();

                Assert.AreSame(execution, await Task.WhenAny(execution, Task.Delay(2000)), "Stop n'a pas arrêté le scan.");
                Assert.AreEqual(EtatScanner.Arret, (await execution).EtatFinal);
            }
        }

        [TestMethod]
        [Timeout(10000)]
        public async Task ConnexionFermeeParLAutomate_ArreteLeScan()
        {
            using (var automate = Automate((_, __) => ComportementAutomate.FermerConnexion))
            using (var client = await ConnecterAsync(automate))
            {
                var resultat = await new ScannerModbus().ExecuterAsync(client, 1, Parametres(retries: 3));

                Assert.AreEqual(EtatScanner.Deconnecte, resultat.EtatFinal);
                Assert.IsFalse(client.EstConnecte);
                Assert.AreEqual(1, automate.NombreRequetes(AdresseParticuliere));
                Assert.AreEqual(EtatLecture.NonLu, resultat.Registres[AdresseParticuliere + 1].EtatLecture);
            }
        }

        private static AutomateTcpFactice Automate(Func<ushort, int, ComportementAutomate> comportementParticulier)
        {
            return new AutomateTcpFactice((adresse, tentative) => adresse == AdresseParticuliere
                ? comportementParticulier(adresse, tentative)
                : ComportementAutomate.Repondre);
        }

        private static async Task<IClientModbusLecture> ConnecterAsync(AutomateTcpFactice automate, JournalTrames journal = null)
        {
            var client = FactoryClientModbus.CreerTcp(
                new ConfigurationTcp { AdresseIp = "127.0.0.1", Port = automate.Port, UnitId = 1 },
                journal ?? new JournalTrames());
            await client.ConnecterAsync(CancellationToken.None);
            return client;
        }

        private static ParametresScan Parametres(int retries, int timeout = 150)
        {
            return new ParametresScan
            {
                AdresseDebut = 0,
                AdresseFin = 6,
                TailleTrame = 1,
                TimeoutMillisecondes = timeout,
                NombreRetries = retries,
                DelaiInterTrameMillisecondes = 0
            };
        }

        private static void VerifierValeurs(ResultatScan resultat, params ushort[] adressesExclues)
        {
            foreach (var registre in resultat.Registres.Where(item => !adressesExclues.Contains(item.Adresse)))
            {
                Assert.AreEqual((ushort?)(registre.Adresse + 1000), registre.ValeurActuelle, "Adresse " + registre.Adresse);
            }
        }
    }
}
