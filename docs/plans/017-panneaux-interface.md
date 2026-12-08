---
status: done
created: 2026-12-08
updated: 2026-12-08
---

# Plan 017 : panneaux d'interface

## Ce que tu verras en jeu

- Le panneau d'un Local Hub commence par une **ligne d'état** : « Approvisionné » en vert, ou « Pénurie : Nourriture,
  Boissons » en orange. Il affiche aussi les commerces qui attendent le hub et ceux qui sont repartis acheter
  ailleurs (plan 016).
- Le panneau d'une installation à embranchement (centre de recyclage, décharge, incinérateur) a une section
  **« Embranchement ferroviaire »** : déchets en route par train, livraisons en cours, hubs expéditeurs.
- Le panneau Solarpunk (bouton en haut à gauche) gagne une section **« Hubs de quartier »** : nombre de hubs,
  trajets de camion évités, commerces en attente, hubs en pénurie.
- En posant un hub, les **cercles de rayon** (vélo-cargo, petit véhicule) s'affichent déjà sous le curseur.

## Contexte

Lot B1 de la feuille de route 014. Recherche : `docs/references/ui-mods-cs2.md` (motifs 1, 2, 5). Existant :
`UI/src/hub/hub-section.tsx` (section hub, 08/12), `UI/src/info/city-info-panel.tsx` (panneau ville),
`UI/src/district/district-section.tsx`, `Hub/HubRadiusOverlaySystem.cs` (cercles autour du hub sélectionné).

## Étapes

1. `HubSaleSystem` : compter attentes et replis par hub dans `HubSaleCount`, exposer les biens en pénurie
   (`m_ShortSince`) ; `SolarpunkHubSection` écrit `shortResources[]`, `waitingShops`, `fallbacks`.
2. Section hub : ligne d'état en tête (couleurs vanilla `--positiveColor` / `--warningColor`), lignes attente / repli.
3. `Waste/SolarpunkSidingSection` (nouveau, `InfoSectionBase`) sur un bâtiment dont le prefab est hôte
   d'embranchement et qui porte l'extension : déchets en route par train, livraisons en cours, hubs expéditeurs
   (demandes de transfert entrantes de l'installation). Écart (08/12) : pas de compteur « reçus par train », le
   déchargement se fait dans un job Burst du jeu (`TransportBoardingHelpers`) ; le stock est déjà dans le panneau
   vanilla.
4. Panneau ville : section « Hubs de quartier » (bindings dans `SolarpunkInfoUISystem`).
5. `HubRadiusOverlaySystem` : cercles aussi sous l'aperçu (`Temp`) quand l'outil pose un hub.
6. Textes FR / EN dans `CityInfoLocale`.
7. Vérification en jeu : captures (fenêtre 1600×900) et valeurs lues par eval, comparées à l'ECS.

## Suivi (08/12)

- Étapes 1, 2, 5 faites et vues en jeu : ligne d'état « Approvisionné », compteurs, cercles sous l'aperçu de pose.
  Revue : libellés des compteurs précisés (totaux depuis le chargement), pénurie levée dès 1 t en stock.
- Étape 3 vue en jeu : « Déchets en route par train 30 t, 1 livraison, 1 hub expéditeur », identique à l'ECS.
- Étape 4 codée (bindings `hubCount`, `hubTruckTripsAvoided`, `hubShopsWaited`, `shortHubCount`), valeurs lues
  par eval ; rendu du panneau ville **pas encore vu** (le bouton n'a pas pu être cliqué par souris virtuelle parmi
  ceux des autres mods) : à voir en recette.
- Piège : `View.ExecuteScript` a bloqué le fil principal deux fois (session de débogage perdue, jeu à relancer) ;
  faire défiler un panneau par la molette virtuelle (`MouseState.scroll`) à la place.

- 08/12 soir : panneau ville vu en jeu (bouton arbre et banc, 2e en haut à gauche, identifié sur capture agrandie
  avant le clic) ; section « Hubs de quartier » : 2 hubs, 0 trajet évité, 0 commande reportée, 0 hub en pénurie,
  identique à `HubSaleSystem`. Plan terminé ; ressenti : recette Michaël.

## Hors périmètre

Infoview de district coloré (Harmony sur `ObjectColorSystem`), graphes : plus tard si besoin.
