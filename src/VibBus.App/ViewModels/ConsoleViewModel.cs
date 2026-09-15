using System;
using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.Win32;
using VibBus.App.Services;
using VibBus.Core.Export;
using VibBus.Core.Types;

namespace VibBus.App.ViewModels
{
    public sealed class ConsoleViewModel : ViewModelBase
    {
        private readonly SessionVibBus _session;
        private bool _affichageEnPause;
        private bool _autoScroll = true;

        public ConsoleViewModel(SessionVibBus session)
        {
            _session = session;
            Trames = new ObservableCollection<TrameModbus>();
            EffacerCommande = new CommandeDelegate(Effacer);
            BasculerPauseCommande = new CommandeDelegate(() => AffichageEnPause = !AffichageEnPause);
            ExporterCommande = new CommandeDelegate(Exporter, () => Trames.Count > 0);
            _session.JournalTrames.TrameAjoutee += Journal_TrameAjoutee;
        }

        public ObservableCollection<TrameModbus> Trames { get; }
        public CommandeDelegate EffacerCommande { get; }
        public CommandeDelegate BasculerPauseCommande { get; }
        public CommandeDelegate ExporterCommande { get; }

        public bool AffichageEnPause
        {
            get => _affichageEnPause;
            set
            {
                if (!Definir(ref _affichageEnPause, value) || value) return;
                SynchroniserDepuisJournal();
            }
        }

        public bool AutoScroll
        {
            get => _autoScroll;
            set => Definir(ref _autoScroll, value);
        }

        public long NombreTx => _session.JournalTrames.NombreTx;
        public long NombreRx => _session.JournalTrames.NombreRx;
        public long NombreErreurs => _session.JournalTrames.NombreErreurs;

        private void Journal_TrameAjoutee(object sender, TrameModbus trame)
        {
            if (AffichageEnPause) return;
            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                while (Trames.Count >= _session.JournalTrames.CapaciteMaximale) Trames.RemoveAt(0);
                Trames.Add(trame);
                NotifierChangement(nameof(NombreTx));
                NotifierChangement(nameof(NombreRx));
                NotifierChangement(nameof(NombreErreurs));
                ExporterCommande.Actualiser();
            }));
        }

        private void Effacer()
        {
            _session.JournalTrames.Effacer();
            Trames.Clear();
            NotifierChangement(nameof(NombreTx));
            NotifierChangement(nameof(NombreRx));
            NotifierChangement(nameof(NombreErreurs));
            ExporterCommande.Actualiser();
        }

        private void SynchroniserDepuisJournal()
        {
            Trames.Clear();
            foreach (var trame in _session.JournalTrames.ObtenirInstantane()) Trames.Add(trame);
            NotifierChangement(nameof(NombreTx));
            NotifierChangement(nameof(NombreRx));
            NotifierChangement(nameof(NombreErreurs));
            ExporterCommande.Actualiser();
        }

        private void Exporter()
        {
            var dialogue = new SaveFileDialog
            {
                Title = "Exporter la console",
                Filter = "Journal texte (*.log)|*.log|Fichier texte (*.txt)|*.txt",
                DefaultExt = ".log"
            };
            if (dialogue.ShowDialog() == true)
            {
                new ServiceExportJournal().Exporter(dialogue.FileName, _session.JournalTrames.ObtenirInstantane());
            }
        }
    }
}
