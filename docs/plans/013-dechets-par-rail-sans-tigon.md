---
status: done
created: 2026-12-06
updated: 2026-12-08
---

# Plan 013 : les déchets, une marchandise de plus, sans Tigon

## Ce que tu verras en jeu

- Le Local Hub a ses propres **bennes**, qui collectent le quartier et vident au hub (déchets au panneau).
- Incinérateurs, décharges, recyclage : amélioration **« Embranchement ferroviaire »** = une voie collée à l'arrière
  du lot et un arrêt, au lieu d'une gare de marchandises entière.
- Ligne cargo hub → embranchement : le train charge les déchets dans des **wagons du mod** (sans Tigon) et les vide
  à l'incinérateur, qui les traite.

## Objectif

Agenda `agenda-plan-013-dechets-marchandise-sans-tigon` (accord de Michaël, 06/12). V1 = la chaîne
« benne → hub → train → incinérateur » sans aucun asset Tigon. Michaël travaille en autonomie de Claude
l'après-midi du 06/12 : défauts posés par Claude, **à valider au débrief de 20 h** (Décisions, ci-dessous).

## Contexte (recherches du 06/12, décompilé 1.7.0f1)

- **Wagon** : la composition d'un train cargo ne regarde pas les ressources ; à quai, chaque wagon vide est remplacé
  par un wagon qui porte la ressource à charger (`TransportTrainAISystem.cs:971-1040`,
  `TransportTrainCarriageSelectData.SelectCarriagePrefab`, requête vivante, sans liste à référencer). Sans wagon
  Garbage, la demande est abandonnée sans erreur. Recette : cloner `TrainCargoCar01` (`PrefabBase.Clone`), retirer
  `ObsoleteIdentifiers`, `CargoTransport.m_TransportedResources = [Garbage]`, ne jamais y mettre Food (ressource
  demandée par les dépôts, `TransportDepotAISystem.cs:550`).
- **Train** : seul l'équilibrage des gares (`StorageCompanySystem`, export au-dessus de min(0,8·L, 200 000),
  import en dessous de min(0,5·L, 100 000) avec ligne connectée, lots de 30 000) charge un train. Garbage doit être
  dans `m_TradedResources` **des deux bouts**. `GarbageTransferDispatchSystem` est routier seulement (correction des
  notes du plan 009 et de `jeu-mecaniques-utiles.md`).
- **Bennes** : une benne vide toujours chez son propriétaire (`GarbageTruckAISystem.cs:661-668`) : le hub doit avoir
  ses bennes (`GarbageFacility.m_VehicleCapacity`), `m_ProcessingSpeed` 0 (sûr, `:378`), `m_LongTermStorage` false
  (sinon le hub compte comme décharge).
- **Embranchement** : `CargoTransportStation` sur l'extension greffe le stockage sur l'hôte
  (`ServiceUpgradeSystem.cs:141-153`) ; l'hôte doit porter des données cargo neutres (`StorageCompanyData`,
  `StorageLimitData`, `CargoTransportStationData`), déjà fait par `CargoUpgradeCloner.GiveNeutralCargoData`.
  Le défaut actuel (gare entière qui apparaît) vient du clone de `CargoTrainTerminal01`.

## Décisions (défauts de Claude, à valider au débrief)

1. Hub : **3 bennes**, capacité déchets 200 000, aucun traitement. Garbage ajouté aux 11 ressources échangées,
   limite de stock gardée à 120 000 par ressource.
2. Embranchement : `BuildingExtensionPrefab` **à position fixe** (la pose libre `m_MaxPlacementDistance` n'existe que
   pour une amélioration à lot : `ObjectToolSystem.cs:1160-1175`, `BuildingInitializeSystem.cs:1096` ; une extension
   sans lot passe par `UpgradeToolSystem`). Donc **un prefab par type d'installation**
   (`SolarpunkWasteRailSiding <hôte>`), voie le long de l'arrière du lot de l'hôte, dépassant de 20 m de chaque côté.
   L'ancien prefab `SolarpunkWasteRailSiding` (clone de terminal, plan 009, jamais recetté) disparaît : un
   embranchement déjà posé devient un objet manquant. Coût 30 000, entretien 2 000, limite de stock 150 000 (game-designer : au-dessus du stock propre de l'hôte, contre le ping-pong).
3. Wagon : `SolarpunkGarbageCar`, clone du conteneur `TrainCargoCar01`, sans thème ni verrou.
4. Le quai fret du hub et l'embranchement partagent le code de construction voie + arrêt (`Rail/RailQuayBuilder`).
5. **Hors V1** (agenda) : gares fret vanilla avec petits transporteurs, gares vanilla qui acceptent les déchets,
   extensions des gares de voyageurs (plan 008, toujours clonées), retrait du module rail électrique, autres quais
   et stockages du hub.

## Étapes

- [x] A. `Rail/RailQuayBuilder.Build` → `BuildingExtensionPrefab` à position fixe (voie + arrêt depuis
  `CargoTrainTerminal01 Extra Tracks`), extrait de `LocalHubBuildingSystem.BuildFreightQuay` ; paramètres : nom,
  hôtes, coût, entretien, z de la voie, demi-longueur, icône.
- [x] B. Hub : `GarbageFacility` (bennes, sans traitement) + Garbage échangé ; description du hub dans
  `Hub/LocalHubLocale.cs` (`Assets.DESCRIPTION[SolarpunkLocalHub]`, en et fr).
- [x] C. Embranchement réécrit sur `RailQuayBuilder` + `CargoTransportStation` Garbage + `StorageLimit` ; hôtes
  inchangés (`GarbageFacilityData`, sans `CargoTransportStationData`, hors améliorations) ; données neutres sur les
  hôtes gardées. `CargoUpgradeCloner` ne sert plus qu'à `Station/` (plan 008).
- [x] D. Wagon `SolarpunkGarbageCar` (nouveau `Waste/GarbageWagonSystem`), un log au chargement.
- [x] E. `/simplify`, build Release.
- [x] F1. Test autonome (mode Claude, sauvegarde « Solarpunk test ») : bennes du hub qui sortent, déchets du hub qui
  montent ; prefabs créés (log), embranchement proposé sur un incinérateur.
- [ ] F2. Recette du soir : embranchement posé, ligne cargo hub → incinérateur (modèle de train automatique),
  train avec wagon du mod, stock de l'incinérateur qui monte.

## Dérive (06/12, test F1) et correctifs, à valider au débrief

Premier passage en jeu (« Solarpunk test », vitesse 3) :
- OK : 4 embranchements créés (un par taille de lot : 22x18, 17x15, 25x27, 19x16) et proposés dans le panneau
  « Améliorations » du centre de recyclage ; wagon `SolarpunkGarbageCar` créé, non verrouillé, Garbage seul ;
  les bennes des 2 hubs sortent et vident au hub.
- KO : un hub passe de 8 495 à 158 495 déchets en quelques minutes, par des dizaines de camions. Trois fuites
  routières, aucune prévue par le plan (l'hypothèse « déchets par le train seulement » est démentie) :
  1. **Connexions routières extérieures** : un stockage qui échange une ressource l'achète sous son seuil chez
     n'importe quel vendeur, trajet `Road | CargoTransport` (`StorageTransferSystem.cs:289`, Burst).
     Correctif : `Waste/NoGarbageByRoadSystem` retire Garbage des ressources stockées des prefabs de connexions
     routières (les vendeurs sont choisis par ces données, `ResourcePathfindSetup.SetupStorageTransferJob`).
     Rail, bateau, avion inchangés.
  2. **Transferts de déchets vanilla** : le hub étant une installation de déchets, le recyclage vient chercher
     ses déchets en camion ou en apporte (`GarbageFacilityAISystem`, `GarbageTransferDispatchSystem` ; partenaires
     choisis par `m_Accept/DeliverGarbagePriority`, `GarbagePathfindSetup.cs:265-281`).
     Correctif : `Hub/HubNoGarbageTransferSystem`, avant le dispatch, met à zéro les deux priorités du hub :
     les autres installations ne le choisissent plus comme partenaire, et le dispatch rejette puis supprime
     lui-même les demandes du hub (`GarbageTransferDispatchSystem.ValidateTarget`). Écriture de champs seule.
     Une première version qui **détruisait** les demandes depuis le mod a provoqué un **plantage natif**
     (violation d'accès Burst). Version actuelle : plus aucune benne de recyclage vers les hubs.
  3. **Yard Tigon** : stockage de déchets avec camions, achète et vend aux hubs par la route. Part avec Tigon ;
     non traité.
- Hubs posés avant ce plan : sans `GarbageFacility` (le jeu ne recrée jamais les composants d'une instance).
  Correctif : `Hub/HubGarbageMigrationSystem`, au chargement.

Défauts de Claude à valider : correctifs 1 et 2 gardés ; 3 laissé (Tigon sortant).

Stabilité : deux plantages natifs (violation d'accès Burst). Le premier avec la version qui détruisait les
demandes. Le second pendant des modifications manuelles de l'état du jeu par le débogueur (wagon Tigon verrouillé,
modèle de ligne changé, ressources injectées). Sans aucune modification manuelle : 6 min puis 10 min à vitesse 3,
sans plantage. Hubs stables autour de 86 000 déchets, plus aucun camion de recyclage ni de connexion extérieure.

Pas encore vu en jeu : le wagon du mod sur un train. Dans la sauvegarde de test, la ligne cargo entre les deux
hubs a son modèle forcé sur « DMU 2x2 Car » (automoteur sans cargo) : elle ne transporte rien. Avec Tigon, le
tirage entre son wagon déchets et le nôtre (même capacité, 100 000) a choisi le sien. À voir à la recette.

## Recette du 06/12 soir et suite (train vide)

Recette humaine : 1 et 2 OK (embranchement posé, ligne hub ↔ embranchement avec le wagon déchets proposé), **3 KO :
train vide**, déchets accumulés aux hubs. Diagnostic par une équipe d'agents puis lectures ECS (« Solarpunk recette 013 ») :

1. **Coût infini** (vérifié) : `ResourcePathfindSetup.cs:560-562` divise par `m_MaxTransports` = 0 du partenaire candidat
   → coût +Inf/NaN, jamais retenu. Correctif : `TransportCompanyData.m_MaxTransports = -1`
   (`CargoUpgradeCloner.NoRoadVehicles`) sur le hub et les hôtes. Effet de bord connu : bonus de -5000 par véhicule possédé.
2. **Hôte sans `PropertyRenter`** (vérifié en jeu) : le jeu ne le pose qu'aux gares construites (`Created`), pas à un
   bâtiment devenu gare par amélioration. Correctif : `Station/CargoUpgradeRenterSystem` (couvre aussi le plan 008).
3. **La route l'emporte** (vérifié) : les transferts de stockage cherchent `Road | CargoTransport`, la route coûte
   ~2× moins au mètre. Requêtes `Car`, et le jeu **retire le stock avant d'avoir un camion** : sans camion, les
   déchets disparaissaient (hub 137 000 → 59 000 en une minute). Correctifs : `Station/NoRoadTransferFilterSystem`
   (reprend les transferts routiers d'un stockage sans camion : plus de perte, vérifié) et
   `Waste/GarbageRailOnlySystem` (retire la route des recherches Garbage dans les files de `PathfindSetupSystem`,
   par réflexion, sans Harmony).
4. **Résolu** : sans route, aucune requête n'était créée. Le seul point d'accès cargo du hub était l'arrêt
   (`SpawnLocationData` Cargo, `m_RoadTypes = None`), rejeté par `PathfindTargetSeeker.cs:639-647`. Correctif :
   `RailQuayBuilder` ajoute le point de chargement cargo du terminal vanilla (« Cargo Loading Location »), que
   `RoadConnectionSystem` relie à l'arrêt ; `Rail/RailQuayRefreshSystem` reconstruit au chargement les quais déjà
   posés (« Rail quays: 3 rebuilt », vérifié).

Résultat vérifié en jeu (« Solarpunk recette 013 », sans Tigon) : transferts `Transport` hub1 → hub2 et
hub2 → centre de recyclage ; wagon `SolarpunkGarbageCar` chargé à 30 000 puis 60 533 déchets ; stock du hub1
198 644 → 39 837. **Pas encore prouvé** : le déchargement au centre de recyclage (son stock baisse aussi par le
traitement, la lecture ne tranche pas). Une bonne part des déchets va de hub à hub (relais, risque de ping-pong).

Plantage à 21:28 (violation d'accès dans le code Burst, ~6 min de partie) pendant une lecture au débogueur ;
cause non établie. Relance sans débogueur : 9 min en vitesse 3 sans plantage, `GarbageRailOnlySystem` actif
(51 recherches) : le débogueur est le suspect principal.

Tigon (asset sans code) : son dépôt déchets a `m_MaxTransports = 8` et des camions ; il ne force pas le rail.

Questions ouvertes de la revue de code (à trancher au débrief) :
- ~~Coût NaN~~ : corrigé par `m_MaxTransports = -1` (cause 1). Effet de bord : bonus de -5000 par véhicule
  possédé, le hub et les hôtes deviennent des partenaires attractifs.
- `GarbageRailOnlySystem` retire aussi la route aux dépôts déchets de Tigon ; il lit des champs privés du jeu
  (protégé par un log et un arrêt si le jeu change).
- **Désinstallation** : un hub garde `GarbageFacility` et son stock alors que son prefab (obsolète) n'a plus
  les données : plantage natif probable. Soit consigne « démolir les hubs avant de retirer le mod », soit
  recette de désinstallation avant publication.
- L'embranchement a changé de nom de prefab : un ancien embranchement devient un objet manquant.

## Recette du 06/12 nuit (Michaël) et reprise

- 1 ✅ wagon déchets chargé au hub, mais **30 t seulement** sur 100 (analyse ci-dessous)
- 2 ❌ **le train passe à l'embranchement du centre de recyclage avec ses 30 t et repart sans décharger**
  (relais hub → hub ou déchargement bloqué : à trancher).
- 3 ✅ aucun camion poubelle hub ↔ usine.
- 4 sans objet (quais déjà posés : vérifié par Claude, « Rail quays: 3 rebuilt »).
- Hors plan, bugs signalés : (a) sur une gare voyageurs, deux améliorations à vignette vide ; l'une affiche des
  chiffres de dépôt de déchets (traitement 25 t/mo, 5 camions, stockage 15,5 kt) et la poser crée une gare de
  marchandises entière ; (b) des ventes du hub livrées par le fourgon vanilla EU_DeliveryVan alors que les
  camions sont interdits (Michaël : « j'ai interdit les camions pourtant »).
- Réimport du modèle du hub : **Michaël veut que Claude le fasse**. Recette (agent, code décompilé, non testée) :
  jeu en `-startEditor`, puis `eval` de `Game.UI.Editor.AssetImportPanel.ImportAssets("Z:/home/kekel/Jeux/cs2-import",
  "Z:/home/kekel/Jeux/cs2-import/SolarpunkLocalHub01", null, Preset.Building (1), null, world,
  LogManager.GetLogger("SolarpunkImport"))` sans attendre la tâche (pas de `.Result` : interblocage du thread
  principal) ; suivre `Logs/AssetPipeline.log`. Mettre de côté avant (déplacer, pas supprimer)
  `ImportedData/0db61c8d3dbcc141/SolarpunkLocalHub01*` (datés du 05/10, LOD1 vide de 56 octets). Garder les
  chemins exacts (le hash du prefab en dérive). Vérifier ensuite en jeu normal : dalle hors voie, LOD1 texturé.
  ExtraAssetsImporter écarté (surfaces/décalques seulement, sans licence).
- Analyse (agent, code seul, non vérifiée en jeu) des bugs hors plan :
  - (a) ce sont « Quai fret » et « Quai déchets » de `Station/StationPlatformSystem` (plan 008), proposés sur
    5 gares voyageurs. Chiffres déchets = notre `MakeWastePlatform` (valeurs reprises de Tigon) ; 15,5 kt et
    15 000/mo hérités du terminal cloné. Vignette vide : `CargoUpgradeCloner.AddUpgrade` ne renseigne pas
    `UIObject.m_Icon` (correctif 2 lignes : `CargoTrain.svg` / `Garbage.svg`). Bâtiment entier : c'est la V1
    du plan 008 (clone complet du terminal) ; **décision à prendre** : garder, ou refaire ces deux quais en
    extensions via `RailQuayBuilder.Build` comme le hub et l'embranchement.
  - (b) le mod n'interdit que les déchets par la route ; les fourgons vus viennent très probablement du chemin
    vanilla (commerce qui achète ailleurs quand le hub n'a pas le stock ou est hors rayon, `HubSaleSystem.cs:276,283` ;
    camions des expéditeurs qui livrent le hub). Repli vanilla de nos ventes (`HubDeliveryVehicles.FindSmallest`)
    supprimable, mais le hub ne vendrait plus rien sans nos modèles (décision-016). Interdire tous les fourgons =
    autre chantier (« quartier sans camion ») : **à discuter**.
- Analyse (agent, code seul, non vérifiée en jeu) de la recette 1 et 2 :
  - **30 t** : lot fixe d'une station, `kStationMinimalTransferAmount = 30000` (`StorageCompanySystem.cs:892,1208`,
    Burst, non réglable). Levier : `StorageLimit` de l'embranchement ≥ 250 000 (un importateur vide demande
    `max(limite×… − stock, 30 000)`), à valider par `game-designer` ; sinon accepter les lots de 30 t.
  - **Pas de déchargement** : le déchargement à l'arrêt est inconditionnel (`TransportBoardingHelpers.cs:441,490-545`).
    Piste A (probable) : déchargé puis **rechargé aussitôt** par une requête hôte → hub (les déchets propres du
    centre de recyclage le rendent exportateur : ping-pong). Piste B : arrêt survolé ou `Owner` sans
    `StorageCompany`. Trancher par 3 lectures : déchets de l'hôte avant/après l'arrêt, ses `StorageTransferRequest`
    non-Incoming vers un hub, l'état Boarding du train à l'embranchement. Correctif si A : embranchement à sens
    unique (retirer les requêtes Garbage sortantes d'un hôte à embranchement, schéma de `NoRoadTransferFilterSystem`).

## Clôture (08/12)

Critères remplis par le lot A1 de la feuille de route 014 (commit 8d8c81b) : wagon chargé au hub, déchargé au
centre de recyclage embranché, plus de transfert Garbage usine → hub ; quais de gare refaits en extensions (A4),
vignettes (A5), fourgons (A6, plan 016), réimport du modèle (A3).

## Risques

- [S] **Ping-pong** : tout Garbage stocké est importé ET exporté ; l'incinérateur pourrait renvoyer des déchets au
  hub. Limites choisies pour que l'incinérateur importe (bas) et que le hub exporte (haut). À observer.
- [S] Bennes sorties d'un bâtiment sans marqueur de parking ni zone : à voir en jeu.
- ~~[S] Coût NaN~~ : corrigé par `m_MaxTransports = -1` (cause 1 de la recette du 06/12 soir).
- Avec Tigon installé : deux wagons Garbage candidats, tirés au sort (sans gravité).

## Critères de complétion

- Build Release vert, aucune erreur du mod au chargement ; log : wagon créé, embranchements créés (nombre d'hôtes).
- En jeu : bennes du hub en service, déchets stockés au hub ; un train cargo transporte des déchets du hub à un
  incinérateur embranché (recette).

## Dépendances

- Plan 012 (hub, quai fret), plan 009 (embranchement remplacé ici), décompilé 1.7.0f1. Tigon : non requis.
- Corrections à reporter (doc-keeper) : plan 009 et `jeu-mecaniques-utiles.md` (transfert de déchets routier seul).

## Sauvegarde

- Prefabs du mod : objets manquants au retrait (règle assouplie). Wagon du mod en circulation au retrait : véhicule
  manquant, le jeu le retire. Hôtes d'embranchement : même risque qu'avant (stockage greffé, données neutres
  absentes sans le mod) : retirer les embranchements avant de désinstaller (inchangé, plan 009).
