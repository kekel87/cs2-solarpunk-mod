# Plan 026 : climat urbain (modules 8, 9, 22, phase I)

statut: in-progress (lancé en autonomie le 09/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Dans les politiques de district (Services), « Coefficient de biotope » : le district consomme 10 % d'électricité
  en moins et le bien-être de ses habitants gagne 5 points.
- Dans le panneau de ville, section « Chaleur urbaine » : la part des habitants en îlot de chaleur. Les jours à plus
  de 27 °C, une ligne orange « Canicule : N coups de chaleur » ; les malades partent en ambulance comme les autres.
- Planter des arbres et des parcs près des logements fait baisser la part, et monter le score (nouvelle part, 15 %).
- Politique de district « Plan canicule » : salles climatisées et veille des personnes âgées, deux fois moins de
  coups de chaleur. Le « Coefficient de biotope » retire en plus un tiers de la chaleur de ses îlots.
- Plus tard : la gestion des eaux pluviales.

## Mécanique (vérifiée dans le décompilé)

Deux modificateurs de district vanilla : `EnergyConsumptionAwareness` (relatif, lu par
`AdjustElectricityConsumptionSystem`) et `Wellbeing` (absolu, lu par `CitizenHappinessSystem` : le bien-être visé
tourne autour de 50). Rien de sauvegardé de notre côté : la politique vit dans le district comme une vanilla.

## Étapes

- [x] 1. Politique « Coefficient de biotope » (`SolarpunkBiotopeFactor`), textes FR/EN
- [~] 2. Carte de chaleur maison : béton chaud, parcs et arbres frais, coups de chaleur les jours chauds
- [~] 3. Refuges climatiques : politique « Plan canicule » (coups de chaleur ÷ 2 dans le district)
- [ ] 4. Eaux pluviales : redevance incitative, noues et sols perméables
- [ ] 5. Retrait du mod : le district perd la politique

## Suivi

- 09/12 : étape 1. Choix de Claude : −10 % d'électricité (toitures végétalisées, moins de climatisation), +5 de
  bien-être, gratuite. Activée sur un district par `PoliciesUISystem.SetPolicy` : buffer `DistrictModifier`, index
  7 (`Wellbeing`) = 5, index 11 (`EnergyConsumptionAwareness`) = −0,1. Effet sur la consommation pas mesuré.
- 09/12 : étape 2. `Climate/HeatIslandSystem` : grille 64×64 (224 m) sur la carte, recalculée 16 fois par jour et
  **jamais sauvegardée**. Chaleur d'une cellule = (emprise des bâtiments − 1,5 × verdure) / surface / 0,4,
  bornée à [0, 1] ; verdure = terrains des parcs (`ParkData`) + 60 m² par arbre. Cellule chaude dès 0,5. Les jours
  ≥ 27 °C (`ClimateSystem.temperature`), chaque habitant d'une cellule chaude a 0,05 % × chaleur × exposition de
  chance par passe d'attraper un coup de chaleur (×3 pour les personnes âgées) : événement vanilla
  `AddHealthProblem` (Sick + RequireTransport). Choix de Claude : passer par la maladie vanilla plutôt que la
  santé, que `CitizenHappinessSystem` ramène vers sa cible plus de 1000 fois par jour. Réglage
  `ClimateHeatstroke` (activé par défaut). Score : 5 parts, 25/25/20/15/15. Pas de vue de carte (overlay) :
  plus tard.
  Vérifié en jeu (ville de test dense, 12 900 habitants) : 22 cellules chaudes, 70 % des habitants en îlot de
  chaleur (emprise des bâtiments, `ObjectGeometryData`, et non le terrain, qui compte les jardins). Canicule
  forcée à 33 °C : des citoyens passent `Sick | RequireTransport` ; à 0,15 % c'était ~250 cas par jour, ramené à
  0,05 % (~85). Panneau de ville non regardé à l'écran.
- 09/12 : étape 3. Choix de Claude : une politique de district plutôt qu'un bâtiment refuge à modéliser.
  `SolarpunkHeatPlan` (Services, icône générée) : chance de coup de chaleur × 0,5. Le biotope multiplie la
  chaleur des logements du district par 0,7. District lu sur le logement (`CurrentDistrict`). Vérifié : politique
  active sur 4 districts (`GetActiveDistricts`), part des habitants en îlot de chaleur de 70 % à 64 % avec le biotope
  actif sur un district de test. Effet du plan canicule pas mesuré (trop peu de passes).
- 09/12 : relecture `game-designer`. Un coup de chaleur sur deux demande une ambulance (tous pour les personnes
  âgées), comme le vanilla qui épargne les citoyens en bonne santé : sinon une canicule bloquait les ambulances.
  Commentaire corrigé : l'exposition plafonne à 33 °C, pas 35. Gardés : chance 0,0005, seuil 27 °C, facteurs des
  politiques. Note : le biotope sort les cellules tièdes de l'îlot et ne retire que 30 % aux cellules saturées.
