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
- **Dérogation git de Michaël (08/12)** : commit + push par lot sur `main` (dépôt public : aucun secret, aucun
  asset non libre), au lieu du menu de finalisation. `code-reviewer` par lot remplace `/menu` ; la recette du soir
  remplace les arrêts 1 et 2. Annulation par `git revert` seulement (reset, checkout, restore interdits).
- **Pré-vol** de chaque session de test : `scripts/cs2/claude-mode.sh on`, `scripts/cs2/debug-patch.sh status`
  = development (une mise à jour Steam l'efface), `cs2-dev restart` sur une **sauvegarde « Solarpunk test… »**
  seulement ; en fin de session `claude-mode.sh off`.
- **Lectures au débogueur** : jamais `em.GetBuffer` / `em.GetComponentData` dans un `eval` sur une entité non
  vérifiée (indices changés au rechargement) : sans contrôle de sécurité, la lecture touche une zone mémoire au
  hasard. Le 08/12 à 13:30, une lecture sur des indices périmés (longueur de buffer -1 868 103 680) a été suivie
  d'un plantage Burst en quelques secondes, comme le 06/12. Lire par `ecs_get_buffer` / `ecs_get_component`
  (présence vérifiée) ou garder par `em.Exists(e) && em.HasBuffer<T>(e)`, et retrouver les entités par
  `ecs_query` après chaque chargement.
- **Tests en lecture seule** : captures + lectures ECS par `unity-devtools` (`cs2-dev test` n'existe pas encore,
  plan 011 étape D). Pas d'écriture ECS ni d'injection de ressources pendant un test (les plantages du 06/12
  suivaient des modifications manuelles), sauf pour monter une situation de départ, dite dans le suivi.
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
- Lot de 30 t : **limite de l'embranchement gardée à 150 000** (`game-designer`, 08/12) : le lot d'export d'une
  gare est figé à 30 000 et l'import plafonne à 50 000 en régime permanent quelle que soit la limite ; au-delà de
  150 000 une usine vide demande plus que le stock d'un hub et n'est jamais servie
  (`ResourcePathfindSetup.cs:519-549`, `StorageCompanySystem.cs:1185-1232`). Lots attendus 30 à 50 t.
- Quartier sans camion (plan 016, défauts `game-designer`) : interception à l'achat (`ResourceBuyer` avant
  `ResourceBuyerSystem`, comme `HubSaleSystem`), commerces du rayon seulement ; repli à 3 niveaux (le hub sert ; stock
  court : le commerce attend ; bien non stocké, hub sans approvisionnement ou vide depuis **un jour de jeu** : achat
  vanilla, compté au panneau) ; exemptions : camions vers/depuis le hub, achats industriels et de services, courrier,
  bennes vanilla, matériaux de montée de niveau, connexions extérieures. Lire d'abord le `PropertyRenter` du hub
  (cause probable des fourgons vus le 06/12).
- Plantage Burst du 06/12 : s'il revient sans débogueur, il passe avant tout le reste.

## Phase A : stabiliser jalons 2 et 3

1. **Finir le plan 013** : commit WIP du code actuel ; trancher le non-déchargement par 3 lectures en jeu (déchets
   de l'hôte avant/après l'arrêt, ses `StorageTransferRequest` non-Incoming, état Boarding du train) ; correctif
   (piste A : embranchement à sens unique, schéma de `Station/NoRoadTransferFilterSystem`) ; limite de stock ;
   piste B ou autre : 3 essais puis « Bloqué », sans correctif improvisé. Critère : le stock de l'usine augmente
   d'un lot à l'arrivée du train, lu juste avant et juste après l'arrêt ; plus aucun transfert Garbage usine → hub.
   Limite de stock : valeur retenue par `game-designer`, écrite ici. Plan 013 `done`.
2. **Plantage Burst du 06/12** : deux parties de 10 min en vitesse 3, sans débogueur, sans plantage.
3. **Réimport `SolarpunkLocalHub01`** : recette « Recette du 06/12 nuit » du plan 013 ; anciens `ImportedData`
   déplacés, pas supprimés ; capture : dalle hors voie, LOD1 texturé ; une partie avec un hub posé avant le
   réimport le garde (pas d'objet manquant). Rendu final : recette Michaël.
4. **Quais de gare voyageurs en extensions** (plan 015, choix de Michaël du 08/12) : `Rail/RailQuayBuilder.Build`,
   chiffres hérités de Tigon retirés ; test : pose sur une gare, train cargo qui s'y arrête ; une partie avec
   l'ancienne gare-quai se charge (objet manquant accepté).
5. **Vignettes vides** (après le lot 4, qui réécrit les quais) : entrée de barre d'outils sans icône déclarée ;
   `UIObject.m_Icon` dans `CargoUpgradeCloner.AddUpgrade`, onglet Train (log du commit 9993c78) ; capture.
6. **Quartier sans camion** (plan 016, choix de Michaël du 08/12) : aucun fourgon ni camion dans le rayon d'un hub, sans jamais bloquer un
   commerce (repli décidé dans le plan 016 avec `game-designer`, à contester au débrief) ; test : compte des
   `DeliveryTruck` dans le rayon de 600 m d'un hub sur 5 min de jeu en vitesse 3, avant/après.
7. **Revues en retard** : `code-reviewer` sur `5ca21e7..cb12fda`.
8. **Retrait du mod** : partie avec hubs, quais et embranchements posés, mod désactivé, la partie charge et tourne
   5 min ; sinon correctif ou consigne « démolir avant de retirer » écrite dans la description du mod.

## Phase B : panneaux d'interface et v0.1 publiable

1. **Refonte des panneaux** (plan 017, nourri de la recherche sur les mods à belle UI) : section dans le panneau du
   bâtiment sélectionné (hub, embranchement, gare à quai), tableau de bord ville + district, vue du rayon des hubs
   sur la carte. Critère : capture + valeurs du panneau lues par eval et comparées à l'ECS ; textes FR et EN ;
   fenêtre du jeu agrandie le temps des captures. Rendu et ressenti : recette Michaël.
2. **Hub modulaire, reste du module 13** : tailles 2 à 4, quai déchets du hub, collecte des déchets du quartier.
3. **Finitions v0.1** : scénarios 5-7 du jalon 1 bis, test de retrait du mod avec hubs/quais/embranchements posés
   (consigne ou correctif), options du mod, textes FR/EN, description et vignette Paradox Mods.
   **Publication : Michaël décide** (AccessLevel reste Private).

## Suite, ordre revu avec Michaël le 08/12 (soir)

Faisabilité : `docs/references/faisabilite-feuille-de-route-2026-12-08.md`. Modules : `docs/design.md`.

- **C1, plan 019 : gamme de hubs.** Essais en jeu d'abord (route souterraine pour camions, quai voyageurs
  souterrain), puis relais sans rail, hub souterrain (modèle existant), grand hub multimodal, quai bus, accès
  camions souterrain.
- **C2 : gares et quais « jolis ».** Extensions quai voyageurs et/ou fret (surface et souterrain) sur les gares
  vanilla ; kit de quai modélisé (dalle texturée, bordure, marquise solaire, bancs, éclairage, bacs plantés, quai
  de chargement camion).
- **C3 : cargo tram et cargo métro** (module 2), quais tram et métro sur hubs et gares, quai voyageurs souterrain.
- **D : quartier sans voiture** (sans dépendance à Road Rules : voies réservées posées par notre système),
  vélo-cargo (module 5), parking-relais si faisable, sociétés de logistique douce (module 12).
- **E : énergie** (modules 16, 7) : 9 stockages clonés de `Battery`, coups durs désactivables, panneau 24 h,
  énergie citoyenne, flotte du hub comme batterie.
- **F : compost, tri, ressourcerie** (modules 14, 19), consigne par le hub, matériaux de réemploi.
- **G : gare fret à sélecteur** (module 11).
- **H : fret fluvial, agriculture urbaine, toit productif du hub** (modules 17, 18, 21).
- **I : climat** (modules 8, 9, 22) : carte de chaleur, réseau de froid, refuges, biotope, eaux pluviales, trame
  verte.
- **Final** : score « ville solarpunk » (modules 20, 23), scénario « transformer une ville ».
- **Hors mod, plus tard** : import de carte façon Junxions (`references/import-villes-reelles.md`).

## Suivi

| Lot | État | Commit | Note |
|-----|------|--------|------|
| A1 | fait | 8d8c81b | Validé en jeu (wagon chargé au hub, centre au-dessus du seuil d'export sans demande sortante). Revue : le hub n'envoie qu'à une usine à embranchement (cour Tigon par la route exclue) |
| A2 | fait | | 08/12 : deux parties de 10 min en vitesse 3 sur « Solarpunk recette 013 », débogueur détaché (139 000 et 141 000 images) : ni plantage ni erreur |
| A3 | fait | (hors dépôt) | Réimport par eval en éditeur (`AssetImportPanel.ImportAssets`), 0 erreur. Anciens fichiers dans `~/Jeux/cs2-import-backup/`. LOD1 texturé (surface 171 o au lieu de 56), voie du quai visible sous la marquise sans dalle, les 2 hubs de la sauvegarde gardés. Fichiers désormais à la racine d'`ImportedData` (identifiant du prefab changé, sans effet : notre prefab est construit par nom) |
| A4 | en cours | | Posé en jeu par l'outil vanilla sur TrainStation03 (25×5) : extension réelle, stock 15,5 k, entretien +7 500. Reste en recette : train cargo qui s'y arrête, ancienne gare-quai en objet manquant. Panneau : 32 ressources listées |
| A5 | fait (par A4) | | Vignette vide restante = extension vanilla « Ticket Machines » (pas d'icône déclarée par le jeu). Notre quai a son icône ; installé, il s'affiche avec une étoile (comme le quai du hub) : phase B |
| A6 | fait | 05cd09f | Point 1 bis : hubs retirés de la recherche des vendeurs du jeu (requête réécrite, `GarbageFacility` exclu), 0 camion de livraison vers un hub sur 34 relevés. Étape 2 : 5 attentes vues ; repli après 1 jour codé, pas déclenché en test (un hub vide n'est plus choisi par la recherche) |
| A7 | fait | (ce lot) | Revue de 5ca21e7..cb12fda : requêtes par image sans Temp/Deleted corrigées, logs « tous les 50 » passés en log unique, nommage et visibilité ; embranchement au retrait du mod couvert par A8 ; le reste dans `.claude/deferred-findings.md`. 36 700 images sans erreur |
| A8 | fait | | 08/12 : dossier du mod retiré, « Solarpunk recette 013 » (2 hubs, quais, embranchement) chargée et jouée 5 min en ×1 (17 400 images, ~68 passages de `GarbageFacilityAISystem`) : ni plantage ni erreur ; le hub s'affiche en objet manquant. Autosauvegarde `08-December-15-27-25` faite sans le mod |
| B1 | fait | 05cd09f | Plan 017 : section hub (état, attentes, replis), cercles sous l'aperçu de pose, section embranchement vus en jeu ; panneau ville vu en jeu le 08/12 (bouton arbre et banc, 2e en haut à gauche), section « Hubs de quartier » égale à l'ECS |
| B2 | recette | (ce lot) | Plan 018 : Local Hub urbain 4×4 et quai fret souterrain (voie à −20 m vérifiée en jeu, retrait du mod sans erreur) ; train au quai souterrain à voir en recette |

## Questions pour Michaël (notées en route, sans bloquer)

- **Méthode de travail agentique** : les changements à `CLAUDE.md`, `.claude/` (settings, hooks, agents, skills)
  issus de la recherche sont structurels : proposés ici, appliqués seulement après ton accord.
