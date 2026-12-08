# El Parador (H3.2) de punta a punta: carteles, texturas propias (ripio y chapa acanalada), modelo, fotos de
# control y exportación a Unity. Comparte texturas y materiales con la esquina y el barrio (tienen que estar
# generados antes).
# Uso: blender -b --factory-startup --python parador.py -- <carpeta_fotos> [--sin-fotos]
import os
import random
import sys

sys.path.insert(0, os.path.dirname(__file__))

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import barrio_modelo as bm  # noqa: E402
import comun  # noqa: E402
import esquina  # noqa: E402
import estudio  # noqa: E402
import horneado  # noqa: E402
import parador_modelo as pm  # noqa: E402
import rotulos  # noqa: E402
import texturas_ciudad  # noqa: E402

args = comun.argumentos()
fotos = args[0] if args and not args[0].startswith("--") else os.path.join(comun.RAIZ_REPO, "builds", "arte", "parador")
sin_fotos = "--sin-fotos" in args
CIUDAD = "Assets/Litoral/Art/Propio/Ciudad"
CARPETA_UNITY = "Assets/Litoral/Art/Propio/Cordon"
destino = os.path.join(comun.RAIZ_REPO, "game", *CARPETA_UNITY.split("/"), "Parador")
origen_esquina = os.path.join(comun.RAIZ_REPO, "game", *CIUDAD.split("/"), "Esquina")
origen_barrio = os.path.join(comun.RAIZ_REPO, "game", *CIUDAD.split("/"), "Barrio")
os.makedirs(fotos, exist_ok=True)
os.makedirs(destino, exist_ok=True)
for falta, carpeta, archivo in (("esquina", origen_esquina, "Ciudad_Asfalto_Color.png"),
                                ("barrio", origen_barrio, "Ciudad_Pasto_Color.png")):
    if not os.path.exists(os.path.join(carpeta, archivo)):
        raise SystemExit(f"Falta {falta}: correr antes tools/modelar.ps1 -Que {falta}")

bm.registrar_materiales()
pm.registrar_materiales()
comun.escena_vacia()
rutas_carteles = rotulos.carteles(destino, pm.CARTELES_PARADOR)
propias = texturas_ciudad.hornear_todas(destino, 1024, solo=["Ripio", "ChapaAcanalada"])
metros = {nombre: m for nombre, (m, _) in texturas_ciudad.RECETAS.items()}


def rutas_textura(tex):
    """Rutas en disco y nombres para el JSON: las propias del Parador, relativas; las demás, con la ruta de Unity."""
    if tex in propias:
        rutas = propias[tex][1]
        return rutas, {k: os.path.basename(v) for k, v in rutas.items()}
    carpeta, sub = (origen_barrio, "Barrio") if tex == "Pasto" else (origen_esquina, "Esquina")
    rutas = {k: os.path.join(carpeta, f"Ciudad_{tex}_{k}.png") for k in ("Color", "Normal", "Mascara")}
    return rutas, {k: f"{CIUDAD}/{sub}/Ciudad_{tex}_{k}.png" for k in rutas}


descripcion = []
for nombre, (tex, tinte, lisura, metal) in esquina.MATERIALES.items():
    if tex:
        rutas, json_rutas = rutas_textura(tex)
        rotulos.material_tileado(nombre, tex, tinte, rutas)
        descripcion.append({"nombre": nombre, "color": list(tinte), "lisura": 0.5, "metal": metal, "alfa": 1.0,
                            "tex_color": json_rutas["Color"], "tex_normal": json_rutas["Normal"],
                            "tex_mascara": json_rutas["Mascara"]})
    else:
        comun.material(nombre, tinte, 1.0 - lisura, metal=metal)
        descripcion.append({"nombre": nombre, "color": list(tinte), "lisura": lisura, "metal": metal, "alfa": 1.0})
for nombre, ruta in rutas_carteles.items():
    rotulos.material_tileado(nombre, None, (1, 1, 1), {"Color": ruta})
    if nombre.startswith("Neon_"):
        # que en las fotos de control también brille
        mat = bpy.data.materials[nombre]
        bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        img = next((n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE"), None)
        if bsdf and img and "Emission Color" in bsdf.inputs:
            mat.node_tree.links.new(img.outputs["Color"], bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = 4.0
    descripcion.append({"nombre": nombre, "color": [1, 1, 1], "lisura": 0.35, "metal": 0.0, "alfa": 1.0,
                        "tex_color": os.path.basename(ruta)})

# ---------------------------------------------------------------- modelo
rng = random.Random(32)
col = comun.coleccion("Parador")
marcas = pm.todo(col, metros, rng)
objetos = list(col.objects)
total = sum(comun.triangulos(o) for o in objetos)
print(f"LITORAL triangulos del parador: {total}")
for o in sorted(objetos, key=comun.triangulos, reverse=True)[:12]:
    print(f"LITORAL   {o.name}: {comun.triangulos(o)}")
usados = {m.name for o in objetos if o.type == "MESH" for m in o.data.materials if m}
faltan = sorted(n for n in usados if n not in {d["nombre"] for d in descripcion} and n != "Invisible")
if faltan:
    raise SystemExit(f"LITORAL materiales sin describir: {faltan}")

vacios = []
for nombre, pos in marcas:
    e = bpy.data.objects.new("Marca_" + nombre, None)
    e.location = pos
    col.objects.link(e)
    vacios.append(e)
print(f"LITORAL marcas: {len(vacios)}")

# ---------------------------------------------------------------- fotos de control
if not sin_fotos:
    estudio.armar()
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o.name not in col.objects:
            bpy.data.objects.remove(o)
    for o in col.objects:
        if o.name.startswith("Invisible_"):
            o.hide_render = True
    escena = bpy.context.scene
    escena.render.engine = "BLENDER_EEVEE"
    escena.render.resolution_x, escena.render.resolution_y = 1600, 900
    for attr, val in (("taa_render_samples", 32), ("use_raytracing", False), ("use_shadows", True)):
        if hasattr(escena.eevee, attr):
            setattr(escena.eevee, attr, val)
    escena.view_settings.look = "AgX - Medium High Contrast"
    cam = escena.camera
    cam.data.clip_end = 4000
    xb = (pm.PUERTA_FRENTE[0] + pm.PUERTA_FRENTE[1]) / 2
    tomas = [
        ("01-desde-la-ruta", (8.0, -9.0, 1.7), (50.0, 34.0, 4.0), 26),
        ("02-el-arco", ((pm.ARCO[0] + pm.ARCO[1]) / 2, -14.0, 2.2), ((pm.ARCO[0] + pm.ARCO[1]) / 2, 20.0, 4.0), 30),
        ("03-la-galeria", (xb - 14.0, 18.0, 1.7), (xb + 6.0, 30.0, 3.0), 26),
        ("04-el-salon", (36.0, 31.5, 1.7), (50.0, 42.0, 1.6), 20),
        ("05-la-barra", (47.0, 33.5, 1.7), (42.0, 43.0, 1.5), 22),
        ("06-la-timba", (59.5, 31.5, 1.8), (65.0, 41.0, 1.0), 20),
        ("07-las-piezas", (60.0, 12.0, 1.7), (76.0, 30.0, 2.4), 26),
        ("08-el-patio", (60.0, 56.0, 1.7), (95.0, 52.0, 5.0), 26),
        ("09-de-arriba", (-40.0, -60.0, 70.0), (50.0, 30.0, 0.0), 30),
    ]
    # adentro no entra el sol: las luces de las marcas, como en el juego
    for nombre, pos in marcas:
        if "_Luz_" in nombre:
            luz = bpy.data.lights.new(nombre, "POINT")
            luz.energy = 900 if "Timba" not in nombre else 600
            luz.color = (1.0, 0.25, 0.18) if "Timba" in nombre else (1.0, 0.78, 0.5)
            luz.shadow_soft_size = 0.3
            o = bpy.data.objects.new("Foto_" + nombre, luz)
            o.location = pos
            bpy.context.scene.collection.objects.link(o)
    for nombre, ubic, obj, lente in tomas:
        cam.data.lens = lente
        cam.location = Vector(ubic)
        cam.rotation_euler = (Vector(obj) - cam.location).to_track_quat("-Z", "Y").to_euler()
        escena.render.filepath = os.path.join(fotos, nombre + ".png")
        bpy.ops.render.render(write_still=True)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 130
    cam.location = Vector((48, 25, 200))
    cam.rotation_euler = (0, 0, 0)
    escena.render.resolution_x, escena.render.resolution_y = 1200, 1200
    escena.render.filepath = os.path.join(fotos, "10-plano.png")
    bpy.ops.render.render(write_still=True)
    print(f"LITORAL fotos en {fotos}")

# ---------------------------------------------------------------- exportación a Unity
raiz = bpy.data.objects.new("Parador", None)
col.objects.link(raiz)
ref = bpy.data.objects.new("Referencia", None)
ref.location = (10, 0, 0)
col.objects.link(ref)
for o in list(col.objects):
    if o is not raiz:
        o.parent = raiz
for o in bpy.context.view_layer.objects:
    o.select_set(o.name in col.objects)
bpy.ops.export_scene.fbx(
    filepath=os.path.join(destino, "Parador.fbx"), use_selection=True,
    object_types={"EMPTY", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False,
    path_mode="STRIP", embed_textures=False)
horneado.guardar_json(os.path.join(destino, "Parador_Materiales.json"), {"materiales": descripcion})
print(f"LITORAL exportado a {destino}")
