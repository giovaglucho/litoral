# 0002 — Jugadores IA dentro de la simulación

Fecha: 2026-12-07 · Estado: aceptada

## Contexto
El juego necesita policías y ladrones para funcionar, pero el multijugador llega recién en H8 y, aun después, muchas ciudades van a tener pocos humanos. El supervisor pidió que la ciudad funcione con un solo humano: jugadores IA que llenan los lugares y se van cuando entra gente real.

## Decisión
- Los jugadores IA son **jugadores** de la simulación, no NPCs especiales: tienen inventario, plata, rol y reglas iguales a las de un humano.
- La IA vive en `Litoral.Simulation` (C# puro) y produce el mismo tipo de **input** que un jugador humano (moverse, interactuar, disparar, rendirse). Ningún sistema de reglas distingue humano de IA.
- Un **director de población** decide cuántos jugadores IA hay por rol según una población objetivo (datos) y cuántos humanos hay; al bajar la cuota, elige un jugador IA y le da una meta de "retirarse" (terminar turno, irse por un Paso).
- La gente del barrio (empleados, testigos, peatones) es otra cosa: NPCs simples, sin economía propia.

## Consecuencias
- La misma IA corre en el modo de un jugador (H2–H7) y en el servidor (H8+).
- Hay que mantener la IA barata (decisiones a menos de 30 Hz, por ejemplo cada pocos ticks) para soportar 30–60 lugares.
- Los tests de la IA son tests de simulación normales (EditMode).
