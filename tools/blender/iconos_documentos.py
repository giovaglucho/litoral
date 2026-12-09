# Íconos de la familia documentos. Cada entrada de OBJETOS: id -> (función que modela, giro, azimut y elevación de la cámara).
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


def titulo(col):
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
    caja(col, "Franja", (0, 0.4, z + 0.0002), (ancho - 0.13, 0.085, 0.0004), tinta("FranjaVerde", (0.2, 0.42, 0.1)))
    texto(col, "Encabezado", "REGISTRO DEL CORDÓN", 0.05, (0, 0.4, z + 0.0005), papel("Letras", (0.85, 0.82, 0.72)),
          "ArchivoNarrow.ttf", negrita=True)
    # Como en un diploma: una palabra enorme que se lee aunque el papel quede chiquito
    texto(col, "TituloDe", "TÍTULO DE", 0.042, (0, 0.318, z), negra, negrita=True)
    texto(col, "Titulo", "PARCELA", 0.118, (0, 0.235, z), azul, negrita=True)
    texto(col, "Nivel", "NIVEL 1  ·  N.º 00417", 0.028, (0, 0.165, z), negra, "ArchivoNarrow.ttf")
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
    texto(col, "SelloOroN", "1", 0.075, (-0.22, -0.262, 0.009), oro, negrita=True, grosor=0.003)


# nombre: (función, giro del objeto, azimut y elevación de la cámara)


OBJETOS = {
    "titulo_de_parcela_1": (titulo, (0, 0, -22), 8, 64),
}
