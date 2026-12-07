# Furgón utilitario chico y gastado (diseño propio, sin marca): la camioneta del reducidor (H2.4).
# Ejes de Blender: X adelante, Y izquierda, Z arriba. Origen en el piso, en el medio del largo.
# La caja de carga es hueca y tiene las puertas de atrás abiertas: el reducidor atiende desde ahí.
# Atrás va una mesa plegable con mercadería (objeto "Mesa"); la plata la pone Unity.
import math

import bmesh
import bpy

import auto_gama_baja
import comun
import desgaste

LARGO = 4.3
X_COLA = -2.15
X_FRENTE = 2.15
MEDIO_ANCHO = 0.88
Z_PISO_CAJA = 0.42
ALTO = 1.92
X_TECHO_CABINA = 0.62      # donde empieza el parabrisas arriba
X_BASE_PARABRISAS = 1.38
Z_BASE_PARABRISAS = 1.13
Z_CAPO = 1.0
X_TABIQUE = 0.32           # división entre la cabina y la caja de carga
CHAPA = 0.04
EJE_DEL = 1.42
EJE_TRAS = -1.30
RADIO_RUEDA = 0.30
RADIO_PASARRUEDA = 0.37

# Índices de material de la carrocería
PINTURA, VIDRIO, JUNTA, BAJO, INTERIOR, HUECO = range(6)

PERFIL = [  # silueta de costado (x, z), sentido antihorario
    (X_COLA, Z_PISO_CAJA - 0.02),
    (X_FRENTE - 0.08, Z_PISO_CAJA - 0.02),
    (X_FRENTE, 0.58),
    (X_FRENTE + 0.01, 0.86),
    (X_FRENTE - 0.06, Z_CAPO),
    (X_BASE_PARABRISAS, Z_BASE_PARABRISAS),
    (X_TECHO_CABINA, ALTO - 0.02),
    (X_TECHO_CABINA - 0.18, ALTO),
    (X_COLA + 0.04, ALTO),
    (X_COLA, ALTO - 0.04),
]


def _prisma_perfil(bm, perfil, y0, y1, mat):
    """Extruye la silueta de costado entre y0 e y1. Devuelve las caras laterales y las tapas."""
    izq = [bm.verts.new((x, y1, z)) for x, z in perfil]
    der = [bm.verts.new((x, y0, z)) for x, z in perfil]
    n = len(perfil)
    caras = []
    for k in range(n):
        k1 = (k + 1) % n
        f = bm.faces.new((der[k], der[k1], izq[k1], izq[k]))
        f.material_index = mat
        caras.append(f)
    tapa_izq = bm.faces.new(izq)
    tapa_der = bm.faces.new(list(reversed(der)))
    tapa_izq.material_index = tapa_der.material_index = mat
    return caras, tapa_izq, tapa_der


def carroceria(col, mats):
    """Cáscara: la silueta extruida, sin la cara de atrás (puertas abiertas), con espesor de chapa."""
    bm = bmesh.new()
    caras, _, _ = _prisma_perfil(bm, PERFIL, -MEDIO_ANCHO, MEDIO_ANCHO, PINTURA)
    # La última arista del perfil (de la cola arriba a la cola abajo) es la cara de atrás: se saca.
    trasera = caras[-1]
    bm.faces.remove(trasera)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = comun.objeto_desde_bmesh("Carroceria", bm, mats, col)
    # Bordes redondeados y espesor de chapa
    bev = ob.modifiers.new("Bisel", "BEVEL")
    bev.width = 0.07
    bev.segments = 3
    bev.limit_method = "ANGLE"
    bev.angle_limit = math.radians(25)
    bev.harden_normals = False
    sol = ob.modifiers.new("Chapa", "SOLIDIFY")
    sol.thickness = CHAPA
    sol.offset = -1.0
    sol.material_offset = INTERIOR
    sol.use_rim = True
    _aplicar(ob)
    _pasarruedas(col, ob, mats)
    ob.data.shade_smooth()
    ob.data.set_sharp_from_angle(angle=math.radians(35))
    return ob


def _aplicar(ob):
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        for mod in list(ob.modifiers):
            bpy.ops.object.modifier_apply(modifier=mod.name)


def _pasarruedas(col, ob, mats):
    cortes = []
    for x in (EJE_DEL, EJE_TRAS):
        bm = bmesh.new()
        perfil = [(0.0, -MEDIO_ANCHO - 0.2), (RADIO_PASARRUEDA, -MEDIO_ANCHO - 0.2),
                  (RADIO_PASARRUEDA, MEDIO_ANCHO + 0.2), (0.0, MEDIO_ANCHO + 0.2)]
        comun.torno(bm, perfil, 32, (x, 0, RADIO_RUEDA + 0.02))
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        corte = comun.objeto_desde_bmesh("Corte", bm, [mats[HUECO]], col)
        cortes.append(corte)
        mod = ob.modifiers.new("Pasarrueda", "BOOLEAN")
        mod.operation = "DIFFERENCE"
        mod.object = corte
        mod.solver = "EXACT"
        mod.material_mode = "TRANSFER"
    _aplicar(ob)
    for corte in cortes:
        bpy.data.objects.remove(corte)
    # Guardabarros: arcos de chapa por dentro del hueco
    bm = bmesh.new()
    for x in (EJE_DEL, EJE_TRAS):
        perfil = [(RADIO_PASARRUEDA, -MEDIO_ANCHO + 0.04), (RADIO_PASARRUEDA, -MEDIO_ANCHO + 0.32)]
        for lado in (1, -1):
            pf = [(r, d * lado) for r, d in perfil]
            comun.torno(bm, pf, 32, (x, 0, RADIO_RUEDA + 0.02), mats=[0])
    for f in list(bm.faces):
        c = f.calc_center_median()
        if c.z < Z_PISO_CAJA - 0.05:
            bm.faces.remove(f)
    for v in [v for v in bm.verts if not v.link_faces]:
        bm.verts.remove(v)
    comun.objeto_desde_bmesh("Guardabarros", bm, [mats[HUECO]], ob.users_collection[0])


def _plano_inclinado(bm, p0, p1, z0, z1, y0, y1, mat, afuera):
    """Quad sobre el tramo inclinado entre (p0.x, z0) y (p1.x, z1), corrido 'afuera' según la normal."""
    dx, dz = p1 - p0, z1 - z0
    n = math.hypot(dx, dz)
    nx, nz = dz / n * afuera, -dx / n * afuera
    vs = [bm.verts.new((p0 + nx, y0, z0 + nz)), bm.verts.new((p1 + nx, y0, z1 + nz)),
          bm.verts.new((p1 + nx, y1, z1 + nz)), bm.verts.new((p0 + nx, y1, z0 + nz))]
    f = bm.faces.new(vs)
    f.material_index = mat
    return f


def vidrios_y_detalles(col, mats):
    plastico, cromo, faro, rojo, ambar, patente, goma, vidrio, tela, chapa_gris = range(10)
    bm = bmesh.new()
    c = comun.caja
    # Parabrisas: sobre el tramo inclinado, con marco negro
    t0, t1 = 0.06, 0.06
    xa = X_BASE_PARABRISAS - (X_BASE_PARABRISAS - X_TECHO_CABINA) * t0
    za = Z_BASE_PARABRISAS + (ALTO - 0.02 - Z_BASE_PARABRISAS) * t0
    xb = X_TECHO_CABINA + (X_BASE_PARABRISAS - X_TECHO_CABINA) * t1
    zb = ALTO - 0.02 - (ALTO - 0.02 - Z_BASE_PARABRISAS) * t1
    _plano_inclinado(bm, xa, xb, za, zb, MEDIO_ANCHO - 0.1, -MEDIO_ANCHO + 0.1, goma, 0.006)
    _plano_inclinado(bm, xa - 0.02, xb + 0.02, za + 0.03, zb - 0.03, MEDIO_ANCHO - 0.13, -MEDIO_ANCHO + 0.13,
                     vidrio, 0.012)
    # Ventanillas de la cabina (siguen la inclinación del parante) y espejos
    for lado in (1, -1):
        y = lado * (MEDIO_ANCHO + 0.004)
        pts = [(X_TABIQUE + 0.08, 1.16), (1.16, 1.16), (X_TECHO_CABINA + 0.08, 1.80), (X_TABIQUE + 0.08, 1.80)]
        vs = [bm.verts.new((x, y, z)) for x, z in pts]
        f = bm.faces.new(vs if lado > 0 else list(reversed(vs)))
        f.material_index = vidrio
        c(bm, (X_TABIQUE + 0.04, y, 1.48), (0.06, 0.012, 0.66), goma)
        c(bm, (1.16, y + lado * 0.07, 1.22), (0.08, 0.13, 0.04), plastico)
        c(bm, (1.14, y + lado * 0.16, 1.27), (0.07, 0.07, 0.16), plastico, 0.012)
        # Juntas de la puerta de la cabina y de la puerta corrediza
        for xj in (X_TABIQUE, 1.24):
            c(bm, (xj, y, 0.95), (0.012, 0.006, 1.0 if xj < 1 else 0.36), goma)
        c(bm, (-0.92, y, 1.12), (0.012, 0.006, 1.38), goma)
        c(bm, (X_TABIQUE - 0.06, y, 1.12), (0.012, 0.006, 1.38), goma)
        c(bm, (-0.30, y, 1.78), (1.24, 0.006, 0.012), goma)
        c(bm, (0.86, y + lado * 0.012, 1.02), (0.12, 0.02, 0.025), plastico)
        c(bm, (-0.80, y + lado * 0.012, 1.02), (0.12, 0.02, 0.025), plastico)
        # Riel de la puerta corrediza y franja de goma
        c(bm, (-1.35, y + lado * 0.01, 1.62), (1.4, 0.02, 0.03), plastico)
        c(bm, (0.0, y + lado * 0.012, 0.74), (3.6, 0.025, 0.09), goma)
        c(bm, (0.04, y - lado * 0.06, Z_PISO_CAJA - 0.08), (3.3, 0.06, 0.08), plastico)
    # Frente: paragolpes de plástico, ópticas, parrilla, patente
    c(bm, (X_FRENTE + 0.02, 0, 0.52), (0.12, 1.78, 0.2), plastico, 0.03)
    for lado in (1, -1):
        c(bm, (X_FRENTE - 0.06, lado * 0.62, 0.90), (0.1, 0.34, 0.15), faro, 0.025)
        c(bm, (X_FRENTE - 0.08, lado * 0.62, 0.90), (0.1, 0.37, 0.18), cromo, 0.02)
        c(bm, (X_FRENTE + 0.06, lado * 0.72, 0.52), (0.04, 0.14, 0.05), ambar, 0.01)
    c(bm, (X_FRENTE - 0.0, 0, 0.82), (0.04, 0.8, 0.16), plastico, 0.01)
    for z in (0.77, 0.81, 0.85):
        c(bm, (X_FRENTE + 0.02, 0, z), (0.012, 0.76, 0.012), cromo)
    c(bm, (X_FRENTE + 0.09, 0, 0.5), (0.012, 0.42, 0.11), patente)
    # Cola: paragolpes, faros verticales, patente, escalón
    c(bm, (X_COLA - 0.02, 0, 0.5), (0.12, 1.8, 0.18), plastico, 0.03)
    for lado in (1, -1):
        c(bm, (X_COLA + 0.02, lado * (MEDIO_ANCHO - 0.03), 1.0), (0.06, 0.06, 0.42), rojo, 0.012)
        c(bm, (X_COLA + 0.02, lado * (MEDIO_ANCHO - 0.03), 0.74), (0.06, 0.06, 0.1), ambar, 0.01)
    c(bm, (X_COLA - 0.09, 0, 0.5), (0.012, 0.42, 0.11), patente)
    c(bm, (X_COLA - 0.12, 0, 0.36), (0.22, 0.9, 0.04), chapa_gris)
    comun.torno(bm, [(0.0, -2.2), (0.026, -2.2), (0.026, -1.9), (0.0, -1.9)], 12,
                (0, -0.5, 0.26), eje="X", mats=[cromo] * 3)
    # Limpiaparabrisas
    for y in (0.28, -0.22):
        c(bm, (X_BASE_PARABRISAS - 0.03, y, Z_BASE_PARABRISAS + 0.03), (0.02, 0.48, 0.012), plastico)
    # Cabina por dentro: tablero, volante, butacas
    c(bm, (1.18, 0, 1.02), (0.36, 1.66, 0.18), plastico, 0.03)
    comun.torno(bm, [(0.18 + 0.017 * math.cos(a), 0.017 * math.sin(a))
                     for a in [2 * math.pi * k / 8 for k in range(8)]], 24,
                (0.98, 0.42, 1.14), eje="X", mats=[plastico] * 8, cerrar=True)
    for lado in (1, -1):
        c(bm, (0.62, lado * 0.42, 0.66), (0.5, 0.52, 0.14), tela, 0.03)
        c(bm, (0.40, lado * 0.42, 1.02), (0.12, 0.52, 0.64), tela, 0.04)
    # Tabique entre la cabina y la caja
    c(bm, (X_TABIQUE, 0, (Z_PISO_CAJA + ALTO) / 2), (0.04, 2 * MEDIO_ANCHO - 0.08, ALTO - Z_PISO_CAJA - 0.08),
      chapa_gris)
    # Piso de la caja (multilaminado gastado)
    c(bm, ((X_COLA + X_TABIQUE) / 2, 0, Z_PISO_CAJA + 0.03),
      (X_TABIQUE - X_COLA - 0.06, 2 * MEDIO_ANCHO - 0.1, 0.03), tela)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return comun.objeto_desde_bmesh("Detalles", bm, mats, col, suave_angulo=35)


def puertas_traseras(col, mats):
    """Dos hojas abiertas unos 100° (bisagras en los costados de la cola)."""
    pintura, interior, goma, vidrio, plastico = range(5)
    obs = []
    ancho = MEDIO_ANCHO - 0.02
    alto = ALTO - Z_PISO_CAJA - 0.12
    for lado in (1, -1):
        bm = bmesh.new()
        # Hoja en su sistema local: bisagra en el origen, la hoja hacia -lado en Y (cerrada) y hacia atrás al abrir.
        comun.caja(bm, (0, -lado * ancho / 2, 0), (0.05, ancho, alto), pintura, 0.015)
        comun.caja(bm, (0.028, -lado * ancho / 2, 0.02), (0.006, ancho - 0.12, alto - 0.16), interior)
        comun.caja(bm, (-0.028, -lado * (ancho / 2 + 0.03), alto * 0.25), (0.008, ancho - 0.24, 0.42), vidrio)
        comun.caja(bm, (-0.034, -lado * (ancho - 0.1), -0.05), (0.03, 0.05, 0.16), plastico)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        ob = comun.objeto_desde_bmesh(f"Puerta_tras_{'izq' if lado > 0 else 'der'}", bm, mats, col, suave_angulo=35)
        ob.location = (X_COLA - 0.02, lado * MEDIO_ANCHO, Z_PISO_CAJA + 0.06 + alto / 2)
        ob.rotation_euler = (0, 0, math.radians(-lado * 100))
        obs.append(ob)
    return obs


def carga(col, mats):
    """Cajas de cartón y bolsas en la caja de carga."""
    carton, carton_osc, cinta, bolsa = range(4)
    bm = bmesh.new()
    c = comun.caja
    cajas = [
        (-0.15, 0.5, 0.0, (0.5, 0.42, 0.38), carton), (-0.15, 0.5, 0.38, (0.46, 0.4, 0.34), carton_osc),
        (-0.65, 0.52, 0.0, (0.44, 0.38, 0.46), carton_osc), (-0.12, -0.45, 0.0, (0.52, 0.5, 0.5), carton),
        (-0.62, -0.5, 0.0, (0.4, 0.4, 0.3), carton), (-0.62, -0.5, 0.3, (0.36, 0.36, 0.28), carton_osc),
        (-0.1, -0.45, 0.5, (0.42, 0.42, 0.3), carton_osc), (-1.1, 0.55, 0.0, (0.36, 0.3, 0.3), carton),
    ]
    for x, y, z, (a, b, h), mat in cajas:
        base = Z_PISO_CAJA + 0.045 + z
        c(bm, (x, y, base + h / 2), (a, b, h), mat, 0.01)
        c(bm, (x, y, base + h + 0.002), (a + 0.004, 0.06, 0.006), cinta)
    for x, y in ((-1.2, -0.45), (-1.45, 0.2)):
        c(bm, (x, y, Z_PISO_CAJA + 0.2), (0.38, 0.32, 0.32), bolsa, 0.03)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return comun.objeto_desde_bmesh("Carga", bm, mats, col, suave_angulo=40)


def mesa(col, mats):
    """Mesa plegable de camping atrás de la camioneta, con mercadería a la vista."""
    tabla, caño, tela, plastico, carton = range(5)
    bm = bmesh.new()
    c = comun.caja
    xm, alto = X_COLA - 1.05, 0.74
    c(bm, (xm, 0, alto), (0.62, 1.2, 0.035), tabla, 0.008)
    for dx in (-0.25, 0.25):
        for dy in (-0.52, 0.52):
            c(bm, (xm + dx, dy, alto / 2), (0.03, 0.03, alto), caño)
    for dy in (-0.52, 0.52):
        c(bm, (xm, dy, 0.18), (0.5, 0.025, 0.025), caño)
    # Mantel y cosas sobre la mesa (del lado del reducidor)
    c(bm, (xm + 0.12, 0, alto + 0.022), (0.36, 1.1, 0.008), tela)
    c(bm, (xm + 0.18, 0.38, alto + 0.06), (0.22, 0.3, 0.07), carton, 0.006)
    c(bm, (xm + 0.2, -0.36, alto + 0.05), (0.14, 0.08, 0.06), plastico, 0.01)
    c(bm, (xm + 0.12, -0.18, alto + 0.04), (0.1, 0.16, 0.04), plastico, 0.008)
    # Banquito plegable del reducidor
    c(bm, (xm + 0.75, 0.25, 0.44), (0.34, 0.34, 0.04), tela, 0.01)
    for dx in (-0.14, 0.14):
        c(bm, (xm + 0.75 + dx, 0.25, 0.22), (0.025, 0.3, 0.44), caño)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return comun.objeto_desde_bmesh("Mesa", bm, mats, col, suave_angulo=35)


def construir(col, color_pintura=(0.62, 0.62, 0.58)):
    pintura = comun.material("Furgon_Pintura", color_pintura, 0.5)
    desgaste.pintura_gastada(pintura, color_pintura, semilla=3.0)
    vidrio = comun.material("Furgon_Vidrio", (0.03, 0.04, 0.045), 0.05, alfa=0.7)
    junta = comun.material("Furgon_Junta", (0.01, 0.01, 0.01), 0.8)
    bajo = comun.material("Furgon_Bajo", (0.035, 0.032, 0.03), 0.9)
    interior = comun.material("Furgon_Interior", (0.17, 0.17, 0.16), 0.85)
    hueco = comun.material("Furgon_Pasarrueda", (0.02, 0.018, 0.016), 0.95)
    plastico = comun.material("Furgon_Plastico", (0.03, 0.03, 0.03), 0.65)
    cromo = comun.material("Furgon_Cromo", (0.5, 0.5, 0.5), 0.3, metal=1.0)
    faro = comun.material("Furgon_Faro", (0.7, 0.72, 0.75), 0.08, metal=0.3)
    rojo = comun.material("Furgon_Rojo", (0.45, 0.02, 0.015), 0.15)
    ambar = comun.material("Furgon_Ambar", (0.6, 0.25, 0.02), 0.15)
    patente = comun.material("Furgon_Patente", (0.62, 0.62, 0.58), 0.5)
    goma = comun.material("Furgon_Goma", (0.012, 0.012, 0.012), 0.7)
    tela = comun.material("Furgon_Tela", (0.08, 0.07, 0.06), 0.95)
    chapa_gris = comun.material("Furgon_ChapaGris", (0.2, 0.2, 0.2), 0.6, metal=0.6)
    carton = comun.material("Carton", (0.42, 0.28, 0.15), 0.9)
    carton_osc = comun.material("Carton_Oscuro", (0.3, 0.2, 0.11), 0.9)
    cinta = comun.material("Cinta", (0.55, 0.48, 0.35), 0.4)
    bolsa = comun.material("Bolsa_Consorcio", (0.02, 0.02, 0.02), 0.35)
    tabla = comun.material("Mesa_Tabla", (0.55, 0.52, 0.47), 0.6)
    cano = comun.material("Mesa_Cano", (0.4, 0.4, 0.42), 0.35, metal=1.0)
    mantel = comun.material("Mesa_Mantel", (0.12, 0.2, 0.32), 0.9)
    caucho = comun.material("Auto_Caucho", (0.018, 0.018, 0.018), 0.88)
    llanta = comun.material("Auto_LlantaChapa", (0.35, 0.36, 0.37), 0.45, metal=0.8)
    comun.suciedad_abajo(caucho, (0.05, 0.045, 0.04), altura=0.3, escala=14)
    tela.use_backface_culling = True

    body = carroceria(col, [pintura, vidrio, junta, bajo, interior, hueco])
    vidrios_y_detalles(col, [plastico, cromo, faro, rojo, ambar, patente, goma, vidrio, tela, chapa_gris])
    puertas_traseras(col, [pintura, interior, goma, vidrio, plastico])
    carga(col, [carton, carton_osc, cinta, bolsa])
    mesa(col, [tabla, cano, mantel, plastico, carton])
    escala = RADIO_RUEDA / auto_gama_baja.RADIO_RUEDA
    for x in (EJE_DEL, EJE_TRAS):
        for lado in (1, -1):
            r = auto_gama_baja.rueda(col, [caucho, llanta, cromo], x, lado)
            r.location = (x, lado * (MEDIO_ANCHO - 0.11), RADIO_RUEDA)
            r.scale = (escala, 1.1, escala)
    return body, [o for o in col.objects]
