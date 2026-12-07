# Desgaste procedural para pintura de vehículos (se hornea con Cycles a texturas).
# Óxido en bordes y zócalos, pintura saltada, rayones, sol en las caras de arriba,
# tierra abajo y en los rincones, abolladuras suaves.


def _n(nt, tipo, **props):
    nodo = nt.nodes.new(tipo)
    for k, v in props.items():
        setattr(nodo, k, v)
    return nodo


def _rampa(nt, a, b, ca=(0, 0, 0, 1), cb=(1, 1, 1, 1)):
    r = _n(nt, "ShaderNodeValToRGB")
    r.color_ramp.elements[0].position, r.color_ramp.elements[0].color = a, ca
    r.color_ramp.elements[1].position, r.color_ramp.elements[1].color = b, cb
    return r


def _ruido(nt, coord, escala, detalle=6.0, estirar=None):
    l = nt.links
    entrada = coord
    if estirar:
        mapa = _n(nt, "ShaderNodeMapping")
        mapa.inputs["Scale"].default_value = estirar
        l.new(coord, mapa.inputs["Vector"])
        entrada = mapa.outputs["Vector"]
    r = _n(nt, "ShaderNodeTexNoise")
    r.inputs["Scale"].default_value = escala
    r.inputs["Detail"].default_value = detalle
    l.new(entrada, r.inputs["Vector"])
    return r.outputs["Fac"]


def _mat(nt, op, a, b=None, clamp=True):
    m = _n(nt, "ShaderNodeMath", operation=op, use_clamp=clamp)
    for i, v in enumerate((a, b)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            m.inputs[i].default_value = v
        else:
            nt.links.new(v, m.inputs[i])
    return m.outputs[0]


def _mezcla(nt, fac, a, b):
    m = _n(nt, "ShaderNodeMix", data_type="RGBA")
    nt.links.new(fac, m.inputs["Factor"])
    for entrada, v in ((m.inputs[6], a), (m.inputs[7], b)):
        if isinstance(v, tuple):
            entrada.default_value = (*v[:3], 1.0)
        else:
            nt.links.new(v, entrada)
    return m.outputs[2]


def _mezcla_valor(nt, fac, a, b):
    m = _n(nt, "ShaderNodeMix", data_type="FLOAT")
    nt.links.new(fac, m.inputs["Factor"])
    for entrada, v in ((m.inputs[2], a), (m.inputs[3], b)):
        if isinstance(v, (int, float)):
            entrada.default_value = v
        else:
            nt.links.new(v, entrada)
    return m.outputs[0]


def pintura_gastada(mat, color, semilla=0.0, oxido=1.0):
    """Reemplaza el árbol de nodos de `mat` por pintura vieja con desgaste."""
    nt = mat.node_tree
    nt.nodes.clear()
    l = nt.links
    salida = _n(nt, "ShaderNodeOutputMaterial")
    bsdf = _n(nt, "ShaderNodeBsdfPrincipled")
    l.new(bsdf.outputs[0], salida.inputs["Surface"])

    tc = _n(nt, "ShaderNodeTexCoord")
    co = tc.outputs["Object"]
    if semilla:
        desp = _n(nt, "ShaderNodeVectorMath", operation="ADD")
        desp.inputs[1].default_value = (semilla, semilla * 1.7, semilla * 0.3)
        l.new(co, desp.inputs[0])
        co = desp.outputs[0]
    geo = _n(nt, "ShaderNodeNewGeometry")
    sep = _n(nt, "ShaderNodeSeparateXYZ")
    l.new(tc.outputs["Object"], sep.inputs[0])
    sepn = _n(nt, "ShaderNodeSeparateXYZ")
    l.new(geo.outputs["Normal"], sepn.inputs[0])

    # Bordes: diferencia entre la normal biselada y la real
    bisel = _n(nt, "ShaderNodeBevel", samples=8)
    bisel.inputs["Radius"].default_value = 0.025
    punto = _n(nt, "ShaderNodeVectorMath", operation="DOT_PRODUCT")
    l.new(bisel.outputs["Normal"], punto.inputs[0])
    l.new(geo.outputs["Normal"], punto.inputs[1])
    borde = _mat(nt, "MULTIPLY", _mat(nt, "SUBTRACT", 1.0, punto.outputs["Value"]), 18.0)

    # Rincones (oclusión local)
    ao = _n(nt, "ShaderNodeAmbientOcclusion", only_local=True, samples=16)
    ao.inputs["Distance"].default_value = 0.12
    rincon = _mat(nt, "SUBTRACT", 1.0, ao.outputs["AO"])

    # Altura: zócalos
    bajo = _n(nt, "ShaderNodeMapRange")
    bajo.inputs["From Min"].default_value = 0.50
    bajo.inputs["From Max"].default_value = 0.20
    l.new(sep.outputs["Z"], bajo.inputs["Value"])
    bajo = bajo.outputs["Result"]

    # Sol: caras que miran arriba
    sol = _n(nt, "ShaderNodeMapRange")
    sol.inputs["From Min"].default_value = 0.55
    sol.inputs["From Max"].default_value = 0.95
    sol.inputs["To Max"].default_value = 0.55
    l.new(sepn.outputs["Z"], sol.inputs["Value"])
    sol = _mat(nt, "MULTIPLY", sol.outputs["Result"], _mezcla_valor(nt, _ruido(nt, co, 2.5, 3), 0.6, 1.2))

    # Máscaras
    ruido_ox = _ruido(nt, co, 14.0, 10.0)
    oxido_m = _mat(nt, "MULTIPLY", _mat(nt, "ADD", _mat(nt, "MULTIPLY", borde, 0.7), _mat(nt, "MULTIPLY", bajo, 0.55)), ruido_ox)
    r_ox = _rampa(nt, 0.30 / max(oxido, 0.1), 0.36 / max(oxido, 0.1))
    l.new(oxido_m, r_ox.inputs["Fac"])
    oxido_m = r_ox.outputs["Color"]

    ruido_salto = _ruido(nt, co, 26.0, 8.0)
    salto = _mat(nt, "MULTIPLY", _mat(nt, "ADD", borde, 0.12), ruido_salto)
    r_salto = _rampa(nt, 0.42, 0.45)
    l.new(salto, r_salto.inputs["Fac"])
    salto = r_salto.outputs["Color"]

    rayas = _ruido(nt, co, 3.0, 2.0, estirar=(1.0, 70.0, 70.0))
    r_rayas = _rampa(nt, 0.695, 0.705)
    l.new(rayas, r_rayas.inputs["Fac"])
    zona_rayas = _rampa(nt, 0.55, 0.62)
    l.new(_ruido(nt, co, 1.6, 2.0), zona_rayas.inputs["Fac"])
    rayas = _mat(nt, "MULTIPLY", r_rayas.outputs["Color"], zona_rayas.outputs["Color"])

    tierra = _mat(nt, "ADD", _mat(nt, "MULTIPLY", bajo, _mezcla_valor(nt, _ruido(nt, co, 7.0, 8.0), 0.4, 1.3)),
                  _mat(nt, "MULTIPLY", rincon, 1.4))
    r_tierra = _rampa(nt, 0.25, 0.75)
    l.new(tierra, r_tierra.inputs["Fac"])
    tierra = r_tierra.outputs["Color"]

    # Color
    gastado = tuple(min(1.0, c * 1.25 + 0.06) for c in color)
    col = _mezcla(nt, sol, color, gastado)
    variacion = _mezcla_valor(nt, _ruido(nt, co, 5.0, 4.0), 0.0, 0.18)
    col = _mezcla(nt, variacion, col, tuple(c * 0.8 for c in color))
    col = _mezcla(nt, rayas, col, tuple(min(1.0, c * 1.6 + 0.12) for c in color))
    col = _mezcla(nt, salto, col, (0.30, 0.29, 0.27))
    oxido_col = _mezcla(nt, _ruido(nt, co, 40.0, 6.0), (0.20, 0.07, 0.02), (0.10, 0.04, 0.015))
    col = _mezcla(nt, oxido_m, col, oxido_col)
    col = _mezcla(nt, tierra, col, (0.17, 0.145, 0.11))
    l.new(col, bsdf.inputs["Base Color"])

    # Rugosidad
    rug = _mezcla_valor(nt, sol, 0.32, 0.6)
    rug = _mezcla_valor(nt, rayas, rug, 0.5)
    rug = _mezcla_valor(nt, salto, rug, 0.75)
    rug = _mezcla_valor(nt, oxido_m, rug, 0.92)
    rug = _mezcla_valor(nt, tierra, rug, 0.9)
    l.new(rug, bsdf.inputs["Roughness"])

    # Relieve: piel de naranja, abolladuras y óxido levantado
    alto = _mat(nt, "ADD", _mat(nt, "MULTIPLY", _ruido(nt, co, 2.2, 2.0), 0.6),
                _mat(nt, "MULTIPLY", oxido_m, 0.25), clamp=False)
    alto = _mat(nt, "ADD", alto, _mat(nt, "MULTIPLY", _ruido(nt, co, 350.0, 2.0), 0.08), clamp=False)
    relieve = _n(nt, "ShaderNodeBump")
    relieve.inputs["Strength"].default_value = 0.12
    relieve.inputs["Distance"].default_value = 0.02
    l.new(alto, relieve.inputs["Height"])
    l.new(relieve.outputs["Normal"], bsdf.inputs["Normal"])
    return mat
