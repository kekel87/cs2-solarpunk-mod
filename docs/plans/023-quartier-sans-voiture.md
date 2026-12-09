# Plan 023 : quartier sans voiture (module 5, phase D)

statut: in-progress (lancé en autonomie la nuit du 08/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Une politique de district « Quartier sans voiture » (Circulation) : les rues du district deviennent comme des
  voies de bus pour le calcul d'itinéraire. Voitures particulières et camions le contournent ; bus, trams,
  services, vélos et piétons passent.
- Les rues en bordure restent ouvertes, sauf si le district voisin est aussi sans voiture (règle vanilla des
  interdictions de district).
- Avec « Fin du stationnement résidentiel » et les vélos-cargo du hub, le district vit sans voiture.

## Mécanique (vérifiée dans le décompilé et en jeu)

Une voie `CarLaneFlags.PublicOnly` donne la règle `ForbidPrivateTraffic` à son arête d'itinéraire
(`PathUtils.GetCarDriveSpecification`), ignorée par les véhicules de service et les transports en commun, coûteuse
pour les autres : c'est le comportement d'une voie de bus (évitement fort, pas un mur). `CarLane` est sauvegardé,
le graphe d'itinéraires non (`PathfindQueueSystem.PreDeserialize`). Donc `CarFreeLaneSystem` pose `PublicOnly`
juste avant `LanesModifiedSystem` (toutes les voies après un chargement, sinon les créées ou mises à jour) et
`CarFreeLaneRestoreSystem` le retire juste après : la règle ne vit que dans le graphe. Retirer le mod libère les
rues au chargement suivant. À l'activation ou la désactivation, les voies du district repassent au calcul
(`PathfindUpdated`).

## Étapes

- [x] 1. Politique `SolarpunkCarFreeDistrict`, textes FR/EN, voies marquées autour de `LanesModifiedSystem`
- [ ] 2. Recette : une voiture contourne le district, un bus et un camion poubelle y passent
- [x] 3. Livraisons des commerces du district : par le hub et ses vélos-cargo seulement (aujourd'hui les camions
  évitent le district mais peuvent encore y entrer, la règle est un coût)
- [x] 4. Parking-relais en bordure : couvert par le jeu (parkings vanilla posés en bordure), sans code
- [ ] 5. Générateur de quartier sans voiture (design module 5 bis)

## Suivi

- 08/12 : étape 1. Activée sur un district par l'événement `Modify` : log « 464 lanes handed to the pathfinder
  again ». Point d'arrêt dans `CarFreeLaneRestoreSystem` : 464 voies `PublicOnly` pendant la passe, drapeau retiré
  après (voie 89972 relue sans `PublicOnly`). Effet sur la circulation pas encore observé.
- 09/12 : étape 3. Choix de Claude : un commerce d'un district sans voiture, dans le rayon d'un hub qui stocke le
  bien, attend son hub sans limite (au lieu d'un jour) : aucun camion ne vient le livrer. Un bien que le hub ne
  stocke pas (ou hors rayon) reste au jeu. `HubSaleSystem.ShouldWait` reçoit `carFree` (district du bâtiment via
  `CurrentDistrict`). Vérifié en jeu : politique activée sur le district du hub 85835, un acheteur du district
  arrive dans `ShouldWait` avec `carFree = true` (bien non stocké : laissé au jeu).
- 09/12 : retrait du mod, premier essai. Sauvegarde « Solarpunk retrait 026 » écrite par `GameManager.Save` (eval) avec :
  sans voiture, tri et coefficient de biotope actifs, une extension composteur, un quai fret, l'embranchement
  déchets. Sans le mod (dossier `Mods/SolarpunkMod` déplacé puis remis) : la partie se charge, **0 erreur** au
  journal ; la simulation n'a pas tourné, une fenêtre « Politique de confidentialité » Paradox attendait un clic
  (consentement, laissé à Michaël). Avec le mod, rechargée : 1 district sans voiture, composteur et quai présents.
- 09/12 : **attente plafonnée (revue game-designer)**. Un hub sans quai fret n'est jamais approvisionné : l'attente
  sans fin affamait ses commerces. Désormais : en quartier sans voiture, 5 jours si le hub a un quai fret actif, sinon
  1 jour comme ailleurs ; ensuite un camion peut entrer (la règle est un coût, pas un mur). Vérifié : `HasFreightQuay`
  vrai sur le hub avec quai, faux sur l'autre.
- 09/12 : étape 4, **choix de Claude, à relire** : pas de bâtiment du mod. Un trajet en voiture vanilla est un seul
  calcul voiture → place de stationnement → marche (`PathfindTargetSeekerData` lit `ParkingLane`). Les rues du district
  sans voiture coûtant cher, le calcul choisit déjà une place hors du district puis la marche : un parking vanilla
  posé en bordure (avec un arrêt de bus ou de tram) fait le parking-relais. À observer en recette avec l'étape 2.

