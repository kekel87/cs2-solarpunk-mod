# Modder CS2 sous Fedora (Proton)

> Recherche du 03/10/2026. **Toolchain installée le 03/10/2026** par `setup-linux-toolchain.sh`
> (toverux/HallOfFame), lancé avec `STEAM_ROOT=~/Jeux/SteamLibrary` : Entities `1.3.10`. Build du
> squelette `src/SolarpunkMod` vert (post-processing + Burst Windows/Linux/Mac, déploiement dans
> `Mods/`). Build : charger les variables (`set -a; . ~/.config/environment.d/60-cs2-modding.conf;
> set +a` en bash, ou se reconnecter) puis `dotnet build src/SolarpunkMod`.
> [C] = confirmé par une source · [S] = supposé, à vérifier.

## Le jeu

- ProtonDB **Gold** [C] — https://www.protondb.com/app/949230. Saccades au début (cache shaders),
  UI parfois minuscule, Proton 9+ conseillé.
- Risque : l'install du launcher Paradox peut échouer (erreurs 2726 / 1603) [C].
  Contournement en option de lancement Steam [C], en service dans la ligne du 01/12/2026 (jeu 1.6.4f1) :
  `eval $( echo "%command%" | sed -E "s#Launcher/dowser.exe#Cities2.exe#g" )`
  (https://steamcommunity.com/sharedfiles/filedetails/?id=3064452556)

## Toolchain

L'installeur officiel (in-game) ne marche pas sous Linux. Procédure communautaire :

- Guide : https://github.com/CitiesSkylinesModding/agents-plugins/blob/main/plugins/cs2-modding/skills/cs2-mod-project/references/linux-toolchain.md
- Script : https://github.com/toverux/HallOfFame/blob/main/scripts/setup-linux-toolchain.sh
  (**à lire avant de lancer**)

Principe [C] :
- fichiers de `Cities2_Data/Content/Game/.ModdingToolchain` → `$CSII_USERDATAPATH/.cache/Modding` ;
- build par le **`dotnet` natif** (SDK 8+) ; seuls `ModPostProcessor` et `ModPublisher` (.exe)
  tournent sous le Wine du Proton du jeu, via des scripts `.sh` (chemins `Z:`, variables `DOTNET_*`
  retirées) ;
- dans le préfixe Proton : runtime .NET 6.0.36 Windows + éditeur Unity Windows (silencieux + clé de
  registre) ;
- éditeur Unity **Linux** de même version, lancé une fois en `-batchmode` pour générer
  `UnityModsProject/Library`.

Variables dans `~/.config/environment.d/60-cs2-modding.conf` (relogin requis) [C] :
`CSII_INSTALLATIONPATH`, `CSII_USERDATAPATH`, `CSII_MANAGEDPATH`, `CSII_MSCORLIBPATH`,
`CSII_LOCALMODSPATH`, `CSII_TOOLPATH`, `CSII_MODPOSTPROCESSORPATH`, `CSII_MODPUBLISHERPATH`,
`CSII_UNITYVERSION`, `CSII_ENTITIESVERSION`.

Correctifs obligatoires sous Linux [C] (`EnvironmentVariableTarget.User` y renvoie null) :
- `Mod.props` : retirer `, 'EnvironmentVariableTarget.User'` ;
- `.csproj` : repli sur `$(CSII_TOOLPATH)`.
- Si UI : chemins `\\` du `webpack.config.js` (sortie via `path.join`, déjà appliqué dans `src/SolarpunkMod/UI`).
- Build UI : **Node/npm requis** ; `dotnet build` lance `npm ci && npm run build` (cible `BuildUI`).
- Types `cs2/l10n` du scaffold défectueux pour `LocalizedNumber` (cast nécessaire côté UI).

Correctif local en plus du script [C], constaté au premier build : Proton 11 écrit
`ntsync: up and running.` sur stderr, et `Mod.targets` traite tout stderr comme une erreur
(`LogStandardErrorAsError`) → build en échec alors que le post-processing a réussi. Dans
`$CSII_TOOLPATH/ModPostProcessor/ModPostProcessor.sh` et `ModPublisher/ModPublisher.sh`, le filtre
devient `grep -v -e '^wineserver: ' -e '^ntsync: '`. 🔴 **Relancer le script écrase ce correctif** :
le refaire après chaque relance.

**Post-processing** : obligatoire pour ECS/Burst (génération de code Entities + Burst) [C]
(https://cs2.paradoxwikis.com/Modding_Toolchain). Un build `dotnet` brut contre `Managed/*.dll`
suffit peut-être pour du Harmony pur [S].

Fragile : une MAJ du jeu qui change la version Unity / Entities oblige à refaire le setup.

## Lancer, arrêter, désactiver

- Lancement : `flatpak run com.valvesoftware.Steam steam://rungameid/949230`. Options de lancement
  Steam : voir « Mode Claude » ci-dessous (la ligne relevée le 01/12/2026 ne porte plus
  `--developerMode --uiDeveloperMode`, posées en octobre).
- Rechargement à chaud : seulement l'**UI**. Un build qui réécrit `Mods/SolarpunkMod` recharge
  l'interface en jeu (`UI.log` : `Reloading media 0`) ; le **DLL C# ne se recharge pas** (`OnLoad`
  une fois par lancement) → relancer le jeu pour tester la simulation [C].
- Lancer le jeu (Steam en Flatpak) : `flatpak run com.valvesoftware.Steam steam://rungameid/949230` [C] ;
  les outils `cs2-dev` passent par le lanceur `~/.local/bin/steam` (voir « Mode Claude »).
- Détecter le jeu : `pgrep -f "[C]ities2.exe"` (sans les crochets, `pgrep -f` matche sa propre
  commande).
- Plein écran **fenêtré** conseillé sous Proton (Alt-Tab).
- 🔴 Le jeu charge les mods depuis **tout** le dossier de données utilisateur : renommer un mod en
  `SolarpunkMod.disabled` hors de `Mods/` ne le désactive pas. Pour désactiver (test « retrait du
  mod »), **sortir le dossier des données du jeu**.
- Écran Options → Mods : la chaîne d'outils y apparaît « Non installé ». À ignorer sous Linux,
  **ne pas cliquer Installer**.

## Mode Claude : tests en fond, sans son (plan 011)

- Les outils `cs2-dev` (plugin `cs2-modding`) lancent le jeu par `steam steam://rungameid/949230` :
  lanceur `~/.local/bin/steam` = `exec flatpak run com.valvesoftware.Steam "$@"` [C, 01/12/2026].
- Options de lancement Steam (01/12/2026) : si `~/Jeux/cs2-claude-mode` existe, `PULSE_SINK=cs2-silence`
  et fenêtre 640×360 ; sinon lancement normal. Steam Flatpak ne voit que `~/Jeux` : le drapeau est là.
- `scripts/cs2/claude-mode.sh on|off|status` : drapeau, sortie son muette PipeWire `cs2-silence`, patch debug
  (`debug-patch.sh apply` / `revert`), et fenêtre du joueur mise de côté dans `~/.local/state/cs2-dev/` puis
  remplacée par une fenêtre 640×360 à deux endroits : `launcher-settings.json` (`display_mode`,
  `windowed_resolution`) et les clés `Screenmanager` du `user.reg` Proton (fenêtre ouverte par Unity au démarrage).
  `off` remet les deux et la DLL retail [C, 06/12/2026].
- `LauncherSettings.Apply` (réglages du lanceur Paradox) impose mode et résolution **par-dessus** `Settings.coc`
  après le chargement des réglages (`SharedSettings`, déjà en 1.6.2f1) : `Settings.coc` n'est plus touché
  [C, code 1.7.0f1 ; lancement avec cette seule écriture à vérifier au prochain test].
  En secours, en jeu : `UnityEngine.Screen.SetResolution(640, 360, FullScreenMode.Windowed)` par l'`eval`.
- Fenêtre du jeu : classe `steam_app_949230` (`xprop`, `WM_CLASS`). Une extension GNOME locale (hors dépôt) l'ouvre sur
  l'espace de travail perso (WS0), jamais sur celui du travail, sans prendre le focus [C, 08/12/2026].
- Fermeture propre : `UnityEngine.Application.Quit()` par l'`eval` de `unity-devtools`, puis `detach`.
- Piloter les vrais outils du jeu (poser un bâtiment, une extension) : « souris virtuelle » par l'`eval`,
  vérifiée le 01/12/2026 ; technique et pièges dans `docs/references/base-connaissances/workflow-et-lecons.md` § 8.
- `scripts/cs2/debug-patch.sh extract|apply|revert|status` : `UnityPlayer.dll` de développement (même
  version Unity que le jeu, ≠ toolchain : 2022.3.71f1 en 1.6.4f1) + `player-connection-debug=1`.
  Une mise à jour Steam remet le retail : `status`, puis `extract` (si la version Unity a changé) et `apply`.
- `stop` des outils `cs2-dev` (secours) ne ferme pas proprement : `wine taskkill` ne voit pas `Cities2.exe` (Wine
  hors du conteneur Flatpak), arrêt forcé après 60 s, réglages non sauvegardés [C, 01/12/2026].
- Panne du 01/12/2026 : jeux morts au lancement, `libz.so.1` / `libdl.so.2` introuvables dans
  `steam-runtime-launch-client` après une mise à jour de `org.freedesktop.Platform` 26.08. Réparé par
  `flatpak repair --system` (root) [C].

## Code décompilé du jeu

- Dépôt git local `~/Documents/dev/cs2-decompile` : un commit par version du jeu (dernier commit :
  1.7.0f1, refait le 06/12/2026). Fichiers clés du plan 012 : seul `UpgradeToolSystem.cs` a bougé
  depuis 1.6.4f1 (paramètre d'âge des arbres de `CreateDefinitions`, sans effet sur le quai fret). Chemins `src/Game/…`. Registre de la machine : `~/.cs2-modding/setup.md`.
- Outil : **ilspycmd 9.1.0.7988** local (le SDK .NET 8 refuse ilspycmd 11, même avec
  `--allow-roll-forward`).
- Copie lisible du bundle UI du jeu : `ui/index.js` (160377 lignes en 1.7.0f1), pour lire les composants
  `cs2/ui` et les bindings vanilla.

## Chemins sous Proton

- Jeu : `~/.local/share/Steam/steamapps/common/Cities Skylines II/` (DLL : `Cities2_Data/Managed`) [C]
- Données utilisateur [C] :
  `~/.local/share/Steam/steamapps/compatdata/949230/pfx/drive_c/users/steamuser/AppData/LocalLow/Colossal Order/Cities Skylines II/`
  - `Mods/` : mods locaux (préfixe `.` = désactivé) [C]. Un mod local se charge toujours mais
    **n'apparaît pas dans la liste des mods du jeu** (elle ne montre que Paradox Mods) [C, constaté
    le 03/10/2026]. Preuve de chargement : `Logs/Modding.log` (`Loaded SolarpunkMod…`) et
    `Logs/SolarpunkMod.Mod.log` (`OnLoad`)
  - `.cache/Modding/` : toolchain [C]
  - `Logs/` (un fichier par logger : `Modding.log`, `SolarpunkMod.Mod.log`…), `Player.log` [C]

**Sur la machine de l'humain** [C] : Steam **Flatpak**, jeu dans une bibliothèque secondaire.
- Racine de bibliothèque : `~/Jeux/SteamLibrary` (jeu, `compatdata/949230` en préfixe `11.0-100`,
  Proton 11.0 de même préfixe). Proton Experimental (préfixe `11.0-100` aussi, celui qu'utilise
  `debug-patch.sh`) est dans la bibliothèque du Flatpak :
  `~/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/common/` [C, 01/12/2026]
- Le script toolchain se lance donc avec `STEAM_ROOT=~/Jeux/SteamLibrary`
- Unity du jeu : `2022.3.71f1` en 1.6.4f1 et 1.7.0f1 (lu sur `Cities2.exe` et `UnityPlayer.dll`) ; toolchain et
  éditeur du préfixe : `2022.3.62f2` (lu dans `UnityModsProject.zip`) [C, 01/12/2026]

## Prefabs

Pour un bâtiment combinant des composants (ex. `GarbageFacility` + `CargoTransportStation`), le plus
simple est sans doute de **créer le prefab par code** au démarrage : cloner un prefab existant,
ajouter le composant, `PrefabSystem.AddPrefab` [S]. Exemple réel :
`ExchangeHubPrefabBootstrapSystem.cs` dans https://github.com/apavarino/MultiSkyLinesII [C].
L'éditeur d'assets sous Proton : non documenté, à tester [S].

## Assets et import (modèles 3D)

Modèles générés par scripts Python Blender (`assets/vehicles`, `assets/buildings`), sans dépendance
à un asset tiers.

- **Blender** : 5.3 système (`/usr/sbin/blender`) depuis le 06/12/2026, le flatpak n'est plus utilisé [C]. Lancement
  en script : `blender --background --python <chemin absolu>/build.py`.
- **Export FBX pour CS2** [C] : l'importeur lit les sommets bruts. Baker la rotation −90° X et
  l'échelle ×100 dans le maillage avant export (comme l'add-on CS2-Exporter-for-Blender), export
  `axis_up` Y / `forward` −Z, `FBX_SCALE_ALL`. Sinon : Bounds ±0,004 (100× trop petit, couché).
- **Noms** : pas de `_` dans le nom d'asset (l'importeur coupe dessus) ; suffixes de textures
  `_BaseColor`, `_ControlMask`, `_MaskMap`, `_Normal`, `_LOD1`. Le LOD1 a **ses propres textures**
  (`<Nom>_LOD1_BaseColor.png`…, copie de l'atlas par les kits) : sans elles il est sans texture, tout bleu de
  loin ; à vérifier en jeu après réimport (`base-connaissances/assets-3d.md`).
- **Import** : Steam flatpak ne voit que `~/Jeux` → déposer dans `~/Jeux/cs2-import/<NomAsset>/`
  (`Z:\home\kekel\Jeux\cs2-import` côté jeu). Éditeur → Asset Importer → « Prefab existant dans le
  projet » → `EU_DeliveryVan01` pour un véhicule (**pas** `MotorbikeDelivery01` : ActivityPropPrefab à
  squelette). En-tête attendu : CAR PREFAB + DELIVERY TRUCK. Bâtiment : préréglage Building.
- **Bug connu** : traînées/franges de texture sur les vélos et le triporteur (pas le kei truck), en
  analyse (graphe : `feedback-modeles-3d-premiere-version`).

## Lancement et pièges Proton

- Options de lancement [C] : `-startEditor` ; `-continuelastsave` (`GameManager.cs:413-439`).
  `flatpak run com.valvesoftware.Steam -applaunch 949230 -startEditor`.
- Le jeu **plante** sur la capture d'écran du jeu ou Alt+Tab : utiliser la capture d'écran Fedora.
  La capture par `unity-devtools` (build Development) n'a pas fait planter le jeu le 01/12/2026.
- Les « Erreurs système » `Cannot abort request with ID` viennent de l'UI du jeu, sans gravité.
- Build en échec `Invalid MIT-MAGIC-COOKIE-1 key` (post-processing) : le `XAUTHORITY` du terminal pointe
  vers une ancienne clé Xwayland (session rouverte). Prendre la plus récente :
  `export XAUTHORITY=$(ls -t /run/user/1000/.mutter-Xwaylandauth.* | head -1)` [C, 06/10/2026].

## Dépendances de mods

- `Properties/PublishConfiguration.xml` [C] : `<Dependency Id="74417" DisplayName="Unified Icon Library" />`
  (ex. https://github.com/ST-Apps/CS2-ExtendedRoadUpgrades/blob/master/Properties/PublishConfiguration.xml)
- Ajouter le mod à une playset propose d'ajouter tout l'arbre de dépendances [C].
- Dépendance optionnelle : parcourir `GameManager.instance.modManager`, tester
  `info.asset.isMod && info.isLoaded` + nom d'assembly ; appel sans référence de compilation par
  réflexion [C] (ex. https://github.com/Rollocraft/CS2MultiplayerMod/blob/main/CS2MultiplayerMod/Game/MultiplayerService/Checks/ModsCheck.cs).

## Ce qu'on installe sur la machine — et comment l'enlever

Inventaire tenu à jour à chaque ajout. Abréviations :
`U=~/Jeux/SteamLibrary/steamapps/compatdata/949230/pfx` (préfixe Proton du jeu),
`D="$U/drive_c/users/steamuser/AppData/LocalLow/Colossal Order/Cities Skylines II"`.

| Quoi | Où | Désinstaller |
|------|----|--------------|
| SDK .NET 8 (paquet Fedora) | système | `sudo dnf remove dotnet-sdk-8.0` |
| Unity Hub (Flatpak) + licence Unity Personal | `~/.var/app/com.unity.UnityHub` | `flatpak uninstall --delete-data com.unity.UnityHub`, puis `flatpak uninstall --unused` (retire le runtime `org.freedesktop.Platform.Compat.i386` qu'il a tiré) ; licence : rien à faire (compte Unity gratuit, supprimable sur unity.com) |
| Éditeur Unity Linux 2022.3.62f2 | `~/Unity/Hub/Editor/2022.3.62f2` | supprimer le dossier (et `~/Unity` s'il est vide) |
| Unity 6.6 (`6000.6.4f1`), installé depuis le Hub, **inutile au mod** | `~/Unity/Hub/Editor/6000.6.4f1` | le désinstaller depuis le Hub (Installs → ⋮ → Uninstall) |
| Log du script toolchain | `~/cs2-toolchain-setup.log` | supprimer le fichier |
| Téléchargements temporaires + log | `~/.cache/cs2-modding-linux` | supprimer le dossier |
| Variables `CSII_*` | `~/.config/environment.d/60-cs2-modding.conf` | supprimer le fichier, puis se reconnecter |
| Toolchain + projet Unity des mods | `$D/.cache/Modding` | supprimer le dossier |
| Runtime .NET 6.0.36 Windows | `$U/drive_c/Program Files/dotnet` | supprimer le dossier |
| Éditeur Unity Windows 2022.3.62f2 | `$U/drive_c/Program Files/Unity 2022.3.62f2` | supprimer le dossier |
| Clés de registre du préfixe | `HKLM\SOFTWARE\Unity Technologies\Installer\Unity 2022.3.62f2`, `HKCU\Environment\CSII_UNITYVERSION` | inoffensives pour le jeu ; `wine reg delete` si on veut |
| Mod local du projet | `$D/Mods/SolarpunkMod` | supprimer le dossier |
| Lanceur `steam` (outils `cs2-dev`) | `~/.local/bin/steam` | supprimer le fichier |
| SDK .NET 10 (paquet Fedora, `unity-devtools`) | système | `dnf remove dotnet-sdk-10.0` (root) |
| État du mode Claude et du patch debug (DLL retail et development, réglages du joueur mis de côté) | `~/.local/state/cs2-dev` | `debug-patch.sh revert` et `claude-mode.sh off` d'abord, puis supprimer le dossier |
| Patch debug du jeu | `UnityPlayer.dll` et `boot.config` du jeu | `scripts/cs2/debug-patch.sh revert`, ou « Vérifier l'intégrité » dans Steam |
| Drapeau et sortie son muette du mode Claude | `~/Jeux/cs2-claude-mode`, module PipeWire `cs2-silence` (chargé par `pactl`) | `scripts/cs2/claude-mode.sh off` |
| Options de lancement Steam du jeu (ligne conditionnelle du mode Claude) | `localconfig.vdf` du Flatpak Steam (`~/.var/app/com.valvesoftware.Steam/.local/share/Steam/userdata/<id>/config/`), app 949230 | remettre une ligne simple dans Steam (Propriétés → Options de lancement), par ex. le seul `eval $( echo "%command%" \| sed -E "s#Launcher/dowser.exe#Cities2.exe#g" )` |
| Plugin `unity-devtools` (Claude Code) et son serveur MCP (`unitydevtools.mcp` 1.4.3, par `dotnet dnx`) | `~/.claude/plugins/cache/csmodding/unity-devtools`, `~/.nuget/packages/unitydevtools.mcp` | désinstaller le plugin depuis `/plugin`, puis supprimer le dossier NuGet |
| Clés de registre de l'éditeur 2022.3.71f1 (installé puis désinstallé le 01/12) | `HKLM\SOFTWARE\Unity Technologies\Installer` | inoffensives |

🔴 **Ne jamais supprimer tout le préfixe** (`compatdata/949230`, ni via « supprimer les données de
compatibilité » de Steam) pour faire le ménage : **les sauvegardes et réglages du jeu sont dedans**
(`$D/Saves`). Le ménage se fait dossier par dossier, comme dans le tableau.
