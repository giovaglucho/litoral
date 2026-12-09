# Íconos de la familia armas. Cada entrada de OBJETOS: id -> (función que modela, giro, azimut y elevación de la cámara).
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


def pistola(col, mk=1):
    """Pistola Biguá: corredera de acero pavonado, armazón de polímero con empuñadura granulada."""
    acero = metal("Pavonado", (0.26, 0.26, 0.27), 0.3, gastado=(0.42, 0.42, 0.43), desgaste=0.5)
    piezas = metal("PiezasAcero", (0.05, 0.05, 0.052), 0.3, gastado=(0.5, 0.5, 0.5), desgaste=0.3, rayas=False)
    armazon = polimero("Polimero", (0.04, 0.04, 0.043), 520.0, 0.58, granulado_hasta=0.0)
    blanco = polimero("Punto", (0.85, 0.85, 0.8), 0.0, 0.4)
    negro = polimero("Hueco", (0.004, 0.004, 0.004), 0.0, 0.9)

    corredera = perfil(col, "Corredera", [(-0.47, 0.17), (0.48, 0.17), (0.48, 0.305), (0.455, 0.33), (-0.445, 0.33),
                                          (-0.47, 0.305)], 0.13, acero, bisel=0.01)
    # Estrías de atrás y de adelante, a los dos lados
    for lado, y in (("Izq", -0.073), ("Der", 0.073)):
        e = caja(col, "EstriaAtras" + lado, (0.315, y, 0.255), (0.012, 0.03, 0.13), acero)
        fila(e, 9, (0.02, 0, 0))
        cortar(corredera, e)
        e2 = caja(col, "EstriaAdelante" + lado, (-0.405, y, 0.265), (0.01, 0.03, 0.1), acero)
        fila(e2, 4, (0.02, 0, 0))
        cortar(corredera, e2)
    cortar(corredera, caja(col, "Ventana", (0.06, -0.07, 0.31), (0.2, 0.05, 0.08), acero))
    cortar(corredera, cilindro(col, "Boca", (-0.48, 0, 0.255), 0.03, 0.05, acero, eje="X"))
    # Cañón que se ve por la ventana y en la boca
    cilindro(col, "Canon", (-0.12, 0, 0.255), 0.034, 0.66, piezas, eje="X")
    cilindro(col, "Anima", (-0.455, 0, 0.255), 0.017, 0.012, negro, eje="X")
    # Miras: alza con muesca y guión con punto blanco
    alza = caja(col, "Alza", (0.43, 0, 0.345), (0.05, 0.1, 0.035), piezas, bisel=0.005)
    cortar(alza, caja(col, "Muesca", (0.43, 0, 0.36), (0.07, 0.022, 0.03), piezas))
    caja(col, "Guion", (-0.42, 0, 0.343), (0.03, 0.025, 0.03), piezas, bisel=0.004)
    cilindro(col, "PuntoGuion", (-0.42, 0.0, 0.352), 0.006, 0.026, blanco, eje="Y", lados=16)
    for y in (-0.03, 0.03):
        cilindro(col, "PuntoAlza", (0.43, y, 0.352), 0.005, 0.042, blanco, eje="X", lados=16)

    # Armazón: guardamonte, cola de castor y empuñadura inclinada con apoyo para los dedos
    contorno = [(-0.44, 0.175), (0.47, 0.175), (0.47, 0.15), (0.505, 0.13), (0.485, 0.1), (0.44, 0.075),
                (0.53, -0.36), (0.52, -0.395), (0.245, -0.395), (0.232, -0.35), (0.195, -0.295), (0.205, -0.24),
                (0.172, -0.175), (0.185, -0.12), (0.155, -0.055), (0.15, 0.015), (0.11, 0.03), (-0.1, 0.03),
                (-0.14, 0.06), (-0.15, 0.1), (-0.44, 0.1)]
    marco = perfil(col, "Armazon", contorno, 0.112, armazon, bisel=0.012)
    cortar(marco, perfil(col, "Guarda", [(0.12, 0.062), (-0.075, 0.062), (-0.105, 0.085), (-0.1, 0.14), (0.12, 0.14),
                                         (0.14, 0.1)], 0.3, armazon))
    riel = caja(col, "Riel", (-0.3, 0, 0.085), (0.025, 0.2, 0.035), armazon)
    fila(riel, 3, (0.055, 0, 0))
    cortar(marco, riel)
    caja(col, "BaseCargador", (0.385, 0, -0.41), (0.29, 0.1, 0.035), piezas, bisel=0.008)
    # Cola del disparador con su seguro
    perfil(col, "Disparador", [(0.075, 0.13), (0.1, 0.13), (0.085, 0.09), (0.055, 0.055), (0.04, 0.062), (0.065, 0.095)],
           0.03, armazon, bisel=0.006)
    perfil(col, "Seguro", [(0.068, 0.1), (0.078, 0.1), (0.07, 0.07), (0.061, 0.072)], 0.034, piezas)
    # Retén de la corredera, palanca de desarme, pernos y botón del cargador
    caja(col, "Reten", (0.17, -0.06, 0.155), (0.16, 0.012, 0.022), piezas, bisel=0.004)
    caja(col, "Desarme", (-0.02, -0.06, 0.14), (0.05, 0.012, 0.028), piezas, bisel=0.004)
    for x, z in ((0.0, 0.12), (0.27, 0.13), (0.4, 0.11)):
        cilindro(col, "Perno", (x, -0.057, z), 0.011, 0.008, piezas, eje="Y", lados=20)
    caja(col, "Boton", (0.175, -0.06, 0.0), (0.04, 0.012, 0.04), piezas, bisel=0.006)
    if mk >= 2:
        silenciador(col, -0.48, 0.255, 0.06, 0.55)
    if mk >= 3:
        linterna(col, -0.3, 0.06, {"liso": armazon})


# ================================================================ kit de armas
# Todas de perfil: caño hacia -X (izquierda), culata hacia +X, el ancho en Y. Las piezas se dibujan con contornos
# (x, z) extruidos; las versiones II y III suman accesorios arriba del riel o en la boca.

def _m():
    """Materiales compartidos de las armas (se crean una vez por ícono)."""
    return {
        "acero": metal("Acero", (0.2, 0.2, 0.21), 0.3, gastado=(0.45, 0.45, 0.46), desgaste=0.55),
        "oscuro": metal("AceroOscuro", (0.06, 0.06, 0.065), 0.32, gastado=(0.38, 0.38, 0.4), desgaste=0.45),
        "poli": polimero("Poli", (0.035, 0.035, 0.038), 520.0, 0.6),
        "liso": polimero("Liso", (0.035, 0.035, 0.038), 0.0, 0.5),
        "madera": madera("Madera"),
        "tan": polimero("Arena", (0.35, 0.25, 0.13), 0.0, 0.55),
        "negro": polimero("Hueco", (0.004, 0.004, 0.004), 0.0, 0.9),
        "vidrio": vidrio("Lente", (0.55, 0.75, 0.9), 0.0),
    }


def P(col, nombre, puntos, grosor, mat, bisel=0.008, y=0.0):
    """Contorno de perfil (x, z) extruido en Y."""
    return perfil(col, nombre, puntos, grosor, mat, centro=y, bisel=bisel, segmentos=2)


def cano(col, x0, x1, z, r, mat, nombre="Cano", lados=24):
    return cilindro(col, nombre, ((x0 + x1) / 2, 0, z), r, abs(x1 - x0), mat, eje="X", lados=lados, bisel=r * 0.15)


def boca(col, x, z, r, m):
    """Apagallamas ranurado al final del caño."""
    b = cilindro(col, "Apagallamas", (x - 0.04, 0, z), r * 1.35, 0.09, m["oscuro"], eje="X", lados=24, bisel=0.004)
    for k in range(3):
        cortar(b, caja(col, "Ranura", (x - 0.05, 0, z + r * 1.1), (0.05, 0.3, 0.012), m["oscuro"], giro=(k * 60, 0, 0)))
    cilindro(col, "Anima", (x - 0.086, 0, z), r * 0.55, 0.004, m["negro"], eje="X", lados=16)


def riel(col, x0, x1, z, m, ancho=0.07):
    """Riel picatinny: base con dientes."""
    caja(col, "Riel", ((x0 + x1) / 2, 0, z), (abs(x1 - x0), ancho, 0.025), m["oscuro"], bisel=0.004)
    n = max(2, int(abs(x1 - x0) / 0.04))
    d = caja(col, "Diente", (min(x0, x1) + 0.02, 0, z + 0.02), (0.022, ancho, 0.018), m["oscuro"], bisel=0.003)
    fila(d, n, (abs(x1 - x0) / n, 0, 0))


def guardamonte(col, x, z, m, mat=None, largo=0.16):
    """Guardamonte (aro abajo del cajón) y cola del disparador."""
    mat = mat or m["poli"]
    P(col, "Guardamonte", [(x - largo, z), (x - largo + 0.01, z - 0.1), (x - 0.02, z - 0.11), (x + 0.02, z - 0.08),
                           (x + 0.02, z), (x, z), (x, z - 0.075), (x - largo + 0.03, z - 0.08), (x - largo + 0.025, z)],
      0.04, mat, bisel=0.006)
    P(col, "Cola", [(x - 0.075, z), (x - 0.05, z), (x - 0.06, z - 0.06), (x - 0.085, z - 0.07), (x - 0.09, z - 0.05)],
      0.025, m["oscuro"], bisel=0.004)


def empunadura(col, x, z, m, mat=None, alto=0.3, inclinacion=0.1, ancho=0.1):
    """Empuñadura de pistola, inclinada hacia atrás, con apoyo para los dedos."""
    mat = mat or m["poli"]
    i = inclinacion
    P(col, "Empunadura", [(x - 0.06, z), (x + 0.06, z), (x + 0.07 + i, z - alto), (x - 0.04 + i, z - alto - 0.01),
                          (x - 0.055 + i * 0.6, z - alto * 0.6), (x - 0.045 + i * 0.4, z - alto * 0.45),
                          (x - 0.06 + i * 0.25, z - alto * 0.25)], ancho, mat, bisel=0.014)


def cargador(col, x, z, m, largo=0.32, ancho=0.1, curva_=0.0, mat=None, grosor=0.07):
    """Cargador: recto o curvo (curva_ > 0 se va hacia adelante)."""
    mat = mat or m["oscuro"]
    n = 8
    izq, der = [], []
    for k in range(n + 1):
        t = k / n
        dx = -curva_ * t * t
        zz = z - largo * t
        izq.append((x - ancho / 2 + dx, zz))
        der.append((x + ancho / 2 + dx - 0.01 * t, zz))
    P(col, "Cargador", izq + list(reversed(der)), grosor, mat, bisel=0.008)
    fin = izq[-1]
    caja(col, "BaseCargador", (fin[0] + ancho / 2 - 0.005, 0, fin[1] - 0.012), (ancho + 0.02, grosor + 0.01, 0.03),
         mat, bisel=0.006)
    for k in range(3):  # nervios
        t = 0.25 + k * 0.2
        caja(col, "Nervio", (x + (-curva_ * t * t), -grosor / 2 - 0.001, z - largo * t), (ancho * 0.6, 0.004, 0.012),
             mat, bisel=0.002)


def tambor(col, x, z, m, r=0.17):
    """Cargador de tambor."""
    d = cilindro(col, "Tambor", (x, 0, z - r - 0.04), r, 0.13, m["liso"], eje="Y", lados=48, bisel=0.02)
    cilindro(col, "TamborTapa", (x, -0.068, z - r - 0.04), r * 0.55, 0.01, m["oscuro"], eje="Y", lados=32)
    caja(col, "TamborCuello", (x, 0, z - 0.05), (0.09, 0.07, 0.1), m["liso"], bisel=0.01)


def mira_punto(col, x, z, m):
    """Mira de punto rojo sobre el riel."""
    caja(col, "MiraBase", (x, 0, z + 0.02), (0.12, 0.07, 0.03), m["oscuro"], bisel=0.006)
    t = cilindro(col, "MiraTubo", (x, 0, z + 0.085), 0.045, 0.12, m["liso"], eje="X", lados=32, bisel=0.008)
    cilindro(col, "MiraLente", (x - 0.062, 0, z + 0.085), 0.035, 0.004, pantalla("Rojo", (0.9, 0.15, 0.05),
                                                                              (0.5, 0.05, 0.02), 1.2), eje="X")
    caja(col, "MiraPerilla", (x + 0.01, -0.05, z + 0.085), (0.03, 0.02, 0.03), m["oscuro"], bisel=0.005)


def mira_larga(col, x, z, m, largo=0.42):
    """Mira telescópica: tubo, campanas y torretas, sobre dos anillas."""
    for dx in (-largo * 0.22, largo * 0.22):
        caja(col, "Anilla", (x + dx, 0, z + 0.04), (0.04, 0.06, 0.06), m["oscuro"], bisel=0.006)
    cano(col, x - largo / 2 + 0.08, x + largo / 2 - 0.08, z + 0.1, 0.03, m["liso"], "Tubo", 32)
    torno(col, "Objetivo", [(0.03, 0.0), (0.055, 0.06), (0.055, 0.11), (0.0, 0.11)], m["liso"],
          lados=32).rotation_euler = (0, math.radians(-90), 0)
    [o for o in col.objects if o.name.startswith("Objetivo")][-1].location = (x - largo / 2 + 0.08, 0, z + 0.1)
    torno(col, "Ocular", [(0.03, 0.0), (0.045, 0.04), (0.045, 0.09), (0.0, 0.09)], m["liso"],
          lados=32).rotation_euler = (0, math.radians(90), 0)
    [o for o in col.objects if o.name.startswith("Ocular")][-1].location = (x + largo / 2 - 0.08, 0, z + 0.1)
    cilindro(col, "LenteObj", (x - largo / 2 - 0.035, 0, z + 0.1), 0.048, 0.004, m["vidrio"], eje="X", lados=32)
    cilindro(col, "Torreta", (x, 0, z + 0.15), 0.025, 0.05, m["oscuro"], lados=24, bisel=0.004)
    cilindro(col, "TorretaLado", (x, -0.045, z + 0.1), 0.022, 0.04, m["oscuro"], eje="Y", lados=24, bisel=0.004)


def silenciador(col, x, z, r, largo, m=None):
    """Silenciador cilíndrico desde la boca (x) hacia la izquierda."""
    mat = (m or {}).get("liso") or polimero("Silenciador", (0.035, 0.035, 0.038), 0.0, 0.5)
    s = cilindro(col, "Silenciador", (x - largo / 2, 0, z), r, largo, mat, eje="X", lados=32, bisel=r * 0.25)
    for k in range(2):
        torno(col, "Anillo", [(r + 0.002, -0.006), (r + 0.002, 0.006)], metal("AnilloS", (0.15, 0.15, 0.16)),
              lados=32, tapas=False)
        a = [o for o in col.objects if o.name.startswith("Anillo")][-1]
        a.rotation_euler = (0, math.radians(90), 0)
        a.location = (x - largo * (0.15 + 0.7 * k), 0, z)


def linterna(col, x, z, m):
    cilindro(col, "Linterna", (x, -0.06, z), 0.03, 0.14, m["liso"], eje="X", lados=24, bisel=0.005)
    cilindro(col, "Foco", (x - 0.071, -0.06, z), 0.025, 0.004, pantalla("Foco", (1, 1, 0.9), (1, 1, 0.9), 2.0),
             eje="X", lados=24)


def empunadura_vertical(col, x, z, m):
    P(col, "Vertical", [(x - 0.04, z), (x + 0.04, z), (x + 0.035, z - 0.17), (x - 0.035, z - 0.17)], 0.06, m["poli"],
      bisel=0.012)


def bipode(col, x, z, m):
    caja(col, "BipodeBase", (x, 0, z - 0.02), (0.07, 0.07, 0.04), m["oscuro"], bisel=0.006)
    for lado in (-1, 1):
        pata = cilindro(col, "Pata", (x - 0.1, lado * 0.03, z - 0.17), 0.012, 0.32, m["oscuro"], lados=12)
        pata.rotation_euler = (math.radians(-12 * lado), math.radians(-25), 0)


def culata_alambre(col, x, z, m, largo=0.5, alto=0.16):
    """Culata plegable de alambre con cantonera."""
    for dz in (0.0, -alto):
        curva(col, "Alambre", [(x, -0.03, z + dz), (x + largo, -0.03, z + dz * 0.7 - 0.02)], m["oscuro"], radio=0.012,
              orden=2)
    caja(col, "Cantonera", (x + largo, 0, z - alto / 2), (0.03, 0.07, alto + 0.08), m["oscuro"], bisel=0.008)


def culata_tubo(col, x, z, m, mat=None, largo=0.45):
    """Tubo del amortiguador y culata regulable."""
    mat = mat or m["poli"]
    cano(col, x, x + largo * 0.8, z, 0.032, m["oscuro"], "TuboCulata")
    P(col, "Culata", [(x + largo * 0.35, z + 0.05), (x + largo, z + 0.06), (x + largo + 0.02, z - 0.2),
                      (x + largo - 0.06, z - 0.21), (x + largo * 0.55, z - 0.05), (x + largo * 0.35, z - 0.04)],
      0.075, mat, bisel=0.012)


def culata_fija(col, x, z, m, mat, largo=0.62, caida=0.1, alto=0.17):
    """Culata fija de madera o polímero, con la garganta y la cantonera."""
    P(col, "Culata", [(x, z + 0.03), (x + largo, z - caida + 0.02), (x + largo + 0.015, z - caida - alto),
                      (x + largo * 0.45, z - caida * 0.6 - alto * 0.55), (x + 0.12, z - 0.12), (x, z - 0.1)], 0.085,
      mat, bisel=0.016)
    caja(col, "Cantonera", (x + largo + 0.012, 0, z - caida - alto / 2 + 0.01), (0.025, 0.088, alto + 0.03),
         m["negro"], bisel=0.006)


def miras_hierro(col, x_alza, x_guion, z, m):
    caja(col, "Alza", (x_alza, 0, z + 0.03), (0.05, 0.05, 0.06), m["oscuro"], bisel=0.006)
    caja(col, "Guion", (x_guion, 0, z + 0.04), (0.03, 0.03, 0.08), m["oscuro"], bisel=0.004)


def extras(col, mk, m, boca_x, boca_z, riel_x, riel_z, r=0.032, larga=False, grip_x=None, cfg=None):
    """Accesorios de las versiones II y III según la configuración del arma."""
    cfg = cfg or {}
    for cosa in cfg.get(mk, ()):
        if cosa == "silenciador":
            silenciador(col, boca_x, boca_z, r * 1.7, 0.36 if not larga else 0.45, m)
        elif cosa == "punto":
            mira_punto(col, riel_x, riel_z, m)
        elif cosa == "larga":
            mira_larga(col, riel_x, riel_z, m)
        elif cosa == "linterna":
            linterna(col, boca_x + 0.25, boca_z - 0.03, m)
        elif cosa == "vertical" and grip_x is not None:
            empunadura_vertical(col, grip_x, boca_z - 0.06, m)
        elif cosa == "bipode":
            bipode(col, boca_x + 0.3, boca_z - 0.04, m)


# ================================================================ armas

def subfusil_avispa(col, mk=1):
    """Subfusil compacto de chapa: cajón cuadrado, cargador en la empuñadura y culata de alambre."""
    m = _m()
    P(col, "Cajon", [(-0.3, 0.0), (0.3, 0.0), (0.3, 0.2), (-0.26, 0.2), (-0.3, 0.17)], 0.1, m["acero"])
    caja(col, "Corredera", (0.0, 0, 0.215), (0.5, 0.06, 0.03), m["oscuro"], bisel=0.005)
    cilindro(col, "Manija", (0.12, 0, 0.255), 0.022, 0.04, m["oscuro"], lados=16)
    cano(col, -0.42, -0.3, 0.12, 0.03, m["oscuro"])
    for k in range(4):
        cilindro(col, "Rosca", (-0.33 - k * 0.025, 0, 0.12), 0.034, 0.008, m["oscuro"], eje="X", lados=24)
    P(col, "Empunadura", [(-0.12, 0.0), (0.0, 0.0), (0.01, -0.28), (-0.13, -0.28)], 0.09, m["acero"], bisel=0.01)
    cargador(col, -0.06, -0.26, m, largo=0.14 if mk < 3 else 0.32, ancho=0.1)
    guardamonte(col, -0.14, 0.0, m, m["acero"], largo=0.12)
    culata_alambre(col, 0.3, 0.18, m, largo=0.45, alto=0.13)
    extras(col, mk, m, -0.42, 0.12, 0.0, 0.23, r=0.03, cfg={2: ("silenciador",), 3: ("silenciador",)})


def halcon_45(col, mk=1):
    """Subfusil .45 de polímero: cajón largo con riel, cargador recto y culata plegable."""
    m = _m()
    P(col, "Cajon", [(-0.55, 0.02), (0.38, 0.02), (0.4, 0.22), (-0.38, 0.22), (-0.55, 0.16)], 0.11, m["liso"])
    for k in range(4):
        caja(col, "Ventila", (-0.48 + k * 0.05, -0.056, 0.1), (0.025, 0.004, 0.07), m["negro"])
    cano(col, -0.66, -0.55, 0.12, 0.03, m["oscuro"])
    riel(col, -0.3, 0.3, 0.235, m)
    miras_hierro(col, 0.32, -0.33, 0.24, m)
    cargador(col, -0.08, 0.02, m, largo=0.3, ancho=0.09, curva_=0.03)
    empunadura(col, 0.25, 0.02, m, alto=0.26)
    guardamonte(col, 0.2, 0.02, m)
    culata_alambre(col, 0.4, 0.2, m, largo=0.5, alto=0.16)
    extras(col, mk, m, -0.66, 0.12, 0.0, 0.25, grip_x=-0.42,
           cfg={2: ("punto",), 3: ("punto", "silenciador", "vertical")})


def escopeta_carancho(col, mk=1):
    """Escopeta de bombeo: caño largo con el tubo de cartuchos abajo, corredera de madera y culata."""
    m = _m()
    mad = m["madera"] if mk < 3 else m["poli"]
    cano(col, -1.05, 0.0, 0.13, 0.034, m["acero"])
    cano(col, -0.85, 0.0, 0.06, 0.03, m["acero"], "Tubo")
    cilindro(col, "Tapa", (-0.86, 0, 0.06), 0.034, 0.03, m["oscuro"], eje="X")
    P(col, "Bombeo", [(-0.68, 0.02), (-0.32, 0.02), (-0.32, 0.1), (-0.68, 0.1)], 0.09, mad, bisel=0.02)
    for k in range(6):
        caja(col, "Estria", (-0.62 + k * 0.05, -0.046, 0.06), (0.02, 0.004, 0.07), m["negro"])
    P(col, "Cajon", [(0.0, 0.03), (0.36, 0.03), (0.38, 0.12), (0.34, 0.18), (0.0, 0.18)], 0.1, m["acero"])
    caja(col, "Expulsion", (0.18, -0.051, 0.12), (0.14, 0.004, 0.05), m["negro"])
    guardamonte(col, 0.3, 0.03, m, m["acero"])
    cilindro(col, "Guion", (-1.02, 0, 0.17), 0.01, 0.03, m["oscuro"], lados=12)
    culata_fija(col, 0.36, 0.15, m, mad, largo=0.68, caida=0.12)
    if mk >= 2:  # portacartuchos al costado con cartuchos rojos
        caja(col, "Porta", (0.16, -0.055, 0.08), (0.2, 0.01, 0.07), m["poli"], bisel=0.004)
        for k in range(4):
            cilindro(col, "Cartucho", (0.09 + k * 0.045, -0.07, 0.08), 0.017, 0.07,
                     brillante("Cartucho", (0.55, 0.04, 0.03)), lados=16)
    if mk >= 3:
        riel(col, 0.02, 0.3, 0.19, m)
        mira_punto(col, 0.16, 0.2, m)


def fusil_chaja(col, mk=1):
    """Fusil de asalto con madera: cajón estampado, guardamanos y culata de madera, cargador curvo."""
    m = _m()
    mad = m["madera"]
    P(col, "Cajon", [(-0.1, 0.02), (0.5, 0.02), (0.52, 0.17), (-0.1, 0.17)], 0.1, m["acero"])
    P(col, "Tapa", [(-0.08, 0.17), (0.5, 0.17), (0.48, 0.21), (-0.04, 0.21)], 0.09, m["acero"], bisel=0.01)
    P(col, "Guardamanos", [(-0.52, 0.04), (-0.1, 0.04), (-0.1, 0.15), (-0.5, 0.15)], 0.1, mad, bisel=0.018)
    P(col, "TapaGas", [(-0.5, 0.15), (-0.1, 0.15), (-0.12, 0.2), (-0.48, 0.2)], 0.07, mad, bisel=0.012)
    cano(col, -0.98, -0.5, 0.1, 0.028, m["oscuro"])
    caja(col, "BloqueGuion", (-0.86, 0, 0.15), (0.05, 0.05, 0.12), m["oscuro"], bisel=0.006)
    boca(col, -0.98, 0.1, 0.028, m)
    caja(col, "Palanca", (0.25, -0.06, 0.13), (0.2, 0.01, 0.025), m["oscuro"], bisel=0.004)
    cargador(col, 0.02, 0.02, m, largo=0.34, ancho=0.11, curva_=0.12,
             mat=m["oscuro"] if mk < 3 else brillante("Bakelita", (0.25, 0.06, 0.02), 0.4))
    empunadura(col, 0.38, 0.02, m, mat=mad if mk < 3 else m["poli"], alto=0.24)
    guardamonte(col, 0.3, 0.02, m, m["acero"], largo=0.14)
    culata_fija(col, 0.52, 0.16, m, mad, largo=0.62, caida=0.08)
    if mk >= 2:
        caja(col, "Montura", (0.2, -0.055, 0.15), (0.24, 0.01, 0.05), m["oscuro"])
        mira_punto(col, 0.2, 0.21, m)
    if mk >= 3:
        silenciador(col, -0.98, 0.1, 0.05, 0.38, m)


def revolver_lechuza(col, mk=1):
    """Revólver de caño largo: armazón con la ventana del tambor, tambor estriado que asoma, caño con
    cubre-eyector, martillo y cachas de madera que siguen la curva del armazón."""
    m = _m()
    acero = metal("AceroClaro", (0.34, 0.34, 0.36), 0.22, gastado=(0.7, 0.7, 0.72), desgaste=0.5)
    # Armazón: puente arriba, ventana para el tambor, cola que baja a la cacha
    marco = P(col, "Armazon", [(-0.06, 0.04), (0.2, 0.04), (0.26, 0.0), (0.33, 0.03), (0.36, 0.12), (0.34, 0.24),
                               (0.27, 0.3), (-0.06, 0.3)], 0.08, acero, bisel=0.01)
    cortar(marco, caja(col, "Ventana", (0.08, 0, 0.165), (0.26, 0.3, 0.17), acero))
    # Tambor más ancho que el armazón, con estrías y su eje
    tambor_m = metal("Tambor", (0.24, 0.24, 0.26), 0.25, gastado=(0.62, 0.62, 0.64), desgaste=0.6)
    t = cilindro(col, "Tambor", (0.08, 0, 0.165), 0.11, 0.25, tambor_m, eje="X", lados=48, bisel=0.02)
    for k in range(6):
        a = k * math.pi / 3
        cortar(t, cilindro(col, "Estria", (0.08, 0.125 * math.cos(a), 0.165 + 0.125 * math.sin(a)), 0.035, 0.18,
                           tambor_m, eje="X", lados=16))
    # Caño con costilla ventilada arriba y cubre-eyector abajo
    cano(col, -0.62, -0.06, 0.24, 0.036, acero)
    P(col, "Costilla", [(-0.62, 0.26), (-0.06, 0.26), (-0.06, 0.3), (-0.6, 0.3)], 0.035, acero, bisel=0.006)
    for k in range(6):
        caja(col, "Hueco", (-0.55 + k * 0.08, 0, 0.285), (0.04, 0.04, 0.02), m["negro"])
    P(col, "Eyector", [(-0.6, 0.13), (-0.06, 0.13), (-0.06, 0.21), (-0.6, 0.21), (-0.62, 0.17)], 0.06, acero,
      bisel=0.012)
    cilindro(col, "Anima", (-0.622, 0, 0.24), 0.018, 0.004, m["negro"], eje="X", lados=16)
    P(col, "Guion", [(-0.6, 0.3), (-0.52, 0.3), (-0.55, 0.35), (-0.59, 0.35)], 0.02, acero, bisel=0.004)
    P(col, "Martillo", [(0.3, 0.26), (0.36, 0.36), (0.41, 0.36), (0.39, 0.32), (0.35, 0.22)], 0.03, m["oscuro"],
      bisel=0.006)
    P(col, "Seguro", [(0.08, 0.04), (0.14, 0.04), (0.12, 0.02), (0.08, 0.02)], 0.1, acero, bisel=0.004)
    guardamonte(col, 0.22, 0.04, m, acero, largo=0.16)
    # Cacha de madera con medallón
    P(col, "Cacha", [(0.25, 0.02), (0.36, 0.08), (0.42, -0.06), (0.47, -0.27), (0.42, -0.33), (0.32, -0.33),
                     (0.27, -0.2), (0.24, -0.06)], 0.11, m["madera"], bisel=0.025)
    cilindro(col, "Medallon", (0.36, -0.058, -0.12), 0.025, 0.006, dorado("Medallon"), eje="Y", lados=24)
    if mk >= 2:
        for x in (-0.34, -0.14):
            caja(col, "Anilla", (x, 0, 0.32), (0.035, 0.06, 0.05), m["oscuro"], bisel=0.006)
        mira_larga(col, -0.24, 0.28, m, largo=0.4)


def garza(col, mk=1):
    """Fusil de asalto color arena (A7): cajón superior largo con riel, inferior negro, cargador curvo y culata
    plegable."""
    m = _m()
    tan = m["tan"]
    P(col, "Superior", [(-0.62, 0.12), (0.42, 0.12), (0.42, 0.24), (-0.62, 0.24)], 0.11, tan)
    for k in range(5):
        caja(col, "Ranura", (-0.55 + k * 0.08, -0.056, 0.17), (0.05, 0.004, 0.035), m["negro"], bisel=0.005)
    riel(col, -0.6, 0.4, 0.255, m)
    P(col, "Inferior", [(-0.05, 0.12), (0.42, 0.12), (0.4, 0.02), (0.0, 0.02)], 0.1, m["poli"])
    cano(col, -0.9, -0.62, 0.18, 0.026, m["oscuro"])
    boca(col, -0.9, 0.18, 0.026, m)
    cargador(col, 0.05, 0.03, m, largo=0.3, ancho=0.11, curva_=0.11, mat=m["poli"])
    empunadura(col, 0.3, 0.03, m, alto=0.24)
    guardamonte(col, 0.24, 0.03, m)
    P(col, "Culata", [(0.42, 0.24), (0.9, 0.24), (0.95, 0.2), (0.95, -0.06), (0.88, -0.07), (0.8, 0.06),
                      (0.42, 0.13)], 0.09, tan, bisel=0.014)
    caja(col, "Carrillera", (0.7, 0, 0.26), (0.18, 0.07, 0.04), m["poli"], bisel=0.01)
    extras(col, mk, m, -0.9, 0.18, -0.05, 0.27, r=0.026, larga=True, grip_x=-0.42,
           cfg={2: ("punto",), 3: ("punto", "silenciador", "vertical")})


def picaflor(col, mk=1):
    """Subfusil compacto (A7): cajón alto con riel, cargador en la empuñadura, empuñadura plegable adelante."""
    m = _m()
    P(col, "Cajon", [(-0.42, 0.02), (0.3, 0.02), (0.32, 0.2), (-0.3, 0.22), (-0.42, 0.16)], 0.1, m["liso"])
    riel(col, -0.25, 0.28, 0.225, m)
    cano(col, -0.55, -0.42, 0.11, 0.026, m["oscuro"])
    boca(col, -0.55, 0.11, 0.022, m)
    P(col, "Empunadura", [(0.02, 0.02), (0.14, 0.02), (0.2, -0.28), (0.07, -0.29)], 0.085, m["poli"], bisel=0.014)
    cargador(col, 0.11, -0.27, m, largo=0.12, ancho=0.1)
    guardamonte(col, 0.02, 0.02, m)
    P(col, "Vertical", [(-0.33, 0.02), (-0.27, 0.02), (-0.26, -0.15), (-0.32, -0.16)], 0.06, m["poli"], bisel=0.012)
    for dz in (0.16, 0.06):
        cano(col, 0.3, 0.62, dz, 0.012, m["oscuro"], "Varilla")
    caja(col, "Cantonera", (0.63, 0, 0.11), (0.04, 0.08, 0.16), m["poli"], bisel=0.01)
    extras(col, mk, m, -0.55, 0.11, -0.05, 0.24, r=0.022,
           cfg={2: ("punto", "silenciador"), 3: ("punto", "silenciador", "linterna")})


def escopeta_hornero(col, mk=1):
    """Escopeta de cargador estilo fusil, de polímero negro."""
    m = _m()
    P(col, "Cajon", [(-0.15, 0.02), (0.45, 0.02), (0.47, 0.17), (-0.15, 0.17)], 0.11, m["acero"])
    P(col, "Tapa", [(-0.13, 0.17), (0.45, 0.17), (0.43, 0.21), (-0.09, 0.21)], 0.1, m["acero"], bisel=0.01)
    P(col, "Guardamanos", [(-0.62, 0.04), (-0.15, 0.04), (-0.15, 0.17), (-0.6, 0.17)], 0.11, m["poli"], bisel=0.02)
    cano(col, -1.0, -0.62, 0.12, 0.034, m["oscuro"])
    boca(col, -1.0, 0.12, 0.034, m)
    P(col, "Cargador", [(-0.07, 0.02), (0.12, 0.02), (0.1, -0.22), (-0.06, -0.22)], 0.09, m["liso"], bisel=0.014)
    empunadura(col, 0.33, 0.02, m, alto=0.24)
    guardamonte(col, 0.26, 0.02, m, largo=0.14)
    culata_fija(col, 0.47, 0.16, m, m["poli"], largo=0.6, caida=0.08)
    extras(col, mk, m, -1.0, 0.12, 0.15, 0.22, r=0.034,
           cfg={2: ("punto",), 3: ("punto", "linterna")})
    if mk >= 2:
        riel(col, 0.0, 0.35, 0.215, m)


def fusil_zorzal(col, mk=1):
    """Fusil moderno: cajón plano con riel, guardamanos largo con ranuras, culata regulable."""
    m = _m()
    P(col, "Superior", [(-0.15, 0.12), (0.42, 0.12), (0.42, 0.24), (-0.15, 0.24)], 0.1, m["liso"])
    P(col, "Guardamanos", [(-0.7, 0.1), (-0.15, 0.1), (-0.15, 0.25), (-0.7, 0.25)], 0.1, m["liso"], bisel=0.02)
    for k in range(6):
        caja(col, "Ranura", (-0.64 + k * 0.08, -0.051, 0.175), (0.055, 0.004, 0.03), m["negro"], bisel=0.006)
    riel(col, -0.7, 0.42, 0.255, m)
    P(col, "Inferior", [(-0.1, 0.12), (0.42, 0.12), (0.4, 0.03), (0.0, 0.03)], 0.095, m["liso"])
    cano(col, -0.95, -0.7, 0.18, 0.024, m["oscuro"])
    boca(col, -0.95, 0.18, 0.024, m)
    cargador(col, 0.07, 0.04, m, largo=0.28, ancho=0.1, curva_=0.04)
    empunadura(col, 0.32, 0.04, m, alto=0.24)
    guardamonte(col, 0.26, 0.04, m)
    culata_tubo(col, 0.42, 0.18, m, largo=0.46)
    extras(col, mk, m, -0.95, 0.18, -0.05 if mk < 3 else 0.05, 0.27, r=0.024, larga=True, grip_x=-0.45,
           cfg={2: ("punto", "vertical"), 3: ("larga", "silenciador", "vertical")})


def yacare_50(col, mk=1):
    """Pistola grande de calibre .50: corredera alta de acero claro con el caño triangular a la vista, armazón
    con riel, empuñadura gruesa de goma."""
    m = _m()
    claro = metal("Claro", (0.5, 0.51, 0.53), 0.2, gastado=(0.85, 0.85, 0.87), desgaste=0.5)
    oscuro = m["oscuro"]
    # Caño triangular largo arriba, con las ventanas de compensación
    P(col, "Cano", [(-0.56, 0.2), (0.1, 0.2), (0.1, 0.33), (-0.52, 0.36), (-0.56, 0.34)], 0.1, claro, bisel=0.01)
    for k in range(3):
        caja(col, "Port", (-0.48 + k * 0.06, 0, 0.35), (0.035, 0.05, 0.04), m["negro"], bisel=0.006)
    caja(col, "Guion", (-0.5, 0, 0.375), (0.04, 0.03, 0.04), oscuro, bisel=0.005)
    cilindro(col, "Anima", (-0.562, 0, 0.27), 0.032, 0.004, m["negro"], eje="X", lados=24)
    # Corredera atrás del caño, con estrías
    corr = P(col, "Corredera", [(0.08, 0.18), (0.46, 0.18), (0.48, 0.3), (0.44, 0.34), (0.08, 0.34)], 0.13, claro,
             bisel=0.012)
    for lado in (-0.066, 0.066):
        e = caja(col, "Estria", (0.32, lado, 0.26), (0.014, 0.012, 0.12), claro)
        fila(e, 6, (0.024, 0, 0))
        cortar(corr, e)
    caja(col, "Expulsion", (0.18, -0.066, 0.29), (0.14, 0.004, 0.05), m["negro"])
    caja(col, "Alza", (0.44, 0, 0.355), (0.05, 0.08, 0.03), oscuro, bisel=0.005)
    # Armazón con riel abajo del caño
    P(col, "Armazon", [(-0.42, 0.12), (0.46, 0.12), (0.48, 0.18), (-0.42, 0.2), (-0.45, 0.16)], 0.12, oscuro,
      bisel=0.01)
    for k in range(4):
        caja(col, "Riel", (-0.38 + k * 0.05, 0, 0.11), (0.025, 0.1, 0.02), oscuro)
    guardamonte(col, 0.16, 0.12, m, oscuro, largo=0.18)
    P(col, "Empunadura", [(0.24, 0.12), (0.46, 0.12), (0.47, 0.06), (0.56, -0.32), (0.53, -0.38), (0.33, -0.38),
                          (0.3, -0.3), (0.29, -0.15), (0.26, -0.08), (0.24, 0.0)], 0.14, m["poli"], bisel=0.025)
    caja(col, "BaseCargador", (0.44, 0, -0.395), (0.22, 0.13, 0.035), oscuro, bisel=0.008)
    P(col, "Martillo", [(0.46, 0.28), (0.53, 0.32), (0.54, 0.26), (0.48, 0.22)], 0.04, oscuro, bisel=0.006)
    caja(col, "Seguro", (0.4, -0.07, 0.22), (0.06, 0.012, 0.03), oscuro, bisel=0.004)
    if mk >= 2:
        caja(col, "Montura", (0.25, 0, 0.36), (0.3, 0.06, 0.03), oscuro, bisel=0.005)
        mira_punto(col, 0.25, 0.36, m)


def subfusil_dorado(col, mk=1):
    """Subfusil moderno de formas quebradas: cajón alto y anguloso, cargador largo adelante, piezas arena."""
    m = _m()
    tan = m["tan"]
    P(col, "Cajon", [(-0.35, 0.1), (0.32, 0.1), (0.32, 0.24), (-0.25, 0.24), (-0.35, 0.2)], 0.11, m["liso"])
    riel(col, -0.25, 0.3, 0.255, m)
    P(col, "Bloque", [(-0.32, 0.1), (0.0, 0.1), (0.1, -0.1), (-0.18, -0.14), (-0.3, -0.02)], 0.12, tan, bisel=0.02)
    cano(col, -0.6, -0.35, 0.16, 0.022, m["oscuro"])
    boca(col, -0.6, 0.16, 0.022, m)
    cargador(col, -0.2, -0.1, m, largo=0.32, ancho=0.1, curva_=0.0)
    P(col, "Empunadura", [(0.12, 0.1), (0.24, 0.1), (0.3, -0.18), (0.18, -0.19)], 0.085, tan, bisel=0.014)
    guardamonte(col, 0.12, 0.1, m)
    culata_alambre(col, 0.32, 0.22, m, largo=0.4, alto=0.15)
    extras(col, mk, m, -0.6, 0.16, 0.0, 0.27, r=0.022, cfg={2: ("punto",), 3: ("punto", "silenciador")})


def tatu(col, mk=1):
    """Fusil de tirador de un tiro (A7): cerrojo, mira larga, caño pesado y culata de tirador; para lejos."""
    m = _m()
    P(col, "Culata", [(-0.55, 0.05), (0.2, 0.05), (0.32, -0.02), (0.38, -0.2), (0.5, -0.14), (0.9, 0.0),
                      (0.92, 0.18), (0.62, 0.18), (0.42, 0.14), (0.2, 0.13), (-0.55, 0.12)], 0.1, m["liso"],
      bisel=0.02)
    caja(col, "Agujero", (0.5, -0.051, 0.06), (0.14, 0.004, 0.08), m["negro"], bisel=0.02)
    cano(col, -0.2, 0.25, 0.165, 0.045, m["acero"], "Cajon")
    cano(col, -1.25, -0.2, 0.165, 0.03, m["oscuro"])
    boca(col, -1.25, 0.165, 0.03, m)
    curva(col, "Cerrojo", [(0.15, -0.05, 0.17), (0.17, -0.1, 0.13), (0.2, -0.12, 0.09)], m["acero"], radio=0.012)
    cilindro(col, "Bola", (0.2, -0.12, 0.08), 0.025, 0.04, m["acero"], lados=16)
    cargador(col, 0.02, 0.05, m, largo=0.1, ancho=0.12)
    guardamonte(col, 0.18, 0.05, m, largo=0.14)
    mira_larga(col, -0.02, 0.2, m, largo=0.62)
    if mk >= 2:
        silenciador(col, -1.25, 0.165, 0.055, 0.42, m)
    if mk >= 3:
        bipode(col, -0.45, 0.06, m)


def fusil_puma(col, mk=1):
    """Fusil automático de calibre grande (A6): cajón de acero, guardamanos perforado, cargador recto de 20, freno de
    boca, asa de transporte con el alza y culata fija."""
    m = _m()
    P(col, "Cajon", [(-0.2, 0.02), (0.45, 0.02), (0.47, 0.2), (-0.2, 0.2)], 0.11, m["acero"])
    P(col, "Guardamanos", [(-0.76, 0.05), (-0.2, 0.05), (-0.2, 0.19), (-0.73, 0.19)], 0.12, m["poli"], bisel=0.02)
    for k in range(6):
        cilindro(col, "Agujero", (-0.68 + k * 0.08, -0.061, 0.12), 0.022, 0.004, m["negro"], eje="Y", lados=20)
    cano(col, -1.1, -0.74, 0.12, 0.032, m["oscuro"])
    freno = caja(col, "Freno", (-1.15, 0, 0.12), (0.12, 0.085, 0.085), m["oscuro"], bisel=0.01)
    for k in range(3):
        cortar(freno, caja(col, "RanuraFreno", (-1.19 + k * 0.035, 0, 0.12), (0.014, 0.2, 0.05), m["oscuro"]))
    cilindro(col, "Anima", (-1.212, 0, 0.12), 0.018, 0.004, m["negro"], eje="X", lados=16)
    caja(col, "Guion", (-0.66, 0, 0.24), (0.04, 0.035, 0.1), m["oscuro"], bisel=0.005)
    asa = P(col, "Asa", [(-0.08, 0.2), (0.32, 0.2), (0.32, 0.3), (0.28, 0.33), (-0.04, 0.33), (-0.08, 0.3)], 0.05,
            m["oscuro"], bisel=0.008)
    cortar(asa, caja(col, "HuecoAsa", (0.12, 0, 0.25), (0.3, 0.2, 0.06), m["oscuro"]))
    caja(col, "Palanca", (0.0, -0.065, 0.15), (0.16, 0.012, 0.025), m["oscuro"], bisel=0.004)
    caja(col, "Selector", (0.3, -0.062, 0.13), (0.05, 0.01, 0.03), m["oscuro"], bisel=0.004)
    cargador(col, 0.08, 0.02, m, largo=0.3, ancho=0.13)
    empunadura(col, 0.37, 0.02, m, alto=0.24)
    guardamonte(col, 0.3, 0.02, m, m["acero"], largo=0.14)
    culata_fija(col, 0.47, 0.18, m, m["poli"], largo=0.6, caida=0.06)
    if mk >= 2:
        mira_punto(col, 0.12, 0.33, m)
    if mk >= 3:
        bipode(col, -0.6, 0.05, m)


def escopeta_automatica_pira(col, mk=1):
    """Escopeta automática estilo fusil con cargador de tambor y culata plegable."""
    m = _m()
    P(col, "Cajon", [(-0.15, 0.02), (0.45, 0.02), (0.47, 0.17), (-0.15, 0.17)], 0.11, m["oscuro"])
    P(col, "Tapa", [(-0.13, 0.17), (0.45, 0.17), (0.43, 0.21), (-0.09, 0.21)], 0.1, m["oscuro"], bisel=0.01)
    P(col, "Guardamanos", [(-0.6, 0.04), (-0.15, 0.04), (-0.15, 0.17), (-0.58, 0.17)], 0.11, m["poli"], bisel=0.02)
    for k in range(4):
        caja(col, "Ranura", (-0.53 + k * 0.09, -0.056, 0.1), (0.06, 0.004, 0.03), m["negro"], bisel=0.006)
    cano(col, -0.92, -0.6, 0.12, 0.034, m["oscuro"])
    boca(col, -0.92, 0.12, 0.034, m)
    tambor(col, 0.02, 0.02, m)
    empunadura(col, 0.33, 0.02, m, alto=0.24)
    guardamonte(col, 0.26, 0.02, m, largo=0.14)
    P(col, "Culata", [(0.47, 0.17), (0.92, 0.15), (0.95, -0.06), (0.88, -0.07), (0.82, 0.08), (0.47, 0.08)], 0.07,
      m["poli"], bisel=0.012)
    riel(col, -0.05, 0.4, 0.215, m)
    extras(col, mk, m, -0.92, 0.12, 0.15, 0.23, r=0.034, cfg={2: ("punto",), 3: ("punto", "silenciador")})


# id: (función, giro del objeto, azimut y elevación de la cámara). Todas casi de perfil, como en el género.
_VISTA = ((0, 0, 0), 14, 12)
_ARMAS = {
    "pistola_bigua": pistola, "subfusil_avispa": subfusil_avispa, "halcon_45": halcon_45,
    "escopeta_carancho": escopeta_carancho, "fusil_chaja": fusil_chaja, "revolver_lechuza": revolver_lechuza,
    "garza": garza, "picaflor": picaflor, "escopeta_hornero": escopeta_hornero, "fusil_zorzal": fusil_zorzal,
    "tatu": tatu, "yacare_50": yacare_50, "dorado": subfusil_dorado, "fusil_puma": fusil_puma,
    "escopeta_automatica_pira": escopeta_automatica_pira,
}
OBJETOS = {}
for _id, _f in _ARMAS.items():
    for _mk, _suf in ((1, ""), (2, "_ii"), (3, "_iii")):
        OBJETOS[_id + _suf] = ((lambda f, k: (lambda c: f(c, k)))(_f, _mk),) + _VISTA
OBJETOS["pistola_bigua"] = (pistola, (0, 0, -6), 18, 16)
# Solo las versiones que existen en el árbol (la pistola, el revólver y la Yacaré no tienen III)
from iconos_catalogo import ICONOS  # noqa: E402
_EN_ARBOL = {i[0] for i in ICONOS}
OBJETOS = {k: v for k, v in OBJETOS.items() if k in _EN_ARBOL}
