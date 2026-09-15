# Recette matérielle VibBus 1.0.0

Cette fiche est à exécuter sur des équipements physiques avant de créer le tag
Git `v1.0.0` et la release GitHub. Noter pour chaque essai le modèle, le firmware,
la date, l'opérateur et le résultat, sans enregistrer de secret d'installation.

## Préparation commune

- [ ] L'application démarre depuis le dossier portable sans droit administrateur.
- [ ] Aucun logiciel serveur ou simulateur Modbus n'est requis.
- [ ] La table Modbus connue de l'équipement est disponible pour contrôler les réponses.
- [ ] Un changement physique sûr peut être provoqué pour vérifier N / N-1.
- [ ] Les exports sont enregistrés dans un dossier utilisateur.

## Modbus TCP

- [ ] Connexion sur une IP, un port et un Unit ID valides.
- [ ] Message clair avec IP incorrecte, port fermé et Unit ID sans réponse.
- [ ] La connexion reste ouverte pendant plusieurs blocs.
- [ ] FC01, FC02, FC03 et FC04 retournent les valeurs attendues.
- [ ] Aucun autre code fonction n'est accessible dans l'IHM.
- [ ] La coupure réseau arrête le scan sans reconnexion automatique.
- [ ] Une reconnexion manuelle permet un nouveau scan.

## Modbus RTU

- [ ] Le port COM de l'adaptateur apparaît après actualisation.
- [ ] Connexion avec baudrate, bits, parité, stop bits et Slave ID corrects.
- [ ] Le Slave ID 0 n'est pas utilisable.
- [ ] FC01, FC02, FC03 et FC04 retournent les valeurs attendues.
- [ ] Mauvais baudrate, parité ou câblage produit un timeout compréhensible.
- [ ] Une trame CRC incorrecte est signalée comme erreur CRC si elle est observable.
- [ ] La déconnexion de l'adaptateur arrête proprement l'opération.

## Scanner

- [ ] Les adresses 0 et 65535 peuvent être saisies.
- [ ] L'adresse de fin est effectivement lue.
- [ ] Taille 1 localise précisément les adresses valides et invalides.
- [ ] Taille 125 fonctionne en FC03/FC04 sur une plage compatible.
- [ ] Une valeur valide égale à 0 n'est pas présentée comme invalide.
- [ ] Timeout et nombre de retries correspondent aux paramètres.
- [ ] Le délai inter-trame est respecté.
- [ ] Pause finit la requête en cours puis bloque la suivante.
- [ ] Reprise continue sans effacer les résultats.
- [ ] Stop garde les lignes déjà acquises.
- [ ] `Illegal Data Address` propose la subdivision et respecte « appliquer au reste ».
- [ ] Les zones contiguës correspondent à la cartographie.

## Comparaison, analyse et monitoring

- [ ] Deux scans compatibles alimentent N et N-1.
- [ ] Un changement physique apparaît avec son delta.
- [ ] Le filtre « uniquement modifiés » isole ce changement.
- [ ] INT/UINT, REAL/LREAL et swaps correspondent à des vecteurs constructeur connus.
- [ ] Les bits affichent Bit 0 comme LSB.
- [ ] Le monitoring suit plusieurs adresses dans l'ordre et conserve l'historique.
- [ ] Pause, reprise, stop et effacement de l'historique fonctionnent.

## Console, fichiers et langues

- [ ] Les lignes TX et RX sont visibles, horodatées et cohérentes.
- [ ] L'export de console s'ouvre dans un éditeur texte.
- [ ] Un projet sauvegardé puis rouvert restaure résultats, commentaires et affichage.
- [ ] L'ouverture du projet ne reconnecte pas l'équipement.
- [ ] CSV est lisible en UTF-8 avec séparateur `;`.
- [ ] XLSX contient filtres, en-tête figée et toutes les lignes.
- [ ] Le français et l'anglais sont utilisables, puis mémorisés au redémarrage.
- [ ] L'écran À propos montre logo, avatar, version, licence et liens cliquables.

## Résultat final

- [ ] Aucune anomalie bloquante restante.
- [ ] Les anomalies non bloquantes sont consignées dans le changelog.
- [ ] L'archive portable et son fichier SHA-256 sont régénérés.
- [ ] Le tag `v1.0.0` peut être créé.
