# El barrio de prueba (H2.1) de punta a punta: carteles, textura de pasto, modelo, fotos de control y
# exportación a Unity. Comparte texturas y materiales con la esquina (tiene que estar generada antes).
# Uso: blender -b --factory-startup --python barrio.py -- <carpeta_fotos> [--sin-fotos]
import math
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
import rotulos  # noqa: E402
import texturas_ciudad  # noqa: E402

args = comun.argumentos()
fotos = args[0] if args and not args[0].startswith("--") else os.path.join(comun.RAIZ_REPO, "builds", "arte", "barrio")
sin_fotos = "--sin-fotos" in args
CARPETA_UNITY = "Assets/Litoral/Art/Propio/Ciudad"
destino = os.path.join(comun.RAIZ_REPO, "game", *CARPETA_UNITY.split("/"), "Barrio")
origen_esquina = os.path.join(comun.RAIZ_REPO, "game", *CARPETA_UNITY.split("/"), "Esquina")
os.makedirs(fotos, exist_ok=True)
os.makedirs(destino, exist_ok=True)
if not os.path.exists(os.path.join(origen_esquina, "Ciudad_Asfalto_Color.png")):
    raise SystemExit("Falta la esquina: correr antes tools/modelar.ps1 -Que esquina")

bm.registrar_materiales()
comun.escena_vacia()
rutas_carteles = rotulos.carteles(destino, bm.CARTELES_BARRIO)
propias = texturas_ciudad.hornear_todas(destino, 1024, solo=["Pasto"])
metros = {nombre: m for nombre, (m, _) in texturas_ciudad.RECETAS.items()}


def rutas_textura(tex):
    """Rutas en disco y nombres para el JSON: las propias del barrio, relativas; las de la esquina, con la ruta de Unity."""
    if tex in propias:
        rutas = propias[tex][1]
        return rutas, {k: os.path.basename(v) for k, v in rutas.items()}
    rutas = {k: os.path.join(origen_esquina, f"Ciudad_{tex}_{k}.png") for k in ("Color", "Normal", "Mascara")}
    return rutas, {k: f"{CARPETA_UNITY}/Esquina/Ciudad_{tex}_{k}.png" for k in rutas}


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
carteles = {n: (os.path.join(origen_esquina, n + "_Color.png"), f"{CARPETA_UNITY}/Esquina/{n}_Color.png")
            for n in ("Cartel_Kiosco", "Cartel_Almacen")}
carteles.update({n: (ruta, os.path.basename(ruta)) for n, ruta in rutas_carteles.items()})
for nombre, (ruta, ruta_json) in carteles.items():
    rotulos.material_tileado(nombre, None, (1, 1, 1), {"Color": ruta})
    descripcion.append({"nombre": nombre, "color": [1, 1, 1], "lisura": 0.35, "metal": 0.0, "alfa": 1.0,
                        "tex_color": ruta_json})

# ---------------------------------------------------------------- modelo
rng = random.Random(21)
col = comun.coleccion("Barrio")
bm.suelo(col, metros)
bm.costanera(col, metros, rng)
bm.puente(col, metros)
_, marcas = bm.manzanas(col, metros, rng)
bm.faroles_y_arboles(col, metros, rng)
bm.relleno(col, metros, rng)
bm.invisibles(col)
objetos = list(col.objects)
total = sum(comun.triangulos(o) for o in objetos)
print(f"LITORAL triangulos del barrio: {total}")
for o in sorted(objetos, key=comun.triangulos, reverse=True)[:12]:
    print(f"LITORAL   {o.name}: {comun.triangulos(o)}")

vacios = []
for nombre, pos in bm.marcas_fijas() + marcas:
    e = bpy.data.objects.new("Marca_" + nombre, None)
    e.location = pos
    col.objects.link(e)
    vacios.append(e)
print(f"LITORAL marcas: {', '.join(e.name for e in vacios)}")

# ---------------------------------------------------------------- fotos de control
if not sin_fotos:
    estudio.armar()
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o.name not in col.objects:
            bpy.data.objects.remove(o)
    for o in col.objects:
        if o.name.startswith("Invisible_"):
            o.hide_render = True
    agua_col = comun.coleccion("Solo_fotos")
    bpy.ops.mesh.primitive_plane_add(size=1, location=(1500, 200, bm.Z_AGUA))
    agua = bpy.context.active_object
    agua.scale = (2100, 3000, 1)
    for c in agua.users_collection:
        c.objects.unlink(agua)
    agua_col.objects.link(agua)
    agua.data.materials.append(bpy.data.materials["Ciudad_Agua"])
    escena = bpy.context.scene
    escena.render.engine = "BLENDER_EEVEE"
    escena.render.resolution_x, escena.render.resolution_y = 1600, 900
    for attr, val in (("taa_render_samples", 32), ("use_raytracing", False), ("use_shadows", True)):
        if hasattr(escena.eevee, attr):
            setattr(escena.eevee, attr, val)
    escena.view_settings.look = "AgX - Medium High Contrast"
    cam = escena.camera
    cam.data.clip_end = 4000
    yc = (bm.PEATONAL[0] + bm.PEATONAL[1]) / 2
    tomas = [
        ("01-desde-el-puente", (bm.ENTRADA_X, 401, 9.0), (bm.X_AVENIDA, 330, 8.0), 30),
        ("02-la-peatonal", (30, yc, 1.7), (200, yc, 3.0), 28),
        ("03-el-monumento", (bm.X_BARRANCA - 30, yc - 40, 1.7), (bm.X_PARQUE + 26, yc, 14.0), 24),
        ("04-la-costanera", (bm.X_PASEO + 6, 20, bm.Z_PASEO + 1.7), (bm.X_PASEO, 300, -2.0), 28),
        ("05-una-calle", (97.5, 20, 1.7), (97.5, 200, 4.0), 30),
        ("06-el-banco", (150, 186, 1.7), (150, 205, 5.0), 26),
        ("07-de-arriba", (-120, -160, 260.0), (220, 210, 0.0), 32),
    ]
    for nombre, ubic, obj, lente in tomas:
        cam.data.lens = lente
        cam.location = Vector(ubic)
        cam.rotation_euler = (Vector(obj) - cam.location).to_track_quat("-Z", "Y").to_euler()
        escena.render.filepath = os.path.join(fotos, nombre + ".png")
        bpy.ops.render.render(write_still=True)
    # plano visto desde arriba, para comparar con la maqueta
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 520
    cam.location = Vector((240, 200, 400))
    cam.rotation_euler = (0, 0, 0)
    escena.render.resolution_x, escena.render.resolution_y = 1200, 1200
    escena.render.filepath = os.path.join(fotos, "08-plano.png")
    bpy.ops.render.render(write_still=True)
    print(f"LITORAL fotos en {fotos}")
    bpy.data.objects.remove(agua)

# ---------------------------------------------------------------- exportación a Unity
raiz = bpy.data.objects.new("Barrio", None)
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
    filepath=os.path.join(destino, "Barrio.fbx"), use_selection=True,
    object_types={"EMPTY", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False,
    path_mode="STRIP", embed_textures=False)
horneado.guardar_json(os.path.join(destino, "Barrio_Materiales.json"), {"materiales": descripcion})
print(f"LITORAL exportado a {destino}")
