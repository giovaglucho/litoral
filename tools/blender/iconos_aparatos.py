# Íconos de la familia aparatos. Cada entrada de OBJETOS: id -> (función que modela, giro, azimut y elevación de la cámara).
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


def ganzua(col):
    """Ganzúa y tensor cruzados en X: el gancho con mango ancho de goma con su agujero, el tensor de chapa doblada."""
    acero = metal("AceroGanzua", (0.32, 0.32, 0.34), 0.25, gastado=(0.7, 0.7, 0.72), desgaste=0.8, bisel=0.004)
    negro = goma("MangoNegro", (0.03, 0.03, 0.033))
    # Gancho: chapa de 0,04 de ancho con la punta doblada y mango de goma con agujero para colgar
    hoja = perfil(col, "Gancho", [(-0.05, -0.02), (0.5, -0.02), (0.56, 0.0), (0.6, 0.07), (0.585, 0.1),
                                  (0.56, 0.095), (0.565, 0.055), (0.535, 0.02), (-0.05, 0.02)], 0.018, acero,
                  plano="XY", bisel=0.004, segmentos=2)
    mango = perfil(col, "Mango", [(-0.5, -0.06), (-0.04, -0.045), (0.02, -0.03), (0.02, 0.03), (-0.04, 0.045),
                                  (-0.5, 0.06)], 0.05, negro, plano="XY")
    biselado(mango, 0.018, 4)
    cortar(mango, cilindro(col, "Agujero", (-0.43, 0.0, 0.0), 0.022, 0.2, negro))
    grupo(col, "GanchoPieza", (hoja, mango, bpy.data.objects["Agujero"]), (0, 0, 0.02), (0, 0, 35))
    # Tensor: barra plana en L que cruza por abajo
    barra = perfil(col, "Tensor", [(-0.5, -0.022), (0.42, -0.022), (0.42, 0.022), (-0.5, 0.022)], 0.02, acero,
                   plano="XY", bisel=0.005, segmentos=2)
    pata = perfil(col, "TensorPata", [(0.4, -0.022), (0.44, -0.022), (0.44, 0.022), (0.4, 0.022)], 0.12, acero,
                  plano="XY", bisel=0.005, segmentos=2)
    pata.location = (0, 0, 0.05)
    grupo(col, "TensorPieza", (barra, pata), (0.02, 0.0, -0.03), (0, 0, -40))


OBJETOS = {
    "ganzua": (ganzua, (0, 0, 0), 0, 70),
}
