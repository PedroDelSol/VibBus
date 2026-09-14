using System.Windows;
using VibBus.App.ViewModels;

namespace VibBus.App.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }
    }
}
