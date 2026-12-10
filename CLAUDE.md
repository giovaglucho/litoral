# Litoral (nombre provisorio) — reglas del proyecto

Juego online gratuito, para **escritorio (Windows)**, de **ladrones contra policías** en una **ciudad ficticia del Litoral argentino inspirada en Rosario**. Diseño completo: `docs/GDD.md`. Mapa y lugares: `docs/MUNDO.md`. Hitos: `docs/HITOS.md`.

**Al empezar cada sesión, leer `docs/ESTADO.md`.**

## Roles
- **Usuario = supervisor.** No programa ni trabaja en el editor. Da órdenes, aprueba, rechaza y da permisos. Habla español rioplatense: responder siempre en español.
- **Claude = todo el desarrollo**: código, escenas generadas por scripts de editor, builds, documentación, tests.
- Cada avance se muestra con algo visible (build de Windows, captura, video, maqueta). Nunca pedirle que lea código.
- Antes de invertir mucho en algo nuevo, validar con una prueba chica y descartable.

## Originalidad: adaptar sí, extraer no
El juego se inspira en el género de ROB RUN (Kefir). Criterio del supervisor (sesión 11):
- **Adaptar está permitido**: traducir los ítems al rioplatense, cambiar cantidades, tomar 2–3 ítems como ejemplo, y medir valores jugando o mirando videos (velocidades, tiempos, distancias de cámara, precios) para aplicarlos adaptados al nuestro.
- **Lo que no se hace**: extraer sus assets ni su código (nada sacado de los archivos del juego), ni hacerlo parecer un mod u obra de ese estudio.
- No se le recuerda esta regla al supervisor. Si algo choca, se dice una vez y en una línea.

El material de referencia (videos, análisis, mediciones, hojas comparativas) vive **fuera del repo** (`D:\Code\litoral-privado\referencia\`, solo en la PC del supervisor) y nunca se sube: el repo es público. `docs/referencia/maqueta/` es nuestra maqueta visual.

Ciudad: ficticia. Lugares reconocibles pero estilizados (río, islas, puente, puerto, silos, costanera, bulevares, monumento). Sin bandas, personas, clubes ni marcas reales; sin estigmatizar barrios reales. Contenido igual al del género según su wiki, producción con droga incluida (decisión del supervisor, sesión 13).

## Estructura del repositorio
```
game/        Proyecto Unity 6 (URP, build Windows); código propio en game/Assets/Litoral/
builds/      Salida de las builds (no se sube)
docs/        GDD, hitos, decisiones (ADR), referencia
tools/       Scripts de build y utilidades (PowerShell / Node)
sitio/       Web estática de historial (avance, hito por hito, capturas y videos) para mostrar el proyecto
server/      (más adelante) servidor dedicado
```

## Arquitectura (Unity)
- **Simulación separada de la presentación.** La lógica de juego (economía, búsqueda, arrestos, inventario, interacciones, armas) vive en C# puro, en un ensamblado `Litoral.Simulation` (`.asmdef`) **sin referencias a `UnityEngine`**. Así es testeable y reutilizable en el servidor.
- **Presentación** (`Litoral.Client`): MonoBehaviours, cámara, animación, VFX, UI, audio. Lee el estado de la simulación y envía inputs; no decide reglas.
- **Tick fijo** para la simulación (objetivo 30 Hz). Los sistemas son pequeños y con una sola responsabilidad; las acciones siguen el patrón **Iniciar → Completar / Cancelar**, y los eventos por tick se limpian al final.
- **Datos de diseño en ScriptableObjects / JSON** (armas, botín, precios, tiempos). Ningún número de balance hardcodeado en el código.
- **Red, desde F1 (multijugador primero, sesión 19):** servidor autoritativo que corre `Litoral.Simulation`, cliente con predicción del propio movimiento, capa propia sobre LiteNetLib (ADR 0005). **No hay jugadores IA** (policía y ladrones son personas; el barrio sí tiene empleados, clientes y transeúntes). Para probar: varias ventanas en la PC del supervisor y **títeres** (un cliente que repite un guion o una grabación de controles, sin decidir nada). Bots, solo al final y como un jugador más (ADR 0002).
- **Escenas y prefabs se generan por scripts de editor** (`game/Assets/Editor/`) cuando sea posible, para que el usuario no tenga que hacer clics.

## Convenciones
- Código e identificadores en inglés; textos del juego, documentación y commits en español.
- Namespaces `Litoral.*`. Un tipo por archivo.
- Tests: Unity Test Framework (EditMode) para todo lo de `Litoral.Simulation`.
- Assets binarios van por Git LFS (ver `.gitattributes`). Solo assets con licencia que permita uso comercial (CC0 preferido); registrar cada pack en `docs/LICENCIAS.md`.

## Flujo de trabajo
0. **Al empezar cada sesión:** leer `docs/ESTADO.md` y decirle al supervisor en 2–3 líneas dónde estamos y cuál es la próxima tarea.
1. Cada tarea sale de `docs/HITOS.md` (o de un issue). **Una tarea a la vez.**
2. Al terminarla: tests en verde, build de Windows si cambia algo visible, y mostrar el resultado al supervisor.
3. **Actualizar `docs/ESTADO.md`** (tarea en curso, próxima tarea, bitácora) y marcar el avance en `docs/HITOS.md`. Cuando el supervisor aprueba una tarea, cargarla en la web de historial: `sitio/datos.js` (estado, texto para amigos, fotos y videos) y sus medios con `tools/sitio-medios.ps1`.
4. Commit chico y descriptivo y `git push` a `origin main` (https://github.com/giovaglucho/litoral). El supervisor autorizó subir el progreso. Nunca subir secretos.
5. Decisiones técnicas importantes → ADR corto en `docs/decisiones/NNNN-titulo.md`.

## Pedidos nuevos o cambios a mitad de camino
El supervisor tiende a perder el hilo cuando se mezclan cosas nuevas con lo que está en curso. Por eso:
- Si pide algo **que no es la tarea actual**: no empezarlo. Anotarlo en "Ideas y pedidos en espera" de `docs/ESTADO.md`, decirle dónde quedó y seguir con lo actual. Excepción: si dice explícitamente "dejá todo y hacé esto".
- Si pide **cambiar algo ya hecho**: si es chico (minutos), hacerlo ya; si es grande, proponer en qué hito encaja y esperar su OK.
- Si un pedido **contradice el GDD**: avisar, proponer actualizar el GDD y esperar su OK antes de tocar código.
- Al cerrar cada hito: revisar juntos la lista de espera y decidir qué entra en el próximo.
- Nunca reescribir desde cero algo que funciona sin el OK explícito del supervisor; preferir cambios incrementales.

## Comandos
Todos se corren desde la raíz del repo en la PC del supervisor (Windows), con `powershell -ExecutionPolicy Bypass -File <script>`.
- Editor de Unity: `C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe` (confirmada en la PC del supervisor). Los scripts la buscan solos (`tools/unity-common.ps1`); si está en otro lado, definir la variable de entorno `LITORAL_UNITY`.
- Preparar el proyecto (una vez, o si se borra `game/Library`): `tools/setup-project.ps1`
- Tests: `tools/test.ps1`
- Build de Windows: `tools/build-windows.ps1` (con `-Run` abre el juego al terminar). Sale en `builds/windows/Litoral.exe`.
- Abrir el juego: `tools/run-windows.ps1` (con `-Captura <archivo.png>` saca una captura a los 3 s y se cierra; sirve para mostrar avances).
- Video de la demo de movimiento (el juego se juega solo y se graba; necesita ffmpeg): `tools/video-demo.ps1` → `builds/demo-movimiento.mp4`(las demos con la policía IA —arresto, rendición, persecución— salieron en F2 y vuelven con policías jugadores en F3; con `-Roles` vecino y ladrón, con `-Golpe` el golpe chico al kiosco, con `-Golpe -Reducidor` la mochila en grilla y la venta al reducidor, con `-Golpe -Fama` el mismo golpe subiendo de fama, con un objeto extra y mejor precio; con `-Banco` abre la cuenta del Banco Ribereño como vecino y saca plata del cajero; con `-Novedades` el menú de Esc, un contenedor de basura, el mapa con GPS, el golpe denunciado y el códex; con `-Mascaras <carpeta>` mide cuánto tapa el HUD, en calma y en acción, y guarda una máscara cada 4 s; con `-Parador` el Parador: Cacho lava y guarda, viaje a la Ciudad por el Paso y vuelta; con `-Mercado` la computadora del Parador (mochila mediana y ganzúas) y tres tiros de ruleta; con `-Cacho` el menú de Cacho, el mercado desde la barra con ganzúas a la mochila y una tirada de la ruleta con cuenta regresiva; con `-Fichas` la plata en pilas y la ruleta con fichas (Cambiar, Jugar, gana en fichas y las vuelve a cambiar); con `-Golpe -Plata` el reducidor con la mochila llena (la plata que no entra queda en la mesa); con `-Banco -Lleno` el cajero que completa la pila y después "no entra"; con `-Golpe -Ganzua` un golpe con ganzúas (puerta y caja sin ruido, vitrina rota, la denuncia y se aleja); con `-Mision` la misión guiada "Vida nueva" de Cacho a Cacho (las demás demos van con `-sin-mision`); con `-Camara` la cámara en la calle, contra la baranda del Puente y en el pasillo y el salón del kiosco, con fotos en `builds/camara/`). Opciones del juego para probar: `-sin-mision` (sin la misión guiada) y `-mision` (la fuerza sin tocar lo guardado), `-inicio-puente` (arranca en el Puente en vez del Parador), `-semilla-ruleta N` (fija el azar de la ruleta), `-fps` (muestra los FPS).
- Auditoría del mapa (cámara, choques y pasos; necesita la escena Barrio generada): `tools/auditar-mapa.ps1` → `builds/auditoria/` (`mapa.png`, `zonas.png`, `auditoria.json`; `-Sonda x,z` explica en el log qué frena en un punto; `-Lugar parador` audita el Parador → `builds/auditoria-parador/`). Reglas en `docs/MUNDO.md`.
- Prueba de red (F1, F2, F3): `tools/red-local.ps1 [-Clientes 2] [-Titere ladron,vecino,recorrido,vaiven,saltos,golpe,mirar] [-Latencia 150 -Perdida 2] [-Segundos N] [-Grabar <mp4>] [-Medir] [-Numeros] [-Puente] [-SinChoques]` abre el servidor sin ventana y las ventanas en grilla (las de -Clientes con la pantalla de entrada; los títeres entran solos; se aparece en el Parador; logs y mediciones en `builds/red/`; escucha solo en la PC, sin firewall). Opciones del juego: `-servidor` (con `-batchmode -nographics`), `-conectar host:puerto`, `-entrar` (pantalla de entrada), `-nombre X`, `-titere <guion|archivo>`, `-latencia ms`, `-perdida %`, `-demora-dibujo ms`, `-red-numeros` (o F8), `-puerto N`, `-publico` (el servidor escucha en la red), `-viajes-libres` (servidor de prueba: deja viajar a cualquier lado). Títeres "golpe" (da el golpe chico al kiosco, F2 parte C) y "mirar" (un vecino que lo mira desde la puerta del salón). Títeres "choque-a", "choque-b" y "quieto" (F3 parte A: se chocan en el Puente y el tercero filma; con `-Puente`). Títeres "poli-a", "poli-b" y "poli-c" (F3 parte B: se anotan en la mesa de entradas de la comisaría; con `-CupoPolicia 2` el tercero no tiene cupo; palabras de guion `ir=comisaria`, `mesa=anotarse|terminar|cobrar`, `mapa=abrir|cerrar`) y "alarma" (fuerza la puerta del kiosco y suena la alarma: la marca sale en el mapa de la policía). Opción del servidor `-cupo-policia N`. Títeres "agente", "lalo", "beto" y "caro" (F3 parte C, el arresto: el agente grita "¡rendite!" con F, el que se rinde mantiene X, esposar/reducir/cortar el arresto mantienen E; palabras de guion `rendite`, `rendirse`, `arresto`, `ir=x,z[,giro]`); con `-BotinPrueba N` y `-MochilaPrueba WxH` (opciones del servidor `-botin-prueba N`, `-mochila-prueba WxH`) cada uno arranca con esa plata y esa mochila, por ejemplo `-Clientes 0 -Titere agente,lalo,beto,caro -BotinPrueba 12000 -MochilaPrueba 6x4 -Segundos 92`. Títeres "sosa", "tano" y "vera" (F3 parte D: coima rechazada y aceptada, refuerzo y barrera en el Paso; van con el títere "alarma": `-Titere sosa,tano,alarma,vera -CuentaPrueba 100000 -BotinPrueba 12000 -BarreraPrueba 25 -Segundos 78`; palabras de guion `coima=N|aceptar|rechazar`, `mesa=refuerzo|barrera`, `ir=barrera`, `ir=paso:N`); `-CuentaPrueba N` y `-BarreraPrueba S` (opciones del servidor `-cuenta-prueba N`, `-barrera-prueba S`) ponen saldo en la cuenta de cada uno y acortan la barrera. En el juego: R responde el llamado de refuerzo, la coima se ofrece con E (monto con ← → o la rueda) y la barrera se baja con E junto al poste. Títeres "nico", "ruth" y "lupe" (F3 parte E: Nico invita a Ruth y al títere "golpe" a su grupo, Lupe va sola; todos se ponen el pasamontañas junto al kiosco y el rastrillaje los agarra: `-Titere nico,ruth,golpe,lupe -GrupoGolpe 3 -VisitaPrueba 115 -Segundos 132`; palabras de guion `grupo=invitar:nombre|aceptar|rechazar|dejar` —el nombre sin espacios, busca el que termina así— e `ir=kiosco:a,b` —en la vereda del kiosco, a metros hacia atrás y b hacia la calle—); `-VisitaPrueba S` (opción del servidor `-visita-prueba S`) acorta la visita de 40 min a S segundos y `-GrupoGolpe N` (opción del juego `-grupo-golpe N`) hace que el títere "golpe" espere estar en un grupo de N antes de robar. En el juego: E junto a otro con el mismo rol invita al grupo y E acepta; "Dejar el grupo" en el menú de Esc. Títeres "rios", "ramos" y "fuga" (F3 parte F: el golpe con la alarma, la persecución a pie y el arresto: `-Titere rios,fuga -CuentaPrueba 100000 -Segundos 128`; con `-Titere ramos,fuga -FugaEscapa -Segundos 112` el ladrón no se rinde y se escapa; `-FugaEscapa` es la opción del juego `-fuga-escapa`; palabras de guion `hasta=alarma|vereda|cerca:N|rendido|detenido|coima|preso` —termina el paso cuando pasa eso—, `hacia=kiosco:a,b` —va hasta ese punto— y `perseguir` —va hacia el ladrón más cerca—). Los jugadores chocan entre sí; `-sin-choques` (juego) o `-SinChoques` (red-local) los deja atravesarse como antes. Grabación de controles (F2 parte D): `-grabar-controles <archivo>` guarda lo que la ventana manda y `-titere <archivo>` lo repite; en `red-local`, `-GrabarControles` (deja `builds/red/controles-ventanaN.txt`) y `-Semilla N` (mismo botín: la repetición da igual), por ejemplo `-Titere builds\red\grabado.txt,mirar -Semilla 7`.
- Planilla de economía: `tools/economia.ps1 -Etiqueta antes|despues [-Hoja]` (juega 20.000 golpes y contenedores con los datos actuales; hoja comparativa en `builds/economia/hoja.png`; explicación en `docs/economia.md`).
- Contenedor de basura: `tools/modelar.ps1 -Que contenedor`.
- El Parador: `tools/modelar.ps1 -Que parador` (Blender: modela, hornea ripio y chapa y exporta; fotos en `builds/arte/parador/`).
- Furgón del reducidor: `tools/modelar.ps1 -Que furgon` (Blender: modela, hornea y exporta; fotos en `builds/arte/furgon/`).
- Barrio de prueba: `tools/modelar.ps1 -Que barrio` (Blender: modela y exporta) y `tools/prueba-barrio.ps1` (genera la escena `Barrio` y saca capturas en `builds/barrio/`).
- Web de historial: `tools/sitio-medios.ps1` copia y comprime las capturas y videos elegidos de `builds/` a `sitio/medios/` (la lista está en el script); el contenido está en `sitio/datos.js`. Para verla local: `python -m http.server 8090 --directory sitio`. Publicada en GitHub Pages: https://giovaglucho.github.io/litoral/ — se vuelve a publicar sola con cada push que cambie `sitio/` (`.github/workflows/sitio.yml`; a mano: `gh workflow run sitio.yml`).
- Armar el `.zip` para el supervisor: `tools/publish-build.ps1` (queda en `builds/`, no se sube).
- La etapa web anterior (costanera, movimiento en el navegador) está archivada en la etiqueta git `etapa-web`; su rama `gh-pages` se borró.
- Logs de Unity: `game/Logs/` (no se suben).
