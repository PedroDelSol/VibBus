namespace VibBus.Core.Types
{
    public sealed class DecisionSubdivision
    {
        public bool Subdiviser { get; set; }

        public bool AppliquerAuResteDuScan { get; set; }

        public static DecisionSubdivision Oui(bool appliquerAuReste = false)
        {
            return new DecisionSubdivision { Subdiviser = true, AppliquerAuResteDuScan = appliquerAuReste };
        }

        public static DecisionSubdivision Non(bool appliquerAuReste = false)
        {
            return new DecisionSubdivision { Subdiviser = false, AppliquerAuResteDuScan = appliquerAuReste };
        }
    }
}
