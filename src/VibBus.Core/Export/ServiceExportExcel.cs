using System;
using System.Collections.Generic;
using System.Globalization;
using ClosedXML.Excel;
using VibBus.Core.Types;

namespace VibBus.Core.Export
{
    public sealed class ServiceExportExcel
    {
        private static readonly string[] Entetes =
        {
            "Adresse", "Reference", "FC", "EtatLecture", "ValeurN", "ValeurNMoins1", "Delta",
            "Variation", "HEX", "INT16", "UINT16", "Commentaire", "TempsReponse"
        };

        public void Exporter(string chemin, IEnumerable<RegistreModbus> registres)
        {
            if (string.IsNullOrWhiteSpace(chemin)) throw new ArgumentException("Le chemin d'export XLSX est vide.", nameof(chemin));
            if (registres == null) throw new ArgumentNullException(nameof(registres));

            using (var classeur = new XLWorkbook())
            {
                var feuille = classeur.Worksheets.Add("Cartographie");
                for (var colonne = 0; colonne < Entetes.Length; colonne++)
                {
                    feuille.Cell(1, colonne + 1).Value = Entetes[colonne];
                }

                var ligne = 2;
                foreach (var registre in registres)
                {
                    feuille.Cell(ligne, 1).Value = registre.Adresse;
                    feuille.Cell(ligne, 2).Value = registre.Reference;
                    feuille.Cell(ligne, 3).Value = ((byte)registre.CodeFonction).ToString("D2", CultureInfo.InvariantCulture);
                    feuille.Cell(ligne, 4).Value = registre.EtatLecture.ToString();
                    if (registre.ValeurActuelle.HasValue) feuille.Cell(ligne, 5).Value = registre.ValeurActuelle.Value;
                    if (registre.ValeurPrecedente.HasValue) feuille.Cell(ligne, 6).Value = registre.ValeurPrecedente.Value;
                    if (registre.Delta.HasValue) feuille.Cell(ligne, 7).Value = registre.Delta.Value;
                    if (registre.VariationPourcentage.HasValue) feuille.Cell(ligne, 8).Value = registre.VariationPourcentage.Value;
                    feuille.Cell(ligne, 9).Value = registre.Hexadecimal;
                    if (registre.Int16.HasValue) feuille.Cell(ligne, 10).Value = registre.Int16.Value;
                    if (registre.ValeurActuelle.HasValue) feuille.Cell(ligne, 11).Value = registre.ValeurActuelle.Value;
                    feuille.Cell(ligne, 12).Value = registre.Commentaire ?? string.Empty;
                    feuille.Cell(ligne, 13).Value = registre.TempsReponseMillisecondes;
                    ligne++;
                }

                var derniereLigne = Math.Max(1, ligne - 1);
                var plage = feuille.Range(1, 1, derniereLigne, Entetes.Length);
                plage.SetAutoFilter();
                feuille.SheetView.FreezeRows(1);
                feuille.Row(1).Style.Font.Bold = true;
                feuille.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#35C48D");
                feuille.Columns().AdjustToContents(1, Math.Min(derniereLigne, 500));
                feuille.Column(12).Width = Math.Min(Math.Max(feuille.Column(12).Width, 24), 60);
                classeur.SaveAs(chemin);
            }
        }
    }
}
