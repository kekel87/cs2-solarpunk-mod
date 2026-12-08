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
