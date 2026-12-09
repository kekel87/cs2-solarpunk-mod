# Workflow et leçons

> Leçons de la journée du 05/10/2026 (5 plans codés, aucun recetté), complétant le workflow de
> `CLAUDE.md`. Sources : graphe de mémoire (`decision-016`, `implementation-*-plan-00x`), plans 003-009,
> plugin cs2-modding.

## 1. Chercher les pratiques établies AVANT de produire

- Premier réflexe sur un sujet technique : **invoquer la skill du plugin** concernée
  (`cs2-modding:cs2-modding`, `-ui`, `-mod-project`, `-setup`) puis ouvrir la référence indexée dans
  `README.md`. Le plugin le dit lui-même : le jeu diverge des formes ECS standard « exactement là où
  l'intuition semble sûre », et l'erreur compile, tourne et échoue en silence
  (`PLUGIN/cs2-modding/SKILL.md`) [V].
- Cas du 05/10 : l'export FBX (−90° X, ×100) et la règle « pas de `_` dans le nom » existaient déjà
  (add-on CS2-Exporter-for-Blender, `AssetUtils.ParseName`) ; on les a découverts **après** un
  import raté. Idem pour la recherche import véhicules, faite après les premiers modèles.
- Pour un problème déjà résolu par un mod : `PLUGIN/cs2-modding-setup/references/mod-catalog.md`
  et `docs/references/bonnes-pratiques-modding.md` (AdvancedTransitOperations, Road Builder, Water
  Features…) avant d'inventer.

## 2. Vérifier une hypothèse jusqu'au bout du code

- Lire **le chemin complet**, pas le premier `HasComponent` qui arrange. Exemple : « une gare peut
  vendre aux commerces » paraissait plausible (elle a un stock, `StorageCompany`) ; `ProcessResourceBuyer`
  rejette toute destination sans `PropertyRenter` (`ResourceBuyerSystem.cs:587-589`) → refonte en
  Local Hub avec vente faite par le mod (décision-016).
- Autres pièges de ce type relevés : données lues sur le prefab de l'**hôte** avant les extensions
  (`StorageCompanySystem.cs:264-269`) ; préférence **diesel** du sélecteur (`TransportVehicleSelectData.cs:460`) ;
  `Locked` sauvegardé.
- Un grep vide dans le décompilé ne prouve rien (constantes inlinées, question qui relève du bundle
  UI ou des assets) (`PLUGIN/cs2-modding/SKILL.md` § *The tree is searchable*) [V].
- Écrire dans le plan les faits avec `fichier:ligne` et [V]/[S] ; une hypothèse démentie = arrêt et
  remontée à l'humain (CLAUDE.md, dérive sérieuse).

## 3. Dev à l'aveugle → cahier de recette

- Le DLL ne se recharge pas à chaud et l'humain teste seul : tout code de simulation est **codé à
  l'aveugle** tant qu'il n'est pas recetté. Au 05/10, plans 003, 005, 007, 008 sont « build vert, NON
  recetté » → `docs/plans/recette-2026-10-05.md`.
- Chaque scénario de recette : état de départ (sauvegarde), action, résultat attendu observable, et
  **ligne de log attendue** (`Logs/SolarpunkMod.Mod.log`). Logger les décisions du mod en `Info`
  (compteurs agrégés, pas une ligne par entité).
- Ne pas empiler plus de lots non recettés : le coût de diagnostic croît avec le nombre de
  changements simultanés.
- Outils de vérification en jeu : non installés au 05/10 (`Debug patch: (none)`), **installés le 01/12/2026**
  (patch de débogage permanent, plugin `unity-devtools`, « mode Claude » 640×360 sans son : decision-031 et
  decision-032 du graphe, `docs/modding-linux.md` § Mode Claude). Un [S] passe en [V] par une capture ou
  une lecture ECS sans attendre l'humain ; pour poser un bâtiment par les vrais outils : § 8.

## 4. Agents en parallèle

- Deux agents seulement si leurs **écritures sont disjointes** (CLAUDE.md) ; le prompt de chacun dit
  ce qu'il ne touche pas.
- **Un seul `dotnet build` à la fois** : le build vide et redéploie `Mods/SolarpunkMod` (`DeployWIP`,
  puis `BuildUI`) et lance le post-processeur sous Proton ; deux builds concurrents se marchent dessus.
- Lecture seule (audit, recherche web) : parallélisable sans risque.

## 5. Utiliser les skills cs2-modding

| Moment | Skill |
|---|---|
| Écrire / déboguer du code de simulation, prefab, sauvegarde | `cs2-modding:cs2-modding` |
| Panneau, section, binding, build UI | `cs2-modding:cs2-modding-ui` |
| Build qui casse, mod absent du jeu, publication | `cs2-modding:cs2-mod-project` |
| Mise à jour du jeu, re-décompiler, mods à lire | `cs2-modding:cs2-modding-setup` |

## 6. Vocabulaire et traçabilité

- Revue : « aucune anomalie détectée par les règles connues, non exhaustif », jamais « tout est bon ».
- Toute affirmation technique d'un plan ou d'un doc : source (`fichier:ligne`, chemin du plugin ou
  URL) + [V]/[S] + date. Un [S] qui se confirme en recette passe [V] avec la date de recette.
- Écart doc / code à signaler quand on le voit (ex. 05/10 : le plan 009 parle de
  `FreightPlatformSystem`, le code s'appelle `StationPlatformSystem` ; `assets/vehicles/README.md`
  affirme que le jeu génère un LOD par défaut, la recherche du 05/10 dit le contraire).

## 7. Cahier de recette

- Tenir `docs/plans/recette-<date>.md` à jour **à chaque lot** (sessions 0 à 8 + 6 bis le 05/10),
  pas en fin de journée : la compaction du contexte fait perdre ce qui n'est pas consigné.
- Mémoriser au graphe au fil de l'eau, pas seulement en fin de session.

## Build en parallèle (05/10/2026)

Plusieurs agents qui compilent : `flock /tmp/claude-1000/solarpunk-build.lock dotnet build
-p:UseSharedCompilation=false`. Sans cette option, le serveur de compilation `VBCSCompiler` reste en
vie, garde le verrou et bloque les builds suivants (débloquer : `dotnet build-server shutdown`).

## 8. Piloter les vrais outils du jeu : la « souris virtuelle » (01/12/2026)

> Vérifié en jeu le 01/12/2026 (mode Claude + `unity-devtools`, `eval` C#), plan 012. Graphe :
> `recherche-souris-virtuelle-unity-devtools-2026-12-01`, `decision-035`.

- **But** : poser un bâtiment, une extension, une route par le vrai `ObjectToolSystem` / outil d'amélioration, sans
  fenêtre au premier plan. Évite le projet C# d'« assistant de test » (accepté mais non créé, `decision-035`).
- **Séquence qui marche** : (1) `InputManager.m_HasFocus = true` (sinon le jeu croit la souris hors fenêtre :
  `RaycastFlags.UIDisable`, l'outil efface son aperçu à chaque image) ; (2) caméra centrée sur la cible, curseur au
  centre par `InputState.Change(Mouse.current.position, …)` ; (3) `ToolSystem.ActivatePrefabTool(prefab)` ; pour une
  extension, `ToolSystem.selected = hôte` d'abord ; (4) clic par `InputSystem.QueueStateEvent(Mouse.current,
  MouseState.WithButton(Left, true))`, relâché par un second `QueueStateEvent`. `InputState.Change` sur `leftButton`
  est refusé (contrôle bitfield) [V 01/12].
- **Pourquoi pas `applyMode = Apply` à la main** : `ToolSystem.applyMode` lit l'outil actif au début de l'image
  (`m_LastTool`) ; un mode posé entre deux images est perdu [V].
- **Pose « nue » par `CreationDefinition` `Permanent`** : crée le bâtiment sans sous-réseaux ni validation
  (collisions ignorées : terminal posé sur un échangeur, dans la mer). Bon pour un test de composants, pas pour un
  test de placement [V 01/12].
- **Pièges** : coordonnées Unity depuis le **bas** de l'écran ; un clic tombant sur l'interface agit sur elle (a ouvert
  le panneau d'Anarchy, `mouseOverUI` vrai, clic du quai perdu : fermer les panneaux avant) ; ranger l'outil dans la
  même commande que le relâchement efface un aperçu non validé ; une entité `Temp` n'est qu'un aperçu (vérifier
  l'absence de `Game.Tools.Temp`) ; le fil principal du jeu reste parfois ~15 s dans du code natif (réessayer).

### 8.1 Séquences `eval` vérifiées (06/12/2026, 1.7.0f1, plan 012 lot D ; complété le 08/12, plan 018)

> Chaque ligne = un appel `eval` séparé : le jeu doit faire passer des images entre deux.

- **Caméra** : `var c = (Game.CameraController)world.GetExistingSystemManaged<Game.Rendering.CameraUpdateSystem>().activeCameraController; c.pivot = new UnityEngine.Vector3(x, y, z); c.zoom = 300f;`
  La caméra glisse vers la cible : attendre qu'elle soit posée avant de viser.
- **Viser un point du monde** : `UnityEngine.Camera.main.WorldToScreenPoint(new UnityEngine.Vector3(x, y, z))` donne
  la position du curseur (origine en bas à gauche). Viser le centre de l'écran avec une caméra inclinée tombe à côté.
  La position de la souris virtuelle met elle aussi une image à s'appliquer, et la caméra de même :
  `WorldToScreenPoint` appelé juste après avoir déplacé la caméra renvoie l'**ancienne** vue, relire dans un second
  `eval` [V 08/12].
- **Clic** : `UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState { position = p }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true))`,
  puis le même sans `WithButton` dans un second appel.
- **Bâtiment** : `PrefabSystem.TryGetPrefab(new Game.Prefabs.PrefabID("BuildingPrefab", nom), out var p)`,
  `ToolSystem.ActivatePrefabTool(p)`, clic. Pour qu'il s'accroche à la route, viser à ~28 m de l'axe de la route.
  Contrôle : `Building.m_RoadEdge` non nul et pas de `Game.Tools.Temp`.
- **Extension** : `ToolSystem.selected = hôte`, `ActivatePrefabTool(extension)` (`PrefabID("BuildingExtensionPrefab", nom)`),
  curseur sur l'hôte, clic. Contrôle : `InstalledUpgrade` de l'hôte à 1 [V 06/12, quai fret posé].
- **Réseau** : `ActivatePrefabTool` d'un `RoadPrefab` / `TrackPrefab` (`"Twoway Train Track"`), puis un clic par point.
  Points posés : `NetToolSystem.GetControlPoints(out var dep)`, `dep.Complete()`, `.Length`.
  `m_State` reste `Default` pendant le tracé : ce n'est pas un échec. Pièges de l'outil [V 08/12, plan 018] :
  - `elevation` (`NetToolSystem`) **revient à 0 à l'activation** de l'outil : la régler **après** `ActivatePrefabTool`.
  - Lire `m_ControlPoints` (point accroché, `m_OriginalEntity`) **avant chaque clic** : l'accroche peut tomber au
    milieu d'un quai ou sur une gare voisine. Un clic sur le premier point est parfois perdu : vérifier que la liste
    passe à 2 points.
  - Viser un nœud **souterrain** par la projection de sa vraie hauteur (`WorldToScreenPoint` à y = −20), l'outil réglé
    à la même élévation.
  - **Ne jamais cliquer dans la zone de la barre d'outils** (x 505-1095, y 640-810 depuis le haut de l'écran, en
    1600×900) : un clic y change d'outil.
- **Faire défiler un panneau** : molette virtuelle, `QueueStateEvent(Mouse.current, new MouseState { position = p, scroll = new Vector2(0, -3000) })`
  avec `p` sur le panneau [V 08/12]. **Pas `View.ExecuteScript`** : il a bloqué le fil principal deux fois sur trois
  (eval sans réponse, session de débogage perdue, jeu à relancer) [V 08/12].
- **Boutons de mods en haut à gauche** : leur ordre dépend des mods chargés, sans infobulle au survol virtuel ; un
  clic à l'aveugle a activé l'outil d'un autre mod. Ne pas cliquer sans savoir lequel est le nôtre [V 08/12].
- **Résolution** : en mode Claude la fenêtre démarre en 640×350 ; `Screen.SetResolution(1600, 900, Windowed)` met
  quelques images à s'appliquer (relire `Screen.width` avant de viser) [V 08/12].
- **Ranger l'outil** : `ToolSystem.activeTool = world.GetExistingSystemManaged<Game.Tools.DefaultToolSystem>()`.
- **Changer d'outil peut figer le jeu** [V 09/12, 2 fois sur ~10] : `ActivatePrefabTool` ou `activeTool = …` lancé
  par `eval` reste bloqué dans `cohtmlNative.EndEvent` (rafraîchissement de la liaison `tool.activeTool` par
  `ToolUISystem.OnToolChanged`). L'eval ne répond plus, la session tombe, le jeu est à tuer (`stop`) et relancer.
  Rien ne débloque : réduire le nombre de changements d'outil par séance. Le clavier virtuel ne passe pas par `eval`
  (`KeyboardState` a un tampon fixe), donc pas d'Échap ; le clic droit ne range pas l'outil.
- **Requête sans les aperçus** : le paramètre `none` d'`ecs_query` n'exclut pas `Temp` ; ajouter `Game.Tools.Temp`
  dans `select` et ignorer la ligne où il est présent [V 09/12].
- **Ville de test** : `MapTilePurchaseSystem.UnlockMapTiles()` débloque toutes les tuiles, mais leur entretien vide
  la caisse. Il faut aussi `CityConfigurationSystem.unlockMapTiles = true` et `unlimitedMoney = true`.
  `unlockAll = true` plus `UnlockAllSystem.Enabled = true` débloque les menus.
- **Piège des icônes** : dans une ville neuve, ce qui est encore verrouillé (composant `Locked` activé) s'affiche en
  **silhouette sombre**, nos prefabs comme ceux du jeu. Ce n'est pas une icône cassée : vérifier avec `unlockAll`.
- **Photo nette** : `UnityEngine.Screen.SetResolution(1920, 1080, FullScreenMode.Windowed)` le temps de la capture,
  puis retour en 640×360. `CaptureScreenshot(…, 4)` agrandit sans rien rendre de plus lisible.
- **Session de débogage** (`unity-devtools`) : **rester attaché toute la session de test**. Chaque `detach` suivi d'un
  rattachement épuise l'agent de débogage sous Proton [V 08/12]. Les **indices d'entités changent au rechargement** :
  refaire un `ecs_query` avant toute lecture (règle du plan 014 : jamais de lecture brute sur un indice périmé).
- **Vitesse** : vitesse ×1 = 60 images de simulation par seconde ; `selectedSpeed = 4` correspond à la vitesse 3 de
  l'interface, ~210 images par seconde [V 08/12]. Compter une partie de test en images de simulation, pas en minutes.
- **Sauvegarder sans interface** : `world.GetExistingSystemManaged<Game.AutoSaveSystem>().m_LastAutoSaveCheck = 0.01f`
  déclenche l'autosauvegarde au prochain passage (l'option `autoSave` doit être active) [V 08/12].
- **Limite** : relier une voie au rail extérieur par clics reste hors de portée (autoroute à traverser, pentes,
  ponts, angles rasants, gares voisines qui captent l'accroche ; plan 018 : le raccordement du quai souterrain a
  échoué, clics perdus, accroche au milieu du quai, rampe trop rasante près d'une gare). Ce test reste à la recette humaine, ou passe par une sauvegarde de test.

## 9. Icônes du mod (consigne de Michaël, 09/12/2026)

Les icônes peuvent être nos propres images, pas seulement des SVG du jeu inutilisés : un générateur d'images tourne
en local sur la carte graphique du fixe (skill `image-locale`, FLUX.2 klein 4B via ComfyUI). On peut y ajouter un
modèle si besoin (installation : passer par Calcifer). Pour le fonctionnement, demander à la session `pokemon` ou à
Calcifer. Écueil vu le 09/12 : une icône SVG du jeu déjà portée par une amélioration vanilla du même bâtiment (bus
électriques) ou par une autre de nos extensions (camionnette du hub) se confond dans le menu « Améliorations ».
Garder une icône par amélioration d'un même hôte.

Mise en œuvre (09/12, refaite l'après-midi pour coller au style du jeu) : les icônes du jeu sont des objets en
3D isométrique doux, sans contour. Recette : `image-locale "<sujet>, soft shaded isometric 3D game icon in the style
of Cities Skylines 2 UI, simple low poly shapes, no outlines, gentle gradients, bright clean colours, single object,
plain white background" --largeur 512 --hauteur 512 --graine 7` (et une 2e graine, 21, pour choisir), puis détourage
(`magick … -fuzz 4% -fill none -draw "color 0,0 floodfill"` aux 4 coins, `-trim`, 120 px dans 128×128).
Écueils : un objet blanc (réservoir, radiateur) part avec le fond ; le refaire en variante sur fond vert
(`--image x.png` « the exact same image … background is a flat solid pure green chroma key colour ») et détourer le
vert (fuzz 30 %). Le mot « heat » donne des flammes : décrire un radiateur. Une interdiction donne une croix d'hôpital :
dessiner la place vide. Les PNG vont dans `UI/src/images/icons/`, importés par `UI/src/images/icons.ts` pour que
webpack les copie dans `images/` ; le C# les nomme par `ModIcons.Path(nom)` = `coui://ui-mods/images/<nom>.png`.
Vérifié dans le menu (ancien style).

