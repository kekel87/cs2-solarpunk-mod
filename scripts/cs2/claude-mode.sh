#!/bin/sh
# Claude mode for Cities: Skylines II: small window, no sound.
# Steam (Flatpak) only sees ~/Jeux, so the flag lives there; the Steam launch options read it
# (see docs/modding-linux.md, "Mode Claude").
# The game applies Settings.coc's displayMode right after boot (GraphicsSettings.ApplyResolution),
# which overrides the launch window size; without the line it defaults to fullscreen anyway. The
# player's Settings.coc is set aside and run with a 640x360 window instead, then restored by "off".
# Settings changed in game while the mode is on are dropped by "off", on purpose.
set -eu

FLAG="$HOME/Jeux/cs2-claude-mode"
SINK=cs2-silence
USER_DATA="$HOME/Jeux/SteamLibrary/steamapps/compatdata/949230/pfx/drive_c/users/steamuser/AppData/LocalLow/Colossal Order/Cities Skylines II"
SETTINGS="$USER_DATA/Settings.coc"
# The only copy of the player's settings while the mode is on: durable state, not a cache.
PLAYER_SETTINGS="${XDG_STATE_HOME:-$HOME/.local/state}/cs2-dev/Settings.coc.player"

sink_module() {
  pactl list short modules | awk -v sink="sink_name=$SINK" '$2 == "module-null-sink" && index($0 " ", sink " ") { print $1 }'
}

game_running() { pgrep -f 'Cities2\.exe' >/dev/null; }

require_stopped_game() {
  if game_running; then echo "The game is running: stop it first." >&2; exit 1; fi
}

case "${1:-status}" in
  on)
    require_stopped_game
    [ -f "$SETTINGS" ] || { echo "No Settings.coc yet: launch the game once normally." >&2; exit 1; }
    mkdir -p "$(dirname "$PLAYER_SETTINGS")"
    [ -f "$PLAYER_SETTINGS" ] || cp "$SETTINGS" "$PLAYER_SETTINGS"
    sed 's/^\([[:space:]]*\)"displayMode": .*/\1"displayMode": "Window",\n\1"resolution": { "width": 640, "height": 360, "numerator": 60000, "denominator": 1000 },/' \
      "$PLAYER_SETTINGS" >"$SETTINGS"
    if ! grep -q '"displayMode": "Window"' "$SETTINGS"; then
      cp "$PLAYER_SETTINGS" "$SETTINGS"
      rm "$PLAYER_SETTINGS"
      echo "No displayMode line in Settings.coc: the game would start fullscreen, mode left off." >&2
      exit 1
    fi
    touch "$FLAG"
    [ -n "$(sink_module)" ] || pactl load-module module-null-sink "sink_name=$SINK" \
      "sink_properties=device.description=CS2-silence" >/dev/null
    echo "Claude mode on: small window, sound sent to $SINK"
    ;;
  off)
    require_stopped_game
    rm -f "$FLAG"
    if [ -f "$PLAYER_SETTINGS" ]; then
      cp "$PLAYER_SETTINGS" "$SETTINGS"
      rm "$PLAYER_SETTINGS"
      echo "Player settings restored"
    elif grep -q '"displayMode": "Window"' "$SETTINGS"; then
      echo "Warning: no set-aside player settings, Settings.coc still holds the Claude window." >&2
    fi
    module=$(sink_module)
    [ -z "$module" ] || pactl unload-module "$module"
    echo "Claude mode off: normal launch"
    ;;
  status)
    [ -f "$FLAG" ] && echo "flag: on" || echo "flag: off"
    [ -f "$PLAYER_SETTINGS" ] && echo "player settings: set aside" || echo "player settings: in place"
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
