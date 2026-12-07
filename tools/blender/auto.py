# Auto de gama baja de punta a punta: modelo, desgaste horneado, fotos de control y exportación a Unity.
# Uso: blender -b --factory-startup --python auto.py -- <carpeta_fotos> [--sin-horneado]
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))

import bpy  # noqa: E402

import auto_gama_baja  # noqa: E402
import comun  # noqa: E402
import estudio  # noqa: E402
import horneado  # noqa: E402

args = comun.argumentos()
fotos = args[0] if args else os.path.join(comun.RAIZ_REPO, "builds", "arte", "auto")
hornear = "--sin-horneado" not in args
destino = os.path.join(comun.RAIZ_REPO, "game", "Assets", "Litoral", "Art", "Propio", "Vehiculos", "AutoGamaBaja")
os.makedirs(fotos, exist_ok=True)
os.makedirs(destino, exist_ok=True)

comun.escena_vacia()
col = comun.coleccion("AutoGamaBaja")
objetos = auto_gama_baja.construir(col)
carroceria = bpy.data.objects["Carroceria"]

if hornear:
    horneado.preparar_cycles()
    horneado.desplegar_uv(carroceria)
    rutas = horneado.hornear(carroceria, destino, "AutoGamaBaja_Carroceria", 2048)
    print("LITORAL texturas horneadas")
    # Carrocería final: un material con las texturas + el vidrio
    vidrio = carroceria.material_slots[auto_gama_baja.VIDRIO].material
    final = horneado.material_horneado("Auto_Carroceria", rutas)
    me = carroceria.data
    for p in me.polygons:
        p.material_index = 1 if p.material_index == auto_gama_baja.VIDRIO else 0
    me.materials.clear()
    me.materials.append(final)
    me.materials.append(vidrio)

total = sum(comun.triangulos(o) for o in objetos)
print(f"LITORAL triangulos del auto: {total}")

# Fotos de control
estudio.armar()
estudio.vistas(fotos)
estudio.detalle(fotos, "detalle-costado.png", (-0.6, 3.2, 0.75), (-0.6, 0, 0.55), lente=50)
estudio.detalle(fotos, "detalle-cola.png", (-4.2, -1.6, 1.1), (-1.6, 0, 0.6), lente=55)

# Exportación a Unity: FBX + descripción de materiales
if hornear:
    raiz = bpy.data.objects.new("AutoGamaBaja", None)
    col.objects.link(raiz)
    for o in objetos:
        o.parent = raiz
    for o in bpy.context.view_layer.objects:
        o.select_set(o.name in col.objects)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(destino, "AutoGamaBaja.fbx"), use_selection=True,
        object_types={"EMPTY", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
        add_leaf_bones=False, path_mode="STRIP", embed_textures=False)
    mats = {}
    for o in objetos:
        for s in o.material_slots:
            mats[s.material.name] = s.material
    datos = [horneado.describir_material(m, rutas if m.name == "Auto_Carroceria" else None)
             for m in mats.values()]
    horneado.guardar_json(os.path.join(destino, "AutoGamaBaja_Materiales.json"), {"materiales": datos})
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(fotos, "auto.blend"))
    print(f"LITORAL exportado a {destino}")
print("LITORAL listo")
