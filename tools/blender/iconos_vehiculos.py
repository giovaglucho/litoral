# Íconos de vehículos (rama Vehículos de los Envíos de Cacho). Los autos llegan como folleto con la foto del
# modelo y la llave; los repuestos y accesorios son objetos.
from mathutils import Vector

from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


# ================================================================ folletos de autos

def _a(ry):
    """Radio horizontal de una rueda redonda en la foto del folleto (la foto es más ancha que alta)."""
    return ry / 1.65


# Cada modelo de costado (frente a la izquierda): carrocería, ventanillas, ruedas (x), alto de rueda, faros,
# puertas y línea de luz. Coordenadas 0..1 de la foto.
MODELOS = {
    "furgon": dict(cuerpo=[(0.05, 0.2), (0.05, 0.42), (0.09, 0.5), (0.2, 0.74), (0.93, 0.76), (0.96, 0.7),
                           (0.96, 0.2)],
                   vidrios=[[(0.12, 0.5), (0.22, 0.7), (0.33, 0.7), (0.33, 0.5)], [(0.37, 0.52), (0.37, 0.7),
                                                                                    (0.6, 0.7), (0.6, 0.52)]],
                   ruedas=(0.22, 0.8), r=0.12, faros=0.4, puertas=(0.35, 0.63), luz=0.47),
    "sedan": dict(cuerpo=[(0.05, 0.2), (0.05, 0.36), (0.12, 0.42), (0.3, 0.45), (0.4, 0.6), (0.64, 0.61),
                          (0.76, 0.47), (0.94, 0.44), (0.96, 0.3), (0.95, 0.2)],
                  vidrios=[[(0.37, 0.46), (0.43, 0.57), (0.53, 0.57), (0.53, 0.46)], [(0.56, 0.46), (0.56, 0.57),
                                                                                    (0.63, 0.57), (0.72, 0.46)]],
                  ruedas=(0.22, 0.78), r=0.115, faros=0.36, puertas=(0.36, 0.55, 0.74), luz=0.41),
    "deportivo": dict(cuerpo=[(0.04, 0.2), (0.04, 0.29), (0.3, 0.38), (0.46, 0.51), (0.62, 0.51), (0.8, 0.42),
                              (0.96, 0.38), (0.96, 0.2)],
                      vidrios=[[(0.46, 0.4), (0.5, 0.49), (0.61, 0.49), (0.73, 0.41)]],
                      ruedas=(0.21, 0.79), r=0.11, faros=0.27, puertas=(0.44, 0.7), luz=0.34),
    # A2–A5 (sesión 21, GDD 3.1 §8): la carrocería de cada auto según su función en el género
    "sedan_chico": dict(cuerpo=[(0.08, 0.2), (0.08, 0.37), (0.14, 0.44), (0.31, 0.47), (0.41, 0.64), (0.65, 0.65),
                                (0.75, 0.5), (0.9, 0.47), (0.92, 0.33), (0.91, 0.2)],
                        vidrios=[[(0.39, 0.49), (0.44, 0.61), (0.53, 0.61), (0.53, 0.49)],
                                 [(0.56, 0.49), (0.56, 0.61), (0.64, 0.61), (0.72, 0.49)]],
                        ruedas=(0.24, 0.77), r=0.11, faros=0.38, puertas=(0.37, 0.545, 0.73), luz=0.43),
    "suv": dict(cuerpo=[(0.04, 0.25), (0.04, 0.47), (0.1, 0.53), (0.27, 0.56), (0.35, 0.78), (0.9, 0.79),
                        (0.95, 0.6), (0.96, 0.25)],
                vidrios=[[(0.34, 0.58), (0.39, 0.75), (0.5, 0.75), (0.5, 0.58)],
                         [(0.53, 0.58), (0.53, 0.75), (0.68, 0.75), (0.68, 0.58)],
                         [(0.71, 0.58), (0.71, 0.75), (0.88, 0.75), (0.92, 0.6), (0.92, 0.58)]],
                ruedas=(0.2, 0.8), r=0.14, alto=0.26, faros=0.47, puertas=(0.32, 0.515, 0.695), luz=0.51),
    "pickup_simple": dict(cuerpo=[(0.04, 0.21), (0.04, 0.4), (0.1, 0.46), (0.31, 0.49), (0.39, 0.67), (0.55, 0.67),
                                  (0.58, 0.49), (0.96, 0.49), (0.96, 0.21)],
                          vidrios=[[(0.38, 0.51), (0.42, 0.64), (0.54, 0.64), (0.555, 0.51)]],
                          ruedas=(0.2, 0.8), r=0.125, faros=0.41, puertas=(0.35, 0.575), luz=0.45),
    "rural": dict(cuerpo=[(0.04, 0.2), (0.04, 0.35), (0.11, 0.41), (0.28, 0.44), (0.37, 0.61), (0.88, 0.62),
                          (0.95, 0.46), (0.96, 0.2)],
                  vidrios=[[(0.36, 0.46), (0.41, 0.58), (0.52, 0.58), (0.52, 0.46)],
                           [(0.55, 0.46), (0.55, 0.58), (0.7, 0.58), (0.7, 0.46)],
                           [(0.73, 0.46), (0.73, 0.58), (0.86, 0.58), (0.91, 0.46)]],
                  ruedas=(0.2, 0.8), r=0.115, faros=0.36, puertas=(0.34, 0.535, 0.715), luz=0.4),
}


def helicoptero_capas(color, fondo=(0.32, 0.58, 0.86)):
    """Foto del folleto del helicóptero (A1): cielo, plataforma, cabina con la parte de abajo más oscura, cola con
    su rotor, rotor principal, esquíes y la sombra en el piso."""
    oscuro = tuple(c * 0.45 for c in color)
    claro = tuple(min(1.0, c * 1.6 + 0.15) for c in color)
    cabina = [(0.1, 0.4), (0.14, 0.52), (0.25, 0.61), (0.5, 0.63), (0.58, 0.55), (0.61, 0.43), (0.53, 0.34),
              (0.18, 0.33)]
    cola = [(0.55, 0.53), (0.87, 0.55), (0.89, 0.51), (0.58, 0.43)]
    deriva = [(0.84, 0.53), (0.89, 0.69), (0.94, 0.69), (0.91, 0.5)]
    return [fondo,
            ([("e", 0.2, 0.9, 0.16, 0.05, 0), ("e", 0.78, 0.84, 0.2, 0.05, 0)], tuple(c * 0.4 + 0.6 for c in fondo)),
            ([("F", 0, 0, 1, 0.16)], (0.3, 0.31, 0.33)),
            ([("c", 0.36, 0.08, 0.2, 0.012)], (0.85, 0.75, 0.2)),
            ([("e", 0.38, 0.17, 0.3, 0.035, 0)], (0.03, 0.03, 0.035)),
            ([("l", 0.12, 0.22, 0.58, 0.22, 0.016), ("l", 0.22, 0.22, 0.25, 0.34, 0.012),
              ("l", 0.47, 0.22, 0.45, 0.34, 0.012)], (0.12, 0.12, 0.13)),
            ([("P", cabina), ("P", cola), ("P", deriva)], color),
            ([("P", cabina), ("P", cola), ("-", ("F", 0, 0.44, 1, 1))], oscuro),
            ([("l", 0.16, 0.46, 0.86, 0.53, 0.012)], claro),
            ([("P", [(0.13, 0.47), (0.23, 0.57), (0.33, 0.58), (0.33, 0.45), (0.14, 0.43)]),
              ("P", [(0.36, 0.46), (0.36, 0.57), (0.47, 0.57), (0.47, 0.46)])], (0.06, 0.08, 0.12)),
            ([("l", 0.17, 0.48, 0.25, 0.55, 0.012), ("l", 0.38, 0.48, 0.42, 0.55, 0.01)], (0.45, 0.55, 0.65)),
            ([("F", 0.35, 0.62, 0.4, 0.67)], (0.15, 0.15, 0.16)),
            ([("l", 0.03, 0.675, 0.74, 0.69, 0.014)], (0.08, 0.08, 0.09)),
            ([("e", 0.91, 0.57, 0.022, 0.075, 0)], (0.4, 0.42, 0.45)),
            ([("e", 0.11, 0.42, 0.014, 0.02, 0)], (1.0, 0.95, 0.7)),
            ]


def auto_capas(tipo, color, fondo=(0.25, 0.45, 0.75)):
    """Capas de la foto del folleto: calle, edificios de fondo, sombra, carrocería con sombreado, vidrios,
    ruedas con llantas, faros y líneas de las puertas."""
    m = MODELOS[tipo]
    y = m.get("alto", 0.22)
    oscuro = tuple(c * 0.5 for c in color)
    claro = tuple(min(1.0, c * 1.6 + 0.15) for c in color)
    cuerpo = m["cuerpo"]
    capas = [fondo,
             ([("F", 0.0, 0.25, 0.14, 0.62), ("F", 0.16, 0.25, 0.3, 0.8), ("F", 0.32, 0.25, 0.4, 0.55),
               ("F", 0.62, 0.25, 0.78, 0.72), ("F", 0.8, 0.25, 1.0, 0.6)], tuple(c * 0.8 + 0.12 for c in fondo)),
             ([("F", 0, 0, 1, 0.25)], (0.2, 0.2, 0.22)),
             ([("F", 0, 0.08, 1, 0.1)], (0.7, 0.68, 0.6)),
             ([("e", 0.5, y - 0.07, 0.48, 0.045, 0)], (0.03, 0.03, 0.035)),
             ([("P", cuerpo)], color),
             ([("P", cuerpo), ("-", ("F", 0, m["luz"] - 0.08, 1, 1))], oscuro),
             ([("l", 0.12, m["luz"], 0.9, m["luz"], 0.012)], claro),
             ([("P", v) for v in m["vidrios"]], (0.06, 0.08, 0.12)),
             ([("l", v[0][0] + 0.02, v[0][1] + 0.02, v[1][0] + 0.03, v[1][1] - 0.02, 0.012) for v in m["vidrios"]],
              (0.45, 0.55, 0.65)),
             ([("l", x, y + 0.04, x, m["luz"] + 0.12, 0.005) for x in m["puertas"]], oscuro),
             ([("e", x, y, _a(m["r"] + 0.02), m["r"] + 0.02, 0) for x in m["ruedas"]], (0.02, 0.02, 0.02)),
             ([("e", x, y, _a(m["r"]), m["r"], 0) for x in m["ruedas"]], (0.06, 0.06, 0.065)),
             ([("e", x, y, _a(m["r"] * 0.6), m["r"] * 0.6, 0) for x in m["ruedas"]], (0.62, 0.63, 0.66)),
             ([("e", x, y, _a(m["r"] * 0.22), m["r"] * 0.22, 0) for x in m["ruedas"]], (0.15, 0.15, 0.16)),
             ([("e", cuerpo[1][0] + 0.025, m["faros"], 0.022, 0.03, 0)], (1.0, 0.95, 0.7)),
             ([("e", cuerpo[-2][0] - 0.012, m["faros"], 0.012, 0.035, 0)], (0.8, 0.05, 0.03)),
             ]
    return capas


def llave(col, acento, lugar, giro):
    """Llave del auto: control remoto de plástico con botones, hoja de metal y argolla."""
    negro = brillante("Control", (0.03, 0.03, 0.035), rug=0.3)
    partes = [perfil(col, "Control", [(-0.065, -0.1), (0.065, -0.1), (0.075, 0.05), (0.0, 0.11), (-0.075, 0.05)],
                     0.05, negro, plano="XY", bisel=0.02, segmentos=3)]
    for k, c in enumerate(((0.6, 0.6, 0.62), (0.6, 0.6, 0.62), (0.6, 0.06, 0.03))):
        b = cilindro(col, "Boton", (0.0, 0.04 - k * 0.055, 0.027), 0.022, 0.012, brillante(f"Boton{k}", c), lados=24)
        partes.append(b)
    partes.append(caja(col, "Acento", (0.0, 0.085, 0.02), (0.06, 0.02, 0.02), brillante("Acento", acento)))
    acero = metal("Hoja", (0.7, 0.7, 0.72), 0.2)
    partes.append(perfil(col, "Hoja", [(-0.02, -0.1), (0.022, -0.1), (0.022, -0.3), (0.0, -0.33), (-0.02, -0.31),
                                       (-0.01, -0.27), (-0.02, -0.24), (-0.01, -0.2), (-0.02, -0.17)], 0.02, acero,
                         plano="XY", bisel=0.003))
    aro = torno(col, "Argolla", [(0.06, -0.008), (0.068, 0.0), (0.06, 0.008), (0.052, 0.0), (0.06, -0.008)], acero,
                lados=48, tapas=False)
    aro.location = (0.0, 0.17, 0.0)
    partes.append(aro)
    return grupo(col, "Llave", partes, lugar, giro)


def folleto(col, tipo, color, marca, modelo, acento=(0.05, 0.3, 0.7), fondo=(0.25, 0.45, 0.75), casa=None):
    """Folleto de concesionaria: tapa oscura con la foto del auto, emblema y nombre; abajo la llave. 'casa' es la
    inicial de la fábrica en el emblema (los autos de la misma casa comparten emblema, como en el género)."""
    tapa = brillante("Tapa", (0.03, 0.03, 0.035), rug=0.45, cantos=0.2)
    cuero = tela("Lomo", (0.18, 0.08, 0.025), escala=80.0, rug=0.8, brillo=0.0)
    caja(col, "Contratapa", (0.025, -0.03, -0.03), (1.0, 0.84, 0.03), cuero, bisel=0.012)
    caja(col, "Hojas", (0.01, -0.015, -0.006), (0.95, 0.79, 0.03), papel("Hojas", (0.88, 0.87, 0.82)))
    caja(col, "Tapa", (0, 0, 0.012), (0.96, 0.8, 0.012), tapa, bisel=0.006)
    capas = helicoptero_capas(color, fondo) if tipo == "helicoptero" else auto_capas(tipo, color, fondo)
    foto(col, "Foto", capas, (0.0, -0.025, 0.02), (0, 0, 0), ancho=0.88, alto=0.56,
         borde=(0.85, 0.85, 0.83))
    oro = dorado("Emblema")
    cilindro(col, "Emblema", (-0.3, 0.315, 0.022), 0.045, 0.01, oro, lados=48, bisel=0.003)
    texto(col, "Inicial", casa or marca[0], 0.05, (-0.3, 0.315, 0.0275), mate("Inicial", (0.1, 0.05, 0.0)), negrita=True)
    texto(col, "Marca", marca, 0.06, (0.02, 0.315, 0.019), mate("Marca", (0.9, 0.9, 0.88)), negrita=True)
    texto(col, "Modelo", modelo, 0.04, (-0.26, -0.35, 0.019), mate("Modelo", (0.75, 0.75, 0.74)), negrita=True,
          alinear="LEFT")
    llave(col, acento, (0.4, -0.42, 0.05), (0, 0, 35))


# ================================================================ repuestos y accesorios

def computadora(col, cuerpo, etiqueta_c, rotulo):
    """Computadora del motor: caja de aluminio con aletas, etiqueta, orejas de montaje y la ficha de cables."""
    caja(col, "Orejas", (0, 0, 0.01), (1.0, 0.4, 0.02), cuerpo, bisel=0.006)
    for x in (-0.45, 0.45):
        for y in (-0.12, 0.12):
            cilindro(col, "Agujero", (x, y, 0.021), 0.022, 0.004, mate("Agujero", (0.01, 0.01, 0.01)), lados=24)
    caja(col, "Cuerpo", (0, 0, 0.1), (0.78, 0.56, 0.16), cuerpo, bisel=0.025)
    for lado in (-1, 1):
        for k in range(9):
            caja(col, "Aleta", (-0.34 + k * 0.085, lado * 0.29, 0.1), (0.04, 0.03, 0.13), cuerpo, bisel=0.008)
    caja(col, "Etiqueta", (0, 0.0, 0.181), (0.62, 0.38, 0.004), brillante("Etiqueta", etiqueta_c, rug=0.3, cantos=0.0))
    texto(col, "Rotulo", rotulo, 0.13, (0, 0.0, 0.184), mate("Rotulo", (0.92, 0.92, 0.95)), negrita=True)
    for k in range(4):
        caja(col, "Raya", (-0.27 + k * 0.03, -0.15, 0.1835), (0.015, 0.05, 0.001), mate("Raya", (0.92, 0.92, 0.95)))
    negro = polimero("Ficha", (0.03, 0.03, 0.035), 0.0, 0.5)
    caja(col, "Ficha", (0.05, -0.32, 0.09), (0.46, 0.08, 0.1), negro, bisel=0.012)
    pin = metal("Pin", (0.75, 0.6, 0.25), 0.25)
    for f in range(2):
        for c in range(10):
            caja(col, "Pin", (-0.15 + c * 0.04, -0.362, 0.07 + f * 0.04), (0.014, 0.006, 0.014), pin)


def cremallera(col, reforzada=False):
    """Cremallera de dirección: tubo, caja del piñón, fuelles de goma y bieletas con rótulas."""
    acero = metal("Acero", (0.62, 0.63, 0.66), 0.28, gastado=(0.85, 0.85, 0.87))
    caja_m = brillante("Caja", (0.4, 0.03, 0.02), rug=0.4) if reforzada else \
        metal("Fundicion", (0.32, 0.32, 0.34), 0.45, gastado=(0.6, 0.6, 0.62))
    cilindro(col, "Tubo", (0, 0, 0.2), 0.07, 0.86, caja_m if reforzada else acero, eje="X", lados=32, bisel=0.01)
    cilindro(col, "Pinon", (-0.2, 0, 0.2), 0.13, 0.26, caja_m, eje="X", lados=32, bisel=0.02)
    eje = cilindro(col, "Entrada", (-0.22, -0.06, 0.38), 0.035, 0.28, acero, lados=24)
    eje.rotation_euler = (math.radians(-25), 0, 0)
    for x in (0.0, 0.32):
        cilindro(col, "Abrazadera", (x, 0, 0.2), 0.075, 0.06, caja_m, eje="X", lados=24, bisel=0.01)
        caja(col, "Soporte", (x, 0.0, 0.1), (0.06, 0.22, 0.04), caja_m, bisel=0.008)
    goma_m = goma("Fuelle")
    for lado in (-1, 1):
        prof = []
        for k in range(9):
            prof.append((0.095 if k % 2 else 0.065, k * 0.028))
        f = torno(col, "Fuelle", [(0.03, 0.0)] + prof + [(0.03, 0.24)], goma_m, lados=32)
        f.rotation_euler = (0, math.radians(90 * lado), 0)
        f.location = (lado * 0.43, 0, 0.2)
        cilindro(col, "Bieleta", (lado * 0.78, 0, 0.2), 0.022, 0.22, acero, eje="X", lados=16)
        torno(col, "Rotula", [(0.0, -0.05), (0.045, -0.03), (0.05, 0.0), (0.045, 0.03), (0.0, 0.05)], caja_m if
              reforzada else acero, lados=24).location = (lado * 0.92, 0, 0.2)
        cilindro(col, "Perno", (lado * 0.92, 0, 0.12), 0.018, 0.12, acero, lados=12)
    if reforzada:
        for x in (-0.2, 0.0, 0.32):
            caja(col, "Refuerzo", (x, 0.08, 0.2), (0.03, 0.03, 0.16), metal("Refuerzo", (0.15, 0.15, 0.16), 0.4))


def discos_de_carrera(col):
    """Disco de freno perforado con la mordaza de competición naranja."""
    acero = metal("Disco", (0.6, 0.6, 0.62), 0.38, gastado=(0.85, 0.85, 0.87), desgaste=0.4, parejo=True)
    disco = torno(col, "Disco", [(0.17, -0.04), (0.47, -0.04), (0.48, 0.0), (0.47, 0.04), (0.17, 0.04)], acero,
                  lados=96, tapas=False)
    disco.rotation_euler = (math.radians(90), 0, 0)
    disco.location = (0, 0, 0.5)
    campana = torno(col, "Campana", [(0.0, -0.06), (0.2, -0.06), (0.2, -0.02), (0.17, 0.04), (0.0, 0.04)],
                    metal("Campana", (0.25, 0.25, 0.27), 0.35), lados=64)
    campana.rotation_euler = (math.radians(90), 0, 0)
    campana.location = (0, 0.02, 0.5)
    agujero = mate("Agujero", (0.01, 0.01, 0.01))
    for anillo, r in enumerate((0.24, 0.32, 0.4)):
        for k in range(18):
            a = 2 * math.pi * k / 18 + anillo * 0.12
            cilindro(col, "Perforacion", (r * math.cos(a), -0.0405, 0.5 + r * math.sin(a)), 0.017, 0.004, agujero,
                     eje="Y", lados=16)
    for k in range(5):
        a = 2 * math.pi * k / 5
        cilindro(col, "Esparrago", (0.1 * math.cos(a), -0.06, 0.5 + 0.1 * math.sin(a)), 0.02, 0.06,
                 metal("Esparrago", (0.7, 0.62, 0.3), 0.25), eje="Y", lados=6)
    naranja = brillante("Mordaza", (0.85, 0.22, 0.01), rug=0.3)
    m = perfil(col, "Mordaza", arco(0, 0, 0.53, 95, 165, 14) + list(reversed(arco(0, 0, 0.33, 95, 165, 14))), 0.2,
               naranja, centro=-0.005, bisel=0.03)
    m.location = (0, 0, 0.5)
    t = texto(col, "Marca", "CARRERA", 0.06, (-0.27, -0.108, 0.88), mate("Marca", (0.95, 0.95, 0.92)), negrita=True)
    t.rotation_euler = (math.radians(90), math.radians(-40), 0)
    for a in (110, 150):
        cilindro(col, "Tornillo", (0.43 * math.cos(math.radians(a)), -0.11, 0.5 + 0.43 * math.sin(math.radians(a))),
                 0.025, 0.02, metal("Tornillo", (0.65, 0.65, 0.68)), eje="Y", lados=6)


def turbo(col, mejorado=False):
    """Turbo: caracol del compresor de aluminio con su boca de entrada, eje central y caracol de escape."""
    alu = metal("Aluminio", (0.75, 0.76, 0.79), 0.22, gastado=(0.92, 0.92, 0.94), desgaste=0.3, parejo=True)
    fundicion = metal("Fundicion", (0.2, 0.19, 0.19), 0.5, gastado=(0.45, 0.42, 0.4))
    acento = brillante("Acento", (0.05, 0.25, 0.75) if mejorado else (0.7, 0.03, 0.02), rug=0.3)
    # Caracol del compresor (toro gordo alrededor del eje X)
    perfil_caracol = [(0.22 + 0.16 * math.cos(a), 0.16 * math.sin(a)) for a in
                      [math.pi * 2 * k / 24 for k in range(25)]]
    c = torno(col, "Caracol", perfil_caracol, alu, lados=48, tapas=False)
    c.rotation_euler = (0, math.radians(-90), 0)
    c.location = (-0.15, 0, 0.42)
    torno(col, "Boca", [(0.12, 0.0), (0.17, 0.0), (0.2, 0.12), (0.19, 0.16), (0.15, 0.16), (0.12, 0.05)], alu,
          lados=48, tapas=False).rotation_euler = (0, math.radians(-90), 0)
    [o for o in col.objects if o.name.startswith("Boca")][-1].location = (-0.3, 0, 0.42)
    aro = torno(col, "Aro", [(0.15, -0.012), (0.2, -0.012), (0.2, 0.012), (0.15, 0.012), (0.15, -0.012)], acento,
                lados=48, tapas=False)
    aro.rotation_euler = (0, math.radians(90), 0)
    aro.location = (-0.46, 0, 0.42)
    cilindro(col, "Fondo", (-0.34, 0, 0.42), 0.13, 0.01, alu, eje="X", lados=48)
    for k in range(10):  # álabes del compresor
        a = 2 * math.pi * k / 10
        b = caja(col, "Alabe", (-0.37, 0.06 * math.cos(a), 0.42 + 0.06 * math.sin(a)), (0.05, 0.12, 0.01), alu,
                 giro=(math.degrees(a) + 20, 0, 0))
    cilindro(col, "Tuerca", (-0.4, 0, 0.42), 0.025, 0.04, alu, eje="X", lados=6)
    # Salida del compresor, tangente arriba
    cilindro(col, "Salida", (-0.12, -0.25, 0.53), 0.09, 0.3, alu, eje="Y", lados=32, bisel=0.01)
    cilindro(col, "Tapon", (-0.12, -0.41, 0.53), 0.095, 0.04, acento, eje="Y", lados=32, bisel=0.008)
    # Centro y caracol de escape
    cilindro(col, "Centro", (0.08, 0, 0.42), 0.12, 0.18, metal("Centro", (0.4, 0.4, 0.42), 0.35), eje="X", lados=32,
             bisel=0.02)
    c2 = torno(col, "Escape", [(0.18 + 0.13 * math.cos(a), 0.13 * math.sin(a)) for a in
                                [math.pi * 2 * k / 24 for k in range(25)]], fundicion, lados=48, tapas=False)
    c2.rotation_euler = (0, math.radians(90), 0)
    c2.location = (0.3, 0, 0.42)
    caja(col, "Brida", (0.3, 0, 0.15), (0.26, 0.26, 0.04), fundicion, bisel=0.01)
    if mejorado:  # válvula de descarga
        cilindro(col, "Actuador", (0.0, -0.28, 0.28), 0.08, 0.1, acento, eje="Y", lados=32, bisel=0.015)
        cilindro(col, "Varilla", (0.15, -0.22, 0.28), 0.012, 0.3, alu, eje="X", lados=12)


def intercooler(col, mejorado=False):
    """Intercooler: panel de aletas con tanques a los costados, bocas con tapas de color y la marca."""
    alu = metal("Aluminio", (0.72, 0.73, 0.76), 0.3, gastado=(0.9, 0.9, 0.92), parejo=True)
    nucleo = mate("Nucleo", (0.02, 0.02, 0.022) if not mejorado else (0.04, 0.05, 0.08), 0.6)
    caja(col, "Nucleo", (0, 0, 0), (0.86, 0.6, 0.08), nucleo)
    a = caja(col, "Aleta", (0, -0.28, 0.042), (0.84, 0.012, 0.004), alu)
    fila(a, 24, (0, 0.024, 0))
    for x in (-0.48, 0.48):
        caja(col, "Tanque", (x, 0, 0.0), (0.12, 0.66, 0.11), alu, bisel=0.03)
    tapa = brillante("Tapa", (0.05, 0.25, 0.75) if mejorado else (0.7, 0.03, 0.02), rug=0.3)
    for x, y in ((-0.48, 0.2), (0.48, -0.2)):
        lado = 1 if x > 0 else -1
        cilindro(col, "Boca", (x + lado * 0.1, y, 0.0), 0.045, 0.14, alu, eje="X", lados=32)
        cilindro(col, "TapaBoca", (x + lado * 0.18, y, 0.0), 0.05, 0.04, tapa, eje="X", lados=32, bisel=0.008)
    caja(col, "Chapa", (0, 0.27, 0.05), (0.3, 0.05, 0.004), alu)
    texto(col, "Marca", "RÍO", 0.08, (-0.2, 0.0, 0.046), mate("Marca", (0.9, 0.9, 0.92)), negrita=True)
    if mejorado:
        caja(col, "Franja", (0.18, 0.0, 0.046), (0.3, 0.03, 0.002), tapa)


def _bolso(col, nombre, lugar, largo, alto, giro):
    """Bolso de lona tipo bolsón: cuerpo redondeado, cierre arriba, manijas y correas."""
    lona = tela("Lona" + nombre, (0.035, 0.037, 0.04), escala=120.0, rug=0.85, pliegues=0.3)
    correa = cinta("Correa", (0.02, 0.02, 0.022))
    partes = [caja(col, nombre, (0, 0, 0), (largo, alto * 1.1, alto), lona, bisel=alto * 0.3, segmentos=5)]
    partes.append(caja(col, "Cierre", (0, 0, alto / 2 + 0.002), (largo * 0.8, 0.025, 0.01),
                       metal("Cierre", (0.6, 0.6, 0.62), 0.3)))
    partes.append(caja(col, "Tirador", (largo * 0.38, -0.02, alto / 2 + 0.01), (0.03, 0.05, 0.01),
                       metal("Tirador", (0.6, 0.6, 0.62), 0.3)))
    for s in (-1, 1):
        partes.append(caja(col, "Correa", (s * largo * 0.22, 0, 0), (0.06, alto * 1.13, alto * 1.02), correa,
                           bisel=alto * 0.3, segmentos=4))
    partes.append(curva(col, "Manija", [(-largo * 0.22, -0.06, alto / 2), (-largo * 0.12, -0.08, alto / 2 + 0.12),
                                        (largo * 0.12, -0.08, alto / 2 + 0.12), (largo * 0.22, -0.06, alto / 2)],
                        correa, radio=0.016, orden=4))
    partes.append(caja(col, "Bolsillo", (largo / 2 + 0.01, 0, -0.02), (0.04, alto * 0.6, alto * 0.5), lona,
                       bisel=0.03))
    return grupo(col, nombre + "G", partes, lugar, giro)


def bolsas(col, n=1):
    if n == 1:
        _bolso(col, "BolsoA", (0, 0, 0.17), 0.85, 0.34, (0, 0, 0))
        _bolso(col, "BolsoB", (0.02, 0.05, 0.5), 0.72, 0.3, (0, 0, 14))
    elif n == 2:
        _bolso(col, "BolsoA", (0, 0, 0.19), 0.95, 0.38, (0, 0, 0))
        _bolso(col, "BolsoB", (-0.05, 0.03, 0.55), 0.8, 0.33, (0, 0, -10))
        _bolso(col, "BolsoC", (0.05, 0.05, 0.86), 0.62, 0.28, (0, 0, 12))
    else:
        _bolso(col, "BolsoA", (0, 0, 0.22), 1.1, 0.44, (0, 0, 0))
        _bolso(col, "BolsoB", (-0.05, 0.03, 0.62), 0.95, 0.38, (0, 0, -8))
        _bolso(col, "BolsoC", (0.08, 0.05, 0.97), 0.75, 0.32, (0, 0, 12))
    # Cinchas que atan el montón
    alto = {1: 0.68, 2: 1.03, 3: 1.18}[n]
    for x in (-0.22, 0.22):
        caja(col, "Cincha", (x, 0, alto / 2), (0.05, 0.5, alto), cinta("Cincha", (0.16, 0.17, 0.12)), bisel=0.02)


def portaequipaje(col, reforzado=False):
    """Portaequipaje de techo: canasto de caños negros con piso de rejilla y patas de montaje."""
    negro = metal("Negro", (0.03, 0.03, 0.033), 0.45, gastado=(0.2, 0.2, 0.22), desgaste=0.3)
    radio = 0.028 if reforzado else 0.022
    def marco(z, mx, my):
        pts = [(-mx, -my, z), (mx, -my, z), (mx, my, z), (-mx, my, z)]
        for a, b in zip(pts, pts[1:] + pts[:1]):
            d = Vector(b) - Vector(a)
            c = cilindro(col, "Cano", tuple((Vector(a) + Vector(b)) / 2), radio, d.length + radio * 2, negro, lados=16)
            c.rotation_euler = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_euler()
    marco(0.08, 0.5, 0.36)
    marco(0.2, 0.46, 0.32)
    for x in (-0.46, -0.15, 0.15, 0.46):
        for y in (-0.32, 0.32):
            cilindro(col, "Poste", (x, y, 0.14), radio * 0.8, 0.13, negro, lados=12)
    for k in range(12):  # piso de rejilla
        caja(col, "Varilla", (-0.44 + k * 0.08, 0, 0.08), (0.016, 0.7, 0.016), negro)
    for y in (-0.18, 0.0, 0.18):
        caja(col, "Travesano", (0, y, 0.09), (0.98, 0.02, 0.02), negro)
    for x in (-0.3, 0.3):
        for y in (-0.36, 0.36):
            caja(col, "Pata", (x, y, 0.02), (0.08, 0.06, 0.08), polimero("Pata", (0.03, 0.03, 0.03), 0.0, 0.5),
                 bisel=0.012)
    if reforzado:
        caja(col, "Deflector", (-0.55, 0, 0.17), (0.04, 0.74, 0.18), negro, bisel=0.012, giro=(0, -30, 0))
        caja(col, "Barra", (-0.38, 0, 0.27), (0.06, 0.6, 0.05), negro, bisel=0.01)
        for k in range(5):
            caja(col, "Faro", (-0.415, -0.22 + k * 0.11, 0.27), (0.004, 0.08, 0.03),
                 pantalla("Faro", (1, 1, 0.9), (1, 1, 0.9), 3.0))


def radio_policial(col):
    """Equipo de radio policial para el auto: frente con visor y perillas, soporte y micrófono con cable."""
    negro = polimero("Cuerpo", (0.03, 0.03, 0.035), 500.0, 0.55)
    liso = brillante("Frente", (0.05, 0.05, 0.055), rug=0.35)
    caja(col, "Cuerpo", (0, 0.05, 0.14), (0.8, 0.55, 0.22), negro, bisel=0.025)
    for k in range(9):
        caja(col, "Aleta", (-0.32 + k * 0.08, 0.34, 0.14), (0.03, 0.08, 0.2), negro, bisel=0.006)
    caja(col, "Frente", (0, -0.235, 0.14), (0.84, 0.03, 0.26), liso, bisel=0.015)
    caja(col, "Visor", (-0.05, -0.252, 0.17), (0.3, 0.004, 0.09), pantalla("Visor", (0.3, 0.75, 1.0), (0.1, 0.3, 0.6), 1.2))
    t = texto(col, "Canal", "CH 12", 0.05, (-0.05, -0.256, 0.17), mate("Digito", (0.01, 0.05, 0.12)), negrita=True)
    t.rotation_euler = (math.radians(90), 0, 0)
    gris = brillante("Tecla", (0.4, 0.4, 0.42), rug=0.4)
    for k in range(4):
        caja(col, "Tecla", (-0.16 + k * 0.075, -0.255, 0.075), (0.055, 0.015, 0.035), gris, bisel=0.008)
    for x in (-0.32, 0.27):
        cilindro(col, "Perilla", (x, -0.27, 0.14), 0.055, 0.05, negro, eje="Y", lados=32, bisel=0.01)
        caja(col, "Marca", (x, -0.296, 0.17), (0.008, 0.004, 0.03), mate("Blanco", (0.9, 0.9, 0.9)))
    caja(col, "Led", (0.16, -0.253, 0.22), (0.025, 0.004, 0.015), pantalla("Led", (1, 0.1, 0.05), (1, 0.1, 0.05), 4))
    acero = metal("Soporte", (0.55, 0.55, 0.58), 0.3)
    caja(col, "Soporte", (0, 0.05, 0.015), (0.95, 0.5, 0.02), acero, bisel=0.006)
    for x in (-0.46, 0.46):
        caja(col, "Ala", (x, 0.05, 0.1), (0.02, 0.4, 0.18), acero, bisel=0.006)
    # Micrófono de mano con cable enrulado
    mic = caja(col, "Microfono", (0.62, -0.35, 0.06), (0.2, 0.28, 0.08), negro, bisel=0.035, segmentos=4)
    mic.rotation_euler = (0, 0, math.radians(-20))
    caja(col, "Rejilla", (0.6, -0.42, 0.102), (0.12, 0.1, 0.004), mate("Rejilla", (0.01, 0.01, 0.01)),
         giro=(0, 0, -20))
    caja(col, "PTT", (0.51, -0.32, 0.06), (0.02, 0.1, 0.04), gris, giro=(0, 0, -20), bisel=0.006)
    puntos = []
    for k in range(60):
        t_ = k / 59
        x = 0.42 + (0.6 - 0.42) * t_
        y = 0.0 + (-0.22 - 0.0) * t_
        z = 0.12 - 0.06 * t_
        a = k * 1.1
        puntos.append((x + 0.025 * math.cos(a), y, z + 0.025 * math.sin(a)))
    curva(col, "Cable", puntos, negro, radio=0.008, orden=3)


# id: (función, giro, azimut y elevación)
_FOLLETO = ((0, 0, -14), 0, 58)
OBJETOS = {
    "furgon_condor": (lambda c: folleto(c, "furgon", (0.72, 0.72, 0.68), "CÓNDOR", "FURGÓN UTILITARIO",
                                        (0.6, 0.6, 0.6)),) + _FOLLETO,
    # A2: sedán chico de cuatro puertas, casi igual al de alquiler (abre la línea rápida)
    "sedan_tero": (lambda c: folleto(c, "sedan_chico", (0.55, 0.04, 0.03), "TERO", "SEDÁN 1.4 · 4 PUERTAS",
                                     (0.6, 0.06, 0.03)),) + _FOLLETO,
    "sedan_nandu": (lambda c: folleto(c, "sedan", (0.35, 0.36, 0.38), "ÑANDÚ", "SEDÁN 2.0", (0.6, 0.6, 0.62)),)
    + _FOLLETO,
    # A3: camioneta SUV grande de carga rápida, de la casa del furgón
    "camioneta_carpincho": (lambda c: folleto(c, "suv", (0.1, 0.25, 0.08), "CARPINCHO", "CÓNDOR · SUV 7 ASIENTOS",
                                              (0.05, 0.35, 0.1), (0.65, 0.42, 0.25), casa="C"),) + _FOLLETO,
    # A4: pick-up deportiva de cabina simple, dos asientos, de la casa del furgón
    "pickup_yaguarete": (lambda c: folleto(c, "pickup_simple", (0.8, 0.32, 0.04), "YAGUARETÉ",
                                           "CÓNDOR · PICK-UP CABINA SIMPLE", (0.8, 0.35, 0.05), (0.3, 0.42, 0.55),
                                           casa="C"),) + _FOLLETO,
    # A5: rural (familiar) grande, de la casa del sedán Ñandú
    "rural_benteveo": (lambda c: folleto(c, "rural", (0.85, 0.6, 0.02), "BENTEVEO", "ÑANDÚ · RURAL 3.0",
                                         (0.85, 0.6, 0.02), casa="Ñ"),) + _FOLLETO,
    "deportivo_surubi": (lambda c: folleto(c, "deportivo", (0.2, 0.55, 0.85), "SURUBÍ", "DEPORTIVO V8",
                                           (0.2, 0.55, 0.85), (0.75, 0.35, 0.2)),) + _FOLLETO,
    # A1: el Dorado es un helicóptero chico (se guarda en el helipuerto de la base)
    "helicoptero_dorado": (lambda c: folleto(c, "helicoptero", (0.62, 0.38, 0.03), "DORADO", "HELICÓPTERO LIVIANO",
                                             (0.75, 0.55, 0.15)),) + _FOLLETO,
    "computadora_del_motor": (lambda c: computadora(c, metal("Cuerpo", (0.7, 0.71, 0.74), 0.3, parejo=True),
                                                    (0.05, 0.2, 0.65), "MX-40"), (0, 0, -22), 0, 42),
    "computadora_del_motor_mejorada": (lambda c: computadora(c, metal("Cuerpo", (0.7, 0.71, 0.74), 0.3, parejo=True),
                                                             (0.25, 0.05, 0.5), "MX-60"), (0, 0, -22), 0, 42),
    "computadora_del_motor_de_alto_rendimiento": (lambda c: computadora(c, metal("Cuerpo", (0.08, 0.08, 0.09), 0.35,
                                                                                 gastado=(0.4, 0.4, 0.42)),
                                                                        (0.7, 0.45, 0.02), "MX-90"), (0, 0, -22), 0, 42),
    "cremallera_de_direccion": (cremallera, (0, 0, -35), 0, 30),
    "cremallera_reforzada": (lambda c: cremallera(c, True), (0, 0, -35), 0, 30),
    "discos_de_carrera": (discos_de_carrera, (0, 0, -18), 10, 14),
    "kit_turbo": (turbo, (0, 0, 55), 8, 20),
    "kit_turbo_mejorado": (lambda c: turbo(c, True), (0, 0, 55), 8, 20),
    "intercooler": (intercooler, (0, 0, -22), 0, 48),
    "intercooler_mejorado": (lambda c: intercooler(c, True), (0, 0, -22), 0, 48),
    "bolsas_para_el_baul": (lambda c: bolsas(c, 1), (0, 0, -25), 8, 20),
    "bolsas_para_el_baul_grandes": (lambda c: bolsas(c, 2), (0, 0, -25), 8, 20),
    "bolsas_para_el_baul_enormes": (lambda c: bolsas(c, 3), (0, 0, -25), 8, 20),
    "portaequipaje": (portaequipaje, (0, 0, -25), 0, 36),
    "portaequipaje_reforzado": (lambda c: portaequipaje(c, True), (0, 0, -25), 0, 36),
    "radio_policial_para_el_auto": (radio_policial, (0, 0, -22), 8, 32),
}
