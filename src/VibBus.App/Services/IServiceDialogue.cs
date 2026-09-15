using VibBus.Core.Types;

namespace VibBus.App.Services
{
    public interface IServiceDialogue
    {
        DecisionSubdivision DemanderSubdivision(DemandeSubdivision demande);

        void AfficherErreur(string titre, string message);

        void AfficherInformation(string titre, string message);
    }
}
