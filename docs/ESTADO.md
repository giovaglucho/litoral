# Estado del proyecto

> Este archivo es la **memoria de trabajo** del proyecto. Claude lo lee al empezar cada sesión y lo actualiza al terminar cada tarea.
> Si el supervisor quiere saber "¿dónde estamos?", la respuesta está acá.

## Ahora mismo
- **Etapa:** implementación, hoja de ruta 3. **H0 y H1 cerrados** (H1.1, H1.2 y H1.3 aprobados). Se sigue con el estilo de H1.
- **Documentos aprobados (sesión 6):** GDD 2.0, hoja de ruta 3 (`docs/HITOS.md`) y `docs/MUNDO.md` 2.0.
- **H2 cerrado (2026-12-07):** H2.1 a H2.8 aprobados y cargados en la web de historial (https://giovaglucho.github.io/litoral/; plano: https://claude.ai/artifact/9e3Hmbe89QumVAuDNKFUtt).
- **Tarea en curso:** **PAUSA DE MEJORA (sesión 10).** H3.1 aprobado parcialmente y cargado en la web. El supervisor probó el juego en vivo por primera vez y pidió frenar los hitos para dar un salto de calidad (ver "Pausa de mejora" abajo). H3.2 (Parador) **no** se arranca.
- **Sesión 12 (pausa de mejora): el supervisor RECHAZÓ la maqueta de la cuadra y la dirección de arte v1** ("no se parece", "no estás teniendo en cuenta el juego completo"). `docs/direccion-de-arte.md`, la maqueta (`tools/blender/maqueta_cuadra.py` → `builds/arte/maqueta-cuadra/`) y la MB.1–MB.6 de `docs/pausa-de-mejora.md` quedan como borrador a rehacer. Sigue pendiente de OK cambiar el GDD §17 (personaje a más de la mitad del alto de la pantalla, en vez de un tercio).
- **Catálogo completo del juego del género (sesión 12, privado):** lugares (`lugares.md` + 68 imágenes), estilo visual (`estilo.md` + 15 hojas con diagnóstico de la maqueta) y sistemas, objetos y pantallas (`sistemas.md` + 51 imágenes, con tabla de 33 filas contra Litoral; ojo: el cuadro N de las carpetas `cuadros\` es el segundo (N−1)×3 + 1,5), en `D:\Code\litoral-privado\referencia\catalogo-2026-12-08\`. Diagnóstico del estilo: la cantidad de cosas está bien, falla cómo está hecha cada una; orden para rehacer: luz → suelo → árboles y verde bajo → materiales → carteles → autos, interiores y personajes.
- **Sesión 13 (cerrada):** grabadora lista y probada con Litoral (`builds/grabadora-prueba-litoral.png`; scripts `grabar.ps1` y `sincronizar.py` en `D:\Code\litoral-privado
eferencia\pruebas\scripts\`). Wiki pública del género comparada con Litoral (`builds/wiki-vs-litoral.png`; tabla también en la carpeta privada, `catalogo-2026-12-08\wiki-vs-litoral.html`). El supervisor pidió que **todo el contenido de Litoral sea igual a lo que dice la wiki del género**, manteniendo lo máximo, eligió producción igual **con droga** y **aprobó el GDD 3.0** con todos sus cambios (`builds/gdd3/cambios.png`). **Regla: se implementa de a un cambio, preguntándole antes cómo hacerlo y mostrándole el resultado.**
- **Sesión 14: ajuste 1 del GDD 3.0, la cuenta del banco, hecho y esperando OK del supervisor.** En la ventanilla, como vecino: E una vez → el empleado pregunta "¿Seguro?" → E de nuevo confirma (no se mantiene la tecla; pedido del supervisor, como en el género). Abrir cuesta **$ 5.000** en efectivo, que **se gastan**; la cuenta abre en **$ 0** y **se carga solo lavando** (`BankSystem.Launder`, listo para el Parador). El cajero con la cuenta en cero dice "se carga lavando". Comparación: `builds/banco-ajuste/comparacion.png`; resultado: `builds/banco-ajuste/resultado-hoja.jpg` y `builds/demo-banco.mp4`. 116 tests en verde. Cuando lo apruebe: cargarlo en la web de historial.
- **Sesión 14: ajuste 2, la fama, hecho y esperando OK.** Venta al reducidor y botín extra +0 / 10 / 20 / 35 / 50 % por nivel; el que juega solo arranca en 4. Abajo al centro, como ladrón, cajitas "VENTA +35 %" y "BOTÍN +35 %" en vez de la línea de texto (la de carga llega con el contrabandista). Se mantiene cómo sube, que vuelve al arranque al caer preso o salir de la Ciudad y que la policía llega antes. Comparación: `builds/fama-ajuste/comparacion.png`; resultado: `builds/fama-ajuste/resultado-hoja.jpg` y `builds/demo-fama.mp4` (arranca en 4 y sube a 5). El banco se dio por bueno al pasar a la fama, pero falta su OK explícito para cargarlo en la web; cargar los dos juntos cuando los apruebe.
- **Sesión 14: ajustes 1 a 7 del GDD 3.0 aprobados y cargados en la web de historial** (el supervisor aprobó las cinco propuestas juntas): **mapa grande (M) con GPS**, **búsqueda sin círculo** (denunciado con cuenta regresiva, cerco de 3 min en el Paso, el golpe cuenta al cruzar o vender), **códex (K)**, **contenedores de basura** (10, modelo propio en Blender, rarezas, paquetes, barrido con G) y **menú de Esc con opciones** (invertir el mouse, sensibilidad, pasar con un clic). Resultado: `builds/demo-novedades.mp4` y fotos en `builds/novedades/`. 136 tests en verde.
- **Sesión 15: equilibrio de la economía aprobado y cargado en la web de historial.** Propuesta aprobada con la investigación del supervisor (wiki y bases de datos del género; notas en la carpeta privada, `economia-2026-12-08.md`). Kiosco con botín fijo de $ 3.500–4.600, caja fuerte con 2 sorteos (casi siempre poco, algo raro en 1 de cada ~32 golpes), reducidor que paga la etiqueta + fama, reapertura a los 3 min, pareja en fama 2 y escala de la carga lista para el contrabandista. Planilla en `docs/economia.md` y simulador `tools/economia.ps1`. Resultado: `builds/economia/hoja.png` (lo típico baja de $ 226.825 a $ 5.707 por golpe) y `builds/demo-economia.mp4` con fotos en `builds/economia/fotos/hoja-golpe.jpg`. 149 tests en verde. **Orden acordado después:** cámara, movimiento y HUD (MB.2–MB.4) → Parador (H3.2); el kit y el arte (MB.5–MB.6) pasan a hito propio después de grabar y analizar la partida del supervisor.
- **Sesión 15: MB.2, la cámara, y la auditoría del mapa, aprobadas y cargadas en la web de historial.** Propuesta aprobada (GDD §17 actualizado, sin prueba de Cinemachine). Encuadre medido (2,2 m, cabeza a 1,7 m, hombro 0,45 m, 58°), inclinación −30° a +60° con acercamiento hacia los pies al mirar arriba, sin "plan B", capas que la cámara atraviesa (Detalle: barandas, tensores y faroles del Puente, baranda de la costanera y mobiliario; Personajes: todos los cuerpos), interiores del kiosco y el banco con la cámara a 1,6 m, y retraso de 0,1 s al saltar. Comparación: `builds/camara-comparacion.jpg`; videos `builds/demo-camara-antes.mp4` y `builds/demo-camara.mp4`; fotos en `builds/camara-antes/` y `builds/camara/`. Después, a pedido del supervisor ("que no se glitchee en ningún lado"): **auditoría de todo el mapa** (`tools/auditar-mapa.ps1`): recorre a pie lo alcanzable (110.000 m², cada 25 cm) y prueba la cámara en 48 direcciones por punto, los pasos angostos, lo que se atraviesa y las marcas. Arreglado: pasillo del kiosco a 2,6 m, rendijas al costado del banco y entre los silos cerradas, troncos y furgón con choque, la cámara atraviesa las paredes invisibles, el personaje se oculta recién a 0,35 m y el plano cercano baja a 0,05 m. Quedan 27 puntos sueltos (esquinas mirando una pared a 1,2–1,5 m, 1 vista de 16). Hoja: `builds/auditoria/hoja.png`; video `builds/demo-camara.mp4` (ahora mira a los costados en el pasillo). Aprobado; en la web como "Cámara nueva y el mapa revisado entero". **Próxima tarea:** MB.3 (valores del movimiento).
- **Partida de medición pendiente (sesión 15):** el supervisor va a jugar una partida dedicada a medir lo que falta de la economía (plata por minuto solo y en grupo, gabinetes y cajas fuertes, basura y rarezas), porque en multijugador las pruebas pueden salir caóticas.
- **Próxima tarea (antes de la sesión 15):** revisar con el supervisor la lista de espera (equilibrio de la economía) y los puntos de la pausa de mejora que quedan, y volver a la hoja de ruta (H3.2, el Parador). Pendiente aparte: paso 2 de la grabación (lista de qué hacer en la partida del supervisor, que juega 15–20 min; Claude arranca y corta la grabación) y su análisis cuadro por cuadro. Dato a confirmar en una grabación: la ventanilla del banco del género tendría 3 opciones; Litoral solo tiene la de la cuenta. Ojo con la economía: con el solo en fama 4 se gana más rápido (queda para la pasada de equilibrio en espera).
- **Cómo se estudia el juego del género (sesión 12):** fuente principal, grabaciones de partidas humanas analizadas cuadro por cuadro (videos de la carpeta privada y partidas del supervisor) y guías públicas; Claude juega solo para corroborar un dato en una prueba. Ayudantes de control y capturas en `D:\Code\litoral-privado\referencia\pruebas\scripts\` (`jugar.ps1`, `teclas.ps1`, `hoja.ps1`; privado). Para salir de la base: portón de adelante en auto; cualquier borde del mapa abre la elección de destino. No se abren ni se desarman archivos del juego del género.
- **Efectos de cámara:** prendidos en el barrio (tonemapping y bloom), elegidos por el supervisor en la sesión 10 (ADR 0004).
- **Qué se reutiliza de H1:** movimiento y cámara (`PlayerCharacter`, `ShoulderCamera`), arte propio (esquina, auto, personaje; scripts en `tools/blender/`), simulación del golpe (`Litoral.Simulation/Robbery`: acción de mantener, alarma, empleado, policía) y la pantalla del robo como punto de partida de la de juego. Las escenas de prueba (PruebaRobo, PruebaArte, PruebaMovimiento) son descartables.
- **Build para probar:** `builds/Litoral-0.12.0-h2.8-2026-12-07.zip` en la PC del supervisor (descomprimir y abrir `Litoral.exe`; abre en el barrio, arriba del Puente; P mantener = pasamontañas; E / F mantener = acciones del menú junto al objeto; Tab = mochila; junto al furgón: E vender, F mantener = juntar la plata; la fama se ve abajo al centro; F1 robo, F2 esquina, F3 pista, F4 barrio), o `tools/run-windows.ps1`. El kiosco da a la peatonal (manzana 2,1); el furgón arranca en la esquina de abajo a la izquierda del kiosco (cartel naranja "REDUCIDOR" con la distancia) y cada 4 minutos se muda (también atiende en el borde oeste y en el paseo del río). Capturas: `builds/barrio/` (Unity, 11 a 15 = kiosco, 16 a 20 = reducidor), `builds/arte/barrio/` y `builds/arte/furgon/` (Blender). Videos: `builds/demo-rendicion.mp4` (rendición y parte), `builds/demo-policia.mp4` (policía IA), `builds/demo-fama.mp4`, `builds/demo-reducidor.mp4`, `builds/demo-golpe.mp4`, `builds/demo-arresto.mp4`, `builds/demo-roles.mp4`, `builds/demo-robo.mp4`, `builds/demo-movimiento.mp4`.
- **Comandos nuevos:** `tools/video-demo.ps1 -Novedades` (menú, basura, mapa y GPS, cerco y códex), `tools/modelar.ps1 -Que contenedor`, opciones del juego `-invertir-mouse`, `-abrir-opciones`. De antes: `tools/video-demo.ps1 -Golpe -Rendicion` (se rinde, lo esposan, parte en blanco y negro, reaparece). De antes: `-Golpe -Policia [-Semilla N]`, `-Golpe -Fama`, `-Golpe -Reducidor`, `-Golpe`, `-Golpe -Arresto`; opciones del juego `-registro-policia`, `-semilla-policia N`, `-sin-policia`; `tools/modelar.ps1 -Que barrio|furgon`, `tools/prueba-barrio.ps1`.
- **Maqueta de la pantalla de juego** (GDD §17) aprobada: https://claude.ai/artifact/AbQfkHNoDFdnv4GdHTutZN
- **Bloqueos:** ninguno.
- **Si aparecen más videos del género**, falta ver: golpe grande completo de bóveda, coima, construir la base colocando piezas, pelea de bandas por un comercio, producción de punta a punta, abrir la cuenta del banco, el título máximo del servidor.

## Material de referencia (fuera del repo, nunca se sube)
- Radiografía del género: `D:\Code\litoral-privado\referencia\radiografia-2026-12-07.md`.
- Video 1 (33 min) → análisis `D:\Code\litoral-privado\referencia\video-2026-12-07\analisis-video.md`.
- Video 2 (6 h 25 min) → análisis `D:\Code\litoral-privado\referencia\video6h-2026-12-07\analisis-video6h.md`, notas tramo por tramo `notas-pasada-general.md`, cuadros cada 3 s en `cuadros\` y script `planilla.sh` para armar planillas de cualquier tramo.
- Video 3 (39 min, 1080p, partida en solitario con cortes) → análisis `D:\Code\litoral-privado\referencia\video1080-2026-12-07\analisis-video1080.md`, cuadros cada 3 s en `cuadros\`, pantallas con texto en `ui\` y `planilla.sh`. Volcado al GDD 2.0.
- Investigación de roles y de vehículos del género: `D:\Code\litoral-privado\referencia\roles-2026-12-07.md` y `vehiculos-2026-12-07.md` (incluye los modelos reales de referencia para modelar, que no van al repo).
- Los videos están en `video/` dentro del repo (excluido por `.gitignore`).
- Método que funcionó: pasada general (1 foto cada 30 s) para ubicar, pasadas densas (cada 3 s) en tramos clave, y fotos a resolución completa para pantallas con texto.

## Historia del diseño
- GDD 1.0: hoja de ruta 2 a partir de la radiografía. GDD 1.1: video 1. GDD 1.2: video 2 y arte realista.
- **GDD 2.0 (sesión 6):** repaso completo con el supervisor. Criterio: **fiel al género en estructura y mecánicas**, identidad propia en nombres, textos, pantallas, números y arte. Escritorio, arte semirrealista, sin islas, Penal de inicio, Parador, roles y economía del género, trueque, Prontuario, grupo de 3, bandas de 12, vehículos por gamas argentinas.

## Decisiones de diseño del supervisor
- Todas las de la sesión 6 están en el GDD 2.0. Se mantienen de antes: jugadores IA (ADR 0002, ahora **indistinguibles** de los humanos), temporadas de 14 días, ciudades de 30–60 lugares, Unity 3D en tercera persona, ciudad inspirada en Rosario por su forma.
- Implementación: **arrancar de cero** en escritorio; el port a navegador es la **última tarea** del juego.

- H2.7 (sesión 9): **sin daño todavía**. La policía IA no lastima: en H2.7 van la rendición (manos arriba), el esposado, el parte en blanco y negro y la reaparición; el derribo queda armado y con tests en la simulación, y se prueba en juego cuando lleguen las armas (H5).

## Pausa de mejora (sesión 10, pedida por el supervisor)
Observaciones del supervisor al probar la build 0.13.0 en vivo (prioridad alta, antes de seguir con los hitos):
1. **Mapa:** apretar M y ver un mapa (aunque sea uno de prueba).
2. **Movilidad para probar:** algo para no correr todo el tiempo (teletransporte, volar o un auto de prueba).
3. **Cámara y criterio visual:** la cámara hace cosas raras (en el pasillo del kiosco parece subirse a algo; mirando hacia arriba el personaje desaparece y se ve solo cielo; en un juego decente la cámara baja y mira desde los pies). Más criterio para revisar cómo se ve. Y armar el mundo de forma **modular/editable** (piezas que se posicionan), no a mano: errores como la pared que tapaba la puerta del banco no deberían pasar.
4. **Pantalla sin repetir información:** p. ej. "¡MANOS ARRIBA!" arriba en rojo y abajo otro cartel azul con lo mismo. Mostrar solo lo importante, una vez.
Pedido de método: comparar con subagentes ambos juegos (cómo lo resuelve el del género, adaptado y sin copiar literal), con más énfasis en lo visual; después rehacer el plan como en el paso de web a escritorio. El supervisor quiere revisar los criterios de originalidad (adaptar ítems y mecánicas) en el replanteo.

## Ideas y pedidos en espera (no se tocan hasta terminar el hito actual)
- ~~Equilibrio de la economía~~: hecho y aprobado en la sesión 15 (`docs/economia.md`), en la web.

## Bitácora
### 2026-12-08 (sesión 15: auditoría del mapa)
- `Editor/Urp/MapAudit.cs` + `tools/auditar-mapa.ps1` (+ `tools/auditoria_hoja.py`): recorrido a pie desde la Entrada (escalones de 0,35 m, caídas libres, puertas pasables), cámara con la misma cuenta que el juego (`CameraArm`, sacada de `ShoulderCamera`), ancho de paso, choques de prueba para lo que se ve y no choca, y marcas a las que no se llega. Salida: `celdas.bin`, `auditoria.json`, `mapa.png`, `zonas.png`. `-Sonda x,z` anota en el log qué frena el recorrido o la cámara en un punto.
- Trampa encontrada: `RaycastAll` da un solo choque por objeto (el tablero del Puente quedaba tapado por el travesaño del pilón); el piso se busca superficie por superficie.
- Blender: `PASILLO` 2,6 m (los vecinos se reparten con el ancho viejo para no mover el barrio), tramos de frente de menos de 3 m cerrados con medianera, muro entre los silos, `Invisible_Troncos`. Unity: cajas de choque en las puertas traseras y detalles del furgón, `Invisible_` a la capa Detalle, volumen interior del kiosco 10 m, puntos del pasillo en las demos a x 8,45.
- Regla del mundo para lo que viene (`docs/MUNDO.md`): pasos de 2,4 m libres como mínimo; correr la auditoría después de cambiar el mapa.
### 2026-12-08 (sesión 15: MB.2, la cámara)
- `ShoulderCamera` rehecha en el lugar (misma interfaz): órbita alrededor de la cabeza, distancia, hombro y campo de visión medidos; límite de altura sobre los pies; choque solo con `CameraLayers.Blocking`; `InteriorVolume` (kiosco y banco); seguimiento vertical con `SmoothDamp` de 0,1 s.
- Capas nuevas en `TagManager`: 8 Detalle, 9 Personajes. Blender: piezas `Detalle_Puente` y `Detalle_Costanera` (barandas, tensores, faroles); el generador del barrio pone las capas y los volúmenes de interior.
- Demo `tools/video-demo.ps1 -Camara` (calle, baranda del Puente, pasillo y salón del kiosco) → `builds/demo-camara.mp4` y fotos en `builds/camara/`.
### 2026-12-08 (sesión 15: equilibrio de la economía)
- Simulación: `LootRoller` y `LootDraw` (plata entre mínimo y máximo y tabla de sorteo por mueble; lo usa `HeistSystem.TakeLoot`), `EconomyModel` (golpe y contenedor con las reglas del juego), fama de arranque por tamaño de grupo (`PairStartLevel`) y `CargoPriceFactor`. El reducidor paga al peso. La basura redondea el efectivo a $ 10. 149 tests en verde (13 nuevos).
- Datos: golpes versión 5 (`HeistDataBuilder.ApplyEconomy`), reducidor `PriceRate` 1, basura y fama actualizadas (assets y generadores).
- Herramientas: `tools/economia.ps1` (planilla en `builds/economia/*.json`) y `tools/economia_hoja.py` (hoja comparativa).
- Tras la primera hoja se bajó a la mitad la chance de lo raro de la caja fuerte (salía en 1 de cada 17 golpes; ahora 1 de cada ~32).
### 2026-12-08 (sesión 14: mapa, búsqueda, códex, basura y opciones)
- Simulación: `GpsRoute` (ruta más corta por el grafo de calles), `TrashSystem` (contenedores, revelado de a uno, paquetes, rellenado), pilas y rarezas en la mochila (`GridInventory`), cerco en el Paso en `PoliceSystem` (modo Block, 180 s). 136 tests en verde.
- Cliente: `BigMap` (M), `Codex` (K), `GameMenu` + `GameOptions` (Esc, guardado en PlayerPrefs), `TrashController`/`TrashHud`, inventario con doble clic, menú de clic derecho y barrido con G. Imágenes del códex en `Resources/Codex/`.
- Arte: contenedor verde en Blender (`tools/modelar.ps1 -Que contenedor`).
- Demo: `tools/video-demo.ps1 -Novedades` → `builds/demo-novedades.mp4` y fotos en `builds/novedades/`.
- Arreglos tras revisar la primera grabación: el radio para revisar un contenedor pasó de 1,8 a 2,2 m (en la demo no llegaba a abrirlo) y las marcas del rumbo (GPS y objetivo) tienen fondo propio para no pisarse con las letras.
### 2026-12-08 (sesión 14: fama según el GDD 3.0)
- Datos (`Data/Fama/Fama.asset`): venta 1 / 1,1 / 1,2 / 1,35 / 1,5; botín extra 0 / 0,1 / 0,2 / 0,35 / 0,5 (en el nivel 4 coincide con el +35 % que se ve en el género); solo arranca en 4. Tests ajustados (116 en verde).
- Pantalla: cajitas de bonos abajo al centro. Demo `-Golpe -Fama` arranca en 4 y sube a 5 en el camino; vende con +50 % (paga el 68 % de lo que vale).
### 2026-12-08 (sesión 14: cuenta del banco según el GDD 3.0)
- Comparación género / Litoral / propuesta en una imagen; el supervisor aprobó la propuesta y pidió que abrir la cuenta sea tocar E y confirmar con E, sin mantener.
- Simulación `Banking`: costo de apertura que se gasta (`OpeningCost`, $ 5.000 en `Data/Banco/Banco.asset`), pregunta de confirmación con tiempo (`ConfirmSeconds`, 8 s; se cancela si te vas, si te ponés el pasamontañas o si no confirmás), cuenta en $ 0, `Launder` como única forma de cargarla. Se sacó el trámite de mantener E y el depósito mínimo. Tests nuevos (19 del banco, 116 en total, en verde).
- Pantalla: menú de la ventanilla ("Abrir la cuenta · cuesta $ 5.000" → "¿Seguro? Confirmar · pagás $ 5.000, no se devuelve" con la barra del tiempo), aviso "¿ABRIR LA CUENTA?", tarjeta "CUENTA · $ 0 · se carga lavando". Demo `tools/video-demo.ps1 -Banco` rehecha.
### 2026-12-08 (sesión 13: grabadora y wiki contra Litoral)
- GDD 3.0 aprobado: contenido igual a la wiki del género (temporada de 7 días, bandas de 100, fama hasta +50 %, banco que se carga solo lavando, sin reparación, producción con droga, decodificadores y fusibles, y todo lo que faltaba). Hitos marcados *(3.0)*.
- Grabadora a 60 cuadros con registro de teclas y mouse sincronizado, probada con Litoral (coincide). Un ayudante viejo de teclas quedó bloqueado por el antivirus y no se usa más; las pruebas se manejan con control de pantalla.
- Comparación de toda la wiki pública del género contra Litoral: el GDD 2.0 ya cubre la mayoría; faltan sobre todo cosas chicas y concretas (llaves con nombre, objetos que se llenan robando, primera misión guiada, mapa con capas, códex, basura con plata, círculo de búsqueda, lugares especiales del Cordón).
### 2026-12-08 (sesión 12, sigue: maqueta rechazada y catálogo completo)
- El supervisor rechazó la maqueta y la dirección de arte v1: no se parece y no toma en cuenta el juego completo.
- Catálogo del juego del género armado con subagentes sobre los videos (lugares, estilo, sistemas), en la carpeta privada. Lo central: dos mundos (ciudad con ley y desierto sin ley); casi todo robo a un local sigue la misma receta (callejón con contenedor, panel de alarma junto a la puerta de servicio, puerta forzada o abierta en silencio, carga a dos manos, empleado con las manos arriba, caja y muebles revisados); un local chico lleva 1–2 min y una casa ~4; por cada minuto adentro hay ~2 de calle. A Litoral le faltan sobre todo ese callejón de servicio como receta fija, locales de relleno, un vendedor legal dentro de los robables e hitos de paisaje.
- Estilo: la maqueta se lee como juguete por árboles de esferas, asfalto azul oscuro, luz pareja con cielo gris, bisel igual en todo, autos y personajes simples, carteles planos e interiores vacíos. El brillo medio es parecido; la diferencia está en cómo está hecha cada cosa.
- Jugar en vivo con control de pantalla resultó lento (quedó encerrado en la base del desierto). Se acordó: grabar al supervisor jugando y analizar cuadro por cuadro; Claude juega solo para corroborar.
### 2026-12-07 (sesión 12, medido jugando; dirección de arte y MB rehecha)
- Claude jugó el juego del género y el nuestro, grabó la pantalla y midió con correlación de fase sobre el piso. Validación en nuestro juego: trote 4,63 m/s (código 4,6), correr 6,97 (código 7,0).
- Lo que más cambia la sensación: cámara mucho más cerca (brazo 2,3 m contra 4,26), correr más lento y solo hacia adelante, agachado útil (2,8 m/s contra 1,3), salto más bajo (0,65 m) con la cámara que lo acompaña, y poses durante las acciones.
- `docs/direccion-de-arte.md` (versión 1) y la hoja de ruta MB.1–MB.6 rehecha en `docs/pausa-de-mejora.md`, con los valores nuevos. Maqueta de la cuadra renderizada con la cámara nueva (piel del personaje opaca; antes se veía granulada de cerca).
- Hallado jugando: de espaldas contra la baranda del Puente, nuestra cámara se mete encima del personaje y lo agranda (entra en MB.2).
### 2026-12-07 (sesión 11, comparación con el género)
- Comparación visual: 20 cuadros del género y 18 nuestros (regrabados a 1080p con la build actual) en 10 situaciones; hojas lado a lado y mediciones en `D:\Code\litoral-privado\referencia\comparacion-visual-2026-12-07\` (privado). Primeros datos: nuestro juego más oscuro (0,37 contra 0,44), más frío (sombras azules), cámara más lejos (personaje ~35 % del alto contra ~45–50 %), calles sin gente ni autos e interiores vacíos; HUD con información repetida.
- El supervisor pidió priorizar lo **funcional** (físicas, animaciones, valores de referencia aplicados) sobre el brillo y la paleta, y poder abrir el juego para que Claude lo maneje: probado con control de pantalla (camina y corre con las teclas).
- Criterio de originalidad del supervisor escrito en `CLAUDE.md` (adaptar sí: ítems, cantidades, valores medidos; extraer assets o código, no); el GDD y el pedido en espera de la economía quedaron alineados.
### 2026-12-07 (sesión 10, H3.1 aprobado parcialmente; pausa)
- H3.1 aprobado parcialmente y cargado en la web (fotos de entrada, salón, cajeros y ventanilla; video del banco). El supervisor pidió una pausa de mejora antes de seguir (ver arriba).
### 2026-12-07 (sesión 10, H3.1 — interior del banco)
- El supervisor aprobó el funcionamiento del banco y pidió bajar el mínimo: ahora **$ 10.000** (media caja registradora del kiosco) y el cajero da **$ 5.000** por vez. Pidió también copiar los valores de los ítems del juego de referencia: no se puede (línea roja); quedó en espera una pasada de equilibrio con números propios.
- Banco modelado con interior (`banco_con_interior` en `tools/blender/barrio_modelo.py`): portal abierto, vestíbulo con 3 cajeros detrás de un tabique, sala de espera con bancos, columnas y macetas, mostrador con 4 ventanillas y la oficina, y la puerta redonda de la bóveda (cerrada, para los golpes grandes). El zócalo de la fachada se corta en el portal.
- Unity (`BankSceneBuilder`): empleados detrás de cada ventanilla, vidrios, pantallas de los cajeros y luces, a partir de las marcas `Banco_*`. El banco usa la ventanilla y el cajero más cercanos. Se sacaron las cajas provisorias.
- 111 tests en verde. Versión 0.13.0-h3.1. De paso: se arreglaron acentos rotos en `PlayerConfigurator.cs` (ojo: no editar archivos con `Get-Content`/`Set-Content` de PowerShell 5.1, rompen el UTF-8).
### 2026-12-07 (sesión 10, H3.1 — prueba chica del banco)
- Simulación nueva `Litoral.Simulation/Banking` (14 tests): la cuenta se abre en la ventanilla **solo como vecino**, depositando un mínimo en efectivo (trámite de mantener E, quieto); ese mínimo pasa a ser plata limpia. El cajero da plata de la cuenta en efectivo (sale sucia). La cuenta no se pierde si te arrestan. Números en `Data/Banco/Banco.asset` (mínimo $ 50.000, cajero $ 20.000 por extracción, trámite 5 s, cajero 3 s).
- En juego: ventanilla con empleado y cajero automático provisorios contra la fachada del banco (`BankSceneBuilder`), menú junto a cada uno, barra de la acción, avisos, tarjeta "CUENTA" sobre lo que llevás encima y la B del banco en el minimapa.
- Demo grabada `tools/video-demo.ps1 -Banco` → `builds/demo-banco.mp4`. 111 tests en verde. Versión 0.13.0-h3.1-prueba.
### 2026-12-07 (sesión 10, efectos de cámara)
- El supervisor vio otra vez la comparación (`builds/efectos/`) y eligió **con efectos**. El volumen del barrio queda en peso 1; la comparación se rehace con `-sin-efectos <carpeta>`. ADR 0004. Escena regenerada, tests en verde, build nueva.
### 2026-12-07 (sesión 9, repaso de la lista de espera)
- Animaciones de costado y para atrás: van en H5.1 (combate). Efectos de cámara: se sacaron las capturas comparadas (`builds/efectos/`); queda la elección del supervisor para la próxima sesión.
### 2026-12-07 (sesión 9, cierre de H2)
- H2.8 aprobado y cargado en la web (fotos de alarma, persecución y reducidor; video del golpe con la pantalla nueva). **H2 cerrado.** Queda revisar la lista de espera antes de H3.
### 2026-12-07 (sesión 9, H2.8 — pantalla de juego)
- Nueva pantalla según la maqueta (`Client/Pantalla/`): `GameHud` dibuja todo lo fijo (minimapa, rumbo, avisos, objetivo, datos del golpe y del reducidor, registro de avisos con hora, vida, ayuda con H, rol/modo/fama, encima, ranuras y mochila, barra de la acción larga); `HudKit` tiene la pantalla virtual de 900 de alto (escala con la ventana), paneles redondeados y las fuentes; `ObjectMenu` es el menú junto al objeto (golpe y reducidor).
- Los paneles viejos quedaron solo con lo que va sobre la escena: menú del golpe, cartel y menú del reducidor, "!" / "?" sobre los policías y el parte (restilizado). `NeighborhoodHud` quedó solo para la captura del mouse; se borró `FameHud`.
- Fuentes Archivo y Archivo Narrow (OFL, bajadas de google/fonts con permiso del supervisor), registradas en `docs/LICENCIAS.md`.
- Arreglos en el camino: el alto de los textos largos se calcula a mano (el de Unity contaba una línea), la flecha del minimapa giraba alrededor del punto equivocado, el objetivo y el rumbo apuntan al reducidor cuando llevás objetos lejos del kiosco.
- 97 tests en verde; build 0.12.0-h2.8; videos de policía, reducidor y rendición regrabados; hoja `builds/h2-8-pantalla.jpg`.
### 2026-12-07 (sesión 9, cierre H2.7)
- H2.7 aprobado por el supervisor (vio el video y la hoja paso a paso) y cargado en la web de historial. Se pasa a H2.8.
### 2026-12-07 (sesión 9, H2.7 — rendición, esposado y parte)
- El supervisor decidió **sin daño todavía**: la policía IA no lastima hasta que lleguen las armas (H5).
- Simulación nueva `Litoral.Simulation/Custody` (con tests): vida, rendirse (X mantenida, quieto; X otra vez baja las manos), derribo con contador (rendirse desde el piso, que te levanten o caer), esposado, parte (motivo, efectivo, objetos, fama) y elegir dónde reaparecer (base si tiene, Parador) con cuenta regresiva y elección automática. Números en `Data/Custodia/Custodia.asset`.
- La policía va directo a esposar a un ladrón rendido o en el piso que vea (sin la demora de "darse cuenta").
- En juego: barras "Levantando las manos" y "TE ESTÁN ESPOSANDO", cartel "MANOS ARRIBA", parte con la imagen en blanco y negro y reaparición. El Parador es provisorio (el Puente, del lado del Cordón) hasta H3.
- Se encendió el post-procesado del renderizador (estaba apagado desde el arranque); el perfil del barrio queda apagado para no cambiar el aspecto (ver "en espera").
- Tests: 97 en verde. Video `builds/demo-rendicion.mp4`. Versión 0.11.0-h2.7.
### 2026-12-07 (sesión 9, cierre H2.6)
- H2.6 aprobado por el supervisor y cargado en la web de historial. Se pasa a H2.7.
### 2026-12-07 (sesión 9, H2.6 — policía IA)
- El supervisor aprobó la web de historial y pidió seguir con H2.6.
- Simulación nueva `Litoral.Simulation/Police` (sin Unity, con tests): calles como grilla de esquinas con camino más corto, patrullas que caminan de esquina en esquina, aviso por radio con demora (la fama la acorta), patrulla más cercana más un refuerzo de la comisaría, vista en cono con distancia (agachado se ve menos), persecución corriendo, búsqueda donde lo vieron por última vez, arresto al alcanzarlo y vuelta a patrullar. Los números están en `Data/Policia/Policia.asset`.
- Decisión de diseño (dato `ChaseAnyRobber`, se puede cambiar): la patrulla persigue a cualquier ladrón enmascarado que vea, no solo al del golpe denunciado. La forma de escaparse es **cortar la línea de vista** (doblar una esquina, meterse en algún lado o agacharse) y alejarse.
- El golpe ya no decide la llegada ni el arresto: lo hace la policía. Escaparse de un golpe exige que nadie te persiga ni te busque.
- Arreglos en el camino: los bolardos de la peatonal quedaron centrados (dejaban un poste en el medio, donde caminan las patrullas); el policía detecta que está trabado por lo que avanza, no por la velocidad; y hasta la puerta del local va por las calles, no en línea recta contra las manzanas.
- Las demos viejas del golpe, del reducidor y de la fama corren con `-sin-policia` para no cambiar.
- Tests: 87 en verde. Video `builds/demo-policia.mp4`. Versión 0.10.0-h2.6.
### 2026-12-07 (sesión 9, web de historial)
- H2.5 aprobado por el supervisor. Con su permiso, Claude borró la rama vieja `gh-pages` de GitHub (restos de la etapa web).
- Pedido nuevo, antes de H2.6: una web estática que funcione como historial del proyecto (porcentaje de avance, hito por hito, capturas y videos) para mostrar a sus amigos.
- Web en `sitio/` (HTML, CSS y JS sin dependencias): portada con el porcentaje (tareas terminadas sobre el total de la hoja de ruta: 13 de 63 = 21 %), tira de hitos H0–H12, "lo último" y "lo que viene", y cada hito con sus tareas, textos para amigos, fotos (se agrandan al tocarlas) y videos. Contenido en `sitio/datos.js`; medios (17 MB: imágenes a 1280 y videos a 960 × 540) con `tools/sitio-medios.ps1`. Los medios de `sitio/` van fuera de LFS, porque GitHub Pages no sirve archivos de LFS. Probada en PC y celular.
- Con permiso del supervisor se activó GitHub Pages (publicación por GitHub Actions, `.github/workflows/sitio.yml`): la web está en https://giovaglucho.github.io/litoral/ y se vuelve a publicar sola cada vez que cambia `sitio/`.
### 2026-12-07 (sesión 9, H2.5 — fama de 5 niveles)
- H2.4 aprobado por el supervisor.
- Simulación `Litoral.Simulation/Fame` (C# puro): `FameSystem` con 5 niveles; suma puntos por segundo siendo ladrón en la Ciudad y un empujón al escaparse de un golpe con algo encima; dejar de ser ladrón o caer arrestado la vuelve al nivel de arranque (solo 3, grupo 1). Cada nivel da un factor de precio del reducidor, una chance de objeto extra al abrir un mueble y un factor del tiempo de respuesta de la policía.
- Golpes: `HeistState` tiene su propio azar con semilla (determinista, se puede fijar con `-semilla N`); al abrir un mueble, según la fama, puede aparecer un objeto extra de una lista (`GolpesChicos.asset` versión 3: cadenita de oro, perfume importado, parlante portátil, tablet). La policía sale antes con más fama. Reducidor: el precio se multiplica por el factor de la fama (redondeado a $ 100).
- Datos en `Data/Fama/Fama.asset` (puntos por nivel 0 / 120 / 300 / 600 / 1020, 1 punto por segundo, +90 al escaparse; reducidor +0 / 5 / 12 / 20 / 30 %; extra 0 / 10 / 20 / 30 / 40 %; policía 0 / 5 / 12 / 20 / 30 % más rápida). Números propios, a ajustar jugando.
- Pantalla: panel abajo al centro (SOLO · FAMA n/5, cinco casillas, barra al próximo nivel y qué da); aviso dorado "FAMA N" al subir; aviso "¡ALGO MÁS! (POR TU FAMA)"; la ventana del reducidor dice cuánto paga con la fama. Los menús junto a los objetos ya no tapan el panel de la fama.
- 6 tests nuevos, **79/79 en verde**. Arreglo: un bloque de tests repetido en `HeistSystemTests`.
- Demo `-demo-golpe -reducidor -fama-puntos 599 -semilla 1` (`tools/video-demo.ps1 -Golpe -Fama`, 94 s): sube a fama 4 en la vereda, la primera vitrina trae una cadenita de oro (con fama 3 no habría salido), paga el 54 % y termina con $ 114.100 encima (sin fama: $ 89.700).
### 2026-12-07 (sesión 9, H2.4 — mochila en grilla y reducidor)
- H2.3 aprobado por el supervisor.
- Simulación `Litoral.Simulation/Inventory` (C# puro): `GridInventory` (la misma grilla para mochila, muebles, baúl y compradores: objetos de varias celdas, girar, mover dentro de la grilla o a otra, pasar rápido, pasar todo), `Backpack` (efectivo aparte + grilla) y `LootItem` con tamaño. Reemplaza a `LootBag`.
- Golpes: al abrir un mueble la plata va directo al bolsillo y los objetos quedan en la grilla del mueble, que se abre sola; el mueble abierto ofrece "Revisar lo que quedó"; alejarse la cierra; el arresto vacía la mochila.
- Simulación `Litoral.Simulation/Fencing`: `FenceSystem` (vender solo como ladrón o en el Cordón; paga una parte del valor sobre la mesa; juntar la plata es una acción de mantener que se cancela al moverse; lo no vendido vuelve a la mochila; la camioneta se muda cada tanto, nunca en la cara del jugador ni con plata sobre la mesa). 11 tests nuevos, **73/73 en verde**.
- Datos: `GolpesChicos.asset` pasa a la versión 2 (mochila 5 × 3, tamaño de cada objeto y de cada mueble, una notebook de 3 × 2 en el gabinete para que no entre todo); `Data/Reducidor/Reducidor.asset` (paga el 45 %, 4 s para juntar, se muda cada 240 s si estás a más de 70 m, nombres de los lugares).
- Arte: furgón utilitario propio en Blender (`tools/blender/furgon_utilitario.py` + `furgon.py`: caja de carga hueca con las puertas de atrás abiertas, cajas, mesa plegable; desgaste horneado como el auto) → `Art/Propio/Vehiculos/Furgon`. En Unity: `FenceSceneBuilder` (furgón, reducidor, fajos de plata, tres lugares desde las marcas `Reducidor_1..3`).
- Pantalla: ventanas de grilla (`InventoryUi`: mueble + mochila, mochila sola con Tab, mochila + lo ofrecido al reducidor; arrastrar, clic derecho, R, "Tomar todo", "Vender"); cartel del reducidor con la distancia y dónde atiende; menú junto a la mesa con la barra de juntar la plata; con una ventana abierta el mouse se suelta y los avisos van abajo.
- Demo `-demo-golpe -reducidor` (90 s): abre dos vitrinas y el gabinete en silencio, la mochila queda llena y un encendedor no entra; se escapa, vende todo ($ 185.000 de valor → paga $ 83.300) y junta la plata.
### 2026-12-07 (sesión 9, H2.3 — golpes chicos)
- H2.2 aprobado por el supervisor.
- Simulación `Litoral.Simulation/Heists` (C# puro, 12 tests nuevos, 62/62 en verde): `HeistSystem` con menú de 1 a 3 acciones junto al objeto (Iniciar → Completar / Cancelar); panel de alarma (manipular: lento y sin ruido; romper: rápido pero un vecino avisa); puerta de servicio (forzar: salta la alarma con cuenta regresiva; ganzúa: lenta y silenciosa); la puerta de adelante está abierta (no salta la alarma, pero te ven); empleados que levantan las manos si se les apunta o aprietan el botón de pánico; clientes al piso o que salen corriendo a avisar (se quedan duros un momento: si se les apunta, se tiran al piso); caja, vitrinas (romper el vidrio salta la alarma; forzar la cerradura no), gabinete y caja fuerte con llave (la tiene el encargado: hay que apuntarle y pedírsela; el taladro queda para más adelante). Solo el ladrón puede robar. Policía de H1 generalizada (`PoliceBrain`); escape o arresto (se pierde lo que se lleva encima); el local vuelve a abrir. Lo robado va a una lista simple (`LootBag`) hasta la mochila en grilla de H2.4.
- Kiosco del barrio con interior: cascarón hueco en Blender (`local_con_interior` en `barrio_modelo.py`: salón, depósito, pasillo lateral con la puerta de servicio, marcas de ejes) y muebles, puertas, personas y marcas en Unity (`KioskInteriorBuilder`). Datos en `Data/Golpes/GolpesChicos.asset` (tiempos y botín de cada mueble, números propios).
- Pantalla: menú junto al objeto con E / F y barra, estado del golpe (alarma, policía, llave), lo que llevás encima y avisos verdes o rojos. Arrestado: queda esposado unos segundos y reaparece en el Puente (provisorio hasta H2.7). Arreglo: reaparecer o teletransportarse ahora avisa bien si se entra o se sale de la Ciudad (`PassMonitor.Teleport`).
- Demos `-demo-golpe` (golpe limpio, $ 207.200) y `-demo-golpe -arresto`.
### 2026-12-07 (sesión 9, H2.2 — roles vecino y ladrón)
- Simulación `Litoral.Simulation/Roles` (`PlayerRole`, C# puro, 8 tests nuevos, 50/50 en verde): en el Cordón no hay roles; entrar a cara descubierta = vecino; ponerse el pasamontañas en la Ciudad (acción de mantener, 1,6 s, se cancela al moverse) = ladrón; sacárselo no alcanza; solo salir de la Ciudad termina el rol; entrar con el pasamontañas puesto = entrar como ladrón. Ya expone qué puede hacer cada rol (robar, armas, cuenta del banco, si la policía lo puede dañar, desconectarse = caer) para las tareas que siguen.
- Pasamontañas propio en Blender (`personaje.py`, misma técnica que la ropa: hereda los huesos), con ranura para los ojos; en Unity se muestra al ponérselo y oculta el pelo. Datos en `Data/Roles/Roles.asset`.
- Pantalla: panel de zona y rol (LA CIUDAD · VECINO / LADRÓN, EL CORDÓN · SIN ROL), avisos y barra del pasamontañas. Demo grabada `-demo-roles` → `builds/demo-roles.mp4`. Arreglo: `-demo-robo` volvía a abrir en el barrio; ahora va al robo.
### 2026-12-07 (sesión 9, cierre H2.1)
- H2.1 aprobado por el supervisor. Próximo: H2.2.
### 2026-12-07 (sesión 9, H2.1 — barrio de prueba)
- Maqueta aprobada. Barrio generado por scripts: `tools/blender/barrio.py` + `barrio_modelo.py` (≈1 millón de triángulos, 21 marcas `Marca_*` para el juego) → `Art/Propio/Ciudad/Barrio`; escena `Barrio` con `NeighborhoodSceneBuilder` (río, sol, niebla, jugador en el Puente). El juego ahora abre ahí.
- 4 × 4 manzanas con ochavas, peatonal, plaza, avenida, Costanera con parque, barranca, escaleras, paseo bajo y Monumento genérico; comisaría, Banco Ribereño (cerrado hasta H3), playa de estacionamiento y silos; seis comercios (kiosco, almacén, farmacia, electro, estación, bar); muros invisibles en los bordes.
- **Paso de salida = el Puente**: pórtico con carteles y línea pintada. Simulación `CityPass`/`PassWatcher` (C# puro, 6 tests nuevos, 42/42 en verde). El HUD muestra la zona (LA CIUDAD / EL CORDÓN) y un aviso al cruzar. 60 FPS con vsync en la PC.
### 2026-12-07 (sesión 9, arranque de H2)
- Repaso de la lista de espera al cerrar H1: animaciones de costado y para atrás se hacen propias (no en H2); restos web se borran. Se sacó la regla del firewall del puerto 8080. La API de GitHub no deja desactivar Pages; se baja borrando la rama `gh-pages` (pendiente, la borra el supervisor).
- H2.1: maqueta 2D del plano (dos láminas) para aprobar: https://claude.ai/artifact/9e3Hmbe89QumVAuDNKFUtt. Propuesta del barrio de prueba: 4 × 4 manzanas de 80 m (calles de 10 m) + Costanera con el Monumento y la barranca + el Puente como Paso de salida; unos 450 × 420 m. Seis comercios para golpes chicos, comisaría con ronda de patrullero, 3 lugares del reducidor; banco, playa de estacionamiento y silos cerrados hasta su hito.
### 2026-12-07 (sesión 8, cierre H1)
- H1.3 aprobado. El supervisor decide **seguir con este estilo** ("si más adelante no lo veo bien, lo modificamos"). H1 cerrado. Próximo: H2.1.
### 2026-12-07 (sesión 8, H1.3 — robo al kiosco)
- Simulación del golpe chico en `Litoral.Simulation/Robbery` (sin Unity, 12 tests nuevos, 36/36 en verde): panel de alarma afuera (mantener E 6 s lo desactiva), entrar sin desactivarlo arranca una cuenta de 12 s, el empleado levanta las manos si se lo apunta en sus primeros 4 s (si no, aprieta el botón de pánico), caja registradora (mantener E 5 s quieto, $ 18.500), policía IA que llega a los 15 s del aviso, corre a la puerta y persigue; arresto si te alcanza 1 s, escape a 45 m del kiosco y 22 m del policía. Números en `Data/Robo/GolpeKiosco.asset`.
- Escena `PruebaRobo` generada por script (`RobberyTestSceneBuilder`): la cuadra al este de la esquina con un kiosco con interior (mostrador, caja con cajón, estantes, heladera), panel con luz verde/naranja/roja, empleado y policía (el mismo personaje con ropa teñida; modelos propios de cada rol quedan para más adelante), sonidos generados (timbre, sirena, clic) y pantalla con avisos, estado del golpe y barra de progreso. Es la primera escena del juego; F1/F2/F3 cambian entre robo, esquina y pista.
- Pose de manos arriba armada con músculos del esqueleto humanoide (capa "Brazos" del Animator); la usa el empleado y el ladrón cuando lo arrestan.
- Demo grabada (`tools/video-demo.ps1 -Robo` → `builds/demo-robo.mp4`, 43 s): entra sin tocar el panel, controla al empleado, abre la caja, sale, ve llegar al policía y se escapa. Capturas del editor con `tools/prueba-robo.ps1` → `builds/robo/`.
- Aprendido: `EditorSceneManager.NewScene` descarga los assets sin usar; los datos se cargan después de crear la escena o quedan referencias vacías.
### 2026-12-07 (sesión 8, cierre H1.2)
- H1.2 aprobado por el supervisor (auto, esquina y personaje). Supervisor: se descarta la medición en notebook (la suya no corre el juego); por ahora solo se prueba en su PC. Cuando consiga un equipo más modesto, se mide con `Medir FPS.bat`.
### 2026-12-07 (sesión 8, H1.2 — prueba chica del auto)
- Blender 5.3 portátil oficial (zip de blender.org, suma de control verificada) en `D:\Code\herramientas\blender-5.3.0-windows-x64\` (fuera del repo). El de la Microsoft Store no acepta scripts por consola.
- `tools/blender-common.ps1` (busca Blender; `LITORAL_BLENDER` para otra ruta) y `tools/modelar.ps1 -Que auto` (genera el modelo y 8 vistas en `builds/arte/auto/`, más una hoja con todas).
- `tools/blender/auto_gama_baja.py`: hatchback chico de 3 puertas, fines de los 70 a los 90, todo paramétrico: carrocería por cortes transversales con juntas de puertas, capó y portón; pasarruedas; vidrios; interior (tablero, volante a la izquierda, butacas, banqueta); ruedas 145/80 R13 con llanta de chapa; paragolpes de goma, ópticas rectangulares, parrilla de listones, patentes lisas. Sin logos. ~19.000 triángulos.
- Supervisor: "seguí así". Desgaste procedural (`tools/blender/desgaste.py`: óxido en bordes y zócalos, pintura saltada, rayones, sol arriba, tierra en rincones, abolladuras) horneado con Cycles en la RTX 5060 (`horneado.py`): 4 texturas de 2048 (color, máscara de lisura, normales, oclusión). `modelar.ps1 -Que auto` tarda ~3 min y exporta FBX + texturas + JSON de materiales a `game/Assets/Litoral/Art/Propio/Vehiculos/AutoGamaBaja/`.
- Unity: `OwnArtImporter` (arma materiales URP desde el JSON, los asigna al FBX y endereza el modelo solo), escena `PruebaArte` y capturas desde el editor con `tools/prueba-arte.ps1` → `builds/arte/unity/`.
- Calidad de escritorio en URP: sombras de 4096 en 4 cascadas hasta 80 m, suaves, MSAA x4.
- Esquina con ochava (`tools/blender/esquina.py` + `texturas_ciudad.py` + `ciudad.py`, `modelar.ps1 -Que esquina`): cruce de dos calles con cordón, baldosas, rampas, 4 manzanas con kiosco, almacén, edificio, casa antigua y casa de ladrillo; persianas, rejas, balcones, tanques, árboles, faroles, semáforos, contenedores. 10 texturas repetibles propias (asfalto, baldosa, revoque, ladrillo, hormigón, madera, chapa, celosía, corteza, follaje) y carteles con nombres inventados. ~67.000 triángulos, 40 materiales. Exporta a `game/Assets/Litoral/Art/Propio/Ciudad/Esquina/`.
- Arreglado: los materiales con textura salían blancos en Unity (las reimportaciones de texturas pisaban la reasignación de materiales del FBX; ahora se arman todos antes de reasignar).
- Medición de FPS: el juego arranca en `PruebaArte` y da una vuelta de 70 s con la cámara (`ArtBenchmark`; R repite, Tab cámara libre, Esc sale). Con `-benchmark` sale solo y escribe `resultado-fps.txt` junto al exe. `tools/medir-fps.ps1` en esta PC; en la build va `Medir FPS.bat` (doble clic y abre el resultado). Cálculo en `Litoral.Simulation.Diagnostics.FrameTimeStats` (4 tests nuevos, 24 en verde).
- **Resultado en la PC del supervisor** (RTX 5060, Ryzen 5 4500, 16 GB, 1920×1080 pantalla completa, sin límite): promedio ~800 FPS, 1 % más lento ~450 FPS.
- MPFB 2.0.18 (complemento de Blender para cuerpos humanos; herramienta GPL, lo que exporta es CC0) instalado en el Blender portátil con permiso del supervisor. Prueba sin ventana OK (cuerpo de ~37.000 triángulos + esqueleto "game_engine" de 53 huesos). Falta: el paquete de piel/ojos/pelo CC0 (267 MB) necesita permiso aparte.
- Build 0.3.0-h1.2 y `builds/Litoral-0.3.0-h1.2-2026-12-07.zip` (59,9 MB) para medir en la notebook.
- Supervisor: "sí, bajalo". Paquete CC0 de MakeHuman (piel, ojos, cejas, pelo; 267 MB, suma SHA256 B542127A…0107) instalado en la carpeta de datos de MPFB, fuera del repo. Registrado en `docs/LICENCIAS.md`.
- Personaje vestido (`tools/blender/personaje.py`, `modelar.ps1 -Que personaje`, ~2 min): varón adulto de MPFB (malla simplificada, esqueleto "game_engine") con ropa propia hecha por script: remera y jean salen de la zona del cuerpo que cubren (infladas, suavizadas, con borde y el mismo pesado de huesos); zapatillas de lona armadas por cortes alrededor del pie. Se borra la piel tapada por la ropa. Texturas de tela horneadas en un solo juego de 2048. ~30.000 triángulos en total.
- Unity: el personaje entra como humanoide y reemplaza al provisorio de Quaternius en todas las escenas (mismas animaciones). Dos personas paradas en la vereda del kiosco de `PruebaArte`; capturas 06 y 07.
- FPS con los dos personajes: promedio ~640, 1 % más lento ~240 (antes ~800/450 sin gente). Sigue sobrando margen.
- Arreglado: `video-demo.ps1` volvió a andar (con `-demo` el juego salta a la pista de movimiento, que ahora es la segunda escena).
- Para mejorar más adelante (no bloquea): escote algo profundo, árboles con hojas en tarjetas, más variedad de personajes.
### 2026-12-07 (sesión 7, cierre H1.1)
- H1.1 aprobado por el supervisor.
### 2026-12-07 (sesión 7, H1.1)
- Pedido del supervisor: H1.1 **de cero e igual al género**. Se borró el movimiento viejo y se escribió nuevo:
  - Simulación (`Litoral.Simulation.Characters`): orden por tick (`CharacterInput`), estado, `CharacterMovementSystem` (trotar por defecto, Shift correr, Alt caminar, C/Ctrl agacharse, Espacio saltar, clic derecho apuntar), el cuerpo gira hacia donde camina y apuntando mira a la cámara; choques a través de `ICharacterCollision`. 20 tests en verde (16 nuevos de movimiento y 1 nuevo del reloj).
  - Cliente: personaje que interpola entre ticks, choques con `CharacterController`, animaciones con ritmo ajustado a la velocidad (sin patinar), cámara al hombro (Q cambia de hombro, apuntar acerca la cámara, se acerca ante paredes y baja bajo techos bajos, oculta al personaje si queda pegada).
  - Personaje provisorio con animaciones reales: paquetes CC0 de Quaternius (descargados con permiso del supervisor, registrados en `docs/LICENCIAS.md`). Se ve en ropa interior: la ropa llega con el personaje propio de H1.2.
  - Escena `PruebaMovimiento` generada por script: andamio bajo (pasar agachado), valla (saltar), tramo con columnas para correr, escalones, rampa a plataforma, pared.
  - Velocidades propias en `Data/Personajes/MovimientoAPie.asset`: caminar 1,5 · trotar 4,6 · correr 7,0 · agachado 1,3 · apuntando 2,0 m/s; salto ~0,8 m.
  - `tools/video-demo.ps1`: el juego recorre la pista solo y arma un video (`builds/demo-movimiento.mp4`, 27 s).
- La escena de arranque de H0 se reemplazó por la prueba de movimiento. Versión `0.2.0-h1.1`.
### 2026-12-07 (sesión 7, cierre H0)
- H0 aprobado por el supervisor.
### 2026-12-07 (sesión 7, H0)
- Etapa web archivada en la etiqueta git `etapa-web` (costanera, muñeco, cámara al hombro, build web, GitHub Pages, red de casa) y sacada de la rama principal.
- Proyecto Unity 6 nuevo para **Windows**, desde cero: `ProjectSettings/` y `Packages/` generados por `tools/setup-project.ps1` con un manifiesto mínimo (URP 17.6, Test Framework 1.8, uGUI y módulos). Todo el código propio en `game/Assets/Litoral/` (Simulation, Client, Editor, Tests, Data, Scenes, Settings).
- Reutilizados: reloj de 30 Hz, motor de movimiento y sus 13 tests (13/13 en verde), valores de movimiento a pie.
- Escena de arranque generada por código: nombre, versión `0.1.0-h0`, reloj de la simulación corriendo, Esc para salir. Ventana de 1280×720 redimensionable.
- Scripts nuevos: `build-windows.ps1` (~1,5 min), `run-windows.ps1` (con `-Captura` saca una foto y se cierra), `publish-build.ps1` (zip de 37 MB en `builds/`, no se sube).
- ADR 0003 (escritorio primero, navegador al final); `CLAUDE.md` y `README.md` actualizados.
### 2026-12-07 (sesión 6, diseño)
- Análisis del video 3 (39 min, 1080p, partida en solitario): defensa de base perdida, colecciones, eventos con reloj, pago del reducidor sobre la mesa, elección de dónde reaparecer, contenedores para esconderse. Guardado fuera del repo.
- Investigación de qué puede hacer cada rol y de los vehículos del género (fuera del repo).
- Repaso completo del GDD con el supervisor, sección por sección y con opciones: **GDD 2.0**, **hoja de ruta 3** y `MUNDO.md` 2.0 aprobados. Cambios grandes: escritorio desde ya y arrancar de cero; arte semirrealista; sin islas; Penal y Parador; roles, golpes grandes, economía y bases con las reglas del género; Prontuario; vehículos por gamas argentinas con marcas inventadas. Maqueta de la pantalla de juego y del inventario aprobada. No se tocó código.
### 2026-12-07 (sesión 5, cierre)
- Sesión de diseño: GDD 1.0 → 1.2, `docs/MUNDO.md`, hoja de ruta 2 (H0–H12), ADR 0002 (jugadores IA), análisis de dos videos del género. No se tocó código. Todo subido.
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
