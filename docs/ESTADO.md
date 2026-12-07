# Estado del proyecto

> Este archivo es la **memoria de trabajo** del proyecto. Claude lo lee al empezar cada sesión y lo actualiza al terminar cada tarea.
> Si el supervisor quiere saber "¿dónde estamos?", la respuesta está acá.

## Ahora mismo
- **Hoja de ruta 2** (2026-12-07): GDD 1.0, `docs/MUNDO.md` y nuevos hitos H2–H12, armados a partir de la radiografía del género que trajo el supervisor (guardada fuera del repo en `D:\Code\litoral-privado\referencia\radiografia-2026-12-07.md`). **Esperando aprobación del supervisor.**
- **Hito actual:** H1 — Pruebas de validación (H1.1 y H1.2 aprobadas).
- **Tarea en curso:** ninguna.
- **Próxima tarea:** H1.3 — prueba de robo a un kiosco (alarma, empleado, caja, policía IA simple) y H1.4 — prueba de realismo. **En pausa: esperar la orden del supervisor** (falta decidir el orden). Después: H2.1, plano de la ciudad a partir de referencias visuales.
- **Bloqueos:** ninguno.

- **GDD 1.1**: se sumó lo observado en un video de partida del género que pasó el supervisor (análisis privado en `D:\Code\litoral-privado\referencia\video-2026-12-07\`; el video está en `video/`, que no se sube). **GDD 1.2**: se sumó un segundo video de 6 h (análisis privado en `D:\Code\litoral-privado\referencia\video6h-2026-12-07\`) y la decisión de arte realista (GDD §16, prueba H1.4).

## Decisiones de diseño del supervisor (2026-12-07)
- Temporadas de 14 días; se conserva la Chapa (logros), no la plata.
- La ciudad siempre se completa con **jugadores IA** que le dejan el lugar a los humanos que entran (ADR 0002). El multijugador humano es de lo último.
- Ciudades de 30–60 lugares.
- **Arte realista** (ni la maqueta estilizada ni semirrealista). Requiere modelos de terceros con licencia comercial y validar rendimiento en el navegador (H1.4).
- Seguir en Unity 3D, tercera persona. Ciudad inspirada en Rosario por su forma, sin nombrarla; cuidar que el juego no se lea como incitación al delito (GDD §15).

## Ideas y pedidos en espera (no se tocan hasta terminar el hito actual)
- Medir FPS en una notebook (H1.1): para cuando el supervisor quiera, por red de casa (`tools/serve-web.ps1 -Lan`) o GitHub Pages.

## Bitácora
### 2026-12-07 (sesión 5, video de 6 h)
- Análisis del segundo video (6 h 25 min): pasada general cada 30 s y pasadas densas cada 3 s en los tramos clave (asalto a base, turno de policía, arresto, evento, panel de alarma, bóveda, mapa de zonas) y pantallas con texto a resolución completa. Volcado al GDD 1.2 (§4, §5, §6, §10, §11, §12, §16) y a H1, H2, H6, H9–H12.
- Decisión del supervisor: arte realista → nueva prueba H1.4.
### 2026-12-07 (sesión 5, video de referencia)
- Análisis del video de 33 min (fotos cada 6 s): flujo de inicio, ritmo de los golpes, reducidor móvil, inventario en grilla, carga con las dos manos, derribo con rendición, eventos con reloj, disposición de pantalla. Volcado al GDD 1.1 (§3, §5, §6, §7, §8, §10, §17) y a H2–H4, H7.
### 2026-12-07 (sesión 5, hoja de ruta 2)
- Con la radiografía del género del supervisor se reescribieron desde cero `docs/GDD.md` (v1.0) y `docs/HITOS.md`, y se crearon `docs/MUNDO.md` y el ADR 0002 (jugadores IA). Nombres y números propios; nada del juego de referencia en el repo.
### 2026-12-07 (sesión 4, cierre H1.2)
- H1.2 aprobada por el supervisor. Ajustar velocidades, salto o cámara no tiene sentido por ahora. H1.3 en pausa hasta nueva orden.
### 2026-12-07 (sesión 4, H1.2)
- `Litoral.Simulation.Movement`: `CharacterMotor` (reglas de caminar, correr, agacharse, saltar, gravedad y control en el aire) en C# puro, con 10 tests nuevos (13/13 en verde).
- Valores de diseño en el asset `Assets/Data/Movimiento/MovimientoAPie.asset` (se crea una vez y no se pisa al regenerar): caminar 2,4 m/s, correr 6,2, agachado 1,5, salto ~0,8 m.
- Cliente: personaje muñeco hecho con formas simples y animado por código, `CharacterController` para las colisiones, cámara al hombro (clic captura el mouse, Q cambia de hombro, se acerca si hay paredes, abre el campo de visión al correr) y cartel con controles.
- Escena `Assets/Pruebas/Costanera/Movimiento.unity` (`tools/prueba-movimiento.ps1`): la costanera de H1.1 con colisiones y obstáculos (cajones en escalera, andamio bajo para pasar agachado, rampa a una plataforma, vallas). Si se cae al río, reaparece.
- Arreglo: si el navegador rechaza la captura del mouse, Unity mostraba un cartel de error; ahora se ignora (script agregado al `index.html` de la build).
- Probado en el navegador: camina, corre, se agacha y pasa por debajo del andamio. Publicado en GitHub Pages.
### 2026-12-07 (sesión 4, cierre H1.1)
- H1.1 aprobada por el supervisor (estilo y rendimiento). Build pública: https://giovaglucho.github.io/litoral/
### 2026-12-07 (sesión 4)
- Red de casa: la conexión Ethernet de la PC pasó de "Pública" a "Privada" y se abrió el puerto 8080 solo para redes privadas (`tools/habilitar-red.ps1`, con `-Remove` se deshace). `tools/serve-web.ps1 -Lan` sirve la build a la red e indica la dirección (hoy `http://192.168.1.76:8080/`). Probado entrando por esa IP.
- GitHub Pages: `tools/publish-pages.ps1` compila una build comprimida (gzip, ~16 MB en vez de 53 MB) y la sube a la rama `gh-pages` reemplazándola cada vez. Publicada y probada en https://giovaglucho.github.io/litoral/.
- Repo público (decisión del supervisor). Antes se limpió:
  - el análisis de referencia salió del repo y de todo el historial; queda solo en `D:\Code\litoral-privado\referencia\`;
  - los commits usan el mail privado de GitHub (`234228857+giovaglucho@users.noreply.github.com`, configurado en este repo);
  - para no dejar restos en la caché de GitHub, el repo viejo se renombró a `giovaglucho/litoral-respaldo-privado` (privado, con el historial original) y se creó un `litoral` nuevo con el historial limpio. Respaldo local: `D:\Code\litoral-respaldo-2026-12-07.git`.
### 2026-12-07 (sesión 3, H1.1)
- Prueba descartable de rendimiento: `tools/prueba-costanera.ps1` genera la escena `Assets/Pruebas/Costanera` (todo por código, sin assets de terceros) y compila la build Web.
  - Contenido: ~480 m de costanera (calle, vereda, cantero, paseo, baranda, faroles con luces, árboles, bancos, autos estacionados), 3 filas de edificios con ventanas encendidas, monumento genérico, silos, puente atirantado, islas, río con olas, cielo de atardecer, sombras y post-proceso (bloom, ACES).
  - La cámara recorre un circuito fijo de 70 s (paseo, calle y un tramo alto tipo dron) y mide FPS por vuelta; el resultado sale en pantalla y en la consola del navegador.
- Medición en la PC del supervisor (RTX 5060, navegador, 1280×720): **promedio 60 FPS (tope del monitor), mínimo 53, 1% más lento 56**. La primera vuelta tuvo un tirón inicial (carga de shaders).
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
- Análisis de referencia (solo arquitectura y mecánicas) → guardado fuera del repo.
- Decidido: ambientación A (ciudad ficticia inspirada en Rosario), Unity con build Web, supervisor = usuario.
- Maqueta visual aprobada ("me gusta mucho"): https://claude.ai/artifact/Pf7Fj8mJq7gNnD4c4uUpgS
- Repositorio creado con Git + LFS, `CLAUDE.md`, GDD y hitos. Subido a https://github.com/giovaglucho/litoral
