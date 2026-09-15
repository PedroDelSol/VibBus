using System.Windows;
using VibBus.App.ViewModels;

namespace VibBus.App.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vueModele;

        public MainWindow()
        {
            InitializeComponent();
            _vueModele = new MainViewModel();
            DataContext = _vueModele;
            Closed += (_, __) => _vueModele.Dispose();
        }

        public void OuvrirAnalyse()
        {
            OngletsPrincipaux.SelectedIndex = 2;
        }

        private void ProjetRecent_Click(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is System.Windows.Controls.MenuItem element && element.DataContext is string chemin)
            {
                _vueModele.OuvrirRecentCommande.Execute(chemin);
                e.Handled = true;
            }
        }
    }
}
