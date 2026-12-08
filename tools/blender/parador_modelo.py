# El Parador (H3.2): refugio común sobre la ruta del Cordón. Un parador de ruta del Litoral: almacén de campo con
# falsa fachada (bar), timba en el cuarto del fondo, ala de piezas con galería, surtidor viejo, playa de ripio,
# molino, tanque australiano y eucaliptos. Sigue el plano de la propuesta aprobada (builds/parador-propuesta/hoja1).
# Ejes: X este, Y norte, Z arriba; el origen es la esquina sudoeste del predio. La ruta corre al sur (Y < 0).
# Reglas del mundo (docs/MUNDO.md): pasos de 2,4 m, nada de rendijas, todo lo que se ve cerca choca; lo fino que la
# cámara atraviesa va en piezas "Detalle_" o "Mobiliario"; las paredes que no se ven, en "Invisible_".
import math
import random

from mathutils import Matrix

import esquina
from esquina import Pieza
from barrio_modelo import barra, rect

# ---------------------------------------------------------------- trazado (metros)
PREDIO = (0.0, 0.0, 100.0, 62.0)              # playa de ripio con alambrado
ARCO = (14.0, 26.0)                           # hueco del alambrado sur, con el arco y el cartel
RUTA_Y = (-12.0, -4.0)                        # calzada (8 m); banquinas de tierra a los dos lados
ZONA_SALIDA = (-10.0, -16.0, 50.0, -1.0)      # pedazo de ruta caminable: pararse ahí ofrece viajar
PISO = 0.15                                   # contrapiso del bar, la galería y las piezas

# Bar (salón y timba): frente al sur sobre la galería
BAR = (34.0, 30.0, 68.0, 45.0)
MURO = 0.3
ALTO_MURO = 4.0
CIELORRASO = 3.6
PRETIL = 5.4                                  # falsa fachada del almacén de campo
GALERIA_Y = 26.0                              # borde de la galería (postes)
DIVISION_X = 58.0                             # pared entre el salón y la timba
PUERTA_FRENTE = (44.0, 46.4)                  # 2,4 m, hacia el salón
PUERTA_TIMBA = (32.0, 34.0)                   # en la división (Y)
VENTANAS_FRENTE = [(36.0, 40.0), (49.0, 53.0), (60.5, 64.5)]
BARRA_Y = (39.0, 39.7)                        # mostrador del salón (de la pared oeste a X 50)
BARRA_X1 = 50.0
CACHO = (44.0, 41.6)                          # el dueño, detrás de la barra
ESTANTE_Y = 44.4
ESCRITORIO = (53.5, 43.9, 56.5, 44.7)         # la computadora del mercado negro
RULETA = (63.0, 38.5)                         # centro de la mesa de ruleta
PUERTA_TRUEQUE = (64.8, 66.0)                 # puerta de atrás de la timba (pared norte, Y = 45)

# Ala de piezas: frente al oeste sobre su galería
PIEZAS = (74.0, 10.0, 82.0, 42.0)
GALERIA_PIEZAS_X = 71.0
ALTO_PIEZAS = 3.6
PUERTAS_PIEZAS = [14.0, 22.0, 30.0, 38.0]     # centros (Y) de las puertas 1 a 4

SURTIDOR = (36.0, 12.0, 44.0, 18.0)           # techito del surtidor
TERMINAL_P = (24.0, 30.0)
AUTOS = [(9.0, 14.0), (9.0, 21.0), (9.0, 28.0), (9.0, 42.0), (17.5, 17.0), (17.5, 46.0)]   # playa (miran al este)
MOLINO = (86.0, 56.0)
TANQUE = (93.5, 49.0, 3.4)                    # centro y radio del tanque australiano
PARRILLA = (40.0, 52.0)
REAPARICION = (72.6, 30.0)

MATERIALES_PARADOR = {
    "Parador_Ripio": ("Ripio", (1, 1, 1), None, 0),
    "Parador_Banquina": ("Ripio", (0.82, 0.76, 0.68), None, 0),
    "Parador_Pasto_Campo": ("Pasto", (1.18, 1.1, 0.78), None, 0),
    "Parador_Chapa": ("ChapaAcanalada", (1, 1, 1), None, 0.6),
    "Parador_Chapa_Roja": ("ChapaAcanalada", (0.85, 0.42, 0.34), None, 0.4),
    "Parador_Revoque_Rojo": ("Revoque", (0.8, 0.36, 0.25), None, 0),
    "Parador_Piso": ("Baldosa", (0.98, 0.62, 0.48), None, 0),
    "Parador_Corteza_Eucalipto": ("Corteza", (1.25, 1.2, 1.1), None, 0),
    "Parador_Follaje_Eucalipto": ("Follaje", (0.8, 1.0, 0.95), None, 0),
    "Parador_Madera_Barniz": (None, (0.22, 0.11, 0.05), 0.55, 0.0),
    "Parador_Madera_Poste": (None, (0.28, 0.2, 0.13), 0.15, 0.0),
    "Parador_Pano": (None, (0.02, 0.2, 0.07), 0.08, 0.0),
    "Parador_Rojo": (None, (0.45, 0.04, 0.03), 0.5, 0.0),
    "Parador_Botella_Verde": (None, (0.02, 0.14, 0.04), 0.92, 0.0),
    "Parador_Botella_Ambar": (None, (0.3, 0.12, 0.02), 0.92, 0.0),
    "Parador_Botella_Clara": (None, (0.35, 0.38, 0.36), 0.92, 0.0),
    "Parador_Pantalla": (None, (0.02, 0.06, 0.03), 0.9, 0.0),
}
CARTELES_PARADOR = {
    "Cartel_Parador": ("PARADOR", "BAR  ·  PIEZAS  ·  TIMBA", (0.45, 0.08, 0.05), (1, 0.93, 0.78), 1024, 224),
    "Cartel_Piezas": ("PIEZAS", "POR NOCHE", (0.12, 0.2, 0.14), (1, 0.95, 0.82), 1024, 192),
    "Cartel_Almacen_Parador": ("BAR  Y  ALMACÉN", "", (0.86, 0.8, 0.66), (0.28, 0.08, 0.05), 1024, 160),
    "Neon_Bar": ("BAR", "", (0.01, 0.01, 0.01), (1, 0.12, 0.08), 512, 192),
}


def registrar_materiales():
    esquina.MATERIALES.update(MATERIALES_PARADOR)


M0 = Matrix.Identity(4)


def caja(p, x0, y0, z0, x1, y1, z1, mat):
    p.caja(M0, ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)), mat)


def muro(p, eje, fijo, a, b, z0, z1, huecos, mat_afuera, mat_adentro, lado_afuera, espesor=MURO):
    """Pared recta a lo largo de X (eje "x", en Y = fijo) o de Y (eje "y", en X = fijo), de a a b, con huecos
    [(u0, u1, z_abajo, z_arriba)]. Se arma en dos mitades: la de afuera con un material y la de adentro con otro.
    lado_afuera: +1 si afuera está hacia +Y (o +X), -1 si hacia -Y (o -X)."""
    h = espesor / 2

    def tramo(u0, u1, w0, w1):
        if u1 - u0 < 1e-3 or w1 - w0 < 1e-3:
            return
        for signo, mat in ((lado_afuera, mat_afuera), (-lado_afuera, mat_adentro)):
            c0, c1 = sorted((fijo, fijo + signo * h))
            if eje == "x":
                caja(p, u0, c0, w0, u1, c1, w1, mat)
            else:
                caja(p, c0, u0, w0, c1, u1, w1, mat)

    cortes = sorted(huecos)
    u = a
    for u0, u1, zb, zt in cortes:
        tramo(u, u0, z0, z1)
        tramo(u0, u1, z0, zb)
        tramo(u0, u1, zt, z1)
        u = u1
    tramo(u, b, z0, z1)


def ventana(p, eje, fijo, u0, u1, zb, zt, lado_afuera, marco="Ciudad_Madera_Verde"):
    """Vidrio, marco y dos postigos abiertos a los costados (del lado de afuera)."""
    h = 0.04
    if eje == "x":
        caja(p, u0, fijo - h, zb, u1, fijo + h, zt, "Ciudad_Vidrio")
        caja(p, u0 - 0.06, fijo - 0.08, zb - 0.06, u1 + 0.06, fijo + 0.08, zb, marco)
        caja(p, u0 - 0.06, fijo - 0.08, zt, u1 + 0.06, fijo + 0.08, zt + 0.06, marco)
        ancho = (u1 - u0) / 2
        y = fijo + lado_afuera * (MURO / 2 + 0.03)
        caja(p, u0 - ancho - 0.02, y - 0.025, zb, u0 - 0.02, y + 0.025, zt, "Ciudad_Celosia_Verde")
        caja(p, u1 + 0.02, y - 0.025, zb, u1 + ancho + 0.02, y + 0.025, zt, "Ciudad_Celosia_Verde")
    else:
        caja(p, fijo - h, u0, zb, fijo + h, u1, zt, "Ciudad_Vidrio")
        caja(p, fijo - 0.08, u0 - 0.06, zb - 0.06, fijo + 0.08, u1 + 0.06, zb, marco)
        caja(p, fijo - 0.08, u0 - 0.06, zt, fijo + 0.08, u1 + 0.06, zt + 0.06, marco)
        x = fijo + lado_afuera * (MURO / 2 + 0.03)
        caja(p, x - 0.025, u0 - 0.6, zb, x + 0.025, u0 - 0.02, zt, "Ciudad_Celosia_Verde")
        caja(p, x - 0.025, u1 + 0.02, zb, x + 0.025, u1 + 0.6, zt, "Ciudad_Celosia_Verde")


def techo_inclinado(p, x0, y0, x1, y1, z_y0, z_y1, mat, espesor=0.08, eje="y"):
    """Chapa inclinada: sube o baja a lo largo de Y (eje "y") o de X (eje "x")."""
    bm = p.bm
    if eje == "y":
        arriba = [(x0, y0, z_y0), (x1, y0, z_y0), (x1, y1, z_y1), (x0, y1, z_y1)]
    else:
        arriba = [(x0, y0, z_y0), (x1, y0, z_y1), (x1, y1, z_y1), (x0, y1, z_y0)]
    va = [bm.verts.new(v) for v in arriba]
    vb = [bm.verts.new((x, y, z - espesor)) for x, y, z in arriba]
    i = p.mat(mat)
    f = bm.faces.new(va)
    f.material_index = i
    f = bm.faces.new(list(reversed(vb)))
    f.material_index = i
    for k in range(4):
        j = (k + 1) % 4
        f = bm.faces.new((vb[k], vb[j], va[j], va[k]))
        f.material_index = i


# ---------------------------------------------------------------- suelo, ruta y campo

def suelo(col, metros):
    s = Pieza("Parador_Suelo")
    x0, y0, x1, y1 = PREDIO
    s.prisma(rect(-1500, -1500, 1500, 1500), -0.3, 0.0, "Parador_Pasto_Campo", "Parador_Pasto_Campo", lados=False)
    s.prisma(rect(x0, y0 - 1.0, x1, y1), -0.2, 0.03, "Parador_Ripio", "Parador_Ripio")
    # la ruta: banquinas, calzada con la línea amarilla y el acceso de ripio hasta el arco
    s.prisma(rect(-1500, RUTA_Y[0] - 2.5, 1500, RUTA_Y[1] + 3.0), -0.2, 0.02, "Parador_Banquina", "Parador_Banquina", lados=False)
    s.prisma(rect(-1500, RUTA_Y[0], 1500, RUTA_Y[1]), -0.2, 0.04, "Ciudad_Asfalto", "Ciudad_Asfalto", lados=False)
    for x in range(-1500, 1500, 9):
        s.caja(M0, (x + 2.0, (RUTA_Y[0] + RUTA_Y[1]) / 2, 0.045), (3.0, 0.14, 0.01), "Ciudad_Pintura_Amarilla")
    for yy in (RUTA_Y[0] + 0.2, RUTA_Y[1] - 0.2):
        s.caja(M0, (0.0, yy, 0.045), (3000.0, 0.12, 0.01), "Ciudad_Pintura_Blanca")
    s.prisma(rect(ARCO[0] - 2.0, RUTA_Y[1], ARCO[1] + 2.0, y0), -0.2, 0.03, "Parador_Ripio", "Parador_Ripio", lados=False)
    s.objeto(col, metros)


# ---------------------------------------------------------------- el bar (salón, barra, timba)

def bar(col, metros, rng):
    p = Pieza("Parador_Bar")
    x0, y0, x1, y1 = BAR
    h = MURO / 2
    # contrapiso y galería
    caja(p, x0, y0, 0.0, x1, y1, PISO, "Parador_Piso")
    caja(p, x0 - 0.4, GALERIA_Y, 0.0, x1 + 0.4, y0, PISO, "Ciudad_Hormigon")
    # frente (sur): puerta, ventanas y pretil
    huecos = [(PUERTA_FRENTE[0], PUERTA_FRENTE[1], PISO, 2.7)] + [(a, b, 1.0, 2.5) for a, b in VENTANAS_FRENTE]
    muro(p, "x", y0, x0 - h, x1 + h, 0.0, ALTO_MURO, huecos, "Parador_Revoque_Rojo", "Ciudad_Revoque_Crema", -1)
    caja(p, x0 - h, y0 - h, ALTO_MURO, x1 + h, y0 + h, PRETIL, "Parador_Revoque_Rojo")
    caja(p, x0 - h - 0.1, y0 - h - 0.1, PRETIL, x1 + h + 0.1, y0 + h + 0.1, PRETIL + 0.15, "Ciudad_Revoque_Blanco")
    for za, zb in ((x0 - h - 0.05, PUERTA_FRENTE[0]), (PUERTA_FRENTE[1], x1 + h + 0.05)):           # zócalo (no tapa la puerta)
        caja(p, za, y0 - h - 0.06, 0.0, zb, y0 - h, 0.6, "Ciudad_Revoque_Gris")
    for a, b in VENTANAS_FRENTE:
        ventana(p, "x", y0, a, b, 1.0, 2.5, -1)
    # dintel y marco de la puerta
    caja(p, PUERTA_FRENTE[0] - 0.1, y0 - h - 0.06, 2.7, PUERTA_FRENTE[1] + 0.1, y0 + h + 0.06, 2.85, "Ciudad_Madera_Verde")
    # costados y fondo
    muro(p, "y", x0, y0, y1, 0.0, ALTO_MURO, [], "Ciudad_Ladrillo", "Ciudad_Revoque_Crema", -1)
    muro(p, "y", x1, y0, y1, 0.0, ALTO_MURO, [], "Ciudad_Ladrillo", "Ciudad_Revoque_Crema", 1)
    muro(p, "x", y1, x0 - h, x1 + h, 0.0, ALTO_MURO, [(PUERTA_TRUEQUE[0], PUERTA_TRUEQUE[1], PISO, 2.3), (39.0, 41.0, 1.7, 2.5)],
         "Ciudad_Ladrillo", "Ciudad_Revoque_Crema", 1)
    # puerta del trueque: chapa cerrada, con su marco
    caja(p, PUERTA_TRUEQUE[0], y1 + 0.02, PISO, PUERTA_TRUEQUE[1], y1 + 0.08, 2.3, "Parador_Chapa_Roja")
    caja(p, PUERTA_TRUEQUE[0] - 0.08, y1, 2.3, PUERTA_TRUEQUE[1] + 0.08, y1 + 0.18, 2.4, "Ciudad_Hierro")
    caja(p, 40.9, y1 + 0.1, 1.95, 41.0, y1 + 0.16, 2.15, "Ciudad_Hierro")
    ventana(p, "x", y1, 39.0, 41.0, 1.7, 2.5, 1, marco="Ciudad_Madera_Marron")
    # división salón | timba con su puerta
    muro(p, "y", DIVISION_X, y0 + h, y1 - h, 0.0, CIELORRASO, [(PUERTA_TIMBA[0], PUERTA_TIMBA[1], PISO, 2.4)],
         "Ciudad_Revoque_Crema", "Ciudad_Revoque_Crema", 1, espesor=0.2)
    # cielorraso y techo de chapa (casi plano, detrás del pretil)
    caja(p, x0 + h, y0 + h, CIELORRASO, x1 - h, y1 - h, CIELORRASO + 0.06, "Ciudad_Revoque_Blanco")
    techo_inclinado(p, x0 - 0.5, y0, x1 + 0.5, y1 + 0.5, ALTO_MURO + 0.25, ALTO_MURO + 0.05, "Parador_Chapa")
    p.objeto(col, metros)

    # galería: alero de chapa sobre postes de madera (los postes chocan, el alero está alto)
    g = Pieza("Parador_Galeria")
    techo_inclinado(g, x0 - 0.6, GALERIA_Y - 0.4, x1 + 0.6, y0, 3.25, 3.6, "Parador_Chapa")
    n = 8
    for k in range(n + 1):
        x = x0 + (x1 - x0) * k / n
        caja(g, x - 0.1, GALERIA_Y + 0.05, PISO, x + 0.1, GALERIA_Y + 0.25, 3.3, "Parador_Madera_Poste")
    caja(g, x0 - 0.3, GALERIA_Y + 0.05, 3.15, x1 + 0.3, GALERIA_Y + 0.3, 3.32, "Parador_Madera_Poste")
    # banco largo de madera contra la pared
    caja(g, 35.0, y0 - h - 0.5, 0.45 + PISO, 39.0, y0 - h - 0.05, 0.53 + PISO, "Ciudad_Madera_Marron")
    for x in (35.2, 38.8):
        caja(g, x - 0.05, y0 - h - 0.45, PISO, x + 0.05, y0 - h - 0.1, 0.45 + PISO, "Ciudad_Hierro")
    g.objeto(col, metros)

    # carteles: "BAR Y ALMACÉN" pintado en el pretil y el neón "BAR" sobre la puerta
    c = Pieza("Parador_Carteles")
    c.caja(M0, ((x0 + x1) / 2, y0 - h - 0.03, (ALTO_MURO + PRETIL) / 2 + 0.05), (14.0, 0.04, 1.2), "Cartel_Almacen_Parador")
    c.caja(M0, ((PUERTA_FRENTE[0] + PUERTA_FRENTE[1]) / 2, GALERIA_Y + 1.2, 3.0), (1.6, 0.06, 0.6), "Neon_Bar")
    barra(c, ((PUERTA_FRENTE[0] + PUERTA_FRENTE[1]) / 2 - 0.6, GALERIA_Y + 1.2, 3.3),
          ((PUERTA_FRENTE[0] + PUERTA_FRENTE[1]) / 2 - 0.6, GALERIA_Y + 1.2, 3.5), 0.01, "Ciudad_Hierro")
    barra(c, ((PUERTA_FRENTE[0] + PUERTA_FRENTE[1]) / 2 + 0.6, GALERIA_Y + 1.2, 3.3),
          ((PUERTA_FRENTE[0] + PUERTA_FRENTE[1]) / 2 + 0.6, GALERIA_Y + 1.2, 3.5), 0.01, "Ciudad_Hierro")
    c.objeto(col, metros)

    interior(col, metros, rng)


def mesa(b, mx, my, sillas):
    """Mesa cuadrada de bar con sillas de madera alrededor (dx, dy desde el centro; el respaldo, del lado de afuera)."""
    b.cilindro(M0, (mx, my, PISO), 0.06, 0.72, "Ciudad_Hierro", segs=6)
    caja(b, mx - 0.45, my - 0.45, PISO + 0.72, mx + 0.45, my + 0.45, PISO + 0.76, "Ciudad_Madera_Marron")
    for dx, dy in sillas:
        cx, cy = mx + dx, my + dy
        caja(b, cx - 0.2, cy - 0.2, PISO + 0.43, cx + 0.2, cy + 0.2, PISO + 0.47, "Ciudad_Madera_Marron")
        for ex, ey in ((-0.17, -0.17), (0.17, -0.17), (-0.17, 0.17), (0.17, 0.17)):
            caja(b, cx + ex - 0.02, cy + ey - 0.02, PISO, cx + ex + 0.02, cy + ey + 0.02, PISO + 0.43, "Ciudad_Hierro")
        if dx:
            sx = cx + (0.19 if dx > 0 else -0.19)
            caja(b, sx - 0.02, cy - 0.2, PISO + 0.47, sx + 0.02, cy + 0.2, PISO + 0.95, "Ciudad_Madera_Marron")
        else:
            sy = cy + (0.19 if dy > 0 else -0.19)
            caja(b, cx - 0.2, sy - 0.02, PISO + 0.47, cx + 0.2, sy + 0.02, PISO + 0.95, "Ciudad_Madera_Marron")


def interior(col, metros, rng):
    """Barra, estantes con botellas, mesas, la computadora y la mesa de ruleta."""
    x0, y0, x1, y1 = BAR
    h = MURO / 2
    m = Pieza("Parador_Interior")
    # barra en L: de la pared oeste a X 50 y vuelta hasta la pared del fondo (encierra al dueño)
    caja(m, x0 + h, BARRA_Y[0], PISO, BARRA_X1, BARRA_Y[1], PISO + 1.05, "Ciudad_Madera_Marron")
    caja(m, x0 + h, BARRA_Y[0] - 0.12, PISO + 1.05, BARRA_X1 + 0.12, BARRA_Y[1] + 0.05, PISO + 1.12, "Parador_Madera_Barniz")
    caja(m, BARRA_X1 - 0.7, BARRA_Y[1], PISO, BARRA_X1, y1 - h, PISO + 1.05, "Ciudad_Madera_Marron")
    caja(m, BARRA_X1 - 0.75, BARRA_Y[0], PISO + 1.05, BARRA_X1 + 0.05, y1 - h, PISO + 1.12, "Parador_Madera_Barniz")
    caja(m, x0 + h, BARRA_Y[0] - 0.06, PISO, BARRA_X1, BARRA_Y[0], PISO + 0.12, "Ciudad_Hierro")   # apoyapié
    # estantes con botellas en la pared del fondo
    for z in (1.3, 1.75, 2.2, 2.65):
        caja(m, 35.0, ESTANTE_Y, PISO + z, 48.5, y1 - h, PISO + z + 0.04, "Parador_Madera_Barniz")
        x = 35.2
        while x < 48.3:
            mat = rng.choice(["Parador_Botella_Verde", "Parador_Botella_Ambar", "Parador_Botella_Clara", "Parador_Botella_Verde"])
            alto = rng.uniform(0.24, 0.34)
            m.cilindro(M0, (x, (ESTANTE_Y + y1 - h) / 2, PISO + z + 0.04), 0.04, alto, mat, segs=6, radio_arriba=0.025)
            x += rng.uniform(0.11, 0.2)
    # heladera de bebidas (sin marcas) al costado de los estantes
    caja(m, 48.7, 43.9, PISO, 49.9, y1 - h, PISO + 2.0, "Ciudad_Plastico_Blanco")
    caja(m, 48.75, 43.86, PISO + 0.9, 49.85, 43.9, PISO + 1.9, "Ciudad_Vidriera")
    # caja registradora sobre la barra
    caja(m, 40.0, BARRA_Y[0] + 0.1, PISO + 1.12, 40.5, BARRA_Y[1] - 0.05, PISO + 1.35, "Ciudad_Plastico_Negro")
    # escritorio con la computadora vieja (el mercado negro)
    ex0, ey0, ex1, ey1 = ESCRITORIO
    caja(m, ex0, ey0, PISO + 0.72, ex1, ey1, PISO + 0.77, "Parador_Madera_Barniz")
    for xx in (ex0 + 0.05, ex1 - 0.1):
        caja(m, xx, ey0 + 0.05, PISO, xx + 0.05, ey1 - 0.05, PISO + 0.72, "Ciudad_Hierro")
    caja(m, 54.6, 44.05, PISO + 0.77, 55.4, 44.6, PISO + 1.35, "Ciudad_Plastico_Blanco")     # monitor de tubo
    caja(m, 54.68, 44.02, PISO + 0.85, 55.32, 44.05, PISO + 1.28, "Parador_Pantalla")
    caja(m, 54.5, 43.95, PISO + 0.77, 55.5, 44.25, PISO + 0.8, "Ciudad_Plastico_Blanco")      # teclado
    caja(m, 53.7, 44.1, PISO + 0.77, 54.1, 44.55, PISO + 1.2, "Ciudad_Plastico_Blanco")       # gabinete
    # tele vieja en la pared oeste, sobre un soporte
    caja(m, x0 + h, 34.0, PISO + 2.3, x0 + h + 0.55, 34.8, PISO + 2.85, "Ciudad_Plastico_Negro")
    caja(m, x0 + h + 0.55, 34.05, PISO + 2.35, x0 + h + 0.57, 34.75, PISO + 2.8, "Parador_Pantalla")
    # mesa de ruleta en la timba: base de madera, paño verde y el plato a un costado
    rx, ry = RULETA
    caja(m, rx - 1.3, ry - 0.6, PISO, rx + 1.3, ry + 0.6, PISO + 0.78, "Parador_Madera_Barniz")
    caja(m, rx - 1.45, ry - 0.75, PISO + 0.78, rx + 1.45, ry + 0.75, PISO + 0.86, "Parador_Madera_Barniz")
    caja(m, rx - 1.32, ry - 0.62, PISO + 0.86, rx + 0.4, ry + 0.62, PISO + 0.88, "Parador_Pano")
    m.cilindro(M0, (rx + 0.9, ry, PISO + 0.86), 0.5, 0.1, "Parador_Madera_Barniz", segs=24)
    # el plato que gira y la bolilla los pone el juego (marca Parador_Rueda), sobre esta base
    # aparador con fichas viejas y botellas en el fondo de la timba
    caja(m, 60.0, 44.2, PISO, 66.0, y1 - h, PISO + 0.9, "Parador_Madera_Barniz")
    m.objeto(col, metros)

    # mobiliario que la cámara atraviesa (choca igual): banquetas, mesas y sillas
    b = Pieza("Mobiliario_Parador")
    for x in (36.0, 37.6, 39.2, 47.4, 49.0):
        b.cilindro(M0, (x, BARRA_Y[0] - 0.55, PISO), 0.05, 0.72, "Ciudad_Hierro", segs=6)
        b.cilindro(M0, (x, BARRA_Y[0] - 0.55, PISO + 0.72), 0.2, 0.06, "Parador_Rojo", segs=10)
    for mx, my in ((37.6, 32.8), (41.4, 35.6), (51.2, 32.8), (54.6, 35.6)):
        mesa(b, mx, my, ((-0.75, 0.0), (0.75, 0.0)))
    mesa(b, 61.2, 33.6, ((-0.75, 0.0), (0.75, 0.0), (0.0, -0.75), (0.0, 0.75)))     # truco en la timba
    # silla frente a la computadora y banquetas de la ruleta
    caja(b, 54.8, 43.0, PISO + 0.43, 55.2, 43.4, PISO + 0.47, "Ciudad_Madera_Marron")
    for ex, ey in ((54.82, 43.02), (55.14, 43.02), (54.82, 43.34), (55.14, 43.34)):
        caja(b, ex, ey, PISO, ex + 0.04, ey + 0.04, PISO + 0.43, "Ciudad_Hierro")
    for dx in (-0.9, 0.0, 0.9):
        b.cilindro(M0, (RULETA[0] + dx - 0.3, RULETA[1] - 1.25, PISO), 0.05, 0.62, "Ciudad_Hierro", segs=6)
        b.cilindro(M0, (RULETA[0] + dx - 0.3, RULETA[1] - 1.25, PISO + 0.62), 0.18, 0.05, "Parador_Rojo", segs=10)
    # ventilador de techo del salón y lámpara de la timba
    for vx in (40.0, 52.0):
        b.cilindro(M0, (vx, 36.5, CIELORRASO - 0.45), 0.02, 0.45, "Ciudad_Hierro", segs=6)
        b.cilindro(M0, (vx, 36.5, CIELORRASO - 0.55), 0.12, 0.12, "Ciudad_Madera_Marron", segs=10)
        for k in range(4):
            a = k * math.pi / 2
            b.caja(M0, (vx + math.cos(a) * 0.45, 36.5 + math.sin(a) * 0.45, CIELORRASO - 0.5), (0.7, 0.12, 0.015),
                   "Ciudad_Madera_Marron", rot_z=a)
    b.cilindro(M0, (RULETA[0], RULETA[1], CIELORRASO - 0.9), 0.015, 0.9, "Ciudad_Hierro", segs=4)
    b.cilindro(M0, (RULETA[0], RULETA[1], CIELORRASO - 1.1), 0.35, 0.2, "Parador_Botella_Verde", segs=12, radio_arriba=0.1)
    b.objeto(col, metros)


# ---------------------------------------------------------------- ala de piezas

def piezas(col, metros):
    p = Pieza("Parador_Piezas")
    x0, y0, x1, y1 = PIEZAS
    h = MURO / 2
    caja(p, GALERIA_PIEZAS_X - 0.3, y0 - 0.4, 0.0, x1, y1 + 0.4, PISO, "Ciudad_Hormigon")
    huecos = []
    for yc in PUERTAS_PIEZAS:
        huecos.append((yc - 0.55, yc + 0.55, PISO, 2.25))
        huecos.append((yc + 1.6, yc + 2.8, 1.1, 2.2))
    muro(p, "y", x0, y0 - h, y1 + h, 0.0, ALTO_PIEZAS, huecos, "Ciudad_Revoque_Ocre", "Ciudad_Revoque_Crema", -1)
    muro(p, "y", x1, y0 - h, y1 + h, 0.0, ALTO_PIEZAS, [], "Ciudad_Ladrillo", "Ciudad_Revoque_Crema", 1)
    muro(p, "x", y0, x0, x1, 0.0, ALTO_PIEZAS, [], "Ciudad_Revoque_Ocre", "Ciudad_Revoque_Crema", -1)
    muro(p, "x", y1, x0, x1, 0.0, ALTO_PIEZAS, [], "Ciudad_Revoque_Ocre", "Ciudad_Revoque_Crema", 1)
    for k in range(1, len(PUERTAS_PIEZAS)):
        yy = (PUERTAS_PIEZAS[k - 1] + PUERTAS_PIEZAS[k]) / 2 + 1.0
        caja(p, x0 + h, yy - 0.1, 0.0, x1 - h, yy + 0.1, ALTO_PIEZAS, "Ciudad_Revoque_Crema")
    for yc in PUERTAS_PIEZAS:
        caja(p, x0 - 0.06, yc - 0.55, PISO, x0 + 0.02, yc + 0.55, 2.25, "Ciudad_Madera_Verde")      # puerta cerrada
        caja(p, x0 - 0.1, yc + 0.3, 1.0, x0 - 0.06, yc + 0.38, 1.1, "Ciudad_Hierro")              # picaporte
        ventana(p, "y", x0, yc + 1.6, yc + 2.8, 1.1, 2.2, -1)
    techo_inclinado(p, x0 - 0.3, y0 - 0.6, x1 + 0.4, y1 + 0.6, ALTO_PIEZAS + 0.25, ALTO_PIEZAS + 0.05, "Parador_Chapa", eje="x")
    # galería de las piezas
    techo_inclinado(p, GALERIA_PIEZAS_X - 0.5, y0 - 0.6, x0, y1 + 0.6, 3.25, 3.55, "Parador_Chapa", eje="x")
    n = 8
    for k in range(n + 1):
        y = y0 + (y1 - y0) * k / n
        caja(p, GALERIA_PIEZAS_X + 0.05, y - 0.1, PISO, GALERIA_PIEZAS_X + 0.25, y + 0.1, 3.3, "Parador_Madera_Poste")
    caja(p, GALERIA_PIEZAS_X + 0.05, y0 - 0.3, 3.15, GALERIA_PIEZAS_X + 0.3, y1 + 0.3, 3.32, "Parador_Madera_Poste")
    # cartel "PIEZAS" en la viga de la galería (mira al oeste)
    p.caja(M0, (GALERIA_PIEZAS_X + 0.0, 26.0, 2.75), (0.05, 5.0, 0.8), "Cartel_Piezas")
    p.objeto(col, metros)


# ---------------------------------------------------------------- arco, alambrado, surtidor, terminal y campo

def arco(col, metros):
    p = Pieza("Parador_Arco")
    a, b = ARCO
    for x in (a + 0.3, b - 0.3):
        caja(p, x - 0.2, -0.2, 0.0, x + 0.2, 0.2, 6.4, "Parador_Madera_Poste")
    caja(p, a - 0.2, -0.15, 6.4, b + 0.2, 0.15, 6.7, "Parador_Madera_Poste")
    p.caja(M0, ((a + b) / 2, 0.0, 5.55), (9.0, 0.12, 1.5), "Cartel_Parador")
    for x in ((a + b) / 2 - 3.5, (a + b) / 2 + 3.5):
        barra(p, (x, 0.0, 6.3), (x, 0.0, 6.4), 0.02, "Ciudad_Hierro")
    p.objeto(col, metros)


def alambrado(col, metros):
    """Alambrado de postes de madera y cinco hilos (la cámara lo atraviesa; el choque va en Invisible_)."""
    d = Pieza("Detalle_Alambrado")
    x0, y0, x1, y1 = PREDIO
    tramos = [((x0, y0), (ARCO[0] - 0.5, y0)), ((ARCO[1] + 0.5, y0), (x1, y0)), ((x1, y0), (x1, y1)),
              ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))]
    for (ax, ay), (bx, by) in tramos:
        largo = math.hypot(bx - ax, by - ay)
        n = max(1, int(largo / 3.0))
        for k in range(n + 1):
            t = k / n
            x, y = ax + (bx - ax) * t, ay + (by - ay) * t
            d.cilindro(M0, (x, y, 0.0), 0.06, 1.45, "Parador_Madera_Poste", segs=5)
        for z in (0.35, 0.6, 0.85, 1.1, 1.35):
            barra(d, (ax, ay, z), (bx, by, z), 0.006, "Ciudad_Metal", segs=3)
    d.objeto(col, metros)


def surtidor(col, metros):
    p = Pieza("Parador_Surtidor")
    x0, y0, x1, y1 = SURTIDOR
    for x, y in ((x0, y0), (x1, y0), (x0, y1), (x1, y1)):
        p.cilindro(M0, (x, y, 0.0), 0.12, 4.4, "Ciudad_Pintura_Blanca", segs=8)
    caja(p, x0 - 0.6, y0 - 0.6, 4.4, x1 + 0.6, y1 + 0.6, 4.75, "Ciudad_Pintura_Blanca")
    caja(p, x0 - 0.62, y0 - 0.62, 4.45, x1 + 0.62, y1 + 0.62, 4.7, "Parador_Rojo")
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    caja(p, cx - 2.0, cy - 0.6, 0.0, cx + 2.0, cy + 0.6, 0.18, "Ciudad_Hormigon")
    caja(p, cx - 0.45, cy - 0.25, 0.18, cx + 0.45, cy + 0.25, 1.85, "Parador_Rojo")
    caja(p, cx - 0.35, cy - 0.27, 1.2, cx + 0.35, cy - 0.25, 1.65, "Ciudad_Plastico_Blanco")
    p.cilindro(M0, (cx + 0.5, cy, 0.9), 0.05, 0.25, "Ciudad_Hierro", segs=6)
    p.objeto(col, metros)


def terminal_p(col, metros):
    p = Pieza("Parador_Terminal")
    x, y = TERMINAL_P
    caja(p, x - 0.25, y - 0.2, 0.0, x + 0.25, y + 0.2, 1.4, "Ciudad_Metal")
    caja(p, x - 0.3, y - 0.25, 1.4, x + 0.3, y + 0.25, 1.75, "Ciudad_Pintura_Blanca")
    caja(p, x - 0.22, y - 0.27, 1.45, x + 0.22, y - 0.25, 1.7, "Parador_Pantalla")
    p.objeto(col, metros)


def patio(col, metros, rng):
    """Molino, tanque australiano, tambor parrilla y tachos."""
    p = Pieza("Parador_Patio")
    tx, ty, tr = TANQUE
    p.cilindro(M0, (tx, ty, 0.0), tr, 1.6, "Parador_Chapa", segs=28)
    p.cilindro(M0, (tx, ty, 1.55), tr - 0.15, 0.04, "Ciudad_Agua", segs=28)
    px, py = PARRILLA
    p.cilindro(M0, (px, py, 0.0), 0.45, 0.75, "Ciudad_Hierro", segs=10)
    caja(p, px - 0.5, py - 0.35, 0.75, px + 0.5, py + 0.35, 0.95, "Ciudad_Hierro")
    for dx in (1.6, 2.4):
        p.cilindro(M0, (px + dx, py + 0.4, 0.0), 0.3, 0.9, "Parador_Chapa_Roja", segs=10)
    p.objeto(col, metros)
    # el molino es fino: la cámara lo atraviesa (su base choca por Invisible_)
    d = Pieza("Detalle_Molino")
    mx, my = MOLINO
    alto = 11.0
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        barra(d, (mx + sx * 1.1, my + sy * 1.1, 0.0), (mx + sx * 0.25, my + sy * 0.25, alto), 0.05, "Ciudad_Metal")
    for z in (2.5, 5.0, 7.5):
        k = 1.1 - 0.85 * z / alto
        for (ax, ay), (bx, by) in (((-k, -k), (k, -k)), ((k, -k), (k, k)), ((k, k), (-k, k)), ((-k, k), (-k, -k))):
            barra(d, (mx + ax, my + ay, z), (mx + bx, my + by, z), 0.03, "Ciudad_Metal")
    centro = (mx, my - 0.5, alto + 0.6)
    for k in range(16):
        a = k * math.tau / 16
        d.caja(Matrix.Translation(centro) @ Matrix.Rotation(a, 4, "Y"), (0.0, 0.0, 1.15), (0.22, 0.02, 1.4), "Ciudad_Metal")
    barra(d, (mx, my - 0.5, alto + 0.6), (mx, my + 2.4, alto + 0.6), 0.05, "Ciudad_Metal")
    d.caja(M0, (mx, my + 2.4, alto + 0.6), (0.02, 1.2, 0.8), "Parador_Chapa_Roja")
    d.objeto(col, metros)


def eucalipto(p, x, y, rng, alto):
    """Eucalipto alto y flaco: tronco claro y copa rala arriba."""
    M = Matrix.Translation((x, y, 0.0))
    p.cilindro(M, (0, 0, 0), 0.32, alto * 0.75, "Parador_Corteza_Eucalipto", segs=7, radio_arriba=0.15)
    for _ in range(9):
        a = rng.uniform(0, math.tau)
        r = rng.uniform(0.5, 3.0)
        c = (math.cos(a) * r, math.sin(a) * r, alto * rng.uniform(0.55, 0.95))
        p.bola(M, c, rng.uniform(1.6, 2.6), "Parador_Follaje_Eucalipto", sub=1, ruido=0.25, achatar=0.75, rng=rng)


def campo(col, metros, rng):
    """Cortina de eucaliptos, postes de luz sobre la ruta y, lejos, un galpón y silos de campo."""
    a = Pieza("Arboles_Parador")
    x0, y0, x1, y1 = PREDIO
    for x in range(-30, 130, 7):
        eucalipto(a, x + rng.uniform(-1.5, 1.5), y1 + 6.0 + rng.uniform(-1.5, 1.5), rng, rng.uniform(17, 24))
    for y in range(4, 60, 8):
        eucalipto(a, x1 + 7.0 + rng.uniform(-1.5, 1.5), y + rng.uniform(-1, 1), rng, rng.uniform(16, 22))
    for y in range(8, 60, 11):
        eucalipto(a, x0 - 8.0 + rng.uniform(-1.5, 1.5), y, rng, rng.uniform(15, 20))
    # montes lejanos
    for _ in range(40):
        ang = rng.uniform(0, math.tau)
        dist = rng.uniform(250, 900)
        cx, cy = 50 + math.cos(ang) * dist, 30 + math.sin(ang) * dist
        if RUTA_Y[0] - 20 < cy < RUTA_Y[1] + 20:
            continue
        for _ in range(rng.randint(3, 7)):
            eucalipto(a, cx + rng.uniform(-14, 14), cy + rng.uniform(-14, 14), rng, rng.uniform(14, 22))
    a.objeto(col, metros)

    d = Pieza("Detalle_Postes")
    for x in range(-600, 700, 45):
        y = RUTA_Y[0] - 4.0
        d.cilindro(M0, (x, y, 0.0), 0.12, 8.0, "Parador_Madera_Poste", segs=6, radio_arriba=0.09)
        caja(d, x - 0.06, y - 0.8, 7.5, x + 0.06, y + 0.8, 7.62, "Parador_Madera_Poste")
        if x + 45 < 700:
            for dy in (-0.7, 0.7):
                barra(d, (x, y + dy, 7.62), (x + 45, y + dy, 7.62), 0.01, "Ciudad_Hierro", segs=3)
    d.objeto(col, metros)

    lejos = Pieza("Relleno")
    # galpón de chapa con silos de campo, a 300 m al noreste
    gx, gy = 320.0, 260.0
    caja(lejos, gx, gy, 0.0, gx + 40.0, gy + 22.0, 8.0, "Parador_Chapa")
    techo_inclinado(lejos, gx - 0.5, gy - 0.5, gx + 40.5, gy + 11.0, 8.0, 11.0, "Parador_Chapa")
    techo_inclinado(lejos, gx - 0.5, gy + 11.0, gx + 40.5, gy + 22.5, 11.0, 8.0, "Parador_Chapa")
    for k in range(3):
        lejos.cilindro(M0, (gx + 50 + k * 9.0, gy + 10.0, 0.0), 4.0, 16.0, "Parador_Chapa", segs=20)
        lejos.cilindro(M0, (gx + 50 + k * 9.0, gy + 10.0, 16.0), 4.1, 2.5, "Parador_Chapa", segs=20, radio_arriba=0.6)
    # una casa de campo con su monte, al oeste
    hx, hy = -260.0, 180.0
    caja(lejos, hx, hy, 0.0, hx + 14.0, hy + 9.0, 3.4, "Ciudad_Revoque_Blanco")
    techo_inclinado(lejos, hx - 0.5, hy - 0.5, hx + 14.5, hy + 9.5, 4.2, 3.4, "Parador_Chapa_Roja")
    lejos.objeto(col, metros)


def invisibles(col):
    """Lo jugable: el predio (por el arco) y el pedazo de ruta frente al arco."""
    x0, y0, x1, y1 = PREDIO
    sx0, sy0, sx1, sy1 = ZONA_SALIDA
    paredes = [
        ("Alambrado_Oeste", (x0 - 0.5, y0, -2.0), (x0, y1, 4.0)),
        ("Alambrado_Norte", (x0, y1, -2.0), (x1, y1 + 0.5, 4.0)),
        ("Alambrado_Este", (x1, y0, -2.0), (x1 + 0.5, y1, 4.0)),
        ("Alambrado_Sur_O", (sx0, y0 - 0.5, -2.0), (ARCO[0] - 0.3, y0, 4.0)),
        ("Alambrado_Sur_E", (ARCO[1] + 0.3, y0 - 0.5, -2.0), (x1, y0, 4.0)),
        ("Ruta_Oeste", (sx0 - 0.5, sy0, -2.0), (sx0, y0, 4.0)),
        ("Ruta_Este", (sx1, sy0, -2.0), (sx1 + 0.5, y0 - 0.5, 4.0)),
        ("Ruta_Sur", (sx0, sy0 - 0.5, -2.0), (sx1, sy0, 4.0)),
        ("Molino", (MOLINO[0] - 1.2, MOLINO[1] - 1.2, 0.0), (MOLINO[0] + 1.2, MOLINO[1] + 1.2, 3.0)),
    ]
    for nombre, a, b in paredes:
        p = Pieza("Invisible_Parador_" + nombre)
        centro = tuple((u + v) / 2 for u, v in zip(a, b))
        medidas = tuple(abs(v - u) for u, v in zip(a, b))
        p.caja(M0, centro, medidas, "Invisible")
        p.objeto(col, {})


def marcas():
    """Puntos que usa el juego (Marca_Parador_*; los lee la escena de Unity por nombre)."""
    x0, y0, x1, y1 = BAR
    sx0, sy0, sx1, sy1 = ZONA_SALIDA
    lista = [
        ("Parador_Origen", (0.0, 0.0, 0.0)),
        ("Parador_Llegada", ((ARCO[0] + ARCO[1]) / 2, 7.0, 0.05)),
        ("Parador_Salida_Min", (sx0, sy0, 0.05)),
        ("Parador_Salida_Max", (sx1, sy1, 0.05)),
        ("Parador_Zona_Min", (-14.0, -18.0, -1.0)),
        ("Parador_Zona_Max", (PREDIO[2] + 4.0, PREDIO[3] + 4.0, 20.0)),
        ("Parador_Cacho", (CACHO[0], CACHO[1], PISO)),
        ("Parador_Barra", (CACHO[0], BARRA_Y[0] - 0.9, PISO)),
        ("Parador_Computadora", ((ESCRITORIO[0] + ESCRITORIO[2]) / 2, ESCRITORIO[1] - 1.0, PISO)),
        ("Parador_Ruleta", (RULETA[0], RULETA[1] - 1.6, PISO)),
        ("Parador_Rueda", (RULETA[0] + 0.9, RULETA[1], PISO + 0.96)),
        ("Parador_Trueque", ((PUERTA_TRUEQUE[0] + PUERTA_TRUEQUE[1]) / 2, y1 + 1.0, 0.05)),
        ("Parador_Reaparicion", (REAPARICION[0], REAPARICION[1], PISO)),
        ("Parador_Terminal", (TERMINAL_P[0], TERMINAL_P[1] - 0.9, 0.05)),
        ("Parador_Interior_Min", (x0 + MURO / 2, y0 + MURO / 2, PISO)),
        ("Parador_Interior_Max", (x1 - MURO / 2, y1 - MURO / 2, CIELORRASO)),
        ("Parador_Parrilla", (PARRILLA[0], PARRILLA[1], 0.95)),
        ("Parador_Neon", ((PUERTA_FRENTE[0] + PUERTA_FRENTE[1]) / 2, GALERIA_Y + 1.0, 3.0)),
    ]
    for i, (ax, ay) in enumerate(AUTOS):
        lista.append((f"Parador_Auto_{i + 1}", (ax, ay, 0.03)))
    luces = [("Salon", (38.0, 36.5, 3.3)), ("Salon", (46.0, 36.5, 3.3)), ("Salon", (53.5, 36.5, 3.3)),
             ("Barra", (42.0, 42.5, 3.3)), ("Timba", (RULETA[0], RULETA[1], 2.4)), ("Timba", (63.0, 43.0, 3.2)),
             ("Galeria", (38.0, 28.0, 3.0)), ("Galeria", (51.0, 28.0, 3.0)), ("Galeria", (63.0, 28.0, 3.0)),
             ("Piezas", (72.5, 16.0, 3.0)), ("Piezas", (72.5, 30.0, 3.0)), ("Trueque", ((PUERTA_TRUEQUE[0] + PUERTA_TRUEQUE[1]) / 2, y1 + 0.5, 2.6)),
             ("Surtidor", ((SURTIDOR[0] + SURTIDOR[2]) / 2, (SURTIDOR[1] + SURTIDOR[3]) / 2, 4.2))]
    for i, (tipo, pos) in enumerate(luces):
        lista.append((f"Parador_Luz_{tipo}_{i + 1}", pos))
    return lista


def todo(col, metros, rng):
    suelo(col, metros)
    bar(col, metros, rng)
    piezas(col, metros)
    arco(col, metros)
    alambrado(col, metros)
    surtidor(col, metros)
    terminal_p(col, metros)
    patio(col, metros, rng)
    campo(col, metros, rng)
    invisibles(col)
    return marcas()
