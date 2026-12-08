# Plan 022 : tri, compost, ressourcerie (modules 14 et 19)

statut: in-progress (lancé en autonomie la nuit du 08/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Dans les politiques de district (Services), « Tri à la source » : le district produit 25 % de déchets en moins
  à collecter.
- Dans les extensions de chaque Local Hub, « Composteur de quartier » (15 000, entretien 1 000) : les logements à
  moins de 300 m (rayon vélo-cargo) perdent jusqu'à 3 000 unités de déchets par jour, au prorata de ce qu'ils ont.
- Plus tard : une ressourcerie (réemploi), et un modèle pour le composteur.

## Mécanique (vérifiée dans le décompilé)

Le jeu applique le modificateur de district `GarbageProduction` aux déchets de chaque bâtiment
(`GarbageAccumulationSystem.GetGarbageAccumulation`). La politique ne fait que poser ce modificateur, en relatif.
Une seule ressource `Garbage` dans le jeu : le compost et la ressourcerie demanderont une comptabilité à nous.

## Étapes

- [x] 1. Politique « Tri à la source » (`SolarpunkSourceSorting`), −25 % en relatif, textes FR/EN
- [x] 2. Composteur de quartier (extension du Local Hub) : traite sur place une part des déchets du quartier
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
- 08/12 : étape 2. Choix de Claude : extension du Local Hub (le nœud logistique du quartier), sans modèle pour
  l'instant. `NeighbourhoodComposterSystem` passe 16 fois par jour juste après `GarbageAccumulationSystem` et
  retire 3 000 / 16 unités des `GarbageProducer` des logements (`ResidentialProperty`) dans le rayon vélo-cargo,
  en proportion de ce que chacun contient. Rien de sauvegardé. Bilan du jour dans le log. Repère : la ville de test
  produit 520 000 unités par jour pour 454 immeubles de logements. Vérifié en jeu : extension listée dans le hub,
  nom français, 176 à 187 unités retirées par passage, et un passage complet du système sur un hub dont
  l'extension a été changée en composteur (185). Pose à l'outil pas vue.
