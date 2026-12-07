# Carteles con texto y materiales con textura repetida: lo comparten la esquina y el barrio.
import os

import bpy


def carteles(destino, lista):
    """Renderiza cada cartel con texto a un PNG (fondo de color y letras claras)."""
    escena = bpy.context.scene
    escena.render.engine = "BLENDER_EEVEE"
    escena.view_settings.view_transform = "Standard"
    rutas = {}
    for nombre, (t1, t2, fondo, letra, w, h) in lista.items():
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


