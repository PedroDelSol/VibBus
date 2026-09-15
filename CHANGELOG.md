# Changelog

Toutes les modifications notables de VibBus sont documentées ici. Le projet suit
[Semantic Versioning](https://semver.org/).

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
