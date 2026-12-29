using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Communication;
using VibBus.Core.Monitoring;
using VibBus.Core.Types;

namespace VibBus.Tests.Monitoring
{
    [TestClass]
    public sealed class MonitoringModbusTests
    {
        [TestMethod]
        public async Task Monitoring_EstSequentielEtConserveNMoins1()
        {
            var monitoring = new MonitoringModbus();
            var client = new ClientMonitoringFaux();
            var nombreAcquisitions = 0;
            var progression = new ProgressionImmediate<AcquisitionMonitoring>(acquisition =>
            {
                nombreAcquisitions++;
                if (nombreAcquisitions == 4) monitoring.DemanderArret();
            });

            await monitoring.ExecuterAsync(client, 1, Parametres(new ushort[] { 4, 5 }, 10), progression);

            var historique = monitoring.ObtenirHistorique(4);
            Assert.AreEqual(2, historique.Count);
            Assert.IsNull(historique[0].ValeurPrecedente);
            Assert.AreEqual(historique[0].Valeur, historique[1].ValeurPrecedente);
            Assert.AreEqual(1, client.NombreLecturesActivesMaximal);
        }

        [TestMethod]
        public async Task Monitoring_BorneHistoriqueParAdresse()
        {
            var monitoring = new MonitoringModbus();
            var client = new ClientMonitoringFaux();
            var nombreAcquisitions = 0;
            var progression = new ProgressionImmediate<AcquisitionMonitoring>(_ =>
            {
                nombreAcquisitions++;
                if (nombreAcquisitions == 3) monitoring.DemanderArret();
            });

            await monitoring.ExecuterAsync(client, 1, Parametres(new ushort[] { 9 }, 2), progression);

            Assert.AreEqual(2, monitoring.ObtenirHistorique(9).Count);
            Assert.AreEqual((ushort)2, monitoring.ObtenirHistorique(9).First().Valeur);
        }

        [TestMethod]
        [Timeout(3000)]
        public async Task Pause_FinitLaLecturePuisBloqueLaSuivante()
        {
            var monitoring = new MonitoringModbus();
            var client = new ClientMonitoringFaux();
            var premiereAcquisition = new TaskCompletionSource<bool>();
            var nombreAcquisitions = 0;
            var progression = new ProgressionImmediate<AcquisitionMonitoring>(_ =>
            {
                nombreAcquisitions++;
                if (nombreAcquisitions == 1)
                {
                    monitoring.MettreEnPause();
                    premiereAcquisition.TrySetResult(true);
                }
                else if (nombreAcquisitions == 2)
                {
                    monitoring.DemanderArret();
                }
            });

            var execution = monitoring.ExecuterAsync(client, 1, Parametres(new ushort[] { 1, 2 }, 10), progression);
            await premiereAcquisition.Task;
            await Task.Delay(120);

            Assert.AreEqual(1, nombreAcquisitions);
            monitoring.Reprendre();
            await execution;
            Assert.AreEqual(2, nombreAcquisitions);
        }

        [TestMethod]
        [Timeout(3000)]
        public async Task PeriodeInvalide_NEmpechePasUnDemarrageUlterieur()
        {
            var monitoring = new MonitoringModbus();
            var client = new ClientMonitoringFaux();
            var parametres = Parametres(new ushort[] { 1 }, 10);
            parametres.PeriodeMillisecondes = 10;

            try
            {
                await monitoring.ExecuterAsync(client, 1, parametres);
                Assert.Fail("La période de 10 ms aurait dû être refusée.");
            }
            catch (ArgumentOutOfRangeException)
            {
                // Résultat attendu avant toute lecture.
            }

            Assert.IsFalse(monitoring.EstEnCours);
            parametres.PeriodeMillisecondes = 50;
            await monitoring.ExecuterAsync(client, 1, parametres, new ProgressionImmediate<AcquisitionMonitoring>(_ => monitoring.DemanderArret()));
            Assert.AreEqual(1, monitoring.ObtenirHistorique(1).Count);
        }

        private static ParametresMonitoring Parametres(ushort[] adresses, int historique)
        {
            return new ParametresMonitoring
            {
                CodeFonction = CodeFonctionModbus.LectureRegistresMaintien,
                Adresses = adresses.ToList(),
                PeriodeMillisecondes = 50,
                TailleHistoriqueParRegistre = historique
            };
        }

        private sealed class ProgressionImmediate<T> : IProgress<T>
        {
            private readonly Action<T> _action;
            public ProgressionImmediate(Action<T> action) { _action = action; }
            public void Report(T value) { _action(value); }
        }

        private sealed class ClientMonitoringFaux : IClientModbusLecture
        {
            private int _valeur;
            private int _lecturesActives;
            public bool EstConnecte => true;
            public int NombreLecturesActivesMaximal { get; private set; }
            public void ConfigurerTimeout(int timeoutMillisecondes) { }
            public Task ConnecterAsync(CancellationToken jetonAnnulation) => Task.CompletedTask;
            public Task DeconnecterAsync() => Task.CompletedTask;
            public Task<bool[]> LireCoilsAsync(byte id, ushort adresse, ushort quantite, CancellationToken jeton) => Task.FromResult(new[] { true });
            public Task<bool[]> LireEntreesDiscretesAsync(byte id, ushort adresse, ushort quantite, CancellationToken jeton) => Task.FromResult(new[] { true });
            public Task<ushort[]> LireRegistresEntreeAsync(byte id, ushort adresse, ushort quantite, CancellationToken jeton) => LireRegistresMaintienAsync(id, adresse, quantite, jeton);
            public async Task<ushort[]> LireRegistresMaintienAsync(byte id, ushort adresse, ushort quantite, CancellationToken jeton)
            {
                var actives = Interlocked.Increment(ref _lecturesActives);
                NombreLecturesActivesMaximal = Math.Max(NombreLecturesActivesMaximal, actives);
                await Task.Yield();
                var valeur = (ushort)Interlocked.Increment(ref _valeur);
                Interlocked.Decrement(ref _lecturesActives);
                return new[] { valeur };
            }
            public void Dispose() { }
        }
    }
}
