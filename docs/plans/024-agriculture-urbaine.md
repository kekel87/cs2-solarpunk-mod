# Plan 024 : agriculture urbaine et toit productif (modules 18 et 21, phase H)

statut: in-progress (lancé en autonomie le 09/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Dans les extensions de chaque Local Hub, « Toit productif » (30 000, entretien 2 000) : un potager sur le toit
  ajoute jusqu'à 2 000 unités de nourriture par jour au stock du hub, que les commerces alentour achètent.
- Le stock de nourriture ne dépasse pas la limite du hub par bien (120 000 pour le hub de base).
- Onglet Solarpunk : « Ferme verticale » (120 000, entretien 8 000, 10 emplois, lot 3 × 3) : jusqu'à 6 000 unités de
  nourriture par jour livrées au Local Hub le plus proche à moins de 2 km.
- Plus tard : un modèle pour le toit.

## Mécanique

`Hub/HubRooftopFarmSystem` passe 16 fois par jour et ajoute 2 000 / 16 de `Food` au buffer `Resources` de chaque hub
dont l'extension est installée et active, dans la limite `StorageLimitData / nombre de biens stockés`. Au même
passage, chaque ferme verticale active ajoute 6 000 / 16 au hub le plus proche à moins de 2 km (même limite). Rien de
sauvegardé. Le constructeur d'extension sans modèle est partagé (`Hub/HubExtensionPrefab`).

## Étapes

- [x] 1. Extension « Toit productif » des 4 tailles de hub, textes FR/EN
- [ ] 2. Modèle du toit (potager, serre, panneaux solaires)
- [x] 3. Ferme verticale (bâtiment seul) qui approvisionne le hub le plus proche
- [ ] 4. Retrait du mod : l'extension posée devient un objet manquant

## Suivi

- 09/12 : étape 1. Choix de Claude : 2 000 unités par jour (part de la nourriture fraîche d'un quartier, pas tout),
  `Food` plutôt que `Vegetables` (le hub ne stocke que les biens des commerces). Vérifié en jeu (extension d'un hub
  changée en toit productif, point d'arrêt) : place 38 011, +125 par passage, stock 81 989 → 82 114.
- 09/12 : étape 3. Modèle `assets/buildings/vertical-farm/` (`SolarpunkVerticalFarm01`, lot 3 × 3, 1 392 / 405
  triangles), importé par eval en éditeur, 0 erreur. Prefab `SolarpunkVerticalFarm` construit par
  `LocalHubBuildingSystem` (onglet Solarpunk, icône légumes), livraison par `HubRooftopFarmSystem`. Choix de Claude, à
  relire : 6 000 / jour (trois toits), 120 000 / 8 000, 10 emplois, 3 000 d'électricité (lampes), rayon 2 km. Vu en
  jeu : posée à l'outil au bord d'une rue (aperçu 120 000, infobulle « Ferme verticale », 0/10 employés), hub à
  878 m : nourriture 81 989 → 82 364 en une passe (+375), point d'arrêt.
- 09/12 : relecture `game-designer`. La ferme verticale porte `BuildingEfficiency` : sa livraison est multipliée
  par l'efficacité que le jeu calcule (électricité, eau, employés), au lieu de livrer sans condition. Le toit et la
  ferme ne remplissent plus le stock au-delà du seuil où le jeu exporte par rail (`StorageCompanySystem`, branche
  station : 80 % de la limite par bien, arrondi à 10 000) : la nourriture gratuite ne quitte plus la ville. Reste à
  mesurer : consommation de nourriture d'un quartier, pour caler 6 000 et 2 000 par jour.
