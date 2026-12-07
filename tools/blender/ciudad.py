# La esquina de la Ciudad de punta a punta: carteles, texturas, modelo, fotos de control y exportación a Unity.
# Uso: blender -b --factory-startup --python ciudad.py -- <carpeta_fotos> [--sin-texturas]
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import comun  # noqa: E402
import esquina  # noqa: E402
import estudio  # noqa: E402
import horneado  # noqa: E402
import texturas_ciudad  # noqa: E402

args = comun.argumentos()
fotos = args[0] if args else os.path.join(comun.RAIZ_REPO, "builds", "arte", "esquina")
destino = os.path.join(comun.RAIZ_REPO, "game", "Assets", "Litoral", "Art", "Propio", "Ciudad", "Esquina")
os.makedirs(fotos, exist_ok=True)
os.makedirs(destino, exist_ok=True)


def carteles():
    """Renderiza cada cartel con texto a un PNG (fondo de color y letras claras)."""
    escena = bpy.context.scene
    escena.render.engine = "BLENDER_EEVEE"
    escena.view_settings.view_transform = "Standard"
    rutas = {}
    for nombre, (t1, t2, fondo, letra, w, h) in esquina.CARTELES.items():
        for o in list(bpy.data.objects):
            bpy.data.objects.remove(o)
        mundo = bpy.data.worlds.new("Fondo_" + nombre)
        mundo.use_nodes = True
        mundo.node_tree.nodes["Background"].inputs["Color"].default_value = (*fondo, 1)
        escena.world = mundo
        ancho, alto = 4.0, 4.0 * h / w
        cam = bpy.data.objects.new("CamCartel", bpy.data.cameras.new("CamCartel"))
        cam.data.type = "ORTHO"
        cam.data.ortho_scale = ancho
        cam.location = (0, 0, 5)
        escena.collection.objects.link(cam)
        escena.camera = cam
        escena.render.resolution_x, escena.render.resolution_y = w, h
        mat = bpy.data.materials.new("Letra_" + nombre)
        mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()
        em = nt.nodes.new("ShaderNodeEmission")
        em.inputs["Color"].default_value = (*letra, 1)
        sal = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(em.outputs[0], sal.inputs["Surface"])
        for texto, tam, y in ((t1, alto * (0.5 if t2 else 0.62), alto * (0.08 if t2 else -0.02)),
                              (t2, alto * 0.2, -alto * 0.36)):
            if not texto:
                continue
            curva = bpy.data.curves.new("Texto", "FONT")
            curva.body = texto
            curva.align_x, curva.align_y = "CENTER", "CENTER"
            curva.size = tam
            ob = bpy.data.objects.new("Texto", curva)
            ob.location = (0, y, 0)
            curva.materials.append(mat)
            escena.collection.objects.link(ob)
            # achica si no entra a lo ancho
            bpy.context.view_layer.update()
            ancho_texto = ob.dimensions.x
            if ancho_texto > ancho * 0.9:
                curva.size = tam * ancho * 0.9 / ancho_texto
        ruta = os.path.join(destino, nombre + "_Color.png")
        escena.render.filepath = ruta
        bpy.ops.render.render(write_still=True)
        rutas[nombre] = ruta
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    escena.view_settings.view_transform = "AgX"
    print(f"LITORAL {len(rutas)} carteles")
    return rutas


def material_tileado(nombre, tex, tinte, rutas):
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    col = nt.nodes.new("ShaderNodeTexImage")
    col.image = bpy.data.images.load(rutas["Color"], check_existing=True)
    tin = nt.nodes.new("ShaderNodeMix")
    tin.data_type, tin.blend_type = "RGBA", "MULTIPLY"
    tin.inputs["Factor"].default_value = 1.0
    tin.inputs[7].default_value = (*tinte, 1)
    nt.links.new(col.outputs["Color"], tin.inputs[6])
    nt.links.new(tin.outputs[2], bsdf.inputs["Base Color"])
    if "Mascara" in rutas:
        m = nt.nodes.new("ShaderNodeTexImage")
        m.image = bpy.data.images.load(rutas["Mascara"], check_existing=True)
        m.image.colorspace_settings.name = "Non-Color"
        inv = nt.nodes.new("ShaderNodeMath")
        inv.operation = "SUBTRACT"
        inv.inputs[0].default_value = 1.0
        nt.links.new(m.outputs["Alpha"], inv.inputs[1])
        nt.links.new(inv.outputs[0], bsdf.inputs["Roughness"])
    if "Normal" in rutas:
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(rutas["Normal"], check_existing=True)
        n.image.colorspace_settings.name = "Non-Color"
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(n.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


comun.escena_vacia()
rutas_carteles = carteles()
biblioteca = texturas_ciudad.hornear_todas(destino, 1024)
metros = {nombre: m for nombre, (m, _) in biblioteca.items()}

descripcion = []
for nombre, (tex, tinte, lisura, metal) in esquina.MATERIALES.items():
    if tex:
        rutas = biblioteca[tex][1]
        material_tileado(nombre, tex, tinte, rutas)
        descripcion.append({"nombre": nombre, "color": list(tinte), "lisura": 0.5, "metal": metal, "alfa": 1.0,
                            "tex_color": os.path.basename(rutas["Color"]),
                            "tex_normal": os.path.basename(rutas["Normal"]),
                            "tex_mascara": os.path.basename(rutas["Mascara"])})
    else:
        comun.material(nombre, tinte, 1.0 - lisura, metal=metal)
        descripcion.append({"nombre": nombre, "color": list(tinte), "lisura": lisura, "metal": metal, "alfa": 1.0})
for nombre, ruta in rutas_carteles.items():
    material_tileado(nombre, None, (1, 1, 1), {"Color": ruta})
    descripcion.append({"nombre": nombre, "color": [1, 1, 1], "lisura": 0.35, "metal": 0.0, "alfa": 1.0,
                        "tex_color": os.path.basename(ruta)})

col = comun.coleccion("Esquina")
objetos = esquina.construir(col, metros)
total = sum(comun.triangulos(o) for o in objetos)
print(f"LITORAL triangulos de la esquina: {total}")
for o in objetos:
    print(f"LITORAL   {o.name}: {comun.triangulos(o)}")

# Fotos de control desde la calle
estudio.armar()
bpy.data.objects.remove(bpy.data.objects["Plane"]) if "Plane" in bpy.data.objects else None
for o in list(bpy.data.objects):
    if o.type == "MESH" and o.name not in col.objects:
        bpy.data.objects.remove(o)
escena = bpy.context.scene
escena.render.engine = "BLENDER_EEVEE"
escena.render.resolution_x, escena.render.resolution_y = 1600, 900
for attr, val in (("taa_render_samples", 64), ("use_raytracing", True), ("use_shadows", True)):
    if hasattr(escena.eevee, attr):
        setattr(escena.eevee, attr, val)
escena.view_settings.look = "AgX - Medium High Contrast"
tomas = [
    ("01-esquina-kiosco", (-3.0, -6.5, 1.7), (9.0, 9.0, 3.0), 24),
    ("02-por-la-vereda", (6.2, 30.0, 1.65), (6.0, 8.0, 2.2), 28),
    ("03-desde-la-calle", (-20.0, -1.5, 1.6), (12.0, 6.5, 3.0), 30),
    ("04-alto", (-16.0, -18.0, 14.0), (5.0, 5.0, 0.0), 28),
    ("05-casa-antigua", (24.0, 1.0, 1.7), (24.5, 8.0, 2.7), 30),
    ("06-otra-esquina", (6.0, 6.0, 1.7), (-9.0, -9.0, 3.0), 28),
]
cam = escena.camera
for nombre, ubic, obj, lente in tomas:
    cam.data.lens = lente
    cam.location = Vector(ubic)
    cam.rotation_euler = (Vector(obj) - cam.location).to_track_quat("-Z", "Y").to_euler()
    escena.render.filepath = os.path.join(fotos, nombre + ".png")
    bpy.ops.render.render(write_still=True)
print(f"LITORAL {len(tomas)} fotos en {fotos}")

# Exportación a Unity
raiz = bpy.data.objects.new("Esquina", None)
col.objects.link(raiz)
ref = bpy.data.objects.new("Referencia", None)
ref.location = (10, 0, 0)
col.objects.link(ref)
for o in objetos + [ref]:
    o.parent = raiz
for o in bpy.context.view_layer.objects:
    o.select_set(o.name in col.objects)
bpy.ops.export_scene.fbx(
    filepath=os.path.join(destino, "Esquina.fbx"), use_selection=True,
    object_types={"EMPTY", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False,
    path_mode="STRIP", embed_textures=False)
horneado.guardar_json(os.path.join(destino, "Esquina_Materiales.json"), {"materiales": descripcion})
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(fotos, "esquina.blend"))
print(f"LITORAL exportado a {destino}")
