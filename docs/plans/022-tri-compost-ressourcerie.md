# Plan 022 : tri, compost, ressourcerie (modules 14 et 19)

statut: in-progress (lancé en autonomie la nuit du 08/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Dans les politiques de district (Services), « Tri à la source » : le district produit 25 % de déchets en moins
  à collecter.
- Dans les extensions de chaque Local Hub, « Composteur de quartier » (15 000, entretien 1 000) : les logements à
  moins de 300 m (rayon vélo-cargo) perdent jusqu'à 3 000 unités de déchets par jour, au prorata de ce qu'ils ont.
- Dans les mêmes extensions, « Ressourcerie » (40 000, entretien 3 000) : jusqu'à 1 500 unités de déchets par jour,
  rendues au stock du hub en meubles et textiles (1 pour 5), que les commerces alentour achètent.
- Dans les mêmes extensions, « Points d'apport » (25 000, entretien 1 500) : jusqu'à 6 000 unités de déchets par jour
  passent des logements au stock de déchets du hub, qui part par le rail, tant que le hub a de la place.
- Plus tard : des modèles pour le composteur et la ressourcerie.

## Mécanique (vérifiée dans le décompilé)

Le jeu applique le modificateur de district `GarbageProduction` aux déchets de chaque bâtiment
(`GarbageAccumulationSystem.GetGarbageAccumulation`). La politique ne fait que poser ce modificateur, en relatif.
Une seule ressource `Garbage` dans le jeu : le compost et la ressourcerie demanderont une comptabilité à nous.

## Étapes

- [x] 1. Politique « Tri à la source » (`SolarpunkSourceSorting`), −25 % en relatif, textes FR/EN
- [x] 2. Composteur de quartier (extension du Local Hub) : traite sur place une part des déchets du quartier
- [x] 3. Ressourcerie (extension du Local Hub) : détourne une part des déchets en biens revendus
- [x] 4. Points d'apport collectifs (compost, verre, carton) collectés par la ville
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
- 08/12 : étape 3. Même système, renommé `HubWasteExtensionSystem` (une table `Extensions`). Ressourcerie :
  1 500 unités par jour, 1 bien pour 5 unités, meubles puis textiles en alternance, ajoutés au buffer `Resources`
  du hub. Vérifié en jeu : 184 unités prises en deux passages, +18 meubles, +18 textiles. Ordre de grandeur : le
  hub stocke ~75 000 par bien, donc 300 biens par jour pèsent peu (à revoir à l'équilibrage).
- 09/12 : étape 4. Choix de Claude : troisième extension du hub, « Points d'apport », 6 000 unités par jour (le
  double du composteur : simple dépôt, pas de traitement), coût 25 000, entretien 1 500. Les déchets pris vont dans
  le buffer `Resources` (Garbage) du hub, dans la limite de `GarbageFacilityData.m_GarbageCapacity`, et partent
  avec ceux du hub. Vérifié en jeu (point d'arrêt sur `StockGoods`) : 374 unités prises en un passage, stock du hub
  155 730 → 156 104.
- 09/12 : retrait du mod, premier essai. Sauvegarde « Solarpunk retrait 026 » écrite par `GameManager.Save` (eval) avec :
  sans voiture, tri et coefficient de biotope actifs, une extension composteur, un quai fret, l'embranchement
  déchets. Sans le mod (dossier `Mods/SolarpunkMod` déplacé puis remis) : la partie se charge, **0 erreur** au
  journal ; la simulation n'a pas tourné, une fenêtre « Politique de confidentialité » Paradox attendait un clic
  (consentement, laissé à Michaël). Avec le mod, rechargée : 1 district sans voiture, composteur et quai présents.
- 09/12 : **équilibrage (revue game-designer)**. Ressourcerie 1 500 → 3 000/j (elle était dominée par le
  composteur), biens plafonnés à la limite de stock du hub comme le toit productif. Points d'apport plafonnés à la
  **moitié** du stock de déchets du hub : un stock plein coupe les bennes du hub (`GarbageFacilityAISystem`,
  `availableSpace`). Vérifié en jeu : hub à 184 264 / 200 000 → budget des points d'apport 0.
