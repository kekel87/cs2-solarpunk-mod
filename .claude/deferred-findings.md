# Problèmes laissés pour plus tard

Une ligne par problème : `chemin | quoi | pourquoi laissé | date`.
Avant de modifier un fichier ou un dossier, chercher son chemin ici (`grep`).

scripts/cs2/claude-mode.sh | set -e : un debug-patch apply/revert en échec laisse le mode à moitié posé (sink, drapeau) ; wineserver encore actif peut réécrire user.reg après l'arrêt du jeu ; pas de contrôle que le sed a trouvé display_mode | nits de revue, script vérifié en jeu le 06/12 | 2026-12-06
src/SolarpunkMod/Hub/HubSaleSystem.cs | rayon seul : un commerce séparé du hub par une rivière ou une voie ferrée peut le choisir (trajet long ou impossible) | choix validé par l'humain, à surveiller | 2026-12-06
src/SolarpunkMod/Hub/LocalHubBuildingSystem.cs | sauvegarde avec un ancien hub (clone d'octobre) et retrait du mod avec quai posé : non testés | scénario 6 de recette jugé « osef » par l'humain | 2026-12-06
src/SolarpunkMod/Hub/HubNoGarbageTransferSystem.cs | lecture/écriture EntityManager par hub à chaque frame (point de synchro) | acceptable avec peu de hubs ; passer en job si ça coûte | 2026-12-06
src/SolarpunkMod/Station/CargoUpgradeCloner.cs | m_MaxTransports -1 (NoRoadVehicles) : bonus de -5000 par véhicule possédé dans ResourcePathfindSetup.cs:560-562, hubs et hôtes partenaires attractifs | voulu pour un coût fini, à surveiller (relais hub → hub) | 2026-12-06
src/SolarpunkMod/Hub/LocalHubBuildingSystem.cs | HubSize : classe imbriquée publique à champs publics modifiables (LocalHub, UrbanLocalHub en static readonly mais mutables) | revue 018 : suggestion, immuabilité via constructeur à 19 paramètres jugée plus lourde que le risque | 2026-12-08
src/SolarpunkMod/Waste/GarbageRailOnlySystem.cs | OnUpdate boxe le JobHandle et chaque SetupQueue (réflexion) à chaque image : quelques dizaines d'octets de déchets managés | revue A7 : coût faible, correctif propre (délégués compilés) plus lourd que le gain | 2026-12-08
src/SolarpunkMod/Rail/RailQuayRefreshSystem.cs | marque tous les quais Updated à chaque chargement, pour toujours (migration ponctuelle) ; vérifier qu'une ligne cargo branchée survit à la reconstruction | revue A7 : à borner quand les vieilles parties seront migrées | 2026-12-08
src/SolarpunkMod/Station/CargoUpgradeRenterSystem.cs | ajoute un PropertyRenter à toute gare cargo sans locataire, y compris bâtiments vanilla ou d'autres mods (écriture sauvegardée) | revue A7 : limiter aux hôtes de nos améliorations ; retrait du mod testé sans erreur (A8, 08/12) | 2026-12-08
src/SolarpunkMod/Waste/NoGarbageByRoadSystem.cs | retire les déchets de toutes les connexions extérieures routières, même sans hub ni embranchement | revue A7 : choix de design à confirmer (game-designer, débrief) | 2026-12-08
src/SolarpunkMod/Station/NoRoadTransferFilterSystem.cs | tourne à chaque image (le système vanilla, 1 image sur 16) avec GetBuffer sur toutes les gares cargo | revue A7 : acceptable tant qu'il y a peu de gares | 2026-12-08
src/SolarpunkMod/Policies/ (+ Climate, Waste, Energy) | 6 systèmes de politique de district copiés (PolicyEntity, OnGamePreload, Get…Districts) | à factoriser avec la 7e politique « Toits productifs » | 2026-12-09
src/SolarpunkMod/Info/SolarpunkInfoUISystem.cs | requêtes véhicules, LiveQuery et échantillonnage modal dupliqués avec SolarpunkDistrictSection | refactor sans bug actuel, à faire avec la refonte UI | 2026-12-09
src/SolarpunkMod/Info/SolarpunkInfoUISystem.cs | véhicules Unspawned peut-être comptés « en circulation » | à vérifier en jeu avant d'exclure | 2026-12-09
src/SolarpunkMod/Hub/HubDeliveryVehicles.cs | CreateDriver construit une liste de chunks et Complete() par véhicule | coût faible, une passe sur 16 images | 2026-12-09
src/SolarpunkMod/Hub/ | recherche d'amélioration active et construction d'extensions dupliquées (HubSale, RooftopFarm, WasteExtension, BusQuay, UndergroundRoadAccess) ; BuildHub/BuildVerticalFarm règlent les mêmes composants | refactor sans bug, la ferme de toit va devenir une politique | 2026-12-09
src/SolarpunkMod/Climate/HeatIslandSystem.cs | appels EntityManager par bâtiment et par ménage | 16 passes/jour, durée journalisée ; ComponentLookup si > quelques ms | 2026-12-09
src/SolarpunkMod/Waste/RailSidingSystem.cs | retrait du mod avec embranchement posé, ligne tram cargo active, train de déchets en route, nouvelles politiques actives : non testé | scénario de recette avant publication | 2026-12-09
src/SolarpunkMod (Hub, Waste, Climate, Station) | PassesPerDay = 16 et LotCellSize = 8 redéclarés dans 3-4 systèmes | cadences indépendantes par système, factoriser touche des fichiers hors lot | 09/12/2026
src/SolarpunkMod/Climate/StormwaterSystem.cs, Policies/CarFreeLaneSystem.cs, Policies/StreetParking.cs | test « rue dans un district actif » (BorderDistrict) copié 3 fois → helper dans DistrictPolicySystemBase | refacto transverse, hors /simplify du 09/12 | 09/12/2026
src/SolarpunkMod/Hub/UrbanFarmSystem.cs, Climate/RoofPolicyOverlaySystem.cs | même EntityQueryDesc logements/commerces définie deux fois ; Grow() appelé par bâtiment au lieu d'une fois par hub ; FindHubs refait aussi dans HubWasteExtensionSystem | gain modeste (1 passe sur 16/jour) | 09/12/2026
src/SolarpunkMod/Waste/HubWasteExtensionSystem.cs | Room() recalcule la limite de stock 4-6 fois par extension ; TakeGarbage alloue une NativeList et lit GarbageProducer deux fois par foyer | gain modeste, par passe | 09/12/2026
src/SolarpunkMod/Info/SolarpunkInfoUISystem.cs | deux anneaux de 10 échantillons au même motif → SampleRing<T> | lisibilité seulement | 09/12/2026
