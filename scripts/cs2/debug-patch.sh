#!/bin/bash
# Debug patch for Cities: Skylines II under Proton: swaps in Unity's development UnityPlayer.dll
# and enables the player-connection debugger, so unity-devtools and in-game test scenarios work.
# Procedure: cs2-modding plugin, cs2-modding-setup/references/debug-patching-linux.md.
#   extract <UnitySetup64-*.exe>  one-off: temporary editor install in the game prefix, keep the dll
#   apply | revert | status       game must be stopped for extract, apply and revert
set -euo pipefail

LIBRARY="$HOME/Jeux/SteamLibrary/steamapps"
GAME="$LIBRARY/common/Cities Skylines II"
WINE_PREFIX="$LIBRARY/compatdata/949230/pfx"
PROTON="$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/common/Proton - Experimental"
# Durable state, not a cache: the retail copy is what revert puts back.
STORE="${XDG_STATE_HOME:-$HOME/.local/state}/cs2-dev"
BOOT_CONFIG="$GAME/Cities2_Data/boot.config"
DEBUG_LINE="player-connection-debug=1"
DEBUG_LINE_PATTERN="^$DEBUG_LINE"$'\r\\?$'

unity_version() {
  strings -el "$1" | grep -A1 '^ProductVersion$' | tail -1 | cut -d' ' -f1
}

GAME_UNITY=$(unity_version "$GAME/Cities2.exe") || true
[ -n "$GAME_UNITY" ] || { echo "Unity version not found in Cities2.exe" >&2; exit 1; }
DEVELOPMENT_DLL="$STORE/UnityPlayer-development-$GAME_UNITY.dll"
RETAIL_DLL="$STORE/UnityPlayer-retail-$GAME_UNITY.dll"

wine() { WINEPREFIX="$WINE_PREFIX" WINEDEBUG=-all "$PROTON/files/bin/wine" "$@"; }
wait_wineserver() { WINEPREFIX="$WINE_PREFIX" "$PROTON/files/bin/wineserver" -w; }
windows_path() { local path=${1//\//\\}; printf 'Z:%s' "$path"; }

require_stopped_game() {
  if pgrep -f 'Cities2\.exe' >/dev/null; then
    echo "The game is running: stop it first." >&2
    exit 1
  fi
}

same_file() { cmp -s "$1" "$2"; }

extract() {
  local installer=$1 editor="C:\\Program Files\\Unity $GAME_UNITY"
  local editor_dir="$WINE_PREFIX/drive_c/Program Files/Unity $GAME_UNITY"
  local variation="Editor/Data/PlaybackEngines/windowsstandalonesupport/Variations/win64_player_development_mono"
  local staged="$STORE/installer.exe" candidate="$STORE/UnityPlayer-candidate.dll"
  [ -f "$DEVELOPMENT_DLL" ] && { echo "Already extracted: $DEVELOPMENT_DLL"; return; }
  require_stopped_game
  [ -d "$editor_dir" ] && { echo "$editor_dir already exists: refusing to touch it." >&2; exit 1; }
  # Running another Proton's wine on the prefix would upgrade it.
  local prefix_version proton_version
  prefix_version=$(cat "$LIBRARY/compatdata/949230/version")
  proton_version=$(grep -o 'CURRENT_PREFIX_VERSION="[^"]*"' "$PROTON/proton" | cut -d'"' -f2)
  [ "$prefix_version" = "$proton_version" ] ||
    { echo "Prefix $prefix_version, Proton Experimental $proton_version: refusing." >&2; exit 1; }
  mkdir -p "$STORE"
  # A space-free path: NSIS wants /D= last and unquoted, so the command goes through cmd /c.
  cp "$installer" "$staged"
  trap 'rm -f "$staged" "$candidate"; [ ! -d "$editor_dir" ] || { wine "$editor\\Editor\\Uninstall.exe" /S; wait_wineserver; }' EXIT
  wine cmd /c "$(windows_path "$staged") /S /D=$editor"
  wait_wineserver
  cp "$editor_dir/$variation/UnityPlayer.dll" "$candidate"
  [ "$(unity_version "$candidate")" = "$GAME_UNITY" ] || { echo "Version mismatch in the extracted player" >&2; exit 1; }
  mv "$candidate" "$DEVELOPMENT_DLL"
  echo "Development player $GAME_UNITY kept at $DEVELOPMENT_DLL"
}

apply() {
  require_stopped_game
  [ -f "$DEVELOPMENT_DLL" ] || { echo "No development player for Unity $GAME_UNITY: run extract first." >&2; exit 1; }
  if ! same_file "$GAME/UnityPlayer.dll" "$DEVELOPMENT_DLL"; then
    cp "$GAME/UnityPlayer.dll" "$RETAIL_DLL"
    cp -f "$DEVELOPMENT_DLL" "$GAME/UnityPlayer.dll"
  fi
  if ! grep -q "$DEBUG_LINE_PATTERN" "$BOOT_CONFIG"; then
    [ -z "$(tail -c1 "$BOOT_CONFIG")" ] || printf '\r\n' >>"$BOOT_CONFIG"
    printf '%s\r\n' "$DEBUG_LINE" >>"$BOOT_CONFIG"
  fi
  status
}

revert() {
  require_stopped_game
  if [ -f "$RETAIL_DLL" ] && ! same_file "$GAME/UnityPlayer.dll" "$RETAIL_DLL"; then
    cp -f "$RETAIL_DLL" "$GAME/UnityPlayer.dll"
  fi
  sed -i "/$DEBUG_LINE_PATTERN/d" "$BOOT_CONFIG"
  status
}

status() {
  echo "Game Unity version: $GAME_UNITY"
  if [ -f "$DEVELOPMENT_DLL" ] && same_file "$GAME/UnityPlayer.dll" "$DEVELOPMENT_DLL"; then
    echo "UnityPlayer.dll: development"
  elif [ -f "$RETAIL_DLL" ] && same_file "$GAME/UnityPlayer.dll" "$RETAIL_DLL"; then
    echo "UnityPlayer.dll: retail"
  else
    echo "UnityPlayer.dll: unknown (no matching copy in $STORE, e.g. after a game update)"
  fi
  grep -q "$DEBUG_LINE_PATTERN" "$BOOT_CONFIG" && echo "boot.config: debugger on" || echo "boot.config: debugger off"
}

case "${1:-status}" in
  extract) extract "${2:?usage: $0 extract <UnitySetup64-*.exe>}" ;;
  apply) apply ;;
  revert) revert ;;
  status) status ;;
  *) echo "usage: $0 extract <installer>|apply|revert|status" >&2; exit 2 ;;
esac
