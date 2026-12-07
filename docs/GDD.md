# Documento de diseño — Litoral (nombre provisorio)

Versión 0.1 · 2026-12-07 · Estado: borrador para aprobación del supervisor.
Maqueta visual: https://claude.ai/artifact/Pf7Fj8mJq7gNnD4c4uUpgS

## 1. Visión
Una ciudad online que se juega desde el navegador, gratis, con solo abrir un link. Unos jugadores son **ladrones** que planean golpes, mueven mercadería y lavan dinero; otros son **policías** que los persiguen. Lo ganado queda guardado entre partidas.

**Pilares**
1. **Tensión del golpe:** cada robo es un plan que puede salir mal (alarma, testigo, patrullero).
2. **Persecuciones memorables:** autos con física, río, islas y puente como rutas de escape.
3. **Economía con riesgo:** el dinero sucio se puede perder; el limpio es tuyo.
4. **Identidad litoraleña:** la ciudad se siente rosarina sin ser Rosario.

## 2. Ambientación
Ciudad ficticia del Litoral, hoy. Río marrón y ancho al este, islas verdes enfrente, puente atirantado a la otra orilla, puerto cerealero con silos, costanera con un monumento, bulevares con casonas, barrio de bares, parque grande con lago, zona industrial, aeródromo, barrios del sur.
Clima y hora: ciclo de día y noche; tormentas de verano.
Restricciones: sin bandas, personas, clubes ni marcas reales; sin estigmatizar barrios reales; foco en robos, no en narcotráfico.

## 3. Estilo visual
3D estilizado: formas simples, colores fuertes, buena iluminación. Cámara en tercera persona sobre el hombro. Debe correr en una notebook común dentro del navegador.

## 4. Roles
### Ladrón
- Robar locales, depósitos, cajeros, cajas fuertes, camiones de carga.
- Herramientas: taladro, cortapernos, palanca, hackeo de alarmas, humo.
- Reputación criminal: sube con cada acción, desbloquea golpes mayores y mejores precios.
- Puede rendirse, pelear o rescatar a un compañero derribado.

### Policía
- Elige equipo y patrullero; recibe avisos de alarmas y testigos.
- Esposa y arresta (proceso interrumpible); cobra según lo que llevaba el detenido.
- Límite de policías por partida; enfriamiento para cambiar de rol.

### Prefectura (variante de policía)
- Lanchas en el río y las islas.

## 5. Sistemas
| Sistema | Resumen |
|---|---|
| Interacción prolongada | Mantener tecla X segundos; se cancela con daño o movimiento |
| Alarmas y cámaras | Medidor de "calor"; romper cámaras; hackear paneles |
| Testigos | NPCs que detectan, huyen y llaman a la policía |
| Nivel de búsqueda | 0–5 estrellas; sube por delitos, baja con el tiempo fuera de vista |
| Combate | Disparo al hombro, apuntado, dispersión, recarga, melee, granadas |
| Derribo | Antes de morir, quedás en el piso; te pueden levantar o esposar |
| Rendición | Manos arriba: evita daño, facilita el arresto |
| Vehículos | Autos, camionetas, motos, lanchas; más adelante helicópteros |
| Carga | Cajas y bolsas que se llevan en mano o en el baúl |
| Venta | Compradores en distintos puntos; precio según zona y reputación |
| Lavado | Dinero sucio → limpio en negocios fachada, de a poco y con tope |
| Prisión | Al ser arrestado: perdés lo que llevás encima; condena de minutos; fuga posible |
| Guaridas | Terrenos con espacios para talleres de producción y garaje; asaltables |
| Bandas | Grupos persistentes que disputan zonas y cobran impuestos en ellas |

Valores de balance: **[A DEFINIR en pruebas]**. Todos irán en archivos de datos, no en el código.

## 6. Partida y servidores
- Ciudades de 30–50 jugadores. Si se llenan, se abre otra.
- Sesiones con tiempo de vida (p. ej. días); la progresión de la cuenta persiste.

## 7. Plataforma y tecnología
- Unity 6 (URP), build **Web** (WebGL2 / WebGPU).
- Servidor dedicado autoritativo (hito de multijugador); transporte WebSocket.
- Ver `CLAUDE.md` para la arquitectura.

## 8. Fuera de alcance (por ahora)
Gráficos realistas AAA; ciudad tamaño GTA; tráfico y peatones densos; historia guionada; construcción libre pieza por pieza; más de ~50 jugadores por ciudad; celulares; chat de voz; pagar para ganar; armas, autos o marcas reales.

## 9. Preguntas abiertas
- Nombre del juego y de la ciudad.
- ¿Progresión entre sesiones: qué se conserva exactamente?
- ¿Monetización cosmética en el futuro o 100% gratis?
