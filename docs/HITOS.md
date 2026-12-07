# Hitos

Cada hito termina en algo **jugable en el navegador** que el supervisor prueba y aprueba.

## H0 — Base del proyecto ✅
- [x] Repositorio Git + LFS, reglas (`CLAUDE.md`), GDD inicial
- [x] Proyecto Unity 6.6 (URP) creado por línea de comandos en `game/` (`tools/setup-project.ps1`)
- [x] Ensamblados `Litoral.Simulation` (C# puro) y `Litoral.Client`, con tests EditMode en verde (`tools/test.ps1`)
- [x] Script de build Web (`tools/build-web.ps1`) y servidor local para probarlo (`tools/serve-web.ps1`)
- [x] Repositorio en GitHub (https://github.com/giovaglucho/litoral)

## H1 — Pruebas de validación (descartables)
1. **Rendimiento:** un tramo de costanera estilizado (calle, río, baranda, faroles, edificios) corriendo en el navegador. Medir FPS en la PC del supervisor y en una notebook. — ✅ **Aprobado** (2026-12-07): PC 60 FPS (`tools/prueba-costanera.ps1`). Notebook postergada a pedido del supervisor (ver lista de espera).
2. **Movimiento:** personaje en 3ra persona, cámara al hombro, correr, saltar, agacharse. — **Hecho (`tools/prueba-movimiento.ps1`), falta la aprobación del supervisor.**
3. **Robo:** cajero que se taladra manteniendo E, alarma, testigo que llama a la policía, nivel de búsqueda.
Resultado: decisión de seguir, ajustar estilo o cambiar de enfoque.

## H2 — Bucle del ladrón (un jugador)
Policías IA, persecución a pie, arresto, prisión simple, venta y lavado, interfaz completa.

## H3 — Vehículos
Autos con física, entrar/salir, carga en el baúl, persecución con patrulleros IA, lancha en el río.

## H4 — Multijugador
Servidor dedicado, predicción del cliente, roles de policía y ladrón entre jugadores, 2–8 jugadores en una ciudad de prueba.

## H5 — Ciudad completa y persistencia
Todas las zonas, base de datos de cuentas, dinero limpio persistente, guaridas.

## H6 — Bandas, territorio y lanzamiento abierto
Clanes, control de zonas, hosting público, link para compartir.
