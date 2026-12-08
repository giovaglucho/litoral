# Prueba descartable de dirección de arte: una cuadra del Litoral con el estilo nuevo.
# Ver docs/direccion-de-arte.md. Arma la cuadra como DATOS (lotes de 8,66 m sobre grilla de 1 m),
# la renderiza con Eevee desde la cámara del juego y desde arriba, y deja las fotos en la carpeta dada.
# Uso: blender -b --factory-startup --python maqueta_cuadra.py -- <carpeta_fotos> [--rapido]
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(__file__))

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import comun  # noqa: E402

ARGS = comun.argumentos()
FOTOS = ARGS[0] if ARGS and not ARGS[0].startswith("--") else os.path.join(comun.RAIZ_REPO, "builds", "arte", "maqueta-cuadra")
RAPIDO = "--rapido" in ARGS
os.makedirs(FOTOS, exist_ok=True)
FUENTE = os.path.join(comun.RAIZ_REPO, "game", "Assets", "Litoral", "Art", "Terceros", "Fuentes", "Resources", "ArchivoNarrow.ttf")
PERSONAJE = os.path.join(comun.RAIZ_REPO, "game", "Assets", "Litoral", "Art", "Propio", "Personajes", "Personaje", "Personaje.fbx")
AUTO = os.path.join(comun.RAIZ_REPO, "game", "Assets", "Litoral", "Art", "Propio", "Vehiculos", "AutoGamaBaja", "AutoGamaBaja.fbx")
random.seed(7)

# ------------------------------------------------------------------ estilo (docs/direccion-de-arte.md)
# Colores en sRGB 0-255 (se pasan a lineal). Paleta "Litoral de día": revoques pastel apagados,
# acentos de carpintería y toldos, verdes de plátano, gris cálido de vereda.
P = {
    "revoque_crema": (226, 214, 188), "revoque_durazno": (226, 180, 150), "revoque_verdeagua": (170, 203, 186),
    "revoque_celeste": (172, 196, 214), "revoque_rosa": (214, 170, 168), "revoque_amarillo": (230, 200, 130),
    "revoque_gris": (178, 174, 166), "ladrillo": (164, 92, 66), "ladrillo_oscuro": (128, 70, 52),
    "zocalo": (120, 112, 102), "cornisa": (236, 230, 216),
    "carp_verde": (46, 96, 78), "carp_marron": (104, 70, 48), "carp_blanca": (232, 230, 222), "carp_azul": (52, 84, 120),
    "persiana": (150, 152, 150), "persiana_azul": (70, 104, 140), "reja": (40, 42, 44),
    "vidrio": (60, 78, 92), "vidrio_local": (120, 150, 160),
    "baldosa_a": (196, 186, 166), "baldosa_b": (184, 174, 154), "junta": (140, 132, 118),
    "cordon": (160, 156, 150), "asfalto": (64, 64, 66), "asfalto_parche": (78, 78, 80), "senda": (226, 224, 214),
    "tronco": (150, 138, 116), "hoja_a": (92, 132, 64), "hoja_b": (122, 150, 72), "tierra": (98, 78, 58),
    "toldo_verde": (40, 120, 90), "toldo_naranja": (232, 120, 50), "toldo_rojo": (190, 54, 48),
    "cartel_rojo": (196, 50, 44), "cartel_amarillo": (240, 196, 60), "cartel_azul": (40, 86, 150),
    "cartel_verde": (36, 120, 80), "letra_blanca": (246, 242, 230), "letra_negra": (30, 28, 26),
    "metal": (90, 94, 98), "poste": (110, 116, 112), "colectivo": (236, 232, 220), "colectivo_franja": (226, 104, 40),
    "goma": (24, 24, 26), "contenedor": (58, 110, 70), "canasto": (60, 62, 64), "sombra_hueco": (52, 50, 48),
    "terracota": (176, 96, 66), "vidrio_heladera": (200, 232, 240), "cruz_verde": (40, 200, 90),
    "fruta_roja": (200, 60, 40), "fruta_naranja": (236, 140, 40), "fruta_verde": (110, 170, 60), "cajon": (196, 160, 110),
    "pizarra": (40, 52, 46), "senal_roja": (200, 40, 40), "tanque": (70, 72, 74), "bolardo": (60, 62, 64),
}
BISEL = 0.03  # bordes redondeados chicos en todo: dan brillo en las aristas y lectura de volumen
LOTE = 8.66   # frente típico de lote (10 varas)
VEREDA = 4.0  # 3 m de paso + 1 m de franja de servicio junto al cordón (árboles, postes, canastos)
CALZADA = 7.0  # calle común de 15 m línea a línea: 2,5 m de estacionamiento a la izquierda + 4,5 m libres
CORDON_ALTO = 0.18
PB = 4.5      # alto de planta baja comercial: vidriera 3,0 + franja de cartel 1,0-1,2 + losa
PISO = 3.0    # alto de pisos altos
MARCO = 0.12  # nada que deba leerse a 15 m por debajo de 12 cm
MOLDURA = 0.2  # las carpinterías quedan retiradas ~20 cm detrás de la moldura (sombra propia)
RETIRO_VIDRIERA = 0.3  # vidriera de local metida 30 cm: entrada en sombra


def lin(c):
    def f(v):
        v = v / 255.0
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return tuple(f(v) for v in c)


MATS = {}


def mat(nombre, rug=0.75, metal=0.0, variacion=0.06, escala=0.35, sucio=0.0, emision=None):
    """Material liso con variación suave de tono (no fotográfico) y suciedad abajo opcional."""
    if nombre in MATS:
        return MATS[nombre]
    m = comun.material("M_" + nombre, lin(P[nombre]), rug, metal=metal,
                       emision=(lin(P[nombre]), emision) if emision else None)
    if variacion > 0:
        nt = m.node_tree
        bsdf = nt.nodes["Principled BSDF"]
        base = tuple(bsdf.inputs["Base Color"].default_value)
        coord = nt.nodes.new("ShaderNodeTexCoord")
        ruido = nt.nodes.new("ShaderNodeTexNoise")
        ruido.inputs["Scale"].default_value = escala
        ruido.inputs["Detail"].default_value = 3.0
        rampa = nt.nodes.new("ShaderNodeValToRGB")
        oscuro = tuple(c * (1 - variacion * 2) for c in base[:3]) + (1,)
        claro = tuple(min(1, c * (1 + variacion)) for c in base[:3]) + (1,)
        rampa.color_ramp.elements[0].color = oscuro
        rampa.color_ramp.elements[1].color = claro
        nt.links.new(coord.outputs["Object"], ruido.inputs["Vector"])
        nt.links.new(ruido.outputs["Fac"], rampa.inputs["Fac"])
        nt.links.new(rampa.outputs["Color"], bsdf.inputs["Base Color"])
        if sucio > 0:
            comun.suciedad_abajo(m, color_sucio=tuple(c * 0.55 for c in base[:3]), altura=sucio, escala=4.0)
    MATS[nombre] = m
    return m


def mat_baldosa():
    if "baldosa" in MATS:
        return MATS["baldosa"]
    m = bpy.data.materials.new("M_baldosa")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Roughness"].default_value = 0.85
    coord = nt.nodes.new("ShaderNodeTexCoord")
    lad = nt.nodes.new("ShaderNodeTexBrick")
    lad.offset = 0.0
    lad.inputs["Scale"].default_value = 1.0
    lad.inputs["Brick Width"].default_value = 0.4
    lad.inputs["Row Height"].default_value = 0.4
    lad.inputs["Mortar Size"].default_value = 0.012
    lad.inputs["Color1"].default_value = (*lin(P["baldosa_a"]), 1)
    lad.inputs["Color2"].default_value = (*lin(P["baldosa_b"]), 1)
    lad.inputs["Mortar"].default_value = (*lin(P["junta"]), 1)
    nt.links.new(coord.outputs["Object"], lad.inputs["Vector"])
    nt.links.new(lad.outputs["Color"], bsdf.inputs["Base Color"])
    MATS["baldosa"] = m
    return m


def mat_rayas(nombre, a, b, ancho=0.25, eje="X"):
    clave = f"rayas_{nombre}"
    if clave in MATS:
        return MATS[clave]
    m = bpy.data.materials.new("M_" + clave)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Roughness"].default_value = 0.8
    coord = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    mul = nt.nodes.new("ShaderNodeMath")
    mul.operation = "MULTIPLY"
    mul.inputs[1].default_value = 1.0 / (2 * ancho)
    fr = nt.nodes.new("ShaderNodeMath")
    fr.operation = "FRACT"
    st = nt.nodes.new("ShaderNodeMath")
    st.operation = "GREATER_THAN"
    st.inputs[1].default_value = 0.5
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs[6].default_value = (*lin(P[a]), 1)
    mix.inputs[7].default_value = (*lin(P[b]), 1)
    nt.links.new(coord.outputs["Object"], sep.inputs[0])
    nt.links.new(sep.outputs[eje], mul.inputs[0])
    nt.links.new(mul.outputs[0], fr.inputs[0])
    nt.links.new(fr.outputs[0], st.inputs[0])
    nt.links.new(st.outputs[0], mix.inputs["Factor"])
    nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    MATS[clave] = m
    return m


def mat_persiana(color="persiana"):
    clave = "persiana_" + color
    if clave in MATS:
        return MATS[clave]
    m = mat(color, rug=0.55, metal=0.3, variacion=0.04)
    m = m.copy()
    m.name = "M_" + clave
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    coord = nt.nodes.new("ShaderNodeTexCoord")
    onda = nt.nodes.new("ShaderNodeTexWave")
    onda.wave_type = "BANDS"
    onda.bands_direction = "Z"
    onda.inputs["Scale"].default_value = 1.0
    onda.inputs["Distortion"].default_value = 0.0
    mapeo = nt.nodes.new("ShaderNodeMapping")
    mapeo.inputs["Scale"].default_value = (1, 1, 10.0)
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.6
    nt.links.new(coord.outputs["Object"], mapeo.inputs["Vector"])
    nt.links.new(mapeo.outputs["Vector"], onda.inputs["Vector"])
    nt.links.new(onda.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    MATS[clave] = m
    return m


# ------------------------------------------------------------------ geometría
COL = None
OBJETOS = []


class Pieza:
    """Junta cajas con materiales en un solo objeto (una pieza del kit)."""

    def __init__(self, nombre):
        self.nombre = nombre
        self.bm = bmesh.new()
        self.mats = []

    def m(self, material):
        if material not in self.mats:
            self.mats.append(material)
        return self.mats.index(material)

    def caja(self, x0, y0, z0, x1, y1, z1, material, bisel=BISEL):
        c = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
        d = (abs(x1 - x0), abs(y1 - y0), abs(z1 - z0))
        b = min(bisel, min(d) * 0.3)
        comun.caja(self.bm, c, d, self.m(material), b)

    def cilindro(self, x, y, z0, z1, r, material, seg=10):
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=z1 - z0)
        for v in res["verts"]:
            v.co += Vector((x, y, (z0 + z1) / 2))
        for f in {f for v in res["verts"] for f in v.link_faces}:
            f.material_index = self.m(material)

    def prisma(self, puntos, z0, z1, material):
        """Prisma vertical desde un polígono en planta (para manzanas con ochava)."""
        area = sum(x0 * y1 - x1 * y0 for (x0, y0), (x1, y1) in zip(puntos, puntos[1:] + puntos[:1]))
        if area < 0:
            puntos = puntos[::-1]
        i = self.m(material)
        vb = [self.bm.verts.new((x, y, z0)) for x, y in puntos]
        vt = [self.bm.verts.new((x, y, z1)) for x, y in puntos]
        self.bm.faces.new(vt).material_index = i
        self.bm.faces.new(vb[::-1]).material_index = i
        n = len(puntos)
        for k in range(n):
            self.bm.faces.new((vb[k], vb[(k + 1) % n], vt[(k + 1) % n], vt[k])).material_index = i

    def cerrar(self, suave=None):
        ob = comun.objeto_desde_bmesh(self.nombre, self.bm, self.mats, COL, suave_angulo=suave)
        OBJETOS.append(ob)
        return ob


def texto(cuerpo, x, y, z, tam, color, rot_z=0.0, grosor=0.02, alinear="CENTER", sombra=True):
    """Letras de cartel pintado: cuerpo grueso y una sombra corrida más oscura."""
    fuente = bpy.data.fonts.load(FUENTE, check_existing=True)
    obs = []
    capas = [(color, 0.0, 0.0)]
    if sombra:
        capas.insert(0, ("letra_negra", 0.035 * tam / 0.5, -0.035 * tam / 0.5))
    for i, (c, dx, dz) in enumerate(capas):
        curva = bpy.data.curves.new("Texto", "FONT")
        curva.body = cuerpo
        curva.font = fuente
        curva.size = tam
        curva.extrude = grosor
        curva.align_x, curva.align_y = alinear, "CENTER"
        curva.materials.append(mat(c, rug=0.6, variacion=0))
        ob = bpy.data.objects.new("Texto_" + cuerpo, curva)
        ob.rotation_euler = (math.radians(90), 0, rot_z)
        off = Vector((dx, -0.012 * (i + 1), dz))
        off.rotate(ob.rotation_euler)
        ob.location = Vector((x, y, z)) + off
        COL.objects.link(ob)
        obs.append(ob)
    return obs


# ------------------------------------------------------------------ piezas de fachada (en coordenadas locales del frente)
# Cada lote se arma mirando a la calle: x a lo largo del frente, y hacia adentro (+) y z arriba.
# Después se lleva a su lugar con una matriz (posición y giro).

def abertura(p, x, ancho, z0, alto, marco, relleno, rejas=False, persiana=None, alfeizar=True, sombra=True,
             moldura=True, dy=0.0):
    """Vano sobre la fachada (y=0): sombra del hueco, marco grueso, hoja y opcionales
    (reja, persiana bajada en fracción, alféizar). La moldura sale MOLDURA hacia la calle y deja la
    carpintería metida detrás, con sombra propia. dy corre todo hacia adentro (vidrieras retiradas)."""
    t = MARCO
    mold = MOLDURA if moldura else 0.0
    if sombra:
        p.caja(x - 0.06, dy - 0.012, z0 - 0.04, x + ancho + 0.06, dy, z0 + alto + 0.06, mat("sombra_hueco", variacion=0), bisel=0.0)
    if mold:
        m = mat("cornisa", variacion=0.02)
        a = 0.16  # ancho de la moldura
        p.caja(x - a, dy - mold, z0, x, dy, z0 + alto, m, bisel=0.03)
        p.caja(x + ancho, dy - mold, z0, x + ancho + a, dy, z0 + alto, m, bisel=0.03)
        p.caja(x - a - 0.04, dy - mold - 0.04, z0 + alto, x + ancho + a + 0.04, dy, z0 + alto + 0.2, m, bisel=0.03)
    p.caja(x, dy - 0.1, z0, x + t, dy, z0 + alto, marco)
    p.caja(x + ancho - t, dy - 0.1, z0, x + ancho, dy, z0 + alto, marco)
    p.caja(x, dy - 0.1, z0 + alto - t, x + ancho, dy, z0 + alto, marco)
    p.caja(x, dy - 0.1, z0, x + ancho, dy, z0 + t, marco)
    if relleno is not None:
        p.caja(x + t, dy - 0.04, z0 + t, x + ancho - t, dy - 0.015, z0 + alto - t, relleno, bisel=0.0)
    if persiana:
        baja = (alto - 2 * t) * persiana
        p.caja(x + t, dy - 0.085, z0 + alto - t - baja, x + ancho - t, dy - 0.05, z0 + alto - t, mat_persiana(), bisel=0.01)
    if rejas:
        reja = mat("reja", rug=0.5, metal=0.6, variacion=0)
        yr = dy - mold - 0.06
        n = max(3, int(ancho / 0.14))
        for i in range(1, n):
            xx = x + ancho * i / n
            p.caja(xx - 0.015, yr - 0.02, z0 + 0.05, xx + 0.015, yr + 0.01, z0 + alto - 0.05, reja, bisel=0)
        for zz in (z0 + 0.08, z0 + alto - 0.08):
            p.caja(x - 0.05, yr - 0.03, zz - 0.025, x + ancho + 0.05, yr + 0.02, zz + 0.025, reja, bisel=0)
    if alfeizar:
        p.caja(x - 0.24, dy - mold - 0.1, z0 - 0.09, x + ancho + 0.24, dy, z0, mat("cornisa", variacion=0.02))


def puerta_madera(p, x, ancho=1.3, alto=2.7, color="carp_marron"):
    marco = mat(color, rug=0.6)
    abertura(p, x, ancho, 0.0, alto, marco, marco, alfeizar=False)
    # tableros en relieve
    for zz in (0.35, 1.35):
        for k in (0, 1):
            x0 = x + 0.15 + k * (ancho - 0.3) / 2
            p.caja(x0 + 0.04, -0.06, zz, x0 + (ancho - 0.3) / 2 - 0.04, -0.03, zz + 0.8, marco, bisel=0.015)
    p.caja(x + ancho - 0.3, -0.1, 1.15, x + ancho - 0.22, -0.06, 1.25, mat("metal", rug=0.3, metal=1.0, variacion=0))


def interior_local(p, x0, x1, z1, prof, colores=None):
    """Lo que se ve por la vidriera: estanterías con mercadería de colores, mostrador y luz cálida."""
    colores = colores or ["cartel_rojo", "cartel_amarillo", "cartel_azul", "cartel_verde", "toldo_naranja", "letra_blanca"]
    for k in range(4):
        zz = 0.3 + k * 0.55
        if zz + 0.5 > z1:
            break
        p.caja(x0 + 0.2, prof - 0.95, zz, x1 - 0.2, prof - 0.35, zz + 0.04, mat("carp_blanca", variacion=0), bisel=0)
        x = x0 + 0.3
        while x < x1 - 0.4:
            w = random.uniform(0.08, 0.22)
            p.caja(x, prof - 0.85, zz + 0.04, x + w, prof - 0.45, zz + random.uniform(0.14, 0.36),
                   mat(random.choice(colores), rug=0.5, variacion=0), bisel=0.008)
            x += w + 0.025
    p.caja(x0 + 0.5, 0.9, 0, x0 + (x1 - x0) * 0.55, 1.5, 1.0, mat("carp_blanca", variacion=0.02), bisel=0.03)
    p.caja(x0 + 0.3, prof * 0.5 - 0.1, z1 - 0.08, x1 - 0.3, prof * 0.5 + 0.1, z1 - 0.03, mat("letra_blanca", rug=0.5, variacion=0, emision=1.2), bisel=0)
    return ("luz", (x0 + x1) / 2, prof * 0.5, z1 - 0.4, 30.0)


def vidriera(p, x, ancho, alto=2.75, marco_color="carp_blanca", persiana=0.0, local=True, hueca=False):
    """Vidriera de local. Hueca: metida RETIRO_VIDRIERA dentro del hueco del volumen, con umbral."""
    marco = mat(marco_color, rug=0.5)
    vid = mat_vidrio_claro() if hueca else (mat_vidrio_local() if local else mat("vidrio", rug=0.08, variacion=0))
    dy = RETIRO_VIDRIERA if hueca else 0.0
    abertura(p, x, ancho, 0.25, alto, marco, vid, persiana=persiana, alfeizar=False, sombra=not hueca, moldura=not hueca, dy=dy)
    p.caja(x, dy - 0.06, 0.0, x + ancho, dy, 0.25, mat("zocalo", variacion=0.03))
    if hueca:  # umbral de piedra en el retiro
        p.caja(x - 0.02, -0.02, 0.0, x + ancho + 0.02, dy, 0.04, mat("cornisa", variacion=0.03), bisel=0.015)
    # montante grueso
    p.caja(x + ancho / 2 - 0.06, dy - 0.1, 0.25, x + ancho / 2 + 0.06, dy - 0.015, 0.25 + alto, marco)
    # caja de la persiana arriba
    p.caja(x - 0.05, dy - 0.25, 0.25 + alto, x + ancho + 0.05, dy, 0.25 + alto + 0.35, mat_persiana())


def mat_vidrio_local():
    """Vidriera de local: deja ver un interior iluminado (cálido) sin modelarlo."""
    if "vidrio_local" in MATS:
        return MATS["vidrio_local"]
    m = comun.material("M_vidrio_local", lin(P["vidrio_local"]), 0.08, emision=(lin((255, 226, 180)), 0.35))
    MATS["vidrio_local"] = m
    return m


def mat_damero():
    if "damero" in MATS:
        return MATS["damero"]
    m = bpy.data.materials.new("M_damero")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Roughness"].default_value = 0.35
    coord = nt.nodes.new("ShaderNodeTexCoord")
    chk = nt.nodes.new("ShaderNodeTexChecker")
    chk.inputs["Scale"].default_value = 2.5
    chk.inputs["Color1"].default_value = (*lin((222, 214, 196)), 1)
    chk.inputs["Color2"].default_value = (*lin((150, 64, 52)), 1)
    nt.links.new(coord.outputs["Object"], chk.inputs["Vector"])
    nt.links.new(chk.outputs["Color"], bsdf.inputs["Base Color"])
    MATS["damero"] = m
    return m


def mat_vidrio_claro():
    if "vidrio_claro" in MATS:
        return MATS["vidrio_claro"]
    m = comun.material("M_vidrio_claro", lin((170, 196, 204)), 0.04, alfa=0.1)
    bsdf = m.node_tree.nodes["Principled BSDF"]
    nivel = bsdf.inputs.get("Specular IOR Level")
    if nivel:
        nivel.default_value = 0.12  # vidriera estilizada: deja ver el interior, refleja poco
    MATS["vidrio_claro"] = m
    return m


def cartel(p, x0, x1, z0, z1, fondo, letra, cuerpo, tam=None, sale=0.2):
    """Franja de cartel de 1,0-1,2 m con canto grueso (>= 15 cm) y un filete del color de la letra."""
    p.caja(x0, -sale, z0, x1, 0.0, z1, mat(fondo, rug=0.6, variacion=0.05), bisel=0.03)
    filete = mat(letra, rug=0.6, variacion=0)
    f = 0.05
    for a, b, c, d in ((x0 + 0.08, z0 + 0.08, x1 - 0.08, z0 + 0.08 + f), (x0 + 0.08, z1 - 0.08 - f, x1 - 0.08, z1 - 0.08),
                       (x0 + 0.08, z0 + 0.08, x0 + 0.08 + f, z1 - 0.08), (x1 - 0.08 - f, z0 + 0.08, x1 - 0.08, z1 - 0.08)):
        p.caja(a, -sale - 0.012, b, c, -sale + 0.01, d, filete, bisel=0)
    tam = tam or min(0.7, (z1 - z0) * 0.55)
    return ("texto", cuerpo, (x0 + x1) / 2, -sale - 0.01, (z0 + z1) / 2, tam, letra)


def bandera(p, x, z, fondo, borde="letra_blanca", cruz=False):
    """Cartel bandera saliente (perpendicular a la fachada): se ve a lo largo de la calle.
    Sale 1,0 m; panel de 0,9 x 0,6 m; borde de abajo a z. cruz=True: cruz verde luminosa (farmacia genérica)."""
    metal = mat("reja", rug=0.5, metal=0.6, variacion=0)
    p.caja(x - 0.03, -1.0, z + 0.62, x + 0.03, 0.0, z + 0.68, metal, bisel=0)
    p.caja(x - 0.05, -0.08, z - 0.05, x + 0.05, 0.0, z + 0.75, metal, bisel=0)
    if cruz:
        luz = mat("cruz_verde", rug=0.4, variacion=0, emision=2.5)
        p.caja(x - 0.08, -0.82, z - 0.12, x + 0.08, -0.56, z + 0.6, luz, bisel=0.02)
        p.caja(x - 0.08, -1.05, z + 0.11, x + 0.08, -0.33, z + 0.37, luz, bisel=0.02)
        return
    p.caja(x - 0.07, -1.0, z, x + 0.07, -0.1, z + 0.6, mat(borde, rug=0.5, variacion=0), bisel=0.03)
    p.caja(x - 0.09, -0.94, z + 0.06, x + 0.09, -0.16, z + 0.54, mat(fondo, rug=0.5, variacion=0.03), bisel=0.02)


def toldo(p, x0, x1, z, sale=1.4, caida=0.7, color="toldo_verde"):
    m = mat_rayas(color, color, "letra_blanca", ancho=0.22)
    bm = p.bm
    i = p.m(m)
    v = [bm.verts.new(c) for c in ((x0, 0.0, z), (x1, 0.0, z), (x1, -sale, z - caida), (x0, -sale, z - caida))]
    bm.faces.new(v).material_index = i
    v2 = [bm.verts.new(c) for c in ((x0, -sale, z - caida), (x1, -sale, z - caida), (x1, -sale, z - caida - 0.3), (x0, -sale, z - caida - 0.3))]
    bm.faces.new(v2).material_index = i
    for xx in (x0 + 0.05, x1 - 0.05):
        p.caja(xx - 0.02, -sale - 0.02, z - caida - 0.02, xx + 0.02, 0.0, z - caida + 0.02, mat("metal", metal=1, rug=0.4, variacion=0), bisel=0)


def balcon(p, x0, x1, z, sale=0.9):
    p.caja(x0, -sale, z - 0.16, x1, 0.0, z, mat("cornisa", variacion=0.03), bisel=0.03)
    baranda = mat("reja", rug=0.5, metal=0.6, variacion=0)
    p.caja(x0, -sale, z + 0.95, x1, -sale + 0.05, z + 1.0, baranda, bisel=0.01)
    n = int((x1 - x0) / 0.12)
    for i in range(n + 1):
        xx = x0 + (x1 - x0) * i / n
        p.caja(xx - 0.01, -sale, z, xx + 0.01, -sale + 0.02, z + 0.97, baranda, bisel=0)
    for yy in (-sale + 0.02,):
        for xx in (x0, x1):
            p.caja(xx - 0.025, yy - 0.02, z, xx + 0.025, 0.0, z + 1.0, baranda, bisel=0)


def aire_split(p, x, z):
    p.caja(x, -0.32, z, x + 0.8, 0.0, z + 0.55, mat("carp_blanca", rug=0.4, variacion=0.02), bisel=0.04)
    p.caja(x + 0.15, -0.34, z + 0.08, x + 0.62, -0.32, z + 0.47, mat("sombra_hueco", variacion=0), bisel=0)


# ------------------------------------------------------------------ tipos de lote (la cuadra se escribe como datos)

def volumen(p, ancho, alto, fondo, color, cornisa=True, parapeto=0.9, sucio=0.9, hueco=None):
    """Caja del edificio. hueco=(x0, x1, z1): planta baja hueca entre x0 y x1 hasta z1 (local visitable)."""
    m = mat(color, rug=0.9, sucio=sucio)
    zocalo = mat("zocalo", variacion=0.05)
    if hueco:
        x0, x1, z1 = hueco[:3]
        prof = hueco[3] if len(hueco) > 3 else fondo
        p.caja(0, 0, 0, x0, fondo, alto, m, bisel=0.02)
        p.caja(x1, 0, 0, ancho, fondo, alto, m, bisel=0.02)
        p.caja(x0, prof - 0.3, 0, x1, fondo, z1, m, bisel=0)
        p.caja(x0, 0, z1, x1, fondo, alto, m, bisel=0.02)
        interior = mat("revoque_durazno", rug=0.9, variacion=0.03)
        p.caja(x0, 0.3, 0, x0 + 0.02, prof - 0.3, z1, interior, bisel=0)
        p.caja(x1 - 0.02, 0.3, 0, x1, prof - 0.3, z1, interior, bisel=0)
        p.caja(x0, prof - 0.32, 0, x1, prof - 0.3, z1, interior, bisel=0)
        p.caja(x0, 0.3, z1 - 0.02, x1, prof - 0.3, z1, mat("carp_blanca", variacion=0), bisel=0)
        p.caja(x0, 0.0, 0.0, x1, prof - 0.3, 0.01, mat("baldosa_b", variacion=0.05), bisel=0)
        p.caja(-0.02, -0.08, 0, x0, 0.02, 0.45, zocalo, bisel=0.02)
        p.caja(x1, -0.08, 0, ancho + 0.02, 0.02, 0.45, zocalo, bisel=0.02)
    else:
        p.caja(0, 0, 0, ancho, fondo, alto, m, bisel=0.02)
        p.caja(-0.02, -0.08, 0, ancho + 0.02, 0.02, 0.45, zocalo, bisel=0.02)
    if cornisa:
        p.caja(-0.1, -0.25, alto - 0.05, ancho + 0.1, 0.1, alto + 0.12, mat("cornisa", variacion=0.03))
    if parapeto:
        p.caja(0, -0.06, alto + 0.12, ancho, 0.18, alto + 0.12 + parapeto, m, bisel=0.02)
        p.caja(-0.06, -0.12, alto + 0.12 + parapeto, ancho + 0.06, 0.24, alto + 0.22 + parapeto, mat("cornisa", variacion=0.03))


def medidores(p, x, z=0.8):
    """Nicho de medidores de luz y gas en la fachada: puerta de chapa gris con rejilla."""
    p.caja(x, -0.06, z, x + 0.6, 0.0, z + 0.8, mat("revoque_gris", variacion=0.03), bisel=0.02)
    p.caja(x + 0.05, -0.08, z + 0.05, x + 0.55, -0.06, z + 0.75, mat("metal", rug=0.5, metal=0.6, variacion=0.04), bisel=0.01)
    for k in range(4):
        zz = z + 0.5 + k * 0.05
        p.caja(x + 0.15, -0.09, zz, x + 0.45, -0.08, zz + 0.02, mat("sombra_hueco", variacion=0), bisel=0)


def tanque(p, x, y, z):
    """Tanque de agua en la terraza: cilindro sobre estructura con escalerita."""
    metal = mat("reja", rug=0.5, metal=0.6, variacion=0)
    for dx in (-0.5, 0.5):
        for dy in (-0.5, 0.5):
            p.caja(x + dx - 0.04, y + dy - 0.04, z, x + dx + 0.04, y + dy + 0.04, z + 1.5, metal, bisel=0)
    p.caja(x - 0.6, y - 0.6, z + 1.45, x + 0.6, y + 0.6, z + 1.55, metal, bisel=0)
    p.cilindro(x, y, z + 1.55, z + 2.75, 0.55, mat("tanque", rug=0.5, variacion=0.05), seg=16)
    p.cilindro(x, y, z + 2.75, z + 2.85, 0.6, mat("tanque", rug=0.5, variacion=0.02), seg=16)


def cajones(p, x0, x1):
    """Cajones de fruta y verdura apilados en la vereda, delante de la verdulería o el almacén."""
    frutas = ["fruta_roja", "fruta_naranja", "fruta_verde", "cartel_amarillo"]
    x = x0
    while x + 0.5 < x1:
        pisos = random.choice([1, 2, 2, 3])
        for k in range(pisos):
            z = k * 0.3
            y0 = -0.9 + k * 0.12  # escalonados hacia la fachada
            p.caja(x, y0 - 0.35, z, x + 0.5, y0, z + 0.28, mat("cajon", rug=0.8, variacion=0.1), bisel=0.015)
            if k == pisos - 1:
                p.caja(x + 0.04, y0 - 0.31, z + 0.2, x + 0.46, y0 - 0.04, z + 0.33, mat(random.choice(frutas), rug=0.6, variacion=0.12, escala=2.5), bisel=0.06)
        x += 0.55


def pizarron(p, x, y=-0.8, texto_color="letra_blanca"):
    """Pizarrón de caballete con precios o menú del día."""
    madera = mat("carp_marron", rug=0.7, variacion=0.05)
    for s in (-1, 1):
        p.caja(x - 0.32, y + s * 0.18 - 0.03, 0.0, x + 0.32, y + s * 0.18 + 0.03, 0.95, madera, bisel=0.01)
    p.caja(x - 0.28, y - 0.2, 0.25, x + 0.28, y - 0.17, 0.88, mat("pizarra", rug=0.9, variacion=0.05), bisel=0)
    for k in range(4):
        zz = 0.4 + k * 0.12
        p.caja(x - 0.2, y - 0.205, zz, x + random.uniform(-0.05, 0.2), y - 0.2, zz + 0.03, mat(texto_color, rug=0.9, variacion=0), bisel=0)


def lote_casa_chorizo(p, d):
    ancho = d.get("ancho", LOTE)
    color = d.get("color", "revoque_durazno")
    volumen(p, ancho, 5.8, 18, color, parapeto=1.1)
    # pilastras de medianera (marcan el lote) gruesas
    for xx in (0.0, ancho - 0.45):
        p.caja(xx, -0.18, 0.45, xx + 0.45, 0.0, 5.8, mat(color, rug=0.9), bisel=0.03)
    marco = mat(d.get("carp", "carp_verde"), rug=0.6)
    puerta_madera(p, 1.0, 1.4, 3.0, d.get("carp", "carp_verde"))
    p.caja(0.84, -0.2, 3.0, 2.56, 0.0, 3.8, mat("vidrio", rug=0.1, variacion=0), bisel=0.02)  # banderola
    for xx in (3.4, 5.9):
        abertura(p, xx, 1.3, 1.0, 2.7, marco, mat("vidrio", rug=0.1, variacion=0), rejas=True, persiana=d.get("persiana", 0.0))
    medidores(p, 2.65, 0.6)
    # balaustrada del parapeto
    for i in range(int(ancho / 0.35)):
        xx = 0.4 + i * 0.35
        if xx < ancho - 0.4:
            p.cilindro(xx, -0.1, 6.0, 6.8, 0.07, mat("cornisa", variacion=0), seg=8)
    tanque(p, ancho / 2, 6.0, 5.95)


def lote_kiosco_ochava(p, d):
    """Kiosco en la ochava: dos plantas, vidriera metida con la persiana arriba, cartel pintado, toldo e interior iluminado."""
    ancho = d.get("ancho", 6.0)
    fondo = d.get("fondo", 9.0)
    r = RETIRO_VIDRIERA
    volumen(p, ancho, 7.4, fondo, d.get("color", "revoque_amarillo"), parapeto=0.6, hueco=(0.5, ancho - 0.5, 3.5))
    marco = mat("carp_azul", rug=0.6)
    abertura(p, 0.5, ancho - 1.0, 0.25, 2.85, marco, mat_vidrio_claro(), persiana=0.0, alfeizar=False, sombra=False, moldura=False, dy=r)
    p.caja(0.5, r - 0.06, 0.0, ancho - 0.5, r, 0.25, mat("zocalo", variacion=0.03))
    p.caja(0.48, -0.02, 0.0, ancho - 0.48, r, 0.04, mat("cornisa", variacion=0.03), bisel=0.015)
    p.caja(ancho / 2 - 0.06, r - 0.1, 0.25, ancho / 2 + 0.06, r - 0.015, 3.1, marco)
    p.caja(0.45, r - 0.25, 3.1, ancho - 0.45, r + 0.3, 3.5, mat_persiana())
    toldo(p, 0.3, ancho - 0.3, 3.75, sale=1.4, caida=0.85, color="toldo_rojo")
    extras = [cartel(p, 0.3, ancho - 0.3, 4.0, 5.1, "cartel_rojo", "letra_blanca", d.get("cartel", "KIOSCO LA OCHAVA"))]
    for xx in (0.9, ancho - 2.1):
        abertura(p, xx, 1.2, 5.5, 1.4, marco, mat("vidrio", rug=0.1, variacion=0), persiana=0.35)
    # interior chico y cargado (el local se ve desde la vereda): piso damero, exhibidor de golosinas
    # pegado a la vidriera, mostrador, heladera de bebidas iluminada, estantes y afiches
    sala = 4.2  # profundidad útil
    p.caja(0.5, sala, 0, ancho - 0.5, sala + 0.3, 3.5, mat("revoque_durazno", rug=0.9, variacion=0.03), bisel=0)
    p.caja(0.5, r, 0.0, ancho - 0.5, sala, 0.012, mat_damero(), bisel=0)
    colores = ["cartel_rojo", "cartel_amarillo", "cartel_azul", "cartel_verde", "toldo_naranja", "letra_blanca", "revoque_rosa"]
    for paso in range(3):  # exhibidor escalonado de golosinas
        y0, z0 = 0.55 + paso * 0.28, 0.55 + paso * 0.28
        p.caja(0.7, y0, 0, 2.6, y0 + 0.3, z0, mat("carp_blanca", variacion=0.02), bisel=0.02)
        x = 0.75
        while x < 2.5:
            w = random.uniform(0.09, 0.18)
            p.caja(x, y0 + 0.03, z0, x + w, y0 + 0.27, z0 + random.uniform(0.08, 0.16), mat(random.choice(colores), rug=0.4, variacion=0), bisel=0.008)
            x += w + 0.02
    p.caja(2.9, 1.7, 0, ancho - 0.7, 2.2, 1.05, mat("carp_blanca", variacion=0.02), bisel=0.03)  # mostrador
    for x in (3.0, 3.6, 4.2):
        p.caja(x, 1.8, 1.05, x + 0.45, 2.1, 1.25, mat(random.choice(colores), rug=0.4, variacion=0), bisel=0.01)
    # heladera de bebidas con puerta iluminada
    p.caja(ancho - 1.6, sala - 0.9, 0, ancho - 0.6, sala - 0.05, 2.1, mat("cartel_rojo", rug=0.4, variacion=0.02), bisel=0.05)
    p.caja(ancho - 1.52, sala - 0.95, 0.15, ancho - 0.68, sala - 0.9, 1.95, mat("vidrio_heladera", rug=0.2, variacion=0, emision=1.4), bisel=0)
    for fila in range(4):
        for k in range(6):
            bx = ancho - 1.48 + k * 0.13
            p.cilindro(bx + 0.05, sala - 0.97, 0.25 + fila * 0.43, 0.55 + fila * 0.43, 0.035, mat(random.choice(["cartel_verde", "cartel_rojo", "toldo_naranja", "cartel_amarillo"]), rug=0.3, variacion=0), seg=6)
    # estantes del fondo
    for k in range(4):
        zz = 0.3 + k * 0.6
        p.caja(0.7, sala - 0.45, zz, ancho - 1.8, sala - 0.05, zz + 0.04, mat("carp_blanca", variacion=0), bisel=0)
        x = 0.8
        while x < ancho - 1.9:
            w = random.uniform(0.08, 0.2)
            p.caja(x, sala - 0.4, zz + 0.04, x + w, sala - 0.1, zz + random.uniform(0.15, 0.4), mat(random.choice(colores), rug=0.5, variacion=0), bisel=0.008)
            x += w + 0.025
    for x0, c in ((0.9, "cartel_azul"), (2.2, "toldo_naranja")):  # afiches
        p.caja(x0, sala - 0.02, 2.55, x0 + 0.9, sala, 3.25, mat(c, rug=0.6, variacion=0.05), bisel=0)
    p.caja(0.8, 1.8, 3.42, ancho - 0.8, 2.0, 3.46, mat("letra_blanca", rug=0.5, variacion=0, emision=1.2), bisel=0)
    extras.append(("luz", ancho / 2, 2.0, 3.0, 60.0))
    # heladera de helados y banquito en la vereda
    p.caja(ancho - 2.0, -1.0, 0.0, ancho - 0.8, -0.35, 0.9, mat("letra_blanca", rug=0.4, variacion=0.02), bisel=0.06)
    p.caja(ancho - 2.0, -1.0, 0.9, ancho - 0.8, -0.35, 0.95, mat("cartel_azul", rug=0.3, variacion=0), bisel=0.02)
    p.caja(0.6, -0.75, 0.42, 1.5, -0.4, 0.48, mat("carp_marron", variacion=0.05), bisel=0.02)
    for xx in (0.65, 1.4):
        p.caja(xx, -0.72, 0.0, xx + 0.05, -0.43, 0.42, mat("reja", variacion=0), bisel=0)
    bandera(p, ancho - 0.2, 2.9, "cartel_rojo")
    return extras


def lote_edificio(p, d):
    ancho = d.get("ancho", LOTE)
    pisos = d.get("pisos", 7)
    alto = PB + PISO * pisos
    color = d.get("color", "revoque_crema")
    volumen(p, ancho, alto, 22, color, parapeto=0.0, sucio=1.2, hueco=(0.4, 5.0, 3.4, 4.0))
    # planta baja: local (se ve por dentro) + acceso al edificio
    letras = [interior_local(p, 0.4, 5.0, 3.4, 4.0)]
    vidriera(p, 0.4, 4.6, marco_color="carp_blanca", persiana=0.0, hueca=True)
    if d.get("local"):
        nombre, fondo, letra = d["local"]
        letras.append(cartel(p, 0.25, 5.15, 3.4, 4.35, fondo, letra, nombre))
        if nombre == "FARMACIA":
            bandera(p, 5.35, 2.95, fondo, cruz=True)
        elif d.get("bandera", True):
            bandera(p, 5.35, 2.95, fondo, letra)
    abertura(p, 5.7, 1.5, 0.0, 2.9, mat("metal", rug=0.3, metal=0.9, variacion=0), mat("vidrio", rug=0.08, variacion=0), alfeizar=False)
    p.caja(5.4, -0.6, 3.1, 7.5, 0.0, 3.28, mat("cornisa", variacion=0))  # marquesina del acceso
    marco = mat("carp_blanca", rug=0.5)
    for k in range(pisos):
        z = PB + k * PISO
        balcon(p, 0.4, ancho - 0.4, z + 0.05, sale=0.9)
        abertura(p, 0.9, 2.6, z + 0.05, 2.3, marco, mat("vidrio", rug=0.08, variacion=0), persiana=random.choice([0.0, 0.3, 0.6, 1.0]), alfeizar=False)
        abertura(p, 4.5, 1.4, z + 0.9, 1.45, marco, mat("vidrio", rug=0.08, variacion=0), persiana=random.choice([0.0, 0.5, 1.0]))
        if random.random() < 0.6:
            aire_split(p, 6.6, z + 1.9)
    # tanque de agua arriba
    p.caja(2.0, 8.0, alto, 5.0, 11.0, alto + 2.2, mat("revoque_gris", sucio=0.5), bisel=0.05)
    p.cilindro(3.5, 9.5, alto + 2.2, alto + 3.4, 0.9, mat("tanque", rug=0.5, variacion=0.05), seg=14)
    return letras


def lote_galpon(p, d):
    """Taller o gomería: portón con persiana metálica baja (cajón saliente y guías) y letras pintadas."""
    ancho = d.get("ancho", LOTE)
    color = d.get("color", "revoque_celeste")
    volumen(p, ancho, 6.0, 20, color, parapeto=0.5, sucio=1.4)
    p.caja(0.6, -0.02, 0.0, ancho - 0.6, 0.2, 3.6, mat("revoque_gris", variacion=0), bisel=0)
    p.caja(0.7, -0.05, 0.0, ancho - 0.7, 0.05, 3.5, mat_persiana(d.get("persiana", "persiana")), bisel=0.01)
    for xx in (0.62, ancho - 0.7):  # guías laterales
        p.caja(xx, -0.1, 0.0, xx + 0.08, 0.0, 3.5, mat("metal", rug=0.5, metal=0.7, variacion=0), bisel=0.01)
    p.caja(0.5, -0.27, 3.5, ancho - 0.5, 0.05, 3.85, mat_persiana())  # cajón saliente
    letras = [("texto", d.get("cartel", "GOMERÍA"), ancho / 2, -0.03, 4.75, 0.8, d.get("letra", "cartel_azul"))]
    if d.get("cubiertas"):
        for k in range(4):  # cubiertas apiladas en la vereda
            p.cilindro(0.9, -0.7, k * 0.22, k * 0.22 + 0.2, 0.34, mat("goma", rug=0.7, variacion=0.05), seg=14)
    return letras


def lote_casa_50(p, d):
    """Casa de dos plantas de ladrillo visto con garaje y balcón corrido."""
    ancho = d.get("ancho", LOTE)
    volumen(p, ancho, 6.6, 16, "ladrillo", parapeto=0.0)
    p.caja(-0.05, -0.14, 3.0, ancho + 0.05, 0.02, 3.25, mat("cornisa", variacion=0.03))
    p.caja(0.5, -0.02, 0, 3.6, 0.2, 2.6, mat("revoque_gris", variacion=0), bisel=0)
    p.caja(0.55, -0.05, 0, 3.55, 0.05, 2.55, mat_persiana("persiana_azul"), bisel=0.01)
    p.caja(0.45, -0.27, 2.55, 3.65, 0.02, 2.9, mat_persiana("persiana_azul"))  # cajón de la persiana
    puerta_madera(p, 4.6, 1.1, 2.4, "carp_marron")
    marco = mat("carp_marron", rug=0.6)
    abertura(p, 6.3, 1.6, 1.0, 1.5, marco, mat("vidrio", rug=0.1, variacion=0), rejas=True)
    medidores(p, 3.85, 0.7)
    balcon(p, 1.0, ancho - 1.0, 3.3, sale=0.8)
    abertura(p, 1.4, 2.6, 3.3, 2.3, marco, mat("vidrio", rug=0.1, variacion=0), persiana=0.5, alfeizar=False)
    abertura(p, 5.0, 2.2, 3.3, 2.3, marco, mat("vidrio", rug=0.1, variacion=0), persiana=0.9, alfeizar=False)
    p.caja(-0.1, -0.3, 6.5, ancho + 0.1, 0.1, 6.75, mat("cornisa", variacion=0.03))
    tanque(p, ancho - 2.0, 5.0, 6.75)
    return []


def lote_almacen(p, d):
    ancho = d.get("ancho", LOTE)
    volumen(p, ancho, 5.4, 18, d.get("color", "revoque_verdeagua"), parapeto=0.8, hueco=(0.6, 4.8, 3.4, 4.0))
    vidriera(p, 0.6, 4.2, marco_color="carp_verde", persiana=0.25, hueca=True)
    puerta_madera(p, 5.6, 1.3, 2.9, "carp_verde")
    toldo(p, 0.4, 5.0, 3.45, sale=1.6, caida=0.7, color="toldo_verde")
    letras = [cartel(p, 0.3, ancho - 0.3, 3.65, 4.8, d.get("fondo", "cartel_amarillo"), d.get("letra", "letra_negra"), d.get("cartel", "ALMACÉN DON TITO")),
              interior_local(p, 0.6, 4.8, 3.4, 4.0)]
    cajones(p, 0.7, 4.7)
    pizarron(p, 5.2, -1.0)
    bandera(p, ancho - 0.25, 2.95, d.get("fondo", "cartel_amarillo"), d.get("letra", "letra_negra"))
    return letras


def lote_bar(p, d):
    ancho = d.get("ancho", LOTE)
    volumen(p, ancho, 7.4, 16, d.get("color", "revoque_rosa"), parapeto=0.7, hueco=(0.5, ancho - 0.5, 3.4, 5.0))
    vidriera(p, 0.5, ancho - 1.0, marco_color="carp_marron", persiana=0.0, hueca=True)
    letras = [cartel(p, 0.6, ancho - 0.6, 3.55, 4.65, "cartel_verde", "letra_blanca", d.get("cartel", "BAR EL MUELLE")),
              interior_local(p, 0.5, ancho - 0.5, 3.4, 5.0, ["carp_marron", "cartel_verde", "letra_blanca", "cartel_amarillo"])]
    marco = mat("carp_marron", rug=0.6)
    for xx in (1.0, ancho - 2.4):
        abertura(p, xx, 1.4, 5.1, 1.6, marco, mat("vidrio", rug=0.1, variacion=0), persiana=0.4)
    pizarron(p, ancho - 0.9, -0.7)
    return letras


TIPOS = {
    "casa_chorizo": lote_casa_chorizo, "kiosco_ochava": lote_kiosco_ochava, "edificio": lote_edificio,
    "galpon": lote_galpon, "casa_50": lote_casa_50, "almacen": lote_almacen, "bar": lote_bar,
}

# La cuadra como datos: (tipo, opciones). Frente norte (mira al sur) y frente sur (mira al norte).
CUADRA_NORTE = [
    ("casa_chorizo", {"color": "revoque_durazno", "carp": "carp_verde"}),
    ("edificio", {"pisos": 8, "color": "revoque_crema", "local": ("FARMACIA", "cartel_verde", "letra_blanca")}),
    ("galpon", {"cartel": "GOMERÍA", "color": "revoque_celeste"}),
    ("casa_50", {}),
    ("almacen", {"cartel": "ALMACÉN DON TITO"}),
    ("casa_chorizo", {"color": "revoque_verdeagua", "carp": "carp_marron", "persiana": 0.6}),
    ("edificio", {"pisos": 5, "color": "revoque_rosa", "local": ("LIBRERÍA", "cartel_azul", "letra_blanca")}),
    ("casa_chorizo", {"color": "revoque_amarillo", "carp": "carp_verde"}),
]
CUADRA_SUR = [
    ("edificio", {"pisos": 10, "color": "revoque_gris", "local": ("PANADERÍA", "cartel_amarillo", "letra_negra")}),
    ("casa_chorizo", {"color": "revoque_celeste", "carp": "carp_blanca"}),
    ("almacen", {"cartel": "VERDULERÍA", "color": "revoque_crema", "fondo": "cartel_verde", "letra": "letra_blanca"}),
    ("casa_50", {}),
    ("galpon", {"cartel": "TALLER", "color": "revoque_durazno", "letra": "cartel_rojo"}),
    ("edificio", {"pisos": 6, "color": "revoque_verdeagua", "local": ("REGALERÍA", "cartel_rojo", "letra_blanca")}),
    ("casa_chorizo", {"color": "revoque_rosa", "carp": "carp_verde"}),
    ("edificio", {"pisos": 7, "color": "revoque_crema", "local": ("ÓPTICA", "cartel_azul", "letra_blanca")}),
]


def colocar(extras, ob, origen, giro):
    ob.rotation_euler = (0, 0, giro)
    ob.location = origen
    for e in extras:
        if e[0] == "texto":
            _, cuerpo, x, y, z, tam, color = e
            v = Vector((x, y, z))
            v.rotate(ob.rotation_euler)
            texto(cuerpo, *(Vector(origen) + v), tam, color, rot_z=giro)
        elif e[0] == "luz":
            _, x, y, z, energia = e
            v = Vector((x, y, z))
            v.rotate(ob.rotation_euler)
            luz = bpy.data.lights.new("LuzLocal", "POINT")
            luz.energy = energia
            luz.color = (1.0, 0.86, 0.66)
            luz.shadow_soft_size = 0.6
            lo = bpy.data.objects.new("LuzLocal", luz)
            lo.location = Vector(origen) + v
            COL.objects.link(lo)


def lote(tipo, opciones, origen, giro, nombre):
    p = Pieza(nombre)
    letras = TIPOS[tipo](p, opciones) or []
    ob = p.cerrar()
    origen = (origen[0], origen[1], origen[2] + CORDON_ALTO)  # el edificio arranca a nivel de vereda
    colocar(letras, ob, origen, giro)
    return ob


# ------------------------------------------------------------------ calle, veredas y equipamiento

def calle():
    p = Pieza("Calle")
    asf = mat("asfalto", rug=0.95, variacion=0.1, escala=0.12)
    largo0, largo1 = -60, 110
    p.caja(largo0, -CALZADA / 2, -0.3, largo1, CALZADA / 2, 0.0, asf, bisel=0)
    p.caja(-CALZADA / 2, -60, -0.3, CALZADA / 2, 60, 0.0, asf, bisel=0)
    # parches de asfalto
    for _ in range(10):
        x, y = random.uniform(-40, 100), random.uniform(-3.5, 3.5)
        p.caja(x, y, 0.0, x + random.uniform(1, 3), y + random.uniform(0.6, 1.4), 0.006, mat("asfalto_parche", rug=0.95, variacion=0.05), bisel=0)
    # sendas peatonales en línea con las veredas de la transversal
    a, b = CALZADA / 2, CALZADA / 2 + VEREDA
    n = int((CALZADA - 0.8) / 0.95) + 1
    for i in range(n):
        yy = -a + 0.45 + i * 0.95
        p.caja(a + 0.6, yy, 0.0, b - 0.6, yy + 0.5, 0.008, mat("senda", rug=0.8), bisel=0)
        p.caja(-b + 0.6, yy, 0.0, -a - 0.6, yy + 0.5, 0.008, mat("senda", rug=0.8), bisel=0)
        xx = -a + 0.45 + i * 0.95
        p.caja(xx, a + 0.6, 0.0, xx + 0.5, b - 0.6, 0.008, mat("senda", rug=0.8), bisel=0)
    # línea de detención antes de la senda
    p.caja(b - 0.3, -a, 0.0, b - 0.1, 0.0, 0.008, mat("senda", rug=0.8), bisel=0)
    p.cerrar()

    # veredas con cordón alto de granito (en las cuatro manzanas)
    v = Pieza("Veredas")
    bal = mat_baldosa()
    cord = mat("cordon", rug=0.7, variacion=0.04)
    a = CALZADA / 2
    b = a + VEREDA
    for sx in (1, -1):
        for sy in (1, -1):
            x0, x1 = sorted((sx * a, sx * (110 if sx > 0 else 60)))
            y0, y1 = sorted((sy * a, sy * 60))
            # vereda sobre la calle principal y sobre la transversal (L de la esquina)
            ya0, ya1 = sorted((sy * a, sy * b))
            v.caja(x0, ya0, 0.0, x1, ya1, CORDON_ALTO, bal, bisel=0)
            xb0, xb1 = sorted((sx * a, sx * b))
            v.caja(xb0, y0, 0.0, xb1, y1, CORDON_ALTO, bal, bisel=0)
            # cordón
            yc = sy * a
            v.caja(x0, yc - 0.12, 0.0, x1, yc + 0.12, CORDON_ALTO + 0.01, cord, bisel=0.03)
            xc = sx * a
            v.caja(xc - 0.12, y0, 0.0, xc + 0.12, y1, CORDON_ALTO + 0.01, cord, bisel=0.03)
            # interior de manzana (relleno bajo los edificios)
            xi0, xi1 = sorted((sx * b, sx * (110 if sx > 0 else 60)))
            yi0, yi1 = sorted((sy * b, sy * 60))
            v.caja(xi0, yi0, 0.0, xi1, yi1, CORDON_ALTO, mat("revoque_gris", variacion=0), bisel=0)
    v.cerrar()


def arbol(x, y, escala=1.0, nombre="Arbol", hacia_calle=0.0):
    """Plátano de vereda: cazuela de 1 x 1 m con borde, tronco claro de 3 m con dos ramas y copa de
    racimos (no una esfera) de 9-11 m de alto que se inclina hacia la calle y casi toca la de enfrente."""
    p = Pieza(nombre)
    p.caja(x - 0.6, y - 0.6, CORDON_ALTO - 0.02, x + 0.6, y + 0.6, CORDON_ALTO + 0.05, mat("cordon", variacion=0.03), bisel=0.02)
    p.caja(x - 0.5, y - 0.5, CORDON_ALTO - 0.01, x + 0.5, y + 0.5, CORDON_ALTO + 0.03, mat("tierra", variacion=0.1), bisel=0)
    h = 3.0 * escala
    tronco = mat("tronco", variacion=0.2, escala=3)
    p.cilindro(x, y, 0, h, 0.17 * escala, tronco, seg=10)
    ob = p.cerrar(suave=40)
    # ramas: dos cilindros inclinados que salen del tronco
    for k, ang in enumerate((0.6, 2.6)):
        bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.1 * escala, depth=2.6 * escala, location=(0, 0, 0))
        rama = bpy.context.active_object
        for c in rama.users_collection:
            c.objects.unlink(rama)
        COL.objects.link(rama)
        d = Vector((math.cos(ang) * 0.6, math.sin(ang) * 0.6 + hacia_calle * 0.4, 1.0)).normalized()
        rama.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
        rama.location = Vector((x, y, h - 0.2)) + d * 1.2 * escala
        rama.data.materials.append(tronco)
        OBJETOS.append(rama)
    hojas = [mat("hoja_a", rug=0.85, variacion=0.12, escala=1.5), mat("hoja_b", rug=0.85, variacion=0.12, escala=1.5)]
    bm = bmesh.new()
    cy0 = y + hacia_calle * 1.0
    cz0 = h + 3.6 * escala
    for k in range(16):
        r = random.uniform(1.0, 1.6) * escala
        u, v = random.uniform(0, 2 * math.pi), random.uniform(-0.6, 1.0)
        rad = random.uniform(0.3, 1.0)
        cx = x + math.cos(u) * 2.9 * rad * escala
        cy = cy0 + math.sin(u) * 2.9 * rad * escala
        cz = cz0 + v * 1.7 * escala
        res = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r)
        for vv in res["verts"]:
            vv.co = Vector((vv.co.x + cx, vv.co.y + cy, vv.co.z * 0.85 + cz))
        for fc in {fc for vv in res["verts"] for fc in vv.link_faces}:
            fc.material_index = k % 2
    malla = bpy.data.meshes.new("Copa")
    bm.to_mesh(malla)
    bm.free()
    copa = bpy.data.objects.new("Copa", malla)
    COL.objects.link(copa)
    for m in hojas:
        malla.materials.append(m)
    tex = bpy.data.textures.new("RuidoCopa", "CLOUDS")
    tex.noise_scale = 0.5
    mod = copa.modifiers.new("Bulto", "DISPLACE")
    mod.texture = tex
    mod.strength = 0.5
    malla.shade_smooth()
    OBJETOS.append(copa)
    return ob


def poste_luz(x, y, giro, nombre="Poste"):
    p = Pieza(nombre)
    m = mat("poste", rug=0.5, metal=0.6, variacion=0.03)
    p.cilindro(x, y, CORDON_ALTO, 8.5, 0.11, m)
    p.cilindro(x, y, CORDON_ALTO, CORDON_ALTO + 1.0, 0.15, m)  # base más gruesa
    d = Vector((math.cos(giro), math.sin(giro), 0))
    for k in range(12):
        q = Vector((x, y, 8.5)) + d * (k * 0.15)
        p.caja(q.x - 0.06, q.y - 0.06, q.z - 0.05 + k * 0.01, q.x + 0.06, q.y + 0.06, q.z + 0.05 + k * 0.01, m, bisel=0)
    f = Vector((x, y, 8.45)) + d * 1.8
    p.caja(f.x - 0.35, f.y - 0.18, f.z - 0.1, f.x + 0.35, f.y + 0.18, f.z + 0.1, mat("carp_blanca", variacion=0), bisel=0.05)
    return p.cerrar()


def canasto(x, y):
    """Canasto de basura en alto, típico de la vereda: cesto redondo de varillas sobre un caño."""
    p = Pieza("Canasto")
    m = mat("canasto", rug=0.5, metal=0.7, variacion=0)
    p.cilindro(x, y, CORDON_ALTO, 1.05, 0.035, m, seg=8)
    p.cilindro(x, y, 1.05, 1.08, 0.3, m, seg=16)
    for k in range(14):
        a = k / 14 * 2 * math.pi
        p.cilindro(x + math.cos(a) * 0.3, y + math.sin(a) * 0.3, 1.08, 1.5, 0.012, m, seg=4)
    bm = p.bm
    for zz in (1.28, 1.5):
        res = bmesh.ops.create_cone(bm, cap_ends=False, segments=16, radius1=0.31, radius2=0.31, depth=0.03)
        for v in res["verts"]:
            v.co += Vector((x, y, zz))
        for f in {f for v in res["verts"] for f in v.link_faces}:
            f.material_index = p.m(m)
    if random.random() < 0.7:
        p.caja(x - 0.18, y - 0.16, 1.09, x + 0.18, y + 0.16, 1.42, mat("goma", rug=0.4, variacion=0.1), bisel=0.1)
    return p.cerrar()


def contenedor(x, y, giro=0.0):
    p = Pieza("Contenedor")
    p.caja(-0.9, -0.6, 0.15, 0.9, 0.6, 1.3, mat("contenedor", rug=0.6, variacion=0.06, sucio=0.5), bisel=0.06)
    p.caja(-0.95, -0.65, 1.3, 0.95, 0.65, 1.38, mat("contenedor", rug=0.5), bisel=0.03)
    for xx in (-0.7, 0.7):
        for yy in (-0.45, 0.45):
            p.cilindro(xx, yy, 0, 0.15, 0.08, mat("goma", variacion=0), seg=8)
    ob = p.cerrar()
    ob.location = (x, y, 0)
    ob.rotation_euler = (0, 0, giro)
    return ob


def colectivo(x, y, giro=math.pi):
    """Colectivo urbano con librea inventada (crema con franja naranja) y línea inventada."""
    p = Pieza("Colectivo")
    L, W, H = 12.0, 2.55, 3.1
    p.caja(-L / 2, -W / 2, 0.35, L / 2, W / 2, H, mat("colectivo", rug=0.35, variacion=0.03, sucio=0.8), bisel=0.12)
    p.caja(-L / 2 + 0.02, -W / 2 - 0.01, 0.35, L / 2 - 0.02, W / 2 + 0.01, 0.95, mat("colectivo_franja", rug=0.35, variacion=0.02), bisel=0.08)
    vid = mat("vidrio", rug=0.05, variacion=0)
    p.caja(-L / 2 + 0.6, -W / 2 - 0.02, 1.35, L / 2 - 1.2, W / 2 + 0.02, 2.55, vid, bisel=0.04)
    p.caja(L / 2 - 0.05, -W / 2 + 0.15, 1.1, L / 2 + 0.02, W / 2 - 0.15, 2.75, vid, bisel=0.04)
    p.caja(L / 2 - 0.02, -0.9, 2.78, L / 2 + 0.03, 0.9, 3.0, mat("goma", variacion=0), bisel=0.02)
    for xx in (-L / 2 + 2.2, L / 2 - 2.4):
        for yy in (-W / 2 + 0.15, W / 2 - 0.15):
            bm = p.bm
            res = bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.5, radius2=0.5, depth=0.3)
            for v in res["verts"]:
                v.co = Vector((v.co.x, v.co.z, v.co.y)) + Vector((xx, yy, 0.5))
            for f in {f for v in res["verts"] for f in v.link_faces}:
                f.material_index = p.m(mat("goma", variacion=0))
    ob = p.cerrar()
    ob.location = (x, y, 0)
    ob.rotation_euler = (0, 0, giro)
    letrero = Vector((L / 2 + 0.05, 0, 2.89))
    letrero.rotate(ob.rotation_euler)
    t = texto("142 CENTRO", *(Vector((x, y, 0)) + letrero), 0.17, "toldo_naranja", rot_z=giro + math.pi / 2, sombra=False)
    return ob


def parada(x, y):
    p = Pieza("Parada")
    m = mat("poste", rug=0.5, metal=0.6, variacion=0)
    for xx in (-1.6, 1.6):
        p.caja(x + xx - 0.05, y - 0.05, CORDON_ALTO, x + xx + 0.05, y + 0.05, 2.6, m, bisel=0)
    p.caja(x - 1.9, y - 0.8, 2.6, x + 1.9, y + 0.6, 2.72, mat("colectivo_franja", rug=0.5, variacion=0), bisel=0.03)
    p.caja(x - 1.6, y + 0.0, 0.6, x + 1.6, y + 0.05, 2.3, mat("vidrio_local", rug=0.05, variacion=0), bisel=0)
    p.caja(x - 1.3, y - 0.3, 0.5, x + 1.3, y + 0.0, 0.58, mat("carp_marron", variacion=0.05), bisel=0.02)
    ob = p.cerrar()
    return ob


def mesa_bar(x, y, sombrilla=None):
    """Mesa de bar en la vereda con cuatro sillas y, si se pide, sombrilla del color dado."""
    p = Pieza("MesaBar")
    metal = mat("metal", rug=0.4, metal=0.8, variacion=0)
    z = CORDON_ALTO
    p.cilindro(x, y, z, z + 0.72, 0.03, metal, seg=8)
    p.cilindro(x, y, z + 0.72, z + 0.75, 0.38, mat("carp_blanca", rug=0.4, variacion=0), seg=16)
    for a in range(4):
        ang = a * math.pi / 2 + 0.3
        sx, sy = x + math.cos(ang) * 0.62, y + math.sin(ang) * 0.62
        p.caja(sx - 0.2, sy - 0.2, z + 0.42, sx + 0.2, sy + 0.2, z + 0.46, mat("carp_marron", variacion=0.05), bisel=0.02)
        bx, by = x + math.cos(ang) * 0.82, y + math.sin(ang) * 0.82
        p.caja(bx - 0.2, by - 0.03, z + 0.46, bx + 0.2, by + 0.03, z + 0.9, mat("carp_marron", variacion=0.05), bisel=0.02) if abs(math.sin(ang)) > 0.7 else             p.caja(bx - 0.03, by - 0.2, z + 0.46, bx + 0.03, by + 0.2, z + 0.9, mat("carp_marron", variacion=0.05), bisel=0.02)
        for dx, dy in ((-0.17, -0.17), (0.17, -0.17), (-0.17, 0.17), (0.17, 0.17)):
            p.cilindro(sx + dx, sy + dy, z, z + 0.42, 0.015, metal, seg=6)
    if sombrilla:
        p.cilindro(x, y, z + 0.75, z + 2.5, 0.025, metal, seg=8)
        ob = p.cerrar()
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=1.4, radius2=0.05, depth=0.55, location=(x, y, z + 2.45))
        tela = bpy.context.active_object
        for c in tela.users_collection:
            c.objects.unlink(tela)
        COL.objects.link(tela)
        tela.data.materials.append(mat(sombrilla, rug=0.8, variacion=0.05))
        OBJETOS.append(tela)
        return ob
    return p.cerrar()


def semaforo(x, y, giro):
    p = Pieza("Semaforo")
    m = mat("reja", rug=0.5, metal=0.6, variacion=0)
    p.cilindro(0, 0, CORDON_ALTO, 3.4, 0.07, m, seg=10)
    p.caja(-0.18, -0.16, 2.4, 0.18, 0.12, 3.4, mat("cartel_amarillo", rug=0.5, variacion=0), bisel=0.04)
    for k, c in enumerate(((220, 60, 50), (240, 190, 60), (60, 200, 110))):
        P[f"luz_{k}"] = c
        zc = 3.22 - k * 0.32
        p.caja(-0.1, -0.2, zc - 0.1, 0.1, -0.16, zc + 0.1, mat(f"luz_{k}", rug=0.3, variacion=0, emision=4.0 if k == 2 else 0.4), bisel=0.03)
    ob = p.cerrar()
    ob.location = (x, y, 0)
    ob.rotation_euler = (0, 0, giro)
    return ob


def moto(x, y, giro):
    """Moto de reparto estacionada con caja atrás."""
    p = Pieza("Moto")
    p.caja(-0.75, -0.12, 0.35, 0.75, 0.12, 0.65, mat("cartel_rojo", rug=0.35, variacion=0.02), bisel=0.06)
    p.caja(-0.95, -0.22, 0.75, -0.4, 0.22, 1.15, mat("toldo_naranja", rug=0.4, variacion=0.02), bisel=0.05)
    p.caja(0.55, -0.32, 0.95, 0.6, 0.32, 0.98, mat("reja", variacion=0), bisel=0)
    for xx in (-0.62, 0.62):
        bm = p.bm
        res = bmesh.ops.create_cone(bm, cap_ends=True, segments=14, radius1=0.3, radius2=0.3, depth=0.1)
        for v in res["verts"]:
            v.co = Vector((v.co.x, v.co.z, v.co.y)) + Vector((xx, 0, 0.3))
        for f in {f for v in res["verts"] for f in v.link_faces}:
            f.material_index = p.m(mat("goma", variacion=0))
    ob = p.cerrar()
    ob.location = (x, y, 0)
    ob.rotation_euler = (0, 0, giro)
    return ob


def macetero(x, y):
    p = Pieza("Macetero")
    p.caja(x - 0.35, y - 0.35, CORDON_ALTO, x + 0.35, y + 0.35, CORDON_ALTO + 0.55, mat("terracota", rug=0.8, variacion=0.08), bisel=0.04)
    ob = p.cerrar()
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.45, location=(x, y, CORDON_ALTO + 0.85))
    planta = bpy.context.active_object
    for c in planta.users_collection:
        c.objects.unlink(planta)
    COL.objects.link(planta)
    planta.data.materials.append(mat("hoja_a", rug=0.85, variacion=0.15, escala=4))
    OBJETOS.append(planta)
    return ob


def puesto_diarios(x, y, giro):
    """Puesto de diarios y revistas: caja verde con alero y revistas de colores."""
    p = Pieza("PuestoDiarios")
    p.caja(-1.2, -0.8, CORDON_ALTO, 1.2, 0.8, 2.3, mat("carp_verde", rug=0.5, variacion=0.04, sucio=0.6), bisel=0.05)
    p.caja(-1.4, -1.3, 2.3, 1.4, 1.0, 2.42, mat("carp_verde", rug=0.5, variacion=0.02), bisel=0.04)
    for k in range(14):
        cx = -1.05 + (k % 7) * 0.3
        cz = 0.9 + (k // 7) * 0.45
        p.caja(cx, -0.84, cz, cx + 0.24, -0.81, cz + 0.34, mat(random.choice(["cartel_rojo", "cartel_amarillo", "cartel_azul", "letra_blanca", "toldo_naranja"]), rug=0.5, variacion=0), bisel=0)
    ob = p.cerrar()
    ob.location = (x, y, 0)
    ob.rotation_euler = (0, 0, giro)
    return ob


def nomenclador(x, y, giro, nombre):
    p = Pieza("Nomenclador")
    p.cilindro(0, 0, CORDON_ALTO, 2.9, 0.035, mat("reja", variacion=0), seg=8)
    p.caja(-0.55, -0.03, 2.55, 0.55, 0.03, 2.85, mat("carp_azul", rug=0.4, variacion=0), bisel=0.02)
    ob = p.cerrar()
    ob.location = (x, y, 0)
    ob.rotation_euler = (0, 0, giro)
    v = Vector((0, -0.05, 2.7))
    v.rotate(ob.rotation_euler)
    texto(nombre, *(Vector((x, y, 0)) + v), 0.16, "letra_blanca", rot_z=giro, sombra=False)
    return ob


def cables(puntos, altura=7.0):
    curva = bpy.data.curves.new("Cable", "CURVE")
    curva.dimensions = "3D"
    curva.bevel_depth = 0.012
    for (x0, y0), (x1, y1) in zip(puntos, puntos[1:]):
        sp = curva.splines.new("POLY")
        n = 12
        sp.points.add(n)
        for i in range(n + 1):
            t = i / n
            caida = 0.6 * 4 * t * (1 - t)
            sp.points[i].co = (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, altura - caida, 1)
    curva.materials.append(mat("goma", variacion=0))
    ob = bpy.data.objects.new("Cables", curva)
    COL.objects.link(ob)


def bolardo(x, y):
    p = Pieza("Bolardo")
    p.cilindro(x, y, CORDON_ALTO, CORDON_ALTO + 0.9, 0.11, mat("bolardo", rug=0.5, metal=0.4, variacion=0), seg=12)
    p.cilindro(x, y, CORDON_ALTO + 0.62, CORDON_ALTO + 0.72, 0.115, mat("letra_blanca", rug=0.5, variacion=0), seg=12)
    return p.cerrar(suave=40)


def tapa(x, y):
    """Tapa de servicio en la vereda."""
    p = Pieza("Tapa")
    p.caja(x - 0.3, y - 0.3, CORDON_ALTO, x + 0.3, y + 0.3, CORDON_ALTO + 0.012, mat("metal", rug=0.6, metal=0.7, variacion=0.05), bisel=0)
    return p.cerrar()


def bici(x, y, giro):
    """Bici atada: dos ruedas finas, cuadro y manubrio."""
    p = Pieza("Bici")
    metal = mat(random.choice(["cartel_azul", "cartel_rojo", "carp_verde", "letra_negra"]), rug=0.4, metal=0.5, variacion=0)
    goma = mat("goma", variacion=0)
    bm = p.bm
    for xx in (-0.52, 0.52):
        res = bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=0.34, radius2=0.34, depth=0.04)
        for v in res["verts"]:
            v.co = Vector((v.co.x, v.co.z, v.co.y)) + Vector((xx, 0, 0.34))
        for fc in {fc for v in res["verts"] for fc in v.link_faces}:
            fc.material_index = p.m(goma)
    p.caja(-0.5, -0.025, 0.36, 0.25, 0.025, 0.42, metal, bisel=0)
    p.caja(-0.15, -0.025, 0.4, 0.45, 0.025, 0.46, metal, bisel=0)
    p.caja(0.2, -0.025, 0.42, 0.26, 0.025, 0.85, metal, bisel=0)
    p.caja(-0.2, -0.025, 0.42, -0.14, 0.025, 0.8, metal, bisel=0)
    p.caja(-0.3, -0.1, 0.8, -0.05, 0.1, 0.85, goma, bisel=0.02)
    p.caja(0.22, -0.28, 0.85, 0.27, 0.28, 0.89, metal, bisel=0)
    ob = p.cerrar()
    ob.location = (x, y, CORDON_ALTO)
    ob.rotation_euler = (0, 0, giro)
    return ob


def senal_pare(x, y, giro):
    p = Pieza("Pare")
    p.cilindro(0, 0, CORDON_ALTO, 2.4, 0.035, mat("reja", variacion=0), seg=8)
    bm = p.bm
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.38, radius2=0.38, depth=0.03)
    c, sn = math.cos(math.pi / 8), math.sin(math.pi / 8)  # lado plano arriba
    for v in res["verts"]:
        x, y, z = v.co.x * c - v.co.y * sn, v.co.x * sn + v.co.y * c, v.co.z
        v.co = Vector((x, z, y)) + Vector((0, -0.05, 2.25))
    for fc in {fc for v in res["verts"] for fc in v.link_faces}:
        fc.material_index = p.m(mat("senal_roja", rug=0.5, variacion=0))
    ob = p.cerrar()
    ob.location = (x, y, 0)
    ob.rotation_euler = (0, 0, giro)
    v = Vector((0, -0.08, 2.25))
    v.rotate(ob.rotation_euler)
    texto("PARE", *(Vector((x, y, 0)) + v), 0.2, "letra_blanca", rot_z=giro, sombra=False)
    return ob


def cordon_pintado(x0, x1, y):
    p = Pieza("CordonAmarillo")
    p.caja(x0, y - 0.13, CORDON_ALTO, x1, y + 0.13, CORDON_ALTO + 0.02, mat("cartel_amarillo", rug=0.7, variacion=0.05), bisel=0)
    p.caja(x0, y - 0.135, 0.0, x1, y - 0.12, CORDON_ALTO + 0.02, mat("cartel_amarillo", rug=0.7, variacion=0.05), bisel=0)
    return p.cerrar()


def tenir(nuevos, tono, sat=1.0, val=1.0):
    """Variante de color de la carrocería (mismo auto, otro color) corriendo el tono de su textura."""
    for o in nuevos:
        if o.type != "MESH":
            continue
        for slot in o.material_slots:
            m = slot.material
            if not m or not m.name.startswith("Auto_Carroceria"):
                continue
            m = m.copy()
            slot.material = m
            nt = m.node_tree
            img = next((n for n in nt.nodes if n.type == "TEX_IMAGE" and n.image and "Color" in n.image.name), None)
            bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if img is None or bsdf is None:
                continue
            hs = nt.nodes.new("ShaderNodeHueSaturation")
            hs.inputs["Hue"].default_value = tono
            hs.inputs["Saturation"].default_value = sat
            hs.inputs["Value"].default_value = val
            nt.links.new(img.outputs["Color"], hs.inputs["Color"])
            nt.links.new(hs.outputs["Color"], bsdf.inputs["Base Color"])


def aplicar_materiales(ruta_fbx, objetos):
    """Arma los materiales de nuestros FBX desde su JSON (como hace OwnArtImporter en Unity)."""
    import json
    carpeta = os.path.dirname(ruta_fbx)
    base = os.path.splitext(os.path.basename(ruta_fbx))[0]
    with open(os.path.join(carpeta, base + "_Materiales.json"), encoding="utf-8") as f:
        datos = {d["nombre"]: d for d in json.load(f)["materiales"]}
    mats = {m for o in objetos if o.type == "MESH" for m in o.data.materials if m}
    for m in mats:
        d = datos.get(m.name.split(".")[0])
        if not d or m.get("litoral_listo"):
            continue
        m["litoral_listo"] = True
        m.use_nodes = True
        nt = m.node_tree
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None:
            continue
        bsdf.inputs["Base Color"].default_value = (*d.get("color", (1, 1, 1)), 1)
        bsdf.inputs["Roughness"].default_value = 1.0 - d.get("lisura", 0.5)
        bsdf.inputs["Metallic"].default_value = d.get("metal", 0.0)
        if d.get("tex_color"):
            img = nt.nodes.new("ShaderNodeTexImage")
            img.image = bpy.data.images.load(os.path.join(carpeta, d["tex_color"]), check_existing=True)
            nt.links.new(img.outputs["Color"], bsdf.inputs["Base Color"])
            if d.get("recorte"):
                nt.links.new(img.outputs["Alpha"], bsdf.inputs["Alpha"])
        if d.get("tex_normal"):
            img = nt.nodes.new("ShaderNodeTexImage")
            img.image = bpy.data.images.load(os.path.join(carpeta, d["tex_normal"]), check_existing=True)
            img.image.colorspace_settings.name = "Non-Color"
            nm = nt.nodes.new("ShaderNodeNormalMap")
            nt.links.new(img.outputs["Color"], nm.inputs["Color"])
            nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
        if d.get("alfa", 1.0) < 1.0:
            bsdf.inputs["Alpha"].default_value = d["alfa"]


def importar(ruta, nombre):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=ruta)
    nuevos = [o for o in bpy.data.objects if o not in antes]
    raiz = bpy.data.objects.new(nombre, None)
    COL.objects.link(raiz)
    for o in nuevos:
        if o.parent is None:
            o.parent = raiz
    aplicar_materiales(ruta, nuevos)
    return raiz, nuevos


def bajar_brazos(nuevos, angulo=34):
    """El FBX viene en pose A: baja los brazos al costado del cuerpo."""
    arm = next((o for o in nuevos if o.type == "ARMATURE"), None)
    if not arm:
        return
    for lado, s in (("l", -1), ("r", 1)):
        hueso = arm.pose.bones.get(f"upperarm_{lado}")
        if hueso:
            hueso.rotation_mode = "XYZ"
            hueso.rotation_euler = (0, 0, math.radians(angulo) * s)
        codo = arm.pose.bones.get(f"lowerarm_{lado}")
        if codo:
            codo.rotation_mode = "XYZ"
            codo.rotation_euler = (math.radians(-12), 0, 0)


def piel_opaca(nuevos):
    """El FBX trae la piel con transparencia (con la cámara cerca se ve granulada): la deja opaca."""
    for o in nuevos:
        if o.type != "MESH":
            continue
        for m in o.data.materials:
            if not m or not m.use_nodes:
                continue
            for n in m.node_tree.nodes:
                if n.type == "BSDF_PRINCIPLED":
                    entrada = n.inputs["Alpha"]
                    for enlace in list(entrada.links):
                        m.node_tree.links.remove(enlace)
                    entrada.default_value = 1.0
            for attr, val in (("surface_render_method", "DITHERED"), ("blend_method", "OPAQUE")):
                if hasattr(m, attr):
                    try:
                        setattr(m, attr, val)
                    except Exception:
                        pass


def persona(x, y, giro, nombre):
    raiz, nuevos = importar(PERSONAJE, nombre)
    bajar_brazos(nuevos)
    piel_opaca(nuevos)
    raiz.location = (x, y, CORDON_ALTO)
    raiz.rotation_euler = (0, 0, giro)
    return raiz


def auto(x, y, giro, nombre, color=None):
    raiz, nuevos = importar(AUTO, nombre)
    if color:
        tenir(nuevos, *color)
    raiz.location = (x, y, 0)
    raiz.rotation_euler = (0, 0, giro)
    return raiz


# ------------------------------------------------------------------ armado

def armar_cuadra():
    global COL
    COL = comun.coleccion("Cuadra")
    calle()
    b = CALZADA / 2 + VEREDA
    # esquina NE: kiosco en la ochava (frente en diagonal) y la cuadra norte hacia el este
    och = 4.4
    fondo_k = 9.0
    k = lote("kiosco_ochava", {"ancho": och * math.sqrt(2), "fondo": fondo_k}, (b, b + och, 0), -math.pi / 4, "Lote_Ochava")
    # relleno detrás de la ochava
    p = Pieza("Esquina_Relleno")
    L = LOTE + 4.0
    d = fondo_k / math.sqrt(2)
    p.prisma([(b, b + och), (b, b + L), (b + L, b + L), (b + L, b), (b + och, b), (b + och + d, b + d), (b + d, b + och + d)],
             0, 7.4 + CORDON_ALTO, mat("revoque_amarillo", rug=0.9, sucio=0.9))
    p.caja(b - 0.08, b + och, 0, b + 0.02, b + LOTE + 4.0, 0.45, mat("zocalo", variacion=0.05), bisel=0.02)
    p.cerrar()
    texto("HELADOS · GASEOSAS · CARGAS", b - 0.05, b + och + 4.3, 5.4, 0.62, "cartel_rojo", rot_z=-math.pi / 2)
    x = b + och
    for i, (tipo, d) in enumerate(CUADRA_NORTE):
        lote(tipo, d, (x, b, 0), 0.0, f"Lote_N{i}")
        x += d.get("ancho", LOTE)
    # frente sur (mira al norte): origen en el extremo este del lote, girado 180°
    x = b + 2.0
    for i, (tipo, d) in enumerate(CUADRA_SUR):
        w = d.get("ancho", LOTE)
        lote(tipo, d, (x + w, -b, 0), math.pi, f"Lote_S{i}")
        x += w
    # manzanas del otro lado de la transversal
    x = -b
    for i, (tipo, d) in enumerate([("bar", {"cartel": "BAR EL MUELLE"}), ("edificio", {"pisos": 9, "color": "revoque_celeste", "local": ("KIOSCO 24 HS", "cartel_rojo", "letra_blanca")}),
                                   ("casa_chorizo", {"color": "revoque_crema"}), ("edificio", {"pisos": 12, "color": "revoque_durazno"})]):
        w = d.get("ancho", LOTE)
        lote(tipo, d, (x - w, b, 0), 0.0, f"Lote_NO{i}")
        x -= w
    x = -b
    for i, (tipo, d) in enumerate([("edificio", {"pisos": 7, "color": "revoque_verdeagua", "local": ("HELADERÍA", "cartel_azul", "letra_blanca")}),
                                   ("casa_50", {}), ("almacen", {"cartel": "FIAMBRERÍA"}), ("edificio", {"pisos": 11, "color": "revoque_gris"})]):
        w = d.get("ancho", LOTE)
        lote(tipo, d, (x, -b, 0), math.pi, f"Lote_SO{i}")
        x -= w
    # frentes sobre la transversal (para que la esquina cierre)
    y = b + LOTE + 4.0
    for i, (tipo, d) in enumerate([("edificio", {"pisos": 6, "color": "revoque_rosa"}), ("casa_chorizo", {"color": "revoque_celeste"}), ("edificio", {"pisos": 9})]):
        w = d.get("ancho", LOTE)
        lote(tipo, d, (b, y + w, 0), -math.pi / 2, f"Lote_T{i}")
        y += w
    y = -b - 2.0
    for i, (tipo, d) in enumerate([("casa_chorizo", {"color": "revoque_amarillo"}), ("edificio", {"pisos": 8, "color": "revoque_crema"}), ("galpon", {"cartel": "LAVADERO"})]):
        w = d.get("ancho", LOTE)
        lote(tipo, d, (b, y, 0), -math.pi / 2, f"Lote_TS{i}")
        y -= w
    y = b + 16.5
    for i, (tipo, d) in enumerate([("edificio", {"pisos": 10, "color": "revoque_amarillo"}), ("casa_50", {}), ("edificio", {"pisos": 5})]):
        w = d.get("ancho", LOTE)
        lote(tipo, d, (-b, y, 0), math.pi / 2, f"Lote_TO{i}")
        y += w

    # equipamiento de vereda (>= 3 objetos cada 10 m en la cuadra comercial). Todo va en la franja de
    # servicio de 1 m junto al cordón, así los 3 m de paso quedan libres: árbol con cazuela por lote,
    # poste de luz cada dos lotes (alternando veredas), canasto en alto cada dos casas, tapas y bicis.
    a = CALZADA / 2
    yv = a + 0.65
    for i in range(16):
        xx = b + 6 + i * LOTE
        arbol(xx, yv, escala=random.uniform(0.95, 1.1), nombre=f"Arbol_N{i}", hacia_calle=-1)
        arbol(xx + 3.0, -yv, escala=random.uniform(0.95, 1.1), nombre=f"Arbol_S{i}", hacia_calle=1)
        if i % 2 == 0:
            poste_luz(xx + 4.3, a + 0.45, -math.pi / 2, f"Poste_N{i}")
            canasto(xx + 6.0, -a - 0.5)
        else:
            poste_luz(xx + 7.3, -a - 0.45, math.pi / 2, f"Poste_S{i}")
            canasto(xx + 2.4, a + 0.5)
        tapa(xx + 1.5, (b - 1.8) if i % 2 else (-b + 1.6))
        if i in (1, 4, 6):
            bici(xx + 0.9, yv + 0.05, 0.08)
    for i in range(4):
        arbol(-b - 6 - i * LOTE, yv, nombre=f"Arbol_NO{i}", hacia_calle=-1)
        arbol(-b - 3 - i * LOTE, -yv, nombre=f"Arbol_SO{i}", hacia_calle=1)
        arbol(-a - 0.65, b + 12 + i * LOTE, nombre=f"Arbol_TO{i}")
        arbol(a + 0.65, b + 15 + i * LOTE, nombre=f"Arbol_TE{i}")
    cables([(b + 4.3 + 6 + i * 2 * LOTE, a + 0.45) for i in range(8)], altura=7.6)
    cables([(b + 8 + i * 9, b - 0.3) for i in range(13)], altura=5.0)
    cables([(b + 30, b - 0.3), (b + 33, -b + 0.3)], altura=6.2)
    cables([(b + 58, b - 0.3), (b + 61, -b + 0.3)], altura=6.6)
    # parada con cordón pintado de amarillo (15 m)
    parada(b + 22.0, -a - 1.2)
    cordon_pintado(b + 14.5, b + 29.5, -a)
    # mesas del bar de la esquina NO
    for i, (mx, my) in enumerate([(-b - 2.0, b - 1.6), (-b - 4.6, b - 1.6), (-b - 7.2, b - 1.6), (-b + 1.6, b + 2.0), (-b + 1.6, b + 4.6)]):
        mesa_bar(mx, my, sombrilla=["toldo_verde", "letra_blanca", "toldo_verde", "letra_blanca", "toldo_verde"][i])
    # esquinas (>= 8 objetos en 10 m): semáforo junto al cordón, nomenclador, pare, bolardos, canasto, tapa
    for sx, sy, g in ((a + 0.45, a + 0.45, math.pi * 0.75), (-a - 0.45, -a - 0.45, -math.pi / 4),
                      (a + 0.45, -a - 0.45, math.pi / 4), (-a - 0.45, a + 0.45, -math.pi * 0.75)):
        semaforo(sx, sy, g)
    nomenclador(b - 0.6, a + 1.6, math.pi, "CALLE DE LOS TILOS 1200")
    nomenclador(-b + 0.6, -a - 1.6, 0.0, "PASAJE DEL RÍO 1100")
    senal_pare(a + 0.45, a + 3.2, math.pi / 2)
    senal_pare(-a - 0.45, -a - 3.2, -math.pi / 2)
    for k in range(4):
        bolardo(a + 1.2 + k * 0.9, a + 0.35)
        bolardo(-a - 1.2 - k * 0.9, -a - 0.35)
    canasto(a + 0.5, a + 4.6)
    tapa(a + 2.2, a + 2.0)
    # motos estacionadas contra el cordón, macetas, puesto de diarios y contenedores cada 40-50 m
    moto(b + 31.0, a - 0.5, 0.15)
    moto(b + 32.2, a - 0.5, -0.1)
    moto(b + 42.0, -a + 0.55, math.pi + 0.2)
    for mx in (b + 46.0, b + 47.2, b + 61.0):
        macetero(mx, b - 0.5)
    puesto_diarios(b + 40.0, -a - 1.6, math.pi)
    contenedor(b + 52.0, -a + 0.75)
    contenedor(b + 9.0, -a + 0.75)
    contenedor(-b - 14.0, a - 0.75)
    return k


def lejanos():
    """Siluetas lejanas para que la ciudad siga: torres, silos y el puente atirantado."""
    p = Pieza("Lejanos")
    m = mat("revoque_gris", rug=0.9, variacion=0.1, escala=0.05)
    for i in range(30):
        x = random.uniform(-260, 260)
        y = random.choice([random.uniform(70, 200), random.uniform(-200, -70)])
        if abs(x) < 70 and abs(y) < 80:
            continue
        w = random.uniform(10, 22)
        p.caja(x, y, 0, x + w, y + random.uniform(10, 20), random.uniform(15, 50), m, bisel=0)
    silo = mat("cornisa", rug=0.85, variacion=0.08, escala=0.05)
    for i in range(6):
        p.cilindro(-230 + i * 9.5, 40, 0, 42, 4.6, silo, seg=20)
    return p.cerrar()


def iluminacion():
    escena = bpy.context.scene
    mundo = bpy.data.worlds.new("Cielo")
    escena.world = mundo
    mundo.use_nodes = True
    wn = mundo.node_tree
    fondo = wn.nodes["Background"]
    coord = wn.nodes.new("ShaderNodeTexCoord")
    sep = wn.nodes.new("ShaderNodeSeparateXYZ")
    rampa = wn.nodes.new("ShaderNodeValToRGB")
    els = rampa.color_ramp.elements
    # cielo propio con suelo cálido: rellena las sombras (sombra clara y no azul; sol/sombra 2,2-3,5)
    els[0].position, els[0].color = 0.45, (*lin((160, 141, 118)), 1)
    els[1].position, els[1].color = 0.85, (*lin((104, 156, 214)), 1)
    els.new(0.51).color = (*lin((210, 200, 182)), 1)
    els.new(0.6).color = (*lin((163, 188, 214)), 1)
    mapa = wn.nodes.new("ShaderNodeMapRange")
    mapa.inputs["From Min"].default_value = -1.0
    wn.links.new(coord.outputs["Generated"], sep.inputs[0])
    wn.links.new(sep.outputs["Z"], mapa.inputs["Value"])
    wn.links.new(mapa.outputs["Result"], rampa.inputs["Fac"])
    wn.links.new(rampa.outputs["Color"], fondo.inputs["Color"])
    fondo.inputs["Strength"].default_value = 1.35
    sol_data = bpy.data.lights.new("Sol", "SUN")
    sol_data.energy = 3.4
    sol_data.angle = math.radians(3.0)
    sol_data.color = lin((255, 227, 196))
    sol = bpy.data.objects.new("Sol", sol_data)
    # sol alto (~55°): sombras cortas, menos cuadro en sombra profunda
    sol.rotation_euler = Vector((-0.4, 0.75, -1.2)).to_track_quat("-Z", "Y").to_euler()
    escena.collection.objects.link(sol)
    escena.render.engine = "BLENDER_EEVEE"
    ee = escena.eevee
    for attr, val in (("use_gtao", True), ("gtao_distance", 1.5), ("use_soft_shadows", True),
                      ("use_shadows", True), ("use_raytracing", True), ("fast_gi_method", "GLOBAL_ILLUMINATION"),
                      ("use_fast_gi", True), ("fast_gi_distance", 3.0), ("taa_render_samples", 16 if RAPIDO else 64),
                      ("use_bloom", True), ("bloom_intensity", 0.02)):
        if hasattr(ee, attr):
            try:
                setattr(ee, attr, val)
            except Exception:
                pass
    escena.view_settings.view_transform = "AgX"
    try:
        escena.view_settings.look = "AgX - Base Contrast"
    except Exception:
        pass
    escena.render.resolution_x, escena.render.resolution_y = 1920, 1080
    escena.render.resolution_percentage = 50 if RAPIDO else 100
    return sol


def camara(nombre, ubic, mira, lente=None, fov_v=None):
    cam = bpy.data.objects.new(nombre, bpy.data.cameras.new(nombre))
    bpy.context.scene.collection.objects.link(cam)
    cam.location = ubic
    d = Vector(mira) - Vector(ubic)
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    if fov_v:
        cam.data.sensor_fit = "VERTICAL"
        cam.data.angle = math.radians(fov_v)
    elif lente:
        cam.data.lens = lente
    cam.data.clip_end = 1500
    return cam


def foto(cam, archivo):
    escena = bpy.context.scene
    escena.camera = cam
    escena.render.filepath = os.path.join(FOTOS, archivo)
    bpy.ops.render.render(write_still=True)
    print(f"LITORAL foto {archivo}")


def main():
    comun.escena_vacia()
    armar_cuadra()
    lejanos()
    b = CALZADA / 2 + VEREDA
    # gente y autos (los nuestros). Calle de mano única hacia el este: se estaciona a la izquierda
    # (vereda norte), 5-7 autos por cuadra en variantes de color; uno pasando y el colectivo en la parada.
    a = CALZADA / 2
    jx, jy = 28.0, a + VEREDA / 2 + 0.3
    jugador = persona(jx, jy, -math.pi / 2, "Jugador")  # mira al oeste
    for i, (x, y, g) in enumerate([(21.0, b - 1.0, 0.3), (14.5, b - 2.6, 2.4), (24.0, -b + 1.2, -1.2), (50.0, -b + 2.0, 1.8),
                                   (-12.0, b - 2.0, -0.6), (35.5, -b + 1.0, 0.9), (33.4, -a - 1.4, 1.6), (36.0, b - 0.9, -2.6)]):
        persona(x, y, g, f"Vecino_{i}")
    colores = [(0.92, 1.3, 0.8), (0.5, 0.08, 1.3), (0.5, 0.15, 0.45), (0.07, 0.9, 1.05), (0.5, 1.0, 1.0), (0.25, 0.7, 0.8),
               (0.5, 0.1, 1.0), (0.97, 1.1, 0.6)]
    for i, x in enumerate((15.0, 20.6, 37.0, 42.8, 54.5, 60.0, 72.5)):
        auto(x, a - 1.25, 0.0, f"Auto_E{i}", color=colores[i])
    auto(-21.0, a - 1.25, 0.0, "Auto_O0", color=colores[7])
    auto(-a + 1.25, b + 14.0, math.pi / 2, "Auto_T0", color=colores[1])
    auto(-a + 1.25, b + 20.0, math.pi / 2, "Auto_T1", color=colores[3])
    auto(11.0, -1.3, 0.0, "Auto_Pasando", color=colores[2])
    auto(1.2, b + 26.0, math.pi / 2, "Auto_Pasando_T", color=colores[6])
    colectivo(30.5, -a + 1.45, 0.0)
    iluminacion()
    # Cámaras: la del juego (detrás y al hombro), la esquina a la altura de los ojos y la vista alta.
    # Cámara del juego con los valores medidos: punto a 1,7 m sobre los pies, 0,5 m al hombro derecho,
    # brazo de 2,3 m, inclinada 10° hacia abajo y campo de visión vertical de 58°.
    j = Vector((jx, jy, CORDON_ALTO))
    inclin = math.radians(10.0)
    pivote = j + Vector((0.0, 0.5, 1.7))  # el jugador mira al oeste (-x): su derecha es +y
    frente = Vector((-math.cos(inclin), 0.0, -math.sin(inclin)))
    cam_juego = camara("Cam_Juego", pivote - frente * 2.3, pivote + frente * 10.0, fov_v=58)
    cam_esquina = camara("Cam_Esquina", (-7.0, -2.4, 1.65), (12.0, 11.0, 3.0), lente=24)
    cam_alta = camara("Cam_Alta", (2.0, -44.0, 78.0), (24.0, 10.0, 0.0), lente=28)
    foto(cam_juego, "01-jugando.png")
    foto(cam_esquina, "02-la-esquina.png")
    foto(cam_alta, "03-vista-alta.png")
    if not RAPIDO:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(FOTOS, "maqueta-cuadra.blend"))


main()
