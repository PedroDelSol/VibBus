using System.Collections.Generic;

namespace VibBus.Core.Types
{
    public sealed class ResultatAnalyseNumerique
    {
        public ushort ValeurBrute { get; set; }

        public string Hexadecimal { get; set; } = string.Empty;

        public string Binaire { get; set; } = string.Empty;

        public short Int16 { get; set; }

        public ushort UInt16 { get; set; }

        public IReadOnlyList<bool> Bits { get; set; }
    }
}
