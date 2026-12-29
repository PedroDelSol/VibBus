using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace VibBus.Tests.Communication
{
    internal enum ComportementAutomate
    {
        Repondre,
        Ignorer,
        RepondreEnRetard,
        RepondreParFragments,
        RepondreOccupe,
        FermerConnexion
    }

    /// <summary>
    /// Automate Modbus TCP minimal, réservé aux tests et absent de l'application.
    /// Chaque registre lu vaut son adresse + 1000.
    /// </summary>
    internal sealed class AutomateTcpFactice : IDisposable
    {
        public const int RetardMillisecondes = 300;

        private readonly TcpListener _ecoute = new TcpListener(IPAddress.Loopback, 0);
        private readonly Func<ushort, int, ComportementAutomate> _comportement;
        private readonly Dictionary<ushort, int> _requetesParAdresse = new Dictionary<ushort, int>();
        private readonly object _verrou = new object();
        private volatile bool _arrete;

        /// <param name="comportement">Reçoit l'adresse demandée et le numéro de la tentative, à partir de 1.</param>
        public AutomateTcpFactice(Func<ushort, int, ComportementAutomate> comportement)
        {
            _comportement = comportement;
            _ecoute.Start();
            Port = ((IPEndPoint)_ecoute.LocalEndpoint).Port;
            new Thread(Servir) { IsBackground = true }.Start();
        }

        public int Port { get; }

        public int NombreRequetes(ushort adresse)
        {
            lock (_verrou) return _requetesParAdresse.TryGetValue(adresse, out var nombre) ? nombre : 0;
        }

        public void Dispose()
        {
            _arrete = true;
            _ecoute.Stop();
        }

        private void Servir()
        {
            while (!_arrete)
            {
                try
                {
                    using (var client = _ecoute.AcceptTcpClient())
                    {
                        client.NoDelay = true;
                        ServirClient(client.GetStream());
                    }
                }
                catch (Exception exception) when (exception is SocketException || exception is IOException ||
                                                  exception is ObjectDisposedException || exception is InvalidOperationException)
                {
                    // Fermeture normale du client ou de l'automate.
                }
            }
        }

        private void ServirClient(NetworkStream flux)
        {
            var requete = new byte[12];
            while (LireExactement(flux, requete))
            {
                var adresse = (ushort)((requete[8] << 8) | requete[9]);
                var quantite = (requete[10] << 8) | requete[11];
                int tentative;
                lock (_verrou)
                {
                    _requetesParAdresse.TryGetValue(adresse, out tentative);
                    _requetesParAdresse[adresse] = ++tentative;
                }

                switch (_comportement(adresse, tentative))
                {
                    case ComportementAutomate.Ignorer:
                        break;
                    case ComportementAutomate.FermerConnexion:
                        return;
                    case ComportementAutomate.RepondreEnRetard:
                        Thread.Sleep(RetardMillisecondes);
                        Envoyer(flux, Reponse(requete, adresse, quantite));
                        break;
                    case ComportementAutomate.RepondreParFragments:
                        foreach (var octet in Reponse(requete, adresse, quantite))
                        {
                            flux.WriteByte(octet);
                            Thread.Sleep(2);
                        }
                        break;
                    case ComportementAutomate.RepondreOccupe:
                        Envoyer(flux, Trame(requete, new byte[] { (byte)(requete[7] | 0x80), 6 }));
                        break;
                    default:
                        Envoyer(flux, Reponse(requete, adresse, quantite));
                        break;
                }
            }
        }

        private static bool LireExactement(Stream flux, byte[] tampon)
        {
            var total = 0;
            while (total < tampon.Length)
            {
                var nombreLu = flux.Read(tampon, total, tampon.Length - total);
                if (nombreLu == 0) return false;
                total += nombreLu;
            }

            return true;
        }

        private static void Envoyer(Stream flux, byte[] trame) => flux.Write(trame, 0, trame.Length);

        private static byte[] Reponse(byte[] requete, ushort adresse, int quantite)
        {
            var pdu = new byte[2 + (quantite * 2)];
            pdu[0] = requete[7];
            pdu[1] = (byte)(quantite * 2);
            for (var index = 0; index < quantite; index++)
            {
                var valeur = adresse + index + 1000;
                pdu[2 + (index * 2)] = (byte)(valeur >> 8);
                pdu[3 + (index * 2)] = (byte)valeur;
            }

            return Trame(requete, pdu);
        }

        private static byte[] Trame(byte[] requete, byte[] pdu)
        {
            var trame = new byte[7 + pdu.Length];
            Buffer.BlockCopy(requete, 0, trame, 0, 4);
            trame[4] = (byte)((pdu.Length + 1) >> 8);
            trame[5] = (byte)(pdu.Length + 1);
            trame[6] = requete[6];
            Buffer.BlockCopy(pdu, 0, trame, 7, pdu.Length);
            return trame;
        }
    }
}
