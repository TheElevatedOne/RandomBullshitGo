#!/usr/bin/env bash
# Scripted in-game test (singleplayer, host side).
#
# Builds the plugin and the test driver, assembles a throwaway BepInEx profile in tests/.profile-<mode> (BepInEx
# core, the patchers and R2API copied from SOURCE_PROFILE, plus this mod and the driver), launches the game through
# Steam with that profile, waits for the driver to finish and prints the results. Screenshots end up in
# tests/.profile-<mode>/BepInEx/rbgtest/.
#
# Modes:
#   full     with Quality, LookingGlass, RiskOfOptions and ProperSave (default)
#   minimal  only the hard dependencies
#
# The game window opens on your screen; don't click in it while the test runs (about 3-5 minutes).
# The test plays one short run on your real save.
#
# Launchers (LAUNCHER=...):
#   steam   through Steam, with the game's own Proton setting (default)
#   proton  straight through a Proton build (PROTON=..., default: the newest in compatibilitytools.d) with a
#           throwaway Wine prefix in tests/.compatdata. Use it when Steam's Proton setting for the game is broken.
#           Steam still has to be running. The game window opens silently on workspace 1 under Hyprland.
#
# Usage: tests/run_ingame_test.sh [full|minimal] [SOURCE_PROFILE]
set -euo pipefail

cd "$(dirname "$0")/.."
ROOT=$(pwd)
MODE=${1:-full}
SOURCE_PROFILE=${2:-"$HOME/.config/r2modmanPlus-local/RiskOfRain2/profiles/Hallowed Ready"}
SRC="$SOURCE_PROFILE/BepInEx"
DEST="$ROOT/tests/.profile-$MODE/BepInEx"
TIMEOUT=${TIMEOUT:-1200}

die() { echo "run_ingame_test.sh: $*" >&2; exit 1; }

[[ $MODE == full || $MODE == minimal ]] || die "unknown mode '$MODE' (full or minimal)"
[[ -d "$SRC/core" ]] || die "no BepInEx in '$SOURCE_PROFILE'"
pgrep -f '[R]isk of Rain 2.exe' >/dev/null && die "the game is already running; close it first"

dotnet build -c Release -p:ProfileDir="$SOURCE_PROFILE" >/dev/null
dotnet build tests/TestDriver -c Release -p:ProfileDir="$SOURCE_PROFILE" >/dev/null

copy_plugin() { [[ -d "$SRC/plugins/$1" ]] || die "'$1' is missing from the source profile"; cp -r "$SRC/plugins/$1" "$DEST/plugins/"; }
copy_patcher() { [[ -d "$SRC/patchers/$1" ]] && cp -r "$SRC/patchers/$1" "$DEST/patchers/"; return 0; }

rm -rf "$DEST"
mkdir -p "$DEST/config" "$DEST/patchers" "$DEST/plugins/ELEVATED-RandomBullshitGo" "$DEST/plugins/RandomBullshitGoTestDriver"
cp -r "$SRC/core" "$DEST/"
cp "$SRC/config/BepInEx.cfg" "$DEST/config/"
for p in RiskofThunder-HookGenPatcher RiskofThunder-FixPluginTypesSerialization RiskofThunder-R2API_DamageType RiskofThunder-R2API_ProcType RiskofThunder-R2API_Skins; do
  copy_patcher "$p"
done
copy_plugin RiskofThunder-RoR2BepInExPack
copy_plugin MMHOOK
copy_plugin RiskofThunder-FixPluginTypesSerialization
for d in "$SRC/plugins"/RiskofThunder-R2API_*; do cp -r "$d" "$DEST/plugins/"; done
# Optional: skip the intro to save time.
[[ -d "$SRC/plugins/ELEVATED-RemoveIntroCinematic" ]] && cp -r "$SRC/plugins/ELEVATED-RemoveIntroCinematic" "$DEST/plugins/"

if [[ $MODE == full ]]; then
  copy_patcher Goorakh-Quality
  for p in Goorakh-Quality score-MiscFixes Smooth_Salad-ShaderSwapper DropPod-LookingGlass Rune580-Risk_Of_Options KingEnderBrine-ProperSave; do
    copy_plugin "$p"
  done
fi

cp bin/Release/RandomBullshitGo.dll icon.png "$DEST/plugins/ELEVATED-RandomBullshitGo/"
cp tests/TestDriver/bin/Release/RandomBullshitGo.TestDriver.dll "$DEST/plugins/RandomBullshitGoTestDriver/"

LOG="$DEST/LogOutput.log"
PRELOADER="Z:$DEST/core/BepInEx.Preloader.dll"
echo "Launching Risk of Rain 2 with the $MODE test profile (${LAUNCHER:-steam})..."
if [[ ${LAUNCHER:-steam} == proton ]]; then
  STEAM_DIR="$HOME/.local/share/Steam"
  PROTON=${PROTON:-$(ls -d "$STEAM_DIR"/compatibilitytools.d/*/proton 2>/dev/null | sort -V | tail -1)}
  [[ -x $PROTON ]] || die "no Proton found; set PROTON=/path/to/proton"
  GAME="$STEAM_DIR/steamapps/common/Risk of Rain 2/Risk of Rain 2.exe"
  mkdir -p "$ROOT/tests/.compatdata"
  LAUNCH="$ROOT/tests/.compatdata/launch.sh"
  cat > "$LAUNCH" <<SH
#!/usr/bin/env bash
export STEAM_COMPAT_CLIENT_INSTALL_PATH="$STEAM_DIR" STEAM_COMPAT_DATA_PATH="$ROOT/tests/.compatdata"
export SteamAppId=632360 SteamGameId=632360 WINEDLLOVERRIDES="winhttp=n,b"
exec "$PROTON" waitforexitandrun "$GAME" --doorstop-enabled true --doorstop-target-assembly "$PRELOADER" >"$ROOT/tests/.compatdata/proton.log" 2>&1
SH
  chmod +x "$LAUNCH"
  if command -v hyprctl >/dev/null && [[ -n ${HYPRLAND_INSTANCE_SIGNATURE:-} ]]; then
    hyprctl dispatch "hl.dsp.exec_cmd(\"$LAUNCH\", { workspace = \"1 silent\" })" >/dev/null
  else
    "$LAUNCH" &
  fi
else
  steam -applaunch 632360 --doorstop-enabled true --doorstop-target-assembly "$PRELOADER" >/dev/null 2>&1 &
fi

# Wait for the game to start, then for the driver to finish (it quits the game) or the timeout.
for _ in $(seq 1 120); do pgrep -f '[R]isk of Rain 2.exe' >/dev/null && break; sleep 2; done
start=$SECONDS
until { [[ -f "$LOG" ]] && grep -q 'DONE passed' "$LOG"; } || ! pgrep -f '[R]isk of Rain 2.exe' >/dev/null; do
  (( SECONDS - start > TIMEOUT )) && die "timed out after ${TIMEOUT}s; see $LOG"
  sleep 3
done
# Give the game a moment to quit.
for _ in $(seq 1 20); do pgrep -f '[R]isk of Rain 2.exe' >/dev/null || break; sleep 1; done

echo
cat "$DEST/rbgtest/results.txt" 2>/dev/null || die "no results; see $LOG"
echo "Screenshots: $DEST/rbgtest/"
grep -q 'failed=0' "$LOG"
