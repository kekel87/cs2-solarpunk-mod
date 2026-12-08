---
status: in-progress
created: 2026-12-08
updated: 2026-12-08
---

# Plan 019 : gamme de hubs, accès livraison souterrain, quai bus (lot C1 de la feuille de route 014)

## Ce que tu verras en jeu

- Chaque hub a une nouvelle extension **« Accès livraison souterrain »** : une route en tunnel à −10 m sous le
  bâtiment, avec un quai de chargement. Tu y raccordes une route en tunnel, et les camions qui livrent le hub passent
  dessous au lieu de s'arrêter dans la rue.
- Une extension **« Quai bus »** : un arrêt de bus sur la rue devant le hub, que tu ajoutes à tes lignes.
- Deux nouvelles tailles dans l'onglet Solarpunk :
  - le **Relais de quartier**, petit (2 × 3), sans rail, livré par la route ;
  - le **Local Hub souterrain** (3 × 4), un pavillon vitré dont tout le reste est sous terre, quai fret et accès
    livraison compris.
- Le grand hub multimodal et les quais voyageurs viennent au plan 020.

## Contexte

Gamme décidée avec Michaël le 08/12 (`docs/design.md`, module 13 ; feuille de route 014, lot C1). Faisabilité :
`docs/references/faisabilite-feuille-de-route-2026-12-08.md`.

Existant :
- `LocalHubBuildingSystem` : table `HubSize` (Local Hub 4 × 5, Local Hub urbain 4 × 4), un prefab par taille
  construit sur le modèle importé, quai fret par `RailQuayBuilder` (voie en surface ou en tunnel).
- Modèle `SolarpunkLocalHubUnderground01` (3 × 4, pavillon et deux monte-charges) déjà généré et importé
  (`~/Jeux/cs2-import`).
- Pas de modèle pour le relais.

## Essai du 08/12 (fait) : accès livraison souterrain

Code : `Hub/UndergroundRoadAccessBuilder.cs`, branché dans `LocalHubBuildingSystem.BuildSize`.
L'extension pose une `Small Road` à −10 m le long du lot (dépassant de chaque côté) et un `Cargo Loading Location`
à −10 m, tous deux avec `m_ParentMesh = 0`.

Vérifié en jeu (« Solarpunk recette 014 », Local Hub 85774) :
- extension posée par l'outil vanilla ; « Route requise » tant que le tunnel n'est pas raccordé ;
- route à y = 503,4 pour un sol à 513,4 (élévation −10) ;
- le marqueur se relie à la voie du tunnel, pas à la rue (`SpawnLocationConnectionSystem` cherche en 3D) ;
- tunnel raccordé à la rue par une rampe de 56 m (+16,8 %), puis un tronçon de 20 m. Ce dernier a été posé avec
  Anarchy, parce que le T chevauchait le lot d'en face ;
- 3 des 4 camions de livraison suivants visent le marqueur souterrain (chemin : rampe → nœud du tunnel → route
  souterraine → marqueur) ;
- un camion a été relevé à y = 503 sur le nœud du tunnel, en état `Returning` juste après avoir déchargé.

**Reste** : le 4e camion vise le marqueur de surface du quai fret (`RailQuayBuilder` en pose un au sol pour les
transferts par le rail). Les camions choisissent parmi tous les points d'accès du hub
(`PathfindTargetSeeker.AddBuildingTargets`, coût plus un tirage aléatoire).

## Étapes

1. **Que des camions sous terre quand l'accès souterrain est posé.** Le marqueur du quai fret ne doit plus être
   choisi par les camions quand le hub a l'accès souterrain.
   - Lire `PathfindTargetSeeker.AddSpawnLocation` et le cas `RouteConnectionType.Cargo` (l. 639-647) pour voir ce
     que la recherche d'un transfert par rail exige du marqueur.
   - Piste A : une copie du marqueur (prefab cloné) dont `SpawnLocationData.m_RoadTypes` exclut les voitures, si
     le transfert par rail n'en a pas besoin.
   - Piste B : poser le marqueur du quai à la profondeur de la route souterraine quand les deux existent.
   - Critère : 10 camions de suite, tous vers le marqueur souterrain.
2. **Accès souterrain du hub urbain** : même extension (déjà construite : route à z = +6, −10 m), sous la voie du
   quai à −20 m. Test : posée sans conflit avec le quai souterrain.
3. **Quai bus.**
   - Lire comment une gare routière vanilla porte ses arrêts (prefab à trouver en jeu : sous-objets
     `TransportStop` de type bus, sous-réseau de route ou arrêt accroché à la rue).
   - Extension qui pose un arrêt de bus côté rue.
   - Critère : l'arrêt est accepté par l'outil de ligne de bus et un bus s'y arrête.
4. **Local Hub souterrain** : taille ajoutée à `HubSize` sur `SolarpunkLocalHubUnderground01` (3 × 4).
   - Quai fret souterrain (voie à −20 m) et accès livraison souterrain (−10 m), en extensions comme les autres.
   - Équilibrage : `game-designer` (stock, coûts, entretien proches du hub urbain, moins de bennes).
5. **Relais de quartier** (2 × 3, sans rail).
   - Modèle Blender à générer : `assets/buildings/local-hub-relay/build.py`, sur le kit commun. Petite halle
     bois, vitrine, abri vélos-cargo, toit solaire.
   - Taille ajoutée à `HubSize`, sans quai fret ; bennes et vente comme les autres.
   - Import : par eval en éditeur (`AssetImportPanel.ImportAssets`, comme au lot A3).
6. **Textes FR / EN** (`LocalHubLocale`) pour les nouvelles tailles et extensions.
7. **Retrait du mod** : une partie avec accès souterrain, quai bus et nouvelles tailles se charge sans le mod.

## Risques

- Coût de pathfinding : le tunnel peut être plus long que la rue, et le tirage aléatoire envoie encore des
  camions en surface tant que l'étape 1 n'est pas faite.
- Quai bus : une gare routière vanilla peut porter ses arrêts sur un sous-réseau interne plutôt que sur la rue ;
  il faudra alors copier ce sous-réseau.
- Relais : un nouveau modèle demande un import en éditeur. Si l'import échoue, repli sur le modèle du Local Hub à
  échelle réduite, ou report au plan 020.

## Suivi

- 08/12 : essai de l'accès livraison souterrain fait (section ci-dessus).
