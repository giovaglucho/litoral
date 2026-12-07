# 0003 — Escritorio (Windows) primero; navegador al final

**Fecha:** 2026-12-07 · **Estado:** aceptada (reemplaza la parte de build Web del ADR 0001)

## Contexto
En la sesión 6 el supervisor aprobó el GDD 2.0: arte semirrealista, ciudad grande, multijugador con jugadores IA indistinguibles. En el navegador eso choca con límites de memoria, de rendimiento y de red (sin UDP). Se decidió desarrollar para escritorio y dejar el port a navegador como última tarea del juego.

## Decisión
- Plataforma: **Windows 64 bits**, Unity 6 (6000.6.12f1), URP, backend Mono mientras se desarrolla (IL2CPP se evalúa al publicar).
- Proyecto **nuevo desde cero**: `ProjectSettings/` y `Packages/` se generan con `tools/setup-project.ps1` a partir de un `manifest.json` mínimo (URP, Test Framework, uGUI y los módulos necesarios, sin paquetes de plantilla).
- Todo el código propio vive en `game/Assets/Litoral/` (`Simulation`, `Client`, `Editor`, `Tests`, `Data`, `Scenes`, `Settings`). Los ensamblados son los del ADR 0001.
- Se reutilizan el reloj de simulación y el motor de movimiento con sus 13 tests, y los valores de movimiento a pie. La etapa web completa (costanera, muñeco, cámara al hombro, build web, GitHub Pages, red de casa) queda archivada en la etiqueta git **`etapa-web`**.
- Builds: `tools/build-windows.ps1` deja `builds/windows/Litoral.exe` (fuera del repo); `tools/publish-build.ps1` arma un `.zip` local para el supervisor. No se suben builds a GitHub mientras el repo sea público.
- Red (H8): al ser escritorio se puede usar UDP; la librería se decide en su propio ADR.

## Consecuencias
- Sin límites del navegador para arte, memoria y red.
- Para probar hace falta descomprimir y abrir un `.exe` (antes alcanzaba con un link).
- El port a navegador queda para el final y puede requerir recortes; no se diseña nada que dependa de él.
