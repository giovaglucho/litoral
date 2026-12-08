# Pausa de mejora (después de H3.1) — diagnóstico y plan nuevo

> Propuesta para que el supervisor apruebe. Mientras no se apruebe, el Parador (H3.2) queda en pausa.
>
> **2026-12-08:** el supervisor rechazó la maqueta y la dirección de arte de la sesión 12 porque no toman en cuenta el juego completo. La hoja de ruta MB.1–MB.6 de abajo se revisa después del catálogo completo y del análisis de las partidas grabadas (ver `docs/ESTADO.md`).

## Qué vio el supervisor al jugar la build 0.13.0

1. **No hay mapa.** Sin la M no hay forma de ubicarse.
2. **Moverse cuesta demasiado.** Probar algo lleva minutos de caminata. De la entrada al kiosco hay unos 750 m, casi 3 minutos, y al reaparecer se vuelve a la entrada.
3. **La cámara falla.** En el pasillo del kiosco queda pegada a la pared o mira de frente. Al mirar hacia arriba salta, el personaje sale de cuadro y solo se ve cielo. Además, el mundo tiene errores de armado a mano, como la pared que tapaba la puerta del banco.
4. **El HUD repite cosas.** Al rendirse aparecen a la vez un cartel rojo "¡MANOS ARRIBA!", una franja azul con lo mismo, la tarjeta de objetivo y el registro.

## Diagnóstico (revisión de nuestro propio código)

### Cámara

**Por qué se pierde el personaje al mirar arriba.** Con la cámara inclinada hacia arriba, el brazo que la sostiene apunta bajo el piso. Un "plan B" la sube de golpe a 1,6 m, pero conserva el ángulo, y por eso el personaje sale del cuadro.

**El arreglo.** Inclinación limitada. El brazo se acorta y baja hacia los pies cuando mirás arriba, sin dejar de apuntar al personaje. El plan B se elimina.

**Por qué choca en el pasillo.** Hay tres causas:
- el pasillo mide 1,68 m y no entra la cámara al hombro;
- la cámara choca contra todo, incluidas rejas y plantas;
- cada malla tiene su propio colisionador.

**El arreglo.** Pasillos de 2 m o más, colisionadores simples por capas (la cámara ignora los detalles) y cámara más cerca en interiores.

### HUD

| Dato | Veces que aparece hoy |
|---|---|
| Rendición | 4 |
| Persecución | 4 |
| Búsqueda | 3 |
| Reloj de alarma o policía | 3 |
| Distancia al reducidor | 4 |
| Barras de progreso a la vez | 2 |

**Bug:** si llegan dos avisos en el mismo instante, uno se pierde.

**Relleno fijo:** FPS, "BARRIO DE PRUEBA", ranuras vacías y textos de ayuda que no cambian.

**Regla nueva: un dato, un lugar.**
- Un solo cartel grande a la vez, con una cola de avisos.
- El estado se muestra con un ícono chico.
- Una sola barra de acción, abajo al centro.
- Menús pegados al objeto, con las opciones que no se pueden usar en gris y el motivo en rojo.

### Mundo

El barrio se modela entero en Blender y se ubica con marcas. Cada cambio obliga a retocar geometría a mano, y ahí aparecen los errores: zócalos que tapan puertas, pasillos angostos o una camioneta estacionada sobre la senda peatonal.

**La propuesta:**
- Un **kit de piezas** sobre una grilla de 1 m (paredes, vanos, esquinas, mostradores) con medidas generosas: planta baja de 4 m, puerta de 1,5 × 2,6 m y pasillos de 2 m o más.
- Los edificios se escriben como **datos**: un plano de cada piso en texto. Un **generador** los arma.
- **Validadores automáticos** antes de cada entrega:
  - comprueban que ninguna puerta esté tapada;
  - recorren el camino de la entrada a cada lugar;
  - verifican que la cámara entre en cada pasillo;
  - generan una hoja de capturas.
- Un **visor de planos** en la web, para que el supervisor vea y pida cambios "moviendo bloques".

## Cómo se juega hoy, medido (sesión 12)

Claude jugó y grabó el juego y midió cuadro a cuadro las mismas pruebas que en un juego del género (trotar, correr, agacharse, saltar, frenar, darse vuelta). El método se validó con nuestro propio juego: midió **4,63 m/s** de trote y **6,97** corriendo, contra 4,6 y 7,0 del código. La hoja comparativa queda en la carpeta privada; acá van solo nuestros valores nuevos.

| Qué | Hoy | Nuevo |
|---|---|---|
| Cámara: brazo / punto que sigue / hombro / campo de visión | 4,26 m / 1,95 m / 0,6 m / 60° | **2,3 m / 1,7 m / 0,5 m / 58°** |
| Personaje en pantalla | un tercio del alto | **más de la mitad** (cambia el GDD §17, pendiente de OK) |
| Cámara al saltar | rígida | sigue con ≈ 0,1 s de retraso |
| Trote (paso normal) | 4,6 m/s | **4,0 m/s** |
| Correr (Shift) | 7,0 m/s para cualquier lado | **5,9 m/s, solo hacia adelante** (±45°) |
| Hacia la cámara (para atrás) | igual que adelante | **0,85 ×** |
| Agachado | 1,3 m/s | **2,8 m/s**, arranque pesado (≈ 1 s) |
| Arrancar dándose vuelta | 0,23 s siempre | primero gira el cuerpo: ≈ 0,6 s |
| Frenar / dar la vuelta de golpe | 0,2–0,3 s / 0,43 s | igual (ya está bien) |
| Salto | 0,90 m, 0,63 s, gravedad 18 | **0,65 m, 0,65 s** (impulso 4,0 m/s, gravedad 12,3) |
| Aterrizaje | sin respuesta | hundida de 0,3 s, sonido y un toque de cámara |
| Policía corriendo | 7,2 m/s | **6,0 m/s** (apenas más que el jugador) |
| Ponerse la máscara | 1,6 s sin animación | **3,0 s** con animación |
| Forzar puerta o caja | 2,5 s / 5 s, parado | **3 s**, en cuclillas |
| Panel de alarma | 7 s | **5 s**, arrodillado |
| Revisar un mueble | 4 s | **1,6 s** |
| Sacar objetos o juntar plata | todo de una vez | **0,75 s por objeto** |
| Romper una vitrina | 1,2 s, el vidrio desaparece | **golpe de 0,25 s** y el vidrio estalla en pedazos |
| Cuenta de la alarma | 15 s | **10 s** |
| Esposar | 1 s cerca y corte | **2,5 s** con animación |
| Paso a blanco y negro | 0,6 s | **0,25 s** |

Lo visual (escala, formas, luz, calle llena, HUD) está en `docs/direccion-de-arte.md`, con la maqueta de una cuadra en `builds/arte/maqueta-cuadra/`.

## Hoja de ruta: "Versión mejorada" (MB), rehecha con lo medido

Cada paso termina con algo visible y **medido jugando**: Claude juega la build, graba, mide y muestra la hoja antes/después.

| Paso | Qué | Cómo se ve |
|---|---|---|
| **MB.1** Herramientas de prueba | Mapa con M (guía de calles en 2D, con lugares y nombres). En modo prueba: clic en el mapa para teletransportarse, vuelo libre con V y reaparición en el punto seguro más cercano. Además, un **canal de órdenes de prueba** (archivo o argumentos) para que Claude lleve al personaje a un lugar y repita pruebas de movimiento iguales cada vez. | Video usando el mapa y teletransportándose |
| **MB.2** Cámara nueva | Encuadre medido (brazo 2,3 m, 58°), inclinación de −20° a +50° con el brazo que baja hacia los pies, colisión solo contra lo grande (rejas, barandas y plantas se vuelven semitransparentes), encuadre interior por volumen, sin "plan B", seguimiento del salto. Prueba chica contra Cinemachine 3 antes de decidir (ADR 0005). | Video mirando arriba y abajo, de espaldas contra la baranda del puente, en el pasillo y adentro del kiosco |
| **MB.3** Moverse, saltar y actuar | Los valores nuevos de la tabla (en los datos, no en el código), correr solo hacia adelante, salto nuevo con la animación recortada, aterrizaje, pose durante las acciones (en cuclillas, arrodillado, golpe) con clips CC0 que ya tenemos, tiempos de acciones nuevos, vidrio que estalla y sonidos de pasos y aterrizaje. | Video de las mismas pruebas y la hoja de valores antes/después |
| **MB.4** HUD limpio | Reglas de `docs/direccion-de-arte.md` §9: un dato, un lugar; un cartel a la vez con cola; una sola barra; menús con motivos; fuera el andamio del prototipo. | Capturas antes y después de la rendición, el golpe y la persecución |
| **MB.5** Prueba chica del kit | Escena descartable con 8 piezas, el banco y el kiosco escritos como datos, un generador mínimo y 3 validadores (puertas libres, caminos, cámara en pasillos), con un error puesto a propósito para ver que lo detecten. | Hoja de capturas y el reporte de los validadores |
| **MB.6** Kit v1 y ciudad como datos | Kit en el estilo de la dirección de arte (grilla de 1 m, formas gruesas, luz cálida y sombras claras), barrio generado desde datos, autos estacionados, objetos de vereda, sonido ambiente, mapa con la vista real y visor de planos en la web. | Recorrido en video, capturas medidas contra las reglas de luz y el visor de planos |

Después se retoma **H3.2 Parador**, ya armado con el kit. El tránsito, los peatones y el auto manejable quedan como hitos propios.

**Primero lo que más se siente al jugar.** Las herramientas para probar van primero porque cada paso siguiente se mide jugando. Después la cámara y el movimiento, que son lo que más cambia la sensación. La inversión grande (kit y ciudad como datos) entra recién cuando la prueba chica MB.5 confirme que funciona.

## Ajustes del GDD 3.0 que entran en la pausa (aprobados en la sesión 13; se hacen de a uno)
Lo que ya está hecho en Litoral y quedó distinto del género, más lo chico que falta en la pantalla. Cada uno se pregunta al supervisor antes de hacerlo.
1. **Cuenta del banco**: costo de apertura en efectivo en vez de depósito mínimo; la cuenta se carga solo lavando (hasta que haya lavado, nada entra a la cuenta). *Hecho en la sesión 14 (E + confirmar con E, $ 5.000); aprobado y en la web.*
2. **Fama**: venta al reducidor +0 / 10 / 20 / 35 / 50 % según el nivel; el que juega solo arranca en 4. *Hecho en la sesión 14 (también el botín extra con los mismos %, y cajitas de bonos abajo); aprobado y en la web.*
3. **Mapa grande (M)** con capas y ficha por edificio. *Hecho en la sesión 14: lista con buscador, capas, fichas, zoom y arrastre, y GPS (clic derecho marca destino, ruta violeta por las calles en el mapa, el minimapa y el rumbo; Supr la borra); aprobado y en la web.*
4. **Búsqueda** tras un robo denunciado. *Hecho en la sesión 14, sin círculo (como en el género): "Denunciado · la policía llega en 0:25", "La policía está en el local", un policía corta el Paso 3 min y el golpe cuenta recién al cruzar el Paso o vender; aprobado y en la web.*
5. **Códex** (efectos activos y consejos). *Hecho en la sesión 14: K, pestañas EFECTOS / CONSEJOS, activos primero, imagen y texto, punto rojo en lo no leído; aprobado y en la web.*
6. **Contenedores de basura con plata** en el barrio. *Hecho en la sesión 14: 10 contenedores, E revisa, se revela de a uno, efectivo directo, rarezas por color, paquetes que se abren, pasar con doble clic, clic derecho o barrido con G; se llenan a los 10 min; aprobado y en la web.*
7. **Invertir el mouse** en las opciones. *Hecho en la sesión 14: Esc abre el menú (Seguir · Opciones · Salir) sin pausar; invertir, sensibilidad, pasar con un clic y la tecla G; aprobado y en la web.*
8. **Equilibrio de la economía** (lista de espera, sesión 15): valores del género adaptados (`docs/economia.md`). *Hecho en la sesión 15; aprobado y en la web.*

## MB.2 hecho y aprobado (sesión 15)
Cámara nueva según lo medido, más la auditoría de todo el mapa (cámara, choques y pasos; `tools/auditar-mapa.ps1`); aprobado y en la web. Ver `docs/ESTADO.md`.

## MB.3 hecho y aprobado (sesión 16)
Movimiento con valores medidos, salto con aterrizaje, poses, tiempos nuevos, vidrio que estalla, revelado de a uno en todos los muebles, efectivo como objeto y sonidos (Kenney, CC0); aprobado y en la web. Ver `docs/ESTADO.md`.

## MB.4 hecho y aprobado (sesión 17)
Un cartel a la vez con cola, franja única para lo que dura, solo el objetivo arriba a la derecha, lista de botín, una sola barra, motivos debajo en el menú y fuera el andamio. Área medida en las demos: de 24 % a 10–12 % en calma; aprobado y en la web. Con esto termina lo acordado de la pausa (MB.2–MB.4); sigue H3.2. Ver `docs/ESTADO.md`.

## Orden acordado en la sesión 15
Economía → cámara, movimiento y HUD (MB.2, MB.3, MB.4; de MB.1 solo falta teletransportarse y volar para probar) → Parador (H3.2). El kit y el arte (MB.5, MB.6) pasan a un hito propio de la hoja de ruta, después de grabar y analizar la partida del supervisor.
