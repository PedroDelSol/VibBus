using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using VibBus.Core.Journalisation;

namespace VibBus.App
{
    public partial class App : Application
    {
        private readonly JournalApplication _journal;

        public App()
        {
            try { _journal = new JournalApplication(); } catch { }
            DispatcherUnhandledException += GererExceptionInterface;
            AppDomain.CurrentDomain.UnhandledException += GererExceptionDomaine;
            TaskScheduler.UnobservedTaskException += GererExceptionTache;
        }

        private void GererExceptionInterface(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            try { _journal?.Erreur("Exception interface non interceptée", e.Exception); } catch { }
            MessageBox.Show(
                "VibBus a intercepté une erreur inattendue. L'opération a été arrêtée et le détail a été écrit dans les logs.\n\n" + e.Exception.Message,
                "VibBus",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }

        private void GererExceptionDomaine(object sender, UnhandledExceptionEventArgs e)
        {
            try { _journal?.Erreur("Exception système non interceptée", e.ExceptionObject as Exception); } catch { }
        }

        private void GererExceptionTache(object sender, UnobservedTaskExceptionEventArgs e)
        {
            try { _journal?.Erreur("Exception de tâche non observée", e.Exception); } catch { }
            e.SetObserved();
        }
    }
}
