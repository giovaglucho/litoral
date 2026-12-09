# 0005 — Librería de red

Fecha: 2026-12-09 · Estado: **aceptada** (sesión 20, con F0); se valida en F1

## Contexto
- Sesión 19: **multijugador primero, sin jugadores IA**. Los 3 roles los juegan personas; la red deja de ser el hito H8 y pasa a ser lo primero (F1–F4).
- La arquitectura ya está pensada para esto (`CLAUDE.md`): la simulación vive en `Litoral.Simulation`, C# puro sin `UnityEngine`, con **tick fijo de 30 Hz**, sistemas chicos que reciben **inputs** (`CharacterInput`, `HeistInput`, `FenceInput`, `BankInput`…) y acciones **Iniciar → Completar / Cancelar**. La presentación (`Litoral.Client`) solo lee el estado y manda inputs.
- Hay una excepción: los choques del personaje usan la física de Unity (`ICharacterCollision` → `UnityCharacterCollision`). El servidor necesita el mapa con sus choques, así que **el servidor corre dentro de Unity** (una build de Windows sin ventana, `-batchmode -nographics`, o la plataforma *Dedicated Server* de Unity 6).
- Lo que tiene que andar: **servidor que manda** (ningún cliente decide plata, objetos ni arrestos), **predicción** del propio movimiento, 30–60 personas por ciudad para empezar, **varias ventanas en la PC del supervisor** y **títeres** por guion, y más adelante amigos por internet. Gratis, con licencia que permita uso comercial y sin atarse a un proveedor.
- Unity 6 (6000.6), Windows, repositorio público.

## Opciones

| Opción | Qué es | A favor | En contra |
|---|---|---|---|
| **A. Netcode for GameObjects** (Unity) | La oficial de Unity, sobre Unity Transport | Gratis; documentada; *Multiplayer Play Mode* abre hasta 4 jugadores dentro del editor | El estado vive en componentes de objetos de Unity (`NetworkVariable`, RPC): choca con tener la simulación separada. Sin predicción hecha: hay que escribirla igual |
| **B. Netcode for Entities** (Unity) | Red de Unity para ECS, con predicción incluida | Predicción y servidor que manda, de fábrica | Obliga a rehacer todo en ECS (DOTS). Descartada |
| **C. Mirror** | Librería comunitaria madura, MIT | Mucha gente la usa; simple | Igual que A: el estado vive en los objetos de Unity; sin predicción hecha |
| **D. FishNet** | Librería comunitaria, gratis para uso comercial | **Predicción incluida** y tick propio | Igual que A en cómo guarda el estado; su predicción pide escribir el movimiento a su manera (duplicar el nuestro) |
| **E. Photon Fusion 2** | Servicio comercial | La mejor predicción y compensación de latencia hechas | Pago por personas conectadas pasado el plan gratis; código cerrado; atarse a un proveedor; también pide su propio modelo de estado |
| **F. Capa propia sobre LiteNetLib** | Librería de UDP en C# puro, MIT (paquetes confiables y no confiables por canal) | **Encaja con lo que ya tenemos**: la simulación corre igual en el servidor, los clientes mandan los mismos inputs, el títere es un cliente más. Anda dentro y fuera de Unity (tests y herramientas sin abrir el editor). Trae **latencia y pérdida de paquetes simuladas** para probar "como por internet" en la misma PC. Sin proveedor ni costo | Hay que escribir nosotros la replicación (qué estado se manda, cada cuánto, solo lo cercano) y la predicción. Más código, pero es el que justamente se valida en F1 |
| G. Capa propia sobre Unity Transport | Igual que F, con el transporte de Unity | Oficial, con simulador de red | Solo anda dentro de Unity (los tests y herramientas de consola no lo pueden usar); API más baja |

## Decisión
**F: una capa propia y chica sobre LiteNetLib.**
- **Servidor**: una build de Unity sin ventana (o una de las ventanas, para probar) que corre `Litoral.Simulation` a 30 Hz con el mapa cargado. Es el único que decide.
- **Hacia el servidor**: los inputs de cada jugador, numerados por tick (canal no confiable y redundante: cada paquete repite los últimos inputs).
- **Hacia los clientes**: el estado de lo que está cerca (personajes, puertas, muebles, alarmas, plata en la mesa) 20–30 veces por segundo, solo lo que cambió; y los **eventos** (venta, arresto, parte, avisos) por un canal confiable.
- **Predicción**: solo del **propio movimiento**, con el mismo `CharacterMovementSystem` que ya existe (corrige si el servidor dice otra cosa). Las acciones largas (abrir, revisar, esposar) muestran la barra al instante, pero las confirma el servidor. Los otros personajes se ven interpolados unos 100 ms atrás.
- **Plata y objetos**: solo se mueven en el servidor, en una sola operación (transacción): nunca se duplican ni se pierden.
- **Títere**: el mismo cliente, abierto con `-titere <guion>` (o una grabación de controles), que manda inputs leídos del guion en vez del teclado. No decide nada. Puede abrirse sin ventana para no gastar la PC.
- **Para probar en la PC del supervisor**: `tools/red-local.ps1 [-Clientes N] [-Titere guion] [-Latencia 150 -Perdida 2]` abre el servidor y las ventanas lado a lado en `127.0.0.1`. La primera vez Windows pregunta por el firewall: es un clic del supervisor (no lo puede hacer Claude).
- **Plan B**: si F1 muestra que la predicción o la replicación propias cuestan demasiado, se pasa a **D (FishNet)**, que trae la predicción hecha. F1 es descartable justamente para poder cambiar barato.

## Consecuencias
- F1 valida la decisión con una prueba chica: dos personajes sincronizados, un títere y números (latencia, ancho de banda, cómo se siente con 150 ms y 2 % de pérdida).
- Se suma un ensamblado nuevo para la red (por ejemplo `Litoral.Net`, sin depender de la presentación) con tests EditMode de lo que se manda y se recibe, y del servidor con una red falsa.
- LiteNetLib se registra en `docs/LICENCIAS.md` al incorporarlo (MIT).
- Internet: en F4 se decide si el servidor de prueba corre en la PC del supervisor (abriendo un puerto) o en un servidor alquilado en Sudamérica. Para el lanzamiento, servidor dedicado en Sudamérica (GDD §16).
- La policía IA sale (GDD §9). El ADR 0002 queda **reemplazado en parte**: no hay jugadores IA; si al final se hacen bots, serán clientes que mandan inputs como un jugador, igual que el títere.

## Resultado de F1 (sesión 21): se sigue con LiteNetLib
Prueba en la PC del supervisor: servidor sin ventana y 3 ventanas manejadas por títeres en el Puente (`tools/red-local.ps1`, video `builds/red/f1-red.mp4`, números en `builds/red/medicion-*.json`).
- **Predicción**: 0 correcciones en todas las pruebas (el cliente y el servidor llegan exactamente al mismo lugar: los controles se redondean igual de los dos lados y la escena es la misma). Con pérdidas mayores que la redundancia, corrige sola (test).
- **Demora de un salto de una ventana a otra**: 137 ms en la misma PC (100 ms son el margen para dibujar suave a los demás), ~310 ms con 150 ms de ida y vuelta y ~370 ms con 200 ms.
- **Ancho de banda por jugador (3 jugadores)**: baja 3,7 kB/s (39 bytes por personaje, 30 fotos por segundo), sube 0,6–1,3 kB/s (6 bytes por control, repetidos 6 veces). Con 2 % de paquetes perdidos no se perdió ningún control.
- Notas: la latencia simulada de LiteNetLib solo anda compilada en DEBUG, así que se usa una propia (`LagSimulator`) en el cliente. Para la prueba local el servidor y los clientes escuchan solo en `127.0.0.1`, así que **Windows no pide permiso del firewall**; para jugar entre PCs, `-publico`.
- Para F2 queda: mandar solo lo cercano y lo que cambió, acomodar suave la corrección (hoy, si la hubiera, salta), y que los cuerpos de los jugadores choquen entre sí.
