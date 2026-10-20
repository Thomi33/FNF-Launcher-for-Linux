#!/usr/bin/env bash
# Genera el .tar.gz portable de FNF Launcher Linux en dist/.
#
# Uso: ./make-tarball.sh [versión]   (default: 0.1.1)
set -euo pipefail
cd "$(dirname "$0")/.."

VERSION="${1:-0.1.1}"
NAME="fnf-launcher-linux-$VERSION-linux-x64"
STAGE="dist/$NAME"

bash packaging/publish.sh "$VERSION"

rm -rf "$STAGE"
mkdir -p "$STAGE"
cp -a "dist/publish-linux-x64/." "$STAGE/"
chmod +x "$STAGE/fnf-launcher"

# Documentación y artefactos de escritorio para instalación manual.
cp README.md LICENSE NOTICE.md "$STAGE/"
cp packaging/MPL-2.0-LICENSE.txt "$STAGE/MPL-2.0-LICENSE.txt"
cp packaging/fnf-launcher.desktop "$STAGE/"
install -Dm644 packaging/icons/256.png "$STAGE/fnf-launcher.png"

tar -czf "dist/$NAME.tar.gz" -C dist "$NAME"
echo "Listo: dist/$NAME.tar.gz"
sha256sum "dist/$NAME.tar.gz"
