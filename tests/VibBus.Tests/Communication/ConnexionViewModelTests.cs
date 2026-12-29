using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.App.Localisation;
using VibBus.App.Services;
using VibBus.App.ViewModels;
using VibBus.Core.Communication;
using VibBus.Core.Types;

namespace VibBus.Tests.Communication
{
    [TestClass]
    [DoNotParallelize]
    public sealed class ConnexionViewModelTests
    {
        [TestMethod]
        [Timeout(10000)]
        public async Task PerteDeConnexion_ActualiseLEtatEtPermetDeSeReconnecter()
        {
            using (var automate = new AutomateTcpFactice((adresse, _) => adresse == 0
                       ? ComportementAutomate.FermerConnexion
                       : ComportementAutomate.Repondre))
            using (var session = new SessionVibBus())
            {
                var vueModele = await ConnecterAsync(session, automate);
                var notifications = 0;
                vueModele.ConnecterCommande.CanExecuteChanged += (_, __) => notifications++;

                session.OperationActive = true;
                try
                {
                    await session.Client.LireRegistresMaintienAsync(1, 0, 1, CancellationToken.None);
                    Assert.Fail("La lecture aurait dû échouer.");
                }
                catch (ExceptionLectureModbus exception)
                {
                    Assert.IsTrue(exception.ConnexionPerdue);
                }

                notifications = 0;
                session.OperationActive = false;

                Assert.AreEqual(RessourcesTextes.Obtenir("ConnexionPerdue"), vueModele.EtatConnexion);
                Assert.IsTrue(notifications > 0, "Le bouton Connecter n'a pas été réévalué.");
                Assert.IsTrue(vueModele.ConnecterCommande.CanExecute(null));

                vueModele.ConnecterCommande.Execute(null);
                await AttendreConnexionAsync(session);
                StringAssert.Contains(vueModele.EtatConnexion, "127.0.0.1");
            }
        }

        [TestMethod]
        [Timeout(10000)]
        public async Task DeconnexionParLaSession_AfficheNonConnecte()
        {
            using (var automate = new AutomateTcpFactice((_, __) => ComportementAutomate.Repondre))
            using (var session = new SessionVibBus())
            {
                var vueModele = await ConnecterAsync(session, automate);

                // Chemin suivi par Nouveau projet et Ouvrir un projet.
                await session.DeconnecterAsync();

                Assert.AreEqual(RessourcesTextes.Obtenir("NonConnecte"), vueModele.EtatConnexion);
                Assert.IsTrue(vueModele.ConnecterCommande.CanExecute(null));
            }
        }

        private static async Task<ConnexionViewModel> ConnecterAsync(SessionVibBus session, AutomateTcpFactice automate)
        {
            session.ConfigurationTcp.AdresseIp = "127.0.0.1";
            session.ConfigurationTcp.Port = automate.Port;
            var vueModele = new ConnexionViewModel(session, new DialoguesFactices());
            vueModele.ConnecterCommande.Execute(null);
            await AttendreConnexionAsync(session);
            return vueModele;
        }

        private static async Task AttendreConnexionAsync(SessionVibBus session)
        {
            while (!session.EstConnecte || session.OperationActive) await Task.Delay(10);
            await Task.Delay(50);
        }

        private sealed class DialoguesFactices : IServiceDialogue
        {
            public DecisionSubdivision DemanderSubdivision(DemandeSubdivision demande) => DecisionSubdivision.Non();

            public void AfficherErreur(string titre, string message) { }

            public void AfficherInformation(string titre, string message) { }
        }
    }
}
