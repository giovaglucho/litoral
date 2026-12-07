# Hitos

Hoja de ruta 2 (2026-12-07), armada a partir del GDD 1.0 y ajustada al GDD 1.2. Reemplaza a la hoja de ruta 1 (H2–H6 viejos).
Cada hito termina en algo **jugable en el navegador** que el supervisor prueba y aprueba. Una tarea a la vez.

**Idea guía:** primero un bucle divertido para **un solo humano** contra jugadores IA; el multijugador llega cuando ese bucle ya divierte. Bases, bandas y territorio, después.

## H0 — Base del proyecto ✅
- [x] Repositorio Git + LFS, reglas (`CLAUDE.md`), GDD inicial
- [x] Proyecto Unity 6.6 (URP) creado por línea de comandos en `game/`
- [x] Ensamblados `Litoral.Simulation` (C# puro) y `Litoral.Client`, con tests EditMode
- [x] Scripts de build web, servidor local, red de casa y GitHub Pages

## H1 — Pruebas de validación (descartables)
1. [x] **Rendimiento:** costanera estilizada en el navegador. Aprobado: PC 60 FPS. Notebook postergada.
2. [x] **Movimiento:** 3ra persona, cámara al hombro, correr, saltar, agacharse. Aprobado.
3. [ ] **Robo:** un kiosco con alarma, empleado que se controla apuntándole o que avisa, caja registradora (mantener E), un policía IA muy simple que llega. **En pausa hasta la orden del supervisor.**
4. [ ] **Realismo** (nueva, por la decisión de arte realista): un tramo corto de costanera y una esquina del Centro con modelos y texturas realistas de terceros (licencia comercial), un personaje realista caminando y un auto. Medir FPS y peso de descarga en la PC del supervisor y en una notebook.
Resultado: decisión de seguir, ajustar estilo o cambiar de enfoque (incluido: si el navegador no alcanza para el realismo, bajar calidad o pasar a escritorio).

## H2 — El primer golpe (un jugador)
El bucle mínimo completo en un barrio chico.
1. **Plano de la ciudad**: tomar referencias visuales (mapas y fotos, fuera del repo) y dibujar el plano estilizado de la ciudad ficticia (maqueta 2D para aprobar).
2. **Barrio de prueba**: un pedazo del Centro + Costanera + un embarcadero + una isla chica, generado por scripts.
3. **Rol al entrar**: vecino / ladrón (pasamontañas); el estado de ladrón no se borra hasta salir o pasar desapercibido.
4. **Golpes chicos**: kiosco y almacén (entrar en silencio por la puerta de servicio tras manipular el panel de alarma de afuera, o a la fuerza, alarma con cuenta regresiva, empleado que levanta las manos, clientes que se tiran al piso, caja, vitrinas, caja fuerte con llave). Menú de acciones junto a cada objeto.
5. **Mochila en grilla** (los ítems ocupan casillas) y **reducidor** en una camioneta que cambia de lugar.
6. **Fama** de 3 niveles (mejor pago, más presión policial).
7. **Policía IA**: patrulla, responde alarmas, persigue a pie, arresta.
8. **Derribo (con contador y opción de rendirse), rendición y arresto**; parte de caída en blanco y negro; Alcaidía simple; perder la mochila.
9. **Pantalla de juego** con la disposición del GDD §17: minimapa, rumbo, objetivo, avisos, vida, fama, ranuras.
Criterio de éxito: el supervisor quiere robar "una vez más".

## H3 — Plata negra y plata blanca
1. Plata negra / blanca; cuenta en el Banco Ribereño.
2. La Pensión: cama, escondite chico en grilla, mercado negro básico, el dueño blanquea por comisión, diálogos con opciones.
3. La Terminal: llegada en colectivo y armado del personaje en la boletería (cara, pelo, ropa, apodo).
4. La cueva: pesos ↔ dólares y devaluación del peso durante la temporada.
5. Arreglo con la policía IA (la acepta o no, según personalidad).
6. Reinicio manual de temporada (sin Chapa todavía).

## H4 — Vehículos y escape
1. Auto de alquiler, entrar/salir, manejo arcade, cámara de persecución, baúl con carga; cajones que se llevan con las dos manos.
2. Patrulleros IA, persecución, pinchos.
3. El Puente y retenes en los Pasos.
4. Lancha y División Fluvial IA; las Islas como zona sin ley.
5. Colectivos de línea.

## H5 — Combate
1. Armas ficticias (pistola, escopeta, subfusil), apuntado al hombro, recarga, caída de daño con la distancia.
2. Chaleco, botiquín, escondites.
3. Pedido de captura por lastimar vecinos.
4. Desgaste y reparación en el taller.

## H6 — La ciudad viva (jugadores IA)
1. **Director de población**: población objetivo por rol; entrar y salir de jugadores IA de forma natural.
2. **Ladrones IA** que eligen objetivos, roban, huyen, venden y blanquean.
3. **Policía IA** completa: turnos, mínimo garantizado, personalidades (honesto/corrupto).
4. **Policía jugable**: alistarse en la mesa de entradas, equipo por rango (méritos), avisos en pantalla, palpar y esposar, entregar secuestros a cambio de premio, sueldo, arreglos, retenes.
5. Vecinos y testigos con rutinas; tráfico liviano.
Criterio: una ciudad de 30 lugares se siente viva con un solo humano, sea ladrón o policía.

## H7 — Golpes grandes
1. Datos y el Ingeniero (plano de golpe). Eventos con dato y reloj; avisos de la Ciudad.
2. Bóveda del Banco Ribereño.
3. Museo de la Barranca.
4. Casino-hotel Costa Sur.
5. Camión de cereal del Puerto Sur y blindado (eventos).

## H8 — Multijugador
1. ADR de librería de red; servidor dedicado autoritativo; WebSocket; predicción.
2. Transacciones atómicas de plata e ítems.
3. Humanos que reemplazan jugadores IA (el director de población cede lugares).
4. Grupos de hasta 4; 2–8 humanos en una ciudad de prueba.

## H9 — Aguantaderos
1. Mapa de zonas (hexágonos) en las Islas y el Cordón; alquilar y comprar parcelas.
2. Construcción por ítems: rancho, galpón, garaje, cajas, talleres. Interior jugable: cama (regreso al caer), pizarra de planificación, computadora con mercado negro, depósito en grilla, escritorio de blanqueo.
3. Comercio fachada (blanqueo desconectado) y producción ilegal (autopartes, billetes truchos, alambique, electrónica).
4. Asalto y defensa: cerramientos contra herramientas, forzado de varios minutos con reloj y aviso al dueño, alarmas, perros, horario de asalto.
5. Ladrones IA que también asaltan.

## H10 — Bandas y territorio
1. Bandas (crear, rangos, invitar) y pantalla de la banda (caja, avisos, novedades, beneficios).
2. Escalera y cuotas: Pensión → Inquilino → Dueño → Banda → Patrón del Río.
3. Disputa de regiones, pactos con duración; la Isla Grande.
4. Árbol de contactos y catálogo por escalón.
5. Comercios protegidos de la Ciudad: apuesta, toma con día y hora, ganancia por hora.

## H11 — Temporadas, cuentas y Chapa
1. Cuentas y base de datos.
2. Temporadas de 14 días escalonadas; el Operativo y su parte de cierre (recuento de la temporada y Chapa ganada).
3. Chapa por logros, topes, desbloqueos cosméticos.
4. Emparejamiento por edad de ciudad; cambio de ciudad simple.

## H12 — Ciudad completa y lanzamiento abierto
1. Todos los barrios de `docs/MUNDO.md`.
2. Clima, crecientes, niebla; día y noche.
3. Moderación, reportes, anti-trampas, protección DDoS, servidor en Sudamérica, reconexión automática.
4. Revisión legal (abogado, INPI, clasificación por edad).
5. Hosting público y link para compartir.
