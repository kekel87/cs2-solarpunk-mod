# Plan 028 : cargo tram (module 2, phase D)

statut: in-progress (lancé en autonomie le 09/12, choix de Claude à relire par Michaël)

## Ce que tu verras en jeu

- Dans l'onglet Tram du menu Transport, une ligne « Tram de fret » à tracer comme une ligne de tram.
- Une extension « Quai tram fret » sur les Local Hubs : une double voie de tram derrière le hub, avec un arrêt fret
  par sens (deux icônes « B »), à raccorder au réseau de tram **par les deux bouts** (le tram ne fait pas demi-tour).
- Une ligne tracée entre deux hubs (ou un hub et une gare de fret à voie tram) : le dépôt de tram envoie des
  trams de marchandises électriques, qui chargent et déchargent au stock des hubs.

## Mécanique (vérifiée dans le décompilé 1.7)

- **Véhicule** : la sélection des véhicules traite Train, Tram et Subway dans la même branche
  (`TransportVehicleSelectData.cs:419-500`), filtrée par `TrainData.m_TrackType`. Un train cargo = une locomotive
  (`TrainEngine`, sans cargo) et des wagons (`TrainCarriage` + `CargoTransport`), non multi-unités. Le tram cargo
  = clones de `TrainCargoEngine01` et `TrainCargoCar01` avec `m_TrackType = Tram` et l'électricité comme énergie
  (le dépôt de tram filtre sur `EnergyTypes.Electricity`). Visuellement : un petit train de marchandises.
- **Dépôt** : le dépôt de tram vanilla lit `m_CargoTransport` de la ligne et choisit un véhicule cargo
  (`TransportDepotAISystem.cs:550`). Rien à ajouter.
- **Wagons aux arrêts** : un wagon vide est remplacé par n'importe quel wagon portant la ressource à charger, sans
  regarder le type de voie (`TransportTrainAISystem.cs:971-1010`). Nos wagons sont des copies exactes des wagons
  vanilla : l'échange dans les deux sens ne se voit pas.
- **Ligne** : clone de « Cargo Train Route » en `TransportType.Tram`, voie Tram, pathfind « Tram Pathfind »,
  rangée dans le groupe `TransportationTram`.
- **Arrêt** : clone de « Integrated Cargo Train Stop » en Tram (type de transport et voie).
- **Quai** : `RailQuayBuilder` avec la voie « Double Tram Track » et l'arrêt cloné, derrière le lot. Pas d'arrêt
  dans la rue : un arrêt sous-objet d'un bâtiment n'est pas accroché à la rue et ne prend des voies que de ses
  propres réseaux (`Game.Routes.ValidationHelpers.ValidateStop`, `FindStopLanes`) ; essayé en jeu le 09/12,
  erreur « No Train Access » même avec des rails de tram dans la rue.
- **Icône « B »** : l'outil de ligne ne sélectionne un arrêt intégré que par son icône (`MarkerCreateSystem`,
  `RouteToolSystem.FindWaypointLocation`), une `NotificationIconPrefab` avec `TransportStopMarker`
  (`m_CargoTransport`, par type de transport). Le tram n'en a pas : clone de « Cargo Train Stop » réglé sur Tram.
- **Un arrêt par voie** : la Double Tram Track a deux voies à sens unique ; un arrêt prend la voie la plus proche
  de sa position (`WaypointConnectionSystem.FindLane`). Un arrêt centré tombait au hasard sur l'une ou l'autre :
  les deux hubs sur des sens opposés, aucun circuit, « Pathfind Failed ». Le quai porte donc un arrêt à ±1,5 m
  (voies mesurées à ±1,45 m) et un marqueur de chargement de chaque côté. Vérifié en jeu en déplaçant les arrêts.
- **Boucle obligatoire** : un cul-de-sac de Double Tram Track n'a qu'une voie piétonne au nœud, pas de demi-tour.
  La ligne doit faire une boucle (quai raccordé aux deux bouts), comme un tram vanilla.

## Étapes

- [x] 1. Prefabs : locomotive, wagon, arrêt et ligne de tram cargo ; la ligne apparaît dans le menu
- [x] 2. Extension « Quai tram fret » des Local Hubs
- [ ] 3. Vu en jeu : une ligne entre deux hubs, un tram cargo part du dépôt, charge et décharge (ligne complète et
  tram à l'arrêt du hub vus le 09/12 ; chargement pas encore vu)
- [x] 4. Textes FR/EN, icônes (icône image-locale, vue dans le menu Tram le 09/12)
- [ ] 5. Retrait du mod (avec le test de retrait commun)

## Suivi
- 09/12 : prefabs et quai faits (commit e5e66f6). Test en jeu : icône « B » manquante (clone ajouté), puis
  « Pathfind Failed » (pas de demi-tour, arrêts sur des sens opposés) ; boucle raccordée et arrêts déplacés à la
  main : ligne Complete, tram cargo parti du dépôt, en Boarding à l'arrêt du hub A. Le monde ECS s'est ensuite
  corrompu (écritures de test à chaud), la partie n'a pas été sauvée : chargement et déchargement à revoir en
  recette, avec le quai à deux arrêts.
