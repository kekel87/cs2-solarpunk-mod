# Plan 021 : stockages d'énergie (module 16)

statut: in-progress (lancé en autonomie la nuit du 08/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Dans le menu Électricité, 7 nouveaux stockages, du volant d'inertie (un quart d'heure) à l'hydrogène vert
  (trois jours), avec chacun sa puissance, sa durée et son coût.
- Sur une centrale solaire, une amélioration « Réservoir de sels fondus » qui garde 8 h de puissance pour la nuit.
- Les stockages se chargent sur le surplus et se vident quand la production manque (comportement de la batterie
  de secours vanilla).
- Les coups durs (panne de centrale, sécheresse, nuit sans vent) arrivent dans un second temps.

## Mécanique (vérifiée dans le décompilé)

Composant vanilla `Battery` (`m_PowerOutput`, `m_Capacity` en heures × puissance, ×85 ticks). Décharge seulement en
déficit, charge seulement en surplus, après les producteurs (`ElectricityFlowJob.cs:133-161, 232-240`). Les
stockages sont des copies de `EmergencyBatteryStation01` (22 × 10, 150 000 / 25 000, 2 MW, 2,5 h).

## Valeurs (choix de Claude, à relire)

| Prefab | Nom FR | Puissance | Durée | Coût | Entretien |
|---|---|---|---|---|---|
| `SolarpunkFlywheelStorage` | Volant d'inertie | 2 MW | 0,25 h | 45 000 | 3 000 |
| `SolarpunkSodiumBattery` | Batterie sodium | 2 MW | 4 h | 200 000 | 20 000 |
| `SolarpunkGravityTower` | Tour de gravité | 1,5 MW | 6 h | 360 000 | 25 000 |
| `SolarpunkSandBattery` | Batterie de sable | 0,5 MW | 24 h | 120 000 | 8 000 |
| `SolarpunkPumpedHydro` | STEP | 2,5 MW | 10 h | 560 000 | 38 000 |
| `SolarpunkCompressedAir` | Air comprimé | 2 MW | 12 h | 400 000 | 27 000 |
| `SolarpunkGreenHydrogen` | Hydrogène vert | 0,5 MW | 48 h | 270 000 | 20 000 |
| `SolarpunkMoltenSalt` (amélioration) | Sels fondus | 1 MW | 8 h | 90 000 | 6 000 |

Logique : courte durée = forte puissance pas chère ; longue durée = cher, sauf le sable (lent, chaleur).
**Limite du jeu** : `BatteryData.capacityTicks` = 85 × capacité en entier 32 bits, débordement au-delà de
25,26 MWh par bâtiment (amélioration comprise) : `EnergyStorageSystem.MaxCapacity`, plafond et avertissement.

## Étapes

- [x] 1. Les 7 stockages, clones de la batterie de secours, textes FR/EN, menu Électricité
- [x] 2. Sels fondus, amélioration des centrales solaires (`ServiceUpgrade` + `Battery`, combinés par le jeu)
- [~] 3. Modèles propres : parc de batteries (volant, sodium, sable), tour de gravité, parc de réservoirs (hydrogène, air comprimé) ; la STEP garde le modèle vanilla
- [x] 4. Coups durs désactivables dans les options : panne aléatoire de centrale, sécheresse des barrages, nuit sans vent
- [x] 5. Batteries des bus et trams au dépôt (9e stockage)
- [x] 6. Panneau production / consommation / stockage sur 24 h
- [ ] 7. Retrait du mod : un stockage posé devient un objet manquant

## Suivi

- 08/12 : étape 1. Log `Energy storages built` (7). STEP lue dans le monde : `BatteryData` 40 MWh / 4 MW, coût
  900 000, groupe Electricity, débloquée, nom FR. Une batterie sodium posée par définition naît à 10 %
  (68 000 000 = 10 % de 8 MWh × 85, `m_InitialBatteryCharge`), comme la vanilla. Charge et décharge pas vues : posée hors route, donc hors réseau.
- 08/12 : étape 2. `SolarpunkMoltenSalt` proposé sur `SolarPowerStation01` (seule centrale avec `SolarPoweredData`) :
  4e entrée de son `BuildingUpgradeElement`, `BatteryData` 8 MWh. Pas posée (outil non pilotable sans focus).
- 08/12 : étape 4 (`Energy/EnergyHardshipSystem`). Juste après `PowerPlantAISystem` (même intervalle de 128), il
  baisse la capacité du lien producteur des centrales touchées : rien n'est sauvegardé, la passe suivante du jeu
  remet la production (chargement ou retrait du mod = fin du coup dur). Chaque jour de jeu : panne 15 % (une
  centrale à 0 pendant 4 à 12 h), sécheresse 4 % (barrages à 30 % pendant 3 à 6 jours), nuit sans vent 25 %
  (éoliennes à 0 de 20 h à 6 h). 3 options, actives par défaut. Vérifié en jeu, panne forcée par eval sur la
  centrale solaire : production 0, sa batterie se vide (flux −47 264), puis retour à 1,37 MW à la fin.
  Piège : la centrale solaire vanilla porte un `Battery`, ne pas l'exclure. Sécheresse et nuit sans vent pas vues
  (ni barrage ni éolienne dans la sauvegarde). Reste : prévenir le joueur (notification), aujourd'hui seul le log
  le dit.
- 08/12 : étape 3, premier modèle. `assets/buildings/battery-yard/` (`SolarpunkBatteryYard01`, 1 620 / 472
  triangles, UV_CHECK 0), importé sans erreur. Volant, sodium et sable passent sur ce modèle, lot 6 × 4 au lieu de
  22 × 10. Sous-objets, chemins et terrassement vanilla retirés ; seuls les 3 marqueurs électriques restent,
  replacés sur le lot, car une batterie se branche par eux (`ElectricityBuildingGraphSystem.FindMarkerNodes`) et
  non par sa route. Vu en jeu : modèle affiché, haie côté rue, raccordé à la rue. Raccordement au réseau pas vu :
  ma pose par définition ne crée pas les sous-réseaux (vérifié, la batterie vanilla posée de même ne se branche
  pas non plus). À voir en recette, posée à l'outil.
- 08/12 : revue de code. Corrigés : état des coups durs remis à zéro au chargement (il passait d'une ville à
  l'autre), nuit sans vent non écrasée en cours, `QuayDecor.Dress` sans retour inutile, voies du quartier sans
  voiture marquées en un seul changement structurel, commentaires de sauvegarde exacts, fins de ligne de `Mod.cs`.
- 08/12 : relecture game-designer, appliquée.
  - Débordement de capacité trouvé : STEP, air comprimé et hydrogène dépassaient 25,26 MWh, avec des ticks négatifs
    ou faux. Correction par la puissance plutôt que la durée : les 10 à 12 h couvrent la nuit sans vent. Vérifié
    en jeu : STEP 25 MWh = 2 125 000 000 ticks, hydrogène 24 MWh.
  - Volant revalorisé, tour de gravité renchérie (classée « hype » dans la recherche).
  - Coups durs armés seulement si la ville a un stockage du mod (un bâtiment ou une amélioration `Solarpunk` avec
    `BatteryData`), aucun tirage au chargement (`m_LastDay` = jour courant, vérifié : 36 = 36, non armé dans la
    sauvegarde de test).
  - Panne : seulement parmi les centrales qui produisent, et pas s'il y en a moins de 2.
  - Sécheresse : 3 %, 2 à 4 jours, barrages à 50 %.
- 09/12 : étape 6. `Energy/EnergyHistorySystem` relève `ElectricityStatisticsSystem` (production, consommation,
  charge et capacité des batteries) toutes les 8 192 ticks (45 min de jeu ; le jeu exige une puissance de 2), 32
  relevés gardés en mémoire, vidés au chargement. Section « Électricité, dernières 24 h » du panneau de ville :
  trois rangées de barres (production, consommation sur la même échelle, charge des stockages en %).
  Vérifié en jeu : 3 relevés en ~24 000 ticks, dernier : production 1 553 100, consommation 235 393, charge
  500 000 / 500 000. Rendu de la section pas vu (ouvrir le panneau demande un clic).
- 09/12 : **raccordement vérifié**. Batterie sodium posée avec le vrai outil (souris virtuelle) au bord de la rue des
  Saules : `Building.m_RoadEdge` non nul, `ElectricityBuildingConnection` présent, modèle « parc de batteries »
  visible, efficacité 101 %. Après ~40 s à vitesse 8 : stock 68 000 000 → 116 661 438, flux +338 913 (charge sur le
  surplus). Le drapeau `Game.Tools.Hidden` présent sur le bâtiment ne le cache pas (vu à l'écran).
- 09/12 : **icônes du menu**. Les 7 clones n'avaient pas d'icône (`UIObject.m_Icon` vide → vignette vivante du jeu,
  image vide ; les vignettes vanilla venaient ici du mod Asset Icon Library). Chaque stockage reçoit une icône SVG du
  jeu (rotor, éclair, niveau de bâtiment, chauffage, barrage, air, électricité avancée). Vu dans le menu.
- 09/12 : **étape 5**. `SolarpunkDepotBatteries` (« Batteries de seconde vie »), amélioration de `BusDepot01` et
  `TramDepot01` : 1 MW, 4 h, 70 000, entretien 4 000, icône éclair (celle des bus électriques est déjà prise par
  l'amélioration vanilla du même dépôt). Le jeu donne la batterie à l'hôte (`Battery.GetUpgradeComponents`), mais un
  bâtiment ne rejoint le réseau que par des **marqueurs de ligne électrique**, les siens ou ceux de ses améliorations
  (`ElectricityBuildingGraphSystem.FindMarkerNodes`). Un dépôt n'en a pas : sans marqueur, la batterie ne faisait
  qu'alimenter le dépôt (îlot, flux −2 267). L'amélioration porte donc un marqueur basse tension de la batterie de
  secours, 1 m à l'intérieur de l'avant du terrain de chaque hôte (côté rue). Vérifié en jeu : dépôt posé et amélioré
  avec les vrais outils, raccordé, flux +337 251, stock 34 M → 97,7 M en 60 s à vitesse 8.
- 09/12 : **étape 4 finie : le joueur est prévenu**. La section « Électricité, dernières 24 h » du panneau de ville
  affiche une ligne d'alerte par coup dur en cours (« Centrale en panne : <nom> », « Sécheresse : barrages à
  moitié », « Nuit sans vent : éoliennes à l'arrêt »), liaison `hardTimes`. Vérifié par le débogueur (panne et
  sécheresse forcées) : centrale « Centrale photovoltaïque » à capacité 0, sécheresse vraie, textes FR présents.
  Rendu du panneau pas vu (son bouton n'est pas identifiable sans infobulle) : à voir en recette.
- 09/12 : **revue de code appliquée** et **batterie de quartier** (module 21). Les batteries à marqueur sont
  désormais **une amélioration par hôte**, nommée nom + hôte (`SolarpunkDepotBatteriesBusDepot01`,
  `…TramDepot01`, `SolarpunkHubFleetBatterySolarpunkLocalHub`, `…Large`, `…Underground`, `…Relay`) : chaque hôte a
  sa profondeur de terrain, un marqueur prévu pour un terrain plus profond tombait sur la rue d'un terrain moins
  profond. Batterie de quartier : vélos-cargo et utilitaires du hub branchés la nuit (recharge bidirectionnelle,
  Utrecht), 0,5 MW × 2 h, 30 000, entretien 2 000. Recherche du marqueur sûre (`FirstOrDefault`, log d'erreur).
  Enregistrement vérifié au journal (6 améliorations). Pose sur le hub **pas vérifiée** : l'outil d'amélioration
  reste en `UIDisable` au-dessus du hub (le jeu croit le curseur sur l'interface) ; même mécanisme que les dépôts,
  vérifié, mais à voir en recette.
- 09/12 : étape 3, deux modèles de plus. `assets/buildings/gravity-tower/` (`SolarpunkGravityTower01`, lot 4 × 4,
  1 460 / 442 triangles) pour la tour de gravité ; `assets/buildings/tank-yard/` (`SolarpunkTankYard01`, lot 6 × 4,
  1 808 / 596 triangles) pour l'hydrogène vert et l'air comprimé. Importés par eval en éditeur, 0 erreur. Le code
  associe un modèle à chaque stockage (`Models` : lot et position du transformateur). Vu en jeu, posés à l'outil :
  modèles affichés, côté rue juste, raccordés à la route, et **raccordés au réseau** (énergie stockée qui monte :
  tour 81 → 9 000 000, hydrogène 204 → 24 000 000), ce qui lève le doute du 08/12. Reste sans modèle propre : la STEP
  (modèle vanilla, choix : un bassin demande un relief, laissé de côté).

