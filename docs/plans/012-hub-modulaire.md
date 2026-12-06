---
status: done
created: 2026-12-01
updated: 2026-12-06
---

# Plan 012 : hub modulaire, un bâtiment à nous et ses extensions discrètes

## Ce que tu verras en jeu

- Dans le menu Transport, un onglet **« Solarpunk »** à notre icône : « Local Hub » avec **notre** vignette et notre
  nom (plus de « Mini Train Oil Station »). Son panneau : stock du hub, livraisons du quartier. Ni pétrole, ni société locataire.
- Le hub se pose au bord d'une rue : les piétons y entrent, les camions y déposent, les vélos-cargo et petits
  véhicules en repartent vers les commerces du quartier (plan 007, inchangé).
- Son menu d'améliorations propose **« Quai fret »** : un clic, une voie ferrée apparaît collée au bâtiment, sans
  route à tracer. On la raccorde au réseau, un train cargo s'y arrête et remplit le stock du hub.
- Je te montre d'abord les **captures prises seul** (hub posé, quai ajouté, train à quai, stock qui monte), avant ta recette.

## Objectif

Remplacer les clones de gares recalés le 06/10 (Local Hub, variantes du plan 010) par un **prefab neuf** à
nous, et faire du rail une **extension** du hub (module 13 de `design.md`). V1 : hub + quai fret train.
Quai déchets, embranchement d'incinérateur, arrêt de bus, composteur : plans suivants (mécanique à trancher, voir Risques / Questions, point 1).

## Contexte

- Recherche : `docs/references/hub-modulaire-recherche.md` (01/12/2026, fichiers:lignes du décompilé 1.6.2f1).
- Causes des échecs du 06/10 (§ 0.1 de la recherche) : **clonage d'un prefab entier**. Le clone garde
  `Localization` (nom vanilla), `BuildingProperties` + `CompanyObject` (société de stockage locataire, pétrole),
  les alertes d'accès du terminal 38×17 ; `Remove<ObjectSubAreas>()` a sans doute coupé l'accès piéton ;
  la locale d'une extension est `Assets.UPGRADE_NAME`, pas `Assets.NAME`.
- Le jeu ne rend aucune vignette à l'exécution : un prefab neuf sans `UIObject.m_Icon` a une vignette vide.
- Mécanique retenue pour le quai : **`BuildingExtensionPrefab` + `ServiceUpgrade`**, posé en un clic par
  `UpgradeToolSystem`, position fixe par rapport au parent, sans lot ni route ; un arrêt cargo d'extension
  charge dans le stock du parent (`TransportTrainAISystem.cs:1199-1214`). Modèle public direct :
  `objn/cities-skylines-2-mod-mun-river-power` (MIT), `SpillwayUpgradeSystem.cs`, `Mod.cs:52-92`.
- Le hub de base **n'a pas de voie** : la voie et l'arrêt sont portés par le quai seul.
- Plus petit gabarit de voie d'extension connu : Tigon `TO_MediumTrainFreightYard02 Extra Track` (une voie, un
  arrêt `Integrated Cargo Train Stop`, aucun maillage). Tigon sert de **modèle de lecture**, pas de dépendance
  (voir Risques / Questions, point 3).
- Vente aux commerces : `Hub/HubSaleSystem.cs` (plan 007) passe par `LocalHubBuildingSystem.IsHub`, liste remplie
  par `Register`. **Aucune modification de `HubSaleSystem` attendue** : seul l'enregistrement du nouveau prefab change.
- Code existant hors de ce plan, **non touché ici** : `Station/StationPlatformSystem.cs` et `Station/CargoUpgradeCloner.cs`
  (quai fret de la gare mixte, plan 008, clone de `CargoTrainTerminal01`) ; `Waste/RailSidingSystem.cs`
  (embranchement d'incinérateur). Mêmes causes que le 06/10 possibles (clone de terminal), voir point 2.
- Outillage de test : plan 011 (mode Claude, `unity-devtools`, pose de bâtiment par `CreationDefinition`
  `Permanent` vérifiée le 01/12, capture d'écran).
- Questions de la recherche, tranchées : Q1 (extension ou petit lot) = extension ; Q2 (employés, déchets) = oui
  (décision 1) ; Q3 (groupe de menu) = onglet Solarpunk (décision 2) ; Q4 (icônes) = décision 3.

## Décisions (avec l'humain)

1. **Employés et déchets : oui** (humain, 01/12). Mais l'accès peut être une **rue piétonne**, comme dans CS1 :
   à vérifier au spike (le jeu accepte-t-il une rue piétonne comme raccordement obligatoire, et les camions
   de livraison y entrent-ils ?). Sinon, route classique en V1 et rue piétonne notée comme suite.
2. **Menu** (humain, 01/12 : « notre propre catégorie, au moins nos icônes comme les autres mods ») : un
   **onglet « Solarpunk »** à notre icône dans le menu Transport (`UIAssetCategoryPrefab`, comme les packs
   d'assets), qui regroupe le hub et les futurs bâtiments du mod. Un menu de premier niveau à nous plus tard
   si l'onglet ne suffit pas.
3. Techniques, décidées par Claude : quai = extension à position fixe (pas un sous-bâtiment à petit lot) ;
   icônes PNG du mod pour le hub (capture en jeu retouchée), SVG du jeu pour le quai.

## Étapes

- [x] 0. Préalables, en jeu et dans le décompilé (décompilé 1.7.0f1 fait ; spike : quai posé, train renvoyé à la recette)
- [x] A. Prefab neuf « Local Hub » (posé en jeu ; « cube noir » = style des prefabs verrouillés, pas un bug)
- [x] B. Extension « Quai fret » (recette 06/12 : posée par l'outil d'amélioration, 25 000 / entretien 8 500, train à quai, stock du hub qui monte 0,52 / 1,2 kt ; dalle du lot réduite au bord du quai, decision 037, à vérifier en jeu après réimport du modèle)
- [x] C. Retrait des anciens clones (code retiré, plan 010 abandonné le 06/12 ; modèles `assets/buildings/local-hub-large` et `-underground` **non supprimés**, à décider avec l'humain ; sauvegarde avec ancien hub non testée, scénario 6 jugé sans objet par l'humain)
- [x] D. Vérification autonome (séquences `eval` : `workflow-et-lecons.md` § 8.1 ; train hors de portée)

**Reste après `done`** : réimporter le modèle `SolarpunkLocalHub01` dans l'éditeur d'assets (humain), puis vérifier en jeu la dalle réduite et les textures LOD1 (hub tout bleu vu de loin sur tous nos assets, correctif non vérifié). Ensuite : entité `plan-012` au graphe et suppression de ce fichier.

### 0. Préalables

- Re-décompiler la version retenue (`ilspycmd`, `docs/modding-linux.md`), `git diff` sur les fichiers cités par la
  recherche ; s'arrêter et remonter si `UpgradeToolSystem`, `ServiceUpgrade` ou `TransportTrainAISystem` ont bougé.
  Version : voir Risques / Questions, point 4.
- Par `unity-devtools`, sur une ville neuve en mode Claude : dump des composants, sous-objets, sous-réseaux et
  surfaces de `CargoTrainTerminal01`, de `TO_MediumTrainFreightYard02 Extra Track` et d'un bâtiment de service
  simple ; repérer ce qui porte l'accès piéton. Relever **par nom vanilla** le prefab de voie ferrée électrifiée
  (`TrackPrefab`, type Train) et le prefab d'arrêt `Integrated Cargo Train Stop`, qui remplacent Tigon dans le code.
- **Spike décisif** : créer en code une extension voie + arrêt sur un **hôte de test** (un bâtiment de service
  vanilla, ou notre hub prototype), la poser par l'outil d'amélioration, vérifier : aucune alerte d'accès, un train
  cargo s'arrête, le stock de l'hôte monte, la démolition est propre. Si ça échoue : s'arrêter et remonter
  (repli : sous-bâtiment à petit lot).
- Si la pose par l'outil d'amélioration n'est pas pilotable par `unity-devtools` (plan 011 n'a vérifié que
  `CreationDefinition` pour les bâtiments), le spike est joué à la main par l'humain : à demander avant.
- Rue piétonne (décision 1) : dans le décompilé puis en jeu, un bâtiment à `RequireRoad` posé sur une rue
  piétonne est-il raccordé, et un camion de livraison peut-il y entrer ?

#### Spike, premiers résultats (01/12, en jeu, `unity-devtools`)

- Décompilé 1.6.4f1 fait (dépôt `cs2-decompile`, commit `1.6.4f1`) : aucun fichier clé du plan n'a changé
  depuis 1.6.2f1 (seul `GraphicsSettings.cs` bouge).
- `CargoTrainTerminal01 Extra Tracks` = `BuildingExtensionPrefab` avec `ServiceUpgrade`, `ServiceConsumption`,
  `Pollution`, `UIObject`, `ObjectSubObjects`, `ObjectSubAreas`, `ObjectSubLanes`, `ObjectSubNets`, `Workplace`,
  `BuildingTerraformOverride`, `EffectSource`, `ObsoleteIdentifiers`.
- **Piloter l'outil d'amélioration sans souris marche à moitié** : `ToolSystem.selected = hôte` puis
  `ActivatePrefabTool(extension)` crée l'aperçu, à condition de faire croire au jeu que la souris est dans la
  fenêtre (`InputManager.m_HasFocus = true` + `InputState.Change(Mouse.current.position, …)`, sinon
  `RaycastFlags.UIDisable` et l'outil efface son aperçu à chaque image). La validation, elle, doit tomber dans
  la même image que l'outil : `ToolSystem.applyMode` lit l'outil actif au début de l'image (`m_LastTool`), donc
  un `applyMode = Apply` posé entre deux images est perdu. Point d'arrêt sur `ToolOutputSystem.OnUpdate` : marche
  pour poser le mode, mais l'aperçu n'existait pas encore à ce moment-là (essai à refaire dans le bon ordre).
- Pose « nue » par `CreationDefinition` : crée le bâtiment **sans ses sous-réseaux** (voies), aucune validation
  de collision (un terminal posé sur un échangeur, un autre dans la mer) ; une troisième pose n'a rien créé après
  le forçage du focus (cause supposée : l'outil par défaut, désormais actif sur le monde, efface les définitions).
- **Souris virtuelle : ça marche** (01/12, 2ᵉ essai). Focus forcé (`InputManager.m_HasFocus`), caméra centrée sur la
  cible, curseur au centre (`InputState.Change(Mouse.current.position, …)`), `ToolSystem.ActivatePrefabTool(prefab)`,
  puis clic par `InputSystem.QueueStateEvent(Mouse.current, MouseState.WithButton(Left, true))` et relâché par un
  second `QueueStateEvent`. Le vrai `ObjectToolSystem` a posé `SolarpunkLocalHub` collé à l'autoroute, avec ses
  contrôles. (`InputState.Change` sur `leftButton` est refusé : contrôle bitfield.) Même voie pour l'outil
  d'amélioration, les routes et les voies (clics successifs) : **pas besoin de projet C# d'assistant pour l'instant**,
  une bibliothèque de séquences `eval` suffit (plan 011 lot D).
- Conclusion provisoire (avant la souris virtuelle) : piloter les outils du jeu depuis le débogueur est fragile. Piste plus solide : un petit
  **assistant de test** en C# (assembly de test séparé, plan 011 lot D) qui s'exécute dans la phase des outils et
  valide l'outil actif au bon moment, avec un contrôle de terrain (eau, routes) avant la pose.

#### État du dev au 01/12 au soir (vérifié en jeu par Claude, mode Claude + `unity-devtools`)

- **Code** : `Hub/LocalHubBuildingSystem.cs` réécrit (prefab neuf `SolarpunkLocalHub` sur notre modèle, onglet
  `SolarpunkCategory` dans le menu Transport, extension `SolarpunkLocalHubFreightQuay` voie + arrêt repris de
  `CargoTrainTerminal01 Extra Tracks`), `Hub/LocalHubLocale.cs` réécrit. Build Release vert, aucune erreur du mod
  dans les logs. **Non commité** (menu de fin pas encore passé).
- **Vérifié en jeu** : les 3 prefabs se créent ; route tracée puis hub posé par la souris virtuelle (vrai
  `ObjectToolSystem`, coût 60 000 débité) ; panneau : nom et description à nous, entretien 6 000, 0/8 emplois,
  stock 0/1,2 kt, les 10 marchandises ; alertes attendues seulement (pas d'électricité ni d'eau, rendement faible) ;
  pas d'alerte d'accès route ou piéton. Aperçu du quai vert, voie de part et d'autre de l'arrière du lot.
- **Pas encore vérifié** : validation du quai (le clic virtuel n'est pas passé : `mouseOverUI` reste vrai sous le
  panneau d'Anarchy resté ouvert, puis l'aperçu disparaît) ; train à quai ; stock qui monte ; rue piétonne.
- **À corriger** : icônes du hub (`DeliveryVan.svg`) et du quai (`CargoTrain.svg`) affichées en cube noir dans le
  menu (chemins à vérifier dans `Media/Game/Icons/`) ; onglet Solarpunk à vérifier visuellement.
- **Pièges de la souris virtuelle** : coordonnées Unity depuis le **bas** de l'écran ; un clic sur l'interface agit
  sur elle (a ouvert le panneau d'Anarchy) ; ranger l'outil dans la même commande que le relâchement efface un
  aperçu non validé ; une entité `Temp` n'est qu'un aperçu (vérifier l'absence de `Game.Tools.Temp`) ; le fil
  principal du jeu reste parfois 15 s dans du code natif (réessayer).

#### État au 06/12 (jeu 1.7.0f1, vérifié en jeu par Claude)

- Décompilé 1.7.0f1 : parmi les fichiers clés, seul `UpgradeToolSystem.cs` change (âge des arbres posés), sans effet ici.
- Mod chargé sans erreur ; hub posé contre la route (`m_RoadEdge` renseigné) ; **quai posé par le vrai outil
  d'amélioration** (souris virtuelle) : `InstalledUpgrade` = 1, 25 000 débités, entretien 8 500, 0/10 emplois,
  voie + arrêt créés. Alertes : électricité, eau, égouts, et « No Train Access » ×2 tant que la voie n'est raccordée à rien.
  Aucune alerte d'accès route ou piéton.
- Icônes : la « silhouette noire » vient du composant `Locked` (ville neuve) ; avec `unlockAll`, onglet et vignettes en
  couleur. **Point 7 corrigé** : sans `Unlockable`, le hub n'est pas disponible d'emblée, il suit le déblocage du
  menu Transport, comme le terminal cargo du jeu.
- Pas fait seul : raccord au rail extérieur, train à quai, stock qui monte → **recette humaine** (choix de l'humain, 06/12).

#### Recette humaine et écarts au plan (06/12, jeu 1.7.0f1)

- Scénarios 1-4 ok : onglet Solarpunk, hub posé sans alerte d'accès, quai fret par l'outil d'amélioration (25 000,
  entretien 8 500), train à quai et stock du hub qui monte (0,52 / 1,2 kt). Scénario 6 jugé sans objet par l'humain.
- **Scénario 5 (livraisons)** : aucune vente tant que hub et commerces devaient être dans le même district (défaut du
  plan 007) et que l'humain n'avait tracé aucun district. Décision : **rayon seul, 600 m** (decision 036). Vérifié en
  jeu par Claude (sauvegarde « Solarpunk test ») : 3 vélos-cargo livrant une droguerie, 2 `SolarpunkKeiTruck01` allant
  chercher au hub, 3 ventes sur 4 en petit véhicule. Ventes rares : 67 commerces, un commerce ne commande que lorsque son
  stock baisse. Première fois que la vente du plan 007 est vue marcher en jeu.
- **Dalle** : le lot recouvrait la voie du quai ; pavage arrêté au bord du quai (`assets/buildings/local-hub/build.py`,
  `TRACK_BED`), choix de l'humain : réduire la dalle, pas déplacer la voie (decision 037). À vérifier en jeu après réimport.
- **LOD1** : tous nos assets avaient un LOD1 sans texture (l'importeur n'apparie une texture qu'au même niveau de LOD,
  `AssetImportPipeline.cs` ≈ 1290) ; les kits copient l'atlas en `<Nom>_LOD1_*.png`. À vérifier en jeu après réimport.
- Icônes : SVG du jeu en V1 (`DeliveryVan.svg` hub, `CargoTrain.svg` quai, `Trees.svg` onglet) ; le PNG du mod prévu
  pour le hub n'est pas produit.
- Hub **sans marqueurs d'accès ni `ObjectSubAreas`** (le plan prévoyait de les reprendre) : accès par la façade sur
  rue, comme un commerce (choix du code) ; aucune alerte d'accès en jeu. Entrée des piétons et dépôt par camion : non consignés.
- Section « Livraisons du quartier » du panneau du hub : **non faite** (aucune section ni compteur par hub dans le
  code) ; le panneau montre le stock vanilla.
- Plan 010 : abandonné (decision 038).

#### Équilibrage (game-designer, 01/12 ; repères vanilla par clones Tigon « NE », à confirmer au dump)

| | Local Hub 4×5 | Quai fret |
|---|---|---|
| Coût, XP | 60 000, 120 | 25 000, 50 |
| Entretien | 6 000 | 2 500 |
| Élec / eau / déchets | 2 000 / 200 / 100 | 1 000 / 0 / 1 |
| Employés | 8, Simple (soir 0,25, nuit 0) | 2, Simple |
| Stock | `StorageLimit` 1 200 000 = 120 000 × 10 ressources commerciales (ConvenienceFood, Food, Beverages, Textiles, Paper, Furniture, Electronics, Pharmaceuticals, Plastics, Chemicals) ; **ni courrier ni extracteurs** | aucun (stock du hub) |
| Autres | `CityServiceBuilding`, `ServiceObject`, `ServiceConsumption`, `PlaceableObject` obligatoires ; `transports` 0 ; pas d'`Unlockable` en V1 ; pas de pollution | — |

- Plafond par ressource d'une gare = `limite / N` (pas `/2/N` : correction du plan 007, `StorageCompanySystem.cs:286-291, 1058`).
  Sous ~100 000 par ressource, le hub réexporte ce qu'il importe (seuils `:1186-1190`).
- Risques à mesurer au spike et en recette : **R1** hub sans quai qui ne reçoit rien (pas de requête d'import sans
  ligne cargo, `:1222-1226`) ; **R2** camions d'export attirés par un hub sans contrôle de capacité
  (`ResourcePathfindSetup.cs:343-366`) ; **R4** achats en échec de commerces d'un autre district ; **R10** plafonner
  les petits véhicules par hub (12, réglable). Hub sans revenu, comme un entrepôt vanilla : pur coût, assumé.
- Défauts retenus (à confirmer par l'humain à la recette) : déchets = production du bâtiment seulement (la
  collecte du quartier, module 13, vient plus tard) ; hub sans quai vide accepté avec une description claire ;
  disponible d'emblée ; ~~interception « district + 600 m » gardée~~ **rayon seul** (humain, 06/12 : le district n'était pas tracé, aucune vente) : tout commerce à moins de 600 m d'un hub y achète.

### A. Prefab neuf « Local Hub »

- `PrefabBase.Create<BuildingPrefab>` à notre nom (`SolarpunkLocalHub`), notre modèle `SolarpunkLocalHub01`
  (lot 4×5, `m_Meshes` partagés par référence). **Pas** de `Localization`, `BuildingProperties`,
  `CompanyObject`, `ObsoleteIdentifiers`, `AssetPackItem` (le prefab n'est plus un clone).
- Composants minimaux connus, le reste d'après le dump (étape 0) :
  - `PlaceableObject` (coût de construction), `UIObject` (groupe = onglet Solarpunk, icône PNG).
  - `CargoTransportStation` avec `m_TradedResources` **copiés de `CargoTrainTerminal01`** : sans clone, rien ne les
    fournit ; c'est ce qui permet la vente.
  - `StorageLimit` (copié du terminal, facteur 1 en V1) et `StorageCompanyData` : **obligatoire**,
    `HubSaleSystem.Stores` le lit par indexeur (`m_StorageCompanyDataLookup[prefab]`) et lève une erreur s'il manque.
    `m_StoredResources` copié du terminal.
  - Marqueurs d'accès repris par nom (`Cargo Loading Location`, `Car Access Location`, `Pedestrian Access Location`,
    `Restricted Spawn Location`…) et `ObjectSubAreas` (surfaces de navigation) repris du dump : ce sont elles qui
    raccordent piétons et marqueurs (recherche § 2.4). **Ne pas les retirer** comme en 06/10 sans l'avoir vérifié.
  - Employés (`Workplace`, `ServiceConsumption`) et déchets (`GarbageFacility`), décision 1 : cela exige une route
    (recherche § 2.2). Sans `BuildingProperties` ni `CompanyObject` : pas de société locataire.
- Locales `Assets.NAME` / `Assets.DESCRIPTION` (fr, en) ; vignette `coui://ui-mods/images/SolarpunkLocalHub.png`
  (PNG à produire, capture en jeu retouchée).
- Onglet « Solarpunk » (décision 2) : `UIAssetCategoryPrefab` `SolarpunkCategory`, icône PNG du mod, locale
  `SubServices.NAME[SolarpunkCategory]`. Le rattachement au menu Transport n'est pas documenté dans la recherche :
  à vérifier au spike (comment un groupe se range dans un menu, `UIGroupPrefab` / `UIGroupElement`) [S].
- Panneau du hub : stock = section vanilla de stockage (`StorageSection`, qui affiche le stock cargo sans société,
  recherche § 2.2). « Livraisons du quartier » = **section à nous, à créer** (mécanisme comme `Info/SolarpunkDistrictSection`,
  compteur par hub à ajouter dans `HubSaleSystem`, qui ne compte aujourd'hui que par district) [S].
- Enregistrement : `LocalHubBuildingSystem.Register` pour le nouveau prefab (remplace les 3 variantes). Le panneau
  district ne liste pas les hubs (il compte les véhicules via `HubDeliveryVehicles`) : rien à y changer.

### B. Extension « Quai fret »

- Nom du prefab : `SolarpunkLocalHubFreightQuay`. `BuildingExtensionPrefab` + `ServiceUpgrade { m_Buildings = [hub] }`
  + `UIObject` (icône SVG du jeu, `Media/Game/Icons/CargoTrainStop.svg` ou équivalent, à choisir au dump).
- Sous-réseau : une voie ferrée électrifiée (prefab relevé à l'étape 0) le long de l'arrière du lot, extrémités 4 m
  hors lot, au niveau du sol, raccordable au réseau du joueur ; arrêt `Integrated Cargo Train Stop` repris par nom,
  posé sur la voie.
- Maillage : le quai et l'auvent sont déjà dans `SolarpunkLocalHub01` ; aucun maillage d'extension en V1.
- Locales `Assets.UPGRADE_NAME` / `UPGRADE_DESCRIPTION` **et** `Assets.NAME` (infobulles).

### C. Retrait des anciens clones

- Supprimer, dans `Hub/LocalHubBuildingSystem.cs`, la construction Tigon et terminal (`Mini Train Oil Station`,
  `TO_UndergroundRailStation01`, repli `CargoTrainTerminal01`, `MoveTrack`, `KeepFunctionalSubObjects`,
  `HubVariant`, `TunnelDepth`, `FindTrack`) ; ne garder que la construction du prefab neuf.
- `Hub/LocalHubLocale.cs` : passer de 3 variantes à 1 hub (et au quai) ; `Mod.cs:66` inchangé.
- Supprimer les variantes du plan 010 (souterrain, grand) : elles n'ont jamais été recettées (plan 010, « non recettés »).
- Le même nom `SolarpunkLocalHub` est repris par le prefab neuf. Les hubs déjà posés dans une sauvegarde : voir Sauvegarde.
- Code mort : zéro tolérance (retirer tout ce qui ne sert plus).

### D. Vérification autonome

- Procédure par `unity-devtools` (mode Claude) : ville neuve, pose du hub par `CreationDefinition`, raccord
  route et réseau électrique, ajout du quai (voir spike pour la pose d'extension), voie raccordée, ligne cargo,
  simulation accélérée.
- Relevés : stock du hub avant/après, train à quai, livraisons vers les commerces ; captures nettes (fenêtre
  agrandie le temps de la photo, puis remise en 640×360).
- Ce que la pose en code ne sait pas encore faire (routes, voies, lignes) : si trop long, sauvegarde de test
  préparée une fois par l'humain, rechargée à chaque version.

## Critères de complétion

- Build Release vert, aucun `Error` du mod dans les logs.
- Captures : hub avec notre nom et notre vignette, dans l'onglet Solarpunk ; quai ajouté sans route ; train cargo à quai.
- Aucune icône d'accès (piéton, voiture, cargo, train) sur le hub ni sur le quai.
- Chiffres : le stock du hub monte après passage du train ; au moins une livraison petit véhicule.
- Spike : démolition du quai propre, sans entité orpheline (contrôle par le log ou le dump).
- Sauvegarde : une sauvegarde avec un ancien hub charge ; mod retiré avec hub et quai posés : la partie charge.

## Sauvegarde

- Le nom `SolarpunkLocalHub` est gardé : un hub posé avant (clone Tigon ou terminal) reprend le **nouveau** prefab
  au chargement. Restent dans la sauvegarde ses entités réseau (ancienne voie, arrêts) et, s'il en avait une, la
  société locataire Tigon [S] : à vérifier en recette avant tout autre test.
- Hubs `SolarpunkLocalHubUnderground` / `SolarpunkLocalHubLarge` (plan 010, jamais recettés) : objets manquants,
  règle assouplie (CLAUDE.md).
- Pack d'assets retiré : hub et quai deviennent des objets manquants ; la partie charge (la recherche § 5 point 5
  prévoit le retrait d'une extension dont le prefab a disparu) [S].

## Risques / Questions

### Risques

- Spike négatif (l'arrêt d'extension ne charge pas dans notre stock) : repli sous-bâtiment à petit lot.
- Décompilé en retard d'une version (1.6.2f1 contre 1.6.4f1) ; mise à jour du jeu le 02/12 en plus.
- Pose en code des routes et voies pour les tests : plus longue que celle d'un bâtiment, peut-être hors de portée
  en V1 ; pose d'extension peut-être non pilotable (voir étape 0).
- Hub sans quai : pas de train, donc stock nul et aucune vente. Le hub de base seul n'est pas utile ; le
  laisser visible sans quai est à confirmer en recette.
- Accès piéton : si `ObjectSubAreas` repris ne suffit pas, cause restante = marqueurs ou taille de lot (4×5 contre 5×5 Tigon).

### Points à trancher

1. ~~Une seule extension par parent~~ **Faux, vérifié le 01/12** : l'unicité est **par prefab d'extension**
   (`UpgradeMenuUISystem.cs:348-363` compare `PrefabRef` de chaque `InstalledUpgrade` à l'extension proposée).
   Un hub peut porter un quai fret, un quai déchets, un arrêt de bus… chacun une fois. La recherche § 1.1 est à
   nuancer en ce sens. Reste la limite réelle : position fixe de chaque extension.
2. **Code existant de gare et d'incinérateur** (`Station/`, `Waste/RailSidingSystem`, plan 008) : laissé en l'état
   (défaut, hors périmètre) ou migré à la même mécanique plus tard ?
3. **Tigon requis ou non** : défaut, non requis (voie et arrêt repris par nom vanilla, à confirmer au spike).
   Si les noms vanilla échouent : Tigon en dépendance optionnelle, structurel, à valider avec l'humain.
4. **Version à re-décompiler** : 1.6.4f1 re-décompilée le 01/12 (en cours), puis de nouveau après la mise à jour du 02/12.
5. **Repli sans pack** : pas de hub (objet manquant), plus de clone vanilla (étape C). Défaut : confirmé.
6. **Plans 007 lot A et 010** : 010 passe en `abandoned` avec explication à l'ouverture de 012 (défaut) ; 007 garde la vente.
7. **Déblocage** du hub et de l'onglet (`Unlockable` absent = disponible d'emblée). Défaut : disponible d'emblée.

## Dépendances

- Plan 011 : étapes C (patch debug, `unity-devtools`) et D (premier scénario) avant l'étape 0 ; captures et chiffres de D.
- Plan 007 : vente (`HubSaleSystem`), petits véhicules, panneau district, tous inchangés hors enregistrement.
- Plan 006 lot 2 : modèles des véhicules de livraison (vélos-cargo, triporteur, kei truck) pour les livraisons.
- Plan 010 : modèle `SolarpunkLocalHub01` (asset pack séparé, à packager ou publier). Le pack n'est **pas** déclaré dans
  `Properties/PublishConfiguration.xml` (structurel, avec l'humain, comme au plan 010).
- Décompilé et jeu à jour (`docs/modding-linux.md`).
- Tigon : non requis (voir Risques / Questions, point 3).

## Hors périmètre

Quai déchets, embranchement incinérateur, arrêt de bus, composteur, tailles 2 à 4 du hub, tram et métro :
plans suivants, mécanique à trancher (point 1). Migration des quais de `Station/` et de `Waste/` (point 2).
