using VibBus.Core.Types;

namespace VibBus.App.ViewModels
{
    public sealed class OptionCodeFonction
    {
        public OptionCodeFonction(CodeFonctionModbus code, string libelle)
        {
            Code = code;
            Libelle = libelle;
        }

        public CodeFonctionModbus Code { get; }

        public string Libelle { get; }
    }
}
