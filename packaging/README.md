# Packaging — FNF Launcher Linux

Estado de los formatos objetivo (auditoría §7). **Nada se publica hasta que el
autor original del FNF Launcher autorice el port** (ver `../NOTICE.md`).

| Formato | Script / archivo | Estado |
|---|---|---|
| `.tar.gz` portable | `make-tarball.sh` | ✅ Generado y smoke-testeado (ver abajo) |
| AppImage | `make-appimage.sh` | ✅ Generado y smoke-testeado (ver abajo) |
| AUR | `PKGBUILD` | ✅ `build()`+`package()` verificados con makepkg local (tarball local); `source`/`sha256sums` apuntan al release futuro de GitHub y **deben regenerarse al publicar** |
| Flatpak | `flatpak/io.github.thomi33.FnfLauncher.yml` | ⏳ Esqueleto experimental **sin probar**; faltan versión+hash del SDK de .NET y decisión de app-id; sujeto a revisión de política de Flathub (ejecuta engines descargados dentro del sandbox) |

## Uso

```zsh
cd packaging
./publish.sh            # publish self-contained común (dist/publish-linux-x64)
./make-tarball.sh       # dist/fnf-launcher-linux-<ver>-linux-x64.tar.gz
./make-appimage.sh      # dist/fnf-launcher-linux-<ver>-x86_64.AppImage (requiere appimagetool)
makepkg -f              # probar el PKGBUILD (requiere dotnet-sdk)
```

## Notas de compatibilidad

- **glibc**: los artefactos de `dist/` se construyen en tu Arch (glibc muy nueva).
  Para distribución a otras distros conviene generarlos en CI sobre una base
  antigua (p. ej. contenedor Ubuntu 22.04) — ver auditoría §7.2.
- **AppImage** requiere FUSE2 en runtime (`fuse2` en Arch) o ejecutarse con
  `--appimage-extract-and-run`.
- **PKGBUILD** es *framework-dependent*: usa `dotnet-runtime` de `[extra]`
  (convención Arch), no incrusta el runtime.
- Los datos del usuario siempre viven en XDG (`~/.local/share/fnf-launcher/`),
  independientemente del formato de instalación.
