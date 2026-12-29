using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using VibBus.Core.Types;

namespace VibBus.Core.Journalisation
{
    /// <summary>
    /// Journal TX/RX borné. Les entrées les plus anciennes sont supprimées
    /// lorsque la capacité est atteinte afin de protéger la mémoire.
    /// </summary>
    public sealed class JournalTrames
    {
        private readonly object _verrou = new object();
        private readonly Queue<TrameModbus> _entrees = new Queue<TrameModbus>();
        private readonly Stopwatch _chronometreReponse = new Stopwatch();

        public JournalTrames(int capaciteMaximale = 5000)
        {
            if (capaciteMaximale < 100)
            {
                throw new ArgumentOutOfRangeException(nameof(capaciteMaximale));
            }

            CapaciteMaximale = capaciteMaximale;
        }

        public event EventHandler<TrameModbus> TrameAjoutee;

        public int CapaciteMaximale { get; }

        public long NombreTx { get; private set; }

        public long NombreRx { get; private set; }

        public long NombreErreurs { get; private set; }

        public IReadOnlyList<TrameModbus> ObtenirInstantane()
        {
            lock (_verrou)
            {
                return _entrees.ToArray();
            }
        }

        public void Ajouter(DirectionTrame direction, byte[] octets, bool tcp, bool reponsePerimee = false)
        {
            var trame = new TrameModbus
            {
                Horodatage = DateTime.Now,
                Direction = direction,
                Octets = octets == null ? Array.Empty<byte>() : (byte[])octets.Clone(),
                Decodage = Decoder(direction, octets, tcp) + (reponsePerimee ? " | Réponse tardive ignorée" : string.Empty)
            };

            lock (_verrou)
            {
                if (direction == DirectionTrame.Tx)
                {
                    NombreTx++;
                    _chronometreReponse.Restart();
                }
                else if (direction == DirectionTrame.Rx)
                {
                    NombreRx++;
                    if (_chronometreReponse.IsRunning && !reponsePerimee)
                    {
                        _chronometreReponse.Stop();
                        trame.TempsReponseMillisecondes = _chronometreReponse.Elapsed.TotalMilliseconds;
                    }
                }

                AjouterSousVerrou(trame);
            }

            TrameAjoutee?.Invoke(this, trame);
        }

        public void AjouterErreur(string message)
        {
            var trame = new TrameModbus
            {
                Horodatage = DateTime.Now,
                Direction = DirectionTrame.Erreur,
                Erreur = message ?? string.Empty,
                Decodage = message ?? string.Empty
            };

            lock (_verrou)
            {
                NombreErreurs++;
                AjouterSousVerrou(trame);
            }

            TrameAjoutee?.Invoke(this, trame);
        }

        public void Effacer()
        {
            lock (_verrou)
            {
                _entrees.Clear();
                NombreTx = 0;
                NombreRx = 0;
                NombreErreurs = 0;
            }
        }

        private void AjouterSousVerrou(TrameModbus trame)
        {
            while (_entrees.Count >= CapaciteMaximale)
            {
                _entrees.Dequeue();
            }

            _entrees.Enqueue(trame);
        }

        private static string Decoder(DirectionTrame direction, byte[] octets, bool tcp)
        {
            if (octets == null || octets.Length == 0)
            {
                return string.Empty;
            }

            var indexUnite = tcp ? 6 : 0;
            var indexFonction = tcp ? 7 : 1;
            if (octets.Length <= indexFonction)
            {
                return "Trame partielle";
            }

            var texte = $"Unité : {octets[indexUnite]} | FC : {octets[indexFonction]:X2}";
            var indexAdresse = indexFonction + 1;
            if (direction == DirectionTrame.Rx)
            {
                if ((octets[indexFonction] & 0x80) != 0 && octets.Length > indexAdresse)
                {
                    texte += $" | Exception : {octets[indexAdresse]:X2}";
                }

                return texte;
            }

            if (octets.Length >= indexAdresse + 4 && (octets[indexFonction] >= 1 && octets[indexFonction] <= 4))
            {
                var adresse = (octets[indexAdresse] << 8) | octets[indexAdresse + 1];
                var quantite = (octets[indexAdresse + 2] << 8) | octets[indexAdresse + 3];
                texte += $" | Adresse : {adresse} | Quantité : {quantite}";
            }

            return texte;
        }
    }
}
