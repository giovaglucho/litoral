# Íconos de los objetos, semirrealistas: cada objeto se modela con detalle (biseles, cortes, costuras, cierres, tramas)
# y materiales procedurales (tela con trama, metal con desgaste en los cantos, polímero granulado, papel con fibras),
# y se fotografía en un estudio con cajas de luz, con fondo transparente. Es la misma imagen que se ve en la grilla
# de la mochila, en los muebles y en el árbol de Envíos.
# Uso: modelar.ps1 -Que iconos  ->  builds/arte/iconos/<nombre>.png (768×768, con alfa)
#      (después del nombre de la carpeta se pueden pasar los objetos a renderizar; sin nada, todos)
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(__file__))
import comun  # noqa: E402
import horneado  # noqa: E402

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

def pistola(col):
    """Pistola Biguá: corredera de acero pavonado, armazón de polímero con empuñadura granulada."""
    acero = metal("Pavonado", (0.26, 0.26, 0.27), 0.3, gastado=(0.42, 0.42, 0.43), desgaste=0.5)
    piezas = metal("PiezasAcero", (0.05, 0.05, 0.052), 0.3, gastado=(0.5, 0.5, 0.5), desgaste=0.3, rayas=False)
    armazon = polimero("Polimero", (0.04, 0.04, 0.043), 520.0, 0.58, granulado_hasta=0.0)
    blanco = polimero("Punto", (0.85, 0.85, 0.8), 0.0, 0.4)
    negro = polimero("Hueco", (0.004, 0.004, 0.004), 0.0, 0.9)

    corredera = perfil(col, "Corredera", [(-0.47, 0.17), (0.48, 0.17), (0.48, 0.305), (0.455, 0.33), (-0.445, 0.33),
                                          (-0.47, 0.305)], 0.13, acero, bisel=0.01)
    # Estrías de atrás y de adelante, a los dos lados
    for lado, y in (("Izq", -0.073), ("Der", 0.073)):
        e = caja(col, "EstriaAtras" + lado, (0.315, y, 0.255), (0.012, 0.03, 0.13), acero)
        fila(e, 9, (0.02, 0, 0))
        cortar(corredera, e)
        e2 = caja(col, "EstriaAdelante" + lado, (-0.405, y, 0.265), (0.01, 0.03, 0.1), acero)
        fila(e2, 4, (0.02, 0, 0))
        cortar(corredera, e2)
    cortar(corredera, caja(col, "Ventana", (0.06, -0.07, 0.31), (0.2, 0.05, 0.08), acero))
    cortar(corredera, cilindro(col, "Boca", (-0.48, 0, 0.255), 0.03, 0.05, acero, eje="X"))
    # Cañón que se ve por la ventana y en la boca
    cilindro(col, "Canon", (-0.12, 0, 0.255), 0.034, 0.66, piezas, eje="X")
    cilindro(col, "Anima", (-0.455, 0, 0.255), 0.017, 0.012, negro, eje="X")
    # Miras: alza con muesca y guión con punto blanco
    alza = caja(col, "Alza", (0.43, 0, 0.345), (0.05, 0.1, 0.035), piezas, bisel=0.005)
    cortar(alza, caja(col, "Muesca", (0.43, 0, 0.36), (0.07, 0.022, 0.03), piezas))
    caja(col, "Guion", (-0.42, 0, 0.343), (0.03, 0.025, 0.03), piezas, bisel=0.004)
    cilindro(col, "PuntoGuion", (-0.42, 0.0, 0.352), 0.006, 0.026, blanco, eje="Y", lados=16)
    for y in (-0.03, 0.03):
        cilindro(col, "PuntoAlza", (0.43, y, 0.352), 0.005, 0.042, blanco, eje="X", lados=16)

    # Armazón: guardamonte, cola de castor y empuñadura inclinada con apoyo para los dedos
    contorno = [(-0.44, 0.175), (0.47, 0.175), (0.47, 0.15), (0.505, 0.13), (0.485, 0.1), (0.44, 0.075),
                (0.53, -0.36), (0.52, -0.395), (0.245, -0.395), (0.232, -0.35), (0.195, -0.295), (0.205, -0.24),
                (0.172, -0.175), (0.185, -0.12), (0.155, -0.055), (0.15, 0.015), (0.11, 0.03), (-0.1, 0.03),
                (-0.14, 0.06), (-0.15, 0.1), (-0.44, 0.1)]
    marco = perfil(col, "Armazon", contorno, 0.112, armazon, bisel=0.012)
    cortar(marco, perfil(col, "Guarda", [(0.12, 0.062), (-0.075, 0.062), (-0.105, 0.085), (-0.1, 0.14), (0.12, 0.14),
                                         (0.14, 0.1)], 0.3, armazon))
    riel = caja(col, "Riel", (-0.3, 0, 0.085), (0.025, 0.2, 0.035), armazon)
    fila(riel, 3, (0.055, 0, 0))
    cortar(marco, riel)
    caja(col, "BaseCargador", (0.385, 0, -0.41), (0.29, 0.1, 0.035), piezas, bisel=0.008)
    # Cola del disparador con su seguro
    perfil(col, "Disparador", [(0.075, 0.13), (0.1, 0.13), (0.085, 0.09), (0.055, 0.055), (0.04, 0.062), (0.065, 0.095)],
           0.03, armazon, bisel=0.006)
    perfil(col, "Seguro", [(0.068, 0.1), (0.078, 0.1), (0.07, 0.07), (0.061, 0.072)], 0.034, piezas)
    # Retén de la corredera, palanca de desarme, pernos y botón del cargador
    caja(col, "Reten", (0.17, -0.06, 0.155), (0.16, 0.012, 0.022), piezas, bisel=0.004)
    caja(col, "Desarme", (-0.02, -0.06, 0.14), (0.05, 0.012, 0.028), piezas, bisel=0.004)
    for x, z in ((0.0, 0.12), (0.27, 0.13), (0.4, 0.11)):
        cilindro(col, "Perno", (x, -0.057, z), 0.011, 0.008, piezas, eje="Y", lados=20)
    caja(col, "Boton", (0.175, -0.06, 0.0), (0.04, 0.012, 0.04), piezas, bisel=0.006)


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


def rinonera(col):
    """Riñonera de cordura gris oscura con forma de banana: bolsillo con cierre, costuras, franja reflectiva, ribete
    y correa en lazo con hebilla."""
    cuerpo_t = tela("Cordura", (0.045, 0.048, 0.052), escala=170.0, pliegues=0.3)
    acento = tela("CorduraNegra", (0.02, 0.02, 0.022), escala=170.0)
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
    caja(col, "Franja", (0.07, -0.2, -0.09), (0.36, 0.012, 0.016), reflex, bisel=0.003)
    caja(col, "Parche", (-0.08, -0.2, -0.04), (0.08, 0.012, 0.045), plast, bisel=0.008)
    # Correa: un lazo que sale de las puntas y da la vuelta por atrás (plano XY, ancho en Z)
    lazo = [(0.44, 0.0), (0.56, 0.12), (0.6, 0.38), (0.45, 0.62), (0.0, 0.7), (-0.45, 0.62), (-0.6, 0.38),
            (-0.56, 0.12), (-0.44, 0.0)]
    curva(col, "Correa", lazo, correa, ancho=0.085, grosor=0.008, ejes=("X", "Y", 0.04), orden=4)
    caja(col, "HebillaMacho", (-0.575, 0.27, 0.04), (0.034, 0.11, 0.1), plast, bisel=0.012, giro=(0, 0, -8))
    caja(col, "HebillaHembra", (-0.59, 0.39, 0.04), (0.04, 0.12, 0.11), plast, bisel=0.014, giro=(0, 0, -2))
    caja(col, "Regulador", (0.57, 0.3, 0.04), (0.03, 0.06, 0.1), plast, bisel=0.01, giro=(0, 0, 10))


def chaleco(col):
    """Chaleco liviano portaplacas: panel de adelante con filas de cinta molle y parche de abrojo, panel de atrás,
    hombreras acolchadas que los unen y fajas laterales que abrazan."""
    cordura = tela("Oliva", (0.1, 0.095, 0.018), escala=150.0, pliegues=0.35)
    molle_t = cinta("Molle", (0.09, 0.085, 0.016))
    abrojo = tela("Abrojo", (0.075, 0.07, 0.014), escala=520.0, rug=0.95, brillo=0.5)
    hilo_c = hilo("HiloOliva", (0.06, 0.065, 0.025))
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
    "pistola": (pistola, (0, 0, -6), 18, 16),
    "ganzua": (ganzua, (0, 0, 0), 0, 70),
    "rinonera": (rinonera, (0, 0, -8), 28, 18),
    "chaleco": (chaleco, (0, 0, 0), 22, 14),
    "titulo": (titulo, (0, 0, -22), 8, 64),
}


# ================================================================ estudio

def estudio(escena):
    mundo = bpy.data.worlds.new("Estudio")
    escena.world = mundo
    mundo.use_nodes = True
    wn = mundo.node_tree
    fondo = wn.nodes["Background"]
    # Cielo de estudio: claro arriba, oscuro abajo (reflejos suaves en el metal)
    coord = wn.nodes.new("ShaderNodeTexCoord")
    sep = wn.nodes.new("ShaderNodeSeparateXYZ")
    rampa = wn.nodes.new("ShaderNodeValToRGB")
    rampa.color_ramp.elements[0].position = 0.35
    rampa.color_ramp.elements[0].color = (0.08, 0.08, 0.085, 1)
    rampa.color_ramp.elements[1].position = 0.8
    rampa.color_ramp.elements[1].color = (0.75, 0.76, 0.8, 1)
    mapa = wn.nodes.new("ShaderNodeMapRange")
    mapa.inputs["From Min"].default_value = -1.0
    wn.links.new(coord.outputs["Generated"], sep.inputs[0])
    wn.links.new(sep.outputs["Z"], mapa.inputs["Value"])
    wn.links.new(mapa.outputs["Result"], rampa.inputs["Fac"])
    wn.links.new(rampa.outputs["Color"], fondo.inputs["Color"])
    fondo.inputs["Strength"].default_value = 0.45

    cam = bpy.data.objects.new("Camara", bpy.data.cameras.new("Camara"))
    escena.collection.objects.link(cam)
    escena.camera = cam
    # Cajas de luz fijas respecto de la cámara: clave arriba a la izquierda, relleno a la derecha, contraluces y una
    # tira arriba que dibuja el brillo largo en el metal
    luces = []
    for nombre, energia, tam, local, color in (
            ("Clave", 260, 2.4, (-2.4, 2.6, 2.2), (1.0, 0.97, 0.92)),
            ("Relleno", 60, 3.5, (3.0, 0.2, 1.5), (0.9, 0.94, 1.0)),
            ("Contra", 220, 1.6, (1.4, 2.4, -3.2), (1.0, 1.0, 1.0)),
            ("ContraIzq", 110, 1.2, (-2.6, -0.6, -2.6), (1.0, 0.98, 0.95)),
            ("Tira", 90, 0.4, (0.0, 3.2, 0.4), (1.0, 1.0, 1.0))):
        dato = bpy.data.lights.new(nombre, "AREA")
        dato.energy, dato.color = energia, color
        if nombre == "Tira":
            dato.shape = "RECTANGLE"
            dato.size, dato.size_y = 4.0, tam
        else:
            dato.size = tam
        luz = bpy.data.objects.new(nombre, dato)
        escena.collection.objects.link(luz)
        luces.append((luz, Vector(local)))
    return cam, luces


def _puntos(col):
    dg = bpy.context.evaluated_depsgraph_get()
    puntos = []
    for ob in col.all_objects:
        if ob.hide_render or ob.type not in ("MESH", "CURVE", "FONT"):
            continue
        ev = ob.evaluated_get(dg)
        me = ev.to_mesh()
        puntos += [ev.matrix_world @ v.co for v in me.vertices]
        ev.to_mesh_clear()
    return puntos


def encuadrar(cam, luces, col, azimut, elevacion, margen=0.86, distancia=6.0):
    puntos = _puntos(col)
    lo = Vector((min(p.x for p in puntos), min(p.y for p in puntos), min(p.z for p in puntos)))
    hi = Vector((max(p.x for p in puntos), max(p.y for p in puntos), max(p.z for p in puntos)))
    centro = (lo + hi) / 2
    az, el = math.radians(azimut), math.radians(elevacion)
    direccion = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)))
    cam.location = centro + direccion * distancia
    cam.rotation_euler = (-direccion).to_track_quat("-Z", "Y").to_euler()
    cam.data.shift_x = cam.data.shift_y = 0
    bpy.context.view_layer.update()
    inversa = cam.matrix_world.inverted()
    xs, ys = [], []
    for p in puntos:
        q = inversa @ p
        xs.append(q.x / -q.z)
        ys.append(q.y / -q.z)
    ancho = max(max(xs) - min(xs), max(ys) - min(ys)) / margen
    cam.data.sensor_fit = "AUTO"
    cam.data.angle = 2 * math.atan(ancho / 2)
    cam.data.shift_x = (max(xs) + min(xs)) / 2 / ancho
    cam.data.shift_y = (max(ys) + min(ys)) / 2 / ancho
    for luz, local in luces:
        luz.location = cam.matrix_world @ (local + Vector((0, 0, -distancia)))
        luz.rotation_euler = (centro - luz.location).to_track_quat("-Z", "Y").to_euler()


def contornear(ruta, grosor=0.018, color=(0.018, 0.018, 0.02)):
    """Borde oscuro alrededor de la silueta (como una calcomanía): se dilata el alfa y se pone debajo."""
    import numpy as np
    img = bpy.data.images.load(ruta)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    a = px[:, :, 3]
    radio = max(1, int(round(grosor * w)))
    d = a.copy()
    for _ in range(radio):  # dilatación de a un píxel (queda un octógono, suficiente)
        p = np.pad(d, 1)
        d = np.maximum.reduce([p[1:-1, 1:-1], p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:], p[:-2, :-2],
                               p[2:, 2:], p[:-2, 2:], p[2:, :-2]]) if _ % 2 else np.maximum.reduce(
            [p[1:-1, 1:-1], p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]])
    p = np.pad(d, 1, mode="edge")  # suavizado del borde de afuera
    d = (p[1:-1, 1:-1] * 4 + p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) / 8
    borde = np.clip(d * 0.95, 0, 1)
    sal_a = a + borde * (1 - a)
    rgb = np.empty_like(px[:, :, :3])
    for c in range(3):
        rgb[:, :, c] = np.where(sal_a > 1e-4, (px[:, :, c] * a + color[c] * borde * (1 - a)) / np.maximum(sal_a, 1e-4),
                                0)
    # Un poco más de saturación, como los íconos pintados del género
    gris = rgb.mean(axis=2, keepdims=True)
    rgb = np.clip(gris + (rgb - gris) * 1.35, 0, 1)
    px[:, :, :3] = rgb
    px[:, :, 3] = sal_a
    img.pixels[:] = px.ravel()
    img.filepath_raw = ruta
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def main():
    args = comun.argumentos()
    salida = args[0]
    solo = [n for a in args[1:] for n in a.split(",") if n] or list(OBJETOS)
    os.makedirs(salida, exist_ok=True)
    escena = comun.escena_vacia()
    horneado.preparar_cycles(256)
    escena.cycles.use_denoising = True
    escena.cycles.max_bounces = 8
    escena.render.film_transparent = True
    escena.render.resolution_x = escena.render.resolution_y = 768
    escena.view_settings.view_transform = "AgX"
    escena.view_settings.look = "AgX - Medium High Contrast"
    escena.view_settings.exposure = 0.15
    cam, luces = estudio(escena)
    cols = {}
    for nombre in solo:
        hacer, giro, _, _ = OBJETOS[nombre]
        col = comun.coleccion(nombre)
        hacer(col)
        raiz = bpy.data.objects.new(nombre + "_raiz", None)
        col.objects.link(raiz)
        for ob in col.objects:
            if ob is not raiz and ob.parent is None:
                ob.parent = raiz
        raiz.rotation_euler = tuple(math.radians(a) for a in giro)
        cols[nombre] = col
    for nombre, col in cols.items():
        for otra in cols.values():
            otra.hide_render = otra is not col
        bpy.context.view_layer.update()
        _, _, azimut, elevacion = OBJETOS[nombre]
        encuadrar(cam, luces, col, azimut, elevacion)
        escena.render.filepath = os.path.join(salida, nombre + ".png")
        bpy.ops.render.render(write_still=True)
        contornear(escena.render.filepath)
        print(f"LITORAL ícono {nombre}")


main()
