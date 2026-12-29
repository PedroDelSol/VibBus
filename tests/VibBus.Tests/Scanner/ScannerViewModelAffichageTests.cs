using System.ComponentModel;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.App.Localisation;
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

        [TestMethod]
        public void GrilleVide_ExpliquePourquoi()
        {
            using (var session = new SessionVibBus())
            {
                var vueModele = new ScannerViewModel(session, new DialoguesFactices());
                vueModele.ActualiserDepuisSession();
                Assert.AreEqual(RessourcesTextes.Obtenir("VideNonConnecte"), vueModele.MessageVide);

                session.Resultats.Add(Registre(100, 1));
                vueModele.Recherche = "introuvable";
                Assert.AreEqual(RessourcesTextes.Obtenir("VideFiltres"), vueModele.MessageVide);

                vueModele.Recherche = string.Empty;
                Assert.AreEqual(string.Empty, vueModele.MessageVide);
            }
        }

        [TestMethod]
        public void FiltrerPendantUneSaisie_AttendLaFinDeLEdition()
        {
            using (var session = new SessionVibBus())
            {
                session.Resultats.Add(Registre(100, 0));
                session.Resultats.Add(Registre(101, 5));
                var vueModele = new ScannerViewModel(session, new DialoguesFactices());
                var vue = (IEditableCollectionView)vueModele.ResultatsVue;

                vue.EditItem(session.Resultats[0]);
                vueModele.UniquementNonZero = true;
                Assert.AreEqual(2, vueModele.ResultatsVue.Cast<object>().Count());

                vue.CommitEdit();
                vueModele.TerminerEdition();
                Assert.AreSame(session.Resultats[1], vueModele.ResultatsVue.Cast<object>().Single());
            }
        }

        [TestMethod]
        public void ValeurAffichee_NotifieLaGrille()
        {
            var registre = Registre(100, 1);
            var proprietes = new System.Collections.Generic.List<string>();
            registre.PropertyChanged += (_, e) => proprietes.Add(e.PropertyName);

            registre.ValeurAffichee = "1";
            registre.ValeurAffichee = "1";

            CollectionAssert.AreEqual(new[] { nameof(RegistreModbus.ValeurAffichee) }, proprietes);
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
