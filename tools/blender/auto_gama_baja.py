# Auto de gama baja: hatchback chico de 3 puertas, fines de los 70 a los 90.
# Forma genérica mezclando varios modelos; sin logos, sin parrilla ni ópticas idénticas a ninguno.
# Ejes: X hacia adelante, Y hacia la izquierda, Z arriba. Origen en el piso, entre los ejes.
import math

import bmesh
import bpy
from mathutils import Vector

import comun
import desgaste

# ---------------------------------------------------------------- diseño (metros)
LARGO = 3.62
MEDIO_ANCHO = 0.775
X_FRENTE, X_COLA = LARGO / 2, -LARGO / 2
EJE_DEL, EJE_TRAS = 1.12, -1.10
RADIO_RUEDA = 0.281
TROCHA_MEDIA = 0.655
RADIO_PASARRUEDA = 0.335

# Perfil de arriba (x, z): capó, parabrisas, techo, portón
TECHO = [(1.81, 0.76), (1.74, 0.80), (1.20, 0.86), (0.80, 0.89), (0.50, 1.10), (0.15, 1.315),
         (-0.60, 1.345), (-1.26, 1.325), (-1.34, 1.29), (-1.62, 0.99), (-1.70, 0.93),
         (-1.78, 0.90), (-1.81, 0.86)]
CINTURA = [(1.81, 0.72), (0.80, 0.86), (-1.00, 0.895), (-1.81, 0.90)]
PISO = [(1.81, 0.36), (1.66, 0.25), (1.36, 0.205), (-1.40, 0.205), (-1.66, 0.27), (-1.81, 0.38)]

# Zonas (x desde, x hasta)
PARABRISAS = (0.19, 0.78)
LUNETA = (-1.60, -1.37)
VENTANA_PUERTA = (-0.26, 0.72)
VENTANA_FIJA = (-1.12, -0.50)
JUNTA = 0.008
JUNTAS_PUERTA = (0.755, -0.47)
JUNTA_CAPO_ATRAS, JUNTA_CAPO_ADELANTE = 0.82, 1.735
JUNTA_PORTON = -1.705

# Índices de material de la carrocería
PINTURA, VIDRIO, JUNTA_MAT, BAJO, MARCO = range(5)


def interp(tabla, x):
    pts = sorted(tabla)
    if x <= pts[0][0]:
        return pts[0][1]
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        if x0 <= x <= x1:
            t = (x - x0) / (x1 - x0)
            return z0 + (z1 - z0) * t
    return pts[-1][1]


def lerp(a, b, t):
    return a + (b - a) * t


def medio_ancho(x):
    d = min(X_FRENTE - x, x - X_COLA)
    w = MEDIO_ANCHO - (0.03 if x > 0.8 else 0.0) * (x - 0.8) / 1.0
    if d < 0.25:
        w -= 0.09 * (1 - d / 0.25) ** 2
    return w


def seccion(x, inset=0.0):
    """Medio corte transversal (y, z) de abajo al centro del techo: 15 puntos."""
    zb, w = interp(PISO, x) + inset, medio_ancho(x) - inset
    t = interp(TECHO, x) - inset
    cin = min(interp(CINTURA, x), t - 0.02)
    s = max(0.0, min(1.0, (t - cin - 0.03) / 0.25))
    copa = lambda y: t + 0.025 * (1 - (y / max(w, 0.01)) ** 2)
    baja = [
        (0.0, zb), (w - 0.10, zb), (w - 0.02, zb + 0.05), (w, zb + 0.16),
        (w + 0.006, (zb + cin) / 2), (w, cin - 0.05), (w - 0.015, cin),
    ]
    capo_y = [w - 0.05, w - 0.05 - JUNTA, w - 0.10, w - 0.20, w - 0.32, w - 0.42, w - 0.60, 0.0]
    vg_baja, vg_alta = w - 0.09, w - 0.20
    cabina = [
        (w - 0.05, cin + 0.01), (w - 0.05 - JUNTA, cin + 0.013), (vg_baja, cin + 0.03),
        (lerp(vg_baja, vg_alta, 0.5), (cin + t) / 2), (vg_alta, t - 0.05),
        (vg_alta - 0.06, t), (vg_alta - 0.30, t + 0.012), (0.0, t + 0.018),
    ]
    alta = []
    for y_capo, (y_cab, z_cab) in zip(capo_y, cabina):
        alta.append((lerp(y_capo, y_cab, s), lerp(copa(y_capo), z_cab, s)))
    return baja + alta, s


def estaciones():
    xs = set()
    n = 64
    for k in range(n + 1):
        xs.add(round(X_COLA + 0.02 + (LARGO - 0.04) * k / n, 4))
    especiales = [PARABRISAS, LUNETA, VENTANA_PUERTA, VENTANA_FIJA, (0.80, 0.15), (-1.26, -1.34)]
    for a, b in especiales:
        xs.update((a, b))
    for j in JUNTAS_PUERTA + (JUNTA_CAPO_ATRAS, JUNTA_CAPO_ADELANTE, JUNTA_PORTON):
        xs.update((j, j + JUNTA))
    xs = sorted(xs)
    limpio = [xs[0]]
    importantes = {round(v, 4) for p in especiales for v in p}
    for x in xs[1:]:
        if x - limpio[-1] < 0.006 and round(x, 4) not in importantes and abs(x - limpio[-1] - JUNTA) > 1e-6:
            continue
        limpio.append(x)
    return limpio


def entre(x, zona):
    a, b = sorted(zona)
    return a < x < b


def material_cara(xc, j, s):
    """j = tramo del medio corte (0 = panza, 13 = centro del techo)."""
    if j <= 1:
        return BAJO
    def en_junta(j0):
        return j0 < xc < j0 + JUNTA
    # vidrios
    if j in (12, 13) and entre(xc, PARABRISAS):
        return VIDRIO
    if j in (12, 13) and entre(xc, LUNETA):
        return VIDRIO
    if j in (9, 10) and s > 0.1 and (entre(xc, VENTANA_PUERTA) or entre(xc, VENTANA_FIJA)):
        return VIDRIO
    if j in (9, 10) and s > 0.1 and entre(xc, (VENTANA_FIJA[1], VENTANA_PUERTA[0])):
        return MARCO
    # juntas
    for jp in JUNTAS_PUERTA:
        if 2 <= j <= 11 and en_junta(jp):
            return JUNTA_MAT
    if j >= 6 and (en_junta(JUNTA_CAPO_ATRAS) or en_junta(JUNTA_CAPO_ADELANTE)):
        return JUNTA_MAT
    if j == 7 and JUNTA_CAPO_ATRAS < xc < JUNTA_CAPO_ADELANTE:
        return JUNTA_MAT
    if j >= 6 and en_junta(JUNTA_PORTON):
        return JUNTA_MAT
    return PINTURA


def anillo(bm, x, medio):
    """Corte completo: medio corte + espejo (sin repetir los puntos del centro)."""
    pts = [(x, y, z) for y, z in medio] + [(x, -y, z) for y, z in reversed(medio[1:-1])]
    return [bm.verts.new(p) for p in pts]


def tramo_de(k, n_medio):
    """Índice de tramo del medio corte para la arista k del anillo completo."""
    if k < n_medio - 1:
        return k
    return (2 * (n_medio - 1)) - k - 1


def carroceria(col, mats):
    bm = bmesh.new()
    xs = estaciones()
    anillos, ss = [], []
    for i, x in enumerate(xs):
        inset = 0.025 if i in (0, len(xs) - 1) else 0.0
        xx = X_COLA if i == 0 else (X_FRENTE if i == len(xs) - 1 else x)
        medio, s = seccion(x, inset)
        anillos.append(anillo(bm, xx, medio))
        ss.append(s)
    n_medio = len(seccion(0)[0])
    m = len(anillos[0])
    for i in range(len(anillos) - 1):
        a0, a1 = anillos[i], anillos[i + 1]
        xc = (xs[i] + xs[i + 1]) / 2
        s = (ss[i] + ss[i + 1]) / 2
        for k in range(m):
            k1 = (k + 1) % m
            f = bm.faces.new((a0[k], a1[k], a1[k1], a0[k1]))
            f.material_index = material_cara(xc, tramo_de(k, n_medio), s)
    for a, mat in ((anillos[0], PINTURA), (anillos[-1], PINTURA)):
        f = bm.faces.new(a)
        f.material_index = mat
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = comun.objeto_desde_bmesh("Carroceria", bm, mats, col, suave_angulo=38)
    return ob, xs


def interior_cascara(col, mat, xs):
    """Cara interna del techo y los parantes (para que de adentro no se vea a través)."""
    bm = bmesh.new()
    sub = [x for x in xs if -1.65 < x < 0.82]
    anillos = []
    for x in sub:
        medio, s = seccion(x, 0.03)
        anillos.append((anillo(bm, x, medio), s))
    n_medio = len(seccion(0)[0])
    m = len(anillos[0][0])
    for i in range(len(anillos) - 1):
        (a0, s0), (a1, s1) = anillos[i], anillos[i + 1]
        xc = (sub[i] + sub[i + 1]) / 2
        for k in range(m):
            j = tramo_de(k, n_medio)
            if j < 6 or material_cara(xc, j, (s0 + s1) / 2) == VIDRIO:
                continue
            k1 = (k + 1) % m
            bm.faces.new((a0[k], a0[k1], a1[k1], a1[k]))
    for v in [v for v in bm.verts if not v.link_faces]:
        bm.verts.remove(v)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    return comun.objeto_desde_bmesh("InteriorTecho", bm, [mat], col, suave_angulo=38)


def pasarruedas(col, carroceria_ob, mat_hueco):
    cortes = []
    for x in (EJE_DEL, EJE_TRAS):
        for lado in (1, -1):
            bm = bmesh.new()
            y0, y1 = lado * (MEDIO_ANCHO - 0.24), lado * (MEDIO_ANCHO + 0.15)
            perfil = [(0.0, y0), (RADIO_PASARRUEDA, y0), (RADIO_PASARRUEDA, y1), (0.0, y1)]
            comun.torno(bm, perfil, 32, (x, 0, RADIO_RUEDA + 0.01))
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            ob = comun.objeto_desde_bmesh("CortePasarrueda", bm, [mat_hueco], col)
            cortes.append(ob)
            mod = carroceria_ob.modifiers.new("Pasarrueda", "BOOLEAN")
            mod.operation = "DIFFERENCE"
            mod.object = ob
            mod.solver = "EXACT"
            mod.material_mode = "TRANSFER"
    with bpy.context.temp_override(object=carroceria_ob, active_object=carroceria_ob,
                                   selected_objects=[carroceria_ob]):
        for mod in list(carroceria_ob.modifiers):
            bpy.ops.object.modifier_apply(modifier=mod.name)
    for ob in cortes:
        bpy.data.objects.remove(ob)
    me = carroceria_ob.data
    me.shade_smooth()
    me.set_sharp_from_angle(angle=math.radians(38))


def rueda(col, mats, x, lado):
    """Cubierta 145/80 R13 aprox. con llanta de chapa y tapacubo chico. lado=+1 izquierda."""
    caucho, chapa, cromo = 0, 1, 2
    perfil = [
        (0.0, -0.03), (0.17, -0.03), (0.18, -0.068), (0.21, -0.077), (0.25, -0.078), (0.272, -0.072),
        (0.281, -0.060), (0.283, -0.035), (0.276, -0.033), (0.276, -0.025), (0.283, -0.023),
        (0.283, 0.023), (0.276, 0.025), (0.276, 0.033), (0.283, 0.035), (0.281, 0.060),
        (0.272, 0.072), (0.25, 0.078), (0.21, 0.077), (0.18, 0.068), (0.170, 0.060),
        (0.165, 0.052), (0.150, 0.040), (0.125, 0.030), (0.10, 0.030),
        (0.095, 0.036), (0.07, 0.044), (0.03, 0.048), (0.0, 0.049),
    ]
    tramos = ([chapa] + [caucho] * 19 + [chapa] * 4 + [cromo] * 4)
    perfil = [(r, d * lado) for r, d in perfil]
    bm = bmesh.new()
    comun.torno(bm, perfil, 40, (0, 0, 0), mats=tramos)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    # Agujeros de la llanta: tuercas como cubitos sobre el disco
    for k in range(4):
        a = 2 * math.pi * k / 4 + math.pi / 4
        comun.caja(bm, (0.112 * math.cos(a), lado * 0.036, 0.112 * math.sin(a)), (0.018, 0.012, 0.018), chapa)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = comun.objeto_desde_bmesh(f"Rueda_{'del' if x > 0 else 'tras'}_{'izq' if lado > 0 else 'der'}",
                                  bm, mats, col, suave_angulo=40)
    ob.location = (x, lado * TROCHA_MEDIA, RADIO_RUEDA)
    return ob


def detalles(col, mats):
    plastico, cromo, faro, rojo, ambar, patente, tela, goma = range(8)
    bm = bmesh.new()
    c = comun.caja
    # Paragolpes de goma negra que envuelven las puntas
    for xx, sg in ((X_FRENTE + 0.035, 1), (X_COLA - 0.035, -1)):
        c(bm, (xx, 0, 0.41), (0.08, 1.50, 0.11), plastico, 0.02)
        for lado in (1, -1):
            c(bm, (xx - sg * 0.12, lado * 0.77, 0.41), (0.22, 0.06, 0.11), plastico, 0.015)
        c(bm, (xx + sg * 0.035, 0, 0.445), (0.012, 1.46, 0.012), cromo)
    # Frente: ópticas rectangulares con aro cromado, parrilla de listones
    for lado in (1, -1):
        c(bm, (X_FRENTE + 0.004, lado * 0.49, 0.625), (0.02, 0.27, 0.165), cromo, 0.008)
        c(bm, (X_FRENTE + 0.012, lado * 0.49, 0.625), (0.02, 0.24, 0.135), faro, 0.01)
        c(bm, (X_FRENTE - 0.02, lado * 0.62, 0.515), (0.05, 0.13, 0.05), ambar, 0.006)
    c(bm, (X_FRENTE + 0.004, 0, 0.625), (0.02, 0.64, 0.14), plastico)
    for z in (0.585, 0.612, 0.639, 0.666):
        c(bm, (X_FRENTE + 0.016, 0, z), (0.012, 0.62, 0.012), plastico)
    c(bm, (X_FRENTE + 0.09, 0, 0.40), (0.01, 0.34, 0.11), patente)
    # Cola: faros rojos con giro ámbar, patente, caño de escape
    for lado in (1, -1):
        c(bm, (X_COLA - 0.006, lado * 0.58, 0.735), (0.025, 0.22, 0.13), rojo, 0.008)
        c(bm, (X_COLA - 0.006, lado * 0.58, 0.645), (0.025, 0.22, 0.05), ambar, 0.006)
    c(bm, (X_COLA - 0.01, 0, 0.61), (0.012, 0.34, 0.12), patente)
    c(bm, (X_COLA - 0.004, 0, 0.61), (0.006, 0.38, 0.15), plastico)
    comun.torno(bm, [(0.0, -1.95), (0.022, -1.95), (0.022, -1.70), (0.0, -1.70)], 12,
                (0, -0.42, 0.24), eje="X", mats=[cromo] * 3)
    # Costados: espejos, manijas, burletes de ventanas
    for lado in (1, -1):
        y = lado * MEDIO_ANCHO
        c(bm, (0.68, y + lado * 0.035, 0.93), (0.05, 0.07, 0.03), plastico)
        c(bm, (0.67, y + lado * 0.09, 0.97), (0.06, 0.09, 0.08), plastico, 0.012)
        c(bm, (-0.36, y + lado * 0.012, 0.825), (0.11, 0.02, 0.025), cromo, 0.005)
        c(bm, (-0.21, y - lado * 0.02, 0.87), (1.66, 0.025, 0.018), goma)
        c(bm, (0.01, y - lado * 0.02, 0.19), (1.42, 0.04, 0.04), plastico)
    # Limpiaparabrisas y antena
    for y in (0.22, -0.20):
        c(bm, (0.79, y, 0.902), (0.012, 0.40, 0.008), plastico)
    c(bm, (0.76, 0.60, 1.05), (0.006, 0.006, 0.32), plastico)
    # Interior: tablero, volante (lado izquierdo), butacas, banqueta, piso y paneles
    c(bm, (0.60, 0, 0.90), (0.34, 1.40, 0.16), plastico, 0.03)
    comun.torno(bm, [(0.17 + 0.016 * math.cos(a), 0.016 * math.sin(a))
                     for a in [2 * math.pi * k / 8 for k in range(8)]], 24,
                (0.44, 0.34, 0.98), eje="X", mats=[plastico] * 8, cerrar=True)
    c(bm, (0.51, 0.34, 0.95), (0.16, 0.04, 0.04), plastico)
    for lado in (1, -1):
        c(bm, (-0.12, lado * 0.33, 0.47), (0.48, 0.46, 0.12), tela, 0.03)
        c(bm, (-0.38, lado * 0.33, 0.80), (0.12, 0.46, 0.58), tela, 0.04)
        c(bm, (-0.36, lado * 0.33, 1.13), (0.10, 0.26, 0.14), tela, 0.03)
    c(bm, (-0.95, 0, 0.47), (0.45, 1.20, 0.12), tela, 0.03)
    c(bm, (-1.17, 0, 0.74), (0.12, 1.20, 0.48), tela, 0.04)
    c(bm, (-0.30, 0, 0.32), (2.4, 1.36, 0.03), tela)
    for lado in (1, -1):
        y = lado * (MEDIO_ANCHO - 0.07)
        c(bm, (-0.05, y, 0.62), (1.40, 0.03, 0.50), plastico)
        c(bm, (-1.10, y, 0.78), (0.70, 0.03, 0.26), plastico)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return comun.objeto_desde_bmesh("Detalles", bm, mats, col, suave_angulo=35)


def construir(col, color_pintura=(0.10, 0.19, 0.27)):
    pintura = comun.material("Auto_Pintura", color_pintura, 0.38)
    desgaste.pintura_gastada(pintura, color_pintura)
    vidrio = comun.material("Auto_Vidrio", (0.03, 0.04, 0.045), 0.05, alfa=0.62)
    junta = comun.material("Auto_Junta", (0.01, 0.01, 0.01), 0.8)
    bajo = comun.material("Auto_Bajo", (0.035, 0.032, 0.03), 0.9)
    marco = comun.material("Auto_Marco", (0.02, 0.02, 0.02), 0.55)
    hueco = comun.material("Auto_Pasarrueda", (0.02, 0.018, 0.016), 0.95)
    plastico = comun.material("Auto_Plastico", (0.025, 0.025, 0.025), 0.6)
    cromo = comun.material("Auto_Cromo", (0.55, 0.55, 0.55), 0.25, metal=1.0)
    faro = comun.material("Auto_Faro", (0.7, 0.72, 0.75), 0.08, metal=0.3)
    rojo = comun.material("Auto_Rojo", (0.45, 0.02, 0.015), 0.15)
    ambar = comun.material("Auto_Ambar", (0.6, 0.25, 0.02), 0.15)
    patente = comun.material("Auto_Patente", (0.62, 0.62, 0.58), 0.5)
    tela = comun.material("Auto_Tela", (0.045, 0.04, 0.038), 0.95)
    goma = comun.material("Auto_Goma", (0.012, 0.012, 0.012), 0.7)
    caucho = comun.material("Auto_Caucho", (0.018, 0.018, 0.018), 0.88)
    chapa = comun.material("Auto_LlantaChapa", (0.35, 0.36, 0.37), 0.45, metal=0.8)
    comun.suciedad_abajo(caucho, (0.05, 0.045, 0.04), altura=0.3, escala=14)
    tela.use_backface_culling = True

    body, xs = carroceria(col, [pintura, vidrio, junta, bajo, marco, hueco])
    pasarruedas(col, body, hueco)
    interior_cascara(col, tela, xs)
    for x in (EJE_DEL, EJE_TRAS):
        for lado in (1, -1):
            rueda(col, [caucho, chapa, cromo], x, lado)
    detalles(col, [plastico, cromo, faro, rojo, ambar, patente, tela, goma])
    return [o for o in col.objects]
