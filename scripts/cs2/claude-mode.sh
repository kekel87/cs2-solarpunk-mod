#!/bin/sh
# Claude mode for Cities: Skylines II: small window, no sound, debug patch (unity-devtools).
# Steam (Flatpak) only sees ~/Jeux, so the flag lives there; the Steam launch options read it
# (see docs/modding-linux.md, "Mode Claude").
# The window comes from two places, both set aside by "on", run as a 640x360 window, put back by "off":
# - launcher-settings.json: LauncherSettings.Apply sets the display mode and resolution after boot,
#   over Settings.coc, which is therefore left alone;
# - the "Screenmanager" keys of the Proton registry, the window Unity opens at boot.
# Window changes made in game while the mode is on are dropped by "off", on purpose.
set -eu

WIDTH=640
HEIGHT=360
FLAG="$HOME/Jeux/cs2-claude-mode"
SINK=cs2-silence
PREFIX="$HOME/Jeux/SteamLibrary/steamapps/compatdata/949230/pfx"
LAUNCHER_SETTINGS="$PREFIX/drive_c/users/steamuser/AppData/LocalLow/Colossal Order/Cities Skylines II/launcher-settings.json"
USER_REG="$PREFIX/user.reg"
# The only copies of the player's window while the mode is on: durable state, not a cache.
STATE="${XDG_STATE_HOME:-$HOME/.local/state}/cs2-dev"
PLAYER_LAUNCHER_SETTINGS="$STATE/launcher-settings.json.player"
PLAYER_SCREEN_KEYS="$STATE/screenmanager.player"
DEBUG_PATCH="$(dirname "$0")/debug-patch.sh"

sink_module() {
  pactl list short modules | awk -v sink="sink_name=$SINK" '$2 == "module-null-sink" && index($0 " ", sink " ") { print $1 }'
}

require_stopped_game() {
  if pgrep -f 'Cities2\.exe' >/dev/null; then echo "The game is running: stop it first." >&2; exit 1; fi
}

# Rewrites user.reg through the awk program given, its arguments following.
edit_user_reg() {
  awk "$@" "$USER_REG" >"$USER_REG.claude-mode" && mv "$USER_REG.claude-mode" "$USER_REG"
}

case "${1:-status}" in
  on)
    require_stopped_game
    [ -f "$LAUNCHER_SETTINGS" ] || { echo "No launcher-settings.json yet: launch the game once normally." >&2; exit 1; }
    mkdir -p "$STATE"
    [ -f "$PLAYER_LAUNCHER_SETTINGS" ] || cp "$LAUNCHER_SETTINGS" "$PLAYER_LAUNCHER_SETTINGS"
    [ -f "$PLAYER_SCREEN_KEYS" ] || grep '^"Screenmanager ' "$USER_REG" >"$PLAYER_SCREEN_KEYS" || true
    sed -e 's/"display_mode": "[^"]*"/"display_mode": "windowed"/' \
        -e "s/\"windowed_resolution\": \"[^\"]*\"/\"windowed_resolution\": \"${WIDTH}x$HEIGHT\"/" \
      "$PLAYER_LAUNCHER_SETTINGS" >"$LAUNCHER_SETTINGS"
    # Fullscreen mode 3 = windowed.
    edit_user_reg -v width="$(printf '%08x' "$WIDTH")" -v height="$(printf '%08x' "$HEIGHT")" '
      function set(value) { split($0, part, "="); print part[1] "=dword:" value; next }
      /^"Screenmanager Fullscreen mode_h/ { set("00000003") }
      /^"Screenmanager Resolution (Window )?Width_h/ { set(width) }
      /^"Screenmanager Resolution (Window )?Height_h/ { set(height) }
      { print }'
    touch "$FLAG"
    [ -n "$(sink_module)" ] || pactl load-module module-null-sink "sink_name=$SINK" \
      "sink_properties=device.description=CS2-silence" >/dev/null
    "$DEBUG_PATCH" apply >/dev/null
    echo "Claude mode on: ${WIDTH}x$HEIGHT window, sound sent to $SINK, debug patch applied"
    ;;
  off)
    require_stopped_game
    rm -f "$FLAG"
    if [ -f "$PLAYER_LAUNCHER_SETTINGS" ]; then
      cp "$PLAYER_LAUNCHER_SETTINGS" "$LAUNCHER_SETTINGS"
      rm "$PLAYER_LAUNCHER_SETTINGS"
    fi
    if [ -f "$PLAYER_SCREEN_KEYS" ]; then
      edit_user_reg -v saved="$PLAYER_SCREEN_KEYS" '
        BEGIN { while ((getline line < saved) > 0) { split(line, part, "="); value[part[1]] = line } }
        { split($0, part, "="); if (part[1] in value) print value[part[1]]; else print }'
      rm "$PLAYER_SCREEN_KEYS"
    fi
    "$DEBUG_PATCH" revert >/dev/null
    module=$(sink_module)
    [ -z "$module" ] || pactl unload-module "$module"
    echo "Claude mode off: player window restored, retail player"
    ;;
  status)
    [ -f "$FLAG" ] && echo "flag: on" || echo "flag: off"
    [ -f "$PLAYER_LAUNCHER_SETTINGS" ] && echo "player window: set aside" || echo "player window: in place"
    if [ -n "$(sink_module)" ]; then
      echo "sink $SINK: loaded"
    else
      echo "sink $SINK: absent"
      [ ! -f "$FLAG" ] || echo "Warning: flag on without the silent sink, the game would play sound: run 'on' again." >&2
    fi
    ;;
  *)
    echo "usage: $0 on|off|status" >&2
    exit 2
    ;;
esac
