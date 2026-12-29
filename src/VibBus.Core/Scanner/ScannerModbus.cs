using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VibBus.Core.Communication;
using VibBus.Core.Fonctions;
using VibBus.Core.Types;

namespace VibBus.Core.Scanner
{
    /// <summary>
    /// Moteur de scan séquentiel. Une seule requête Modbus peut être active.
    /// </summary>
    public sealed class ScannerModbus
    {
        private const int AttenteEquipementOccupeMillisecondes = 250;

        private readonly object _verrouPause = new object();
        private TaskCompletionSource<bool> _signalReprise;
        private volatile CancellationTokenSource _annulationAttente;
        private volatile bool _pauseDemandee;
        private volatile bool _arretDemande;
        private volatile bool _arretPourErreur;
        private int _executionActive;
        private bool? _choixSubdivisionGlobal;
        private string _messageErreur = string.Empty;
        private EtatScanner _etat = EtatScanner.Arret;

        public event EventHandler EtatModifie;

        public EtatScanner Etat => _etat;

        public bool EstEnCours => Volatile.Read(ref _executionActive) == 1;

        public bool PauseDemandee => _pauseDemandee;

        public bool ArretDemande => _arretDemande;

        public void MettreEnPause()
        {
            if (!EstEnCours || _arretDemande) return;
            lock (_verrouPause)
            {
                if (_pauseDemandee) return;
                _pauseDemandee = true;
                _signalReprise = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            SignalerEtatModifie();
        }

        public void Reprendre()
        {
            TaskCompletionSource<bool> signal;
            bool etaitEnPause;
            lock (_verrouPause)
            {
                etaitEnPause = _pauseDemandee || _signalReprise != null;
                _pauseDemandee = false;
                signal = _signalReprise;
                _signalReprise = null;
            }

            signal?.TrySetResult(true);
            if (etaitEnPause) SignalerEtatModifie();
        }

        public void DemanderArret()
        {
            if (!EstEnCours) return;
            _arretDemande = true;
            Reprendre();
            _annulationAttente?.Cancel();
            SignalerEtatModifie();
        }

        public async Task<ResultatScan> ExecuterAsync(
            IClientModbusLecture client,
            byte identifiantUnite,
            ParametresScan parametres,
            ContexteExecutionScan contexte = null,
            CancellationToken jetonAnnulation = default)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (parametres == null) throw new ArgumentNullException(nameof(parametres));
            parametres.Valider();
            contexte = contexte ?? new ContexteExecutionScan();
            var registres = InitialiserRegistres(parametres, contexte.RegistresPrecedents);
            var compteurs = new CompteursScan(registres.Count);

            if (Interlocked.CompareExchange(ref _executionActive, 1, 0) != 0)
            {
                throw new InvalidOperationException("Un scan est déjà en cours.");
            }

            _pauseDemandee = false;
            _arretDemande = false;
            _arretPourErreur = false;
            _choixSubdivisionGlobal = null;
            _messageErreur = string.Empty;
            var chronometre = Stopwatch.StartNew();
            SignalerEtatModifie();

            try
            {
                _annulationAttente = CancellationTokenSource.CreateLinkedTokenSource(jetonAnnulation);
                ChangerEtat(EtatScanner.Preparation, parametres.AdresseDebut, parametres, contexte, compteurs, chronometre);
                if (!client.EstConnecte)
                {
                    throw new ExceptionLectureModbus(EtatLecture.ErreurConnexion, "Le client Modbus n'est pas connecté.", true);
                }

                client.ConfigurerTimeout(parametres.TimeoutMillisecondes);
                var adresseCourante = (int)parametres.AdresseDebut;
                while (adresseCourante <= parametres.AdresseFin && !_arretDemande && !_arretPourErreur)
                {
                    jetonAnnulation.ThrowIfCancellationRequested();
                    await AttendreRepriseAsync(jetonAnnulation).ConfigureAwait(false);
                    if (_arretDemande) break;

                    var quantite = (ushort)Math.Min(parametres.TailleTrame, parametres.AdresseFin - adresseCourante + 1);
                    await TraiterBlocAsync(
                        client,
                        identifiantUnite,
                        parametres,
                        (ushort)adresseCourante,
                        quantite,
                        registres,
                        compteurs,
                        contexte,
                        chronometre,
                        jetonAnnulation).ConfigureAwait(false);

                    adresseCourante += quantite;
                }
            }
            catch (OperationCanceledException)
            {
                _arretDemande = true;
            }
            catch (ExceptionLectureModbus exception)
            {
                _arretPourErreur = true;
                _messageErreur = exception.Message;
            }
            catch (Exception exception)
            {
                _arretPourErreur = true;
                _messageErreur = exception.Message;
            }
            finally
            {
                chronometre.Stop();
                _annulationAttente?.Dispose();
                _annulationAttente = null;
                Reprendre();
                Interlocked.Exchange(ref _executionActive, 0);
                SignalerEtatModifie();
            }

            var etatFinal = _arretPourErreur
                ? (client.EstConnecte ? EtatScanner.Erreur : EtatScanner.Deconnecte)
                : (_arretDemande ? EtatScanner.Arret : EtatScanner.Termine);
            ChangerEtat(etatFinal, DerniereAdresseTraitee(registres), parametres, contexte, compteurs, chronometre);

            return new ResultatScan
            {
                Registres = registres.Values.OrderBy(registre => registre.Adresse).ToList(),
                EtatFinal = etatFinal,
                Duree = chronometre.Elapsed,
                ArreteParUtilisateur = _arretDemande,
                MessageErreur = _messageErreur
            };
        }

        private async Task TraiterBlocAsync(
            IClientModbusLecture client,
            byte identifiantUnite,
            ParametresScan parametres,
            ushort adresseDebut,
            ushort quantite,
            IDictionary<ushort, RegistreModbus> registres,
            CompteursScan compteurs,
            ContexteExecutionScan contexte,
            Stopwatch chronometre,
            CancellationToken jetonAnnulation)
        {
            if (_arretDemande || _arretPourErreur) return;
            await AttendreRepriseAsync(jetonAnnulation).ConfigureAwait(false);
            ChangerEtat(EtatScanner.Lecture, adresseDebut, parametres, contexte, compteurs, chronometre);

            try
            {
                var lecture = await LireAvecRetriesAsync(client, identifiantUnite, parametres, adresseDebut, quantite, jetonAnnulation).ConfigureAwait(false);
                ChangerEtat(EtatScanner.AnalyseReponse, adresseDebut, parametres, contexte, compteurs, chronometre);
                for (var index = 0; index < lecture.Valeurs.Length; index++)
                {
                    var adresse = (ushort)(adresseDebut + index);
                    MettreAJourRegistre(registres[adresse], lecture.Valeurs[index], lecture.TempsReponseMillisecondes, null, compteurs, contexte);
                }
            }
            catch (ExceptionLectureModbus exception) when (exception.EtatLecture == EtatLecture.IllegalDataAddress && quantite > 1)
            {
                var decision = await ObtenirDecisionSubdivisionAsync(parametres.CodeFonction, adresseDebut, quantite, contexte).ConfigureAwait(false);
                if (decision)
                {
                    var premiereQuantite = (ushort)(quantite / 2);
                    var secondeQuantite = (ushort)(quantite - premiereQuantite);
                    await TraiterBlocAsync(client, identifiantUnite, parametres, adresseDebut, premiereQuantite, registres, compteurs, contexte, chronometre, jetonAnnulation).ConfigureAwait(false);
                    await TraiterBlocAsync(client, identifiantUnite, parametres, (ushort)(adresseDebut + premiereQuantite), secondeQuantite, registres, compteurs, contexte, chronometre, jetonAnnulation).ConfigureAwait(false);
                    return;
                }

                MarquerBloc(registres, adresseDebut, quantite, exception, compteurs, contexte);
            }
            catch (ExceptionLectureModbus exception)
            {
                MarquerBloc(registres, adresseDebut, quantite, exception, compteurs, contexte);
                if (exception.ConnexionPerdue || exception.EtatLecture == EtatLecture.IllegalFunction)
                {
                    _arretPourErreur = true;
                    _messageErreur = exception.Message;
                }
            }

            if (!_arretDemande && !_arretPourErreur && parametres.DelaiInterTrameMillisecondes > 0)
            {
                ChangerEtat(EtatScanner.AttenteInterTrame, adresseDebut, parametres, contexte, compteurs, chronometre);
                try
                {
                    await Task.Delay(parametres.DelaiInterTrameMillisecondes, _annulationAttente.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (_arretDemande)
                {
                    // Le Stop interrompt uniquement l'attente entre deux transactions.
                }
            }

            ChangerEtat(EtatScanner.AdresseSuivante, adresseDebut, parametres, contexte, compteurs, chronometre);
        }

        private async Task<LectureBloc> LireAvecRetriesAsync(
            IClientModbusLecture client,
            byte identifiantUnite,
            ParametresScan parametres,
            ushort adresseDebut,
            ushort quantite,
            CancellationToken jetonAnnulation)
        {
            ExceptionLectureModbus derniereException = null;
            for (var tentative = 0; tentative <= parametres.NombreRetries; tentative++)
            {
                if (_arretDemande) throw new OperationCanceledException();
                await AttendreRepriseAsync(jetonAnnulation).ConfigureAwait(false);
                var chronometre = Stopwatch.StartNew();
                try
                {
                    ushort[] valeurs;
                    switch (parametres.CodeFonction)
                    {
                        case CodeFonctionModbus.LectureCoils:
                            valeurs = (await client.LireCoilsAsync(identifiantUnite, adresseDebut, quantite, CancellationToken.None).ConfigureAwait(false))
                                .Select(valeur => valeur ? (ushort)1 : (ushort)0).ToArray();
                            break;
                        case CodeFonctionModbus.LectureEntreesDiscretes:
                            valeurs = (await client.LireEntreesDiscretesAsync(identifiantUnite, adresseDebut, quantite, CancellationToken.None).ConfigureAwait(false))
                                .Select(valeur => valeur ? (ushort)1 : (ushort)0).ToArray();
                            break;
                        case CodeFonctionModbus.LectureRegistresMaintien:
                            valeurs = await client.LireRegistresMaintienAsync(identifiantUnite, adresseDebut, quantite, CancellationToken.None).ConfigureAwait(false);
                            break;
                        case CodeFonctionModbus.LectureRegistresEntree:
                            valeurs = await client.LireRegistresEntreeAsync(identifiantUnite, adresseDebut, quantite, CancellationToken.None).ConfigureAwait(false);
                            break;
                        default:
                            throw new ExceptionLectureModbus(EtatLecture.IllegalFunction, "Code fonction Modbus non autorisé.");
                    }

                    if (valeurs == null || valeurs.Length != quantite)
                    {
                        throw new ExceptionLectureModbus(
                            EtatLecture.ErreurProtocole,
                            $"Réponse Modbus incohérente : {valeurs?.Length ?? 0} valeur(s) reçue(s) pour {quantite} demandée(s).");
                    }

                    chronometre.Stop();
                    return new LectureBloc(valeurs, chronometre.ElapsedMilliseconds);
                }
                catch (ExceptionLectureModbus exception)
                {
                    chronometre.Stop();
                    derniereException = exception;
                    var erreurRetentable = exception.EtatLecture == EtatLecture.Timeout ||
                                           exception.EtatLecture == EtatLecture.ErreurCrc ||
                                           exception.EtatLecture == EtatLecture.ErreurProtocole;
                    if (!erreurRetentable || exception.ConnexionPerdue || tentative >= parametres.NombreRetries)
                    {
                        throw;
                    }
                }

                if (derniereException.EquipementOccupe)
                {
                    // Un Stop annule cette attente et termine le scan.
                    await Task.Delay(AttenteEquipementOccupeMillisecondes, _annulationAttente.Token).ConfigureAwait(false);
                }
            }

            throw derniereException ?? new ExceptionLectureModbus(EtatLecture.ErreurProtocole, "La lecture Modbus a échoué.");
        }

        private async Task<bool> ObtenirDecisionSubdivisionAsync(
            CodeFonctionModbus codeFonction,
            ushort adresseDebut,
            ushort quantite,
            ContexteExecutionScan contexte)
        {
            if (_choixSubdivisionGlobal.HasValue) return _choixSubdivisionGlobal.Value;
            if (contexte.DemanderSubdivisionAsync == null) return false;

            var decision = await contexte.DemanderSubdivisionAsync(new DemandeSubdivision
            {
                CodeFonction = codeFonction,
                AdresseDebut = adresseDebut,
                Quantite = quantite
            }).ConfigureAwait(false) ?? DecisionSubdivision.Non();

            if (decision.AppliquerAuResteDuScan)
            {
                _choixSubdivisionGlobal = decision.Subdiviser;
            }

            return decision.Subdiviser;
        }

        private async Task AttendreRepriseAsync(CancellationToken jetonAnnulation)
        {
            Task attente = null;
            lock (_verrouPause)
            {
                if (_pauseDemandee)
                {
                    attente = _signalReprise?.Task;
                }
            }

            if (attente == null) return;
            _etat = EtatScanner.Pause;
            SignalerEtatModifie();
            using (jetonAnnulation.Register(() => _signalReprise?.TrySetCanceled()))
            {
                await attente.ConfigureAwait(false);
            }
        }

        private static SortedDictionary<ushort, RegistreModbus> InitialiserRegistres(
            ParametresScan parametres,
            IReadOnlyDictionary<ushort, RegistreModbus> precedents)
        {
            var registres = new SortedDictionary<ushort, RegistreModbus>();
            for (var adresse = (int)parametres.AdresseDebut; adresse <= parametres.AdresseFin; adresse++)
            {
                RegistreModbus precedent = null;
                precedents?.TryGetValue((ushort)adresse, out precedent);
                registres[(ushort)adresse] = new RegistreModbus
                {
                    Adresse = (ushort)adresse,
                    Reference = ConversionAdresseModbus.VersReference(parametres.CodeFonction, (ushort)adresse),
                    CodeFonction = parametres.CodeFonction,
                    ValeurPrecedente = precedent?.ValeurActuelle,
                    Commentaire = precedent?.Commentaire ?? string.Empty
                };
            }

            return registres;
        }

        private static void MettreAJourRegistre(
            RegistreModbus registre,
            ushort valeur,
            long tempsReponse,
            string erreur,
            CompteursScan compteurs,
            ContexteExecutionScan contexte)
        {
            if (registre.EtatLecture == EtatLecture.NonLu) compteurs.NombreTraite++;
            registre.ValeurActuelle = valeur;
            registre.EtatLecture = valeur == 0 ? EtatLecture.ValideZero : EtatLecture.ValideNonZero;
            registre.TempsReponseMillisecondes = tempsReponse;
            registre.Horodatage = DateTime.Now;
            registre.MessageErreur = erreur ?? string.Empty;
            compteurs.NombreValides++;
            if (valeur != 0) compteurs.NombreNonZero++;
            contexte.ResultatMisAJour?.Invoke(registre);
        }

        private static void MarquerBloc(
            IDictionary<ushort, RegistreModbus> registres,
            ushort adresseDebut,
            ushort quantite,
            ExceptionLectureModbus exception,
            CompteursScan compteurs,
            ContexteExecutionScan contexte)
        {
            for (var index = 0; index < quantite; index++)
            {
                var registre = registres[(ushort)(adresseDebut + index)];
                if (registre.EtatLecture == EtatLecture.NonLu) compteurs.NombreTraite++;
                registre.EtatLecture = exception.EtatLecture;
                registre.MessageErreur = exception.Message;
                registre.Horodatage = DateTime.Now;
                if (exception.EtatLecture == EtatLecture.IllegalDataAddress || exception.EtatLecture == EtatLecture.IllegalFunction)
                {
                    compteurs.NombreInvalides++;
                }
                else
                {
                    compteurs.NombreErreurs++;
                }

                contexte.ResultatMisAJour?.Invoke(registre);
            }
        }

        private void ChangerEtat(
            EtatScanner etat,
            ushort adresseCourante,
            ParametresScan parametres,
            ContexteExecutionScan contexte,
            CompteursScan compteurs,
            Stopwatch chronometre)
        {
            _etat = etat;
            SignalerEtatModifie();
            var restant = compteurs.NombreTotal - compteurs.NombreTraite;
            TimeSpan? estimation = null;
            if (compteurs.NombreTraite > 0 && restant > 0)
            {
                estimation = TimeSpan.FromTicks(chronometre.Elapsed.Ticks * restant / compteurs.NombreTraite);
            }

            contexte.Progression?.Report(new ProgressionScan
            {
                Etat = etat,
                AdresseCourante = adresseCourante,
                AdresseDebut = parametres.AdresseDebut,
                AdresseFin = parametres.AdresseFin,
                NombreTraite = compteurs.NombreTraite,
                NombreTotal = compteurs.NombreTotal,
                NombreValides = compteurs.NombreValides,
                NombreNonZero = compteurs.NombreNonZero,
                NombreInvalides = compteurs.NombreInvalides,
                NombreErreurs = compteurs.NombreErreurs,
                TempsEcoule = chronometre.Elapsed,
                TempsRestantEstime = estimation
            });
        }

        private void SignalerEtatModifie()
        {
            try
            {
                EtatModifie?.Invoke(this, EventArgs.Empty);
            }
            catch
            {
                // Une vue ne doit jamais pouvoir interrompre le moteur de scan.
            }
        }

        private static ushort DerniereAdresseTraitee(SortedDictionary<ushort, RegistreModbus> registres)
        {
            var derniere = registres.Values.LastOrDefault(registre => registre.EtatLecture != EtatLecture.NonLu);
            return derniere?.Adresse ?? registres.Keys.First();
        }

        private sealed class LectureBloc
        {
            public LectureBloc(ushort[] valeurs, long tempsReponseMillisecondes)
            {
                Valeurs = valeurs ?? Array.Empty<ushort>();
                TempsReponseMillisecondes = tempsReponseMillisecondes;
            }

            public ushort[] Valeurs { get; }

            public long TempsReponseMillisecondes { get; }
        }

        private sealed class CompteursScan
        {
            public CompteursScan(int nombreTotal) { NombreTotal = nombreTotal; }
            public int NombreTotal { get; }
            public int NombreTraite { get; set; }
            public int NombreValides { get; set; }
            public int NombreNonZero { get; set; }
            public int NombreInvalides { get; set; }
            public int NombreErreurs { get; set; }
        }
    }
}
