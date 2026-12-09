---
status: in-progress
created: 2026-12-09
updated: 2026-12-09
---

# Plan 020 : gares et quais « jolis » (lot C2 de la feuille de route 014)

## Ce que tu verras en jeu

- Sur une gare voyageurs vanilla, une extension **« Quai voyageurs »** : une voie de plus le long de l'arrière
  du lot avec un arrêt de train voyageurs, pour une seconde ligne sans agrandir la gare.
- La même en **souterrain** : voie et quai à −20 m sous la gare, à raccorder par un tunnel ferroviaire.
- Le **quai fret** des gares (plan 015) a aussi sa version souterraine.
- Les quais en surface sont **habillés** : dalle de quai texturée avec bordure blanche, marquise à toit solaire,
  bancs, lampadaires, bacs plantés, et un quai de chargement camion sur le quai fret.

## Contexte

- Existant : `Station/StationPlatformSystem` pose déjà un quai fret (voie + arrêt cargo) derrière chaque gare
  voyageurs, une taille par largeur de lot, par `RailQuayBuilder` (plan 015). `RailQuayBuilder` sait poser la voie
  en surface ou en tunnel (`trackDepth`, plan 018).
- Le quai voyageurs reprend la même recette, avec l'arrêt voyageurs intégré de l'extension de voies vanilla
  (`Integrated Train Stop` ou équivalent, à lire en jeu) au lieu de l'arrêt cargo.
- Le kit de quai est un ensemble de modèles Blender (`assets/props/platform-kit/`), importés comme les bâtiments,
  puis placés en sous-objets de l'extension.

## Étapes

- [~] **1. Quai voyageurs en surface.** Lire l'extension de voies vanilla d'une gare voyageurs
  (sous-réseaux, arrêt intégré, marqueurs piétons). Poser à l'outil, en recette ou fenêtre au premier plan, une
  extension voie + arrêt voyageurs. Critère : l'outil de ligne de train accepte l'arrêt, des voyageurs montent.
  - Risque : les piétons doivent atteindre le quai. Si l'arrêt n'a pas de chemin piéton, recopier le chemin
    piéton invisible de l'extension vanilla.
- [ ] **2. Quai voyageurs souterrain.** Même extension, voie à −20 m (`m_ParentMesh = 0`), avec chemin piéton
  invisible de la surface au quai et points d'apparition piétons copiés de `SubwayStation01` (relevés au plan
  019). Critère : voyageurs qui montent au quai souterrain.
- [~] **3. Quai fret souterrain des gares** : `StationPlatformSystem` reçoit une variante en tunnel. Critère :
  un train cargo dessert la gare par le tunnel.
- [x] **4. Kit de quai** (Blender, `assets/props/platform-kit/build.py`) : dalle 8 × 4 m texturée avec bordure,
  marquise solaire, banc, lampadaire, bac planté, quai de chargement camion. Import en éditeur par eval.
  Critère : `UV_CHECK` à 0, import sans erreur.
- [~] **5. Habillage** : les quais de surface (plan 015, étape 1) reçoivent le kit en sous-objets, répétés le
  long de la voie. Critère : vu en jeu, pas de collision avec la voie.
- [x] **6. Textes FR / EN**, **valeurs** relues par `game-designer`. (09/12 : textes des trois quais dans
  `StationPlatformLocale` ; valeurs gardées par la revue : entretien à 1/15 du coût, prix plat par taille à revoir plus tard.)
- [ ] **7. Retrait du mod** avec quais posés et lignes actives : la partie se charge, 5 min sans erreur.

## Noms de prefabs (identifiants de sauvegarde : ne plus les renommer)

`SolarpunkPassengerQuay`, `SolarpunkPassengerQuayUnderground`, `SolarpunkFreightQuayUnderground` (suffixe de
taille comme `SolarpunkFreightQuay`). Kit : deux modules au lieu d'une pièce par élément (moins d'objets à placer),
`SolarpunkPlatformModule01` (dalle, bordure, bande podotactile, marquise solaire, banc, lampadaire, bac planté)
et `SolarpunkLoadingDock01` (quai camion à 1,2 m, butoirs, niveleur, auvent solaire, palettes).

## Critères de complétion

- Build vert, `/simplify`, `code-reviewer`.
- Critères des étapes 1 à 7 vérifiés en jeu et notés au suivi.
- Recette Michaël : une seconde ligne voyageurs sur une gare existante, un quai souterrain raccordé.

## Dépendances

- Plans 015 (quai fret des gares) et 019 (essais souterrains, `RailQuayBuilder` en tunnel).
- Outil de pose : il faut la fenêtre au premier plan (décision-040 : sans focus, l'outil ne voit pas la souris).
  Les essais à l'outil se font donc en recette avec Michaël, ou avec son accord pour prendre le focus.

## Risques

- Chemin piéton vers un quai d'extension : non vérifié, c'est l'essai de l'étape 1.
- Sous-objets décoratifs sur une extension posée par l'outil : leur placement le long d'une voie ne suit pas une
  courbe. Le kit vise des quais droits.

## Suivi

- 09/12 : brouillon rédigé de nuit, sans code. À valider.
- 08/12 (soir) : Michaël : « va le plus loin possible, tu peux trancher le gameplay ». Plan passé en cours.
- 08/12 : étape 4 faite. `assets/buildings/platform-module/` (328 triangles) et `loading-dock/` (252), UV_CHECK 0,
  importés en éditeur comme objets statiques (préréglage `StaticObject` = 7), 0 erreur.
- 08/12 : étape 5 codée (`Rail/QuayDecor`). Quais fret des gares et quai du relais : modules de quai et quais de
  chargement en alternance tous les 8 m, côté bâtiment, entre la voie et le lot. La voie du relais passe à z = −18
  pour laisser les 6 m. Pas sur le quai du Local Hub, dont le modèle a déjà son quai couvert, ni sur les quais
  souterrains. Au chargement : log `built` pour toutes les tailles, quais posés reconstruits (3). Pas encore vu
  à l'écran : aucun quai fret de gare n'est posé dans la sauvegarde, et l'outil ne se pilote pas quand le PC est
  utilisé (plan 019, suivi).
- 08/12 : étape 1 codée sans essai à l'outil. `SolarpunkPassengerQuay{l}x{p}` (5 tailles) : voie 16 m derrière le
  lot, au-delà du quai fret (les deux tiennent ensemble), arrêt `Integrated Passenger Train Stop`, aucun stockage
  ni marqueur cargo, modules de quai sans quais camion. 45 000 / 3 000. Log `built` et `offered`. Non vérifié :
  l'outil de ligne accepte l'arrêt, des voyageurs y montent (accès piéton par `FindLane`, rayon inconnu).
- 08/12 : étape 3 codée. `SolarpunkFreightQuayUnderground{l}x{p}` : voie à −20 m sous la gare (z = 0), même
  stockage que le quai fret, 90 000 / 6 000. Log `built` pour les 5 tailles, sans erreur. Non vérifié en jeu.
- Étape 2 (quai voyageurs souterrain) reportée : sans essai à l'outil, le chemin piéton vers −20 m est trop
  incertain pour être codé à l'aveugle.
- 09/12 : **étape 1 posée en jeu** par l'outil (eval : `selected` = gare, `ActivatePrefabTool`, clic) sur la gare
  `TrainStation03` (lot 25 × 5) : aperçu vert ¢45 000, extension `SolarpunkPassengerQuay25x5` installée (Owner = la
  gare), voie visible derrière le lot, entretien de la gare 12 700 → 19 200. Son arrêt porte `Active | AllowEnter`
  comme les arrêts vanilla de la gare. Pas encore vu : une ligne de train qui le dessert, des voyageurs qui montent.

