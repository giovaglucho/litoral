# Dirección de arte de Litoral

> **Rechazada por el supervisor el 2026-12-08** ("no se parece"): se rehace después del catálogo completo del juego del género y del análisis de las partidas grabadas (ver `docs/ESTADO.md`). Lo de abajo queda como borrador.
>
> Versión 1 (sesión 12, 2026-12-07). Propuesta para el supervisor, sujeta a su OK.
> Son reglas **medibles**: cada número se puede comprobar en una captura o en la escena.
> Maqueta: `tools/blender/maqueta_cuadra.py` → `builds/arte/maqueta-cuadra/` (01 jugando, 02 la esquina, 03 vista alta).

## 1. La idea en una línea

**Una ciudad del Litoral luminosa, de tarde de primavera, con formas gruesas y fáciles de leer, calles llenas de cosas y un personaje que manda en la pantalla.**

- Estilizado, no realista: colores planos y limpios, biseles, sombras claras y cálidas.
- Inspirada en Rosario por su forma (río, barranca, bulevares, ochavas, árboles que hacen túnel), pero ficticia. Sin marcas, clubes, bandas ni personas reales; sin estigmatizar barrios.
- Primero se lee **el personaje**, después **lo que se puede robar**, después **la calle**.

## 2. Cámara y encuadre (cómo se ve el personaje)

| Situación | Campo de visión vertical | Punto que sigue | Brazo | Hombro | Inclinación | Personaje en pantalla |
|---|---|---|---|---|---|---|
| A pie, afuera | **58°** | **1,7 m** sobre los pies | **2,3 m** | **0,5 m** a la derecha | 10° hacia abajo | **más de la mitad del alto**; la cabeza apenas arriba del centro; los pies al borde de abajo |
| Interior y pasillos | 58° | 1,65 m | 2,0 m | 0,35 m (0,25 en pasillos de menos de 2,5 m) | 14° | corte arriba de la rodilla |
| Apuntando | 50° | 1,5 m | 1,5 m | 0,6 m | 5° | abajo a un costado; mira siempre al centro |

> Esto cambia el GDD §17, que hoy dice "personaje a un tercio de la altura de la pantalla". Si el supervisor lo aprueba, se actualiza el GDD.

Reglas:
1. **El personaje es lo primero que se ve.** Nunca menos del 45 % del alto de la pantalla a pie.
2. **Cambios de encuadre suaves y pocos:** el interior se activa con un volumen que trae cada local (no por choques), con transición de 0,5 s, y **nunca más de un cambio por segundo**.
3. **Inclinación de −20° (mirando arriba) a +50° (abajo).** Mirando arriba, el brazo se acorta y la cámara baja hacia los pies sin dejar de mirar al personaje; nunca se ve solo cielo.
4. **Colisión solo contra lo grande** (paredes, pisos, techos, edificios), con una esfera de 0,25 m. Rejas, barandas, postes, carteles, plantas, vidrios y personas se ignoran: si tapan al personaje se vuelven semitransparentes. La cámara nunca se mete encima del personaje.
5. **La cámara acompaña el salto** con unos 0,1 s de retraso vertical (da peso sin marear).
6. Detrás de la cámara no hay "plan B" que cambie el ángulo de golpe.

## 3. Escala y medidas (kit sobre grilla de 1 m)

Todas las piezas miden múltiplos de 1 m de ancho y de 0,5 m de alto. Los adornos (marcos, molduras, rejas) van encima sin romper la grilla. **Lote de 8,66 m = 8 m de módulos + 2 pilastras de medianera de 0,33 m.**

| Elemento | Medida | Por qué |
|---|---|---|
| Personaje | 1,8 m | la regla de todo |
| Puerta de local o edificio | 1,2–1,4 × 2,6 m (vano con marco 1,6 × 2,8 m) | entra el personaje con la cámara detrás |
| Puerta de casa antigua | 1,4 × 3,0 m + banderola de 0,8 m | |
| Portón de garaje o depósito | 3,0 × 3,0 m | entra un auto |
| Planta baja comercial | **4,5 m** (vidriera 3,0 + franja de cartel 1,2 + losa) | franja humana grande |
| Planta baja de vivienda | 3,5 m | |
| Pisos altos | 3,0–3,2 m | balcones y ventanas legibles |
| Local de una planta | 6,0–6,5 m con pretil o cartel | |
| Calle común (línea a línea) | 15 m = vereda 4 + calzada 7 + vereda 4 | |
| Vereda | **4 m = 3 de paso + 1 de franja de servicio** junto al cordón | ahí viven árboles, columnas y canastos |
| Calzada de calle común | 7 m = 2,5 de estacionamiento (a la izquierda, mano única) + 4,5 libres | los autos llenan el vacío |
| Avenida | 26–30 m: veredas de 5 m, 4 carriles de 3,5 m | |
| Bulevar | 40 m: cantero central de 10–12 m, 2 calzadas de 7 m, veredas de 4–5 m | muy de la ciudad |
| Cordón | 15–18 cm, canto biselado de 3 cm, pintado en esquinas y paradas | se lee el borde |
| Ochava | 4 m (5–6 m en avenidas) | |
| Pasillo | **≥ 2,0 m; 2,4 m donde entra la cámara** | la cámara no roza |
| Altura libre bajo cartel o toldo | ≥ 2,6 m | |

## 4. Formas y siluetas

- **Nada que deba leerse a 15 m mide menos de 12 cm.** Marcos de ventana y puerta con cara de 12 cm o más.
- **Profundidad:** carpinterías retiradas 15–25 cm del muro; vidrieras retiradas 30 cm con umbral de piedra; molduras y cornisas de 20–30 cm con vuelo de 10–15 cm; zócalo de 0,6–0,8 m que sale 3–4 cm, en otro material.
- **Biseles de 2–3 cm** en aristas cercanas (muebles, marcos, mostradores, remates); cordón con radio de 3–5 cm.
- **Carteles de local:** franja de 1,0–1,2 m de alto, caja que sale 15–20 cm, letras de 0,45–0,7 m. Cartel bandera saliente de 0,9 × 0,6 m que sale 1 m, borde bajo a 2,8–3,2 m.
- **Toldos:** borde bajo a 2,4–2,6 m, vuelo de 1,2–1,8 m, faldón de 25 cm.
- **Árboles:** tronco de 2,5–3 m hasta la copa; la copa se inclina hacia la calle y toca la de enfrente en calles de 15 m.

## 5. Luz y color

El sol ya está bien; lo que se corrige es todo lo que **no** está al sol. Se mide sobre la zona central de capturas de 1920 × 1080.

| # | Regla | Objetivo |
|---|---|---|
| L1 | Claridad media de un exterior (L*) | 50–58 |
| L3 | Píxeles en sombra profunda (luminancia < 0,12) | ≤ 6 % (máx. 10 % en un cuadro) |
| L4 | Razón sol/sombra sobre el mismo material | 2,2–3,5 |
| L5 | Sombra sobre vereda o revoque claro | L* ≥ 40 (ideal 45–55) |
| L6 | Asfalto al sol / a la sombra | L* 45–55 / ≥ 25 |
| L7 | Sombra no azul: azul/verde en sombra contra al sol | ≤ 1,25 |
| L10 | Calidez media (R − B) exterior / interior | +4…+10 / +6…+14 |
| L11 | Acentos fuertes (toldos, carteles, cordón pintado) | 2–5 % del cuadro, claros (L* 45–70) |
| L12 | **Personaje contra el piso de al lado** | diferencia de L* ≥ 30, al sol y a la sombra |
| L13 | Cielo (franja media) | L* 72–85, croma 20–35 |
| L14 | Interiores: L* medio y piso | 42–52; piso cálido |
| L15 | Interior contra exterior | 5–12 L* más oscuro |

Ajustes iniciales en Unity (se calibran midiendo hasta cumplir la tabla):
- **Luz ambiente en gradiente:** cielo `#A3BCD6`, horizonte `#D2C8B6`, suelo `#A08D76`, intensidad ≈ ×1,6.
- **Sol** ≈ `#FFE3C4` (≈ 5000 K), unos 55° de altura, sombras suaves de calidad alta.
- **Tonemapping Neutral**, exposición +0,1, contraste +8, saturación +8, balance de blancos +6 / +2.
- **Oclusión ambiental (SSAO):** intensidad 0,7, radio 0,3 m.
- **Niebla** lineal de 250 a 2200 m, color del horizonte `#D3DFE7`. **Bloom** suave (0,15) solo para carteles luminosos y reflejos.
- **Interiores** a 3500–4000 K, más claros que hoy y con una luz de relleno por local.

## 6. Materiales y texturas

**Sí:**
1. **Planos limpios:** color base plano con manchas grandes y suaves (2–8 m). Nada de ruido fino en paredes y pisos grandes.
2. **Detalle con sentido:** juntas, zócalos, molduras, rejas, persianas y carteles, mejor en geometría o en relieve que pintados.
3. **Desgaste localizado** donde pasa de verdad: humedad en zócalos, chorreaduras bajo balcones y aires, manchas en la vereda, bacheos, óxido en persianas. Como máximo, 15–20 % de la superficie.
4. **Densidad de textura pareja:** 256–512 px por metro en todo lo cercano.
5. **Brillo por material:** revoque 0,05–0,15; baldosa 0,15–0,30; asfalto 0,10–0,20; chapa pintada 0,35–0,50; vidrio 0,90–0,95; pintura de auto 0,80.
6. **Copas de árbol** con volumen suave y la parte de abajo clara (L* ≥ 30 a la sombra).

**No:**
- Ruido de alta frecuencia en todas las superficies; patrones finos que vibran a distancia.
- Sombras pintadas fuertes en el color.
- Superficies grandes casi negras o pisos azules.
- Rojos oscuros: el color fuerte va claro.
- Piel o ropa con transparencias.

## 7. La calle llena (densidad mínima)

| Lugar | Mínimo | Con qué |
|---|---|---|
| Calle residencial | ≥ 2 objetos cada 10 m de vereda | árbol con cazuela cada 9 m, canasto en alto, medidores, macetas, bici atada, contenedor cada 40–50 m |
| Calle comercial | ≥ 3 cada 10 m | toldo o cartel bandera en 1 de cada 2 locales, cajones de fruta, pizarrón, motos, columna de luz cada 25 m |
| Esquina con ochava | ≥ 8 objetos en 10 m | semáforo, nomenclador, cartel de PARE, bolardos, rampa, tapa de servicio, sendas peatonales, local en la ochava |
| Avenida | ≥ 2 cada 10 m por vereda | árboles cada 8 m, columnas cada 25 m, paradas cada 300 m |
| Bulevar | 1 cada 5 m de cantero | árboles cada 8 m, banco cada 25 m, farol cada 20 m |
| Costanera | 1 cada 5 m de paseo | baranda continua, banco cada 15 m, farol cada 20 m, carrito de comida |
| Interior de local robable | 1 mueble u objeto cada 1–1,5 m² | góndolas llenas, heladeras con luz, mostrador con caja, carteles de precios |

**Elementos rioplatenses** que identifican a la ciudad: ochavas con el local en diagonal, canasto de basura en alto, medidores en nicho, tanques de agua en las terrazas, persianas de enrollar con su cajón, aires acondicionados con su chorreadura, cables aéreos en catenaria, cazuelas de árbol, farmacia con cruz verde, almacén con cajones y pizarrón, bar con mesas en la vereda, kiosco con ventanita, colectivo con cordón amarillo, silos y puerto al fondo.

**Vida en la calle por cuadra de 75–90 m** (de día, en el centro): 5–7 autos estacionados, 2–4 motos y bicis, un vehículo pasando cada 10–15 s, 6–10 peatones, 1 empleado visible por local abierto y sonido ambiente siempre. Orden: autos estacionados y objetos de vereda, después sonido, después tránsito, después peatones.

## 8. Personaje legible

- Diferencia de claridad de 30 o más entre el torso y el piso (regla L12).
- Ninguna prenda grande casi negra; el jugador lleva un acento claro (cuello, mangas, franja).
- La piel y la ropa, siempre opacas.

## 9. Pantalla (HUD)

1. **Un dato, un lugar:** cada información tiene un solo dueño en la pantalla.
2. **Área:** hasta 12 % de la pantalla en reposo y hasta 18 % en un golpe. El **centro queda libre** (solo mira, menú junto al objeto y hasta 2 etiquetas).
3. **Un solo cartel grande a la vez**, con cola por prioridad (arresto > persecución > alarma > logro > información), de 2,5 a 5 s.
4. **Una sola barra de acción**, abajo al centro.
5. **Menús junto al objeto:** las opciones que no se pueden usar quedan en gris, con el motivo debajo; nunca se esconden.
6. **Letra** condensada y recta, sin cursivas: título del cartel 40 px; estado urgente 24 px; títulos de tarjeta 20 px; texto 18 px; mínimo absoluto 16 px.
7. **Paneles** oscuros al 80 % con borde crema de 2 px; texto con contraste de 4,5 a 1 o más en el peor fondo.
8. **Colores con función:** naranja atardecer `#F2A14A` para lo del ladrón y la plata; celeste río `#7CC4E8` para navegar; rojo solo para la policía y el peligro.
9. **Nada de andamio de prototipo** en la build del jugador: ni FPS, ni "barrio de prueba", ni la hora de la PC, ni un panel fijo de controles.

## 10. Cómo se comprueba

- **Maqueta y capturas:** cada cambio de arte se muestra en capturas de 1920 × 1080 desde la cámara de juego, una esquina y una vista alta.
- **Medición de color:** herramienta que mida L1–L15 sobre capturas (a sumar a `tools/` en la pausa de mejora).
- **Validadores del kit:** puertas libres, caminos de la entrada a cada lugar, cámara que entra en cada pasillo y densidad mínima por cuadra.
