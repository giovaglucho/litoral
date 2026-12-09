# Íconos de los objetos: cada objeto se modela con piezas simples y se fotografía en 3/4, con luz de estudio y fondo
# transparente, como las fichas del inventario del género. Prueba de estilo (sesión 19, tarea 4): 5 objetos.
# Uso: modelar.ps1 -Que iconos  ->  builds/arte/iconos/<nombre>.png (512×512, con alfa)
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(__file__))
import comun  # noqa: E402
import horneado  # noqa: E402


# ---------------------------------------------------------------- piezas

def contorno(bm, puntos, grosor, mat=0, y0=0.0):
    """Extruye un contorno plano (x, z) en el eje Y."""
    vs = [bm.verts.new((x, y0, z)) for x, z in puntos]
    cara = bm.faces.new(vs)
    cara.material_index = mat
    res = bmesh.ops.extrude_face_region(bm, geom=[cara])
    nuevos = [g for g in res["geom"] if isinstance(g, bmesh.types.BMVert)]
    for v in nuevos:
        v.co.y += grosor
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return vs + nuevos


def biselar(bm, offset, segmentos=2):
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=offset, segments=segmentos, affect="EDGES", profile=0.5,
                    clamp_overlap=True)


def girar(ob, x=0.0, y=0.0, z=0.0):
    ob.rotation_euler = (math.radians(x), math.radians(y), math.radians(z))


def tubo(bm, puntos, radio, mat=0, lados=10):
    """Un alambre que pasa por una lista de puntos."""
    for a, b in zip(puntos, puntos[1:]):
        a, b = Vector(a), Vector(b)
        eje = b - a
        res = bmesh.ops.create_cone(bm, cap_ends=True, segments=lados, radius1=radio, radius2=radio, depth=eje.length)
        rot = Vector((0, 0, 1)).rotation_difference(eje.normalized()).to_matrix().to_4x4()
        bmesh.ops.transform(bm, matrix=rot, verts=res["verts"])
        bmesh.ops.translate(bm, vec=(a + b) / 2, verts=res["verts"])
        for v in res["verts"]:
            for f in v.link_faces:
                f.material_index = mat
        esfera = bmesh.ops.create_uvsphere(bm, u_segments=lados, v_segments=6, radius=radio)
        bmesh.ops.translate(bm, vec=b, verts=esfera["verts"])
        for v in esfera["verts"]:
            for f in v.link_faces:
                f.material_index = mat


# ---------------------------------------------------------------- objetos

def ganzua(col):
    acero = comun.material("Acero", (0.72, 0.73, 0.75), 0.28, 1.0)
    goma = comun.material("Goma", (0.08, 0.08, 0.09), 0.7)
    # La ganzúa: mango forrado y punta con gancho
    bm = bmesh.new()
    comun.caja(bm, (-0.36, 0, 0), (0.42, 0.06, 0.11), mat=1, bisel=0.025)
    comun.caja(bm, (0.17, 0, 0), (0.66, 0.025, 0.035), mat=0, bisel=0.006)
    tubo(bm, [(0.49, 0, 0), (0.55, 0, 0.03), (0.6, 0, 0.065), (0.64, 0, 0.06)], 0.016, mat=0, lados=8)
    gz = comun.objeto_desde_bmesh("Ganzua", bm, [acero, goma], col, suave_angulo=40)
    gz.location = (0, 0.08, 0.05)
    girar(gz, z=-8)
    # El tensor: una L plana
    bm = bmesh.new()
    comun.caja(bm, (-0.05, 0, 0), (0.68, 0.025, 0.05), mat=0, bisel=0.008)
    comun.caja(bm, (-0.38, 0, -0.07), (0.05, 0.025, 0.17), mat=0, bisel=0.008)
    tn = comun.objeto_desde_bmesh("Tensor", bm, [acero], col, suave_angulo=40)
    tn.location = (0.02, -0.12, -0.08)
    girar(tn, z=-8, x=8)


def rinonera(col):
    tela = comun.material("TelaGris", (0.2, 0.21, 0.22), 0.85)
    oscura = comun.material("TelaNegra", (0.04, 0.04, 0.045), 0.8)
    metal = comun.material("Hebilla", (0.55, 0.55, 0.57), 0.35, 1.0)
    bm = bmesh.new()
    # Cuerpo: medialuna de 0,8 × 0,4 con 0,24 de fondo, bien redondeada
    puntos = []
    for k in range(21):
        t = k / 20
        puntos.append((-0.4 + 0.8 * t, -0.2 + 0.06 * (2 * t - 1) ** 2))
    for k in range(21):
        t = k / 20
        puntos.append((0.4 - 0.8 * t, 0.2 - 0.09 * (2 * t - 1) ** 2))
    contorno(bm, puntos, 0.24, mat=0, y0=-0.12)
    biselar(bm, 0.09, 4)
    cuerpo = comun.objeto_desde_bmesh("Rinonera", bm, [tela], col, suave_angulo=50)
    bm = bmesh.new()
    comun.caja(bm, (0, -0.128, 0.09), (0.66, 0.02, 0.024), mat=0, bisel=0.006)  # cierre
    comun.caja(bm, (0.05, -0.13, -0.04), (0.36, 0.03, 0.17), mat=0, bisel=0.025)  # bolsillo
    for lado in (-1, 1):  # correas que se van hacia atrás
        tubo(bm, [(0.36 * lado, 0.02, 0.0), (0.52 * lado, 0.1, 0.0), (0.62 * lado, 0.26, 0.0)], 0.035, mat=0, lados=6)
    comun.caja(bm, (-0.47, 0.06, 0.0), (0.08, 0.06, 0.1), mat=1, bisel=0.012)  # hebilla
    detalles = comun.objeto_desde_bmesh("RinoneraDetalles", bm, [oscura, metal], col, suave_angulo=40)
    tirador = bmesh.new()
    comun.caja(tirador, (0.24, -0.14, 0.08), (0.05, 0.02, 0.045), mat=0, bisel=0.008)
    comun.objeto_desde_bmesh("Tirador", tirador, [metal], col, suave_angulo=40)
    return cuerpo, detalles


def chaleco(col):
    tela = comun.material("ChalecoTela", (0.11, 0.12, 0.1), 0.85)
    cinta = comun.material("Abrojo", (0.06, 0.065, 0.06), 0.9)
    mitad = [(0.42, 0.0), (0.44, 0.4), (0.36, 0.47), (0.29, 0.55), (0.26, 0.67), (0.25, 0.86), (0.13, 0.88),
             (0.11, 0.74), (0.07, 0.62), (0.0, 0.52)]
    puntos = [(-0.42, 0.0)] + mitad + [(-x, z) for x, z in reversed(mitad[1:-1])]
    bm = bmesh.new()
    contorno(bm, puntos, 0.12, mat=0, y0=-0.06)
    biselar(bm, 0.03, 3)
    comun.objeto_desde_bmesh("Chaleco", bm, [tela], col, suave_angulo=50)
    bm = bmesh.new()
    comun.caja(bm, (0, -0.075, 0.3), (0.5, 0.03, 0.2), mat=0, bisel=0.015)  # placa del frente
    comun.caja(bm, (0, -0.095, 0.36), (0.3, 0.02, 0.05), mat=1, bisel=0.008)  # abrojo para el parche
    for x in (-0.3, 0.3):
        comun.caja(bm, (x, -0.075, 0.14), (0.16, 0.035, 0.14), mat=0, bisel=0.02)  # bolsillos
    for z in (0.08, 0.2):
        comun.caja(bm, (0, -0.07, z), (0.86, 0.02, 0.035), mat=1, bisel=0.006)  # cintas
    comun.objeto_desde_bmesh("ChalecoDetalles", bm, [tela, cinta], col, suave_angulo=40)


def pistola(col):
    negro = comun.material("Pavonado", (0.045, 0.045, 0.05), 0.35, 0.8)
    polimero = comun.material("Polimero", (0.07, 0.07, 0.075), 0.65)
    bm = bmesh.new()
    comun.caja(bm, (0.04, 0, 0.12), (0.78, 0.12, 0.13), mat=0, bisel=0.012)  # corredera
    for k in range(7):
        comun.caja(bm, (-0.3 + k * 0.03, -0.062, 0.12), (0.01, 0.006, 0.1), mat=0)  # estrías
    comun.caja(bm, (0.43, 0, 0.12), (0.04, 0.05, 0.05), mat=0, bisel=0.008)  # boca
    comun.caja(bm, (0.08, 0, 0.025), (0.6, 0.11, 0.07), mat=1, bisel=0.012)  # armazón
    grip = comun.caja(bm, (0, 0, 0), (0.17, 0.12, 0.36), mat=1)
    rot = Vector((0, 0, 1)).rotation_difference(Vector((-0.28, 0, -1)).normalized()).to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=rot, verts=grip)
    bmesh.ops.translate(bm, vec=(-0.24, 0, -0.14), verts=grip)
    bmesh.ops.bevel(bm, geom=list({e for v in grip for e in v.link_edges}), offset=0.025, segments=2,
                    affect="EDGES", profile=0.5)
    tubo(bm, [(0.08, 0, -0.01), (0.12, 0, -0.09), (0.0, 0, -0.11), (-0.06, 0, -0.06)], 0.012, mat=1, lados=8)
    comun.caja(bm, (0.02, 0, -0.04), (0.02, 0.025, 0.06), mat=0)  # cola del disparador
    comun.objeto_desde_bmesh("Pistola", bm, [negro, polimero], col, suave_angulo=35)


def titulo(col):
    papel = comun.material("Papel", (0.86, 0.82, 0.7), 0.8)
    tinta = comun.material("Tinta", (0.12, 0.13, 0.18), 0.6)
    sello = comun.material("Lacre", (0.55, 0.06, 0.05), 0.4)
    verde = comun.material("Terreno", (0.35, 0.5, 0.3), 0.8)
    bm = bmesh.new()
    res = bmesh.ops.create_grid(bm, x_segments=12, y_segments=16, size=0.5)
    for v in res["verts"]:
        x, y = v.co.x * 1.4, v.co.y * 1.9
        v.co = Vector((x, y, 0.025 * math.sin((y + 0.5) * 3.0) + 0.04 * max(0.0, y - 0.62) ** 2 * 40))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.008)
    comun.objeto_desde_bmesh("Titulo", bm, [papel], col, suave_angulo=60)
    bm = bmesh.new()

    def z_de(y):
        return 0.025 * math.sin((y + 0.5) * 3.0) + 0.04 * max(0.0, y - 0.62) ** 2 * 40 + 0.014

    for k, (ancho, y) in enumerate([(0.5, 0.78), (0.36, 0.7), (0.56, 0.6), (0.56, 0.55), (0.44, 0.5)]):
        comun.caja(bm, (-0.05 if k else 0, y, z_de(y)), (ancho, 0.018 if k else 0.035, 0.004), mat=0)
    # El plano de la parcela: un lote verde con el borde marcado
    comun.caja(bm, (-0.12, 0.05, z_de(0.05)), (0.36, 0.48, 0.004), mat=2)
    for dx, dy, w, h in ((-0.12, 0.29, 0.38, 0.015), (-0.12, -0.19, 0.38, 0.015), (-0.31, 0.05, 0.015, 0.49),
                         (0.07, 0.05, 0.015, 0.49)):
        comun.caja(bm, (dx, dy, z_de(dy) + 0.002), (w, h, 0.004), mat=0)
    comun.caja(bm, (0.0, -0.75, z_de(-0.75)), (0.4, 0.012, 0.004), mat=0)  # firma
    comun.objeto_desde_bmesh("TituloTinta", bm, [tinta, sello, verde], col)
    bm = bmesh.new()
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=0.12, radius2=0.11, depth=0.03)
    bmesh.ops.translate(bm, vec=(0.3, -0.5, z_de(-0.5) + 0.01), verts=res["verts"])
    comun.objeto_desde_bmesh("Sello", bm, [sello], col, suave_angulo=40)


OBJETOS = {
    "ganzua": (ganzua, (12, 0, 0)),
    "rinonera": (rinonera, (0, 0, 0)),
    "chaleco": (chaleco, (0, 0, 0)),
    "pistola": (pistola, (0, 0, 0)),
    "titulo": (titulo, (58, 0, 8)),
}

# ---------------------------------------------------------------- estudio


def estudio(escena):
    mundo = bpy.data.worlds.new("Estudio")
    escena.world = mundo
    mundo.use_nodes = True
    fondo = mundo.node_tree.nodes["Background"]
    fondo.inputs["Color"].default_value = (0.42, 0.43, 0.46, 1)
    fondo.inputs["Strength"].default_value = 0.3
    luces = [("Clave", 140, 2.5, (-2.2, -3.0, 3.2), (1.0, 0.96, 0.9)),
             ("Relleno", 35, 3.0, (3.0, -2.0, 1.0), (0.85, 0.9, 1.0)),
             ("Contra", 160, 1.5, (0.8, 3.0, 2.5), (1.0, 1.0, 1.0))]
    for nombre, energia, tam, pos, color in luces:
        dato = bpy.data.lights.new(nombre, "AREA")
        dato.energy, dato.size, dato.color = energia, tam, color
        luz = bpy.data.objects.new(nombre, dato)
        luz.location = pos
        luz.rotation_euler = (Vector((0, 0, 0)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
        escena.collection.objects.link(luz)
    cam = bpy.data.objects.new("Camara", bpy.data.cameras.new("Camara"))
    cam.data.type = "ORTHO"
    escena.collection.objects.link(cam)
    escena.camera = cam
    return cam


def encuadrar(cam, col):
    puntos = []
    for ob in col.all_objects:
        if ob.type == "MESH":
            puntos += [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    centro = sum(puntos, Vector()) / len(puntos)
    direccion = Vector((0.55, -1.0, 0.62)).normalized()
    cam.location = centro + direccion * 6
    cam.rotation_euler = (-direccion).to_track_quat("-Z", "Y").to_euler()
    bpy.context.view_layer.update()
    inversa = cam.matrix_world.inverted()
    xs = [(inversa @ p).x for p in puntos]
    ys = [(inversa @ p).y for p in puntos]
    cam.data.ortho_scale = max(max(xs) - min(xs), max(ys) - min(ys)) * 1.12
    cam.data.shift_x = (max(xs) + min(xs)) / 2 / cam.data.ortho_scale
    cam.data.shift_y = (max(ys) + min(ys)) / 2 / cam.data.ortho_scale


def main():
    salida = comun.argumentos()[0]
    os.makedirs(salida, exist_ok=True)
    escena = comun.escena_vacia()
    horneado.preparar_cycles(96)
    escena.cycles.use_denoising = True
    escena.render.film_transparent = True
    escena.render.resolution_x = escena.render.resolution_y = 512
    escena.view_settings.view_transform = "AgX"
    escena.view_settings.look = "AgX - Medium High Contrast"
    cam = estudio(escena)
    cols = {}
    for nombre, (hacer, giro) in OBJETOS.items():
        col = comun.coleccion(nombre)
        hacer(col)
        raiz = bpy.data.objects.new(nombre + "_raiz", None)
        col.objects.link(raiz)
        for ob in col.objects:
            if ob is not raiz and ob.parent is None:
                ob.parent = raiz
        girar(raiz, *giro)
        cols[nombre] = col
    for nombre, col in cols.items():
        for otra in cols.values():
            otra.hide_render = otra is not col
        bpy.context.view_layer.update()
        encuadrar(cam, col)
        escena.render.filepath = os.path.join(salida, nombre + ".png")
        bpy.ops.render.render(write_still=True)
        print(f"LITORAL ícono {nombre}")


main()
