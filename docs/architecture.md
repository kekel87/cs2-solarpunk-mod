# Architecture

> Projet C# généré le 03/10/2026 par le template officiel du jeu (`ColossalOrder.ModTemplate`,
> sans écran d'options), import `Mod.props`/`Mod.targets` via `$(CSII_TOOLPATH)` (correctif Linux).
> Vignette du template non reprise (dépôt public) : `Properties/Thumbnail.png` à créer avant publication.
> `PublishConfiguration.xml` : `AccessLevel` Private tant que le mod n'est pas prêt ; balises vides retirées.

## Dépôt

```
CLAUDE.md                 consignes Claude
docs/design.md            vision, modules, mods compagnons
docs/architecture.md      ce fichier
docs/modding-linux.md     toolchain Fedora/Proton
docs/references/          recherches (code du jeu, mods existants)
docs/plans/               plans en cours (NNN-nom.md) ; recette-AAAA-MM-JJ.md = cahier de recette
assets/                   sources des modèles 3D (scripts Blender : vehicles/, buildings/)
scripts/memory/           outils du graphe de mémoire
scripts/cs2/              mode Claude (lancement discret) et patch debug du jeu, plan 011
src/SolarpunkMod/         le mod : SolarpunkMod.csproj, Mod.cs (IMod), Properties/ (publication Paradox Mods)
  Info/                   panneau d'info : SolarpunkInfoUISystem (calcul + bindings), CityInfoLocale (textes en/fr),
                          DistrictLocator / SolarpunkDistrictSection / TravelModeClassifier (section « Solarpunk » du panneau district)
  Policies/               politiques de district par code : prefab au pré-chargement, systèmes d'effet, textes
  Rail/                   rail diesel masqué de la barre d'outils (par nom) et option « Trains électriques seulement » ;
                          RailQuayBuilder : voie + arrêt d'une extension quai, `trackDepth` > 0 = voie en tunnel (hub urbain)
  Hub/                    Local Hub : LocalHubBuildingSystem (table HubSize : un prefab neuf par taille sur notre modèle, SolarpunkLocalHub 4×5 et
                          SolarpunkLocalHubLarge « urbain » 4×4 ; IsHub = ensemble de prefabs ; onglet « Solarpunk » du menu Transport ; extension
                          « Quai fret » par taille = voie ferrée + arrêt cargo, ServiceUpgrade, en tunnel à −20 m pour l'urbain), LocalHubLocale (textes en/fr),
                          HubSaleSystem (vente faite par le mod, rayon seul), HubDeliveryVehicles / HubVehicleModels / CargoBikeSystem (petits véhicules)
  Station/                StationPlatformSystem : amélioration « Quai fret » / quai déchets sur gare (ServiceUpgrade)
  ModSettings.cs          Options (Trains électriques seulement, rayon du Local Hub 600 m)
  UI/                     module UI TypeScript/React (scaffold officiel create-csii-ui-mod)
```

## Module UI

`UI/` vient du template officiel (`.ModdingToolchain/npx-create-csii-ui-mod/template`). Les types `UI/types/*.d.ts`
(API UI de Colossal Order, fournis par l'outil officiel pour être copiés) restent commités : pratique
courante des mods publics, nécessaires au build ; à rafraîchir par `npm run update` après une mise à
jour du jeu. Seul écart
avec le stock : `webpack.config.js` sort via `path.join` (sinon, sous Linux, le bundle atterrit hors
de `Mods/`) — à réappliquer après un `npm run update`. `dotnet build` construit l'UI (cible
`BuildUI`, après `DeployWIP` qui vide le dossier du mod ; `npm ci` si `node_modules` manque).
Sortie : `SolarpunkMod.mjs` + `.css` à côté de la DLL. Identité commune C# / UI : `Mod.Id` =
`mod.json` `id` = `SolarpunkMod`, sert de groupe de bindings et de préfixe des clés de traduction.
Textes : enregistrés côté C# (`MemorySource`), lus côté UI par `useLocalization`.

## Principe d'organisation du mod (cible)

Un seul assembly, un dossier par module (`Garbage/`, `CargoTransit/`, `Climate/`…), chacun avec
ses systèmes ECS et ses prefabs créés par code. Un point d'entrée `Mod.cs` (`IMod.OnLoad`) qui
enregistre les systèmes et détecte les mods compagnons optionnels.

## Sauvegarde et données sérialisées

Règle (CLAUDE.md, assouplie le 05/10/2026) : un bâtiment du mod peut devenir « objet manquant » au
retrait ; la partie doit toujours charger. Le Local Hub est un prefab neuf à nous, en deux tailles (`SolarpunkLocalHub`,
`SolarpunkLocalHubLarge`), et non un clone de gare (seuls `ServiceObject`, `CityServiceBuilding` et `CargoTransportStation`
sont copiés de `CargoTrainTerminal01`), reconnu par son prefab (`IsHub`, ensemble de prefabs) ; son quai fret est une
extension (`BuildingExtensionPrefab` + `ServiceUpgrade`, voie et arrêt repris de `CargoTrainTerminal01 Extra Tracks`),
sans lot ni route ; une voie en tunnel (quai du hub urbain) donne `m_ParentMesh = 0` au
sous-réseau et à l'arrêt, sinon le jeu les remet au sol (`docs/references/base-connaissances/jeu-mecaniques-utiles.md`).
Aucun composant du mod n'est sérialisé. Le panneau district n'écrit rien.
Les extensions de gare/incinérateur copient les données cargo (`StorageCompanyData`, `StorageLimitData`,
`CargoTransportStationData`, `TransportCompanyData`) sur le prefab principal, car `StorageCompanySystem`
les lit avant d'additionner les extensions (plans 008, 009).
