# Faisabilité de la feuille de route (recherche du 08/12/2026)

Lecture du décompilé (jeu 1.7, `~/Documents/dev/cs2-decompile/src/Game/`) par 3 agents, plus une veille web.
Les noms de prefabs vanilla ne sont pas dans le décompilé (données) : à vérifier en jeu.
[V] = lu dans le code ; [S] = supposé, à tester.

## Hubs, gares, tram et métro

| Sujet | Verdict | Mécanisme |
|---|---|---|
| Extensions de gare vanilla (quai voyageurs et/ou fret) | Oui [V] | Déjà fait pour le fret (`RailQuayBuilder`, `ServiceUpgrade.m_Buildings`). Voyageurs : même mécanique, arrêt `m_PassengerTransport` (`TransportStop.cs`). Flags d'accès : `BuildingInitializeSystem.cs:477-491` |
| Quai bus sur un hub | Oui [V] composant, [S] prefab | Sous-réseau de route + arrêt `BusStop` (`TransportStop.cs:57-61`), comme notre quai fret |
| Cargo tram et cargo métro | Oui [V], à tester | Pas de type « cargo » propre : `m_CargoTransport` sur ligne et arrêt pour tout `TransportType` (`TransportLineData.cs:21`, `TransportStop.cs:41`). Sélection des véhicules agnostique Train/Tram/Subway (`TransportVehicleSelectData.cs:350-431`). Outil de ligne filtré par `RaycastFlags.Cargo` (`RaycastJobs.cs:139`). Risque : cohérence ligne/arrêt (`ValidationHelpers.cs:33`) |
| Route souterraine pour camions | Incertain | Une extension peut exiger une route (`BuildingInitializeSystem.cs:177-189`) ; raccord tunnel → surface et choix du point d'accès camion à tester en jeu |
| Quai voyageurs souterrain | Incertain | Voie à −20 m déjà maîtrisée ; raccord piéton quai → surface (`AccessLane`, `TransportStop.cs:72`) à tester |

## Énergie

| Sujet | Verdict | Mécanisme |
|---|---|---|
| Stockages (clones de `Battery`) | Oui [V] | Ordre du flux : producteurs, batteries, échanges (`ElectricityFlowJob.cs:133-161`). Décharge seulement en déficit, charge seulement en surplus (`:232-240`). `m_Capacity` = heures de sortie à pleine puissance (`BatteryData.cs:12`, ×85 ticks) : une STEP ou de l'hydrogène = grosse capacité, aucune limite de durée |
| Nuit, nuages | Déjà vanilla [V] | Solaire = soleil × nuages (`PowerPlantAISystem.cs:324, 488-497`) |
| Panne de centrale | Oui, système maison [V] | Production = produit des facteurs `Efficiency` (`BuildingUtils.cs:250`) ; enum `EfficiencyFactor` fermé, facteurs 17-20 réécrits à chaque tick → notre système écrit après eux (ordre à valider) ; raison affichée dans l'UI non vérifiée |
| Nuit sans vent | Système maison | Vent = `WindSystem` (carte), pas `ClimateSystem` : on réduit la production éolienne nous-mêmes |
| Sécheresse des barrages | Système maison | Le niveau d'eau n'est pas relié à la pluie (`WaterSimulation`) ; réduire `WaterPoweredData` ou l'efficacité. `ClimateSystem` expose précipitations et température surchargeables (`ClimateSystem.cs:195`) |
| Panneau 24 h | Oui [V] | `ElectricityStatisticsSystem.cs:146` (production, consommation, charge, capacité) ; historique `CityStatisticsSystem` (32 entrées/jour) |
| Chaleur ↔ électricité | Non trouvé | « Heating » n'est qu'une catégorie statistique ; batterie de sable et réseau de chaleur = mécanique à nous |

## Quartier, tri, climat

| Sujet | Verdict | Mécanisme |
|---|---|---|
| Politique « sans voiture » | Partiel | Les `Forbid*` vanilla sont des surcoûts de chemin, pas des interdits (`PathfindJobs.cs:676`). Vrai interdit = drapeaux de voie `PublicOnly` / `Forbidden` (`PathUtils.cs:945-1155`), la voie de Road Rules (155436, dépendance candidate) |
| Parking-relais | Incertain | Le choix modal compare voiture, vélo, transport public (`TripNeededSystem.cs:1181`) ; trajet mixte voiture puis transport non trouvé |
| Vélo-cargo réel | Version « fausse » oui ; vraie risquée | `DeliveryTruckSelectData` (point d'entrée) ; les livraisons ne prennent que `Road`/`CargoLoading` ; voir décision 027 |
| Tri à la source | Oui [V] | Modificateur de district `GarbageProduction` (`GarbageAccumulationSystem.cs:395`) |
| Compost, flux séparés | Système maison | Une seule ressource `Garbage` : notre comptabilité décrémente `m_Garbage` (précédent `GarbageTruckAISystem.cs:1045`) |
| Gare fret à sélecteur | Probable, système maison | Ressources fixées sur le prefab (`CargoTransportStation.cs:96`) ; composant sauvegardé par instance + système, à tester |
| Fret fluvial | Incertain, priorité basse | Aucune contrainte de tirant d'eau trouvée ; canal creusé non vérifié |
| Agriculture urbaine | Probable | Producteur non extracteur de `Vegetables`/`Food`, sans verrou de terrain [S] |
| Carte de chaleur | Oui, maison | Modèle `CellMapSystem<T>` + `GroundPollutionSystem` |
| Eaux pluviales | Maison | `SoilWaterSystem` n'a pas de phase d'update (`SystemOrder.cs:930`) : code mort, à réveiller ou refaire |

## Idées nouvelles (veille du 08/12/2026)

Ce qui n'était pas encore listé dans `design.md` et les références, par intérêt :
1. **Jauge d'équité canopée/chaleur** par district (contre le « solarpunk d'enclave »). NOAA Tree Equity Score.
2. **Gratuité des transports, version honnête** : d'où viennent les nouveaux voyageurs (Dunkerque +85 %, la
   moitié venus de la voiture ; Tallinn surtout de la marche).
3. **Hôtel logistique à toit productif** : Chapelle International (Paris 18e), 2 trains/jour ≈ 60 camions,
   ferme de 7 000 m² sur le toit → extension « toit » du hub (ferme, solaire).
4. **Facteur de biotope** (Berlin, Malmö, Helsinki) : une politique relie chaleur, pluie et biodiversité.
5. **Réseau de froid par l'eau de la rivière** (Paris, saturé à la canicule de juin 2026).
6. **Livraisons de nuit silencieuses** (PIEK, Pays-Bas) pour les camions restants.
7. **Refuges climatiques** (Barcelone, 400 lieux à 10 min à pied).
8. **Trame verte et indice de biodiversité** (Singapour) ; faune qui revient dans Chirper.
9. **Redevance pluviale incitative** (Berlin : au m² imperméabilisé, −50 % si perméable).
10. **Indicateur de boucles fermées** (Hammarby, Stockholm) pour le score solarpunk.
11. **Flotte du hub comme batterie de quartier** (Utrecht, véhicules bidirectionnels).
12. **Rues ouvertes périodiques** (Ciclovía de Bogotá).
13. **Chaleur du métro** réinjectée (Bunhill 2, Londres).
14. **Banque de matériaux de réemploi** (Rotor, Bruxelles).
15. **Consigne avec retour par le hub** (pilote Citeo ReUse 2025-2026).

Appuis au fret fluvial : IKEA Paris par barge (18 000 camions en moins depuis 12/2022), Hambourg DECARBOMILE
(péniche + vélo-cargo).

### Mods CS2 récents à connaître

- **Bottlenecks** (163289, 1.7) : « bulk freight optimisation », fret entre gares par ligne cargo au lieu du
  camion ; recoupe nos modules rail. À tester en compagnon.
- **Battery Regulation System** (157287) : décharge parallèle des batteries ; candidat pour le module 16.
- **Adjust All Speed Limits** (149990) : vitesses des pistes vélo/piéton.
- EnergyMix, AutoTramLines (GitHub) : à surveiller.

### Demandes de joueurs non comblées

Zone d'attente et accès séparés pour les camions aux gares de fret ; pistes cyclables sur rues piétonnes et
zonage le long des pistes ; pluie, inondation, drainage ; éolien jugé trop fort (l'intermittence se sent peu).
