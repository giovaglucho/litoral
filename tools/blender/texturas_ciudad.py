# Biblioteca de texturas de ciudad que se repiten sin costura (todas procedurales, horneadas con Cycles).
# Cada textura cubre TAMANO metros y sale en Color, Normal y Mascara (A = lisura, para URP).
# El ruido es periódico: se muestrea sobre un toro en 4D, así el borde derecho empalma con el izquierdo.
import math
import os

import bpy
import numpy as np

import horneado

TAU = 2 * math.pi


class Arbol:
    """Ayudante para armar árboles de nodos con poco código."""

    def __init__(self, mat):
        self.nt = mat.node_tree
        self.nt.nodes.clear()
        self.salida = self.n("ShaderNodeOutputMaterial")
        self.bsdf = self.n("ShaderNodeBsdfPrincipled")
        self.l(self.bsdf.outputs[0], self.salida.inputs["Surface"])
        tc = self.n("ShaderNodeTexCoord")
        sep = self.n("ShaderNodeSeparateXYZ")
        self.l(tc.outputs["UV"], sep.inputs[0])
        self.u, self.v = sep.outputs["X"], sep.outputs["Y"]
        # Coordenadas del toro: (cos u, sin u, cos v) y W = sin v
        cu, su = self.m("COSINE", self.m("MULTIPLY", self.u, TAU)), self.m("SINE", self.m("MULTIPLY", self.u, TAU))
        cv, sv = self.m("COSINE", self.m("MULTIPLY", self.v, TAU)), self.m("SINE", self.m("MULTIPLY", self.v, TAU))
        comb = self.n("ShaderNodeCombineXYZ")
        for i, s in enumerate((cu, su, cv)):
            self.l(s, comb.inputs[i])
        self.toro, self.w = comb.outputs[0], sv

    def n(self, tipo, **props):
        nodo = self.nt.nodes.new(tipo)
        for k, val in props.items():
            setattr(nodo, k, val)
        return nodo

    def l(self, a, b):
        self.nt.links.new(a, b)

    def m(self, op, a, b=None, clamp=False):
        nodo = self.n("ShaderNodeMath", operation=op, use_clamp=clamp)
        for i, val in enumerate((a, b)):
            if val is None:
                continue
            if isinstance(val, (int, float)):
                nodo.inputs[i].default_value = val
            else:
                self.l(val, nodo.inputs[i])
        return nodo.outputs[0]

    def ruido(self, frecuencia, detalle=6.0, rugosidad=0.55, semilla=0.0):
        """Ruido periódico. `frecuencia` ~ cantidad de manchas por textura."""
        esc = self.n("ShaderNodeVectorMath", operation="SCALE")
        esc.inputs["Scale"].default_value = frecuencia / TAU
        self.l(self.toro, esc.inputs[0])
        if semilla:
            mas = self.n("ShaderNodeVectorMath", operation="ADD")
            mas.inputs[1].default_value = (semilla, semilla * 2.1, semilla * 0.7)
            self.l(esc.outputs[0], mas.inputs[0])
            vec = mas.outputs[0]
        else:
            vec = esc.outputs[0]
        r = self.n("ShaderNodeTexNoise", noise_dimensions="4D")
        r.inputs["Scale"].default_value = 1.0
        r.inputs["Detail"].default_value = detalle
        r.inputs["Roughness"].default_value = rugosidad
        self.l(vec, r.inputs["Vector"])
        self.l(self.m("MULTIPLY", self.w, frecuencia / TAU), r.inputs["W"])
        return r.outputs["Fac"]

    def rampa(self, fac, a, b, ca=(0, 0, 0), cb=(1, 1, 1)):
        r = self.n("ShaderNodeValToRGB")
        e = r.color_ramp.elements
        e[0].position, e[0].color = a, (*ca, 1)
        e[1].position, e[1].color = b, (*cb, 1)
        self.l(fac, r.inputs["Fac"])
        return r.outputs["Color"]

    def mezcla(self, fac, a, b):
        mx = self.n("ShaderNodeMix", data_type="RGBA")
        self.l(fac, mx.inputs["Factor"])
        for ent, val in ((mx.inputs[6], a), (mx.inputs[7], b)):
            if isinstance(val, tuple):
                ent.default_value = (*val, 1)
            else:
                self.l(val, ent)
        return mx.outputs[2]

    def valor(self, fac, a, b):
        mx = self.n("ShaderNodeMix", data_type="FLOAT")
        self.l(fac, mx.inputs["Factor"])
        for ent, val in ((mx.inputs[2], a), (mx.inputs[3], b)):
            if isinstance(val, (int, float)):
                ent.default_value = val
            else:
                self.l(val, ent)
        return mx.outputs[0]

    def juntas(self, coord, cantidad, ancho):
        """1 en las juntas de una grilla de `cantidad` piezas, 0 adentro (periódico)."""
        f = self.m("FRACT", self.m("MULTIPLY", coord, cantidad))
        borde = self.m("MINIMUM", f, self.m("SUBTRACT", 1.0, f))
        return self.m("LESS_THAN", borde, ancho * cantidad)

    def terminar(self, color, rugosidad, altura, fuerza=0.4):
        self.l(color, self.bsdf.inputs["Base Color"])
        if isinstance(rugosidad, (int, float)):
            self.bsdf.inputs["Roughness"].default_value = rugosidad
        else:
            self.l(rugosidad, self.bsdf.inputs["Roughness"])
        bump = self.n("ShaderNodeBump")
        bump.inputs["Strength"].default_value = fuerza
        bump.inputs["Distance"].default_value = 0.01
        self.l(altura, bump.inputs["Height"])
        self.l(bump.outputs["Normal"], self.bsdf.inputs["Normal"])


# ---------------------------------------------------------------- recetas (tamaño en metros, función)

def asfalto(a):
    grano = a.ruido(260, 2, 0.8)
    manchas = a.ruido(6, 4)
    parches = a.rampa(a.ruido(3, 2, semilla=4), 0.58, 0.6)
    grietas = a.n("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE", voronoi_dimensions="4D")
    esc = a.n("ShaderNodeVectorMath", operation="SCALE")
    esc.inputs["Scale"].default_value = 5 / TAU
    a.l(a.toro, esc.inputs[0])
    a.l(esc.outputs[0], grietas.inputs["Vector"])
    a.l(a.m("MULTIPLY", a.w, 5 / TAU), grietas.inputs["W"])
    grieta = a.m("LESS_THAN", grietas.outputs["Distance"], 0.006)
    grieta = a.m("MULTIPLY", grieta, a.rampa(a.ruido(3, 2, semilla=9), 0.6, 0.64))
    col = a.mezcla(grano, (0.055, 0.054, 0.052), (0.12, 0.118, 0.11))
    col = a.mezcla(a.m("MULTIPLY", manchas, 0.25), col, (0.03, 0.03, 0.03))
    col = a.mezcla(parches, col, (0.035, 0.035, 0.036))
    col = a.mezcla(grieta, col, (0.015, 0.015, 0.015))
    alt = a.m("SUBTRACT", a.m("MULTIPLY", grano, 0.6), a.m("MULTIPLY", grieta, 0.8))
    a.terminar(col, a.valor(parches, 0.9, 0.75), alt, 0.5)


def baldosa(a):
    """Vereda de baldosas grises de 40 cm con panes (8x8 relieves)."""
    ju = a.m("MAXIMUM", a.juntas(a.u, 3, 0.004), a.juntas(a.v, 3, 0.004))
    pu = a.m("SINE", a.m("MULTIPLY", a.u, 24 * TAU))
    pv = a.m("SINE", a.m("MULTIPLY", a.v, 24 * TAU))
    panes = a.m("MULTIPLY", a.m("ADD", pu, 1), a.m("ADD", pv, 1))
    sucio = a.ruido(5, 6)
    tono = a.ruido(14, 3, semilla=3)
    rotas = a.rampa(a.ruido(3, 2, semilla=7), 0.62, 0.64)
    col = a.mezcla(tono, (0.42, 0.41, 0.38), (0.52, 0.5, 0.46))
    col = a.mezcla(a.m("MULTIPLY", sucio, 0.7), col, (0.25, 0.23, 0.2))
    col = a.mezcla(rotas, col, (0.3, 0.29, 0.27))
    col = a.mezcla(ju, col, (0.12, 0.11, 0.1))
    alt = a.m("SUBTRACT", a.m("MULTIPLY", panes, 0.08), a.m("MULTIPLY", ju, 0.6))
    a.terminar(col, 0.85, alt, 0.6)


def revoque(a):
    """Revoque claro (se tiñe en Unity) con manchas de humedad y suciedad."""
    grano = a.ruido(120, 8, 0.7)
    humedad = a.rampa(a.ruido(4, 5, semilla=2), 0.45, 0.75)
    caido = a.rampa(a.ruido(5, 6, semilla=6), 0.68, 0.7)
    col = a.mezcla(grano, (0.62, 0.6, 0.56), (0.72, 0.7, 0.66))
    col = a.mezcla(a.m("MULTIPLY", humedad, 0.55), col, (0.36, 0.35, 0.32))
    col = a.mezcla(caido, col, (0.45, 0.25, 0.18))
    alt = a.m("ADD", a.m("MULTIPLY", grano, 0.3), a.m("MULTIPLY", caido, -0.6))
    a.terminar(col, 0.92, alt, 0.5)


def ladrillo(a):
    """Ladrillo común visto: 4 ladrillos por fila y 16 hiladas por textura (periódico)."""
    fila = a.m("FLOOR", a.m("MULTIPLY", a.v, 16))
    desp = a.m("MULTIPLY", a.m("MODULO", fila, 2), 0.5)
    uu = a.m("ADD", a.m("MULTIPLY", a.u, 4), desp)
    ju = a.m("MAXIMUM", a.juntas(a.m("DIVIDE", uu, 4), 4, 0.0035), a.juntas(a.v, 16, 0.0028))
    tono = a.n("ShaderNodeTexWhiteNoise", noise_dimensions="2D")
    comb = a.n("ShaderNodeCombineXYZ")
    a.l(a.m("MODULO", a.m("FLOOR", uu), 4), comb.inputs[0])
    a.l(fila, comb.inputs[1])
    a.l(comb.outputs[0], tono.inputs["Vector"])
    grano = a.ruido(150, 6, 0.8)
    col = a.mezcla(tono.outputs["Value"], (0.32, 0.12, 0.06), (0.48, 0.2, 0.1))
    col = a.mezcla(a.m("MULTIPLY", grano, 0.4), col, (0.22, 0.09, 0.05))
    col = a.mezcla(a.m("MULTIPLY", a.ruido(4, 4), 0.5), col, (0.2, 0.17, 0.14))
    col = a.mezcla(ju, col, (0.4, 0.38, 0.34))
    alt = a.m("SUBTRACT", a.m("MULTIPLY", grano, 0.2), ju)
    a.terminar(col, 0.9, alt, 0.8)


def hormigon(a):
    grano = a.ruido(180, 6, 0.7)
    manchas = a.ruido(4, 5, semilla=5)
    col = a.mezcla(grano, (0.36, 0.35, 0.33), (0.46, 0.45, 0.42))
    col = a.mezcla(a.m("MULTIPLY", manchas, 0.6), col, (0.2, 0.19, 0.17))
    a.terminar(col, 0.88, a.m("MULTIPLY", grano, 0.5), 0.4)


def madera_pintada(a):
    """Tablas verticales pintadas (se tiñen en Unity) con pintura saltada."""
    ju = a.juntas(a.u, 8, 0.003)
    veta = a.ruido(40, 3)
    salto = a.rampa(a.ruido(6, 8, semilla=8), 0.71, 0.72)
    col = a.mezcla(a.m("MULTIPLY", veta, 0.3), (0.7, 0.7, 0.68), (0.55, 0.55, 0.53))
    col = a.mezcla(salto, col, (0.25, 0.17, 0.1))
    col = a.mezcla(ju, col, (0.08, 0.07, 0.06))
    alt = a.m("SUBTRACT", a.m("MULTIPLY", salto, -0.3), ju)
    a.terminar(col, a.valor(salto, 0.55, 0.85), alt, 0.6)


def chapa_persiana(a):
    """Persiana metálica de enrollar: listones horizontales de 7 cm aprox. (14 por textura)."""
    onda = a.m("SINE", a.m("MULTIPLY", a.v, 14 * TAU))
    oxido = a.rampa(a.m("MULTIPLY", a.ruido(6, 8), a.m("ADD", onda, 1.2)), 0.85, 1.05)
    col = a.mezcla(a.ruido(30, 4), (0.42, 0.43, 0.43), (0.5, 0.5, 0.5))
    col = a.mezcla(oxido, col, (0.22, 0.1, 0.05))
    a.terminar(col, a.valor(oxido, 0.5, 0.9), a.m("MULTIPLY", onda, 0.5), 0.9)


def corteza_platano(a):
    """Corteza manchada en placas (verde, ocre y crema)."""
    v = a.n("ShaderNodeTexVoronoi", voronoi_dimensions="4D", feature="F1")
    esc = a.n("ShaderNodeVectorMath", operation="SCALE")
    esc.inputs["Scale"].default_value = 3 / TAU
    a.l(a.toro, esc.inputs[0])
    a.l(esc.outputs[0], v.inputs["Vector"])
    a.l(a.m("MULTIPLY", a.w, 3 / TAU), v.inputs["W"])
    tono = v.outputs["Color"]
    sep = a.n("ShaderNodeSeparateColor")
    a.l(tono, sep.inputs[0])
    col = a.mezcla(sep.outputs[0], (0.4, 0.38, 0.29), (0.56, 0.53, 0.42))
    col = a.mezcla(a.rampa(sep.outputs[1], 0.75, 0.8), col, (0.3, 0.32, 0.22))
    col = a.mezcla(a.m("MULTIPLY", a.ruido(8, 4), 0.5), col, (0.25, 0.24, 0.2))
    a.terminar(col, 0.8, a.m("MULTIPLY", v.outputs["Distance"], 0.3), 0.3)


def follaje(a):
    hojas = a.n("ShaderNodeTexVoronoi", voronoi_dimensions="4D", feature="F1")
    esc = a.n("ShaderNodeVectorMath", operation="SCALE")
    esc.inputs["Scale"].default_value = 40 / TAU
    a.l(a.toro, esc.inputs[0])
    a.l(esc.outputs[0], hojas.inputs["Vector"])
    a.l(a.m("MULTIPLY", a.w, 40 / TAU), hojas.inputs["W"])
    sep = a.n("ShaderNodeSeparateColor")
    a.l(hojas.outputs["Color"], sep.inputs[0])
    col = a.mezcla(sep.outputs[0], (0.06, 0.11, 0.03), (0.16, 0.22, 0.06))
    col = a.mezcla(a.m("MULTIPLY", a.ruido(5, 3), 0.6), col, (0.2, 0.2, 0.07))
    a.terminar(col, 0.75, a.m("MULTIPLY", hojas.outputs["Distance"], 1.0), 0.8)


def celosia(a):
    """Persiana de tablillas horizontales (se tiñe en Unity): 18 tablillas por textura."""
    f = a.m("FRACT", a.m("MULTIPLY", a.v, 18))
    sombra = a.m("POWER", f, 0.6)
    salto = a.rampa(a.ruido(6, 8, semilla=11), 0.7, 0.71)
    marco = a.m("MAXIMUM", a.m("LESS_THAN", a.m("FRACT", a.m("MULTIPLY", a.u, 2)), 0.03),
                a.m("GREATER_THAN", a.m("FRACT", a.m("MULTIPLY", a.u, 2)), 0.97))
    col = a.mezcla(sombra, (0.35, 0.35, 0.34), (0.75, 0.75, 0.73))
    col = a.mezcla(marco, col, (0.62, 0.62, 0.6))
    col = a.mezcla(salto, col, (0.25, 0.17, 0.1))
    alt = a.m("ADD", a.m("MULTIPLY", f, 0.8), a.m("MULTIPLY", marco, 1.0))
    a.terminar(col, a.valor(salto, 0.55, 0.85), alt, 0.9)


def pasto(a):
    """Césped de parque, algo gastado: matas, tierra que asoma y hojas secas."""
    hebras = a.ruido(220, 3, 0.9)
    matas = a.ruido(18, 4, semilla=3)
    pelado = a.rampa(a.ruido(3, 5, semilla=12), 0.6, 0.72)
    col = a.mezcla(hebras, (0.07, 0.13, 0.035), (0.16, 0.24, 0.07))
    col = a.mezcla(a.m("MULTIPLY", matas, 0.5), col, (0.2, 0.22, 0.08))
    col = a.mezcla(a.m("MULTIPLY", pelado, 0.8), col, (0.2, 0.15, 0.09))
    alt = a.m("ADD", a.m("MULTIPLY", hebras, 0.6), a.m("MULTIPLY", matas, 0.3))
    a.terminar(col, 0.95, alt, 0.5)


def ripio(a):
    """Playa de ripio del Parador (H3.2): tierra apisonada con piedritas claras y huellas más oscuras."""
    piedras = a.n("ShaderNodeTexVoronoi", voronoi_dimensions="4D", feature="F1")
    esc = a.n("ShaderNodeVectorMath", operation="SCALE")
    esc.inputs["Scale"].default_value = 55 / TAU
    a.l(a.toro, esc.inputs[0])
    a.l(esc.outputs[0], piedras.inputs["Vector"])
    a.l(a.m("MULTIPLY", a.w, 55 / TAU), piedras.inputs["W"])
    sep = a.n("ShaderNodeSeparateColor")
    a.l(piedras.outputs["Color"], sep.inputs[0])
    hay = a.rampa(sep.outputs[0], 0.35, 0.4)                           # no todas las celdas tienen piedra
    piedra = a.m("MULTIPLY", a.m("SUBTRACT", 1.0, a.rampa(piedras.outputs["Distance"], 0.18, 0.34)), hay)
    grano = a.ruido(160, 6, 0.75)
    huellas = a.rampa(a.ruido(3, 4, semilla=7), 0.55, 0.75)
    col = a.mezcla(grano, (0.15, 0.12, 0.09), (0.23, 0.19, 0.14))
    col = a.mezcla(a.m("MULTIPLY", huellas, 0.6), col, (0.1, 0.08, 0.06))
    col = a.mezcla(piedra, col, a.mezcla(sep.outputs[1], (0.3, 0.28, 0.25), (0.46, 0.43, 0.38)))
    alt = a.m("ADD", a.m("MULTIPLY", piedra, 0.8), a.m("MULTIPLY", grano, 0.25))
    a.terminar(col, a.valor(piedra, 0.95, 0.75), alt, 0.6)


def chapa_acanalada(a):
    """Chapa acanalada galvanizada (techos y cerramientos del Parador): 13 ondas por metro, verticales, con óxido."""
    onda = a.m("SINE", a.m("MULTIPLY", a.u, 13 * TAU))
    oxido = a.rampa(a.m("MULTIPLY", a.ruido(5, 8, semilla=4), a.m("ADD", a.m("MULTIPLY", onda, 0.3), 1.0)), 0.62, 0.78)
    chorreado = a.rampa(a.ruido(2, 6, semilla=9), 0.5, 0.7)
    col = a.mezcla(a.ruido(25, 4), (0.3, 0.31, 0.31), (0.4, 0.41, 0.4))
    col = a.mezcla(a.m("MULTIPLY", chorreado, 0.4), col, (0.38, 0.37, 0.34))
    col = a.mezcla(oxido, col, (0.36, 0.17, 0.07))
    a.terminar(col, a.valor(oxido, 0.45, 0.9), a.m("MULTIPLY", onda, 0.5), 1.0)


RECETAS = {
    "Ripio": (3.0, ripio),
    "ChapaAcanalada": (1.0, chapa_acanalada),
    "Pasto": (2.0, pasto),
    "Celosia": (1.0, celosia),
    # nombre: (metros que cubre la textura, receta)
    "Asfalto": (4.0, asfalto),
    "Baldosa": (1.2, baldosa),
    "Revoque": (3.0, revoque),
    "Ladrillo": (1.04, ladrillo),
    "Hormigon": (2.0, hormigon),
    "MaderaPintada": (1.0, madera_pintada),
    "ChapaPersiana": (1.0, chapa_persiana),
    "Corteza": (1.0, corteza_platano),
    "Follaje": (2.0, follaje),
}


def hornear_todas(carpeta, tam=1024, solo=None):
    """Hornea cada receta sobre un plano 1x1 y devuelve {nombre: (metros, rutas)}."""
    horneado.preparar_cycles()
    os.makedirs(carpeta, exist_ok=True)
    resultado = {}
    for nombre, (metros, receta) in RECETAS.items():
        if solo and nombre not in solo:
            continue
        bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 0, -50))
        plano = bpy.context.active_object
        plano.name = "Muestra_" + nombre
        mat = bpy.data.materials.new("Tex_" + nombre)
        mat.use_nodes = True
        receta(Arbol(mat))
        plano.data.materials.append(mat)
        rutas = horneado.hornear(plano, carpeta, "Ciudad_" + nombre, tam, oclusion=False)
        resultado[nombre] = (metros, rutas)
        bpy.data.objects.remove(plano)
        print(f"LITORAL textura {nombre} lista")
    return resultado
