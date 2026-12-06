# Recherche préalable : hub modulaire à extensions discrètes

> 01/12/2026. Préalable au plan « hub modulaire » (design.md modules 10 et 13, plans 007, 008, 010).
> Question de fond : un bâtiment à nous, panneau simple, accès piéton, rails sur le modèle, et des
> extensions de quelques mètres (une voie, une grue, des conteneurs) rattachées au parent sans route.
>
> Marqueurs : **[V]** vérifié (source lue, citée) · **[S]** supposé, à confirmer en jeu.
> `DEC` = `~/Documents/dev/cs2-decompile/src/Game/<Namespace>/<Type>.cs:ligne`.
> `LOC` = `Locale.cok` du jeu (`en-US.loc`, zip lisible hors jeu). `TIGON` = pack « TO Rail Asset Pack »
> (133250), dont les `.Prefab` sont du JSON lisible (zip `.cok`, hors dépôt).

## 0. Résumé et version

**Décompilé 1.6.2f1, jeu installé 1.6.4f1** (`Cities2_Data/app.info`). Aucun diff possible sans
re-décompiler : sur la 1.6.4f1 j'ai seulement confirmé que les chaînes et identifiants clés existent encore
dans `Managed/Game.dll` (`Assets.UPGRADE_NAME[`, `Assets.UPGRADE_DESCRIPTION[`, `thumbnail://ThumbnailCamera/`,
`ThumbnailCache`, `GetThumbnail`, `ConnectionWarningSystem`, `CalculateUpgradeRangeValues`,
`ValidateSubPlacement`, `ValidateUpgrade`, `FilterOutUpgrades`, `GetUpgradable`, `UpdateSubNets`, `CheckSnapLine`,
`m_ExternalLot`, `m_MaxPlacementDistance`, `m_ForbidMultiple`). Présence seulement, pas comportement. Les notes
de la 1.6.4f1 (10/11/2026) parlent de la centrale hydro, de performance et du chargement des mods, rien sur les
prefabs. **Avant de coder** : re-décompiler 1.6.4f1 puis `git diff` sur les fichiers cités ci-dessous.

Les prefabs vanilla ne sont **pas lisibles hors jeu** [V] : les 24 `.cok` du jeu ne contiennent aucun `.Prefab`
de bâtiment (seul `Prefabs_FreeUpdate02.cok` en a, 131 accessoires de parcs). Sont lisibles : la locale
(`Locale.cok`), les atlas de vignettes (`Blob.cok`), les icônes SVG (`Content/Game/UI/Media/Game/Icons/`) et les
prefabs JSON de Tigon (clones de vanilla). Pour la composition exacte d'un prefab vanilla, il faut un dump en
jeu (voir § 7).

Conclusions utiles au plan :

1. Il existe **deux familles d'extension** (§ 1.1). Celle qui répond au souhait de l'humain est
   `BuildingExtensionPrefab` + `ServiceUpgrade` : posée en un clic par `UpgradeToolSystem`, sans lot, sans
   route, sans placement, avec voie et arrêt en sous-éléments. Limite : position **fixe** par rapport au parent.
2. Nos échecs de recette ont des causes lisibles dans le code (tableau § 0.1) : ce sont des effets de bord du
   **clonage d'un prefab entier** (Tigon puis `CargoTrainTerminal01`), pas de la mécanique d'extension.
3. Construire « à nous » = **dériver sélectivement** (créer un `BuildingPrefab` neuf et lui ajouter seulement les
   composants voulus, en réutilisant par référence marqueurs, arrêt, réseaux et surfaces trouvés par nom), au lieu
   de `Clone()` puis `Remove()`.
4. Vignettes : le jeu **ne rend aucune vignette à l'exécution** ; sans `UIObject.m_Icon`, un prefab de nouveau nom
   a une vignette vide. Il faut une icône (`coui://`) pour chaque asset et chaque extension.

### 0.1 Échecs de recette du 06/10 et cause lue dans le code

| Constat | Cause (fait) | Statut |
|---|---|---|
| Nom « Mini Train Oil Station » | Le clone garde `Localization{m_LocalizationID}` ; `NameSystem.GetId` renvoie cet id **avant** `Assets.NAME[<prefab>]` (`DEC Game.UI/NameSystem.cs:390-428`) ; le JSON Tigon porte `"Localization":{"m_LocalizationID":"Mini Train Oil Station"}` | [V] |
| Entreprise « Lifebelt Petroleum », stock pétrole brut 20/20 t | Le gabarit Tigon porte `BuildingProperties{m_AllowedStored:[16,17]}` et `CompanyObject{m_SelectCompany:true, 5 sociétés}` ; `BuildingProperties` ajoute `Renter`, `IndustrialProperty`, `StorageProperty`, `PropertyToBeOnMarket` (`DEC Game.Prefabs/BuildingProperties.cs:34-37, 48-82`) : le hub est aussi un **bien à louer** où une société de stockage emménage (brand via `CompanyObject`, `CompanyObject.cs:32-45`) | composants [V], chaîne d'affichage du panneau [S] |
| Extensions = gare 38x17 qui « exige une route » (« pas d'accès par voiture ») | Pour une extension de type bâtiment, `ConnectionWarningSystem` alerte (icônes « No car / pedestrian / cargo access ») quand les voies de ses marqueurs et arrêts ne rejoignent pas le réseau, dès que le parent exige route ou accès (`DEC Game.Net/ConnectionWarningSystem.cs:596-617`). Le clone du terminal emporte les marqueurs route/cargo/piéton du terminal. `m_MaxPlacementDistance = 200` ajoute en plus le drapeau `RoadSide` (`BuildingInitializeSystem.cs:1092-1094`; `Station/CargoUpgradeCloner.cs:19-20`) | [V] code, [S] que ce soit exactement l'icône vue |
| Vignettes vides des extensions | § 3 : clone de nouveau nom, aucune image dans l'atlas, `m_Icon` vide | [V] |
| `Assets.UPGRADE_NAME[SolarpunkWastePlatform]` manquante | Le menu d'améliorations lit `Assets.UPGRADE_NAME/UPGRADE_DESCRIPTION`, pas `Assets.NAME` (`PrefabUISystem.cs:1512-1516`) ; `StationPlatformLocale` ne définit que NAME/DESCRIPTION | [V] |
| Hub : « pas d'accès piéton » | Non prouvé. Pistes dans le code : (a) `Remove<ObjectSubAreas>()` (`Hub/LocalHubBuildingSystem.cs:127`) retire les surfaces `NavigationArea` auxquelles marqueurs et arrêts se raccordent (§ 2.4) ; (b) marqueurs et chemin placés pour un lot 5x5 Tigon alors que le nôtre est 4x5 ; (c) une gare cargo seule est `RestrictedPedestrian` par défaut (`BuildingInitializeSystem.cs:477-495`) | [S] |
| Rails sous le sol du modèle | La courbe est locale (`y` ajouté à la hauteur du lot, § 2.3) ; le modèle plein couvre la voie à z = -14. Tigon place la voie à z = -16, au fond du lot, sous un auvent sans sol | [V] mécanique, [S] cause visuelle |
| Souterrain / urbain impossibles à poser | Non investigué ici | - |

## 1. ServiceUpgrade vanilla

### 1.1 Les deux familles d'extension (et une troisième, minimale)

| | `BuildingExtensionPrefab` (« extension ») | `BuildingPrefab` + `ServiceUpgrade` (« sous-bâtiment ») | `ObjectPrefab` nu + `ServiceUpgrade` |
|---|---|---|---|
| Outil de pose | `UpgradeToolSystem` : accepte un `ObjectPrefab` qui a `ServiceUpgrade` **sans** `PlaceableObjectData` (`DEC Game.Tools/UpgradeToolSystem.cs:141-153`) | `ObjectToolSystem` en mode `Upgrade` (`ObjectToolSystem.cs:3046-3066`) | `UpgradeToolSystem`, même règle |
| Placement | Aucun choix : point de contrôle = transform du parent + `BuildingExtensionData.m_Position` (`UpgradeToolSystem.cs:255-271`) ; un clic | Collé au côté du lot du parent (`Snap.OwnerSide`, `ObjectToolSystem.cs:1088-1124`), glissement le long du côté limité par `m_MaxPlacementOffset` (défaut : largeur du lot - 1) ; avec `m_MaxPlacementDistance != 0` : libre dans un rayon (rectangle arrondi autour du parent, `BuildingUtils.cs:714-731`), erreur `LongDistance` sinon (`Game.Objects/ValidationHelpers.cs:2072-2110`) et drapeau `RoadSide` ajouté (`BuildingInitializeSystem.cs:1092-1094`) | Idem extension |
| Lot | Aucun lot propre si `m_ExternalLot=false` : limites tirées du ou des lots parents (`BuildingInitializeSystem.cs:951-990`) ; le terrassement de l'extension élargit même la zone aplanie du parent (`BuildingUtils.cs:538-601`). `m_ExternalLot=true` : lot propre à `m_Position` (+ `m_OverrideLotSize`), aplani à part | Lot propre `m_LotWidth x m_LotDepth`, entité `Building` avec `Owner` = parent | Aucun |
| Route | Aucune : n'est pas un `Building`, `ConnectionWarningSystem` l'ignore (`ConnectionWarningSystem.cs:596`) | `NoRoadConnection` posé d'office, sauf amélioration de portail ou à couverture de service (`BuildingInitializeSystem.cs:156-183`), `OwnerSide` ajouté (`:1088-1091`) ; **mais** alertes d'accès si le parent exige route/accès (`ConnectionWarningSystem.cs:608-617`) | Aucune |
| Doublons | Un seul **de chaque prefab d'extension** par parent, plusieurs extensions différentes possibles (correction du 01/12, `UpgradeMenuUISystem.cs:348-363` ; `ForbidMultipleUpgrades` : `BuildingExtensionData` présent, `ObjectToolSystem.cs:3597-3610`, `UpgradeMenuUISystem.cs:366-377`) ; erreur `AlreadyUpgraded` (`Game.Buildings/ValidationHelpers.cs:49-70`) | Plusieurs, sauf `m_ForbidMultiple` | Idem |
| Affichage dans le panneau du parent | liste « extensions » (`UpgradesSection.cs:108-224`, entités `Extension`) | liste « sous-bâtiments » | idem extension |

Autres faits :
- `ServiceUpgrade.m_Buildings` : hôtes acceptés ; `LateInitialize` ajoute `ServiceUpgradeBuilding` à l'extension et appelle
  `BuildingPrefab.AddUpgrade` sur chaque hôte, qui crée son buffer `BuildingUpgradeElement` et rafraîchit son
  archétype (`DEC Game.Prefabs/ServiceUpgrade.cs:74-91`, `BuildingPrefab.cs:81-96`). Les hôtes peuvent être
  vanilla ou à nous (références de prefab).
- Les extensions ne sont **pas dans la barre d'outils** : `FilterOutUpgrades` (`ToolbarUISystem.cs:417`). Elles
  apparaissent dans le menu d'améliorations du parent (`UpgradeMenuUISystem.BindUpgrades:273-337`) et dans son
  panneau (`UpgradesSection`).
- Coût : `ServiceUpgradeData.m_UpgradeCost` (devis temporaire des extensions, `GenerateObjectsSystem.cs:994-1006`),
  recopié dans `PlaceableObjectData.m_ConstructionCost` pour un sous-bâtiment (`BuildingInitializeSystem.cs:1120`).
  Entretien : `ServiceConsumption.m_Upkeep > 0` ajoute `ServiceUpkeepData` (`ServiceUpgrade.cs:41-55`).
- Pose et retrait greffent / retirent sur le parent les composants des `IServiceUpgrade` de l'extension
  (`ServiceUpgradeSystem.cs:138-156` et `:158-235`). Le retrait gère aussi une extension dont le prefab a disparu
  (retrait du mod) : il balaye alors tous les prefabs d'amélioration (`:181`). [V code, S en jeu]
- Implémentent `IServiceUpgrade` (donc greffables) : `CargoTransportStation`, `GarbageFacility`,
  `TransportStation`, `TransportDepot`, `ParkingFacility`, `PostFacility`, `CityServiceBuilding`,
  `ServiceConsumption`, `Workplace`, `Pollution`, `LocalEffects`, `PowerPlant`, `School`, `Hospital` et d'autres
  (liste : `grep IServiceUpgrade` dans `Game.Prefabs`).
- Il existe aussi `BuildingModules` (liste de `PrefabBase` affichés dans le menu d'améliorations, `UpgradeMenuUISystem.cs:305-318`) :
  non exploré.

### 1.2 Composants minimaux d'une extension

[V] par `DEC` et par deux mods qui la construisent en code (§ 5).

- Classe : `BuildingExtensionPrefab` (créée par `PrefabBase.Create<T>(nom)`, `PrefabBase.cs:417`), `m_Meshes` vide
  accepté, `m_ExternalLot=false`.
- `ServiceUpgrade` : `m_Buildings`, `m_UpgradeCost`, `m_ForbidMultiple` (inutile pour une extension, déjà forcé).
- `UIObject` **obligatoire** : sans `UIObjectData`, l'extension n'apparaît ni dans le menu ni dans le panneau
  (`UpgradeMenuUISystem.cs:293`, `UpgradesSection.cs:120, 154`). `m_Group = null` est correct
  (`UIObject.cs:67-84` accepte). `m_Icon` doit être renseignée (§ 3), `m_Priority` ordonne la liste.
- Facultatifs : `ServiceConsumption` (entretien), `Workplace`, sous-composants `ObjectSubNets`,
  `ObjectSubObjects`, `ObjectSubLanes`, `ObjectSubAreas`, maillages.
- `PrefabSystem.AddPrefab` ne crée que l'entité ; `Initialize/LateInitialize` tournent au tick suivant
  (source : commentaire du spike CivicSurvival, cohérent avec `ServiceUpgrade.LateInitialize`).

### 1.3 Partage stockage et fonctions avec le parent

- `CargoTransportStation` en extension (`ServiceUpgrade` présent) ne crée pas son stockage : `GetUpgradeComponents`
  greffe `StorageCompany`, `Resources`, `TradeCost`, `StorageTransferRequest` (+ `TransportCompany`) sur le parent
  (`CargoTransportStation.cs:51-64, 74-86`). Elle exige un `StorageLimit` (`:18`).
- Les systèmes lisent les `*Data` sur le prefab du parent puis additionnent les extensions
  (`StorageCompanySystem.cs:264-269`, `UpgradeUtils.CombineStats`) : un parent sans `StorageLimitData` ni
  `StorageCompanyData` plante l'indexation. **Pour un parent à nous c'est sans objet** (il les porte) ; pour des
  hôtes vanilla (gares voyageurs, incinérateurs) le mod continue de leur greffer des données neutres
  (`Station/CargoUpgradeCloner.GiveNeutralCargoData`).
- Un arrêt de train de l'extension charge/décharge dans le **premier `StorageCompany` en remontant les `Owner`**
  (`TransportTrainAISystem.cs:1199-1214`) : une extension qui ne porte qu'une voie et un arrêt cargo suffit si le
  parent a le stockage. Un arrêt = un seul type d'accès (`TransportStop.cs:12-40`, `WaypointConnectionSystem.cs:525-548`).
- `GarbageFacility` en extension : même mécanique (`GarbageFacility.cs:18, 61-70`), données lues sur le prefab du
  parent (`GarbageFacilityAISystem.cs:227-234`).

### 1.4 Exemples d'extensions avec voies ferrées ou sous-réseaux

Noms vanilla attestés par `LOC` (clés `Assets.UPGRADE_NAME[...]` : `CargoTrainTerminal01 Extra Tracks`,
`CargoTrainTerminal01 Storage Warehouse`, `CargoHarbor01 Railway Connection`, `CargoHarbor01 Cargo Cranes`,
`CargoHarbor01 Warehouses`, `Airport01 Cargo Terminal`, `TrainStation01 Extra Platforms / Services / Subway Interface /
Taxi Stop`, `RailYard01 Extra Rails`). Leur structure n'est lisible que par les **clones Tigon** (suffixe NE) et par
d'autres extensions Tigon, JSON dans `TIGON` [V pour Tigon, S pour la parenté exacte avec le vanilla] :

| Prefab Tigon | Type | Contenu | Remarque |
|---|---|---|---|
| `TO_MediumTrainFreightYard02 Extra Track` | `BuildingExtensionPrefab`, interne, sans maillage, 3 500 | **1 voie** (`Train Track`, x -140 à +140, y -0,1, z -21) + **1 arrêt** (`Integrated Cargo Train Stop`, même GUID `c51839c3…` que les autres) + `ServiceConsumption`, `Workplace` 2, `UIObject{m_Group:null}` | le plus petit exemple « une voie + un arrêt » |
| `CargoTrainTerminal01NE Extra Tracks` (clone de `CargoTrainTerminal01 Extra Tracks`) | extension interne, 35 000 | 1 voie, 12 sous-objets (arrêt, accès piétons, props), `ObjectSubLanes` de liaison, 1 maillage décalé de (40,0,0), `BuildingTerraformOverride` | modèle de l'extension de gare de fret vanilla |
| `CargoHarbor01 Railway Connection NE` | extension interne, 80 000, XP 200 | 2 voies (x -118 à +232, y 0) qui sortent du port, 9 sous-objets, 6 `ObjectSubLanes`, 7 `ObjectSubAreas` | modèle de la liaison ferroviaire d'un port |
| `CargoTrainTerminal01 Rail Extension` | **`BuildingPrefab` upgrade**, lot **38x1**, 60 000, `m_MaxPlacementDistance` 200 | 2 voies (x ±156, point commun au centre via `m_NodeIndex` [0,1] / [1,2]), 1 arrêt, 1 surface, aucun maillage | rail posé hors lot, sans route |
| `CargoTrainTerminal01NE Storage Warehouse` | `BuildingPrefab` upgrade, lot 16x12, 50 000 | 23 sous-réseaux, 151 sous-objets, `StorageLimit` | entrepôt en sous-bâtiment |

Tous portent `ServiceUpgrade` avec `m_Buildings` = le ou les parents, `m_MaxPlacementOffset` -1.

## 2. Construire un BuildingPrefab « à nous »

### 2.1 Partir de quoi

Trois voies, du plus au moins propre (avis [S]) :

1. **Prefab neuf** : `PrefabBase.Create<BuildingPrefab>(nom)` puis `AddComponent<…>()`. Aucun résidu d'un gabarit.
   Précédent : `Create<BuildingExtensionPrefab>` chez Mun River Power (§ 5). Obligation : retrouver par nom les
   prefabs de marqueurs, d'arrêt, de réseaux et de surfaces (§ 2.3) puisqu'on n'en hérite plus.
2. **Dérivation sélective** : prefab neuf + `AddComponentFrom(composant)` pour les seuls composants voulus d'un
   gabarit **vanilla** (`PrefabBase.AddComponentFrom`, `PrefabBase.cs:175-190`). C'est le conseil du plugin
   (partager les maillages par référence), et ce que fait Find It.
3. **Clone d'un petit module vanilla** puis retrait du superflu : DomeQdev/UndergroundParking clone un module vanilla
   (`BicycleParkingHall03 Side Entrance`) pour en faire une entrée de 1x2 avec deux `Pedestrian Spawn Location`,
   et `AutomatedParkingBuilding01` (parking vanilla) remaillé ; MultiSkyLinesII clone `EmergencyBatteryStation01`. Fonctionne, mais la
   liste des `Remove<>()` à maintenir grossit avec le gabarit (nous : 4 retraits, dont `ObjectSubAreas`, plus un tri
   des sous-objets).

`PrefabBase.Clone` copie les champs par JSON et **tous** les composants (`PrefabBase.cs:399-415`). Les prefabs
vanilla ne se lisent pas hors jeu : pour choisir un gabarit vanilla il faut le **dump en jeu** du § 7. Le gabarit
Tigon, lui, est dépendant d'un mod et porte les résidus du § 0.1 : à abandonner pour le hub.

### 2.2 Composants d'un bâtiment de service (fait vs à décider)

| Besoin | Composant | Fait |
|---|---|---|
| Lot, accès | `BuildingPrefab{m_LotWidth, m_LotDepth, m_AccessType}` | `BuildingPrefab.cs:21-27` ; ajoute `BuildingData`, `PlaceableObjectData` (`:31-39`) |
| Apparence | `m_Meshes` (`ObjectMeshInfo[]`, nos modèles importés par nom) | partage par référence, plan 010 |
| Pose et coût | `PlaceableObject{m_ConstructionCost}` | `PlaceableObject.cs` |
| Service, budget | `ServiceObject{m_Service}` + `CityServiceBuilding` + `ServiceConsumption` (entretien, énergie, eau, déchets) | `ServiceObject.cs`, `CityServiceBuilding.cs` |
| Barre d'outils | `UIObject{m_Group = UIAssetCategoryPrefab, m_Priority, m_Icon}` | § 2.5 |
| Gare cargo | `CargoTransportStation{m_TradedResources, transports, m_TransportInterval}` + `StorageLimit` | `CargoTransportStation.cs` |
| Emplois | `Workplace` | **attention** : voir ci-dessous |
| Voies, arrêt, marqueurs, surfaces | `ObjectSubNets`, `ObjectSubObjects`, `ObjectSubAreas`, `ObjectSubLanes` | § 2.3 et 2.4 |
| Déblocage | `Unlockable` (absent = disponible d'emblée), `UnlockOnBuild` | à décider |

**Piège route** : pour un bâtiment qui n'est ni amélioration ni constructible spontané, `RequireRoad` est posé dès
qu'il a des travailleurs (`m_MaxWorkers > 0`, `BuildingInitializeSystem.cs:245`), des déchets (`GarbageAccumulation > 0`,
`:236`), de l'électricité, de l'eau ou des égouts non fournis par ses propres sous-réseaux
(`(layer & ~layer2) != 0` → `RequireRoad`, `:281-283`) ; sinon une gare cargo, un parking ou un parc reçoit
`RequireAccess` (`:285-287`). Sans arête de route : avertissement `NoRoadAccess`
(`Game.Buildings/ValidationHelpers.cs:14-32`, sévérité Warning). Un hub avec employés demande donc une route : choix de
conception, à trancher.

**Panneau simple** : les sections du panneau dépendent des composants présents. `CompanySection` et `StorageSection`
s'appuient sur `Renter`/`BuildingPropertyData` et les données de la société locataire
(`CompanyUIUtils.cs:12-31`, `StorageSection.cs:75-150`) ; sans `BuildingProperties` ni `CompanyObject`, le hub n'est
qu'une gare cargo : la section stockage affiche alors un stock cargo (`StorageSection.cs:86-89`), et
`TradedResourcesSection` reste masquée dès que l'entité porte `StorageCompany` (`TradedResourcesSection.cs:28-30`). Le titre vient de `Assets.NAME[<nom du prefab>]` **si le prefab n'a pas de `Localization`**
(`NameSystem.cs:390-428`).

### 2.3 Voies ferrées dans un bâtiment

- Mécanisme : `ObjectSubNets.m_SubNets` (`ObjectSubNetInfo` : `m_NetPrefab`, `m_BezierCurve` locale, `m_NodeIndex`,
  `m_ParentMesh`, `m_Upgrades`, `DEC Game.Prefabs/ObjectSubNetInfo.cs`). Les segments qui partagent un `m_NodeIndex`
  se raccordent en un nœud (position = moyenne des extrémités, `ObjectToolBaseSystem.cs:1737-1770`). Autorisé sur
  `BuildingPrefab` et `BuildingExtensionPrefab` (`ObjectSubNets.cs:7-12`).
- Génération : seulement à la création de l'objet (`flag = original == Entity.Null`, `:1736`), par `CreateSubNet`.
  Hauteur : si la voie est « aplanissante » et que l'objet a un lot, `NetUtils.AdjustPosition(..., lotInfo)` colle à
  la hauteur du lot puis **ajoute `y` de la courbe** ; sinon relief du terrain + `y` (`:1590-1630`). Exemples Tigon :
  voie de surface à y -0,25 (`Mini Train Oil Station`), -0,2 à 0, -0,1 ; souterrain à y -20 (plan 010).
- Raccordement au joueur : les extrémités sortent du lot (Tigon : ±24 pour un lot de 40 m ; ±140 à ±156 pour les
  extensions). Le joueur tire sa voie vers ce nœud libre avec l'outil réseau (NetToolSystem sait s'accrocher à des
  nœuds possédés, `NetToolSystem.cs:500-540`). [S] pour notre cas, aucune alerte de raccord relevée à la recette 05/10.
- Arrêt : sous-objet `Integrated Cargo Train Stop` posé **sur** la voie (Tigon : à 0,1 m de l'axe). Il se rattache à la
  voie voisine par `WaypointConnectionSystem` (lanes de connexion des surfaces et réseaux du propriétaire,
  `:470-560`). [V pour le principe, S pour la tolérance de position]
- Noms de prefabs vanilla utiles (clés `LOC`, `Assets.NAME[…]`, trouvables par nom) :
  arrêts `Integrated Cargo Train Stop`, `Integrated Passenger Train Stop` ; marqueurs `Cargo Loading Location`,
  `Car Spawn Location`, `Car Access Location`, `Restricted Spawn Location`, `Pedestrian Access Location`,
  `Pedestrian Spawn Location`, `Train Spawn Location` ; réseaux `Invisible Pedestrian Path`,
  `Invisible Car Path - 1xTwoway` (et variantes), `Invisible Road Path - …`, `Oneway Train Track`, `Double Train Track`
  (la voie double sens se nomme sans doute `Train Track`, non attesté par `LOC`). Surfaces : `Clip Surface` (cité par
  UndergroundParking), les autres noms ne sont pas lisibles hors jeu.

### 2.4 Accès piéton et route : ce que le jeu vérifie

- Un arrêt ou un marqueur d'apparition se raccorde aux **voies de connexion des surfaces** du propriétaire
  (`NavigationArea` sur `LotPrefab`/`SpacePrefab`, `Game.Prefabs/NavigationArea.cs:7-45`,
  `Game.Net/LaneConnectionSystem.cs:767-800`, `Game.Routes/WaypointConnectionSystem.cs:470-560`). Ces surfaces
  viennent de `ObjectSubAreas`. Retirer `ObjectSubAreas` retire donc les voies de connexion [S : à confirmer en jeu
  par l'absence d'alerte une fois les surfaces rendues].
- Les icônes « pas d'accès piéton / voiture / cargo / train » sont des **notifications d'exécution**, pas des erreurs
  de pose (`ConnectionWarningSystem`, `TrafficConfigurationPrefab`). Textes `LOC` : « No pedestrian access : A
  pedestrian path connection is required », « No car access : The road does not reach the vehicle entry or exit
  point », « No cargo vehicle access », « No train access ». Le tutoriel vanilla (`LOC`, `UpgradeTutorialPedestrianAccess`)
  dit que les sous-bâtiments posés hors de la zone ou loin de la route demandent **des chemins piétons**.
- Pour une extension interne (`BuildingExtensionPrefab`), aucune de ces alertes n'est levée (§ 1.1). C'est la voie
  qui contourne le problème « extension qui exige une route ».
- Les erreurs de pose `NoRoadAccess` / `NoPedestrianAccess` pour des sous-objets viennent de `ValidateNetObject`
  (objets « net » avec `m_RequireRoad` / `RequirePedestrian`, `Game.Objects/ValidationHelpers.cs:2155-2230`) et de
  `ValidateStop` (arrêts posés comme objets de réseau, `Game.Routes/ValidationHelpers.cs:72-130`) : les arrêts
  intégrés à un bâtiment n'y sont pas soumis.
- Restrictions par défaut : gare cargo seule = `RestrictedPedestrian` ; gare voyageurs = ni piéton ni route
  restreints (`BuildingInitializeSystem.cs:477-495`) ; effet sur le pathfinding : `RouteDataSystem.cs:156-230`.

### 2.5 Menu

Le groupe d'un asset est un `UIAssetCategoryPrefab` nommé comme la clé `SubServices.NAME[<nom>]` (ex.
`TransportationTrain`, `TransportationRoad`, `GarbageManagement`, `Administration`, `RoadsServices`…, liste dans
`LOC`) ; sa vignette de menu vient de son `UIObject.m_Icon` (`ImageSystem.GetIcon`, `ToolbarUISystem.cs:362-394`).
« Services publics » n'est pas un nom de groupe : choix à faire (`Administration` sous le menu « Police &
Administration », ou `GarbageManagement`…). `UIObject.LateInitialize` ajoute le prefab au groupe et débloque le
groupe (`UIGroupPrefab.AddElement`, déjà noté dans `jeu-mecaniques-utiles.md`).

## 3. Vignettes de menu

**Fait central [V]** : le jeu 1.6 ne rend plus de vignette à l'exécution.

- `ImageSystem.GetThumbnail(prefab)` (`DEC Game.UI/ImageSystem.cs:101-116`) renvoie `UIObject.m_Icon` si elle n'est
  pas vide (`GetIcon`, `:61-68`, via `UIExtensions.ResolveUri`), sinon
  `thumbnail://ThumbnailCamera/<Type>/<Nom>[/<hash>]?width=128&height=128` (`PrefabBase.thumbnailUrl:32`,
  `PrefabID.ToUrlSegment:59-68`). Ce chemin sert la barre d'outils **et** le menu d'améliorations
  (`ToolbarUISystem.BindAsset:436-473`).
- `GameUIResourceHandler.TryThumbnailRequestAsync` (`:299-375`) retrouve le prefab (`PrefabSystem.TryGetPrefab`)
  puis `ThumbnailCache.GetThumbnail` (`Game.UI.Thumbnails/ThumbnailCache.cs:221-230`) qui ne fait **qu'une recherche**
  dans un cache de clés `(nom du prefab, largeur, hauteur)`, rempli par les `AtlasAsset` de la base d'assets
  (`LoadAtlas:162-175`). Aucune caméra, aucun rendu. `Blob.cok` contient `Builtin.Atlas` dont les images portent le
  **nom des prefabs vanilla** (`CargoTrainTerminal01`, `CargoTrainTerminal01 Extra Tracks`, `CargoHarbor01 Railway
  Connection`, `TrainStation01 Extra Platforms`…, vérifié par `strings`).
- Conséquences [V] : un prefab **renommé ou créé par clone** n'a pas d'image ; un prefab dont `m_Icon` pointe vers un
  fichier absent non plus ; déplacer ou masquer un prefab (changer `UIObject.m_Group`, vider `UIGroupElement`) ne
  change rien à sa vignette. Les « deux vignettes vides de l'onglet Train » ne s'expliquent donc pas par notre
  déplacement : ce sont des assets sans image dans l'atlas (assets de mods, ou clones). [S] sur lesquels : à
  identifier par le diagnostic du § 7.
- **Fournir la sienne** : `uiObject.m_Icon = "coui://…"` (le test `ResolveUri` laisse passer tout ce qui n'est pas
  `assetdb://<hôte>/…`). Deux hôtes : `coui://ui-mods/images/<fichier>` (déjà utilisé par `Rail/RailTabIcons.cs`,
  dossier `images` du mod, **vérifié par l'humain** à la recette du 06/10), ou un hôte propre
  `UIManager.defaultUISystem.AddHostLocation(hôte, dossier, shouldWatch:false)` (Lille Bouches, `Icons.cs`).
  Les icônes SVG du jeu sont aussi utilisables telles quelles (`Media/Game/Icons/<nom>.svg` : `CargoTrain`,
  `CargoTrainStop`, `DeliveryVan`, `Garbage`, `WasteRecycling`, `ZoneIndustrialWarehouses`, `TrainStop`, `CargoTruck`…).
- Alternative pour un clone : recopier la vignette de l'original, `uiObject.m_Icon = ImageSystem.GetThumbnail(gabarit)`
  (technique d'AdvancedBuildingControl, `StaticPloppableBuilder.cs:416-434`, GPL : lecture seule). Utile pour les
  clones vanilla qu'on garde, inutile pour nos modèles.
- Format conseillé [S] : PNG 128x128 ou SVG ; Tigon livre un `.png` par prefab dans son pack et pointe
  `m_Icon` vers `assetdb://Global/<guid>`.

## 4. Locales

Clés (anglais, `PrefabUISystem.GetTitleAndDescription`, `DEC Game.UI.InGame/PrefabUISystem.cs:1498-1531`) [V] :

| Prefab | Titre | Description |
|---|---|---|
| Bâtiment ou asset ordinaire | `Assets.NAME[<nom>]` | `Assets.DESCRIPTION[<nom>]` |
| Prefab qui a `ServiceUpgrade` (menu d'améliorations, panneau, nom de l'instance) | `Assets.UPGRADE_NAME[<nom>]` | `Assets.UPGRADE_DESCRIPTION[<nom>]` |
| `UIAssetCategoryPrefab` (onglet) | `SubServices.NAME[<nom>]` | `Assets.SUB_SERVICE_DESCRIPTION[<nom>]` |
| `UIAssetMenuPrefab`, `ServicePrefab` | `Services.NAME[<nom>]` | `Services.DESCRIPTION[<nom>]` |
| Prefab manquant | nom obsolète | `Assets.MISSING_PREFAB_DESCRIPTION` |

- **Définir aussi `Assets.NAME[<nom>]` pour une extension** : l'interface s'en sert pour les infobulles de la barre
  d'outils et des listes (`ui/index.js` : `Assets.NAME, { hash: e.name }`, lignes 81009, 82344, 91575, 92425).
  Le vanilla définit les deux clés avec des textes différents (`LOC` : `UPGRADE_NAME[CargoTrainTerminal01 Storage
  Warehouse]` = « Storage Warehouse », `NAME[…]` = « Cargo Train Terminal Storage Warehouse »).
- Le titre de **l'instance** posée : `NameSystem.GetId` (`Game.UI/NameSystem.cs:390-428`) prend `Localization.m_LocalizationID`
  s'il y a ce composant, sinon le titre ci-dessus. Pour une société locataire (`CompanyData`), c'est la marque.
- Enregistrement : `localizationManager.AddSource("en-US", new MemorySource(dictionnaire))`, comme
  `Hub/LocalHubLocale.cs`. Mun River Power enregistre pour chaque prefab NAME, DESCRIPTION et, si `ServiceUpgrade`,
  UPGRADE_NAME/UPGRADE_DESCRIPTION, sous deux formes (`<nom>` et `<Type:nom>`, `uiTag`) : la seconde n'a pas servi à
  nos besoins, [S] qu'elle serve.
- Les clés ne se localisent qu'une fois la langue active chargée : enregistrer au démarrage du mod, comme aujourd'hui.

## 5. Comment des mods publics le font

Licences à respecter (`docs/references/mods-existants.md`) : MIT = réutilisable ; **sans licence, GPL, NOASSERTION =
lecture seule**.

| Dépôt | Licence | Fichiers | Ce que ça montre |
|---|---|---|---|
| [objn/cities-skylines-2-mod-mun-river-power](https://github.com/objn/cities-skylines-2-mod-mun-river-power) (maj 13/11/2026) | MIT | `src/MunRiverPower/SpillwayUpgradeSystem.cs`, `FishPassageUpgradeSystem.cs`, `Mod.cs:52-92` | **Le modèle de notre extension** : `PrefabBase.Create<BuildingExtensionPrefab>`, `m_Meshes` vide, `m_ExternalLot=false`, `ServiceUpgrade{m_Buildings, m_ForbidMultiple, m_UpgradeCost}`, `ServiceConsumption`, `UIObject{m_Icon = Media/Game/Icons/….svg, m_Group = null}`, `AddPrefab`, ajout dynamique de `BuildingUpgradeElement` aux hôtes, clés de locale NAME + UPGRADE_NAME. Enregistré dans `OnUpdate` quand l'hôte existe |
| [Theorist100/CivicSurvival-public](https://github.com/Theorist100/CivicSurvival-public) (maj 15/09/2026) | NOASSERTION | `CivicSurvival/Domains/GridWarfare/Prefabs/HiddenFactoryUpgradePrefab.cs` | Spike documenté sur le décompilé 1.5.5 : un `ObjectPrefab` **nu** avec `ServiceUpgrade` est accepté par `UpgradeToolSystem` ; `UIObject` obligatoire ; groupe nul toléré ; `AddPrefab` ne fait que créer l'entité. Confirme § 1 |
| [DomeQdev/cs2mods](https://github.com/DomeQdev/cs2mods) (maj 01/11/2026) | aucune | `UndergroundParking/ParkingPrefabSystem.cs` | Bâtiment de service **autonome** + sous-bâtiments ServiceUpgrade, tous clonés de **petits modules vanilla** (`BicycleParkingHall03 Side Entrance`, `ParkingHall02`) puis remaillés ; marqueurs pris par nom (`Pedestrian Spawn Location`, `Car Garage Location`), réseaux `Invisible Car Path`, surfaces `Clip Surface`, icônes d'un hôte `coui`. Écrit en commentaire : « le jeu ne donne aucune connexion routière aux modules (NoRoadConnection sauf portail ou couverture de service) », ce que `BuildingInitializeSystem.cs:156-183` confirme |
| [totoc2428/cs2_mod-lille_bouches](https://github.com/totoc2428/cs2_mod-lille_bouches) (maj 29/11/2026) | aucune | `Integration/EntranceUpgrades.cs`, `Integration/Icons.cs` | Clone d'une petite amélioration d'un autre mod, remplace maillage et lot, **reconstruit `ObjectSubNets`** (chemin piéton recalé), ne garde que marqueurs et points d'apparition, retire `ObsoleteIdentifiers`, `ActivityLocation`, `AssetPackItem` (une entrée vide fait planter le navigateur de l'éditeur), `BuildingTerraformOverride` si le lot change. Icônes PNG `coui://lillebouches/icons/<Prefab>.png` via `AddHostLocation` |
| [qstar-inc/cities2-AdvancedBuildingControl](https://github.com/qstar-inc/cities2-AdvancedBuildingControl) (maj 30/11/2026) | GPL-3.0 | `Systems/StaticPloppableBuilder.cs:281, 416-434` | `CreateInstance<BuildingPrefab>` ; `m_Icon = ImageSystem.GetThumbnail(original)` pour qu'un clone garde la vignette de l'original |
| [apavarino/MultiSkyLinesII](https://github.com/apavarino/MultiSkyLinesII) | aucune | `Code/Systems/ExchangeHubPrefabBootstrapSystem.cs` | `DuplicatePrefab(EmergencyBatteryStation01)`, retrait des exigences de déblocage ; déjà cité dans `modding-linux.md` |
| TIGON (133250, Tigon Ologdring) | actif propriétaire | `.cok` → `*.Prefab` JSON | Meilleure documentation de la structure vanilla (extensions voie + arrêt, `Rail Extension`) ; lecture seule |

Autres pistes du catalogue du plugin (`cs2-modding-setup/references/mod-catalog.md`, 1.5.2) : Find It (dérive
des centaines de prefabs en ne copiant que quelques composants, partage des maillages), Road Builder (clone par nom
littéral, rattache service et UI), Extra Assets Importer (construit des bâtiments à l'exécution). Non relus ici.

## 6. Écarts avec notre base de connaissances

- `docs/references/base-connaissances/README.md` cite le plugin **cs2-modding 1.2.0** et ses dossiers
  `references/technique` et `references/mechanics` ; l'installé est la **1.5.2** et n'a plus ces dossiers (seulement
  `SKILL.md` et quelques références). Les renvois « lire dans le plugin » de la base sont à revoir.
- `docs/references/base-connaissances/jeu-mecaniques-utiles.md` (« Améliorations de service ») ne distingue pas
  extension et sous-bâtiment : à compléter avec le § 1.1 ci-dessus.
- `docs/plans/008-gare-mixte.md` écrit que les quais sont des `BuildingPrefab` clonés « comme Tigon `Rail Extension` » :
  c'est exact, mais Tigon en fait des bandes de **lot 38x1** sans route ni marqueurs ; nous avons cloné le terminal
  entier (38x17, marqueurs, surfaces).

## 7. Reste à vérifier en jeu (et diagnostics proposés)

Aucune de ces vérifications n'a été faite : le jeu n'a pas été lancé.

1. **Dump des gabarits vanilla** au pré-chargement, par nom (`CargoTrainTerminal01`, `CargoTrainTerminal01 Extra Tracks`,
   `CargoHarbor01 Railway Connection`, `TrainStation01 Extra Platforms`, `IncineratorPlant*`) : liste des composants,
   des sous-objets (nom, type, position), des réseaux, des surfaces (nom du prefab de surface, a-t-elle un
   `NavigationArea` ?), pour dériver sans deviner. Même dump pour `Pedestrian Access Location`.
2. **Vignettes** : balayer `UIGroupElement` des catégories (Train, nos extensions) et loguer, pour chaque prefab,
   `ImageSystem.GetThumbnail(prefab)` et si `GameManager.instance.thumbnailCache.GetCachedThumbnail(new
   ThumbnailCache.ThumbnailKey(prefab.name, 128, 128))` est nul : donne la liste exacte des vignettes vides.
3. **Extension interne, un clic** : créer en code une `BuildingExtensionPrefab` (voie + arrêt cargo, sans maillage),
   la poser sur notre bâtiment ; vérifier : pas d'alerte d'accès, le train s'arrête, le stock du parent monte, retrait
   propre par démolition. C'est le test qui tranche la décision de conception du plan.
4. **Parent à nous sans route** : déchets et employés exigent une route (§ 2.2) ; décider si le hub n'a pas
   d'employés ni de déchets (alors `RequireAccess`) ou s'il exige une route.
5. **Retrait du mod** : extension manquante démolie, composants greffés retirés (`ServiceUpgradeSystem.cs:158-235`
   prévoit le cas) [S].
6. **Position fixe de l'extension** : valide pour notre propre bâtiment (emplacements connus), pas pour des hôtes
   vanilla variés (gares, incinérateurs). Pour ceux-ci, alternative : sous-bâtiment à **petit lot** (par exemple 3x2) avec
   `m_MaxPlacementDistance = 0` (collé au côté du parent, sans route, au choix du joueur).

## Questions de conception qui en découlent

1. Hôtes vanilla : extension interne à position fixe (un clic, pas de choix de côté) ou sous-bâtiment à petit lot
   collé au parent (choix du côté, un peu moins discret) ? Défaut : extension interne pour le hub à nous, petit lot
   pour les gares et incinérateurs vanilla.
2. Hub : employés et déchets (donc route obligatoire) ou aucun des deux ? Défaut : sans employés, sans déchets,
   accès piéton et cargo par marqueurs.
3. Menu : quel groupe pour « les services publics » ? Défaut : `Administration` s'il est visible sans condition de
   déblocage, sinon notre propre onglet.
4. Icônes : SVG du jeu (gratuit) ou PNG 128x128 faits pour le mod ? Défaut : SVG du jeu pour les extensions, PNG
   pour le hub.
