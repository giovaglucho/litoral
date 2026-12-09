# Íconos de la familia equipo. Cada entrada de OBJETOS: id -> (función que modela, giro, azimut y elevación de la cámara).
from iconos_base import *  # noqa: F401,F403
from iconos_base import _objeto  # noqa: F401


def rinonera(col):
    """Riñonera de cordura gris oscura con forma de banana: bolsillo con cierre, costuras, franja reflectiva, ribete
    y correa en lazo con hebilla."""
    cuerpo_t = tela("Cordura", (0.045, 0.048, 0.052), escala=170.0, pliegues=0.3)
    acento = tela("CorduraNegra", (0.02, 0.02, 0.022), escala=170.0)
    correa = cinta("Correa", (0.03, 0.03, 0.032))
    cierre = cinta("CintaCierre", (0.015, 0.015, 0.017), escala=900.0)
    tirador = metal("Tirador", (0.2, 0.2, 0.21), 0.3, gastado=(0.6, 0.6, 0.6), desgaste=0.4)
    plast = polimero("Hebilla", (0.025, 0.025, 0.027), 0.0, 0.5)
    hilo_c = hilo("Hilo", (0.16, 0.16, 0.17))
    reflex = metal("Reflectivo", (0.55, 0.55, 0.57), 0.45, rayas=False, desgaste=0.0)

    def arriba(x, mitad=0.43, alto=0.2, baja=0.07):
        return alto - baja * (x / mitad) ** 2

    def abajo(x, mitad=0.43, alto=0.2, sube=0.14):
        return -alto + sube * (x / mitad) ** 2

    def banana(mitad, alto, baja, sube, n=16):
        xs = [-mitad + 2 * mitad * k / n for k in range(n + 1)]
        return ([(x, abajo(x, mitad, alto, sube)) for x in xs] +
                [(x, arriba(x, mitad, alto, baja)) for x in reversed(xs[1:-1])])

    cuerpo = perfil(col, "Cuerpo", banana(0.43, 0.2, 0.07, 0.14), 0.3, cuerpo_t)
    biselado(cuerpo, 0.1, 6, 25)
    subdividido(cuerpo, 2)
    bolsillo = perfil(col, "Bolsillo", banana(0.25, 0.12, 0.03, 0.05), 0.1, cuerpo_t, centro=-0.145)
    bolsillo.location = (0.07, 0, -0.055)
    biselado(bolsillo, 0.045, 5, 25)
    subdividido(bolsillo, 2)
    # Cierre principal: cinta que sigue la curva de arriba, con su tirador y cordón
    xs = [-0.34 + 0.68 * k / 10 for k in range(11)]
    curva(col, "CierreArriba", [(x, arriba(x) + 0.005) for x in xs], cierre, ancho=0.032, grosor=0.008,
          ejes=("X", "Z", 0.0), orden=4)
    x1 = 0.3
    caja(col, "TiradorArriba", (x1, -0.03, arriba(x1) + 0.0), (0.03, 0.07, 0.012), tirador, bisel=0.004,
         giro=(-20, 0, 0))
    curva(col, "CordonArriba", [(x1, -0.065, arriba(x1) - 0.005), (x1 - 0.01, -0.12, arriba(x1) - 0.03),
                                (x1 + 0.01, -0.16, arriba(x1) - 0.08)], acento, radio=0.009)
    # Cierre del bolsillo: cinta, dientes, tirador y cordón
    y, z, x0, x1 = -0.198, 0.04, -0.13, 0.27
    caja(col, "CierreBolsilloCinta", ((x0 + x1) / 2, y, z), (x1 - x0, 0.016, 0.026), cierre, bisel=0.004)
    dientes = caja(col, "CierreBolsilloDientes", (x0 + 0.004, y - 0.004, z), (0.0035, 0.012, 0.009), plast)
    fila(dientes, int((x1 - x0) / 0.0062), (0.0062, 0, 0))
    caja(col, "TiradorBolsillo", (x1 - 0.04, y - 0.03, z - 0.04), (0.03, 0.012, 0.07), tirador, bisel=0.004,
         giro=(-25, 0, 0))
    curva(col, "CordonBolsillo", [(x1 - 0.04, y - 0.035, z - 0.07), (x1 - 0.05, y - 0.06, z - 0.13),
                                  (x1 - 0.03, y - 0.06, z - 0.17)], acento, radio=0.009)
    costura(col, "Costura", (-0.13, -0.2, 0.012), (0.27, -0.2, 0.012), hilo_c)
    caja(col, "Franja", (0.07, -0.2, -0.09), (0.36, 0.012, 0.016), reflex, bisel=0.003)
    caja(col, "Parche", (-0.08, -0.2, -0.04), (0.08, 0.012, 0.045), plast, bisel=0.008)
    # Correa: un lazo que sale de las puntas y da la vuelta por atrás (plano XY, ancho en Z)
    lazo = [(0.44, 0.0), (0.56, 0.12), (0.6, 0.38), (0.45, 0.62), (0.0, 0.7), (-0.45, 0.62), (-0.6, 0.38),
            (-0.56, 0.12), (-0.44, 0.0)]
    curva(col, "Correa", lazo, correa, ancho=0.085, grosor=0.008, ejes=("X", "Y", 0.04), orden=4)
    caja(col, "HebillaMacho", (-0.575, 0.27, 0.04), (0.034, 0.11, 0.1), plast, bisel=0.012, giro=(0, 0, -8))
    caja(col, "HebillaHembra", (-0.59, 0.39, 0.04), (0.04, 0.12, 0.11), plast, bisel=0.014, giro=(0, 0, -2))
    caja(col, "Regulador", (0.57, 0.3, 0.04), (0.03, 0.06, 0.1), plast, bisel=0.01, giro=(0, 0, 10))


def chaleco(col):
    """Chaleco liviano portaplacas: panel de adelante con filas de cinta molle y parche de abrojo, panel de atrás,
    hombreras acolchadas que los unen y fajas laterales que abrazan."""
    cordura = tela("Oliva", (0.1, 0.095, 0.018), escala=150.0, pliegues=0.35)
    molle_t = cinta("Molle", (0.09, 0.085, 0.016))
    abrojo = tela("Abrojo", (0.075, 0.07, 0.014), escala=520.0, rug=0.95, brillo=0.5)
    hilo_c = hilo("HiloOliva", (0.06, 0.065, 0.025))
    plast = polimero("Plastico", (0.03, 0.03, 0.03), 0.0, 0.5)
    fondo = 0.42  # distancia entre el panel de adelante y el de atrás

    def panel(nombre, y, cuello):
        contorno = [(-0.32, -0.36), (0.32, -0.36), (0.33, 0.22), (0.27, 0.3), (0.2, 0.31), (0.2, 0.4), (0.11, 0.4),
                    (0.11, cuello + 0.05), (0.05, cuello), (-0.05, cuello), (-0.11, cuello + 0.05), (-0.11, 0.4),
                    (-0.2, 0.4), (-0.2, 0.31), (-0.27, 0.3), (-0.33, 0.22)]
        ob = perfil(col, nombre, contorno, 0.1, cordura, centro=y)
        biselado(ob, 0.035, 4, 40)
        return ob

    panel("Frente", 0.0, 0.24)
    panel("Espalda", fondo, 0.32)
    for i, z in enumerate((-0.27, -0.19, -0.11, -0.03)):
        caja(col, f"Molle{i}", (0, -0.058, z), (0.6, 0.014, 0.042), molle_t, bisel=0.004)
        for k in range(8):
            caja(col, f"Presilla{i}_{k}", (-0.27 + k * 0.077, -0.067, z), (0.008, 0.005, 0.04), hilo_c)
    caja(col, "AbrojoParche", (0, -0.056, 0.12), (0.34, 0.012, 0.14), abrojo, bisel=0.008)
    for z in (0.185, 0.055):
        costura(col, "CosturaAbrojo", (-0.165, -0.063, z), (0.165, -0.063, z), hilo_c, puntada=0.014)
    for a, b in (((-0.3, -0.054, -0.34), (0.3, -0.054, -0.34)), ((-0.31, -0.054, -0.33), (-0.31, -0.054, 0.2)),
                 ((0.31, -0.054, -0.33), (0.31, -0.054, 0.2))):
        costura(col, "CosturaBorde", a, b, hilo_c)
    for lado in (-1, 1):
        # Hombrera: de la punta del panel de adelante a la de atrás, por arriba del hombro
        curva(col, "Hombrera", [(0.0, 0.39), (0.08, 0.43), (fondo - 0.08, 0.43), (fondo, 0.39)], cordura, ancho=0.095,
              grosor=0.03, ejes=("Y", "Z", 0.155 * lado))
        # Faja lateral: abraza de un panel al otro por el costado (dibujada en el plano XY, ancho en Z)
        faja = [(0.31 * lado, 0.0), (0.4 * lado, 0.08), (0.42 * lado, fondo / 2), (0.4 * lado, fondo - 0.08),
                (0.31 * lado, fondo)]
        curva(col, "Faja", faja, cordura, ancho=0.26, grosor=0.028, ejes=("X", "Y", -0.2))
        for zz in (-0.28, -0.2, -0.12):
            curva(col, "FajaMolle", [(x * 1.04, y) for x, y in faja], molle_t, ancho=0.034, grosor=0.008,
                  ejes=("X", "Y", zz))
        caja(col, "HebillaFaja", (0.33 * lado, -0.01, -0.2), (0.03, 0.04, 0.07), plast, bisel=0.008)
    # Manija de arrastre arriba de la espalda
    curva(col, "Manija", [(-0.07, fondo, 0.3), (-0.05, fondo, 0.37), (0.05, fondo, 0.37), (0.07, fondo, 0.3)], molle_t,
          radio=0.014)


OBJETOS = {
    "rinonera": (rinonera, (0, 0, -8), 28, 18),
    "chaleco_liviano": (chaleco, (0, 0, 0), 22, 14),
}
