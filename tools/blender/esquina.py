# Una esquina de la Ciudad: cruce de dos calles de mano única con esquinas cortadas en diagonal,
# veredas de baldosa, plátanos, columnas de alumbrado, semáforo y cuatro manzanas con fachadas.
# Ejes: X este, Y norte, Z arriba. El centro del cruce es el origen. Todo es inventado y genérico.
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

# ---------------------------------------------------------------- medidas (metros)
MEDIA_CALLE = 4.5          # calzada de 9 m
VEREDA = 3.0
LINEA = MEDIA_CALLE + VEREDA   # línea de edificación
OCHAVA = 4.0               # catetos de la esquina cortada
ALTO_VEREDA = 0.15
RADIO_CORDON = 3.0
LIMITE = 42.0

# ---------------------------------------------------------------- materiales
# nombre: (textura de la biblioteca o None, tinte lineal, lisura, metal)
MATERIALES = {
    "Ciudad_Asfalto": ("Asfalto", (1, 1, 1), None, 0),
    "Ciudad_Baldosa": ("Baldosa", (1, 1, 1), None, 0),
    "Ciudad_Cordon": ("Hormigon", (1.1, 1.1, 1.05), None, 0),
    "Ciudad_Hormigon": ("Hormigon", (1, 1, 1), None, 0),
    "Ciudad_Techo": ("Hormigon", (0.75, 0.72, 0.7), None, 0),
    "Ciudad_Revoque_Crema": ("Revoque", (1.0, 0.86, 0.66), None, 0),
    "Ciudad_Revoque_Ocre": ("Revoque", (0.95, 0.66, 0.38), None, 0),
    "Ciudad_Revoque_Gris": ("Revoque", (0.78, 0.78, 0.76), None, 0),
    "Ciudad_Revoque_Rosa": ("Revoque", (0.95, 0.68, 0.6), None, 0),
    "Ciudad_Revoque_Celeste": ("Revoque", (0.66, 0.8, 0.86), None, 0),
    "Ciudad_Revoque_Blanco": ("Revoque", (1.05, 1.03, 1.0), None, 0),
    "Ciudad_Revoque_Verde": ("Revoque", (0.7, 0.82, 0.62), None, 0),
    "Ciudad_Ladrillo": ("Ladrillo", (1, 1, 1), None, 0),
    "Ciudad_Madera_Verde": ("MaderaPintada", (0.2, 0.42, 0.3), None, 0),
    "Ciudad_Madera_Marron": ("MaderaPintada", (0.48, 0.3, 0.17), None, 0),
    "Ciudad_Madera_Blanca": ("MaderaPintada", (1.0, 1.0, 0.96), None, 0),
    "Ciudad_Persiana": ("ChapaPersiana", (1, 1, 1), None, 0.6),
    "Ciudad_Celosia_Verde": ("Celosia", (0.22, 0.45, 0.32), None, 0),
    "Ciudad_Celosia_Marron": ("Celosia", (0.5, 0.32, 0.18), None, 0),
    "Ciudad_Corteza": ("Corteza", (1, 1, 1), None, 0),
    "Ciudad_Follaje": ("Follaje", (1, 1, 1), None, 0),
    "Ciudad_Vidrio": (None, (0.025, 0.03, 0.035), 0.93, 0.0),
    "Ciudad_Vidriera": (None, (0.05, 0.06, 0.065), 0.95, 0.0),
    "Ciudad_Interior": (None, (0.05, 0.045, 0.04), 0.2, 0.0),
    "Ciudad_Hierro": (None, (0.03, 0.03, 0.03), 0.45, 0.3),
    "Ciudad_Aluminio": (None, (0.45, 0.46, 0.46), 0.6, 0.9),
    "Ciudad_Metal": (None, (0.32, 0.33, 0.33), 0.5, 0.8),
    "Ciudad_Pintura_Blanca": (None, (0.62, 0.62, 0.6), 0.35, 0.0),
    "Ciudad_Plastico_Negro": (None, (0.02, 0.02, 0.02), 0.45, 0.0),
    "Ciudad_Plastico_Blanco": (None, (0.55, 0.55, 0.53), 0.4, 0.0),
    "Ciudad_Plastico_Verde": (None, (0.03, 0.12, 0.05), 0.4, 0.0),
    "Ciudad_Tierra": (None, (0.07, 0.05, 0.035), 0.05, 0.0),
    "Ciudad_Luz_Roja": (None, (0.6, 0.02, 0.01), 0.9, 0.0),
    "Ciudad_Luz_Ambar": (None, (0.6, 0.3, 0.02), 0.9, 0.0),
    "Ciudad_Luz_Verde": (None, (0.02, 0.35, 0.15), 0.9, 0.0),
    "Ciudad_Luminaria": (None, (0.8, 0.78, 0.7), 0.9, 0.0),
}
# Carteles: textura propia renderizada con texto (ver carteles())
CARTELES = {
    "Cartel_Kiosco": ("KIOSCO", "GOLOSINAS  ·  BEBIDAS  ·  CARGAS", (0.55, 0.06, 0.04), (1, 0.95, 0.85), 1024, 256),
    "Cartel_Calle_Ribera": ("RIBERA", "1200", (0.03, 0.07, 0.2), (1, 1, 1), 512, 128),
    "Cartel_Calle_Ceibos": ("LOS CEIBOS", "800", (0.03, 0.07, 0.2), (1, 1, 1), 512, 128),
    "Cartel_Almacen": ("ALMACÉN  LA  ESQUINA", "", (0.08, 0.2, 0.12), (0.95, 0.9, 0.7), 1024, 160),
}


# ---------------------------------------------------------------- constructor de piezas

class Pieza:
    """Una malla (un objeto de Blender) armada con primitivas en coordenadas locales de un frente."""

    def __init__(self, nombre):
        self.nombre = nombre
        self.bm = bmesh.new()
        self.mats = []

    def mat(self, nombre):
        if nombre not in self.mats:
            self.mats.append(nombre)
        return self.mats.index(nombre)

    def _poner(self, verts, M, mat):
        bmesh.ops.transform(self.bm, matrix=M, verts=verts)
        caras = {f for v in verts for f in v.link_faces}
        i = self.mat(mat)
        for f in caras:
            f.material_index = i
        return verts

    def caja(self, M, centro, medidas, mat, rot_z=0.0):
        vs = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
        S = Matrix.Diagonal((*medidas, 1))
        L = Matrix.Translation(centro) @ Matrix.Rotation(rot_z, 4, "Z") @ S
        return self._poner(vs, M @ L, mat)

    def cilindro(self, M, base, radio, alto, mat, segs=10, radio_arriba=None, eje=None):
        vs = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segs, radius1=radio,
                                   radius2=radio if radio_arriba is None else radio_arriba, depth=alto)["verts"]
        L = Matrix.Translation(Vector(base) + Vector((0, 0, alto / 2)))
        if eje is not None:
            L = Matrix.Translation(base) @ eje @ Matrix.Translation((0, 0, alto / 2))
        return self._poner(vs, M @ L, mat)

    def bola(self, M, centro, radio, mat, sub=2, ruido=0.0, achatar=1.0, rng=None):
        vs = bmesh.ops.create_icosphere(self.bm, subdivisions=sub, radius=1.0)["verts"]
        rng = rng or random.Random(1)
        fase = [rng.uniform(0, 6.28) for _ in range(6)]
        for v in vs:
            d = v.co.normalized()
            onda = (math.sin(d.x * 3 + fase[0]) * math.sin(d.y * 4 + fase[1]) * math.sin(d.z * 3 + fase[2])
                    + 0.5 * math.sin(d.x * 7 + fase[3]) * math.sin(d.z * 6 + fase[4]))
            r = radio * (1 + ruido * onda)
            v.co = Vector((d.x * r, d.y * r, d.z * r * achatar))
        return self._poner(vs, M @ Matrix.Translation(centro), mat)

    def prisma(self, puntos, z0, z1, mat_tapa, mat_lados, tapa_abajo=False, lados=True):
        """Polígono (en mundo, antihorario) extruido entre z0 y z1."""
        bm = self.bm
        arriba = [bm.verts.new((x, y, z1)) for x, y in puntos]
        abajo = [bm.verts.new((x, y, z0)) for x, y in puntos]
        tapa = bm.faces.new(arriba)
        tapa.material_index = self.mat(mat_tapa)
        nuevas = [tapa]
        if tapa_abajo:
            f = bm.faces.new(list(reversed(abajo)))
            f.material_index = self.mat(mat_tapa)
            nuevas.append(f)
        if lados:
            n = len(puntos)
            for i in range(n):
                j = (i + 1) % n
                f = bm.faces.new((abajo[i], abajo[j], arriba[j], arriba[i]))
                f.material_index = self.mat(mat_lados)
        bmesh.ops.triangulate(bm, faces=nuevas, quad_method="BEAUTY", ngon_method="EAR_CLIP")

    def objeto(self, col, metros_por_textura):
        bm = self.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bm.normal_update()
        uv = bm.loops.layers.uv.new("UVMap")
        for f in bm.faces:
            nombre = self.mats[f.material_index]
            tex = MATERIALES.get(nombre, (None,))[0]
            metros = metros_por_textura.get(tex, 1.0) if tex else 1.0
            n = f.normal
            if nombre.startswith("Cartel_") and abs(n.z) < 0.7:
                t = Vector((-n.y, n.x, 0)).normalized()
                us = [lp.vert.co.dot(t) for lp in f.loops]
                vs = [lp.vert.co.z for lp in f.loops]
                for lp, uu, vv in zip(f.loops, us, vs):
                    lp[uv].uv = ((uu - min(us)) / max(1e-6, max(us) - min(us)),
                                 (vv - min(vs)) / max(1e-6, max(vs) - min(vs)))
            elif abs(n.z) > 0.7:
                for lp in f.loops:
                    lp[uv].uv = (lp.vert.co.x / metros, lp.vert.co.y / metros)
            else:
                t = Vector((-n.y, n.x, 0)).normalized()
                for lp in f.loops:
                    lp[uv].uv = (lp.vert.co.dot(t) / metros, lp.vert.co.z / metros)
        me = bpy.data.meshes.new(self.nombre)
        bm.to_mesh(me)
        bm.free()
        for m in self.mats:
            me.materials.append(bpy.data.materials[m])
        me.shade_flat()
        suaves = {i for i, m in enumerate(self.mats) if m in ("Ciudad_Follaje", "Ciudad_Corteza")}
        for pol in me.polygons:
            pol.use_smooth = pol.material_index in suaves
        ob = bpy.data.objects.new(self.nombre, me)
        col.objects.link(ob)
        return ob


def frente(p0, p1, z=ALTO_VEREDA):
    """Matriz de un frente: X local a lo largo de p0->p1, la calle queda del lado -Y local."""
    d = Vector(p1) - Vector(p0)
    ang = math.atan2(d.y, d.x)
    return Matrix.Translation((p0[0], p0[1], z)) @ Matrix.Rotation(ang, 4, "Z"), d.length


# ---------------------------------------------------------------- piezas de fachada (en el frente local)

def moldura(p, M, x, z0, w, h, mat, ancho=0.14, saliente=0.07):
    p.caja(M, (x, -saliente / 2, z0 + h + ancho / 2), (w + 2 * ancho, saliente, ancho), mat)
    p.caja(M, (x - w / 2 - ancho / 2, -saliente / 2, z0 + h / 2), (ancho, saliente, h), mat)
    p.caja(M, (x + w / 2 + ancho / 2, -saliente / 2, z0 + h / 2), (ancho, saliente, h), mat)
    p.caja(M, (x, -saliente / 2 - 0.02, z0 - 0.04), (w + 2 * ancho + 0.08, saliente + 0.04, 0.08), mat)


def ventana(p, M, x, z0, w, h, muro, estilo, rng):
    p.caja(M, (x, -0.01, z0 + h / 2), (w, 0.02, h), "Ciudad_Vidrio")
    if estilo == "antigua":
        moldura(p, M, x, z0, w, h, muro, 0.16, 0.09)
        p.caja(M, (x, -0.11, z0 + h + 0.35), (w + 0.6, 0.18, 0.12), muro)   # guardapolvo
        madera = rng.choice(["Ciudad_Celosia_Verde", "Ciudad_Celosia_Marron", "Ciudad_Celosia_Verde"])
        abierta = rng.random() < 0.45
        for lado in (-1, 1):
            if abierta:
                p.caja(M, (x + lado * (w * 0.75 + 0.2), -0.05, z0 + h / 2), (w / 2, 0.04, h), madera)
            else:
                p.caja(M, (x + lado * w / 4, -0.04, z0 + h / 2), (w / 2 - 0.01, 0.04, h), madera)
        for k in range(9):   # reja
            p.caja(M, (x - w / 2 + w * (k + 0.5) / 9, -0.16, z0 + h * 0.45), (0.015, 0.015, h * 0.9), "Ciudad_Hierro")
    elif estilo == "aluminio":
        for dx in (-w / 2, 0, w / 2):
            p.caja(M, (x + dx, -0.03, z0 + h / 2), (0.05, 0.05, h), "Ciudad_Aluminio")
        for dz in (0, h):
            p.caja(M, (x, -0.03, z0 + dz), (w + 0.05, 0.05, 0.05), "Ciudad_Aluminio")
        if rng.random() < 0.5:   # persiana de enrollar a medio bajar
            baja = h * rng.uniform(0.2, 0.7)
            p.caja(M, (x, -0.05, z0 + h - baja / 2), (w, 0.03, baja), "Ciudad_Madera_Blanca")
        p.caja(M, (x, -0.07, z0 - 0.04), (w + 0.12, 0.14, 0.05), "Ciudad_Hormigon")
    elif estilo == "ladrillo":
        p.caja(M, (x, -0.04, z0 + h + 0.1), (w + 0.3, 0.08, 0.2), "Ciudad_Hormigon")
        p.caja(M, (x, -0.06, z0 - 0.04), (w + 0.2, 0.12, 0.06), "Ciudad_Hormigon")
        for dx in (-w / 2, w / 2):
            p.caja(M, (x + dx, -0.03, z0 + h / 2), (0.06, 0.05, h), "Ciudad_Madera_Marron")
        p.caja(M, (x, -0.04, z0 + h * 0.75), (w, 0.03, h * 0.5), "Ciudad_Madera_Marron")


def puerta(p, M, x, w, h, muro, madera, rng, banderola=True):
    p.caja(M, (x, -0.02, h / 2), (w, 0.03, h), madera)
    for dx in (-w / 4, w / 4):   # tableros
        p.caja(M, (x + dx, -0.04, h * 0.28), (w / 2 - 0.12, 0.02, h * 0.4), madera)
        p.caja(M, (x + dx, -0.035, h * 0.72), (w / 2 - 0.12, 0.012, h * 0.35), "Ciudad_Vidrio")
    if banderola:
        p.caja(M, (x, -0.01, h + 0.35), (w, 0.02, 0.6), "Ciudad_Vidrio")
        moldura(p, M, x, 0, w, h + 0.7, muro, 0.18, 0.1)
    else:
        moldura(p, M, x, 0, w, h, muro, 0.1, 0.06)
    p.caja(M, (x, -0.2, 0.06), (w + 0.2, 0.4, 0.12), "Ciudad_Hormigon")   # umbral


def vidriera(p, M, x, w, h, rng, cartel=None):
    p.caja(M, (x, -0.015, h / 2), (w, 0.02, h), "Ciudad_Interior")
    p.caja(M, (x, -0.03, h / 2 + 0.25), (w - 0.1, 0.02, h - 0.5), "Ciudad_Vidriera")
    p.caja(M, (x, -0.06, 0.25), (w, 0.1, 0.5), "Ciudad_Hierro")
    for dx in (-w / 2, -w / 6, w / 6, w / 2):
        p.caja(M, (x + dx, -0.05, h / 2), (0.06, 0.08, h), "Ciudad_Hierro")
    p.caja(M, (x, -0.05, h), (w, 0.08, 0.08), "Ciudad_Hierro")
    if cartel:
        ancho = min(w, 4.4)
        p.caja(M, (x, -0.12, h + 0.62), (ancho, 0.08, ancho / 4.0), cartel)


def persiana_local(p, M, x, w, h, rng):
    abierta = rng.uniform(0.0, 0.35)
    p.caja(M, (x, -0.015, h / 2), (w, 0.02, h), "Ciudad_Interior")
    p.caja(M, (x, -0.04, (h * (1 - abierta)) / 2 + h * abierta), (w, 0.03, h * (1 - abierta)), "Ciudad_Persiana")
    p.caja(M, (x, -0.12, h + 0.18), (w + 0.1, 0.24, 0.36), "Ciudad_Persiana")
    for dx in (-w / 2 - 0.05, w / 2 + 0.05):
        p.caja(M, (x + dx, -0.05, h / 2), (0.08, 0.1, h), "Ciudad_Metal")


def balcon(p, M, x, z, w, muro):
    p.caja(M, (x, -0.5, z - 0.08), (w, 1.0, 0.16), muro)
    p.caja(M, (x, -0.98, z + 0.92), (w, 0.05, 0.05), "Ciudad_Hierro")
    p.caja(M, (x, -0.98, z + 0.06), (w, 0.04, 0.04), "Ciudad_Hierro")
    for k in range(int(w / 0.14)):
        p.caja(M, (x - w / 2 + 0.07 + k * 0.14, -0.98, z + 0.5), (0.018, 0.018, 0.88), "Ciudad_Hierro")
    for lado in (-1, 1):
        p.caja(M, (x + lado * w / 2, -0.5, z + 0.92), (0.05, 1.0, 0.05), "Ciudad_Hierro")


def aire_acondicionado(p, M, x, z):
    p.caja(M, (x, -0.2, z), (0.8, 0.3, 0.55), "Ciudad_Plastico_Blanco")
    p.cilindro(M @ Matrix.Translation((x + 0.1, -0.36, z)) @ Matrix.Rotation(math.pi / 2, 4, "X"),
               (0, 0, 0), 0.2, 0.02, "Ciudad_Plastico_Negro", segs=14)
    for k in range(2):
        p.caja(M, (x - 0.3 + k * 0.6, -0.15, z - 0.32), (0.04, 0.35, 0.04), "Ciudad_Metal")


def fachada(p, M, largo, alto, e, rng):
    """Detalles de un frente de largo `largo` y alto `alto` según el estilo `e`."""
    muro = e["muro"]
    tipo = e["tipo"]
    # zócalo, cornisa y pretil
    p.caja(M, (largo / 2, -0.03, 0.35), (largo, 0.06, 0.7), "Ciudad_Hormigon" if tipo != "ladrillo" else "Ciudad_Revoque_Gris")
    p.caja(M, (largo / 2, -0.12, alto - 0.75), (largo + 0.2, 0.24, 0.22), muro)
    p.caja(M, (largo / 2, -0.06, alto - 0.6), (largo + 0.1, 0.12, 0.1), muro)
    p.caja(M, (largo / 2, -0.05, alto + 0.02), (largo + 0.1, 0.12, 0.08), muro)

    if tipo == "antigua":
        for x in (0.2, largo - 0.2):
            p.caja(M, (x, -0.08, alto / 2), (0.4, 0.16, alto), muro)
        n = max(2, int(largo / 2.6))
        paso = (largo - 0.8) / n
        for i in range(n):
            x = 0.4 + paso * (i + 0.5)
            if i == e.get("puerta", 0):
                puerta(p, M, x, 1.3, 2.9, muro, e.get("madera", "Ciudad_Madera_Verde"), rng)
            else:
                ventana(p, M, x, 0.95, 1.1, 2.4, muro, "antigua", rng)
        # balaustrada sobre la cornisa
        zb = alto - 0.62
        k = int((largo - 0.8) / 0.24)
        for i in range(k):
            x = 0.4 + (largo - 0.8) * (i + 0.5) / k
            p.cilindro(M, (x, -0.06, zb), 0.055, 0.5, muro, segs=6, radio_arriba=0.04)
    elif tipo in ("comercio", "edificio", "kiosco"):
        pb = 3.6 if tipo != "edificio" else 3.2
        p.caja(M, (largo / 2, -0.07, pb + 0.1), (largo, 0.14, 0.2), muro)
        if tipo == "kiosco":
            vidriera(p, M, largo / 2, largo - 0.8, pb - 0.4, rng, cartel=e.get("cartel"))
        elif tipo == "comercio":
            if e.get("vidriera"):
                vidriera(p, M, largo / 2, largo - 1.0, pb - 0.4, rng, cartel=e.get("cartel"))
            else:
                persiana_local(p, M, largo / 2, largo - 1.0, pb - 0.5, rng)
        else:
            puerta(p, M, 1.2, 1.3, 2.4, muro, "Ciudad_Aluminio", rng, banderola=False)
            if largo > 5:
                persiana_local(p, M, largo - 1.9, 2.6, 2.3, rng)
        pisos = e.get("pisos", 1)
        alto_piso = (alto - pb - 0.8) / max(1, pisos)
        n = max(1, int(largo / 2.9))
        paso = largo / n
        for piso in range(pisos):
            z = pb + 0.2 + piso * alto_piso
            p.caja(M, (largo / 2, -0.03, z), (largo, 0.06, 0.12), muro)
            con_balcon = (e.get("balcones") and (piso % 2 == 0 or tipo == "edificio")
                          and not (piso == 0 and e.get("cartel")))
            for i in range(n):
                x = paso * (i + 0.5)
                if con_balcon and i % 2 == 0 and paso > 2.2:
                    balcon(p, M, x, z + 0.06, min(paso - 0.4, 2.6), muro)
                    ventana(p, M, x, z + 0.1, 1.4, 2.1, muro, "aluminio", rng)
                else:
                    ventana(p, M, x, z + 0.95, 1.4, 1.3, muro, "aluminio", rng)
                if rng.random() < 0.25:
                    aire_acondicionado(p, M, x + 0.9, z + 2.3)
    elif tipo == "ladrillo":
        p.caja(M, (largo / 2, -0.06, 2.9), (largo, 0.12, 0.2), "Ciudad_Hormigon")
        if largo > 6:
            p.caja(M, (largo - 1.8, -0.02, 1.15), (2.6, 0.03, 2.3), "Ciudad_Madera_Marron")
            moldura(p, M, largo - 1.8, 0, 2.6, 2.3, "Ciudad_Hormigon", 0.12, 0.05)
        puerta(p, M, 1.1, 1.0, 2.2, "Ciudad_Hormigon", "Ciudad_Madera_Marron", rng, banderola=False)
        ventana(p, M, 2.6, 0.9, 1.4, 1.4, muro, "ladrillo", rng)
        for i in range(max(1, int(largo / 3))):
            x = 1.5 + i * 3
            if x < largo - 0.8:
                ventana(p, M, x, 3.9, 1.4, 1.3, muro, "ladrillo", rng)
        if rng.random() < 0.6:
            aire_acondicionado(p, M, largo * 0.6, 5.3)


def tanque(p, x, y, z, rng):
    M = Matrix.Translation((x, y, z))
    for dx in (-0.45, 0.45):
        for dy in (-0.45, 0.45):
            p.caja(M, (dx, dy, 0.5), (0.12, 0.12, 1.0), "Ciudad_Hormigon")
    p.caja(M, (0, 0, 1.05), (1.2, 1.2, 0.1), "Ciudad_Hormigon")
    mat = rng.choice(["Ciudad_Plastico_Negro", "Ciudad_Plastico_Negro", "Ciudad_Hormigon"])
    p.cilindro(M, (0, 0, 1.1), 0.55, 1.1, mat, segs=14, radio_arriba=0.5)


def edificio(p, huella, frentes, alto, estilo, rng):
    """Volumen del edificio (huella antihoraria) y sus fachadas. `frentes`: [(p0, p1)] con la calle a la derecha."""
    muro = estilo["muro"]
    lateral = "Ciudad_Revoque_Gris" if estilo["tipo"] != "ladrillo" else "Ciudad_Ladrillo"
    p.prisma(huella, ALTO_VEREDA, ALTO_VEREDA + alto, "Ciudad_Techo", lateral)
    # pinta las caras que dan a la calle con el material del frente
    for a, b in frentes:
        M, largo = frente(a, b)
        fachada(p, M, largo, alto, estilo, rng)
        p.caja(M, (largo / 2, -0.005, alto / 2), (largo, 0.01, alto), muro)
    cx = sum(x for x, _ in huella) / len(huella)
    cy = sum(y for _, y in huella) / len(huella)
    if alto > 4 and rng.random() < 0.8:
        tanque(p, cx + rng.uniform(-1, 1), cy + rng.uniform(-1, 1), ALTO_VEREDA + alto, rng)


# ---------------------------------------------------------------- calle, veredas y equipamiento

def arco(cx, cy, r, a0, a1, n=8):
    return [(cx + r * math.cos(a0 + (a1 - a0) * k / n), cy + r * math.sin(a0 + (a1 - a0) * k / n)) for k in range(n + 1)]


def suelo(col, metros):
    calle = Pieza("Calzada")
    calle.prisma([(-LIMITE, -LIMITE), (LIMITE, -LIMITE), (LIMITE, LIMITE), (-LIMITE, LIMITE)],
                 -0.3, 0.0, "Ciudad_Asfalto", "Ciudad_Asfalto", lados=False)
    # sendas peatonales en las cuatro bocacalles
    for ang in (0, math.pi / 2, math.pi, -math.pi / 2):
        R = Matrix.Rotation(ang, 4, "Z")
        for k in range(9):
            y = -MEDIA_CALLE + 0.5 + k * 1.0
            calle.caja(R, (LINEA + 2.2, y, 0.004), (3.0, 0.5, 0.008), "Ciudad_Pintura_Blanca")
        calle.caja(R, (LINEA + 4.4, -MEDIA_CALLE / 2, 0.004), (0.4, MEDIA_CALLE, 0.008), "Ciudad_Pintura_Blanca")
    veredas = Pieza("Veredas")
    for sx, sy in ((1, 1), (-1, 1), (-1, -1), (1, -1)):
        pts = [(MEDIA_CALLE, LIMITE)]
        pts += arco(MEDIA_CALLE + RADIO_CORDON, MEDIA_CALLE + RADIO_CORDON, RADIO_CORDON, math.pi, 1.5 * math.pi)
        pts += [(LIMITE, MEDIA_CALLE), (LIMITE, LINEA - 0.2), (LINEA + OCHAVA, LINEA - 0.2),
                (LINEA - 0.2, LINEA + OCHAVA), (LINEA - 0.2, LIMITE)]
        pts = [(sx * x, sy * y) for x, y in pts]
        if sx * sy < 0:
            pts.reverse()
        veredas.prisma(pts, -0.05, ALTO_VEREDA, "Ciudad_Baldosa", "Ciudad_Cordon")
        # bocas de tormenta
        for x in (14.0,):
            veredas.caja(Matrix.Identity(4), (sx * x, sy * (MEDIA_CALLE - 0.01), 0.07), (1.2, 0.03, 0.1), "Ciudad_Hierro")
    calle.objeto(col, metros)
    veredas.objeto(col, metros)


def platano(p, x, y, rng):
    M = Matrix.Translation((x, y, ALTO_VEREDA))
    p.caja(M, (0, 0, 0.01), (1.1, 1.1, 0.02), "Ciudad_Tierra")
    p.cilindro(M, (0, 0, 0), 0.2, 3.4, "Ciudad_Corteza", segs=10, radio_arriba=0.14)
    for k in range(3):
        a = rng.uniform(0, 6.28) + k * 2.1
        inclinacion = Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(0.55, 4, "X")
        p.cilindro(M, Vector((0, 0, 3.1)), 0.1, 2.6, "Ciudad_Corteza", segs=7, radio_arriba=0.05,
                   eje=inclinacion)
    for k in range(14):
        a = rng.uniform(0, 6.28)
        r = rng.uniform(0.4, 2.2)
        c = (math.cos(a) * r, math.sin(a) * r, rng.uniform(4.4, 7.0) - 0.25 * r)
        p.bola(M, c, rng.uniform(0.9, 1.5), "Ciudad_Follaje", sub=2, ruido=0.22, achatar=0.8, rng=rng)


def columna_luz(p, x, y, hacia):
    M = Matrix.Translation((x, y, ALTO_VEREDA)) @ Matrix.Rotation(hacia, 4, "Z")
    p.cilindro(M, (0, 0, 0), 0.11, 8.0, "Ciudad_Metal", segs=10, radio_arriba=0.06)
    p.caja(M, (0.9, 0, 7.95), (1.9, 0.06, 0.06), "Ciudad_Metal")
    p.caja(M, (1.85, 0, 7.85), (0.6, 0.28, 0.14), "Ciudad_Metal")
    p.caja(M, (1.85, 0, 7.77), (0.5, 0.22, 0.03), "Ciudad_Luminaria")


def semaforo(p, x, y, hacia, cartel=None):
    M = Matrix.Translation((x, y, ALTO_VEREDA)) @ Matrix.Rotation(hacia, 4, "Z")
    p.cilindro(M, (0, 0, 0), 0.06, 3.0, "Ciudad_Hierro", segs=8)
    p.caja(M, (0, -0.12, 2.6), (0.32, 0.22, 0.95), "Ciudad_Hierro")
    for k, luz in enumerate(("Ciudad_Luz_Roja", "Ciudad_Luz_Ambar", "Ciudad_Luz_Verde")):
        z = 2.9 - k * 0.3
        eje = Matrix.Rotation(math.pi / 2, 4, "X")
        p.cilindro(M, Vector((0, -0.23, z)), 0.1, 0.02, luz, segs=12, eje=eje)
        p.caja(M, (0, -0.3, z + 0.12), (0.24, 0.14, 0.02), "Ciudad_Hierro")
    if cartel:
        for nombre, rot, alto in cartel:
            Mc = M @ Matrix.Rotation(rot, 4, "Z")
            p.caja(Mc, (0.38, 0, 3.15 + alto), (0.62, 0.02, 0.155), nombre)


def cesto(p, x, y):
    M = Matrix.Translation((x, y, ALTO_VEREDA))
    p.cilindro(M, (0, 0, 0), 0.04, 0.9, "Ciudad_Metal", segs=6)
    p.cilindro(M, (0, 0.25, 0.55), 0.2, 0.5, "Ciudad_Hierro", segs=12)


def contenedor(p, x, y, ang):
    M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(ang, 4, "Z")
    p.caja(M, (0, 0, 0.75), (1.8, 1.1, 1.15), "Ciudad_Plastico_Verde")
    p.caja(M, (0, 0, 1.36), (1.85, 1.15, 0.08), "Ciudad_Plastico_Verde")
    for dx in (-0.7, 0.7):
        for dy in (-0.4, 0.4):
            p.cilindro(M @ Matrix.Translation((dx, dy, 0.09)) @ Matrix.Rotation(math.pi / 2, 4, "X"),
                       (0, 0, 0), 0.09, 0.06, "Ciudad_Plastico_Negro", segs=8)


# ---------------------------------------------------------------- manzanas

ESTILOS = {
    1: {  # noreste: kiosco en la esquina
        "esquina": ({"tipo": "kiosco", "muro": "Ciudad_Revoque_Crema", "pisos": 1, "balcones": False,
                     "cartel": "Cartel_Kiosco"}, 7.2),
        "a1": ({"tipo": "antigua", "muro": "Ciudad_Revoque_Ocre", "madera": "Ciudad_Madera_Verde", "puerta": 0}, 5.4),
        "a2": ({"tipo": "edificio", "muro": "Ciudad_Revoque_Blanco", "pisos": 4, "balcones": True}, 15.2),
        "b1": ({"tipo": "ladrillo", "muro": "Ciudad_Ladrillo"}, 6.4),
        "b2": ({"tipo": "antigua", "muro": "Ciudad_Revoque_Celeste", "madera": "Ciudad_Madera_Marron", "puerta": 1}, 5.2),
    },
    2: {  # noroeste
        "esquina": ({"tipo": "comercio", "muro": "Ciudad_Revoque_Gris", "pisos": 2, "balcones": True,
                     "vidriera": True, "cartel": "Cartel_Almacen"}, 10.0),
        "a1": ({"tipo": "ladrillo", "muro": "Ciudad_Ladrillo"}, 6.4),
        "a2": ({"tipo": "antigua", "muro": "Ciudad_Revoque_Rosa", "madera": "Ciudad_Madera_Verde", "puerta": 2}, 5.6),
        "b1": ({"tipo": "edificio", "muro": "Ciudad_Revoque_Crema", "pisos": 5, "balcones": True}, 18.2),
        "b2": ({"tipo": "comercio", "muro": "Ciudad_Revoque_Verde", "pisos": 1}, 7.0),
    },
    3: {  # sudoeste
        "esquina": ({"tipo": "antigua", "muro": "Ciudad_Revoque_Blanco", "madera": "Ciudad_Madera_Verde", "puerta": 0}, 5.8),
        "a1": ({"tipo": "comercio", "muro": "Ciudad_Revoque_Ocre", "pisos": 1}, 7.0),
        "a2": ({"tipo": "edificio", "muro": "Ciudad_Revoque_Gris", "pisos": 3, "balcones": True}, 12.0),
        "b1": ({"tipo": "antigua", "muro": "Ciudad_Revoque_Crema", "madera": "Ciudad_Madera_Marron", "puerta": 1}, 5.2),
        "b2": ({"tipo": "ladrillo", "muro": "Ciudad_Ladrillo"}, 6.4),
    },
    4: {  # sudeste
        "esquina": ({"tipo": "edificio", "muro": "Ciudad_Revoque_Celeste", "pisos": 6, "balcones": True}, 21.0),
        "a1": ({"tipo": "antigua", "muro": "Ciudad_Revoque_Crema", "madera": "Ciudad_Madera_Verde", "puerta": 1}, 5.4),
        "a2": ({"tipo": "comercio", "muro": "Ciudad_Revoque_Rosa", "pisos": 1}, 7.2),
        "b1": ({"tipo": "comercio", "muro": "Ciudad_Revoque_Blanco", "pisos": 2, "balcones": True}, 9.8),
        "b2": ({"tipo": "antigua", "muro": "Ciudad_Revoque_Ocre", "madera": "Ciudad_Madera_Verde", "puerta": 0}, 5.0),
    },
}


def manzana(col, metros, cuadrante, sx, sy, rng):
    """Arma una manzana en el cuadrante (sx, sy) a partir del trazado del noreste."""
    L, O = LINEA, OCHAVA
    lotes = {
        "esquina": ([(L, L + O), (L + O, L), (20, L), (20, 20), (L, 20)],
                    [((L, 20), (L, L + O)), ((L, L + O), (L + O, L)), ((L + O, L), (20, L))]),
        "a1": ([(20, L), (28.66, L), (28.66, 21), (20, 21)], [((20, L), (28.66, L))]),
        "a2": ([(28.66, L), (LIMITE, L), (LIMITE, 22), (28.66, 22)], [((28.66, L), (LIMITE, L))]),
        "b1": ([(L, 20), (19, 20), (19, 29), (L, 29)], [((L, 29), (L, 20))]),
        "b2": ([(L, 29), (18, 29), (18, LIMITE), (L, LIMITE)], [((L, LIMITE), (L, 29))]),
    }
    espejar = sx * sy < 0
    obs = []
    for clave, (huella, frentes) in lotes.items():
        estilo, alto = ESTILOS[cuadrante][clave]
        huella = [(sx * x, sy * y) for x, y in huella]
        frentes = [((sx * a[0], sy * a[1]), (sx * b[0], sy * b[1])) for a, b in frentes]
        if espejar:
            huella.reverse()
            frentes = [(b, a) for a, b in reversed(frentes)]
        p = Pieza(f"Manzana{cuadrante}_{clave}")
        edificio(p, huella, frentes, alto, estilo, rng)
        obs.append(p.objeto(col, metros))
    return obs


def equipamiento(col, metros, rng):
    p = Pieza("Arboles")
    for sx, sy in ((1, 1), (-1, 1), (-1, -1), (1, -1)):
        for d in (16.0, 30.0):
            platano(p, sx * d, sy * (MEDIA_CALLE + 0.9), rng)
            platano(p, sx * (MEDIA_CALLE + 0.9), sy * (d + 2), rng)
    p.objeto(col, metros)
    q = Pieza("Mobiliario")
    for sx, sy in ((1, 1), (-1, 1), (-1, -1), (1, -1)):
        hacia = math.atan2(-sy, -sx) + math.pi / 4
        columna_luz(q, sx * (MEDIA_CALLE + 0.5), sy * (LINEA + 3.5), math.pi if sx > 0 else 0)
        cesto(q, sx * 12.5, sy * (MEDIA_CALLE + 0.5))
    semaforo(q, MEDIA_CALLE + 0.9, MEDIA_CALLE + 2.7, -math.pi / 2,
             cartel=[("Cartel_Calle_Ribera", 0.0, 0.0), ("Cartel_Calle_Ceibos", math.pi / 2, 0.2)])
    semaforo(q, -(MEDIA_CALLE + 0.9), -(MEDIA_CALLE + 2.7), math.pi / 2)
    semaforo(q, MEDIA_CALLE + 2.7, -(MEDIA_CALLE + 0.9), 0.0)
    contenedor(q, -14.0, MEDIA_CALLE - 1.0, 0.0)
    contenedor(q, 2.6 + MEDIA_CALLE - 4.6, -22.0, math.pi / 2)
    q.objeto(col, metros)


def construir(col, metros, semilla=7):
    rng = random.Random(semilla)
    suelo(col, metros)
    for cuadrante, (sx, sy) in ((1, (1, 1)), (2, (-1, 1)), (3, (-1, -1)), (4, (1, -1))):
        manzana(col, metros, cuadrante, sx, sy, rng)
    equipamiento(col, metros, rng)
    return list(col.objects)
