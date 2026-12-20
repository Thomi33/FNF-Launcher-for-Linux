# Packaging — FNF Launcher Linux

Estado de los formatos objetivo (auditorías §7). El autor original del FNF
Launcher **autorizó el port y la reutilización del artwork** el 20/10/2026
(ver `../NOTICE.md`): los recursos MPL-2.0 reutilizados viajan con sus avisos
en todos los formatos.

| Formato | Script / archivo | Estado |
|---|---|---|
| `.tar.gz` portable | `make-tarball.sh` | ✅ Generado e inspeccionado (incluye MIT + MPL-2.0 + NOTICE) |
| AppImage | `make-appimage.sh` | ✅ Generado e inspeccionado (licencias en `usr/share/doc/`); prueba en escritorio pendiente |
| AUR | `PKGBUILD` | ✅ `build()`+`package()` verificados con makepkg local (tarball local); `source`/`sha256sums` apuntan al release v0.1.1 de GitHub; **regenerarlos en cada versión** (`updpkgsums`) |
| Tarball fuente | `make-source-tarball.sh` | ✅ Genera el tarball del release con `git archive` (ref commiteado) |
| Flatpak | `flatpak/io.github.thomi33.FnfLauncher.yml` | ⚠️ Compila y abre (flatpak-builder 1.4.12, runtime 26.08). **Sin libVLC en el sandbox**: V-Slice no arranca y los videos de mods no se ven. Para Flathub falta además generar las fuentes NuGet (hoy compila con red). `url`/`sha256` apuntan al release v0.1.1 |

## Uso

```zsh
cd packaging
./publish.sh                  # publish self-contained común (dist/publish-linux-x64)
./make-tarball.sh             # dist/fnf-launcher-linux-<ver>-linux-x64.tar.gz
./make-appimage.sh            # dist/fnf-launcher-linux-<ver>-x86_64.AppImage (requiere appimagetool)
./make-source-tarball.sh v0.1.1   # dist/fnf-launcher-linux-v0.1.1-source.tar.gz (git archive)
./regenerate-icons.sh         # regenera icons/ desde el artwork original (verifica sha256)
makepkg -f                    # probar el PKGBUILD (requiere dotnet-sdk)
```

## Versionado

La versión vive en `src/FNF.Launcher.Avalonia/FNF.Launcher.Avalonia.csproj`
(`<Version>`); los scripts la toman como default y el PKGBUILD la fija con
`-p:Version="$pkgver"` al construir.

## Notas de compatibilidad

- **glibc**: los artefactos de `dist/` se construyen en tu Arch (glibc muy nueva).
  Para distribución a otras distros conviene generarlos en CI sobre una base
  antigua (p. ej. contenedor Ubuntu 22.04) — ver auditoría §7.2.
- **AppImage** requiere FUSE2 en runtime (`fuse2` en Arch) o ejecutarse con
  `--appimage-extract-and-run`.
- **PKGBUILD** es *framework-dependent*: usa `dotnet-runtime` de `[extra]`
  (convención Arch), no incrusta el runtime.
- **Licencias en los paquetes**: MIT (código propio), MPL-2.0 (artwork
  reutilizado del original, texto fiel en `MPL-2.0-LICENSE.txt`) y `NOTICE.md`
  (atribución y trazabilidad de archivos modificados). Ver `../NOTICE.md`.
- Los datos del usuario siempre viven en XDG (`~/.local/share/fnf-launcher/`),
  independientemente del formato de instalación.
