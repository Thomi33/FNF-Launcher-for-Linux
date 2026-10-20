# NOTICE — FNF Launcher Linux

## Relación con el proyecto original

Este proyecto es un **port nativo a Linux** de *FNF Launcher*, creado
originalmente por **itsoutchy-projects**
(https://github.com/itsoutchy-projects/FNF-Launcher).

- El código de este repositorio es una **re-implementación independiente**
  escrita para Linux (C#/.NET + Avalonia). **No se copian archivos fuente**
  del proyecto original: no hay archivos Cubiertos por la MPL-2.0 del
  original en este código.
- Créditos (conservando el espíritu del bloque de créditos de `Form1.cs`
  del launcher original):
  - FNF Launcher creado por **itsoutchy**.
  - Los engines pertenecen a sus respectivos autores:
    - Friday Night Funkin' (juego base) — Funkin' Crew
    - Psych Engine — ShadowMario
    - Kade Engine — KadeDev
    - Codename Engine — CodenameCrew
    - Leather Engine — Leather128
    - JS Engine — JordanSantiagoYT
    - FPS Plus — ThatRozebudDude
    - Doido Engine — DoidoTeam
    - Denpa Engine — UmbratheUmbreon

## Licencia del proyecto original

El repositorio original distribuye su código bajo
**Mozilla Public License 2.0 (MPL-2.0)** — archivo `LICENSE.txt` en la rama
`master` (copia fiel incluida en este repositorio como
`packaging/MPL-2.0-LICENSE.txt`; sha256
`3f3d9e0024b1921b067d6f7f88deb4a60cbe7a78e76c64e3f1d7fc3b779b9d04`,
verificada contra `master` el 20/10/2026).

Implicaciones para este port:

- La MPL-2.0 es copyleft **a nivel de archivo**: alcanza a los archivos del
  proyecto original y a sus modificaciones, no a obras independientes.
  Este port no incluye archivos del original, por eso su código propio
  puede (y está) bajo **MIT** (ver `LICENSE`).
- El **artwork reutilizado** (ver sección siguiente) sí proviene del
  repositorio original y se distribuye bajo los términos de la **MPL-2.0**,
  con las obligaciones de aviso y de documentación de modificaciones que
  esa licencia exige.

## Autorización del autor original (evidencia)

El 20/10/2026 el autor del launcher original respondió en el issue de
licenciamiento abierta el 12/10/2026
(https://github.com/itsoutchy-projects/FNF-Launcher/issues/11):

> Autorización explícita (comentario de `itsoutchy-projects`, OWNER,
> 20/10/2026 15:41 UTC):
> https://github.com/itsoutchy-projects/FNF-Launcher/issues/11#issuecomment-6294814322
>
> - *"I'm perfectly happy for you to make a linux port of this."*
>   (Autoriza crear el port a Linux.)
> - *"Also, you are allowed to reuse my artwork."*
>   (Autoriza reutilizar su artwork.)
> - *"the FNFLauncherInit.csproj file was a test thing"* (confirma que
>   ese proyecto era un experimento abandonado) y *"about the download
>   entries - I unfortunately just haven't had the time to keep them in
>   sync with their respective engines"* (confirma que las entradas de
>   descarga del original no están sincronizadas con los engines).

Este permiso del titular **no modifica ni sustituye** los términos de la
MPL-2.0 (ni de ninguna otra licencia aplicable, incluidas las de terceros):
solo elimina la objeción del titular respecto a crear el port y reutilizar
el artwork. Las condiciones de distribución de los recursos reutilizados
siguen rigiéndose por su licencia.

## Artwork

Fuente autorizada: `Images/icon.png` del repositorio original (rama
`master`, 768×768, 8-bit RGBA), sha256
`bd5b959c8b4fec0a1486a2c581128903b12c07bd1cf576e2fef7f23306c40548`
(conservado sin modificaciones como `packaging/icons/icon-original-768.png`).

| Archivo en este repo | Naturaleza | Detalle |
|---|---|---|
| `src/FNF.Launcher.Avalonia/Assets/app-icon.png` | **Copia literal** (sin modificar) | Ícono de la ventana/app. |
| `packaging/icons/icon-original-768.png` | **Copia literal** (sin modificar) | Copia de procedencia del original. |
| `packaging/icons/256.png`, `128.png`, `64.png`, `48.png` | **Modificado** (derivado) | Remuestreo plano a tamaños estándar de `hicolor` con ImageMagick (`-resize`, sin recortes ni retoques). Distribuidos bajo MPL-2.0 junto con el texto de la licencia y el original sin modificar, conforme a MPL-2.0 §3.2 y §4. |

El proceso de generación está documentado y automatizado en
`packaging/regenerate-icons.sh`, que verifica el sha256 del original antes
de regenerar. Las dimensiones 48–256 px se derivan únicamente porque los
temas de iconos de escritorio esperan esos tamaños; el original 768×768
viaja sin modificar para preservar la forma preferida para modificaciones.

## Dependencias de terceros

- **SharpCompress** (MIT) — https://github.com/adamhathcock/sharpcompress
- **Avalonia** (MIT) — https://github.com/AvaloniaUI/Avalonia
- **.NET** (MIT) — https://github.com/dotnet/runtime

Los engines descargados y ejecutados por este launcher **no se redistribuyen
aquí**: se obtienen siempre de las releases oficiales de cada autor, que
conservan toda su propiedad y licenciamiento.

## Estado de publicación

La autorización del titular ya fue otorgada (ver arriba). Este repositorio
puede publicarse cumpliendo, además, las obligaciones descritas en este
archivo para los recursos MPL-2.0 reutilizados.
