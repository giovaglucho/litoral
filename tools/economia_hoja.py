# Hoja comparativa de la economía: lee antes.json y despues.json (tools/economia.ps1) y arma hoja.png.
# Uso: python tools/economia_hoja.py <carpeta builds/economia>
import json
import math
import os
import sys

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch

INK = "#191919"
INK2 = "#666666"
GRID = "#e6e6e6"
BLUE = "#257de0"
TILE = "#f5f6f8"


def money(v):
    return "$ " + f"{int(round(v)):,}".replace(",", ".")


def golpes(x):
    return (f"{x:.2f}" if x < 0.1 else f"{x:.1f}").replace(".", ",")


def main(folder):
    with open(os.path.join(folder, "antes.json"), encoding="utf-8") as f:
        a = json.load(f)
    with open(os.path.join(folder, "despues.json"), encoding="utf-8") as f:
        d = json.load(f)

    plt.rcParams["font.family"] = "Segoe UI"
    fig = plt.figure(figsize=(16, 10), dpi=110, facecolor="white")
    fig.text(0.04, 0.95, "Economía de Litoral: antes y después del ajuste", fontsize=24, weight="bold", color=INK)
    fig.text(0.04, 0.915, "Simulación de 20.000 golpes al kiosco y 20.000 contenedores con los datos del juego "
             "(mismas reglas: sorteo, fama, reducidor)", fontsize=12.5, color=INK2)

    tiles = [
        ("Golpe al kiosco, lo típico", "fama 1 (grupo de 3)", a["heist"][0]["median"], d["heist"][0]["median"]),
        ("Golpe al kiosco, lo típico", "fama 4 (el que juega solo)", a["heist"][3]["median"], d["heist"][3]["median"]),
        ("Plata por minuto", "fama 1, robando el kiosco cada vez que reabre", a["heist"][0]["perMinute"], d["heist"][0]["perMinute"]),
        ("Contenedor de basura", "promedio por contenedor", a["binMean"], d["binMean"]),
    ]
    w, gap, x0, y0, h = 0.215, 0.015, 0.04, 0.70, 0.18
    for i, (title, sub, before, after) in enumerate(tiles):
        x = x0 + i * (w + gap)
        fig.patches.append(FancyBboxPatch((x, y0), w, h, boxstyle="round,pad=0,rounding_size=0.012",
                                          transform=fig.transFigure, facecolor=TILE, edgecolor="none"))
        fig.text(x + 0.015, y0 + h - 0.035, title, fontsize=13.5, weight="bold", color=INK)
        fig.text(x + 0.015, y0 + h - 0.062, sub, fontsize=10.5, color=INK2)
        fig.text(x + 0.015, y0 + 0.055, money(after), fontsize=28, weight="bold", color=INK)
        fig.text(x + 0.015, y0 + 0.022, f"antes {money(before)}  ·  {before / max(after, 1):.0f} veces menos",
                 fontsize=11, color=INK2)

    # Histograma: cuánto deja un golpe ahora (fama 1). Casi siempre poco; a veces algo raro.
    ax = fig.add_axes([0.05, 0.10, 0.50, 0.50])
    samples = d["samplesFame1"]
    cap = 20000
    shown = [min(s, cap) for s in samples]
    rare = sum(1 for s in samples if s > cap)
    bins = list(range(0, cap + 1000, 1000))
    ax.hist(shown, bins=bins, color=BLUE, edgecolor="white", linewidth=2)
    ax.set_title("Cuánto deja un golpe al kiosco ahora (fama 1)", loc="left", fontsize=15, weight="bold", color=INK, pad=12)
    ax.set_xlabel("plata del golpe (efectivo + lo que paga el reducidor)", fontsize=11, color=INK2)
    ax.set_ylabel("golpes (de 2.000)", fontsize=11, color=INK2)
    ax.set_xticks(range(0, cap + 1, 4000))
    ax.set_xticklabels([money(t) if t < cap else "$ 20.000 o más" for t in range(0, cap + 1, 4000)], fontsize=10, color=INK2)
    ax.tick_params(axis="y", labelsize=10, colors=INK2)
    ax.grid(axis="y", color=GRID)
    ax.set_axisbelow(True)
    for side in ("top", "right"):
        ax.spines[side].set_visible(False)
    for side in ("left", "bottom"):
        ax.spines[side].set_color("#bbbbbb")
    med = d["heist"][0]["median"]
    one_in = round(len(samples) / rare) if rare else 0
    ax.text(0.98, 0.95, f"Lo típico: {money(med)}\n"
            f"La caja fuerte casi siempre da poco;\n"
            f"1 de cada {one_in} golpes sale algo raro\n(reloj o lingote de oro, álbum, whisky)",
            transform=ax.transAxes, ha="right", va="top", fontsize=11.5, color=INK, linespacing=1.5)

    # Tabla: cuántos golpes para comprar cada cosa.
    fig.text(0.60, 0.585, "Cuántos golpes al kiosco cuesta cada compra", fontsize=15, weight="bold", color=INK)
    fig.text(0.60, 0.555, "con el promedio de un golpe (incluye los raros)", fontsize=10.5, color=INK2)
    cols = [0.60, 0.795, 0.86, 0.925]
    y = 0.51
    for c, txt in zip(cols, ["Compra", "Antes", "Fama 1", "Fama 4"]):
        fig.text(c, y, txt, fontsize=11.5, weight="bold", color=INK2)
    for pa, pd in zip(a["purchases"], d["purchases"]):
        y -= 0.045
        fig.text(cols[0], y, f"{pd['name']} ({money(pd['cost'])})", fontsize=11.5, color=INK)
        fig.text(cols[1], y, golpes(pa["heistsFame1"]), fontsize=11.5, color=INK2)
        fig.text(cols[2], y, golpes(pd["heistsFame1"]), fontsize=11.5, color=INK, weight="bold")
        fig.text(cols[3], y, golpes(pd["heistsFame4"]), fontsize=11.5, color=INK, weight="bold")
        fig.add_artist(plt.Line2D([0.60, 0.975], [y - 0.014, y - 0.014], transform=fig.transFigure, color=GRID, lw=1))

    fig.text(0.60, 0.235, "Qué cambió", fontsize=13, weight="bold", color=INK)
    fig.text(0.60, 0.225, "\n".join([
        "· Kiosco: $ 3.500–4.600 fijos (caja, vitrinas, gabinete).",
        "· Caja fuerte: 2 sorteos; casi siempre poco, a veces algo raro.",
        "· El reducidor paga la etiqueta + el bono de la fama.",
        f"· Reabre a los {d['reopenSeconds'] / 60:.0f} min (antes {a['reopenSeconds']:.0f} s).",
        "· La pareja arranca en fama 2.",
    ]), fontsize=11, color=INK, va="top", linespacing=1.6)
    fig.text(0.04, 0.025, f"Supuestos: un golpe completo lleva {d['actionSeconds']:.0f} s de acciones y "
             f"{d['overheadSeconds']:.0f} s de caminar, escaparse y vender; con un solo local se espera a que reabra. "
             f"Se vende todo (sin contar el lugar de la mochila).", fontsize=10, color=INK2)

    out = os.path.join(folder, "hoja.png")
    fig.savefig(out, facecolor="white")
    print(out)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join("builds", "economia"))
