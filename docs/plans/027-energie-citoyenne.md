# Plan 027 : énergie citoyenne (module 7, phase E)

statut: in-progress (lancé en autonomie le 09/12, choix de gameplay à relire par Michaël)

## Ce que tu verras en jeu

- Une politique de district « Toits solaires citoyens » (Services) : les habitants et commerces du district posent des
  panneaux sur leurs toits et balcons, en coopérative.
- Les bâtiments du district tirent 20 % d'électricité en moins sur le réseau (autoconsommation), visible dans la
  consommation de la ville et la part d'électricité renouvelable du panneau Solarpunk.
- Bien-être +2 (fierté de produire son énergie, facture plus basse).

## Mécanique

Comme le coefficient de biotope (plan 026) : un `PolicyTogglePrefab` créé au préchargement, porteur de deux
`DistrictModifiers` vanilla : `EnergyConsumptionAwareness` relatif −0,20 (lu par `AdjustElectricityConsumptionSystem`)
et `Wellbeing` absolu +2. Cumulable avec le biotope (les modificateurs s'additionnent). Rien de sauvegardé par le mod ;
le buffer `Policy` du district garde la référence au prefab, comme pour les autres politiques du mod.

Choix de Claude, à relire : −20 % (un toit solaire couvre une part de la consommation annuelle d'un logement, pas
tout, et le jeu ne simule pas le stockage individuel), +2 de bien-être (moins que le biotope : pas de verdure).

## Étapes

- [x] 1. Politique `SolarpunkCitizenSolar`, textes FR/EN, icône générée
- [x] 2. Vu en jeu : politique activée sur un district, consommation électrique de la ville en baisse
- [ ] 3. Retrait du mod : le district perd la politique (avec le test de retrait commun)

## Suivi

- 09/12 : étapes 1 et 2. `Energy/CitizenSolarPolicySystem`, textes FR/EN dans `PolicyLocale`, icône générée
  (`UI/src/images/icons/SolarpunkCitizenSolar.png`, maison à panneaux solaires). Activée par
  `PoliciesUISystem.SetPolicy` sur le district 166693 : modificateurs du district énergie (0, −0,2) et bien-être (2, 0).
  Consommation voulue de deux logements du district après une mise à jour : 1 247 → 999 et 1 871 → 1 487 (−20 %) ; un
  logement hors district 705 → 706. Pas vu : l'icône dans le panneau de district.

