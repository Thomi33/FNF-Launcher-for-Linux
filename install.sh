#!/usr/bin/env bash
# Instala FNF Launcher Linux y lo que necesitan los engines para mostrar videos.
# Installs FNF Launcher Linux plus what the engines need to play videos.
#
#   1) Códecs de VLC con el gestor de paquetes de la distro (pide sudo).
#   2) Último release del launcher en ~/.local (sin sudo, verifica el sha256).
#
# Uso / usage: bash install.sh
# No ejecutar con sudo / do not run with sudo.
set -euo pipefail

REPO="Thomi33/FNF-Launcher-for-Linux"
RELEASE="https://github.com/$REPO/releases/latest/download"
APP_DIR="$HOME/.local/opt/fnf-launcher-linux"
BIN="$HOME/.local/bin/fnf-launcher"
DATA="${XDG_DATA_HOME:-$HOME/.local/share}"

# say "español" "english"
say() { case "${LC_ALL:-${LC_MESSAGES:-${LANG:-}}}" in es*) echo "$1" ;; *) echo "$2" ;; esac; }
die() { say "ERROR: $1" "ERROR: $2" >&2; exit 1; }

[ "$(id -u)" -ne 0 ] || die "no lo ejecutes como root; el script pide sudo cuando hace falta." \
                            "do not run as root; the script asks for sudo when needed."
[ "$(uname -m)" = x86_64 ] || die "solo hay builds para x86_64." "only x86_64 builds exist."
for cmd in curl tar sha256sum; do
  command -v "$cmd" >/dev/null || die "falta '$cmd'." "'$cmd' is missing."
done

# --- 1) Códecs -------------------------------------------------------------
# V-Slice y otros engines usan el libVLC del sistema. Sin el plugin de FFmpeg
# H.264 no se decodifica y el resto sale transparente: los videos de los mods
# quedan en negro sin ningún mensaje de error.
has_codecs() {
  local d
  for d in /usr/lib /usr/lib64 /usr/lib/x86_64-linux-gnu; do
    [ -n "$(find "$d/vlc/plugins/" -name libavcodec_plugin.so -print -quit 2>/dev/null)" ] &&
      [ -n "$(find "$d/vlc/plugins/" -name libswscale_plugin.so -print -quit 2>/dev/null)" ] && return 0
  done
  return 1
}

say "==> Códecs de video (VLC + FFmpeg)" "==> Video codecs (VLC + FFmpeg)"
if command -v pacman >/dev/null; then
  # Instalado "a propósito" (explicit): si queda como dependencia suelta, una
  # limpieza de huérfanos se lo lleva y los videos vuelven a salir en negro.
  if ! pacman -Qe vlc-plugin-ffmpeg >/dev/null 2>&1; then
    sudo pacman -S --needed vlc-plugin-ffmpeg
    sudo pacman -D --asexplicit vlc-plugin-ffmpeg
  fi
elif has_codecs; then
  :
elif command -v apt-get >/dev/null; then
  sudo apt-get update
  sudo apt-get install libvlc5 vlc-plugin-base
elif command -v dnf >/dev/null; then
  sudo dnf install vlc-libs vlc-plugins-base vlc-plugin-ffmpeg
fi

# --- 2) Launcher -----------------------------------------------------------
say "==> Descargando el último release" "==> Downloading the latest release"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
curl -fsSL -o "$tmp/SHA256SUMS" "$RELEASE/SHA256SUMS"
tarball="$(awk '$2 ~ /^fnf-launcher-linux-[0-9.]+-linux-x64\.tar\.gz$/ {print $2; exit}' "$tmp/SHA256SUMS")"
[ -n "$tarball" ] || die "el release no trae el .tar.gz esperado." "the release lacks the expected .tar.gz."
curl -fL --progress-bar -o "$tmp/$tarball" "$RELEASE/$tarball"
(cd "$tmp" && grep -F "  $tarball" SHA256SUMS | sha256sum -c --quiet -) ||
  die "el sha256 no coincide; no se instaló el launcher." "sha256 mismatch; launcher not installed."

# APP_DIR solo contiene el programa; las instancias viven en $DATA/fnf-launcher.
tar -xzf "$tmp/$tarball" -C "$tmp"
src="$tmp/${tarball%.tar.gz}"
[ -x "$src/fnf-launcher" ] || die "el paquete no trae el ejecutable." "the package lacks the executable."
mkdir -p "$(dirname "$APP_DIR")" "$(dirname "$BIN")" "$DATA/applications" "$DATA/icons/hicolor/256x256/apps"
rm -rf "$APP_DIR"
mv "$src" "$APP_DIR"
ln -sfn "$APP_DIR/fnf-launcher" "$BIN"
cp "$APP_DIR/fnf-launcher.png" "$DATA/icons/hicolor/256x256/apps/"
sed "s|^Exec=.*|Exec=\"$BIN\"|" "$APP_DIR/fnf-launcher.desktop" > "$DATA/applications/fnf-launcher.desktop"

say "==> Listo: buscá «FNF Launcher» en el menú o ejecutá $BIN" \
    "==> Done: open \"FNF Launcher\" from your menu or run $BIN"

if ! has_codecs; then
  say "AVISO: no encontré los plugins avcodec y swscale de VLC 3. El launcher quedó instalado, pero los videos de los mods pueden verse en negro. Instalá VLC con su plugin de FFmpeg desde tu distro." \
      "WARNING: VLC 3 avcodec and swscale plugins not found. The launcher is installed, but mod videos may be black. Install VLC with its FFmpeg plugin from your distro." >&2
  exit 2
fi
