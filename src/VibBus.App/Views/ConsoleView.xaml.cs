using System.Windows.Controls;
using System.Collections.Specialized;
using VibBus.App.ViewModels;
namespace VibBus.App.Views
{
    public partial class ConsoleView : UserControl
    {
        private ConsoleViewModel _vueModele;

        public ConsoleView()
        {
            InitializeComponent();
            // Les trames reçues pendant que l'onglet était masqué n'ont pas fait défiler la liste.
            Loaded += (_, __) => DefilerVersLaFin();
        }

        private void ConsoleView_DataContextChanged(object sender, System.Windows.DependencyPropertyChangedEventArgs e)
        {
            if (_vueModele != null) _vueModele.Trames.CollectionChanged -= Trames_CollectionChanged;
            _vueModele = e.NewValue as ConsoleViewModel;
            if (_vueModele != null) _vueModele.Trames.CollectionChanged += Trames_CollectionChanged;
        }

        private void Trames_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            DefilerVersLaFin();
        }

        private void DefilerVersLaFin()
        {
            if (_vueModele?.AutoScroll == true && ListeTrames.Items.Count > 0)
            {
                ListeTrames.ScrollIntoView(ListeTrames.Items[ListeTrames.Items.Count - 1]);
            }
        }
    }
}
