# Hoja de la auditoría del mapa (tools/auditar-mapa.ps1): mapa de calor de todo lo caminable y recortes de cada
# zona con problemas. Lee celdas.bin y auditoria.json de la carpeta que se le pasa; deja mapa.png y zonas.png.
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

COLORES = {
    0: (24, 26, 30),        # no se llega
    1: (92, 104, 96),       # se camina, todo bien
    2: (84, 110, 140),      # adentro de un local, todo bien
    3: (226, 190, 60),      # paso angosto
    4: (240, 140, 50),      # se ve la pared en alguna vista
    5: (230, 70, 50),       # se ve la pared en 4 vistas o más
    6: (200, 40, 160),      # cámara metida en algo
    7: (140, 90, 230),      # se atraviesa
}
NOMBRES = {
    3: 'paso de menos de 2,4 m',
    4: 'se ve la pared (1 a 3 vistas de 16)',
    5: 'se ve la pared (4 vistas o más)',
    6: 'cámara metida en algo',
    7: 'se ve pero se atraviesa',
}
TIPO_CODIGO = {'paso-angosto': 3, 'pared-en-la-cara': 5, 'camara-metida': 6, 'se-atraviesa': 7}


def fuente(tam):
    for nombre in ('segoeui.ttf', 'arial.ttf', 'DejaVuSans.ttf'):
        try:
            return ImageFont.truetype(nombre, tam)
        except OSError:
            pass
    return ImageFont.load_default()


def main(carpeta):
    datos = json.load(open(os.path.join(carpeta, 'auditoria.json'), encoding='utf-8'))
    ancho, alto, celda = datos['ancho'], datos['alto'], datos['celda']
    crudo = open(os.path.join(carpeta, 'celdas.bin'), 'rb').read()
    mapa = Image.new('RGB', (ancho, alto))
    pix = mapa.load()
    for z in range(alto):
        fila = z * ancho
        for x in range(ancho):
            pix[x, alto - 1 - z] = COLORES[crudo[fila + x]]  # norte arriba

    def a_pixel(x, z):
        return (x - datos['origenX']) / celda, alto - 1 - (z - datos['origenZ']) / celda

    # Mapa entero, achicado para que entre en una pantalla.
    escala = min(1.0, 1800 / max(ancho, alto))
    chico = mapa.resize((max(1, int(ancho * escala)), max(1, int(alto * escala))), Image.NEAREST)
    hoja = Image.new('RGB', (chico.width + 360, max(chico.height, 420) + 70), (16, 17, 20))
    hoja.paste(chico, (0, 70))
    d = ImageDraw.Draw(hoja)
    d.text((16, 14), f"Auditoría del mapa — {datos['caminable']:.0f} m² caminables", font=fuente(30), fill=(235, 235, 235))
    problemas = datos['problemas']
    y = 90
    for codigo, nombre in NOMBRES.items():
        d.rectangle((chico.width + 20, y, chico.width + 40, y + 20), fill=COLORES[codigo])
        cuantos = sum(1 for p in problemas if TIPO_CODIGO[p['tipo']] in (codigo, 5 if codigo == 4 else codigo))
        d.text((chico.width + 50, y - 2), nombre, font=fuente(18), fill=(220, 220, 220))
        y += 32
    y += 10
    for tipo, codigo in TIPO_CODIGO.items():
        n = sum(1 for p in problemas if p['tipo'] == tipo)
        d.text((chico.width + 20, y), f"{tipo}: {n} zonas", font=fuente(18), fill=COLORES[codigo] if n else (150, 200, 150))
        y += 28
    for p in problemas:
        x0, z1 = a_pixel(p['x0'], p['z1'])
        x1, z0 = a_pixel(p['x1'], p['z0'])
        m = 6 / escala
        d.rectangle((x0 * escala - m * escala, 70 + z1 * escala - m * escala, x1 * escala + m * escala, 70 + z0 * escala + m * escala),
                    outline=COLORES[TIPO_CODIGO[p['tipo']]], width=2)
    hoja.save(os.path.join(carpeta, 'mapa.png'))

    # Recortes de las zonas con problemas (las más grandes primero).
    zonas = sorted(problemas, key=lambda p: -p['puntos'])[:24]
    if not zonas:
        print('Sin zonas con problemas')
        return
    lado, cols = 300, 6
    filas = (len(zonas) + cols - 1) // cols
    hoja = Image.new('RGB', (cols * lado, filas * (lado + 64)), (16, 17, 20))
    d = ImageDraw.Draw(hoja)
    for i, p in enumerate(zonas):
        cx, cz = (p['x0'] + p['x1']) / 2, (p['z0'] + p['z1']) / 2
        radio = max(6.0, (max(p['x1'] - p['x0'], p['z1'] - p['z0'])) / 2 + 4)
        px, pz = a_pixel(cx, cz)
        r = radio / celda
        recorte = mapa.crop((int(px - r), int(pz - r), int(px + r), int(pz + r))).resize((lado, lado), Image.NEAREST)
        ox, oy = (i % cols) * lado, (i // cols) * (lado + 64)
        hoja.paste(recorte, (ox, oy))
        d.text((ox + 6, oy + lado + 4), f"{p['tipo']} ({p['puntos']} pts){' adentro' if p['adentro'] else ''}", font=fuente(15),
               fill=COLORES[TIPO_CODIGO[p['tipo']]])
        d.text((ox + 6, oy + lado + 24), f"x {cx:.1f}  z {cz:.1f}  y {p['y']:.1f}  brazo {p['brazoMinimo']:.2f}", font=fuente(13), fill=(200, 200, 200))
        if p['que']:
            d.text((ox + 6, oy + lado + 42), p['que'][-40:], font=fuente(12), fill=(170, 170, 170))
    hoja.save(os.path.join(carpeta, 'zonas.png'))
    print(f"Hojas en {carpeta}: mapa.png y zonas.png")


if __name__ == '__main__':
    main(sys.argv[1])
