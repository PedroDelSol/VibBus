using System.Windows.Controls;
using VibBus.App.ViewModels;
using VibBus.Core.Types;

namespace VibBus.App.Views
{
    public partial class ConnexionView : UserControl
    {
        public ConnexionView() { InitializeComponent(); }

        private void Tcp_Checked(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ConnexionViewModel vueModele) vueModele.ModeConnexion = ModeConnexion.Tcp;
        }

        private void Rtu_Checked(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ConnexionViewModel vueModele) vueModele.ModeConnexion = ModeConnexion.Rtu;
        }
    }
}
