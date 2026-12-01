---
status: in-progress
created: 2026-12-01
updated: 2026-12-01
---

# Plan 011 : Claude teste le jeu seul, en fond et sans son

## Ce que tu verras en jeu

- Claude lance, charge une ville et ferme CS2 **sans fenêtre au premier plan et sans son** : tu continues
  à travailler sur le même PC.
- Après un changement, Claude te montre une **capture d'écran prise par le jeu** et des chiffres lus
  dans la simulation (ex. nombre de trains de fret, stock d'un hub), au lieu de te demander de regarder.
- `cs2-dev test` lance des **scénarios automatisés** en jeu (ex. « l'onglet Train n'a aucune vignette
  vide ») et rend vert ou rouge.
- Ta façon de jouer ne change pas : sans le fichier-drapeau de Claude, le jeu se lance comme avant.

## Objectif

Réduire la recette humaine à ce qui demande un œil de joueur (rendu, sensation, équilibrage).
Tout ce qui est « ça charge, ça tourne, le compteur bouge, la vignette existe » : Claude le vérifie seul.

## Contexte (vérifié le 01/12)

- Outils `cs2-dev` du plugin `cs2-modding` 1.5.2 : `restart` / `stop` / `logs` / `test` / `status`.
  `restart` fonctionne depuis le 01/12 grâce au lanceur `~/.local/bin/steam` (script qui fait
  `flatpak run com.valvesoftware.Steam "$@"` ; Steam est un Flatpak).
- `stop` ne ferme pas proprement : `wine taskkill` ne voit pas `Cities2.exe` (wine hors du conteneur
  Flatpak), donc arrêt forcé après 60 s, réglages du jeu non sauvegardés.
- Jeu en 1.6.4f1 (mis à jour par Steam le 11/11 ; le mod charge sans erreur dessus). État de départ :
  build **Release**, pas de débogueur ; `test` échoue sans scénario sur une Release (cf. outil). Depuis
  le lot C : build Development.
- Plugin `unity-devtools` (même marketplace `csmodding`, installé le 01/12) : se branche sur le débogueur
  Mono d'un build **Development**, donne capture d'écran, `eval` C#, lecture/écriture ECS. Demande
  .NET 10 (`dotnet-sdk-10.0`, installé par Calcifer) et le **patch debug** (`cs2-modding-setup`,
  `references/debug-patching-linux.md`) : `UnityPlayer.dll` de développement + `player-connection-debug=1`
  dans `boot.config`.
- Steam réécrit `UnityPlayer.dll` à chaque mise à jour du jeu (prochaine : 02/12) : le patch doit
  se réappliquer par un script, idempotent, avec l'original gardé à côté.
- Pas de `gamescope` (choix du 01/12 : on ne l'installe pas). `pactl` / `wpctl` (PipeWire) présents.
- Référence pour les tests : template Greenfield (CitiesSkylinesModding/greenfield-mod-template,
  3 couches : C# hors moteur, UI contre le vrai bundle, scénarios en jeu).
- **Chemins réels sur la machine de l'humain** (Steam Flatpak, bibliothèque secondaire) :
  - jeu : `~/Jeux/SteamLibrary/steamapps/common/Cities Skylines II/` (pas `~/.local/share/Steam/…`) ;
  - préfixe : `~/Jeux/SteamLibrary/steamapps/compatdata/949230/pfx` ;
  - données utilisateur : `$PFX/drive_c/users/steamuser/AppData/LocalLow/Colossal Order/Cities Skylines II/`
    (`Logs/`, `Mods/`, `Saves/`, `Player.log` à la racine) ;
  - Proton : Proton 11.0 de la même bibliothèque (préfixe `11.0-100`) ; Proton Experimental, de même
    préfixe, est dans la bibliothèque du Flatpak (`~/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/common/`)
    et sert à `debug-patch.sh`.
  - Chemins vérifiés le 01/12 (les chemins `~/.local/share/Steam` de `docs/modding-linux.md` valent
    pour une autre installation).
- Version Unity du jeu : **2022.3.71f1**, lue le 01/12 sur `Cities2.exe` et `UnityPlayer.dll`
  (`strings -el <fichier> | grep -A1 '^ProductVersion$'`). Le toolchain et l'éditeur Windows du préfixe
  sont en 2022.3.62f2 : l'éditeur Windows 2022.3.71f1 a été installé temporairement dans le préfixe,
  la DLL de développement extraite, puis l'éditeur désinstallé (le 01/12).
- Flatpak Steam ne voit du disque que `~/Jeux` : le drapeau du mode Claude est `~/Jeux/cs2-claude-mode`.
- `GraphicsSettings.ApplyResolution` applique `displayMode` de `Settings.coc` après le boot et écrase les
  options de lancement ; sans la ligne `displayMode`, le jeu retombe en plein écran.
  `Application.runInBackground` vaut `True` : la simulation tourne sans focus.
- Panne du 01/12 : runtime `org.freedesktop.Platform` 26.08 mis à jour à 8h10, `libz` / `libdl`
  introuvables au lancement, réparée par `flatpak repair --system`.

## Décisions (avec l'humain)

Toutes validées par l'humain le 01/12.

1. **Où le jeu s'affiche en mode Claude.** **Pas de gamescope** (refusé). Petite fenêtre 640×360 et son
   vers un sink PipeWire nul `cs2-silence`. Les options Unity de lancement (`-screen-fullscreen 0
   -screen-width 640 -screen-height 360`) ne suffisent pas (`GraphicsSettings.ApplyResolution` les
   écrase) : `claude-mode.sh` écrit aussi `"displayMode": "Window"` et la résolution dans `Settings.coc`.
2. **Options de lancement Steam** : une ligne conditionnelle, collée une fois par l'humain, qui ne fait
   quelque chose que si le drapeau `~/Jeux/cs2-claude-mode` existe. Sinon : lancement normal.
3. **Patch debug permanent** (build Development aussi pour les parties de l'humain) ;
   `debug-patch.sh revert` pour revenir en arrière.
4. **`unity-devtools` installé** : capture d'écran, `eval` C#, lecture/écriture ECS.
5. **Fermeture propre** par `Application.Quit()` via l'`eval` de `unity-devtools`, puis `detach` ; le
   `stop` de `cs2-dev` reste le secours (arrêt forcé).

## Étapes

Résultat du 01/12 (vérifié en jeu) : petite fenêtre 640×350 tenue du lancement à la fermeture, son vers
`cs2-silence`, build Development, capture et lecture ECS par `unity-devtools`, `runInBackground = True`,
réglages du joueur restaurés. Il a fallu écrire `"displayMode": "Window"` et une résolution 640×360 dans
la copie de `Settings.coc` : sans la ligne, le jeu retombe sur le plein écran. Reste le lot D.

- [x] A. Lancement discret (option de lancement conditionnelle, sink son nul, `claude-mode.sh`)
- [x] B. Arrêt propre : `Application.Quit()` par `unity-devtools` (`eval`), puis `detach` ; `stop` de `cs2-dev` en secours (forcé)
- [x] C. Patch debug (`debug-patch.sh`) et `unity-devtools` branché
- [ ] D. Premier scénario de test (catégorie `1 << 20`, onglet Train)
- [x] E. Documentation (`docs/modding-linux.md`, `docs/architecture.md`)

### A. Lancement discret

- **Avant toute modification** : noter la valeur actuelle des options de lancement Steam (Steam
  Flatpak : `~/.var/app/com.valvesoftware.Steam/.local/share/Steam/userdata/<id>/config/localconfig.vdf`,
  clé `LaunchOptions` de l'app 949230) et la coller dans ce plan ou le journal de l'étape. Copier
  aussi `$PFX/drive_c/users/steamuser/AppData/LocalLow/Colossal Order/Cities Skylines II/Saves/` avant
  le premier lancement en mode Claude.
- Options de lancement posées par l'humain (relevées dans `localconfig.vdf` le 01/12, chemin absolu
  `/home/<utilisateur>/Jeux/…` dans la vraie ligne) :
  `if [ -f ~/Jeux/cs2-claude-mode ]; then export PULSE_SINK=cs2-silence; SP_ARGS="-screen-fullscreen 0
  -screen-width 640 -screen-height 360"; fi; eval $( echo "%command%" | sed -E
  "s#Launcher/dowser.exe#Cities2.exe#g" ) $SP_ARGS`. Remplace l'ancienne valeur (non relevée dans ce plan ;
  `docs/modding-linux.md` indiquait `--developerMode --uiDeveloperMode`, absentes de la ligne actuelle).
- Son : sink PipeWire nul `cs2-silence` créé par `pactl load-module module-null-sink sink_name=cs2-silence`
  avant le lancement, retiré (`pactl unload-module <id>`) après ; le jeu y envoie son son via `PULSE_SINK`.
  Rien n'est mémorisé par WirePlumber pour ta session normale (à vérifier : jouer ensuite sans drapeau, le son revient).
- Script `scripts/cs2/claude-mode.sh on|off|status` : `on` pose le drapeau et le sink, met de côté le
  `Settings.coc` du joueur (`~/.local/state/cs2-dev/Settings.coc.player`) et le remplace par une copie
  en fenêtre 640×360 ; `off` retire le drapeau et le sink et remet les réglages du joueur (ceux changés
  en jeu entre-temps sont perdus). `on` refuse si le jeu tourne ou si `Settings.coc` n'a pas de ligne
  `displayMode`. `status` avertit si le drapeau est posé sans le sink (le jeu jouerait du son).
- Vérifier que la simulation tourne fenêtre non focalisée : `Application.runInBackground` (Unity le
  met à `false` par défaut : sans ce réglage, le jeu se met en pause dès qu'il perd le focus).
- Mesurer la fenêtre : prise de focus au lancement, position (la capture `unity-devtools` lit le
  rendu, la position de la fenêtre n'a donc pas d'importance pour les tests).

### B. Arrêt propre

- Retenu : `Application.Quit()` par l'`eval` de `unity-devtools`, puis `detach` (lot fait le 01/12, cf. le
  résultat plus haut). Piste non suivie : passer par le conteneur Flatpak (`flatpak enter` / `flatpak-spawn`).
- Si la correction du `stop` relève du plugin `cs2-modding` : le noter comme trap à remonter (pas de patch du plugin chez nous).

### C. Patch debug et `unity-devtools`

- Installation .NET 10 et du serveur `unity-devtools-mcp` : paquet système, donc jamais installé par
  Claude (ni `sudo`, ni `dotnet tool install -g`, interdits). `fedora` n'existe plus : l'installation se
  demande à Calcifer (fait le 01/12 : `dotnet-sdk-10.0`). Le serveur MCP se lance par `dotnet dnx` (NuGet,
  version figée par le plugin) : téléchargé dans le cache, pas installé globalement.
- Source de `UnityPlayer.dll` de développement : **l'éditeur Windows de la version exacte du jeu**,
  variante `Variations/win64_player_development_mono/` (pas la variante retail). Si la version est
  2022.3.62f2 : copier depuis le préfixe existant, sans réinstaller. Sinon : installation silencieuse
  temporaire dans le préfixe, validée par l'humain avant (téléchargement lourd, dépendance nouvelle), puis
  désinstallation (procédure de `debug-patching-linux.md`).
- Script `scripts/cs2/debug-patch.sh extract|apply|revert|status`, d'après `debug-patching-linux.md` :
  `extract` installe l'éditeur Windows dans le préfixe le temps de copier la DLL de développement, puis le
  désinstalle ; les DLL retail et development (nommées par version Unity) sont gardées dans
  `~/.local/state/cs2-dev` (hors dépôt), réapplicable après chaque mise à jour Steam. `apply` est
  idempotent (ne re-sauvegarde pas une DLL déjà patchée).
- Les helpers `wine`, `winpath`, `$PFX`, `$PROTON`, `$GAME` viennent de `linux-toolchain.md` (guide
  externe) : le script les définit lui-même à partir des chemins ci-dessus, sans dépendre d'un shell configuré.
- Preuve (les deux signaux de `debug-patching.md`) : `Player.log` contient `Player connection` avec
  `[Debug] 1` ; le jeu affiche le libellé « Development Build » en bas à droite (vérifiable par capture).
  `SceneFlow.log` / « Game configuration: Development (Mono) » : **à vérifier** (nom de fichier non
  confirmé). Puis `unity-devtools` prend une capture et lit `Game.City.PlayerMoney` sur une ville neuve.

### D. Premier scénario de test

- Un scénario en jeu (catégorie `1 << 20`) : charge une ville neuve, vérifie que chaque entrée de
  l'onglet Train a une icône ou une vignette (le problème ouvert du 06/10). Il doit échouer
  aujourd'hui, ce qui prouve qu'il teste quelque chose.
- **Relevé du 01/12** (log du mod, commit `9993c78`) : l'onglet Train compte 60 entrées. 10 bâtiments
  vanilla n'ont aucune icône déclarée : `RailYard01`, `RailYard02`, `TrainStation01`, `TrainStation02`,
  `TrainStation03`, `TrainStationTerminus01`, `CargoTrainTerminal01`, `CargoTrainTerminal02` et les deux
  Storage Warehouse associés. Ce sont les candidats aux vignettes vides, **non confirmés visuellement** (une
  capture `unity-devtools` de l'onglet les confirmera). Nos 3 hubs ont l'icône `DeliveryVan`. Le
  scénario devra donc dire ce qu'est une « vignette vide » (icône déclarée absente, ou rendu vide).
- Couche C# hors moteur à la Greenfield : seulement si un calcul pur s'y prête. Pas d'infra à vide.
- Projet de test = changement de structure du dépôt : **valider avec l'humain** avant de le créer.

### E. Documentation

- `docs/modding-linux.md` : lanceur `steam`, panne du runtime Flatpak du 01/12 (`flatpak repair
  --system`, qui demande les droits root : à faire par l'humain ou Calcifer, pas par Claude), mode Claude,
  patch debug, procédure après mise à jour du jeu, lignes d'inventaire (.NET 10, DLL de développement).
  Fait le 01/12.
- `docs/architecture.md` : `scripts/cs2/` ajouté à l'arborescence. Fait le 01/12.

## Critères de complétion

- Un lancement en mode Claude : fenêtre petite, pas de son audible, la partie se charge, la simulation
  avance sans focus (un compteur change entre deux captures).
- `claude-mode.sh off` puis lancement normal : fenêtre plein écran fenêtré, son revenu, options de lancement
  d'origine intactes.
- `debug-patch.sh status` dit « development » (vérifié le 01/12) ; après une mise à jour Steam, `status` dit
  « retail » (ou « unknown » si la version Unity change : `extract` d'abord) et `apply` rétablit.
- `unity-devtools` renvoie une capture et la valeur de `Game.City.PlayerMoney`.
- `cs2-dev test` rend le scénario de l'onglet Train (rouge tant que le bug est ouvert, vert après correction).
- `dotnet build src/SolarpunkMod` reste vert ; aucun fichier du mod modifié par ce plan.

## Risques / Questions

- Le build Development peut être plus lent ou plus instable sous Proton : on mesure le temps de chargement avant et après.
- Une fenêtre, même petite, peut voler le focus au lancement : à mesurer ; repli = la lancer pendant une pause de l'humain.
- Une mise à jour Steam annule le patch : `status` le détecte, et `restart` le dit (`Release (Mono)`).
- Mise à jour du jeu prévue le 02/12 (probable 1.6.5, DLC Park Adventures), pendant ce plan : Steam remettra
  `UnityPlayer.dll` retail, donc `debug-patch.sh status` / `extract` (si la version Unity change) / `apply` juste
  après. Les politiques de district passent dans un onglet propre du panneau district : notre politique de
  stationnement est à retester.
- `PULSE_SINK` : vérifié le 01/12 (le son est parti vers `cs2-silence`). Si le sink manque au lancement, le
  son part sur la sortie par défaut : `claude-mode.sh on` le crée, `status` avertit s'il manque.
- Sauvegardes : le patch et le mode fenêtré ne devraient pas toucher `Saves/`, mais on en copie un avant
  le premier lancement (le dossier est hors dépôt, dans le préfixe).
- Le projet de test du lot D (structure du dépôt) reste à valider avec l'humain avant création.

## Dépendances

- Éditeur Unity Linux 2022.3.62f2 (déjà installé, `~/Unity/Hub/Editor/2022.3.62f2`) : rien de nouveau.
- Éditeur Unity Windows 2022.3.71f1 : installé temporairement dans le préfixe puis désinstallé (01/12) ;
  `debug-patch.sh extract` le refait si la version Unity du jeu change.
- .NET 10 SDK : installé par Calcifer le 01/12 (`dotnet-sdk-10.0`) ; une installation se demande à Calcifer.
- Plugin `unity-devtools` et skill `cs2-modding-setup` : déjà présents dans le cache du plugin `cs2-modding` 1.5.2 ;
  l'installation du plugin `unity-devtools` relève de l'humain.
- Lot E dépend du lot C (procédure de patch réelle) ; lot D dépend du lot A (lancement) et du lot C
  (lecture du jeu), sauf si le scénario reste sans `unity-devtools`.
