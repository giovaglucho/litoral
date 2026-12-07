# 0001 — Ensamblados y proyecto Unity generado por scripts

**Fecha:** 2026-12-07 · **Estado:** aceptada; la parte de build Web y `PackageInstaller` quedó reemplazada por el ADR 0003

## Contexto
El supervisor no usa el editor. La lógica de juego tiene que poder correr en el servidor (H4) y testearse sin Unity.

## Decisión
- Ensamblados: `Litoral.Simulation` (`noEngineReferences: true`), `Litoral.Client` (presentación, referencia a Simulation), `Litoral.Editor` (herramientas de editor), `Litoral.Editor.Urp` (solo compila si URP está instalado, vía `versionDefines`), `Litoral.Simulation.Tests` (EditMode).
- El proyecto se prepara por línea de comandos: Unity crea los archivos al abrir `game/` en batchmode, `PackageInstaller` instala URP y Test Framework sin fijar versión (Unity elige la de este editor), y `ProjectConfigurator` crea el pipeline URP y la escena `Boot`.
- Build Web local sin compresión y servida con `HttpListener` de PowerShell (no requiere instalar nada). Para publicar se usará Brotli.

## Consecuencias
- Nada de configuración hecha a mano: si se borra `game/Library` se regenera todo con los scripts.
- `Litoral.Editor.Urp` está separado para que el primer arranque (antes de tener URP) compile sin errores.
