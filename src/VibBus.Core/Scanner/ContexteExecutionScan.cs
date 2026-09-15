using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VibBus.Core.Types;

namespace VibBus.Core.Scanner
{
    public sealed class ContexteExecutionScan
    {
        public IReadOnlyDictionary<ushort, RegistreModbus> RegistresPrecedents { get; set; }

        public Func<DemandeSubdivision, Task<DecisionSubdivision>> DemanderSubdivisionAsync { get; set; }

        public IProgress<ProgressionScan> Progression { get; set; }

        public Action<RegistreModbus> ResultatMisAJour { get; set; }
    }
}
