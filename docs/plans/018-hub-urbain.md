---
status: recette
created: 2026-12-08
updated: 2026-12-08
---

# Plan 018 : Local Hub urbain (lot B2 de la feuille de route 014)

## Ce que tu verras en jeu

- Dans l'onglet Solarpunk, un second bâtiment : le **Local Hub urbain**, un immeuble mitoyen de 4 × 4 cellules
  (rez logistique, étages et toit planté décoratifs), modèle `SolarpunkLocalHubLarge01` déjà généré (plan 010).
- Il fait tout ce que fait le Local Hub (ventes aux commerces à vélo-cargo et petit véhicule, bennes du quartier,
  cercles de rayon, section du panneau), avec plus de stock (×1,5) et 5 bennes au lieu de 3.
- Son extension **« Quai fret souterrain »** pose une voie en tunnel à −20 m sous le bâtiment, avec un arrêt de
  train de marchandises : on la raccorde par un tunnel, comme une gare souterraine.
- Le Local Hub actuel ne change pas ; une partie qui en a garde les siens.

## Contexte

Design, module 13 : hub en 3-4 tailles, la taille fixe stockage et extensions. V1 (plan 012) : une seule taille,
4 × 5, `LocalHubBuildingSystem` construit un prefab `SolarpunkLocalHub` sur le modèle importé et un quai
`SolarpunkLocalHubFreightQuay` par `RailQuayBuilder`. Les modèles `SolarpunkLocalHubLarge01` et
`SolarpunkLocalHubUnderground01` existent (`assets/buildings/`, importés le 05/10 dans `~/Jeux/cs2-import`), le
jeu les charge (log `Building geometry doesn't fit inside the lot (SolarpunkLocalHubLarge01): 32m x 35.24m`).
Tout le mod teste « est-ce un hub ? » par `LocalHubBuildingSystem.IsHub(prefab)`, qui ne connaît qu'un prefab.

## Étapes

0. **Spike voie souterraine** (lecture du décompilé puis d'un prefab en jeu) : sous-réseau de voie d'une gare
   souterraine vanilla (`TO_UndergroundRailStation01` ou équivalent : nom, `m_NetPrefab` en tunnel, hauteur),
   arrêt cargo à cette hauteur. Si `RailQuayBuilder` ne peut pas poser une voie en tunnel par une extension :
   repli, quai **de surface** à l'arrière du lot (comme le Local Hub), écrit dans le suivi.
1. `LocalHubBuildingSystem` : plusieurs tailles. Table des tailles (nom du prefab, modèle, coût, entretien,
   emplois, bennes, stock par ressource, position et profondeur de la voie du quai) ; `IsHub` sur un ensemble de
   prefabs ; `AnyHub` inchangé. Le prefab `SolarpunkLocalHub` garde son nom (sauvegardes).
2. `RailQuayBuilder.Build` : paramètre de hauteur de voie (0 pour les quais existants), prefab de voie en tunnel
   pour le quai souterrain (étape 0).
3. Textes FR / EN (`LocalHubLocale`) : nom, description, quai souterrain.
4. Test en jeu : pose du hub urbain près d'une route (souris virtuelle), pose du quai, tunnel raccordé à une voie,
   train cargo qui s'arrête, une vente à un commerce ; section du panneau ; retrait du mod, la partie charge.

## Défauts de Claude (à contester au débrief)

- Nom « Local Hub urbain » (proposé par `game-designer`) plutôt que « Grand » : son lot (16 cellules) est plus petit
  que celui du Local Hub (20) ; « Grand » reste libre pour un palier supérieur. Prefab interne `SolarpunkLocalHubLarge`.
- Valeurs (`game-designer`, 08/12) : ×1,5 du Local Hub partout (coût 90 000, entretien 9 000, 12 emplois, 5 bennes,
  300 000 de déchets, 180 000 par ressource, consommations) ; quai souterrain 45 000, entretien 3 500. Stock par
  ressource plafonné vers 200 000 : au-delà, les seuils d'import/export des gares ne suivent plus
  (`StorageCompanySystem.cs:1185-1191`). Rayons de livraison inchangés (réglages globaux).
- Le hub souterrain (`SolarpunkLocalHubUnderground01`) attend : le hub urbain d'abord, une seule voie en tunnel
  à éprouver.
- Le lot fait 4 × 4 et le modèle déborde de 3 m en profondeur (35,2 m) : accepté (avertissement du jeu, sans
  effet), corrigé au prochain export Blender si on y touche.

## Hors périmètre

Hub souterrain, petit hub sans rail, arrêt de bus et composteur (modules 13 et 14, plus tard).

## Suivi

- 08/12, étape 0 (spike) : une extension peut poser une voie en tunnel. Piège : un sous-réseau sans mesh parent
  (`m_ParentMesh = -1`) est remis au niveau du terrain, l'élévation étant annulée pour les réseaux possédés
  (`CourseSplitSystem.cs:3683`), et un sous-objet sans mesh parent est recalé au sol (`SubObjectSystem.cs:2605`).
  La gare de métro vanilla (`SubwayStation01`) donne `m_ParentMesh = (0,0)` à sa voie à −20 m. `RailQuayBuilder`
  fait de même (index 0, utilisé comme simple drapeau) pour la voie et l'arrêt quand `trackDepth > 0`.
- 08/12, vérifié en jeu : hub urbain posé, quai installé ; voie à y = 492,8 (sol 512,8), élévation −20, arrêt à
  −20 ; rien en surface ; le panneau affiche le hub et « Aucune connexion aux voies » tant qu'aucun tunnel n'arrive.
- 08/12, non vérifié : un train cargo qui s'arrête au quai souterrain. Tracer le raccordement à la souris
  virtuelle a échoué (clics perdus, accroche au milieu du quai, rampe trop rasante près d'une gare) : à faire en
  recette par Michaël (tunnel depuis une extrémité du quai, outil Voie à −20 m, rampe vers une ligne).
- 08/12, retrait du mod : autosauvegarde avec hub urbain, quai souterrain et tunnels, chargée sans le mod et jouée
  ~50 000 images en vitesse 3, aucune erreur ; dossier du mod remis.
- 08/12, revue `code-reviewer` : onglet « Solarpunk » vide si aucun modèle n'est trouvé → les modèles sont
  cherchés avant d'enregistrer l'onglet ; commentaire du marqueur de chargement corrigé ; `HubSize` mutable laissé
  (`.claude/deferred-findings.md`). Relancé : les deux tailles et leurs quais sont construits, aucune erreur.
- Reste pour la recette : raccorder le quai souterrain par un tunnel et voir un train cargo s'y arrêter.
