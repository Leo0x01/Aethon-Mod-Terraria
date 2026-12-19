# v6236 — simula la ley de la sala (JugadorPresoDelDefinitivo.SujetarEnLaSala)
# para un muñeco que quedó FUERA del muro derecho, y calcula los números que
# el banco del arnés y los documentos van a citar (nada a mano).
import math

RESPIRO = 72.0
TIRON, SUELDO, TECHO = 0.20, 8.0, 64.0
EMPUJON = 2.0


def sujeta(x, vx, ancla_x, mitad_x):
    """Una llamada a la regla con el muñeco a la altura del ancla."""
    minx = ancla_x - mitad_x + RESPIRO
    maxx = ancla_x + mitad_x - RESPIRO
    fuera = minx - x if x < minx else (x - maxx if x > maxx else 0.0)
    if fuera <= 0:
        return x, vx, "nada"
    allende = max(0.0, fuera - RESPIRO)
    if allende > 0:
        paso = min(max(allende * TIRON + SUELDO, SUELDO), TECHO)
        x -= paso
        vx *= 0.5
        return x, vx, "tiron"
    clavado = min(max(x, minx), maxx)
    x = clavado
    if x == maxx and fuera > 0:
        vx = min(vx, 0.0)
        x -= EMPUJON
    return x, vx, "muro"


def corre(x0, vx0, ancla_x, mitad_x, tope=80):
    x, vx = x0, vx0
    tramos = []
    for t in range(tope):
        x2, vx2, modo = sujeta(x, vx, ancla_x, mitad_x)
        tramos.append((t + 1, modo, round(x2 - x, 3), vx2))
        x, vx = x2, vx2
        if modo == "muro":
            return t + 1, x, vx, tramos
    return None, x, vx, tramos


for lejos in (80.0, 200.0, 400.0, 700.0, 1200.0, 2000.0):
    ancla, mitad = 10000.0, 820.0
    x0 = ancla + mitad + lejos
    ticks, xf, vf, tramos = corre(x0, 16.0, ancla, mitad)
    print(f"a {lejos:>6.0f} px del muro: entra en {ticks} t · queda a x = ancla+mitad{xf - ancla - mitad:+.0f} · velocidad {vf:g}")
    if lejos == 700.0:
        print("   tramos:", tramos[:3], "...", tramos[-2:])

# la primera llamada desde 700 px: el techo del tirón
x, vx, modo = sujeta(10000 + 820 + 700, 16.0, 10000, 820)
print("primera llamada desde 700 px:", modo, "paso", 820 + 700 - (x - 10000), "velocidad", vx)

# el alcance de la sala contra el tamaño de la sala
print("alcance 2600 px · sala 820×460: del ancla al muro más lejos (esquina) =",
      round(math.hypot(820, 460), 1), "px · sobra", round(2600 - math.hypot(820, 460), 1), "px")

# la sala en pantalla (1080p y 1440p, zoom 1)
for w, h in ((1920, 1080), (2560, 1440), (3840, 2160)):
    mx = min(max(w * 0.5 * 0.84, 820), 1000)
    my = min(max(h * 0.5 * 0.84, 460), 560)
    print(f"{w}x{h}: semilados {mx:.0f}×{my:.0f} · muros a {w / 2 - mx:.0f} px del borde lateral y {h / 2 - my:.0f} px del superior")

# el plasma de la estela con el shader intacto (tonoBase y tonoVena del .fx)
c = (255 / 255, 240 / 255, 60 / 255)
base = tuple(round(v * k, 3) for v, k in zip(c, (0.42, 0.30, 0.72)))
vena = tuple(round(min(1.0, v * k + s), 3) for v, k, s in zip(c, (1.60, 0.38, 0.75), (0.22, 0.02, 0.04)))
print("Plasma (255,240,60) → tonoBase", base, "· tonoVena", vena)

# el semiancho del muro y de su bruma
print("muro: semiancho del cuerpo", round(3500 * 0.011 * 1.1, 1), "px · bruma", round(3500 * 0.011 * 1.1 * 4.2), "px")

# las capas del muro y de la estela (semiancho en px con tamaño pleno)
BASE = 3500 * 1.1
for nombre, ancho, capas in (("muro", 0.011, {"bruma": 4.2, "resplandor": 2.6, "resplandor2": 1.8, "alma": 1.0, "núcleo": 0.3}),
                             ("estela", 0.16, {"bruma": 3.6, "resplandor": 2.5, "resplandor2": 1.9, "alma": 0.96, "núcleo": 0.28, "perlin": 1.0})):
    print(nombre + ":", " · ".join(f"{k} {v * ancho * BASE:.0f} px" for k, v in capas.items()))
print("el muro viejo (Ancho 0,16) era", round(0.16 / 0.011, 1), "veces más grueso que el de ahora")
print("el largo de cada muro en el servidor: arriba/abajo", 2 * 820 + 2 * 43, "px · derecha/izquierda", 2 * 460 + 2 * 43, "px")
print("el jugador pegado al muro: su centro queda a", 72 + 2, "px del eje · la silueta hiere hasta", round(3500 * 0.011 * 1.18 + 21, 1), "px (45 px en el pulso + su radio)")
