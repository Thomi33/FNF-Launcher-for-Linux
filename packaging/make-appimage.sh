#!/usr/bin/env bash
# Genera el AppImage de FNF Launcher Linux en dist/.
# Requiere: appimagetool en PATH.
#
# Uso: ./make-appimage.sh [versión]   (default: 0.1.0)
set -euo pipefail
cd "$(dirname "$0")/.."

VERSION="${1:-0.1.0}"
APPDIR="dist/AppDir"

bash packaging/publish.sh "$VERSION"

rm -rf "$APPDIR"
mkdir -p "$APPDIR/usr/bin"
cp -a "dist/publish-linux-x64/." "$APPDIR/usr/bin/"
chmod +x "$APPDIR/usr/bin/fnf-launcher"

cp packaging/fnf-launcher.desktop "$APPDIR/"
install -Dm644 packaging/icons/256.png "$APPDIR/fnf-launcher.png"

cat > "$APPDIR/AppRun" << 'RUNEOF'
#!/usr/bin/bash
HERE="$(dirname "$(readlink -f "$0")")"
exec "$HERE/usr/bin/fnf-launcher" "$@"
RUNEOF
chmod +x "$APPDIR/AppRun"

ARCH=x86_64 appimagetool "$APPDIR" "dist/fnf-launcher-linux-$VERSION-x86_64.AppImage"
echo "Listo: dist/fnf-launcher-linux-$VERSION-x86_64.AppImage"
