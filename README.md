<p align="center">
  <img src="src/VibBus.App/Resources/LogoVibBus.png" alt="VibBus" width="360">
</p>

# VibBus 1.0.0

**Le sniffeur qu'il te faut.**

VibBus est une application Windows portable de découverte, diagnostic et analyse
Modbus conçue pour les automaticiens et techniciens de maintenance. Elle aide à
cartographier un équipement dont la table d'échange est inconnue, comparer deux
acquisitions et interpréter les données sans jamais modifier l'équipement.

> **Sécurité : VibBus est strictement en lecture seule.** Sa couche de
> communication publique n'expose que FC01, FC02, FC03 et FC04. Aucun appel
> d'écriture Modbus n'est disponible dans l'interface ou le cœur métier.

## Télécharger

1. Télécharger [VibBus-1.0.0-win-net48-portable.zip](https://github.com/PedroDelSol/VibBus/raw/main/dist/VibBus-1.0.0-win-net48-portable.zip).
2. Extraire tout le dossier.
3. Lancer `VibBus.exe`, en gardant les DLL à côté.

Windows avec .NET Framework 4.8 est nécessaire. L'exécutable n'est pas signé :
Windows peut afficher un avertissement au premier lancement. Cette version reste à
valider sur des équipements réels, voir [la recette](docs/RECETTE_MATERIELLE.md).

## Fonctionnalités V1.0

- Modbus TCP persistant et Modbus RTU ;
- FC01 Coils, FC02 Discrete Inputs, FC03 Holding Registers et FC04 Input Registers ;
- scan séquentiel de `0` à `65535`, borne de fin incluse ;
- taille de trame réglable, timeout, retries et délai inter-trame ;
- pause, reprise et arrêt propre ;
- identification explicite des zéros valides, timeouts et exceptions Modbus ;
- subdivision locale d'un bloc sur `Illegal Data Address` après confirmation ;
- détection et navigation par zones contiguës ;
- filtres d'état, numériques, texte, valeurs non nulles et valeurs modifiées ;
- comparaison N / N-1, delta et variation ;
- format final sélectionnable directement dans le Scanner, avec permutations d'octets et de mots ;
- analyse INT/UINT 16, 32 et 64 bits, REAL/LREAL, bits et quatre ordres d'octets ;
- recherches manuelles de valeurs 32/64 bits, REAL et compteurs possibles ;
- monitoring séquentiel avec historique borné ;
- console TX/RX bornée avec décodage et export ;
- calculatrice de bases, CRC16 Modbus et références d'adresses ;
- projets JSON `.vibbus`, projets récents, exports CSV UTF-8 et XLSX ;
- interface sombre français/anglais ;
- raccourcis `Ctrl+N`, `Ctrl+O`, `Ctrl+S`, `Ctrl+E`, `F5` et `Esc`.

## Prérequis

- Windows avec .NET Framework 4.8 ;
- Visual Studio 2022 pour développer ;
- un équipement Modbus TCP ou RTU pour la recette de communication réelle.

Aucun simulateur Modbus n'est embarqué dans VibBus.

## Ouvrir dans Visual Studio 2022

1. Ouvrir `VibBus.sln`.
2. Définir `VibBus.App` comme projet de démarrage.
3. Choisir la configuration `Debug` ou `Release`.
4. Générer puis lancer la solution.

En ligne de commande :

```powershell
dotnet restore VibBus.sln --configfile NuGet.Config
dotnet build VibBus.sln --configuration Release --no-restore
dotnet test tests\VibBus.Tests\VibBus.Tests.csproj --configuration Release --no-build --no-restore
```

## Utilisation Modbus TCP

1. Dans **Connexion**, sélectionner Modbus TCP.
2. Saisir l'adresse IP, le port (502 par défaut) et le Unit ID.
3. Cliquer **Connecter**.
4. Dans **Scanner**, choisir un seul code fonction, la plage et la taille de trame.
5. Cliquer **Démarrer**.

La socket reste ouverte entre les requêtes. En cas de perte de connexion, le scan
s'arrête et aucune reconnexion automatique n'est tentée.

## Utilisation Modbus RTU

1. Dans **Connexion**, sélectionner Modbus RTU.
2. Choisir le port COM, baudrate, bits de données, parité, bits d'arrêt et Slave ID.
3. Cliquer **Connecter**, puis configurer et démarrer le scan.

Le Slave ID RTU doit être compris entre 1 et 255. Pour un équipement inconnu,
commencer avec une taille de trame de `1` afin d'isoler chaque adresse.

## Comparaison N / N-1

Deux scans compatibles conservent les valeurs successives : l'ancien N devient
N-1 et la nouvelle lecture devient N. VibBus calcule le delta et, lorsque c'est
possible, la variation en pourcentage. La comparaison est réinitialisée si la
cible, le protocole, le code fonction ou la plage change. Une comparaison sauvegardée
est restaurée avec le projet `.vibbus`.

## Ordre des octets

Dans le Scanner, la zone **Format final** permet d'afficher directement :

- UINT/INT 16 bits ;
- UDINT/DINT/REAL 32 bits ;
- ULINT/LINT/LREAL 64 bits ;
- HEX et binaire 16 bits.

Chaque ligne prend son adresse comme premier mot N. Les formats 32 bits assemblent
N et N+1 ; les formats 64 bits assemblent N à N+3. La valeur reste vide lorsqu'un
mot nécessaire est absent ou invalide. Le format et l'ordre sélectionnés sont
conservés dans le projet `.vibbus`.

Le Scanner et l'analyseur proposent :

- Normal ;
- Byte Swap ;
- Word Swap ;
- Byte + Word Swap.

La bonne interprétation dépend de la convention du constructeur. VibBus affiche
les possibilités sans prétendre identifier automatiquement la donnée métier.
Sur 16 bits, Word Swap n'a pas d'effet ; Byte Swap inverse les deux octets du WORD.

## Fichiers et stockage local

- projets : emplacement choisi par l'utilisateur, extension `.vibbus` ;
- préférences et projets récents : `%LOCALAPPDATA%\VibBus\Config` ;
- journaux applicatifs : `%LOCALAPPDATA%\VibBus\Logs` ;
- aucune authentification ni aucun secret n'est sauvegardé ;
- ouvrir un projet ne reconnecte jamais automatiquement l'équipement.

## Distribution portable

Exécuter :

```powershell
powershell -ExecutionPolicy Bypass -File scripts\Publier.ps1
```

Le script produit un dossier portable, une archive ZIP et son SHA-256 sous
`artifacts`. Aucun installateur ni droit administrateur n'est nécessaire. Le
dossier complet doit être conservé avec `VibBus.exe` et ses DLL.

## Validation

Les conversions, le CRC, les adresses, la restriction lecture seule, le scanner,
le monitoring, la persistance et les exports sont couverts par les tests automatisés.
La procédure [docs/RECETTE_MATERIELLE.md](docs/RECETTE_MATERIELLE.md) décrit la
recette TCP/RTU à réaliser sur des équipements physiques avant la publication finale.

## Licence et auteur

Copyright © Pierre Vibert. VibBus est distribué sous
[GPL-3.0-or-later](LICENSE). Les mentions des dépendances sont disponibles dans
[Licenses/THIRD-PARTY-NOTICES.md](Licenses/THIRD-PARTY-NOTICES.md).

- Auteur : Pierre Vibert
- Profil : https://github.com/PedroDelSol
- Dépôt prévu : https://github.com/PedroDelSol/VibBus

---

## English summary

VibBus is a portable, read-only Windows Modbus discovery and diagnostic tool for
automation professionals. It supports persistent Modbus TCP, Modbus RTU, FC01–04,
sequential scanning, N/N-1 comparison, monitoring, endian analysis, TX/RX logging,
CSV/XLSX export and `.vibbus` project files. The UI can be switched to English
from the **Langue / Language** menu.
