# Changelog

Toutes les modifications notables de VibBus sont documentées ici. Le projet suit
[Semantic Versioning](https://semver.org/).

## [Non publié]

### Corrigé

- en Modbus TCP, une adresse sans réponse épuise ses retries puis le scan continue, au lieu d'être traitée comme une perte de connexion ;
- une réponse TCP arrivée après son timeout est écartée et n'est jamais attribuée à une autre adresse ;
- la console affiche chaque réponse TCP en une seule ligne et décode les exceptions ;
- après une perte de connexion, l'écran Connexion l'indique et permet de se reconnecter ;
- un équipement occupé (exception 06) ne fige plus le scan : les essais sont bornés et Stop reste actif ;
- une période de monitoring invalide n'empêche plus les démarrages suivants ;
- Pause et Stop restent disponibles pendant tout le monitoring ;
- la fenêtre principale et la demande de subdivision utilisent réellement le thème sombre ;
- la saisie d'un commentaire n'est plus perturbée par l'arrivée de résultats ou un changement de filtre ;
- les textes suivent la langue choisie dès le démarrage.

### Modifié

- le Scanner affiche les résultats par lots : l'interface reste disponible sur les grandes plages ;
- l'état de la connexion est visible depuis tous les onglets, et ses réglages sont verrouillés tant qu'elle est ouverte ;
- le Scanner regroupe commandes, progression et temps restant, traduit les états et explique une grille vide ;
- dans le Monitoring, l'historique présente le dernier relevé en premier ;
- dans l'Analyse, une recherche ouvre ses résultats et signale une liste tronquée ;
- la console distingue TX et RX par la couleur et masque les lignes sans contenu.

### Ajouté

- tests de communication à travers une vraie socket, avec un automate factice réservé aux tests.

## [1.0.0] - 2026-09-15

### Ajouté

- client Modbus TCP persistant et client Modbus RTU via NModbus 3.0.83 ;
- interface publique structurellement limitée aux lectures FC01 à FC04 ;
- scanner séquentiel avec timeout, retries, délai, pause, reprise et arrêt ;
- subdivision confirmée des blocs en erreur `Illegal Data Address` ;
- grille filtrable, zones contiguës et comparaison N / N-1 ;
- sélection dans le Scanner du format final UINT/INT, DINT/UDINT, REAL, LINT/ULINT, LREAL, HEX ou binaire, avec les quatre ordres d'octets ;
- analyse numérique 16/32/64 bits, IEEE-754, swaps et bits ;
- monitoring séquentiel et historique borné ;
- console TX/RX, calculatrice Modbus et CRC16 ;
- projets `.vibbus`, récents, CSV et XLSX ;
- thème sombre et ressources françaises/anglaises ;
- logo 8-bits, avatar local et écran À propos ;
- logo de marque dans l'en-tête et icône native multirésolution pour l'exécutable Windows ;
- tests unitaires et génération d'une archive portable avec checksum.

### Corrigé

- rendu sombre et contraste renforcé des listes déroulantes, indépendamment du thème Windows.
- activation immédiate de Pause et Stop pendant un scan, avec Reprendre disponible uniquement lorsque la pause est demandée.

### Validation restante

- recette de communication sur équipements Modbus TCP et RTU physiques.
