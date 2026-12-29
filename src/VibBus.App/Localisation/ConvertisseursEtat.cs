using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using VibBus.Core.Types;

namespace VibBus.App.Localisation
{
    /// <summary>
    /// Traduit une valeur d'énumération avec la ressource « Type_Valeur ».
    /// </summary>
    public sealed class ConvertisseurTexteEtat : IValueConverter
    {
        public static string Traduire(object valeur)
        {
            if (valeur == null) return string.Empty;
            return valeur is Enum
                ? RessourcesTextes.Obtenir(valeur.GetType().Name + "_" + valeur)
                : valeur.ToString();
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => Traduire(value);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
    }

    /// <summary>
    /// Associe un état de lecture ou un type de zone à une couleur du thème.
    /// </summary>
    public sealed class ConvertisseurPinceauEtat : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Application.Current?.TryFindResource(ObtenirCle(value)) ?? DependencyProperty.UnsetValue;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;

        private static string ObtenirCle(object valeur)
        {
            switch (valeur)
            {
                case EtatLecture.ValideNonZero:
                case TypeZoneContigue.Valide:
                    return "Accent";
                case EtatLecture.IllegalDataAddress:
                case EtatLecture.IllegalFunction:
                case TypeZoneContigue.Invalide:
                    return "Invalide";
                case EtatLecture.Timeout:
                    return "Avertissement";
                case EtatLecture.ErreurCrc:
                case EtatLecture.ErreurConnexion:
                case EtatLecture.ErreurProtocole:
                case TypeZoneContigue.Erreur:
                    return "Erreur";
                default:
                    return "TexteSecondaire";
            }
        }
    }
}
