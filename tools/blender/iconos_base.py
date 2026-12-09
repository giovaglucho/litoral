# Biblioteca de los íconos: materiales procedurales (tela con trama, metal con desgaste en los cantos, polímero
# granulado, papel con fibras...) y piezas para modelar (cajas biseladas, perfiles extruidos, curvas, textos, cortes).
# La usan los módulos de cada familia (iconos_armas.py, iconos_equipo.py...); el estudio y el render están en iconos.py.
import math
import os
import sys

import bmesh
import bpy
import numpy as np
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


def metal(nombre, color, rug=0.32, gastado=(0.62, 0.62, 0.62), desgaste=0.6, rayas=True, bisel=0.006, parejo=False):
    """Metal con los cantos gastados (asoma el metal claro) y rayones finos."""
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    cantos = _cantos(nt, 0.02)
    ruido = _ruido(nt, vec, 40.0, 8.0, 0.6)
    gasto = _rango(nt, _mate(nt, "ADD", _mate(nt, "MULTIPLY", cantos, 1.6 * desgaste), _mate(nt, "MULTIPLY", ruido, 0.35)),
                   0.55, 0.75)
    nt.links.new(_mezcla(nt, gasto, color, gastado), bsdf.inputs["Base Color"])
    rugosidad = _rango(nt, _ruido(nt, vec, 9.0, 4.0), 0.2, 0.8, rug - (0.02 if parejo else 0.08), rug + (0.02 if parejo else 0.1))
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

def madera(nombre, color=(0.22, 0.08, 0.025), rug=0.35):
    """Madera barnizada: vetas largas (ondas en bandas, torcidas con ruido) y cantos gastados más claros."""
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    estirar = nt.nodes.new("ShaderNodeMapping")
    estirar.inputs["Scale"].default_value = (0.3, 3.0, 5.0)
    nt.links.new(vec, estirar.inputs["Vector"])
    onda = nt.nodes.new("ShaderNodeTexWave")
    onda.wave_type = "BANDS"
    onda.bands_direction = "Z"
    onda.inputs["Scale"].default_value = 3.0
    onda.inputs["Distortion"].default_value = 5.0
    onda.inputs["Detail"].default_value = 5.0
    nt.links.new(estirar.outputs["Vector"], onda.inputs["Vector"])
    oscuro = tuple(c * 0.45 for c in color)
    veta = _mezcla(nt, _rango(nt, onda.outputs["Fac"], 0.2, 0.9), oscuro, color)
    claro = tuple(min(1.0, c * 1.9 + 0.03) for c in color)
    nt.links.new(_mezcla(nt, _rango(nt, _cantos(nt, 0.02), 0.05, 0.45, 0.0, 0.5), veta, claro), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rug
    bsdf.inputs["Coat Weight"].default_value = 0.4
    nt.links.new(_bump(nt, onda.outputs["Fac"], 0.05, 0.001, _bisel(nt, 0.006)), bsdf.inputs["Normal"])
    return mat


def brillante(nombre, color, rug=0.25, cantos=0.35, distancia=0.015):
    """Plástico liso de aparato (carcasas, estuches): reflejo limpio y cantos un poco más claros."""
    mat, nt, bsdf = _mat(nombre)
    claro = tuple(min(1.0, c * 1.8 + 0.04) for c in color)
    nt.links.new(_mezcla(nt, _rango(nt, _cantos(nt, distancia), 0.05, 0.45, 0.0, cantos), color, claro),
                 bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rug
    bsdf.inputs["Coat Weight"].default_value = 0.3
    nt.links.new(_bisel(nt, 0.004), bsdf.inputs["Normal"])
    return mat


def carton(nombre, color=(0.42, 0.28, 0.15)):
    """Cartón corrugado: manchas, fibras y cantos aplastados más claros."""
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    manchas = _rango(nt, _ruido(nt, vec, 6.0, 4.0), 0.3, 0.75, 0.82, 1.08)
    tono = _mezcla(nt, 1.0, color, _gris(nt, manchas), "MULTIPLY")
    claro = tuple(min(1.0, c * 1.55) for c in color)
    nt.links.new(_mezcla(nt, _rango(nt, _cantos(nt, 0.02), 0.05, 0.5, 0.0, 0.7), tono, claro), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.85
    nt.links.new(_bump(nt, _ruido(nt, vec, 300.0, 6.0), 0.15, 0.001, _bisel(nt, 0.006)), bsdf.inputs["Normal"])
    return mat


def vidrio(nombre, color=(0.9, 0.95, 0.92), rug=0.02):
    mat, nt, bsdf = _mat(nombre)
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Transmission Weight"].default_value = 1.0
    bsdf.inputs["Roughness"].default_value = rug
    bsdf.inputs["IOR"].default_value = 1.5
    return mat


def liquido(nombre, color, densidad=6.0):
    """Líquido de color dentro de un vidrio (whisky, perfume): vidrio teñido con volumen que absorbe."""
    mat, nt, bsdf = _mat(nombre)
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Transmission Weight"].default_value = 1.0
    bsdf.inputs["Roughness"].default_value = 0.0
    bsdf.inputs["IOR"].default_value = 1.36
    vol = nt.nodes.new("ShaderNodeVolumeAbsorption")
    vol.inputs["Color"].default_value = (*color, 1)
    vol.inputs["Density"].default_value = densidad
    nt.links.new(vol.outputs[0], nt.nodes["Material Output"].inputs["Volume"])
    return mat


def pantalla(nombre, arriba, abajo, brillo=1.2):
    """Pantalla encendida: degradé que emite luz, con vidrio brillante encima."""
    mat, nt, bsdf = _mat(nombre)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    color = _mezcla(nt, _rango(nt, sep.outputs["Y"], 0.0, 1.0), abajo, arriba)
    nt.links.new(color, bsdf.inputs["Base Color"])
    nt.links.new(color, bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = brillo
    bsdf.inputs["Roughness"].default_value = 0.08
    bsdf.inputs["Coat Weight"].default_value = 1.0
    return mat


def billete(nombre, color, claro):
    """Papel moneda: fondo con guilloche (ondas finas) y manchas suaves."""
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    onda = nt.nodes.new("ShaderNodeTexWave")
    onda.wave_profile = "SIN"
    onda.inputs["Scale"].default_value = 60.0
    onda.inputs["Distortion"].default_value = 6.0
    onda.inputs["Detail"].default_value = 2.0
    nt.links.new(vec, onda.inputs["Vector"])
    nt.links.new(_mezcla(nt, _rango(nt, onda.outputs["Fac"], 0.2, 0.9, 0.0, 0.35), color, claro), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.7
    nt.links.new(_bump(nt, _ruido(nt, vec, 200.0, 4.0), 0.1, 0.0005), bsdf.inputs["Normal"])
    return mat


def torno(col, nombre, perfil_rz, mat, lados=48, suave_ang=40, tapas=True):
    """Sólido de revolución alrededor de Z: perfil de puntos (radio, altura), de abajo hacia arriba."""
    bm = bmesh.new()
    anillos = []
    for r, z in perfil_rz:
        anillo = [bm.verts.new((r * math.cos(2 * math.pi * k / lados), r * math.sin(2 * math.pi * k / lados), z))
                  for k in range(lados)]
        anillos.append(anillo)
    for a, b in zip(anillos, anillos[1:]):
        for k in range(lados):
            bm.faces.new((a[k], a[(k + 1) % lados], b[(k + 1) % lados], b[k]))
    for anillo, invertir in ((anillos[0], True), (anillos[-1], False)):
        if tapas and perfil_rz[0 if invertir else -1][0] > 1e-4:
            bm.faces.new(list(reversed(anillo)) if invertir else anillo)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = _objeto(col, nombre, bm, mat)
    return suave(ob, suave_ang)


def eslabon(col, nombre, largo, alambre, mat):
    """Un eslabón (toro estirado) acostado en el plano XY, largo en X."""
    bpy.ops.mesh.primitive_torus_add(major_radius=1.0, minor_radius=alambre / (largo * 0.3), major_segments=16,
                                     minor_segments=8)
    ob = bpy.context.active_object
    for c in ob.users_collection:
        c.objects.unlink(ob)
    col.objects.link(ob)
    ob.name = nombre
    ob.scale = (largo * 0.5, largo * 0.3, largo * 0.3)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.transform_apply(scale=True)
    ob.select_set(False)
    ob.data.materials.append(mat)
    return suave(ob, 60)


def cadena(col, nombre, puntos, mat, largo=0.03, alambre=0.005):
    """Cadena de eslabones que sigue una curva: dos filas desfasadas, una acostada y otra parada."""
    guia = curva(col, nombre + "Guia", puntos, mat, orden=4)
    guia.hide_render = True
    piezas = []
    for i, (giro, corrimiento) in enumerate((((0, 0, 0), 0.0), ((90, 0, 0), largo * 0.8))):
        e = eslabon(col, f"{nombre}{i}", largo, alambre, mat)
        if giro[0]:
            e.rotation_euler = (math.radians(90), 0, 0)
            bpy.context.view_layer.objects.active = e
            e.select_set(True)
            bpy.ops.object.transform_apply(rotation=True)
            e.select_set(False)
        for v in e.data.vertices:
            v.co.x += corrimiento
        ar = e.modifiers.new("Fila", "ARRAY")
        ar.fit_type = "FIT_CURVE"
        ar.curve = guia
        ar.use_relative_offset = False
        ar.use_constant_offset = True
        ar.constant_offset_displace = (largo * 1.6, 0, 0)
        cu = e.modifiers.new("Curva", "CURVE")
        cu.object = guia
        piezas.append(e)
    return piezas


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


# ================================================================ impresos (pictogramas dibujados por código)

def _segmento(U, V, x0, y0, x1, y1):
    dx, dy = x1 - x0, y1 - y0
    px, py = U - x0, V - y0
    h = np.clip((px * dx + py * dy) / max(dx * dx + dy * dy, 1e-9), 0.0, 1.0)
    return np.hypot(px - dx * h, py - dy * h)


def _rect(U, V, x0, y0, x1, y1):
    cx, cy, hx, hy = (x0 + x1) / 2, (y0 + y1) / 2, abs(x1 - x0) / 2, abs(y1 - y0) / 2
    qx, qy = np.abs(U - cx) - hx, np.abs(V - cy) - hy
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0)


def arco(cx, cy, r, desde, hasta, pasos=16):
    """Puntos de un arco (ángulos en grados), para trazos 'p'."""
    return [(cx + r * math.cos(math.radians(desde + (hasta - desde) * k / pasos)),
             cy + r * math.sin(math.radians(desde + (hasta - desde) * k / pasos))) for k in range(pasos + 1)]


def pictograma(nombre, trazos, n=512):
    """Imagen en memoria con un dibujo de trazos, en coordenadas 0..1 (v para arriba). Trazos:
    ('l', x0, y0, x1, y1, ancho) línea · ('p', puntos, ancho) poligonal · ('c', cx, cy, r, ancho) círculo ·
    ('C', cx, cy, r) disco · ('R', x0, y0, x1, y1, ancho) rectángulo · ('F', x0, y0, x1, y1) rectángulo lleno ·
    ('e', cx, cy, rx, ry, giro) elipse llena · ('P', puntos) polígono lleno · ('-', trazo) borra lo que cubre."""
    u = (np.arange(n) + 0.5) / n
    U, V = np.meshgrid(u, u)
    paso = 1.0 / n

    def distancia(t):
        k = t[0]
        if k == "l":
            return _segmento(U, V, *t[1:5]) - t[5] / 2
        if k == "p":
            pts = t[1]
            return np.min([_segmento(U, V, *a, *b) for a, b in zip(pts, pts[1:])], axis=0) - t[2] / 2
        if k == "c":
            return np.abs(np.hypot(U - t[1], V - t[2]) - t[3]) - t[4] / 2
        if k == "C":
            return np.hypot(U - t[1], V - t[2]) - t[3]
        if k == "R":
            return np.abs(_rect(U, V, *t[1:5])) - t[5] / 2
        if k == "F":
            return _rect(U, V, *t[1:5])
        if k == "P":  # polígono lleno: distancia con signo (negativa adentro)
            pts = t[1]
            d = np.min([_segmento(U, V, *a, *b) for a, b in zip(pts, pts[1:] + pts[:1])], axis=0)
            adentro = np.zeros(U.shape, dtype=bool)
            for (ax, ay), (bx, by) in zip(pts, pts[1:] + pts[:1]):
                if ay == by:
                    continue
                cruza = ((V >= ay) != (V >= by)) & (U < (bx - ax) * (V - ay) / (by - ay) + ax)
                adentro ^= cruza
            return np.where(adentro, -d, d)
        if k == "e":
            a = math.radians(t[5])
            x, y = U - t[1], V - t[2]
            xr, yr = x * math.cos(a) + y * math.sin(a), -x * math.sin(a) + y * math.cos(a)
            return (np.hypot(xr / t[3], yr / t[4]) - 1.0) * min(t[3], t[4])
        raise ValueError(k)

    m = np.zeros((n, n))
    for t in trazos:
        if t[0] == "-":
            m = np.minimum(m, 1.0 - np.clip(0.5 - distancia(t[1]) / paso, 0, 1))
        else:
            m = np.maximum(m, np.clip(0.5 - distancia(t) / paso, 0, 1))
    img = bpy.data.images.new(nombre, n, n, alpha=True)
    pix = np.ones((n, n, 4), dtype=np.float32)
    pix[..., 3] = m
    img.pixels.foreach_set(pix.ravel())
    img.alpha_mode = "STRAIGHT"
    img.pack()
    return img


def calco(nombre, imagen, color, ancho, alto, plano="XZ", gastado=0.3, lavado=0.25):
    """Impresión sobre una superficie: el dibujo de 'imagen' en 'color', estirado a ancho × alto del objeto
    (centrado en su origen). Plano XZ: se ve desde -Y; YZ: desde -X; XY: desde arriba. Tinta algo gastada."""
    mat, nt, bsdf = _mat(nombre)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sep.inputs[0])
    a = _mate(nt, "MULTIPLY", sep.outputs["Y"], -1.0) if plano == "YZ" else sep.outputs["X"]
    b = sep.outputs["Y"] if plano == "XY" else sep.outputs["Z"]
    comb = nt.nodes.new("ShaderNodeCombineXYZ")
    nt.links.new(_mate(nt, "ADD", _mate(nt, "MULTIPLY", a, 1.0 / ancho), 0.5), comb.inputs[0])
    nt.links.new(_mate(nt, "ADD", _mate(nt, "MULTIPLY", b, 1.0 / alto), 0.5), comb.inputs[1])
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = imagen
    tex.extension = "CLIP"
    nt.links.new(comb.outputs[0], tex.inputs["Vector"])
    gasto = _rango(nt, _ruido(nt, tc.outputs["Object"], 30.0, 6.0), 0.35, 0.7, 1.0 - gastado, 1.0)
    nt.links.new(_mate(nt, "MULTIPLY", tex.outputs["Alpha"], gasto), bsdf.inputs["Alpha"])
    nt.links.new(_mezcla(nt, _rango(nt, _ruido(nt, tc.outputs["Object"], 45.0, 6.0), 0.3, 0.75, 0.0, lavado), color,
                         (0.55, 0.4, 0.25)), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.8
    return mat


TINTA_CAJA = (0.06, 0.035, 0.018)
FRANJA_TALLE = {"S": (0.02, 0.09, 0.3), "M": (0.11, 0.03, 0.24), "L": (0.34, 0.025, 0.015)}


def mate(nombre, color, rug=0.85):
    """Color liso y mate (impresiones, pintura)."""
    mat, nt, bsdf = _mat(nombre)
    vec = _coord(nt)
    manchas = _rango(nt, _ruido(nt, vec, 8.0, 4.0), 0.3, 0.7, 0.88, 1.06)
    nt.links.new(_mezcla(nt, 1.0, color, _gris(nt, manchas), "MULTIPLY"), bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rug
    return mat


def caja_envio(col, trazos, letra=None, franja=None, nombre="Dibujo"):
    """Caja de cartón de envío (plantilla de muebles y producción): el dibujo del contenido impreso al frente,
    la letra del tamaño al costado, una franja de color arriba, cinta de embalar y una etiqueta con código."""
    franja = franja or FRANJA_TALLE.get(letra, (0.0, 0.22, 0.3))
    carton_m = carton("Carton", (0.56, 0.37, 0.19))
    caja(col, "Caja", (0, 0, 0), (1.0, 1.0, 1.0), carton_m, bisel=0.025)
    # Franja de color alrededor, arriba
    caja(col, "Franja", (0, 0, 0.405), (1.006, 1.006, 0.15), mate("Franja", franja), bisel=0.025)
    # Unión de las solapas arriba y cinta de embalar encima, bajando por adelante y por atrás
    caja(col, "Union", (0, 0, 0.5), (0.98, 0.006, 0.004), tinta("Union", (0.15, 0.09, 0.04)))
    cinta_m = brillante("Cinta", (0.45, 0.3, 0.14), rug=0.3, cantos=0.0)
    caja(col, "CintaArriba", (0, 0, 0.503), (0.3, 1.012, 0.004), cinta_m)
    for y in (-0.506, 0.506):
        caja(col, "CintaLado", (0, y, 0.43), (0.3, 0.004, 0.14), cinta_m)
    # Dibujo del contenido al frente
    img = pictograma(nombre, trazos)
    caja(col, "Dibujo", (0, -0.5035, -0.08), (0.74, 0.002, 0.74), calco("Dibujo", img, TINTA_CAJA, 0.74, 0.74, gastado=0.2))
    # Costado: letra del tamaño, flechas de "este lado arriba" y etiqueta con código de barras
    tinta_m = mate("TintaCaja", TINTA_CAJA)
    if letra:
        t = texto(col, "Letra", letra, 0.62, (-0.5035, 0.1, -0.1), tinta_m, negrita=True, grosor=0.001)
        t.rotation_euler = (math.radians(90), 0, math.radians(-90))
    w = 0.08
    flechas = pictograma("Flechas", [("l", x, 0.12, x, 0.8, w) for x in (0.3, 0.7)] +
                         [("p", [(x - 0.17, 0.6), (x, 0.84), (x + 0.17, 0.6)], w) for x in (0.3, 0.7)] +
                         [("l", 0.1, 0.06, 0.9, 0.06, w)])
    caja(col, "Flechas", (-0.5035, -0.3, 0.2), (0.002, 0.2, 0.2), calco("Flechas", flechas, TINTA_CAJA, 0.2, 0.2, "YZ"))
    caja(col, "Etiqueta", (-0.503, -0.26, -0.36), (0.003, 0.3, 0.15), papel("Etiqueta", (0.88, 0.87, 0.82)))
    for k in range(14):
        caja(col, "Barra", (-0.5048, -0.37 + k * 0.016, -0.38), (0.001, 0.004 + 0.005 * ((k * 5) % 3), 0.07),
             tinta("Barra", (0.02, 0.02, 0.02)))
    caja(col, "Renglon", (-0.5048, -0.26, -0.315), (0.001, 0.22, 0.015), tinta("Barra", (0.02, 0.02, 0.02)))


def foto(col, nombre, capas, lugar, giro, ancho=0.62, alto=0.46, borde=(0.9, 0.89, 0.85)):
    """Foto impresa con borde blanco. 'capas': color de fondo y después (trazos, color) que se pintan encima."""
    partes = [caja(col, nombre + "Borde", (0, 0, 0), (ancho, alto, 0.004), papel(nombre + "Papel", borde))]
    a, h = ancho - 0.05, alto - 0.05
    partes.append(caja(col, nombre + "Fondo", (0, 0.004, 0.0025), (a, h - 0.008, 0.001), mate(nombre + "Fondo", capas[0], 0.4)))
    for k, (trazos, color) in enumerate(capas[1:]):
        img = pictograma(f"{nombre}{k}", trazos, 384)
        c = caja(col, f"{nombre}Capa{k}", (0, 0.004, 0.0032 + k * 0.0004), (a, h - 0.008, 0.0002),
                 calco(f"{nombre}Capa{k}", img, color, a, h - 0.008, "XY", gastado=0.0, lavado=0.0))
        partes.append(c)
    for p_ in partes:
        bsdf = p_.data.materials[0].node_tree.nodes["Principled BSDF"]
        bsdf.inputs["Coat Weight"].default_value = 0.0
        bsdf.inputs["Specular IOR Level"].default_value = 0.08  # papel fotográfico mate: sin brillo que lo lave
    return grupo(col, nombre, partes, lugar, giro)


def planos(col, dibujo_plano, fotos):
    """Plantilla de lo que se construye (laboratorio, cuarto, obra): plano azul con el dibujo en blanco, un rollo
    de planos y fotos impresas encima."""
    azul = mate("Plano", (0.02, 0.12, 0.42), 0.7)
    hoja = caja(col, "Plano", (0.05, 0.08, 0.0), (1.0, 0.74, 0.004), azul)
    hoja.rotation_euler = (0, 0, math.radians(8))
    lineas = pictograma("PlanoDibujo", dibujo_plano + [("R", 0.03, 0.03, 0.97, 0.97, 0.008)] +
                        [("l", x / 10, 0.03, x / 10, 0.97, 0.002) for x in range(1, 10)] +
                        [("l", 0.03, y / 10, 0.97, y / 10, 0.002) for y in range(1, 10)])
    capa = caja(col, "PlanoLineas", (0.05, 0.08, 0.0025), (0.96, 0.7, 0.0002),
                calco("PlanoLineas", lineas, (0.85, 0.9, 0.95), 0.96, 0.7, "XY", gastado=0.1))
    capa.rotation_euler = hoja.rotation_euler
    # Rollo de planos
    rollo = cilindro(col, "Rollo", (-0.18, -0.32, 0.075), 0.075, 1.0, azul, eje="X", lados=48)
    rollo.rotation_euler = (0, math.radians(90), math.radians(-28))
    for lado in (-1, 1):
        x = -0.18 + lado * 0.5 * math.cos(math.radians(-28))
        y = -0.32 + lado * 0.5 * math.sin(math.radians(-28))
        tapa = cilindro(col, "Espiral", (x, y, 0.075), 0.072, 0.004, mate("Canto", (0.75, 0.8, 0.88)), eje="X", lados=48)
        tapa.rotation_euler = rollo.rotation_euler
    cinta_ = cilindro(col, "Gomita", (-0.18, -0.32, 0.075), 0.078, 0.03, goma("Gomita", (0.5, 0.05, 0.03)), eje="X")
    cinta_.rotation_euler = rollo.rotation_euler
    for k, (capas, lugar, giro) in enumerate(fotos):
        foto(col, f"Foto{k}", capas, lugar, giro)

