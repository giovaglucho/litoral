# Íconos de la familia botín: lo que hoy se saquea, se compra o se gana en el juego (kiosco, contenedores, paquetes,
# golpes, fichas de la ruleta). Cada entrada de OBJETOS: id -> (función que modela, giro, azimut, elevación).
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


def _blob(col, nombre, medidas, mat, ruido=0.18, escala_ruido=2.2, semilla=0.0, niveles=3):
    """Bulto blando (bolsa, almohadón): esfera subdividida, estirada y abollada."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=niveles, radius=1.0)
    for v in bm.verts:
        n = Vector((v.co.x * escala_ruido + semilla, v.co.y * escala_ruido, v.co.z * escala_ruido))
        import mathutils.noise as mn
        d = 1.0 + ruido * mn.noise(n)
        v.co = Vector((v.co.x * medidas[0] * d, v.co.y * medidas[1] * d, v.co.z * medidas[2] * d))
    ob = _objeto(col, nombre, bm, mat)
    subdividido(ob, 1)
    return ob


# ================================================================ basura y paquete

def _bolsa(col, nombre, lugar, alto, semilla, giro):
    bolsa = polimero(nombre + "Plastico", (0.035, 0.036, 0.04), rug=0.25)
    cuerpo = _blob(col, nombre, (0.3, 0.28, alto), bolsa, ruido=0.2, escala_ruido=2.6, semilla=semilla)
    tex = bpy.data.textures.new(nombre + "Arrugas", "CLOUDS")
    tex.noise_scale = 0.05
    d = cuerpo.modifiers.new("Arrugas", "DISPLACE")
    d.texture = tex
    d.strength = 0.03
    partes = [cuerpo]
    # Pliegues que suben juntándose en el cuello
    for k in range(7):
        a = k * 2 * math.pi / 7 + semilla
        partes.append(curva(col, nombre + "Pliegue", [(0.27 * math.cos(a), 0.25 * math.sin(a), alto * 0.35),
                                                      (0.16 * math.cos(a + 0.2), 0.15 * math.sin(a + 0.2), alto * 0.8),
                                                      (0.05 * math.cos(a + 0.3), 0.05 * math.sin(a + 0.3), alto * 1.02)],
                            bolsa, radio=0.014))
    partes.append(torno(col, nombre + "Cuello", [(0.0, alto * 0.9), (0.1, alto * 0.9), (0.04, alto + 0.06),
                                                 (0.035, alto + 0.1), (0.06, alto + 0.13), (0.0, alto + 0.15)],
                        bolsa, lados=16))
    for lado in (-1, 1):  # orejas del nudo
        oreja = _blob(col, nombre + "Oreja", (0.03, 0.11, 0.03), bolsa, ruido=0.2, semilla=lado + semilla, niveles=2)
        oreja.location = (0.0, lado * 0.09, alto + 0.19)
        oreja.rotation_euler = (math.radians(lado * -40), 0, 0)
        partes.append(oreja)
    return grupo(col, nombre + "G", partes, lugar, giro)


def basura(col):
    """Dos bolsas de consorcio negras, llenas y atadas con el nudo de dos orejas."""
    _bolsa(col, "Bolsa1", (-0.28, 0.06, 0.0), 0.36, 3.1, (0, 0, 20))
    _bolsa(col, "Bolsa2", (0.3, -0.04, -0.06), 0.3, 7.7, (0, 8, -30))


def paquete(col):
    """Caja de envío de cartón con cinta de embalar y etiqueta con código de barras."""
    c = carton("Carton")
    caja(col, "Caja", (0, 0, 0), (0.8, 0.6, 0.5), c, bisel=0.02)
    cinta_m = brillante("CintaEmbalar", (0.5, 0.34, 0.14), rug=0.15)
    caja(col, "CintaArriba", (0, 0, 0.251), (0.81, 0.16, 0.004), cinta_m)
    caja(col, "CintaFrente", (0.0, -0.301, 0.17), (0.16, 0.004, 0.17), cinta_m)
    caja(col, "CintaCostado", (0.401, 0.0, 0.0), (0.004, 0.16, 0.5), cinta_m)
    blanco = papel("Etiqueta", (0.82, 0.8, 0.74))
    negro = tinta("Codigo", (0.02, 0.02, 0.02))
    caja(col, "Etiqueta", (-0.2, -0.302, -0.05), (0.28, 0.003, 0.22), blanco)
    for i in range(22):
        ancho = 0.004 if i % 3 else 0.008
        caja(col, "Barra", (-0.31 + i * 0.01, -0.3035, -0.11), (ancho, 0.002, 0.07), negro)
    for k, linea in enumerate(("ENVÍO EXPRESS", "CÓRDOBA 1250", "ROSA. 2000")):
        t = texto(col, "Dato", linea, 0.026, (-0.33, -0.3036, 0.04 - k * 0.032), negro, "ArchivoNarrow.ttf",
                  alinear="LEFT")
        t.rotation_euler = (math.radians(90), 0, 0)
    # Flechas de "este lado arriba" impresas en el costado
    flecha = tinta("Impreso", (0.12, 0.07, 0.03))
    for dx in (-0.06, 0.06):
        f = perfil(col, "Flecha", [(-0.02, -0.06), (0.02, -0.06), (0.02, 0.02), (0.045, 0.02), (0.0, 0.07),
                                   (-0.045, 0.02), (-0.02, 0.02)], 0.002, flecha, plano="XZ")
        f.location = (0.2 + dx, -0.302, 0.08)


# ================================================================ plata

def _fajo(col, nombre, lugar, giro, color, claro, valor, faja=None, ancho=0.72, alto=0.33, grosor=0.12):
    bill = billete(nombre + "Billete", color, claro)
    canto = papel(nombre + "Canto", tuple((a + b) / 2 for a, b in zip(color, claro)))
    partes = [caja(col, nombre + "Pila", (0, 0, 0), (ancho, alto, grosor), canto, bisel=0.006)]
    # Hojas sueltas en los cantos (no quedan perfectas)
    for i in range(5):
        h = caja(col, nombre + "Hoja", (0.004 * (i - 2), 0.003 * (2 - i), grosor / 2 - 0.004 - i * 0.024),
                 (ancho, alto, 0.004), canto)
        h.rotation_euler = (0, 0, math.radians(0.8 * (i - 2)))
        partes.append(h)
    arriba = caja(col, nombre + "Arriba", (0, 0, grosor / 2 + 0.001), (ancho, alto, 0.003), bill)
    partes.append(arriba)
    oscuro = tinta(nombre + "Tinta", tuple(c * 0.35 for c in color))
    z = grosor / 2 + 0.003
    # Marco, óvalo del retrato y valores en las esquinas
    for (x, y, w, h) in ((0, alto / 2 - 0.02, ancho - 0.04, 0.008), (0, -alto / 2 + 0.02, ancho - 0.04, 0.008),
                         (ancho / 2 - 0.02, 0, 0.008, alto - 0.04), (-ancho / 2 + 0.02, 0, 0.008, alto - 0.04)):
        partes.append(caja(col, nombre + "Marco", (x, y, z), (w, h, 0.001), oscuro))
    ovalo = curva(col, nombre + "Ovalo", [(0.09 * math.cos(k * math.pi / 8) + 0.1, 0.11 * math.sin(k * math.pi / 8), z)
                                          for k in range(16)], oscuro, radio=0.004, cerrada=True)
    partes.append(ovalo)
    partes.append(texto(col, nombre + "Valor", valor, 0.085, (-0.2, 0.06, z), oscuro, negrita=True))
    partes.append(texto(col, nombre + "Valor2", valor, 0.045, (0.27, -0.11, z), oscuro, negrita=True))
    if faja:
        fm = papel(nombre + "Faja", faja)
        partes.append(caja(col, nombre + "Faja", (0, 0, 0), (0.12, alto + 0.008, grosor + 0.008), fm))
        partes.append(texto(col, nombre + "FajaTexto", "10.000", 0.024, (0, 0, grosor / 2 + 0.0065),
                            tinta(nombre + "FajaTinta", (0.05, 0.05, 0.05)), "ArchivoNarrow.ttf", giro=90))
    else:
        goma_m = goma(nombre + "Gomita", (0.45, 0.06, 0.04))
        partes.append(caja(col, nombre + "Gomita", (-0.16, 0, 0), (0.025, alto + 0.012, grosor + 0.012), goma_m,
                           bisel=0.005))
    return grupo(col, nombre, partes, lugar, giro)


def efectivo(col):
    """Dos fajitos de billetes de pesos (violeta y salmón) con gomita, uno encima del otro."""
    _fajo(col, "Fajo1", (0, 0, 0), (0, 0, 0), (0.17, 0.03, 0.25), (0.42, 0.22, 0.45), "1000")
    _fajo(col, "Fajo2", (0.05, 0.04, 0.13), (0, 0, 14), (0.5, 0.11, 0.02), (0.75, 0.38, 0.18), "2000")


def fajo_de_dolares(col):
    """Fajo de dólares verdes con faja de papel."""
    _fajo(col, "Fajo", (0, 0, 0), (0, 0, 0), (0.05, 0.13, 0.05), (0.3, 0.4, 0.26), "100", faja=(0.72, 0.62, 0.4),
          grosor=0.16)


def tarjetas_de_recarga(col):
    """Abanico de tarjetas de recarga de celular con la franja raspada."""
    colores = [((0.01, 0.08, 0.35), "RECARGA $500"), ((0.4, 0.02, 0.01), "RECARGA $1000"),
               ((0.6, 0.25, 0.0), "RECARGA $300"), ((0.01, 0.22, 0.07), "RECARGA $200")]
    plata = metal("Raspadita", (0.6, 0.6, 0.62), 0.45, rayas=False)
    blanco = tinta("Blanco", (0.9, 0.9, 0.88))
    for i, (color, leyenda) in enumerate(colores):
        m = brillante(f"Tarjeta{i}", color, rug=0.3, cantos=0.0)
        partes = [caja(col, "Tarjeta", (0, 0, 0), (0.56, 0.36, 0.006), m, bisel=0.02, segmentos=4)]
        partes.append(caja(col, "Franja", (0.0, -0.08, 0.0035), (0.42, 0.07, 0.001), plata))
        partes.append(texto(col, "Leyenda", leyenda, 0.058, (0.0, 0.07, 0.0035), blanco, negrita=True))
        partes.append(texto(col, "Marca", "LITORAL MÓVIL", 0.03, (-0.12, 0.14, 0.0035), blanco, "ArchivoNarrow.ttf"))
        grupo(col, "TarjetaG", partes, (i * 0.16, i * 0.03, i * 0.012), (0, 0, 14 - i * 9))


# ================================================================ joyas y oro

def anillo(col):
    """Anillo de oro con un brillante en un engarce de cuatro garras."""
    oro = dorado("Oro")
    aro = torno(col, "Aro", [(0.3, -0.05), (0.34, -0.06), (0.37, -0.03), (0.37, 0.03), (0.34, 0.06), (0.3, 0.05),
                             (0.3, -0.05)], oro, lados=64, tapas=False)
    aro.rotation_euler = (math.radians(90), 0, 0)
    piedra = vidrio("Brillante", (1.0, 1.0, 1.0), 0.0)
    gema = torno(col, "Gema", [(0.0, -0.1), (0.11, 0.0), (0.11, 0.015), (0.07, 0.05), (0.0, 0.05)], piedra, lados=12,
                 suave_ang=5)
    gema.location = (0, 0, 0.47)
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        g = curva(col, "Garra", [(0.04 * math.cos(a), 0.04 * math.sin(a), 0.36),
                                 (0.1 * math.cos(a), 0.1 * math.sin(a), 0.44),
                                 (0.09 * math.cos(a), 0.09 * math.sin(a), 0.5)], oro, radio=0.013)
    torno(col, "Engarce", [(0.0, 0.33), (0.07, 0.35), (0.1, 0.42), (0.0, 0.42)], oro, lados=24).location = (0, 0, 0)


def cadenita_de_oro(col):
    """Cadenita de oro enrollada con un dije redondo."""
    oro = dorado("Oro")
    puntos = []
    for k in range(40):  # espiral floja, apoyada
        a = k * 0.42
        r = 0.18 + 0.12 * math.sin(k * 0.21) + k * 0.004
        puntos.append((r * math.cos(a), r * math.sin(a) * 0.8, 0.02 * math.sin(k * 0.7)))
    puntos += [(0.25, -0.25, 0.0), (0.32, -0.42, 0.0)]
    cadena(col, "Cadena", puntos, oro, largo=0.035, alambre=0.006)
    dije = torno(col, "Dije", [(0.0, -0.012), (0.11, -0.012), (0.12, 0.0), (0.11, 0.012), (0.0, 0.016)], oro, lados=48)
    dije.location = (0.36, -0.53, 0.0)
    aro = eslabon(col, "Argolla", 0.05, 0.007, oro)
    aro.location = (0.34, -0.43, 0.0)
    aro.rotation_euler = (math.radians(90), 0, math.radians(70))
    texto(col, "Inicial", "L", 0.12, (0.36, -0.53, 0.017), oro, negrita=True, grosor=0.006)


def lingote_de_oro(col):
    """Lingote trapezoidal con el sello estampado."""
    oro = dorado("Oro")
    bm = bmesh.new()
    abajo = [(-0.5, -0.25), (0.5, -0.25), (0.5, 0.25), (-0.5, 0.25)]
    arriba = [(-0.42, -0.18), (0.42, -0.18), (0.42, 0.18), (-0.42, 0.18)]
    vs = [bm.verts.new((x, y, 0.0)) for x, y in abajo] + [bm.verts.new((x, y, 0.2)) for x, y in arriba]
    bm.faces.new(vs[3::-1])
    bm.faces.new(vs[4:])
    for i in range(4):
        bm.faces.new((vs[i], vs[(i + 1) % 4], vs[4 + (i + 1) % 4], vs[4 + i]))
    ob = _objeto(col, "Lingote", bm, oro)
    biselado(ob, 0.02, 4)
    for k, (linea, tam) in enumerate((("ORO FINO", 0.06), ("999,9", 0.075), ("1 kg · N.º 04172", 0.035))):
        t = texto(col, "Sello", linea, tam, (0, 0.1 - k * 0.085, 0.2), oro, negrita=True, grosor=0.004)
        t.location.z = 0.198
    marco = curva(col, "Marco", [(-0.36, -0.14, 0.201), (0.36, -0.14, 0.201), (0.36, 0.14, 0.201),
                                 (-0.36, 0.14, 0.201)], oro, radio=0.006, cerrada=True, orden=2)


def _reloj(col, oro_m, malla_m, cuadrante, agujas):
    """Reloj de pulsera: caja, bisel, cuadrante con índices, agujas y malla de eslabones."""
    caja_r = torno(col, "Caja", [(0.0, -0.06), (0.2, -0.06), (0.24, -0.03), (0.24, 0.03), (0.22, 0.05), (0.0, 0.05)],
                   oro_m, lados=64)
    biselr = torno(col, "Bisel", [(0.17, 0.05), (0.225, 0.05), (0.215, 0.075), (0.17, 0.075), (0.17, 0.05)], oro_m,
                   lados=64, tapas=False)
    dial = brillante("Cuadrante", cuadrante, rug=0.2)
    disco = cilindro(col, "Dial", (0, 0, 0.055), 0.17, 0.004, dial, lados=64)
    for k in range(12):
        a = k * math.pi / 6
        largo = 0.04 if k % 3 == 0 else 0.022
        ind = caja(col, "Indice", (0.135 * math.cos(a), 0.135 * math.sin(a), 0.059), (largo, 0.012, 0.004), agujas)
        ind.rotation_euler = (0, 0, a)
    for largo, ancho, ang in ((0.1, 0.016, 60), (0.14, 0.012, 200)):
        a = caja(col, "Aguja", (0, 0, 0.063), (largo, ancho, 0.003), agujas)
        for v in a.data.vertices:
            v.co.x += largo / 2
        a.rotation_euler = (0, 0, math.radians(ang))
    cilindro(col, "Eje", (0, 0, 0.066), 0.014, 0.006, agujas)
    vid = vidrio("Cristal", (1, 1, 1), 0.0)
    cilindro(col, "Cristal", (0, 0, 0.07), 0.172, 0.008, vid, lados=64)
    corona = cilindro(col, "Corona", (0.265, 0, 0.0), 0.03, 0.05, oro_m, eje="X", lados=24, bisel=0.004)
    # Malla: eslabones que salen arriba y abajo y se curvan para atrás
    for lado in (-1, 1):
        for i in range(9):
            t = i / 8
            ang = t * math.radians(130)
            y = lado * (0.22 + 0.32 * math.sin(ang) / 1.0)
            z = -0.32 * (1 - math.cos(ang)) * 0.9
            e = caja(col, "Malla", (0, y, z - 0.02), (0.26 - 0.02 * t, 0.07, 0.05), malla_m, bisel=0.012)
            e.rotation_euler = (lado * -ang, 0, 0)
            if i % 2 == 0:
                caja(col, "Centro", (0, y, z - 0.02 + 0.026 * math.cos(ang)), (0.09, 0.072, 0.012), malla_m,
                     bisel=0.004).rotation_euler = (lado * -ang, 0, 0)


def reloj_de_pulsera(col):
    acero = metal("Acero", (0.62, 0.63, 0.66), 0.22, gastado=(0.85, 0.85, 0.88), desgaste=0.4)
    _reloj(col, acero, acero, (0.03, 0.05, 0.12), metal("Agujas", (0.9, 0.9, 0.9), 0.15, rayas=False))


def reloj_de_oro(col):
    oro = dorado("Oro")
    _reloj(col, oro, oro, (0.02, 0.22, 0.1), dorado("Agujas"))


def figurita_dorada(col):
    """Figurita brillante: lámina dorada con un jugador en silueta, estrella y nombre."""
    oro = dorado("Lamina")
    papel_m = papel("Dorso", (0.8, 0.76, 0.66))
    caja(col, "Carton", (0, 0, -0.004), (0.56, 0.76, 0.006), papel_m, bisel=0.012)
    caja(col, "Lamina", (0, 0, 0.0), (0.56, 0.76, 0.003), oro, bisel=0.01)
    oscuro = tinta("Silueta", (0.18, 0.1, 0.02))
    blanco = tinta("Blanco", (0.95, 0.93, 0.86))
    # Silueta de un jugador pateando (genérica)
    cuerpo = [(-0.04, 0.12), (0.04, 0.12), (0.06, -0.02), (0.14, -0.14), (0.12, -0.17), (0.03, -0.06), (0.0, -0.08),
              (-0.06, -0.24), (-0.1, -0.23), (-0.05, -0.04), (-0.08, 0.06), (-0.16, 0.0), (-0.18, 0.03)]
    s = perfil(col, "Jugador", cuerpo, 0.002, oscuro, plano="XY")
    s.location = (0, -0.02, 0.003)
    c = cilindro(col, "Cabeza", (0.0, 0.17, 0.003), 0.045, 0.002, oscuro, lados=24)
    cilindro(col, "Pelota", (0.16, -0.2, 0.003), 0.035, 0.002, blanco, lados=24)
    estrella = [(0.06 * (1 if k % 2 == 0 else 0.45) * math.cos(math.pi / 2 + k * math.pi / 5),
                 0.06 * (1 if k % 2 == 0 else 0.45) * math.sin(math.pi / 2 + k * math.pi / 5)) for k in range(10)]
    e = perfil(col, "Estrella", estrella, 0.002, blanco, plano="XY")
    e.location = (-0.19, 0.29, 0.003)
    caja(col, "Banda", (0, -0.3, 0.003), (0.5, 0.1, 0.002), oscuro)
    texto(col, "Nombre", "N.º 10", 0.06, (0, -0.3, 0.0045), oro, negrita=True)


# ================================================================ aparatos

def celular_usado(col):
    """Celular de pie, con la pantalla rajada y la funda gastada."""
    carcasa = brillante("Carcasa", (0.05, 0.05, 0.06), rug=0.35)
    caja(col, "Cuerpo", (0, 0, 0), (0.42, 0.05, 0.86), carcasa, bisel=0.05, segmentos=5)
    pan = pantalla("Pantalla", (0.1, 0.25, 0.55), (0.02, 0.05, 0.15), brillo=0.6)
    caja(col, "Pantalla", (0, -0.026, 0), (0.39, 0.002, 0.83), pan, bisel=0.04, segmentos=4)
    negro = tinta("Isla", (0.0, 0.0, 0.0))
    caja(col, "Camara", (0, -0.028, 0.37), (0.09, 0.001, 0.025), negro, bisel=0.012)
    # Íconos en la pantalla
    for k in range(12):
        f, c = divmod(k, 4)
        color = [(0.9, 0.3, 0.2), (0.2, 0.7, 0.3), (0.95, 0.75, 0.1), (0.3, 0.5, 0.95)][(k * 3) % 4]
        caja(col, "App", (-0.12 + c * 0.08, -0.028, 0.22 - f * 0.1), (0.055, 0.001, 0.055),
             pantalla(f"App{k}", color, color, 0.8), bisel=0.012)
    texto(col, "Hora", "21:47", 0.08, (0, -0.028, 0.3), tinta("Hora", (0.95, 0.95, 0.95)),
          negrita=True).rotation_euler = (math.radians(90), 0, 0)
    # Rajaduras: líneas blancas que salen de un golpe en una esquina
    raja = tinta("Raja", (0.85, 0.88, 0.9))
    golpe = (0.12, -0.0285, -0.3)
    for k, (dx, dz) in enumerate(((-0.3, 0.25), (-0.15, 0.5), (0.05, 0.6), (0.1, -0.1), (-0.25, -0.08),
                                  (-0.08, 0.35))):
        puntos = [golpe]
        for t in (0.35, 0.7, 1.0):
            puntos.append((golpe[0] + dx * t + 0.02 * math.sin(k + t * 9), golpe[1], golpe[2] + dz * t))
        curva(col, "Raja", puntos, raja, radio=0.0025, orden=2)


def auriculares_inalambricos(col):
    """Estuche de carga abierto, blanco, con los dos auriculares adentro."""
    blanco = brillante("Blanco", (0.82, 0.82, 0.8), rug=0.18)
    base = caja(col, "Base", (0, 0, 0), (0.5, 0.24, 0.26), blanco, bisel=0.1, segmentos=6)
    tapa = caja(col, "Tapa", (0, 0.06, 0.24), (0.5, 0.24, 0.1), blanco, bisel=0.06, segmentos=6)
    tapa.rotation_euler = (math.radians(-105), 0, 0)
    tapa.location = (0, 0.15, 0.24)
    hueco = tinta("Hueco", (0.25, 0.25, 0.25))
    caja(col, "Interior", (0, 0, 0.131), (0.4, 0.15, 0.002), hueco, bisel=0.05)
    led = pantalla("Led", (0.2, 0.9, 0.3), (0.2, 0.9, 0.3), 3.0)
    cilindro(col, "Led", (0, -0.121, 0.0), 0.008, 0.004, led, eje="Y")
    for lado in (-1, 1):
        cab = torno(col, "Auricular", [(0.0, 0.0), (0.07, 0.01), (0.085, 0.05), (0.07, 0.09), (0.0, 0.1)], blanco)
        cab.location = (lado * 0.1, -0.01, 0.16)
        cab.rotation_euler = (math.radians(-20), math.radians(lado * 25), 0)
        palito = cilindro(col, "Palito", (lado * 0.1, 0.0, 0.1), 0.024, 0.18, blanco, bisel=0.01)
        rejilla = cilindro(col, "Rejilla", (lado * 0.12, -0.06, 0.19), 0.03, 0.005, hueco, eje="Y")
        rejilla.rotation_euler = (math.radians(70), 0, 0)
        grupo(col, "AuricularG", [cab, palito, rejilla], (0, 0, 0), (0, 0, 0))


def parlante_portatil(col):
    """Parlante cilíndrico de tela con tapas de goma y correa."""
    tela_m = tela("Tela", (0.04, 0.12, 0.2), escala=260.0, rug=0.9)
    goma_m = goma("Goma", (0.03, 0.03, 0.035))
    cuerpo = cilindro(col, "Cuerpo", (0, 0, 0), 0.2, 0.7, tela_m, eje="X", lados=64)
    for lado in (-1, 1):
        tapa = torno(col, "Tapa", [(0.0, 0.0), (0.2, 0.0), (0.215, 0.02), (0.21, 0.07), (0.17, 0.09), (0.0, 0.09)],
                     goma_m, lados=64)
        tapa.location = (lado * 0.35, 0, 0)
        tapa.rotation_euler = (0, math.radians(90 * lado), 0)
        pasivo = cilindro(col, "Pasivo", (lado * 0.44, 0, 0), 0.12, 0.012, polimero("Pasivo", (0.06, 0.06, 0.07), rug=0.4),
                          eje="X", lados=48)
    franja = goma_m
    caja(col, "Botonera", (0, 0, 0.19), (0.44, 0.09, 0.04), franja, bisel=0.02)
    for k, simbolo in enumerate(("–", "▶", "+")):
        texto(col, "Boton", simbolo, 0.05, (-0.12 + k * 0.12, 0, 0.212), tinta("Simbolo", (0.7, 0.7, 0.7)), negrita=True)
    logo = tinta("Logo", (0.85, 0.85, 0.85))
    t = texto(col, "Marca", "RÍO", 0.09, (0, -0.2, 0.0), logo, negrita=True)
    t.rotation_euler = (math.radians(90), 0, 0)
    correa = cinta("Correa", (0.03, 0.03, 0.035))
    curva(col, "Correa", [(0.44, -0.04), (0.52, 0.0), (0.58, 0.12), (0.5, 0.2), (0.44, 0.14)], correa, ancho=0.07,
          grosor=0.012, ejes=("X", "Z", 0.0))


def notebook(col):
    """Notebook entreabierta, con el teclado y la pantalla encendida."""
    alu = metal("Aluminio", (0.48, 0.49, 0.52), 0.35, gastado=(0.7, 0.7, 0.72), desgaste=0.35, rayas=False)
    base = caja(col, "Base", (0, 0, 0), (1.0, 0.66, 0.035), alu, bisel=0.015)
    teclas = brillante("Teclas", (0.03, 0.03, 0.035), rug=0.5)
    for f in range(5):
        for c in range(13):
            caja(col, "Tecla", (-0.41 + c * 0.068, 0.2 - f * 0.068, 0.019), (0.058, 0.058, 0.008), teclas, bisel=0.006)
    caja(col, "Espacio", (0, -0.14, 0.019), (0.33, 0.058, 0.008), teclas, bisel=0.006)
    caja(col, "Touchpad", (0, -0.26, 0.0181), (0.3, 0.13, 0.001), metal("Touch", (0.4, 0.41, 0.44), 0.25, rayas=False))
    tapa = caja(col, "Tapa", (0, 0.0, 0.0), (1.0, 0.025, 0.64), alu, bisel=0.012)
    pan = pantalla("Fondo", (0.85, 0.45, 0.2), (0.15, 0.1, 0.4), brillo=0.9)
    marco = brillante("Marco", (0.02, 0.02, 0.02), rug=0.2)
    m = caja(col, "Marco", (0, -0.0135, 0.0), (0.97, 0.002, 0.61), marco)
    p = caja(col, "Pantalla", (0, -0.015, 0.01), (0.9, 0.002, 0.54), pan)
    # Ventanas en el escritorio
    for k, (x, z, w, h) in enumerate(((-0.2, 0.05, 0.4, 0.3), (0.15, -0.05, 0.35, 0.28))):
        caja(col, "Ventana", (x, -0.0165, z), (w, 0.001, h), pantalla(f"Ventana{k}", (0.92, 0.92, 0.95),
                                                                          (0.75, 0.78, 0.85), 0.7))
        caja(col, "Barra", (x, -0.0172, z + h / 2 - 0.02), (w, 0.001, 0.04), pantalla(f"Barra{k}", (0.2, 0.3, 0.6),
                                                                                       (0.2, 0.3, 0.6), 0.7))
    grupo(col, "TapaG", [tapa, m, p] + [o for o in col.objects if o.name.startswith(("Ventana", "Barra"))],
          (0, 0.33, 0.3), (-15, 0, 0))


def tablet(col):
    """Tablet apaisada en su funda de cuero, con la pantalla de inicio."""
    cuero = tela("Cuero", (0.18, 0.07, 0.03), escala=90.0, rug=0.55, brillo=0.1)
    caja(col, "Funda", (0, 0, -0.025), (1.06, 0.74, 0.03), cuero, bisel=0.03)
    costura(col, "Costura", (-0.5, -0.35, -0.0095), (0.5, -0.35, -0.0095), hilo("Hilo", (0.6, 0.5, 0.35)))
    costura(col, "Costura", (-0.5, 0.35, -0.0095), (0.5, 0.35, -0.0095), hilo("Hilo2", (0.6, 0.5, 0.35)))
    negro = brillante("Bisel", (0.015, 0.015, 0.018), rug=0.15)
    caja(col, "Cuerpo", (0, 0, 0.0), (0.98, 0.66, 0.03), negro, bisel=0.03, segmentos=4)
    pan = pantalla("Fondo", (0.2, 0.55, 0.75), (0.05, 0.12, 0.3), brillo=0.8)
    caja(col, "Pantalla", (0, 0, 0.0155), (0.88, 0.58, 0.001), pan, bisel=0.01)
    colores = [(0.95, 0.3, 0.25), (0.3, 0.8, 0.4), (0.98, 0.78, 0.15), (0.35, 0.55, 0.98), (0.8, 0.4, 0.9),
               (0.98, 0.55, 0.2)]
    for k in range(18):
        f, c = divmod(k, 6)
        if f == 2 and c > 3:
            continue
        caja(col, "App", (-0.3 + c * 0.12, 0.16 - f * 0.13, 0.0165), (0.08, 0.08, 0.001),
             pantalla(f"App{k}", colores[(k * 5) % 6], colores[(k * 5) % 6], 0.9), bisel=0.018)
    texto(col, "Hora", "16:20", 0.06, (0.3, -0.2, 0.0168), tinta("Hora", (0.95, 0.95, 0.95)), negrita=True)
    cilindro(col, "Camara", (0, 0.31, 0.0156), 0.008, 0.001, tinta("Cam", (0.1, 0.1, 0.15)))


# ================================================================ colección y regalos

def historieta(col):
    """Revista de historietas de colección dentro de su folio, con una tapa de acción."""
    tapa = papel("Tapa", (0.88, 0.82, 0.62))
    caja(col, "Revista", (0, 0, 0), (0.66, 0.012, 1.0), tapa)
    colores = {"rojo": tinta("Rojo", (0.75, 0.08, 0.05)), "amarillo": tinta("Amarillo", (0.95, 0.72, 0.05)),
               "azul": tinta("Azul", (0.08, 0.2, 0.55)), "negro": tinta("Negro", (0.03, 0.03, 0.03)),
               "blanco": tinta("Blanco", (0.95, 0.93, 0.85)), "celeste": tinta("Celeste", (0.35, 0.65, 0.85))}
    y = -0.0065
    caja(col, "Cielo", (0, y, -0.05), (0.62, 0.001, 0.72), colores["celeste"])
    caja(col, "Cabecera", (0, y - 0.0005, 0.41), (0.62, 0.001, 0.19), colores["rojo"])
    t = texto(col, "Titulo", "EL CHAJÁ", 0.15, (0, y - 0.0012, 0.41), colores["amarillo"], negrita=True)
    t.rotation_euler = (math.radians(90), 0, 0)
    t2 = texto(col, "Numero", "N.º 1 · 1962", 0.035, (0.22, y - 0.001, 0.35), colores["blanco"], "ArchivoNarrow.ttf")
    t2.rotation_euler = (math.radians(90), 0, 0)
    # Explosión de cómic detrás del héroe
    rayos = [(0.22 * (1 if k % 2 == 0 else 0.6) * math.cos(k * math.pi / 8),
              0.22 * (1 if k % 2 == 0 else 0.6) * math.sin(k * math.pi / 8)) for k in range(16)]
    e = perfil(col, "Explosion", rayos, 0.001, colores["amarillo"], plano="XZ")
    e.location = (0.12, y - 0.001, 0.02)
    # Héroe con capa, en silueta
    heroe = [(-0.06, 0.2), (0.04, 0.2), (0.06, 0.05), (0.18, 0.12), (0.2, 0.08), (0.07, -0.02), (0.06, -0.12),
             (0.12, -0.32), (0.07, -0.33), (0.0, -0.16), (-0.06, -0.33), (-0.11, -0.32), (-0.07, -0.12),
             (-0.08, 0.04), (-0.2, -0.05), (-0.22, -0.02)]
    h = perfil(col, "Heroe", heroe, 0.001, colores["azul"], plano="XZ")
    h.location = (0.0, y - 0.0018, -0.02)
    capa = [(-0.06, 0.18), (-0.24, -0.25), (-0.1, -0.2), (-0.02, 0.1)]
    c = perfil(col, "Capa", capa, 0.001, colores["rojo"], plano="XZ")
    c.location = (0.0, y - 0.0015, -0.02)
    cab = cilindro(col, "Cabeza", (-0.01, y - 0.0018, 0.24), 0.05, 0.001, colores["azul"], eje="Y", lados=24)
    caja(col, "Precio", (-0.24, y - 0.001, 0.33), (0.1, 0.001, 0.05), colores["blanco"])
    p = texto(col, "PrecioT", "$ 20", 0.03, (-0.24, y - 0.0016, 0.33), colores["negro"], negrita=True)
    p.rotation_euler = (math.radians(90), 0, 0)
    # Folio de plástico con solapa
    folio = vidrio("Folio", (0.97, 0.98, 1.0), 0.08)
    caja(col, "Folio", (0, 0, 0.03), (0.7, 0.03, 1.1), folio, bisel=0.008)


def album_de_figuritas_completo(col):
    """Álbum de figuritas cerrado, gordo de figuritas, con un par sueltas adelante."""
    tapa = brillante("Tapa", (0.05, 0.25, 0.5), rug=0.3)
    caja(col, "Album", (0, 0, 0), (0.7, 0.14, 1.0), tapa, bisel=0.02)
    hojas = papel("Hojas", (0.85, 0.82, 0.74))
    caja(col, "Hojas", (0.012, 0, 0), (0.69, 0.12, 0.97), hojas)
    oro = dorado("Oro")
    blanco = tinta("Blanco", (0.95, 0.93, 0.86))
    y = -0.071
    t = texto(col, "Titulo", "CAMPEONES", 0.09, (0, y, 0.36), blanco, negrita=True)
    t.rotation_euler = (math.radians(90), 0, 0)
    t = texto(col, "Sub", "DEL RÍO", 0.07, (0, y, 0.27), oro, negrita=True)
    t.rotation_euler = (math.radians(90), 0, 0)
    pelota = cilindro(col, "Pelota", (0, y, -0.05), 0.17, 0.004, blanco, eje="Y", lados=48)
    for k in range(5):
        a = k * 2 * math.pi / 5 + math.pi / 2
        pent = [(0.05 * math.cos(j * 2 * math.pi / 5) , 0.05 * math.sin(j * 2 * math.pi / 5)) for j in range(5)]
        pp = perfil(col, "Gajo", pent, 0.001, tinta("Gajo", (0.05, 0.05, 0.05)), plano="XZ")
        pp.location = (0.11 * math.cos(a), y - 0.003, -0.05 + 0.11 * math.sin(a))
    cilindro(col, "GajoC", (0, y - 0.003, -0.05), 0.05, 0.001, tinta("GajoC", (0.05, 0.05, 0.05)), eje="Y", lados=5)
    caja(col, "Completo", (0, y, -0.36), (0.5, 0.004, 0.1), oro)
    t = texto(col, "CompletoT", "¡COMPLETO!", 0.06, (0, y - 0.003, -0.36), tinta("Rojo", (0.6, 0.05, 0.04)),
              negrita=True)
    t.rotation_euler = (math.radians(90), 0, 0)
    for k, color in enumerate(((0.85, 0.15, 0.1), (0.95, 0.75, 0.1))):
        f = caja(col, "Figurita", (0.22 + k * 0.1, -0.2 - k * 0.05, -0.38 + k * 0.08), (0.2, 0.006, 0.27),
                 brillante(f"Fig{k}", color, rug=0.25), bisel=0.01)
        f.rotation_euler = (0, math.radians(-15 + k * 25), 0)


def perfume_importado(col):
    """Frasco de perfume facetado con líquido ámbar y tapa dorada."""
    vid = vidrio("Vidrio", (0.95, 0.97, 0.98), 0.0)
    frasco = caja(col, "Frasco", (0, 0, 0), (0.5, 0.28, 0.5), vid, bisel=0.07, segmentos=1)
    liq = liquido("Perfume", (0.95, 0.55, 0.15), 4.0)
    caja(col, "Liquido", (0, 0, -0.04), (0.42, 0.2, 0.36), liq, bisel=0.05, segmentos=1)
    oro = dorado("Oro")
    torno(col, "Cuello", [(0.0, 0.25), (0.06, 0.25), (0.06, 0.31), (0.0, 0.31)], oro)
    tapa = caja(col, "Tapa", (0, 0, 0.42), (0.2, 0.2, 0.22), oro, bisel=0.03, segmentos=2)
    tapa.rotation_euler = (0, 0, math.radians(45))
    etiqueta = tinta("Etiqueta", (0.08, 0.06, 0.05))
    caja(col, "Etiqueta", (0, -0.141, -0.02), (0.26, 0.002, 0.12), etiqueta)
    t = texto(col, "Marca", "BRISA", 0.05, (0, -0.1425, -0.01), oro, negrita=True)
    t.rotation_euler = (math.radians(90), 0, 0)
    t = texto(col, "Tipo", "EAU DE PARFUM", 0.018, (0, -0.1425, -0.055), oro, "ArchivoNarrow.ttf")
    t.rotation_euler = (math.radians(90), 0, 0)


def whisky_de_reserva(col):
    """Botella de whisky cuadrada con etiqueta, lacre rojo y tapón de corcho."""
    vid = vidrio("Vidrio", (0.95, 0.97, 0.95), 0.0)
    cuerpo = caja(col, "Botella", (0, 0, 0), (0.42, 0.3, 0.8), vid, bisel=0.06, segmentos=4)
    liq = liquido("Whisky", (0.75, 0.32, 0.06), 9.0)
    caja(col, "Liquido", (0, 0, -0.06), (0.37, 0.25, 0.62), liq, bisel=0.04)
    cuello = torno(col, "Cuello", [(0.0, 0.38), (0.18, 0.4), (0.07, 0.5), (0.06, 0.66), (0.0, 0.66)], vid)
    lacre = brillante("Lacre", (0.4, 0.02, 0.02), rug=0.35)
    torno(col, "Lacre", [(0.0, 0.6), (0.075, 0.6), (0.085, 0.64), (0.08, 0.76), (0.0, 0.78)], lacre)
    gota = _blob(col, "Gota", (0.05, 0.03, 0.06), lacre, ruido=0.3, semilla=1.0, niveles=2)
    gota.location = (0.06, -0.05, 0.6)
    papel_m = papel("Etiqueta", (0.82, 0.74, 0.55))
    caja(col, "Etiqueta", (0, -0.151, -0.02), (0.32, 0.003, 0.34), papel_m)
    negro = tinta("Negro", (0.04, 0.03, 0.02))
    oro = dorado("Oro")
    caja(col, "Franja", (0, -0.153, 0.1), (0.32, 0.001, 0.06), negro)
    for k, (linea, tam, mat, z) in enumerate((("RESERVA", 0.034, oro, 0.1), ("DEL DELTA", 0.05, negro, 0.02),
                                              ("18", 0.08, negro, -0.07), ("AÑOS", 0.026, negro, -0.13))):
        t = texto(col, "Texto", linea, tam, (0, -0.154, z), mat, negrita=True)
        t.rotation_euler = (math.radians(90), 0, 0)
    caja(col, "Cuellito", (0, 0, 0.46), (0.001, 0.001, 0.001), papel_m)


def encendedor_de_coleccion(col):
    """Encendedor de metal con la tapa abierta, la chimenea agujereada y un grabado."""
    cromo = metal("Cromo", (0.72, 0.72, 0.75), 0.12, gastado=(0.9, 0.9, 0.92), desgaste=0.3)
    laton = metal("Laton", (0.75, 0.52, 0.2), 0.25, gastado=(0.95, 0.8, 0.45), desgaste=0.6)
    caja(col, "Cuerpo", (0, 0, -0.12), (0.38, 0.22, 0.5), laton, bisel=0.04, segmentos=4)
    tapa = caja(col, "Tapa", (0, 0, 0.0), (0.38, 0.22, 0.18), laton, bisel=0.04, segmentos=4)
    tapa.location = (0.24, 0, 0.22)
    tapa.rotation_euler = (0, math.radians(-100), 0)
    chim = caja(col, "Chimenea", (-0.04, 0, 0.2), (0.24, 0.17, 0.2), cromo, bisel=0.01)
    for f in range(2):
        for c in range(4):
            agujero = cilindro(col, "Agujero", (-0.13 + c * 0.06, -0.1, 0.16 + f * 0.06), 0.015, 0.06, cromo, eje="Y",
                               lados=12)
            cortar(chim, agujero)
    rueda = cilindro(col, "Ruedita", (0.08, 0, 0.29), 0.035, 0.06, metal("Rueda", (0.35, 0.35, 0.37), 0.4), eje="Y",
                     lados=24)
    mecha = cilindro(col, "Mecha", (-0.04, 0, 0.32), 0.014, 0.05, tela("Mecha", (0.6, 0.55, 0.45)))
    grab = tinta("Grabado", (0.25, 0.15, 0.04))
    # Grabado: un pez dorado (surubí) estilizado
    pez = [(-0.12, 0.0), (-0.04, 0.06), (0.06, 0.05), (0.12, 0.0), (0.06, -0.05), (-0.04, -0.06)]
    p = perfil(col, "Pez", pez, 0.001, grab, plano="XZ")
    p.location = (0.0, -0.1105, -0.12)
    cola = perfil(col, "Cola", [(0.12, 0.0), (0.18, 0.05), (0.17, -0.05)], 0.001, grab, plano="XZ")
    cola.location = (0.0, -0.1105, -0.12)


# ================================================================ fichas

FICHAS = [("1", (0.55, 0.56, 0.58), "1.000"), ("2", (0.08, 0.42, 0.15), "5.000"), ("3", (0.36, 0.17, 0.68), "25.000"),
          ("4", (0.85, 0.6, 0.08), "50.000"), ("5", (0.6, 0.06, 0.05), "100.000")]


def _ficha(col, nombre, color, valor, lugar, giro):
    base = brillante(nombre + "Base", color, rug=0.3)
    blanco = brillante(nombre + "Blanco", (0.9, 0.88, 0.82), rug=0.3)
    partes = [cilindro(col, nombre + "Disco", (0, 0, 0), 0.3, 0.07, base, lados=64, bisel=0.012)]
    for k in range(8):  # insertos blancos en el canto
        a = k * math.pi / 4
        ins = caja(col, nombre + "Inserto", (0.3 * math.cos(a), 0.3 * math.sin(a), 0), (0.03, 0.09, 0.072), blanco)
        ins.rotation_euler = (0, 0, a)
        partes.append(ins)
    for k in range(16):  # pintitas en la cara
        a = k * math.pi / 8
        partes.append(caja(col, nombre + "Pinta", (0.245 * math.cos(a), 0.245 * math.sin(a), 0.036),
                           (0.02, 0.04, 0.002), blanco))
        partes[-1].rotation_euler = (0, 0, a)
    partes.append(cilindro(col, nombre + "Centro", (0, 0, 0.036), 0.17, 0.002, blanco, lados=48))
    partes.append(texto(col, nombre + "Valor", valor, 0.085 if len(valor) < 6 else 0.065, (0, 0, 0.0375),
                        tinta(nombre + "Tinta", tuple(c * 0.5 for c in color)), negrita=True))
    return grupo(col, nombre, partes, lugar, giro)


def _fichas(numero):
    _, color, valor = FICHAS[numero - 1]

    def hacer(col):
        for i in range(5):  # pila un poco desprolija
            _ficha(col, f"Pila{i}", color, valor, (0.015 * math.sin(i * 2.1), 0.012 * math.cos(i * 1.7), i * 0.074),
                   (0, 0, i * 23))
        _ficha(col, "Suelta", color, valor, (0.45, -0.12, 0.1), (0, -64, -20))
    return hacer


OBJETOS = {
    "basura": (basura, (0, 0, 0), 10, 16),
    "efectivo": (efectivo, (0, 0, -18), 10, 52),
    "anillo": (anillo, (0, 0, 30), 0, 22),
    "paquete": (paquete, (0, 0, -6), 28, 24),
    "historieta": (historieta, (0, 0, -8), 10, 8),
    "figurita_dorada": (figurita_dorada, (62, 0, -8), 8, 18),
    "auriculares_inalambricos": (auriculares_inalambricos, (0, 0, -15), 14, 30),
    "parlante_portatil": (parlante_portatil, (0, 0, -12), 18, 18),
    "perfume_importado": (perfume_importado, (0, 0, -18), 16, 14),
    "cadenita_de_oro": (cadenita_de_oro, (0, 0, 0), 0, 62),
    "celular_usado": (celular_usado, (0, 0, -12), 14, 8),
    "reloj_de_pulsera": (reloj_de_pulsera, (40, 0, 20), 0, 40),
    "encendedor_de_coleccion": (encendedor_de_coleccion, (0, 0, -15), 16, 14),
    "notebook": (notebook, (0, 0, -20), 18, 28),
    "tarjetas_de_recarga": (tarjetas_de_recarga, (0, 0, 0), 0, 62),
    "fajo_de_dolares": (fajo_de_dolares, (0, 0, -18), 10, 50),
    "reloj_de_oro": (reloj_de_oro, (40, 0, 20), 0, 40),
    "lingote_de_oro": (lingote_de_oro, (0, 0, -24), 14, 36),
    "album_de_figuritas_completo": (album_de_figuritas_completo, (0, 0, -10), 14, 8),
    "whisky_de_reserva": (whisky_de_reserva, (0, 0, -14), 14, 8),
    "tablet": (tablet, (0, 0, -8), 0, 58),
}
for _n in range(1, 6):
    OBJETOS[f"ficha_{_n}"] = (_fichas(_n), (0, 0, 0), 14, 30)
