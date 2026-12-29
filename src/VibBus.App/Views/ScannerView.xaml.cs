using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using VibBus.App.ViewModels;
using VibBus.Core.Types;

namespace VibBus.App.Views
{
    public partial class ScannerView : UserControl
    {
        private bool _applicationConfiguration;
        private ScannerViewModel _vueModeleAbonne;

        public ScannerView()
        {
            InitializeComponent();
            Loaded += ScannerView_Loaded;
            DataContextChanged += ScannerView_DataContextChanged;
        }

        private void ScannerView_Loaded(object sender, RoutedEventArgs e)
        {
            AppliquerConfigurationColonnes();
            MemoriserConfigurationColonnes();
        }

        private void ScannerView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_vueModeleAbonne != null) _vueModeleAbonne.PropertyChanged -= VueModele_PropertyChanged;
            _vueModeleAbonne = e.NewValue as ScannerViewModel;
            if (_vueModeleAbonne != null) _vueModeleAbonne.PropertyChanged += VueModele_PropertyChanged;
            AppliquerConfigurationColonnes();
        }

        private void VueModele_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(ScannerViewModel.ColonnesVisibles) &&
                e.PropertyName != nameof(ScannerViewModel.OrdreColonnes)) return;
            Dispatcher.BeginInvoke(new Action(AppliquerConfigurationColonnes), DispatcherPriority.Loaded);
        }

        private void GrilleResultats_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
        {
            // L'édition n'est réellement close qu'après cet événement.
            Dispatcher.BeginInvoke(
                new Action(() => (DataContext as ScannerViewModel)?.TerminerEdition()),
                DispatcherPriority.Background);
        }

        private void GrilleResultats_IsKeyboardFocusWithinChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // Quitter la grille valide le commentaire saisi, sans quoi les filtres resteraient bloqués.
            if (!(bool)e.NewValue) GrilleResultats.CommitEdit(DataGridEditingUnit.Row, true);
        }

        private void Colonne_Changee(object sender, RoutedEventArgs e)
        {
            if (_applicationConfiguration || !(sender is MenuItem element)) return;
            var colonne = ObtenirColonne(element.Tag as string);
            if (colonne == null) return;
            colonne.Visibility = element.IsChecked ? Visibility.Visible : Visibility.Collapsed;
            MemoriserConfigurationColonnes();
        }

        private void GrilleResultats_ColumnReordered(object sender, DataGridColumnEventArgs e)
        {
            if (_applicationConfiguration) return;
            Dispatcher.BeginInvoke(new Action(MemoriserConfigurationColonnes), DispatcherPriority.Loaded);
        }

        private void AppliquerConfigurationColonnes()
        {
            if (!(DataContext is ScannerViewModel vueModele) || GrilleResultats == null) return;
            var colonnes = ObtenirColonnes().ToList();
            if (colonnes.Any(item => item.Value == null)) return;

            _applicationConfiguration = true;
            try
            {
                var visibles = vueModele.ColonnesVisibles;
                if (visibles != null && visibles.Count > 0)
                {
                    foreach (var colonne in colonnes)
                    {
                        colonne.Value.Visibility = visibles.Contains(colonne.Key)
                            ? Visibility.Visible
                            : Visibility.Collapsed;
                    }
                }

                var ordre = vueModele.OrdreColonnes;
                if (ordre != null && ordre.Count > 0)
                {
                    var index = 0;
                    foreach (var cle in ordre)
                    {
                        var colonne = colonnes.FirstOrDefault(item => item.Key == cle).Value;
                        if (colonne != null) colonne.DisplayIndex = index++;
                    }
                }

                MenuNMoins1.IsChecked = ColonneNMoins1.Visibility == Visibility.Visible;
                MenuDelta.IsChecked = ColonneDelta.Visibility == Visibility.Visible;
                MenuVariation.IsChecked = ColonneVariation.Visibility == Visibility.Visible;
                MenuHex.IsChecked = ColonneHex.Visibility == Visibility.Visible;
                MenuInt16.IsChecked = ColonneInt16.Visibility == Visibility.Visible;
                MenuValeurAffichee.IsChecked = ColonneValeurAffichee.Visibility == Visibility.Visible;
                MenuTemps.IsChecked = ColonneTemps.Visibility == Visibility.Visible;
            }
            finally
            {
                _applicationConfiguration = false;
            }
        }

        private void MemoriserConfigurationColonnes()
        {
            if (_applicationConfiguration || !(DataContext is ScannerViewModel vueModele) || GrilleResultats == null) return;
            var colonnes = ObtenirColonnes().Where(item => item.Value != null).ToList();
            vueModele.MemoriserColonnes(
                colonnes.Where(item => item.Value.Visibility == Visibility.Visible).Select(item => item.Key),
                colonnes.OrderBy(item => item.Value.DisplayIndex).Select(item => item.Key));
        }

        private DataGridColumn ObtenirColonne(string cle)
        {
            return ObtenirColonnes().FirstOrDefault(item => item.Key == cle).Value;
        }

        private IEnumerable<KeyValuePair<string, DataGridColumn>> ObtenirColonnes()
        {
            yield return Paire("Adresse", ColonneAdresse);
            yield return Paire("Reference", ColonneReference);
            yield return Paire("Etat", ColonneEtat);
            yield return Paire("ValeurN", ColonneValeurN);
            yield return Paire("ValeurAffichee", ColonneValeurAffichee);
            yield return Paire("NMoins1", ColonneNMoins1);
            yield return Paire("Delta", ColonneDelta);
            yield return Paire("Variation", ColonneVariation);
            yield return Paire("Hex", ColonneHex);
            yield return Paire("Int16", ColonneInt16);
            yield return Paire("UInt16", ColonneUInt16);
            yield return Paire("Commentaire", ColonneCommentaire);
            yield return Paire("Temps", ColonneTemps);
        }

        private static KeyValuePair<string, DataGridColumn> Paire(string cle, DataGridColumn colonne)
        {
            return new KeyValuePair<string, DataGridColumn>(cle, colonne);
        }

        private void ListeZones_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!(DataContext is ScannerViewModel vueModele) || !(ListeZones.SelectedItem is ZoneContigue zone)) return;
            var registre = vueModele.ResultatsVue.Cast<object>().OfType<RegistreModbus>().FirstOrDefault(item => item.Adresse == zone.AdresseDebut);
            if (registre == null) return;
            vueModele.RegistreSelectionne = registre;
            GrilleResultats.ScrollIntoView(registre);
            GrilleResultats.Focus();
        }

        private void GrilleResultats_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (GrilleResultats.SelectedItem == null) return;
            if (Window.GetWindow(this) is MainWindow fenetre) fenetre.OuvrirAnalyse();
        }
    }
}
