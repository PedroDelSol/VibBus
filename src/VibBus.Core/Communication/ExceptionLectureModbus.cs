using System;
using VibBus.Core.Types;

namespace VibBus.Core.Communication
{
    public sealed class ExceptionLectureModbus : Exception
    {
        public ExceptionLectureModbus(EtatLecture etatLecture, string message, bool connexionPerdue = false, Exception exceptionInterne = null)
            : base(message, exceptionInterne)
        {
            EtatLecture = etatLecture;
            ConnexionPerdue = connexionPerdue;
        }

        public EtatLecture EtatLecture { get; }

        public bool ConnexionPerdue { get; }
    }
}
