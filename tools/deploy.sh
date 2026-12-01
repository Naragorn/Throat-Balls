#!/usr/bin/env bash
# Builds Throat Balls (Release) and copies ThroatBalls.dll + .pdb + manifest.json (+ Sounds/README.txt, Sounds/throat-choke.wav) into BOTH game installs: the Linux
# Steam copy and the Windows Steam copy (Vortex manages that Mods folder; the mod lies next to the others).
# Refuses uncommitted src changes, then checks that all copies have the same md5. Template: AchillesBAS tools/deploy.sh.
# Linux only (the Linux install is not reachable from Windows).
#   tools/deploy.sh
set -euo pipefail
ROOT=$(cd "$(dirname "$0")/.." && pwd)
LINUX_MODS="${THROATBALLS_LINUX_MODS:-$HOME/.local/share/Steam/steamapps/common/Blade & Sorcery/BladeAndSorcery_Data/StreamingAssets/Mods}"
WINDOWS_MODS="${THROATBALLS_WINDOWS_MODS:-/run/media/nadi/Programs/Steam/steamapps/common/Blade & Sorcery/BladeAndSorcery_Data/StreamingAssets/Mods}"
cd "$ROOT"
if [ -n "$(git status --porcelain -- src)" ]; then
  echo "deploy: src has uncommitted changes; commit first" >&2
  exit 1
fi
export DOTNET_ROOT=${DOTNET_ROOT:-$HOME/.dotnet}
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build src/ThroatBalls/ThroatBalls.csproj -c Release -nologo -v q
DIST=dist/ThroatBalls
for mods in "$LINUX_MODS" "$WINDOWS_MODS"; do
  if [ ! -d "$mods" ]; then
    echo "deploy: Mods folder not found: $mods" >&2
    exit 1
  fi
  mkdir -p "$mods/ThroatBalls"
  # The PDB with the DLL: the game loads both when a PDB lies there (ModManager.TryLoadAssembly), so a PDB left by
  # another deploy (DeployToGame on Windows) would give the wrong line numbers in stack traces.
  cp "$DIST/ThroatBalls.dll" "$DIST/ThroatBalls.pdb" "$DIST/manifest.json" "$mods/ThroatBalls/"
  # Only the mod's own files in Sounds/ (the README, the shipped choke and the two groin sounds): the player's other WAV files stay as they are.
  mkdir -p "$mods/ThroatBalls/Sounds"
  cp "$DIST/Sounds/README.txt" "$DIST/Sounds/throat-choke.wav" "$DIST/Sounds/groin-ooh.wav" "$DIST/Sounds/groin-owww.wav" "$mods/ThroatBalls/Sounds/"
done
want=$(md5sum "$DIST/ThroatBalls.dll" | cut -d' ' -f1)
pdb=$(md5sum "$DIST/ThroatBalls.pdb" | cut -d' ' -f1)
choke=$(md5sum "$DIST/Sounds/throat-choke.wav" | cut -d' ' -f1)
for mods in "$LINUX_MODS" "$WINDOWS_MODS"; do
  got=$(md5sum "$mods/ThroatBalls/ThroatBalls.dll" | cut -d' ' -f1)
  [ "$got" = "$want" ] || { echo "deploy: md5 mismatch in $mods" >&2; exit 1; }
  got=$(md5sum "$mods/ThroatBalls/ThroatBalls.pdb" | cut -d' ' -f1)
  [ "$got" = "$pdb" ] || { echo "deploy: md5 mismatch of ThroatBalls.pdb in $mods" >&2; exit 1; }
  got=$(md5sum "$mods/ThroatBalls/Sounds/throat-choke.wav" | cut -d' ' -f1)
  [ "$got" = "$choke" ] || { echo "deploy: md5 mismatch of throat-choke.wav in $mods" >&2; exit 1; }
  for f in groin-ooh.wav groin-owww.wav; do
    [ "$(md5sum "$mods/ThroatBalls/Sounds/$f" | cut -d' ' -f1)" = "$(md5sum "$DIST/Sounds/$f" | cut -d' ' -f1)" ] || { echo "deploy: md5 mismatch of $f in $mods" >&2; exit 1; }
  done
done
echo "deployed $(git rev-parse --short HEAD) (ThroatBalls.dll md5 $want) to Linux and Windows"
