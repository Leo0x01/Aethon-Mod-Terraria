#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_sombras_v6191.py — N7 · LAS SOMBRAS DE LA PÁGINA DEL DESPERTAR: LA PUERTA Y EL ATAQUE.

La letra del dueño (v6.191): «las Sombras de la página del despertar 119 y 120 no
aparecen mejora sus probabilidades a 5% por cada ataque y recordar como debe ser su
animacion y daño de ataque, ademas revisa si tienen algun bug, ya que no aparecen».

Espejo en Python de lo que hace el juego, con las constantes LEÍDAS del .cs (nunca
copiadas a mano):
  A. LA PUERTA (GrimoireEternal.Shoot + DespertarGrimorio.ProbabilidadSombra):
     cada ataque del grimorio (uno cada useTime ticks) tira el dado SI la puerta
     está armada; al nacer la manada arranca la cuarentena. Se compara la v6.190
     (3 % en el 119 · 5 % en el 120 · 36.300 ticks de cerradura) con la v6.191.
  B. EL ATAQUE (SombraPaginaProjectile.PasoDelBrazo · GolpeFijoDeLaSombra ·
     TajoDelLatigazo): la manada es UN ataque — el primer brazo reparte el 2 % fijo
     cada 60 t a todo enemigo a ≤260 px y todos los brazos rematan con el latigazo;
     un mismo enemigo nunca cobra dos veces en el mismo segundo.
  C. El espejo geométrico de la cadena (sim_sombra_brazos_v6189.py) sigue verde.

Uso: python tools/sim_sombras_v6191.py   (sale 0 si TODO pasa)
"""
import importlib.util
import math
import os
import random
import re
import subprocess
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CS_SOMBRA = os.path.join(RAIZ, "AethonMod/Content/Projectiles/Sombras/SombraPaginaProjectile.cs")
CS_DESPERTAR = os.path.join(RAIZ, "AethonMod/Content/Systems/DespertarGrimorio.cs")
CS_GRIMORIO = os.path.join(RAIZ, "AethonMod/Content/Weapons/GrimoireEternal.cs")
CS_ALMA = os.path.join(RAIZ, "AethonMod/Content/Globals/AlmaEternoGlobalItem.cs")


def fuente(ruta):
    with open(ruta, encoding="utf-8") as f:
        return f.read()


# --- el espejo geométrico de la v6.189 (la MISMA cadena: no se duplica) ---
_especificacion = importlib.util.spec_from_file_location(
    "espejo_brazos", os.path.join(RAIZ, "tools/sim_sombra_brazos_v6189.py"))
espejo = importlib.util.module_from_spec(_especificacion)
_especificacion.loader.exec_module(espejo)
Brazo = espejo.Brazo
NODOS, ALCANCE = espejo.NODOS, espejo.ALCANCE
VUELTA_MIN, VUELTA_RANGO = espejo.V_MIN, espejo.V_RANGO

# --- las constantes nuevas, LEÍDAS del .cs ---
PULSO_CADA = espejo.const("PulsoCadaTicks", int)
RADIO_PULSO = espejo.const("RadioPulso")
PORCENTAJE = espejo.const("PorcentajePulso")
ANCHO_TAJO = espejo.const("AnchoTajo")
ESTELA = espejo.const("EstelaLatigoTicks", int)

_m = re.search(r"ProbabilidadSombra\(int despertar\)\s*=>\s*despertar >= (\d+) \? ([0-9.]+)f : 0f;",
               fuente(CS_DESPERTAR))
assert _m, "ProbabilidadSombra no tiene la forma esperada en el .cs"
UMBRAL_SOMBRA, PROB_SOMBRA = int(_m.group(1)), float(_m.group(2))

_m = re.search(r"QuemaduraDelVacio\(int despertar\) => despertar >= (\d+);", fuente(CS_DESPERTAR))
assert _m, "QuemaduraDelVacio no tiene la forma esperada en el .cs"
UMBRAL_QUEMADURA = int(_m.group(1))

_m = re.search(r"CuarentenaSombraTicks = ([^;]+);", fuente(CS_GRIMORIO))
assert _m and re.fullmatch(r"[\d\s+]+", _m.group(1)), "CuarentenaSombraTicks no es una suma de ticks"
CUARENTENA = sum(int(x) for x in re.findall(r"\d+", _m.group(1)))
CUARENTENA_VIEJA = 300 + 36000          # la v6.188-v6.190 (la letra vieja: 10 minutos)

USE_TIME = int(re.search(r"Item\.useTime = (\d+);", fuente(CS_GRIMORIO)).group(1))
VIDA = 300                               # los 5 s de la casa (GrimoireEternal.Shoot: vidaSombras = 300)
RELOJ_BASE = 1_000_000                   # Main.GameUpdateCount al nacer la manada (cualquiera sirve)

# la v6.190, para la comparación (la letra vieja: «119 → 3 % · 120 → 5 %»)
PROB_VIEJA = {119: 0.03, 120: 0.05}
assert re.search(r"System\.Math\.Min\(\s*Content\.Weapons\.GrimoireEternal\.CuarentenaSombraTicks",
                 fuente(CS_ALMA)), "el recorte del save viejo no está en AlmaEternoGlobalItem"


# =====================================================================
#  A. LA PUERTA
# =====================================================================
def puerta(prob, cuarentena, ticks, rng):
    """El Shoot tick a tick: la cuarentena baja UNO por tick (UpdateInventory) y
    cada ataque (uno cada USE_TIME ticks) tira el dado si el remanente está en 0."""
    restante, proximo_ataque = 0, 1
    ataques = apariciones = 0
    primer = None
    for t in range(1, ticks + 1):
        if restante > 0:
            restante -= 1
        if t >= proximo_ataque:
            ataques += 1
            proximo_ataque = t + USE_TIME
            if restante == 0 and rng.random() < prob:
                apariciones += 1
                if primer is None:
                    primer = t
                restante = cuarentena          # la manada nació: se arma la cuarentena
    return {"ataques": ataques, "apariciones": apariciones, "primer": primer}


def disparo(nacidos, dado_pasa, restante_antes):
    """GrimoireEternal.Shoot, rama de la sombra (v6.191): la cuarentena SOLO se arma si
    nació AL MENOS un brazo; con cero, el disparo sigue con la estrella."""
    if restante_antes > 0 or not dado_pasa:
        return {"cuarentena": restante_antes, "estrella": True, "manada": 0}
    if nacidos > 0:
        return {"cuarentena": CUARENTENA, "estrella": False, "manada": nacidos}
    return {"cuarentena": 0, "estrella": True, "manada": 0}   # motor lleno: nada se pierde


# =====================================================================
#  B. EL ATAQUE
# =====================================================================
def seg_caja(a, b, caja):
    """Distancia entre el segmento a→b y la caja (x, y, an, al). El criterio de
    Collision.CheckAABBvLineCollision: toca si la distancia ≤ lineWidth/2."""
    def punto_caja(p):
        dx = max(caja[0] - p[0], 0.0, p[0] - (caja[0] + caja[2]))
        dy = max(caja[1] - p[1], 0.0, p[1] - (caja[1] + caja[3]))
        return math.hypot(dx, dy)

    def punto_seg(p):
        ax, ay = a
        dx, dy = b[0] - ax, b[1] - ay
        l2 = dx * dx + dy * dy
        if l2 < 1e-9:
            return math.hypot(p[0] - ax, p[1] - ay)
        k = max(0.0, min(1.0, ((p[0] - ax) * dx + (p[1] - ay) * dy) / l2))
        return math.hypot(p[0] - (ax + k * dx), p[1] - (ay + k * dy))

    if punto_caja(a) == 0.0 or punto_caja(b) == 0.0:
        return 0.0
    d = min(punto_caja(a), punto_caja(b))
    for esquina in ((caja[0], caja[1]), (caja[0] + caja[2], caja[1]),
                    (caja[0], caja[1] + caja[3]), (caja[0] + caja[2], caja[1] + caja[3])):
        d = min(d, punto_seg(esquina))
    return d


class Enemigo:
    def __init__(self, nombre, centro, an, al, vida_max, entra_en=1):
        self.nombre, self.centro, self.an, self.al = nombre, centro, an, al
        self.vida_max, self.entra_en = vida_max, entra_en
        self.golpes = []          # los ticks de cada golpe fijo
        self.dano = 0
        self.vida = vida_max

    @property
    def caja(self):
        return (self.centro[0] - self.an / 2, self.centro[1] - self.al / 2, self.an, self.al)


def atacar(N, enemigos, semilla, despertar=120, direccion=1, capturar_en=None):
    """Los 300 ticks de una manada. Espejo del orden del .cs: brazo a brazo, primero
    el pulso de zona (solo el brazo 0), después su latigazo. Devuelve brazos, el
    número de latigazos, la quemadura y (si se pide) la geometría en un tick."""
    pos = (0.0, 0.0)
    brazos = [Brazo(i, N, semilla, pos) for i in range(N)]
    for b in brazos:
        b.tick_anio = 0
    reloj = {}                      # GolpeFijoDeLaSombra._pulsoManada: enemigo → último tick de juego
    quemadura_hasta = {id(e): 0 for e in enemigos}
    latigazos, escena = 0, None
    previos = [False] * N
    for t in range(1, VIDA + 1):
        hombro = (pos[0] - 14.0, pos[1] - 10.0)
        vivos = [e for e in enemigos if t >= e.entra_en]
        # PresaMasCercana: el enemigo más cercano al JUGADOR dentro de 600 px
        presa = None
        if vivos:
            mejor = min(vivos, key=lambda e: math.hypot(e.centro[0] - pos[0], e.centro[1] - pos[1]))
            if math.hypot(mejor.centro[0] - pos[0], mejor.centro[1] - pos[1]) <= ALCANCE:
                presa = mejor

        def golpe(e, t=t, vivos=vivos):
            ahora = RELOJ_BASE + t
            ultimo = reloj.get(id(e))
            if ultimo is not None and ahora - ultimo < PULSO_CADA:
                return                              # ya cobró este segundo
            reloj[id(e)] = ahora
            dmg = max(1, int(e.vida_max * PORCENTAJE))
            e.golpes.append(t)
            e.dano += dmg
            e.vida = max(0, e.vida - dmg)
            if despertar >= UMBRAL_QUEMADURA:
                quemadura_hasta[id(e)] = t + 600

        for b in brazos:
            b.presa = presa.centro if presa is not None else None
            b.paso(t, pos, hombro, direccion)
            latigazos += int(b.latiga and not previos[b.i])
            previos[b.i] = b.latiga
            b.tick_anio += 1
            if b.i == 0 and b.tick_anio >= PULSO_CADA:
                b.tick_anio = 0
                for e in vivos:
                    if math.hypot(e.centro[0] - hombro[0], e.centro[1] - hombro[1]) <= RADIO_PULSO:
                        golpe(e)
            if b.latiga:
                for e in vivos:
                    caja = e.caja
                    for k in range(1, NODOS):
                        if seg_caja(b.nodo[k - 1], b.nodo[k], caja) <= ANCHO_TAJO / 2:
                            golpe(e)
                            break
        if t == capturar_en:
            escena = ([list(b.nodo) for b in brazos], pos, [b.latiga for b in brazos], list(hombro))
    return {"brazos": brazos, "latigazos": latigazos, "quemadura": quemadura_hasta, "pos": pos, "escena": escena}


def mapa_ascii(escena, enemigos, semilla):
    """1 carácter = 20 px · @ = jugador · 0-5 = cuerpo del brazo · * = garra · E = enemigo."""
    nodos, pos, latiga, hombro = escena
    filas = []
    for yy in range(-140, 141, 20):
        linea = ""
        for xx in range(-120, 461, 20):
            c = "."
            for e in enemigos:
                cx0, cy0, an, al = e.caja
                if cx0 <= xx + 10 <= cx0 + an and cy0 <= yy + 10 <= cy0 + al:
                    c = "E"
            for i, ns in enumerate(nodos):
                for k, (nx, ny) in enumerate(ns):
                    if abs(nx - (xx + 10)) <= 12 and abs(ny - (yy + 10)) <= 12:
                        c = "*" if k == NODOS - 1 else str(i)
            if abs(pos[0] - (xx + 10)) <= 12 and abs(pos[1] - (yy + 10)) <= 12:
                c = "@"
            linea += c
        filas.append(linea)
    return "\n".join(filas)


# =====================================================================
OK = True


def chk(cond, texto):
    global OK
    OK = OK and bool(cond)
    print(("  ✔ " if cond else "  ✘ ") + texto)


def huecos(golpes):
    return [b - a for a, b in zip(golpes, golpes[1:])]


def main():
    print("=== N7 · LAS SOMBRAS DEL DESPERTAR — LA PUERTA Y EL ATAQUE (v6.191) ===")
    print(f"constantes leídas del .cs: prob={PROB_SOMBRA:.2f} desde el despertar {UMBRAL_SOMBRA} · "
          f"cuarentena={CUARENTENA} t ({CUARENTENA / 60:.0f} s) · vida={VIDA} t · useTime={USE_TIME} · "
          f"pulso cada {PULSO_CADA} t = {PORCENTAJE:.0%} de la vida máxima a ≤{RADIO_PULSO:.0f} px · "
          f"tajo {ANCHO_TAJO:.0f} px · vuelta del latigazo {VUELTA_MIN}-{VUELTA_MIN + VUELTA_RANGO} t · estela {ESTELA} t")

    # ---------------- A. LA PUERTA ----------------
    print("\n--- A. LA PUERTA: «5 % por cada ataque» ------------------------------")
    chk(UMBRAL_SOMBRA == 119 and abs(PROB_SOMBRA - 0.05) < 1e-9,
        f"(A1) la tabla da 5 % desde el 119 (el 119 se quedaba en el 3 %) — leído: ≥{UMBRAL_SOMBRA} → {PROB_SOMBRA:.0%}")
    chk(CUARENTENA == VIDA + 60,
        f"(A2) la cuarentena es la vida de los brazos + 60 t: {CUARENTENA} t = {CUARENTENA / 60:.0f} s "
        f"(antes {CUARENTENA_VIEJA} t = {CUARENTENA_VIEJA / 3600:.1f} min)")
    rng = random.Random(191)
    sacadas = sum(rng.random() < PROB_SOMBRA for _ in range(1000))
    chk(40 <= sacadas <= 60, f"(A3) 1.000 ataques al 5 % sin cuarentena → {sacadas} apariciones (esperado 50)")
    p20 = 1 - (1 - PROB_SOMBRA) ** 20
    print(f"      la media: una aparición cada {1 / PROB_SOMBRA:.0f} ataques = {20 * USE_TIME / 60:.1f} s de ataque; "
          f"P(al menos una en 20 ataques) = {p20:.1%}")
    nuevo = {d: puerta(PROB_SOMBRA, CUARENTENA, 36000, random.Random(d)) for d in (119, 120)}
    viejo = {d: puerta(PROB_VIEJA[d], CUARENTENA_VIEJA, 36000, random.Random(1000 + d)) for d in (119, 120)}
    for d in (119, 120):
        print(f"      10 MINUTOS atacando sin parar ({nuevo[d]['ataques']} ataques) · despertar {d}:  "
              f"v6.190 → {viejo[d]['apariciones']} aparición(es) (la 1ª en el tick {viejo[d]['primer']}, luego "
              f"{CUARENTENA_VIEJA / 3600:.0f} min de cerradura)  ·  v6.191 → {nuevo[d]['apariciones']} "
              f"apariciones (la 1ª en el tick {nuevo[d]['primer']})")
    chk(nuevo[119]["apariciones"] >= 30 and nuevo[120]["apariciones"] >= 30,
        f"(A4) en 10 min de ataque continuo salen ≥ 30 veces: 119 → {nuevo[119]['apariciones']} · 120 → {nuevo[120]['apariciones']}")
    chk(viejo[119]["apariciones"] <= 2 and viejo[120]["apariciones"] <= 2,
        f"(A5) …frente a {viejo[119]['apariciones']} (al 119) y {viejo[120]['apariciones']} (al 120) de la v6.190: el «no aparecen» era la cerradura")
    m = disparo(nacidos=0, dado_pasa=True, restante_antes=0)
    chk(m["cuarentena"] == 0 and m["estrella"] and m["manada"] == 0,
        "(A6) motor lleno (0 brazos nacidos): NO se arma la cuarentena y el disparo sigue con la estrella (antes: la cerradura entera y un clic perdido)")
    m = disparo(nacidos=4, dado_pasa=True, restante_antes=0)
    chk(m["cuarentena"] == CUARENTENA and not m["estrella"] and m["manada"] == 4,
        f"(A7) manada nacida (4 brazos): cuarentena {m['cuarentena']} t y el disparo es de la sombra")
    m = disparo(nacidos=6, dado_pasa=True, restante_antes=120)
    chk(m["cuarentena"] == 120 and m["estrella"],
        "(A8) con la puerta cerrada (remanente 120) el dado no se tira: sale la estrella")
    recorte = min(CUARENTENA_VIEJA, CUARENTENA)
    chk(recorte == CUARENTENA,
        f"(A9) un .plr de la v6.190 trae {CUARENTENA_VIEJA} t → al cargar queda en {recorte} t: se salta "
        f"{(CUARENTENA_VIEJA - recorte) / 60:.0f} s de cerradura vieja")

    # ---------------- B. EL ATAQUE ----------------
    print("\n--- B. EL ATAQUE: «5 segundos · daño fijo cada segundo · el 2 % de la vida máxima» ---")
    jefe = Enemigo("jefe a 150 px (caja 80×80, 100.000 de vida)", (150.0, 0.0), 80, 80, 100_000)
    r = atacar(4, [jefe], semilla=424242, despertar=119)
    h = huecos(jefe.golpes)
    # El invariante de verdad (vale para zona, latigazo o los dos a la vez): el primer
    # golpe no llega antes del primer latigazo (t ≥ 20), ninguno a menos de 60 t del
    # anterior → como mucho 5 en 300 t = el 10 % de la vida máxima por aparición.
    chk(len(jefe.golpes) == 5 and jefe.golpes[0] >= 20 and all(g >= PULSO_CADA for g in h)
        and jefe.dano == 5 * int(jefe.vida_max * PORCENTAJE),
        f"(B1) 119 · 4 brazos · jefe a 150 px: {len(jefe.golpes)} golpes en los ticks {jefe.golpes} = "
        f"{jefe.dano / jefe.vida_max:.0%} de su vida máxima ({jefe.dano} de daño fijo): la manada entera hace EL 2 % por segundo")
    chk(r["latigazos"] >= 8,
        f"(B2) los 4 brazos latigaron {r['latigazos']} veces en los 300 t (el brazo SE VE atacar)")
    print(f"      (la v6.190 daba a CADA brazo su propio 2 %/s: 4 brazos → {4 * 5 * 0.02:.0%} por aparición en el 119, "
          f"{6 * 5 * 0.02:.0%} en el 120 — y el latigazo no dañaba)")
    quem = r["quemadura"][id(jefe)]
    chk(UMBRAL_QUEMADURA == 118 and quem == jefe.golpes[-1] + 600,
        f"(B3) el 119 también aplica la quemadura del vacío (la regla del {UMBRAL_QUEMADURA}: TODO quema): "
        f"600 t después del último golpe (hasta el tick {quem})")

    jefe120 = Enemigo("jefe a 150 px (120)", (150.0, 0.0), 80, 80, 100_000)
    r = atacar(6, [jefe120], semilla=777, despertar=120)
    h = huecos(jefe120.golpes)
    chk(len(jefe120.golpes) == 5 and all(g >= PULSO_CADA for g in h),
        f"(B4) 120 · 6 brazos ({r['latigazos']} latigazos): SIGUEN siendo 5 golpes en los ticks {jefe120.golpes} = "
        f"{jefe120.dano / jefe120.vida_max:.0%} — seis brazos no multiplican el 2 %")

    lejos = Enemigo("enemigo a 380 px (caja 40×40)", (380.0, 0.0), 40, 40, 10_000)
    r = atacar(4, [lejos], semilla=424242, despertar=120, direccion=1)
    h = huecos(lejos.golpes)
    chk(3 <= len(lejos.golpes) <= 5 and all(g >= PULSO_CADA for g in h),
        f"(B5) enemigo a 380 px (fuera de la zona de 260 px): {len(lejos.golpes)} golpes por el LATIGAZO en los ticks "
        f"{lejos.golpes} = {lejos.dano / lejos.vida_max:.0%} (antes: el brazo lo atravesaba sin tocarlo)")
    manada = Enemigo("enemigo a 380 px, 6 brazos encima", (380.0, 0.0), 40, 40, 10_000)
    r = atacar(6, [manada], semilla=31337, despertar=120, direccion=1)
    h = huecos(manada.golpes)
    chk(all(g >= PULSO_CADA for g in h) and manada.dano / manada.vida_max <= 5 * PORCENTAJE + 1e-9,
        f"(B6) 6 brazos latigando al mismo ({r['latigazos']} latigazos): {len(manada.golpes)} golpes, "
        f"mínimo {min(h) if h else '-'} t entre golpe y golpe (≥ {PULSO_CADA}): jamás dos veces en el mismo segundo · "
        f"total {manada.dano / manada.vida_max:.0%} ≤ 10 %")

    tardio = Enemigo("enemigo que entra en la zona en el tick 200", (150.0, 0.0), 80, 80, 50_000, entra_en=200)
    atacar(4, [tardio], semilla=555, despertar=119)
    h = huecos(tardio.golpes)
    chk(len(tardio.golpes) == 2 and tardio.golpes[0] >= 200 and all(g >= PULSO_CADA for g in h),
        f"(B7) un enemigo que entra en la zona en el tick 200 cobra solo los segundos que estuvo: "
        f"{tardio.golpes} = {tardio.dano / tardio.vida_max:.0%}")

    print(f"\n  (B8) el latigazo dura {VUELTA_MIN}-{VUELTA_MIN + VUELTA_RANGO} ticks "
          f"({VUELTA_MIN / 60:.2f}-{(VUELTA_MIN + VUELTA_RANGO) / 60:.2f} s; antes 10-16 = 0,17-0,27 s) y deja estela "
          f"{ESTELA} t: el tajo ahora SE VE. Instante del primer golpe al enemigo de 380 px:")
    r = atacar(4, [Enemigo("lejos", (380.0, 0.0), 40, 40, 10_000)], semilla=424242, despertar=120,
               direccion=1, capturar_en=lejos.golpes[0])
    print("      @ = jugador · 0-3 = cuerpo del brazo · * = garra · E = enemigo · 1 carácter = 20 px")
    for linea in mapa_ascii(r["escena"], [lejos], 424242).splitlines():
        print("      " + linea)

    # ---------------- C. el espejo geométrico de la v6.189 sigue verde ----------------
    print("\n--- C. EL ESPEJO DE LA CADENA (sim_sombra_brazos_v6189.py) SIGUE VERDE ---")
    proc = subprocess.run([sys.executable, os.path.join(RAIZ, "tools/sim_sombra_brazos_v6189.py")],
                          capture_output=True, text=True)
    ultima = [l for l in proc.stdout.splitlines() if "VEREDICTO" in l]
    chk(proc.returncode == 0, f"(C1) {ultima[-1].strip() if ultima else proc.stderr[-200:]}")

    print("\nVEREDICTO: " + ("VERDE ✔ — la puerta y el ataque de las sombras del despertar hacen lo que dice la letra"
                             if OK else "ROJO ✘"))
    return 0 if OK else 1


if __name__ == "__main__":
    sys.exit(main())
