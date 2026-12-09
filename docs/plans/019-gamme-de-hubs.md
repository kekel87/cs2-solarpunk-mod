---
status: in-progress
created: 2026-12-08
updated: 2026-12-08
---

# Plan 019 : gamme de hubs, accès livraison souterrain, quai bus (lot C1 de la feuille de route 014)

## Ce que tu verras en jeu

- Chaque hub a une nouvelle extension **« Accès livraison souterrain »** : une route en tunnel à −10 m sous le
  lot, qui dépasse de chaque côté, avec un quai de chargement. Tu y raccordes une route en tunnel, et les camions qui livrent le hub passent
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

## Noms de prefabs (identifiants de sauvegarde : ne plus jamais les renommer)

| Prefab | Rôle |
|---|---|
| `SolarpunkLocalHubRoadAccess`, `SolarpunkLocalHubLargeRoadAccess`, `SolarpunkLocalHubUndergroundRoadAccess` | Accès livraison souterrain (par taille) |
| `SolarpunkLocalHubUnderground`, `SolarpunkLocalHubUndergroundFreightQuay` | Local Hub souterrain et son quai fret |
| `SolarpunkLocalHubRelay` | Relais de quartier |
| `SolarpunkLocalHubBusQuay`, `SolarpunkLocalHubLargeBusQuay`, `SolarpunkLocalHubUndergroundBusQuay`, `SolarpunkLocalHubRelayBusQuay` | Quai bus (par taille) |

## Valeurs

| Taille | Lot | Coût / entretien | Emplois | Bennes | Stock / ressource | Quai fret | Accès souterrain |
|---|---|---|---|---|---|---|---|
| Local Hub souterrain | 3 × 4 | 80 000 / 8 000 | 10 | 3 | 150 000 | z = 0, ±30 m, −20 m | z = +6, −10 m |
| Relais de quartier | 2 × 3 | 30 000 / 3 000 | 4 | 1 | 60 000 | aucun | aucun |

Accès souterrain : 20 000 / 1 500 par mois. Ces chiffres sont posés par Claude, puis relus par `game-designer` au
même lot.

## Étapes

- [x] **0. Essai** de l'accès livraison souterrain : voir la section précédente.
- [ ] **1. Que des camions sous terre quand l'accès souterrain est posé.**
  - Constat : la piste A (marqueur du quai fermé aux voitures) tombe. Le transfert par le rail cherche lui aussi
    un marqueur ouvert aux voitures (`PathfindTargetSeeker.AddSpawnLocation`, cas `Cargo` : `m_RoadTypes`).
  - À tenter : piste B, sans toucher au quai déjà recetté (lot A4). Le quai garde son marqueur ; l'accès souterrain
    en apporte un second, plus proche de la voie du quai que de la rue.
  - Borne : si 2 essais échouent, on garde le partage aléatoire (3 camions sur 4 sous terre). La limite est écrite
    dans la description de l'extension.
  - Critère : 10 camions de suite, tous vers le marqueur souterrain ; ou la limite écrite.
- [x] **2. Accès souterrain du hub urbain.** Route à z = +6, −10 m, au-dessus de la voie du quai à −20 m.
  - Critère : posé sans erreur de pose à côté du quai souterrain.
- [~] **3. Quai bus.** Extension dont le sous-réseau porte un court tronçon de route côté rue et un arrêt de bus,
  copiés d'une gare routière vanilla (prefab lu en jeu avant de coder).
  - Plan B : arrêt seul, accroché à la rue par la logique des arrêts vanilla, sans sous-réseau.
  - Critère : l'outil de ligne de bus accepte l'arrêt, et un bus s'y arrête.
- [x] **4. Local Hub souterrain** : ajouté à `HubSize` (fait dans le code le 08/12, build vert).
  - Critère : log `Local Hub: SolarpunkLocalHubUnderground built`. Si le modèle manque dans `ImportedData`, la
    taille est sautée avec un log `Info` : ce log fait échouer le critère.
  - Critère : posé en jeu, quai et accès installés.
- [x] **5. Relais de quartier.**
  - Dans le code : `HubSize` sans quai ni accès (champ `QuayPrefabName` vide → `BuildSize` saute le quai et
    l'accès).
  - Modèle : `assets/buildings/local-hub-relay/build.py` (dossier à créer), sur le kit commun : petite halle bois,
    vitrine, abri vélos-cargo, toit solaire.
  - Import par eval en éditeur (`AssetImportPanel.ImportAssets`, comme au lot A3). Si l'import échoue, le relais
    passe au plan 020.
  - Critère : posé en jeu ; un commerce à moins de 600 m y achète.
- [x] **6. Textes FR / EN** (`LocalHubLocale`) pour toutes les nouvelles tailles et extensions.
- [ ] **7. Retrait du mod** : partie avec hub souterrain, accès souterrain raccordé et quai bus, chargée sans le
  mod, 5 minutes en vitesse 3, sans erreur ni plantage.

## Critères de complétion

- Build vert, `/simplify` passé, revue `code-reviewer`.
- Critères des étapes 1 à 7 vérifiés en jeu et notés dans le suivi.
- Recette Michaël : raccorder soi-même un tunnel routier, voir les camions passer dessous.

## Dépendances

- Plan 018 (hub urbain, table `HubSize`), plan 014 (lot C1).
- Modèles `assets/buildings/local-hub-underground/` (existant, importé) et `common/` (kit).
- `game-designer` pour les valeurs.

## Risques

- Coût de pathfinding : le tunnel peut être plus long que la rue, et le tirage aléatoire envoie encore des
  camions en surface tant que l'étape 1 n'est pas faite.
- Quai bus : une gare routière vanilla peut porter ses arrêts sur un sous-réseau interne plutôt que sur la rue ;
  il faudra alors copier ce sous-réseau.
- Relais : un nouveau modèle demande un import en éditeur. Si l'import échoue, repli sur le modèle du Local Hub à
  échelle réduite, ou report au plan 020.

## Suivi

- 08/12 : essai de l'accès livraison souterrain fait (section ci-dessus).
- 08/12 : étape 1, piste A écartée (le transfert par le rail exige un marqueur ouvert aux voitures). Piste B pas
  encore tentée ; d'ici là la limite tient : environ 3 camions sur 4 passent sous terre.
- 08/12 : étapes 4 et 5 faites dans le code ; modèle du relais (`local-hub-relay/build.py`, 1 268 triangles)
  importé en éditeur par eval, 0 erreur. Au chargement, le log dit `built` pour les 4 tailles et leurs extensions.
  Posés dans « Solarpunk recette 014 » (non sauvegardée) par une `CreationDefinition` `Permanent` : relais et hub
  souterrain raccordés à la rue (`m_RoadEdge` 67716 et 67735), modèles texturés, façade côté rue.
  Reste : poser le quai et l'accès sur le hub souterrain, et voir un commerce acheter au relais.
- Note outil : fenêtre sans focus (décision-040), l'outil de pose voit la souris « Outside | UIDisable » et ne
  place rien. Contournement : entité `CreationDefinition` (`CreationFlags.Permanent`) + `ObjectDefinition` +
  `Updated`, puis `advance` ; si la définition reste, remettre `Updated`.
- 08/12 : étape 3 codée par le plan B (`BusQuayBuilder`). La gare routière vanilla (`BusStation01` : 38 tronçons,
  206 objets) est trop lourde à copier. Le quai reprend l'arrêt de rue vanilla (`Bus Stop`, résolu en
  `EU_BusStop01`, `TransportStop` Bus, accès piéton, route) en sous-objet, sur le trottoir à 1,5 m devant le lot.
  Coût 5 000, entretien 300. Les 4 quais sont `built` au chargement. Pas encore vu : l'outil de ligne qui
  l'accepte.
- 08/12 : poser une extension « à la main » (définitions `Upgrade | Parent | Permanent` + extension avec
  `OwnerDefinition`) a fait planter le jeu (violation d'accès Burst). Ce contournement est abandonné : les
  extensions se posent à l'outil, en recette. Un bâtiment seul se pose sans risque par `CreationDefinition`.
- 08/12 : `game-designer` : alignements retenus (souterrain eau 250, déchets 125, benne 250 000 ; relais benne
  100 000), coûts gardés. Lecture « palier de capacité, pas emprise » : le souterrain compact coûte plus que le
  Local Hub 4 × 5.
- Question ouverte pour Michaël : le relais n'a pas de rail, donc pas de demande d'import
  (`StorageCompanySystem.cs:1222-1226`, R1 de decision-034). Il reste vide. Faut-il le remplir depuis un hub
  voisin, ou lui donner un quai ?
- 08/12 (soir) : relais, choix de Claude (accord de Michaël de trancher le gameplay) : il reçoit un court quai fret
  de surface derrière le lot (`SolarpunkLocalHubRelayFreightQuay`, z = −16, ±16 m, 20 000 / 2 000) et passe à
  100 000 par ressource (seuil de réexport, decision-034). Sans rail il restait vide ; le quai tram viendra en C3.
- 08/12 (soir) : quai bus, bug trouvé à l'outil. L'arrêt de rue `Bus Stop` (`EU_BusStop01`) est un objet de
  réseau (`NetObject`, `Attached` vide), donc en erreur en sous-objet d'un bâtiment. Remplacé par
  `Integrated Bus Stop` (`MarkerObjectPrefab`, celui des gares routières) : plus d'erreur, l'outil autorise la pose
  (`GetAllowApply` vrai). Le clic final reste à faire à la main : l'abri disparaît du texte.
- Pilotage de l'outil sans focus (essais du soir) : `InputManager.instance.OnFocusChanged(true)` rend
  `controlOverWorld` vrai et l'aperçu de l'outil s'affiche. Mais si quelqu'un se sert du PC, l'OS remet le focus à
  faux et l'interface (cohtml) remet `mouseOverUI` à vrai sur le clic, donc le clic simulé ne s'applique pas. À
  refaire PC libre, ou en recette.
- 09/12 : étape 6. Vérifié en jeu dans le dictionnaire actif : nom et description présents pour les 4 tailles, quais
  bus, accès souterrains, quais fret et les 4 extensions (composteur, ressourcerie, points d'apport, toit productif).
- 09/12 : **étape 2 vue en jeu**, posée à l'outil (eval) : Local Hub urbain au bord d'une rue, puis son quai fret
  souterrain (aperçu 45 000, « Aucune connexion aux voies » attendu), puis son accès livraison souterrain (aperçu
  20 000, aucune erreur de pose) : 2 extensions installées, route en tunnel visible, « Route requise » tant qu'elle
  n'est pas raccordée (attendu, étape 0). L'entretien affiché (9 000 → 20 000 → 32 900) compte les salaires des
  employés (`UpkeepSection`), pas seulement les entretiens 3 500 et 1 500 des prefabs (relus : justes).

