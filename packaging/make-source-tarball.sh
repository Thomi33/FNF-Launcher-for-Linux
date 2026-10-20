#!/usr/bin/env bash
# Genera el tarball FUENTE de un release con `git archive` sobre el tag/ref dado.
# El PKGBUILD descarga exactamente este archivo desde el release de GitHub.
#
# Uso: ./make-source-tarball.sh [ref] [versión]
#   ref     : tag o commit a empaquetar (default: HEAD)
#   versión : si se omite, se lee de src/FNF.Launcher.Avalonia/*.csproj
#
# Salida: dist/fnf-launcher-linux-v<versión>-source.tar.gz
#         (directorio raíz interno: fnf-launcher-linux-v<versión>/)
#
# Requisito: el ref debe estar COMMITEADO (git archive no ve cambios sin
# commitear). No incluye bin/obj/dist gracias a .gitignore + export-ignore.
set -euo pipefail
cd "$(dirname "$0")/.."

REF="${1:-HEAD}"
if [ "$REF" = "HEAD" ]; then
  VERSION="${2:-$(grep -oPm1 '(?<=<Version>)[^<]+' src/FNF.Launcher.Avalonia/FNF.Launcher.Avalonia.csproj)}"
else
  # Si empaquetamos un tag v, usamos ese número salvo versión explícita.
  VERSION="${2:-${REF#v}}"
fi

NAME="fnf-launcher-linux-v$VERSION"
OUT="dist/$NAME-source.tar.gz"

# Sanity checks: árbol del ref limpio respecto a artefactos de build.
if git ls-files --error-unmatch 'dist/*' >/dev/null 2>&1; then
  echo "ERROR: hay archivos de dist/ commiteados; el tarball fuente debe ser solo código." >&2
  exit 1
fi

git archive --format=tar.gz --prefix="$NAME/" -o "$OUT" "$REF"
echo "Listo: $OUT (ref: $REF)"
sha256sum "$OUT"
