# Hitos

> **Sesión 19 (2026-12-09): esta hoja de ruta 3 queda reemplazada.** El supervisor aprobó sacar los jugadores IA y hacer el multijugador primero, con los 3 roles jugables por personas. La hoja de ruta 4 (F0 documentos → F1 prueba de red → F2 base en red → F3 los 3 roles → F4 lo existente en red → F5 Envíos) se escribe en F0; resumen en `docs/ESTADO.md` ("Ahora mismo"). Lo de abajo queda como historia y referencia.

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
