using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Communication;
using VibBus.Core.Scanner;
using VibBus.Core.Types;

namespace VibBus.Tests.Scanner
{
    [TestClass]
    public sealed class ScannerModbusTests
    {
        [TestMethod]
        public async Task ScanNormal_InclutLaDerniereAdresse()
        {
            var appels = new List<Tuple<ushort, ushort>>();
            var client = new ClientLectureFaux((adresse, quantite) =>
            {
                appels.Add(Tuple.Create(adresse, quantite));
                return Task.FromResult(Enumerable.Range(adresse, quantite).Select(v => (ushort)v).ToArray());
            });
            var scanner = new ScannerModbus();

            var resultat = await scanner.ExecuterAsync(client, 1, Parametres(0, 10, 5));

            Assert.AreEqual(11, resultat.Registres.Count);
            Assert.AreEqual((ushort)10, resultat.Registres.Last().Adresse);
            Assert.AreEqual(3, appels.Count);
            Assert.AreEqual((ushort)1, appels.Last().Item2);
            Assert.AreEqual(EtatScanner.Termine, resultat.EtatFinal);
        }

        [TestMethod]
        public async Task Timeout_EffectueLeNombreDeRetriesConfigure()
        {
            var nombreAppels = 0;
            var client = new ClientLectureFaux((adresse, quantite) =>
            {
                nombreAppels++;
                throw new ExceptionLectureModbus(EtatLecture.Timeout, "Aucune réponse.");
            });
            var scanner = new ScannerModbus();
            var parametres = Parametres(0, 0, 1);
            parametres.NombreRetries = 3;

            var resultat = await scanner.ExecuterAsync(client, 1, parametres);

            Assert.AreEqual(4, nombreAppels);
            Assert.AreEqual(EtatLecture.Timeout, resultat.Registres[0].EtatLecture);
            Assert.AreEqual(EtatScanner.Termine, resultat.EtatFinal);
        }

        [TestMethod]
        public async Task IllegalDataAddress_SubdiviseJusquaChaqueRegistre()
        {
            var nombreAppels = 0;
            var client = new ClientLectureFaux((adresse, quantite) =>
            {
                nombreAppels++;
                if (quantite > 1)
                {
                    throw new ExceptionLectureModbus(EtatLecture.IllegalDataAddress, "Adresse illégale.");
                }

                return Task.FromResult(new[] { (ushort)(adresse + 100) });
            });
            var scanner = new ScannerModbus();
            var contexte = new ContexteExecutionScan
            {
                DemanderSubdivisionAsync = demande => Task.FromResult(DecisionSubdivision.Oui(true))
            };

            var resultat = await scanner.ExecuterAsync(client, 1, Parametres(0, 3, 4), contexte);

            Assert.AreEqual(7, nombreAppels);
            Assert.IsTrue(resultat.Registres.All(registre => registre.EtatLecture == EtatLecture.ValideNonZero));
        }

        [TestMethod]
        public async Task Pause_LaisseFinirLaRequeteEtBloqueLaSuivante()
        {
            var premiereCommencee = new TaskCompletionSource<bool>();
            var libererPremiere = new TaskCompletionSource<bool>();
            var nombreAppels = 0;
            var client = new ClientLectureFaux(async (adresse, quantite) =>
            {
                nombreAppels++;
                if (nombreAppels == 1)
                {
                    premiereCommencee.TrySetResult(true);
                    await libererPremiere.Task;
                }

                return new[] { adresse };
            });
            var scanner = new ScannerModbus();
            var notifications = 0;
            scanner.EtatModifie += (_, __) => notifications++;
            var execution = scanner.ExecuterAsync(client, 1, Parametres(0, 2, 1));

            await premiereCommencee.Task;
            Assert.IsTrue(scanner.EstEnCours);
            scanner.MettreEnPause();
            Assert.IsTrue(scanner.PauseDemandee);
            libererPremiere.TrySetResult(true);
            await Task.Delay(80);
            Assert.AreEqual(1, nombreAppels);

            scanner.Reprendre();
            Assert.IsFalse(scanner.PauseDemandee);
            var resultat = await execution;
            Assert.AreEqual(3, nombreAppels);
            Assert.AreEqual(EtatScanner.Termine, resultat.EtatFinal);
            Assert.IsFalse(scanner.EstEnCours);
            Assert.IsTrue(notifications >= 4);
        }

        [TestMethod]
        public async Task Stop_LaisseFinirLaRequeteActiveEtConserveLeResultat()
        {
            var premiereCommencee = new TaskCompletionSource<bool>();
            var libererPremiere = new TaskCompletionSource<bool>();
            var nombreAppels = 0;
            var client = new ClientLectureFaux(async (adresse, quantite) =>
            {
                nombreAppels++;
                premiereCommencee.TrySetResult(true);
                await libererPremiere.Task;
                return new[] { (ushort)42 };
            });
            var scanner = new ScannerModbus();
            var execution = scanner.ExecuterAsync(client, 1, Parametres(0, 3, 1));

            await premiereCommencee.Task;
            scanner.DemanderArret();
            Assert.IsTrue(scanner.ArretDemande);
            libererPremiere.TrySetResult(true);
            var resultat = await execution;

            Assert.AreEqual(1, nombreAppels);
            Assert.AreEqual(EtatLecture.ValideNonZero, resultat.Registres[0].EtatLecture);
            Assert.AreEqual(EtatLecture.NonLu, resultat.Registres[1].EtatLecture);
            Assert.AreEqual(EtatScanner.Arret, resultat.EtatFinal);
        }

        [TestMethod]
        public async Task Scan_DistingueZeroValideEtValeurNonZero()
        {
            var client = new ClientLectureFaux((adresse, quantite) =>
                Task.FromResult(new[] { (ushort)0, (ushort)17 }));

            var resultat = await new ScannerModbus().ExecuterAsync(client, 1, Parametres(10, 11, 2));

            Assert.AreEqual(EtatLecture.ValideZero, resultat.Registres[0].EtatLecture);
            Assert.AreEqual(EtatLecture.ValideNonZero, resultat.Registres[1].EtatLecture);
        }

        [TestMethod]
        public async Task ScanCompatible_ReporteLaValeurNEnNMoins1()
        {
            var precedent = new RegistreModbus
            {
                Adresse = 7,
                ValeurActuelle = 12,
                EtatLecture = EtatLecture.ValideNonZero,
                Commentaire = "Pression ?"
            };
            var contexte = new ContexteExecutionScan
            {
                RegistresPrecedents = new Dictionary<ushort, RegistreModbus> { [7] = precedent }
            };
            var client = new ClientLectureFaux((adresse, quantite) => Task.FromResult(new[] { (ushort)19 }));

            var resultat = await new ScannerModbus().ExecuterAsync(client, 1, Parametres(7, 7, 1), contexte);

            Assert.AreEqual((ushort)12, resultat.Registres[0].ValeurPrecedente);
            Assert.AreEqual(7, resultat.Registres[0].Delta);
            Assert.AreEqual("Pression ?", resultat.Registres[0].Commentaire);
        }

        [TestMethod]
        public async Task ReponseDeLongueurIncorrecte_EstMarqueeErreurProtocole()
        {
            var client = new ClientLectureFaux((adresse, quantite) => Task.FromResult(new[] { (ushort)1 }));

            var resultat = await new ScannerModbus().ExecuterAsync(client, 1, Parametres(0, 1, 2));

            Assert.IsTrue(resultat.Registres.All(registre => registre.EtatLecture == EtatLecture.ErreurProtocole));
            StringAssert.Contains(resultat.Registres[0].MessageErreur, "incohérente");
        }

        private static ParametresScan Parametres(ushort debut, ushort fin, ushort taille)
        {
            return new ParametresScan
            {
                CodeFonction = CodeFonctionModbus.LectureRegistresMaintien,
                AdresseDebut = debut,
                AdresseFin = fin,
                TailleTrame = taille,
                NombreRetries = 0,
                DelaiInterTrameMillisecondes = 0
            };
        }

        private sealed class ClientLectureFaux : IClientModbusLecture
        {
            private readonly Func<ushort, ushort, Task<ushort[]>> _lecture;

            public ClientLectureFaux(Func<ushort, ushort, Task<ushort[]>> lecture)
            {
                _lecture = lecture;
            }

            public bool EstConnecte { get; private set; } = true;
            public void ConfigurerTimeout(int timeoutMillisecondes) { }
            public Task ConnecterAsync(CancellationToken jetonAnnulation) { EstConnecte = true; return Task.CompletedTask; }
            public Task DeconnecterAsync() { EstConnecte = false; return Task.CompletedTask; }
            public Task<bool[]> LireCoilsAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation) =>
                ConvertirEnBits(adresseDebut, quantite);
            public Task<bool[]> LireEntreesDiscretesAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation) =>
                ConvertirEnBits(adresseDebut, quantite);
            public Task<ushort[]> LireRegistresMaintienAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation) =>
                _lecture(adresseDebut, quantite);
            public Task<ushort[]> LireRegistresEntreeAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation) =>
                _lecture(adresseDebut, quantite);
            public void Dispose() { }

            private async Task<bool[]> ConvertirEnBits(ushort adresse, ushort quantite)
            {
                var valeurs = await _lecture(adresse, quantite);
                return valeurs.Select(valeur => valeur != 0).ToArray();
            }
        }
    }
}
