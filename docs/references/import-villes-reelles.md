# Réparer des villes réelles : import de cartes (recherche du 08/12/2026)

Origine : Michaël aime « réparer des villes réelles » et a vu l'import de carte de Junxions. Recherche web, sources
lues le 08/12/2026 ; « non trouvé » = absent des sources lues.

## Junxions (CyberStorm / Hooded Horse)

- Import par coordonnées : terrain (ArcGIS), emprises de bâtiments et routes OSM « comme guides », image satellite
  en repère ([wiki non officiel](https://junxions.wiki/Import), [Steam](https://store.steampowered.com/app/1447250/Junxions/)).
  Bâtiments simplifiés ([80.lv](https://80.lv/articles/use-real-world-maps-in-this-city-builder-about-traffic-engineering)).
  « Chunks » de carte : non trouvé.
- Pas sorti : repoussé à 2027 (annonce du 30/10/2026). Modding complet et Steam Workshop annoncés. Jeu de trafic,
  sans climat ni ville simulée.

## Cities: Skylines II

- **OSM Importer** (digiphreniac, [Paradox Mods 144297](https://mods.paradoxplaza.com/mods/144297/Windows),
  [GitHub](https://github.com/digiphreniac/cs2-osm-importer)) : dans l'éditeur de cartes, un `.osm` donne routes,
  ponts, tunnels, rail, tram, parcs, lacs, zonage optionnel. Carré jouable de 14,3 km. Déclaré 1.6 ; 1.7 non vérifié.
  Pas de bâtiments réels : le jeu fait pousser les siens sur le zonage.
- **ImportEarthLocation** ([GitHub, MIT](https://github.com/kentherussell/ImportEarthLocation)) : terrain + routes
  et rail, en cours de développement.
- Aides : calque OSM 1:1, PNG de zonage pour Image Overlay (utilisé pour Tours), générateurs de heightmap.
- Faisable en mod C# : l'importer crée par tronçon une `CreationDefinition` + `NetCourse`, appliquées par les
  systèmes du jeu comme un outil. Bâtiments 3D réels depuis OSM : aucun mod trouvé.

## Transport Fever 3

- Sorti le 29/09/2026 (PC, Linux, consoles), [74 % positifs sur Steam](https://store.steampowered.com/app/3493540).
- Modding : Mod Hub intégré (mod.io), pas de Steam Workshop, mods TF2 non compatibles. Langage de script : non trouvé.
- Villes autonomes (pas de zonage), bruit, pollution et congestion pèsent sur leur croissance. Climat = zones
  climatiques et pollution, ni chaleur ni eaux pluviales. Import de carte réelle : non trouvé (TF2 a
  [OSM-TPF2 Importer](https://github.com/Vacuum-Tube/OSM-TPF2-Importer)).

## Autres

NIMBY Rails : carte du monde OSM, rail, Linux, modding non trouvé. Workers & Resources : heightmap seule.

## Lecture pour le projet

Le plus court vers « réparer une ville réelle » reste CS2 : OSM Importer (routes, rail, zonage) sur une carte
vierge, puis notre mod par-dessus. À tester en 1.7 avant tout ; Michaël décide si on en fait un jalon.

## Idée de Michaël (08/12/2026) : un « Junxions » pour CS2, plus tard

Pas maintenant ; peut-être un **second mod**. L'idée : une fenêtre « Map import » comme celle de Junxions :
- latitude et longitude ;
- largeur et hauteur en carrés ;
- source du relief (EU-DEM), peinture du terrain, infrastructures, calque ;
- taille et résolution du terrain.

Elle afficherait une carte OSM découpée en carrés numérotés, qu'on importe ou réimporte un par un (+ pour
ajouter, − pour retirer). Dans CS2, l'import poserait le **relief, les routes et le rail, et les zones** déduites
de l'usage du sol OSM. Junxions place même les bâtiments. OSM Export (mod CS2) semble abandonné ; OSM Importer
(144297) est le précédent le plus proche, à étudier avant tout plan.
