# Pausa de mejora (después de H3.1) — diagnóstico y plan nuevo

> Propuesta para que el supervisor apruebe. Mientras no se apruebe, el Parador (H3.2) queda en pausa.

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

## Hoja de ruta propuesta: "Versión mejorada" (MB)

Cada paso termina con algo visible: build, captura o video.

| Paso | Qué | Cómo se ve |
|---|---|---|
| **MB.1** Herramientas de prueba | Mapa con M: vista desde arriba con calles, lugares y nombres. En modo prueba, clic en el mapa para teletransportarse y vuelo libre con V. Reaparición en el punto seguro más cercano. | Video usando el mapa y teletransportándose |
| **MB.2** HUD limpio | Regla "un dato, un lugar", cola de avisos y fuera el relleno. F1–F3 solo en modo prueba. | Capturas antes y después de la rendición, el golpe y la persecución |
| **MB.3** Prueba chica: piezas y cámara | Escena descartable con 8 piezas, el banco y el kiosco escritos como datos, un generador mínimo y 3 validadores, con un error puesto a propósito para ver que lo detecten. Comparo dos cámaras: la nuestra corregida y la de Cinemachine 3. | Video lado a lado, y decisión en el ADR 0005 |
| **MB.4** Cámara final | La cámara elegida, con colisionadores por capas, cercanía en interiores y la mira. | Video mirando arriba y abajo, en pasillos e interiores |
| **MB.5** Kit v1 | Kit de piezas en Blender con nuestro mismo estilo de texturas y desgaste. Kiosco y banco migrados a datos; tienen que dar los mismos resultados en las demos. | Las demos de siempre, en el barrio nuevo |
| **MB.6** Ciudad como datos | Barrio entero generado, mapa con la vista real desde arriba, luz con sombreado ambiental y revisión de rendimiento. | Recorrido en video y visor de planos en la web |

Después se retoma **H3.2 Parador**, ya armado con el kit. El auto de prueba y la ciudad con gente quedan como hitos propios.

**Primero lo que más se siente al jugar.** El orden es mapa y teletransporte, después el HUD, después la cámara. La inversión grande (kit y ciudad como datos) recién entra cuando la prueba chica MB.3 confirme que funciona.
