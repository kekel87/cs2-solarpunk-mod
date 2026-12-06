# Problèmes laissés pour plus tard

Une ligne par problème : `chemin | quoi | pourquoi laissé | date`.
Avant de modifier un fichier ou un dossier, chercher son chemin ici (`grep`).

scripts/cs2/claude-mode.sh | set -e : un debug-patch apply/revert en échec laisse le mode à moitié posé (sink, drapeau) ; wineserver encore actif peut réécrire user.reg après l'arrêt du jeu ; pas de contrôle que le sed a trouvé display_mode | nits de revue, script vérifié en jeu le 06/12 | 2026-12-06
src/SolarpunkMod/Hub/HubSaleSystem.cs | rayon seul : un commerce séparé du hub par une rivière ou une voie ferrée peut le choisir (trajet long ou impossible) | choix validé par l'humain, à surveiller | 2026-12-06
src/SolarpunkMod/Hub/LocalHubBuildingSystem.cs | sauvegarde avec un ancien hub (clone d'octobre) et retrait du mod avec quai posé : non testés | scénario 6 de recette jugé « osef » par l'humain | 2026-12-06
