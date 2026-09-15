# État de validation VibBus 1.0.0

Ce document sépare les contrôles reproductibles sans équipement des points qui
nécessitent une recette physique. Il évite de déclarer une communication terrain
validée avant les essais réels.

## Validé sans matériel

- solution Visual Studio 2022, WPF et .NET Framework 4.8 ;
- compilation Release sans avertissement ;
- lancement prolongé de l'exécutable Release sans exception ;
- interface publique limitée aux lectures FC01, FC02, FC03 et FC04 ;
- scanner séquentiel, borne finale incluse, tailles maximales et réponse incohérente ;
- timeout, retries, pause, reprise, stop, subdivision et états de lecture ;
- distinction zéro valide / adresse invalide ;
- zones contiguës, N / N-1, delta et variation ;
- monitoring séquentiel, pause, reprise, stop et historique borné ;
- conversions 16/32/64 bits, REAL/LREAL, swaps, bits, adresses et CRC16 ;
- affichage interprété dans le Scanner avec assemblage N+1/N+3 et choix de swap ;
- console bornée et export de journal ;
- projets `.vibbus`, absence de reconnexion automatique, CSV et XLSX ;
- ressources françaises et anglaises ;
- dossier portable, licences, archive ZIP et checksum SHA-256.

## À valider sur équipements physiques

Un premier essai sur un équipement Modbus TCP a été signalé comme fonctionnel le
15 septembre 2026. La recette détaillée et reproductible ci-dessous reste à consigner.

- connexion persistante Modbus TCP ;
- connexion Modbus RTU avec adaptateur RS-485 réel ;
- lectures FC01, FC02, FC03 et FC04 selon plusieurs constructeurs ;
- comportement terrain des timeouts et exceptions Modbus ;
- détection d'une perte réseau, d'un débranchement série et d'une erreur CRC ;
- exactitude des délais observés sur les équipements ;
- résultat de N / N-1 après une modification physique ;
- ouverture des liens de l'écran À propos et capture d'écran finale du README.

La procédure détaillée est dans `docs/RECETTE_MATERIELLE.md`.
