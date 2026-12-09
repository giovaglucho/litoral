# Íconos de la familia aparatos. Cada entrada de OBJETOS: id -> (función que modela, giro, azimut y elevación de la cámara).
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


def ganzua(col):
    """Ganzúa y tensor cruzados en X: el gancho con mango ancho de goma con su agujero, el tensor de chapa doblada."""
    acero = metal("AceroGanzua", (0.32, 0.32, 0.34), 0.25, gastado=(0.7, 0.7, 0.72), desgaste=0.8, bisel=0.004)
    negro = goma("MangoNegro", (0.03, 0.03, 0.033))
    # Gancho: chapa de 0,04 de ancho con la punta doblada y mango de goma con agujero para colgar
    hoja = perfil(col, "Gancho", [(-0.05, -0.02), (0.5, -0.02), (0.56, 0.0), (0.6, 0.07), (0.585, 0.1),
                                  (0.56, 0.095), (0.565, 0.055), (0.535, 0.02), (-0.05, 0.02)], 0.018, acero,
                  plano="XY", bisel=0.004, segmentos=2)
    mango = perfil(col, "Mango", [(-0.5, -0.06), (-0.04, -0.045), (0.02, -0.03), (0.02, 0.03), (-0.04, 0.045),
                                  (-0.5, 0.06)], 0.05, negro, plano="XY")
    biselado(mango, 0.018, 4)
    cortar(mango, cilindro(col, "Agujero", (-0.43, 0.0, 0.0), 0.022, 0.2, negro))
    grupo(col, "GanchoPieza", (hoja, mango, bpy.data.objects["Agujero"]), (0, 0, 0.02), (0, 0, 35))
    # Tensor: barra plana en L que cruza por abajo
    barra = perfil(col, "Tensor", [(-0.5, -0.022), (0.42, -0.022), (0.42, 0.022), (-0.5, 0.022)], 0.02, acero,
                   plano="XY", bisel=0.005, segmentos=2)
    pata = perfil(col, "TensorPata", [(0.4, -0.022), (0.44, -0.022), (0.44, 0.022), (0.4, 0.022)], 0.12, acero,
                  plano="XY", bisel=0.005, segmentos=2)
    pata.location = (0, 0, 0.05)
    grupo(col, "TensorPieza", (barra, pata), (0.02, 0.0, -0.03), (0, 0, -40))


def camara_de_accion(col, carcasa_c=(0.62, 0.63, 0.62), acento_c=(0.03, 0.03, 0.035), dorado_aro=False):
    """Cámara de acción en su arnés de pecho: carcasa con lente grande, pantallita, botón y correas."""
    carcasa = brillante("Carcasa", carcasa_c, rug=0.3)
    acento = brillante("Acento", acento_c, rug=0.35)
    caja(col, "Cuerpo", (0, 0, 0), (0.42, 0.26, 0.32), carcasa, bisel=0.05, segmentos=5)
    caja(col, "Frente", (0, -0.132, 0), (0.4, 0.01, 0.3), acento, bisel=0.03)
    aro = metal("Aro", (0.75, 0.55, 0.2) if dorado_aro else (0.25, 0.25, 0.27), 0.25)
    torno(col, "Lente", [(0.0, 0.0), (0.1, 0.0), (0.1, 0.05), (0.085, 0.07), (0.0, 0.07)], aro,
          lados=48).rotation_euler = (math.radians(90), 0, 0)
    objs = [o for o in col.objects if o.name.startswith("Lente")]
    objs[-1].location = (0.08, -0.135, 0.04)
    vid = vidrio("Cristal", (0.6, 0.75, 1.0), 0.0)
    c = cilindro(col, "Cristal", (0.08, -0.21, 0.04), 0.065, 0.01, vid, eje="Y", lados=48)
    cilindro(col, "Fondo", (0.08, -0.2, 0.04), 0.06, 0.004, pantalla("Iris", (0.05, 0.3, 0.6), (0.0, 0.05, 0.15), 0.4),
             eje="Y", lados=48)
    caja(col, "Pantallita", (-0.12, -0.138, 0.05), (0.12, 0.004, 0.1), pantalla("Pantalla", (0.2, 0.3, 0.45),
                                                                               (0.05, 0.08, 0.12), 0.5), bisel=0.01)
    cilindro(col, "Rec", (-0.12, -0.14, -0.06), 0.022, 0.006, pantalla("Rec", (0.9, 0.05, 0.03), (0.9, 0.05, 0.03), 3.0),
             eje="Y", lados=24)
    caja(col, "Boton", (0.1, 0.0, 0.17), (0.1, 0.06, 0.03), acento, bisel=0.012)
    # Arnés: base con hebilla y correas que salen a los costados y abajo
    correa = cinta("Correa", (0.03, 0.03, 0.033))
    caja(col, "Base", (0, 0.16, -0.06), (0.3, 0.06, 0.3), acento, bisel=0.02)
    # Correas del arnés en el plano de atrás de la cámara: dos para arriba (hombros) y dos para los costados
    for lado in (-1, 1):
        curva(col, "Hombro", [(lado * 0.1, 0.05), (lado * 0.2, 0.25), (lado * 0.26, 0.45)], correa, ancho=0.06,
              grosor=0.012, ejes=("X", "Z", -0.19), orden=3)
        curva(col, "Costado", [(lado * 0.14, -0.12), (lado * 0.4, -0.16), (lado * 0.66, -0.14)], correa, ancho=0.06,
              grosor=0.012, ejes=("X", "Z", -0.19), orden=3)
        caja(col, "Hebilla", (lado * 0.42, 0.19, -0.16), (0.08, 0.02, 0.075), acento, bisel=0.01)


def radio_de_la_policia(col):
    """Handy de la policía: cuerpo negro granulado, antena, perilla, pantalla verde, teclado y clip."""
    cuerpo = polimero("Cuerpo", (0.03, 0.03, 0.033), granulado=500.0, rug=0.6)
    caja(col, "Cuerpo", (0, 0, 0), (0.3, 0.14, 0.62), cuerpo, bisel=0.04, segmentos=4)
    caja(col, "Bateria", (0, 0.08, -0.05), (0.27, 0.05, 0.5), cuerpo, bisel=0.02)
    goma_m = goma("Antena", (0.02, 0.02, 0.02))
    torno(col, "Antena", [(0.0, 0.0), (0.035, 0.0), (0.03, 0.12), (0.018, 0.42), (0.022, 0.45), (0.0, 0.46)],
          goma_m, lados=24).location = (0.08, 0.0, 0.31)
    perilla = torno(col, "Perilla", [(0.0, 0.0), (0.04, 0.0), (0.04, 0.08), (0.0, 0.08)], goma_m, lados=24)
    perilla.location = (-0.07, 0.0, 0.31)
    lcd = pantalla("LCD", (0.55, 0.75, 0.25), (0.42, 0.6, 0.18), 0.6)
    caja(col, "LCD", (0, -0.072, 0.17), (0.2, 0.004, 0.12), lcd, bisel=0.01)
    negro = tinta("LCDTexto", (0.05, 0.08, 0.02))
    t = texto(col, "Canal", "CH 07", 0.05, (0, -0.0745, 0.17), negro, negrita=True)
    t.rotation_euler = (math.radians(90), 0, 0)
    teclas = brillante("Teclas", (0.12, 0.12, 0.13), rug=0.4)
    for f in range(4):
        for c in range(3):
            caja(col, "Tecla", (-0.07 + c * 0.07, -0.074, 0.03 - f * 0.065), (0.055, 0.012, 0.045), teclas, bisel=0.01)
    caja(col, "Parlante", (0, -0.071, -0.24), (0.2, 0.004, 0.08), tinta("Rejilla", (0.01, 0.01, 0.01)))
    for k in range(6):
        caja(col, "Ranura", (0, -0.0725, -0.21 - k * 0.013), (0.18, 0.003, 0.004), teclas)
    caja(col, "PTT", (-0.155, 0, 0.08), (0.02, 0.08, 0.16), goma_m, bisel=0.01)
    caja(col, "Clip", (0, 0.125, 0.05), (0.12, 0.02, 0.36), metal("Clip", (0.3, 0.3, 0.32), 0.35), bisel=0.008)
    texto(col, "Marca", "POLICÍA", 0.035, (0, -0.0745, 0.27), tinta("Marca", (0.7, 0.7, 0.7)),
          negrita=True).rotation_euler = (math.radians(90), 0, 0)


def tablet_de_claves(col):
    """Tablet reforzada con esquineros de goma; en la pantalla, un candado y el teclado numérico."""
    goma_m = goma("Goma", (0.04, 0.04, 0.045))
    caja(col, "Cuerpo", (0, 0, 0), (1.0, 0.7, 0.05), goma_m, bisel=0.05, segmentos=4)
    for sx in (-1, 1):
        for sy in (-1, 1):
            caja(col, "Esquinero", (sx * 0.46, sy * 0.31, 0.0), (0.14, 0.14, 0.07), goma_m, bisel=0.03, segmentos=4)
    pan = pantalla("Fondo", (0.02, 0.25, 0.55), (0.0, 0.05, 0.18), 0.9)
    caja(col, "Pantalla", (0, 0, 0.0255), (0.84, 0.56, 0.001), pan)
    luz = pantalla("Luz", (0.6, 0.9, 1.0), (0.6, 0.9, 1.0), 2.5)
    # Candado
    cuerpo = caja(col, "Candado", (-0.22, 0.0, 0.0265), (0.16, 0.13, 0.001), luz, bisel=0.015)
    curva(col, "Arco", [(-0.27, 0.06, 0.0265), (-0.27, 0.13, 0.0265), (-0.17, 0.13, 0.0265), (-0.17, 0.06, 0.0265)],
          luz, radio=0.012, orden=3)
    caja(col, "Ojo", (-0.22, 0.0, 0.0275), (0.025, 0.05, 0.001), pan)
    # Teclado numérico con 4 dígitos arriba
    for k in range(12):
        f, c = divmod(k, 3)
        caja(col, "Tecla", (0.12 + c * 0.1, 0.12 - f * 0.08, 0.0265), (0.08, 0.06, 0.001),
             pantalla(f"Tecla{k}", (0.1, 0.4, 0.75), (0.1, 0.4, 0.75), 0.8), bisel=0.01)
    for k in range(4):
        cilindro(col, "Digito", (0.1 + k * 0.08, 0.21, 0.0265), 0.016, 0.001, luz, lados=24)


def hoja_de_ruta_de_carga(col):
    """Tablilla con la hoja de ruta del cargamento: tabla, pinza, planilla con renglones y una birome."""
    madera = carton("Tablilla", (0.33, 0.2, 0.09))
    caja(col, "Tablilla", (0, 0, 0), (0.74, 1.0, 0.025), madera, bisel=0.02)
    hoja = papel("Hoja", (0.86, 0.84, 0.78))
    caja(col, "Hoja", (0.0, -0.04, 0.015), (0.66, 0.86, 0.003), hoja)
    caja(col, "Hoja2", (0.02, -0.05, 0.0135), (0.66, 0.86, 0.003), papel("Hoja2", (0.75, 0.6, 0.6)))
    negro = tinta("Negro", (0.05, 0.05, 0.08))
    azul = tinta("Birome", (0.05, 0.1, 0.45))
    texto(col, "Titulo", "HOJA DE RUTA", 0.05, (-0.06, 0.3, 0.0175), negro, negrita=True)
    for f in range(9):  # planilla
        caja(col, "Fila", (0.0, 0.21 - f * 0.07, 0.0172), (0.6, 0.003, 0.001), negro)
        if f < 7:
            caja(col, "Dato", (-0.15 + (f % 3) * 0.04, 0.18 - f * 0.07, 0.0173), (0.18 + 0.05 * (f % 2), 0.012, 0.001),
                 azul)
            cilindro(col, "Tilde", (0.24, 0.18 - f * 0.07, 0.0173), 0.012, 0.001, azul, lados=12)
    for x in (-0.1, 0.12):
        caja(col, "Columna", (x, -0.07, 0.0172), (0.003, 0.56, 0.001), negro)
    pinza = metal("Pinza", (0.6, 0.6, 0.62), 0.2)
    caja(col, "Pinza", (0, 0.43, 0.03), (0.3, 0.1, 0.03), pinza, bisel=0.012)
    curva(col, "Alambre", [(-0.1, 0.4, 0.05), (-0.1, 0.33, 0.07), (0.1, 0.33, 0.07), (0.1, 0.4, 0.05)], pinza,
          radio=0.008)
    birome = brillante("Birome", (0.05, 0.12, 0.5), rug=0.3)
    b = cilindro(col, "Birome", (0.0, 0.0, 0.0), 0.02, 0.6, birome, eje="X", lados=16)
    p = torno(col, "Punta", [(0.0, 0.0), (0.02, 0.0), (0.005, 0.06), (0.0, 0.065)], brillante("Blanco", (0.85, 0.85, 0.8)),
              lados=16)
    p.location = (0.3, 0.0, 0.0)
    p.rotation_euler = (0, math.radians(90), 0)
    grupo(col, "BiromeG", [b, p], (0.12, -0.32, 0.04), (0, 0, 30))


def llave_maestra(col):
    """Llave maestra grande de bronce, de paletón, con un aro."""
    bronce = metal("Bronce", (0.55, 0.38, 0.12), 0.25, gastado=(0.9, 0.72, 0.4), desgaste=0.7)
    ojo = torno(col, "Ojo", [(0.12, -0.02), (0.2, -0.025), (0.21, 0.0), (0.2, 0.025), (0.12, 0.02), (0.12, -0.02)],
                bronce, lados=48, tapas=False)
    ojo.location = (-0.42, 0, 0)
    cortar_ = None
    for k in range(4):  # rulos decorativos del ojo
        a = k * math.pi / 2 + math.pi / 4
        torno(col, "Rulo", [(0.03, -0.015), (0.05, -0.015), (0.05, 0.015), (0.03, 0.015), (0.03, -0.015)], bronce,
              lados=24, tapas=False).location = (-0.42 + 0.075 * math.cos(a), 0.075 * math.sin(a), 0)
    cilindro(col, "Cana", (0.05, 0, 0), 0.035, 0.75, bronce, eje="X", lados=24, bisel=0.006)
    torno(col, "Collar", [(0.0, 0.0), (0.06, 0.0), (0.06, 0.04), (0.0, 0.04)], bronce, lados=24).rotation_euler = (
        0, math.radians(90), 0)
    [o for o in col.objects if o.name.startswith("Collar")][-1].location = (-0.22, 0, 0)
    paleton = perfil(col, "Paleton", [(0.28, 0.0), (0.42, 0.0), (0.42, -0.08), (0.38, -0.08), (0.38, -0.14),
                                      (0.42, -0.14), (0.42, -0.2), (0.33, -0.2), (0.33, -0.12), (0.28, -0.12)],
                     0.035, bronce, plano="XY", bisel=0.006, segmentos=2)
    aro = metal("Aro", (0.62, 0.62, 0.65), 0.2)
    a = torno(col, "Aro", [(0.2, -0.012), (0.212, 0.0), (0.2, 0.012), (0.188, 0.0), (0.2, -0.012)], aro, lados=64,
              tapas=False)
    a.location = (-0.72, 0.0, 0.0)
    a.rotation_euler = (math.radians(70), 0, 0)


def pendrive_para_hackear(col):
    """Pendrive con un cable enrulado a una plaqueta verde con chips y luces."""
    cuerpo = brillante("Cuerpo", (0.03, 0.03, 0.035), rug=0.3)
    caja(col, "Pendrive", (-0.42, 0.25, 0.0), (0.26, 0.1, 0.06), cuerpo, bisel=0.02)
    metal_m = metal("Ficha", (0.7, 0.7, 0.72), 0.2, rayas=False)
    ficha = caja(col, "Ficha", (-0.62, 0.25, 0.0), (0.14, 0.08, 0.035), metal_m, bisel=0.004)
    cortar(ficha, caja(col, "Ventanita", (-0.65, 0.25, 0.02), (0.03, 0.025, 0.02), metal_m))
    caja(col, "Azul", (-0.6, 0.25, 0.0), (0.08, 0.06, 0.012), brillante("Azul", (0.05, 0.2, 0.7)))
    cable = goma("Cable", (0.03, 0.03, 0.035))
    curva(col, "Cable", [(-0.29, 0.25, 0.0), (-0.15, 0.3, 0.02), (-0.1, 0.12, 0.0), (0.0, 0.08, 0.02),
                         (0.08, 0.02, 0.0), (0.12, -0.05, 0.0)], cable, radio=0.018, orden=4)
    pcb = brillante("Plaqueta", (0.02, 0.22, 0.06), rug=0.35, cantos=0.0)
    caja(col, "Plaqueta", (0.3, -0.18, 0.0), (0.48, 0.34, 0.02), pcb, bisel=0.008)
    negro = brillante("Chip", (0.02, 0.02, 0.02), rug=0.4)
    caja(col, "Chip", (0.3, -0.18, 0.02), (0.14, 0.14, 0.02), negro, bisel=0.004)
    for k in range(8):
        for lado in (-1, 1):
            caja(col, "Pata", (0.243 + k * 0.016, -0.18 + lado * 0.078, 0.013), (0.006, 0.02, 0.004), metal_m)
    caja(col, "Chip2", (0.46, -0.1, 0.02), (0.07, 0.1, 0.02), negro, bisel=0.004)
    oro = dorado("Pistas")
    for k in range(6):
        caja(col, "Pista", (0.15 + k * 0.012, -0.28, 0.0105), (0.004, 0.12, 0.001), oro)
    caja(col, "Conector", (0.1, -0.06, 0.02), (0.06, 0.06, 0.03), metal_m, bisel=0.004)
    for k, color in enumerate(((0.1, 1.0, 0.2), (1.0, 0.2, 0.1))):
        caja(col, "Led", (0.48, -0.28 + k * 0.05, 0.015), (0.02, 0.02, 0.012), pantalla(f"Led{k}", color, color, 4.0))


def minitaladro(col):
    """Minitaladro a batería: cuerpo rojo y negro, mandril de metal, mecha y batería abajo."""
    rojo = brillante("Rojo", (0.45, 0.03, 0.02), rug=0.35)
    negro = polimero("Negro", (0.03, 0.03, 0.03), granulado=500.0, rug=0.6)
    cuerpo = perfil(col, "Cuerpo", [(-0.3, -0.06), (0.15, -0.08), (0.22, -0.04), (0.22, 0.1), (0.15, 0.14),
                                    (-0.25, 0.14), (-0.32, 0.08)], 0.18, rojo, bisel=0.04, segmentos=4)
    mango = perfil(col, "Mango", [(-0.18, -0.06), (-0.05, -0.06), (-0.06, -0.38), (-0.2, -0.38)], 0.15, negro,
                   bisel=0.04, segmentos=4)
    caja(col, "Bateria", (-0.12, 0.0, -0.44), (0.3, 0.2, 0.12), negro, bisel=0.03, segmentos=4)
    caja(col, "Gatillo", (-0.03, 0.0, -0.12), (0.05, 0.05, 0.08), negro, bisel=0.015)
    acero = metal("Acero", (0.6, 0.6, 0.63), 0.25)
    torno(col, "Mandril", [(0.0, 0.0), (0.07, 0.0), (0.07, 0.1), (0.04, 0.16), (0.0, 0.16)], acero,
          lados=32).rotation_euler = (0, math.radians(90), 0)
    [o for o in col.objects if o.name.startswith("Mandril")][-1].location = (0.22, 0.0, 0.03)
    mecha = cilindro(col, "Mecha", (0.48, 0.0, 0.03), 0.016, 0.22, metal("Mecha", (0.35, 0.3, 0.2), 0.3), eje="X",
                     lados=12)
    tw = mecha.modifiers.new("Rosca", "SIMPLE_DEFORM")
    tw.deform_method = "TWIST"
    tw.angle = math.radians(720)
    tw.deform_axis = "Z"
    for k in range(5):
        caja(col, "Ventilacion", (-0.2 + k * 0.035, -0.091, 0.06), (0.012, 0.004, 0.08), negro)
    texto(col, "Marca", "TORNADO", 0.05, (-0.02, -0.092, 0.02), tinta("Marca", (0.9, 0.9, 0.88)),
          negrita=True).rotation_euler = (math.radians(90), 0, 0)


def llaves_de_cajas_de_seguridad(col):
    """Manojo de llaves de cajas de seguridad en una argolla, con chapitas numeradas."""
    aro = metal("Argolla", (0.62, 0.62, 0.65), 0.2)
    torno(col, "Argolla", [(0.14, -0.01), (0.152, 0.0), (0.14, 0.01), (0.128, 0.0), (0.14, -0.01)], aro, lados=64,
          tapas=False).location = (-0.3, 0.25, 0.0)
    for k, (giro, color, numero) in enumerate(((-15, (0.6, 0.6, 0.62), "117"), (10, (0.55, 0.4, 0.15), "204"),
                                               (35, (0.6, 0.6, 0.62), "352"))):
        m = metal(f"Llave{k}", color, 0.25, gastado=tuple(min(1, c + 0.25) for c in color))
        partes = [torno(col, "Cabeza", [(0.0, -0.015), (0.09, -0.015), (0.1, 0.0), (0.09, 0.015), (0.0, 0.015)], m,
                        lados=8)]
        agujero = cilindro(col, "Agujero", (-0.04, 0, 0), 0.02, 0.1, m, lados=16)
        cortar(partes[0], agujero)
        partes.append(agujero)
        partes.append(caja(col, "Cana", (0.32, 0.0, 0.0), (0.46, 0.05, 0.025), m, bisel=0.006))
        for j in range(6):  # dientes
            partes.append(caja(col, "Diente", (0.2 + j * 0.065, -0.035, 0.0), (0.035, 0.03 + 0.02 * ((j * 7 + k) % 3), 0.025),
                               m, bisel=0.003))
        chapita = brillante(f"Chapita{k}", ((0.65, 0.05, 0.04), (0.05, 0.2, 0.6), (0.85, 0.6, 0.05))[k], rug=0.3)
        partes.append(cilindro(col, "Chapita", (0.0, 0.0, 0.02), 0.075, 0.012, chapita, lados=32))
        t = texto(col, "Numero", numero, 0.06, (0.0, 0.0, 0.027), tinta("Num", (0.95, 0.95, 0.9)), negrita=True)
        partes.append(t)
        grupo(col, f"Llave{k}G", partes, (-0.3 + 0.14 * math.cos(math.radians(giro + 200)),
                                          0.25 + 0.14 * math.sin(math.radians(giro + 200)), k * 0.03),
              (0, 0, giro - 60))


OBJETOS = {
    "ganzua": (ganzua, (0, 0, 0), 0, 70),
    "camara_de_accion": (camara_de_accion, (0, 0, -20), 18, 26),
    "camara_de_accion_epica": (lambda c: camara_de_accion(c, (0.55, 0.15, 0.02)), (0, 0, -20), 18, 26),
    "camara_de_accion_legendaria": (lambda c: camara_de_accion(c, (0.03, 0.03, 0.035), (0.03, 0.03, 0.035), True),
                                    (0, 0, -20), 18, 26),
    "radio_de_la_policia": (radio_de_la_policia, (0, 0, -22), 18, 12),
    "tablet_de_claves": (tablet_de_claves, (0, 0, -10), 0, 56),
    "hoja_de_ruta_de_carga": (hoja_de_ruta_de_carga, (0, 0, -16), 0, 62),
    "llave_maestra": (llave_maestra, (0, 0, 28), 0, 60),
    "pendrive_para_hackear": (pendrive_para_hackear, (0, 0, -10), 0, 52),
    "minitaladro": (minitaladro, (0, 0, -18), 18, 12),
    "llaves_de_cajas_de_seguridad": (llaves_de_cajas_de_seguridad, (0, 0, 0), 0, 62),
}
