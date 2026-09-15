using System.Windows;
using VibBus.App.Views;
using VibBus.Core.Types;

namespace VibBus.App.Services
{
    public sealed class ServiceDialogueWpf : IServiceDialogue
    {
        public DecisionSubdivision DemanderSubdivision(DemandeSubdivision demande)
        {
            var fenetre = new FenetreSubdivision(demande)
            {
                Owner = Application.Current?.MainWindow
            };
            fenetre.ShowDialog();
            return fenetre.Decision;
        }

        public void AfficherErreur(string titre, string message)
        {
            MessageBox.Show(message, titre, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public void AfficherInformation(string titre, string message)
        {
            MessageBox.Show(message, titre, MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
