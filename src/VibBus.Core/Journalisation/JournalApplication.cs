using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace VibBus.Core.Journalisation
{
    public sealed class JournalApplication
    {
        private readonly object _verrou = new object();
        private readonly string _dossierLogs;

        public JournalApplication(string dossierRacine = null)
        {
            var racine = dossierRacine ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VibBus");
            _dossierLogs = Path.Combine(racine, "Logs");
            Directory.CreateDirectory(_dossierLogs);
        }

        public void Information(string message) => Ecrire("INFO", message, null);

        public void Erreur(string message, Exception exception = null) => Ecrire("ERREUR", message, exception);

        private void Ecrire(string niveau, string message, Exception exception)
        {
            var chemin = Path.Combine(_dossierLogs, DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log");
            var ligne = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {niveau} {message}";
            if (exception != null) ligne += Environment.NewLine + exception;
            lock (_verrou)
            {
                File.AppendAllText(chemin, ligne + Environment.NewLine, new UTF8Encoding(true));
            }
        }
    }
}
