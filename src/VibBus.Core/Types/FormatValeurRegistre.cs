namespace VibBus.Core.Types
{
    /// <summary>
    /// Format utilisé pour présenter une valeur issue d'un ou plusieurs registres.
    /// Les noms correspondent aux types IEC 61131-3 et à leurs équivalents .NET.
    /// </summary>
    public enum FormatValeurRegistre
    {
        UInt16,
        Int16,
        UInt32,
        Int32,
        Real,
        UInt64,
        Int64,
        LReal,
        Hexadecimal,
        Binaire
    }
}
