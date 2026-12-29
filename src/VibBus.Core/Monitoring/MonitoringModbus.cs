using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VibBus.Core.Communication;
using VibBus.Core.Types;

namespace VibBus.Core.Monitoring
{
    /// <summary>
    /// Surveillance séquentielle d'une liste explicite d'adresses.
    /// </summary>
    public sealed class MonitoringModbus
    {
        private readonly object _verrou = new object();
        private readonly Dictionary<ushort, Queue<AcquisitionMonitoring>> _historique =
            new Dictionary<ushort, Queue<AcquisitionMonitoring>>();
        private CancellationTokenSource _annulationAttente;
        private volatile bool _pauseDemandee;
        private volatile bool _stopDemande;
        private int _executionActive;

        public bool EstEnCours => Volatile.Read(ref _executionActive) == 1;

        public bool EstEnPause => _pauseDemandee;

        public void MettreEnPause()
        {
            if (EstEnCours) _pauseDemandee = true;
        }

        public void Reprendre()
        {
            _pauseDemandee = false;
        }

        public void DemanderArret()
        {
            _stopDemande = true;
            _pauseDemandee = false;
            _annulationAttente?.Cancel();
        }

        public IReadOnlyList<AcquisitionMonitoring> ObtenirHistorique(ushort adresse)
        {
            lock (_verrou)
            {
                return _historique.TryGetValue(adresse, out var valeurs)
                    ? valeurs.ToArray()
                    : Array.Empty<AcquisitionMonitoring>();
            }
        }

        public void EffacerHistorique()
        {
            lock (_verrou) _historique.Clear();
        }

        public async Task ExecuterAsync(
            IClientModbusLecture client,
            byte identifiantUnite,
            ParametresMonitoring parametres,
            IProgress<AcquisitionMonitoring> progression = null,
            CancellationToken jetonAnnulation = default)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (parametres == null) throw new ArgumentNullException(nameof(parametres));
            if (!client.EstConnecte) throw new InvalidOperationException("Le client Modbus n'est pas connecté.");
            parametres.Valider();
            if (Interlocked.CompareExchange(ref _executionActive, 1, 0) != 0) throw new InvalidOperationException("Le monitoring est déjà actif.");

            _stopDemande = false;
            _pauseDemandee = false;
            _annulationAttente = CancellationTokenSource.CreateLinkedTokenSource(jetonAnnulation);

            try
            {
                var adresses = parametres.Adresses.Distinct().OrderBy(adresse => adresse).ToArray();
                while (!_stopDemande && !jetonAnnulation.IsCancellationRequested)
                {
                    await AttendreRepriseAsync(jetonAnnulation).ConfigureAwait(false);

                    foreach (var adresse in adresses)
                    {
                        await AttendreRepriseAsync(jetonAnnulation).ConfigureAwait(false);
                        if (_stopDemande || jetonAnnulation.IsCancellationRequested) break;
                        var acquisition = await LireAdresseAsync(client, identifiantUnite, parametres.CodeFonction, adresse).ConfigureAwait(false);
                        Ajouter(acquisition, parametres.TailleHistoriqueParRegistre);
                        progression?.Report(acquisition);
                        if (acquisition.Etat == EtatLecture.ErreurConnexion) return;
                    }

                    if (!_stopDemande)
                    {
                        try
                        {
                            await Task.Delay(parametres.PeriodeMillisecondes, _annulationAttente.Token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (_stopDemande)
                        {
                            break;
                        }
                    }
                }
            }
            finally
            {
                _annulationAttente.Dispose();
                _annulationAttente = null;
                Interlocked.Exchange(ref _executionActive, 0);
            }
        }

        private async Task AttendreRepriseAsync(CancellationToken jetonAnnulation)
        {
            while (_pauseDemandee && !_stopDemande)
            {
                await Task.Delay(50, jetonAnnulation).ConfigureAwait(false);
            }
        }

        private async Task<AcquisitionMonitoring> LireAdresseAsync(
            IClientModbusLecture client,
            byte identifiantUnite,
            CodeFonctionModbus codeFonction,
            ushort adresse)
        {
            try
            {
                ushort valeur;
                switch (codeFonction)
                {
                    case CodeFonctionModbus.LectureCoils:
                        valeur = (await client.LireCoilsAsync(identifiantUnite, adresse, 1, CancellationToken.None).ConfigureAwait(false))[0] ? (ushort)1 : (ushort)0;
                        break;
                    case CodeFonctionModbus.LectureEntreesDiscretes:
                        valeur = (await client.LireEntreesDiscretesAsync(identifiantUnite, adresse, 1, CancellationToken.None).ConfigureAwait(false))[0] ? (ushort)1 : (ushort)0;
                        break;
                    case CodeFonctionModbus.LectureRegistresMaintien:
                        valeur = (await client.LireRegistresMaintienAsync(identifiantUnite, adresse, 1, CancellationToken.None).ConfigureAwait(false))[0];
                        break;
                    case CodeFonctionModbus.LectureRegistresEntree:
                        valeur = (await client.LireRegistresEntreeAsync(identifiantUnite, adresse, 1, CancellationToken.None).ConfigureAwait(false))[0];
                        break;
                    default:
                        throw new ExceptionLectureModbus(EtatLecture.IllegalFunction, "Code fonction non pris en charge.");
                }

                return new AcquisitionMonitoring
                {
                    Adresse = adresse,
                    Valeur = valeur,
                    ValeurPrecedente = DerniereValeur(adresse),
                    Horodatage = DateTime.Now,
                    Etat = valeur == 0 ? EtatLecture.ValideZero : EtatLecture.ValideNonZero
                };
            }
            catch (ExceptionLectureModbus exception)
            {
                return new AcquisitionMonitoring
                {
                    Adresse = adresse,
                    ValeurPrecedente = DerniereValeur(adresse),
                    Horodatage = DateTime.Now,
                    Etat = exception.EtatLecture,
                    MessageErreur = exception.Message
                };
            }
            catch (Exception exception)
            {
                return new AcquisitionMonitoring
                {
                    Adresse = adresse,
                    ValeurPrecedente = DerniereValeur(adresse),
                    Horodatage = DateTime.Now,
                    Etat = EtatLecture.ErreurProtocole,
                    MessageErreur = exception.Message
                };
            }
        }

        private ushort? DerniereValeur(ushort adresse)
        {
            lock (_verrou)
            {
                return _historique.TryGetValue(adresse, out var valeurs) && valeurs.Count > 0
                    ? valeurs.Last().Valeur
                    : null;
            }
        }

        private void Ajouter(AcquisitionMonitoring acquisition, int tailleMaximale)
        {
            lock (_verrou)
            {
                if (!_historique.TryGetValue(acquisition.Adresse, out var valeurs))
                {
                    valeurs = new Queue<AcquisitionMonitoring>();
                    _historique.Add(acquisition.Adresse, valeurs);
                }

                while (valeurs.Count >= tailleMaximale) valeurs.Dequeue();
                valeurs.Enqueue(acquisition);
            }
        }
    }
}
