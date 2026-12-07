# Personaje vestido: cuerpo base de MPFB (CC0) con esqueleto para juegos y ropa propia hecha por script.
# La ropa se arma a partir de la malla del cuerpo (así hereda el pesado de huesos y se mueve con él):
# se toma la zona que cubre cada prenda, se infla, se suaviza y se le da espesor en el borde.
# Uso: blender -b --python personaje.py -- <carpeta_fotos> [--sin-horneado]
import math
import os
import sys
from importlib import import_module

sys.path.insert(0, os.path.dirname(__file__))

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import comun  # noqa: E402

MPFB = "bl_ext.blender_org.mpfb"

# Varón adulto, de unos 28 años, contextura normal tirando a robusta
FENOTIPO = {"gender": 1.0, "age": 0.62, "muscle": 0.58, "weight": 0.56, "height": 0.52, "proportions": 0.6,
            "race": {"caucasian": 0.55, "african": 0.15, "asian": 0.30}}
PARTES = {
    "eyes": "low-poly/low-poly.mhclo",
    "eyebrows": "eyebrow001/eyebrow001.mhclo",
    "eyelashes": "eyelashes01/eyelashes01.mhclo",
    "hair": "short02/short02.mhclo",
    "proxy": "male_generic/male_generic.proxy",
    "skin_mhmat": "young_caucasian_male/young_caucasian_male.mhmat",
}

# Colores de la ropa (lineales)
REMERA = (0.055, 0.075, 0.075)      # verde petróleo gastado
JEAN = (0.028, 0.042, 0.075)
ZAPATILLA = (0.62, 0.61, 0.58)
SUELA = (0.36, 0.34, 0.30)
CORDONES = (0.42, 0.41, 0.39)
PASAMONTANAS = (0.014, 0.014, 0.016)   # tejido negro (se pone y se saca en el juego)


def mpfb():
    try:
        return import_module(MPFB + ".services.humanservice").HumanService
    except ImportError:
        bpy.ops.preferences.addon_enable(module=MPFB)
        return import_module(MPFB + ".services.humanservice").HumanService


def cuerpo():
    hs = mpfb()
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    info = hs._create_default_human_info_dict()
    info["phenotype"].update(FENOTIPO)
    info.update(PARTES)
    info.update({"rig": "game_engine", "skin_material_type": "GAMEENGINE", "name": "Personaje"})
    ajustes = hs.get_default_deserialization_settings()
    ajustes.update({"subdiv_levels": 0, "detailed_helpers": False, "load_clothes": False, "feet_on_ground": False})
    base = hs.deserialize_from_dict(info, ajustes)
    bpy.context.view_layer.update()
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    proxy = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("male_generic"))
    return base, rig, proxy


# ---------------------------------------------------------------- zonas del cuerpo

class Esqueleto:
    def __init__(self, rig):
        self.m = rig.matrix_world
        self.b = rig.data.bones

    def cabeza(self, hueso):
        return self.m @ self.b[hueso].head_local

    def cola(self, hueso):
        return self.m @ self.b[hueso].tail_local

    def avance(self, hueso, p):
        """0 en la cabeza del hueso, 1 en la cola."""
        a, b = self.cabeza(hueso), self.cola(hueso)
        d = b - a
        return (p - a).dot(d) / d.length_squared


def hueso_dominante(ob, rig):
    nombres = {g.index: g.name for g in ob.vertex_groups}
    huesos = set(rig.data.bones.keys())
    dom = []
    for v in ob.data.vertices:
        mejor, peso = "", 0.0
        for g in v.groups:
            n = nombres[g.group]
            if n in huesos and g.weight > peso:
                mejor, peso = n, g.weight
        dom.append(mejor)
    return dom


def zonas(proxy, rig):
    esq = Esqueleto(rig)
    dom = hueso_dominante(proxy, rig)
    mw = proxy.matrix_world
    cuello = esq.cabeza("neck_01").z + 0.005
    cintura = esq.cabeza("spine_01").z + 0.045
    ruedo_remera = esq.cabeza("pelvis").z + 0.005
    tobillo = esq.cabeza("foot_l").z + 0.035
    piernas = {"pelvis", "spine_01", "thigh_l", "thigh_r", "calf_l", "calf_r"}
    sin_remera = ("lowerarm", "hand", "thumb", "index", "middle", "ring", "pinky", "head", "upperarm")
    eje_cuello = esq.cabeza("neck_01")
    remera, pantalon, calzado = set(), set(), set()
    for i, v in enumerate(proxy.data.vertices):
        p = mw @ v.co
        h = dom[i]
        # Escote redondo: más bajo adelante (-Y es el frente)
        r = math.hypot(p.x - eje_cuello.x, p.y - eje_cuello.y)
        frente = max(0.0, (eje_cuello.y - p.y) / 0.12)
        escote = r < 0.078 and p.z > cuello - 0.005 - 0.03 * frente
        if h and not h.startswith(sin_remera) and ruedo_remera < p.z < cuello + 0.03 and not escote:
            remera.add(i)
        elif h.startswith("upperarm") and esq.avance(h, p) < 0.42:
            remera.add(i)
        if h in piernas and tobillo - 0.012 < p.z < cintura:
            pantalon.add(i)
        if h.startswith(("foot", "ball")) or (h.startswith("calf") and p.z < tobillo + 0.02):
            calzado.add(i)
    return {"remera": remera, "pantalon": pantalon, "calzado": calzado,
            "pasamontanas": zona_pasamontanas(proxy, dom, cuello)}, esq


OJOS = {}


def zona_pasamontanas(proxy, dom, cuello):
    """Cabeza y cuello enteros menos una ranura para los ojos (adelante es -Y)."""
    ojos = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("low-poly"))
    pts = [ojos.matrix_world @ v.co for v in ojos.data.vertices]
    ojo_z = sum(p.z for p in pts) / len(pts)
    ojo_x = sum(p.x for p in pts) / len(pts)
    ojo_y = min(p.y for p in pts)
    medio_ancho = max(abs(p.x - ojo_x) for p in pts)
    OJOS.update(x=ojo_x, y=ojo_y, z=ojo_z)
    centro = Vector((ojo_x, ojo_y + 0.09, ojo_z - 0.02))
    mw = proxy.matrix_world
    zona = set()
    for i, v in enumerate(proxy.data.vertices):
        p = mw @ v.co
        h = dom[i]
        if not h or not h.startswith(("head", "neck")) or p.z < cuello - 0.04:
            continue
        ranura = (p.y < ojo_y + 0.012 and abs(p.z - ojo_z) < 0.019
                  and abs(p.x - ojo_x) < medio_ancho + 0.012)
        # Interior de la boca: normales que miran hacia adentro de la cabeza
        n = (mw.to_3x3() @ v.normal).normalized()
        hacia_afuera = (p - centro).normalized()
        boca = p.z < ojo_z - 0.02 and p.y < ojo_y + 0.05 and n.dot(hacia_afuera) < 0.1
        if not ranura and not boca:
            zona.add(i)
    return zona


# ---------------------------------------------------------------- prendas

def prenda(proxy, nombre, indices, holgura, material, espesor=0.005, suavizado=4, alisar=None, tapar=None):
    """Copia la zona del cuerpo, la infla según `holgura(p)` y le da borde con espesor."""
    ob = proxy.copy()
    ob.data = proxy.data.copy()
    ob.name = ob.data.name = nombre
    for c in proxy.users_collection:
        c.objects.link(ob)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    sobran = [v for v in bm.verts if v.index not in indices]
    bmesh.ops.delete(bm, geom=sobran, context="VERTS")
    _sacar_islas(bm, 40)
    if tapar:
        _tapar_agujeros(bm, proxy.matrix_world, tapar)
    _suavizar_bordes(bm, 12)
    bm.normal_update()
    mw = proxy.matrix_world
    for v in bm.verts:
        v.co += v.normal * holgura(mw @ v.co)
    interiores = [v for v in bm.verts if not v.is_boundary]
    for _ in range(suavizado):
        bmesh.ops.smooth_vert(bm, verts=interiores, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    if alisar:
        # Zona que la tela no copia (tela estirada): se alisa más; `alisar` = (condición sobre el punto, vueltas)
        cond, vueltas = alisar
        zona = [v for v in interiores if cond(mw @ v.co)]
        for _ in range(vueltas):
            bmesh.ops.smooth_vert(bm, verts=zona, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.normal_update()
    for v in interiores:
        v.co += v.normal * 0.002
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.materials.clear()
    for m in material if isinstance(material, list) else [material]:
        ob.data.materials.append(m)
    for p in ob.data.polygons:
        p.use_smooth = True
    sol = ob.modifiers.new("Espesor", "SOLIDIFY")
    sol.thickness = espesor
    sol.offset = -1.0
    sol.use_rim_only = True
    sol.use_even_offset = True
    # El espesor va antes que la deformación por huesos
    ob.modifiers.move(len(ob.modifiers) - 1, 0)
    return ob


def _tapar_agujeros(bm, mw, cond):
    """Cierra los agujeros del borde cuyo centro cumple `cond` (por ejemplo, la boca en el pasamontañas)."""
    borde = {e for e in bm.edges if e.is_boundary}
    while borde:
        lazo, pila = set(), [borde.pop()]
        while pila:
            e = pila.pop()
            lazo.add(e)
            for v in e.verts:
                for f in v.link_edges:
                    if f in borde:
                        borde.discard(f)
                        pila.append(f)
        verts = {v for e in lazo for v in e.verts}
        centro = sum((mw @ v.co for v in verts), Vector()) / len(verts)
        if cond(centro):
            caras = bmesh.ops.holes_fill(bm, edges=list(lazo), sides=0)["faces"]
            bmesh.ops.triangulate(bm, faces=caras)


def _sacar_islas(bm, minimo):
    """Borra pedacitos sueltos (restos en axilas o entrepierna)."""
    vistos, sobran = set(), []
    for v in bm.verts:
        if v in vistos:
            continue
        isla, pila = [], [v]
        vistos.add(v)
        while pila:
            a = pila.pop()
            isla.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in vistos:
                    vistos.add(b)
                    pila.append(b)
        if len(isla) < minimo:
            sobran.extend(isla)
    bmesh.ops.delete(bm, geom=sobran, context="VERTS")


def _suavizar_bordes(bm, vueltas):
    """Los bordes salen escalonados (siguen los vértices del cuerpo): se alisan a lo largo del borde."""
    borde = [v for v in bm.verts if v.is_boundary]
    vecinos = {v: [e.other_vert(v) for e in v.link_edges if e.is_boundary] for v in borde}
    for _ in range(vueltas):
        nuevo = {}
        for v, ns in vecinos.items():
            if len(ns) == 2:
                nuevo[v] = v.co * 0.5 + (ns[0].co + ns[1].co) * 0.25
        for v, co in nuevo.items():
            v.co = co


def zapatilla(proxy, rig, lado, suelo, tobillo, materiales, dom):
    """Zapatilla de lona con suela de goma, armada por cortes alrededor del pie y pesada a los huesos del pie."""
    esq = Esqueleto(rig)
    a, b = esq.cabeza("foot_" + lado), esq.cabeza("ball_" + lado)
    f = Vector((b.x - a.x, b.y - a.y, 0)).normalized()
    s = f.cross(Vector((0, 0, 1)))
    mw = proxy.matrix_world
    pts = []
    for i, v in enumerate(proxy.data.vertices):
        if dom[i] in ("foot_" + lado, "ball_" + lado):
            p = mw @ v.co
            pts.append(((p - a).dot(f), (p - a).dot(s), p.z - suelo))
    talon = min(q[0] for q in pts) - 0.012
    punta = max(q[0] for q in pts) + 0.018
    bola = (b - a).dot(f)
    n_cortes = 20
    paso = (punta - talon) / (n_cortes - 1)
    cortes = []
    for k in range(n_cortes):
        fk = talon + paso * k
        cerca = [q for q in pts if abs(q[0] - fk) < paso * 1.5]
        if not cerca:
            cerca = sorted(pts, key=lambda q: abs(q[0] - fk))[:8]
        ancho = max(q[1] for q in cerca) - min(q[1] for q in cerca) + 0.022
        centro = (max(q[1] for q in cerca) + min(q[1] for q in cerca)) / 2
        alto = max(q[2] for q in cerca) + 0.012
        if fk < bola * 0.5:
            alto = max(alto, tobillo - suelo + 0.012)
        u = k / (n_cortes - 1)
        # Talón y puntera redondeados
        redondeo = math.sqrt(max(0.0, 1 - ((u - 0.5) / 0.5) ** 8))
        cortes.append((fk, centro, max(0.01, ancho * (0.35 + 0.65 * redondeo)), alto * (0.55 + 0.45 * redondeo)))
    def perfil(ancho, alto, borde_suela):
        """Corte de la zapatilla: planta plana, canto de suela recto y capellada redondeada.
        Devuelve (x, z, parte) con parte 0 capellada, 1 suela, 2 cordones."""
        m = ancho / 2
        sb = borde_suela
        pts = [(-m * 0.5, 0.0, 1), (0.0, 0.0, 1), (m * 0.5, 0.0, 1), (m * 0.9, 0.0, 1),
               (m + 0.002, 0.012, 1), (m + 0.003, sb, 1)]
        arriba = 13
        for j in range(arriba):
            th = math.pi * j / (arriba - 1)
            c, sn = math.cos(th), math.sin(th)
            x = m * 0.98 * math.copysign(abs(c) ** 0.6, c)
            z = sb + (alto - sb) * sn ** 0.75
            pts.append((x, z, 2 if 5 <= j <= 7 else 0))
        pts += [(-m - 0.003, sb, 1), (-m - 0.002, 0.012, 1), (-m * 0.9, 0.0, 1)]
        return pts

    bm = bmesh.new()
    aros, partes = [], []
    for k, (fk, centro, ancho, alto) in enumerate(cortes):
        aro, parte = [], []
        borde = 0.024 if 1 <= k <= n_cortes - 2 else 0.018
        for x, z, p in perfil(ancho, max(alto, 0.045), borde):
            aro.append(bm.verts.new(a + f * fk + s * (centro + x) + Vector((0, 0, suelo + z - a.z))))
            parte.append(p)
        aros.append(aro)
        partes.append(parte)
    n_aro = len(aros[0])
    for k, (r0, r1) in enumerate(zip(aros, aros[1:])):
        fk = cortes[k][0]
        for j in range(n_aro):
            j2 = (j + 1) % n_aro
            cara = bm.faces.new((r0[j], r0[j2], r1[j2], r1[j]))
            p0, p1 = partes[k][j], partes[k][j2]
            if p0 == 1 and p1 == 1:
                cara.material_index = 1
            elif p0 == 2 and p1 == 2 and bola * 0.15 < fk < bola - 0.01:
                cara.material_index = 2
    for aro in (list(reversed(aros[0])), aros[-1]):
        tapa = bm.faces.new(aro)
        tapa.material_index = 0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("Zapatilla_" + lado)
    bm.to_mesh(me)
    bm.free()
    for m in materiales:
        me.materials.append(m)
    ob = bpy.data.objects.new("Zapatilla_" + lado, me)
    for c in proxy.users_collection:
        c.objects.link(ob)
    me.shade_smooth()
    me.set_sharp_from_angle(angle=math.radians(50))
    g_pie, g_bola = ob.vertex_groups.new(name="foot_" + lado), ob.vertex_groups.new(name="ball_" + lado)
    for v in me.vertices:
        t = max(0.0, min(1.0, ((v.co - a).dot(f) - (bola - 0.025)) / 0.05))
        g_pie.add([v.index], 1 - t, "REPLACE")
        g_bola.add([v.index], t, "REPLACE")
    ob.parent = rig
    mod = ob.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    return ob


def ocultar_cubierto(proxy, cubiertos):
    """Borra del cuerpo lo que queda bien adentro de la ropa (evita que la piel atraviese la tela)."""
    me = proxy.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    adentro = set(cubiertos)
    for _ in range(2):
        borde = {v.index for v in bm.verts if v.index in adentro
                 and any(e.other_vert(v).index not in adentro for e in v.link_edges)}
        adentro -= borde
    caras = [f for f in bm.faces if all(v.index in adentro for v in f.verts)]
    bmesh.ops.delete(bm, geom=caras, context="FACES_ONLY")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()


# ---------------------------------------------------------------- materiales de tela

def _nodo(nt, tipo, **entradas):
    n = nt.nodes.new(tipo)
    for k, val in entradas.items():
        n.inputs[k].default_value = val
    return n


def tela(nombre, color, rugosidad, escala_trama, relieve, desteñido=0.25, trama_diagonal=False):
    mat = comun.material(nombre, color, rugosidad)
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    coord = nt.nodes.new("ShaderNodeTexCoord")
    # Manchado suave del color (uso, lavados)
    manchas = _nodo(nt, "ShaderNodeTexNoise", Scale=6.0, Detail=6.0, Roughness=0.6)
    nt.links.new(coord.outputs["Object"], manchas.inputs["Vector"])
    rampa = nt.nodes.new("ShaderNodeValToRGB")
    oscuro = tuple(c * (1 - desteñido * 0.6) for c in color) + (1,)
    claro = tuple(min(1, c * (1 + desteñido * 1.6) + 0.01) for c in color) + (1,)
    rampa.color_ramp.elements[0].color = oscuro
    rampa.color_ramp.elements[1].color = claro
    rampa.color_ramp.elements[0].position = 0.35
    rampa.color_ramp.elements[1].position = 0.7
    nt.links.new(manchas.outputs["Fac"], rampa.inputs["Fac"])
    # Trama fina
    if trama_diagonal:
        trama = _nodo(nt, "ShaderNodeTexWave", Scale=escala_trama, Distortion=1.5, Detail=2.0)
        trama.bands_direction = "DIAGONAL"
    else:
        trama = _nodo(nt, "ShaderNodeTexNoise", Scale=escala_trama, Detail=2.0)
    nt.links.new(coord.outputs["Object"], trama.inputs["Vector"])
    hilo = nt.nodes.new("ShaderNodeMix")
    hilo.data_type = "RGBA"
    hilo.blend_type = "MULTIPLY"
    hilo.inputs["Factor"].default_value = 0.25
    nt.links.new(rampa.outputs["Color"], hilo.inputs[6])
    nt.links.new(trama.outputs["Color"], hilo.inputs[7])
    nt.links.new(hilo.outputs[2], bsdf.inputs["Base Color"])
    # Arrugas grandes + trama en el relieve
    arrugas = _nodo(nt, "ShaderNodeTexNoise", Scale=9.0, Detail=3.0, Distortion=1.2)
    nt.links.new(coord.outputs["Object"], arrugas.inputs["Vector"])
    suma = _nodo(nt, "ShaderNodeMath")
    suma.operation = "MULTIPLY_ADD"
    suma.inputs[1].default_value = 0.15
    nt.links.new(trama.outputs["Fac"], suma.inputs[0])
    nt.links.new(arrugas.outputs["Fac"], suma.inputs[2])
    bump = _nodo(nt, "ShaderNodeBump", Strength=relieve, Distance=0.01)
    nt.links.new(suma.outputs[0], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


# ---------------------------------------------------------------- armado

def construir():
    base, rig, proxy = cuerpo()
    regiones, esq = zonas(proxy, rig)
    pecho = esq.cabeza("spine_03").z
    ruedo = esq.cabeza("pelvis").z + 0.005
    rodilla = esq.cabeza("calf_l").z

    def holgura_remera(p):
        # Más suelta hacia abajo (cae desde el pecho)
        t = max(0.0, min(1.0, (pecho - p.z) / max(0.01, pecho - ruedo)))
        return 0.012 + 0.018 * t

    def holgura_jean(p):
        # Calce recto: ajustado en la cadera, más ancho de la rodilla para abajo
        t = max(0.0, min(1.0, (rodilla - p.z) / 0.35))
        return 0.011 + 0.012 * t

    suelo = min((proxy.matrix_world @ v.co).z for v in proxy.data.vertices)

    remera = prenda(proxy, "Remera", regiones["remera"], holgura_remera,
                    tela("Ropa_Remera", REMERA, 0.85, 900.0, 0.08, 0.12))
    jean = prenda(proxy, "Jean", regiones["pantalon"], holgura_jean,
                  tela("Ropa_Jean", JEAN, 0.8, 260.0, 0.15, 0.3, trama_diagonal=True), espesor=0.006)
    calzado = [tela("Ropa_Zapatilla", ZAPATILLA, 0.6, 500.0, 0.05, 0.2),
               tela("Ropa_Suela", SUELA, 0.7, 120.0, 0.2, 0.1),
               tela("Ropa_Cordones", CORDONES, 0.8, 700.0, 0.3, 0.1)]
    dom = hueso_dominante(proxy, rig)
    tobillo = esq.cabeza("foot_l").z + 0.035
    for lado in ("l", "r"):
        zapatilla(proxy, rig, lado, suelo, tobillo, calzado, dom)
    def boca_y_nariz(p):
        return (p.y < OJOS["y"] + 0.035 and OJOS["z"] - 0.12 < p.z < OJOS["z"] - 0.02
                and abs(p.x - OJOS["x"]) < 0.055)

    def holgura_pasamontanas(p):
        # Ajustado a la cara; más grueso abajo para tapar el cuello de la remera y sobre boca y nariz
        t = max(0.0, min(1.0, (cuello + 0.03 - p.z) / 0.05))
        return 0.006 + 0.012 * t + (0.006 if boca_y_nariz(p) else 0.0)

    cuello = esq.cabeza("neck_01").z + 0.005
    prenda(proxy, "Pasamontanas", regiones["pasamontanas"], holgura_pasamontanas,
           tela("Ropa_Pasamontanas", PASAMONTANAS, 0.95, 380.0, 0.35, 0.08), espesor=0.004, suavizado=3,
           alisar=(boca_y_nariz, 40), tapar=boca_y_nariz)
    ocultar_cubierto(proxy, regiones["remera"] | regiones["pantalon"] | regiones["calzado"])
    base.hide_render = True
    base.hide_set(True)
    # Apoyar los pies en el piso moviendo todo junto (esqueleto y mallas)
    rig.location.z = -suelo
    bpy.context.view_layer.update()
    for o in bpy.context.view_layer.objects:
        o.select_set(o is rig or o.parent is rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    piezas = [o for o in bpy.data.objects if o.type == "MESH" and o is not base]
    return rig, base, piezas


# ---------------------------------------------------------------- exportación

# Partes de MPFB: (sufijo del objeto, nombre en Unity, lisura, recorte por alfa, doble cara)
PARTES_MPFB = [
    ("male_generic", "Personaje_Piel", 0.38, False, False),
    ("short02", "Personaje_Pelo", 0.30, True, True),
    ("eyebrow001", "Personaje_Cejas", 0.20, True, True),
    ("eyelashes01", "Personaje_Pestanas", 0.20, True, True),
    ("low-poly", "Personaje_Ojos", 0.85, False, False),
]


def juntar_ropa(rig):
    prendas = [bpy.data.objects[n] for n in ("Remera", "Jean", "Zapatilla_l", "Zapatilla_r")]
    for ob in prendas:
        bpy.context.view_layer.objects.active = ob
        for mod in [m for m in ob.modifiers if m.type == "SOLIDIFY"]:
            bpy.ops.object.modifier_apply(modifier=mod.name)
    for o in bpy.context.view_layer.objects:
        o.select_set(o in prendas)
    bpy.context.view_layer.objects.active = prendas[0]
    bpy.ops.object.join()
    ropa = bpy.context.view_layer.objects.active
    ropa.name = ropa.data.name = "Ropa"
    for mod in [m for m in ropa.modifiers if m.type == "ARMATURE"][1:]:
        ropa.modifiers.remove(mod)
    return ropa


def exportar(rig, base, destino):
    import shutil

    import horneado

    ropa = juntar_ropa(rig)
    horneado.preparar_cycles()
    horneado.desplegar_uv(ropa, margen=0.006)
    rutas = horneado.hornear(ropa, destino, "Personaje_Ropa", 2048)
    final = horneado.material_horneado("Personaje_Ropa", rutas)
    for p in ropa.data.polygons:
        p.material_index = 0
    ropa.data.materials.clear()
    ropa.data.materials.append(final)
    datos = [horneado.describir_material(final, rutas)]
    datos[0]["lisura"] = 0.0

    # El pasamontañas va aparte: el juego lo muestra u oculta
    masc = bpy.data.objects["Pasamontanas"]
    bpy.context.view_layer.objects.active = masc
    for mod in [m for m in masc.modifiers if m.type == "SOLIDIFY"]:
        bpy.ops.object.modifier_apply(modifier=mod.name)
    horneado.desplegar_uv(masc, margen=0.01)
    tapados = [o for o in rig.children if o.name.endswith(("short02", "eyebrow001", "eyelashes01"))]
    for o in tapados:
        o.hide_render = True
    rutas_m = horneado.hornear(masc, destino, "Personaje_Pasamontanas", 1024)
    for o in tapados:
        o.hide_render = False
    final_m = horneado.material_horneado("Personaje_Pasamontanas", rutas_m)
    for p in masc.data.polygons:
        p.material_index = 0
    masc.data.materials.clear()
    masc.data.materials.append(final_m)
    datos.append(horneado.describir_material(final_m, rutas_m))
    datos[-1]["lisura"] = 0.0

    for sufijo, nombre, lisura, recorte, doble in PARTES_MPFB:
        ob = next(o for o in rig.children if o.name.endswith(sufijo))
        ob.name = nombre
        mat = ob.material_slots[0].material.copy()
        mat.name = nombre
        ob.material_slots[0].material = mat
        img = next(n.image for n in mat.node_tree.nodes
                   if n.type == "TEX_IMAGE" and n.image and n.name.lower().startswith("diffuse"))
        archivo = nombre + "_Color.png"
        shutil.copyfile(bpy.path.abspath(img.filepath), os.path.join(destino, archivo))
        datos.append({"nombre": nombre, "color": [1.0, 1.0, 1.0], "lisura": lisura, "metal": 0.0, "alfa": 1.0,
                      "color_lineal": True, "tex_color": archivo, "recorte": recorte, "doble_cara": doble})

    bpy.data.objects.remove(base)
    bpy.context.view_layer.update()
    for o in bpy.data.objects:
        if o.name in bpy.context.view_layer.objects:
            o.select_set(o is rig or o.parent is rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(destino, "Personaje.fbx"), use_selection=True,
        object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
        mesh_smooth_type="FACE", use_mesh_modifiers=False, add_leaf_bones=False,
        use_armature_deform_only=True, bake_anim=False, path_mode="STRIP", embed_textures=False)
    horneado.guardar_json(os.path.join(destino, "Personaje_Materiales.json"), {"materiales": datos})
    print(f"LITORAL exportado a {destino}")


if __name__ == "__main__":
    import estudio

    args = comun.argumentos()
    fotos = args[0] if args else os.path.join(comun.RAIZ_REPO, "builds", "arte", "personaje")
    hornear = "--sin-horneado" not in args
    destino = os.path.join(comun.RAIZ_REPO, "game", "Assets", "Litoral", "Art", "Propio", "Personajes", "Personaje")
    os.makedirs(fotos, exist_ok=True)
    os.makedirs(destino, exist_ok=True)
    rig, base, piezas = construir()
    if hornear:
        exportar(rig, base, destino)
    piezas = [o for o in rig.children if o.type == "MESH" and o.visible_get()]
    for o in piezas:
        print(f"LITORAL pieza {o.name}: {comun.triangulos(o)} triangulos")
    print(f"LITORAL triangulos del personaje: {sum(comun.triangulos(o) for o in piezas)}")
    estudio.armar()
    if bpy.data.objects.get("Pasamontanas"):
        bpy.data.objects["Pasamontanas"].hide_render = True
    estudio.vistas(fotos, objetivo=(0, 0, 0.92), distancia=3.0, n=8)
    masc = bpy.data.objects.get("Pasamontanas")
    estudio.detalle(fotos, "detalle-cara.png", (0.25, -0.9, 1.62), (0, 0, 1.6), lente=60)
    if masc:
        masc.hide_render = False
        pelo = next((o for o in bpy.data.objects if o.name.endswith(("short02", "Personaje_Pelo"))), None)
        if pelo:
            pelo.hide_render = True
        estudio.detalle(fotos, "detalle-pasamontanas.png", (0.25, -0.9, 1.62), (0, 0, 1.6), lente=60)
        estudio.detalle(fotos, "detalle-pasamontanas-costado.png", (0.9, -0.2, 1.62), (0, 0, 1.6), lente=60)
        if pelo:
            pelo.hide_render = False
        masc.hide_render = True
    estudio.detalle(fotos, "detalle-pies.png", (0.5, -1.1, 0.45), (0, 0, 0.2), lente=50)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(fotos, "personaje.blend"))
    print("LITORAL listo")