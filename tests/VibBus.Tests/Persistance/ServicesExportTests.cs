using System;
using System.IO;
using ClosedXML.Excel;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VibBus.Core.Export;
using VibBus.Core.Types;

namespace VibBus.Tests.Persistance
{
    [TestClass]
    public sealed class ServicesExportTests
    {
        [TestMethod]
        public void ExportCsv_UtilisePointVirguleEtEchappeLeCommentaire()
        {
            var chemin = Path.Combine(Path.GetTempPath(), "vibbus-" + Guid.NewGuid() + ".csv");
            try
            {
                new ServiceExportCsv().Exporter(chemin, new[]
                {
                    new RegistreModbus
                    {
                        Adresse = 1,
                        Reference = "40002",
                        CodeFonction = CodeFonctionModbus.LectureRegistresMaintien,
                        EtatLecture = EtatLecture.ValideNonZero,
                        ValeurActuelle = 12,
                        Commentaire = "Départ; chauffage"
                    }
                });

                var contenu = File.ReadAllText(chemin);
                StringAssert.Contains(contenu, "Adresse;Reference;FC");
                StringAssert.Contains(contenu, "\"Départ; chauffage\"");
            }
            finally
            {
                if (File.Exists(chemin)) File.Delete(chemin);
            }
        }

        [TestMethod]
        public void ExportExcel_CreeUneFeuilleFiltreeEtFigee()
        {
            var chemin = Path.Combine(Path.GetTempPath(), "vibbus-" + Guid.NewGuid() + ".xlsx");
            try
            {
                new ServiceExportExcel().Exporter(chemin, new[]
                {
                    new RegistreModbus { Adresse = 0, Reference = "40001", ValeurActuelle = 42 }
                });

                using (var classeur = new XLWorkbook(chemin))
                {
                    var feuille = classeur.Worksheet("Cartographie");
                    Assert.AreEqual("Adresse", feuille.Cell(1, 1).GetString());
                    Assert.AreEqual(42D, feuille.Cell(2, 5).GetDouble());
                    Assert.IsTrue(feuille.AutoFilter.IsEnabled);
                    Assert.AreEqual(1, feuille.SheetView.SplitRow);
                }
            }
            finally
            {
                if (File.Exists(chemin)) File.Delete(chemin);
            }
        }

        [TestMethod]
        public void ExportJournal_EcritHorodatageDirectionEtHexadecimal()
        {
            var chemin = Path.Combine(Path.GetTempPath(), "vibbus-" + Guid.NewGuid() + ".log");
            try
            {
                new ServiceExportJournal().Exporter(chemin, new[]
                {
                    new TrameModbus
                    {
                        Horodatage = new DateTime(2026, 9, 15, 10, 20, 30),
                        Direction = DirectionTrame.Tx,
                        Octets = new byte[] { 1, 3, 0, 0, 0, 1 },
                        Decodage = "Unité : 1 | FC : 03"
                    }
                });

                var contenu = File.ReadAllText(chemin);
                StringAssert.Contains(contenu, "[2026-09-15 10:20:30.000] Tx");
                StringAssert.Contains(contenu, "01 03 00 00 00 01");
                StringAssert.Contains(contenu, "Unité : 1 | FC : 03");
            }
            finally
            {
                if (File.Exists(chemin)) File.Delete(chemin);
            }
        }
    }
}
