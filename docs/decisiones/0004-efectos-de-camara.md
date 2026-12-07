# 0004 — Efectos de cámara prendidos en la ciudad

**Fecha:** 2026-12-07 · **Estado:** aceptada

## Contexto
El post-procesado estuvo apagado desde el arranque (el renderizador se creó por script sin ese dato). En H2.7 se encendió para el parte en blanco y negro, pero el perfil del barrio (`Pruebas/Arte/PostProceso.asset`: tonemapping y bloom) quedó en peso 0 para no cambiar el aspecto ya aprobado. Al cerrar H2 se le mostraron al supervisor capturas comparadas (sin y con efectos) de seis lugares del barrio.

## Decisión
- El supervisor eligió **con efectos**: el volumen global del barrio queda en peso 1 (`NeighborhoodSceneBuilder.BuildPostProcessing`).
- El blanco y negro del parte sigue arriba (volumen propio con prioridad 100).
- Para volver a comparar: `NeighborhoodSceneBuilder.BuildAndCapture -sin-efectos <carpeta>` saca las mismas capturas con el perfil apagado.

## Consecuencias
- La imagen queda un poco más apagada y con más contraste, y las luces fuertes brillan un poco.
- Todo lugar nuevo (H3 en adelante) se ajusta y se aprueba ya con efectos.
