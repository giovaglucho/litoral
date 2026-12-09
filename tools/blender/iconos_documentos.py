# Íconos de la familia documentos. Cada entrada de OBJETOS: id -> (función que modela, giro, azimut y elevación de la cámara).
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


def titulo(col, nivel=1, franja=(0.06, 0.28, 0.01)):
    """Título de parcela: hoja con guarda, encabezado, plano del lote, firmas, sello de tinta y estampilla dorada."""
    hoja = papel("Papel", (0.58, 0.47, 0.3))
    azul = tinta("TintaAzul", (0.06, 0.12, 0.3))
    negra = tinta("TintaNegra", (0.05, 0.05, 0.06))
    violeta = tinta("Sello", (0.32, 0.12, 0.45), 0.5)
    verde = tinta("Lote", (0.36, 0.5, 0.33))
    oro = dorado("Estampilla")

    ancho, alto = 0.74, 1.0
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=40, y_segments=54, size=0.5)
    for v in bm.verts:
        v.co.x *= ancho
        v.co.y *= alto
    hoja_ob = _objeto(col, "Hoja", bm, hoja)
    s = hoja_ob.modifiers.new("Espesor", "SOLIDIFY")
    s.thickness = 0.004
    s.offset = -1
    suave(hoja_ob, 80)

    z = 0.0006
    # Guarda ancha azul (como la de un diploma) y un filete fino por dentro
    for m, gros in ((0.034, 0.03), (0.062, 0.003)):
        for (x, y, w, h) in ((0, alto / 2 - m, ancho - 2 * m + gros, gros), (0, -alto / 2 + m, ancho - 2 * m + gros, gros),
                             (-ancho / 2 + m, 0, gros, alto - 2 * m + gros), (ancho / 2 - m, 0, gros, alto - 2 * m + gros)):
            caja(col, "Guarda", (x, y, z), (w, h, 0.0004), azul)
    caja(col, "Franja", (0, 0.4, z + 0.0002), (ancho - 0.13, 0.085, 0.0004), tinta("Franja", franja, 0.5))
    texto(col, "Encabezado", "REGISTRO DEL CORDÓN", 0.05, (0, 0.4, z + 0.0005), papel("Letras", (0.85, 0.82, 0.72)),
          "ArchivoNarrow.ttf", negrita=True)
    # Como en un diploma: una palabra enorme que se lee aunque el papel quede chiquito
    texto(col, "TituloDe", "TÍTULO DE", 0.042, (0, 0.318, z), negra, negrita=True)
    texto(col, "Titulo", "PARCELA", 0.118, (0, 0.235, z), azul, negrita=True)
    texto(col, "Nivel", f"NIVEL {nivel}  ·  N.º 00417", 0.028, (0, 0.165, z), negra, "ArchivoNarrow.ttf")
    # Plano del lote: terreno verde, medianeras, casilla y cotas
    caja(col, "Lote", (-0.08, -0.06, z), (0.34, 0.26, 0.0004), verde)
    for (x, y, w, h) in ((-0.08, 0.07, 0.34, 0.005), (-0.08, -0.19, 0.34, 0.005), (-0.25, -0.06, 0.005, 0.265),
                         (0.09, -0.06, 0.005, 0.265)):
        caja(col, "Medianera", (x, y, z + 0.0003), (w, h, 0.0004), negra)
    caja(col, "Casilla", (-0.15, 0.0, z + 0.0003), (0.08, 0.05, 0.0004), negra)
    for (x, y, w, h) in ((-0.08, 0.095, 0.34, 0.002), (0.12, -0.06, 0.002, 0.26)):
        caja(col, "Cota", (x, y, z), (w, h, 0.0004), azul)
    texto(col, "CotaA", "20 m", 0.018, (-0.08, 0.108, z), azul, "ArchivoNarrow.ttf")
    texto(col, "CotaB", "40 m", 0.018, (0.135, -0.06, z), azul, "ArchivoNarrow.ttf", giro=90)
    texto(col, "Lado", "CAMINO", 0.016, (-0.08, -0.215, z), negra, "ArchivoNarrow.ttf")
    for i in range(5):  # renglones escritos a mano
        caja(col, "Renglon", (0.22, 0.03 - i * 0.045, z), (0.17, 0.0016, 0.0004), negra)
    caja(col, "LineaFirma", (0.13, -0.37, z), (0.2, 0.002, 0.0004), negra)
    texto(col, "Aclaracion", "Firma del registro", 0.016, (0.13, -0.388, z), negra, "ArchivoNarrow.ttf")
    curva(col, "Firma2", [(0.05, -0.355, z), (0.08, -0.33, z), (0.1, -0.36, z), (0.14, -0.335, z), (0.2, -0.355, z),
                          (0.22, -0.34, z)], negra, radio=0.0018, orden=4)
    # Sello redondo de tinta violeta, apenas girado
    partes = []
    for r, gr in ((0.085, 0.006), (0.068, 0.003)):
        partes.append(curva(col, "SelloAro", [(r * math.cos(k * math.pi / 8), r * math.sin(k * math.pi / 8), z)
                                              for k in range(16)], violeta, radio=gr / 2, cerrada=True))
    partes.append(texto(col, "SelloA", "REGISTRO", 0.02, (0, 0.016, z), violeta, "ArchivoNarrow.ttf"))
    partes.append(texto(col, "SelloB", "DEL CORDÓN", 0.02, (0, -0.016, z), violeta, "ArchivoNarrow.ttf"))
    grupo(col, "Sello", partes, (0.22, -0.2, 0.0003), (0, 0, -14))
    # Sello dorado dentado en relieve, con dos cintas rojas, abajo a la izquierda
    cintas = tinta("Cintas", (0.42, 0.03, 0.03), 0.45)
    for ang, dx in ((-18, -0.02), (14, 0.025)):
        cola = perfil(col, "Cinta", [(-0.022, 0.0), (0.022, 0.0), (0.022, -0.17), (0.0, -0.145), (-0.022, -0.17)],
                      0.002, cintas, plano="XY")
        cola.location = (-0.22 + dx, -0.27, 0.003)
        cola.rotation_euler = (0, 0, math.radians(ang))
    dientes = [(0.095 * (1 if k % 2 == 0 else 0.88) * math.cos(k * math.pi / 18),
                0.095 * (1 if k % 2 == 0 else 0.88) * math.sin(k * math.pi / 18)) for k in range(36)]
    est = perfil(col, "SelloOro", dientes, 0.006, oro, plano="XY", bisel=0.002, segmentos=2)
    est.location = (-0.22, -0.26, 0.006)
    aro = curva(col, "SelloOroAro", [(0.07 * math.cos(k * math.pi / 8), 0.07 * math.sin(k * math.pi / 8), 0.0)
                                     for k in range(16)], oro, radio=0.004, cerrada=True)
    aro.location = (-0.22, -0.26, 0.0095)
    texto(col, "SelloOroN", str(nivel), 0.075, (-0.22, -0.262, 0.009), oro, negrita=True, grosor=0.003)


def carpeta(col, color, hojas, esquinas=None, nivel=1):
    """Título de asentamiento: carpeta de cartulina dura con el escudo de casitas estampado, hojas de color que
    asoman y elástico; en el nivel 3 con esquineros dorados."""
    tapa = tela("Carpeta", color, escala=90.0, rug=0.92, brillo=0.0)
    oro = dorado("Oro")
    caja(col, "Contratapa", (0.0, 0.0, -0.03), (0.74, 0.98, 0.012), tapa, bisel=0.008)
    for k, (dx, dy, giro) in enumerate(((0.05, 0.03, 4), (0.08, -0.02, -3), (0.03, 0.06, 7))):
        h = caja(col, "Hoja", (dx, dy, -0.02 + k * 0.005), (0.7, 0.94, 0.003),
                 papel(f"Hoja{k}", tuple(min(1, c * (1.0 - 0.12 * k)) for c in hojas)))
        h.rotation_euler = (0, 0, math.radians(giro))
    frente = caja(col, "Tapa", (-0.015, 0.0, 0.0), (0.72, 0.98, 0.014), tapa, bisel=0.008)
    frente.rotation_euler = (0, math.radians(-3), math.radians(-1))
    # Escudo con casitas, estampado en dorado
    escudo = [(-0.16, 0.14), (0.16, 0.14), (0.16, -0.04), (0.0, -0.18), (-0.16, -0.04)]
    e = perfil(col, "Escudo", escudo, 0.004, oro, plano="XY", bisel=0.002, segmentos=2)
    e.location = (-0.02, 0.12, 0.009)
    for x, alto in ((-0.08, 0.08), (0.0, 0.11), (0.08, 0.07)):
        casa = [(-0.035, -0.03), (0.035, -0.03), (0.035, alto - 0.07), (0.0, alto - 0.03), (-0.035, alto - 0.07)]
        c = perfil(col, "Casita", casa, 0.003, tinta("Casita", tuple(c * 0.4 for c in color)), plano="XY")
        c.location = (-0.02 + x, 0.12, 0.0115)
    texto(col, "Titulo", "ASENTAMIENTO", 0.046, (-0.02, -0.14, 0.0075), oro, negrita=True, grosor=0.002)
    texto(col, "Nivel", f"NIVEL {nivel}", 0.045, (-0.02, -0.22, 0.0075), oro, negrita=True, grosor=0.002)
    elastico = goma("Elastico", (0.02, 0.02, 0.025))
    caja(col, "Elastico", (0.24, 0.0, 0.0), (0.03, 1.0, 0.03), elastico, bisel=0.008)
    if esquinas:
        for sx in (-1, 1):
            for sy in (-1, 1):
                tri = [(0.0, 0.0), (-sx * 0.12, 0.0), (0.0, -sy * 0.12)]
                if sx * sy < 0:
                    tri.reverse()
                esq = perfil(col, "Esquinero", tri, 0.02, oro, plano="XY", bisel=0.003, segmentos=2)
                esq.location = (-0.015 + sx * 0.365, sy * 0.495, 0.0)


def insignia(col, cuero_c, chapa, galones=0, estrella=False):
    """Credencial policial: billetera de cuero abierta con la chapa en escudo arriba y el carné abajo."""
    cuero = tela("Cuero", cuero_c, escala=80.0, rug=0.8, brillo=0.0, pliegues=0.25)
    hilo_c = hilo("Hilo", tuple(min(1, c * 2.2) for c in cuero_c))
    caja(col, "Abajo", (0, -0.27, 0), (0.62, 0.52, 0.03), cuero, bisel=0.04, segmentos=4)
    arriba = caja(col, "Arriba", (0, 0.27, 0.0), (0.62, 0.52, 0.03), cuero, bisel=0.04, segmentos=4)
    for y0 in (-0.27, 0.27):
        for (a, b) in (((-0.28, y0 - 0.23), (0.28, y0 - 0.23)), ((-0.28, y0 + 0.23), (0.28, y0 + 0.23))):
            costura(col, "Costura", (a[0], a[1], 0.016), (b[0], b[1], 0.016), hilo_c, puntada=0.016)
    # Carné con foto (silueta) y renglones, bajo un plástico
    carne = papel("Carne", (0.82, 0.8, 0.72))
    caja(col, "Carne", (0, -0.27, 0.017), (0.5, 0.4, 0.003), carne)
    caja(col, "Foto", (-0.15, -0.27, 0.019), (0.13, 0.17, 0.001), tinta("Foto", (0.3, 0.32, 0.36)))
    for k in range(4):
        caja(col, "Renglon", (0.08, -0.2 - k * 0.05, 0.019), (0.22, 0.012, 0.001), tinta("Renglon", (0.15, 0.15, 0.2)))
    texto(col, "Policia", "POLICÍA", 0.045, (0.06, -0.12, 0.0195), tinta("Azul", (0.05, 0.1, 0.35)), negrita=True)
    caja(col, "Plastico", (0, -0.27, 0.022), (0.52, 0.42, 0.002), vidrio("Plastico", (0.98, 0.98, 1.0), 0.1))
    # Chapa en escudo, con relieve
    contorno = [(-0.2, 0.17), (-0.1, 0.2), (0.0, 0.17), (0.1, 0.2), (0.2, 0.17), (0.2, -0.02), (0.12, -0.15),
                (0.0, -0.22), (-0.12, -0.15), (-0.2, -0.02)]
    ch = perfil(col, "Chapa", contorno, 0.03, chapa, plano="XY", bisel=0.008, segmentos=3)
    ch.location = (0, 0.28, 0.03)
    borde = curva(col, "Borde", [(x * 0.88, y * 0.88 - 0.0, 0.0) for x, y in contorno], chapa, radio=0.008,
                  cerrada=True, orden=2)
    borde.location = (0, 0.28, 0.047)
    texto(col, "Texto", "POLICÍA", 0.04, (0, 0.42, 0.046), chapa, negrita=True, grosor=0.004)
    if estrella:
        puntas = [(0.1 * (1 if k % 2 == 0 else 0.45) * math.cos(math.pi / 2 + k * math.pi / 5),
                   0.1 * (1 if k % 2 == 0 else 0.45) * math.sin(math.pi / 2 + k * math.pi / 5)) for k in range(10)]
        est = perfil(col, "Estrella", puntas, 0.02, chapa, plano="XY", bisel=0.006, segmentos=2)
        est.location = (0, 0.27, 0.05)
    for k in range(galones):  # galones en V
        v = curva(col, "Galon", [(-0.09, 0.0), (0.0, -0.06), (0.09, 0.0)], chapa, ancho=0.035, grosor=0.012,
                  ejes=("X", "Y", 0.055), orden=2)
        v.location.y = 0.3 - k * 0.07
    cilindro(col, "Centro", (0, 0.2, 0.05), 0.035, 0.012, tinta("Esmalte", (0.05, 0.15, 0.45)), lados=32)


PLATA = lambda: metal("Plata", (0.66, 0.67, 0.7), 0.2, gastado=(0.9, 0.9, 0.92), desgaste=0.5)  # noqa: E731
BRONCE = lambda: metal("Bronce", (0.6, 0.36, 0.14), 0.25, gastado=(0.9, 0.65, 0.35), desgaste=0.6)  # noqa: E731

# id: (función, giro del objeto, azimut y elevación de la cámara)
OBJETOS = {
    "titulo_de_parcela_1": (titulo, (0, 0, -22), 8, 64),
    "titulo_de_parcela_2": (lambda c: titulo(c, 2, (0.16, 0.02, 0.34)), (0, 0, -22), 8, 64),
    "titulo_de_parcela_3": (lambda c: titulo(c, 3, (0.6, 0.32, 0.0)), (0, 0, -22), 8, 64),
    "titulo_de_asentamiento_1": (lambda c: carpeta(c, (0.025, 0.028, 0.032), (0.2, 0.45, 0.15), nivel=1), (0, 0, -18),
                                 10, 62),
    "titulo_de_asentamiento_2": (lambda c: carpeta(c, (0.07, 0.006, 0.01), (0.4, 0.2, 0.5), nivel=2), (0, 0, -18),
                                 10, 62),
    "titulo_de_asentamiento_3": (lambda c: carpeta(c, (0.07, 0.006, 0.01), (0.8, 0.58, 0.12), esquinas=True, nivel=3),
                                 (0, 0, -18), 10, 62),
    "insignia_de_sargento": (lambda c: insignia(c, (0.075, 0.032, 0.012), PLATA(), galones=1), (0, 0, -16), 6, 58),
    "insignia_de_oficial": (lambda c: insignia(c, (0.012, 0.012, 0.014), BRONCE(), galones=2), (0, 0, -16), 6, 58),
    "insignia_de_comisario": (lambda c: insignia(c, (0.07, 0.006, 0.01), dorado("Oro"), estrella=True), (0, 0, -16), 6,
                              58),
}
