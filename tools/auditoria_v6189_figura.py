#!/usr/bin/env python3
# Figura 1 del informe de auditoría: daño mágico / invocación (+ %) y crítico / penetración (%) frente al nivel 1–5000.
# Lee el JSON generado por auditoria_estadisticas_v6189.py y guarda un PNG en mod/tools/.
import json
import numpy as np
import matplotlib
matplotlib.use("Agg")
import matplotlib.font_manager as fm
import matplotlib.pyplot as plt

for f in ("DejaVuSans.ttf", "DejaVuSans-Bold.ttf"):
    fm.fontManager.addfont("/usr/share/fonts/truetype/dejavu/" + f)
plt.rcParams["font.sans-serif"] = ["DejaVu Sans", "Liberation Sans"]
plt.rcParams["axes.unicode_minus"] = False

ENTRADA = "/home/z/my-project/scripts/auditoria_v6189_datos.json"
SALIDA = "/home/z/my-project/mod/tools/auditoria_v6189_figura1.png"

D = json.load(open(ENTRADA, encoding="utf-8"))
F = D["filas"]
niv = np.arange(1, len(F) + 1)


def col(k):
    return np.array([f[k] for f in F], dtype=float)


sat = {s["estadistica"]: s for s in D["saturaciones"]}
c1, c2, c3, c4 = "#529286", "#1B2A4A", "#E07A5F", "#8E6C8A"

fig, (ax1, ax2) = plt.subplots(2, 1, figsize=(10, 6.8), sharex=True, constrained_layout=True)

ax1.plot(niv, col("pct_magico"), color=c1, lw=2, label="Daño mágico + (%)")
ax1.plot(niv, col("pct_invocacion"), color=c2, lw=2, label="Daño de invocación + (%)")
ax1.set_ylabel("Aumento acumulado (%)")
ax1.set_ylim(bottom=0)
ax1.set_title("A) Daño mágico y de invocación: suben en cada nivel, sin tope hasta el nivel 5000",
              loc="left", fontsize=11, fontweight="bold")

ax2.plot(niv, col("crit_total"), color=c3, lw=2, label="Crítico mágico + (%)")
ax2.plot(niv, col("penetracion"), color=c4, lw=2, label="Penetración de armadura (%)")
ax2.set_ylabel("Porcentaje")
ax2.set_ylim(0, 135)
ax2.set_title("B) Crítico y penetración: se saturan pronto y ya no cambian",
              loc="left", fontsize=11, fontweight="bold")
n_crit, n_pen = sat["crit_total"]["nivel"], sat["penetracion"]["nivel"]
ax2.axvline(n_crit, color="#9AA6B2", ls="--", lw=1)
ax2.axvline(n_pen, color="#9AA6B2", ls="--", lw=1)
ax2.annotate(f"Crítico al tope ({sat['crit_total']['tope']:.0f} %)\nen el nivel {n_crit}",
             xy=(n_crit, 95), xytext=(n_crit * 1.6, 60), fontsize=8.5, color="#4A5560",
             arrowprops=dict(arrowstyle="-", color="#9AA6B2", lw=0.8))
ax2.annotate(f"Penetración al tope ({sat['penetracion']['tope']:.0f} %)\nen el nivel {n_pen}",
             xy=(n_pen, 52), xytext=(n_pen * 0.22, 78), fontsize=8.5, color="#4A5560",
             arrowprops=dict(arrowstyle="-", color="#9AA6B2", lw=0.8))

ax2.set_xscale("log")
xt = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000]
ax2.set_xticks(xt)
ax2.set_xticklabels([str(x) for x in xt], fontsize=8.5)
ax2.minorticks_off()
ax2.set_xlabel("Nivel del grimorio (escala logarítmica)")

for ax in (ax1, ax2):
    ax.grid(True, which="major", color="#DDE3E1", lw=0.8)
    ax.legend(loc="upper left", frameon=False, fontsize=9)
    ax.spines[["top", "right"]].set_visible(False)
    ax.tick_params(labelsize=9)

fig.savefig(SALIDA, dpi=200)
print("OK figura ->", SALIDA)
