# FNF Launcher Linux

Port nativo a Linux (Arch primero) de [FNF Launcher](https://github.com/itsoutchy-projects/FNF-Launcher)
de itsoutchy: gestor de instancias y descargador de engines de *Friday Night Funkin'*
— **sin Wine**, ejecutando los builds Linux nativos de cada engine.

> **Estado: autorizado para publicarse.** El autor original otorgó permiso
> explícito para este port y para reutilizar su artwork
> ([issue #11, comentario del 20/10/2026](https://github.com/itsoutchy-projects/FNF-Launcher/issues/11#issuecomment-6294814322)).
> El código propio está bajo MIT; el artwork reutilizado del original se
> distribuye bajo **MPL-2.0** con sus avisos (ver `NOTICE.md`).
> El proyecto original ahora se licencia bajo **MPL-2.0**; este port no
> incluye archivos fuente de él, por eso mantiene licencia MIT propia.

## Qué hace

- **Instancias**: crea, lista, renombra, duplica y elimina instancias en
  `~/.local/share/fnf-launcher/instances/` (o la carpeta que configures).
- **Descarga de engines**: toma la última release de GitHub de cada engine y
  elige el asset **Linux por coincidencia de nombre** (`PsychEngine-Linux.zip`,
  `Linux-x64`, etc.) — no por índices frágiles. Verifica el **sha256** del
  asset cuando GitHub lo publica (`digest`).
- **Extracción in-process** de `.zip` / `.7z` / `.rar` con SharpCompress,
  con protección contra *zip-slip*. No se ejecuta `7za` externo.
- **Lanzamiento nativo**: detecta el binario ELF del engine (busca la
  cabecera `\x7fELF`, aplica el bit de ejecución) y lo ejecuta con el
  working directory correcto.
- **Mods**: instala `.fnf`/`.zip`/`.7z`/`.rar` en la carpeta `mods/` del engine.
- **Idiomas**: **español e inglés** — Ajustes → Idioma (Sistema / Español / English);
  incluye los mensajes de error del núcleo, no solo la interfaz.
- **Engines custom**: archivos `key=value` en `~/.config/fnf-launcher/engines/`
  (compatible con el formato original + campo nuevo `assetPattern`, más robusto
  que `platformNum`).
- Engines sin descarga posible (Kade, FPS Plus, Denpa, y el juego base Funkin
  cuya release no trae assets) aparecen deshabilitados con explicación.

## Arquitectura

```
src/FNF.Launcher.Core        → lógica pura (net10.0, sin UI, testeable)
  Models/      EngineDefinition, BuiltInEngines, InstanceMeta, GameInstance…
  Services/    GitHubReleaseService, DownloadService, ExtractionService,
               ExecutableResolver, InstanceService, EngineLauncher, Settings…
  Util/        XdgPathProvider, InstanceName (validación), HashUtil
src/FNF.Launcher.Avalonia    → UI (Avalonia 12, FluentTheme, claro/oscuro)
tests/FNF.Launcher.Core.Tests → xUnit
```

## Comandos

```zsh
dotnet build                       # compilar todo
dotnet test                        # correr los tests del Core
dotnet run --project src/FNF.Launcher.Avalonia   # lanzar la UI
```

## Rutas (XDG)

| Qué | Dónde |
|---|---|
| Configuración | `~/.config/fnf-launcher/settings.json` |
| Instancias | `~/.local/share/fnf-launcher/instances/` |
| Engines custom | `~/.config/fnf-launcher/engines/` |
| Caché de descargas | `~/.cache/fnf-launcher/` |

## Formato `meta` de instancias

Se escribe `meta.json` (nuevo) **y** `meta` (formato original
`exepath=Instances/<nombre>/<ruta>`, para compatibilidad si copias la
instancia de vuelta a la versión Windows). Al listar, se leen ambos y las
instancías legacy se migran automáticamente.

## Roadmap

- [x] Núcleo: instancias, descarga, extracción, lanzamiento
- [x] UI Avalonia (lista, nueva instancia, progreso, ajustes, about)
- [x] Tests xUnit del Core
- [x] Empaquetado: `.tar.gz`, AUR (`PKGBUILD`), AppImage, Flatpak experimental
- [ ] Publicación (autorizada por el autor original el 20/10/2026; ver `NOTICE.md`)

## English (summary)

**FNF Launcher Linux** is a native Linux port (no Wine) of itsoutchy's
[FNF Launcher](https://github.com/itsoutchy-projects/FNF-Launcher): it manages
Friday Night Funkin' engine instances and downloads the **Linux builds** of
each engine straight from GitHub — with sha256 verification, safe extraction
and no fragile asset indices. Built with C#/.NET 10 + Avalonia. The UI and all
core messages are available in **Spanish and English** (Settings → Language).

The original author granted explicit permission for this port and for
reusing the artwork ([issue #11, Oct 20, 2026
comment](https://github.com/itsoutchy-projects/FNF-Launcher/issues/11#issuecomment-6294814322)).
The original project is now licensed under **MPL-2.0**; this port contains no
source files from it, so its own code stays under the MIT license, while the
reused artwork is distributed under MPL-2.0 with the required notices (see
`NOTICE.md`).
