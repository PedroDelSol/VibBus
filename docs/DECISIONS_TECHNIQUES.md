# Décisions techniques — VibBus 1.0.0

## Plateforme

La solution cible volontairement `net48` et WPF afin de respecter le cahier des
charges et de rester éditable dans le Designer de Visual Studio 2022. La livraison
est un dossier portable, le mono-fichier n'étant pas natif et fiable avec ce socle.

## Lecture seule structurelle

`IClientModbusLecture` n'expose que la connexion, la déconnexion, le timeout et
quatre méthodes de lecture. Les types concrets NModbus sont internes au Core.
L'interface, le scanner et le monitoring ne peuvent donc pas appeler FC05, FC06,
FC15, FC16, FC22 ou FC23.

## Communication séquentielle

Le scanner et le monitoring attendent chaque réponse avant la requête suivante.
Aucun pipeline et aucun parallélisme protocolaire ne sont utilisés, y compris en
TCP. Les retries sont gérés par VibBus, ceux de NModbus étant désactivés, afin de
conserver un comportement déterministe et testable.

Un timeout TCP n'est pas une perte de connexion : la socket reste ouverte et la
requête suivante est envoyée. Les trames reçues sont donc reconstituées en entier et
associées à leur requête par l'identifiant de transaction ; les réponses tardives
sont journalisées puis écartées. Une exception 06 (équipement occupé) consomme un
retry après une attente de 250 ms.

## Arrêt et pause

Une requête déjà partie est laissée terminer. Pause bloque la suivante en gardant
la connexion ; Stop annule seulement les attentes et empêche le lancement de la
transaction suivante. `Thread.Abort` n'est jamais utilisé.

## Dépendances

- NModbus / NModbus.Serial 3.0.83 : communication TCP et RTU ;
- Newtonsoft.Json 13.0.3 : format projet JSON lisible ;
- ClosedXML 0.105.1 : export XLSX sans dépendance à Microsoft Excel ;
- MSTest : tests automatisés.

Ces dépendances sont compatibles avec .NET Framework 4.8. Les versions sont fixées
dans les projets et leurs licences sont recensées dans `Licenses`.

## Stockage

Les projets restent à l'emplacement choisi. Seules les préférences, la liste des
projets récents et les logs applicatifs sont écrits sous `%LOCALAPPDATA%\VibBus`.
Un projet ouvert ne déclenche jamais de connexion automatique.

## Tests sans matériel

Les tests utilisent des clients de lecture factices injectés derrière l'interface.
Ils vérifient la logique VibBus sans intégrer de simulateur dans l'application.
Le client TCP est aussi testé sur une socket locale, face à un automate factice qui
n'existe que dans le projet de tests.
La conformité électrique, série et réseau reste couverte par la recette physique.
