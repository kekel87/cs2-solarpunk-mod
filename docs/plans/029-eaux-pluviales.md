# Plan 029 : eaux pluviales (orages, ruissellement, noues)

Statut : codé et vérifié en jeu par Claude (09/12/2026), recette de Michaël à faire

## Ce que tu verras en jeu

- Par forte pluie, une notification « Orage » en haut à gauche annonce le nombre de quartiers inondés.
- Le panneau de ville gagne une section « Eaux pluviales » avec la part des habitants en zone inondable et un bouton
  « Carte des inondations », qui affiche en bleu les cases où l'eau ruisselle et en bleu foncé celles inondées.
- Chaque bâtiment inondé coûte à la ville des frais de nettoyage, débités de la trésorerie.
- Une nouvelle politique de district, « Noues et sols perméables », réduit le ruissellement des rues du district.
  Les arbres, les parcs et le coefficient de biotope (toits verts) font de même.

## Pourquoi pas le système du jeu

L'étude `docs/references/eaux-pluviales-code-du-jeu.md` montre que `SoilWaterSystem` ne tourne jamais. Le réveiller ne
met pas d'eau dans les rues, il ne fait que déclencher la montée des eaux de catastrophe sur toute la carte. Une
source d'eau locale serait une entité sauvegardée : elle laisserait des traces après le retrait du mod. On fait donc
comme pour la chaleur : une grille calculée en mémoire, jamais sauvegardée.

## Mécanique

- Grille de 64 × 64 cases (celle de la chaleur). Pour chaque case :
  - surface imperméable = toits des bâtiments + chaussée des routes ;
  - surface perméable = parcs, canopée des arbres, part verte des toits sous biotope.
- Sous la politique « Noues et sols perméables », les rues du district ne gardent que 30 % de leur chaussée et les
  noues recueillent la moitié de la pluie des toits (sans les toits, la politique ne changeait presque rien dans un
  quartier dense, vu en jeu).
- Ruissellement d'une case = (imperméable − 1,5 × perméable) / (80 % de la surface de la case), borné entre 0 et 1 ;
  inondée dès 0,75 (60 % de sol imperméable net). Premier réglage (30 %) : deux tiers des bâtiments inondés, revu.
- Pendant une pluie forte (`ClimateSystem.precipitation` au-delà d'un seuil), une case dont le ruissellement
  dépasse le seuil d'inondation est inondée. Chaque bâtiment d'une case inondée coûte des frais de nettoyage,
  une fois par orage (150 par bâtiment ; vu en jeu : 135 bâtiments sur ~620, 20 250).
- Option du mod « Orages et inondations », activée par défaut.

## Étapes

1. `Climate/StormwaterSystem` : la grille de ruissellement, la détection d'orage, les frais, la notification.
2. `Climate/PermeableStreetsPolicySystem` : la politique de district et ses textes.
3. Panneau de ville : la section « Eaux pluviales » et la carte (overlay, sur le modèle de la carte de chaleur).
4. Option du mod, textes en anglais et en français.

## Risques

- Le calcul de la chaussée des routes : longueur × largeur des segments (`Curve`, `NetGeometryData`), coût à mesurer.
- Équilibrage des frais : à revoir avec `game-designer`.
