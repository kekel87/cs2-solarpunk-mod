# Plan 028 : cargo tram (module 2, phase D)

statut: in-progress (lancé en autonomie le 09/12, choix de Claude à relire par Michaël)

## Ce que tu verras en jeu

- Dans l'onglet Tram du menu Transport, une ligne « Tram de fret » à tracer comme une ligne de tram.
- Une extension « Quai tram fret » sur les Local Hubs : une double voie de tram derrière le hub, avec un arrêt fret,
  à raccorder au réseau de tram comme le quai ferroviaire.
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

## Étapes

- [ ] 1. Prefabs : locomotive, wagon, arrêt et ligne de tram cargo ; la ligne apparaît dans le menu
- [ ] 2. Extension « Quai tram fret » des Local Hubs
- [ ] 3. Vu en jeu : une ligne entre deux hubs, un tram cargo part du dépôt, charge et décharge
- [ ] 4. Textes FR/EN, icônes
- [ ] 5. Retrait du mod (avec le test de retrait commun)

## Suivi
