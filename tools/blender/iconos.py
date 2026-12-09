# Íconos de los objetos, semirrealistas: cada objeto se modela con detalle y materiales procedurales, se fotografía en
# un estudio con cajas de luz, con fondo transparente, y se le pone un contorno oscuro (como los íconos del género).
# Es la misma imagen que se ve en la grilla de la mochila, en los muebles, en lo que se saquea y en el árbol de Envíos.
# Los objetos están en un módulo por familia (iconos_<familia>.py); la lista completa con nombres, rarezas y tamaños,
# en iconos_catalogo.py.
# Uso: modelar.ps1 -Que iconos [-Solo id1,id2,@familia]  ->  builds/arte/iconos/<id>.png (768×768, con alfa)
import importlib
import math
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(__file__))
import comun  # noqa: E402
import horneado  # noqa: E402

FAMILIAS = ["botin", "armas", "equipo", "aparatos", "documentos", "muebles", "produccion", "vehiculos", "construccion"]


def objetos():
    """id -> (familia, función, giro, azimut, elevación), de todos los módulos de familia que existan."""
    todos = {}
    for f in FAMILIAS:
        try:
            m = importlib.import_module("iconos_" + f)
        except ModuleNotFoundError:
            continue
        for k, v in m.OBJETOS.items():
            todos[k] = (f,) + tuple(v)
    return todos

# ================================================================ estudio

def estudio(escena):
    mundo = bpy.data.worlds.new("Estudio")
    escena.world = mundo
    mundo.use_nodes = True
    wn = mundo.node_tree
    fondo = wn.nodes["Background"]
    # Cielo de estudio: claro arriba, oscuro abajo (reflejos suaves en el metal)
    coord = wn.nodes.new("ShaderNodeTexCoord")
    sep = wn.nodes.new("ShaderNodeSeparateXYZ")
    rampa = wn.nodes.new("ShaderNodeValToRGB")
    rampa.color_ramp.elements[0].position = 0.35
    rampa.color_ramp.elements[0].color = (0.08, 0.08, 0.085, 1)
    rampa.color_ramp.elements[1].position = 0.8
    rampa.color_ramp.elements[1].color = (0.75, 0.76, 0.8, 1)
    mapa = wn.nodes.new("ShaderNodeMapRange")
    mapa.inputs["From Min"].default_value = -1.0
    wn.links.new(coord.outputs["Generated"], sep.inputs[0])
    wn.links.new(sep.outputs["Z"], mapa.inputs["Value"])
    wn.links.new(mapa.outputs["Result"], rampa.inputs["Fac"])
    wn.links.new(rampa.outputs["Color"], fondo.inputs["Color"])
    fondo.inputs["Strength"].default_value = 0.45

    cam = bpy.data.objects.new("Camara", bpy.data.cameras.new("Camara"))
    escena.collection.objects.link(cam)
    escena.camera = cam
    # Cajas de luz fijas respecto de la cámara: clave arriba a la izquierda, relleno a la derecha, contraluces y una
    # tira arriba que dibuja el brillo largo en el metal
    luces = []
    for nombre, energia, tam, local, color in (
            ("Clave", 260, 2.4, (-2.4, 2.6, 2.2), (1.0, 0.97, 0.92)),
            ("Relleno", 60, 3.5, (3.0, 0.2, 1.5), (0.9, 0.94, 1.0)),
            ("Contra", 220, 1.6, (1.4, 2.4, -3.2), (1.0, 1.0, 1.0)),
            ("ContraIzq", 110, 1.2, (-2.6, -0.6, -2.6), (1.0, 0.98, 0.95)),
            ("Tira", 90, 0.4, (0.0, 3.2, 0.4), (1.0, 1.0, 1.0))):
        dato = bpy.data.lights.new(nombre, "AREA")
        dato.energy, dato.color = energia, color
        if nombre == "Tira":
            dato.shape = "RECTANGLE"
            dato.size, dato.size_y = 4.0, tam
        else:
            dato.size = tam
        luz = bpy.data.objects.new(nombre, dato)
        escena.collection.objects.link(luz)
        luces.append((luz, Vector(local)))
    return cam, luces


def _puntos(col):
    dg = bpy.context.evaluated_depsgraph_get()
    puntos = []
    for ob in col.all_objects:
        if ob.hide_render or ob.type not in ("MESH", "CURVE", "FONT"):
            continue
        ev = ob.evaluated_get(dg)
        me = ev.to_mesh()
        puntos += [ev.matrix_world @ v.co for v in me.vertices]
        ev.to_mesh_clear()
    return puntos


def encuadrar(cam, luces, col, azimut, elevacion, margen=0.86, distancia=6.0):
    puntos = _puntos(col)
    lo = Vector((min(p.x for p in puntos), min(p.y for p in puntos), min(p.z for p in puntos)))
    hi = Vector((max(p.x for p in puntos), max(p.y for p in puntos), max(p.z for p in puntos)))
    centro = (lo + hi) / 2
    az, el = math.radians(azimut), math.radians(elevacion)
    direccion = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)))
    cam.location = centro + direccion * distancia
    cam.rotation_euler = (-direccion).to_track_quat("-Z", "Y").to_euler()
    cam.data.shift_x = cam.data.shift_y = 0
    bpy.context.view_layer.update()
    inversa = cam.matrix_world.inverted()
    xs, ys = [], []
    for p in puntos:
        q = inversa @ p
        xs.append(q.x / -q.z)
        ys.append(q.y / -q.z)
    ancho = max(max(xs) - min(xs), max(ys) - min(ys)) / margen
    cam.data.sensor_fit = "AUTO"
    cam.data.angle = 2 * math.atan(ancho / 2)
    cam.data.shift_x = (max(xs) + min(xs)) / 2 / ancho
    cam.data.shift_y = (max(ys) + min(ys)) / 2 / ancho
    for luz, local in luces:
        luz.location = cam.matrix_world @ (local + Vector((0, 0, -distancia)))
        luz.rotation_euler = (centro - luz.location).to_track_quat("-Z", "Y").to_euler()


def contornear(ruta, grosor=0.018, color=(0.018, 0.018, 0.02)):
    """Borde oscuro alrededor de la silueta (como una calcomanía): se dilata el alfa y se pone debajo."""
    import numpy as np
    img = bpy.data.images.load(ruta)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    a = px[:, :, 3]
    radio = max(1, int(round(grosor * w)))
    d = a.copy()
    for _ in range(radio):  # dilatación de a un píxel (queda un octógono, suficiente)
        p = np.pad(d, 1)
        d = np.maximum.reduce([p[1:-1, 1:-1], p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:], p[:-2, :-2],
                               p[2:, 2:], p[:-2, 2:], p[2:, :-2]]) if _ % 2 else np.maximum.reduce(
            [p[1:-1, 1:-1], p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]])
    p = np.pad(d, 1, mode="edge")  # suavizado del borde de afuera
    d = (p[1:-1, 1:-1] * 4 + p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) / 8
    borde = np.clip(d * 0.95, 0, 1)
    sal_a = a + borde * (1 - a)
    rgb = np.empty_like(px[:, :, :3])
    for c in range(3):
        rgb[:, :, c] = np.where(sal_a > 1e-4, (px[:, :, c] * a + color[c] * borde * (1 - a)) / np.maximum(sal_a, 1e-4),
                                0)
    # Un poco más de saturación, como los íconos pintados del género
    gris = rgb.mean(axis=2, keepdims=True)
    rgb = np.clip(gris + (rgb - gris) * 1.35, 0, 1)
    px[:, :, :3] = rgb
    px[:, :, 3] = sal_a
    img.pixels[:] = px.ravel()
    img.filepath_raw = ruta
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def borrar(col):
    for ob in list(col.all_objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    bpy.data.collections.remove(col)
    for datos in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.images):
        for d in list(datos):
            if d.users == 0:
                datos.remove(d)


def main():
    args = comun.argumentos()
    salida = args[0]
    todos = objetos()
    pedidos = [n for a in args[1:] for n in a.split(",") if n]
    solo = []
    for p in pedidos or ["@" + f for f in FAMILIAS]:
        if p.startswith("@"):
            solo += [k for k, v in todos.items() if v[0] == p[1:]]
        else:
            solo.append(p)
    os.makedirs(salida, exist_ok=True)
    escena = comun.escena_vacia()
    horneado.preparar_cycles(256)
    escena.cycles.use_denoising = True
    escena.cycles.transparent_max_bounces = 64  # capas de calcos (fotos, impresos) apiladas
    escena.cycles.max_bounces = 8
    escena.render.film_transparent = True
    escena.render.resolution_x = escena.render.resolution_y = 768
    escena.view_settings.view_transform = "AgX"
    escena.view_settings.look = "AgX - Medium High Contrast"
    escena.view_settings.exposure = 0.15
    cam, luces = estudio(escena)
    # De a uno: se modela, se fotografía y se borra (con ~200 objetos no conviene tenerlos todos en la escena)
    for nombre in solo:
        _, hacer, giro, azimut, elevacion = todos[nombre]
        col = comun.coleccion(nombre)
        hacer(col)
        raiz = bpy.data.objects.new(nombre + "_raiz", None)
        col.objects.link(raiz)
        for ob in col.objects:
            if ob is not raiz and ob.parent is None:
                ob.parent = raiz
        raiz.rotation_euler = tuple(math.radians(a) for a in giro)
        bpy.context.view_layer.update()
        encuadrar(cam, luces, col, azimut, elevacion)
        escena.render.filepath = os.path.join(salida, nombre + ".png")
        bpy.ops.render.render(write_still=True)
        contornear(escena.render.filepath)
        print(f"LITORAL ícono {nombre}")
        borrar(col)


main()
