# Hoja de MB.3 (moverse, saltar y actuar): lee antes.json / despues.json y antes.csv / despues.csv
# (tools/medir-movimiento.ps1) y los tiempos de las acciones de los datos del juego, antes (commit de referencia) y ahora.
# Arma hoja.png en la misma carpeta.
# Uso: python tools/movimiento_hoja.py <carpeta builds/movimiento> [commit de "antes", por defecto 0974de1]
import csv
import json
import os
import re
import subprocess
import sys

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

INK = "#191919"
INK2 = "#666666"
GRID = "#e6e6e6"
BEFORE = "#9aa3ad"
AFTER = "#257de0"
GOOD = "#1f8a4c"
OFF = "#c0392b"

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA = "game/Assets/Litoral/Data/"


def num(v, unit="", digits=2):
    if v is None:
        return "—"
    text = f"{v:.{digits}f}".rstrip("0").rstrip(",.") if digits else f"{v:.0f}"
    return text.replace(".", ",") + unit


def load(folder, label):
    with open(os.path.join(folder, label + ".json"), encoding="utf-8") as f:
        values = json.load(f)
    samples = {}
    with open(os.path.join(folder, label + ".csv"), encoding="utf-8") as f:
        for row in csv.DictReader(f):
            samples.setdefault(row["prueba"], []).append(
                {k: float(row[k]) for k in ("t", "x", "y", "z", "velocidad")})
    values["reversa"] = reverse_time(samples["reversa"])
    return values, samples


def reverse_time(rows):
    """Desde que aprieta S (1,5 s) hasta ir al 90 % de la velocidad de ese tramo, hacia el oeste."""
    plateau = [r["velocidad"] for r in rows if 2.6 <= r["t"] <= 3.0]
    target = sum(plateau) / len(plateau)
    for prev, row in zip(rows, rows[1:]):
        if row["t"] < 1.5:
            continue
        vx = (row["x"] - prev["x"]) / (row["t"] - prev["t"])
        if -vx >= 0.9 * target:
            return row["t"] - 1.5
    return None


def asset_values(path, commit=None):
    if commit:
        text = subprocess.run(["git", "show", f"{commit}:{path}"], cwd=ROOT, capture_output=True, text=True,
                              encoding="utf-8").stdout
    else:
        with open(os.path.join(ROOT, path), encoding="utf-8") as f:
            text = f.read()
    return {m.group(1): float(m.group(2)) for m in re.finditer(r"^  (\w+): ([-0-9.]+)\s*$", text, re.M)}


# (clave, qué, unidad, objetivo de la tabla aprobada en docs/pausa-de-mejora.md, decimales)
MOVEMENT = [
    ("trote", "Trote (paso normal)", " m/s", 4.0, 1),
    ("correr", "Correr (Shift) hacia adelante", " m/s", 5.9, 1),
    ("correr_costado", "Shift de costado", " m/s", 4.0, 1),
    ("correr_atras", "Shift para atrás (hacia la cámara)", " m/s", 3.4, 1),
    ("agachado", "Agachado", " m/s", 2.8, 1),
    ("agachado_arranque", "Arranque agachado", " s", 1.0, 2),
    ("trote_arranque", "Arrancar", " s", 0.25, 2),
    ("vuelta_arranque", "Arrancar dándose vuelta", " s", 0.6, 2),
    ("trote_frenada", "Frenar trotando", " s", 0.3, 2),
    ("reversa", "Dar la vuelta de golpe", " s", 0.43, 2),
    ("salto_altura", "Salto: altura", " m", 0.65, 2),
    ("salto_aire", "Salto: tiempo en el aire", " s", 0.65, 2),
    ("salto_corriendo_largo", "Salto corriendo: largo", " m", None, 1),
]

# (archivo, campo, qué, objetivo)
ACTIONS = [
    ("Roles/Roles.asset", "MaskOnSeconds", "Ponerse la máscara (manos adelante)", 3.0),
    ("Golpes/GolpesChicos.asset", "DoorForceSeconds", "Forzar la puerta (en cuclillas)", 3.0),
    ("Golpes/GolpesChicos.asset", "RegisterSeconds", "Abrir la caja (manos adelante)", 3.0),
    ("Golpes/GolpesChicos.asset", "PanelTamperSeconds", "Panel de alarma (arrodillado)", 5.0),
    ("Golpes/GolpesChicos.asset", "CabinetSeconds", "Revisar un mueble", 1.6),
    ("Golpes/GolpesChicos.asset", "TakeItemSeconds", "Sacar cada objeto del mueble", 0.75),
    ("Golpes/GolpesChicos.asset", "CaseSmashSeconds", "Romper la vitrina (golpe, el vidrio estalla)", 0.25),
    ("Golpes/GolpesChicos.asset", "AlarmCountdownSeconds", "Cuenta de la alarma", 10.0),
    ("Policia/Policia.asset", "ArrestSeconds", "Esposar (el policía, manos adelante)", 2.5),
    ("Policia/Policia.asset", "SprintSpeed", "Policía corriendo (m/s)", 6.0),
    ("Custodia/Custodia.asset", "GrayFadeSeconds", "Paso a blanco y negro", 0.25),
]


def close_enough(value, target):
    if value is None or target is None:
        return None
    return abs(value - target) <= max(0.1 * target, 0.05)


def draw_table(ax, title, rows, top):
    ax.text(0.0, top, title, fontsize=15, weight="bold", color=INK, transform=ax.transAxes)
    y = top - 0.045
    for col, (label, x) in enumerate([("Qué", 0.0), ("Antes", 0.60), ("Después", 0.75), ("Objetivo", 0.90)]):
        ax.text(x, y, label, fontsize=11, weight="bold", color=INK2, transform=ax.transAxes)
    y -= 0.012
    ax.plot([0, 1], [y, y], color=INK, lw=1.2, transform=ax.transAxes)
    for what, before, after, target, fmt in rows:
        y -= 0.033
        ok = close_enough(after, target)
        ax.text(0.0, y, what, fontsize=11.5, color=INK, transform=ax.transAxes)
        ax.text(0.60, y, fmt(before), fontsize=11.5, color=INK2, transform=ax.transAxes)
        ax.text(0.75, y, fmt(after), fontsize=11.5, weight="bold", color=AFTER, transform=ax.transAxes)
        mark = "" if ok is None else (" ✓" if ok else " ≠")
        ax.text(0.90, y, (fmt(target) if target is not None else "—") + mark, fontsize=11.5,
                color=GOOD if ok else (OFF if ok is False else INK2), transform=ax.transAxes)
        ax.plot([0, 1], [y - 0.012, y - 0.012], color=GRID, lw=0.8, transform=ax.transAxes)
    return y - 0.05


def main(folder, commit):
    before, before_rows = load(folder, "antes")
    after, after_rows = load(folder, "despues")

    plt.rcParams["font.family"] = ["Segoe UI", "Segoe UI Symbol"]
    fig = plt.figure(figsize=(17, 12.2), dpi=110, facecolor="white")
    fig.text(0.035, 0.955, "Moverse, saltar y actuar (MB.3): antes y después", fontsize=24, weight="bold", color=INK)
    fig.text(0.035, 0.925, "El movimiento se midió jugando la build: el personaje hace las mismas pruebas antes y después "
             "y se anota su posición 30 veces por segundo. Los tiempos de las acciones salen de los datos del juego.",
             fontsize=12, color=INK2)

    table = fig.add_axes([0.035, 0.03, 0.50, 0.87])
    table.axis("off")
    rows = []
    for key, what, unit, target, digits in MOVEMENT:
        f = (lambda u, d: (lambda v: num(v, u, d)))(unit, digits)
        rows.append((what, before.get(key), after.get(key), target, f))
    y = draw_table(table, "Movimiento (medido jugando)", rows, 0.99)

    data_before = {}
    data_after = {}
    rows = []
    for path, field, what, target in ACTIONS:
        if path not in data_before:
            data_before[path] = asset_values(DATA + path, commit)
            data_after[path] = asset_values(DATA + path)
        b = data_before[path].get(field)
        if b is None and field == "GrayFadeSeconds":
            b = 0.6  # antes estaba fijo en el código (CustodyController)
        a = data_after[path].get(field)
        unit = "" if "m/s" in what else " s"
        rows.append((what, b, a, target, (lambda u: (lambda v: num(v, u, 2) if v is not None else "todo junto"))(unit)))
    draw_table(table, "Acciones (datos del juego)", rows, y)

    # Salto: altura en el tiempo, quieto.
    ax = fig.add_axes([0.60, 0.56, 0.37, 0.32])
    for rows_, color, label in ((before_rows, BEFORE, "Antes"), (after_rows, AFTER, "Después")):
        jump = rows_["salto"]
        base = jump[0]["y"]
        ax.plot([r["t"] - 0.5 for r in jump], [r["y"] - base for r in jump], color=color, lw=2.6, label=label)
    ax.set_xlim(-0.1, 0.9)
    ax.set_ylim(-0.02, 1.0)
    ax.set_title("Salto quieto: altura de los pies (m) en el tiempo (s)", fontsize=13, color=INK, loc="left")
    style(ax)
    ax.legend(frameon=False, fontsize=11)

    # Velocidad en el tiempo: arrancar dándose vuelta y agachado.
    ax = fig.add_axes([0.60, 0.10, 0.37, 0.32])
    for rows_, color, label in ((before_rows, BEFORE, "Antes"), (after_rows, AFTER, "Después")):
        ax.plot([r["t"] for r in rows_["vuelta"]], [r["velocidad"] for r in rows_["vuelta"]], color=color, lw=2.6,
                label=label + ": arrancar dándose vuelta")
        ax.plot([r["t"] - 0.4 for r in rows_["agachado"]], [r["velocidad"] for r in rows_["agachado"]], color=color,
                lw=2.0, ls="--", label=label + ": agachado")
    ax.set_xlim(0, 2.5)
    ax.set_ylim(0, 5)
    ax.set_title("Velocidad (m/s) desde que aprieta W (s)", fontsize=13, color=INK, loc="left")
    style(ax)
    ax.legend(frameon=False, fontsize=10, loc="lower right")

    out = os.path.join(folder, "hoja.png")
    fig.savefig(out, facecolor="white")
    print("Hoja:", out)


def style(ax):
    ax.grid(color=GRID, lw=0.8)
    for side in ("top", "right"):
        ax.spines[side].set_visible(False)
    ax.tick_params(colors=INK2, labelsize=10)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else "0974de1")
