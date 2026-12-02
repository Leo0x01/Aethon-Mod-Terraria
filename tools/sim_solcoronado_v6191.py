#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_solcoronado_v6191.py — EL SIM 1:1 DEL SOL CORONADO v6.191 (N8).

LA LETRA: «mejora la animacion del sol coronado, investiga como se ve el sol
en internet para poder hacer un buen sol coronado, ademas que sea mas grande y
que no se mueva para poder verlo ademas de que su tiempo de vida sea al menos
10 segundos».

Lee las constantes REALES de SolCoronadoProjectile.cs (solo la clase del sol:
la nova vive en el mismo archivo con SU Radio y SU Vida), reproduce con las
MISMAS fórmulas cada capa y comprueba la geometría y el tiempo antes de que el
sol llegue al juego. Al final pinta la hoja (tools/hoja_sim_solcoronado_
v6191.png): tres instantes del sol dibujados con las mismas matemáticas y
midiendo el limbo, la corona y la quietud sobre los píxeles.

OJO (hallazgo v6.191): el puerto del Hash01 de los sims v6.189/v6.190 hacía
corrimientos LÓGICOS sobre un uint32; C# hace corrimientos ARITMÉTICOS sobre
un int con signo. Este sim usa el puerto con signo, calibrado contra el
compilador (scripts/hash01_verdad/esperado.txt: 1728 casos).

LO QUE EL SIM APROXIMA (y lo dice): el plasma del cuerpo (SunShader.fx) se
pinta como su geometría de disco exacta + un degradado radial; la bruma (un
flipbook de humo) y los sub-blobs de BrumaFX.Puff se pintan con el SoftGlow
medido; el anillo rúnico se pinta como su elipse de 30 segmentos sin glifos.
Las PUERTAS de imagen miden relaciones (limbo/centro, corona/cuerpo, quietud),
que no dependen de esas aproximaciones.

Uso: python3 tools/sim_solcoronado_v6191.py → «SIM DEL SOL v6.191: VERDE» o la puerta que falla.
"""
import math
import os
import re
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RUTA_CS = "AethonMod/Content/Projectiles/Cosmic/SolCoronadoProjectile.cs"
CS = os.path.join(RAIZ, RUTA_CS)
ARMA = os.path.join(RAIZ, "AethonMod/Content/Weapons/Cosmic/SolCoronado.cs")
RENDERER = os.path.join(RAIZ, "AethonMod/Content/VFX/RuneSunRenderer.cs")
FX = os.path.join(RAIZ, "AethonMod/Content/Effects/Shaders/SunShader.fx")
SOFTGLOW = os.path.join(RAIZ, "AethonMod/Content/Effects/Procedural/SoftGlow.png")
RING = os.path.join(RAIZ, "AethonMod/Content/Effects/Procedural/Ring.png")
VERDAD = "/home/z/my-project/scripts/hash01_verdad/esperado.txt"
HOJA = os.path.join(RAIZ, "tools/hoja_sim_solcoronado_v6191.png")
BASE_GIT = "a5206d9d"      # el último commit de GitHub: la nova se compara contra él
MARCADOR = "    /// <summary>\n    /// SolCoronadoNovaProjectile — v6.190"
FUENTE = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"

SEEDS = 24
T_VIDA = 10.0
LADO = 640
R_PX = 100.0
PRESUPUESTO_QUADS = 1200      # por sol: 3 soles = 3600

fallas = []


def puerta(nombre, condicion, detalle):
    print(("  ✔ " if condicion else "  ✘ ") + nombre + " — " + detalle)
    if not condicion:
        fallas.append(nombre)


# ═══════════════════════ EL HASH01 DE VFXCore, CON SIGNO (bit a bit) ═══════════════════════
def s32(x):
    x &= 0xFFFFFFFF
    return x - (1 << 32) if x >= 0x80000000 else x


def hash01(seed, a, b):
    """El Hash01 de VFXCore con la semántica de C#: int con desbordamiento y
    corrimientos ARITMÉTICOS. Calibrado contra el compilador (1728/1728)."""
    h = s32(seed * 374761393 + a * 668265263 + b * 1911520717)
    h = s32(h ^ (h >> 13))
    h = s32(h * 1274126177)
    h = s32(h ^ (h >> 16))
    return np.float32((h & 0xFFFFFF) / 16777216.0)


def lerp(a, b, t):
    return a + (b - a) * t


def mezcla_color(a, b, t):
    """Color.Lerp de XNA (por canal)."""
    return tuple(a[j] + (b[j] - a[j]) * t for j in range(3))


def saturado(x):
    return min(1.0, max(0.0, x))


def suave(x):
    x = saturado(x)
    return x * x * (3.0 - 2.0 * x)


def leer(ruta):
    with open(ruta, encoding="utf-8") as f:
        return f.read()


def constantes(texto):
    """Las `const` numéricas de un texto C# → {nombre: valor}."""
    out = {}
    for m in re.finditer(r"(?:public|private) const (?:float|int) (\w+) = ([^;]+);", texto):
        val = m.group(2).strip()
        if val[-1] in "fF":
            val = val[:-1]
        try:
            out[m.group(1)] = float(val)
        except ValueError:
            pass
    return out


# ═══════════════════════ LOS PINCELES MEDIDOS (canal alfa de los PNG) ═══════════════════════
def perfil_textura(ruta):
    im = Image.open(ruta).convert("RGBA")
    a = np.asarray(im, dtype=float)[:, :, 3] / 255.0
    h, w = a.shape
    fino = a[(h - 1) // 2, (w - 1) // 2:]
    return np.arange(len(fino)) / (w / 2.0), fino


class Pinceles:
    def __init__(self):
        self.r_soft, self.f_soft = perfil_textura(SOFTGLOW)
        self.r_ring, self.f_ring = perfil_textura(RING)

    def soft(self, r):
        return np.interp(r, self.r_soft, self.f_soft, left=self.f_soft[0], right=0.0)

    def ring(self, r):
        return np.interp(r, self.r_ring, self.f_ring, left=0.0, right=0.0)


# ═══════════════════════ EL COMPOSITOR: las mismas mezclas que el juego ═══════════════════════
class Lienzo:
    def __init__(self, lado, pinceles):
        self.lado = lado
        self.P = pinceles
        self.img = np.zeros((lado, lado, 3), dtype=float)
        self.quads = 0

    def _malla(self, cx, cy, sx, sy, rot):
        c, s = abs(math.cos(rot)), abs(math.sin(rot))
        hx = 0.5 * (sx * c + sy * s) + 1.0
        hy = 0.5 * (sx * s + sy * c) + 1.0
        x0, x1 = int(max(0, math.floor(cx - hx))), int(min(self.lado, math.ceil(cx + hx)))
        y0, y1 = int(max(0, math.floor(cy - hy))), int(min(self.lado, math.ceil(cy + hy)))
        if x1 <= x0 or y1 <= y0:
            return None
        yy, xx = np.mgrid[y0:y1, x0:x1]
        dx, dy = xx + 0.5 - cx, yy + 0.5 - cy
        cr, sr = math.cos(rot), math.sin(rot)
        u = (dx * cr + dy * sr) / (0.5 * sx)
        v = (-dx * sr + dy * cr) / (0.5 * sy)
        return yy, xx, np.hypot(u, v), (np.abs(u) <= 1) & (np.abs(v) <= 1)

    def soft(self, cx, cy, sx, sy, rgb, f, rot=0.0, modo="add"):
        """Un quad de SoftGlow. add: img += g·rgb·f. mul (pase ALFA premultiplicado):
        img = rgb·f·g + img·(1 − f·g) — con rgb = 0 es un oscurecimiento puro."""
        if f <= 0.0 or sx <= 0.0 or sy <= 0.0:
            return
        m = self._malla(cx, cy, sx, sy, rot)
        if m is None:
            return
        yy, xx, r, dentro = m
        g = np.where(dentro, self.P.soft(r), 0.0)
        self.quads += 1
        if modo == "add":
            self.img[yy, xx] += g[..., None] * (np.asarray(rgb, dtype=float) * f)
        else:
            fg = (f * g)[..., None]
            self.img[yy, xx] = np.asarray(rgb, dtype=float) * fg + self.img[yy, xx] * (1.0 - fg)

    def anillo(self, cx, cy, radio, f):
        """Un anillo de Ring oscureciendo (RingQuadSize: el quad mide 2,174·radio)."""
        s = radio * 2.174
        m = self._malla(cx, cy, s, s, 0.0)
        if m is None:
            return
        yy, xx, r, dentro = m
        self.quads += 1
        self.img[yy, xx] *= (1.0 - f * self.P.ring(r))[..., None]

    def capsula(self, mid, largo, ancho, rot, rgb, f):
        """VFXCore.Capsule: SoftGlow de (largo+ancho) × (ancho·1,9)."""
        self.soft(mid[0], mid[1], largo + ancho, ancho * 1.9, rgb, f, rot, "add")

    def linea_alfa(self, a, b, grosor, rgb, f):
        """VFXCore.Line dentro del pase ALFA: quad de largo × grosor."""
        d = (b[0] - a[0], b[1] - a[1])
        largo = math.hypot(d[0], d[1])
        if largo < 0.5 or grosor <= 0.0:
            return
        self.soft((a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5, largo, grosor, rgb, f,
                  math.atan2(d[1], d[0]), "mul")


# ═══════════════════════ EL SHADER DEL CUERPO: dónde cae el borde del disco ═══════════════════
def geometria_disco(fx, renderer):
    """Lee SunShader.fx (opacidad = LerpInverso(A, B, distSqr), distSqr =
    dot(coords·2−1)·2) y el quad de RuneSunRenderer (R·3) → la función
    alfa(r / Rparam)."""
    m = re.search(r"opacidad\s*=\s*LerpInverso\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*distSqr\s*\)", fx)
    if not m:
        sys.exit("ERROR: no encuentro la opacidad del disco en SunShader.fx")
    desde, hasta = float(m.group(1)), float(m.group(2))
    if "coords * 2 - 1" not in fx or "dot(coordsCentrados, coordsCentrados) * 2" not in fx:
        sys.exit("ERROR: la fórmula de distSqr de SunShader.fx cambió")
    q = re.search(r"Vector2\.One \* R \* ([\d.]+)f? / dendritic\.Size\(\)", renderer)
    if not q:
        sys.exit("ERROR: no encuentro el tamaño del quad del disco en RuneSunRenderer")
    mitad = float(q.group(1)) * 0.5              # semiancho del quad en unidades de Rparam

    def alfa(x):
        d = 2.0 * (x / float(mitad)) ** 2          # distSqr a un radio x (en Rparam)
        return np.clip((d - desde) / (hasta - desde), 0.0, 1.0)
    return alfa


# ═══════════════════════ LAS MATEMÁTICAS DEL SOL (las mismas del .cs) ═══════════════════════
def reticulo(paso, rango=3):
    """El constructor estático: células axiales (q, r) de vértice arriba dentro
    de 0,95 R, en RADIOS (R = 1) → [(q, r, x, y)]."""
    tam = paso / math.sqrt(3.0)
    r3 = math.sqrt(3.0)
    cel = []
    for q in range(-rango, rango + 1):
        for r in range(-rango, rango + 1):
            x = tam * (r3 * q + r3 * 0.5 * r)
            y = tam * 1.5 * r
            if math.hypot(x, y) <= 0.95:
                cel.append((q, r, x, y))
    return cel


def vecinos(cel):
    """Las calles del retículo: cada célula con sus tres vecinos «positivos»
    (este, noreste, noroeste) — cada calle UNA sola vez, como en el .cs."""
    idx = {(c[0], c[1]): i for i, c in enumerate(cel)}
    calles = []
    for i, c in enumerate(cel):
        for dq, dr in ((1, 0), (1, -1), (0, -1)):
            j = idx.get((c[0] + dq, c[1] + dr))
            if j is not None:
                calles.append((i, j))
    return calles


def granos(cel, K, semilla, t, rot, R):
    """CalcularGranos: offsets en px, arde y la ley del limbo de cada célula."""
    paso = K["GranuloPaso"] * R
    pos, arde, limbo = [], [], []
    for (q, r, bx, by) in cel:
        jx = (hash01(semilla, q, r * 7 + 1) - 0.5) * K["GranuloJitter"] * paso
        jy = (hash01(semilla, q, r * 7 + 2) - 0.5) * K["GranuloJitter"] * paso
        deriva = rot + K["GranuloDeriva"] * t * (1.25 - 0.5 * min(1.0, abs(by) / 0.95))
        c, s = math.cos(deriva), math.sin(deriva)
        px, py = bx * R, by * R
        pos.append(((px + jx) * c - (py + jy) * s, (px + jx) * s + (py + jy) * c))
        vida = lerp(K["GranuloVidaMin"], K["GranuloVidaMax"], hash01(semilla, q, r * 7 + 3))
        ciclo = (t / vida + hash01(semilla, q, r * 7 + 4)) % 1.0
        arde.append(math.sin(math.pi * ciclo))
        limbo.append(1.0 - 0.5 * suave((math.hypot(bx, by) - 0.6) / 0.4))
    return pos, np.array(arde), np.array(limbo)


def regiones(K, semilla, rot, R):
    out = []
    for i in range(int(K["RegionesActivas"])):
        ang = hash01(semilla, 700 + i, 75) * 2 * math.pi + rot
        n = (math.cos(ang), math.sin(ang))
        u = (-n[1], n[0])
        dist = lerp(K["RegionRadioMin"], K["RegionRadioMax"], hash01(semilla, 700 + i, 76)) * R
        out.append(dict(n=n, u=u, dist=dist, centro=(n[0] * dist, n[1] * dist)))
    return out


def lazo(i, K, semilla, t, rot, R, regs):
    """La geometría de UN lazo (offsets en px respecto al centro)."""
    vida = lerp(K["LazoVidaMin"], K["LazoVidaMax"], hash01(semilla, i, 7))
    fase = hash01(semilla, i, 72)
    ciclo = (t / vida + fase) % 1.0
    e, estira = 0.0, 1.0
    if ciclo < 0.22:
        e = suave(ciclo / 0.22)
    elif ciclo < 0.68:
        e = 1.0
    elif ciclo < 0.86:
        er = (ciclo - 0.68) / 0.18
        e, estira = 1.0 - er, 1.0 + (K["LazoErupcion"] - 1.0) * er
    if i < int(K["RegionesActivas"]):
        rg = regs[i]
        n, u, c = rg["n"], rg["u"], rg["dist"]
        d = K["ParSeparacion"] * R * 0.5
        altura = lerp(K["LazoApogeoMin"], K["LazoApogeoMax"], hash01(semilla, i, 73)) * R - c
        tipo = "region"
    else:
        j = i - int(K["RegionesActivas"])
        resto = int(K["Lazos"]) - int(K["RegionesActivas"])
        angBase = j / resto * 2 * math.pi + hash01(semilla, i, 11) * (2 * math.pi / resto) * 0.5 + rot * 0.3
        sep = lerp(math.radians(22), math.radians(40), hash01(semilla, i, 9))
        n = (math.cos(angBase), math.sin(angBase))
        u = (-n[1], n[0])
        c = R * math.cos(sep * 0.5)
        d = R * math.sin(sep * 0.5)
        altura = lerp(K["LazoAlturaMin"], K["LazoAlturaMax"], hash01(semilla, i, 8)) * R
        tipo = "limbo"
    semiMenor = altura * (0.55 + 0.45 * min(1.0, e * 1.6)) * estira
    pieA = (n[0] * c - u[0] * d, n[1] * c - u[1] * d)
    pieB = (n[0] * c + u[0] * d, n[1] * c + u[1] * d)
    return dict(e=e, estira=estira, n=n, u=u, c=c, d=d, semiMenor=semiMenor, altura=altura,
                pieA=pieA, pieB=pieB, apogeo=c + semiMenor, vida=vida, fase=fase, ciclo=ciclo, tipo=tipo)


def chorro(k, K, semilla, t, R):
    oeste = (k & 1) == 1
    puesto = k >> 1
    n = int(K["Chorros"])
    puestos = n // 2 if oeste else (n + 1) // 2
    desvio = (puesto - (puestos - 1) * 0.5) * (K["ChorroCinturon"] / max(1.0, puestos - 1.0)) \
        + (-6.0 + 12.0 * hash01(semilla, 500 + k, 61))
    ang = -0.55 + (math.pi if oeste else 0.0) + math.radians(desvio)
    periodo = lerp(5.0, 9.0, hash01(semilla, 500 + k, 62))
    fase = hash01(semilla, 500 + k, 63) * 2 * math.pi
    alto = lerp(K["ChorroAltoMin"], K["ChorroAltoMax"], hash01(semilla, 500 + k, 64)) * R
    respira = 1.0 + 0.08 * math.sin(2 * math.pi * t / periodo + fase)
    mece = math.radians(4.0) * math.sin(2 * math.pi * t / periodo * 0.7 + fase * 1.3)
    return dict(oeste=oeste, desvio=desvio, ang=ang, mece=mece, r0=0.98 * R, r1=alto * respira)


def espicula(i, K, semilla, t, rot):
    n = int(K["Espiculas"])
    ang = (i + 0.5 * hash01(semilla, 800 + i, 81)) / n * 2 * math.pi + rot * 0.3
    periodo = lerp(K["EspiculaPeriodoMin"], K["EspiculaPeriodoMax"], hash01(semilla, 800 + i, 82))
    alto = lerp(K["EspiculaAltoMin"], K["EspiculaAltoMax"], hash01(semilla, 800 + i, 84))
    ap = K["EspiculaApogeo"]

    def h(s):
        return math.sin(math.pi / 2 * s / ap) if s < ap else math.cos(math.pi / 2 * (s - ap) / (1 - ap))
    return dict(ang=ang, periodo=periodo, alto=alto, h=h)


def fulguracion(K, semilla, t):
    periodo = lerp(K["FulguracionPeriodoMin"], K["FulguracionPeriodoMax"], hash01(semilla, 1, 71))
    nF = math.floor(t / periodo)
    tF = t - nF * periodo
    fl = tF / K["FulguracionSube"] if tF < K["FulguracionSube"] else 1.0 - (tF - K["FulguracionSube"]) / K["FulguracionBaja"]
    if nF >= 1 and fl > 0.02:
        return suave(fl) * K["FulguracionAlfa"], int(nF % int(K["RegionesActivas"])), periodo
    return 0.0, -1, periodo


# ═══════════════════════ LA HOJA: un sol pintado con las mismas matemáticas ═══════════════════
def pintar_sol(K, P, alfa_disco, semilla, tick, time_left, lado=LADO, R_px=R_PX):
    L = Lienzo(lado, P)
    t = tick / 60.0
    rot = K["RotacionPropia"] * tick
    fade = lerp(0.6, 1.0, saturado(tick / 20.0)) * lerp(0.5, 1.0, saturado(time_left / 30.0))
    R = R_px * (1.0 + K["LatidoAmplitud"] * math.sin(2 * math.pi * K["LatidoHz"] * t))
    esc = R / K["Radio"]                      # px de la hoja por px del juego
    cx = cy = lado / 2.0
    negro = (0.0, 0.0, 0.0)
    blanco = (255, 250, 240)
    blancoCalor = (255, 245, 210)
    fuego = (255, 170, 70)

    # ── (0) LOS CHORROS DE CORONA (Capsule → SoftGlow estirado) ────────────────
    bolsas = []
    for k in range(int(K["Chorros"])):
        ch = chorro(k, K, semilla, t, R)
        pts = []
        for j in range(int(K["PuntosChorro"]) + 1):
            s = j / float(K["PuntosChorro"])
            a = ch["ang"] + ch["mece"] * s * s
            pts.append((cx + math.cos(a) * lerp(ch["r0"], ch["r1"], s), cy + math.sin(a) * lerp(ch["r0"], ch["r1"], s)))
        for j in range(1, len(pts)):
            s = j / float(K["PuntosChorro"])
            p, ant = pts[j], pts[j - 1]
            dx, dy = p[0] - ant[0], p[1] - ant[1]
            ln = math.hypot(dx, dy)
            if ln > 0.05:
                ancho = lerp(K["ChorroAncho"] * R, 1.5 * esc, s ** 0.8)
                L.capsula(((p[0] + ant[0]) / 2, (p[1] + ant[1]) / 2), ln, ancho, math.atan2(dy, dx),
                          blanco, K["ChorroAlfa"] * fade * (1.0 - 0.6 * s))
        periodoBolsa = lerp(3.0, 5.0, hash01(semilla, 500 + k, 65))
        sBolsa = (t / periodoBolsa + hash01(semilla, 500 + k, 66)) % 1.0
        dirPunta = (math.cos(ch["ang"] + ch["mece"]), math.sin(ch["ang"] + ch["mece"]))
        dist = lerp(ch["r1"] * 0.92, ch["r1"] * 1.25, sBolsa)
        bolsas.append(((dirPunta[0] * dist, dirPunta[1] * dist), math.sin(math.pi * sBolsa) * fade))
        dirBase = (math.cos(ch["ang"]), math.sin(ch["ang"]))
        L.soft(cx + dirBase[0] * ch["r0"], cy + dirBase[1] * ch["r0"], R * 0.9, R * 0.9, blancoCalor, 0.12 * fade)

    # ── (a) LA CORONA DE BRUMA (aproximada con SoftGlow: ver la cabecera) ──────
    nubes = []
    for i in range(int(K["NubesCorona"])):
        giro = lerp(K["NubeGiroMin"], K["NubeGiroMax"], hash01(semilla, i, 4))
        periodo = lerp(K["NubePeriodoMin"], K["NubePeriodoMax"], hash01(semilla, i, 5))
        fase = hash01(semilla, i, 1) * 2 * math.pi
        w1 = (1.0 + 1.4142136 * i + hash01(semilla, i, 21) * 0.7) * 1.9
        w2 = (1.0 + 1.4142136 * (i + 3) + hash01(semilla, i, 22) * 0.7) * 1.9
        f23, f24 = hash01(semilla, i, 23) * 2 * math.pi, hash01(semilla, i, 24) * 2 * math.pi
        latidoDist = K["TurbDist"] * (math.sin(w1 * t + f23) + 0.6 * math.sin(w2 * t + f24))
        latidoRadio = 1.0 + K["TurbRadio"] * (math.sin(w1 * 1.13 * t + f24) + 0.6 * math.sin(w2 * 0.87 * t + f23))
        ang = i / float(K["NubesCorona"]) * 2 * math.pi + giro * t + 0.25 * math.sin(2 * math.pi * t / periodo + fase)
        dist = lerp(K["NubeDistMin"], K["NubeDistMax"], hash01(semilla, i, 2)) * R + latidoDist * R
        radio = lerp(K["NubeRadioMin"], K["NubeRadioMax"], hash01(semilla, i, 3)) * R * latidoRadio
        alfa = lerp(K["NubeAlfaMin"], K["NubeAlfaMax"], 0.5 + 0.5 * math.sin(2 * math.pi * t / periodo + fase))
        color = mezcla_color((255, 160, 60), (255, 200, 110), hash01(semilla, i, 6))
        nubes.append(((cx + math.cos(ang) * dist, cy + math.sin(ang) * dist), radio, color, alfa, semilla + i * 31))
    for j in range(int(K["NubesExtra"])):
        hueco = int(hash01(semilla, 100 + j, 25) * K["NubesCorona"]) % int(K["NubesCorona"])
        angMedio = (hueco + 0.5) / float(K["NubesCorona"]) * 2 * math.pi
        giro = lerp(K["NubeGiroMin"], K["NubeGiroMax"], hash01(semilla, 200 + j, 26))
        periodo = lerp(K["NubePeriodoMin"], K["NubePeriodoMax"], hash01(semilla, 200 + j, 27))
        fase = hash01(semilla, 200 + j, 28) * 2 * math.pi
        w1 = (1.0 + 1.4142136 * (j + 5) + hash01(semilla, j, 29) * 0.7) * 1.9
        w2 = (1.0 + 1.4142136 * (j + 9) + hash01(semilla, j, 30) * 0.7) * 1.9
        latidoDist = K["TurbDist"] * (math.sin(w1 * t + fase) + 0.6 * math.sin(w2 * t + fase * 1.7))
        latidoRadio = 1.0 + K["TurbRadio"] * (math.sin(w1 * 1.13 * t + fase * 1.7) + 0.6 * math.sin(w2 * 0.87 * t + fase))
        ang = angMedio + giro * t + 0.25 * math.sin(2 * math.pi * t / periodo + fase)
        dist = lerp(K["NubeDistMin"], K["NubeDistMax"], hash01(semilla, 200 + j, 31)) * R + latidoDist * R
        radio = K["NubeExtraRadioMax"] * R * (0.55 + 0.45 * hash01(semilla, 200 + j, 32)) * latidoRadio
        alfa = K["NubeExtraAlfaMax"] * (0.55 + 0.45 * hash01(semilla, 200 + j, 33))
        color = mezcla_color((255, 160, 60), (255, 200, 110), hash01(semilla, 200 + j, 34))
        nubes.append(((cx + math.cos(ang) * dist, cy + math.sin(ang) * dist), radio, color, alfa, semilla + 977 + j * 31))
    for (centro, radio, color, alfa, sem) in nubes:
        # BrumaFX.Cloud → Puff: 1 núcleo + n sub-blobs (n = clamp(round(radio·0,45·0,7), 2, 14))
        n = int(min(14, max(2, round(radio * 0.45 * 0.7))))
        for i in range(int(K["BrumaPuffs"])):
            h1, h2, h3 = hash01(sem, 100 + i, 7), hash01(sem, 101 + i, 11), hash01(sem, 102 + i, 13)
            tt = t * 0.30 + h1 * 2 * math.pi
            px = centro[0] + math.cos(tt) * radio * 0.42 * h2 + math.sin(t * 0.31 + h1 * 6.28) * radio * 0.18
            py = centro[1] + math.sin(tt * 0.9) * radio * 0.36 * h3 + math.sin(t * 0.71 + h1 * 12.56) * radio * 0.12
            puffR = radio * (0.42 + 0.30 * h1)
            a = saturado(alfa * (1.25 - 0.55 * math.hypot(px - centro[0], py - centro[1]) / max(radio, 1.0)))
            a = min(0.85, max(0.05, a))
            L.soft(px, py, puffR * 2.0, puffR * 2.0, color, a * 0.85)
            aBlob = 1.0 - (1.0 - a * 0.5) ** (1.0 / (n + 1))
            for b in range(n):
                s2 = sem + i * 37
                g1, g2, g3, g4 = hash01(s2, b, 1), hash01(s2, b, 2), hash01(s2, b, 3), hash01(s2, b, 4)
                ang = g1 * 2 * math.pi + (t + h2 * 10.0) * 0.05 * (1.0 if g2 > 0.5 else -1.0)
                ring = (0.55 + 0.35 * g2) * puffR
                br = puffR * (0.28 + 0.24 * g3) * (1.0 + 0.12 * math.sin((t + h2 * 10.0) * 0.8 + g4 * 2 * math.pi))
                L.soft(px + math.cos(ang) * ring, py + math.sin(ang) * ring * 0.8, br * 2, br * 2, color, aBlob)

    # ── (b) EL CUERPO: la geometría del disco de SunShader (pase ALFA: sustituye) ──
    yy, xx = np.mgrid[0:lado, 0:lado]
    rr = np.hypot(xx + 0.5 - cx, yy + 0.5 - cy)
    rp = R / K["DiscoSobreR"]                       # Rparam: lo que recibe el shader
    distSqr = 2.0 * (rr / (1.5 * rp)) ** 2
    op = alfa_disco(rr / rp)                        # la MISMA función del .fx (vectorizada)
    assert float(op[int(cy), int(cx)]) == 1.0       # el centro: opacidad 1
    tono = np.clip(rr / R, 0, 1)[..., None]
    cuerpo = np.array([255, 236, 176]) * (1 - tono) + np.array([255, 170, 70]) * tono
    halo = np.clip((distSqr - 0.2) / 0.3, 0.0, 1.0) * np.clip((1.91 - distSqr) / 0.93, 0.0, 1.0) \
        / np.maximum(np.abs(distSqr - 0.46), 0.04) * 0.05
    L.img[:] = cuerpo * op[..., None] + L.img * (1 - op[..., None]) + halo[..., None] * np.array([255, 214, 110])
    L.quads += 1
    # el resplandor de fondo (ResplandorChico, aproximado con SoftGlow) + el aura
    L.soft(cx, cy, R * 2.2 * 2, R * 2.2 * 2, (255, 210, 120), 0.35 * fade)
    L.soft(cx, cy, R * 3.6 * 2, R * 3.6 * 2, (255, 120, 50), 0.22 * fade)
    L.quads += 2

    # ── (b2) LA PIEL — EL PASE ALFA: limbo, calles, manchas ────────────────────
    for k in range(int(K["LimboAnillos"])):
        f = k / float(K["LimboAnillos"] - 1)
        L.anillo(cx, cy, lerp(K["LimboDesde"], 1.0, f) * R,
                 lerp(K["LimboAlfaMin"], K["LimboAlfaMax"], f ** K["LimboCurva"]) * fade)
    cel = reticulo(K["GranuloPaso"], int(K["CelRango"]))
    calles = vecinos(cel)
    pos, arde, limbo = granos(cel, K, semilla, t, rot, R)
    paso = K["GranuloPaso"] * R
    for (c, v) in calles:
        aP = (cx + pos[c][0], cy + pos[c][1])
        bP = (cx + pos[v][0], cy + pos[v][1])
        dx, dy = bP[0] - aP[0], bP[1] - aP[1]
        ln = math.hypot(dx, dy)
        if ln < 1.0:
            continue
        ux, uy = dx / ln, dy / ln
        alfa = K["GranuloAlfaCalle"] * min(arde[c], arde[v]) * 0.5 * (limbo[c] + limbo[v]) * fade
        if alfa <= 0.01:
            continue
        ins = ln * 0.18
        L.linea_alfa((aP[0] + ux * (ins - 3 * esc), aP[1] + uy * (ins - 3 * esc)),
                     (bP[0] - ux * (ins - 3 * esc), bP[1] - uy * (ins - 3 * esc)), paso * 0.62, (120, 40, 10), alfa)
    regs = regiones(K, semilla, rot, R)
    for i in range(int(K["RegionesActivas"])):
        tam = lerp(K["ManchaRadioMin"], K["ManchaRadioMax"], hash01(semilla, 710 + i, 77)) * esc
        for lado_ in (-1, 1):
            px = cx + regs[i]["centro"][0] + regs[i]["u"][0] * (lado_ * K["ParSeparacion"] * R * 0.5)
            py = cy + regs[i]["centro"][1] + regs[i]["u"][1] * (lado_ * K["ParSeparacion"] * R * 0.5)
            tl = tam * (1.0 if lado_ < 0 else 0.8)
            L.soft(px, py, tl * 4.2, tl * 3.8, (70, 22, 10), K["PenumbraAlfa"] * fade, rot, "mul")
            L.soft(px, py, tl * 2, tl * 2, negro, K["UmbraAlfa"] * fade, 0.0, "mul")

    # ── (b2) LA PIEL — EL PASE ADITIVO: núcleos y fáculas ──────────────────────
    for c in range(len(cel)):
        if arde[c] > 0.02:
            L.soft(cx + pos[c][0], cy + pos[c][1], paso * 1.1, paso * 1.1, (255, 232, 160),
                   K["GranuloAlfaNucleo"] * arde[c] * limbo[c] * fade)
    for i in range(int(K["RegionesActivas"])):
        for f in range(int(K["Faculas"])):
            ang = hash01(semilla, 720 + i, 80 + f) * 2 * math.pi + rot
            dist = lerp(0.14, 0.26, hash01(semilla, 720 + i, 90 + f)) * R
            px = K["FaculaPx"] * (0.6 + 0.8 * hash01(semilla, 720 + i, 100 + f)) * esc
            late = 0.55 + 0.45 * math.sin(2 * math.pi * t / lerp(0.8, 2.2, hash01(semilla, 720 + i, 110 + f))
                                          + hash01(semilla, 720 + i, 120 + f) * 2 * math.pi)
            L.soft(cx + regs[i]["centro"][0] + math.cos(ang) * dist, cy + regs[i]["centro"][1] + math.sin(ang) * dist,
                   px, px, (255, 244, 210), K["FaculaAlfa"] * late * fade)

    # ── EL ANILLO RÚNICO (la elipse de 30 segmentos; sin glifos) + LAS ESTRELLITAS ──
    a = K["Radio"] * 1.18 * esc
    b = a * 0.38
    tilt, spin = -0.55, t * 0.45

    def elipse(ang):
        ex, ey = a * math.cos(ang), b * math.sin(ang)
        return (cx + ex * math.cos(tilt) - ey * math.sin(tilt), cy + ex * math.sin(tilt) + ey * math.cos(tilt))

    for s in range(30):
        p0, p1 = elipse(spin + s / 30.0 * 2 * math.pi), elipse(spin + (s + 1) / 30.0 * 2 * math.pi)
        dx, dy = p1[0] - p0[0], p1[1] - p0[1]
        L.capsula(((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2), math.hypot(dx, dy), 2.2 * esc, math.atan2(dy, dx),
                  (255, 214, 120), 0.45 * fade)
    for g in range(8):
        gp = elipse(g / 8.0 * 2 * math.pi + spin)
        L.soft(gp[0], gp[1], 27 * esc, 27 * esc, (255, 214, 120), 0.20 * fade)
    for e in range(int(K["Estrellitas"])):
        tempo = lerp(0.6, 1.6, hash01(semilla, 300 + e, 41))
        fase = hash01(semilla, 300 + e, 42) * 2 * math.pi
        brillo = 0.35 + 0.65 * abs(math.sin(2 * math.pi * t / tempo + fase)) ** 3
        ang = hash01(semilla, 300 + e, 43) * 2 * math.pi + (0.05 + 0.09 * hash01(semilla, 300 + e, 44)) * t
        dist = lerp(1.1, 1.3, hash01(semilla, 300 + e, 45)) * K["Radio"] * esc
        px = lerp(K["EstrellitaPxMin"], K["EstrellitaPxMax"], hash01(semilla, 300 + e, 46)) * esc
        ex_, ey_ = cx + math.cos(ang) * dist, cy + math.sin(ang) * dist
        fino = max(1.2 * esc, 0.10 * px)
        L.soft(ex_, ey_, px * 2.2, fino, (255, 248, 225), 0.85 * brillo * fade)
        L.soft(ex_, ey_, fino, px * 2.2, (255, 248, 225), 0.85 * brillo * fade)
        L.soft(ex_, ey_, px, px, (255, 214, 120), 0.45 * brillo * fade)

    # ── (c) LA CROMOSFERA VIVA: lazos de 3 hebras, espículas, pies, plasma ────
    rojo, caliente = (255, 62, 50), (255, 150, 120)
    color = mezcla_color(rojo, caliente, 0.3)
    for i in range(int(K["Lazos"])):
        lz = lazo(i, K, semilla, t, rot, R, regs)
        e = lz["e"]
        if e <= 0.01:
            continue
        n, u, c, d, semiMenor = lz["n"], lz["u"], lz["c"], lz["d"], lz["semiMenor"]
        medio = (cx + n[0] * c, cy + n[1] * c)
        alterna = math.sin(2 * math.pi * t * 1.3 + lz["fase"] * 2 * math.pi)
        phiFuego = math.pi * ((lz["ciclo"] * 2 + hash01(semilla, i, 74)) % 1.0)
        for h in range(int(K["LazoHebras"])):
            alturaH = semiMenor * (1.0 - 0.10 * h)
            lado = (h - (K["LazoHebras"] - 1) * 0.5) * 2.2
            sesgo = (hash01(semilla, i * 10 + h, 78) - 0.5) * 0.16 * d
            ant = None
            for k in range(int(K["PuntosLazo"]) + 1):
                s = k / float(K["PuntosLazo"])
                phi = math.pi * s
                p = (medio[0] + (u[0] * (math.cos(phi) * d + (lado + sesgo) * math.sin(phi)) + n[0] * math.sin(phi) * alturaH),
                     medio[1] + (u[1] * (math.cos(phi) * d + (lado + sesgo) * math.sin(phi)) + n[1] * math.sin(phi) * alturaH))
                if ant is not None:
                    dx, dy = p[0] - ant[0], p[1] - ant[1]
                    ln = math.hypot(dx, dy)
                    if ln > 0.05:
                        ancho = K["LazoAncho"] * (0.7 + 0.5 * math.sin(phi)) * esc
                        flujo = 0.75 + 0.25 * math.sin(2 * math.pi * (s * 2 - t * 0.8) + h * 2.1)
                        L.capsula(((p[0] + ant[0]) / 2, (p[1] + ant[1]) / 2), ln, ancho, math.atan2(dy, dx),
                                  color, K["LazoAlfa"] * e * fade * flujo)
                ant = p
        arde = e * fade
        ardeA = 0.35 + 0.65 * (0.5 + 0.5 * alterna)
        ardeB = 0.35 + 0.65 * (0.5 - 0.5 * alterna)
        for (pie, ard) in ((lz["pieA"], ardeA), (lz["pieB"], ardeB)):
            L.soft(cx + pie[0], cy + pie[1], 9 * esc, 9 * esc, blancoCalor, 0.55 * arde * ard)
            L.soft(cx + pie[0], cy + pie[1], 18 * esc, 18 * esc, fuego, 0.40 * arde * ard)
        plasmaArde = math.sin(phiFuego) * e * fade
        if plasmaArde > 0.03:
            pl = (n[0] * math.sin(phiFuego) * semiMenor + u[0] * math.cos(phiFuego) * d,
                  n[1] * math.sin(phiFuego) * semiMenor + u[1] * math.cos(phiFuego) * d)
            L.soft(cx + pl[0], cy + pl[1], 6 * esc, 6 * esc, blancoCalor, 0.50 * plasmaArde)
            L.soft(cx + pl[0], cy + pl[1], 13 * esc, 13 * esc, fuego, 0.35 * plasmaArde)
    for i in range(int(K["Espiculas"])):
        es = espicula(i, K, semilla, t, rot)
        s = (t / es["periodo"] + hash01(semilla, 800 + i, 83)) % 1.0
        alto = es["alto"] * R
        alfa = K["EspiculaAlfa"] * math.sin(math.pi * s) * fade
        if alto > 0.5 and alfa > 0.02:
            largo = alto * es["h"](s)
            if largo >= 1.0:
                L.capsula((cx + math.cos(es["ang"]) * (R * 0.985 + largo * 0.5),
                           cy + math.sin(es["ang"]) * (R * 0.985 + largo * 0.5)), largo, 1.4 * esc, es["ang"],
                          (255, 150, 90), alfa)
    for (bol, ard) in bolsas:
        if ard > 0.03:
            tam = lerp(5.0, 9.0, ard) * esc
            L.soft(cx + bol[0], cy + bol[1], tam, tam, blancoCalor, 0.25 * ard)
    fl, regionI, _ = fulguracion(K, semilla, t)
    if fl > 0.0:
        posF = regs[regionI]["centro"]
        largo, fino = R * 1.1, max(1.6 * esc, R * 0.05)
        L.soft(cx + posF[0], cy + posF[1], largo * 2, fino, (255, 252, 240), 0.9 * fl)
        L.soft(cx + posF[0], cy + posF[1], fino, largo * 2, (255, 252, 240), 0.9 * fl)
        L.soft(cx + posF[0], cy + posF[1], R * 1.6, R * 1.6, fuego, 0.55 * fl)
        L.soft(cx + posF[0], cy + posF[1], R * 0.5, R * 0.5, blancoCalor, 0.7 * fl)
    if tick < K["NacimientoTicks"]:
        prog = tick / K["NacimientoTicks"]
        for i in range(int(K["NacimientoTrazos"])):
            ang = hash01(semilla, 400 + i, 48) * 2 * math.pi
            desde = K["NacimientoDesde"] * K["Radio"] * (0.85 + 0.3 * hash01(semilla, 400 + i, 49)) * esc
            dist = lerp(desde, R * 0.9, prog * prog)
            ard = (1.0 - prog) * (0.5 + 0.5 * math.sin(math.pi * prog))
            punta = (cx + math.cos(ang) * dist, cy + math.sin(ang) * dist)
            cola = (punta[0] + math.cos(ang) * (12 + 8 * hash01(semilla, 400 + i, 50)) * esc,
                    punta[1] + math.sin(ang) * (12 + 8 * hash01(semilla, 400 + i, 50)) * esc)
            L.soft((cola[0] + punta[0]) / 2, (cola[1] + punta[1]) / 2,
                   math.hypot(cola[0] - punta[0], cola[1] - punta[1]), (2.5 + 1.5 * ard) * esc, (255, 210, 120),
                   0.8 * ard * fade, ang, "add")
    return L, dict(cx=cx, cy=cy, R=R, rot=rot, regs=regs, fade=fade)


# ═══════════════════════ LAS PUERTAS ═══════════════════════════════════════════════════════════
def oscurecimiento_limbo(K, P, n=6000):
    """D(r) = 1 − Π(1 − alfa_k·Ring(r/r_k)): el perfil del limbo del pase ALFA,
    en RADIOS del disco (el de la hoja, R = 100 px: los anillos miden 1,3 px)."""
    r = np.linspace(0.0, 1.05, n)
    trans = np.ones_like(r)
    for k in range(int(K["LimboAnillos"])):
        f = k / float(K["LimboAnillos"] - 1)
        rk = lerp(K["LimboDesde"], 1.0, f)
        alfa = lerp(K["LimboAlfaMin"], K["LimboAlfaMax"], f ** K["LimboCurva"])
        # el quad mide 2,174·rk: el trazo cae en r/rk → r/(1,087·rk) del semiancho
        trans *= 1.0 - alfa * P.ring(r / (1.087 * rk))
    return r, 1.0 - trans


def contar_quads(K, semilla):
    """El número de quads de UN sol en su frame más cargado (todas las capas
    encendidas) — con las mismas fórmulas del dibujo."""
    R = K["Radio"]
    n = int(K["Chorros"]) * int(K["PuntosChorro"])
    for i in range(int(K["NubesCorona"])):
        radio = lerp(K["NubeRadioMin"], K["NubeRadioMax"], hash01(semilla, i, 3)) * R * 1.14
        n += int(K["BrumaPuffs"]) * (1 + int(min(14, max(2, round(radio * 0.45 * 0.7)))))
    for j in range(int(K["NubesExtra"])):
        radio = K["NubeExtraRadioMax"] * R * 1.14
        n += int(K["BrumaPuffs"]) * (1 + int(min(14, max(2, round(radio * 0.45 * 0.7)))))
    n += 4                                   # cuerpo: 2 resplandores + aura + disco
    n += 30 + 8 * (1 + 6)                    # anillo: 30 segmentos + 8 runas (glifo + 6 trazos de media)
    n += int(K["Estrellitas"]) * 3
    n += int(K["LimboAnillos"]) + len(vecinos(reticulo(K["GranuloPaso"], int(K["CelRango"])))) \
        + int(K["RegionesActivas"]) * 2 * 2
    n += len(reticulo(K["GranuloPaso"], int(K["CelRango"]))) + int(K["RegionesActivas"]) * int(K["Faculas"])
    n += int(K["Lazos"]) * int(K["LazoHebras"]) * int(K["PuntosLazo"]) + int(K["Espiculas"])
    n += int(K["Lazos"]) * 6 + int(K["Chorros"]) * 2 + 4 + int(K["NacimientoTrazos"])
    return n


def main():
    print("SIM DEL SOL CORONADO v6.191 — 1:1 con SolCoronadoProjectile.cs")
    if not os.path.exists(CS):
        sys.exit("ERROR: no existe " + CS)
    texto = leer(CS)
    clase = texto.split("public class SolCoronadoNovaProjectile")[0]
    K = constantes(clase)
    arma = leer(ARMA)
    viejo = subprocess.check_output(["git", "-C", RAIZ, "show", f"{BASE_GIT}:{RUTA_CS}"], text=True)
    K_viejo = constantes(viejo.split("public class SolCoronadoNovaProjectile")[0])
    P = Pinceles()
    alfa_disco = geometria_disco(leer(FX), leer(RENDERER))

    # ── G0: EL HASH, BIT A BIT ────────────────────────────────────────────────
    print("\nG0  EL HASH01 DEL SIM (con signo) contra el compilador")
    if os.path.exists(VERDAD):
        ok = tot = 0
        for linea in leer(VERDAD).splitlines():
            p = linea.split()
            if len(p) != 4:
                continue
            tot += 1
            ok += hash01(int(p[0]), int(p[1]), int(p[2])) == np.float32(p[3])
        puerta("G0 hash01", tot == 1728 and ok == tot, f"{ok}/{tot} casos exactos")
    else:
        print("  (sin la verdad del compilador a mano: se omite)")

    # ── G1: EL JUEGO — tamaño, quietud, vida, tope ────────────────────────────
    print("\nG1  EL JUEGO")
    puerta("G1 radio", K["Radio"] == 52.0 and K_viejo["Radio"] == 34.0,
           f"Radio {K['Radio']:.0f} px (v6.190: disco real {0.72 * K_viejo['Radio']:.1f} px) → ×{K['Radio'] / (0.72 * K_viejo['Radio']):.2f}")
    puerta("G1 vida", K["Vida"] >= 600 and K_viejo["Vida"] == 300,
           f"Vida {K['Vida']:.0f} ticks = {K['Vida'] / 60:.1f} s (v6.190: {K_viejo['Vida']:.0f} = {K_viejo['Vida'] / 60:.0f} s)")
    ai = clase[clase.find("public override void AI()"):clase.find("public override void OnKill")]
    vel = re.findall(r"Projectile\.velocity\s*=\s*([^;]+);", clase)
    quieto = ("Projectile.tileCollide = false;" in clase and "Projectile.velocity = Vector2.Zero;" in ai
              and all(v.strip() == "Vector2.Zero" for v in vel) and "Projectile.position" not in clase
              and "Item.shootSpeed = 0f;" in arma and "SitioLibre(" in arma and "RetirarSobrante(" in arma
              and "Main.MouseWorld" in arma)
    puerta("G1 quieto", quieto,
           f"tileCollide false · velocidad = {[v.strip() for v in vel]} · sin tocar position · arma: shootSpeed 0, nace en la mira")
    onkill = clase[clase.find("public override void OnKill"):]
    puerta("G1 nova solo natural", "if (timeLeft > 2) return;" in onkill and "OnKill(int timeLeft)" in clase,
           "OnKill: «if (timeLeft > 2) return;» — la nova es solo la muerte natural")
    sin_tope = math.ceil(K["Vida"] / 34.0) + 1
    puerta("G1 tope", K["MaximoSoles"] == 3 and "vivos >= SolCoronadoProjectile.MaximoSoles" in arma,
           f"tope {K['MaximoSoles']:.0f} por jugador (sin tope: hasta {sin_tope} soles a la vez)")
    esquina = "- new Vector2(SolCoronadoProjectile.Radio, SolCoronadoProjectile.Radio)" in arma
    puerta("G1 centro en la mira", esquina and "Projectile.width = (int)(Radio * 2f);" in clase,
           "hitbox 2·Radio · el centro del sol cae en la mira (esquina = centro − Radio)")

    # ── G14: EL ARMA — SitioLibre y RetirarSobrante, replicados ───────────────
    alcance = K["AlcanceMira"]
    clamp_ok = True
    for d in (0.0, 100.0, 450.0, 899.9, 900.0, 900.1, 2000.0, 8000.0):
        delta = min(d, alcance)                       # SitioLibre sin pared: la mira clampada
        clamp_ok &= delta <= alcance + 1e-9 and (d <= alcance or abs(delta - alcance) < 1e-9)
    tiempos = [K["Vida"] - 34 * 3, K["Vida"] - 34 * 2, K["Vida"] - 34, K["Vida"]]
    viejo_idx = min(range(3), key=lambda i: tiempos[i])
    puerta("G14 arma", clamp_ok and tiempos[viejo_idx] > 2 and alcance == 900.0,
           f"alcance {alcance:.0f} px · con 3 vivos, el 4.º disparo apaga al de {tiempos[viejo_idx]:.0f} ticks restantes (> 2: sin nova)")

    # ── G2: EL DISCO MIDE RADIO DE VERDAD ─────────────────────────────────────
    # (x se pasa en unidades de Rparam: Radio = DiscoSobreR·Rparam)
    print("\nG2  EL DISCO DEL SHADER")
    x = np.array([0.5, 0.9, 0.95, 0.99, 1.0, 1.001, 1.02, 1.05])
    alfas = [float(alfa_disco(xi * K["DiscoSobreR"])) for xi in x]
    malla = np.linspace(0.9, 1.1, 4001)
    medio = float(malla[np.argmax(alfa_disco(malla * K["DiscoSobreR"]) < 0.5)])
    puerta("G2 disco", alfas[0] >= 0.99 and alfas[1] >= 0.99 and alfas[4] >= 0.45 and alfas[-1] <= 0.02 and abs(medio - 1.0) < 0.01,
           "alfa del disco: " + " ".join(f"{xi:.3g}R→{al:.3f}" for xi, al in zip(x, alfas)) + f" · 50 % en {medio:.4f}·Radio")

    # ── G3: EL LIMBO OSCURO ───────────────────────────────────────────────────
    print("\nG3  EL LIMBO OSCURO (24 anillos de Ring, pase ALFA)")
    r, D = oscurecimiento_limbo(K, P)
    en = lambda rel: float(np.interp(rel, r, D))
    tramo = D[(r >= K["LimboDesde"]) & (r <= 1.0)]
    r_tramo = r[(r >= K["LimboDesde"]) & (r <= 1.0)]
    trozos = [tramo[i:i + 120] for i in range(0, len(tramo) - 120, 120)]
    caidas = 0.0
    for t in trozos:
        i_max, i_min = int(np.argmax(t)), int(np.argmin(t))
        if i_max < i_min:
            caidas = max(caidas, float(t[i_max] - t[i_min]))
    media = float(np.mean(tramo))
    # LA REFERENCIA REAL: el limbo del Sol con u = 0,6 — I = 1 − u·(1 − cos θ),
    # cos θ = √(1 − r²): D(0,76R) = 0,21 · D(0,9R) = 0,34 · D(R) = 0,60 · media 0,33
    real = lambda rel: 0.6 * (1.0 - math.sqrt(max(0.0, 1.0 - rel * rel)))
    real_media = 0.6 * (1.0 - (math.pi / 4 - (0.76 / 2 * math.sqrt(1 - 0.76 ** 2) + math.asin(0.76) / 2)) / 0.24)
    cercano = all(abs(en(rel) - real(rel)) <= tol for rel, tol in ((0.80, 0.10), (0.85, 0.08), (0.90, 0.10), (0.95, 0.12), (0.98, 0.12)))
    puerta("G3 limbo", en(0.5) < 0.005 and en(0.76) <= 0.14 and cercano and caidas <= 0.02 and abs(media - real_media) <= 0.06,
           f"D(0,5R)={en(0.5):.4f} · D(0,76R)={en(0.76):.3f} · D(0,85R)={en(0.85):.3f} · D(0,9R)={en(0.9):.3f} · D(0,95R)={en(0.95):.3f} · "
           f"caída máx. entre anillos {caidas:.4f} · media {media:.3f} (el Sol real: D(0,85R)={real(0.85):.2f}, D(0,9R)={real(0.9):.2f}, media {real_media:.2f})")

    # ── G4: LA GRANULACIÓN ────────────────────────────────────────────────────
    print("\nG4  LA GRANULACIÓN (retículo hexagonal)")
    cel = reticulo(K["GranuloPaso"], int(K["CelRango"]))
    calles = vecinos(cel)
    hiervemin, hiervemax = 9.0, -9.0
    for s_i in range(SEEDS):
        semilla = (s_i * 1999 + 7) % 9973 + 1
        for tv in np.linspace(0.0, T_VIDA, 300):
            _, arde, _ = granos(cel, K, semilla, float(tv), 0.0, K["Radio"])
            hiervemin = min(hiervemin, float(arde.min()))
            hiervemax = max(hiervemax, float(arde.max()))
    _, _, limbo = granos(cel, K, 1, 0.0, 0.0, K["Radio"])
    radiales = [math.hypot(c[2], c[3]) for c in cel]
    centro = [limbo[i] for i in range(len(cel)) if radiales[i] <= 0.6]
    exterior = [limbo[i] for i in range(len(cel)) if radiales[i] >= 0.8]
    # la ley del limbo, célula a célula: 1 − 0,5·Suave((|p| − 0,6)/0,4) — el −50 %
    # se alcanza en el borde (|p| ≥ 1, donde no hay células)
    ley = lambda rad: 1.0 - 0.5 * suave((rad - 0.6) / 0.4)
    unoauno = all(abs(limbo[i] - ley(radiales[i])) < 1e-12 for i in range(len(cel)))
    orden = sorted(range(len(cel)), key=lambda i: radiales[i])
    monotono = all(limbo[orden[j + 1]] <= limbo[orden[j]] + 1e-12 for j in range(len(orden) - 1))
    puerta("G4 retículo", len(cel) == 31 and len(calles) == 72 and hiervemin < 0.02 and hiervemax > 0.98
           and abs(min(centro) - 1.0) < 1e-9 and max(exterior) < 0.8 and unoauno and monotono and ley(1.0) == 0.5,
           f"{len(cel)} células · {len(calles)} calles · arde de {hiervemin:.3f} a {hiervemax:.3f} (hierve) · limbo {min(centro):.2f} en el centro → "
           f"{max(exterior):.2f} en las células exteriores (≥ 0,8 R) → 0,50 en el borde, monótono y 1:1 con la ley")

    # ── G5: LOS LAZOS ─────────────────────────────────────────────────────────
    print("\nG5  LOS LAZOS CORONALES")
    apogeos_reg, apogeos_lim, pies_ok, estira_max = [], [], True, 0.0
    for s_i in range(SEEDS):
        semilla = (s_i * 1999 + 7) % 9973 + 1
        regs = regiones(K, semilla, 0.3, K["Radio"])
        for i in range(int(K["Lazos"])):
            # el apogeo se mide con el lazo ENTERO (e = 1, sin erupción): el
            # punto medio del tramo 0,22–0,68 del ciclo
            lz = lazo(i, K, semilla, 0.0, 0.3, K["Radio"], regs)
            vida, fase = lz["vida"], lz["fase"]
            t_lleno = ((0.45 - fase) * vida) % vida
            lz = lazo(i, K, semilla, t_lleno, 0.3, K["Radio"], regs)
            if lz["tipo"] == "region":
                apogeos_reg.append(lz["apogeo"] / K["Radio"])
            else:
                apogeos_lim.append(lz["apogeo"] / K["Radio"])
            for tv in np.linspace(0.0, T_VIDA, 400):
                lz2 = lazo(i, K, semilla, float(tv), 0.3, K["Radio"], regs)
                if lz2["e"] > 0.01:
                    estira_max = max(estira_max, (lz2["c"] + lz2["semiMenor"]) / K["Radio"])
                    if lz2["e"] > 0.999:
                        if lz2["tipo"] == "region":
                            pies_ok = pies_ok and math.hypot(lz2["pieA"][0] - (regs[i]["centro"][0] - regs[i]["u"][0] * K["ParSeparacion"] * K["Radio"] * 0.5),
                                                            lz2["pieA"][1] - (regs[i]["centro"][1] - regs[i]["u"][1] * K["ParSeparacion"] * K["Radio"] * 0.5)) < 1e-6
                        else:
                            for pie in (lz2["pieA"], lz2["pieB"]):
                                pies_ok = pies_ok and abs(math.hypot(pie[0], pie[1]) / K["Radio"] - 1.0) < 1e-9
    # LA ERUPCIÓN, analítica: estira = 1 + (Erupcion−1)·er con er = 1 − e; el
    # factor de altura (0,55 + 0,45·min(1, e·1,6)) vale 1 mientras e ≥ 0,625 →
    # el apogeo máximo de la erupción es (1 + 0,7·0,375)·altura + c = 1,2625·altura + c
    cota_reg = K["RegionRadioMax"] + (1.0 + (K["LazoErupcion"] - 1.0) * 0.375) * (K["LazoApogeoMax"] - K["RegionRadioMin"])
    cota_lim = math.cos(math.radians(22) * 0.5) + (1.0 + (K["LazoErupcion"] - 1.0) * 0.375) * K["LazoAlturaMax"]
    cota = max(cota_reg, cota_lim)
    puerta("G5 lazos", int(K["Lazos"]) == 5 and pies_ok and 1.30 <= min(apogeos_reg) and max(apogeos_reg) <= 1.60
           and 1.2 <= min(apogeos_lim) and max(apogeos_lim) <= 1.60 and max(apogeos_reg + apogeos_lim) < estira_max <= cota + 1e-6,
           f"5 lazos · el pie A de cada lazo de región ES la mancha precedente, y los del limbo caen en el limbo · "
           f"apogeo entero: región {min(apogeos_reg):.3f}–{max(apogeos_reg):.3f} R · limbo {min(apogeos_lim):.3f}–{max(apogeos_lim):.3f} R · "
           f"la erupción estira el arco hasta {estira_max:.3f} R (cota analítica {cota:.3f}) y lo apaga")

    # ── G6: LAS ESPÍCULAS ─────────────────────────────────────────────────────
    print("\nG6  LAS ESPÍCULAS")
    per, alt, forma_ok = [], [], True
    hueco_max = 0.0
    for s_i in range(SEEDS):
        semilla = (s_i * 1999 + 7) % 9973 + 1
        angulos = []
        for i in range(int(K["Espiculas"])):
            es = espicula(i, K, semilla, 0.0, 0.0)
            per.append(es["periodo"])
            alt.append(es["alto"])
            angulos.append(es["ang"] % (2 * math.pi))
            hs = [es["h"](s / 200.0) for s in range(201)]
            forma_ok = forma_ok and abs(hs[70] - 1.0) < 1e-9 and hs[0] == 0.0 and abs(hs[200]) < 1e-9 \
                and all(hs[j] <= hs[j + 1] + 1e-12 for j in range(70)) \
                and all(hs[j] >= hs[j + 1] - 1e-12 for j in range(70, 200))
        angulos.sort()
        hueco_max = max(hueco_max, max([angulos[j + 1] - angulos[j] for j in range(len(angulos) - 1)]
                                       + [angulos[0] + 2 * math.pi - angulos[-1]]))
    # v6.192 (T2): 40 espículas (eran 48 — el presupuesto de quads se lo quedó
    # la corona de bruma, la reina de la zona exterior desde que el aura
    # genérica murió): el hueco uniforme es 9° y la tolerancia sigue 1,5×.
    puerta("G6 espículas", int(K["Espiculas"]) == 40 and min(per) >= K["EspiculaPeriodoMin"] and max(per) <= K["EspiculaPeriodoMax"]
           and min(alt) >= K["EspiculaAltoMin"] and max(alt) <= K["EspiculaAltoMax"] and forma_ok
           and hueco_max <= 1.5 * 2 * math.pi / int(K["Espiculas"]),
           f"{int(K['Espiculas'])} · período {min(per):.2f}–{max(per):.2f} s · alto {min(alt):.3f}–{max(alt):.3f} R · parábola 0 → 1 en el 35 % → 0 · "
           f"hueco máx. {math.degrees(hueco_max):.1f}° (reparto uniforme: 9°)")

    # ── G7: LOS CHORROS DE CORONA ─────────────────────────────────────────────
    print("\nG7  LOS CHORROS DE CORONA")
    desvios, puntas, lados_ok = [], [], True
    for s_i in range(SEEDS):
        semilla = (s_i * 1999 + 7) % 9973 + 1
        for tv in np.linspace(0.0, T_VIDA, 120):
            este = oeste = 0
            for k in range(int(K["Chorros"])):
                ch = chorro(k, K, semilla, float(tv), K["Radio"])
                desvios.append(abs(ch["desvio"]))
                puntas.append(ch["r1"] / K["Radio"])
                if ch["oeste"]:
                    oeste += 1
                else:
                    este += 1
            lados_ok = lados_ok and (este == 5 and oeste == 4)
    puerta("G7 chorros", int(K["Chorros"]) == 9 and lados_ok and max(desvios) <= K["ChorroCinturon"] / 2 + 6.0
           and min(puntas) >= K["ChorroAltoMin"] * 0.92 - 1e-9 and max(puntas) <= K["ChorroAltoMax"] * 1.08 + 1e-9,
           f"9 (5 al este + 4 al oeste) · |desvío| ≤ {max(desvios):.1f}° del ecuador (ninguno sobre los polos) · "
           f"puntas {min(puntas):.2f}–{max(puntas):.2f} R")

    # ── G8: LA FULGURACIÓN ────────────────────────────────────────────────────
    print("\nG8  LA FULGURACIÓN")
    periodos, picos, temprana, duraciones = [], [], False, []
    for s_i in range(SEEDS):
        semilla = (s_i * 1999 + 7) % 9973 + 1
        _, _, periodo = fulguracion(K, semilla, 0.0)
        periodos.append(periodo)
        picos.append(max(fulguracion(K, semilla, float(tv))[0] for tv in np.linspace(0.0, T_VIDA, 3001)))
        temprana = temprana or any(fulguracion(K, semilla, float(tv))[0] > 0.0 for tv in np.linspace(0.0, 1.0, 401))
        dentro = [tv for tv in np.linspace(periodo, periodo + 1.0, 2001) if fulguracion(K, semilla, float(tv))[0] > 0.0]
        duraciones.append(max(dentro) - min(dentro) if dentro else 0.0)
    puerta("G8 fulguración", min(periodos) >= K["FulguracionPeriodoMin"] and max(periodos) <= K["FulguracionPeriodoMax"]
           and max(picos) <= K["FulguracionAlfa"] + 1e-6 and not temprana and 0.5 <= min(duraciones) <= 0.7,
           f"período {min(periodos):.2f}–{max(periodos):.2f} s · pico {max(picos):.3f} (≤ {K['FulguracionAlfa']}) · nada en el primer segundo · "
           f"dura {min(duraciones):.2f}–{max(duraciones):.2f} s (sube 0,06 · baja 0,6)")

    # ── G9: EL PRESUPUESTO DE QUADS ───────────────────────────────────────────
    print("\nG9  EL PRESUPUESTO DE QUADS")
    quads = [contar_quads(K, (s * 1999 + 7) % 9973 + 1) for s in range(SEEDS)]
    puerta("G9 quads", max(quads) <= PRESUPUESTO_QUADS,
           f"{min(quads)}–{max(quads)} quads por sol (frame cargado) · {max(quads) * int(K['MaximoSoles'])} con los {int(K['MaximoSoles'])} soles · presupuesto {PRESUPUESTO_QUADS}/sol")

    # ── G10: CERO ALOCACIONES EN EL DIBUJO Y CERO Main.rand ───────────────────
    print("\nG10 EL DIBUJO SIN ALOCACIONES NI AZAR")
    arreglos = [l.strip() for l in clase.splitlines() if re.search(r"new (?:float|int|Vector2|Color|bool)\[", l)]
    fuera = [l for l in arreglos if "static readonly" not in l]
    # el código sin los comentarios (la cabecera DICE «cero Main.rand»: no es azar)
    codigo = "\n".join(l for l in clase.splitlines() if not l.strip().startswith("//"))
    codigo = re.sub(r"///.*", "", codigo)
    metodos = codigo[codigo.find("public override bool PreDraw"):]
    alocaciones = re.findall(r"new (?:List|Dictionary|float\[|int\[|Vector2\[|Color\[|string\[)|\.ToArray\(|\.ToList\(|\$\"", metodos)
    puerta("G10 dibujo", not fuera and not alocaciones and "Main.rand" not in codigo,
           f"{len(arreglos)} búferes estáticos (ninguno dentro de un método) · {len(alocaciones)} alocaciones en los métodos de dibujo · "
           f"Main.rand en el código: {'SÍ' if 'Main.rand' in codigo else 'no'}")

    # ── G11: LA NOVA, BYTE A BYTE ─────────────────────────────────────────────
    print("\nG11 LA NOVA DE v6.190, BYTE A BYTE")
    i_v, i_n = viejo.find(MARCADOR), texto.find(MARCADOR)
    puerta("G11 nova", i_v >= 0 and i_n >= 0 and texto[i_n:] == viejo[i_v:],
           f"{len(viejo[i_v:].splitlines()) if i_v >= 0 else 0} líneas de la nova idénticas a {BASE_GIT}")

    # ── G12: LOS NOMBRES QUE LA AUDITORÍA EXIGE ───────────────────────────────
    print("\nG12 LOS NOMBRES DE LA AUDITORÍA")
    puerta("G12 nombres", "NubesExtra" in clase and "RadioLatente" in clase,
           f"NubesExtra {'✔' if 'NubesExtra' in clase else '✘'} · RadioLatente {'✔' if 'RadioLatente' in clase else '✘'}")

    # ── G13: LA HOJA ──────────────────────────────────────────────────────────
    print("\nG13 LA HOJA (tres instantes pintados con las mismas matemáticas)")
    semilla = 4999
    instantes = ((60, 540), (264, 336), (468, 132))
    paneles = [pintar_sol(K, P, alfa_disco, semilla, tick, tl) for tick, tl in instantes]
    img1, inf1 = paneles[1][0].img, paneles[1][1]
    yy, xx = np.mgrid[0:LADO, 0:LADO]
    rr = np.hypot(xx + 0.5 - inf1["cx"], yy + 0.5 - inf1["cy"])
    lum = img1.sum(axis=2)
    zona = lambda a, b: float(lum[(rr >= a * inf1["R"]) & (rr < b * inf1["R"])].mean())
    cuerpo_z, limbo_z, corona_z = zona(0.25, 0.55), zona(0.93, 0.985), zona(1.12, 1.40)
    quieta = True
    for L, inf in paneles:
        m = L.img.sum(axis=2) * (np.hypot(xx + 0.5 - inf["cx"], yy + 0.5 - inf["cy"]) < inf["R"])
        quieta = quieta and abs((m * xx).sum() / m.sum() + 0.5 - inf["cx"]) < 0.5 \
            and abs((m * yy).sum() / m.sum() + 0.5 - inf["cy"]) < 0.5
    disco = rr < 0.7 * inf1["R"]
    base = float(lum[disco].mean())
    hierve = min(float(np.abs(paneles[0][0].img - paneles[1][0].img)[disco].mean()),
                 float(np.abs(paneles[1][0].img - paneles[2][0].img)[disco].mean())) / base
    total = np.concatenate([p[0].img.clip(0, 255).ravel() for p in paneles])
    puerta("G13 hoja", hierve > 0.02 and quieta and 0.35 <= limbo_z / cuerpo_z <= 0.75 and corona_z / cuerpo_z < 0.45
           and total.std() > 20 and (total > 8).mean() > 0.05,
           f"hierve: cambio medio entre instantes {hierve * 100:.1f} % del brillo del disco · quieto: centro de masa en el centro ({'sí' if quieta else 'NO'}) · "
           f"limbo/cuerpo {limbo_z / cuerpo_z:.2f} · corona/cuerpo {corona_z / cuerpo_z:.2f} · hoja con contenido ({(total > 8).mean() * 100:.0f} % de píxeles encendidos)")

    # la hoja: tres paneles + rótulos
    alto_rot = 78
    hoja = Image.new("RGB", (LADO * 3, LADO + alto_rot), (12, 10, 18))
    draw = ImageDraw.Draw(hoja)
    try:
        f_tit = ImageFont.truetype(FUENTE, 22)
        f_sub = ImageFont.truetype(FUENTE, 15)
    except OSError:
        f_tit = f_sub = ImageFont.load_default()
    rotulos = ["t = 1,0 s — nacido", "t = 4,4 s — arde", "t = 7,8 s — maduro"]
    for n, (L, inf) in enumerate(paneles):
        hoja.paste(Image.fromarray(L.img.clip(0, 255).astype(np.uint8)), (n * LADO, 0))
        draw.text((n * LADO + 14, LADO + 8), rotulos[n], font=f_tit, fill=(255, 226, 150))
    draw.text((14, LADO + 44), f"Sol Coronado v6.191 · semilla {semilla} · radio {K['Radio']:.0f} px (aquí ×{R_PX / K['Radio']:.2f}) · "
              f"vida {K['Vida'] / 60:.0f} s · quieto", font=f_sub, fill=(200, 196, 210))
    draw.text((14 + LADO, LADO + 44), f"limbo/cuerpo {limbo_z / cuerpo_z:.2f} · corona/cuerpo {corona_z / cuerpo_z:.2f} · {max(quads)} quads/sol",
              font=f_sub, fill=(200, 196, 210))
    draw.text((14 + 2 * LADO, LADO + 44), "sim 1:1: constantes del .cs · Hash01 con signo · pinceles medidos", font=f_sub, fill=(200, 196, 210))
    hoja.save(HOJA)

    print()
    if fallas:
        sys.exit("SIM DEL SOL v6.191: ROJO — fallan " + ", ".join(fallas))
    print(f"SIM DEL SOL v6.191: VERDE · hoja: {HOJA}")


if __name__ == "__main__":
    main()
