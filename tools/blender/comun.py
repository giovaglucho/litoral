# Funciones compartidas por los scripts de Blender de Litoral.
# Se corren con tools/modelar.ps1 (Blender sin ventana). No usar assets externos acá.
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

RAIZ_REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))


def argumentos():
    """Argumentos que vienen después de '--' en la línea de Blender."""
    if "--" in sys.argv:
        return sys.argv[sys.argv.index("--") + 1:]
    return []


def escena_vacia():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    return bpy.context.scene


def coleccion(nombre, padre=None):
    col = bpy.data.collections.new(nombre)
    (padre or bpy.context.scene.collection).children.link(col)
    return col


# ---------------------------------------------------------------- materiales

def material(nombre, color, rugosidad=0.5, metal=0.0, alfa=1.0, emision=None,
             transmision=0.0):
    mat = bpy.data.materials.get(nombre)
    if mat:
        return mat
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = rugosidad
    bsdf.inputs["Metallic"].default_value = metal
    if alfa < 1.0:
        bsdf.inputs["Alpha"].default_value = alfa
        if hasattr(mat, "surface_render_method"):
            mat.surface_render_method = "BLENDED"
    if transmision > 0:
        entrada = bsdf.inputs.get("Transmission Weight") or bsdf.inputs.get("Transmission")
        if entrada:
            entrada.default_value = transmision
    if emision:
        bsdf.inputs["Emission Color"].default_value = (*emision[0], 1.0)
        bsdf.inputs["Emission Strength"].default_value = emision[1]
    mat.diffuse_color = (*color, alfa)
    return mat


def suciedad_abajo(mat, color_sucio=(0.23, 0.2, 0.16), altura=0.55, escala=9.0):
    """Mezcla tierra en la parte baja (solo para el render de Blender; para Unity se hornea)."""
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    base = tuple(bsdf.inputs["Base Color"].default_value)
    coord = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    ruido = nt.nodes.new("ShaderNodeTexNoise")
    ruido.inputs["Scale"].default_value = escala
    ruido.inputs["Detail"].default_value = 8.0
    rampa_alt = nt.nodes.new("ShaderNodeMapRange")
    rampa_alt.inputs["From Min"].default_value = altura
    rampa_alt.inputs["From Max"].default_value = 0.05
    suma = nt.nodes.new("ShaderNodeMath")
    suma.operation = "MULTIPLY"
    rampa = nt.nodes.new("ShaderNodeValToRGB")
    rampa.color_ramp.elements[0].position = 0.25
    rampa.color_ramp.elements[1].position = 0.6
    mezcla = nt.nodes.new("ShaderNodeMix")
    mezcla.data_type = "RGBA"
    mezcla.inputs[6].default_value = base
    mezcla.inputs[7].default_value = (*color_sucio, 1.0)
    rug = nt.nodes.new("ShaderNodeMapRange")
    rug.inputs["To Min"].default_value = bsdf.inputs["Roughness"].default_value
    rug.inputs["To Max"].default_value = 0.95
    l = nt.links
    l.new(coord.outputs["Object"], sep.inputs[0])
    l.new(coord.outputs["Object"], ruido.inputs["Vector"])
    l.new(sep.outputs["Z"], rampa_alt.inputs["Value"])
    l.new(rampa_alt.outputs["Result"], suma.inputs[0])
    l.new(ruido.outputs["Fac"], suma.inputs[1])
    l.new(suma.outputs[0], rampa.inputs["Fac"])
    l.new(rampa.outputs["Color"], mezcla.inputs["Factor"])
    l.new(mezcla.outputs[2], bsdf.inputs["Base Color"])
    l.new(rampa.outputs["Color"], rug.inputs["Value"])
    l.new(rug.outputs["Result"], bsdf.inputs["Roughness"])


# ---------------------------------------------------------------- mallas

def objeto_desde_bmesh(nombre, bm, materiales, col, suave_angulo=None):
    me = bpy.data.meshes.new(nombre)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    for m in materiales:
        me.materials.append(m)
    if suave_angulo is not None:
        me.shade_smooth()
        me.set_sharp_from_angle(angle=math.radians(suave_angulo))
    ob = bpy.data.objects.new(nombre, me)
    col.objects.link(ob)
    return ob


def caja(bm, centro, medidas, mat=0, bisel=0.0):
    """Caja alineada a los ejes; con bisel redondea los bordes."""
    res = bmesh.ops.create_cube(bm, size=1.0)
    vs = res["verts"]
    for v in vs:
        v.co = Vector((v.co.x * medidas[0], v.co.y * medidas[1], v.co.z * medidas[2])) + Vector(centro)
    caras = list({f for v in vs for f in v.link_faces})
    for f in caras:
        f.material_index = mat
    if bisel > 0:
        aristas = list({e for v in vs for e in v.link_edges})
        bmesh.ops.bevel(bm, geom=aristas, offset=bisel, segments=2, affect="EDGES", profile=0.5)
    return vs


def torno(bm, perfil, segmentos, centro, eje="Y", mats=None, cerrar=False):
    """Revoluciona un perfil [(radio, desplazamiento_en_eje)] alrededor de un eje.
    mats: índice de material por tramo del perfil."""
    anillos = []
    for k in range(segmentos):
        a = 2 * math.pi * k / segmentos
        c, s = math.cos(a), math.sin(a)
        anillo = []
        for r, d in perfil:
            if eje == "Y":
                p = Vector((r * c, d, r * s))
            else:
                p = Vector((d, r * c, r * s))
            anillo.append(bm.verts.new(p + Vector(centro)))
        anillos.append(anillo)
    n = len(perfil)
    tramos = n if cerrar else n - 1
    for k in range(segmentos):
        a0, a1 = anillos[k], anillos[(k + 1) % segmentos]
        for j in range(tramos):
            j1 = (j + 1) % n
            f = bm.faces.new((a0[j], a0[j1], a1[j1], a1[j]))
            if mats:
                f.material_index = mats[j]
    return anillos


def triangulos(ob):
    me = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    me.calc_loop_triangles()
    n = len(me.loop_triangles)
    return n
