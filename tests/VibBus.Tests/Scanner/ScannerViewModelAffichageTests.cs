using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.App.Services;
using VibBus.App.ViewModels;
using VibBus.Core.Types;

namespace VibBus.Tests.Scanner
{
    [TestClass]
    public sealed class ScannerViewModelAffichageTests
    {
        [TestMethod]
        public void ChangerFormatEtOrdre_RecalculeLaColonneInterpretee()
        {
            using (var session = new SessionVibBus())
            {
                session.Resultats.Add(Registre(100, 0x1234));
                session.Resultats.Add(Registre(101, 0x5678));
                var vueModele = new ScannerViewModel(session, new DialoguesFactices());

                vueModele.FormatAffichageValeur = nameof(FormatValeurRegistre.UInt32);
                Assert.AreEqual("305419896", session.Resultats[0].ValeurAffichee);
                Assert.AreEqual(string.Empty, session.Resultats[1].ValeurAffichee);

                vueModele.OrdreAffichageOctets = nameof(OrdreOctets.WordSwap);
                Assert.AreEqual("1450709556", session.Resultats[0].ValeurAffichee);
            }
        }

        private static RegistreModbus Registre(ushort adresse, ushort valeur)
        {
            return new RegistreModbus
            {
                Adresse = adresse,
                ValeurActuelle = valeur,
                EtatLecture = valeur == 0 ? EtatLecture.ValideZero : EtatLecture.ValideNonZero
            };
        }

        private sealed class DialoguesFactices : IServiceDialogue
        {
            public DecisionSubdivision DemanderSubdivision(DemandeSubdivision demande) => DecisionSubdivision.Non();

            public void AfficherErreur(string titre, string message) { }

            public void AfficherInformation(string titre, string message) { }
        }
    }
}
