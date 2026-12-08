# Planilla de economía

> Sesión 15 (2026-12-08). Pedido del supervisor: "se hace plata muy rápido". Base: valores del género medidos y
> de su wiki, adaptados (cantidades y nombres propios). Los datos viven en los assets de `game/Assets/Litoral/Data/`;
> este documento explica los números y cómo se miden.

## Cómo se mide
`tools/economia.ps1 -Etiqueta antes|despues [-Hoja]` abre el editor sin ventana, juega **20.000 golpes al kiosco**
y **20.000 contenedores** con los datos actuales y las mismas reglas del juego (sorteo de cada mueble, objeto extra
por la fama, precio del reducidor y llenado de la basura; código en `Litoral.Simulation.Economy.EconomyModel`).
Deja `builds/economia/<etiqueta>.json`; con `-Hoja` arma `builds/economia/hoja.png` comparando `antes` con `despues`.

Supuestos de la hoja: un golpe completo son unos 29 s de acciones más 90 s de caminar, escaparse y vender; con un
solo local, el siguiente golpe espera a que reabra. Se vende todo lo robado (no cuenta el lugar de la mochila).

## Valores (versión 5 de los datos de los golpes)

### Kiosco: botín fijo de $ 3.500–4.600 (como un comercio chico del género, $ 1.650–5.100)
| Mueble | Plata | Objetos |
|---|---|---|
| Caja registradora | $ 400–1.200 | — |
| Vitrina 1 | — | 2 celulares usados ($ 450), auriculares ($ 150) |
| Vitrina 2 | — | reloj de pulsera ($ 600), 2 encendedores de colección ($ 80) |
| Gabinete | $ 100–400 | notebook ($ 900), tarjetas de recarga ($ 250) |

### Caja fuerte: $ 200–800 y 2 sorteos
| Qué sale | Peso | Chance por sorteo |
|---|---|---|
| Nada | 40 | 43 % |
| Plata ($ 500–1.500) | 30 | 33 % |
| Cadenita de oro ($ 900) | 15 | 16 % |
| Fajo de dólares ($ 4.000) | 6 | 6,5 % |
| Reloj de oro ($ 27.000) | 0,75 | 0,8 % |
| Lingote de oro ($ 60.000) | 0,3 | 0,3 % |
| Álbum de figuritas completo ($ 150.000) | 0,08 | 0,09 % |
| Whisky de reserva ($ 200.000) | 0,05 | 0,05 % |

Algo raro (más de $ 20.000) sale en 1 de cada ~32 golpes.

### Otros
- **Reducidor:** paga el precio de la etiqueta (antes el 45 %) más el bono de la fama, al peso.
- **Fama:** venta +0 / 10 / 20 / 35 / 50 %; arranque solo 4, pareja 2, grupo de 3 en 1. Carga (para el
  contrabandista): +0 / 5 / 10 / 15 / 25 %.
- **Reapertura del kiosco:** 3 min (antes 45 s), el local entero.
- **Objetos extra por la fama:** cadenita $ 900, perfume $ 600, parlante $ 500, tablet $ 1.600.
- **Basura:** basura $ 10 (igual que en el género), efectivo $ 50–400, anillo $ 300, historieta $ 600, figurita dorada
  $ 5.000; los paquetes dan objetos de $ 150 a $ 900.

## Resultado
| | Antes | Ahora |
|---|---|---|
| Golpe al kiosco, lo típico (fama 1) | $ 226.825 | $ 5.707 |
| Golpe al kiosco, lo típico (fama 4, solo) | $ 279.620 | $ 9.065 |
| Plata por minuto (fama 1) | $ 114.462 | $ 2.120 |
| Contenedor de basura (promedio) | $ 2.333 | $ 415 |
| Golpes para la cuenta y el bolso ($ 12.500, fama 1) | menos de 0,1 | 1,7 |
| Golpes para un auto básico ($ 200.000, fama 1 / 4) | 0,9 | 27 / 18 |

## Falta medir (partida del supervisor, dedicada a esto)
Plata por minuto real del género (solo y en grupo, 20 min), contenido de gabinetes y cajas fuertes, efectivo por
contenedor y cada cuánto se llena, probabilidades de las rarezas. Con eso se ajustan los números de los assets, sin
tocar el sistema.
