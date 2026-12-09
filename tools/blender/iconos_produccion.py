# Íconos de producción (rama Producción de los Envíos de Cacho). Los equipos grandes llegan en caja de cartón con
# el dibujo impreso; los aparatos sueltos son objetos.
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401
from iconos_muebles import W, mesa, _caja
from mathutils import Matrix, Vector

REACTOR = [("l", 0.3, 0.26, 0.3, 0.74, W), ("l", 0.7, 0.26, 0.7, 0.74, W),
           ("p", arco(0.5, 0.74, 0.2, 0, 180, 16), W), ("p", arco(0.5, 0.26, 0.2, 180, 360, 16), W),
           ("l", 0.3, 0.36, 0.7, 0.36, W * 0.7), ("l", 0.3, 0.64, 0.7, 0.64, W * 0.7),
           ("c", 0.5, 0.5, 0.07, W * 0.6), ("l", 0.5, 0.5, 0.54, 0.54, W * 0.4),
           ("l", 0.5, 0.94, 0.5, 0.99, W), ("l", 0.5, 0.97, 0.78, 0.97, W),
           ("l", 0.36, 0.1, 0.3, 0.02, W), ("l", 0.64, 0.1, 0.7, 0.02, W),
           ("l", 0.7, 0.45, 0.86, 0.45, W), ("l", 0.86, 0.45, 0.86, 0.3, W)]
LABORATORIO = mesa(0.46) + [("p", [(0.2, 0.9), (0.2, 0.78), (0.1, 0.54), (0.38, 0.54), (0.28, 0.78), (0.28, 0.9)], W),
                            ("l", 0.14, 0.64, 0.34, 0.64, W * 0.5),
                            ("R", 0.46, 0.54, 0.62, 0.78, W), ("l", 0.46, 0.7, 0.62, 0.7, W * 0.5),
                            ("R", 0.7, 0.54, 0.76, 0.86, W * 0.7), ("R", 0.82, 0.54, 0.88, 0.8, W * 0.7),
                            ("l", 0.66, 0.6, 0.92, 0.6, W * 0.7)]
CONGELADOR = [("R", 0.2, 0.05, 0.8, 0.95, W), ("R", 0.28, 0.13, 0.72, 0.87, W * 0.7)] + \
             [("l", 0.28, v, 0.72, v, W * 0.6) for v in (0.31, 0.5, 0.69)] + \
             [("l", 0.76, 0.55, 0.76, 0.75, W)]
CULTIVO = mesa(0.42) + [("l", 0.5, 0.48, 0.5, 0.96, W * 0.8)] + \
          [("e", 0.5 + s * 0.085, 0.58 + k * 0.11 + (0.03 if s > 0 else 0), 0.085, 0.032, -s * 35)
           for k in range(3) for s in (-1, 1)] + [("e", 0.5, 0.95, 0.03, 0.06, 0)] + \
          [("F", 0.12, 0.48, 0.28, 0.6), ("F", 0.72, 0.48, 0.88, 0.6), ("l", 0.2, 0.6, 0.2, 0.72, W * 0.6),
           ("l", 0.8, 0.6, 0.8, 0.72, W * 0.6), ("e", 0.16, 0.74, 0.05, 0.02, 30), ("e", 0.84, 0.74, 0.05, 0.02, -30)]


# ================================================================ objetos sueltos

def _aletas(col, centro, radio, largo, mat, n=28):
    """Aletas de refrigeración a lo largo de X alrededor de un cilindro."""
    for k in range(n):
        a = 2 * math.pi * k / n
        caja(col, "Aleta", (centro[0], centro[1] + radio * math.cos(a), centro[2] + radio * math.sin(a)),
             (largo, 0.022, 0.06), mat, bisel=0.006, giro=(math.degrees(a), 0, 0))


def _motor(col, centro, radio, largo, pintura):
    """Motor eléctrico a lo largo de X: carcasa con aletas, tapas, ventilador atrás con rejilla y eje."""
    x, y, z = centro
    cilindro(col, "Carcasa", centro, radio, largo, pintura, eje="X", lados=48, bisel=0.02)
    _aletas(col, centro, radio, largo * 0.86, pintura)
    cilindro(col, "TapaFrente", (x - largo / 2 - 0.04, y, z), radio * 0.92, 0.1, pintura, eje="X", lados=48, bisel=0.03)
    cilindro(col, "Cubre", (x + largo / 2 + 0.07, y, z), radio * 1.02, 0.16, pintura, eje="X", lados=48, bisel=0.04)
    oscuro = mate("Rejilla", (0.01, 0.01, 0.01))
    for r in (0.3, 0.55, 0.8):
        torno(col, "Rejilla", [(radio * r, -0.006), (radio * r + 0.015, -0.006), (radio * r + 0.015, 0.006),
                                (radio * r, 0.006), (radio * r, -0.006)], oscuro, lados=48,
              tapas=False).rotation_euler = (0, math.radians(90), 0)
        [o for o in col.objects if o.name.startswith("Rejilla")][-1].location = (x + largo / 2 + 0.152, y, z)
    acero = metal("Eje", (0.65, 0.65, 0.68), 0.2)
    cilindro(col, "Eje", (x - largo / 2 - 0.16, y, z), radio * 0.14, 0.16, acero, eje="X", lados=24)
    caja(col, "Chaveta", (x - largo / 2 - 0.16, y, z + radio * 0.14), (0.12, 0.02, 0.02), acero)
    return acero


def motor_industrial(col):
    azul = brillante("Pintura", (0.02, 0.16, 0.42), rug=0.4, cantos=0.25)
    acero = _motor(col, (0, 0, 0.34), 0.28, 0.66, azul)
    for x in (-0.22, 0.22):
        caja(col, "Pata", (x, 0, 0.03), (0.14, 0.62, 0.06), azul, bisel=0.012)
        caja(col, "Soporte", (x, 0, 0.12), (0.1, 0.3, 0.14), azul, bisel=0.012)
    caja(col, "Bornera", (0.0, 0.0, 0.66), (0.22, 0.22, 0.12), azul, bisel=0.02)
    cilindro(col, "Prensa", (0.0, -0.13, 0.66), 0.035, 0.06, metal("Bronce", (0.6, 0.45, 0.15), 0.3), eje="Y", lados=6)
    caja(col, "Chapa", (0.0, -0.31, 0.34), (0.2, 0.004, 0.1), metal("Chapa", (0.7, 0.7, 0.72), 0.3))
    for k in range(3):
        caja(col, "Dato", (-0.02 + 0.0 * k, -0.313, 0.37 - k * 0.025), (0.14, 0.002, 0.008), mate("Dato", (0.05, 0.05, 0.05)))


def ventilador(col):
    """Ventilador de pie: base, caño, motor, aspas azules y rejilla de alambre."""
    gris = brillante("Gris", (0.32, 0.33, 0.35), rug=0.35)
    alambre = metal("Alambre", (0.55, 0.56, 0.6), 0.25)
    cilindro(col, "Base", (0, 0.1, 0.03), 0.34, 0.06, gris, lados=48, bisel=0.02)
    cilindro(col, "Cano", (0, 0.1, 0.45), 0.03, 0.84, alambre, lados=24)
    cilindro(col, "Regulador", (0, 0.1, 0.7), 0.045, 0.06, gris, lados=24, bisel=0.01)
    cilindro(col, "Motor", (0, 0.16, 1.0), 0.12, 0.22, gris, eje="Y", lados=48, bisel=0.04)
    cz, cy = 1.0, 0.02
    aspa_m = brillante("Aspa", (0.06, 0.22, 0.48), rug=0.25)
    for k in range(3):
        a = k * 120 + 15
        aspa = perfil(col, "Aspa", [(0.06, -0.06), (0.2, -0.1), (0.34, -0.06), (0.37, 0.04), (0.28, 0.1), (0.1, 0.06)],
                      0.012, aspa_m, bisel=0.004)
        aspa.location = (0, cy, cz)
        aspa.rotation_euler = (0, math.radians(a), 0)
    cilindro(col, "Centro", (0, cy - 0.02, cz), 0.07, 0.06, gris, eje="Y", lados=32, bisel=0.02)
    for r in (0.13, 0.26, 0.4):
        torno(col, "Aro", [(r, -0.005), (r + 0.012, 0.0), (r, 0.005), (r - 0.012, 0.0), (r, -0.005)], alambre, lados=64,
              tapas=False).rotation_euler = (math.radians(90), 0, 0)
        [o for o in col.objects if o.name.startswith("Aro")][-1].location = (0, cy - 0.05, cz)
    for k in range(16):
        a = 2 * math.pi * k / 16
        curva(col, "Rayo", [(0.07 * math.cos(a), cy - 0.05, cz + 0.07 * math.sin(a)),
                            (0.41 * math.cos(a), cy - 0.04, cz + 0.41 * math.sin(a)),
                            (0.42 * math.cos(a), cy + 0.08, cz + 0.42 * math.sin(a))], alambre, radio=0.005, orden=2)
    torno(col, "AroAtras", [(0.41, -0.006), (0.425, 0.0), (0.41, 0.006), (0.395, 0.0), (0.41, -0.006)], alambre,
          lados=64, tapas=False).rotation_euler = (math.radians(90), 0, 0)
    [o for o in col.objects if o.name.startswith("AroAtras")][-1].location = (0, cy + 0.08, cz)
    cilindro(col, "Logo", (0, cy - 0.055, cz), 0.04, 0.004, brillante("Logo", (0.7, 0.7, 0.72)), eje="Y", lados=32)


def balanza_de_precision(col):
    negro = brillante("Negro", (0.03, 0.03, 0.035), rug=0.3)
    acero = metal("Plato", (0.78, 0.78, 0.8), 0.3, gastado=(0.85, 0.85, 0.87), desgaste=0.0, rayas=False, parejo=True)
    caja(col, "Base", (0, 0, 0.05), (0.8, 0.8, 0.1), negro, bisel=0.03, segmentos=4)
    caja(col, "Plato", (0, 0.06, 0.115), (0.66, 0.6, 0.025), acero, bisel=0.008)
    caja(col, "Panel", (0, -0.34, 0.1), (0.7, 0.1, 0.02), negro, bisel=0.008, giro=(-20, 0, 0))
    caja(col, "Visor", (-0.12, -0.345, 0.112), (0.3, 0.06, 0.004),
         pantalla("Visor", (0.6, 0.75, 0.6), (0.4, 0.55, 0.4), 0.7), giro=(-20, 0, 0))
    t = texto(col, "Peso", "0.00 g", 0.04, (-0.12, -0.347, 0.116), mate("Digitos", (0.02, 0.03, 0.02)), negrita=True)
    t.rotation_euler = (math.radians(-20), 0, 0)
    for k in range(2):
        cilindro(col, "Boton", (0.14 + k * 0.1, -0.345, 0.115), 0.025, 0.012, brillante("Boton", (0.5, 0.5, 0.52)),
                 lados=24).rotation_euler = (math.radians(-20), 0, 0)


def evaporador(col):
    """Evaporador: bloque de aletas de aluminio con los caños de cobre en U a los costados."""
    alu = metal("Aluminio", (0.8, 0.81, 0.84), 0.45, gastado=(0.9, 0.9, 0.92), desgaste=0.2, rayas=False)
    chapa = metal("Chapa", (0.5, 0.52, 0.55), 0.35, gastado=(0.75, 0.75, 0.78))
    cobre = metal("Cobre", (0.75, 0.32, 0.12), 0.25, gastado=(0.95, 0.6, 0.4), desgaste=0.4)
    a = caja(col, "Aleta", (-0.48, 0, 0.2), (0.008, 0.3, 0.38), alu)
    fila(a, 40, (0.024, 0, 0))
    for x in (-0.52, 0.47):
        caja(col, "Lateral", (x, 0, 0.2), (0.025, 0.34, 0.42), chapa, bisel=0.006)
    for y in (-0.17, 0.17):
        for z in (0.0, 0.4):
            caja(col, "Larguero", (0.0, y, z), (1.0, 0.03, 0.03), chapa, bisel=0.004)
    for z in (0.08, 0.18, 0.28):
        for y0 in (-0.08,):
            curva(col, "Codo", [(-0.535, y0, z), (-0.6, y0, z), (-0.63, y0 + 0.08, z), (-0.6, y0 + 0.16, z),
                                (-0.535, y0 + 0.16, z)], cobre, radio=0.02, orden=4)
    for z in (0.13, 0.23):
        curva(col, "Codo", [(0.485, -0.08, z), (0.55, -0.08, z), (0.58, 0.0, z), (0.55, 0.08, z), (0.485, 0.08, z)],
              cobre, radio=0.02, orden=4)
    curva(col, "Entrada", [(0.485, -0.08, 0.33), (0.62, -0.08, 0.33), (0.7, -0.08, 0.38)], cobre, radio=0.022)
    curva(col, "Salida", [(0.485, 0.08, 0.06), (0.65, 0.08, 0.06), (0.72, 0.08, 0.02)], cobre, radio=0.022)


def termometro(col):
    """Termómetro industrial de aguja con el capilar enrollado y la sonda."""
    acero = metal("Acero", (0.68, 0.69, 0.72), 0.2, gastado=(0.9, 0.9, 0.92), desgaste=0.3)
    caja_ = torno(col, "Caja", [(0.0, 0.0), (0.3, 0.0), (0.31, 0.02), (0.31, 0.1), (0.29, 0.12), (0.27, 0.11),
                                (0.27, 0.03), (0.0, 0.03)], acero, lados=64)
    caja_.rotation_euler = (math.radians(90), 0, 0)
    caja_.location = (0, 0.06, 0.4)
    dial = cilindro(col, "Dial", (0, -0.045, 0.4), 0.27, 0.004, papel("Dial", (0.92, 0.92, 0.9)), eje="Y", lados=64)
    marcas = [("l", 0.5 + 0.42 * math.cos(math.radians(a)), 0.5 + 0.42 * math.sin(math.radians(a)),
               0.5 + (0.34 if k % 5 == 0 else 0.38) * math.cos(math.radians(a)),
               0.5 + (0.34 if k % 5 == 0 else 0.38) * math.sin(math.radians(a)), 0.018 if k % 5 == 0 else 0.008)
              for k, a in enumerate(range(225, -46, -9))]
    img = pictograma("Marcas", marcas)
    caja(col, "Marcas", (0, -0.048, 0.4), (0.5, 0.001, 0.5), calco("Marcas", img, (0.02, 0.02, 0.02), 0.5, 0.5,
                                                                    gastado=0.0))
    rojo = pictograma("Zona", [("p", arco(0.5, 0.5, 0.4, -45, 15, 10), 0.05)])
    caja(col, "Zona", (0, -0.0485, 0.4), (0.5, 0.001, 0.5), calco("Zona", rojo, (0.7, 0.03, 0.02), 0.5, 0.5,
                                                                  gastado=0.0))
    texto(col, "Unidad", "°C", 0.05, (0, -0.049, 0.3), mate("Unidad", (0.02, 0.02, 0.02)),
          negrita=True).rotation_euler = (math.radians(90), 0, 0)
    aguja = caja(col, "Aguja", (0.0, -0.055, 0.4), (0.4, 0.006, 0.018), brillante("Aguja", (0.75, 0.04, 0.02)))
    aguja.rotation_euler = (0, math.radians(-35), 0)
    aguja.data.transform(Matrix.Translation((0.12, 0, 0)))
    cilindro(col, "Eje", (0, -0.06, 0.4), 0.025, 0.012, mate("EjeNegro", (0.02, 0.02, 0.02)), eje="Y", lados=24)
    cilindro(col, "Vidrio", (0, -0.065, 0.4), 0.285, 0.008, vidrio("Vidrio", (0.95, 0.97, 1.0), 0.0), eje="Y", lados=64)
    cilindro(col, "Rosca", (0, 0.0, 0.08), 0.04, 0.08, metal("Bronce", (0.6, 0.45, 0.15), 0.3), lados=6)
    negro = goma("Capilar")
    puntos = [(0.0, 0.0, 0.06)]
    for k in range(30):
        a = k * 0.42
        r = 0.2 + 0.003 * k
        puntos.append((0.1 + r * math.cos(a) * 0.9, -0.22 + r * math.sin(a) * 0.5, 0.02 + 0.003 * (k % 7)))
    puntos += [(-0.2, -0.4, 0.02), (-0.45, -0.45, 0.02)]
    curva(col, "Capilar", puntos, negro, radio=0.012, orden=4)
    sonda = cilindro(col, "Sonda", (-0.72, -0.48, 0.03), 0.018, 0.5, acero, eje="X", lados=16)
    sonda.rotation_euler = (0, math.radians(90), math.radians(-8))
    cilindro(col, "Manguito", (-0.47, -0.45, 0.03), 0.03, 0.08, acero, eje="X", lados=16, bisel=0.008)


def bomba_de_agua(col):
    """Bomba de agua sobre su banco de madera: motor con aletas, voluta, manómetro y bocas de caño."""
    pintura = brillante("Pintura", (0.03, 0.24, 0.3), rug=0.4, cantos=0.3)
    _motor(col, (0.15, 0, 0.42), 0.24, 0.5, pintura)
    voluta = cilindro(col, "Voluta", (-0.32, 0, 0.42), 0.3, 0.2, pintura, eje="X", lados=48, bisel=0.05)
    cilindro(col, "Tapa", (-0.44, 0, 0.42), 0.2, 0.06, pintura, eje="X", lados=48, bisel=0.02)
    acero = metal("Acero", (0.62, 0.63, 0.66), 0.25)
    for k in range(8):
        a = 2 * math.pi * k / 8
        cilindro(col, "Bulon", (-0.47, 0.17 * math.cos(a), 0.42 + 0.17 * math.sin(a)), 0.018, 0.03, acero, eje="X",
                 lados=6)
    cilindro(col, "Entrada", (-0.55, 0, 0.42), 0.08, 0.2, acero, eje="X", lados=32, bisel=0.01)
    cilindro(col, "BridaE", (-0.65, 0, 0.42), 0.11, 0.03, acero, eje="X", lados=32, bisel=0.006)
    cilindro(col, "Salida", (-0.32, 0, 0.78), 0.07, 0.16, acero, lados=32, bisel=0.01)
    cilindro(col, "BridaS", (-0.32, 0, 0.87), 0.1, 0.03, acero, lados=32, bisel=0.006)
    # Manómetro
    cilindro(col, "Cuello", (-0.2, -0.2, 0.68), 0.015, 0.12, acero, lados=12)
    m = cilindro(col, "Manometro", (-0.2, -0.24, 0.78), 0.08, 0.05, acero, eje="Y", lados=48, bisel=0.01)
    cilindro(col, "Esfera", (-0.2, -0.266, 0.78), 0.068, 0.004, papel("Esfera", (0.92, 0.92, 0.9)), eje="Y", lados=48)
    agu = caja(col, "Aguja", (-0.2, -0.27, 0.78), (0.1, 0.004, 0.008), brillante("Roja", (0.75, 0.04, 0.02)))
    agu.rotation_euler = (0, math.radians(-50), 0)
    # Banco de madera
    madera_m = madera("Madera", (0.3, 0.16, 0.06), rug=0.7)
    for y in (-0.2, 0.2):
        caja(col, "Larguero", (0, y, 0.1), (1.1, 0.1, 0.08), madera_m, bisel=0.01)
    for x in (-0.45, 0.45):
        for y in (-0.2, 0.2):
            caja(col, "Pata", (x, y, 0.0), (0.08, 0.08, 0.16), madera_m, bisel=0.008)
    for x in (-0.32, -0.05, 0.3):
        caja(col, "Taco", (x, 0, 0.17), (0.12, 0.44, 0.05), madera_m, bisel=0.008)


def refrigerante(col):
    """Garrafa de gas refrigerante: cuerpo celeste, etiqueta con el copo, cuello y válvula verde."""
    cuerpo = brillante("Garrafa", (0.4, 0.62, 0.75), rug=0.25)
    torno(col, "Cuerpo", [(0.0, 0.0), (0.2, 0.0), (0.23, 0.04), (0.23, 0.72), (0.2, 0.82), (0.1, 0.9), (0.06, 0.91),
                          (0.0, 0.91)], cuerpo, lados=64)
    blanco = brillante("Blanco", (0.85, 0.86, 0.88), rug=0.3)
    torno(col, "Base", [(0.2, 0.0), (0.235, 0.0), (0.235, 0.08), (0.2, 0.08)], blanco, lados=64, tapas=False)
    cilindro(col, "Etiqueta", (0, 0, 0.42), 0.234, 0.34, papel("Etiqueta", (0.88, 0.88, 0.86)), lados=64)
    copo = []
    for k in range(6):
        a = math.radians(90 + 60 * k)
        copo.append(("l", 0.5, 0.5, 0.5 + 0.36 * math.cos(a), 0.5 + 0.36 * math.sin(a), 0.06))
        for t in (0.55, 0.8):
            for s in (-1, 1):
                b = a + s * math.radians(40)
                px, py = 0.5 + 0.36 * t * math.cos(a), 0.5 + 0.36 * t * math.sin(a)
                copo.append(("l", px, py, px + 0.12 * math.cos(b), py + 0.12 * math.sin(b), 0.045))
    img = pictograma("Copo", copo)
    cilindro(col, "Copo", (0.0, 0.0, 0.47), 0.2355, 0.2, calco("Copo", img, (0.02, 0.18, 0.5), 0.2, 0.2, gastado=0.0),
             lados=64).location = (0.0, 0.0, 0.47)
    texto(col, "Rotulo", "REFRI-22", 0.05, (0, -0.237, 0.3), mate("Rotulo", (0.02, 0.1, 0.35)),
          negrita=True).rotation_euler = (math.radians(90), 0, 0)
    acero = metal("Valvula", (0.65, 0.65, 0.68), 0.2)
    cilindro(col, "Cuello", (0, 0, 0.95), 0.045, 0.1, acero, lados=24)
    cilindro(col, "Salida", (0.07, 0, 0.97), 0.02, 0.1, acero, eje="X", lados=16)
    verde = brillante("Verde", (0.03, 0.4, 0.12), rug=0.3)
    torno(col, "Volante", [(0.08, -0.012), (0.095, 0.0), (0.08, 0.012), (0.065, 0.0), (0.08, -0.012)], verde, lados=48,
          tapas=False).location = (0, 0, 1.04)
    for k in range(3):
        caja(col, "Rayo", (0, 0, 1.04), (0.16, 0.016, 0.012), verde, giro=(0, 0, k * 60))
    cilindro(col, "Tapita", (0, 0, 1.05), 0.025, 0.03, verde, lados=24)


def convertidor(col):
    """Convertidor químico: cuerpo redondo de acero con tapa abulonada y dos caños con uniones azules."""
    acero = metal("Acero", (0.78, 0.79, 0.82), 0.38, gastado=(0.92, 0.92, 0.94), desgaste=0.3)
    cuerpo = torno(col, "Cuerpo", [(0.0, 0.0), (0.36, 0.0), (0.38, 0.03), (0.38, 0.18), (0.34, 0.24), (0.2, 0.29),
                                   (0.0, 0.3)], acero, lados=64)
    cuerpo.rotation_euler = (math.radians(90), 0, 0)
    cuerpo.location = (0, 0.15, 0.45)
    for k in range(12):
        a = 2 * math.pi * k / 12
        cilindro(col, "Bulon", (0.34 * math.cos(a), 0.135, 0.45 + 0.34 * math.sin(a)), 0.02, 0.03, acero, eje="Y",
                 lados=6)
    for k, txt in enumerate(("Q-50", "BAR")):
        texto(col, "Grabado", txt, 0.05, (0.0, -0.152, 0.5 - k * 0.08), mate("Grabado", (0.3, 0.31, 0.33)),
              negrita=True).rotation_euler = (math.radians(90 + 0), 0, 0)
    azul = brillante("Union", (0.04, 0.2, 0.55), rug=0.3)
    for (x0, z0), (dx, dz) in (((-0.25, 0.2), (-0.35, -0.2)), ((0.38, 0.45), (0.35, 0.0))):
        p0 = Vector((x0, 0.0, z0))
        p1 = p0 + Vector((dx, 0, dz))
        d = (p1 - p0)
        caño = cilindro(col, "Cano", tuple((p0 + p1) / 2), 0.06, d.length, acero, lados=32)
        caño.rotation_euler = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_euler()
        u = cilindro(col, "Union", tuple(p0 + d * 0.75), 0.085, 0.1, azul, lados=6, bisel=0.01)
        u.rotation_euler = caño.rotation_euler
        r = cilindro(col, "Rosca", tuple(p1), 0.07, 0.06, acero, lados=32, bisel=0.01)
        r.rotation_euler = caño.rotation_euler


def lampara_uv(col):
    """Lámpara UV de cultivo: reflector de chapa con tubos violetas encendidos, sobre un soporte."""
    chapa = metal("Chapa", (0.18, 0.18, 0.2), 0.35, gastado=(0.5, 0.5, 0.52))
    espejo = metal("Espejo", (0.75, 0.75, 0.78), 0.15, rayas=False)
    caja(col, "Fondo", (0, 0.08, 0.5), (0.9, 0.03, 0.6), espejo, bisel=0.01)
    for x in (-0.46, 0.46):
        perfil(col, "Lateral", [(0.0, 0.18), (0.0, 0.82), (-0.14, 0.78), (-0.14, 0.22)], 0.03, chapa,
               bisel=0.006).location = (x, 0.0, 0.0)
    for z in (0.17, 0.83):
        caja(col, "Ala", (0, 0.02, z), (0.94, 0.16, 0.025), chapa, bisel=0.006)
    caja(col, "Lomo", (0, 0.11, 0.5), (0.94, 0.04, 0.66), chapa, bisel=0.01)
    luz = pantalla("UV", (0.75, 0.25, 1.0), (0.75, 0.25, 1.0), 6.0)
    for k in range(6):
        z = 0.25 + k * 0.1
        cilindro(col, "Tubo", (0, -0.02, z), 0.025, 0.84, luz, eje="X", lados=24)
        for x in (-0.43, 0.43):
            cilindro(col, "Zocalo", (x, -0.02, z), 0.032, 0.04, mate("Zocalo", (0.85, 0.85, 0.85)), eje="X", lados=24)
    for x in (-0.3, 0.3):
        caja(col, "Brazo", (x, 0.2, 0.12), (0.04, 0.04, 0.3), chapa, bisel=0.006, giro=(30, 0, 0))
    caja(col, "Pie", (0, 0.3, -0.02), (0.8, 0.2, 0.04), chapa, bisel=0.008)
    curva(col, "Cable", [(0.4, 0.14, 0.3), (0.55, 0.2, 0.15), (0.6, 0.1, 0.0), (0.7, -0.1, -0.02)], goma("Cable"),
          radio=0.012)


# Fotos de los planos: fondo y capas (trazos, color) en coordenadas 0..1 de la foto
LAB_ADENTRO = [(0.32, 0.34, 0.33),
               ([("F", 0, 0, 1, 0.32)], (0.16, 0.13, 0.1)),
               ([("F", 0.08, 0.3, 0.92, 0.38), ("F", 0.12, 0.0, 0.16, 0.3), ("F", 0.84, 0.0, 0.88, 0.3)],
                (0.05, 0.05, 0.06)),
               ([("R", 0.62, 0.38, 0.8, 0.82, 0.03), ("F", 0.62, 0.38, 0.8, 0.82)], (0.55, 0.57, 0.6)),
               ([("e", 0.24, 0.47, 0.07, 0.08, 0), ("F", 0.225, 0.5, 0.255, 0.62), ("e", 0.42, 0.46, 0.05, 0.07, 0),
                 ("F", 0.41, 0.48, 0.43, 0.58)], (0.15, 0.8, 0.25)),
               ([("e", 0.24, 0.72, 0.08, 0.06, 0), ("e", 0.3, 0.82, 0.1, 0.06, 0), ("e", 0.22, 0.92, 0.12, 0.05, 0)],
                (0.85, 0.88, 0.86))]
LAB_AFUERA = [(0.35, 0.55, 0.8),
              ([("F", 0, 0, 1, 0.3)], (0.25, 0.4, 0.12)),
              ([("F", 0.2, 0.22, 0.8, 0.62), ("p", [(0.14, 0.6), (0.5, 0.86), (0.86, 0.6)], 0.06)], (0.55, 0.45, 0.35)),
              ([("F", 0.43, 0.22, 0.57, 0.46), ("F", 0.26, 0.38, 0.38, 0.5), ("F", 0.62, 0.38, 0.74, 0.5)],
               (0.12, 0.1, 0.1))]
CULTIVO_ADENTRO = [(0.08, 0.07, 0.1),
                   ([("F", 0.05, 0.86, 0.95, 0.94)], (0.8, 0.35, 1.0)),
                   ([("F", 0, 0, 1, 0.2)], (0.2, 0.17, 0.15)),
                   ([("e", 0.1 + k * 0.16, 0.42 + 0.06 * (k % 2), 0.08, 0.16, 0) for k in range(6)], (0.15, 0.6, 0.12)),
                   ([("F", 0.05 + k * 0.16, 0.18, 0.15 + k * 0.16, 0.3) for k in range(6)], (0.35, 0.18, 0.08))]
CULTIVO_PLANTA = [(0.2, 0.15, 0.25),
                  ([("l", 0.5, 0.1, 0.5, 0.9, 0.03)] + [("e", 0.5 + s * 0.15, 0.3 + k * 0.18, 0.16, 0.05, -s * 30)
                                                        for k in range(4) for s in (-1, 1)], (0.2, 0.65, 0.15)),
                  ([("F", 0.35, 0.0, 0.65, 0.14)], (0.4, 0.2, 0.08))]
PLANO_LAB = [("R", 0.15, 0.15, 0.85, 0.85, 0.02), ("R", 0.2, 0.2, 0.55, 0.45, 0.012), ("R", 0.6, 0.2, 0.8, 0.6, 0.012),
             ("c", 0.35, 0.65, 0.1, 0.012), ("l", 0.15, 0.7, 0.05, 0.7, 0.012)]
PLANO_CULTIVO = [("R", 0.15, 0.15, 0.85, 0.85, 0.02)] + [("R", 0.22, 0.22 + k * 0.15, 0.78, 0.3 + k * 0.15, 0.01)
                                                         for k in range(4)]


OBJETOS = {
    "reactor": _caja(REACTOR, "S"),
    "reactor_epico": _caja(REACTOR, "M"),
    "reactor_legendario": _caja(REACTOR, "L"),
    "mesa_de_laboratorio": _caja(LABORATORIO, franja=(0.0, 0.22, 0.4)),
    "congelador_industrial": _caja(CONGELADOR, "S"),
    "congelador_industrial_epico": _caja(CONGELADOR, "M"),
    "congelador_industrial_legendario": _caja(CONGELADOR, "L"),
    "mesa_de_cultivo": _caja(CULTIVO, franja=(0.08, 0.3, 0.03)),
    "laboratorio_quimico": (lambda c: planos(c, PLANO_LAB, [(LAB_AFUERA, (0.2, 0.15, 0.03), (0, 0, -12)),
                                                            (LAB_ADENTRO, (-0.05, -0.05, 0.04), (0, 0, 10))]),
                            (0, 0, -8), 0, 55),
    "cuarto_de_cultivo": (lambda c: planos(c, PLANO_CULTIVO, [(CULTIVO_PLANTA, (0.2, 0.15, 0.03), (0, 0, -12)),
                                                              (CULTIVO_ADENTRO, (-0.05, -0.05, 0.04), (0, 0, 10))]),
                          (0, 0, -8), 0, 55),
    "motor_industrial": (motor_industrial, (0, 0, -32), 10, 22),
    "ventilador": (ventilador, (0, 0, -22), 8, 14),
    "balanza_de_precision": (balanza_de_precision, (0, 0, -22), 8, 38),
    "evaporador_mejorado": (evaporador, (0, 0, -25), 8, 32),
    "termometro_industrial": (termometro, (0, 0, -12), 6, 34),
    "bomba_de_agua": (bomba_de_agua, (0, 0, -32), 10, 22),
    "refrigerante_de_calidad": (refrigerante, (0, -18, -15), 8, 14),
    "convertidor_quimico": (convertidor, (0, 0, -18), 8, 18),
    "lampara_uv": (lampara_uv, (0, 0, -25), 10, 18),
}
