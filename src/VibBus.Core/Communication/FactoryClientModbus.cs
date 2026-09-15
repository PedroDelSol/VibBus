using VibBus.Core.Communication.NModbus;
using VibBus.Core.Journalisation;
using VibBus.Core.Types;

namespace VibBus.Core.Communication
{
    public static class FactoryClientModbus
    {
        public static IClientModbusLecture CreerTcp(ConfigurationTcp configuration, JournalTrames journal)
        {
            return new ClientModbusTcpNModbus(configuration, journal);
        }

        public static IClientModbusLecture CreerRtu(ConfigurationRtu configuration, JournalTrames journal)
        {
            return new ClientModbusRtuNModbus(configuration, journal);
        }
    }
}
