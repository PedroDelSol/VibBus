using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace VibBus.App.Views
{
    public partial class AProposView : UserControl
    {
        public AProposView()
        {
            InitializeComponent();
        }

        private void Lien_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
    }
}
