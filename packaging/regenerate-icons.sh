#!/usr/bin/env bash
# Regenera packaging/icons/*.png a partir del artwork ORIGINAL de FNF Launcher.
# =========================================================================
#
# Origen (MPL-2.0, autorización explícita del autor):
#   https://github.com/itsoutchy-projects/FNF-Launcher → Images/icon.png
#   Rama master, 768x768 RGBA (8-bit), sha256:
#   bd5b959c8b4fec0a1486a2c581128903b12c07bd1cf576e2fef7f23306c40548
#
# Uso: ./regenerate-icons.sh /ruta/a/Images/icon.png
#      (sin argumento usa packaging/icons/icon-original-768.png)
#
# Notas de licencia (ver NOTICE.md):
#   - icon-original-768.png y src/FNF.Launcher.Avalonia/Assets/app-icon.png
#     son COPIAS LITERALES del archivo original (sin modificar).
#   - 256/128/64/48.png son archivos MODIFICADOS (remuestreo con ImageMagick,
#     sin redibujar ni alterar el diseño). MPL-2.0 §3.2/§4: se distribuyen
#     indicando su derivación, junto con el texto de la licencia
#     (packaging/MPL-2.0-LICENSE.txt) y el original sin modificar.
set -euo pipefail
cd "$(dirname "$0")"

SRC="${1:-icons/icon-original-768.png}"
command -v magick >/dev/null || { echo "ERROR: se requiere ImageMagick (magick)." >&2; exit 1; }

# Verificación de procedencia: el original debe coincidir con el hash publicado.
EXPECTED="bd5b959c8b4fec0a1486a2c581128903b12c07bd1cf576e2fef7f23306c40548"
ACTUAL="$(sha256sum "$SRC" | cut -d' ' -f1)"
if [ "$ACTUAL" != "$EXPECTED" ]; then
  echo "ERROR: $SRC no coincide con el artwork original verificado ($ACTUAL)." >&2
  exit 1
fi

# Copia de procedencia (literal, nunca modificada).
cp -f "$SRC" icons/icon-original-768.png

# Tamaños estándar de hicolor. Remuestreo plano, sin recorte ni color nuevo.
for size in 256 128 64 48; do
  magick icons/icon-original-768.png -resize "${size}x${size}!" -strip \
    -define png:color-type=6 "icons/${size}.png"
done

# El ícono de la app (Avalonia) también es una copia literal del original.
APP_ASSET="../src/FNF.Launcher.Avalonia/Assets/app-icon.png"
if [ -d "$(dirname "$APP_ASSET")" ]; then
  cp -f icons/icon-original-768.png "$APP_ASSET"
fi

echo "Iconos regenerados desde $SRC (sha256 verificado)."
sha256sum icons/icon-original-768.png icons/256.png icons/128.png icons/64.png icons/48.png
