# Estado del proyecto

> Este archivo es la **memoria de trabajo** del proyecto. Claude lo lee al empezar cada sesión y lo actualiza al terminar cada tarea.
> Si el supervisor quiere saber "¿dónde estamos?", la respuesta está acá.

## Ahora mismo
- **Hito actual:** H0 — Base del proyecto ✅ terminado (falta que el supervisor lo apruebe en el navegador).
- **Tarea en curso:** ninguna.
- **Próxima tarea:** cerrar H0 con el supervisor (revisar la lista de espera) y arrancar H1.1 — prueba de rendimiento con un tramo de costanera.
- **Bloqueos:** ninguno. Claude Code corre en la PC del supervisor, con Unity 6.6 (6000.6.12f1).

## Ideas y pedidos en espera (no se tocan hasta terminar el hito actual)
- _(vacío)_

## Bitácora
### 2026-12-07 (sesión 3, en la PC)
- Unity confirmado en `C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe`.
- Primera corrida de los scripts. Arreglos chicos:
  - `PackageInstaller`: `Client` chocaba con el namespace `Litoral.Client` → nombre completo `UnityEditor.PackageManager.Client`.
  - `SceneBuilder`: crear `Assets/Scenes` antes de guardar y fallar si no se guarda.
- `setup-project.ps1` OK (URP 17.6.0, Test Framework 1.8.0), tests 3/3 en verde, primera build Web OK y abierta en el navegador.
- Subidos los archivos que genera Unity (`ProjectSettings/`, `Packages/`, `.meta`, escena `Boot`, assets de URP).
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
