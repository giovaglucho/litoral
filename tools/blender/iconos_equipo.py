# Íconos de la familia equipo. Cada entrada de OBJETOS: id -> (función que modela, giro, azimut y elevación de la cámara).
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


def rinonera(col, color=(0.045, 0.048, 0.052), molle=False, extra=False):
    """Riñonera de cordura gris oscura con forma de banana: bolsillo con cierre, costuras, franja reflectiva, ribete
    y correa en lazo con hebilla."""
    cuerpo_t = tela("Cordura", color, escala=170.0, pliegues=0.3)
    acento = tela("CorduraNegra", tuple(c * 0.45 for c in color), escala=170.0)
    correa = cinta("Correa", (0.03, 0.03, 0.032))
    cierre = cinta("CintaCierre", (0.015, 0.015, 0.017), escala=900.0)
    tirador = metal("Tirador", (0.2, 0.2, 0.21), 0.3, gastado=(0.6, 0.6, 0.6), desgaste=0.4)
    plast = polimero("Hebilla", (0.025, 0.025, 0.027), 0.0, 0.5)
    hilo_c = hilo("Hilo", (0.16, 0.16, 0.17))
    reflex = metal("Reflectivo", (0.55, 0.55, 0.57), 0.45, rayas=False, desgaste=0.0)

    def arriba(x, mitad=0.43, alto=0.2, baja=0.07):
        return alto - baja * (x / mitad) ** 2

    def abajo(x, mitad=0.43, alto=0.2, sube=0.14):
        return -alto + sube * (x / mitad) ** 2

    def banana(mitad, alto, baja, sube, n=16):
        xs = [-mitad + 2 * mitad * k / n for k in range(n + 1)]
        return ([(x, abajo(x, mitad, alto, sube)) for x in xs] +
                [(x, arriba(x, mitad, alto, baja)) for x in reversed(xs[1:-1])])

    cuerpo = perfil(col, "Cuerpo", banana(0.43, 0.2, 0.07, 0.14), 0.3, cuerpo_t)
    biselado(cuerpo, 0.1, 6, 25)
    subdividido(cuerpo, 2)
    bolsillo = perfil(col, "Bolsillo", banana(0.25, 0.12, 0.03, 0.05), 0.1, cuerpo_t, centro=-0.145)
    bolsillo.location = (0.07, 0, -0.055)
    biselado(bolsillo, 0.045, 5, 25)
    subdividido(bolsillo, 2)
    # Cierre principal: cinta que sigue la curva de arriba, con su tirador y cordón
    xs = [-0.34 + 0.68 * k / 10 for k in range(11)]
    curva(col, "CierreArriba", [(x, arriba(x) + 0.005) for x in xs], cierre, ancho=0.032, grosor=0.008,
          ejes=("X", "Z", 0.0), orden=4)
    x1 = 0.3
    caja(col, "TiradorArriba", (x1, -0.03, arriba(x1) + 0.0), (0.03, 0.07, 0.012), tirador, bisel=0.004,
         giro=(-20, 0, 0))
    curva(col, "CordonArriba", [(x1, -0.065, arriba(x1) - 0.005), (x1 - 0.01, -0.12, arriba(x1) - 0.03),
                                (x1 + 0.01, -0.16, arriba(x1) - 0.08)], acento, radio=0.009)
    # Cierre del bolsillo: cinta, dientes, tirador y cordón
    y, z, x0, x1 = -0.198, 0.04, -0.13, 0.27
    caja(col, "CierreBolsilloCinta", ((x0 + x1) / 2, y, z), (x1 - x0, 0.016, 0.026), cierre, bisel=0.004)
    dientes = caja(col, "CierreBolsilloDientes", (x0 + 0.004, y - 0.004, z), (0.0035, 0.012, 0.009), plast)
    fila(dientes, int((x1 - x0) / 0.0062), (0.0062, 0, 0))
    caja(col, "TiradorBolsillo", (x1 - 0.04, y - 0.03, z - 0.04), (0.03, 0.012, 0.07), tirador, bisel=0.004,
         giro=(-25, 0, 0))
    curva(col, "CordonBolsillo", [(x1 - 0.04, y - 0.035, z - 0.07), (x1 - 0.05, y - 0.06, z - 0.13),
                                  (x1 - 0.03, y - 0.06, z - 0.17)], acento, radio=0.009)
    costura(col, "Costura", (-0.13, -0.2, 0.012), (0.27, -0.2, 0.012), hilo_c)
    if molle:  # dos filas de cinta molle en lugar de la franja reflectiva
        molle_t = cinta("Molle", tuple(c * 0.85 for c in color))
        for zz in (-0.075, -0.125):
            caja(col, "Molle", (0.07, -0.205, zz), (0.36, 0.012, 0.036), molle_t, bisel=0.004)
            for k in range(6):
                caja(col, "Presilla", (-0.08 + k * 0.06, -0.212, zz), (0.006, 0.004, 0.034), hilo_c)
    else:
        caja(col, "Franja", (0.07, -0.2, -0.09), (0.36, 0.012, 0.016), reflex, bisel=0.003)
    if extra:  # bolsillo de costado con tapa y hebilla
        caja(col, "Lateral", (-0.43, -0.05, -0.02), (0.14, 0.2, 0.24), cuerpo_t, bisel=0.05, segmentos=4)
        caja(col, "Tapa", (-0.43, -0.06, 0.1), (0.15, 0.21, 0.05), cuerpo_t, bisel=0.02)
        caja(col, "HebillaLateral", (-0.43, -0.16, 0.06), (0.06, 0.02, 0.07), plast, bisel=0.008)
    caja(col, "Parche", (-0.08, -0.2, -0.04), (0.08, 0.012, 0.045), plast, bisel=0.008)
    # Correa: un lazo que sale de las puntas y da la vuelta por atrás (plano XY, ancho en Z)
    lazo = [(0.44, 0.0), (0.56, 0.12), (0.6, 0.38), (0.45, 0.62), (0.0, 0.7), (-0.45, 0.62), (-0.6, 0.38),
            (-0.56, 0.12), (-0.44, 0.0)]
    curva(col, "Correa", lazo, correa, ancho=0.085, grosor=0.008, ejes=("X", "Y", 0.04), orden=4)
    caja(col, "HebillaMacho", (-0.575, 0.27, 0.04), (0.034, 0.11, 0.1), plast, bisel=0.012, giro=(0, 0, -8))
    caja(col, "HebillaHembra", (-0.59, 0.39, 0.04), (0.04, 0.12, 0.11), plast, bisel=0.014, giro=(0, 0, -2))
    caja(col, "Regulador", (0.57, 0.3, 0.04), (0.03, 0.06, 0.1), plast, bisel=0.01, giro=(0, 0, 10))


def chaleco(col, color=(0.1, 0.095, 0.018), extra=None):
    """Chaleco liviano portaplacas: panel de adelante con filas de cinta molle y parche de abrojo, panel de atrás,
    hombreras acolchadas que los unen y fajas laterales que abrazan."""
    cordura = tela("Cordura", color, escala=150.0, pliegues=0.35)
    molle_t = cinta("Molle", tuple(c * 0.9 for c in color))
    abrojo = tela("Abrojo", tuple(c * 0.75 for c in color), escala=520.0, rug=0.95, brillo=0.5)
    hilo_c = hilo("Hilo", tuple(c * 0.65 for c in color))
    plast = polimero("Plastico", (0.03, 0.03, 0.03), 0.0, 0.5)
    fondo = 0.42  # distancia entre el panel de adelante y el de atrás

    def panel(nombre, y, cuello):
        contorno = [(-0.32, -0.36), (0.32, -0.36), (0.33, 0.22), (0.27, 0.3), (0.2, 0.31), (0.2, 0.4), (0.11, 0.4),
                    (0.11, cuello + 0.05), (0.05, cuello), (-0.05, cuello), (-0.11, cuello + 0.05), (-0.11, 0.4),
                    (-0.2, 0.4), (-0.2, 0.31), (-0.27, 0.3), (-0.33, 0.22)]
        ob = perfil(col, nombre, contorno, 0.1, cordura, centro=y)
        biselado(ob, 0.035, 4, 40)
        return ob

    panel("Frente", 0.0, 0.24)
    panel("Espalda", fondo, 0.32)
    for i, z in enumerate((-0.27, -0.19, -0.11, -0.03)):
        caja(col, f"Molle{i}", (0, -0.058, z), (0.6, 0.014, 0.042), molle_t, bisel=0.004)
        for k in range(8):
            caja(col, f"Presilla{i}_{k}", (-0.27 + k * 0.077, -0.067, z), (0.008, 0.005, 0.04), hilo_c)
    caja(col, "AbrojoParche", (0, -0.056, 0.12), (0.34, 0.012, 0.14), abrojo, bisel=0.008)
    for z in (0.185, 0.055):
        costura(col, "CosturaAbrojo", (-0.165, -0.063, z), (0.165, -0.063, z), hilo_c, puntada=0.014)
    for a, b in (((-0.3, -0.054, -0.34), (0.3, -0.054, -0.34)), ((-0.31, -0.054, -0.33), (-0.31, -0.054, 0.2)),
                 ((0.31, -0.054, -0.33), (0.31, -0.054, 0.2))):
        costura(col, "CosturaBorde", a, b, hilo_c)
    for lado in (-1, 1):
        # Hombrera: de la punta del panel de adelante a la de atrás, por arriba del hombro
        curva(col, "Hombrera", [(0.0, 0.39), (0.08, 0.43), (fondo - 0.08, 0.43), (fondo, 0.39)], cordura, ancho=0.095,
              grosor=0.03, ejes=("Y", "Z", 0.155 * lado))
        # Faja lateral: abraza de un panel al otro por el costado (dibujada en el plano XY, ancho en Z)
        faja = [(0.31 * lado, 0.0), (0.4 * lado, 0.08), (0.42 * lado, fondo / 2), (0.4 * lado, fondo - 0.08),
                (0.31 * lado, fondo)]
        curva(col, "Faja", faja, cordura, ancho=0.26, grosor=0.028, ejes=("X", "Y", -0.2))
        for zz in (-0.28, -0.2, -0.12):
            curva(col, "FajaMolle", [(x * 1.04, y) for x, y in faja], molle_t, ancho=0.034, grosor=0.008,
                  ejes=("X", "Y", zz))
        caja(col, "HebillaFaja", (0.33 * lado, -0.01, -0.2), (0.03, 0.04, 0.07), plast, bisel=0.008)
    # Manija de arrastre arriba de la espalda
    curva(col, "Manija", [(-0.07, fondo, 0.3), (-0.05, fondo, 0.37), (0.05, fondo, 0.37), (0.07, fondo, 0.3)], molle_t,
          radio=0.014)
    extra = extra or ()
    if "bolsillos" in extra:  # tres bolsillos de utilidad en la fila de abajo
        for x in (-0.2, 0.0, 0.2):
            caja(col, "Bolsillo", (x, -0.1, -0.2), (0.17, 0.08, 0.2), cordura, bisel=0.03, segmentos=4)
            caja(col, "TapaBolsillo", (x, -0.105, -0.09), (0.18, 0.09, 0.04), cordura, bisel=0.015)
            caja(col, "Broche", (x, -0.152, -0.11), (0.04, 0.01, 0.04), plast, bisel=0.006)
    if "cargadores" in extra:  # portacargadores altos con tapa elástica y bolsillo de radio
        elastico = polimero("Elastico", (0.02, 0.02, 0.02), rug=0.6)
        for x in (-0.21, -0.07, 0.07, 0.21):
            caja(col, "Portacargador", (x, -0.1, -0.15), (0.12, 0.08, 0.3), cordura, bisel=0.025, segmentos=4)
            caja(col, "Elastico", (x, -0.142, -0.06), (0.11, 0.012, 0.03), elastico, bisel=0.005)
            caja(col, "TiraTapa", (x, -0.143, 0.0), (0.04, 0.01, 0.08), molle_t, bisel=0.004)
        caja(col, "Radio", (0.27, -0.09, 0.15), (0.09, 0.07, 0.17), cordura, bisel=0.02)
        cilindro(col, "Antena", (0.29, -0.09, 0.3), 0.012, 0.16, plast)
    if "cuello" in extra:  # cuello protector, hombreras rígidas y faldón
        cuello = [(-0.28, 0.0), (-0.24, 0.12), (-0.12, 0.2), (0.0, 0.22), (0.12, 0.2), (0.24, 0.12), (0.28, 0.0)]
        curva(col, "Cuello", [(x, -0.02 + y * 1.2) for x, y in cuello], cordura, ancho=0.12, grosor=0.06,
              ejes=("X", "Y", 0.44), orden=4)
        for lado in (-1, 1):  # protectores de hombro acolchados, caídos sobre el brazo
            h = caja(col, "HombreraRigida", (0.37 * lado, 0.02, 0.24), (0.16, 0.12, 0.22), cordura, bisel=0.05,
                     segmentos=4)
            h.rotation_euler = (0, math.radians(-25 * lado), 0)
        caja(col, "Ingle", (0, -0.03, -0.42), (0.3, 0.06, 0.2), cordura, bisel=0.04, segmentos=4)


def calmantes(col):
    """Blíster de pastillas: plástico transparente con diez pastillas blancas, dorso de aluminio, una ya sacada."""
    alu = metal("Aluminio", (0.7, 0.7, 0.72), 0.3, rayas=False, desgaste=0.0)
    caja(col, "Dorso", (0, 0, 0), (0.86, 0.46, 0.008), alu, bisel=0.02, segmentos=3)
    impreso = tinta("Impreso", (0.6, 0.06, 0.05))
    plastico = vidrio("Burbuja", (0.95, 0.97, 1.0), 0.05)
    pastilla = polimero("Pastilla", (0.85, 0.84, 0.8), rug=0.5)
    for f in range(2):
        for c in range(5):
            x, y = -0.32 + c * 0.16, 0.1 - f * 0.2
            if (f, c) == (1, 4):  # la que ya se sacaron: aluminio roto
                curva(col, "Roto", [(x - 0.04, y, 0.005), (x, y + 0.02, 0.012), (x + 0.04, y - 0.01, 0.006)], alu,
                      radio=0.006)
                continue
            b = torno(col, "Burbuja", [(0.065, 0.0), (0.065, 0.02), (0.05, 0.045), (0.0, 0.05)], plastico, lados=32)
            b.location = (x, y, 0.004)
            p = torno(col, "Pastilla", [(0.0, 0.0), (0.05, 0.002), (0.052, 0.012), (0.045, 0.028), (0.0, 0.032)],
                      pastilla, lados=32)
            p.location = (x, y, 0.006)
    for k in range(4):  # textos impresos en el aluminio, entre las filas
        caja(col, "Impreso", (-0.32 + k * 0.21, 0.0, 0.0045), (0.12, 0.014, 0.001), impreso)
    texto(col, "Marca", "CALMAX 500", 0.05, (0.0, 0.205, 0.0046), impreso, negrita=True)


def calmantes_fuertes(col):
    """Frasco de pastillas naranja con tapa blanca a presión y etiqueta con la cruz."""
    frasco_m = liquido("Frasco", (0.95, 0.45, 0.05), 1.5)
    torno(col, "Frasco", [(0.0, 0.0), (0.2, 0.0), (0.21, 0.02), (0.21, 0.62), (0.19, 0.66), (0.0, 0.66)], frasco_m,
          lados=48)
    pastilla = polimero("Pastilla", (0.92, 0.55, 0.12), rug=0.5)
    for k in range(26):  # pastillas adentro, amontonadas
        a = k * 2.4
        r = 0.05 + (k % 3) * 0.05
        z = 0.06 + (k // 5) * 0.075
        p = caja(col, "Pastilla", (r * math.cos(a), r * math.sin(a), z), (0.07, 0.04, 0.03), pastilla, bisel=0.012)
        p.rotation_euler = (k * 0.7, k * 1.3, k)
    blanco = brillante("Tapa", (0.85, 0.85, 0.83), rug=0.35)
    tapa = torno(col, "Tapa", [(0.0, 0.64), (0.225, 0.64), (0.23, 0.66), (0.23, 0.8), (0.215, 0.82), (0.0, 0.82)],
                 blanco, lados=48)
    for k in range(60):  # estrías de la tapa
        a = k * 2 * math.pi / 60
        e = caja(col, "Estria", (0.231 * math.cos(a), 0.231 * math.sin(a), 0.73), (0.006, 0.01, 0.15), blanco)
        e.rotation_euler = (0, 0, a)
    etiqueta = papel("Etiqueta", (0.88, 0.86, 0.8))
    torno(col, "Etiqueta", [(0.212, 0.12), (0.212, 0.5)], etiqueta, lados=48, tapas=False)
    rojo = tinta("Rojo", (0.65, 0.04, 0.03))
    # La etiqueta abarca solo el frente: cruz roja y textos sobre la cara -Y
    caja(col, "CruzH", (0, -0.214, 0.33), (0.12, 0.004, 0.04), rojo)
    caja(col, "CruzV", (0, -0.214, 0.33), (0.04, 0.004, 0.12), rojo)
    for k, (linea, tam) in enumerate((("CALMAX FORTE", 0.03), ("60 comp. · 1 g", 0.022))):
        t = texto(col, "Texto", linea, tam, (0, -0.2145, 0.2 - k * 0.04), tinta("Negro", (0.05, 0.05, 0.05)),
                  negrita=k == 0)
        t.rotation_euler = (math.radians(90), 0, 0)


def botiquin_de_bolsillo(col):
    """Botiquín de bolsillo: estuche rojo de cordura con cruz blanca, cierre perimetral y cinta molle atrás."""
    rojo = tela("Rojo", (0.32, 0.02, 0.02), escala=170.0, pliegues=0.25)
    blanco = tela("Cruz", (0.75, 0.74, 0.7), escala=300.0)
    cuerpo = caja(col, "Cuerpo", (0, 0, 0), (0.62, 0.22, 0.78), rojo, bisel=0.09, segmentos=6)
    caja(col, "CruzH", (0, -0.112, 0.08), (0.28, 0.01, 0.09), blanco, bisel=0.005)
    caja(col, "CruzV", (0, -0.112, 0.08), (0.09, 0.01, 0.28), blanco, bisel=0.005)
    cierre = cinta("Cierre", (0.04, 0.01, 0.01), escala=900.0)
    caja(col, "Cierre", (0, 0, 0.0), (0.64, 0.035, 0.8), cierre, bisel=0.09, segmentos=6)
    caja(col, "Tirador", (0.2, -0.03, 0.4), (0.03, 0.012, 0.08), metal("Tirador", (0.2, 0.2, 0.21)), bisel=0.004)
    hilo_c = hilo("Hilo", (0.2, 0.02, 0.02))
    for z in (-0.3, 0.32):
        costura(col, "Costura", (-0.24, -0.112, z), (0.24, -0.112, z), hilo_c)
    caja(col, "Etiqueta", (0, -0.112, -0.24), (0.3, 0.01, 0.06), blanco)
    t = texto(col, "Texto", "PRIMEROS AUXILIOS", 0.03, (0, -0.118, -0.24), tinta("TextoRojo", (0.4, 0.02, 0.02)),
              negrita=True)
    t.rotation_euler = (math.radians(90), 0, 0)


def placa(col, color, leyenda, tinta_color):
    """Placa balística: rectángulo apenas curvo con las esquinas de arriba cortadas y leyenda pintada con plantilla."""
    pintura = polimero("Pintura", color, granulado=900.0, rug=0.65)
    bm = bmesh.new()
    contorno = [(-0.3, -0.42), (0.3, -0.42), (0.3, 0.22), (0.12, 0.42), (-0.12, 0.42), (-0.3, 0.22)]
    vs = [bm.verts.new((x, 0.0, z)) for x, z in contorno]
    cara = bm.faces.new(vs)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=8, use_grid_fill=True)
    res = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    for g in res["geom"]:
        if isinstance(g, bmesh.types.BMVert):
            g.co.y += 0.06
    for v in bm.verts:  # curvatura de la placa
        v.co.y += 0.12 * (v.co.x / 0.3) ** 2
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = _objeto(col, "Placa", bm, pintura)
    biselado(ob, 0.02, 4)
    letras = tinta("Plantilla", tinta_color)
    for k, (linea, tam) in enumerate(leyenda):
        t = texto(col, "Leyenda", linea, tam, (0, -0.01, 0.18 - k * 0.1), letras, negrita=True)
        t.rotation_euler = (math.radians(90), 0, 0)


def placa_de_acero(col):
    placa(col, (0.1, 0.12, 0.05), (("NIVEL III", 0.07), ("ACERO", 0.06), ("MANEJAR", 0.045), ("CON CUIDADO", 0.045)),
          (0.55, 0.55, 0.45))


def placa_de_acero_reforzada(col):
    placa(col, (0.05, 0.055, 0.058), (("NIVEL IV", 0.07), ("REFORZADA", 0.055), ("MANEJAR", 0.045),
                                      ("CON CUIDADO", 0.045)), (0.75, 0.32, 0.05))


def mochila(col, color, tamano=1.0, laterales=False, expedicion=False, franja=None):
    """Mochila de cordura: cuerpo con tapa redondeada, bolsillo de adelante con cierre, manija, tiradores y
    correas que asoman por los costados."""
    tela_m = tela("Tela", color, escala=170.0, pliegues=0.35)
    oscura = tela("Oscura", tuple(c * 0.5 for c in color), escala=170.0)
    plast = polimero("Plastico", (0.03, 0.03, 0.03), rug=0.5)
    cierre = cinta("Cierre", (0.015, 0.015, 0.017), escala=900.0)
    tirador = metal("Tirador", (0.25, 0.25, 0.26), 0.3)
    a = 0.62 * tamano
    cuerpo = caja(col, "Cuerpo", (0, 0, 0), (0.56, 0.3, a), tela_m, bisel=0.12, segmentos=6)
    caja(col, "Fondo", (0, 0.0, -a / 2 + 0.03), (0.58, 0.32, 0.08), oscura, bisel=0.04, segmentos=4)
    curva(col, "CierreArriba", [(-0.27, -0.12, a / 2 - 0.04), (-0.18, -0.15, a / 2 + 0.02), (0.18, -0.15, a / 2 + 0.02),
                                (0.27, -0.12, a / 2 - 0.04)], cierre, radio=0.012)
    bolsillo = caja(col, "Bolsillo", (0, -0.17, -a / 2 + 0.2 * tamano), (0.42, 0.1, 0.34 * tamano), tela_m, bisel=0.05,
                    segmentos=5)
    curva(col, "CierreBolsillo", [(-0.2, -0.22, -a / 2 + 0.36 * tamano), (0.0, -0.235, -a / 2 + 0.38 * tamano),
                                  (0.2, -0.22, -a / 2 + 0.36 * tamano)], cierre, radio=0.01)
    for x in (-0.18, 0.12):
        caja(col, "Tirador", (x, -0.235, -a / 2 + 0.33 * tamano), (0.025, 0.012, 0.06), tirador, bisel=0.004)
    if franja:
        caja(col, "Franja", (0, -0.226, -a / 2 + 0.15 * tamano), (0.38, 0.006, 0.035), tela("Franja", franja, 300.0))
    texto(col, "Logo", "RÍO", 0.06, (0, -0.226, -a / 2 + 0.24 * tamano), tinta("Logo", (0.8, 0.8, 0.78)),
          negrita=True).rotation_euler = (math.radians(90), 0, 0)
    curva(col, "Manija", [(-0.08, 0.04, a / 2 + 0.02), (0.0, 0.04, a / 2 + 0.11), (0.08, 0.04, a / 2 + 0.02)], oscura,
          radio=0.02)
    for lado in (-1, 1):  # breteles que asoman atrás, por los costados
        curva(col, "Bretel", [(0.2 * lado, 0.17, a / 2 - 0.05), (0.31 * lado, 0.21, 0.0),
                              (0.27 * lado, 0.18, -a / 2 + 0.06)], oscura, radio=0.028)
        caja(col, "Compresion", (0.282 * lado, -0.02, 0.06 * tamano), (0.012, 0.18, 0.035), oscura)
        caja(col, "HebillaComp", (0.29 * lado, -0.06, 0.06 * tamano), (0.014, 0.05, 0.05), plast, bisel=0.006)
        if laterales:
            caja(col, "Lateral", (0.31 * lado, 0.0, -a / 2 + 0.2), (0.1, 0.2, 0.3 * tamano), tela_m, bisel=0.04,
                 segmentos=4)
    if expedicion:  # colchoneta enrollada arriba y cuerda
        rollo = cilindro(col, "Colchoneta", (0, 0.02, a / 2 + 0.13), 0.12, 0.78, tela("Colchoneta", (0.45, 0.2, 0.04),
                                                                                    120.0), eje="X", lados=40)
        for x in (-0.22, 0.22):
            atadura = torno(col, "Atadura", [(0.124, -0.02), (0.13, 0.0), (0.124, 0.02)], oscura, lados=32, tapas=False)
            atadura.rotation_euler = (0, math.radians(90), 0)
            atadura.location = (x, 0.02, a / 2 + 0.13)


def mochila_mediana(col):
    mochila(col, (0.06, 0.065, 0.07), franja=(0.5, 0.5, 0.5))


def mochila_grande(col):
    mochila(col, (0.03, 0.06, 0.12), tamano=1.25, laterales=True, franja=(0.6, 0.3, 0.05))


def mochila_enorme(col):
    mochila(col, (0.05, 0.06, 0.03), tamano=1.45, laterales=True, expedicion=True)


def granada_aturdidora(col):
    """Granada aturdidora: cilindro de chapa con agujeros, palanca y argolla."""
    chapa = metal("Chapa", (0.16, 0.18, 0.16), 0.55, gastado=(0.55, 0.57, 0.55), desgaste=0.8)
    cuerpo = torno(col, "Cuerpo", [(0.0, 0.0), (0.14, 0.0), (0.15, 0.02), (0.15, 0.5), (0.13, 0.52), (0.0, 0.52)],
                   chapa, lados=48)
    for f in range(3):
        for k in range(6):
            a = k * math.pi / 3 + f * 0.5
            ag = cilindro(col, "Agujero", (0.15 * math.cos(a), 0.15 * math.sin(a), 0.12 + f * 0.13), 0.028, 0.1, chapa,
                          lados=16)
            ag.rotation_euler = (math.radians(90), 0, a + math.pi / 2)
            cortar(cuerpo, ag)
    franja = tinta("Franja", (0.75, 0.6, 0.05))
    torno(col, "Franja", [(0.152, 0.43), (0.152, 0.47)], franja, lados=48, tapas=False)
    _espoleta(col, 0.52, chapa)


def _espoleta(col, z, mat):
    """Espoleta: cabezal, palanca que baja por el costado, pasador y argolla."""
    torno(col, "Cabezal", [(0.0, z), (0.07, z), (0.07, z + 0.08), (0.05, z + 0.1), (0.0, z + 0.1)], mat, lados=32)
    palanca = curva(col, "Palanca", [(0.0, z + 0.1), (0.08, z + 0.1), (0.16, z + 0.02), (0.17, z - 0.25)], mat,
                    ancho=0.06, grosor=0.012, ejes=("X", "Z", -0.0))
    argolla = torno(col, "Argolla", [(0.06, -0.008), (0.068, 0.0), (0.06, 0.008), (0.052, 0.0), (0.06, -0.008)],
                    metal("Argolla", (0.6, 0.6, 0.62), 0.25), lados=32, tapas=False)
    argolla.location = (-0.1, -0.02, z + 0.06)
    argolla.rotation_euler = (math.radians(80), 0, math.radians(20))
    cilindro(col, "Pasador", (-0.03, 0.0, z + 0.06), 0.01, 0.12, mat, eje="X")


def granada(col):
    """Granada de mano ovalada, verde oliva, con su espoleta."""
    pintura = polimero("Oliva", (0.08, 0.1, 0.04), rug=0.55)
    torno(col, "Cuerpo", [(0.0, 0.0), (0.1, 0.01), (0.17, 0.07), (0.2, 0.17), (0.19, 0.3), (0.13, 0.4), (0.06, 0.44),
                          (0.0, 0.44)], pintura, lados=48)
    franja = tinta("Franja", (0.7, 0.55, 0.05))
    torno(col, "Franja", [(0.198, 0.2), (0.199, 0.23)], franja, lados=48, tapas=False)
    _espoleta(col, 0.43, metal("Espoleta", (0.32, 0.33, 0.3), 0.35, gastado=(0.7, 0.7, 0.68)))


def inyectable(col, cuerpo_c=(0.55, 0.56, 0.58), punta_c=(0.65, 0.04, 0.03), etiqueta_c=(0.85, 0.83, 0.78),
               leyenda="CALMAX INY."):
    """Autoinyector: tubo con punta de color, tapa de seguridad, ventana del líquido y etiqueta."""
    cuerpo = brillante("Cuerpo", cuerpo_c, rug=0.3)
    punta = brillante("Punta", punta_c, rug=0.3)
    torno(col, "Tubo", [(0.0, -0.5), (0.065, -0.5), (0.07, -0.48), (0.07, 0.32), (0.0, 0.32)], cuerpo, lados=40)
    torno(col, "Punta", [(0.0, 0.32), (0.07, 0.32), (0.07, 0.42), (0.055, 0.48), (0.0, 0.48)], punta, lados=40)
    torno(col, "Tapa", [(0.0, -0.62), (0.05, -0.62), (0.075, -0.56), (0.075, -0.49), (0.0, -0.49)],
          brillante("Seguro", (0.1, 0.25, 0.65), rug=0.3), lados=40)
    caja(col, "Etiqueta", (0, -0.071, -0.06), (0.1, 0.004, 0.5), papel("Etiqueta", etiqueta_c))
    caja(col, "Ventana", (0, -0.0725, 0.16), (0.05, 0.002, 0.1), liquido("Liquido", (0.85, 0.75, 0.2), 1.0))
    t = texto(col, "Texto", leyenda, 0.03, (0, -0.0745, -0.06), tinta("Texto", (0.05, 0.05, 0.05)), negrita=True)
    t.rotation_euler = (math.radians(90), math.radians(-90), 0)


def inyectable_de_adrenalina(col):
    inyectable(col, cuerpo_c=(0.85, 0.65, 0.05), punta_c=(0.08, 0.3, 0.75), etiqueta_c=(0.1, 0.1, 0.12),
               leyenda="ADRENALINA")


OBJETOS = {
    "rinonera": (rinonera, (0, 0, -8), 28, 18),
    "rinonera_poco_comun": (lambda c: rinonera(c, (0.07, 0.075, 0.025), molle=True), (0, 0, -8), 28, 18),
    "rinonera_epica": (lambda c: rinonera(c, (0.018, 0.018, 0.02), molle=True), (0, 0, -8), 28, 18),
    "rinonera_legendaria": (lambda c: rinonera(c, (0.16, 0.11, 0.055), molle=True, extra=True), (0, 0, -8), 28, 18),
    "chaleco_liviano": (chaleco, (0, 0, 0), 22, 14),
    "chaleco_mediano": (lambda c: chaleco(c, (0.03, 0.032, 0.035), ("bolsillos",)), (0, 0, 0), 22, 14),
    "chaleco_tactico": (lambda c: chaleco(c, (0.15, 0.1, 0.05), ("cargadores",)), (0, 0, 0), 22, 14),
    "chaleco_pesado": (lambda c: chaleco(c, (0.06, 0.07, 0.045), ("cuello", "bolsillos")), (0, 0, 0), 22, 14),
    "calmantes": (calmantes, (0, 0, 12), 0, 58),
    "calmantes_fuertes": (calmantes_fuertes, (0, 0, 0), 14, 14),
    "botiquin_de_bolsillo": (botiquin_de_bolsillo, (0, 0, -12), 18, 14),
    "placa_de_acero": (placa_de_acero, (0, 0, -14), 14, 10),
    "placa_de_acero_reforzada": (placa_de_acero_reforzada, (0, 0, -14), 14, 10),
    "mochila_mediana": (mochila_mediana, (0, 0, -16), 18, 12),
    "mochila_grande": (mochila_grande, (0, 0, -16), 18, 12),
    "mochila_enorme": (mochila_enorme, (0, 0, -16), 18, 12),
    "granada_aturdidora": (granada_aturdidora, (0, 22, 0), 10, 12),
    "granada": (granada, (0, 18, 0), 10, 12),
    "inyectable": (inyectable, (0, -40, 0), 0, 14),
    "inyectable_de_adrenalina": (inyectable_de_adrenalina, (0, -40, 0), 0, 14),
}
