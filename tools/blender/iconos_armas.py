# Íconos de la familia armas. Cada entrada de OBJETOS: id -> (función que modela, giro, azimut y elevación de la cámara).
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


def pistola(col):
    """Pistola Biguá: corredera de acero pavonado, armazón de polímero con empuñadura granulada."""
    acero = metal("Pavonado", (0.26, 0.26, 0.27), 0.3, gastado=(0.42, 0.42, 0.43), desgaste=0.5)
    piezas = metal("PiezasAcero", (0.05, 0.05, 0.052), 0.3, gastado=(0.5, 0.5, 0.5), desgaste=0.3, rayas=False)
    armazon = polimero("Polimero", (0.04, 0.04, 0.043), 520.0, 0.58, granulado_hasta=0.0)
    blanco = polimero("Punto", (0.85, 0.85, 0.8), 0.0, 0.4)
    negro = polimero("Hueco", (0.004, 0.004, 0.004), 0.0, 0.9)

    corredera = perfil(col, "Corredera", [(-0.47, 0.17), (0.48, 0.17), (0.48, 0.305), (0.455, 0.33), (-0.445, 0.33),
                                          (-0.47, 0.305)], 0.13, acero, bisel=0.01)
    # Estrías de atrás y de adelante, a los dos lados
    for lado, y in (("Izq", -0.073), ("Der", 0.073)):
        e = caja(col, "EstriaAtras" + lado, (0.315, y, 0.255), (0.012, 0.03, 0.13), acero)
        fila(e, 9, (0.02, 0, 0))
        cortar(corredera, e)
        e2 = caja(col, "EstriaAdelante" + lado, (-0.405, y, 0.265), (0.01, 0.03, 0.1), acero)
        fila(e2, 4, (0.02, 0, 0))
        cortar(corredera, e2)
    cortar(corredera, caja(col, "Ventana", (0.06, -0.07, 0.31), (0.2, 0.05, 0.08), acero))
    cortar(corredera, cilindro(col, "Boca", (-0.48, 0, 0.255), 0.03, 0.05, acero, eje="X"))
    # Cañón que se ve por la ventana y en la boca
    cilindro(col, "Canon", (-0.12, 0, 0.255), 0.034, 0.66, piezas, eje="X")
    cilindro(col, "Anima", (-0.455, 0, 0.255), 0.017, 0.012, negro, eje="X")
    # Miras: alza con muesca y guión con punto blanco
    alza = caja(col, "Alza", (0.43, 0, 0.345), (0.05, 0.1, 0.035), piezas, bisel=0.005)
    cortar(alza, caja(col, "Muesca", (0.43, 0, 0.36), (0.07, 0.022, 0.03), piezas))
    caja(col, "Guion", (-0.42, 0, 0.343), (0.03, 0.025, 0.03), piezas, bisel=0.004)
    cilindro(col, "PuntoGuion", (-0.42, 0.0, 0.352), 0.006, 0.026, blanco, eje="Y", lados=16)
    for y in (-0.03, 0.03):
        cilindro(col, "PuntoAlza", (0.43, y, 0.352), 0.005, 0.042, blanco, eje="X", lados=16)

    # Armazón: guardamonte, cola de castor y empuñadura inclinada con apoyo para los dedos
    contorno = [(-0.44, 0.175), (0.47, 0.175), (0.47, 0.15), (0.505, 0.13), (0.485, 0.1), (0.44, 0.075),
                (0.53, -0.36), (0.52, -0.395), (0.245, -0.395), (0.232, -0.35), (0.195, -0.295), (0.205, -0.24),
                (0.172, -0.175), (0.185, -0.12), (0.155, -0.055), (0.15, 0.015), (0.11, 0.03), (-0.1, 0.03),
                (-0.14, 0.06), (-0.15, 0.1), (-0.44, 0.1)]
    marco = perfil(col, "Armazon", contorno, 0.112, armazon, bisel=0.012)
    cortar(marco, perfil(col, "Guarda", [(0.12, 0.062), (-0.075, 0.062), (-0.105, 0.085), (-0.1, 0.14), (0.12, 0.14),
                                         (0.14, 0.1)], 0.3, armazon))
    riel = caja(col, "Riel", (-0.3, 0, 0.085), (0.025, 0.2, 0.035), armazon)
    fila(riel, 3, (0.055, 0, 0))
    cortar(marco, riel)
    caja(col, "BaseCargador", (0.385, 0, -0.41), (0.29, 0.1, 0.035), piezas, bisel=0.008)
    # Cola del disparador con su seguro
    perfil(col, "Disparador", [(0.075, 0.13), (0.1, 0.13), (0.085, 0.09), (0.055, 0.055), (0.04, 0.062), (0.065, 0.095)],
           0.03, armazon, bisel=0.006)
    perfil(col, "Seguro", [(0.068, 0.1), (0.078, 0.1), (0.07, 0.07), (0.061, 0.072)], 0.034, piezas)
    # Retén de la corredera, palanca de desarme, pernos y botón del cargador
    caja(col, "Reten", (0.17, -0.06, 0.155), (0.16, 0.012, 0.022), piezas, bisel=0.004)
    caja(col, "Desarme", (-0.02, -0.06, 0.14), (0.05, 0.012, 0.028), piezas, bisel=0.004)
    for x, z in ((0.0, 0.12), (0.27, 0.13), (0.4, 0.11)):
        cilindro(col, "Perno", (x, -0.057, z), 0.011, 0.008, piezas, eje="Y", lados=20)
    caja(col, "Boton", (0.175, -0.06, 0.0), (0.04, 0.012, 0.04), piezas, bisel=0.006)


OBJETOS = {
    "pistola_bigua": (pistola, (0, 0, -6), 18, 16),
}
