using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using VibBus.Core.Types;

namespace VibBus.Core.Export
{
    public sealed class ServiceExportJournal
    {
        public void Exporter(string chemin, IEnumerable<TrameModbus> trames)
        {
            if (string.IsNullOrWhiteSpace(chemin)) throw new ArgumentException("Le chemin d'export du journal est vide.", nameof(chemin));
            if (trames == null) throw new ArgumentNullException(nameof(trames));

            using (var writer = new StreamWriter(chemin, false, new UTF8Encoding(true)))
            {
                foreach (var trame in trames)
                {
                    writer.WriteLine($"[{trame.Horodatage:yyyy-MM-dd HH:mm:ss.fff}] {trame.Direction}");
                    if (!string.IsNullOrEmpty(trame.Hexadecimal)) writer.WriteLine(trame.Hexadecimal);
                    if (!string.IsNullOrEmpty(trame.Decodage)) writer.WriteLine(trame.Decodage);
                    if (trame.TempsReponseMillisecondes.HasValue) writer.WriteLine($"Temps réponse : {trame.TempsReponseMillisecondes:0.###} ms");
                    if (!string.IsNullOrEmpty(trame.Erreur)) writer.WriteLine($"Erreur : {trame.Erreur}");
                    writer.WriteLine();
                }
            }
        }
    }
}
