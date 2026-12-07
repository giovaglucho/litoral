# Despliegue de UVs y horneado de materiales a texturas (Cycles + GPU) para llevar a Unity.
import json
import math
import os

import bpy
import numpy as np


def preparar_cycles(muestras=16):
    escena = bpy.context.scene
    escena.render.engine = "CYCLES"
    prefs = bpy.context.preferences.addons["cycles"].preferences
    for tipo in ("OPTIX", "CUDA"):
        try:
            prefs.compute_device_type = tipo
            prefs.get_devices()
            if any(d.type == tipo for d in prefs.devices):
                for d in prefs.devices:
                    d.use = d.type == tipo
                escena.cycles.device = "GPU"
                break
        except TypeError:
            continue
    escena.cycles.samples = muestras
    escena.render.bake.margin = 8


def activar(ob):
    bpy.context.view_layer.update()
    for o in bpy.context.view_layer.objects:
        if o is not None:
            o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob


def desplegar_uv(ob, margen=0.004):
    activar(ob)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=margen)
    bpy.ops.object.mode_set(mode="OBJECT")


def _imagen(nombre, tam, datos):
    img = bpy.data.images.get(nombre)
    if img:
        bpy.data.images.remove(img)
    return bpy.data.images.new(nombre, tam, tam, alpha=False, is_data=datos)


def hornear(ob, carpeta, prefijo, tam=2048, oclusion=True):
    """Hornea color, rugosidad, normales y oclusión de todos los materiales de `ob`.
    Devuelve las rutas de los PNG: Color, Mascara (A = lisura, para URP), Normal, Oclusion."""
    escena = bpy.context.scene
    activar(ob)
    nodos = []
    for slot in ob.material_slots:
        nt = slot.material.node_tree
        n = nt.nodes.new("ShaderNodeTexImage")
        nt.nodes.active = n
        nodos.append(n)

    def pasar(tipo, img, **kw):
        for n in nodos:
            n.image = img
        escena.render.bake.use_pass_direct = False
        escena.render.bake.use_pass_indirect = False
        escena.render.bake.use_pass_color = True
        bpy.ops.object.bake(type=tipo, **kw)

    imgs = {
        "Color": _imagen(prefijo + "_Color", tam, False),
        "Rugosidad": _imagen(prefijo + "_Rugosidad", tam, True),
        "Normal": _imagen(prefijo + "_Normal", tam, True),
        "Oclusion": _imagen(prefijo + "_Oclusion", tam, True),
    }
    escena.cycles.samples = 8
    pasar("DIFFUSE", imgs["Color"], pass_filter={"COLOR"})
    pasar("ROUGHNESS", imgs["Rugosidad"])
    escena.cycles.samples = 16
    pasar("NORMAL", imgs["Normal"], normal_space="TANGENT")
    if oclusion:
        escena.cycles.samples = 64
        pasar("AO", imgs["Oclusion"])

    for n, slot in zip(nodos, ob.material_slots):
        slot.material.node_tree.nodes.remove(n)

    rutas = {}
    for clave in ("Color", "Normal", "Oclusion") if oclusion else ("Color", "Normal"):
        rutas[clave] = _guardar(imgs[clave], os.path.join(carpeta, f"{prefijo}_{clave}.png"))
    # Máscara para URP Lit: R = metal (0), A = lisura (1 - rugosidad)
    rug = np.array(imgs["Rugosidad"].pixels[:], dtype=np.float32).reshape(-1, 4)
    masc = np.zeros_like(rug)
    masc[:, 3] = 1.0 - rug[:, 0]
    img_m = bpy.data.images.new(prefijo + "_Mascara", tam, tam, alpha=True, is_data=True)
    img_m.pixels.foreach_set(masc.ravel())
    rutas["Mascara"] = _guardar(img_m, os.path.join(carpeta, f"{prefijo}_Mascara.png"), alfa=True)
    return rutas


def _guardar(img, ruta, alfa=False):
    img.file_format = "PNG"
    img.filepath_raw = ruta
    img.save(filepath=ruta)
    return ruta


def material_horneado(nombre, rutas):
    """Material de Blender que usa las texturas horneadas (para los renders de control)."""
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]

    def tex(ruta, datos):
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(ruta, check_existing=False)
        if datos:
            n.image.colorspace_settings.name = "Non-Color"
        return n

    color, ocl = tex(rutas["Color"], False), tex(rutas["Oclusion"], True)
    mult = nt.nodes.new("ShaderNodeMix")
    mult.data_type = "RGBA"
    mult.blend_type = "MULTIPLY"
    mult.inputs["Factor"].default_value = 1.0
    nt.links.new(color.outputs["Color"], mult.inputs[6])
    nt.links.new(ocl.outputs["Color"], mult.inputs[7])
    nt.links.new(mult.outputs[2], bsdf.inputs["Base Color"])
    masc = tex(rutas["Mascara"], True)
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    nt.links.new(masc.outputs["Alpha"], inv.inputs[1])
    nt.links.new(inv.outputs[0], bsdf.inputs["Roughness"])
    nor = tex(rutas["Normal"], True)
    mapa = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(nor.outputs["Color"], mapa.inputs["Color"])
    nt.links.new(mapa.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def describir_material(mat, texturas=None):
    """Datos para que Unity arme el material URP."""
    bsdf = mat.node_tree.nodes.get("Principled BSDF") if mat.node_tree else None
    if bsdf and not texturas:
        c = bsdf.inputs["Base Color"].default_value
        color = [c[0], c[1], c[2]]
        rug = bsdf.inputs["Roughness"].default_value
        metal = bsdf.inputs["Metallic"].default_value
        alfa = bsdf.inputs["Alpha"].default_value
    else:
        color, rug, metal, alfa = [1.0, 1.0, 1.0], 0.5, 0.0, 1.0
    d = {"nombre": mat.name, "color": color, "lisura": round(1.0 - rug, 3), "metal": round(metal, 3),
         "alfa": round(alfa, 3), "color_lineal": True}
    if texturas:
        d.update({"tex_" + k.lower(): os.path.basename(v) for k, v in texturas.items()})
    return d


def guardar_json(ruta, datos):
    with open(ruta, "w", encoding="utf-8") as f:
        json.dump(datos, f, ensure_ascii=False, indent=2)
