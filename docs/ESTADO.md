# Estado del proyecto

> Este archivo es la **memoria de trabajo** del proyecto. Claude lo lee al empezar cada sesión y lo actualiza al terminar cada tarea.
> Si el supervisor quiere saber "¿dónde estamos?", la respuesta está acá.

## Ahora mismo
- **Hito actual:** H0 — Base del proyecto
- **Tarea en curso:** proyecto Unity + ensamblados + build web. Todo el código y los scripts están escritos y subidos, pero **todavía no se corrieron en Unity**.
- **Próxima tarea:** en la PC del supervisor, correr `tools/setup-project.ps1`, `tools/test.ps1` y `tools/build-web.ps1 -Serve`; corregir lo que falle; subir los archivos que genera Unity (`ProjectSettings/`, `Packages/`, `.meta`).
- **Bloqueos:** la sesión de Claude en la nube no llega a la PC (Unity está instalado ahí). Opciones: abrir Claude Code en la PC dentro de la carpeta del repo, o habilitar la carpeta del repo en Remote Control (app de escritorio → Settings → Claude Code → Remote Control). Hoy esa lista muestra otras carpetas y ninguna se puede usar desde la nube.

## Ideas y pedidos en espera (no se tocan hasta terminar el hito actual)
- _(vacío)_

## Bitácora
### 2026-12-07 (sesión 2)
- Escritos sin poder probar en Unity (Unity no está en la nube):
  - `game/Assets/Scripts/Simulation` → `Litoral.Simulation` (sin UnityEngine) con `SimulationClock` (tick fijo 30 Hz).
  - `game/Assets/Scripts/Client` → `Litoral.Client` con `SimulationRunner` (muestra los ticks en pantalla).
  - `game/Assets/Tests/EditMode` → 3 tests del reloj.
  - `game/Assets/Editor` → instalación de paquetes, configuración de URP, escena `Boot` generada por código y build Web.
  - `tools/` → `setup-project.ps1`, `test.ps1`, `build-web.ps1`, `serve-web.ps1`, `unity-common.ps1`.
- ADR 0001: estructura de ensamblados y proyecto generado por scripts.
### 2026-12-07
- Análisis estático de ROB RUN (solo arquitectura y mecánicas) → `docs/referencia/`.
- Decidido: ambientación A (ciudad ficticia inspirada en Rosario), Unity con build Web, supervisor = usuario.
- Maqueta visual aprobada ("me gusta mucho"): https://claude.ai/artifact/Pf7Fj8mJq7gNnD4c4uUpgS
- Repositorio creado con Git + LFS, `CLAUDE.md`, GDD y hitos. Subido a https://github.com/giovaglucho/litoral
