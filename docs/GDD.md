# Documento de diseño — Litoral (nombre provisorio)

Versión 1.0 · 2026-12-07 · Estado: **borrador para aprobación del supervisor**.
Reemplaza a la versión 0.1. Mapa y lugares: `docs/MUNDO.md`. Hitos: `docs/HITOS.md`.
Maqueta visual aprobada: https://claude.ai/artifact/Pf7Fj8mJq7gNnD4c4uUpgS

> Todos los nombres de este documento son propios y **provisorios**. Todos los números de balance se definen en pruebas y viven en archivos de datos, nunca en el código. No se toma ningún nombre, número ni texto del juego de referencia del género.

---

## 1. Visión

Una ciudad online del Litoral, gratis y en el navegador. Llegás con un bolso y nada más, y tenés una **temporada de 14 días** para subir: de recién llegado a dueño de un rancho en las islas, de ahí a una banda que controla una zona, y arriba de todo, **el Patrón del Río**. Podés hacerlo robando, persiguiendo ladrones como policía, o un poco de cada cosa.

La ciudad nunca está vacía: si no hay suficientes personas, **la completan jugadores IA** (ladrones, policías y vecinos) que juegan con las mismas reglas que vos y le van dejando el lugar a la gente real a medida que entra.

### Pilares
1. **Siempre hay juego.** Un solo humano en el servidor ya tiene una ciudad viva: policías que patrullan, ladrones que compiten por el botín, vecinos que ven y avisan.
2. **El golpe es fácil, salir es lo difícil.** Robar dura un minuto; llegar vivo al reducidor con la mochila llena es la partida.
3. **Ley adentro, nada afuera.** La ciudad tiene policía, rendición y arreglo. Las islas y el cordón no tienen nada de eso.
4. **Plata negra y plata blanca.** Lo que llevás encima se puede perder; lo que blanqueaste, no.
5. **El techo es social.** Lo más alto no es un arma: es tener territorio y cobrarle cuota a los de abajo.
6. **Identidad litoraleña.** Se siente rosarina sin ser Rosario: río marrón, barranca, islas, silos, bulevares.

### Tono
Arcade y con humor, como una película de ladrones de barrio. El delito es un juego de riesgo con consecuencias, no una instrucción ni una apología (ver §15).

---

## 2. Estructura del mundo

| Zona | Reglas | Qué hay |
|---|---|---|
| **La Ciudad** (con ley) | Policía, alarmas, testigos, rendición, arreglo. Al entrar elegís rol. | Locales, casas, banco, museo, casino-hotel, puerto, la Pensión, la Terminal |
| **Las Islas** (sin ley) | Nadie te protege; cualquiera te puede atacar. No hay rol. | Aguantaderos, talleres clandestinos, territorio de bandas, la Isla Grande (premio máximo) |
| **El Cordón** (sin ley) | Igual que las Islas, por tierra. | Galpones, desarmaderos, silos de campo, pistas de tierra |
| **Los Pasos** | Únicas conexiones entre ciudad y afuera; la policía puede poner retenes. | El Puente, los accesos de la Autopista y el Anillo, los embarcaderos |

Ver el plano y la lista de lugares en `docs/MUNDO.md`.

---

## 3. Bucle de juego

1. **Llegar** a la Terminal (inicio de temporada) o despertarte en la Pensión.
2. **Elegir rol** al entrar a la Ciudad: vecino, ladrón o policía.
3. **Marcar** un objetivo como vecino, sin levantar sospechas: entradas, alarma, ruta de escape.
4. **Dar el golpe**: entrar, controlar al personal, abrir cajas, llenar la mochila.
5. **Escapar**: perder a la policía y a la competencia, salir por un Paso o llegar a un comprador.
6. **Vender** al reducidor o a un comprador de afuera (más plata, más riesgo).
7. **Blanquear** la plata negra en una cueva, un comercio fachada o tu propio aguantadero.
8. **Invertir**: alquilar terreno, armar un aguantadero, talleres, sumarte a una banda.
9. **Repetir** más arriba en la escalera, hasta que llega **el Operativo** y cierra la temporada.

Cada vuelta arriesga lo que llevás encima. Lo blanqueado y lo invertido aguanta hasta el Operativo; lo que pasa la temporada es la **Chapa** (§11).

---

## 4. Roles en la Ciudad

El rol se elige cada vez que entrás a la Ciudad y solo existe ahí. Afuera no hay roles.

| | Vecino | Ladrón | Policía |
|---|---|---|---|
| Cómo se activa | Entrar a cara descubierta | Ponerse el pasamontañas | Tomar turno en una comisaría (si hay cupo humano) |
| Qué hace | Recorrer, marcar objetivos, operar en el banco, comprar | Robar locales, casas, cajeros, bóvedas, camiones | Atender avisos, perseguir, arrestar, secuestrar botín, aceptar o rechazar arreglos |
| Equipo | El propio | El propio | El de la fuerza (gratis, se devuelve al terminar el turno) |
| Ingresos | Ninguno directo | Venta de botín | Sueldo por turno + premio por lo secuestrado + arreglos |
| Si cae | Conserva lo suyo (salvo que sea atacado afuera) | Ver §6 | Pierde el equipo de la fuerza; espera más para volver si cae seguido |
| Cómo sale | — | Ser ladrón **no se borra** al sacarse el pasamontañas: hay que salir de la Ciudad o pasar un tiempo sin ser visto | Terminar el turno |

**Diseño propio respecto del género:**
- Si faltan policías humanos, la **policía IA** cubre la ciudad (§9). Nunca queda una ciudad sin ley.
- El policía gana menos que un ladrón exitoso pero arriesga mucho menos: es la vía recomendada para aprender el mapa.
- Rangos policiales por desempeño (no por plata) que desbloquean mejor equipo de la fuerza.
- Recursos policiales: patrullero, retén en un Paso (temporal, con espera), pedido de refuerzos, **División Fluvial** con lancha.

---

## 5. Golpes

### Golpes chicos (siempre disponibles)
Kiosco, almacén, farmacia, estación de servicio, casas del barrio residencial, cajeros, autos estacionados (baúl).

**Paso a paso de un golpe chico**
1. Marcar como vecino: entrada, cámaras, panel de alarma, salida.
2. Desactivar o romper cámaras / panel (opcional, hace ruido o lleva tiempo).
3. Entrar: en silencio (lento, con ganzúa) o a la fuerza (rápido, dispara la alarma y la cuenta regresiva).
4. **Controlar al personal**: apuntado, el empleado no avisa. Si lo lastimás, sube el *pedido de captura*.
5. Abrir caja registradora, cuartos y cajas fuertes (algunas piden herramienta o llave propia).
6. Llenar la mochila y salir antes de que llegue la policía o la competencia.

### Golpes grandes (necesitan un plano)
Los golpes chicos y algunas actividades dan **datos** (piezas de información: horarios, claves parciales, copias de llaves). Juntando datos, **el Ingeniero** de la Pensión te arma el **plano** de un golpe grande, que trae lo que hace falta para entrar.

| Golpe | Qué pide | Detalle |
|---|---|---|
| Bóveda del Banco Ribereño | Plano + taladro pesado | Golpe largo, ruidoso, en equipo |
| Museo de la Barranca | Plano + herramienta de vitrina | Una pieza única, pesada y muy buscada por la policía |
| Casino-hotel Costa Sur | Plano + inhibidor | Sala de conteo y un auto de colección en exhibición |
| Camión de cereal del Puerto Sur | Saber la ruta | Asalto en movimiento; la carga se mueve con camioneta |
| Blindado | Saber el horario | Evento del servidor; atrae a todos |

### Fama y pedido de captura
- **Fama** (niveles a definir, 3 en el primer prototipo): sube mientras seguís de ladrón en la Ciudad. Mejora lo que te pagan y la chance de botín extra, pero hace que la policía te busque con más ganas.
- **Pedido de captura**: otro medidor, sube si lastimás o matás vecinos o empleados. En el máximo, toda la Ciudad ve dónde estás.
- **Ventaja del que juega solo**: arranca con fama más alta y mejor botín. El grupo máximo es de **4** (a validar).

### Eventos de la ciudad
Cajeros recargados, blindados, camiones especiales del puerto, "datos" que se filtran en la Pensión, tormentas (§13).

---

## 6. Riesgo y pérdida

Siempre hay una salida "menos mala" que cuesta algo: **caer < rendirse < arreglar**.

| Situación | Qué perdés | Qué conservás |
|---|---|---|
| Ladrón derribado | Nada todavía: un compañero te levanta o un policía te esposa | — |
| Ladrón muerto en la Ciudad | Mochila y equipo puesto | Plata blanca |
| Ladrón que se rinde / es arrestado | La mochila (secuestrada) + tiempo en la Alcaidía | Equipo puesto |
| Ladrón que arregla y el policía acepta | El arreglo (sale de tu plata blanca) | Todo lo demás |
| Vecino atacado en la Ciudad | Lo arriesgado es poco: el atacante gana pedido de captura | Casi todo |
| Policía caído | El equipo de la fuerza | Lo personal; espera creciente |
| Cualquiera caído en las Islas o el Cordón | Todo lo que lleva encima | Plata blanca |
| Aguantadero asaltado | Lo que había en los sectores abiertos | Plata blanca, lo que estaba en sectores no abiertos |
| Fin de temporada (el Operativo) | Terreno, aguantaderos, vehículos, ítems, plata | Chapa, cosméticos, apodo, apariencia, configuración |

**Alcaidía**: al ser arrestado vas unos minutos a la Alcaidía (jugable: patio, teléfono, trueque menor, intento de fuga arriesgado). No es el lugar de inicio de la temporada.

**Desgaste**: el equipo se gasta al caer y **se puede reparar** en un taller (decisión propia, fue muy pedido en el género).

**Protección contra ventas por error**: pedir confirmación al vender ítems valiosos.

---

## 7. Combate

Peleas cortas, a corta distancia y con margen para reaccionar, rendirse o huir.

- Tiempo para matar alto, bonificación moderada en la cabeza, daño que cae fuerte con la distancia. Sin francotiradores.
- Un arma principal a la vez; cambiar tarda.
- Escondites (roperos, contenedores, maleza en las islas) que ocultan, también del mapa policial.
- Barras de vida visibles solo para tu grupo.
- Armas ficticias, sin modelos ni marcas reales: pistolas, revólver, subfusiles, escopetas, un fusil. Variantes por calidad y accesorios que se encuentran.
- Chaleco con placas, botiquines.
- **Derribo**: antes de morir quedás en el piso; te pueden levantar, esposar o rematar.
- **Rendición**: manos arriba; evita el daño y habilita el arresto.
- No letales para la policía: esposas, bastón, aturdidor (a validar).

---

## 8. Vehículos

- Auto de alquiler gratis en playas de estacionamiento al empezar.
- Auto propio: necesita terreno con garaje.
- Tipos: auto, camioneta (más carga), moto, lancha (islas y río); más adelante, avioneta en el aeródromo (fuera de alcance por ahora).
- Baúles que se fuerzan; carga visible en mano o en el baúl.
- Patrulleros más rápidos que autos comunes; pueden tirar pinchos (con espera).
- Rampas, pasajes, la barranca y el río como rutas de escape.
- **Colectivos** de línea que recorren la ciudad: moverse sin auto (y sin baúl que te roben).

---

## 9. La ciudad viva: jugadores IA

**El problema:** un juego de policías contra ladrones necesita mucha gente para funcionar, y el juego multijugador llega tarde en el desarrollo. **La solución:** la ciudad siempre tiene una población objetivo, y la completan **jugadores IA**.

**Reglas**
- Cada ciudad tiene una **población objetivo** por rol (p. ej. N policías, M ladrones, K vecinos con actividad). Valores en datos.
- Los jugadores IA **juegan con las mismas reglas** que un humano: roban, venden, blanquean, persiguen, arrestan, pierden la mochila. La economía funciona aunque no haya nadie más.
- **Cuando entra un humano** con un rol, un jugador IA de ese rol **se retira de forma natural** (termina el turno, se va en auto por un Paso, entra a su casa). El humano **no hereda** lo de la IA: arranca con lo suyo.
- **Cuando sale un humano**, si la población quedó por debajo del objetivo, vuelve a entrar un jugador IA.
- La **policía IA tiene un mínimo** que nunca se va, aunque haya muchos humanos, para que la Ciudad nunca quede sin ley (y se reduce según la cantidad de policías humanos).
- Dificultad y "personalidad" de la IA por datos (cauteloso, agresivo, corrupto, honesto).

**Un humano solo puede:**
- ser ladrón contra policías IA y competir con ladrones IA por el botín;
- ser policía contra ladrones IA;
- recorrer como vecino y vender datos.

**Además, la gente del barrio** (NPCs que no juegan): empleados, peatones, testigos que huyen y avisan, choferes de colectivo, tráfico liviano.

**Pregunta abierta:** ¿los jugadores IA se distinguen de los humanos (marca en el nombre) o no? Recomendación: sí, por honestidad con el jugador.

**Arquitectura:** la IA vive en `Litoral.Simulation` y manda los mismos *inputs* que un jugador. Así funciona igual en un jugador y en el servidor (ver ADR 0002).

---

## 10. Economía

### Plata negra y plata blanca
- **Plata negra**: efectivo encima, en el baúl o en el aguantadero. Se pierde, se secuestra, se roba.
- **Plata blanca**: en tu cuenta. Nadie te la saca hasta el Operativo.
- Sacar plata del cajero la vuelve negra.

### Pesos y dólares (idea propia)
- Durante la temporada el peso **se devalúa de a poco** (curva en datos). Guardar pesos negros mucho tiempo es perder plata.
- En una **cueva** pasás pesos a dólares, con comisión y riesgo (la cueva puede estar vigilada). Los dólares no se devalúan pero ocupan lugar en la mochila y algunos compradores no los aceptan.

### Dónde se vende
| Comprador | Qué compra | Riesgo / pago |
|---|---|---|
| Reducidor (en la Ciudad) | Botín común | El más simple; paga poco; su puerta se vigila |
| Desarmadero (en el Cordón) | Autos y autopartes | Afuera, sin ley |
| Fleteros del Puerto | Mercadería grande, contrabando | Pagan más; entrega con camioneta |
| Compradores de las Islas | Piezas especiales | Pagan mejor; peligroso llegar |

### Blanqueo
1. Abrir cuenta en el Banco Ribereño (como vecino, con un mínimo de plata).
2. Antes de tener aguantadero: la **cueva** o el dueño de la Pensión blanquean por comisión.
3. Con terreno propio: un **comercio fachada** (lavadero, remisería, kiosco) blanquea de a poco, incluso desconectado; se mejora.
4. Cada blanqueo paga **cuota** al dueño de la zona (ver §12).

### Producción ilegal (sin narcotráfico)
Talleres en tu aguantadero: **desarmado de autopartes**, **imprenta de billetes truchos**, **alambique** (bebida trucha), **reacondicionado de electrónica de contrabando**. Ciclos de producción en tiempo real; se venden en compradores de afuera.

### Catálogo y desbloqueos
- **Mercado negro** en la Pensión y en la computadora del aguantadero.
- **Árbol de contactos**: ramas (herramientas, vehículos, documentos, construcción, armas, muebles). Primero conseguís el contacto, después comprás.
- Lo que podés comprar depende de tu escalón (§12): alquilar terreno abre catálogo que el de la Pensión no tiene.

---

## 11. Temporadas y Chapa

- Cada ciudad vive **14 días** (valor en datos). Las ciudades se abren escalonadas: siempre hay una nueva para entrar.
- **El Operativo** cierra la temporada: llega desde afuera y barre terrenos, aguantaderos, vehículos, ítems y plata.
- **Chapa**: la única progresión que pasa de temporada. Se gana por **logros** (golpes grandes, arrestos, escalón alcanzado, zonas controladas, sobrevivir hasta el final), no por plata acumulada.
- La Chapa desbloquea: apodos, cosméticos, tatuajes, ventajas chicas de arranque (un contacto, un bolso más grande), y acceso a ciudades "curtidas" para veteranos.
- Topes de Chapa por día y por temporada contra el abuso.
- Emparejamiento: las ciudades se agrupan por "edad" para que un veterano del día 12 no aplaste a uno del día 1.
- Cambiar de ciudad: se puede, perdiendo lo de la ciudad anterior; tiene que ser simple (un menú, no un trámite).

---

## 12. La escalera: aguantaderos, bandas y territorio

### Los cinco escalones
| Escalón | Qué tiene | A quién le paga cuota |
|---|---|---|
| **Recién llegado** | Cama en la Pensión, escondite chico | Al dueño de la Pensión (comisión) |
| **Inquilino** | Terreno alquilado en las Islas o el Cordón, un rancho | Al dueño de la zona |
| **Dueño** | Terreno propio, aguantadero, talleres, garaje | A la banda de la región |
| **Banda** | Controla una región entera (varias zonas) | Al Patrón del Río |
| **Patrón del Río** | Una sola banda por ciudad: controla la Isla Grande | — (cobra a todos) |

### Aguantaderos
- Se alquila o compra una parcela en una zona (hexágonos en el mapa de afuera). Se empieza con un rancho sobre pilotes o un galpón.
- Construcción por ítems: rancho, galpón, cercos, talleres, garaje, cajas fuertes, estanterías, banco de trabajo.
- Lugares cercanos dan bonus (un muelle acelera las lanchas, un monte tupido oculta del mapa).

### Asalto y defensa (metáfora física, propia)
- Cada edificio tiene **cerramientos** con resistencia: candado, reja, puerta blindada (calidades).
- Los atacantes usan **herramientas** con potencia: cortafierro, amoladora, soplete (calidades). Se gastan.
- Cada edificio se abre por separado; cajas fuertes piden su propia herramienta.
- **Alarmas** y **perros** avisan al dueño y a la banda.
- **Horario de asalto**: cada aguantadero elige una franja diaria en la que puede ser asaltado; fuera de ella está protegido. Cuida al que no juega todo el día. (Decisión propia.)
- Llevarse todo (muebles, autos) necesita un ítem rarísimo.

### Bandas
- Hasta 30 miembros (a validar, para ciudades de 30–60). El grupo activo sigue siendo de 4.
- Rangos propios definidos por la banda.
- Disputan regiones; treguas y alianzas con reglas simples dentro del juego (pacto con duración).
- La **Isla Grande** da mejores tasas de blanqueo y cuota de todas las bandas. Quien la controle al Operativo queda como Patrón del Río en el salón de la fama de esa temporada.

---

## 13. Clima y el río (ideas propias)

- Ciclo de día y noche.
- **Tormentas de verano**: menos visibilidad, menos ruido; buen momento para un golpe.
- **Crecientes y bajantes**: abren o cierran pasos entre islas.
- **Niebla en el río**: esconde lanchas.

---

## 14. Monetización

- **100% gratis.** Si algún día se cobra algo, solo **cosméticos**, sin ventaja de juego.
- Nada de pagar para entrar a servidores "limpios": el acceso a ciudades de veteranos se gana con Chapa.
- Sin apuestas con plata real. La timba de la Pensión (truco, bingo) usa solo plata del juego.

---

## 15. Tono, sensibilidad y cuidado legal

**Objetivo:** que nadie pueda decir que el juego enseña o promueve delitos reales, y que no ofenda a la ciudad que lo inspira.

- **Ciudad ficticia**: nombre inventado, lugares estilizados y reconocibles por su forma (río, barranca, islas, monumento, silos), nunca por su nombre real. No se nombra la ciudad real en el juego.
- **Nada real como blanco**: bancos, casinos, comercios, museos, clubes, empresas, fuerzas de seguridad: todo inventado.
- **Sin bandas, personas, víctimas ni hechos reales.** Sin narcotráfico. Sin estigmatizar barrios: ningún barrio ficticio es "el peligroso" que remite a uno real.
- **Mecánicas abstractas**: abrir una cerradura es mantener una tecla; blanquear es un menú. El juego no muestra técnicas reales.
- **El delito tiene consecuencias** dentro del juego y la policía es un rol jugable y atractivo, no un enemigo caricaturizado.
- Tono arcade y humor; nada de violencia gráfica explícita.
- Clasificación por edad a definir (orientativo: mayores de 16).
- Antes de publicar abiertamente o monetizar: consulta con un abogado en propiedad intelectual y contenidos de Argentina, y búsqueda del nombre final en el INPI.

---

## 16. Plataforma, servidores y tecnología

- Unity 6 (URP), build **Web**. Tercera persona, cámara al hombro (validado en H1).
- **Ciudades de 30–60 lugares** (humanos + IA). Si se llena de humanos, se abre otra.
- Servidor dedicado **autoritativo**; transporte WebSocket; cliente con predicción.
- **Transacciones atómicas** para todo movimiento de plata e ítems (nada de duplicados ni pérdidas por una caída).
- Herramientas de moderación y reportes **antes** de abrir al público. Protección contra DDoS y servidor en **Sudamérica** desde el lanzamiento.
- Arquitectura: ver `CLAUDE.md` y `docs/decisiones/`.

---

## 17. Fuera de alcance (por ahora)

Gráficos realistas; ciudad tamaño GTA; tráfico y peatones densos; historia guionada; construcción libre pieza por pieza; más de 60 lugares por ciudad; celulares; chat de voz; pagar para ganar; armas, autos o marcas reales; aviones y helicópteros.

---

## 18. Preguntas abiertas

- Nombre del juego y de la ciudad.
- ¿Los jugadores IA se marcan como IA? (recomendado: sí)
- Tamaño de grupo (4) y de banda (30): validar en pruebas.
- ¿Policía humana con cupo fijo o proporcional a los ladrones humanos?
- ¿Cuánto dura la condena en la Alcaidía y qué tan fácil es fugarse?
- Clasificación por edad.
