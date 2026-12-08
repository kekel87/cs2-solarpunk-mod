# Plan 022 : tri, compost, ressourcerie (modules 14 et 19)

statut: in-progress (lancé en autonomie la nuit du 08/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Dans les politiques de district (Services), « Tri à la source » : le district produit 25 % de déchets en moins
  à collecter.
- Plus tard : un composteur de quartier et une ressourcerie (réemploi), avec leurs modèles.

## Mécanique (vérifiée dans le décompilé)

Le jeu applique le modificateur de district `GarbageProduction` aux déchets de chaque bâtiment
(`GarbageAccumulationSystem.GetGarbageAccumulation`). La politique ne fait que poser ce modificateur, en relatif.
Une seule ressource `Garbage` dans le jeu : le compost et la ressourcerie demanderont une comptabilité à nous.

## Étapes

- [x] 1. Politique « Tri à la source » (`SolarpunkSourceSorting`), −25 % en relatif, textes FR/EN
- [ ] 2. Composteur de quartier (amélioration du Local Hub ou bâtiment de parc) : traite sur place une part des
  déchets du quartier
- [ ] 3. Ressourcerie : détourne une part des déchets en biens revendus
- [ ] 4. Points d'apport collectifs (compost, verre, carton) collectés par la ville
- [ ] 5. Retrait du mod : le district perd la politique

## Suivi

- 08/12 : étape 1. Activée par l'événement vanilla `Modify` sur un district : buffer `Policy` actif, buffer
  `DistrictModifier` à l'index 0 (`GarbageProduction`) = (0 ; −0,35). Titre FR lu dans le dictionnaire. Puis
  désactivée. Choix de Claude : −35 % (compost, verre, papier, emballages hors de la poubelle résiduelle), sans coût
  d'entretien.
- 08/12 : passé à −25 % (game-designer) : budget visé avec le composteur et la ressourcerie ≈ −55 %, au-delà le
  déchet n'a plus d'enjeu. S'applique aussi à l'industrie du district. Retrait du mod : le modificateur reste dans
  le district sauvegardé tant qu'aucune autre de ses politiques ne change (à vérifier en recette).
