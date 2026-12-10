# Hitos

# Hoja de ruta 4 (sesión 19, 2026-12-09) — aprobada (sesión 20)

Reemplaza a la hoja de ruta 3, que queda más abajo como historia. Sale del GDD 3.1.

**Idea guía:** **multijugador primero, sin jugadores IA.** Los 3 roles (vecino, ladrón y policía) se juegan entre personas desde el principio; cada sistema nuevo nace en red. Después se suma el juego grande **en el orden del género**: lo que ya existe → Envíos → vehículos → combate → la Ciudad completa → golpes grandes → bases → bandas → temporada. **Bots al final, opcionales**, enchufados como un jugador más. **El port a navegador es la última tarea**, si se puede.

**Cómo se prueba cada hito:** varias ventanas del juego en la PC del supervisor (una hace de servidor) y **títeres** que repiten un guion o una grabación de controles (no son IA: no deciden nada). Desde F4, también amigos por internet. Cada hito termina en algo **jugable en la PC** (build de Windows y video) que el supervisor prueba y aprueba. Una tarea a la vez.

**Rótulos:** A1–A9, B1–B12 y C1–C10 son los puntos de la propuesta de fidelidad aprobada en la sesión 19 (lista en el encabezado de `docs/GDD.md`).

## F0 — Documentos ✅ aprobado (2026-12-09)
1. GDD 3.1: propuesta de fidelidad (A, B y C) y "sin jugadores IA, multijugador primero".
2. Comparación sistema por sistema de Litoral contra el género (privada, en la carpeta de referencia).
3. Esta hoja de ruta.
4. ADR 0005: librería de red.
Resultado: una página para aprobar antes de tocar código. ✅ **Aprobado entero** (sesión 20), con las 4 cosas nuevas (reloj "RASTRILLAJE EN 40 MIN", rangos agente/sargento/oficial/comisario, ropa "Borrón y cuenta nueva", ruleta compartida). Lo que haga falta ajustar se ajusta sobre la marcha.

**Entre F0 y F1: correcciones del catálogo y los íconos A1–A9** (aprobadas; no dependen de la red). Se hacen después de F0 porque el GDD 3.1 fija qué representa cada ícono (vehículos, armas, rarezas). **Hechas y aprobadas en la sesión 21** (hojas en `builds/arte/iconos/`, resumen `resumen-a1-a9.jpg`).

## F1 — Prueba de red (chica y descartable)
1. Con la librería del ADR 0005: un servidor y dos ventanas en la misma PC; **dos personajes que se ven y se mueven sincronizados** en el barrio, con el movimiento actual. El propio se mueve al instante (predicción) y los otros se ven suaves.
2. Un **títere**: un tercer cliente que repite un guion (caminar, correr, saltar, agacharse).
3. Medir: lo que tarda una tecla en verse en la otra ventana, el ancho de banda por jugador y cómo se siente con **latencia simulada** de internet (100–200 ms, 2 % de paquetes perdidos).
4. `tools/red-local.ps1`: abre el servidor y N ventanas lado a lado (la primera vez, Windows pide permiso al firewall: un clic del supervisor).
Resultado: video de tres ventanas y los números. Decisión: seguir con la librería o cambiar (es el momento barato).

✅ **Aprobado en la sesión 21** (se sigue con LiteNetLib). Servidor sin ventana y 3 ventanas (títeres "recorrido", "vaiven" y "saltos") en el Puente; video `builds/red/f1-red.mp4`. Predicción sin ninguna corrección; un salto tarda 137 ms en verse en otra ventana en la misma PC, ~310 ms con 150 ms de internet simulada y ~370 ms con 200 ms; 3,7 kB/s de bajada y 0,6–1,3 de subida por jugador; con 2 % perdido no se pierde ningún control. Escucha solo dentro de la PC: el firewall no pregunta. Decisión: **seguir con LiteNetLib** (ADR 0005, "Resultado de F1").

## F2 — Base en red: el servidor manda
1. Servidor que corre la simulación de siempre (`Litoral.Simulation`) a 30 Hz con el barrio y el Parador; los clientes mandan controles y reciben lo que pasa. Puede ser una ventana más o un `.exe` sin ventana.
2. Entrar y salir de la partida con un nombre; aparecer en el Parador; ver a los demás. **Desconectarse siendo ladrón = caer.**
3. **Sale la policía IA** (patrullas, persecución automática, cerco automático, fama que apura a la policía). Quedan empleados, clientes, el vecino que denuncia y la alarma.
4. Las acciones largas (Iniciar → Completar / Cancelar) las confirma el servidor; la plata y los objetos se mueven en el servidor, de una sola vez (nunca se duplican ni se pierden).
5. Títeres por guion y **grabación de controles** (`-grabar-controles`), y las demos que usaban la policía IA rehechas con títeres (estas, con el policía jugador: pasan a F3).
Resultado: dos o tres ventanas en el barrio; uno da el golpe chico y el otro lo ve pasar.

**Se hace en cuatro partes, con OK cada una (sesión 21):** **A** entrar con un nombre, aparecer en el Parador, verse con el rol y salir (puntos 1 y 2) — **aprobada**; **B** sale la policía IA (punto 3) — **aprobada**; **C** el servidor confirma las acciones y mueve la plata y los objetos, y desconectarse siendo ladrón te hace perder la mochila (puntos 2 y 4) — **aprobada**; **D** grabación de controles y demos con títeres (punto 5) — **aprobada** (las demos de la policía —arresto, rendición, persecución— vuelven en F3, cuando hay policía jugador).

✅ **Aprobado en la sesión 21** (las cuatro partes). Videos `builds/red/f2a.mp4`, `builds/f2b-ganzua.mp4`, `builds/red/f2c.mp4` y `builds/red/f2d.mp4`; cargado en la web de historial.

## F3 — Los 3 roles entre personas ✅ aprobado (2026-12-10)
1. Vecino y ladrón en red: el pasamontañas se ve, el rol vale para todos; salir por el Paso lo termina.
2. **Policía completo** (B10): comisaría con **4 cupos**, anotarse como vecino, equipo de la fuerza (sin armas hasta F7), **marcas de alarma** y registro en su mapa, **"¡rendite!"** (+20 %), esposar al rendido, secuestrar la mochila, **cortar el arresto** (otro ladrón), **coima** desde la cuenta de a $ 10.000 hasta $ 200.000 (B11), **terminar el turno y cobrar**, llamado de refuerzo, barreras en el Paso.
3. **Fama por delitos** (B1), sin efecto en la policía (B2); **grupos de hasta 3** (arranque 4 / 2 / 1).
4. **Tiempo de visita de 40 min** (C1).
5. **Caer preso, rendido o no** (decidido en la sesión 18, entra al cerrar F2): esposado rendido (manos arriba) perdés solo lo de adentro de la mochila y conservás el equipo; reducido sin rendirte (corriendo o peleando) perdés todo, equipo incluido. La ganzúa no es equipo: se pierde siempre.
6. **Los jugadores chocan entre sí** (entra al cerrar F2): hoy se atraviesan y se enciman al llegar a un lugar; para perseguir a pie y esposar tienen que chocar (en el servidor y en la predicción de cada ventana).
Resultado: video con el supervisor de ladrón y un policía (otra ventana o títere): golpe, persecución a pie, rendición, coima o arresto y cobro. Vuelven las demos de la policía (arresto, rendición, persecución, con equipo) con un policía títere (viene de F2, punto 5).

**Se hace en seis partes, con OK cada una (sesión 22, aprobadas):** **A** chocar entre jugadores (prueba chica primero, con latencia) y el servidor no deja robar ni vender al vecino (puntos 1 y 6) — **aprobada** (video `builds/red/f3a.mp4`); **B** anotarse de policía: mesa de entradas con 4 cupos, equipo de la fuerza, marcas de alarma y registro en el mapa, terminar el turno y cobrar — **aprobada** (video `builds/red/f3b.mp4`; cobrar da $ 0 hasta que haya arrestos, en C); **C** el arresto: "¡rendite!", rendirse en red, esposar, reducir sin rendirse (mantener E pegado al ladrón, más largo; si se aleja se corta), caer preso rendido o no, secuestrar la mochila, pagos, parte y cortar el arresto (puntos 2 y 5) — **aprobada** (video `builds/red/f3c.mp4`); **D** coima (el saldo de la cuenta pasa al servidor; cajero y abrir la cuenta en red quedan para F4), llamado de refuerzo y barreras en el Paso — **aprobada** (video `builds/red/f3d.mp4`); **E** fama por delitos, grupos de hasta 3 y "RASTRILLAJE EN 40 MIN" (puntos 3 y 4) — **aprobada** (video `builds/red/f3e.mp4`; el precio del reducidor según la fama se muestra pero se cobra en F4); **F** demos de la policía coreografiadas con títeres y el video final — **aprobada** (video `builds/red/f3f.mp4`: golpe con alarma, persecución a pie, rendición, coima rechazada, arresto y cobro; y la vez que se escapa). **F3 APROBADO ENTERO (2026-12-10).**

## F4 — Lo que ya existe, en red
1. Golpe chico entre varios (dos ladrones en el mismo local), mochila, revelado y **barrido manteniendo E** (B12).
2. Reducidor con la **plata en la mesa expuesta**: otro ladrón la puede robar y un policía secuestrar.
3. Banco Ribereño (cuenta y cajero) en el servidor.
4. Parador: viaje, Cacho (escondite y **lavado con comisión del 25 % y tope de $ 150.000**, B3), mercado negro, **ruleta compartida con el tablero completo** (C6) **y automática** (gira sola cada tanto, paga y el tablero queda limpio; de la lista de espera, sesión 22), contenedores de basura, **billete de lotería** (C5), misión guiada por jugador, mapa y códex. **Revisar los números del Parador** (comisión, escondite, mochilas, ganzúas) para acercarlos al género (de la lista de espera, sesión 22).
5. Guardado de cada jugador en el servidor (para volver a entrar con lo suyo).
6. **Primera prueba por internet** con uno o dos amigos (servidor en la PC del supervisor o alquilado: se decide ahí).
Resultado: build y video de una partida de tres.

## F5 — Árbol de Envíos y mercado negro
1. El árbol entero (171 casillas, 8 ramas, H desde cualquier lado y desde Cacho), con el catálogo corregido; cada casilla se desbloquea una vez y después se compra en el mercado negro; solo se desbloquea lo que ya existe en el juego.
2. Mercado negro con pestañas y niveles; las compras pasan por el servidor.
3. Mochilas y riñonera con los tamaños del género.

## F6 — Vehículos y escape
1. Playas de estacionamiento con **auto de alquiler gratis** (2 filas, 1 carga); baúles que cualquiera fuerza; **carga con las dos manos**; **contrabandista** (2 puntos) que compra carga.
2. Patrulleros de la fuerza, menos ágiles que los autos de los ladrones; barreras en los Pasos.
3. Los 8 vehículos por nivel (B7, GDD §8), manejables en la Ciudad (el auto propio con garaje llega con la base, F10). El paso del auto de la misión "Vida nueva".
4. El Cordón sin ley, con rutas.

## F7 — Combate
1. Armas con los tipos del género (B6): pistolas, revólver, subfusiles, escopetas, fusiles de asalto, fusil automático, fusil de tirador y ametralladora de la armería; munición de 4 tipos; cabeza ×1,5; caída con la distancia; armas de arranque tiradas por la Ciudad; policía solo con pistola en una ciudad nueva.
2. Chalecos, placas, calmantes, inyectores, botiquín y granadas; escondites.
3. Derribo, rematar y levantar en juego; **pedido de captura** (+1 por vecino muerto, 3 = todos te ven); desgaste sin reparación.
4. **Faltas de vecinos y policías** (C3): atropellar, romper cosas, bloquear con el auto o voltear a alguien; celda temporal en 10.

## F8 — La Ciudad completa
1. `docs/MUNDO.md` 3.0: **28 lugares de golpe en 4 barrios** (C9), armados por piezas y auditados; 6 puntos de reducidor, 2 de contrabandista, 13 cajeros y 21 playas.
2. Cada local con su familia de botín (verdes, violetas y un dorado) y su objeto estrella.
3. **Tablero eléctrico y cámaras** (C8).
4. **Tiendas para vecinos** al triple (C7).
5. Mapa grande con las capas de la Ciudad completa.

## F9 — Golpes grandes y eventos
1. Llaves con nombre (verdes, violetas y tarjetas), cuartos cerrados con computadora, minitaladro.
2. Objetos acumulativos (cámara de acción, tablet, pendrive, juego de llaves de cajas de seguridad, evidencias) y **trueque de 9 recetas** (B8).
3. **El Banco Ribereño por dentro** (C10): taladro pesado, cajas, cajitas, pilas, bolsas y la bóveda de oro.
4. Museo de la Barranca (cortavidrios), armería de la comisaría (tarjeta), auto exhibido del casino-hotel (inhibidor).
5. Eventos con reloj (carga valiosa, cajeros recargados) y avisos de la Ciudad.

## F10 — Bases y producción
1. El Cordón: 10 distritos en anillos, asentamientos en hexágonos, atajos; títulos y parcela; casilla rodante con cerco y portón.
2. Escritorio de lavado (sin comisión, sigue desconectado), computadora del mercado negro, cama para reaparecer.
3. **Auto propio** con garaje, casillero de llaves, elevador y mejoras (taller de la estación de servicio).
4. Construcción por ítems; producción (cultivo, laboratorio de tres estaciones, mesa de cargamentos, mesa de contrabando); **colecciones al contrabandista** (B4).
5. Asalto y defensa: panel, **fusibles que se compran** (+1/+3/+5) y **llave maestra** (B5), decodificadores, alarmas; **mudanza con bloqueo de asalto** (C4).

## F11 — Bandas y territorio
1. Bandas de hasta 100: crear, rangos, invitar, caja, pantalla de la banda.
2. Escalera de 5 escalones con impuestos hacia arriba (GDD §12).
3. Comercios protegidos (apuesta, toma con día y hora, 3, 6 o 12 por bando).
4. Disputa de distritos, treguas, el distrito central y el Patrón.

## F12 — Temporadas, cuentas y Prontuario
1. Cuentas y base de datos.
2. Temporadas de 7 días escalonadas; el Operativo y su parte de cierre.
3. **Prontuario** con la escala del género (B9) y sus desbloqueos; **deuda con Cacho** (C2).
4. **El Penal** jugable (era H3.3): inicio y fin de cada temporada, tatuador, tablón, teléfono, buzón.
5. Emparejamiento por edad de ciudad; cambio de ciudad simple.

## F13 — Lanzamiento
1. Moderación, reportes, anti-trampas, protección DDoS, servidor en Sudamérica, reconexión automática.
2. Día y noche, tormentas.
3. Revisión legal (abogado, INPI, clasificación por edad).
4. Publicación.

## Al final, opcionales
- **Bots** que se enchufan como un jugador más (mismos controles, sin reglas aparte; ADR 0002 revisado).
- **Port a navegador**, si se puede.

## Qué pasó con la hoja de ruta 3
| Hoja de ruta 3 | En la 4 |
|---|---|
| H0, H1, H2, H3.1, H3.2 (hechos) | Base de F2–F4: se pasan a red |
| H3.3 El Penal | F12 |
| H3.4 Coima | F3 |
| H3.5 Colecciones, lotería y aviso al vender | Colecciones en F10; lotería en F4; aviso al vender en F4 |
| H3.6 Reinicio de temporada | F12 |
| H4 Vehículos | F6 (auto propio y mejoras en F10) |
| H5 Combate | F7 |
| H6 La ciudad viva (IA) | **Sale.** La policía jugable pasa a F3; vecinos y testigos quedan como barrio |
| H7 Golpes grandes | F8 (Ciudad) y F9 |
| H8 Multijugador | F1–F4 (pasa al principio) |
| H9 Bases | F10 |
| H10 Bandas | F11 |
| H11 Temporadas | F12 |
| H12 Lanzamiento | F8 (barrios), F13 |

---

# Hoja de ruta 3 (historia)

> **Sesión 19 (2026-12-09): reemplazada por la hoja de ruta 4** (arriba). Queda como historia y referencia.

Hoja de ruta 3 (2026-12-07), aprobada hito por hito por el supervisor en la sesión 6, a partir del GDD 2.0. **Ajustada al GDD 3.0 (aprobado en la sesión 13)**: cada tarea se hace igual a lo que describe la wiki del género; las tareas marcadas *(3.0)* son nuevas o cambiaron.
Cada hito termina en algo **jugable en la PC (Windows)** que el supervisor prueba y aprueba. Una tarea a la vez.

**Idea guía:** primero un bucle divertido para **un solo humano** contra jugadores IA; el multijugador llega cuando ese bucle ya divierte. Bases, bandas y territorio, después. **El port a navegador es la última tarea**, si se puede.

## Etapa anterior (navegador) — archivada
Proyecto Unity con build Web: repositorio, reglas, ensamblados, reloj de simulación, scripts de build web, GitHub Pages, prueba de rendimiento (costanera, aprobada: PC 60 FPS) y prueba de movimiento en 3ra persona (aprobada). Archivada en la etiqueta git `etapa-web`; se reutilizaron el reloj, el movimiento y sus tests.

## H0 — Base nueva (escritorio) ✅ aprobado (2026-12-07)
1. Proyecto **Unity 6 para Windows** desde cero, generado por scripts.
2. Simulación separada de la presentación (`Litoral.Simulation` sin `UnityEngine`), tests EditMode.
3. Scripts para compilar el `.exe` y abrirlo; publicar una build para el supervisor.
4. Reutilizar el reloj y el movimiento si sirven; archivar las pruebas viejas.
5. ADR de escritorio; `CLAUDE.md` actualizado (build Windows, comandos nuevos).

## H1 — Pruebas de validación (descartables)
1. **Movimiento**: 3ra persona, cámara al hombro, correr, saltar, agacharse, en el proyecto nuevo. ✅ aprobado (2026-12-07), hecho de cero.
2. **Arte semirrealista**: una esquina de la Ciudad con un auto de gama baja y un personaje modelados en Blender a partir de fotos (sin logos). Medir FPS en la PC del supervisor y en una notebook. ✅ aprobado (2026-12-07): auto, esquina con ochava y personaje vestido; ~640 FPS de promedio en la PC del supervisor. La medición en notebook se descartó (el supervisor no tiene un equipo más modesto que corra el juego); se medirá cuando aparezca uno.
3. **Robo**: un kiosco con panel de alarma afuera, empleado con manos arriba, caja registradora (mantener tecla) y un policía IA simple que llega. ✅ aprobado (2026-12-07): kiosco con interior, alarma con cuenta regresiva, escape o arresto; video `builds/demo-robo.mp4`.
Resultado: decisión de seguir o ajustar estilo. ✅ **H1 cerrado (2026-12-07): se sigue con este estilo** (arte semirrealista propio, tercera persona al hombro, robos de mantener tecla con alarma y policía). Si más adelante algo no convence, se ajusta sobre la marcha.

## H2 — El primer golpe (un jugador contra IA)
1. **Plano de la ciudad** (maqueta 2D para aprobar) y **barrio de prueba** de la Ciudad + un Paso de salida, generados por scripts. ✅ aprobado (2026-12-07): maqueta aprobada; barrio de 4 × 4 manzanas con Costanera, Monumento y barranca; el Puente es el Paso de salida (cruzarlo avisa "SALISTE DE LA CIUDAD" / "ENTRASTE A LA CIUDAD").
2. **Roles** vecino y ladrón con las reglas del GDD §4 (el ladrón deja de serlo solo saliendo de la Ciudad). ✅ aprobado (2026-12-07): al entrar a la Ciudad sos vecino; manteniendo P te ponés el pasamontañas y pasás a ser ladrón; sacártelo no alcanza; salir por el Puente termina el rol. Video `builds/demo-roles.mp4`.
3. **Golpes chicos**: puerta de servicio y panel de alarma, alarma con cuenta regresiva, empleados con manos arriba, clientes al piso, caja, vitrinas, gabinetes, cajas fuertes con llave. Menú de acciones junto a cada objeto. ✅ aprobado (2026-12-07): el kiosco del barrio tiene salón, depósito y pasillo con puerta de servicio; entrar por adelante o por atrás, anular o romper el panel, controlar empleados y clientes, abrir caja, vitrinas, gabinete y caja fuerte (con la llave del encargado); escape o arresto. Videos `builds/demo-golpe.mp4` y `builds/demo-arresto.mp4`.
4. **Mochila en grilla** y **reducidor** en una camioneta que cambia de lugar y paga sobre la mesa. Al abrir un mueble la plata va al bolsillo y los objetos quedan en la grilla del mueble, que se abre al lado de la mochila (5 × 3; no entra todo: hay que elegir); arrastrar, clic derecho, R para girar, Tab para ver la mochila. El reducidor atiende desde un furgón propio (Blender) en tres lugares del barrio y se muda cada tanto; se le arrastran los objetos, paga el 45 % sobre la mesa y hay que juntar la plata manteniendo F (quieto). ✅ aprobado (2026-12-07). Video `builds/demo-reducidor.mp4`.
5. **Fama de 5 niveles** (el que juega solo arranca alto). ✅ aprobado (2026-12-07): la fama sube mientras seguís siendo ladrón en la Ciudad (y un empujón al escaparte de un golpe con algo encima); se pierde al salir de la Ciudad o al caer arrestado. Solo arranca en 3 (en grupo arrancará en 1). Cada nivel hace que el reducidor pague más (hasta +30 %), da chance de un objeto extra al abrir un mueble (hasta 40 %) y apura a la policía (hasta 30 % más rápida). Panel abajo al centro: SOLO · FAMA n/5, casillas, barra y qué da el nivel. Video `builds/demo-fama.mp4`.
6. **Policía IA**: patrulla, responde alarmas, persigue a pie, arresta. ✅ aprobado (2026-12-07): patrullas a pie por las calles del barrio (2 con fama 3, de 1 a 3 según la fama), salen de la comisaría; al aviso va la patrulla más cercana y un refuerzo; si ven a un ladrón enmascarado lo persiguen (llaman a los que estén cerca) y lo esposan si lo alcanzan; si se corta la línea de vista lo buscan donde lo vieron y después vuelven a patrullar. Escaparse de un golpe exige que nadie te esté persiguiendo ni buscando. Video `builds/demo-policia.mp4`.
7. **Derribo, rendición y arresto**; parte en blanco y negro; reaparecer en el refugio; perder la mochila. ✅ aprobado (2026-12-07): manteniendo X, quieto, el ladrón levanta las manos (rendido: la policía no lo lastima y quien lo ve va a esposarlo; manteniendo X otra vez las baja). Al esposarlo (rendido o alcanzado) la imagen pasa a blanco y negro con el parte: por qué, qué perdió (efectivo y mochila) y la fama; se elige dónde reaparecer (la base todavía no existe; el Parador, provisorio en el Puente del lado del Cordón) con cuenta regresiva. El derribo (piso con contador, rendirse desde el piso, que te levanten o caer) está en la simulación con tests; se ve en juego cuando lleguen las armas (H5). Video `builds/demo-rendicion.mp4`.
8. **Pantalla de juego** según la maqueta aprobada (GDD §17). ✅ aprobado (2026-12-07): minimapa con calles, costa, kiosco, reducidor y policías; rumbo con la distancia al objetivo; avisos grandes arriba al centro (alarma con cuenta y barra, persecución, búsqueda, manos arriba); objetivo y datos del golpe y del reducidor arriba a la derecha; avisos recientes con hora, vida y ayuda (H) abajo a la izquierda; rol, modo, fama y bonificaciones abajo al centro; lo que llevás encima, 4 ranuras y la mochila abajo a la derecha; barra de la acción larga; menús junto al objeto y parte con el mismo estilo. Tipografías Archivo y Archivo Narrow (OFL). Videos `builds/demo-policia.mp4`, `demo-reducidor.mp4`, `demo-rendicion.mp4`; hoja `builds/h2-8-pantalla.jpg`.
Criterio de éxito: el supervisor quiere robar "una vez más". ✅ **H2 cerrado (2026-12-07):** el supervisor aprobó las ocho tareas y dio por cerrada la etapa.

## H3 — Plata sucia y plata limpia
1. Banco Ribereño: cuenta solo como vecino. ✅ aprobado parcialmente (2026-12-07); quedan observaciones generales para la pausa de mejora. *(3.0)* Corregir: costo de apertura en vez de depósito mínimo; la cuenta se carga solo lavando.
2. **El Parador** (refugio en el Cordón): zona segura, escondite chico solo de plata, mercado negro en una computadora (pestañas Equipo · Vehículos · Construcción), el dueño lava por comisión, ruleta, puerta del **trueque**, playa de autos. *(3.0)* **Primera misión guiada** ("Vida nueva"). Propuesta aprobada (sesión 18) en tres partes: **A** lugar, viaje, zona segura, Cacho (lavar y escondite) — ✅ aprobada; **B** computadora (mercado negro) y ruleta — ✅ aprobada; **C** "Vida nueva" (7 pasos, sin el del auto hasta H4) — ✅ aprobada. ✅ **H3.2 aprobado** (2026-12-08). Queda para después: trueque, playa de autos, árbol de compras, impuesto y el paso del auto de la misión (H4). *(Sesión 19, tarea 2 del plan de la sesión 18, ✅ aprobada)*: Cacho sin lavar (se lava en la base, H9), con Mercado negro · Envíos · Escondite · Hablar; rendido conserva el equipo; ruleta por tiradas; ganzúa de un solo uso como objeto de la mochila. *(Sesión 19, tarea 3, ✅ aprobada)*: la plata es un objeto de la grilla (pilas de $ 25.000, lo que no entra no se agarra) y la ruleta se juega solo con fichas (Jugar / Cambiar, tiradas de 43 s, tope $ 200.000 por lugar).
3. **El Penal**: cárcel jugable de inicio (armar personaje, elegir ciudad). *(3.0)* Con sus rincones: tatuador (cambiar apodo), tablón de tareas, teléfono, buzón, comedor, baño, gimnasio, silla eléctrica; salida por el cartel de la celda.
4. **Coima** desde la cuenta.
5. **Colecciones** y su comprador. *(3.0)* Billete de lotería y aviso antes de vender objetos con uso.
6. Reinicio manual de temporada.

## H4 — Vehículos y escape
1. Playas de estacionamiento (alquilar o *(3.0)* traer tu auto); las 7 gamas (GDD §8); garaje y auto propio; mejoras; *(3.0)* casillero de llaves, elevador y taller de la estación de servicio.
2. Baúles que se fuerzan; carga con las dos manos.
3. Patrulleros IA con bolardos, *(3.0)* menos ágiles que los autos de ladrón; Pasos que la policía puede cortar.
4. El Cordón sin ley, con rutas.

## H5 — Combate
1. Armas ficticias (pistolas, revólver, subfusiles, escopetas, un fusil) con variantes; *(3.0)* armas de arranque tiradas por la Ciudad, nadie reaparece con arma; apuntado al hombro, recarga, caída de daño con la distancia. Incluye animaciones propias de caminar de costado y para atrás apuntando (decidido en sesión 9: se hacen, no se compran).
2. Chaleco con placas, botiquines, escondites (roperos, contenedores).
3. Pedido de captura (calavera de 3 niveles; en el 3 todos te ven).
4. Desgaste al caer, *(3.0)* sin reparación.

## H6 — La ciudad viva (jugadores IA)
1. **Director de población**: la IA entra y sale de forma natural y no se distingue de un humano.
2. **Ladrones IA** que eligen objetivos, roban, huyen, venden y lavan.
3. **Policía IA** completa: turnos, mínimo garantizado, personalidades, coimas aceptadas o no; *(3.0)* solo pistola en ciudad nueva, reaparición más lenta si cae seguido.
4. **Policía jugable** con las reglas del GDD §4 (cupo, insignias, solo daña ladrones, parte de lo secuestrado, faltas, liberar a un esposado).
5. Vecinos y testigos con rutinas; tráfico liviano.
Criterio: con un solo humano, nadie nota que el resto es IA.

## H7 — Golpes grandes y eventos
1. *(3.0)* Llaves con nombre y cuartos cerrados con computadora; minitaladro; objetos que se llenan robando (cámara de acción, tablet de códigos, pendrive, juego de llaves de cajas de seguridad, evidencias); trueque por taladro, tarjetas y cortavidrios (GDD §5).
2. Bóveda y bóveda de oro del Banco Ribereño; armería de la comisaría; Museo de la Barranca; auto exhibido en el casino-hotel.
3. Eventos con reloj (cajero recargado, *(3.0)* aguantadero de armas que se filtra, blindado, carga valiosa) y avisos de la Ciudad.

## H8 — Multijugador
1. ADR de red (en escritorio se puede usar UDP); servidor dedicado autoritativo; cliente con predicción.
2. Transacciones atómicas de plata e ítems.
3. Humanos que reemplazan jugadores IA.
4. Grupos de 3; prueba con 2–8 personas.

## H9 — Bases
1. Mapa del Cordón: *(3.0)* 10 distritos en anillos, hexágonos numerados, lugares especiales (búnker, fábricas, laboratorio, reservorio, puesto abandonado, mercado negro) y atajos Casa · Centro de ventas · Parador · Ciudad; alquilar con título o comprar asentamientos (niveles I–III); casilla rodante inicial con cerco y portón.
2. Construcción por ítems: casa, cercos, garaje, cajas fuertes, estanterías, banco de trabajo, **mesa de colecciones**, **escritorio de lavado**; mejoras de muebles.
3. *(3.0)* Producción igual al género: cultivo, laboratorio químico de tres estaciones, banco de cargamentos y banco de contrabando.
4. Asalto y defensa igual al género: *(3.0)* paneles de seguridad con fusibles contra decodificadores por rareza, cada edificio aparte, alarmas, sin horario protegido.
5. La IA también asalta y defiende.

## H10 — Bandas y territorio
1. Bandas de hasta *(3.0)* 100: crear, rangos, invitar, caja, pantalla de la banda.
2. Escalera de 5 escalones con impuestos hacia arriba (GDD §12).
3. Disputa de distritos; treguas; el distrito central y el Patrón.
4. Árbol de compras por nivel.
5. Comercios protegidos de la Ciudad: apuesta, toma con día y hora (3, 6 o 12 por bando), ganancia por hora.
6. Bandas IA.

## H11 — Temporadas, cuentas y Prontuario
1. Cuentas y base de datos.
2. Temporadas de *(3.0)* 7 días escalonadas; el Operativo y su parte de cierre.
3. Prontuario con topes (*(3.0)* 40 años por día y por ciudad); desbloqueos (tatuajes, cosméticos, ciudades de veteranos con 500 años).
4. Emparejamiento por edad de ciudad; cambio de ciudad simple.

## H12 — Ciudad completa y lanzamiento
1. Todos los barrios de `docs/MUNDO.md`.
2. Día y noche, tormentas.
3. Moderación, reportes, anti-trampas, protección DDoS, servidor en Sudamérica, reconexión automática.
4. Revisión legal (abogado, INPI, clasificación por edad).
5. Publicación.
6. **Última tarea:** port a navegador, si se puede.
