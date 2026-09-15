using System;
using System.Collections.Generic;

namespace VibBus.Core.Types
{
    public sealed class ProjetVibBus
    {
        public string VersionFormat { get; set; } = "1.0";

        public DateTime EnregistreLe { get; set; } = DateTime.Now;

        public ModeConnexion ModeConnexion { get; set; }

        public ConfigurationTcp ConfigurationTcp { get; set; } = new ConfigurationTcp();

        public ConfigurationRtu ConfigurationRtu { get; set; } = new ConfigurationRtu();

        public ParametresScan ParametresScan { get; set; } = new ParametresScan();

        public List<RegistreModbus> Resultats { get; set; } = new List<RegistreModbus>();

        public ConfigurationAffichage Affichage { get; set; } = new ConfigurationAffichage();

        public List<ushort> AdressesMonitoring { get; set; } = new List<ushort>();

        public int PeriodeMonitoringMillisecondes { get; set; } = 500;
    }
}
