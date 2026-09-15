using System;

namespace VibBus.Core.Types
{
    public sealed class ParametresScan
    {
        public CodeFonctionModbus CodeFonction { get; set; } = CodeFonctionModbus.LectureRegistresMaintien;

        public ushort AdresseDebut { get; set; }

        public ushort AdresseFin { get; set; } = 2000;

        public ushort TailleTrame { get; set; } = 1;

        public int TimeoutMillisecondes { get; set; } = 500;

        /// <summary>
        /// Nombre de nouvelles tentatives après la requête initiale.
        /// </summary>
        public int NombreRetries { get; set; } = 3;

        public int DelaiInterTrameMillisecondes { get; set; } = 50;

        public void Valider()
        {
            if (AdresseFin < AdresseDebut)
            {
                throw new ArgumentException("L'adresse de fin doit être supérieure ou égale à l'adresse de début.");
            }

            if (TailleTrame == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(TailleTrame), "La taille de trame doit être supérieure à zéro.");
            }

            if (TimeoutMillisecondes <= 0 || NombreRetries < 0 || DelaiInterTrameMillisecondes < 0)
            {
                throw new ArgumentOutOfRangeException("Les paramètres temporels du scan sont invalides.");
            }

            var tailleMaximale = CodeFonction == CodeFonctionModbus.LectureCoils ||
                                 CodeFonction == CodeFonctionModbus.LectureEntreesDiscretes
                ? 2000
                : 125;

            if (TailleTrame > tailleMaximale)
            {
                throw new ArgumentOutOfRangeException(nameof(TailleTrame), "La taille de trame dépasse la limite Modbus du code fonction sélectionné.");
            }
        }
    }
}
