using System.Windows;
using VibBus.App.Localisation;
using VibBus.Core.Types;

namespace VibBus.App.Views
{
    public partial class FenetreSubdivision : Window
    {
        public FenetreSubdivision(DemandeSubdivision demande)
        {
            InitializeComponent();
            Message.Text = string.Format(
                RessourcesTextes.Obtenir("QuestionSubdivisionAvecPlage"),
                demande.AdresseDebut,
                demande.AdresseDebut + demande.Quantite - 1);
        }

        public DecisionSubdivision Decision { get; private set; } = DecisionSubdivision.Non();

        private void Accepter_Click(object sender, RoutedEventArgs e)
        {
            Decision = DecisionSubdivision.Oui(AppliquerAuReste.IsChecked == true);
            DialogResult = true;
        }

        private void Refuser_Click(object sender, RoutedEventArgs e)
        {
            Decision = DecisionSubdivision.Non(AppliquerAuReste.IsChecked == true);
            DialogResult = false;
        }
    }
}
