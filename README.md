<p align="center">
  <img src="sitio/medios/h2-1-puente.jpg" alt="Llegando a la Ciudad por el Puente" width="100%">
</p>

<h1 align="center">LITORAL</h1>

<p align="center">
  <b>Ladrones contra policías en una ciudad ficticia del Litoral argentino.</b><br>
  Online y gratis, para PC (Windows).
</p>

<p align="center">
  <a href="https://giovaglucho.github.io/litoral/"><b>▶ Seguí el desarrollo, hito por hito, con capturas y videos</b></a>
</p>

---

## Qué es Litoral

Una ciudad a orillas de un río marrón, con barranca, puente, silos, costanera y bulevares. Se siente rosarina sin ser Rosario: los lugares se reconocen por su forma, nunca por su nombre.

Salís del Penal con un bolso y nada más. Tenés **una temporada de siete días** para subir: de recién salido a dueño de un terreno, de ahí a una banda que controla un distrito y, arriba de todo, a ser **el Patrón**. Lo hacés robando, persiguiendo ladrones como policía, o un poco de cada cosa.

**Del otro lado siempre hay una persona.** El policía que te corre, el ladrón que te gana el botín y el vecino que te ve pasar son otros jugadores. La gente del barrio (empleados, clientes, transeúntes) reacciona, pero no juega.

## Tres formas de estar en la Ciudad

| | |
|---|---|
| **Vecino** | Entrás a cara descubierta. Recorrés, marcás el objetivo, abrís tu cuenta en el banco y comprás. Si te pasa algo, no perdés nada. |
| **Ladrón** | Te ponés el pasamontañas y no hay vuelta atrás: solo dejás de ser ladrón saliendo de la Ciudad. Robás, escapás y vendés. |
| **Policía** | Te anotás en la comisaría, si hay lugar. La fuerza te da el equipo y el patrullero. Cobrás por arrestar, por secuestrar botín… y a veces por mirar para otro lado. |

## El golpe es fácil; salir es lo difícil

Marcás el local como vecino: la entrada, las cámaras, el panel de alarma, la puerta de servicio. Te ponés el pasamontañas, controlás al empleado, abrís la caja, las vitrinas y la caja fuerte, y elegís qué entra en la mochila, porque no entra todo. La alarma ya está sonando.

Después viene lo de verdad: llegar vivo al reducidor con la mochila llena, juntar la plata de la mesa antes de que otro se la lleve y cruzar el Puente. Si te alcanzan, siempre hay una salida menos mala: **caer, rendirse o pagar una coima**.

<table>
  <tr>
    <td><img src="sitio/medios/h2-3-salon.jpg" alt="El salón del kiosco"></td>
    <td><img src="sitio/medios/h2-8-persecucion.jpg" alt="Una persecución por la peatonal"></td>
  </tr>
  <tr>
    <td align="center"><sub>Adentro del kiosco.</sub></td>
    <td align="center"><sub>Te vieron: a cortar la línea de vista.</sub></td>
  </tr>
</table>

## Plata sucia, plata limpia

Lo que llevás encima se puede perder; lo que lavaste, no. La plata ocupa lugar en la mochila como cualquier objeto, se vende al reducidor que atiende desde un furgón y cambia de esquina, y se lava para que pase a tu cuenta del Banco Ribereño, donde nadie te la puede sacar.

Del otro lado del río está **El Parador**: un refugio sobre la ruta, con bar, mercado negro, un escondite para la plata, timba con ruleta y Cacho, que sabe todo y te consigue lo que haga falta.

<table>
  <tr>
    <td><img src="sitio/medios/h3-2-parador.jpg" alt="El Parador"></td>
    <td><img src="sitio/medios/h3-1-salon.jpg" alt="El Banco Ribereño por dentro"></td>
  </tr>
  <tr>
    <td align="center"><sub>El Parador, zona segura.</sub></td>
    <td align="center"><sub>El Banco Ribereño.</sub></td>
  </tr>
</table>

## Más arriba en la escalera

- **El Cordón**: afuera de la Ciudad no hay ley. Terrenos en asentamientos, una casa que crece pieza por pieza, garaje, producción propia y defensas contra los que vienen a asaltarte.
- **Vehículos** de todo tipo, del auto de alquiler al deportivo, con baúles que cualquiera puede forzar y carga que se lleva con las dos manos.
- **Golpes grandes**: la bóveda del banco, la armería de la comisaría, la pieza del museo y el auto exhibido en el casino. Piden herramientas que se arman robando.
- **Bandas** de hasta cien personas, comercios protegidos y la pelea por los distritos.
- **El Prontuario**: cuando la temporada termina, llega el Operativo y se lleva todo. Lo que te secuestran se vuelve años de prontuario, lo único que pasa a la temporada siguiente.

## Cómo está hecho

- **Unity 6** (URP), para Windows. Tercera persona, cámara al hombro.
- **Arte propio**: la ciudad, los autos, los personajes y los íconos se modelan en **Blender** con scripts, sin marcas ni logos reales. Los pocos recursos de terceros son de licencia libre (CC0 y SIL OFL) y están listados en [docs/LICENCIAS.md](docs/LICENCIAS.md).
- **Las reglas del juego, aparte de los gráficos**: toda la lógica (golpes, plata, banco, fama, arrestos) vive en C# puro, sin depender de Unity, con tests automáticos. El mismo código corre en el servidor.
- **Servidor que manda**: el multijugador es autoritativo; ningún cliente decide la plata ni los objetos.
- **Todo se genera por scripts**: escenas, datos, modelos y builds.

## Para desarrolladores

Requisitos: Windows, Unity 6000.6.12f1 y, para el arte, Blender. Desde la raíz del repositorio:

```powershell
powershell -ExecutionPolicy Bypass -File tools/setup-project.ps1   # preparar el proyecto (una vez)
powershell -ExecutionPolicy Bypass -File tools/test.ps1            # tests
powershell -ExecutionPolicy Bypass -File tools/build-windows.ps1   # build → builds/windows/Litoral.exe
```

Documentación: [diseño del juego](docs/GDD.md), [la ciudad](docs/MUNDO.md), [decisiones técnicas](docs/decisiones/) y [reglas del proyecto](CLAUDE.md).

## Aviso

Litoral es una obra de ficción. La ciudad, sus lugares, comercios, bancos, fuerzas, personas y marcas son inventados; cualquier parecido es coincidencia. El juego no enseña ni promueve delitos reales: el delito es una mecánica de riesgo con consecuencias, en tono de película de ladrones de barrio. Para mayores de 18 años.

<p align="center"><sub><i>Litoral</i> es un nombre provisorio.</sub></p>
