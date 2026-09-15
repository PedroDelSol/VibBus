using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Analyse;
using VibBus.Core.Types;

namespace VibBus.Tests.Analyse
{
    [TestClass]
    public sealed class AnalyseAutomatiqueTests
    {
        [TestMethod]
        public void RechercheReal_DetecteUnVecteurIeee754Connu()
        {
            var registres = new[]
            {
                Registre(100, 0x4148),
                Registre(101, 0x0000)
            };

            var suggestions = AnalyseAutomatique.RechercherReal(registres);

            Assert.IsTrue(suggestions.Any(item => item.Adresse == 100 && item.Ordre == OrdreOctets.Normal && item.Valeur == "12.5"));
        }

        [TestMethod]
        public void RechercheCompteurs_NeRetientQueLesValeursCroissantes()
        {
            var croissant = Registre(1, 30);
            croissant.ValeurPrecedente = 20;
            var stable = Registre(2, 7);
            stable.ValeurPrecedente = 7;

            var suggestions = AnalyseAutomatique.RechercherCompteurs(new[] { croissant, stable });

            Assert.AreEqual(1, suggestions.Count);
            Assert.AreEqual((ushort)1, suggestions[0].Adresse);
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
    }
}
