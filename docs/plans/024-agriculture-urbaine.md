# Plan 024 : agriculture urbaine et toit productif (modules 18 et 21, phase H)

statut: in-progress (lancé en autonomie le 09/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Dans les extensions de chaque Local Hub, « Toit productif » (30 000, entretien 2 000) : un potager sur le toit
  ajoute jusqu'à 2 000 unités de nourriture par jour au stock du hub, que les commerces alentour achètent.
- Le stock de nourriture ne dépasse pas la limite du hub par bien (120 000 pour le hub de base).
- Plus tard : un modèle pour le toit, une ferme verticale à poser seule.

## Mécanique

`Hub/HubRooftopFarmSystem` passe 16 fois par jour et ajoute 2 000 / 16 de `Food` au buffer `Resources` de chaque hub
dont l'extension est installée et active, dans la limite `StorageLimitData / nombre de biens stockés`. Rien de
sauvegardé. Le constructeur d'extension sans modèle est partagé (`Hub/HubExtensionPrefab`).

## Étapes

- [x] 1. Extension « Toit productif » des 4 tailles de hub, textes FR/EN
- [ ] 2. Modèle du toit (potager, serre, panneaux solaires)
- [ ] 3. Ferme verticale (bâtiment seul) qui approvisionne le hub le plus proche
- [ ] 4. Retrait du mod : l'extension posée devient un objet manquant

## Suivi

- 09/12 : étape 1. Choix de Claude : 2 000 unités par jour (part de la nourriture fraîche d'un quartier, pas tout),
  `Food` plutôt que `Vegetables` (le hub ne stocke que les biens des commerces). Vérifié en jeu (extension d'un hub
  changée en toit productif, point d'arrêt) : place 38 011, +125 par passage, stock 81 989 → 82 114.
