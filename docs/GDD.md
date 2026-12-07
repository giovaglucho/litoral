# Documento de diseño — Litoral (nombre provisorio)

Versión 1.2 · 2026-12-07 · Estado: **borrador para aprobación del supervisor**.
Reemplaza a la versión 0.1. La 1.1 sumó lo observado en un video de partida del género (flujo, ritmos, interacción); la 1.2 suma un segundo video de 6 h (aguantadero por dentro, asaltos, policía jugable, bandas y negocios, cierre de temporada) y la decisión de **arte realista**. Todo adaptado a Litoral. Mapa y lugares: `docs/MUNDO.md`. Hitos: `docs/HITOS.md`.
Maqueta visual (estilizada, reemplazada por la decisión de arte realista del §16 para el aspecto; sigue valiendo para la paleta y el ambiente): https://claude.ai/artifact/Pf7Fj8mJq7gNnD4c4uUpgS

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

0. **Primera vez**: bajás del colectivo en la Terminal. En la boletería te piden el documento: ahí se arma el personaje (cara, piel, pelo, barba, ropa) y el apodo. Un personaje de la Terminal te manda a la Pensión. Todo jugable, sin menús sueltos.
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

**Ritmo buscado** (a validar en pruebas): un golpe chico dura alrededor de un minuto adentro del local; la policía llega en menos de un minuto después de la alarma; cruzar la Ciudad en auto lleva un par de minutos. La Pensión queda **dentro** de la Ciudad (Barrio Estación), así no hay viajes largos ni pantallas de carga entre el refugio y los golpes: en el género, ese viaje pesa mucho y aburre.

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

**Un turno de policía, paso a paso**
1. **Alistarse** en la mesa de entradas de una comisaría (el turno se toma como un trámite, en el lugar).
2. **Elegir equipo** según el rango alcanzado: cada rango abre un juego más completo (arma larga, arma corta, chaleco, patrullero, consumibles). El juego básico es gratis; los mejores cuestan **méritos** ganados en turnos anteriores.
3. **Patrullar**: el policía ve en pantalla los avisos de la Ciudad (alarmas, golpes en curso, pedidos de captura) como marcas. El patrullero es más rápido que un auto común.
4. **Intervenir**: perseguir a pie o en auto; a un rendido o derribado se lo **palpa y esposa** (acción con barra) y se lo lleva al patrullero o directamente queda detenido.
5. **Entregar lo secuestrado** en la comisaría: el botín del detenido aparece en una grilla de "secuestros" y el policía cobra un **premio** proporcional (no se queda con los ítems: decisión propia, para que ser policía no sea otra forma de robar).
6. Si cae, vuelve a la comisaría con el equipo básico; la espera crece si cae seguido.
7. **Terminar el turno**: devuelve el equipo de la fuerza y cobra el sueldo.

---

## 5. Golpes

### Golpes chicos (siempre disponibles)
Kiosco, almacén, farmacia, estación de servicio, casas del barrio residencial, cajeros, autos estacionados (baúl).

**Paso a paso de un golpe chico**
0. (Opcional) Planificar en la **pizarra** del aguantadero: el mapa del barrio con marcas propias de objetivos, compradores y rutas.
1. Marcar como vecino: entrada, cámaras, panel de alarma, salida. Muchos locales tienen **puerta de servicio** al fondo y el **panel de alarma en la pared de afuera**: manipularlo antes de entrar permite un golpe silencioso.
2. Desactivar o romper cámaras / panel (opcional, hace ruido o lleva tiempo).
3. Entrar: en silencio (lento, con ganzúa) o a la fuerza (rápido, dispara la alarma y la cuenta regresiva).
4. **Controlar al personal**: apuntado, el empleado no avisa. Si lo lastimás, sube el *pedido de captura*.
5. Abrir caja registradora, vitrinas, cajones y cajas fuertes. Cada mueble tiene su acción (abrir, romper, revisar) y su tiempo. Algunas cajas fuertes **no se abren sin su llave** o una herramienta: la llave sale de otro golpe o del trueque.
6. Revisar un mueble abre su contenido en grilla (§17) y pasás lo que te sirve a la mochila.
7. Llenar la mochila y salir antes de que llegue la policía o la competencia.

**Reacción de la gente**: el empleado apuntado levanta las manos y queda quieto (si dejás de apuntarle mucho tiempo, puede intentar avisar). Los clientes y vecinos se tiran al piso o salen corriendo y llaman a la policía. Toda la Ciudad recibe un aviso de "golpe en curso" con el barrio, no con la dirección exacta.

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
Cada evento llega como un **dato con reloj**: un aviso del tipo "un cajero del Centro va a tener mucha plata en 8 minutos", visible para todos. Todos corren al mismo lugar: ahí se cruzan ladrones, policías y la competencia.

### Avisos de la Ciudad
Carteles cortos para todos los presentes: alguien con pedido de captura, un golpe grande en curso, un premio en la timba, un terreno que se libera. Sirven para que la ciudad se sienta habitada (también por los jugadores IA).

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

**Caer o ser arrestado**: la imagen se apaga a blanco y negro y aparece un parte corto (qué perdiste y por qué). Se elige dónde volver: la Pensión, o tu **aguantadero** si tenés uno (o la Alcaidía si te arrestaron).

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
- **Derribo**: antes de morir quedás en el piso con un contador; podés **rendirte** desde ahí (te esposan y vas a la Alcaidía con el equipo puesto) o esperar a que un compañero te levante. Un policía puede esposarte; un rival, rematarte.
- **Rendición**: manos arriba; evita el daño y habilita el arresto.
- No letales para la policía: esposas, bastón, aturdidor (a validar).

---

## 8. Vehículos

- Auto de alquiler gratis en playas de estacionamiento al empezar.
- Auto propio: necesita terreno con garaje.
- Tipos: auto, camioneta (más carga), moto, lancha y **moto de agua** (islas y río); más adelante, avioneta en el aeródromo (fuera de alcance por ahora).
- Baúles que se fuerzan; carga visible en mano o en el baúl.
- **Carga física**: los cajones grandes (contrabando, cajas fuertes, mercadería) se llevan **con las dos manos**: no podés disparar ni correr rápido, y hay que cargarlos al baúl o a la camioneta.
- Cámara en auto: de persecución, alta y alejada, para ver la calle y a los perseguidores.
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
| Reducidor (en la Ciudad) | Botín común | El más simple; paga poco. Atiende desde una **camioneta que cambia de lugar** cada tanto (marcada en el mapa), así su puerta no se vuelve una trampa fija |
| Desarmadero (en el Cordón) | Autos y autopartes | Afuera, sin ley |
| Fleteros del Puerto | Mercadería grande, contrabando | Pagan más; entrega con camioneta |
| Compradores de las Islas | Piezas especiales | Pagan mejor; peligroso llegar |

### Blanqueo
1. Abrir cuenta en el Banco Ribereño (como vecino, con un mínimo de plata). **Sin cuenta, nada se blanquea**: ni la cueva ni el escritorio del aguantadero funcionan.
2. Antes de tener aguantadero: la **cueva** o el dueño de la Pensión blanquean por comisión.
3. Con terreno propio: un **escritorio de blanqueo** en el aguantadero (dejás plata negra y se va pasando a la cuenta de a poco, incluso desconectado) y, más arriba, un **comercio fachada** (lavadero, remisería, kiosco) que blanquea más rápido; ambos se mejoran.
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
- **El parte del Operativo**: cada jugador ve una pantalla de cierre con lo que hizo en la temporada (golpes, arrestos, escalón, zonas, bandas) y lo que el Operativo le secuestró, y cuánta **Chapa** ganó por eso. Es el momento de orgullo de la temporada: tiene que verse bien y poder compartirse. (En lugar de un juicio, como en el género: es un recuento de hazañas, no una condena.)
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
- **Por dentro es jugable**: cama (punto de regreso al caer), **pizarra de planificación**, computadora con el mercado negro, **depósito en grilla**, **escritorio de blanqueo**, mesa de trabajo para abrir cajas robadas, garaje para el auto propio. Cada mueble se compra y se coloca.
- Construcción por ítems: rancho, galpón, cercos, talleres, garaje, cajas fuertes, estanterías, banco de trabajo.
- Lugares cercanos dan bonus (un muelle acelera las lanchas, un monte tupido oculta del mapa).

### Asalto y defensa (metáfora física, propia)
- Cada edificio tiene **cerramientos** con resistencia: candado, reja, puerta blindada (calidades).
- Los atacantes usan **herramientas** con potencia: cortafierro, amoladora, soplete (calidades). Se gastan.
- **Forzar lleva minutos, no segundos**: al empezar aparece un **reloj** visible para el atacante, y el dueño y su banda reciben un aviso con la ubicación. El atacante puede alejarse y volver (el reloj sigue), pero tiene que aguantar la posición hasta que termine: así hay tiempo real para que el dueño vuelva a defender.
- Cada edificio se abre por separado; cajas fuertes piden su propia herramienta.
- **Alarmas** y **perros** avisan al dueño y a la banda.
- **Horario de asalto**: cada aguantadero elige una franja diaria en la que puede ser asaltado; fuera de ella está protegido. Cuida al que no juega todo el día. (Decisión propia.)
- Llevarse todo (muebles, autos) necesita un ítem rarísimo.

### Bandas
- Hasta 30 miembros (a validar, para ciudades de 30–60). El grupo activo sigue siendo de 4.
- Rangos propios definidos por la banda.
- **Pantalla de la banda**: aviso del jefe, novedades (quién entró, quién subió de rango, cobros), **caja de la banda** (se puede pasar plata a la cuenta propia según rango), reputación, beneficios activos (blanqueo más rápido, zonas y comercios controlados), disputas en curso.

### Comercios protegidos (control de negocios de la Ciudad)
- Cada comercio de la Ciudad (kiosco, estación de servicio, boliche, banco, casino-hotel) puede quedar **bajo la protección** de una banda: le deja una ganancia por hora a su caja.
- Para disputarlo, una banda pone una **apuesta** desde su caja y se anota para una **toma**, con día y hora fijados (aviso para todos). A esa hora, en el comercio, pelean las bandas anotadas con grupos del mismo tamaño y tiempo límite: gana quien controla el lugar al final.
- Los comercios protegidos **no se pueden robar** por la banda que los protege, pero sí por otras (que así le "faltan el respeto").
- Valores (apuestas, ganancias, tamaños) en datos y a validar en H10.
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
- **Dirección de arte: realista** (decisión del supervisor, 2026-12-07). Personajes, autos, edificios y vegetación con aspecto real, luz de día creíble y atardecer sobre el río. Consecuencias:
  - se usan **modelos y texturas de terceros con licencia comercial** (registrados en `docs/LICENCIAS.md`), adaptados a la ciudad;
  - el navegador obliga a cuidar el peso: niveles de detalle, texturas comprimidas, carga por zonas;
  - antes de invertir, una **prueba descartable de realismo** (H1.4) mide cómo se ve y a cuántos FPS corre en la PC del supervisor y en una notebook. Si el navegador no alcanza, se discute: bajar calidad o pasar a versión de escritorio.
- La caída del servidor en plena partida es lo peor que le puede pasar a este género (se vio en el video de referencia): reconexión automática y guardado frecuente desde el hito de multijugador.
- **Ciudades de 30–60 lugares** (humanos + IA). Si se llena de humanos, se abre otra.
- Servidor dedicado **autoritativo**; transporte WebSocket; cliente con predicción.
- **Transacciones atómicas** para todo movimiento de plata e ítems (nada de duplicados ni pérdidas por una caída).
- Herramientas de moderación y reportes **antes** de abrir al público. Protección contra DDoS y servidor en **Sudamérica** desde el lanzamiento.
- Arquitectura: ver `CLAUDE.md` y `docs/decisiones/`.

---

## 17. Pantalla, cámara e interacción

Disposición pensada para que la información esté siempre en el mismo lugar. El diseño gráfico es propio (estética litoraleña, ver la maqueta), no se copia el de ningún juego.

- **Cámara a pie**: tercera persona al hombro (validada en H1.2), personaje a un tercio de la altura de la pantalla.
- **Pantalla de juego**:
  - arriba a la izquierda, minimapa;
  - arriba al centro, rumbo (puntos cardinales y marcas);
  - arriba a la derecha, objetivo actual y eventos con reloj;
  - centro arriba, avisos grandes (alarma con cuenta regresiva, pedido de captura, eventos);
  - abajo a la izquierda, vida, chat y avisos de la Ciudad;
  - abajo al centro, rol, fama y efectos activos;
  - abajo a la derecha, armas y herramientas en ranuras numeradas.
- **Interacción**: al mirar algo aparece un menú chico al lado con 1–3 acciones (por ejemplo: abrir en silencio / romper; comerciar / hablar). Las acciones largas muestran una barra y se cancelan al moverse o recibir daño (patrón Iniciar → Completar / Cancelar).
- **Inventario en grilla**: la mochila, los muebles, el baúl, el escondite y los compradores usan la misma grilla; cada ítem ocupa casillas según su tamaño. Ranuras de equipo al costado (arma principal, arma corta, chaleco, herramientas).
- **Mapas**: mapa de la Ciudad en 2D limpio con íconos y marcas propias; mapa de afuera con zonas hexagonales.
- **Diálogos**: personajes de la Pensión y la Terminal hablan con opciones de respuesta, con voz rioplatense escrita.
- **Lista de ciudades**: nombre, días que le quedan a la temporada, cuánta gente hay (humanos y IA).

---

## 18. Fuera de alcance (por ahora)

Gráficos realistas; ciudad tamaño GTA; tráfico y peatones densos; historia guionada; construcción libre pieza por pieza; más de 60 lugares por ciudad; celulares; chat de voz; pagar para ganar; armas, autos o marcas reales; aviones y helicópteros.

---

## 19. Preguntas abiertas

- Nombre del juego y de la ciudad.
- ¿Los jugadores IA se marcan como IA? (recomendado: sí)
- Tamaño de grupo (4) y de banda (30): validar en pruebas.
- ¿Policía humana con cupo fijo o proporcional a los ladrones humanos?
- ¿Cuánto dura la condena en la Alcaidía y qué tan fácil es fugarse?
- Clasificación por edad.
- Si la prueba de realismo (H1.4) no corre bien en el navegador: ¿bajamos calidad o hacemos versión de escritorio?
