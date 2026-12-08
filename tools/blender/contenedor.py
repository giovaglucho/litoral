# Contenedor de basura municipal verde (diseño propio, sin escudos ni marcas): el que se revisa en la vereda.
# Ejes de Blender: X a lo largo, Y fondo (el frente mira a -Y), Z arriba. Origen en el piso, en el centro.
# Uso: blender -b --factory-startup --python contenedor.py -- <carpeta_fotos>
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))

import bmesh  # noqa: E402
import bpy  # noqa: E402

import comun  # noqa: E402
import estudio  # noqa: E402
import horneado  # noqa: E402

args = comun.argumentos()
fotos = args[0] if args else os.path.join(comun.RAIZ_REPO, "builds", "arte", "contenedor")
destino = os.path.join(comun.RAIZ_REPO, "game", "Assets", "Litoral", "Art", "Propio", "Ciudad", "Contenedor")
os.makedirs(fotos, exist_ok=True)
os.makedirs(destino, exist_ok=True)

LARGO = 1.6
FONDO = 1.05
ALTO = 1.18
Z_BASE = 0.2

comun.escena_vacia()
col = comun.coleccion("Contenedor")
verde = comun.material("Contenedor_Verde", (0.05, 0.22, 0.09), 0.55)
comun.suciedad_abajo(verde, altura=0.6)
verde_osc = comun.material("Contenedor_Tapa", (0.035, 0.15, 0.06), 0.5)
goma = comun.material("Contenedor_Goma", (0.025, 0.025, 0.025), 0.85)
metal = comun.material("Contenedor_Metal", (0.42, 0.42, 0.4), 0.45, metal=0.8)
reflectivo = comun.material("Contenedor_Reflectivo", (0.85, 0.8, 0.7), 0.35)

objetos = []

# Cuerpo: un poco más angosto abajo (se apilan), hueco arriba.
bm = bmesh.new()
abajo = [(-LARGO / 2 + 0.06, -FONDO / 2 + 0.06), (LARGO / 2 - 0.06, -FONDO / 2 + 0.06),
         (LARGO / 2 - 0.06, FONDO / 2 - 0.06), (-LARGO / 2 + 0.06, FONDO / 2 - 0.06)]
arriba = [(-LARGO / 2, -FONDO / 2), (LARGO / 2, -FONDO / 2), (LARGO / 2, FONDO / 2), (-LARGO / 2, FONDO / 2)]
vb = [bm.verts.new((x, y, Z_BASE)) for x, y in abajo]
va = [bm.verts.new((x, y, ALTO)) for x, y in arriba]
bm.faces.new(list(reversed(vb)))
for k in range(4):
    k1 = (k + 1) % 4
    bm.faces.new((vb[k], vb[k1], va[k1], va[k]))
# borde superior engrosado (labio)
comun.caja(bm, (0, -FONDO / 2 - 0.025, ALTO - 0.04), (LARGO + 0.04, 0.06, 0.08), 0, 0.01)
comun.caja(bm, (0, FONDO / 2 + 0.025, ALTO - 0.04), (LARGO + 0.04, 0.06, 0.08), 0, 0.01)
comun.caja(bm, (-LARGO / 2 - 0.025, 0, ALTO - 0.04), (0.06, FONDO + 0.08, 0.08), 0, 0.01)
comun.caja(bm, (LARGO / 2 + 0.025, 0, ALTO - 0.04), (0.06, FONDO + 0.08, 0.08), 0, 0.01)
# nervios del frente y del costado
for x in (-0.45, 0.0, 0.45):
    comun.caja(bm, (x, -FONDO / 2 + 0.02, 0.68), (0.07, 0.05, 0.8), 0, 0.012)
for y in (-0.22, 0.22):
    comun.caja(bm, (LARGO / 2 - 0.02, y, 0.68), (0.05, 0.07, 0.8), 0, 0.012)
    comun.caja(bm, (-LARGO / 2 + 0.02, y, 0.68), (0.05, 0.07, 0.8), 0, 0.012)
cuerpo = comun.objeto_desde_bmesh("Cuerpo", bm, [verde], col, suave_angulo=35)
objetos.append(cuerpo)

# Tapa: dos hojas, la de adelante un poco abierta (se ve que se revisa).
for nombre, y0, angulo in (("Tapa_atras", 0.0, 0.0), ("Tapa_adelante", -FONDO / 2 - 0.04, 14.0)):
    bm = bmesh.new()
    comun.caja(bm, (0, FONDO / 4 + 0.02, 0.03), (LARGO + 0.06, FONDO / 2 + 0.04, 0.05), 0, 0.015)
    for x in (-0.5, 0.0, 0.5):
        comun.caja(bm, (x, FONDO / 4 + 0.02, 0.065), (0.08, FONDO / 2 - 0.05, 0.025), 0, 0.006)
    tapa = comun.objeto_desde_bmesh(nombre, bm, [verde_osc], col, suave_angulo=35)
    if nombre == "Tapa_adelante":
        # gira sobre la bisagra del medio: queda levantada hacia adelante
        tapa.rotation_euler = (math.radians(angulo), 0, math.pi)
        tapa.location = (0, 0.0, ALTO + 0.01)
    else:
        tapa.location = (0, 0.0, ALTO + 0.01)
    objetos.append(tapa)

# Manijas (caño) a los costados y franja reflectiva adelante.
bm = bmesh.new()
for x in (-LARGO / 2 - 0.09, LARGO / 2 + 0.09):
    comun.caja(bm, (x, 0, 0.95), (0.04, FONDO * 0.7, 0.04), 0, 0.01)
    for y in (-FONDO * 0.33, FONDO * 0.33):
        comun.caja(bm, ((x + (0.05 if x < 0 else -0.05)), y, 0.95), (0.1, 0.04, 0.04), 0)
comun.caja(bm, (0, -FONDO / 2 - 0.12, 1.05), (0.9, 0.04, 0.04), 0, 0.01)
for x in (-0.45, 0.45):
    comun.caja(bm, (x, -FONDO / 2 - 0.08, 1.05), (0.04, 0.1, 0.04), 0)
manijas = comun.objeto_desde_bmesh("Manijas", bm, [metal], col)
objetos.append(manijas)

bm = bmesh.new()
comun.caja(bm, (-0.62, -FONDO / 2 - 0.005, 0.95), (0.2, 0.01, 0.08), 0)
comun.caja(bm, (0.62, -FONDO / 2 - 0.005, 0.95), (0.2, 0.01, 0.08), 0)
franja = comun.objeto_desde_bmesh("Reflectivos", bm, [reflectivo], col)
objetos.append(franja)

# Ruedas (cuatro, chicas) con su soporte.
bm = bmesh.new()
for x in (-LARGO / 2 + 0.2, LARGO / 2 - 0.2):
    for y in (-FONDO / 2 + 0.2, FONDO / 2 - 0.2):
        comun.torno(bm, [(0.0, -0.03), (0.09, -0.03), (0.1, 0.0), (0.09, 0.03), (0.0, 0.03)], 14, (x, y, 0.1), eje="Y")
ruedas = comun.objeto_desde_bmesh("Ruedas", bm, [goma], col, suave_angulo=50)
objetos.append(ruedas)
bm = bmesh.new()
for x in (-LARGO / 2 + 0.2, LARGO / 2 - 0.2):
    for y in (-FONDO / 2 + 0.2, FONDO / 2 - 0.2):
        comun.caja(bm, (x, y, 0.17), (0.05, 0.1, 0.07), 0)
soportes = comun.objeto_desde_bmesh("Soportes", bm, [metal], col)
objetos.append(soportes)

ref = bpy.data.objects.new("Referencia", None)
ref.location = (1.0, 0.0, 0.0)
col.objects.link(ref)

total = sum(comun.triangulos(o) for o in objetos)
print(f"LITORAL triangulos del contenedor: {total}")

estudio.armar()
estudio.vistas(fotos, objetivo=(0, 0, 0.6), distancia=4.2)

raiz = bpy.data.objects.new("Contenedor", None)
col.objects.link(raiz)
for o in objetos + [ref]:
    o.parent = raiz
for o in bpy.context.view_layer.objects:
    o.select_set(o.name in col.objects)
bpy.ops.export_scene.fbx(
    filepath=os.path.join(destino, "Contenedor.fbx"), use_selection=True,
    object_types={"EMPTY", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
    add_leaf_bones=False, path_mode="STRIP", embed_textures=False)
mats = {}
for o in objetos:
    for s in o.material_slots:
        mats[s.material.name] = s.material
horneado.guardar_json(os.path.join(destino, "Contenedor_Materiales.json"),
                      {"materiales": [horneado.describir_material(m) for m in mats.values()]})
print(f"LITORAL exportado a {destino}")
print("LITORAL listo")
