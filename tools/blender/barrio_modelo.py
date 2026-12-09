# Barrio de prueba (H2.1): un pedazo del Centro (4 x 4 manzanas), la Costanera sobre la barranca con el
# Monumento y el Puente, que es el Paso de salida al Cordón. Sigue la maqueta aprobada (lámina 2).
# Ejes: X este, Y norte, Z arriba; el origen es la esquina sudoeste de la calle del borde oeste.
# Reutiliza las piezas de fachada de la esquina (esquina.py). Todo es inventado y genérico.
import math
import random

from mathutils import Matrix, Vector

import esquina
from esquina import Pieza, edificio, frente

# ---------------------------------------------------------------- trazado (metros)
PASO = 90.0            # de una manzana a la siguiente
CALLE = 15.0           # de línea de edificación a línea de edificación (vereda 3 + calzada 9 + vereda 3)
LADO = PASO - CALLE    # manzana edificada: 75 m
VEREDA = 3.0
OCHAVA = 4.0
ALTO_VEREDA = esquina.ALTO_VEREDA
COLUMNAS = [CALLE + PASO * i for i in range(4)]       # x0 de cada manzana (oeste a este)
FILAS = [CALLE + PASO * j for j in range(4)]          # y0 de cada manzana (sur a norte)
X_AVENIDA = COLUMNAS[-1] + LADO                       # 360: línea de edificación sobre la Costanera
X_PARQUE = X_AVENIDA + 24.0                           # 384: avenida de 24 m (veredas y calzada de 18)
X_BARRANCA = X_PARQUE + 40.0                          # 424: borde de la barranca
X_PASEO = X_BARRANCA + 20.0                           # 444: pie de la barranca
X_RIO = X_PASEO + 14.0                                # 458: baranda del paseo bajo
Z_PASEO = -8.0
Z_AGUA = -9.2
Y_NORTE = FILAS[-1] + LADO + CALLE                    # 375: línea de edificación del borde norte
PEATONAL = (FILAS[1] + LADO, FILAS[2])                # la calle entre la 2.ª y la 3.ª fila es peatonal
# El Puente: sale de la avenida hacia el este
PUENTE_Y = (392.0, 410.0)
PUENTE_FIN = 1250.0                                   # la otra orilla
PASO_X = 560.0                                        # línea del Paso de salida
ENTRADA_X = 770.0                                     # donde aparece quien viene del Cordón
TOPE_X = 790.0                                        # fin de lo jugable sobre el puente
PILONES = (600.0, 1000.0)
ESCALERAS = [(58.0, 63.0), (180.0, 195.0), (318.0, 323.0)]   # (y0, y1) de las escaleras de la barranca
LARGO_VISUAL = (-300.0, 700.0)                        # hasta dónde se extienden la avenida, el parque y el río


def z_puente(x):
    """Altura del tablero: sube de 0 a 7 m entre x 400 y 540 (rampa del 5 %)."""
    if x <= 400:
        return 0.0
    if x >= 540:
        return 7.0
    return 7.0 * (x - 400) / 140.0


# ---------------------------------------------------------------- materiales propios del barrio
MATERIALES_BARRIO = {
    "Ciudad_Pasto": ("Pasto", (1, 1, 1), None, 0),
    "Ciudad_Baldosa_Peatonal": ("Baldosa", (1.25, 1.08, 0.88), None, 0),
    "Ciudad_Piedra": ("Hormigon", (1.45, 1.38, 1.25), None, 0),
    "Ciudad_Chapa": ("ChapaPersiana", (0.85, 0.9, 0.95), None, 0.5),
    "Ciudad_Pintura_Amarilla": (None, (0.6, 0.45, 0.04), 0.35, 0.0),
    "Ciudad_Agua": (None, (0.12, 0.08, 0.04), 0.85, 0.0),
    "Invisible": (None, (1, 0, 1), 0.0, 0.0),
}
CARTELES_BARRIO = {
    "Cartel_Farmacia": ("FARMACIA", "PERFUMERÍA  ·  TURNOS", (0.04, 0.32, 0.16), (1, 1, 1), 1024, 256),
    "Cartel_Electro": ("ELECTRO DEL RÍO", "TV  ·  AUDIO  ·  LÍNEA BLANCA", (0.04, 0.1, 0.32), (1, 0.93, 0.6), 1024, 256),
    "Cartel_Bar": ("BAR LA BARRANCA", "CAFÉ  ·  MINUTAS", (0.12, 0.06, 0.03), (1, 0.82, 0.48), 1024, 256),
    "Cartel_Banco": ("BANCO RIBEREÑO", "", (0.08, 0.1, 0.12), (0.88, 0.76, 0.44), 1024, 160),
    "Cartel_Comisaria": ("COMISARÍA 4.ª", "SECCIONAL DEL CENTRO", (0.04, 0.09, 0.28), (1, 1, 1), 1024, 256),
    "Cartel_MesaEntradas": ("MESA DE ENTRADAS", "", (0.04, 0.09, 0.28), (1, 1, 1), 1024, 192),
    "Cartel_Estacion": ("ESTACIÓN DE SERVICIO", "COMBUSTIBLES  ·  MINIMERCADO", (0.62, 0.08, 0.04), (1, 1, 1), 1024, 256),
    "Cartel_Playa": ("ESTACIONAMIENTO", "POR HORA", (0.08, 0.18, 0.42), (1, 1, 1), 1024, 256),
    "Cartel_Limite_Entrada": ("BIENVENIDOS A LA CIUDAD", "ZONA CON POLICÍA", (0.05, 0.22, 0.12), (1, 1, 1), 1024, 192),
    "Cartel_Limite_Salida": ("FIN DE LA CIUDAD", "EL CORDÓN: SIN LEY", (0.05, 0.22, 0.12), (1, 1, 1), 1024, 192),
}
MUROS = ["Ciudad_Revoque_Crema", "Ciudad_Revoque_Ocre", "Ciudad_Revoque_Gris", "Ciudad_Revoque_Rosa",
         "Ciudad_Revoque_Celeste", "Ciudad_Revoque_Blanco", "Ciudad_Revoque_Verde"]


def registrar_materiales():
    """Suma los materiales del barrio a la tabla de la esquina (las UV dependen de la textura)."""
    esquina.MATERIALES.update(MATERIALES_BARRIO)


# ---------------------------------------------------------------- geometría básica

def solido(p, arriba, abajo, mat_arriba, mat_lados, mat_abajo=None):
    """Sólido de caras planas entre dos polígonos (antihorarios vistos de arriba) con el mismo número de puntos."""
    bm = p.bm
    va = [bm.verts.new(v) for v in arriba]
    vb = [bm.verts.new(v) for v in abajo]
    f = bm.faces.new(va)
    f.material_index = p.mat(mat_arriba)
    if mat_abajo:
        f = bm.faces.new(list(reversed(vb)))
        f.material_index = p.mat(mat_abajo)
    n = len(va)
    for i in range(n):
        j = (i + 1) % n
        f = bm.faces.new((vb[i], vb[j], va[j], va[i]))
        f.material_index = p.mat(mat_lados)


def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def barra(p, a, b, radio, mat, segs=4):
    """Cilindro fino entre dos puntos (cables, caños)."""
    a, b = Vector(a), Vector(b)
    d = b - a
    eje = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    p.cilindro(Matrix.Identity(4), a, radio, d.length, mat, segs=segs, eje=eje)


TRONCOS = []   # (x, y, z, radio, alto) de cada tronco: el choque va en Invisible_Troncos (la copa se atraviesa)


def arbol(p, x, y, z, rng, alto=1.0):
    """Árbol de vereda o de parque (plátano o tipa genérico), liviano."""
    M = Matrix.Translation((x, y, z))
    TRONCOS.append((x, y, z, 0.2 * alto, 3.2 * alto))
    p.cilindro(M, (0, 0, 0), 0.2 * alto, 3.2 * alto, "Ciudad_Corteza", segs=7, radio_arriba=0.13 * alto)
    for _ in range(8):
        a = rng.uniform(0, 6.28)
        r = rng.uniform(0.3, 2.0) * alto
        c = (math.cos(a) * r, math.sin(a) * r, (rng.uniform(4.2, 6.6) - 0.25 * r) * alto)
        p.bola(M, c, rng.uniform(1.1, 1.7) * alto, "Ciudad_Follaje", sub=1, ruido=0.2, achatar=0.8, rng=rng)


def farol(p, x, y, z, hacia, alto=8.0):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(hacia, 4, "Z")
    p.cilindro(M, (0, 0, 0), 0.11, alto, "Ciudad_Metal", segs=8, radio_arriba=0.06)
    p.caja(M, (0.9, 0, alto - 0.05), (1.9, 0.06, 0.06), "Ciudad_Metal")
    p.caja(M, (1.85, 0, alto - 0.15), (0.6, 0.28, 0.14), "Ciudad_Metal")
    p.caja(M, (1.85, 0, alto - 0.23), (0.5, 0.22, 0.03), "Ciudad_Luminaria")


def banco_plaza(p, x, y, z, ang):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(ang, 4, "Z")
    p.caja(M, (0, 0, 0.45), (1.8, 0.45, 0.06), "Ciudad_Madera_Verde")
    p.caja(M, (0, 0.22, 0.75), (1.8, 0.05, 0.4), "Ciudad_Madera_Verde")
    for dx in (-0.75, 0.75):
        p.caja(M, (dx, 0, 0.22), (0.08, 0.45, 0.45), "Ciudad_Hierro")


def baranda(p, x0, y0, x1, y1, z0, z1=None, alto=1.1, paso=2.0):
    """Baranda de caños: postes cada `paso` metros y dos pasamanos, de (x0, y0, z0) a (x1, y1, z1)."""
    z1 = z0 if z1 is None else z1
    largo = math.hypot(x1 - x0, y1 - y0)
    n = max(1, int(largo / paso))
    for k in range(n + 1):
        t = k / n
        x, y, z = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t
        p.caja(Matrix.Identity(4), (x, y, z + alto / 2), (0.06, 0.06, alto), "Ciudad_Hierro")
    for h in (alto, alto * 0.5):
        barra(p, (x0, y0, z0 + h), (x1, y1, z1 + h), 0.03, "Ciudad_Hierro")


# ---------------------------------------------------------------- manzanas

def esquinas(x0, y0):
    """Las 4 esquinas de una manzana (antihorario desde el sudoeste) y la dirección de cada lado."""
    x1, y1 = x0 + LADO, y0 + LADO
    return [((x0, y0), (1, 0)), ((x1, y0), (0, 1)), ((x1, y1), (-1, 0)), ((x0, y1), (0, -1))]


def punto(lado, u, v):
    """Punto a `u` metros por el lado y `v` metros hacia adentro de la manzana."""
    (cx, cy), (dx, dy) = lado
    return (cx + dx * u - dy * v, cy + dy * u + dx * v)


def lote_medio(lado, a, b, fondo):
    huella = [punto(lado, a, 0), punto(lado, b, 0), punto(lado, b, fondo), punto(lado, a, fondo)]
    return huella, [(huella[0], huella[1])]


def lote_esquina(lado, c):
    """Lote de la esquina al final de `lado`, con ochava; tres frentes."""
    S, O = LADO, OCHAVA
    pts = [punto(lado, S - c, 0), punto(lado, S - O, 0), punto(lado, S, O), punto(lado, S, c), punto(lado, S - c, c)]
    return pts, [(pts[0], pts[1]), (pts[1], pts[2]), (pts[2], pts[3])]


def estilo_al_azar(zona, rng, largo):
    muro = rng.choice(MUROS)
    tirada = rng.random()
    if zona == "centro":
        if tirada < 0.5 and largo >= 7:
            pisos = rng.randint(3, 9)
            return {"tipo": "edificio", "muro": muro, "pisos": pisos, "balcones": rng.random() < 0.7}, 4.0 + 2.8 * pisos
        if tirada < 0.78:
            pisos = rng.randint(1, 2)
            return ({"tipo": "comercio", "muro": muro, "pisos": pisos, "balcones": pisos > 1},
                    4.6 + 3.0 * (pisos - 1) + rng.uniform(0.6, 1.4))
        return {"tipo": "antigua", "muro": muro, "madera": rng.choice(["Ciudad_Madera_Verde", "Ciudad_Madera_Marron"]),
                "puerta": rng.randint(0, 1)}, rng.uniform(6.2, 7.8)
    if zona == "casas":
        if tirada < 0.5:
            return {"tipo": "antigua", "muro": muro, "madera": rng.choice(["Ciudad_Madera_Verde", "Ciudad_Madera_Marron"]),
                    "puerta": rng.randint(0, 1)}, rng.uniform(5.4, 7.2)
        if tirada < 0.8:
            return {"tipo": "ladrillo", "muro": "Ciudad_Ladrillo"}, rng.uniform(5.8, 6.8)
        return {"tipo": "comercio", "muro": muro, "pisos": 1}, rng.uniform(4.6, 5.4)
    # depósitos
    if tirada < 0.5:
        return {"tipo": "ladrillo", "muro": "Ciudad_Ladrillo"}, rng.uniform(6.0, 8.0)
    return {"tipo": "comercio", "muro": rng.choice(["Ciudad_Revoque_Gris", "Ciudad_Revoque_Blanco"]), "pisos": 1}, rng.uniform(5.5, 7.5)


class Manzana:
    """Una manzana: lotes alrededor del pulmón, con lotes especiales (comercios a robar, banco, comisaría)."""

    def __init__(self, nombre, x0, y0, zona, rng, lados=(0, 1, 2, 3), esquinas_hechas=None, especiales=None,
                 esquina_grande=None):
        self.nombre, self.x0, self.y0, self.zona, self.rng = nombre, x0, y0, zona, rng
        self.lados = lados
        # esquina k = la que cierra el lado k (entre el lado k y el k+1)
        self.esquinas_hechas = esquinas_hechas if esquinas_hechas is not None else [
            k for k in range(4) if k in lados or (k + 1) % 4 in lados]
        self.especiales = especiales or {}      # {lado: (estilo, alto, nombre_marca)}
        self.esquina_grande = esquina_grande    # (k, tamaño) para la estación de servicio
        self.marcas = []

    def tamano_esquina(self, k):
        if self.esquina_grande and self.esquina_grande[0] == k:
            return self.esquina_grande[1]
        return 16.0

    def construir(self, p):
        L = esquinas(self.x0, self.y0)
        rng = self.rng
        for k in self.esquinas_hechas:
            if self.esquina_grande and self.esquina_grande[0] == k:
                continue
            huella, frentes = lote_esquina(L[k], 16.0)
            estilo, alto = estilo_al_azar(self.zona, rng, 12.0)
            if estilo["tipo"] == "edificio":
                estilo["tipo"] = "comercio"
                estilo["vidriera"] = rng.random() < 0.4
            edificio(p, huella, frentes, alto, estilo, rng)
        for k in self.lados:
            a = self.tamano_esquina((k - 1) % 4)
            b = LADO - self.tamano_esquina(k)
            especial = self.especiales.get(k)
            # "reparto": el ancho con que se reparten los vecinos. Si el lote especial creció después (el pasillo del
            # kiosco), crece hacia el lote vecino de la derecha y el resto del barrio queda igual.
            fin_especial = None
            if especial:
                medio, ancho = (a + b) / 2, especial[0]["ancho"]
                reparto = especial[0].get("reparto", ancho)
                tramos = [(a, medio - reparto / 2), (medio + reparto / 2, b)]
                fin_especial = medio - reparto / 2 + ancho
                self.lote_especial(p, L[k], medio - reparto / 2, fin_especial, especial)
            else:
                tramos = [(a, b)]
            for t0, t1 in tramos:
                lotes = partir(t0, t1, rng)
                if not lotes and t1 - t0 > 0.05:
                    # Tramo de menos de 3 m: se cierra con una medianera maciza (si quedara vacío, sería una rendija
                    # por donde meterse al pulmón de la manzana).
                    huella, _ = lote_medio(L[k], t0, t1, 14.0)
                    p.prisma(huella, ALTO_VEREDA, ALTO_VEREDA + 9.0, "Ciudad_Techo", "Ciudad_Revoque_Gris")
                for c0, c1 in lotes:
                    if fin_especial is not None and c0 < fin_especial < c1:
                        c0 = fin_especial
                    estilo, alto = estilo_al_azar(self.zona, rng, c1 - c0)
                    huella, frentes = lote_medio(L[k], c0, c1, rng.uniform(10.0, 16.0))
                    edificio(p, huella, frentes, alto, estilo, rng)

    def lote_especial(self, p, lado, c0, c1, especial):
        estilo, alto, marca = especial
        huella, frentes = lote_medio(lado, c0, c1, 14.0)
        self.marcas += construir_especial(p, huella, frentes, alto, estilo, self.rng, marca)
        u = (c0 + c1) / 2
        self.marcas.append((marca, (*punto(lado, u, -1.6), ALTO_VEREDA)))


def partir(a, b, rng):
    """Corta el tramo [a, b] del frente en lotes de 7 a 17 m (ninguno menor de 6 m)."""
    if b - a < 3.0:
        return []
    cortes = [a]
    while cortes[-1] < b - 0.1:
        resto = b - cortes[-1]
        ancho = rng.uniform(7.0, 17.0)
        if resto - ancho < 6.0:
            ancho = resto
        cortes.append(cortes[-1] + ancho)
    return list(zip(cortes, cortes[1:]))


def construir_especial(p, huella, frentes, alto, estilo, rng, marca):
    """Arma el lote especial; devuelve marcas extra para el juego."""
    tipo = estilo["tipo"]
    if tipo == "local":
        return local_con_interior(p, frentes, alto, estilo, marca)
    if tipo == "banco":
        return banco_con_interior(p, frentes, alto, estilo, marca)
    if tipo == "comisaria":
        return comisaria_con_interior(p, frentes, alto, estilo, marca)
    if tipo in ("banco", "institucion"):
        muro = estilo["muro"]
        p.prisma(huella, ALTO_VEREDA, ALTO_VEREDA + alto, "Ciudad_Techo", "Ciudad_Revoque_Gris")
        M, largo = frente(*frentes[0])
        fachada_institucion(p, M, largo, alto, muro, estilo["cartel"], columnas=tipo == "banco")
        p.caja(M, (largo / 2, -0.005, alto / 2), (largo, 0.01, alto), muro)
    else:
        edificio(p, huella, frentes, alto, estilo, rng)
    return []


# ---------------------------------------------------------------- local con interior (golpes chicos, H2.3)
PASILLO = 2.6        # pasillo lateral que lleva a la puerta de servicio (paso mínimo del mundo: 2,4 m libres)
PASILLO_ORIGINAL = 1.8   # con el que se repartieron los lotes vecinos (no mover el resto del barrio)
FONDO_LOCAL = 14.0
ALTO_INTERIOR = 3.4
PARED = 0.2
DIVISION_Y = 8.0     # pared entre el salón y el depósito
PUERTA_FRENTE = (4.6, 5.8)
VIDRIERA_FRENTE = (0.6, 3.9)
PUERTA_SERVICIO = (10.6, 11.6)   # tramo de la pared del pasillo (en Y local)
PUERTA_DIVISION = (0.8, 1.9)


def local_con_interior(p, frentes, alto, estilo, marca):
    """Local hueco: salón al frente, depósito al fondo y pasillo lateral con la puerta de servicio.
    Los muebles, las puertas que se abren y las personas los pone Unity (marcas Marca_<marca>_O/X/Y = ejes
    locales: X a lo largo del frente, Y hacia adentro, Z arriba, con origen en la vereda)."""
    M, largo = frente(*frentes[0])
    W, D, H, t = largo - PASILLO, FONDO_LOCAL, ALTO_INTERIOR, PARED
    muro, interior = estilo["muro"], "Ciudad_Revoque_Blanco"

    def caja(x0, y0, z0, x1, y1, z1, mat):
        p.caja(M, ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (x1 - x0, y1 - y0, z1 - z0), mat)

    def pared_con_hueco(eje, fijo, a, b, huecos, z_hueco, mat, espesor=t):
        """Pared a lo largo de X (eje 'x', y = fijo) o de Y (eje 'y', x = fijo) de a a b, con huecos."""
        cortes = [a] + [v for h in huecos for v in h] + [b]
        for i in range(0, len(cortes), 2):
            u0, u1 = cortes[i], cortes[i + 1]
            if u1 - u0 > 1e-3:
                tramo(eje, fijo, u0, u1, 0.0, H, mat, espesor)
        for h0, h1 in huecos:
            tramo(eje, fijo, h0, h1, z_hueco, H, mat, espesor)

    def tramo(eje, fijo, u0, u1, z0, z1, mat, espesor):
        if eje == "x":
            caja(u0, fijo, z0, u1, fijo + espesor, z1, mat)
        else:
            caja(fijo, u0, z0, fijo + espesor, u1, z1, mat)

    # pisos y techo
    caja(0, 0, -0.1, W, D, 0.0, "Ciudad_Baldosa")
    caja(W, 0, -0.1, largo, D, 0.0, "Ciudad_Hormigon")
    caja(0, 0, H, W, D, H + 0.02, interior)                      # cielorraso
    caja(-0.05, -0.05, H + 0.02, W + 0.05, D, H + 0.4, "Ciudad_Techo")
    # paredes del local
    pared_con_hueco("y", 0.0, t, D, [], 0, interior)                           # oeste (local)
    pared_con_hueco("x", D - t, 0.0, W, [], 0, interior)                         # fondo
    pared_con_hueco("y", W - t, t, D - t, [PUERTA_SERVICIO], 2.2, interior)    # da al pasillo
    pared_con_hueco("x", DIVISION_Y, t, W - t, [PUERTA_DIVISION], 2.2, interior)
    # frente: vidriera y puerta
    v0, v1 = VIDRIERA_FRENTE
    d0, d1 = PUERTA_FRENTE
    caja(0, 0, 0, v0, t, H, interior)
    caja(v0, 0, 0, v1, t, 0.6, interior)
    caja(v0, 0, 2.6, v1, t, H, interior)
    caja(v1, 0, 0, d0, t, H, interior)
    caja(d0, 0, 2.4, d1, t, H, interior)
    caja(d1, 0, 0, W, t, H, interior)
    caja(v0, 0.08, 0.6, v1, 0.1, 2.6, "Ciudad_Vidriera")
    for x in (v0 + 0.03, (v0 + v1) / 2, v1 - 0.03):
        caja(x - 0.03, 0.04, 0.6, x + 0.03, 0.14, 2.6, "Ciudad_Aluminio")
    # piel de la fachada (del lado de la calle) y parapeto hasta el alto del local
    caja(0, -0.04, 0, v0, 0.0, H, muro)
    caja(v0, -0.04, 0, v1, 0.0, 0.6, muro)
    caja(v1, -0.04, 0, d0, 0.0, H, muro)
    caja(d1, -0.04, 0, W, 0.0, H, muro)
    caja(v0, -0.04, 2.6, v1, 0.0, H, muro)
    caja(d0, -0.04, 2.4, d1, 0.0, H, muro)
    caja(-0.05, -0.05, H, W + 0.05, 0.25, alto, muro)
    pared_con_hueco("y", W, 0.0, D, [PUERTA_SERVICIO], 2.2, muro, espesor=0.04)   # lado del pasillo, por afuera
    for x0, x1 in ((d0 - 0.06, d0), (d1, d1 + 0.06)):            # marco de la puerta
        caja(x0, -0.06, 0, x1, t + 0.02, 2.4, "Ciudad_Aluminio")
    caja(d0, -0.06, 2.34, d1, t + 0.02, 2.4, "Ciudad_Aluminio")
    caja(d0 - 0.1, -0.3, -0.02, d1 + 0.1, 0.0, 0.04, "Ciudad_Hormigon")    # umbral
    caja(0.2, -0.3, 2.75, W - 0.2, -0.05, 2.85, "Ciudad_Persiana")          # persiana enrollada
    ancho_cartel = min(W - 0.6, 6.0)
    p.caja(M, (W / 2, -0.32, H - 0.45 + ancho_cartel / 8.0), (ancho_cartel, 0.08, ancho_cartel / 4.0), estilo["cartel"])
    # pasillo: pared del vecino, fondo y una reja abierta al frente
    caja(largo - 0.12, 0, 0, largo, D, H + 0.4, muro)
    caja(W, D - t, 0, largo, D, H, interior)
    for k in range(9):    # reja del pasillo, abierta contra la pared del local
        caja(W + 0.06, 0.1 + k * 0.18, 0.05, W + 0.09, 0.13 + k * 0.18, 2.1, "Ciudad_Hierro")
    for z in (0.1, 1.05, 2.05):
        caja(W + 0.05, 0.08, z, W + 0.1, 1.6, z + 0.05, "Ciudad_Hierro")
    caja(W + 0.04, -0.03, 2.1, largo - 0.12, 0.03, 2.16, "Ciudad_Hierro")
    # marcas: ejes del local (Unity arma los muebles con ellos)
    o = M @ Vector((0, 0, 0))
    ex = M @ Vector((1, 0, 0))
    ey = M @ Vector((0, 1, 0))
    return [(marca + "_O", tuple(o)), (marca + "_X", tuple(ex)), (marca + "_Y", tuple(ey))]


def fachada_institucion(p, M, largo, alto, muro, cartel, columnas, puerta_abierta=False):
    """Frente de banco o comisaría: zócalo de piedra, ventanas altas, portal al medio y cartel grande."""
    if puerta_abierta:     # el zócalo se corta en el portal, para poder entrar
        resto = (largo - BANCO_PUERTA) / 2
        for x in (resto / 2, largo - resto / 2):
            p.caja(M, (x, -0.05, 0.5), (resto, 0.1, 1.0), "Ciudad_Piedra")
    else:
        p.caja(M, (largo / 2, -0.05, 0.5), (largo, 0.1, 1.0), "Ciudad_Piedra")
    p.caja(M, (largo / 2, -0.18, alto - 0.6), (largo + 0.3, 0.36, 0.5), muro)
    p.caja(M, (largo / 2, -0.1, alto + 0.25), (largo + 0.1, 0.2, 0.5), muro)
    portal = 4.0
    _, _, _, _, w_tex, h_tex = CARTELES_BARRIO[cartel]
    ancho = min(largo - 2, 9.0)
    alto_cartel = ancho * h_tex / w_tex
    n = max(2, int(largo / 3.6))
    paso = largo / n
    for i in range(n):
        x = paso * (i + 0.5)
        if abs(x - largo / 2) < ancho / 2 + 0.4:
            continue
        for z0, h in ((1.4, 2.6), (5.0, 2.2), (8.6, 2.2)):
            if z0 + h > alto - 1.2:
                break
            p.caja(M, (x, -0.01, z0 + h / 2), (1.5, 0.02, h), "Ciudad_Vidrio")
            p.caja(M, (x, -0.06, z0 - 0.06), (1.8, 0.12, 0.1), "Ciudad_Piedra")
            for k in range(7):
                p.caja(M, (x - 0.7 + k * 0.233, -0.12, z0 + h / 2), (0.02, 0.02, h), "Ciudad_Hierro")
        if columnas:
            p.caja(M, (x - paso / 2, -0.25, alto / 2), (0.7, 0.5, alto - 0.4), "Ciudad_Piedra")
    # portal: puerta de dos hojas con escalones (si el edificio tiene interior, las hojas las pone él, abiertas)
    if not puerta_abierta:
        p.caja(M, (largo / 2, -0.02, 1.6), (portal - 1.0, 0.04, 3.2), "Ciudad_Madera_Marron")
    p.caja(M, (largo / 2, -0.03, 3.5), (portal - 1.0, 0.03, 0.5), "Ciudad_Vidrio")
    for dx in (-(portal - 0.5) / 2, (portal - 0.5) / 2):   # marco del portal
        p.caja(M, (largo / 2 + dx, -0.14, 1.95), (0.5, 0.28, 3.9), muro)
    p.caja(M, (largo / 2, -0.14, 3.95), (portal, 0.28, 0.3), muro)
    for k in range(2):
        p.caja(M, (largo / 2, -0.5 - k * 0.35, 0.08 - k * 0.08), (portal + 1.5, 0.35 + k * 0.35, 0.16), "Ciudad_Piedra")
    p.caja(M, (largo / 2, -0.3, 4.2 + alto_cartel / 2), (ancho, 0.1, alto_cartel), cartel)


# ---------------------------------------------------------------- comisaría con hall (F3 parte B)
COMISARIA_FONDO = 14.0
COMISARIA_HALL_ANCHO = 12.0   # centrado en el portal
COMISARIA_HALL_FONDO = 8.5
COMISARIA_HALL_ALTO = 4.2
COMISARIA_MOSTRADOR_Y = (5.0, 5.7)


def comisaria_con_interior(p, frentes, alto, estilo, marca):
    """Comisaría con el hall de la guardia hueco detrás del portal (el resto del edificio, macizo): mesa de entradas
    de pared a pared con el escritorio del agente de guardia detrás y una puerta cerrada a las dependencias; banco de
    espera y cartelera a la izquierda, casilleros para las cosas personales a la derecha.
    Devuelve las marcas: ejes (<marca>_O/X/Y), dónde se para el que se anota (<marca>_Mesa) y dónde va el agente
    (<marca>_Agente). Unity pone al agente, las luces y la mesa de entradas que funciona."""
    M, largo = frente(*frentes[0])
    D, H, t = COMISARIA_FONDO, COMISARIA_HALL_ALTO, BANCO_PARED
    muro, interior, piso = estilo["muro"], "Ciudad_Revoque_Celeste", "Ciudad_Piedra"
    c = largo / 2
    x0, x1, hy = c - COMISARIA_HALL_ANCHO / 2, c + COMISARIA_HALL_ANCHO / 2, COMISARIA_HALL_FONDO

    def caja(xa, ya, za, xb, yb, zb, mat):
        p.caja(M, ((xa + xb) / 2, (ya + yb) / 2, (za + zb) / 2), (xb - xa, yb - ya, zb - za), mat)

    # lo macizo: los costados, el fondo detrás del hall y los pisos de arriba; techo y piso
    caja(0, 0, 0, x0, D, alto, muro)
    caja(x1, 0, 0, largo, D, alto, muro)
    caja(x0, hy, 0, x1, D, alto, muro)
    caja(x0, 0, H, x1, hy, alto, muro)
    caja(-0.02, -0.02, alto - 0.01, largo + 0.02, D + 0.02, alto + 0.03, "Ciudad_Techo")
    caja(x0, 0, -0.12, x1, hy, 0.0, piso)
    caja(x0 + t, t, 0.0, x1 - t, hy - t, 0.01, "Ciudad_Baldosa")
    # paredes del hall por dentro y cielorraso
    caja(x0, t, 0, x0 + t, hy, H, interior)
    caja(x1 - t, t, 0, x1, hy, H, interior)
    caja(x0, hy - t, 0, x1, hy, H, interior)
    caja(x0 + t, t, H - 0.03, x1 - t, hy - t, H, "Ciudad_Revoque_Blanco")
    caja(x0 + t, t, 0, x1 - t, t + 0.02, 0.12, "Ciudad_Hierro")                       # zócalos
    # frente del hall con el portal
    for ya, yb, mat in ((0.0, t, interior), (-0.04, 0.0, muro)):
        caja(x0, ya, 0, c - BANCO_PUERTA / 2, yb, H, mat)
        caja(c + BANCO_PUERTA / 2, ya, 0, x1, yb, H, mat)
        caja(c - BANCO_PUERTA / 2, ya, 3.2, c + BANCO_PUERTA / 2, yb, H, mat)
    fachada_institucion(p, M, largo, alto, muro, estilo["cartel"], columnas=False, puerta_abierta=True)
    for lado in (-1, 1):                                  # hojas del portal abiertas hacia adentro
        xh = c + lado * (BANCO_PUERTA / 2 - 0.03)
        caja(xh - 0.03, t, 0.02, xh + 0.03, t + 1.45, 3.15, "Ciudad_Madera_Marron")
        caja(xh - 0.05, t + 1.3, 1.0, xh + 0.05, t + 1.36, 1.3, "Ciudad_Aluminio")
    caja(c - 1.6, t, 0.0, c + 1.6, t + 1.4, 0.02, "Ciudad_Plastico_Negro")             # felpudo

    # mesa de entradas, de pared a pared (detrás, la guardia)
    my0, my1 = COMISARIA_MOSTRADOR_Y
    caja(x0 + t, my0, 0, x1 - t, my1, 1.05, "Ciudad_Madera_Marron")
    caja(x0 + t, my0 - 0.08, 1.05, x1 - t, my1, 1.1, "Ciudad_Piedra")
    caja(x0 + t, my0 - 0.02, 0.0, x1 - t, my0, 0.12, "Ciudad_Hierro")
    caja(c - 1.1, my1 + 0.5, 0.72, c + 0.6, my1 + 1.2, 0.76, "Ciudad_Madera_Marron")  # escritorio del agente
    for xl in (c - 1.0, c + 0.5):
        caja(xl - 0.03, my1 + 0.55, 0, xl + 0.03, my1 + 1.15, 0.72, "Ciudad_Metal")
    caja(c + 0.05, my1 + 0.85, 0.76, c + 0.5, my1 + 0.9, 1.1, "Ciudad_Plastico_Negro")  # monitor
    caja(c - 0.8, my1 + 0.6, 0.76, c - 0.3, my1 + 0.95, 0.8, "Ciudad_Pintura_Blanca")    # libro de guardia
    caja(c - 1.0, my0 + 0.15, 1.1, c - 0.4, my0 + 0.5, 1.13, "Ciudad_Pintura_Blanca")    # planilla sobre la mesa
    caja(c - 2.6, hy - t - 0.05, 0, c - 1.4, hy - t, 2.2, "Ciudad_Madera_Marron")        # puerta a las dependencias
    caja(c - 1.55, hy - t - 0.1, 1.0, c - 1.48, hy - t - 0.05, 1.15, "Ciudad_Aluminio")
    for x in (x1 - t - 1.2, x1 - t - 2.3):                                              # archivos
        caja(x, hy - t - 0.6, 0, x + 1.0, hy - t, 1.6, "Ciudad_Metal")
    caja(c - 1.6, my0 + 0.02, 2.75, c + 1.6, my0 + 0.08, 3.35, "Cartel_MesaEntradas")   # cartel colgado
    for xl in (c - 1.4, c + 1.4):
        caja(xl - 0.01, my0 + 0.04, 3.35, xl + 0.01, my0 + 0.06, H - 0.03, "Ciudad_Hierro")

    # izquierda: banco de espera contra la pared y cartelera
    bx = x0 + t
    caja(bx + 0.05, 1.3, 0.42, bx + 0.5, 4.3, 0.48, "Ciudad_Madera_Marron")
    caja(bx, 1.3, 0.48, bx + 0.05, 4.3, 0.95, "Ciudad_Madera_Marron")
    for yl in (1.45, 4.15):
        caja(bx + 0.1, yl - 0.03, 0, bx + 0.45, yl + 0.03, 0.42, "Ciudad_Metal")
    caja(bx, 1.8, 1.45, bx + 0.03, 3.8, 2.35, "Ciudad_Madera_Marron")                   # cartelera
    for k, (yy, zz) in enumerate(((2.0, 1.6), (2.55, 1.75), (3.1, 1.55), (2.25, 2.0), (3.35, 1.95))):
        caja(bx + 0.03, yy, zz, bx + 0.04, yy + 0.32, zz + 0.3, "Ciudad_Pintura_Blanca")
    # derecha: casilleros para las cosas personales
    lx = x1 - t
    caja(lx - 0.5, 1.2, 0, lx, 4.4, 1.95, "Ciudad_Metal")
    for k in range(9):
        yy = 1.2 + k * 0.4
        caja(lx - 0.51, yy - 0.01, 0.05, lx - 0.5, yy + 0.01, 1.9, "Ciudad_Hierro")
        caja(lx - 0.53, yy + 0.25, 1.0, lx - 0.51, yy + 0.3, 1.12, "Ciudad_Aluminio")    # manijas
    caja(lx - 0.51, 1.2, 0.95, lx - 0.5, 4.4, 0.97, "Ciudad_Hierro")                     # dos filas
    # macetas en las esquinas del frente
    for x in (x0 + t + 0.5, x1 - t - 0.5):
        p.cilindro(M, (x, t + 0.5, 0.0), 0.26, 0.5, "Ciudad_Hormigon", segs=12, radio_arriba=0.32)
        p.bola(M, (x, t + 0.5, 0.95), 0.45, "Ciudad_Follaje", ruido=0.25, achatar=1.2)

    marcas = [
        (f"{marca}_Mesa", (c, my0 - 0.6, 0.0)),
        (f"{marca}_Agente", (c - 0.3, my1 + 1.55, 0.0)),
    ]
    o = M @ Vector((0, 0, 0))
    ex = M @ Vector((1, 0, 0))
    ey = M @ Vector((0, 1, 0))
    resultado = [(marca + "_O", tuple(o)), (marca + "_X", tuple(ex)), (marca + "_Y", tuple(ey))]
    for nombre, (x, y, z) in marcas:
        resultado.append((nombre, tuple(M @ Vector((x, y, z)))))
    return resultado


# ---------------------------------------------------------------- banco con interior (H3.1)
BANCO_FONDO = 14.0
BANCO_SALON = 5.2          # alto del salón (arriba, los pisos de oficinas, macizos)
BANCO_PARED = 0.3
BANCO_PUERTA = 3.0         # ancho del paso del portal (alto 3.2)
BANCO_MOSTRADOR_Y = (8.6, 9.3)
BANCO_VENTANILLAS = (-10.0, -4.0, 4.0, 10.0)   # respecto del centro del frente
BANCO_TABIQUE_X = 8.8      # tabique del vestíbulo de cajeros (a la derecha de la puerta)
BANCO_CAJEROS_Y = (1.5, 2.7, 3.9)


def banco_con_interior(p, frentes, alto, estilo, marca):
    """Banco con el salón hueco: portal abierto, vestíbulo con cajeros automáticos a la derecha, sala de espera
    a la izquierda, mostrador con ventanillas al fondo y, detrás, oficina y la puerta de la bóveda (cerrada).
    Devuelve las marcas: ejes (<marca>_O/X/Y, igual que el kiosco) y dónde se para el cliente en cada ventanilla y
    cajero, y dónde va cada empleado (Unity pone las personas, los vidrios, las pantallas y las luces)."""
    M, largo = frente(*frentes[0])
    D, H, t = BANCO_FONDO, BANCO_SALON, BANCO_PARED
    muro, interior, piso = estilo["muro"], "Ciudad_Revoque_Blanco", "Ciudad_Piedra"
    c = largo / 2

    def caja(x0, y0, z0, x1, y1, z1, mat):
        p.caja(M, ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (x1 - x0, y1 - y0, z1 - z0), mat)

    # pisos de arriba (macizos), techo y cielorraso del salón
    caja(0, 0, H, largo, D, alto, muro)
    caja(-0.02, -0.02, alto - 0.01, largo + 0.02, D + 0.02, alto + 0.03, "Ciudad_Techo")
    caja(t, t, H - 0.03, largo - t, D - t, H, interior)
    caja(0, 0, -0.12, largo, D, 0.0, piso)
    caja(t, t, 0.0, largo - t, D - t, 0.01, "Ciudad_Baldosa")
    # paredes: costados y fondo
    caja(0, 0, 0, t, D, H, interior)
    caja(largo - t, 0, 0, largo, D, H, interior)
    caja(0, D - t, 0, largo, D, H, interior)
    # frente con el portal y las ventanas de la fachada (mismo reparto que fachada_institucion)
    ancho_cartel = min(largo - 2, 9.0)
    n = max(2, int(largo / 3.6))
    paso = largo / n
    ventanas = [paso * (i + 0.5) for i in range(n) if abs(paso * (i + 0.5) - c) >= ancho_cartel / 2 + 0.4]
    huecos = [(c - BANCO_PUERTA / 2, c + BANCO_PUERTA / 2, 0.0, 3.2)] + [(x - 0.75, x + 0.75, 1.4, 4.0) for x in ventanas]
    huecos.sort()
    for y0, y1, mat in ((0.0, t, interior), (-0.04, 0.0, muro)):
        x = 0.0
        for h0, h1, z0, z1 in huecos:
            caja(x, y0, 0, h0, y1, H, mat)
            if z0 > 0:
                caja(h0, y0, 0, h1, y1, z0, mat)
            caja(h0, y0, z1, h1, y1, H, mat)
            x = h1
        caja(x, y0, 0, largo, y1, H, mat)
    for x in ventanas:                                   # alféizar de adentro
        caja(x - 0.85, t, 1.32, x + 0.85, t + 0.12, 1.4, "Ciudad_Piedra")
    fachada_institucion(p, M, largo, alto, muro, estilo["cartel"], columnas=True, puerta_abierta=True)
    # hojas del portal abiertas hacia adentro, contra la pared
    for lado in (-1, 1):
        xh = c + lado * (BANCO_PUERTA / 2 - 0.03)
        caja(xh - 0.03, t, 0.02, xh + 0.03, t + 1.45, 3.15, "Ciudad_Madera_Marron")
        caja(xh - 0.05, t + 1.3, 1.0, xh + 0.05, t + 1.36, 1.3, "Ciudad_Aluminio")   # tirador
    caja(c - 2.2, t, 0.0, c + 2.2, t + 1.6, 0.02, "Ciudad_Plastico_Negro")          # felpudo

    # vestíbulo de cajeros: tabique de madera a la derecha y los cajeros mirando hacia la puerta
    xt = c + BANCO_TABIQUE_X
    caja(xt, t, 0, xt + 0.2, 5.4, 2.7, "Ciudad_Madera_Marron")
    caja(xt - 0.02, t, 2.7, xt + 0.22, 5.4, 2.8, "Ciudad_Aluminio")
    marcas = []
    for k, y in enumerate(BANCO_CAJEROS_Y):
        caja(xt - 0.6, y - 0.42, 0, xt, y + 0.42, 1.75, "Ciudad_Metal")            # gabinete
        caja(xt - 0.62, y - 0.42, 1.45, xt - 0.6, y + 0.42, 1.75, "Ciudad_Plastico_Verde")
        caja(xt - 0.62, y - 0.22, 1.05, xt - 0.6, y + 0.22, 1.38, "Ciudad_Plastico_Negro")   # marco de la pantalla
        caja(xt - 0.78, y - 0.2, 0.92, xt - 0.6, y + 0.2, 0.97, "Ciudad_Plastico_Negro")     # teclado
        caja(xt - 0.62, y - 0.16, 0.8, xt - 0.6, y + 0.16, 0.83, "Ciudad_Hierro")             # ranura
        marcas.append((f"{marca}_Cajero_{k + 1}", (xt - 1.25, y, 0.0)))
        marcas.append((f"{marca}_Pantalla_{k + 1}", (xt - 0.625, y, 1.215)))
    caja(xt - 2.6, 5.2, 0, xt - 2.45, 5.35, 1.0, "Ciudad_Aluminio")                    # cesto
    # sala de espera: bancos de madera, columnas y macetas
    for y in (3.6, 5.4):
        for x0 in (3.0, 10.0):
            caja(x0, y, 0.42, x0 + 5.0, y + 0.45, 0.48, "Ciudad_Madera_Marron")
            caja(x0, y + 0.42, 0.48, x0 + 5.0, y + 0.47, 0.95, "Ciudad_Madera_Marron")
            for xl in (x0 + 0.2, x0 + 4.8):
                caja(xl - 0.03, y + 0.05, 0, xl + 0.03, y + 0.4, 0.42, "Ciudad_Metal")
    for x in (c - 8.0, c + 8.0):
        p.cilindro(M, (x, 7.0, 0.0), 0.35, H, "Ciudad_Piedra", segs=16)
    for x, y in ((t + 0.5, t + 0.5), (c - 3.0, t + 0.5), (largo - t - 0.5, 6.5), (t + 0.5, 7.5)):
        p.cilindro(M, (x, y, 0.0), 0.28, 0.55, "Ciudad_Hormigon", segs=12, radio_arriba=0.34)
        p.bola(M, (x, y, 1.05), 0.5, "Ciudad_Follaje", ruido=0.25, achatar=1.2)
    caja(c - 3.4, 1.6, 0, c - 3.1, 1.9, 1.25, "Ciudad_Plastico_Blanco")                # expendedor de números

    # mostrador con las ventanillas, y detrás la oficina
    y0, y1 = BANCO_MOSTRADOR_Y
    caja(t, y0, 0, largo - t, y1, 1.05, "Ciudad_Madera_Marron")
    caja(t, y0 - 0.06, 1.05, largo - t, y1, 1.1, "Ciudad_Piedra")
    caja(t, y0 - 0.02, 0.0, largo - t, y0, 0.12, "Ciudad_Hierro")                     # zócalo
    for k, dx in enumerate(BANCO_VENTANILLAS):
        x = c + dx
        caja(x - 1.2, y1 - 0.05, 2.55, x + 1.2, y1, 2.6, "Ciudad_Aluminio")            # marco de arriba del vidrio
        for xm in (x - 1.2, x + 1.2):
            caja(xm - 0.03, y1 - 0.05, 1.1, xm + 0.03, y1, 2.6, "Ciudad_Aluminio")
        caja(x - 0.3, y0 + 0.1, 2.7, x + 0.3, y0 + 0.14, 3.0, "Ciudad_Pintura_Blanca")  # cartelito del número
        caja(x + 0.3, y1 + 0.3, 0.72, x + 1.1, y1 + 0.9, 0.76, "Ciudad_Madera_Marron")  # escritorio del cajero
        caja(x + 0.5, y1 + 0.65, 0.76, x + 0.95, y1 + 0.7, 1.1, "Ciudad_Plastico_Negro")  # monitor
        marcas.append((f"{marca}_Ventanilla_{k + 1}", (x, y0 - 0.55, 0.0)))
        marcas.append((f"{marca}_Empleado_{k + 1}", (x, y1 + 0.55, 0.0)))
        marcas.append((f"{marca}_Vidrio_{k + 1}", (x, y1 - 0.025, 1.85)))
    for x in (3.0, largo - 5.0):                                                      # archivos
        caja(x, D - t - 0.6, 0, x + 2.0, D - t, 1.9, "Ciudad_Metal")
    # la bóveda: puerta de acero redonda, cerrada (los golpes grandes llegan más adelante)
    caja(c - 1.6, D - t - 0.1, 0, c + 1.6, D - t, 3.0, "Ciudad_Hormigon")
    p.cilindro(M, (c, D - t - 0.1, 1.4), 1.15, 0.25, "Ciudad_Metal", segs=28,
               eje=Matrix.Rotation(math.pi / 2, 4, "X"))
    p.cilindro(M, (c, D - t - 0.35, 1.4), 0.08, 0.35, "Ciudad_Aluminio", segs=10,
               eje=Matrix.Rotation(math.pi / 2, 4, "X"))
    for ang in range(0, 360, 60):
        a = math.radians(ang)
        caja(c + 0.25 * math.cos(a) - 0.2, D - t - 0.62, 1.4 + 0.25 * math.sin(a) - 0.025,
             c + 0.25 * math.cos(a) + 0.2, D - t - 0.58, 1.4 + 0.25 * math.sin(a) + 0.025, "Ciudad_Aluminio")
    marcas.append((f"{marca}_Boveda", (c, D - t - 1.0, 0.0)))

    o = M @ Vector((0, 0, 0))
    ex = M @ Vector((1, 0, 0))
    ey = M @ Vector((0, 1, 0))
    resultado = [(marca + "_O", tuple(o)), (marca + "_X", tuple(ex)), (marca + "_Y", tuple(ey))]
    for nombre, (x, y, z) in marcas:
        resultado.append((nombre, tuple(M @ Vector((x, y, z)))))
    return resultado


# ---------------------------------------------------------------- suelo

def vereda(p, x0, y0, x1, y1, redondear=(True, True, True, True), mat="Ciudad_Baldosa"):
    """Vereda alrededor de una manzana [x0,x1]x[y0,y1] (líneas de edificación) con cordón y esquinas curvas."""
    a, b, c, d = x0 - VEREDA, x1 + VEREDA, y0 - VEREDA, y1 + VEREDA
    R = 3.0
    pts = []
    for k, (cx, cy, a0) in enumerate(((a + R, c + R, math.pi), (b - R, c + R, 1.5 * math.pi),
                                      (b - R, d - R, 0.0), (a + R, d - R, 0.5 * math.pi))):
        if redondear[k]:
            pts += esquina.arco(cx, cy, R, a0, a0 + math.pi / 2, n=6)
        else:
            pts.append(((a, b, b, a)[k], (c, c, d, d)[k]))
    p.prisma(pts, -0.05, ALTO_VEREDA, mat, "Ciudad_Cordon")


def sendas(p, cx, cy):
    """Sendas peatonales en las cuatro bocacalles de un cruce centrado en (cx, cy)."""
    for ang in (0, math.pi / 2, math.pi, -math.pi / 2):
        R = Matrix.Translation((cx, cy, 0)) @ Matrix.Rotation(ang, 4, "Z")
        for k in range(9):
            y = -4.5 + 0.5 + k * 1.0
            p.caja(R, (CALLE / 2 + 2.2, y, 0.004), (3.0, 0.5, 0.008), "Ciudad_Pintura_Blanca")
        p.caja(R, (CALLE / 2 + 4.4, -2.25, 0.004), (0.4, 4.5, 0.008), "Ciudad_Pintura_Blanca")


def suelo(col, metros):
    s = Pieza("Calzadas")
    y0, y1 = LARGO_VISUAL
    s.prisma(rect(-400, y0, X_PARQUE, y1), -0.4, 0.0, "Ciudad_Asfalto", "Ciudad_Asfalto", lados=False)
    # avenida: doble línea amarilla al medio y carriles
    xm = X_AVENIDA + 12.0
    for dx in (-0.15, 0.15):
        s.caja(Matrix.Identity(4), (xm + dx, (y0 + 420) / 2, 0.004), (0.12, 420 - y0, 0.008), "Ciudad_Pintura_Amarilla")
    for lx in (xm - 4.5, xm + 4.5):
        for y in range(int(y0), 400, 9):
            s.caja(Matrix.Identity(4), (lx, y + 2, 0.004), (0.12, 3.0, 0.008), "Ciudad_Pintura_Blanca")
    for x in [0.0] + [c + LADO for c in COLUMNAS[:-1]]:
        for y in [0.0] + [f + LADO for f in FILAS]:
            if PEATONAL[0] <= y < PEATONAL[1]:
                continue
            sendas(s, x + CALLE / 2, y + CALLE / 2)
    s.objeto(col, metros)

    v = Pieza("Veredas")
    for x in COLUMNAS:
        for j, y in enumerate(FILAS):
            sur_recto = j == 2   # lados que tocan la peatonal no llevan esquina curva
            norte_recto = j == 1
            vereda(v, x, y, x + LADO, y + LADO, (not sur_recto, not sur_recto, not norte_recto, not norte_recto))
        # la peatonal entre la fila 1 y la 2
        v.prisma(rect(x - VEREDA, PEATONAL[0] + VEREDA, x + LADO + VEREDA, PEATONAL[1] - VEREDA),
                 -0.05, ALTO_VEREDA, "Ciudad_Baldosa_Peatonal", "Ciudad_Cordon")
        for xb in (x - VEREDA + 0.3, x + LADO + VEREDA - 0.3):
            for k in range(6):
                yb = (PEATONAL[0] + PEATONAL[1]) / 2 + (k - 2.5) * 1.6   # centrados: queda paso por el medio
                v.cilindro(Matrix.Identity(4), (xb, yb, ALTO_VEREDA), 0.12, 0.8, "Ciudad_Hierro", segs=8)
    # veredas de los bordes (del otro lado de las calles del perímetro)
    for x in COLUMNAS:
        vereda(v, x, -LADO, x + LADO, 0.0)
        vereda(v, x, Y_NORTE, x + LADO, Y_NORTE + LADO)
    for y in FILAS:
        vereda(v, -LADO, y, 0.0, y + LADO)
    vereda(v, -LADO, -LADO, 0.0, 0.0)
    vereda(v, -LADO, Y_NORTE, 0.0, Y_NORTE + LADO)
    # vereda de la costanera, del lado del parque
    v.prisma(rect(X_PARQUE - VEREDA, y0, X_PARQUE, PUENTE_Y[0]), -0.05, ALTO_VEREDA, "Ciudad_Baldosa", "Ciudad_Cordon")
    v.prisma(rect(X_PARQUE - VEREDA, PUENTE_Y[1], X_PARQUE, y1), -0.05, ALTO_VEREDA, "Ciudad_Baldosa", "Ciudad_Cordon")
    v.objeto(col, metros)


def costanera(col, metros, rng):
    """Parque sobre la barranca, la barranca con sus escaleras, el paseo bajo y el Monumento."""
    y0, y1 = LARGO_VISUAL
    p = Pieza("Costanera")
    for a, b in ((y0, PUENTE_Y[0]), (PUENTE_Y[1], y1)):
        p.prisma(rect(X_PARQUE, a, X_BARRANCA, b), -0.5, ALTO_VEREDA + 0.02, "Ciudad_Pasto", "Ciudad_Cordon")
        # sendero de baldosas a lo largo del parque
        p.prisma(rect(X_PARQUE + 14, a, X_PARQUE + 17, b), -0.5, ALTO_VEREDA + 0.04, "Ciudad_Baldosa", "Ciudad_Cordon")
    # barranca: talud de pasto cortado por las escaleras
    cortes = [y0] + [v for e in ESCALERAS for v in e] + [y1]
    for a, b in zip(cortes[0::2], cortes[1::2]):
        arriba = [(X_BARRANCA, a, ALTO_VEREDA + 0.02), (X_PASEO, a, Z_PASEO), (X_PASEO, b, Z_PASEO), (X_BARRANCA, b, ALTO_VEREDA + 0.02)]
        abajo = [(x, y, Z_PASEO - 1.0) for x, y, _ in arriba]
        solido(p, arriba, abajo, "Ciudad_Pasto", "Ciudad_Hormigon")
    for e0, e1 in ESCALERAS:
        escalera(p, e0, e1)
    # paseo bajo junto al río, baranda y paredón
    p.prisma(rect(X_PASEO, y0, X_RIO, y1), Z_PASEO - 1.0, Z_PASEO, "Ciudad_Baldosa", "Ciudad_Hormigon")
    p.prisma(rect(X_RIO, y0, X_RIO + 0.6, y1), Z_AGUA - 2.0, Z_PASEO + 0.4, "Ciudad_Hormigon", "Ciudad_Hormigon")
    # La baranda va aparte (Detalle_): la cámara la atraviesa, el personaje no.
    d = Pieza("Detalle_Costanera")
    baranda(d, X_RIO + 0.3, -16.0, X_RIO + 0.3, PUENTE_Y[0] - 1, Z_PASEO + 0.4, alto=0.9, paso=2.5)
    d.objeto(col, metros)
    # Monumento: explanada a la salida de la peatonal, torre y mástil
    yc = (PEATONAL[0] + PEATONAL[1]) / 2
    p.prisma(rect(X_PARQUE, yc - 27, X_BARRANCA + 6, yc + 27), -3.0, 0.32, "Ciudad_Piedra", "Ciudad_Piedra")
    for ya, yb in ((yc - 27, ESCALERAS[1][0]), (ESCALERAS[1][1], yc + 27)):
        p.caja(Matrix.Identity(4), (X_BARRANCA + 5.8, (ya + yb) / 2, 0.82), (0.4, yb - ya, 1.0), "Ciudad_Piedra")
    for ya in (yc - 27, yc + 27):
        p.caja(Matrix.Identity(4), (X_BARRANCA + 2.8, ya, 0.82), (6.4, 0.4, 1.0), "Ciudad_Piedra")
    torre = Matrix.Translation((X_PARQUE + 26, yc, 0.32)) @ Matrix.Rotation(math.pi / 4, 4, "Z")
    p.cilindro(torre, (0, 0, 0), 6.5, 2.0, "Ciudad_Piedra", segs=4)
    p.cilindro(torre, (0, 0, 2.0), 4.8, 30.0, "Ciudad_Piedra", segs=4, radio_arriba=3.0)
    p.cilindro(torre, (0, 0, 32.0), 3.4, 1.2, "Ciudad_Piedra", segs=4, radio_arriba=3.4)
    p.cilindro(torre, (0, 0, 33.2), 2.6, 4.0, "Ciudad_Piedra", segs=4, radio_arriba=0.3)
    for k in range(3):   # escalinata alrededor de la base
        p.cilindro(torre, (0, 0, -0.3 + k * 0.2), 9.5 - k * 1.0, 0.2, "Ciudad_Piedra", segs=4)
    p.cilindro(Matrix.Identity(4), (X_PARQUE + 8, yc - 18, 0.32), 0.16, 22.0, "Ciudad_Metal", segs=10, radio_arriba=0.08)
    p.cilindro(Matrix.Identity(4), (X_PARQUE + 8, yc - 18, 0.32), 1.2, 0.8, "Ciudad_Piedra", segs=8)
    p.objeto(col, metros)

    t = Pieza("Arboles_Parque")
    for y in range(int(y0) + 6, int(y1), 16):
        if yc - 30 < y < yc + 30 or PUENTE_Y[0] - 4 < y < PUENTE_Y[1] + 4:
            continue
        for x in (X_PARQUE + 7, X_PARQUE + 25, X_PARQUE + 34):
            if rng.random() < 0.75:
                arbol(t, x + rng.uniform(-2, 2), y + rng.uniform(-4, 4), ALTO_VEREDA, rng, alto=rng.uniform(1.0, 1.35))
    t.objeto(col, metros)
    m = Pieza("Mobiliario_Parque")
    for y in range(-10, int(PUENTE_Y[0]) - 5, 24):
        if yc - 30 < y < yc + 30:
            continue
        banco_plaza(m, X_PARQUE + 18.5, y, ALTO_VEREDA + 0.04, -math.pi / 2)
        farol(m, X_PARQUE + 13.2, y + 12, ALTO_VEREDA + 0.04, 0.0, alto=4.5)
    m.objeto(col, metros)


def escalera(p, y0, y1):
    """Escalera de la barranca, de lo alto (x 424) al paseo bajo (x 444), con muros a los costados."""
    salto = (ALTO_VEREDA + 0.02) - Z_PASEO
    n = int(math.ceil(salto / 0.17))
    huella = (X_PASEO - X_BARRANCA) / n
    alto = salto / n
    I = Matrix.Identity(4)
    x_ini = X_BARRANCA + 6.0 if y1 - y0 > 10 else X_BARRANCA
    if x_ini > X_BARRANCA:   # la escalinata grande arranca en la explanada (0,32 m)
        salto = 0.32 - Z_PASEO
        n = int(math.ceil(salto / 0.17))
        huella = (X_PASEO - x_ini) / n
        alto = salto / n
    z_top = Z_PASEO + salto
    for k in range(n):
        x = x_ini + huella * k
        z = z_top - alto * (k + 1)
        p.caja(I, (x + huella / 2, (y0 + y1) / 2, (z + Z_PASEO - 1.0) / 2 + alto / 2),
               (huella, y1 - y0, z - Z_PASEO + 1.0 + alto), "Ciudad_Hormigon")
    for y in (y0 - 0.3, y1 + 0.3):
        arriba = [(x_ini, y - 0.3, z_top + 0.9), (X_PASEO, y - 0.3, Z_PASEO + 0.9),
                  (X_PASEO, y + 0.3, Z_PASEO + 0.9), (x_ini, y + 0.3, z_top + 0.9)]
        abajo = [(x, yy, Z_PASEO - 1.0) for x, yy, _ in arriba]
        solido(p, arriba, abajo, "Ciudad_Hormigon", "Ciudad_Hormigon")


def puente(col, metros):
    """El Puente: rampa desde la avenida, tablero con veredas y barandas, pilas, pilones y tensores.
    Barandas, tensores y faroles van en otra pieza (Detalle_Puente): la cámara los atraviesa, el personaje no."""
    p = Pieza("Puente")
    d = Pieza("Detalle_Puente")
    ya, yb = PUENTE_Y
    I = Matrix.Identity(4)
    xs = [X_AVENIDA, 400.0] + [400.0 + 10 * k for k in range(1, 15)] + [x for x in range(560, int(PUENTE_FIN) + 1, 30)]
    for x0, x1 in zip(xs, xs[1:]):
        z0, z1 = z_puente(x0), z_puente(x1)
        fondo0 = -9.0 if x0 < X_PASEO else z0 - 1.6
        fondo1 = -9.0 if x1 <= X_PASEO else z1 - 1.6
        arriba = [(x0, ya + 2, z0), (x1, ya + 2, z1), (x1, yb - 2, z1), (x0, yb - 2, z0)]
        abajo = [(x0, ya + 2, fondo0), (x1, ya + 2, fondo1), (x1, yb - 2, fondo1), (x0, yb - 2, fondo0)]
        solido(p, arriba, abajo, "Ciudad_Asfalto", "Ciudad_Hormigon", "Ciudad_Hormigon")
        for v0, v1 in ((ya, ya + 2), (yb - 2, yb)):
            arriba = [(x0, v0, z0 + 0.2), (x1, v0, z1 + 0.2), (x1, v1, z1 + 0.2), (x0, v1, z0 + 0.2)]
            abajo = [(x0, v0, fondo0), (x1, v0, fondo1), (x1, v1, fondo1), (x0, v1, fondo0)]
            solido(p, arriba, abajo, "Ciudad_Hormigon", "Ciudad_Hormigon", "Ciudad_Hormigon")
        if x0 >= X_PARQUE:
            for yy in (ya + 0.1, yb - 0.1):
                baranda(d, x0, yy, x1, yy, z0 + 0.2, z1 + 0.2, alto=1.1, paso=2.5)
            for yy in (ya + 2.25, yb - 2.25):   # defensas entre calzada y vereda
                arriba = [(x0, yy - 0.25, z0 + 0.8), (x1, yy - 0.25, z1 + 0.8), (x1, yy + 0.25, z1 + 0.8), (x0, yy + 0.25, z0 + 0.8)]
                abajo = [(px, py, pz - 0.8) for px, py, pz in arriba]
                solido(p, arriba, abajo, "Ciudad_Hormigon", "Ciudad_Hormigon")
        # líneas de carril
        if x1 - x0 >= 9:
            ym = (ya + yb) / 2
            barra(p, (x0 + 2, ym, z_puente(x0 + 2) + 0.01), (x1 - 2, ym, z_puente(x1 - 2) + 0.01), 0.06,
                  "Ciudad_Pintura_Amarilla", segs=3)
    # pilas en el río
    for xp in range(470, int(PUENTE_FIN), 40):
        if any(abs(xp - c) < 15 for c in PILONES):
            continue
        z = z_puente(xp)
        p.caja(I, (xp, (ya + yb) / 2, (Z_AGUA - 2 + z - 1.6) / 2), (2.4, 12.0, z - 1.6 - Z_AGUA + 2), "Ciudad_Hormigon")
    # pilones en H y tensores en abanico
    for xp in PILONES:
        z = z_puente(xp)
        for yy in (ya - 2.0, yb + 2.0):
            p.cilindro(I, (xp, yy, Z_AGUA - 2), 2.2, 70.0, "Ciudad_Hormigon", segs=4, radio_arriba=1.3)
        p.caja(I, (xp, (ya + yb) / 2, z - 2.2), (3.0, yb - ya + 6, 1.6), "Ciudad_Hormigon")
        p.caja(I, (xp, (ya + yb) / 2, 56.0), (2.4, yb - ya + 6, 2.4), "Ciudad_Hormigon")
        for lado in (-1, 1):
            for k in range(1, 9):
                xd = xp + lado * 16 * k
                if not (X_PASEO < xd < PUENTE_FIN):
                    continue
                for yy, ytope in ((ya + 0.4, ya - 2.0), (yb - 0.4, yb + 2.0)):
                    barra(d, (xp, ytope, 50.0 - k * 1.6), (xd, yy, z_puente(xd) + 1.4), 0.06, "Ciudad_Pintura_Blanca")
    # el Paso: pórtico con carteles y línea pintada sobre la calzada
    zp = z_puente(PASO_X)
    for yy in (ya - 0.6, yb + 0.6):
        p.caja(I, (PASO_X, yy, zp + 4.0), (0.5, 0.5, 8.0), "Ciudad_Metal")
    p.caja(I, (PASO_X, (ya + yb) / 2, zp + 7.6), (0.4, yb - ya + 1.6, 0.6), "Ciudad_Metal")
    p.caja(I, (PASO_X + 0.06, (ya + yb) / 2, zp + 6.2), (0.1, 12.0, 2.25), "Cartel_Limite_Entrada")
    p.caja(I, (PASO_X - 0.06, (ya + yb) / 2, zp + 6.2), (0.1, 12.0, 2.25), "Cartel_Limite_Salida")
    for k in range(7):
        p.caja(I, (PASO_X, ya + 2.6 + k * 2.0, zp + 0.012), (0.45, 1.2, 0.02), "Ciudad_Pintura_Blanca")
    # faroles sobre el tablero
    for k, xl in enumerate(range(380, int(PUENTE_FIN), 26)):
        yy, hacia = (ya + 0.6, math.pi / 2) if k % 2 == 0 else (yb - 0.6, -math.pi / 2)
        farol(d, xl, yy, z_puente(xl) + 0.2, hacia, alto=9.0)
    p.objeto(col, metros)
    d.objeto(col, metros)


def manzanas(col, metros, rng):
    obs = []
    marcas = []
    # Comercios a robar (H2.3), banco y comisaría: (columna, fila) -> especiales por lado
    def tienda(tipo, cartel, ancho=8.0, pisos=1, alto=4.8, **extra):
        e = {"tipo": tipo, "muro": rng.choice(MUROS), "pisos": pisos, "balcones": pisos > 1, "vidriera": True,
             "cartel": cartel, "ancho": ancho}
        e.update(extra)
        return e, alto
    plan = {
        (0, 3): ("casas", {0: (*tienda("comisaria", "Cartel_Comisaria", ancho=28.0, alto=9.0,
                                       muro="Ciudad_Revoque_Blanco"), "Comisaria")}),
        (1, 3): ("playa", {}),
        (2, 3): ("deposito", {}),
        (3, 3): ("silos", {}),
        (0, 2): ("casas", {}),
        (1, 2): ("centro", {0: (*tienda("banco", "Cartel_Banco", ancho=40.0, alto=16.0,
                                         muro="Ciudad_Revoque_Gris"), "Banco")}),
        (2, 2): ("centro", {0: (*tienda("comercio", "Cartel_Farmacia", ancho=9.0, pisos=3, alto=12.4), "Comercio_3_Farmacia")}),
        (3, 2): ("centro", {}),
        (0, 1): ("casas", {2: (*tienda("comercio", "Cartel_Almacen", ancho=10.0, pisos=2, alto=8.4), "Comercio_2_Almacen")}),
        (1, 1): ("centro", {2: (*tienda("comercio", "Cartel_Electro", ancho=12.0, pisos=2, alto=8.8), "Comercio_4_Electro")}),
        (2, 1): ("centro", {2: (*tienda("local", "Cartel_Kiosco", ancho=7.2 + PASILLO, alto=5.2, reparto=7.2 + PASILLO_ORIGINAL,
                                         muro="Ciudad_Revoque_Crema"), "Comercio_1_Kiosco")}),
        (3, 1): ("centro", {1: (*tienda("comercio", "Cartel_Bar", ancho=11.0, pisos=2, alto=8.6), "Comercio_6_Bar")}),
        (0, 0): ("casas", {}),
        (1, 0): ("plaza", {}),
        (2, 0): ("centro", {}),
        (3, 0): ("centro", {}),
    }
    for (i, j), (zona, especiales) in plan.items():
        x0, y0 = COLUMNAS[i], FILAS[j]
        nombre = f"Manzana_{i}_{j}"
        p = Pieza(nombre)
        if zona == "playa":
            playa(p, x0, y0, rng)
            marcas.append(("Playa", (x0 + 37.5, y0 - 1.6, ALTO_VEREDA)))
        elif zona == "silos":
            silos(p, x0, y0)
        elif zona == "plaza":
            plaza(p, x0, y0, rng)
        else:
            z = "casas" if zona == "casas" else ("deposito" if zona == "deposito" else "centro")
            esquina_grande = (1, 24.0) if (i, j) == (3, 2) else None
            m = Manzana(nombre, x0, y0, z, rng, especiales=especiales, esquina_grande=esquina_grande)
            m.construir(p)
            marcas += m.marcas
            if esquina_grande:
                marcas.append(estacion(p, x0 + LADO - 24.0, y0 + LADO - 24.0))
        obs.append(p.objeto(col, metros))
    # bordes: solo los lotes que miran al barrio (el resto queda tapado)
    bordes = []
    for i, x in enumerate(COLUMNAS):
        bordes.append(Manzana(f"Borde_Sur_{i}", x, -LADO, "centro", rng, lados=(2,)))
        bordes.append(Manzana(f"Borde_Norte_{i}", x, Y_NORTE, "deposito", rng, lados=(0,)))
    for j, y in enumerate(FILAS):
        bordes.append(Manzana(f"Borde_Oeste_{j}", -LADO, y, "casas", rng, lados=(1,)))
    bordes.append(Manzana("Borde_SO", -LADO, -LADO, "casas", rng, lados=(), esquinas_hechas=[1]))
    bordes.append(Manzana("Borde_NO", -LADO, Y_NORTE, "casas", rng, lados=(), esquinas_hechas=[0]))
    for m in bordes:
        p = Pieza(m.nombre)
        m.construir(p)
        obs.append(p.objeto(col, metros))
    return obs, marcas


def playa(p, x0, y0, rng):
    """Playa de estacionamiento a cielo abierto, con tapial, casilla y cartel (alquiler de autos en H4)."""
    I = Matrix.Identity(4)
    p.prisma(rect(x0, y0, x0 + LADO, y0 + LADO), -0.1, ALTO_VEREDA + 0.01, "Ciudad_Asfalto", "Ciudad_Cordon")
    for fila in range(4):
        yb = y0 + 8 + fila * 17
        for k in range(24):
            xb = x0 + 4 + k * 2.8
            p.caja(I, (xb, yb + 2.5, ALTO_VEREDA + 0.015), (0.12, 5.0, 0.01), "Ciudad_Pintura_Blanca")
    entrada = (x0 + 30, x0 + 45)
    for (a, b) in ((x0, entrada[0]), (entrada[1], x0 + LADO)):
        p.prisma(rect(a, y0, b, y0 + 0.3), ALTO_VEREDA, 2.4, "Ciudad_Revoque_Blanco", "Ciudad_Revoque_Blanco")
    p.prisma(rect(x0 + LADO - 0.3, y0, x0 + LADO, y0 + LADO), ALTO_VEREDA, 2.4, "Ciudad_Revoque_Blanco", "Ciudad_Revoque_Blanco")
    p.prisma(rect(x0, y0 + LADO - 0.3, x0 + LADO, y0 + LADO), ALTO_VEREDA, 2.4, "Ciudad_Revoque_Blanco", "Ciudad_Revoque_Blanco")
    p.prisma(rect(x0, y0, x0 + 0.3, y0 + LADO), ALTO_VEREDA, 2.4, "Ciudad_Revoque_Blanco", "Ciudad_Revoque_Blanco")
    p.prisma(rect(entrada[1] + 1, y0 + 1, entrada[1] + 4, y0 + 4), ALTO_VEREDA, 2.7, "Ciudad_Techo", "Ciudad_Revoque_Celeste")
    p.caja(I, (entrada[1] + 2.5, y0 + 0.9, 1.6), (1.2, 0.04, 0.9), "Ciudad_Vidrio")
    p.caja(I, ((entrada[0] + entrada[1]) / 2, y0 - 0.2, 3.6), (8.0, 0.12, 2.0), "Cartel_Playa")
    for xb in (entrada[0] - 0.3, entrada[1] + 0.3):
        p.cilindro(I, (xb, y0, ALTO_VEREDA), 0.12, 4.6, "Ciudad_Metal", segs=8)


def silos(p, x0, y0):
    """Silos junto al río (punto alto): tres cilindros, la torre de la noria y un tapial."""
    I = Matrix.Identity(4)
    p.prisma(rect(x0, y0, x0 + LADO, y0 + LADO), -0.1, 0.35, "Ciudad_Hormigon", "Ciudad_Cordon")
    for k in range(3):
        cx = x0 + 18 + k * 20
        p.cilindro(I, (cx, y0 + 46, 0.35), 9.0, 34.0, "Ciudad_Hormigon", segs=20)
        p.cilindro(I, (cx, y0 + 46, 34.35), 9.0, 3.0, "Ciudad_Techo", segs=20, radio_arriba=1.5)
        p.cilindro(I, (cx, y0 + 46, 0.35), 9.3, 1.2, "Ciudad_Hormigon", segs=20)
        if k < 2:   # entre silo y silo queda una rendija de 1,4 m: la cierra un tramo de muro
            p.caja(I, (cx + 10, y0 + 46, 0.35 + 3.0), (3.0, 8.0, 6.0), "Ciudad_Hormigon")
    p.prisma(rect(x0 + 32, y0 + 14, x0 + 44, y0 + 26), 0.35, 44.0, "Ciudad_Techo", "Ciudad_Hormigon")
    for k in range(6):
        z = 6 + k * 6.5
        p.caja(I, (x0 + 38, y0 + 13.95, z), (12.0, 0.1, 1.2), "Ciudad_Vidrio")
    p.caja(I, (x0 + 38, y0 + 36, 38.0), (2.0, 20.0, 2.0), "Ciudad_Chapa")   # cinta hacia los silos
    for a, b in ((x0, x0 + 30), (x0 + 46, x0 + LADO)):
        p.prisma(rect(a, y0, b, y0 + 0.3), 0.35, 2.6, "Ciudad_Revoque_Gris", "Ciudad_Revoque_Gris")
    p.prisma(rect(x0, y0, x0 + 0.3, y0 + LADO), 0.35, 2.6, "Ciudad_Revoque_Gris", "Ciudad_Revoque_Gris")
    p.prisma(rect(x0 + LADO - 0.3, y0, x0 + LADO, y0 + LADO), 0.35, 2.6, "Ciudad_Revoque_Gris", "Ciudad_Revoque_Gris")


def plaza(p, x0, y0, rng):
    """Plaza de manzana entera: césped, senderos en diagonal, glorieta central, bancos y árboles."""
    I = Matrix.Identity(4)
    xc, yc = x0 + LADO / 2, y0 + LADO / 2
    p.prisma(rect(x0 + 1, y0 + 1, x0 + LADO - 1, y0 + LADO - 1), -0.1, ALTO_VEREDA + 0.03, "Ciudad_Pasto", "Ciudad_Cordon")
    diag = math.hypot(LADO, LADO) - 3
    for ang in (math.pi / 4, -math.pi / 4):
        p.caja(I, (xc, yc, ALTO_VEREDA + 0.02), (diag, 3.0, 0.06), "Ciudad_Baldosa", rot_z=ang)
    for ang in (0, math.pi / 2):
        p.caja(I, (xc, yc, ALTO_VEREDA + 0.02), (LADO - 2, 3.0, 0.06), "Ciudad_Baldosa", rot_z=ang)
    p.cilindro(I, (xc, yc, ALTO_VEREDA), 9.0, 0.08, "Ciudad_Baldosa", segs=24)
    p.cilindro(I, (xc, yc, ALTO_VEREDA), 1.6, 1.2, "Ciudad_Piedra", segs=8)
    p.bola(Matrix.Translation((xc, yc, ALTO_VEREDA + 2.4)), (0, 0, 0), 1.0, "Ciudad_Metal", sub=2)
    for k in range(8):
        a = k * math.pi / 4 + math.pi / 8
        banco_plaza(p, xc + math.cos(a) * 7.5, yc + math.sin(a) * 7.5, ALTO_VEREDA + 0.08, a + math.pi / 2)
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        farol(p, xc + math.cos(a) * 9.5, yc + math.sin(a) * 9.5, ALTO_VEREDA, a + math.pi, alto=4.5)
    for gx in (0.18, 0.4, 0.6, 0.82):
        for gy in (0.18, 0.4, 0.6, 0.82):
            if 0.3 < gx < 0.7 and 0.3 < gy < 0.7:
                continue
            arbol(p, x0 + LADO * gx + rng.uniform(-2, 2), y0 + LADO * gy + rng.uniform(-2, 2), ALTO_VEREDA, rng,
                  alto=rng.uniform(1.1, 1.4))


def estacion(p, x0, y0):
    """Estación de servicio en la esquina noreste de una manzana (24 x 24 m): playón, techo, surtidores y minimercado."""
    I = Matrix.Identity(4)
    p.prisma(rect(x0, y0, x0 + 24, y0 + 24), -0.1, ALTO_VEREDA + 0.02, "Ciudad_Hormigon", "Ciudad_Cordon")
    for cx in (x0 + 6, x0 + 18):
        for cy in (y0 + 8, y0 + 18):
            p.cilindro(I, (cx, cy, ALTO_VEREDA), 0.3, 5.2, "Ciudad_Pintura_Blanca", segs=10)
    p.caja(I, (x0 + 12, y0 + 13, 5.6), (18.0, 16.0, 0.6), "Ciudad_Pintura_Blanca")
    p.caja(I, (x0 + 12, y0 + 21.05, 5.6), (18.0, 0.1, 0.62), "Cartel_Estacion")
    p.caja(I, (x0 + 21.05, y0 + 13, 5.6), (0.1, 16.0, 0.62), "Cartel_Estacion")
    for cy in (y0 + 10, y0 + 16):
        p.caja(I, (x0 + 12, cy, ALTO_VEREDA + 0.1), (8.0, 1.2, 0.2), "Ciudad_Hormigon")
        for cx in (x0 + 10, x0 + 14):
            p.caja(I, (cx, cy, ALTO_VEREDA + 1.0), (0.7, 0.5, 1.7), "Ciudad_Luz_Roja")
            p.caja(I, (cx, cy - 0.26, ALTO_VEREDA + 1.3), (0.5, 0.02, 0.4), "Ciudad_Plastico_Negro")
    # minimercado contra el fondo del lote
    p.prisma(rect(x0, y0, x0 + 12, y0 + 4), ALTO_VEREDA, 4.2, "Ciudad_Techo", "Ciudad_Revoque_Blanco")
    p.caja(I, (x0 + 6, y0 + 4.03, 1.6), (9.0, 0.04, 2.6), "Ciudad_Vidriera")
    return ("Comercio_5_Estacion", (x0 + 6, y0 + 6.0, ALTO_VEREDA))


def faroles_y_arboles(col, metros, rng):
    a = Pieza("Arboles")
    f = Pieza("Mobiliario")
    for i, x in enumerate(COLUMNAS):
        for j, y in enumerate(FILAS):
            for (cx, cy), (dx, dy) in esquinas(x, y):
                # farol en cada esquina, con el brazo hacia la calle del lado que empieza
                px, py = cx + dx * 7 + dy * 2.4, cy + dy * 7 - dx * 2.4
                farol(f, px, py, ALTO_VEREDA, math.atan2(-dx, dy))
            if (i, j) in ((1, 0),):
                continue
            for (cx, cy), (dx, dy) in esquinas(x, y):
                if j in (1, 2) and ((j == 1 and dy == 0 and dx < 0) or (j == 2 and dy == 0 and dx > 0)):
                    continue   # la peatonal no lleva árboles
                for u in (24.0, 51.0):
                    if rng.random() < 0.8:
                        arbol(a, cx + dx * u + dy * 1.9, cy + dy * u - dx * 1.9, ALTO_VEREDA, rng)
    for y in range(-10, 392, 30):   # faroles de la avenida, del lado de la ciudad
        farol(f, X_AVENIDA + 0.6, y, ALTO_VEREDA, 0.0, alto=9.0)
    for x, y, ang in ((60, 4.6, 0.0), (240, 10.4, 0.0), (94.6, 140, math.pi / 2), (184.6, 330, math.pi / 2),
                      (130, 364.6, 0.0)):
        esquina.contenedor(f, x, y, ang)
    # vallas de "calle cortada" al sur de la avenida y del parque
    for k in range(int((X_RIO - X_AVENIDA) / 2.2)):
        x = X_AVENIDA + 1.1 + k * 2.2
        z = 0.0 if x < X_PARQUE else (ALTO_VEREDA if x < X_BARRANCA else None)
        if z is None:
            continue
        f.caja(Matrix.Identity(4), (x, -15.0, z + 0.55), (2.0, 0.08, 0.3), "Ciudad_Luz_Roja" if k % 2 else "Ciudad_Pintura_Blanca")
        f.caja(Matrix.Identity(4), (x - 0.9, -15.0, z + 0.5), (0.08, 0.5, 1.0), "Ciudad_Metal")
    a.objeto(col, metros)
    f.objeto(col, metros)


def relleno(col, metros, rng):
    """Volúmenes simples fuera del barrio (detrás de los bordes) para que el horizonte no quede vacío."""
    p = Pieza("Relleno")
    zonas = [(-400, -300, -31, 700), (-31, -300, X_AVENIDA, -31), (-31, Y_NORTE + 31, X_AVENIDA, 700)]
    for x0, y0, x1, y1 in zonas:
        y = y0
        while y < y1:
            x = x0
            alto_fila = rng.uniform(18, 30)
            while x < x1:
                ancho = rng.uniform(14, 30)
                if rng.random() < 0.85:
                    alto = rng.choice([rng.uniform(7, 14), rng.uniform(14, 40)])
                    p.prisma(rect(x, y, min(x + ancho, x1), min(y + alto_fila, y1)), 0.0, alto, "Ciudad_Techo",
                             rng.choice(MUROS))
                x += ancho + rng.choice([0, 0, 15])
            y += alto_fila + rng.choice([0, 15])
    # tapones al fondo de las calles que salen del barrio
    for x in [0.0] + [c + LADO for c in COLUMNAS[:-1]]:
        for y0 in (-31.0, Y_NORTE + 16.0):
            p.prisma(rect(x, y0, x + CALLE, y0 + 15.0), 0.0, rng.uniform(9, 16), "Ciudad_Techo", rng.choice(MUROS))
    for y in [0.0] + [f + LADO for f in FILAS]:
        p.prisma(rect(-31.0, y, -16.0, y + CALLE), 0.0, rng.uniform(9, 16), "Ciudad_Techo", rng.choice(MUROS))
    # la otra orilla (campo bajo del Cordón)
    p.prisma(rect(PUENTE_FIN, -900, 2400, 1600), Z_AGUA - 3, Z_AGUA + 1.2, "Ciudad_Pasto", "Ciudad_Tierra")
    for k in range(40):
        arbol(p, rng.uniform(PUENTE_FIN + 30, 1900), rng.uniform(-600, 1300), Z_AGUA + 1.2, rng, alto=rng.uniform(1.2, 2.0))
    p.objeto(col, metros)


def invisibles(col):
    """Paredes que no se ven: cierran lo jugable (bordes, río, fin del puente)."""
    obs = []
    ya, yb = PUENTE_Y
    paredes = [
        ("Oeste", (-16.0, -16.0, -12.0), (-15.0, Y_NORTE + 16.0, 20.0)),
        ("Sur", (-16.0, -17.0, -12.0), (X_RIO + 1.0, -16.0, 20.0)),
        ("Norte", (-16.0, Y_NORTE + 16.0, -12.0), (X_AVENIDA, Y_NORTE + 17.0, 20.0)),
        ("Norte_Avenida", (X_AVENIDA - 1.0, Y_NORTE + 16.0, -12.0), (X_AVENIDA, yb + 1.0, 20.0)),
        ("Norte_Parque", (X_AVENIDA, yb + 0.5, -12.0), (X_RIO + 1.0, yb + 1.5, 20.0)),
        ("Rio", (X_RIO + 0.4, -16.0, -12.0), (X_RIO + 1.4, ya, 6.0)),
        ("Parque_Puente", (X_PARQUE, ya - 1.5, -12.0), (X_RIO + 1.4, ya - 0.5, 4.0)),
        ("Puente_Sur", (X_PASEO, ya - 0.5, 2.0), (TOPE_X + 1, ya, 30.0)),
        ("Puente_Norte", (X_PASEO, yb, 2.0), (TOPE_X + 1, yb + 0.5, 30.0)),
        ("Fin_Puente", (TOPE_X, ya - 1, 0.0), (TOPE_X + 1, yb + 1, 30.0)),
    ]
    # troncos de los árboles: la pieza "Arboles" no choca (las copas no frenan), pero el tronco sí
    t = Pieza("Invisible_Troncos")
    for x, y, z, radio, alto in TRONCOS:
        t.cilindro(Matrix.Translation((x, y, z)), (0, 0, 0), radio + 0.02, alto, "Invisible", segs=6)
    obs.append(t.objeto(col, {}))
    for nombre, a, b in paredes:
        p = Pieza("Invisible_" + nombre)
        centro = tuple((u + v) / 2 for u, v in zip(a, b))
        medidas = tuple(abs(v - u) for u, v in zip(a, b))
        p.caja(Matrix.Identity(4), centro, medidas, "Invisible")
        obs.append(p.objeto(col, {}))
    return obs


def marcas_fijas():
    """Puntos que usa el juego (los lee la escena de Unity por nombre)."""
    ya, yb = PUENTE_Y
    zm = z_puente(ENTRADA_X) + 0.2
    zp = z_puente(PASO_X) + 0.2
    yc = (PEATONAL[0] + PEATONAL[1]) / 2
    return [
        ("Entrada", (ENTRADA_X, (ya + yb) / 2, zm)),
        ("Paso_A", (PASO_X, ya - 1.0, zp)),
        ("Paso_B", (PASO_X, yb + 1.0, zp)),
        ("Paso_Afuera", (PASO_X + 100.0, (ya + yb) / 2, zp)),
        ("Reducidor_1", (COLUMNAS[1] + LADO + 3.5, FILAS[0] + LADO + 3.0, 0.0)),
        ("Reducidor_2", (4.0, FILAS[2] + LADO + 7.5, 0.0)),
        ("Reducidor_3", (X_PASEO + 7.0, 40.0, Z_PASEO)),
        ("Monumento", (X_PARQUE + 8.0, yc, 0.32)),
        ("Patrulla_1", (CALLE / 2, CALLE / 2, 0.0)),
        ("Patrulla_2", (CALLE / 2, Y_NORTE - CALLE / 2, 0.0)),
        ("Patrulla_3", (X_AVENIDA + 7.0, Y_NORTE - CALLE / 2, 0.0)),
        ("Patrulla_4", (X_AVENIDA + 7.0, CALLE / 2, 0.0)),
    ]
