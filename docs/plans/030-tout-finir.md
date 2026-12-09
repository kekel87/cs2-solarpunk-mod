# Plan 030 : tout finir avant la recette de Michaël

Statut : en cours (09/12/2026). Consigne de Michaël : « Fait tout ! … Y compris la liste d'idées. » Il testera une
seule fois, à la fin. Claude enchaîne les lots sans s'arrêter, vérifie chacun en jeu, commite et pousse par lot, et
tient ce fichier à jour (case cochée = codé, vérifié en jeu, commité).

## Ce que tu verras en jeu

- Les eaux pluviales complètes : orages gradués, habitants et commerces touchés, trois ouvrages à construire.
- Des récompenses aux paliers du score et un scénario « transformer une ville ».
- Nos bâtiments rangés dans les menus, des modèles sur les extensions, et les idées de la liste ci-dessous.

## Lots, dans l'ordre

### A. Eaux pluviales jusqu'au bout (plan 029, suite)
- [x] Orage gradué : plus la pluie est forte, plus le seuil d'inondation baisse ; un bâtiment n'est compté
      qu'une fois par orage, mais l'orage qui forcit en inonde de nouveaux.
- [x] Effets : habitants d'un logement inondé perdent du bien-être (`Citizen.m_WellBeing`, valeur vanilla qui
      remonte d'elle-même) ; commerces et entreprises inondés perdent une part de leur stock. Pas de `Damaged` :
      le jeu ne répare jamais les dégâts des eaux d'un bâtiment (lu dans `WaterDamageSystem`).
- [x] Ouvrages (clones de parcs vanilla, rien d'autre de sauvegardé) : jardin de pluie (petit parc), bassin de
      rétention et place-bassin. `DuckPond01` et `FountainPlaza01` sont absents de cette installation : clones de
      parcs (`CityPark05`, `CityPark02`, `CityPark08`) ; chacun soustrait une surface imperméable de sa case.

### B. Score
- [x] Récompenses aux paliers (25/50/75 %) : un déblocage à 50 % et 75 %, un petit bonus à chaque palier.
- [x] Scénario « transformer une ville » : objectifs chiffrés suivis dans le panneau, à partir de n'importe
      quelle ville (pas de sauvegarde livrée : une sauvegarde est un fichier lourd et non libre de droits ?
      à vérifier).

### C. Interface et visuels
- [x] Ranger nos bâtiments dans les menus de construction.
- [x] Modèles des extensions encore invisibles (batterie de quartier, quai bus…), props vanilla.

### D. Idées sans nouveaux modèles
- [x] Rue-école : politique de district, voitures interdites autour des écoles aux heures d'entrée.
- [x] Ciclovía : rues fermées aux voitures le dimanche (politique de district).
- [x] Livraisons de nuit silencieuses : politique, livraisons des commerces la nuit.
- [x] Transports gratuits « version honnête » : gratuité financée et visible au budget.
- [x] Bilan carbone dans le panneau : CO₂ évité par le rail et les vélos-cargo.
- [x] Équité canopée et chaleur par district (panneau de district).
- [x] Trame verte et biodiversité.

### E. Idées avec bâtiments ou véhicules
Les sept non cochées attendent une décision ou une vérification : plan 031.
- [ ] Usine embranchée au rail.
- [ ] Gare de fret où l'on choisit les ressources.
- [x] Consigne retournée par le hub.
- [ ] Sociétés privées de logistique douce.
- [x] Chaleur du métro récupérée.
- [x] Réseau de froid par l'eau de la rivière.
- [ ] Quai voyageurs souterrain, gare mixte autonome.
- [ ] Métro de marchandises.
- [ ] Fret fluvial (péniches).
- [ ] Pods de location sur rail.

### F. Vérifications restantes
- [x] Retrait du mod (politiques actives, embranchement, ligne tram cargo). Vérifié le 09/12 : partie « Solarpunk retrait 026 » chargée sans le mod, simulation qui tourne, 0 exception.
- [ ] Tram fret : chargement et déchargement de bout en bout.
- [ ] Batterie de quartier posée à l'outil.

Chaque lot important a son propre plan (`docs/plans/NNN-*.md`) avant le code, et ses écarts sont notés dans
`questions-demain.md` pour Michaël.
