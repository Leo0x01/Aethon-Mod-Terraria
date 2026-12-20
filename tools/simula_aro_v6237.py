#!/usr/bin/env python3
# v6.237 — las cuentas del documento técnico del ataque definitivo:
# la línea de tiempo de las diez fases, las ondas y la bruma del grito, el
# nacimiento del aro y la ley del aro simulada tick a tick (la regla de
# JugadorPresoDelDefinitivo, escrita otra vez aquí a mano).
import math

# ── LAS FASES (AethonSelladoDefinitivo.cs) ─────────────────────────────────
FASES = [
    ("Atracción", 150), ("Grito", 150), ("Ojos", 150), ("Cubo", 370),
    ("Dodecaedro", 190), ("Icosaedro", 295), ("Explosión", 150), ("Cámara", 45),
    ("Grimorio", 210), ("Aturdido", 120),
]
t = 0
print("LA LÍNEA DE TIEMPO")
total = 0
for nombre, d in FASES:
    print(f"  {nombre:12s} {t:4d} – {t + d - 1:4d} · {d:3d} t · {d / 60:.3f} s")
    t += d
    total += d
print(f"  TOTAL {total} t = {total / 60:.1f} s")

# ── EL GRITO ────────────────────────────────────────────────────────────────
RADIO, ALCANCE, TERMINA = 2000.0, 2600.0, 110
print("\nEL GRITO")
print(f"  el frente de bruma corre {ALCANCE / TERMINA:.4f} px por tick")
print(f"  pasa por el radio del aro en el tick {RADIO / (ALCANCE / TERMINA):.2f} (constante: 85)")
for tick in (85, 100, 115):
    print(f"  presencia del aro en el tick {tick}: {(tick - 85) / 30 * ((tick - 85) / 30) * (3 - 2 * (tick - 85) / 30):.2f}")
print(f"  cada onda cruza el aro en {RADIO / 60:.1f} ticks y llega a {ALCANCE} px en {ALCANCE / 60:.1f} ticks")
for k in range(3):
    nace = 10 + 30 * k
    print(f"  onda {k + 1}: nace en el tick {nace}, cruza el aro en el {nace + RADIO / 60:.1f}, muere en el {nace + ALCANCE / 60:.1f}")
print(f"  la vida 11 menos 11 es 0 → la onda hace 0; la vida 12 menos 11 es 1 → nunca mata")

# ── LA IRA FUNDIDA ──────────────────────────────────────────────────────────
print("\nLA IRA DEL UNIVERSO")
print(f"  conducto 6000 px · hiere hasta el 76 %: {6000 * 0.76:.0f} px = {6000 * 0.76 / RADIO:.2f} veces el radio del aro")
print(f"  cono de colisión: semiangulo 0,28 rad = {math.degrees(0.28):.1f}° (el conducto dibuja {math.degrees(0.85):.1f}° a cada lado)")

# ── LOS OJOS ────────────────────────────────────────────────────────────────
print("\nLOS OJOS")
print(f"  órbita de la geometría 180 px · circunradio del cubo 122,8 px · margen {180 - 122.8:.1f} px")
carga, laser_largo, laser_corto = 60, 150, 45
ventanas = {"cubo": [(70, laser_largo), (250, laser_corto)], "dodecaedro": [(70, laser_corto)], "icosaedro": [(70, laser_largo)]}
for figura, lista in ventanas.items():
    trozos = sorted((e - 40, e - 40 + carga + l) for e, l in lista)
    desde, hasta = trozos[0][0], trozos[0][1]
    for a, b in trozos[1:]:
        desde, hasta = min(desde, a), max(hasta, b)
    print(f"  {figura:11s}: carga de los ojos desde el tick {desde} hasta el {hasta} = {hasta - desde} ticks")

# ── LA LEY DEL ARO (JugadorPresoDelDefinitivo.SujetarEnElAro, a mano) ──────
RESPIRO, TIRON, SUELO, TECHO, EMPUJON, ALCANCE_LEY = 72.0, 0.20, 8.0, 64.0, 2.0, 2600.0


def llama(distancia, velocidad_fuera=16.0):
    """Una llamada a la ley: devuelve la nueva distancia al ancla."""
    if distancia <= RADIO - RESPIRO:
        return distancia
    if distancia > RADIO:
        paso = min(max((distancia - RADIO) * TIRON + SUELO, SUELO), TECHO)
        return distancia - paso
    clavo = RADIO - RESPIRO
    nueva = distancia - (distancia - clavo)
    if velocidad_fuera > 0:
        nueva -= EMPUJON
    return nueva


print("\nLA LEY DEL ARO (una simulación de la regla, llamada a llamada)")
print(f"  {'PX FUERA DEL ARO':>17s} {'ENTRA':>7s} {'CLAVADO':>9s} {'QUEDA A':>16s}")
for fuera in (80, 200, 400, 596, 700, 1200):
    d = RADIO + fuera
    n = 0
    while d > RADIO and n < 200:
        d = llama(d)
        n += 1
    entra = n
    while d > RADIO - RESPIRO + 0.01 and n < 200:
        d = llama(d)
        n += 1
    print(f"  {fuera:17d} {entra:7d} {n:9d} {d:10.1f} px del ancla")
print(f"  el alcance de la ley es {ALCANCE_LEY:.0f} px del ancla: a {ALCANCE_LEY - RADIO:.0f} px fuera del aro todavía agarra")
