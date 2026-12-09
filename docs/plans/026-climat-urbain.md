# Plan 026 : climat urbain (modules 8, 9, 22, phase I)

statut: in-progress (lancé en autonomie le 09/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Dans les politiques de district (Services), « Coefficient de biotope » : le district consomme 10 % d'électricité
  en moins et le bien-être de ses habitants gagne 5 points.
- Plus tard : une carte de chaleur, des refuges climatiques, la gestion des eaux pluviales.

## Mécanique (vérifiée dans le décompilé)

Deux modificateurs de district vanilla : `EnergyConsumptionAwareness` (relatif, lu par
`AdjustElectricityConsumptionSystem`) et `Wellbeing` (absolu, lu par `CitizenHappinessSystem` : le bien-être visé
tourne autour de 50). Rien de sauvegardé de notre côté : la politique vit dans le district comme une vanilla.

## Étapes

- [x] 1. Politique « Coefficient de biotope » (`SolarpunkBiotopeFactor`), textes FR/EN
- [ ] 2. Carte de chaleur maison (`CellMapSystem<T>`, modèle pollution des sols) : béton chaud, parcs et arbres frais
- [ ] 3. Refuges climatiques (bâtiments publics climatisés ouverts lors des vagues de chaleur)
- [ ] 4. Eaux pluviales : redevance incitative, noues et sols perméables
- [ ] 5. Retrait du mod : le district perd la politique

## Suivi

- 09/12 : étape 1. Choix de Claude : −10 % d'électricité (toitures végétalisées, moins de climatisation), +5 de
  bien-être, gratuite. Activée sur un district par `PoliciesUISystem.SetPolicy` : buffer `DistrictModifier`, index
  7 (`Wellbeing`) = 5, index 11 (`EnergyConsumptionAwareness`) = −0,1. Effet sur la consommation pas mesuré.
