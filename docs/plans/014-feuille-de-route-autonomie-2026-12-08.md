---
status: in-progress
created: 2026-12-08
updated: 2026-12-08
---

# Plan 014 : feuille de route jusqu'au mod fini (sessions autonomes du 08/12 au 10/12)

Consigne de Michaël (08/12) : « ton objectif, c'est de finir le mod ». Claude avance seul, phase après phase,
jusqu'au bout de la roadmap de `docs/design.md` (jalon Final), en gardant le mod jouable à chaque commit.

## Ce que tu verras en jeu (au fil des phases)

- **Phase A** : le train déchets décharge à l'usine, qui les traite ; quais de gare en petites extensions ; plus aucun
  fourgon ni camion dans le rayon d'un hub ; modèle du hub réimporté.
- **Phase B** : des **panneaux refaits** : section dans le panneau du bâtiment sélectionné (stock du hub, trains,
  déchets), tableau de bord de la ville, vue sur la carte du rayon des hubs. Mod prêt à publier (v0.1).
- **Phase C et suivantes** : trams de marchandises, quartier sans voiture livré à vélo-cargo, compost et tri, puis
  chaleur et eaux pluviales, enfin le scénario « transformer une ville ».

## Règles des sessions (accord de Michaël, 08/12)

- Claude enchaîne **sans s'arrêter**. Arrêt seulement si : dérive sérieuse (hypothèse démentie par le code du jeu),
  nouvelle dépendance de mod, changement de `.csproj` ou de structure du dépôt, publication sur Paradox Mods.
  Ces points vont dans « Questions pour Michaël » en bas, et Claude passe au lot suivant au lieu d'attendre.
- Chaque lot : lire le code du jeu, coder, `/simplify`, `dotnet build` vert, **test en jeu par Claude** (outillage du
  plan 011, parties de test, **jamais la vraie ville**), `code-reviewer`, **commit + push** (titre seul,
  conventional, 1 scope). Lot raté : `git revert`.
- Lot bloqué après 3 essais sur la même cause : « Bloqué » dans le suivi, lot suivant.
- Chaque nouvelle mécanique a son plan `NNN-nom.md` (« Ce que tu verras en jeu » en tête), écrit par Claude,
  `game-designer` consulté ; cette feuille de route vaut validation. Défauts de Claude listés dans le plan, à
  contester au débrief.
- Sauvegarde sacrée : chaque phase se termine par un test « retrait du mod, la partie charge ».
- Rien au backlog ni à l'agenda du graphe sans accord ; `doc-keeper` à la fin de chaque phase.
- Débrief du soir : une recette Michaël sur ce qui demande ses yeux, avec le nombre de scénarios.

## Défauts posés par Claude (à contester au débrief)

- `Waste/GarbageRailOnlySystem` restreint **aux hubs et embranchements du mod** (plus aux dépôts Tigon).
- Lot de 30 t : limite de stock de l'embranchement réglée avec `game-designer`.
- Plantage Burst du 06/12 : s'il revient sans débogueur, il passe avant tout le reste.

## Phase A : stabiliser jalons 2 et 3

1. **Finir le plan 013** : commit WIP du code actuel ; trancher le non-déchargement par 3 lectures en jeu (déchets
   de l'hôte avant/après l'arrêt, ses `StorageTransferRequest` non-Incoming, état Boarding du train) ; correctif
   (piste A : embranchement à sens unique, schéma de `Station/NoRoadTransferFilterSystem`) ; limite de stock ;
   test de la chaîne benne → hub → train → usine (stock de l'usine monte à l'arrivée) ; plan 013 `done`.
2. **Réimport `SolarpunkLocalHub01`** : recette « Recette du 06/12 nuit » du plan 013 ; anciens `ImportedData`
   déplacés, pas supprimés ; capture : dalle hors voie, LOD1 texturé.
3. **Vignettes vides** : `UIObject.m_Icon` dans `CargoUpgradeCloner.AddUpgrade`, onglet Train ; capture.
4. **Quais de gare voyageurs en extensions** (plan 015) : `Rail/RailQuayBuilder.Build`, chiffres hérités de Tigon
   retirés ; test : pose sur une gare, train cargo qui s'y arrête.
5. **Quartier sans camion** (plan 016) : aucun fourgon ni camion dans le rayon d'un hub, sans jamais bloquer un
   commerce ; test : compte des `DeliveryTruck` dans le rayon avant/après.
6. **Revues en retard** : `code-reviewer` sur 5ca21e7.

## Phase B : panneaux d'interface et v0.1 publiable

1. **Refonte des panneaux** (plan 017, nourri de la recherche sur les mods à belle UI) : section dans le panneau du
   bâtiment sélectionné (hub, embranchement, gare à quai), tableau de bord ville + district, vue du rayon des hubs
   sur la carte ; captures à chaque écran.
2. **Hub modulaire, reste du module 13** : tailles 2 à 4, quai déchets du hub, collecte des déchets du quartier.
3. **Finitions v0.1** : scénarios 5-7 du jalon 1 bis, test de retrait du mod avec hubs/quais/embranchements posés
   (consigne ou correctif), options du mod, textes FR/EN, description et vignette Paradox Mods.
   **Publication : Michaël décide** (AccessLevel reste Private).

## Phase C : jalon 4, cargo tram

Plan dédié : ligne, arrêt et véhicule tram clonés en mode cargo, quai tram du hub. Test : un tram de marchandises
livre un hub depuis une gare.

## Phase D : jalon 5, quartier sans voiture

Filtre modal par district, vélo-cargo (module 5, hybride pistes / trottoirs / rues piétonnes), sociétés de
logistique douce (module 12) si le temps le permet. Puis jalon 5 bis : tester Grid Road Generator en dépendance
(question pour Michaël avant de la déclarer).

## Phase E : compost et tri (module 14), gare fret unique à sélecteur (module 11)

## Phase F : jalons 6 et 7 (chaleur et énergie, eaux pluviales), puis jalon Final (scénario)

Gros chantiers de recherche : chaque jalon commence par une version minimale démontrable.

## Suivi

| Lot | État | Commit | Note |
|-----|------|--------|------|
| A1 | à faire | | |
| A2 | à faire | | |
| A3 | à faire | | |
| A4 | à faire | | |
| A5 | à faire | | |
| A6 | à faire | | |
| B1 | à faire | | attend la recherche UI |

## Questions pour Michaël (notées en route, sans bloquer)

- (aucune pour l'instant)
