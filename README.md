# VibBus

**Le sniffeur qu'il te faut**

VibBus est un outil Windows de découverte, de diagnostic et d'analyse Modbus destiné aux automaticiens et techniciens de maintenance.

> VibBus est strictement en lecture seule. Son interface de communication n'expose que les lectures FC01, FC02, FC03 et FC04.

## Environnement de développement

- Visual Studio 2022
- C#
- .NET Framework 4.8
- WPF
- Architecture MVVM simple

Ouvrir `VibBus.sln` dans Visual Studio 2022, puis sélectionner `VibBus.App` comme projet de démarrage.

## État du projet

Le squelette initial contient l'application WPF, le cœur métier indépendant de l'interface et le projet de tests. Les fonctions Modbus seront ajoutées progressivement conformément au cahier des charges V1.0.

## Licence prévue

GPL-3.0-or-later.
