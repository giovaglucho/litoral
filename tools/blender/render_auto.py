# Arma el auto de gama baja y saca 8 vistas girando alrededor (EEVEE).
# Uso: blender -b --factory-startup --python render_auto.py -- <carpeta_salida>
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import auto_gama_baja  # noqa: E402
import comun  # noqa: E402

salida = comun.argumentos()[0] if comun.argumentos() else os.path.join(comun.RAIZ_REPO, "builds", "arte", "auto")
os.makedirs(salida, exist_ok=True)

escena = comun.escena_vacia()
col = comun.coleccion("Auto")
objetos = auto_gama_baja.construir(col)
total = sum(comun.triangulos(o) for o in objetos)
print(f"LITORAL triangulos del auto: {total}")
for o in objetos:
    print(f"LITORAL   {o.name}: {comun.triangulos(o)}")

# --- Piso: asfalto gastado
piso_col = comun.coleccion("Escenario")
bpy.ops.mesh.primitive_plane_add(size=60)
piso = bpy.context.active_object
for c in piso.users_collection:
    c.objects.unlink(piso)
piso_col.objects.link(piso)
asfalto = comun.material("Asfalto", (0.055, 0.053, 0.05), 0.9)
nt = asfalto.node_tree
ruido = nt.nodes.new("ShaderNodeTexNoise")
ruido.inputs["Scale"].default_value = 60
ruido.inputs["Detail"].default_value = 10
rampa = nt.nodes.new("ShaderNodeValToRGB")
rampa.color_ramp.elements[0].color = (0.035, 0.034, 0.032, 1)
rampa.color_ramp.elements[1].color = (0.09, 0.088, 0.083, 1)
nt.links.new(ruido.outputs["Fac"], rampa.inputs["Fac"])
nt.links.new(rampa.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
piso.data.materials.append(asfalto)

# --- Luz: cielo de tarde y sol bajo
mundo = bpy.data.worlds.new("Cielo")
escena.world = mundo
mundo.use_nodes = True
fondo = mundo.node_tree.nodes["Background"]
wn = mundo.node_tree
coord = wn.nodes.new("ShaderNodeTexCoord")
sep = wn.nodes.new("ShaderNodeSeparateXYZ")
cielo = wn.nodes.new("ShaderNodeValToRGB")
els = cielo.color_ramp.elements
els[0].position, els[0].color = 0.47, (0.16, 0.15, 0.14, 1)
els[1].position, els[1].color = 0.75, (0.25, 0.42, 0.75, 1)
horizonte = els.new(0.505)
horizonte.color = (0.95, 0.85, 0.72, 1)
mapa = wn.nodes.new("ShaderNodeMapRange")
mapa.inputs["From Min"].default_value = -1.0
wn.links.new(coord.outputs["Generated"], sep.inputs[0])
wn.links.new(sep.outputs["Z"], mapa.inputs["Value"])
wn.links.new(mapa.outputs["Result"], cielo.inputs["Fac"])
wn.links.new(cielo.outputs["Color"], fondo.inputs["Color"])
fondo.inputs["Strength"].default_value = 0.9
sol_data = bpy.data.lights.new("Sol", "SUN")
sol_data.energy = 4.0
sol_data.angle = math.radians(1.5)
sol_data.color = (1.0, 0.93, 0.82)
sol = bpy.data.objects.new("Sol", sol_data)
sol.rotation_euler = (math.radians(50), 0, math.radians(35))
piso_col.objects.link(sol)

# --- Render
escena.render.engine = "BLENDER_EEVEE"
escena.render.resolution_x = 1280
escena.render.resolution_y = 720
escena.render.film_transparent = False
try:
    escena.view_settings.view_transform = "AgX"
    escena.view_settings.look = "AgX - Medium High Contrast"
except TypeError:
    pass
ee = escena.eevee
for attr, val in (("taa_render_samples", 64), ("use_raytracing", True), ("use_shadows", True)):
    if hasattr(ee, attr):
        setattr(ee, attr, val)

cam_data = bpy.data.cameras.new("Camara")
cam_data.lens = 45
cam = bpy.data.objects.new("Camara", cam_data)
piso_col.objects.link(cam)
escena.camera = cam
objetivo = Vector((0, 0, 0.62))

for k in range(8):
    ang = math.radians(30 + 45 * k)
    dist = 6.6
    alto = 1.55 if k % 2 == 0 else 2.4
    cam.location = Vector((dist * math.cos(ang), dist * math.sin(ang), alto))
    direccion = objetivo - cam.location
    cam.rotation_euler = direccion.to_track_quat("-Z", "Y").to_euler()
    escena.render.filepath = os.path.join(salida, f"vista-{k + 1:02d}.png")
    bpy.ops.render.render(write_still=True)
    print(f"LITORAL vista {k + 1} lista")

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(salida, "auto.blend"))
print("LITORAL listo")
