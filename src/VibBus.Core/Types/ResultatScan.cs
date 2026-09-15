using System;
using System.Collections.Generic;

namespace VibBus.Core.Types
{
    public sealed class ResultatScan
    {
        public IReadOnlyList<RegistreModbus> Registres { get; set; }

        public EtatScanner EtatFinal { get; set; }

        public TimeSpan Duree { get; set; }

        public bool ArreteParUtilisateur { get; set; }

        public string MessageErreur { get; set; } = string.Empty;
    }
}
