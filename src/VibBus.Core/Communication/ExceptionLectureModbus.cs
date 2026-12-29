using System;
using VibBus.Core.Types;

namespace VibBus.Core.Communication
{
    public sealed class ExceptionLectureModbus : Exception
    {
        public ExceptionLectureModbus(EtatLecture etatLecture, string message, bool connexionPerdue = false, Exception exceptionInterne = null, bool equipementOccupe = false)
            : base(message, exceptionInterne)
        {
            EtatLecture = etatLecture;
            ConnexionPerdue = connexionPerdue;
            EquipementOccupe = equipementOccupe;
        }

        public EtatLecture EtatLecture { get; }

        public bool ConnexionPerdue { get; }

        /// <summary>
        /// L'équipement a répondu par l'exception 06 : un nouvel essai n'a de sens qu'après une attente.
        /// </summary>
        public bool EquipementOccupe { get; }
    }
}
