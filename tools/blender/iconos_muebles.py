# Íconos de muebles (rama Muebles de los Envíos de Cacho). Los muebles llegan en una caja de cartón con el dibujo
# del mueble impreso, la franja de color y la letra del tamaño (S, M, L); las máquinas y herramientas son objetos.
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401

W = 0.045  # ancho de los trazos de los dibujos


def mesa(arriba=0.5, w=W):
    """Mesa de trabajo de frente: tapa, patas y estante abajo."""
    return [("F", 0.06, arriba, 0.94, arriba + 0.06), ("l", 0.14, arriba, 0.14, 0.06, w), ("l", 0.86, arriba, 0.86, 0.06, w),
            ("l", 0.14, 0.2, 0.86, 0.2, w)]


RACK = [("l", 0.22, 0.06, 0.22, 0.94, W), ("l", 0.78, 0.06, 0.78, 0.94, W)] + \
       [("F", 0.17, v, 0.83, v + 0.05) for v in (0.12, 0.38, 0.64, 0.88)]
MESITA = [("R", 0.2, 0.06, 0.8, 0.94, W)] + \
         [t for k in range(3) for t in (("R", 0.28, 0.13 + k * 0.27, 0.72, 0.33 + k * 0.27, W * 0.8),
                                        ("l", 0.43, 0.23 + k * 0.27, 0.57, 0.23 + k * 0.27, W))]
GABINETE = [("R", 0.14, 0.05, 0.86, 0.95, W)] + \
           [("R", 0.2 + c * 0.21, 0.11 + f * 0.21, 0.38 + c * 0.21, 0.29 + f * 0.21, W * 0.6)
            for c in range(3) for f in range(4)] + \
           [("C", 0.34 + c * 0.21, 0.2 + f * 0.21, 0.018) for c in range(3) for f in range(4)]
CAJA_FUERTE = [("R", 0.12, 0.1, 0.88, 0.92, W), ("R", 0.2, 0.18, 0.8, 0.84, W * 0.8), ("c", 0.5, 0.51, 0.15, W),
               ("C", 0.5, 0.51, 0.04), ("l", 0.5, 0.66, 0.5, 0.72, W * 0.6), ("l", 0.35, 0.51, 0.29, 0.51, W * 0.6),
               ("l", 0.7, 0.3, 0.7, 0.42, W), ("F", 0.16, 0.02, 0.28, 0.1), ("F", 0.72, 0.02, 0.84, 0.1)]
BOTIQUIN = [("R", 0.14, 0.14, 0.86, 0.86, W), ("F", 0.41, 0.24, 0.59, 0.76), ("F", 0.24, 0.41, 0.76, 0.59)]
BANCO = mesa(0.46) + [("R", 0.55, 0.3, 0.84, 0.44, W * 0.8), ("l", 0.66, 0.37, 0.73, 0.37, W),
                      ("c", 0.33, 0.7, 0.14, W), ("C", 0.33, 0.7, 0.035)] + \
        [("l", 0.33 + 0.14 * math.cos(math.radians(a)), 0.7 + 0.14 * math.sin(math.radians(a)),
          0.33 + 0.18 * math.cos(math.radians(a + 12)), 0.7 + 0.18 * math.sin(math.radians(a + 12)), W * 0.6)
         for a in range(0, 360, 30)] + \
        [("F", 0.62, 0.52, 0.84, 0.62), ("l", 0.73, 0.62, 0.73, 0.76, W), ("l", 0.64, 0.76, 0.82, 0.76, W)]
COLECCIONES = mesa(0.46) + [("R", 0.1, 0.56, 0.9, 0.92, W), ("l", 0.37, 0.56, 0.37, 0.92, W * 0.6),
                            ("l", 0.63, 0.56, 0.63, 0.92, W * 0.6), ("C", 0.235, 0.7, 0.05),
                            ("e", 0.5, 0.72, 0.06, 0.09, 0), ("F", 0.69, 0.63, 0.83, 0.79)]
CONTRABANDO = mesa(0.46) + [("l", 0.3, 0.52, 0.3, 0.84, W), ("l", 0.12, 0.84, 0.48, 0.84, W),
                            ("p", arco(0.14, 0.72, 0.08, 180, 360, 10), W * 0.8),
                            ("p", arco(0.46, 0.72, 0.08, 180, 360, 10), W * 0.8),
                            ("l", 0.14, 0.84, 0.07, 0.72, W * 0.5), ("l", 0.14, 0.84, 0.21, 0.72, W * 0.5),
                            ("l", 0.46, 0.84, 0.39, 0.72, W * 0.5), ("l", 0.46, 0.84, 0.53, 0.72, W * 0.5),
                            ("F", 0.22, 0.52, 0.38, 0.56),
                            ("R", 0.58, 0.52, 0.9, 0.68, W), ("R", 0.62, 0.68, 0.86, 0.82, W),
                            ("l", 0.74, 0.52, 0.74, 0.68, W * 0.5)]

# ================================================================ objetos sueltos

def _lado(col, nombre, puntos, ancho, mat, bisel=0.03):
    """Perfil de costado (y, z) extruido a lo ancho (X): para cuerpos vistos de frente."""
    ob = perfil(col, nombre, puntos, ancho, mat, bisel=bisel, segmentos=4)
    for v in ob.data.vertices:
        v.co = Vector((v.co.y, v.co.x, v.co.z))
    ob.data.flip_normals()
    return ob


def _fajo(col, centro, medidas, giro=(0, 0, 0), color=(0.3, 0.1, 0.36)):
    b = caja(col, "Billetes", centro, medidas, billete("Billete", color, tuple(min(1, c * 1.8 + 0.1) for c in color)),
             bisel=0.004, giro=giro)
    return b


def contadora(col, cuerpo, panel, pantalla_c=(0.35, 0.8, 0.25)):
    """Contadora de billetes: tolva inclinada arriba con billetes, boca abajo con el fajo contado y visor."""
    _lado(col, "Cuerpo", [(-0.42, 0.0), (0.4, 0.0), (0.4, 0.46), (0.26, 0.62), (0.02, 0.62), (-0.12, 0.46),
                          (-0.42, 0.41)], 0.86, cuerpo, bisel=0.05)
    hueco = caja(col, "Boca", (0, -0.42, 0.2), (0.62, 0.24, 0.2), panel)
    hueco.hide_render = True
    caja(col, "Fondo", (0, -0.3, 0.2), (0.64, 0.02, 0.22), panel)
    caja(col, "Piso", (0, -0.4, 0.09), (0.66, 0.22, 0.02), panel, bisel=0.008)
    caja(col, "Techo", (0, -0.4, 0.31), (0.66, 0.24, 0.02), panel, bisel=0.008)
    for x in (-0.34, 0.34):
        caja(col, "Mejilla", (x, -0.4, 0.2), (0.04, 0.24, 0.24), cuerpo, bisel=0.012)
    _fajo(col, (0, -0.39, 0.125), (0.56, 0.18, 0.05))
    # Tolva con los billetes por contar
    caja(col, "Tolva", (0, 0.13, 0.6), (0.66, 0.3, 0.02), panel, bisel=0.006, giro=(-28, 0, 0))
    for x in (-0.33, 0.33):
        caja(col, "Guia", (x, 0.14, 0.66), (0.03, 0.3, 0.14), panel, bisel=0.01, giro=(-28, 0, 0))
    _fajo(col, (0, 0.12, 0.65), (0.56, 0.26, 0.07), giro=(-28, 0, 0))
    # Visor con la cuenta y botones
    caja(col, "Panel", (0, -0.27, 0.44), (0.62, 0.22, 0.02), panel, bisel=0.008, giro=(9.5, 0, 0))
    caja(col, "Visor", (-0.12, -0.27, 0.452), (0.3, 0.12, 0.004), pantalla("Visor", pantalla_c,
                                                                       tuple(c * 0.6 for c in pantalla_c), 0.9),
         giro=(9.5, 0, 0))
    t = texto(col, "Cuenta", "1000", 0.07, (-0.12, -0.27, 0.456), mate("Digitos", (0.02, 0.05, 0.02)), negrita=True)
    t.rotation_euler = (math.radians(9.5), 0, 0)
    for k, c in enumerate(((0.6, 0.6, 0.6), (0.6, 0.6, 0.6), (0.6, 0.06, 0.03))):
        cilindro(col, "Boton", (0.1 + k * 0.07, -0.27, 0.458), 0.022, 0.014, brillante(f"Boton{k}", c), lados=24)
    for sx in (-0.34, 0.34):
        for sy in (-0.34, 0.32):
            cilindro(col, "Pata", (sx, sy, -0.01), 0.04, 0.03, goma("Pata"), lados=16)


def etiquetadora(col, industrial=False):
    """Impresora de etiquetas: cuerpo gris, tapa, etiqueta amarilla que sale por adelante, teclado y visor."""
    gris = brillante("Cuerpo", (0.07, 0.07, 0.075), rug=0.35)
    claro = brillante("Tapa", (0.2, 0.2, 0.21), rug=0.3)
    alto = 0.55 if industrial else 0.42
    caja(col, "Cuerpo", (0, 0, alto / 2), (0.86, 0.6, alto), gris, bisel=0.04, segmentos=4)
    caja(col, "Tapa", (-0.1, 0.02, alto + 0.03), (0.62, 0.52, 0.06), claro, bisel=0.025, segmentos=4)
    caja(col, "Ranura", (-0.1, -0.301, alto - 0.12), (0.5, 0.004, 0.035), mate("Ranura", (0.005, 0.005, 0.005)))
    etiqueta = papel("Etiqueta", (0.85, 0.62, 0.08))
    curva(col, "Etiqueta", [(-0.28, alto - 0.12), (-0.42, alto - 0.1), (-0.52, alto - 0.18), (-0.54, alto - 0.32),
                            (-0.5, alto - 0.38)], etiqueta, ancho=0.3, grosor=0.006, ejes=("Y", "Z", -0.1))
    caja(col, "Texto", (-0.1, -0.43, alto - 0.1), (0.2, 0.004, 0.012), mate("Impreso", (0.03, 0.03, 0.03)),
         giro=(-12, 0, 0))
    caja(col, "Bandeja", (-0.1, -0.36, 0.06), (0.5, 0.14, 0.02), claro, bisel=0.006)
    # Teclado y visor a la derecha del frente
    caja(col, "Visor", (0.31, -0.303, alto - 0.1), (0.16, 0.004, 0.09 if not industrial else 0.14),
         pantalla("Visor", (0.3, 0.55, 0.85) if industrial else (0.55, 0.7, 0.3), (0.05, 0.15, 0.3), 0.8))
    tecla = brillante("Tecla", (0.55, 0.55, 0.56), rug=0.4)
    for f in range(4):
        for c in range(3):
            caja(col, "Tecla", (0.26 + c * 0.05, -0.305, alto - 0.22 - (0.04 if industrial else 0) - f * 0.045),
                 (0.035, 0.012, 0.03), tecla, bisel=0.006)
    caja(col, "Led", (0.37, -0.303, 0.06), (0.025, 0.004, 0.012), pantalla("Led", (0.1, 1, 0.2), (0.1, 1, 0.2), 4.0))
    if industrial:  # rollo de etiquetas atrás
        rollo = cilindro(col, "Rollo", (-0.1, 0.22, alto + 0.17), 0.13, 0.42, papel("Rollo", (0.88, 0.86, 0.8)),
                         eje="X", lados=48)
        cilindro(col, "Eje", (-0.1, 0.22, alto + 0.17), 0.045, 0.46, gris, eje="X", lados=24)
        for x in (-0.33, 0.13):
            caja(col, "Soporte", (x, 0.22, alto + 0.1), (0.03, 0.1, 0.2), claro, bisel=0.01)


def herramientas_de_cerrajero(col):
    """Valija de chapa azul de cerrajero: tapa con borde de aluminio, cierres y manija."""
    azul = brillante("Azul", (0.03, 0.12, 0.38), rug=0.35, cantos=0.25)
    alu = metal("Aluminio", (0.62, 0.63, 0.66), 0.25, gastado=(0.85, 0.85, 0.88), desgaste=0.4)
    caja(col, "Cuerpo", (0, 0, 0.2), (0.9, 0.5, 0.4), azul, bisel=0.03, segmentos=4)
    caja(col, "Tapa", (0, 0, 0.48), (0.9, 0.5, 0.16), azul, bisel=0.03, segmentos=4)
    caja(col, "Borde", (0, 0, 0.405), (0.92, 0.52, 0.04), alu, bisel=0.012)
    caja(col, "Base", (0, 0, 0.015), (0.92, 0.52, 0.03), alu, bisel=0.01)
    for x in (-0.3, 0.3):
        caja(col, "Cierre", (x, -0.262, 0.4), (0.09, 0.03, 0.13), alu, bisel=0.012)
        cilindro(col, "Remache", (x, -0.28, 0.43), 0.014, 0.01, alu, eje="Y", lados=16)
    negro = goma("Manija")
    for x in (-0.18, 0.18):
        caja(col, "Anclaje", (x, 0, 0.58), (0.07, 0.1, 0.04), alu, bisel=0.01)
    curva(col, "Manija", [(-0.18, 0.0, 0.6), (-0.15, 0.0, 0.7), (0.15, 0.0, 0.7), (0.18, 0.0, 0.6)], negro,
          radio=0.03, orden=4)
    caja(col, "Etiqueta", (0, -0.252, 0.22), (0.26, 0.004, 0.1), papel("Etiqueta", (0.85, 0.84, 0.78)))


def caja_de_herramientas(col, grande=False):
    """Caja de herramientas de plástico: base negra, tapa amarilla con organizadores transparentes y manija."""
    ancho = 1.1 if grande else 0.9
    negro = polimero("Negro", (0.03, 0.03, 0.033), 0.0, 0.45)
    amarillo = brillante("Amarillo", (0.75, 0.48, 0.0), rug=0.32)
    caja(col, "Base", (0, 0, 0.2), (ancho, 0.5, 0.4), negro, bisel=0.04, segmentos=4)
    caja(col, "Tapa", (0, 0, 0.47), (ancho + 0.02, 0.52, 0.14), amarillo, bisel=0.04, segmentos=4)
    for x in (-ancho * 0.25, ancho * 0.25):
        caja(col, "Organizador", (x, 0, 0.545), (ancho * 0.36, 0.36, 0.04),
             brillante("Gris", (0.25, 0.26, 0.27), rug=0.2), bisel=0.012)
        for k in range(3):
            caja(col, "Division", (x - ancho * 0.12 + k * ancho * 0.12, 0, 0.568), (0.008, 0.34, 0.008),
                 brillante("Gris2", (0.4, 0.4, 0.42)))
    for x in (-ancho * 0.36, ancho * 0.36):
        caja(col, "Cierre", (x, -0.27, 0.38), (0.12, 0.04, 0.16), amarillo, bisel=0.015)
    caja(col, "Frente", (0, -0.252, 0.22), (ancho * 0.4, 0.008, 0.1), brillante("Placa", (0.12, 0.12, 0.13)),
         bisel=0.004)
    texto(col, "Marca", "TALLER", 0.05, (0, -0.258, 0.22), mate("Marca", (0.75, 0.48, 0.0)),
          negrita=True).rotation_euler = (math.radians(90), 0, 0)
    for x in (-ancho * 0.42, ancho * 0.42):
        caja(col, "Pilar", (x, 0, 0.62), (0.08, 0.14, 0.18), negro, bisel=0.02)
    cilindro(col, "Manija", (0, 0, 0.7), 0.045, ancho * 0.84, negro, eje="X", lados=24, bisel=0.01)
    cilindro(col, "Barra", (0, 0, 0.7), 0.03, ancho * 0.86, metal("Barra", (0.6, 0.6, 0.62), 0.25), eje="X")
    if grande:
        for k in range(2):
            caja(col, "Cajon", (0, -0.252, 0.08 + k * 0.0), (ancho * 0.8, 0.01, 0.006), negro)


def morsa(col):
    """Morsa de banco de fundición azul: base giratoria, mordazas, tornillo con manija y yunque."""
    azul = brillante("Fundicion", (0.05, 0.17, 0.45), rug=0.45, cantos=0.3)
    acero = metal("Acero", (0.6, 0.6, 0.62), 0.25, gastado=(0.85, 0.85, 0.87))
    cilindro(col, "Base", (0.1, 0, 0.03), 0.3, 0.06, azul, lados=48, bisel=0.012)
    cilindro(col, "Giro", (0.1, 0, 0.09), 0.22, 0.06, azul, lados=48, bisel=0.012)
    perfil(col, "Fija", [(0.0, 0.1), (0.42, 0.1), (0.42, 0.3), (0.32, 0.5), (0.02, 0.5), (0.0, 0.32)], 0.32, azul,
           bisel=0.03, segmentos=3)
    caja(col, "Yunque", (0.24, 0.0, 0.53), (0.3, 0.26, 0.06), azul, bisel=0.012)
    caja(col, "Guia", (-0.17, 0, 0.18), (0.4, 0.16, 0.12), azul, bisel=0.02)
    perfil(col, "Movil", [(-0.38, 0.12), (-0.06, 0.12), (-0.06, 0.5), (-0.3, 0.5), (-0.38, 0.38)], 0.32, azul,
           bisel=0.03, segmentos=3)
    for x in (-0.07, 0.012):
        m = caja(col, "Mordaza", (x, 0, 0.44), (0.03, 0.34, 0.12), acero, bisel=0.004)
    cilindro(col, "Tornillo", (-0.52, 0, 0.3), 0.03, 0.3, acero, eje="X", lados=24)
    cilindro(col, "Cabeza", (-0.66, 0, 0.3), 0.055, 0.08, acero, eje="X", lados=24, bisel=0.01)
    cilindro(col, "Manivela", (-0.68, -0.08, 0.3), 0.02, 0.5, acero, eje="Y", lados=16)
    for y in (-0.33, 0.17):
        torno(col, "Bola", [(0.0, -0.035), (0.035, 0.0), (0.0, 0.035)], acero, lados=24).location = (-0.68, y, 0.3)
    for x in (-0.08, 0.28):
        cilindro(col, "Perno", (x + 0.1, -0.2, 0.06), 0.025, 0.03, acero, lados=6)


def sierra(col):
    """Sierra circular de mano: disco dentado a la vista, protector, motor rojo y negro, manija y base."""
    acero = metal("Disco", (0.75, 0.75, 0.78), 0.48, gastado=(0.9, 0.9, 0.92), desgaste=0.3, parejo=True)
    dientes = []
    n = 40
    for k in range(n):
        a = 2 * math.pi * k / n
        dientes += [(0.45 * math.cos(a), 0.45 * math.sin(a)), (0.4 * math.cos(a + 0.12), 0.4 * math.sin(a + 0.12))]
    disco = perfil(col, "Disco", dientes, 0.012, acero, centro=-0.02)
    for k in range(4):  # ranuras de dilatación
        a = math.pi / 2 * k + 0.4
        cortar(disco, caja(col, "Ranura", (0.3 * math.cos(a), -0.02, 0.3 * math.sin(a)), (0.1, 0.05, 0.012), acero,
                           giro=(0, -math.degrees(a), 0)))
    cilindro(col, "Brida", (0, -0.035, 0), 0.1, 0.02, metal("Brida", (0.3, 0.3, 0.32)), eje="Y", lados=48, bisel=0.004)
    cilindro(col, "Tuerca", (0, -0.05, 0), 0.04, 0.025, metal("Tuerca", (0.5, 0.5, 0.52)), eje="Y", lados=6)
    gris = brillante("Protector", (0.32, 0.33, 0.35), rug=0.4)
    perfil(col, "Protector", arco(0, 0, 0.5, -15, 195, 24), 0.12, gris, centro=0.05, bisel=0.02)
    rojo = brillante("Rojo", (0.45, 0.03, 0.02), rug=0.35)
    negro = polimero("Negro", (0.03, 0.03, 0.033), 500.0, 0.55)
    cilindro(col, "Motor", (0.08, 0.27, 0.18), 0.2, 0.3, rojo, eje="Y", lados=48, bisel=0.04)
    cilindro(col, "Tapa", (0.08, 0.44, 0.18), 0.17, 0.06, negro, eje="Y", lados=48, bisel=0.02)
    for k in range(5):
        caja(col, "Rejilla", (0.08, 0.475, 0.08 + k * 0.05), (0.18, 0.006, 0.016), mate("Rejilla", (0.0, 0.0, 0.0)))
    curva(col, "Manija", [(-0.28, 0.12, 0.42), (-0.2, 0.12, 0.62), (0.15, 0.12, 0.66), (0.4, 0.12, 0.48),
                          (0.4, 0.12, 0.3)], negro, radio=0.045, orden=4)
    caja(col, "Gatillo", (0.25, 0.12, 0.55), (0.06, 0.05, 0.08), rojo, bisel=0.01)
    caja(col, "Base", (0.0, 0.12, -0.12), (1.0, 0.36, 0.02), metal("Base", (0.55, 0.55, 0.58), 0.3), bisel=0.008)
    caja(col, "Mango", (-0.38, 0.14, 0.15), (0.12, 0.1, 0.2), negro, bisel=0.03)


def carpeta_coleccion(col, color, rotulo, sello=None):
    """Carpeta de una colección: tapas de cartulina, hojas que asoman, rótulo pegado y, si va, un sello."""
    tapa = tela("Carpeta", color, escala=90.0, rug=0.9, brillo=0.0)
    caja(col, "Contratapa", (0.0, 0.0, -0.03), (0.74, 0.96, 0.012), tapa, bisel=0.008)
    for k, (dx, dy, g) in enumerate(((0.04, 0.03, 5), (0.07, -0.02, -4))):
        h = caja(col, "Hoja", (dx, dy, -0.02 + k * 0.005), (0.7, 0.92, 0.003), papel(f"Hoja{k}"))
        h.rotation_euler = (0, 0, math.radians(g))
    frente = caja(col, "Tapa", (-0.015, 0.0, 0.0), (0.72, 0.96, 0.014), tapa, bisel=0.008)
    frente.rotation_euler = (0, 0, math.radians(-1))
    caja(col, "Rotulo", (-0.02, 0.22, 0.01), (0.44, 0.16, 0.003), papel("Rotulo", (0.9, 0.88, 0.8)))
    texto(col, "Texto", rotulo, 0.055, (-0.02, 0.22, 0.0125), mate("Tinta", (0.04, 0.04, 0.1)), negrita=True)
    for k in range(3):
        caja(col, "Renglon", (-0.02, 0.0 - k * 0.07, 0.009), (0.4, 0.012, 0.002), mate("Renglon", (0.15, 0.15, 0.2)))
    if sello:
        t = texto(col, "Sello", sello, 0.08, (0.0, -0.22, 0.012), mate("Sello", (0.6, 0.03, 0.02)), negrita=True)
        t.rotation_euler = (0, 0, math.radians(18))
        rojo = mate("Sello2", (0.6, 0.03, 0.02))
        partes = [caja(col, "Marco", (0, y, 0), (0.56, 0.016, 0.002), rojo) for y in (-0.07, 0.07)]
        partes += [caja(col, "Marco", (x, 0, 0), (0.016, 0.156, 0.002), rojo) for x in (-0.272, 0.272)]
        grupo(col, "MarcoSello", partes, (0.0, -0.22, 0.0095), (0, 0, 18))


def tablilla_coleccion(col):
    """Colección especial: tablilla violeta con su pinza y una planilla de figuritas."""
    violeta = brillante("Tablilla", (0.18, 0.04, 0.4), rug=0.35)
    caja(col, "Tablilla", (0, 0, 0), (0.74, 1.0, 0.025), violeta, bisel=0.02)
    caja(col, "Hoja", (0.0, -0.04, 0.015), (0.64, 0.84, 0.003), papel("Hoja"))
    tinta_m = mate("Tinta", (0.05, 0.05, 0.12))
    texto(col, "Titulo", "FALTANTES", 0.05, (0, 0.3, 0.0175), tinta_m, negrita=True)
    for f in range(4):
        for c in range(4):
            caja(col, "Casilla", (-0.21 + c * 0.14, 0.17 - f * 0.15, 0.0172), (0.11, 0.12, 0.001),
                 mate(f"Casilla{f}{c}", (0.75, 0.55, 0.1) if (f * 4 + c) % 3 else (0.82, 0.8, 0.74)))
    pinza = metal("Pinza", (0.6, 0.6, 0.62), 0.2)
    caja(col, "Pinza", (0, 0.43, 0.03), (0.3, 0.1, 0.03), pinza, bisel=0.012)
    curva(col, "Alambre", [(-0.1, 0.4, 0.05), (-0.1, 0.33, 0.07), (0.1, 0.33, 0.07), (0.1, 0.4, 0.05)], pinza,
          radio=0.008)


_VISTA = ((0, 0, 40), 0, 22)


def _caja(trazos, letra=None, franja=None):
    return (lambda c: caja_envio(c, trazos, letra, franja),) + _VISTA


OBJETOS = {
    "banco_para_cargamentos": _caja(BANCO, franja=(0.15, 0.04, 0.32)),
    "mesa_de_colecciones": _caja(COLECCIONES, franja=(0.0, 0.25, 0.32)),
    "botiquin_de_pared": _caja(BOTIQUIN, franja=(0.5, 0.03, 0.02)),
    "banco_de_contrabando": _caja(CONTRABANDO, franja=(0.05, 0.22, 0.05)),
}
for _base, _dibujo in (("estanteria", RACK), ("mesita_de_luz", MESITA), ("gabinete_con_llave", GABINETE),
                       ("caja_fuerte", CAJA_FUERTE)):
    for _suf, _letra in (("chica" if _base in ("estanteria", "mesita_de_luz", "caja_fuerte") else "chico", "S"),
                         ("mediana" if _base != "gabinete_con_llave" else "mediano", "M"),
                         ("grande", "L")):
        OBJETOS[f"{_base}_{_suf}"] = _caja(_dibujo, _letra)

_CONTADORA = ((0, 0, -28), 10, 24)
OBJETOS.update({
    "contadora_de_billetes": (lambda c: contadora(c, brillante("Cuerpo", (0.55, 0.47, 0.32), rug=0.4),
                                                  brillante("Panel", (0.08, 0.08, 0.085), rug=0.4)),) + _CONTADORA,
    "contadora_de_billetes_epica": (lambda c: contadora(c, brillante("Cuerpo", (0.035, 0.035, 0.04), rug=0.35),
                                                        brillante("Panel", (0.35, 0.36, 0.38), rug=0.3)),) + _CONTADORA,
    "contadora_de_billetes_legendaria": (lambda c: contadora(c, metal("Cuerpo", (0.6, 0.61, 0.64), 0.22),
                                                             brillante("Panel", (0.04, 0.04, 0.045), rug=0.3),
                                                             (0.25, 0.55, 1.0)),) + _CONTADORA,
    "etiquetadora": (etiquetadora, (0, 0, -28), 10, 24),
    "etiquetadora_industrial": (lambda c: etiquetadora(c, True), (0, 0, -28), 10, 24),
    "herramientas_de_cerrajero": (herramientas_de_cerrajero, (0, 0, -25), 10, 26),
    "caja_de_herramientas": (caja_de_herramientas, (0, 0, -25), 10, 26),
    "caja_de_herramientas_grande": (lambda c: caja_de_herramientas(c, True), (0, 0, -25), 10, 26),
    "morsa": (morsa, (0, 0, -30), 10, 22),
    "sierra_para_cargamentos": (sierra, (0, 0, -25), 10, 18),
    "coleccion_extra": (lambda c: carpeta_coleccion(c, (0.008, 0.08, 0.015), "COLECCIÓN"), (0, 0, -18), 10, 62),
    "coleccion_especial": (tablilla_coleccion, (0, 0, -18), 10, 62),
    "coleccion_unica": (lambda c: carpeta_coleccion(c, (0.24, 0.12, 0.035), "ÚNICA", "SECRETO"), (0, 0, -18), 10, 62),
})
