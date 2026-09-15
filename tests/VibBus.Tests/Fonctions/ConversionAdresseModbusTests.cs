using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Fonctions;
using VibBus.Core.Types;

namespace VibBus.Tests.Fonctions
{
    [TestClass]
    public sealed class ConversionAdresseModbusTests
    {
        [TestMethod]
        [DataRow(CodeFonctionModbus.LectureCoils, "00001")]
        [DataRow(CodeFonctionModbus.LectureEntreesDiscretes, "10001")]
        [DataRow(CodeFonctionModbus.LectureRegistresEntree, "30001")]
        [DataRow(CodeFonctionModbus.LectureRegistresMaintien, "40001")]
        public void AdresseZero_DonneReferenceHistorique(CodeFonctionModbus codeFonction, string attendu)
        {
            Assert.AreEqual(attendu, ConversionAdresseModbus.VersReference(codeFonction, 0));
        }

        [TestMethod]
        public void GrandeAdresse_UtiliseNotationExplicite()
        {
            Assert.AreEqual("HR[65535]", ConversionAdresseModbus.VersReference(CodeFonctionModbus.LectureRegistresMaintien, 65535));
        }

        [TestMethod]
        [DataRow("00001", CodeFonctionModbus.LectureCoils, 0)]
        [DataRow("10001", CodeFonctionModbus.LectureEntreesDiscretes, 0)]
        [DataRow("30001", CodeFonctionModbus.LectureRegistresEntree, 0)]
        [DataRow("40001", CodeFonctionModbus.LectureRegistresMaintien, 0)]
        [DataRow("HR[65535]", CodeFonctionModbus.LectureRegistresMaintien, 65535)]
        public void Reference_DonneAdresseEtCode(string texte, CodeFonctionModbus codeFonction, int adresse)
        {
            var resultat = ConversionAdresseModbus.DepuisReference(texte);
            Assert.AreEqual(codeFonction, resultat.CodeFonction);
            Assert.AreEqual((ushort)adresse, resultat.Adresse);
        }
    }
}
