# Eaux pluviales : ce que fait le jeu (décompilé 1.7, lu le 09/12/2026)

## `SoilWaterSystem` (Game.Simulation)

- `CellMapSystem<SoilWater>` 128 × 128, `m_Amount` / `m_Max` (8192) par cellule, initialisé à 1024.
- **Jamais mis à jour** : `SystemOrder.cs` n'enregistre que son `PostDeserialize` (l. 930). Son `OnUpdate`
  n'est appelé par aucune phase.
- Le job (`SoilWaterTickJob`) : diffusion de l'eau du sol entre cellules voisines selon la pente, apport de la
  pluie (`ClimateSystem.precipitation` au-delà de 0,5, au carré, × `m_RainMultiplier`), infiltration de l'eau de
  surface, débordement quand le sol est saturé, écrits dans une texture `SoilWaterTexture`.
- **La simulation de l'eau ne lit pas cette texture** : `WaterSystem` garde une référence au système
  (l. 442, 879) sans s'en servir. Réveiller le système ne mettrait donc pas d'eau dans les rues.
- Seul effet réel : un compteur `FloodCounterData` (pluie soutenue) qui, au-delà de 20, crée un événement
  `FloodData` (`WaterLevelChange`) : la montée des eaux des catastrophes, sur toute la carte. Trop brutal pour
  une pluie d'orage.

## Conséquence pour le mod (décision de Michaël du 09/12 : « réveiller les inondations »)

Réveiller le système vanilla tel quel ne donne pas d'inondation de rue, seulement la catastrophe globale. Piste :
un système à nous, sur le modèle de la carte de chaleur (`Climate/HeatIslandSystem`) :

- grille de ruissellement : part imperméable d'une cellule (bâti, routes) contre sa part perméable (parcs,
  arbres, noues, sols perméables) ;
- une pluie forte (`precipitation`) remplit les cellules imperméables au-delà de ce que le sol et les égouts
  absorbent ;
- effet visible : de l'eau dans les points bas (sources d'eau temporaires du jeu, à étudier : `WaterSourceData`,
  sauvegarde et retrait du mod), et un effet de jeu (rues lentes, bâtiments touchés, bien-être) ;
- leviers : noues (extension ou objet le long des rues), sols perméables (politique de district), places-bassins.

À vérifier avant le plan : comment ajouter de l'eau localement sans laisser d'entité dans la sauvegarde.
