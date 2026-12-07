# Estudio de fotos de control: piso de asfalto, cielo con degradé, sol de tarde y cámara que gira.
import math
import os

import bpy
from mathutils import Vector

import comun


def armar():
    escena = bpy.context.scene
    col = comun.coleccion("Estudio")
    bpy.ops.mesh.primitive_plane_add(size=60)
    piso = bpy.context.active_object
    for c in piso.users_collection:
        c.objects.unlink(piso)
    col.objects.link(piso)
    asfalto = comun.material("Estudio_Asfalto", (0.055, 0.053, 0.05), 0.9)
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

    mundo = bpy.data.worlds.new("Cielo")
    escena.world = mundo
    mundo.use_nodes = True
    wn = mundo.node_tree
    fondo = wn.nodes["Background"]
    coord = wn.nodes.new("ShaderNodeTexCoord")
    sep = wn.nodes.new("ShaderNodeSeparateXYZ")
    cielo = wn.nodes.new("ShaderNodeValToRGB")
    els = cielo.color_ramp.elements
    els[0].position, els[0].color = 0.47, (0.16, 0.15, 0.14, 1)
    els[1].position, els[1].color = 0.75, (0.25, 0.42, 0.75, 1)
    els.new(0.505).color = (0.95, 0.85, 0.72, 1)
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
    col.objects.link(sol)

    cam = bpy.data.objects.new("Camara", bpy.data.cameras.new("Camara"))
    cam.data.lens = 45
    col.objects.link(cam)
    escena.camera = cam
    return col


def vistas(salida, objetivo=(0, 0, 0.62), distancia=6.6, n=8):
    escena = bpy.context.scene
    escena.render.engine = "BLENDER_EEVEE"
    escena.render.resolution_x, escena.render.resolution_y = 1280, 720
    try:
        escena.view_settings.view_transform = "AgX"
        escena.view_settings.look = "AgX - Medium High Contrast"
    except TypeError:
        pass
    for attr, val in (("taa_render_samples", 64), ("use_raytracing", True), ("use_shadows", True)):
        if hasattr(escena.eevee, attr):
            setattr(escena.eevee, attr, val)
    cam = escena.camera
    obj = Vector(objetivo)
    for k in range(n):
        ang = math.radians(30 + 360 / n * k)
        alto = 1.55 if k % 2 == 0 else 2.4
        cam.location = Vector((distancia * math.cos(ang), distancia * math.sin(ang), alto))
        cam.rotation_euler = (obj - cam.location).to_track_quat("-Z", "Y").to_euler()
        escena.render.filepath = os.path.join(salida, f"vista-{k + 1:02d}.png")
        bpy.ops.render.render(write_still=True)
    print(f"LITORAL {n} vistas en {salida}")


def detalle(salida, nombre, ubicacion, objetivo, lente=60):
    escena = bpy.context.scene
    cam = escena.camera
    lente_antes = cam.data.lens
    cam.data.lens = lente
    cam.location = Vector(ubicacion)
    cam.rotation_euler = (Vector(objetivo) - cam.location).to_track_quat("-Z", "Y").to_euler()
    escena.render.filepath = os.path.join(salida, nombre)
    bpy.ops.render.render(write_still=True)
    cam.data.lens = lente_antes
