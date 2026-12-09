# Documento de diseño — Litoral (nombre provisorio)

Versión 3.1 · 2026-12-09 · Estado: **aprobado por el supervisor** (sesión 20, F0 de la hoja de ruta 4: "apruebo absolutamente todo"). La 3.0 fue aprobada por el supervisor (sesión 13), con los ajustes de las sesiones 18 y 19.
Reemplaza a la 3.0, que a su vez reemplazó a la 2.0.

**Cambios de la 3.1 respecto de la 3.0** (sesión 19): **sin jugadores IA, multijugador primero**. Cada policía, ladrón y vecino es una persona; la gente que no juega es solo el barrio (empleados, clientes, transeúntes); **si no hay policías conectados, no viene nadie**; bots al final y opcionales (§1 y pilar 1, §4, §5, §9, §12, §16 y §19). Y la **propuesta de fidelidad** aprobada (sesión 19), con los rótulos que usa `docs/HITOS.md`:
- **A (catálogo):** helicóptero en vez de gran turismo, vehículos con su función real, fusil automático, tipos de armas y rarezas en cinco (sin "raro"): §7, §8 y §10.
- **B (reglas):** **B1** fama por delitos, sin puntos por tiempo; **B2** la fama no endurece a la policía; **B3** Cacho vuelve a lavar con comisión y tope; **B4** colecciones al contrabandista; **B5** fusibles que se compran y llave maestra; **B6** tipos de armas reales; **B7** vehículos por nivel; **B8** trueque de 9 recetas; **B9** escala del Prontuario; **B10** 4 cupos de policía y pagos; **B11** coima de a $ 10.000; **B12** barrido manteniendo E.
- **C (mecánicas que faltaban):** **C1** tiempo de visita de 40 min; **C2** deuda con Cacho; **C3** faltas de vecinos y policías; **C4** mudanza de base; **C5** billete de lotería; **C6** ruleta completa; **C7** tiendas para vecinos; **C8** tablero eléctrico; **C9** Ciudad de 28 lugares en 4 barrios; **C10** el banco por dentro. Criterio del supervisor (sesión 13): **el contenido de Litoral es igual al del género tal como lo describe su wiki pública**; donde la 2.0 se apartaba, se corrige, manteniendo todo lo demás. Identidad propia en nombres, textos, pantallas y arte; los valores medidos del género se pueden adaptar (criterio de originalidad en `CLAUDE.md`). Mapa y lugares: `docs/MUNDO.md`. Hitos: `docs/HITOS.md`.

> Todos los nombres de este documento son propios y **provisorios**. Todos los números de balance se definen en pruebas y viven en archivos de datos, nunca en el código. Del juego de referencia del género se adaptan ítems, cantidades y valores medidos; nunca se extraen sus assets ni su código (`CLAUDE.md`).

**Cambios de la 3.0 respecto de la 2.0** (comparación con la wiki del género, sesión 13): temporada de 7 días; bandas de hasta 100; fama con venta +0/10/20/35/50 % y el solo arranca en 4; cuenta del banco con costo de apertura y cargada solo lavando; patrullero menos ágil que el auto del ladrón; sin reparación de equipo; producción igual al género (cultivo y laboratorio químico); asalto a bases con decodificadores y fusibles; escondite del Parador solo para plata; ruleta con fichas como en el género (corrección de la sesión 19); y lo que faltaba: rincones del Penal, primera misión guiada, llaves con nombre, objetos que se llenan robando, basura con plata, billete de lotería, mapa con capas y GPS, búsqueda en tres niveles (aviso, cerco en el Paso, captura), traer el auto, casillero de llaves y elevador, aguantadero de armas, diez distritos con lugares especiales y atajos, códex e invertir el mouse.

**Cambios de la 2.0 respecto de la 1.2:** escritorio (Windows) en vez de navegador; arte semirrealista; sin islas; refugio afuera de la ciudad y cárcel jugable de inicio; roles, golpes grandes, economía, vehículos y bases con las reglas del género; Prontuario en vez de Chapa; sin pesos/dólares, sin Alcaidía, sin comercio fachada, sin Terminal; grupo de 3 y bandas de hasta 12.

---

## 1. Visión

Una ciudad online del Litoral, gratis, para PC. Salís del Penal con un bolso y nada más, y tenés una **temporada de 7 días** para subir: de recién salido a dueño de una parcela, de ahí a una banda que controla un distrito y, arriba de todo, **el Patrón**. Podés hacerlo robando, persiguiendo ladrones como policía, o un poco de cada cosa.

**Todos los que juegan son personas** (sesión 19, como en el género): cada policía, cada ladrón y cada vecino es otro jugador. La ciudad tiene su gente (empleados, clientes, transeúntes), pero esa gente no juega: no roba, no persigue, no compite. El peligro y la competencia los ponen otras personas.

### Pilares
1. **Del otro lado hay una persona.** El policía que te corre, el ladrón que te gana el botín y el vecino que te ve son jugadores reales. Si no hay policías conectados, no viene nadie: la alarma suena igual, pero el riesgo lo ponen la gente y el reloj, no una máquina. Los 3 roles (vecino, ladrón y policía) tienen que ser jugables y divertidos por sí mismos.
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

**Tamaño de la Ciudad completa** (C9, como en el género): **28 lugares de golpe en 4 barrios**: uno céntrico de 10 (banco, estación de servicio, 2 almacenes, local de comidas, electrónica, joyería, armería, equipo y farmacia), uno sobre la costa de 11 (gran hotel, 2 hoteles, club, almacén, café, electrónica, joyería, armería, equipo y farmacia), uno de parque de 2 (comisaría y museo) y uno de lomas de 5 (mansión y 4 casitas). Cada lugar tiene su objeto dorado. Además: **6 puntos de reducidor, 2 de contrabandista, 13 cajeros y 21 playas de alquiler**. Qué barrio nuestro hace de cada uno se decide en `docs/MUNDO.md` 3.0, en el hito de la Ciudad completa.

---

## 3. Bucle de juego

0. **El Penal** (inicio y fin de cada temporada): cárcel jugable. Pabellones con celdas, patio, comedor, baño, gimnasio y un ala de abajo con la sala de la silla eléctrica (vacía; más adelante, escena de castigo para tramposos). En el pasillo norte, **tablón de tareas, teléfono y buzón** (correo); en el pasillo este, el **tatuador** (primer tatuaje, ver la Autoridad, **cambiar apodo**). Ahí armás el personaje, ves tu Prontuario y tus tatuajes; para salir usás el **cartel de salida de tu celda**, que abre la elección de ciudad.
1. **Salir al Parador**, el refugio común en la ruta del Cordón: zona segura, escondite chico **solo de plata**, mercado negro (desde una computadora), ruleta, trueque por la puerta de atrás y playa de autos al lado. El dueño (Cacho) te lava plata **con comisión y con tope** (B3, §10). La primera vez, la **primera misión guiada** (§5) te lleva de la mano.
2. **Alquilar un auto** gratis y cruzar un Paso hasta la Ciudad.
3. **Elegir rol** al entrar: vecino, ladrón o policía.
4. **Marcar** un objetivo como vecino: entradas, panel de alarma, ruta de escape.
5. **Dar el golpe**: entrar, controlar al personal, abrir muebles, llenar la mochila.
6. **Escapar**: perder a la policía y a la competencia.
7. **Vender** al reducidor o a compradores del Cordón (más plata, más riesgo).
8. **Lavar** la plata sucia en el escritorio de lavado de tu base (sin comisión) o, mientras no tengas base, con Cacho (con comisión y tope).
9. **Invertir**: parcela, base, garaje, talleres, banda.
10. **Repetir** más arriba en la escalera, hasta que llega **el Operativo** y cierra la temporada; lo secuestrado se convierte en años de **Prontuario** y volvés al Penal.

**Primera misión guiada ("Vida nueva")**: hablar con el dueño del Parador → sacar un auto en la playa → ir a la Ciudad → ponerse el pasamontañas → pasar un objeto valioso de un mueble a la mochila → vendérselo al reducidor → juntar la plata de la mesa → volver al Parador. Cada paso se tilda en el objetivo de arriba a la derecha.

**Después de la misión: la deuda con Cacho** (C2). El objetivo de arriba a la derecha pasa a "Pagale a Cacho": **$ 1.000.000** desde la cuenta del banco, una sola vez por temporada, en el menú de Cacho ("Pagar la deuda"). Da **+10 años de Prontuario**, una prenda de ropa propia ("Borrón y cuenta nueva") y un logro. No hay castigo por no pagar.

**Tiempo de visita** (C1). Cada visita a la Ciudad dura como mucho **40 minutos por jugador** (valor en datos). El reloj se ve en la franja de arriba ("RASTRILLAJE EN 40 MIN"); a los últimos minutos aparece el aviso de irse. Al llegar a cero, quien sigue en la Ciudad sale como si cayera (qué se pierde exactamente queda a confirmar en una grabación del género). No es el Operativo de fin de temporada (§11): es por visita.

**Ritmo buscado** (a validar): un golpe chico dura alrededor de un minuto adentro del local; la policía llega en menos de un minuto después de la alarma; cruzar la Ciudad en auto lleva un par de minutos. El viaje entre el Cordón y la Ciudad existe (como en el género) y se cuida que no aburra: rutas con algo que ver, eventos en el camino y pantallas de carga cortas.

---

## 4. Roles en la Ciudad

El rol se elige al entrar a la Ciudad y solo existe ahí. En el Cordón no hay roles.

| | Vecino | Ladrón | Policía |
|---|---|---|---|
| Quién lo juega | Una persona | Una persona | Una persona: **4 cupos por ciudad** (B10) |
| Cómo se activa | Entrar a cara descubierta | Ponerse el pasamontañas (en cualquier lugar de la Ciudad) | Anotarse como vecino en una comisaría, **si hay cupo**; o responder un llamado de refuerzo |
| Qué puede hacer | Recorrer, marcar objetivos, **abrir la cuenta del banco** (solo como vecino), comprar | Robar locales, casas, cajeros, bóvedas, cargamentos; vender botín | Atender alarmas, perseguir, ordenar rendirse, esposar, secuestrar mochila y carga, aceptar o rechazar coimas |
| Qué no puede hacer | Usar armas, robar, vender botín | — | Dañar a quien no sea ladrón; saquear, abrir muebles o comerciar durante el turno |
| Equipo | El propio | El propio | El de la fuerza, gratis, según su rango; se devuelve al terminar |
| Ingresos | Ninguno directo | Venta de botín | Pagos por acción (tabla de abajo), con tope por turno; se cobra al terminar, en la comisaría |
| Si cae | **Conserva todo**; la policía no lo puede dañar (otros ladrones sí) | Ver §6 | Pierde solo el equipo de la fuerza y la insignia usada; la espera para volver crece si cae seguido |
| Cómo sale | — | **Solo saliendo de la Ciudad**: sacarse el pasamontañas no alcanza. Desconectarse siendo ladrón equivale a caer. | Terminar el turno |

**El policía, paso a paso** (todo policía es una persona; no hay policía IA)
1. **Anotarse** como vecino en la mesa de entradas de una comisaría, si hay cupo: **4 policías por ciudad** (B10; valor en datos). Si están los 4, hay que esperar que alguno termine. En grupo, todos tienen que estar ahí. El cupo se revisa **antes** de abrir la pantalla de equipo. Las cosas personales quedan guardadas y se devuelven al terminar.
2. **Llamado de refuerzo**: cuando faltan policías, la Ciudad pide refuerzos; quien responde entra con **+25 % de sueldo y equipo gratis por 15 min**.
3. **Elegir equipo** según el rango: el básico es gratis; los mejores se habilitan **gastando una insignia al empezar el turno** (insignia de sargento, de oficial o de comisario; se encuentran en la Ciudad, se compran en el mercado negro o se canjean en el trueque: 15 de sargento por una de oficial). En una ciudad recién abierta la policía solo tiene **pistola**; el resto del equipo se habilita a medida que la ciudad envejece.
4. **Patrullar**: ve en el mapa las **marcas de alarma** y el registro de caídas de la Ciudad. El patrullero es básico y **menos ágil que los autos de los ladrones**; puede bajar **barreras en los Pasos** un rato. La sirena da +20 % al pago por 20 s y **llama de refuerzo a los policías a menos de 35 m**.
5. **Intervenir**: la orden de **"¡rendite!"** da +20 % al arresto por 20 s. A un rendido o derribado se lo **esposa** (acción con barra) y se lo entrega tras una demora. Otros ladrones pueden cortar el arresto (y ganan fama). Puede quitar taladros colocados, reparar paneles y **secuestrar** botín y carga.
6. **Coima** (B11): el arrestado ofrece plata **desde su cuenta del banco, de a $ 10.000, hasta $ 200.000**; el policía acepta o rechaza. Si acepta, el ladrón conserva todo y el policía cobra la coima.
7. **Faltas** (C3, igual que los vecinos): ver "Medidor de faltas" abajo.
8. **Terminar el turno**: vuelve a la comisaría, devuelve el equipo de la fuerza, recupera sus cosas y **cobra**: en bienes secuestrados y una parte en efectivo (hay que tener lugar en la mochila). No se puede empezar otro turno sin cobrar el anterior.

**Pagos del policía** (B10; valores en datos)

| Acción | Paga |
|---|---|
| Arrestar a un ladrón | $ 9.000 a $ 15.000 |
| Derribar (matar) a un ladrón | $ 2.000 + $ 5.000 de sueldo |
| Secuestrar el botín de un ladrón | $ 4.000 de base |
| Secuestrar lo de un vehículo | $ 2.000 de base |
| Secuestrar carga | Alrededor del 25 % de lo que vale en el contrabandista |
| Matar a un rendido o esposado | Nada |
| Tope por turno | $ 1.000.000 |

Arrestar paga dos o tres veces más que derribar: conviene ordenar la rendición antes de tirar. Un turno común deja unos $ 30.000–37.000; el policía gana menos que el ladrón a cambio de casi no arriesgar nada propio.

**Si no hay policías conectados, no viene nadie.** La alarma suena igual, los empleados reaccionan igual y la marca aparece en el mapa para cuando entre un policía. La Ciudad no tiene policía IA (sesión 19).

**Medidor de faltas** (C3, vecinos y policías): atropellar, romper cosas, bloquear con el auto o voltear a alguien suma faltas. En **10**, **celda temporal** en la comisaría de la Ciudad: un rato sin usar las cosas propias ni cambiar de rol. Baja solo con el tiempo, de a un nivel. El policía que mata a un rendido o esposado, o que daña a quien no es ladrón, también suma. No tiene nada que ver con el Prontuario.

Rangos de la fuerza con nombres propios: agente (sin insignia), sargento, oficial y comisario.

---

## 5. Golpes

### Golpes chicos (siempre disponibles)
Kiosco, almacén, farmacia, estación de servicio, joyería, locales de comida, oficinas, casas, cajeros, baúles de autos.

**Paso a paso**
0. (Opcional) Planificar en la **pizarra** de tu base.
1. Marcar como vecino: entrada, cámaras, **panel de alarma en la pared de afuera**, **tablero eléctrico** (al costado o atrás, en los locales que lo tienen), puerta de servicio, salida.
2. Preparar (opcional, lleva tiempo o hace ruido): **hackear el tablero eléctrico** apaga las cámaras y la alarma (C8; el orden que conviene es tablero → cámaras → puerta), romper cámaras o manipular el panel. **Una cámara que te mira un rato dispara la alarma.** Romper una vitrina de joyería o armería suena enseguida. Con la alarma muerta y el personal controlado, muchas veces no viene nadie.
3. Entrar: en silencio (con una ganzúa de un solo uso, objeto de la mochila) o rompiendo (dispara la alarma con cuenta regresiva); las dos tardan lo mismo. La caja registradora también se abre con ganzúa o rompiéndola; la vitrina solo se rompe.
4. **Controlar al personal**: el empleado apuntado levanta las manos y no avisa. Lastimar sube el pedido de captura.
5. Abrir caja, vitrinas, gabinetes y cajas fuertes; cada mueble tiene su acción y su tiempo. Algunas cajas fuertes **piden su llave** o el **minitaladro**.
6. Revisar un mueble abre su contenido en grilla (§17); pasás lo que sirve a la mochila. **Mantener E agarra todo** lo que entra (B12; la tecla G queda como opción en Esc).
7. Salir antes de que llegue la policía o la competencia.

**Qué hay en cada local**: cada lugar tiene su familia de objetos, con **verdes** (poco comunes), **violetas** (épicos) y **uno dorado** (legendario, el que paga el viaje: $ 25.000–52.000 en el reducidor). El botín cambia de una visita a otra. Los objetos chicos y caros valen más por casilla que los voluminosos: conviene tirar lo grande primero.

**Llaves con nombre**: cada llave dice qué abre y dónde. *Llave de caja fuerte* (la de una sucursal concreta, p. ej. la del bar de la peatonal), *llave de cuarto* (izquierdo o derecho de la estación de servicio, el reservado del club), *tarjeta* (depósito del casino-hotel, bóveda del museo, cuarto cerrado de la comisaría) y *tarjeta de golpe grande* (armería, bóveda de oro). Los cuartos cerrados pueden tener un gabinete, una caja fuerte con llave, cajas para el minitaladro o una **computadora** que carga el pendrive. Las llaves y tarjetas salen robando en otros lugares: un golpe chico da la llave del siguiente. Colores: **verde** = caja de seguridad de un local, **violeta** = cuarto cerrado de un local, **dorado** = tarjetas de los mejores accesos. La llave abre la puerta, no las cajas grandes de adentro (cada una pide su minitaladro).

**En la calle también hay**: **contenedores de basura** (se revisan como vecino, sin alarma: basura de $ 10 que se apila, efectivo, anillos, paquetes que se abren, historietas, fichas, llaves y, casi nunca, una figurita dorada legendaria; cada casilla tarda 1,1 s en mostrarse); **armas de arranque tiradas** por la Ciudad (nadie reaparece con arma). Objetos con **uso escondido** que valen más usados que vendidos: llaves, inhibidor, fichas, decodificadores, objetos de colección y el **billete de lotería** (C5): vale $ 40 sin raspar; clic → Usar lo raspa y sale **$ 1** (común), **$ 10.000** (épico), **$ 250.000** (legendario) o **$ 1.000.000** (exótico).

**Tiendas para vecinos** (C7): joyería, licorería, repuestos, armería, farmacia y electrónica venden **solo a vecinos** (cara descubierta), **al triple del valor base**, o sea unas 7,5 veces lo que paga el reducidor. Sirven para completar colecciones y para comprar munición o repuestos sin pasar por el mercado negro.

**Reacción de la gente**: empleados con manos arriba, clientes al piso o corriendo, aviso de "golpe en curso" con el barrio (no la dirección).

### Colecciones
Algunos objetos forman **juegos** (B4). En la **mesa de colecciones** de tu base se empaqueta el juego completo ("Empacar") como una **caja de colección**, que es **carga**: se lleva con las dos manos y en el auto, y la compra **el contrabandista** (no hay comprador de colecciones aparte). Les da sentido a los objetos chicos y genera viajes con riesgo.
- **Cuatro listas**: básica (7 juegos, abierta), adicional (7, nivel I), especial (10, nivel II) y única (10, nivel III). Se ve **un juego por lista a la vez**.
- Juegos básico y adicional: **3 objetos específicos + 10 comunes del tema** (bebidas, repuestos, mosquetones, piezas de armas, bijouterie, remedios, electrónica). Especial y único: 3 objetos difíciles de conseguir.
- Caja de colección: **$ 50.000** (básica y adicional), **$ 150.000** (especial) y **$ 500.000** (única) en el contrabandista.
- Una **lupa** en el ícono marca los objetos que sirven para algún juego. Algunos se compran en las tiendas para vecinos.

### Golpes grandes (necesitan herramienta o tarjeta)
Para los golpes grandes se cargan **objetos que se llenan robando** (se compran vacíos en el mercado negro después de desbloquearlos) y se cambian en el **trueque** (puerta de atrás del Parador, "mercadería por mercadería"):

| Objeto | Cómo se llena |
|---|---|
| Cámara de acción | Llevándola encima mientras hacés las actividades de ladrón que dice su ficha (desde fama 2) |
| Tablet de códigos | Abriendo cajas fuertes con la tablet encima; medidor de 4 pasos |
| Pendrive de hackeo | Usando las computadoras de los cuartos cerrados |
| Juego de llaves de cajas de seguridad | Abriendo cajas de seguridad del banco |
| Evidencias | Se juntan sueltas (hacen falta 20) |

**Trueque: 9 recetas** (B8; Cacho ofrece lo mismo que la puerta de atrás)

| Se recibe | Se entrega | Sirve para |
|---|---|---|
| Taladro pesado | 1 cámara de acción épica llena + 2 pendrives llenos + $ 50.000 | Bóveda del Banco Ribereño |
| Tarjeta de la bóveda de oro | 1 juego de llaves de cajas de seguridad lleno | Bóveda de oro |
| Tarjeta de la armería | 20 evidencias | Armería de la comisaría |
| Cortavidrios | 3 tablets de códigos llenas | Vitrina del Museo de la Barranca |
| Decodificador épico | 3 decodificadores comunes + $ 10.000, o 1 cámara de acción épica llena | Asaltar bases (§12) |
| Fusible legendario | 1 fusible épico + $ 250.000 | Defender la base (§12) |
| Insignia de oficial | 15 insignias de sargento | Turno de policía con mejor equipo (§4) |
| Derecho de desalojo | 50 decodificadores épicos (el género la sacó del trueque: queda anotada, sin usar) | Terminar un asalto a tu base |

(Son 9 recetas porque el decodificador épico tiene dos.)

El **inhibidor** (para el auto exhibido) **no se compra: es botín muy raro**, más probable con fama alta. Colocar el taladro pesado **avisa a toda la Ciudad**. El minitaladro abre cajas fuertes chicas (se gasta uno por caja), nunca la bóveda. Los cuatro golpes grandes avisan a toda la Ciudad.

**El Banco Ribereño por dentro** (C10): el taladro pesado tarda **5 s en colocarse y 60 s en abrir** la bóveda (la policía lo puede sacar). Adentro: **3 cajas del banco** (minitaladro, 120 s), **12 cajitas de seguridad** (1,5 s, sin herramienta; cada una carga el juego de llaves), **6 pilas de efectivo** (7–12 manotazos de $ 10.000) y **5 bolsas de dinero** (carga, $ 60.000 en el contrabandista; tienen tinta). Con la tarjeta, el **cuarto del oro**: 7 pilas de 9 lingotes (63; lingote legendario 2×1, $ 52.000, pila de 5). La bóveda sin el oro deja $ 720.000–1.020.000; con el oro, unos $ 3.300.000 más.

| Golpe | Qué pide |
|---|---|
| Bóveda del Banco Ribereño | Taladro pesado |
| Bóveda de oro del Banco Ribereño | Tarjeta que se arma juntando el juego completo de llaves de las cajas de seguridad |
| Armería de la comisaría | Tarjeta que se canjea por evidencias |
| Museo de la Barranca (pieza de exhibición) | Cortavidrios |
| Auto exhibido en el casino-hotel Costa Sur | Inhibidor |

### Fama y pedido de captura
- **Fama**: **5 niveles**, por visita. **Sube por delitos encadenados en la misma visita** (B1), no por tiempo: puntos por abrir un mueble, abrir una caja fuerte, terminar un golpe y escaparse, **cortar el arresto de otro ladrón** y cargar un objeto acumulativo (valores en datos). Cada vez que subís, un aviso. Da tres bonos: **venta de objetos** al reducidor (+0 / +10 / +20 / +35 / +50 %), **venta de carga** al contrabandista (+0 / +5 / +10 / +15 / +25 %) y, en el nivel 4, **+35 % de chance de botín extra** al revisar muebles. **Arranque: 4 solo, 2 en pareja y 1 en grupo de 3.** Vuelve al arranque al salir de la Ciudad o al caer. **La fama no hace más fuerte a la policía** (B2): el riesgo crece porque te quedás más tiempo con la mochila llena y porque te buscan otros ladrones.
- **Pedido de captura**: calavera de **3 niveles**; **+1 por cada vecino o empleado muerto**. En el 3 (**más buscado**, calavera roja) toda la Ciudad (policías y ladrones) ve dónde estás. Encañonar al empleado evita la alarma sin sumar. Es distinto de la fama y vale por la visita.
- **La búsqueda** (sin policía IA, sin círculo fijo): la presión viene de los policías conectados.
  1. **Alarma y marca**: la alarma (o el aviso de un empleado) pone una **marca en el mapa de los policías** con el barrio, no la dirección exacta. Si no hay policías, la marca queda y nadie viene.
  2. **Cerco en la salida**: los policías pueden bajar **barreras en los Pasos** un rato y esperar en los puntos de venta y en el banco. **Escapar de verdad es cruzar el Paso con vida o vender el botín**: ahí cuenta el golpe como escapado.
  3. **Captura, rendición o coima** (ver §6).

### Eventos de la Ciudad
Llegan como un **dato con reloj**, visible para todos: un cajero que se recarga con plata, un **aguantadero de armas cuya ubicación se filtra**, un blindado, una carga valiosa en el baúl de un auto. Todos corren al mismo lugar.

### Avisos de la Ciudad
Carteles cortos para todos: alguien con pedido de captura, una bóveda forzada, un premio en la timba, una ciudad nueva abierta.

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

- Tiempo para matar alto, **cabeza ×1,5**, daño pleno hasta el alcance de cada arma y después cae con la distancia.
- Un arma principal a la vez; cambiar tarda.
- Escondites (roperos, contenedores de basura) que ocultan, también del mapa policial.
- Barras de vida visibles solo para tu grupo.
- **Armas ficticias** (B6), sin modelos ni marcas reales, con los tipos del género: **pistolas** (la de arranque, Biguá, gratis; la grande, Yacaré .50), **revólver** de 6 tiros (Lechuza), **subfusiles** (Avispa, Halcón .45, Picaflor, Dorado, y uno que **solo sale de botín**), **escopetas** de bombeo, de cargador y automática (8 perdigones de 9 de daño), **fusiles de asalto** (Chajá, Zorzal, Garza), **fusil automático** (Puma; ya no "de precisión"), **fusil de tirador de un tiro** de largo alcance (Tatú) y una **ametralladora** que solo está en la armería de la comisaría. Cada arma tiene versión II (apunta más rápido) y a veces III (cargador más grande).
- **Munición** de 4 tipos (pistola, escopeta, subfusil, fusil), en pilas de 60 o 360 por casilla; más barata en el mercado negro que en la armería de la Ciudad (al triple, solo vecinos).
- **Desgaste**: 3 puntos por arma; en 0 no dispara.
- **Armadura y cura**: chalecos de 1 a 4 segmentos y placas de acero que los recargan (1,3 s); calmantes (25 de vida en 1,8 s, se usan corriendo), inyectores (curan en 5 pulsos) y botiquín (100 de vida en 9 s, quieto). Granadas: aturdidora (sin daño) y de fragmentación.
- **Derribo**: antes de morir quedás en el piso con un contador; podés **rendirte** desde ahí o esperar que te levanten. Un policía puede esposarte; un rival, rematarte.
- **Rendición**: manos arriba; evita el daño y habilita el arresto.

---

## 8. Vehículos

Igual que en el género, adaptado a vehículos típicos argentinos. En el juego cada vehículo tiene **forma reconocible y marca inventada**, sin logos ni detalles que identifiquen la marca real. Las referencias de modelos reales para modelar quedan fuera del repo.

**Ocho vehículos en tres niveles** (B7; valores del género: velocidad / aceleración / manejo sobre 100; baúl en filas de 6 casillas; carga en lugares para cajas):

| Nivel | Vehículo | Función | Vel. / acel. / manejo | Baúl (máx.) | Carga (máx.) | Asientos |
|---|---|---|---|---|---|---|
| — | **Auto de alquiler** | Gratis en las playas, sin mejoras | — | 2 filas | 1 | 4 |
| I | **Furgón Cóndor** | Carga: lento, el baúl más grande | 30 / 20 / 30 | 8 (14) | 6 (12) | — |
| I | **Tero** (sedán chico de 4 puertas) | Casi igual al de alquiler; abre la línea rápida | 30 / 40 / 30 | 2 (5) | 1 (3) | 4 |
| II | **Carpincho** (SUV grande) | Carga rápida | 55 / 45 / 60 | 6 (12) | 6 (8) | — |
| II | **Sedán Ñandú** | Auto de escape | 62 / 70 / 50 | 3 (6) | 2 (4) | 4 |
| III | **Benteveo** (rural grande) | El más versátil | 65 / 85 / 60 | 6 (15) | 4 (8) | 4 |
| III | **Yaguareté** (pick-up deportiva de cabina simple) | Acelera mucho, dobla mal | 75 / 90 / 20 | 3 (6) | 1 (3) | 2 |
| III | **Deportivo Surubí** | El más rápido, sin carga; uno exhibido en el casino-hotel se roba con inhibidor | 90 / 95 / 40 | 2 (5) | 0 | 2 |
| III | **Helicóptero Dorado** | Estatus; pide base en el distrito central y helipuerto; también sale de botín | 75 / — / 30 | — | — | — |
| Policía | Patrullero, pick-up y furgón de traslado | Los da la fuerza; no se compran | Menos ágiles que los de los ladrones | | | |
| Ambiente y eventos | Blindado de caudales, furgón del reducidor, furgón del contrabandista, ambulancia, moto de agua en el río | | | | | |

Las cifras entre paréntesis son el máximo con mejoras (bolsas para el baúl y portaequipaje). Asientos "—": sin dato en la wiki, a confirmar.

**Reglas**
- **Playas de estacionamiento** con dos opciones: **alquilar** un auto gratis si no tenés uno activo, o **traer tu auto**. Al pasar al auto propio, el de alquiler se devuelve y lo del baúl cae al piso.
- En la base, el **casillero de llaves** elige qué auto propio sale del garaje; el **elevador** permite cambiarle piezas en casa; en la Ciudad, el **taller de la estación de servicio** hace lo mismo.
- Auto propio: se compra según el **nivel de la parcela** y necesita **garaje** (de 1 o 2 lugares).
- **Mejoras** (solo auto propio; cada repuesto mejora una sola cosa): computadora del motor (velocidad), turbo e intercooler (aceleración), cremallera y discos de carrera (manejo), bolsas para el baúl (+1/+2/+3 filas por ranura), portaequipaje (+1/+2 cargas por ranura) y radio policial. Sin nitro. Se instalan en el taller de la estación de servicio o en el elevador de la base. Se desbloquean por vehículo (por ejemplo, el Tero abre computadora, intercooler y cremallera; el Ñandú abre el turbo).
- **Baúles** que cualquiera puede forzar en cualquier momento.
- **Carga física**: cajones, cajas fuertes y colecciones se llevan **con las dos manos** (sin disparar ni correr rápido) hasta el baúl.
- Al caer no perdés el auto ni sus mejoras; el Operativo se lleva todo.
- Cámara en auto: de persecución, alta y alejada.
- Los autos de ladrón son **más ágiles** que los patrulleros; la policía (siempre una persona) puede bajar barreras en un Paso un rato.
- **Carga en el auto o en las manos**: sacar el arma la tira al piso; tirada en el piso desaparece al rato; un policía la puede secuestrar. Devolver un auto de alquiler cargado borra lo que tenía adentro.
- Rampas, pasajes y la barranca como rutas de escape.

---

## 9. La ciudad viva: personas, no IA

**Decisión de la sesión 19** (reemplaza a "jugadores IA indistinguibles" de la 3.0): **no hay jugadores IA.** Como en el género, cada policía y cada ladrón es una persona. La policía IA que existió en las pruebas (H2) sale del juego.

**Quién hay en una ciudad**
- **Jugadores**: vecinos, ladrones y hasta **4 policías** (§4). Población objetivo por ciudad en datos (se mide en las pruebas; empezamos apuntando a 30–60 lugares, §16).
- **El barrio** (gente que no juega): empleados que levantan las manos o avisan, clientes que se tiran al piso o huyen, transeúntes y tráfico liviano. No roban, no persiguen, no compiten ni tienen economía propia.
- **Si no hay policías conectados, no viene nadie.** La Ciudad no queda "sin ley" por un error: es una regla del género. Con más gente hay más riesgo.

**Cómo se prueba sin gente** (ADR 0005)
- **Varias ventanas del juego en la misma PC**: una hace de servidor, las otras son jugadores. El supervisor puede manejar una y mirar las otras.
- **Títeres**: un cliente que, en vez de teclado y mouse, lee un **guion o una grabación de controles** ("caminá hasta la esquina, mantené P, abrí la caja"). No decide nada: repite. Sirve para las demos y para tener un policía o un ladrón del otro lado.
- Más adelante, **amigos por internet**.

**Bots, al final y opcionales.** Si algún día se quieren bots, se enchufan **como un jugador más**: un cliente que manda los mismos controles que una persona, sin reglas aparte (ADR 0002, revisado). No es parte del juego hasta entonces.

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
| Reducidor (en la Ciudad, 6 puntos) | Objetos de la mochila, solo a enmascarados | Paga el valor del objeto (el 40 % de lo que cuesta en el mercado negro) más la fama; atiende desde una **camioneta que cambia de lugar**. Paga en efectivo **sobre una mesa** y hay que juntarlo: mientras está ahí, **otro ladrón la puede robar o un policía secuestrarla** |
| Contrabandista (furgón, 2 puntos en estacionamientos techados) | Carga: cargamentos, contrabando, producción y **cajas de colección** (B4) | Cotiza por cantidad (hasta 100 piezas por vez), lugar y fama de carga; hay que llegar en auto con la carga |
| Centro de ventas de tu distrito del Cordón | Objetos, solo para quien tiene parcela ahí | +10 / 20 / 30 % según el nivel de la parcela, sin fama; más peligroso |

**Las rarezas son cinco** (A8): común (gris), poco común (verde), épico (violeta), legendario (dorado) y exótico. No hay "raro". Rangos de valor en el reducidor a fama 1 (A9): común $ 1–200 · poco común $ 40–4.000 · épico $ 2.200–7.100 · legendario $ 17.000–104.000 · exótico $ 192.000–2.000.000. Cada objeto va en la rareza que le corresponde por su valor.

### Lavado
1. Abrir cuenta en el Banco Ribereño **como vecino**, pagando un **costo de apertura** en efectivo. En el banco **no se deposita efectivo**: la cuenta se carga solo lavando. Sin cuenta no se lava.
2. **Con Cacho, mientras no tengas base** (B3; corrige la sesión 18, que había sacado el lavado del Parador): lava **con comisión (25 %, valor en datos) y con tope de $ 150.000** sucios. Lo que queda pasa a la cuenta al instante.
3. **En la base**: el **escritorio de lavado** pasa plata sucia a la cuenta de a poco, **sin comisión**, incluso desconectado; las contadoras de billetes lo aceleran. Capacidad según la casa ($ 5.000.000 sucios la casilla, $ 50.000.000 la casa chica). Lo que todavía no se lavó queda expuesto si te asaltan (se roba de a $ 20.000 por manotazo).
4. Cada lavado (y cada compra en el mercado negro) paga **impuesto** hacia arriba en la escalera (§12).

### Refugio y timba
- El **escondite** del Parador es chico y **guarda solo plata** (los objetos van a la base).
- La **ruleta** del Parador (sesión 19, como en el género) se juega **solo con fichas**, nunca con efectivo. Junto a la mesa, la rueda elige **Jugar** o **Cambiar**. El cambio tiene dos pestañas: **Fichas** (comprarlas con el efectivo encima) y **Dinero** (venderlas). Es 1 a 1, sin comisión, y la plata del banco no sirve: hay que sacarla del cajero.
- Las **fichas son objetos de la mochila** y se apilan de a 100 por casilla: $ 1.000 (común), $ 5.000 (poco común), $ 25.000 (épica), $ 50.000 (legendaria) y $ 100.000 (exótica). Se pierden con la mochila si te agarran. El reducidor paga **$ 10 por ficha** (más la fama): hay que cambiarlas en la mesa.
- Cada **tirada dura 43 s**: 20 de apuestas con cuenta regresiva, 15 girando y 8 mostrando el resultado. El tope es **$ 200.000 por lugar** del tablero. **Tablero completo, con un solo cero** (C6): pleno (paga 35 a 1), a caballo (17), calle (11), cuadro (8), seisena (5), docena y columna (2 a 1), color, par o impar y mitades (1 a 1). La mesa es **compartida**: todos los que están en el bar ven la misma tirada. Jugando, clic pone la ficha elegida, clic derecho saca la última, X saca todo y Tab va al cambio. Paga **en fichas**; las que no entran en la mochila quedan en la mesa hasta que haya lugar.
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
- Lo disponible depende del nivel de tu parcela: el nivel II y III del mercado negro piden parcela en un distrito de ese nivel. Al pasar al nivel 2 se suman unos 52 objetos al mercado negro y 60 casillas al árbol.
- Las **tiendas para vecinos** de la Ciudad (C7, §5) venden al triple; el mercado negro es siempre más barato.

---

## 11. Temporadas y Prontuario

- Cada ciudad vive **7 días** (valor en datos). Las ciudades se abren escalonadas: siempre hay una nueva para entrar.
- **El Operativo** cierra la temporada: llega desde afuera y secuestra parcelas, bases, vehículos, ítems y plata.
- **Prontuario** (B9): lo secuestrado se convierte en años: **1 año por cada $ 500.000** secuestrados (redondea para abajo), con **topes de 40 años por ciudad y 40 por día**, y **1.200 años en total**. Es la única progresión que pasa de temporada. Pagar la deuda con Cacho (§3) suma 10 años una vez.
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
- Cada edificio tiene un **panel de seguridad**: defensa de base del edificio + ranuras de **fusibles** (B5). Los fusibles **se compran** en el mercado negro: **+1, +3 y +5** de defensa ($ 20.000, $ 100.000 y $ 250.000, por nivel); el legendario también sale por trueque. No se gastan con el hackeo. Además, 3 ranuras de **alarma** (no suman defensa: avisan al dueño, a su banda o a todos los que están cerca).
- Los atacantes colocan **decodificadores** en el panel: el común baja 1 punto, el épico 3 y el legendario 5, **12 s cada uno**, y se gastan. No se venden: salen de botín o del trueque (§5).
- El atacante puede alejarse y volver; el dueño puede volver y reparar el panel (lo echa).
- Cada edificio se abre por separado. Con el edificio hackeado, **estantes de carga y mesitas se abren solos**; la **caja fuerte chica y el armario de seguridad** piden la **llave maestra** (un aparato, ~1 s, solo sirve en bases ajenas).
- **Mudanza** (C4): alquilar otra parcela lleva la base entera. No se puede durante un asalto: **bloqueo de 7 min**, +3 por cada brecha nueva, nunca más de 7. Mientras te asaltan no tenés mercado negro, vendedores ni árbol de Envíos.
- **Alarmas** que avisan al dueño, a su banda o a los que están cerca.
- **Sin horario protegido**: se puede asaltar a cualquier hora.
- Llevarse todo (muebles, autos) necesita un ítem rarísimo.

### Grupos y bandas
- **Grupo activo de 3.**
- **Bandas de hasta 100**, solo dentro de su ciudad; se puede cambiar de banda durante la temporada.
- **Equilibrio**: el que juega solo tiene ventajas explícitas (fama alta, mejor botín) para que no sea injusto contra grupos. Un grupo es todo del mismo rol, cada uno se queda con lo que levanta y pueden usar el auto de otro.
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
- **Ciudades de 30–60 lugares**, todos personas (el género junta miles por servidor; cuánta gente entra en una ciudad nuestra se mide en las pruebas de red).
- **Multijugador primero** (sesión 19): servidor dedicado **autoritativo** con predicción en el cliente, desde la hoja de ruta 4 (F1–F2). Librería y transporte: **ADR 0005** (UDP).
- **Pruebas sin gente**: varias ventanas en la misma PC (una es el servidor) y títeres que repiten un guion o una grabación de controles (§9).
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
- **Opciones** (menú de Esc, sin pausa): invertir el eje vertical del mouse, sensibilidad, pasar objetos con un clic y barrido con la G además de mantener E.
- **Diálogos** con opciones, en voz rioplatense escrita.

---

## 18. Fuera de alcance (por ahora)

Ciudad tamaño GTA; tráfico y peatones densos; historia guionada; construcción libre pieza por pieza; más de 60 lugares por ciudad; islas jugables; celulares; chat de voz; pagar para ganar; armas, autos o marcas reales; aviones.

---

## 19. Preguntas abiertas

- Nombre del juego, de la ciudad y de los lugares del Cordón.
- ~~Cupo de policías: ¿fijo o proporcional?~~ Cerrada en la 3.1: **4 por ciudad**, como en el género (B10).
- Equilibrio solo/grupo: validar en pruebas.
- Cuánta gente entra en una ciudad (30–60 es el punto de partida): medir en las pruebas de red.
- Qué pasa exactamente al terminar el tiempo de visita (C1): confirmar en una grabación.
- Clasificación por edad.
