#!/usr/bin/env bash
# Publica FNF Launcher Linux self-contained (linux-x64) en dist/publish-linux-x64/.
# Base común de make-tarball.sh y make-appimage.sh.
#
# Uso: ./publish.sh [versión]   (default: 0.1.0)
set -euo pipefail
cd "$(dirname "$0")/.."

VERSION="${1:-0.1.0}"
OUTDIR="dist/publish-linux-x64"

rm -rf "$OUTDIR"
dotnet publish src/FNF.Launcher.Avalonia/FNF.Launcher.Avalonia.csproj \
    -c Release -r linux-x64 --self-contained true \
    -p:Version="$VERSION" -p:PublishSingleFile=false \
    -o "$OUTDIR"

echo "Publish self-contained listo: $OUTDIR ($(du -sh "$OUTDIR" | cut -f1))"
