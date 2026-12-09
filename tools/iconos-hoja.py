# Hoja de revisión de los íconos: cada uno en su casilla con el color de su rareza (como en la grilla del juego),
# con su nombre debajo; los que todavía no están quedan marcados. Una hoja por familia.
# Uso: python tools/iconos-hoja.py [familia ...]  ->  builds/arte/iconos/hoja-<familia>.jpg
import os
import sys

from PIL import Image, ImageDraw, ImageFont

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(RAIZ, "tools", "blender"))
from iconos_catalogo import ICONOS  # noqa: E402

ICONOS_DIR = os.path.join(RAIZ, "builds", "arte", "iconos")
FUENTE = os.path.join(RAIZ, "game", "Assets", "Litoral", "Art", "Terceros", "Fuentes", "Resources", "Archivo.ttf")
# Mismos colores que ItemColors.For del juego, abajo de la casilla; arriba, gris oscuro
# Cinco rarezas, como en el género (A8, sesión 21): sin "raro"; el épico es violeta y ya no hay rosa
RAREZA = {"común": (92, 94, 102), "poco común": (51, 117, 69), "épico": (107, 74, 158),
          "legendario": (178, 135, 26), "exótico": (168, 36, 31)}
ARRIBA = (40, 42, 37)


def celda(w, h, rareza, icono, margen=0.08):
    c = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(c)
    abajo = RAREZA[rareza]
    for y in range(h):
        t = (y / max(1, h - 1)) ** 1.3
        d.line([(0, y), (w, y)], fill=tuple(int(ARRIBA[i] + (abajo[i] - ARRIBA[i]) * t) for i in range(3)) + (255,))
    if icono is not None:
        caja = icono.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox()
        if caja:
            icono = icono.crop(caja)
            k = min(w * (1 - margen) / icono.width, h * (1 - margen) / icono.height)
            icono = icono.resize((max(1, int(icono.width * k)), max(1, int(icono.height * k))), Image.LANCZOS)
            c.alpha_composite(icono, ((w - icono.width) // 2, (h - icono.height) // 2))
    return c


def hoja(familia):
    lista = [i for i in ICONOS if i[1] == familia]
    T, CH, cols = 220, 74, 6
    fuente, chica = ImageFont.truetype(FUENTE, 17), ImageFont.truetype(FUENTE, 13)
    filas = (len(lista) + cols - 1) // cols
    alto_celda = T + 64 + 2 * CH
    img = Image.new("RGBA", (cols * (T + 16) + 16, filas * alto_celda + 70), (24, 25, 28, 255))
    d = ImageDraw.Draw(img)
    hechos = 0
    for n, (ident, _, nombre, rareza, w, h, _) in enumerate(lista):
        x, y = 16 + (n % cols) * (T + 16), 60 + (n // cols) * alto_celda
        ruta = os.path.join(ICONOS_DIR, ident + ".png")
        icono = Image.open(ruta).convert("RGBA") if os.path.exists(ruta) else None
        hechos += icono is not None
        img.alpha_composite(celda(T, T, rareza, icono), (x, y))
        if icono is None:
            d.text((x + T // 2, y + T // 2), "falta", font=fuente, fill=(150, 150, 150), anchor="mm")
        d.text((x, y + T + 6), nombre, font=fuente, fill=(232, 226, 212))
        d.text((x, y + T + 28), f"{rareza} · {w}×{h}", font=chica, fill=(150, 148, 140))
        # A tamaño real de casilla (74 px a 1080p), con su forma en la grilla
        cw, chh = min(w, 3) * CH, min(h, 2) * CH
        k = min(1.0, T / cw)
        img.alpha_composite(celda(int(cw * k), int(chh * k), rareza, icono), (x, y + T + 48))
    d.text((16, 16), f"Íconos · {familia} · {hechos} de {len(lista)} hechos", font=ImageFont.truetype(FUENTE, 26),
           fill=(240, 163, 94))
    salida = os.path.join(ICONOS_DIR, f"hoja-{familia}.jpg")
    img.convert("RGB").save(salida, quality=90)
    print(salida)


if __name__ == "__main__":
    familias = sys.argv[1:] or sorted({i[1] for i in ICONOS})
    for f in familias:
        hoja(f)
