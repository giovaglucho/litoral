# Furgón del reducidor de punta a punta: modelo, desgaste horneado, fotos de control y exportación a Unity.
# Uso: blender -b --factory-startup --python furgon.py -- <carpeta_fotos> [--sin-horneado]
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))

import bpy  # noqa: E402

import comun  # noqa: E402
import estudio  # noqa: E402
import furgon_utilitario  # noqa: E402
import horneado  # noqa: E402

args = comun.argumentos()
fotos = args[0] if args else os.path.join(comun.RAIZ_REPO, "builds", "arte", "furgon")
hornear = "--sin-horneado" not in args
destino = os.path.join(comun.RAIZ_REPO, "game", "Assets", "Litoral", "Art", "Propio", "Vehiculos", "Furgon")
os.makedirs(fotos, exist_ok=True)
os.makedirs(destino, exist_ok=True)

comun.escena_vacia()
col = comun.coleccion("Furgon")
carroceria, objetos = furgon_utilitario.construir(col)
rutas = None

if hornear:
    horneado.preparar_cycles()
    horneado.desplegar_uv(carroceria)
    rutas = horneado.hornear(carroceria, destino, "Furgon_Carroceria", 2048)
    print("LITORAL texturas horneadas")
    final = horneado.material_horneado("Furgon_Carroceria", rutas)
    me = carroceria.data
    for p in me.polygons:
        p.material_index = 0
    me.materials.clear()
    me.materials.append(final)

total = sum(comun.triangulos(o) for o in objetos)
print(f"LITORAL triangulos del furgon: {total}")

estudio.armar()
estudio.vistas(fotos, objetivo=(-0.7, 0, 0.9), distancia=8.4)
estudio.detalle(fotos, "detalle-mesa.png", (-6.0, -2.4, 1.6), (-2.6, 0, 0.8), lente=40)
estudio.detalle(fotos, "detalle-frente.png", (5.2, 2.6, 1.4), (1.2, 0, 0.9), lente=45)

raiz = bpy.data.objects.new("Furgon", None)
col.objects.link(raiz)
for o in objetos:
    o.parent = raiz
for o in bpy.context.view_layer.objects:
    o.select_set(o.name in col.objects)
bpy.ops.export_scene.fbx(
    filepath=os.path.join(destino, "Furgon.fbx"), use_selection=True,
    object_types={"EMPTY", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
    add_leaf_bones=False, path_mode="STRIP", embed_textures=False)
mats = {}
for o in objetos:
    for s in o.material_slots:
        mats[s.material.name] = s.material
datos = [horneado.describir_material(m, rutas if m.name == "Furgon_Carroceria" else None) for m in mats.values()]
horneado.guardar_json(os.path.join(destino, "Furgon_Materiales.json"), {"materiales": datos})
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(fotos, "furgon.blend"))
print(f"LITORAL exportado a {destino}")
print("LITORAL listo")
