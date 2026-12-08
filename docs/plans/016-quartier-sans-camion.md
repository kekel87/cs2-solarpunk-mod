---
status: in-progress
created: 2026-12-08
updated: 2026-12-08
---

# Plan 016 : quartier sans camion

## Ce que tu verras en jeu

- Dans le rayon d'un Local Hub (600 m), les commerces sont livrés **seulement** par le vélo-cargo ou le petit véhicule
  du hub : plus de fourgon `EU_DeliveryVan` qui vient acheter **au** hub.
- Un commerce hors rayon n'achète plus au hub par camion : le hub garde son stock pour son quartier.
- Si le hub ne peut pas servir un bien pendant un jour de jeu, le commerce achète ailleurs comme avant (repli),
  et ce repli est compté (panneau au plan 017).

## Objectif

Lot A6 de la feuille de route 014 (choix de Michaël du 08/12 : chantier « quartier sans camion »).

## Contexte (lu en jeu et dans le décompilé 1.7.0f1, 08/12)

- **Cause des fourgons vus le 06/12 (vérifiée en jeu)** : le hub porte un `PropertyRenter` (posé par
  `Station/CargoUpgradeRenterSystem` pour que les trains le livrent, plan 013 cause 2). Or toute entité avec
  `CargoTransportStation` et des `Resources` est candidate vendeur (`ResourcePathfindSetup.cs:662-683`), et
  `ResourceBuyerSystem.cs:593-605` accepte une destination à `PropertyRenter`. Tout commerce de la ville peut donc
  acheter au hub, en fourgon.
- Achats des commerces : `BuyingCompanySystem` crée un `ResourceBuyer`, `ResourceBuyerSystem` cherche le vendeur
  (pathfind `Road | CargoLoading`), paie à la sélection (:651) puis crée le `TripNeeded` (:672).
  `Hub/HubSaleSystem` intercepte déjà, avant `ResourceBuyerSystem`, les achats des commerces du rayon que le hub
  peut servir (stock ≥ la moitié, `HubSaleSystem.cs:267-290`).
- Analyse `game-designer` (08/12) : interdire au moment de l'achat, jamais du chemin (un camion supprimé après
  paiement fait perdre la marchandise).

## Défauts (à contester au débrief)

1. **Le hub ne vend jamais par camion.** Après la recherche de vendeur et avant `ResourceBuyerSystem`, un
   `ResourceBuyer` dont la destination trouvée est un hub est remis à zéro (`PathInformation` et `PathElement`
   retirés, comme le jeu pour un vendeur périmé) et le hub est noté « exclu » pour ce commerce. La recherche suivante
   peut retomber sur le hub : on compte les relances, et au-delà de 3 pour un même commerce, le commerce est servi
   par le repli vanilla d'un autre vendeur… ce que le jeu ne permet pas de forcer. **Point à vérifier en jeu avant
   de coder plus loin** : combien de recherches retombent sur le hub. Si c'est la majorité, passer au point 1 bis.
   1 bis. Retirer le hub des vendeurs candidats en retirant la route de ses recherches (comme
   `Waste/GarbageRailOnlySystem`, mais côté cible, non trivial) : lot séparé, question pour Michaël.
2. **Commerces du rayon** : `HubSaleSystem` sert déjà. Quand le hub ne peut pas servir (stock court), le commerce
   **attend** au lieu d'acheter ailleurs, tant que le hub a une ligne cargo connectée. Au-delà d'**un jour de jeu**
   (262 144 images) sans service pour ce bien, repli vanilla. Délai en mémoire, par hub et ressource.
3. Exemptés : camions vers ou depuis le hub (son réapprovisionnement), achats industriels et de services, courrier,
   bennes, matériaux de montée de niveau, connexions extérieures.

## Fait (08/12)

- Point 1, première version (abandon de l'achat une fois le hub trouvé) : vu en jeu, mais des commerces
  retombaient sans cesse sur le hub (23 abandons en 65 000 images). Remplacée, avec l'accord de Michaël, par le
  **point 1 bis** : `Hub/HubNoTruckSaleSystem` reconstruit une fois la requête des vendeurs du jeu
  (`ResourcePathfindSetup.m_ResourceSellerQuery`) avec `GarbageFacility` en plus dans `None`. Le hub en porte un,
  aucun vendeur vanilla n'en a (un centre de recyclage n'est vendeur qu'avec notre embranchement). Log
  « hubs removed from the game's seller search ».
- Point 2 : `HubSaleSystem.ShouldWait` (commerces seulement, hub le plus proche qui stocke le bien, attente
  remise à zéro à chaque vente du bien par ce hub, repli après 262 144 images). Log « waiting for the hub /
  bought elsewhere ».

## Étapes

1. `Hub/HubNoTruckSaleSystem` : point 1 (lecture, compteur, log toutes les 50).
2. Mesure en jeu, 1 jour de jeu, partie « Solarpunk recette 013 » : nombre de `ResourceBuyer` coupés, nombre de
   `DeliveryTruck` dont la cible est un hub, avant/après.
3. Point 2 dans `HubSaleSystem` (attente et repli à un jour).
4. Test : 0 fourgon vers un hub sur 1 jour de jeu ; aucun commerce du rayon à stock nul plus d'un jour.

## Risques

- Commerces qui attendent trop : faillites. Le repli à un jour borne le risque ; à mesurer en recette.
- Argent : `HubSaleSystem.Sell` débite le commerce sans créditer d'expéditeur (decision-034) ; inchangé ici.
