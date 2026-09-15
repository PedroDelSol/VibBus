using System;
using System.Collections.Generic;

namespace VibBus.Core.Types
{
    public sealed class ParametresMonitoring
    {
        public CodeFonctionModbus CodeFonction { get; set; } = CodeFonctionModbus.LectureRegistresMaintien;

        public List<ushort> Adresses { get; set; } = new List<ushort>();

        public int PeriodeMillisecondes { get; set; } = 500;

        public int TailleHistoriqueParRegistre { get; set; } = 1000;

        public void Valider()
        {
            if (Adresses == null || Adresses.Count == 0)
            {
                throw new ArgumentException("Aucune adresse n'est sélectionnée pour le monitoring.");
            }

            if (PeriodeMillisecondes < 50)
            {
                throw new ArgumentOutOfRangeException(nameof(PeriodeMillisecondes), "La période minimale est de 50 ms.");
            }

            if (TailleHistoriqueParRegistre < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(TailleHistoriqueParRegistre));
            }
        }
    }
}
