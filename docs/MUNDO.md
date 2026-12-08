# El mundo — ciudad ficticia del Litoral

Versión 2.0 · 2026-12-07 · Acompaña al GDD 2.0. Todos los nombres son **provisorios e inventados**.
Cambios respecto de la 1.0: sin islas jugables; el "afuera" sin ley es solo el Cordón, con la misma estructura que el del género (parcelas y asentamientos en hexágonos, distritos, un distrito central); refugio inicial en el Cordón (el Parador); sin Pensión, cueva, Terminal ni Alcaidía.

## Criterio
La ciudad se tiene que **reconocer por su forma**, no por sus nombres: un damero de manzanas que baja hasta una barranca, un río ancho y marrón al este, un puente atirantado, silos junto al agua, un monumento enorme sobre la costanera, bulevares con casonas, un parque grande con lago. En ningún lado del juego aparece el nombre de la ciudad real, ni nombres reales de calles, barrios, comercios, clubes o instituciones.

Las referencias visuales (fotos, mapas) se usan para **entender proporciones y ambiente**, nunca para copiar planos ni fachadas exactas. Se toman en H2 y no se suben al repo.

## Reglas para construir (cámara y choques)
- **Pasos de 2,4 m libres como mínimo** en todo lo que se camina (pasillos, callejones, huecos entre edificios). Lo más angosto, solo en tramos de menos de 3 m (puertas, ventanillas, huecos entre muebles).
- **Nada de rendijas:** entre dos edificios o volúmenes no queda un hueco de menos de 2,4 m; o se cierra o se ensancha.
- **Todo lo que se ve y se camina cerca, choca.** Lo fino que la cámara debe atravesar (barandas, rejas, faroles, mobiliario) va en piezas `Detalle_`/`Mobiliario`; las paredes que no se ven, en `Invisible_` (el cuerpo choca, la cámara no).
- Después de cambiar el mapa: `tools/auditar-mapa.ps1` y mirar `builds/auditoria/mapa.png`. Tiene que dar 0 pasos angostos, 0 cosas que se atraviesan y 0 cámara metida; "se ve la pared" solo en puntos sueltos de esquina.

## Plano general

```
            EL CORDÓN (sin ley): campo, rutas, galpones, silos de campo, desarmaderos,
            asentamientos en hexágonos agrupados en distritos; el Parador sobre la ruta;
            el distrito central (premio máximo)
                 ║ Autopista Oeste        ║ Autopista Norte
 ════════════════╬════ el Anillo ═════════╬══════════════════╗
                                                             ║
   Los Aromos      Parque Grande       Barrio Estación    Silos del Norte
  (casas con       (lago, rosedal,     (bares, antigua    (silos reconvertidos,
   jardín)          estadio ficticio)   estación)          torres nuevas)
                                                              El Puente ═══> otra orilla
   Bulevar de los Tilos (casonas)     EL CENTRO (damero, Peatonal,        (también Cordón:
                                       Banco Ribereño, Monumento) ─ Costanera ─ RÍO   campo bajo)
   Barrios del Sur                    Museo de la Barranca
   (casas bajas, talleres)            Puerto Sur (grúas, contenedores)
                                       Casino-hotel Costa Sur
```

## La Ciudad (con ley)

| Lugar | Inspirado en (forma, no nombre) | Función en el juego |
|---|---|---|
| **El Centro** | Damero céntrico, calles angostas, edificios de 6–15 pisos | Banco Ribereño, comercios, cajeros; mucho tráfico y testigos |
| **La Peatonal** | Calles peatonales comerciales | Locales chicos, multitud: fácil esconderse, difícil escapar en auto |
| **El Monumento** | Monumento enorme con explanada y torre frente al río | Punto simbólico; eventos |
| **Costanera** | Parques ribereños sobre la barranca | Persecuciones a pie, escaleras, moto de agua en el río |
| **Barrio Estación** | Barrio de bares alrededor de una vieja estación de tren | Vida nocturna, joyería, comprador de colecciones |
| **Bulevar de los Tilos** | Bulevar ancho con cantero central y casonas | Casas grandes con caja fuerte |
| **Los Aromos** | Barrio residencial con casas con jardín y garaje | Robos a casas |
| **Parque Grande** | Parque grande con lago y paseos | Escape, escondites, eventos |
| **Silos del Norte** | Silos reconvertidos en torres y paseo | Contraste rico/industrial; puntos altos |
| **Puerto Sur** | Puerto activo | Contenedores, contrabandistas, blindados |
| **Casino-hotel Costa Sur** | Complejo de casino al sur | Golpe grande (auto exhibido) |
| **Barrios del Sur** | Casas bajas, talleres mecánicos | Taller mecánico (autos) |
| **Playas de estacionamiento** | Playas de varios pisos | Alquiler gratis de autos |
| **Comisarías** (2–3) | — | Anotarse de policía, armería (golpe grande) |

Todos los comercios, bancos, museos, hoteles y fuerzas son inventados: Banco Ribereño, Museo de la Barranca, Casino-hotel Costa Sur, Policía de la Ciudad.

## Los Pasos
- **El Puente**: atirantado, largo, sobre el río. Cuello de botella clásico; la policía lo puede cortar un rato.
- **Autopista Oeste** y **Autopista Norte**: accesos al Cordón.
- **El Anillo**: avenida de circunvalación que separa la Ciudad del Cordón; los cruces son los Pasos.

## El Cordón (sin ley)
- Campo y periferia: rutas, galpones, silos de campo, desarmaderos, pistas de tierra; la otra orilla del Puente es campo bajo.
- **El Parador**: refugio común sobre la ruta (piezas, bar, surtidor, timba, mercado negro, trueque por la puerta de atrás).
- **Asentamientos** en hexágonos, agrupados en **distritos**; el **distrito central** es el premio de la temporada.
- **Centros de venta** por zona y contrabandistas.

## El Penal
Cárcel ficticia, jugable, fuera del mapa de la ciudad: inicio y fin de cada temporada; funciona como menú (personaje, ciudad, tatuajes, Prontuario).

## Ambiente
- Sonido: río y barranca, colectivos, bocinas, radio AM de fondo, cumbia en los bares.
- Luz: atardecer naranja sobre el río, noches con faroles.
- Clima: día y noche, tormentas de verano.

## Qué se construye primero
El primer barrio jugable (H2) es **un pedazo del Centro + la Costanera + un Paso de salida** al Cordón. El resto se suma por hitos.
