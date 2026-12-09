# Biblioteca de los íconos: materiales procedurales (tela con trama, metal con desgaste en los cantos, polímero
# granulado, papel con fibras...) y piezas para modelar (cajas biseladas, perfiles extruidos, curvas, textos, cortes).
# La usan los módulos de cada familia (iconos_armas.py, iconos_equipo.py...); el estudio y el render están en iconos.py.
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(__file__))
import comun  # noqa: E402

FUENTES = os.path.join(comun.RAIZ_REPO, "game", "Assets", "Litoral", "Art", "Terceros", "Fuentes", "Resources")


# ================================================================ materiales

def _mat(nombre):
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    nt = mat.node_tree
    return mat, nt, nt.nodes["Principled BSDF"]


def _coord(nt):
    tc = nt.nodes.new("ShaderNodeTexCoord")
    return tc.outputs["Object"]


def _ruido(nt, vec, escala, detalle=6.0, rug=0.55):
    n = nt.nodes.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = escala
    n.inputs["Detail"].default_value = detalle
    n.inputs["Roughness"].default_value = rug
    nt.links.new(vec, n.inputs["Vector"])
    return n.outputs["Fac"]


def _mate(nt, op, a, b):
    m = nt.nodes.new("ShaderNodeMath")
    m.operation = op
    for i, v in enumerate((a, b)):
        if isinstance(v, (int, float)):
            m.inputs[i].default_value = v
        else:
            nt.links.new(v, m.inputs[i])
    return m.outputs[0]


def _rango(nt, valor, de0, de1, a0=0.0, a1=1.0):
    m = nt.nodes.new("ShaderNodeMapRange")
    m.inputs["From Min"].default_value = de0
    m.inputs["From Max"].default_value = de1
    m.inputs["To Min"].default_value = a0
    m.inputs["To Max"].default_value = a1
    nt.links.new(valor, m.inputs["Value"])
    return m.outputs["Result"]


def _mezcla(nt, fac, a, b, modo="MIX"):
    m = nt.nodes.new("ShaderNodeMix")
    m.data_type = "RGBA"
    m.blend_type = modo
    if isinstance(fac, (int, float)):
        m.inputs["Factor"].default_value = fac
    else:
        nt.links.new(fac, m.inputs["Factor"])
    for entrada, v in ((6, a), (7, b)):
        if isinstance(v, tuple):
            m.inputs[entrada].default_value = (*v, 1.0) if len(v) == 3 else v
        else:
            nt.links.new(v, m.inputs[entrada])
    return m.outputs[2]


def _gris(nt, valor):
    comb = nt.nodes.new("ShaderNodeCombineColor")
    for i in range(3):
        nt.links.new(valor, comb.inputs[i])
    return comb.outputs[0]


def _bump(nt, alto, fuerza, distancia, normal=None):
    b = nt.nodes.new("ShaderNodeBump")
    b.inputs["Strength"].default_value = fuerza
    b.inputs["Distance"].default_value = distancia
    nt.links.new(alto, b.inputs["Height"])
    if normal is not None:
        nt.links.new(normal, b.inputs["Normal"])
    return b.outputs["Normal"]


def _bisel(nt, radio):
    b = nt.nodes.new("ShaderNodeBevel")
    b.samples = 8
    b.inputs["Radius"].default_value = radio
    return b.outputs["Normal"]


def _cavidad(nt, distancia):
    """1 en lo abierto, baja en rincones y pliegues."""
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.samples = 12
    ao.inputs["Distance"].default_value = distancia
    return ao.outputs["AO"]


def _cantos(nt, distancia):
    """Sube en los cantos vivos (para el desgaste)."""
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.samples = 12
    ao.inside = True
    ao.inputs["Distance"].default_value = distancia
    return _mate(nt, "SUBTRACT", 1.0, ao.outputs["AO"])


def tela(nombre, color, escala=160.0, rug=0.86, brillo=0.35, variacion=0.18, pliegues=0.0):
    """Nylon tipo cordura: trama cruzada, pelusa y tono que varía; más oscuro en los pliegues."""
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    ondas = []
    for direccion in ("X", "Y", "Z"):
        w = nt.nodes.new("ShaderNodeTexWave")
        w.wave_type = "BANDS"
        w.bands_direction = direccion
        w.inputs["Scale"].default_value = escala
        w.inputs["Distortion"].default_value = 1.5
        w.inputs["Detail"].default_value = 1.0
        nt.links.new(vec, w.inputs["Vector"])
        ondas.append(w.outputs["Fac"])
    trama = _mate(nt, "MULTIPLY", _mate(nt, "MAXIMUM", ondas[0], ondas[1]), ondas[2])
    pelusa = _ruido(nt, vec, escala * 2.2, 3.0)
    alto = _mate(nt, "ADD", _mate(nt, "MULTIPLY", trama, 0.7), _mate(nt, "MULTIPLY", pelusa, 0.3))
    manchas = _rango(nt, _ruido(nt, vec, 3.0, 4.0), 0.3, 0.7, 1.0 - variacion, 1.0)
    cav = _rango(nt, _cavidad(nt, 0.06), 0.0, 1.0, 0.45, 1.0)
    tono = _gris(nt, _mate(nt, "MULTIPLY", manchas, cav))
    base = _mezcla(nt, 1.0, color, tono, "MULTIPLY")
    # Cantos más claros, como pintados (se leen en la casilla chica)
    claro = tuple(min(1.0, c * 1.9 + 0.02) for c in color)
    nt.links.new(_mezcla(nt, _rango(nt, _cantos(nt, 0.03), 0.05, 0.45, 0.0, 0.55), base, claro), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rug
    bsdf.inputs["Sheen Weight"].default_value = brillo
    bsdf.inputs["Sheen Roughness"].default_value = 0.45
    normal = _bisel(nt, 0.012)
    if pliegues > 0:
        # Arrugas suaves de la tela: ruido grande estirado en una dirección
        estirar = nt.nodes.new("ShaderNodeMapping")
        estirar.inputs["Scale"].default_value = (1.0, 2.5, 4.0)
        nt.links.new(vec, estirar.inputs["Vector"])
        arrugas = _ruido(nt, estirar.outputs["Vector"], 4.0, 3.0, 0.5)
        normal = _bump(nt, arrugas, pliegues, 0.03, normal)
    nt.links.new(_bump(nt, alto, 0.35, 0.002, normal), bsdf.inputs["Normal"])
    return mat


def cinta(nombre, color, escala=420.0):
    """Cinta de nylon (correas, molle): nervaduras finas."""
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    w = nt.nodes.new("ShaderNodeTexWave")
    w.wave_type = "BANDS"
    w.bands_direction = "Z"
    w.inputs["Scale"].default_value = escala
    w.inputs["Distortion"].default_value = 0.4
    nt.links.new(vec, w.inputs["Vector"])
    cav = _gris(nt, _rango(nt, _cavidad(nt, 0.04), 0.0, 1.0, 0.5, 1.0))
    nt.links.new(_mezcla(nt, 1.0, color, cav, "MULTIPLY"), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.72
    bsdf.inputs["Sheen Weight"].default_value = 0.25
    nt.links.new(_bump(nt, w.outputs["Fac"], 0.25, 0.001, _bisel(nt, 0.004)), bsdf.inputs["Normal"])
    return mat


def metal(nombre, color, rug=0.32, gastado=(0.62, 0.62, 0.62), desgaste=0.6, rayas=True, bisel=0.006):
    """Metal con los cantos gastados (asoma el metal claro) y rayones finos."""
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    cantos = _cantos(nt, 0.02)
    ruido = _ruido(nt, vec, 40.0, 8.0, 0.6)
    gasto = _rango(nt, _mate(nt, "ADD", _mate(nt, "MULTIPLY", cantos, 1.6 * desgaste), _mate(nt, "MULTIPLY", ruido, 0.35)),
                   0.55, 0.75)
    nt.links.new(_mezcla(nt, gasto, color, gastado), bsdf.inputs["Base Color"])
    rugosidad = _rango(nt, _ruido(nt, vec, 9.0, 4.0), 0.2, 0.8, rug - 0.08, rug + 0.1)
    nt.links.new(_mate(nt, "SUBTRACT", rugosidad, _mate(nt, "MULTIPLY", gasto, 0.12)), bsdf.inputs["Roughness"])
    bsdf.inputs["Metallic"].default_value = 1.0
    normal = _bisel(nt, bisel)
    if rayas:
        estirar = nt.nodes.new("ShaderNodeMapping")
        estirar.inputs["Scale"].default_value = (1.0, 1.0, 14.0)
        nt.links.new(vec, estirar.inputs["Vector"])
        v = nt.nodes.new("ShaderNodeTexVoronoi")
        v.feature = "DISTANCE_TO_EDGE"
        v.inputs["Scale"].default_value = 60.0
        nt.links.new(estirar.outputs["Vector"], v.inputs["Vector"])
        raya = _rango(nt, v.outputs["Distance"], 0.0, 0.025, 1.0, 0.0)
        normal = _bump(nt, raya, 0.08, 0.0005, normal)
    nt.links.new(normal, bsdf.inputs["Normal"])
    return mat


def polimero(nombre, color, granulado=0.0, rug=0.55, granulado_hasta=None):
    """Plástico duro (armazón, hebillas): tono parejo; con granulado (empuñadura), opcionalmente solo por debajo
    de una altura del objeto."""
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    cav = _gris(nt, _rango(nt, _cavidad(nt, 0.03), 0.0, 1.0, 0.55, 1.0))
    base = _mezcla(nt, 1.0, color, cav, "MULTIPLY")
    claro = tuple(min(1.0, c * 3.0 + 0.05) for c in color)
    nt.links.new(_mezcla(nt, _rango(nt, _cantos(nt, 0.02), 0.05, 0.45, 0.0, 0.6), base, claro), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rug
    normal = _bisel(nt, 0.006)
    fino = _ruido(nt, vec, 220.0, 2.0)
    if granulado > 0:
        v = nt.nodes.new("ShaderNodeTexVoronoi")
        v.inputs["Scale"].default_value = granulado
        nt.links.new(vec, v.inputs["Vector"])
        alto = v.outputs["Distance"]
        if granulado_hasta is not None:
            sep = nt.nodes.new("ShaderNodeSeparateXYZ")
            nt.links.new(vec, sep.inputs[0])
            zona = _rango(nt, sep.outputs["Z"], granulado_hasta, granulado_hasta - 0.01, 0.0, 1.0)
            alto = _mate(nt, "MULTIPLY", alto, zona)
        normal = _bump(nt, alto, 0.6, 0.002, normal)
    else:
        normal = _bump(nt, fino, 0.08, 0.0005, normal)
    nt.links.new(normal, bsdf.inputs["Normal"])
    return mat


def goma(nombre, color=(0.025, 0.025, 0.027)):
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Roughness"].default_value = 0.62
    bsdf.inputs["Coat Weight"].default_value = 0.1
    nt.links.new(_bump(nt, _ruido(nt, vec, 300.0, 2.0), 0.4, 0.001, _bisel(nt, 0.008)), bsdf.inputs["Normal"])
    return mat


def papel(nombre, color=(0.86, 0.83, 0.74)):
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    fibras = _ruido(nt, vec, 260.0, 10.0, 0.7)
    amarillo = _rango(nt, _ruido(nt, vec, 2.5, 3.0), 0.35, 0.7, 0.0, 0.5)
    nt.links.new(_mezcla(nt, amarillo, color, (0.8, 0.72, 0.56)), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.78
    bsdf.inputs["Sheen Weight"].default_value = 0.15
    nt.links.new(_bump(nt, fibras, 0.12, 0.001), bsdf.inputs["Normal"])
    return mat


def tinta(nombre, color, rug=0.6):
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    lavado = _rango(nt, _ruido(nt, vec, 45.0, 6.0), 0.3, 0.75, 0.0, 0.2)
    nt.links.new(_mezcla(nt, lavado, color, (0.78, 0.74, 0.66)), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rug
    return mat


def dorado(nombre):
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    v = nt.nodes.new("ShaderNodeTexVoronoi")
    v.inputs["Scale"].default_value = 90.0
    nt.links.new(vec, v.inputs["Vector"])
    bsdf.inputs["Base Color"].default_value = (1.0, 0.72, 0.3, 1)
    bsdf.inputs["Metallic"].default_value = 1.0
    bsdf.inputs["Roughness"].default_value = 0.22
    nt.links.new(_bump(nt, v.outputs["Distance"], 0.25, 0.001), bsdf.inputs["Normal"])
    return mat


def hilo(nombre, color):
    mat, nt, bsdf = _mat(nombre)
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Roughness"].default_value = 0.8
    bsdf.inputs["Sheen Weight"].default_value = 0.5
    return mat


# ================================================================ piezas

def _objeto(col, nombre, bm, mat):
    me = bpy.data.meshes.new(nombre)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    ob = bpy.data.objects.new(nombre, me)
    col.objects.link(ob)
    return ob


def suave(ob, angulo=32):
    ob.data.shade_smooth()
    ob.data.set_sharp_from_angle(angle=math.radians(angulo))
    return ob


def biselado(ob, ancho, segmentos=3, angulo=35):
    m = ob.modifiers.new("Bisel", "BEVEL")
    m.width = ancho
    m.segments = segmentos
    m.limit_method = "ANGLE"
    m.angle_limit = math.radians(angulo)
    m.harden_normals = True
    return suave(ob, 60)


def subdividido(ob, niveles=2):
    m = ob.modifiers.new("Sub", "SUBSURF")
    m.levels = m.render_levels = niveles
    ob.data.shade_smooth()
    return ob


def caja(col, nombre, centro, medidas, mat, bisel=0.0, segmentos=3, giro=None):
    bm = bmesh.new()
    res = bmesh.ops.create_cube(bm, size=1.0)
    for v in res["verts"]:
        v.co = Vector((v.co.x * medidas[0], v.co.y * medidas[1], v.co.z * medidas[2]))
    ob = _objeto(col, nombre, bm, mat)
    ob.location = centro
    if giro:
        ob.rotation_euler = tuple(math.radians(a) for a in giro)
    if bisel > 0:
        biselado(ob, bisel, segmentos)
    return ob


def cilindro(col, nombre, centro, radio, largo, mat, eje="Z", lados=32, bisel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=lados, radius1=radio, radius2=radio, depth=largo)
    ob = _objeto(col, nombre, bm, mat)
    ob.location = centro
    if eje == "X":
        ob.rotation_euler = (0, math.radians(90), 0)
    elif eje == "Y":
        ob.rotation_euler = (math.radians(90), 0, 0)
    if bisel > 0:
        biselado(ob, bisel, 2)
    else:
        suave(ob, 40)
    return ob


def perfil(col, nombre, puntos, grosor, mat, plano="XZ", centro=0.0, bisel=0.0, segmentos=3):
    """Extruye un contorno 2D. Plano XZ: grosor en Y; plano XY: grosor en Z."""
    bm = bmesh.new()
    if plano == "XZ":
        vs = [bm.verts.new((a, centro - grosor / 2, b)) for a, b in puntos]
        paso = Vector((0, grosor, 0))
    else:
        vs = [bm.verts.new((a, b, centro - grosor / 2)) for a, b in puntos]
        paso = Vector((0, 0, grosor))
    cara = bm.faces.new(vs)
    res = bmesh.ops.extrude_face_region(bm, geom=[cara])
    for g in res["geom"]:
        if isinstance(g, bmesh.types.BMVert):
            g.co += paso
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = _objeto(col, nombre, bm, mat)
    if bisel > 0:
        biselado(ob, bisel, segmentos)
    return ob


def curva(col, nombre, puntos, mat, radio=0.0, ancho=0.0, grosor=0.0, cerrada=False, orden=3, ejes=None):
    """Caño (radio) o cinta (ancho + grosor) que pasa suave por los puntos.
    Las cintas se dibujan en un plano: puntos (a, b) y 'ejes' = (eje de a, eje de b) en el mundo; el ancho va por
    el tercer eje."""
    cu = bpy.data.curves.new(nombre, "CURVE")
    cu.dimensions = "2D" if ejes else "3D"
    sp = cu.splines.new("NURBS")
    sp.points.add(len(puntos) - 1)
    for p, c in zip(sp.points, puntos):
        p.co = (c[0], c[1], 0.0 if ejes else c[2], 1.0)
    sp.order_u = min(orden, len(puntos))
    sp.use_endpoint_u = not cerrada
    sp.use_cyclic_u = cerrada
    sp.resolution_u = 24
    if radio:
        cu.bevel_depth = radio
        cu.bevel_resolution = 6
        cu.use_fill_caps = True
    if ancho:
        cu.extrude = ancho / 2
    cu.materials.append(mat)
    ob = bpy.data.objects.new(nombre, cu)
    col.objects.link(ob)
    if ejes:
        base = {"X": Vector((1, 0, 0)), "Y": Vector((0, 1, 0)), "Z": Vector((0, 0, 1))}
        a, b = base[ejes[0][-1]], base[ejes[1][-1]]
        if ejes[0].startswith("-"):
            a = -a
        if ejes[1].startswith("-"):
            b = -b
        c = a.cross(b)
        ob.matrix_world = Matrix((a, b, c)).transposed().to_4x4()
        if len(ejes) > 2:
            ob.location = c * ejes[2]
    if grosor:
        s = ob.modifiers.new("Grosor", "SOLIDIFY")
        s.thickness = grosor
        s.offset = 0
    return ob


def fila(ob, cantidad, paso):
    a = ob.modifiers.new("Fila", "ARRAY")
    a.count = cantidad
    a.use_relative_offset = False
    a.use_constant_offset = True
    a.constant_offset_displace = paso
    ob.modifiers.move(len(ob.modifiers) - 1, 0)
    return ob


def cortar(ob, cortador):
    cortador.hide_render = True
    cortador.display_type = "WIRE"
    m = ob.modifiers.new("Corte", "BOOLEAN")
    m.operation = "DIFFERENCE"
    m.object = cortador
    m.solver = "EXACT"
    # El corte va antes del bisel, así los bordes cortados también quedan redondeados
    ob.modifiers.move(len(ob.modifiers) - 1, 0)
    return ob


def costura(col, nombre, desde, hasta, mat, puntada=0.018, grosor=0.004):
    """Puntadas en fila entre dos puntos."""
    desde, hasta = Vector(desde), Vector(hasta)
    tramo = hasta - desde
    n = max(2, int(tramo.length / (puntada * 1.8)))
    ob = caja(col, nombre, desde, (puntada, grosor, grosor), mat)
    ob.rotation_euler = Vector((1, 0, 0)).rotation_difference(tramo.normalized()).to_euler()
    fila(ob, n, (tramo.length / (n - 1), 0, 0))
    ob.data.shade_smooth()
    return ob


def texto(col, nombre, cadena, tam, centro, mat, fuente="Archivo.ttf", negrita=False, giro=0.0, alinear="CENTER",
          grosor=0.0):
    cu = bpy.data.curves.new(nombre, "FONT")
    cu.body = cadena
    cu.font = bpy.data.fonts.load(os.path.join(FUENTES, fuente), check_existing=True)
    cu.size = tam
    cu.align_x = alinear
    cu.align_y = "CENTER"
    cu.extrude = grosor
    cu.offset = tam * 0.025 if negrita else 0.0
    cu.materials.append(mat)
    ob = bpy.data.objects.new(nombre, cu)
    ob.location = centro
    ob.rotation_euler = (0, 0, math.radians(giro))
    col.objects.link(ob)
    return ob


def grupo(col, nombre, obs, lugar=(0, 0, 0), giro=(0, 0, 0)):
    raiz = bpy.data.objects.new(nombre, None)
    col.objects.link(raiz)
    for ob in obs:
        ob.parent = raiz
    raiz.location = lugar
    raiz.rotation_euler = tuple(math.radians(a) for a in giro)
    return raiz


# ================================================================ objetos


def objeto(col, nombre, bm, mat):
    return _objeto(col, nombre, bm, mat)
