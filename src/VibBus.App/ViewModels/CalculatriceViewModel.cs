using System;
using System.Globalization;
using System.Linq;
using VibBus.Core.Fonctions;
using VibBus.Core.Types;

namespace VibBus.App.ViewModels
{
    public sealed class CalculatriceViewModel : ViewModelBase
    {
        private string _valeurDecimale = "0";
        private string _valeurHexadecimale = "0000";
        private string _valeurBinaire = "0";
        private string _mot1 = "0000";
        private string _mot2 = "0000";
        private string _mot3 = "0000";
        private string _mot4 = "0000";
        private OrdreOctets _ordre = OrdreOctets.Normal;
        private string _resultatsNumeriques = string.Empty;
        private string _trameCrc = "01 03 00 00 00 0A";
        private string _crc = string.Empty;
        private ushort _adresseBrute;
        private CodeFonctionModbus _codeFonction = CodeFonctionModbus.LectureRegistresMaintien;
        private string _referenceModbus = "40001";
        private string _erreur = string.Empty;

        public CalculatriceViewModel()
        {
            Ordres = (OrdreOctets[])Enum.GetValues(typeof(OrdreOctets));
            CodesFonction = (CodeFonctionModbus[])Enum.GetValues(typeof(CodeFonctionModbus));
            ConvertirBasesCommande = new CommandeDelegate(ConvertirBases);
            AnalyserMotsCommande = new CommandeDelegate(AnalyserMots);
            CalculerCrcCommande = new CommandeDelegate(CalculerCrc);
            AdresseVersReferenceCommande = new CommandeDelegate(AdresseVersReference);
            ReferenceVersAdresseCommande = new CommandeDelegate(ReferenceVersAdresse);
            ConvertirBases();
            AnalyserMots();
            CalculerCrc();
        }

        public OrdreOctets[] Ordres { get; }
        public CodeFonctionModbus[] CodesFonction { get; }
        public CommandeDelegate ConvertirBasesCommande { get; }
        public CommandeDelegate AnalyserMotsCommande { get; }
        public CommandeDelegate CalculerCrcCommande { get; }
        public CommandeDelegate AdresseVersReferenceCommande { get; }
        public CommandeDelegate ReferenceVersAdresseCommande { get; }

        public string ValeurDecimale { get => _valeurDecimale; set => Definir(ref _valeurDecimale, value); }
        public string ValeurHexadecimale { get => _valeurHexadecimale; private set => Definir(ref _valeurHexadecimale, value); }
        public string ValeurBinaire { get => _valeurBinaire; private set => Definir(ref _valeurBinaire, value); }
        public string Mot1 { get => _mot1; set => Definir(ref _mot1, value); }
        public string Mot2 { get => _mot2; set => Definir(ref _mot2, value); }
        public string Mot3 { get => _mot3; set => Definir(ref _mot3, value); }
        public string Mot4 { get => _mot4; set => Definir(ref _mot4, value); }
        public OrdreOctets Ordre { get => _ordre; set => Definir(ref _ordre, value); }
        public string ResultatsNumeriques { get => _resultatsNumeriques; private set => Definir(ref _resultatsNumeriques, value); }
        public string TrameCrc { get => _trameCrc; set => Definir(ref _trameCrc, value); }
        public string Crc { get => _crc; private set => Definir(ref _crc, value); }
        public ushort AdresseBrute { get => _adresseBrute; set => Definir(ref _adresseBrute, value); }
        public CodeFonctionModbus CodeFonction { get => _codeFonction; set => Definir(ref _codeFonction, value); }
        public string ReferenceModbus { get => _referenceModbus; set => Definir(ref _referenceModbus, value); }
        public string Erreur { get => _erreur; private set => Definir(ref _erreur, value); }

        private void ConvertirBases()
        {
            ExecuterSecurise(() =>
            {
                var valeur = long.Parse(ValeurDecimale, NumberStyles.Integer, CultureInfo.InvariantCulture);
                ValeurHexadecimale = valeur.ToString("X", CultureInfo.InvariantCulture);
                ValeurBinaire = Convert.ToString(valeur, 2);
            });
        }

        private void AnalyserMots()
        {
            ExecuterSecurise(() =>
            {
                var mots = new[] { LireMot(Mot1), LireMot(Mot2), LireMot(Mot3), LireMot(Mot4) };
                var real = ConversionNumerique.VersReal(mots[0], mots[1], Ordre);
                var lreal = ConversionNumerique.VersLReal(mots[0], mots[1], mots[2], mots[3], Ordre);
                ResultatsNumeriques =
                    $"UINT16 : {mots[0]}{Environment.NewLine}" +
                    $"INT16  : {ConversionNumerique.VersInt16(mots[0])}{Environment.NewLine}" +
                    $"UINT32 : {ConversionNumerique.VersUInt32(mots[0], mots[1], Ordre)}{Environment.NewLine}" +
                    $"INT32  : {ConversionNumerique.VersInt32(mots[0], mots[1], Ordre)}{Environment.NewLine}" +
                    $"REAL   : {Formater(real)}{Environment.NewLine}" +
                    $"UINT64 : {ConversionNumerique.VersUInt64(mots[0], mots[1], mots[2], mots[3], Ordre)}{Environment.NewLine}" +
                    $"INT64  : {ConversionNumerique.VersInt64(mots[0], mots[1], mots[2], mots[3], Ordre)}{Environment.NewLine}" +
                    $"LREAL  : {Formater(lreal)}";
            });
        }

        private void CalculerCrc()
        {
            ExecuterSecurise(() =>
            {
                var octets = TrameCrc.Split(new[] { ' ', '-', ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(texte => byte.Parse(texte.Replace("0x", string.Empty), NumberStyles.HexNumber, CultureInfo.InvariantCulture))
                    .ToArray();
                var resultat = CalculCrc16.CalculerOctets(octets);
                Crc = $"{resultat[0]:X2} {resultat[1]:X2}";
            });
        }

        private void AdresseVersReference()
        {
            ExecuterSecurise(() => ReferenceModbus = ConversionAdresseModbus.VersReference(CodeFonction, AdresseBrute));
        }

        private void ReferenceVersAdresse()
        {
            ExecuterSecurise(() =>
            {
                var resultat = ConversionAdresseModbus.DepuisReference(ReferenceModbus);
                AdresseBrute = resultat.Adresse;
                CodeFonction = resultat.CodeFonction;
            });
        }

        private void ExecuterSecurise(Action action)
        {
            try
            {
                Erreur = string.Empty;
                action();
            }
            catch (Exception exception)
            {
                Erreur = exception.Message;
            }
        }

        private static ushort LireMot(string texte)
        {
            texte = (texte ?? string.Empty).Trim();
            if (texte.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) texte = texte.Substring(2);
            return ushort.Parse(texte, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        private static string Formater(double valeur)
        {
            if (double.IsNaN(valeur)) return "NaN";
            if (double.IsPositiveInfinity(valeur)) return "+Infinity";
            if (double.IsNegativeInfinity(valeur)) return "-Infinity";
            return valeur.ToString("G12", CultureInfo.InvariantCulture);
        }
    }
}
