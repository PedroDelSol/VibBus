# Contribuer à VibBus

Merci de conserver la philosophie du projet : lisibilité pour un automaticien,
comportement déterministe, communication séquentielle et sécurité en lecture seule.

## Environnement

- Windows ;
- Visual Studio 2022 ;
- .NET Framework 4.8 ;
- charge de travail « Développement Desktop .NET ».

## Règles essentielles

1. Ne jamais ajouter de fonction Modbus d'écriture.
2. Ne jamais exécuter plusieurs transactions Modbus en parallèle.
3. Conserver NModbus derrière `IClientModbusLecture`.
4. Maintenir les vues principales en XAML et compatibles avec le Designer WPF.
5. Ajouter ou adapter les ressources françaises et anglaises pour tout texte IHM.
6. Ajouter un test pour toute correction du moteur ou des conversions.
7. Documenter une décision structurante dans `docs/DECISIONS_TECHNIQUES.md`.

## Vérification avant proposition

```powershell
dotnet restore VibBus.sln --configfile NuGet.Config
dotnet build VibBus.sln --configuration Release --no-restore
dotnet test tests\VibBus.Tests\VibBus.Tests.csproj --configuration Release --no-build --no-restore
```

Les essais physiques doivent préciser le protocole, le modèle d'équipement, les
paramètres de liaison, le code fonction et la plage testée, sans publier de donnée
sensible de l'installation.
