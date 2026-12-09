# Documento de diseño — Litoral (nombre provisorio)

Versión 3.0 · 2026-12-08 · Estado: **aprobado por el supervisor** (sesión 13). Ajustes de la sesión 18 aprobados: lavado solo en la base, todo con E y la rueda, plata como objeto en la grilla, árbol de Envíos con H.
Reemplaza a la 2.0. Criterio del supervisor (sesión 13): **el contenido de Litoral es igual al del género tal como lo describe su wiki pública**; donde la 2.0 se apartaba, se corrige, manteniendo todo lo demás. Identidad propia en nombres, textos, pantallas y arte; los valores medidos del género se pueden adaptar (criterio de originalidad en `CLAUDE.md`). Mapa y lugares: `docs/MUNDO.md`. Hitos: `docs/HITOS.md`.

> Todos los nombres de este documento son propios y **provisorios**. Todos los números de balance se definen en pruebas y viven en archivos de datos, nunca en el código. Del juego de referencia del género se adaptan ítems, cantidades y valores medidos; nunca se extraen sus assets ni su código (`CLAUDE.md`).

**Cambios de la 3.0 respecto de la 2.0** (comparación con la wiki del género, sesión 13): temporada de 7 días; bandas de hasta 100; fama con venta +0/10/20/35/50 % y el solo arranca en 4; cuenta del banco con costo de apertura y cargada solo lavando; patrullero menos ágil que el auto del ladrón; sin reparación de equipo; producción igual al género (cultivo y laboratorio químico); asalto a bases con decodificadores y fusibles; escondite del Parador solo para plata; ruleta con fichas como en el género (corrección de la sesión 19); y lo que faltaba: rincones del Penal, primera misión guiada, llaves con nombre, objetos que se llenan robando, basura con plata, billete de lotería, mapa con capas y GPS, búsqueda en tres niveles (aviso, cerco en el Paso, captura), traer el auto, casillero de llaves y elevador, aguantadero de armas, diez distritos con lugares especiales y atajos, códex e invertir el mouse.

**Cambios de la 2.0 respecto de la 1.2:** escritorio (Windows) en vez de navegador; arte semirrealista; sin islas; refugio afuera de la ciudad y cárcel jugable de inicio; roles, golpes grandes, economía, vehículos y bases con las reglas del género; Prontuario en vez de Chapa; sin pesos/dólares, sin Alcaidía, sin comercio fachada, sin Terminal; grupo de 3 y bandas de hasta 12.

---

## 1. Visión

Una ciudad online del Litoral, gratis, para PC. Salís del Penal con un bolso y nada más, y tenés una **temporada de 7 días** para subir: de recién salido a dueño de una parcela, de ahí a una banda que controla un distrito y, arriba de todo, **el Patrón**. Podés hacerlo robando, persiguiendo ladrones como policía, o un poco de cada cosa.

La ciudad nunca está vacía: si no hay suficientes personas, **la completan jugadores IA** (ladrones, policías y vecinos) que juegan con las mismas reglas que vos, **no se distinguen de un humano** y le van dejando el lugar a la gente real a medida que entra.

### Pilares
1. **Siempre hay juego.** Un solo humano en el servidor ya tiene una ciudad viva: policías que patrullan, ladrones que compiten por el botín, vecinos que ven y avisan.
2. **El golpe es fácil, salir es lo difícil.** Robar dura un minuto; llegar vivo al comprador con la mochila llena es la partida.
3. **Ley adentro, nada afuera.** La Ciudad tiene policía, rendición y coima. El Cordón no tiene nada de eso.
4. **Plata sucia y plata limpia.** Lo que llevás encima se puede perder; lo que lavaste, no.
5. **El techo es social.** Lo más alto no es un arma: es tener territorio y cobrarle impuesto a los de abajo.
6. **Identidad litoraleña.** Se siente rosarina sin ser Rosario: río marrón, barranca, silos, bulevares, monumento.

### Tono
Arcade y con humor, como una película de ladrones de barrio. El delito es un juego de riesgo con consecuencias, no una instrucción ni una apología (ver §15).

---

## 2. Estructura del mundo

| Zona | Reglas | Qué hay |
|---|---|---|
| **La Ciudad** (con ley) | Policía, alarmas, testigos, rendición, coima. Al entrar elegís rol. | Locales, casas, banco, museo, casino-hotel, puerto, comisarías, playas de estacionamiento |
| **El Cordón** (sin ley) | Nadie te protege; cualquiera te puede atacar. No hay roles. | El Parador (refugio inicial), parcelas y asentamientos en hexágonos, distritos, compradores, el distrito central (premio máximo) |
| **Los Pasos** | Únicas conexiones entre la Ciudad y el Cordón; la policía puede cortarlos un rato. | El Puente y los accesos de las autopistas |

El río y la costanera son parte del paisaje de la Ciudad. **No hay islas jugables.** Ver el plano en `docs/MUNDO.md`.

---

## 3. Bucle de juego

0. **El Penal** (inicio y fin de cada temporada): cárcel jugable. Pabellones con celdas, patio, comedor, baño, gimnasio y un ala de abajo con la sala de la silla eléctrica (vacía; más adelante, escena de castigo para tramposos). En el pasillo norte, **tablón de tareas, teléfono y buzón** (correo); en el pasillo este, el **tatuador** (primer tatuaje, ver la Autoridad, **cambiar apodo**). Ahí armás el personaje, ves tu Prontuario y tus tatuajes; para salir usás el **cartel de salida de tu celda**, que abre la elección de ciudad.
1. **Salir al Parador**, el refugio común en la ruta del Cordón: zona segura, escondite chico **solo de plata**, mercado negro (desde una computadora), ruleta, trueque por la puerta de atrás y playa de autos al lado. El dueño te lava plata por comisión. La primera vez, la **primera misión guiada** (§5) te lleva de la mano.
2. **Alquilar un auto** gratis y cruzar un Paso hasta la Ciudad.
3. **Elegir rol** al entrar: vecino, ladrón o policía.
4. **Marcar** un objetivo como vecino: entradas, panel de alarma, ruta de escape.
5. **Dar el golpe**: entrar, controlar al personal, abrir muebles, llenar la mochila.
6. **Escapar**: perder a la policía y a la competencia.
7. **Vender** al reducidor o a compradores del Cordón (más plata, más riesgo).
8. **Lavar** la plata sucia en el escritorio de lavado de tu base.
9. **Invertir**: parcela, base, garaje, talleres, banda.
10. **Repetir** más arriba en la escalera, hasta que llega **el Operativo** y cierra la temporada; lo secuestrado se convierte en años de **Prontuario** y volvés al Penal.

**Primera misión guiada ("Vida nueva")**: hablar con el dueño del Parador → sacar un auto en la playa → ir a la Ciudad → ponerse el pasamontañas → pasar un objeto valioso de un mueble a la mochila → vendérselo al reducidor → juntar la plata de la mesa → volver al Parador. Cada paso se tilda en el objetivo de arriba a la derecha.

**Ritmo buscado** (a validar): un golpe chico dura alrededor de un minuto adentro del local; la policía llega en menos de un minuto después de la alarma; cruzar la Ciudad en auto lleva un par de minutos. El viaje entre el Cordón y la Ciudad existe (como en el género) y se cuida que no aburra: rutas con algo que ver, eventos en el camino y pantallas de carga cortas.

---

## 4. Roles en la Ciudad

El rol se elige al entrar a la Ciudad y solo existe ahí. En el Cordón no hay roles.

| | Vecino | Ladrón | Policía |
|---|---|---|---|
| Cómo se activa | Entrar a cara descubierta | Ponerse el pasamontañas (en cualquier lugar de la Ciudad) | Anotarse en una comisaría, **si hay cupo**; o responder un llamado de refuerzo |
| Qué puede hacer | Recorrer, marcar objetivos, **abrir la cuenta del banco** (solo como vecino), comprar | Robar locales, casas, cajeros, bóvedas, cargamentos; vender botín | Atender alarmas, perseguir, ordenar rendirse, esposar, secuestrar mochila y carga, aceptar o rechazar coimas |
| Qué no puede hacer | Usar armas, robar, vender botín | — | Dañar a quien no sea ladrón; saquear, abrir muebles o comerciar durante el turno |
| Equipo | El propio | El propio | El de la fuerza, gratis, según su rango; se devuelve al terminar |
| Ingresos | Ninguno directo | Venta de botín | Sueldo + pago por arresto (mucho más que por derribar) + **una parte de lo secuestrado, en objetos y plata**; tope por turno; se cobra al terminar |
| Si cae | **Conserva todo**; la policía no lo puede dañar (otros ladrones sí) | Ver §6 | Pierde el equipo de la fuerza y la insignia usada; la espera para volver crece si cae seguido |
| Cómo sale | — | **Solo saliendo de la Ciudad**: sacarse el pasamontañas no alcanza. Desconectarse siendo ladrón equivale a caer. | Terminar el turno |

**El policía, paso a paso**
1. **Anotarse** en la mesa de entradas de una comisaría (si hay cupo; en grupo, todos tienen que estar ahí).
2. **Elegir equipo** según el rango: el básico es gratis; los mejores se habilitan gastando **insignias** (se encuentran en la Ciudad, salen con el sueldo o se compran; qué insignias se pueden comprar depende del distrito donde vivís). En una ciudad recién abierta los patrulleros solo tienen **pistola**; el resto del equipo se habilita a medida que la ciudad envejece. El cupo se revisa **antes** de abrir la pantalla de equipo.
3. **Patrullar**: ve en pantalla las alarmas y golpes en curso. El patrullero es básico y **menos ágil que los autos de los ladrones** (puede tirar bolardos); la sirena y la orden de "¡rendite!" dan bonificaciones cortas al pago.
4. **Intervenir**: a un rendido o derribado se lo **esposa** (acción con barra) y se lo entrega tras una demora. Otros ladrones pueden intentar liberarlo. Puede quitar taladros y reparar paneles de alarma. Puede cortar un Paso un rato.
5. **Coima**: el arrestado puede ofrecer plata desde su cuenta; el policía acepta o no. Si acepta, el ladrón conserva todo.
6. **Faltas**: dañar a quien no debe, matar a un rendido o esposado (paga cero) o manejar mal con sirena suman puntos; al acumular, celda corta o fin del turno.
7. **Terminar el turno**: devuelve el equipo de la fuerza, recupera sus cosas y cobra.

Si faltan policías humanos, la **policía IA** cubre la Ciudad (§9): nunca queda sin ley. Rangos de la fuerza con nombres propios (por ejemplo agente, sargento, subcomisario, comisario).

---

## 5. Golpes

### Golpes chicos (siempre disponibles)
Kiosco, almacén, farmacia, estación de servicio, joyería, locales de comida, oficinas, casas, cajeros, baúles de autos.

**Paso a paso**
0. (Opcional) Planificar en la **pizarra** de tu base.
1. Marcar como vecino: entrada, cámaras, **panel de alarma en la pared de afuera**, puerta de servicio, salida.
2. Romper cámaras o manipular el panel (opcional, lleva tiempo o hace ruido).
3. Entrar: en silencio (con una ganzúa de un solo uso, objeto de la mochila) o rompiendo (dispara la alarma con cuenta regresiva); las dos tardan lo mismo. La caja registradora también se abre con ganzúa o rompiéndola; la vitrina solo se rompe.
4. **Controlar al personal**: el empleado apuntado levanta las manos y no avisa. Lastimar sube el pedido de captura.
5. Abrir caja, vitrinas, gabinetes y cajas fuertes; cada mueble tiene su acción y su tiempo. Algunas cajas fuertes **piden su llave** o el **minitaladro**.
6. Revisar un mueble abre su contenido en grilla (§17); pasás lo que sirve a la mochila.
7. Salir antes de que llegue la policía o la competencia.

**Llaves con nombre**: cada llave dice qué abre y dónde. *Llave de caja fuerte* (la de una sucursal concreta, p. ej. la del bar de la peatonal), *llave de cuarto* (izquierdo o derecho de la estación de servicio, el reservado del club), *tarjeta* (depósito del casino-hotel, bóveda del museo, cuarto cerrado de la comisaría) y *tarjeta de golpe grande* (armería, bóveda de oro). Los cuartos cerrados pueden tener un gabinete, una caja fuerte con llave, cajas para el minitaladro o una **computadora** que carga el pendrive. Las llaves y tarjetas salen robando en otros lugares: un golpe chico da la llave del siguiente.

**En la calle también hay**: **contenedores de basura** (se revisan como vecino, sin alarma: basura de $ 10 que se apila, efectivo, anillos, paquetes que se abren, historietas, fichas, llaves y, casi nunca, una figurita dorada legendaria; cada casilla tarda 1,1 s en mostrarse); **armas de arranque tiradas** por la Ciudad (nadie reaparece con arma). Objetos con **uso escondido** que valen más usados que vendidos: llaves, inhibidor, **billete de lotería** (se raspa y puede dar un premio grande).

**Reacción de la gente**: empleados con manos arriba, clientes al piso o corriendo, aviso de "golpe en curso" con el barrio (no la dirección).

### Colecciones
Algunos objetos chicos forman **juegos** (por ejemplo, una serie de figuras o de relojes). En la **mesa de colecciones** de tu base se empaqueta el juego completo como **cargamento**, que vale mucho más y solo se vende en la Ciudad: hay que llevarlo con las dos manos y en el auto. Les da sentido a los objetos chicos y genera viajes con riesgo.

### Golpes grandes (necesitan herramienta o tarjeta)
Para los golpes grandes se cargan **objetos que se llenan robando** (se compran vacíos en el mercado negro después de desbloquearlos) y se cambian en el **trueque** (puerta de atrás del Parador, "mercadería por mercadería"):

| Objeto | Cómo se llena |
|---|---|
| Cámara de acción | Llevándola encima mientras hacés las actividades de ladrón que dice su ficha (desde fama 2) |
| Tablet de códigos | Abriendo cajas fuertes con la tablet encima; medidor de 4 pasos |
| Pendrive de hackeo | Usando las computadoras de los cuartos cerrados |
| Juego de llaves de cajas de seguridad | Abriendo cajas de seguridad del banco |
| Evidencias | Se juntan sueltas (hacen falta 20) |

| Se recibe | Se entrega | Sirve para |
|---|---|---|
| Taladro pesado | 1 cámara de acción llena + 2 pendrives llenos + $ 50.000 | Bóveda del Banco Ribereño |
| Tarjeta de la bóveda de oro | 1 juego de llaves de cajas de seguridad lleno | Bóveda de oro |
| Tarjeta de la armería | 20 evidencias | Armería de la comisaría |
| Cortavidrios | 3 tablets de códigos llenas | Vitrina del Museo de la Barranca |

El **inhibidor** (para el auto exhibido) se compra. Colocar el taladro pesado **avisa a toda la Ciudad**. El minitaladro abre cajas fuertes chicas, nunca la bóveda.

| Golpe | Qué pide |
|---|---|
| Bóveda del Banco Ribereño | Taladro pesado |
| Bóveda de oro del Banco Ribereño | Tarjeta que se arma juntando el juego completo de llaves de las cajas de seguridad |
| Armería de la comisaría | Tarjeta que se canjea por evidencias |
| Museo de la Barranca (pieza de exhibición) | Cortavidrios |
| Auto exhibido en el casino-hotel Costa Sur | Inhibidor |

### Fama y pedido de captura
- **Fama**: **5 niveles**. Sube mientras seguís de ladrón en la Ciudad. Da tres bonos: **venta de objetos** al reducidor (+0 / +10 / +20 / +35 / +50 % según el nivel), **venta de carga** al contrabandista y **chance de botín extra** al revisar muebles; los riesgos crecen con ella. **El que juega solo arranca en 4** (modo solo, difícil, con su ícono).
- **Pedido de captura**: calavera de **3 niveles**; sube si matás vecinos. En el 3 (**más buscado**, calavera roja) toda la Ciudad ve dónde estás. Es distinto de la fama.
- **La búsqueda** (sesión 14; no hay un círculo fijo en el mapa): la presión viene en tres niveles.
  1. **Aviso y respuesta**: la denuncia llega por radio; van la patrulla más cercana y un refuerzo, que buscan donde te vieron. El ladrón ve en la tarjeta del golpe cuánto falta para que llegue la policía.
  2. **Cerco en la salida**: tras la denuncia, un policía corta el Paso un rato (más adelante, patrulleros y bolardos). **Escapar de verdad es cruzar el Paso con vida o vender el botín**: ahí cuenta el golpe como escapado.
  3. **Captura, rendición o coima** (ver §6).

### Eventos de la Ciudad
Llegan como un **dato con reloj**, visible para todos: un cajero que se recarga con plata, un **aguantadero de armas cuya ubicación se filtra**, un blindado, una carga valiosa en el baúl de un auto. Todos corren al mismo lugar.

### Avisos de la Ciudad
Carteles cortos para todos: alguien con pedido de captura, una bóveda forzada, un premio en la timba, una ciudad nueva abierta. También los generan los jugadores IA.

---

## 6. Riesgo y pérdida

Siempre hay una salida "menos mala" que cuesta algo: **caer < rendirse < coima**.

| Situación | Qué perdés | Qué conservás |
|---|---|---|
| Ladrón derribado | Nada todavía: un compañero te levanta o un policía te esposa | — |
| Ladrón muerto en la Ciudad | Mochila y equipo puesto | Plata limpia, auto |
| Ladrón que se rinde o es arrestado | La mochila y la carga (secuestradas) | Equipo puesto |
| Ladrón que paga coima y el policía acepta | La coima (desde tu cuenta) | Todo lo demás |
| Vecino atacado en la Ciudad | Nada | Todo |
| Policía caído | Equipo de la fuerza e insignia usada | Lo personal; espera creciente |
| Cualquiera caído en el Cordón | Todo lo que lleva encima | Plata limpia |
| Base asaltada | Lo que había en los edificios abiertos (incluida la plata a medio lavar) | Plata limpia, edificios no abiertos |
| Fin de temporada (el Operativo) | Parcelas, bases, vehículos, ítems, plata | Prontuario, cosméticos, apodo, apariencia, configuración |

**Caer o ser arrestado**: la imagen pasa a blanco y negro con un parte corto (qué perdiste y por qué) y elegís dónde reaparecer: **tu base o el Parador**, con una cuenta regresiva. No hay cárcel durante la temporada.

**Desgaste**: el equipo pierde durabilidad cada vez que caés y **no se repara** (igual que en el género; la reparación queda como mejora futura, si el género la agrega).

**Protección contra ventas por error**: confirmación al vender ítems valiosos.

---

## 7. Combate

Peleas cortas, a corta distancia y con margen para reaccionar, rendirse o huir.

- Tiempo para matar alto, bonificación moderada en la cabeza, daño que cae fuerte con la distancia. Sin francotiradores.
- Un arma principal a la vez; cambiar tarda.
- Escondites (roperos, contenedores de basura) que ocultan, también del mapa policial.
- Barras de vida visibles solo para tu grupo.
- Armas ficticias, sin modelos ni marcas reales: pistolas, revólver, subfusiles, escopetas, un fusil. Variantes por calidad y accesorios.
- Chaleco con placas, botiquines.
- **Derribo**: antes de morir quedás en el piso con un contador; podés **rendirte** desde ahí o esperar que te levanten. Un policía puede esposarte; un rival, rematarte.
- **Rendición**: manos arriba; evita el daño y habilita el arresto.

---

## 8. Vehículos

Igual que en el género, adaptado a vehículos típicos argentinos. En el juego cada vehículo tiene **forma reconocible y marca inventada**, sin logos ni detalles que identifiquen la marca real. Las referencias de modelos reales para modelar quedan fuera del repo.

| Gama | Función |
|---|---|
| 1. Baja | Alquiler gratis y primer auto propio: hatchback chico y viejo, lento, baúl chico |
| 2. Utilitario | Furgón de carga: lento, el baúl más grande |
| 3. Media | Primer auto rápido: sedán o hatch moderno, baúl chico-medio |
| 4. Media-alta | Pickup: rápida y con buena carga, la mejor por la plata |
| 5. Alta | SUV: rápida y para todo, carga media |
| 6. Alta, deportivo | Huida rápida: hatch deportivo, muy buen manejo, baúl chico |
| 7. Tope | Superdeportivo importado: el más rápido, sin carga; también se roba exhibido en el casino-hotel |
| Aire | Helicóptero chico: estatus, sin carga; pide helipuerto y base en el distrito central (más adelante) |
| Policía | Sedán patrullero, pickup y furgón de traslado; no se compran |
| Ambiente y eventos | Blindado de caudales, furgón del reducidor, ambulancia, moto de agua en el río |

**Reglas**
- **Playas de estacionamiento** con dos opciones: **alquilar** un auto gratis si no tenés uno activo, o **traer tu auto**. Al pasar al auto propio, el de alquiler se devuelve y lo del baúl cae al piso.
- En la base, el **casillero de llaves** elige qué auto propio sale del garaje; el **elevador** permite cambiarle piezas en casa; en la Ciudad, el **taller de la estación de servicio** hace lo mismo.
- Auto propio: se compra según el **nivel de la parcela** y necesita **garaje** (de 1 o 2 lugares).
- **Mejoras** (solo auto propio): velocidad, aceleración, manejo, baúl, espacios de carga, radio policial.
- **Baúles** que cualquiera puede forzar en cualquier momento.
- **Carga física**: cajones, cajas fuertes y colecciones se llevan **con las dos manos** (sin disparar ni correr rápido) hasta el baúl.
- Al caer no perdés el auto ni sus mejoras; el Operativo se lleva todo.
- Cámara en auto: de persecución, alta y alejada.
- Los autos de ladrón son **más ágiles** que los patrulleros (que tiran bolardos, con espera); la policía puede cortar un Paso un rato.
- Rampas, pasajes y la barranca como rutas de escape.

---

## 9. La ciudad viva: jugadores IA

**El problema:** un juego de policías contra ladrones necesita mucha gente, y el multijugador llega tarde en el desarrollo. **La solución:** cada ciudad tiene una población objetivo y la completan **jugadores IA**.

**Reglas**
- **Población objetivo** por rol (valores en datos).
- Los jugadores IA **juegan con las mismas reglas** que un humano: roban, venden, lavan, persiguen, arrestan, asaltan bases, forman bandas, pierden la mochila.
- **No se distinguen de los humanos**: el jugador no tiene forma de saber quién es quién.
- **Cuando entra un humano**, un jugador IA de ese rol **se retira de forma natural** (termina el turno, se va por un Paso, entra a su casa). El humano no hereda lo de la IA.
- **Cuando sale un humano**, si la población quedó por debajo del objetivo, vuelve a entrar un jugador IA.
- La **policía IA tiene un mínimo** que nunca se va, para que la Ciudad nunca quede sin ley.
- Dificultad y personalidad por datos (cauteloso, agresivo, corrupto, honesto).

**Prioridad máxima: que la IA juegue bien de verdad.** Si los jugadores notan que la IA falla, no van a querer jugar. Cada hito que agrega IA se prueba con ese criterio.

**Además**, la gente del barrio (NPCs que no juegan): empleados, peatones, testigos que huyen y avisan, tráfico liviano.

**Arquitectura:** la IA vive en `Litoral.Simulation` y manda los mismos *inputs* que un jugador (ver ADR 0002).

---

## 10. Economía

Funciona **igual que en el género**.

### Plata sucia y plata limpia
- **Plata sucia**: efectivo encima, en el baúl o en la base. Se pierde, se secuestra, se roba. **Es un objeto de la grilla** (sesión 18, como en el género): una pila de una casilla que junta hasta **$ 25.000**; pasado eso, otra pila en otra casilla. Ocupa lugar en la mochila como cualquier objeto.
- **Plata limpia**: en tu cuenta del **Banco Ribereño**. Nadie te la saca hasta el Operativo.
- Sacar plata del cajero la vuelve sucia.

### Dónde se vende
| Comprador | Qué compra | Riesgo / pago |
|---|---|---|
| Reducidor (en la Ciudad) | Botín común | El más simple; atiende desde una **camioneta que cambia de lugar**. Paga en efectivo **sobre una mesa** y hay que juntarlo: unos segundos de exposición |
| Contrabandista (furgón, varios puntos) | Cargamentos y contrabando, tal como están | Cotiza costo, bono por fama y ganancia; hay que llegar en auto con la carga |
| Centro de ventas de tu zona del Cordón | Solo para quien tiene parcela ahí | Paga mejor, más riesgo |
| Comprador de colecciones (en la Ciudad) | Colecciones empaquetadas | El mejor pago; hay que llegar con la carga |

### Lavado
1. Abrir cuenta en el Banco Ribereño **como vecino**, pagando un **costo de apertura** en efectivo. En el banco **no se deposita efectivo**: la cuenta se carga solo lavando. Sin cuenta no se lava.
2. **Solo en la base** (sesión 18, como en el género: el dueño del Parador no lava). Sin base no se lava.
3. El **escritorio de lavado** pasa plata sucia a la cuenta de a poco, incluso desconectado; se mejora. Lo que todavía no se lavó queda expuesto si te asaltan.
4. Cada lavado (y cada compra en el mercado negro) paga **impuesto** hacia arriba en la escalera (§12).

### Refugio y timba
- El **escondite** del Parador es chico y **guarda solo plata** (los objetos van a la base).
- La **ruleta** del Parador (sesión 19, como en el género) se juega **solo con fichas**, nunca con efectivo. Junto a la mesa, la rueda elige **Jugar** o **Cambiar**. El cambio tiene dos pestañas: **Fichas** (comprarlas con el efectivo encima) y **Dinero** (venderlas). Es 1 a 1, sin comisión, y la plata del banco no sirve: hay que sacarla del cajero.
- Las **fichas son objetos de la mochila** y se apilan de a 100 por casilla: $ 1.000 (común), $ 5.000 (poco común), $ 25.000 (épica), $ 50.000 (legendaria) y $ 100.000 (exótica). Se pierden con la mochila si te agarran. El reducidor paga **$ 10 por ficha** (más la fama): hay que cambiarlas en la mesa.
- Cada **tirada dura 43 s**: 20 de apuestas con cuenta regresiva, 15 girando y 8 mostrando el resultado. El tope es **$ 200.000 por lugar** del tablero. Jugando, clic pone la ficha elegida, clic derecho saca la última, X saca todo y Tab va al cambio. Paga **en fichas**; las que no entran en la mochila quedan en la mesa hasta que haya lugar.
- **La plata ocupa lugar** (sesión 19). Si no entra, no se agarra: queda en el mueble o el contenedor como cualquier objeto, y el reducidor deja sobre la mesa lo que no entra ("hacé lugar"). El cajero y el escondite no dan más de lo que entra. Al pagar se usan primero las pilas más chicas, así se liberan casillas. Al reducidor no se le ofrece plata.

### Producción (igual que en el género)
| Negocio | Cómo funciona |
|---|---|
| **Cultivo** | Cuarto con mesas de plantas; ventiladores, bombas de agua y lámparas UV aceleran el crecimiento; la cosecha se vende |
| **Laboratorio químico** | Tres estaciones en cadena: **reactor** (reactivo → concentrado), **congelador industrial** (concentrado → cristales) y **mesa de laboratorio** (cristales → polvo). Si se corta una tanda se pierde lo que tenía; sale humo mientras trabaja |
| **Abrir cargamentos** | **Banco de cargamentos**: abre cajones y cajas fuertes robadas (rinde más que venderlas cerradas, pero tarda) |
| **Contrabando** | El inquilino compra contrabando con descuento; el **banco de contrabando** lo reempaqueta en una carga más valiosa (la impresora de etiquetas lo acelera, la caja de herramientas suma capacidad) y se vende al contrabandista |

Aviso antes de comprar contrabando si no tenés casa. Producir lleva tiempo y lo producido se puede perder en un asalto.

### Catálogo y desbloqueos
- **Mercado negro** en la computadora del Parador y de tu base, con pestañas **Equipo · Vehículos · Construcción**, secciones de nivel 2 y 3 bloqueadas con un botón "Ir" al árbol, y compra rápida. Se paga en efectivo.
- **Árbol de Envíos** (sesión 18: el del género entero, adaptado): se abre con **H desde cualquier lado**, desde el menú de Cacho o desde la computadora de la base, con la foto del contacto (Cacho) en el centro y **8 ramas**: Documentos, Vehículos, Construcción, Muebles, Armas, Producción, Equipo y Aparatos (171 casillas en tres niveles). Cada casilla se **desbloquea una vez** pagando y después cada unidad se **compra** en el mercado negro. Requisitos: la casilla anterior, el nivel del barrio y a veces años de condena; las no descubiertas se ven con "?". Se borra con la temporada.
- Lo disponible depende del nivel de tu parcela.

---

## 11. Temporadas y Prontuario

- Cada ciudad vive **7 días** (valor en datos). Las ciudades se abren escalonadas: siempre hay una nueva para entrar.
- **El Operativo** cierra la temporada: llega desde afuera y secuestra parcelas, bases, vehículos, ítems y plata.
- **Prontuario**: lo secuestrado se convierte en **años de prontuario**; cuanto más rico terminás, más largo. Es la única progresión que pasa de temporada, con **topes de 40 años por día y 40 por ciudad**.
- El Prontuario desbloquea tatuajes, cosméticos, ventajas chicas de arranque y el acceso a ciudades de veteranos (**500 años** de Prontuario).
- **El Penal**: la temporada empieza y termina en una cárcel jugable que funciona como menú (personaje, ciudad, tatuajes). Cambiar de ciudad tiene que ser simple, perdiendo lo de la ciudad anterior.
- Quien controla el distrito central al cierre queda como **el Patrón** de esa temporada.
- Emparejamiento: las ciudades se agrupan por edad para que un veterano del día 12 no aplaste a uno del día 1.

---

## 12. La escalera: bases, bandas y territorio

### Los cinco escalones
| Escalón | Qué tiene | A quién le paga impuesto |
|---|---|---|
| **Recién salido** | Cama y escondite en el Parador | Al dueño del Parador (comisión) |
| **Inquilino** | Parcela alquilada en un asentamiento del Cordón, casilla inicial | Al dueño del asentamiento |
| **Dueño de asentamiento** | Controla un asentamiento | A la banda del distrito |
| **Banda de distrito** | Controla un distrito (varios asentamientos) | A la banda del Patrón |
| **El Patrón** | Una sola banda por ciudad: controla el distrito central | — (cobra a todos) |

### Bases
- **El Cordón**: **10 distritos en anillos**: uno central de nivel III, tres de nivel II alrededor y seis de nivel I afuera; cada distrito tiene asentamientos en hexágonos **numerados**. Abajo del mapa, cuatro **atajos**: Casa · Centro de ventas · Parador · Ciudad. El número de ciudad se ve en una esquina.
- **Lugares especiales** en algunos hexágonos benefician a los asentamientos vecinos (varios pueden sumar): **búnker** (defensa), **fábrica de armas**, **fábrica de equipo**, **laboratorio**, **reservorio**, **puesto abandonado** y **mercado negro** (descuentos y bonos de negocio).
- Se alquila una parcela (solo en asentamientos con dueño) firmando el **cartel de alquiler** con un **título** (documento que se desbloquea en el árbol y se compra; su nivel tiene que coincidir con el del distrito), o se compra el asentamiento entero. Se empieza con una **casilla rodante**, con cerco y portón.
- La casa arranca con **computadora, botiquín y unos gabinetes**; el resto se coloca. **Por dentro es jugable**: cama (punto de reaparición), **pizarra de planificación**, computadora con el mercado negro, depósito y estanterías en grilla, **escritorio de lavado**, **mesa de colecciones**, banco de trabajo, garaje.
- Construcción por ítems: casa, cercos, garaje, cajas fuertes, estanterías, talleres de producción. Cada mueble se compra y se coloca; muebles y auto se pueden **mejorar**.
- Lugares cercanos dan bonificaciones.

### Asalto y defensa (igual al género, con metáfora propia)
- Cada edificio tiene un **panel de seguridad** con puntos de protección que suman los **fusibles** (el **fusible rojo**, raro y solo de botín, protege más).
- Los atacantes colocan **decodificadores** de distinta rareza en el panel; cada uno baja la protección hasta hackearlo. No se venden en estantes (salen de botín o se canjean por uno mejor con el dueño del Parador).
- Forzar lleva **minutos**, con un **reloj** visible; el atacante puede alejarse y volver. El dueño puede reparar lo forzado.
- Cada edificio se abre por separado; cajas fuertes y estanterías cerradas piden su propia llave.
- **Alarmas** que avisan al dueño, a su banda o a los que están cerca.
- **Sin horario protegido**: se puede asaltar a cualquier hora.
- Llevarse todo (muebles, autos) necesita un ítem rarísimo.

### Grupos y bandas
- **Grupo activo de 3.**
- **Bandas de hasta 100**, solo dentro de su ciudad; se puede cambiar de banda durante la temporada. Los jugadores IA también forman bandas.
- **Equilibrio**: el que juega solo tiene ventajas explícitas (fama alta, mejor botín) para que no sea injusto contra grupos; se ajusta contando a los jugadores IA.
- Rangos propios de la banda. **Pantalla de la banda**: aviso del jefe, novedades, caja (con paso a la cuenta propia según rango), reputación, beneficios activos, disputas.

### Comercios protegidos
- Cada comercio de la Ciudad puede quedar bajo la protección de una banda: le deja una ganancia por hora a su caja.
- Para disputarlo, una banda pone una **apuesta** desde su caja y se anota para una **toma** con día y hora fijados (aviso para todos). A esa hora pelean grupos del mismo tamaño (**3, 6 o 12 por bando**), con tiempo límite.
- Disputa de distritos; treguas con duración.

---

## 13. Clima (idea propia)

- Ciclo de día y noche.
- **Tormentas de verano**: menos visibilidad y menos ruido; buen momento para un golpe.

---

## 14. Monetización

- **100% gratis.** Si algún día se cobra algo, solo **cosméticos**, sin ventaja de juego.
- Nada de pagar para entrar a servidores "limpios": las ciudades de veteranos se ganan con Prontuario.
- La timba usa solo plata del juego.

---

## 15. Tono, sensibilidad y cuidado legal

**Objetivo:** que nadie pueda decir que el juego enseña o promueve delitos reales, y que no ofenda a la ciudad que lo inspira.

- **Ciudad ficticia**: nombre inventado, lugares reconocibles por su forma, nunca por su nombre real.
- **Nada real como blanco**: bancos, casinos, comercios, museos, clubes, empresas, fuerzas y **marcas de vehículos**: todo inventado.
- **Sin bandas, personas, víctimas ni hechos reales.** Sin estigmatizar barrios. La producción incluye droga como en el género (decisión del supervisor, sesión 13), siempre como mecánica abstracta de mesas y tiempos.
- **Mecánicas abstractas**: abrir una cerradura es mantener una tecla; lavar es un menú.
- **El delito tiene consecuencias** y la policía es un rol jugable y atractivo.
- Tono arcade y humor; nada de violencia gráfica explícita. Clasificación orientativa: mayores de 18 (por la droga).
- Igual al género en mecánicas, contenido y valores (wiki y mediciones); propios los nombres, los textos, el diseño gráfico de las pantallas y el arte. Nunca se extraen sus assets ni su código.
- Antes de publicar o monetizar: consulta con un abogado de propiedad intelectual de Argentina y búsqueda del nombre en el INPI.

---

## 16. Plataforma y tecnología

- **Unity 6 (URP), versión de escritorio para Windows.** El proyecto se arranca de cero (H0), reutilizando solo lo que sirva de las pruebas anteriores. **El port a navegador es la última tarea** del juego, si se puede.
- Tercera persona, cámara al hombro.
- **Arte semirrealista**: el nivel de detalle del género, con aspecto propio (paleta, edificios, personajes y vehículos nuestros). Vehículos y personajes modelados en **Blender** a partir de fotos de referencia, sin logos ni detalles que identifiquen marcas reales. Assets de terceros solo con licencia comercial, registrados en `docs/LICENCIAS.md`.
- **Ciudades de 30–60 lugares** (humanos + IA).
- Servidor dedicado **autoritativo** con predicción en el cliente; la librería y el transporte se deciden en un ADR en H8 (en escritorio se puede usar UDP).
- **Transacciones atómicas** para todo movimiento de plata e ítems.
- Reconexión automática y guardado frecuente desde el multijugador: la caída del servidor es lo peor que le puede pasar al género.
- Moderación, reportes y anti-trampas **antes** de abrir al público. Protección contra DDoS y servidor en **Sudamérica**.
- Arquitectura: ver `CLAUDE.md` y `docs/decisiones/`.

---

## 17. Pantalla, cámara e interacción

Disposición como la del género, para que la información esté siempre en el mismo lugar; **diseño gráfico propio**. Maqueta aprobada por el supervisor (sesión 6): https://claude.ai/artifact/AbQfkHNoDFdnv4GdHTutZN (paneles oscuros translúcidos, naranja de atardecer y celeste, tipografía condensada recta).

- **Cámara a pie**: tercera persona al hombro, como la medida en el género (MB.2, sesión 15): orbita a 2,2 m de un punto a la altura de la cabeza, corrida 0,45 m al hombro, campo de visión vertical de 58°. La cabeza queda cerca del centro y el personaje llena la mitad de abajo de la pantalla, cortado a la altura de las rodillas. Inclinación de −30° (arriba) a +60° (abajo); mirando arriba se acerca y baja hacia los pies. Atraviesa barandas, rejas, faroles, plantas y gente; adentro de un local se acerca a 1,6 m.
- **Pantalla de juego**: minimapa arriba a la izquierda; rumbo arriba al centro; objetivo y eventos con reloj arriba a la derecha; avisos grandes al centro arriba; vida, chat y avisos de la Ciudad abajo a la izquierda; modo (solo/grupo), fama y bonificaciones abajo al centro; armas y herramientas en ranuras numeradas abajo a la derecha.
- **Interacción**: menú chico al lado del objeto con sus acciones; **la rueda del mouse elige y la E usa** (sesión 18: todo con E, como en el género). Teclas aparte solo para lo que no es junto a un objeto: P pasamontañas, X rendirse, C agacharse, Tab mochila, M mapa, K códex, H árbol, Esc menú. Las acciones largas muestran una barra y se cancelan al moverse o recibir daño (patrón Iniciar → Completar / Cancelar).
- **Inventario en grilla**: mochila, muebles, baúl, escondite y compradores usan la misma grilla; ranuras de equipo al costado.
- **Mapas**: Ciudad en 2D limpio con **capas** que se prenden y apagan (cajeros, playas, reducidores y contrabandistas, lugares con botín, cajas fuertes y cuartos cerrados) y **ficha por edificio** con lo que puede salir; Cordón con hexágonos.
- **Mapa grande (M)**: lista de lugares con buscador, capas, ficha por lugar (qué es, qué puede salir, estado y distancia) y **GPS** con ruta por las calles que se ve en el mapa, el minimapa y el rumbo.
- **Códex**: pantalla de ayuda con los **efectos activos** (modo solo, pedido de captura, etc.) y consejos.
- **Opciones** (menú de Esc, sin pausa): invertir el eje vertical del mouse, sensibilidad, pasar objetos con un clic y tecla del barrido (G).
- **Diálogos** con opciones, en voz rioplatense escrita.

---

## 18. Fuera de alcance (por ahora)

Ciudad tamaño GTA; tráfico y peatones densos; historia guionada; construcción libre pieza por pieza; más de 60 lugares por ciudad; islas jugables; celulares; chat de voz; pagar para ganar; armas, autos o marcas reales; aviones.

---

## 19. Preguntas abiertas

- Nombre del juego, de la ciudad y de los lugares del Cordón.
- Cupo de policías humanos: ¿fijo o proporcional a los ladrones?
- Equilibrio solo/grupo: validar en pruebas.
- Clasificación por edad.
