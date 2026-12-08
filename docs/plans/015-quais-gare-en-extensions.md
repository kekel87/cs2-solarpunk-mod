---
status: ready
created: 2026-12-08
updated: 2026-12-08
---

# Plan 015 : quais fret des gares voyageurs en extensions

## Ce que tu verras en jeu

- Sur une gare voyageurs, l'amélioration **« Quai fret »** pose une **voie et un arrêt cargo collés à l'arrière de la
  gare**, avec son icône, au lieu d'une gare de marchandises entière.
- Une ligne de train cargo s'arrête à ce quai, et la gare échange des marchandises par le rail.
- L'ancien **« Quai déchets »** des gares voyageurs disparaît (défaut de Claude, ci-dessous).

## Objectif

Lot A4 de la feuille de route 014 (choix de Michaël du 08/12 : refaire en extensions). Remplacer la V1 du plan 008
(clone complet du terminal vanilla, icône vide, chiffres de dépôt de déchets hérités de Tigon) par le même
`Rail/RailQuayBuilder.Build` que le quai du hub (plan 012) et l'embranchement (plan 013).

## Défauts de Claude (à contester au débrief)

1. **Quai déchets des gares retiré.** Depuis le plan 014, les déchets vont seulement du hub à l'usine à
   embranchement (`Waste/GarbageOneWaySystem`) : un quai déchets de gare serait un relais en plus, source
   d'allers-retours. Les quais déchets déjà posés deviennent des objets manquants.
2. **Nouveau nom de prefab** `SolarpunkFreightQuay{L}x{P}` (une taille par taille de lot, comme l'embranchement) :
   les anciens « Quai fret » posés deviennent des objets manquants (décision-014, accepté pour l'embranchement).
3. Voie à l'arrière du lot, à la même distance que l'embranchement (6 m), longueur lot + 2 × 20 m.

## Étapes

1. `StationPlatformSystem` : construire par taille de lot avec `RailQuayBuilder.Build` (modèle :
   `Waste/RailSidingSystem.OnGamePreload`), données cargo neutres sur les gares hôtes (`GiveNeutralCargoData`),
   ressources échangées = celles du terminal, `CargoTransportStation.transports = 0`, icône `CargoTrain.svg`.
2. Retirer `MakeWastePlatform`, `GiveGarbagePrefabData`, le texte du quai déchets dans `StationPlatformLocale`.
3. `RailQuayRefreshSystem` reconstruit déjà les quais de `RailQuayBuilder.QuayNames` au chargement : vérifier que
   les nouveaux noms y passent.
4. Test en jeu (partie « Solarpunk test ») : poser le quai sur une gare voyageurs, capture ; ligne cargo gare
   ↔ gare de marchandises, train qui s'arrête au quai, stock de la gare qui bouge. Puis une partie avec un ancien
   quai posé (« Solarpunk recette 014 » si elle en a un) se charge.

## Risques

- Gare voyageurs souterraine ou à voies traversantes : la voie arrière peut couper une rue. Accepté en V1 (le
  joueur place la gare) ; noté pour la recette.
- La gare n'a pas de `PropertyRenter` : `Station/CargoUpgradeRenterSystem` le pose déjà (plan 013, cause 2).
