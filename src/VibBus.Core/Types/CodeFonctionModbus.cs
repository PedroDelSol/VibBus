namespace VibBus.Core.Types
{
    /// <summary>
    /// Codes fonction Modbus de lecture autorisés par VibBus.
    /// </summary>
    public enum CodeFonctionModbus : byte
    {
        LectureCoils = 1,
        LectureEntreesDiscretes = 2,
        LectureRegistresMaintien = 3,
        LectureRegistresEntree = 4
    }
}
