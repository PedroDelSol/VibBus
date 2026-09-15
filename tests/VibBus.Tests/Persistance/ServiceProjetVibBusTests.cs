using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Persistance;
using VibBus.Core.Types;

namespace VibBus.Tests.Persistance
{
    [TestClass]
    public sealed class ServiceProjetVibBusTests
    {
        [TestMethod]
        public void SauvegarderEtCharger_ConserveLeProjetSansConnexionAutomatique()
        {
            var chemin = Path.Combine(Path.GetTempPath(), "vibbus-test-" + System.Guid.NewGuid() + ".vibbus");
            try
            {
                var service = new ServiceProjetVibBus();
                var projet = new ProjetVibBus
                {
                    ModeConnexion = ModeConnexion.Tcp,
                    ConfigurationTcp = new ConfigurationTcp { AdresseIp = "10.0.0.5", Port = 1502, UnitId = 7 },
                    Affichage = new ConfigurationAffichage
                    {
                        FiltreEtat = "Modifie",
                        UniquementModifies = true,
                        ChampFiltreNumerique = "Adresse",
                        OperateurFiltreNumerique = "Entre",
                        ValeurFiltre1 = 10,
                        ValeurFiltre2 = 20,
                        FormatAffichageValeur = nameof(FormatValeurRegistre.Real),
                        OrdreAffichageOctets = nameof(OrdreOctets.WordSwap),
                        AfficherValeurInterpretee = true,
                        ColonnesVisibles = new System.Collections.Generic.List<string> { "Adresse", "ValeurN" },
                        OrdreColonnes = new System.Collections.Generic.List<string> { "ValeurN", "Adresse" }
                    },
                    AdressesMonitoring = new System.Collections.Generic.List<ushort> { 10, 15 }
                };
                projet.Resultats.Add(new RegistreModbus { Adresse = 10, ValeurActuelle = 42, ValeurPrecedente = 40, Commentaire = "Température ?", ValeurAffichee = "ne pas persister" });

                service.Sauvegarder(chemin, projet);
                var recharge = service.Charger(chemin);

                Assert.AreEqual("10.0.0.5", recharge.ConfigurationTcp.AdresseIp);
                Assert.AreEqual((byte)7, recharge.ConfigurationTcp.UnitId);
                Assert.AreEqual((ushort)42, recharge.Resultats[0].ValeurActuelle);
                Assert.AreEqual((ushort)40, recharge.Resultats[0].ValeurPrecedente);
                Assert.AreEqual("Modifie", recharge.Affichage.FiltreEtat);
                Assert.AreEqual("Entre", recharge.Affichage.OperateurFiltreNumerique);
                Assert.AreEqual(nameof(FormatValeurRegistre.Real), recharge.Affichage.FormatAffichageValeur);
                Assert.AreEqual(nameof(OrdreOctets.WordSwap), recharge.Affichage.OrdreAffichageOctets);
                Assert.AreEqual(true, recharge.Affichage.AfficherValeurInterpretee);
                CollectionAssert.AreEqual(new[] { "ValeurN", "Adresse" }, recharge.Affichage.OrdreColonnes);
                CollectionAssert.AreEqual(new ushort[] { 10, 15 }, recharge.AdressesMonitoring);
                var json = File.ReadAllText(chemin);
                Assert.IsFalse(json.Contains("Password"));
                Assert.IsFalse(json.Contains("Credential"));
                Assert.IsFalse(json.Contains("ne pas persister"));
            }
            finally
            {
                if (File.Exists(chemin)) File.Delete(chemin);
            }
        }
    }
}
