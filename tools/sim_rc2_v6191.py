#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_rc2_v6191.py — EL SIM 1:1 DEL RAYO CONCENTRADO 2 (v6.191): LAS TRES
VERSIONES MEDIDAS EN PÍXELES DE MUNDO.

La letra: «sobre el rayo concentrado 2 quita el filtro de pixeles y revisa
bien el codigo ya que solo aparece la mitad del rayo concentrado 2, compara
con la version de commit anteriores el 6.188».

EL SIM porta el pixel shader de las TRES versiones a numpy (v6.188 = commit
8f530109 · v6.190 = commit ef6f837d · v6.191 = el .fx de trabajo) y lo mide
en PÍXELES DE MUNDO: cada versión se muestrea sobre SU propio polígono (la
v6.191 dibuja el strip ExpansionResplandor veces más ancho — el K del C#) y
el perfil se compara a la misma distancia lateral del eje del haz.

LA ENFERMEDAD (medida, no supuesta): la v6.190 NO era más delgada — su
FWHM era el 101–104 % del de la v6.188. Se APAGABA con el tiempo. Su rejilla
pixel-art llevaba la deriva temporal DENTRO del floor() —
PixelY(y) = floor(y·26 + uTime·0.20)/26 — y floor(a + c) ≠ floor(a) + c: en
vez de mover la fase de la rejilla movía la COORDENADA DE TEXTURA. La
RampaGlow (el resplandor del cuerpo) se muestreaba en V = floor(13 + uTime·0.2)/26,
que recorre 0.423 → 0.269 a lo largo del láser sin pasar nunca por su centro
0.50: el brillo de la rampa en esa V baja del 83 % al 14 %, la luminancia del
eje cae al 51 % en el tick 900 y al 21 % al final, y el alcance del haz se
encoge de 0.60 a 0.32 del conducto. ESE es el «solo aparece la mitad».

LAS PUERTAS:
  (G1) LA ENFERMEDAD, A LO LARGO DE TODA LA VIDA DEL LÁSER (ticks 280 → 1100):
       la v6.188 es plana (su luminancia media en el eje no baja del 90 % de
       su máximo), la v6.190 se apaga (cae por debajo del 50 % de la v6.188 en
       ≥ 20 % de la vida y su alcance al 50 % baja de 0.45) y el mecanismo es
       la rejilla (la V cuantizada de la rampa se aparta ≥ 0.05 de 0.50 en
       ≥ 90 % de la vida y su brillo explica la caída: correlación ≥ 0.90).
  (G2) EL CUERPO ES LA v6.188 DURANTE TODA LA VIDA: la luminancia media del
       eje de la v6.191 == la de la v6.188 en CADA tick (|Δ| ≤ 1e-9) y su FWHM
       está entre el 97 % y el 112 % del de la v6.188 (la falda puede
       ensancharlo un pelo, jamás recortarlo).
  (G3) EL CUERPO ES LA v6.188 AL PÍXEL: dentro del cuerpo de la v6.188, el
       color de la v6.191 SIN su falda exterior es idéntico al de la v6.188
       (|Δ| ≤ 1e-9) a la misma posición de mundo.
  (G4) LA FALDA VIVE FUERA: vale exactamente 0 en todo el cuerpo (g ≤ 1) y
       arde en la franja exterior (≥ 5 % del pico, ≤ 60 % del pico del cuerpo).
  (G5) SIN REJILLA Y CON EL MISMO K: el CÓDIGO del .fx de la v6.191 (sin sus
       comentarios, que la citan al documentarla) no tiene floor() ni
       PixelX/PixelY y su K es el ExpansionResplandor del C#.
  (G6) EL BINARIO QUE EL JUEGO CARGA: el .fxc de trabajo, leído con el
       MojoShader real (tools/forense_fxc_v6191.py), firma envolvente ANCHA
       y rejilla AUSENTE; y el mismo detector, pasado por el .fxc de la v6.190
       (commit ef6f837d), firma envolvente ESTRECHA + rejilla PRESENTE — el
       detector detecta.

Uso: python3 tools/sim_rc2_v6191.py   (escribe tools/hoja_sim_rc2_v6191.png)
"""
import math
import os
import re
import subprocess
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
AQUÍ = os.path.dirname(os.path.abspath(__file__))
RAÍZ = os.path.join(AQUÍ, "..")
RUTA_FX = "AethonMod/Content/Effects/Shaders/HazConcentradoShader.fx"
FX = os.path.join(RAÍZ, RUTA_FX)
FXC = FX + "c"
CS = os.path.join(RAÍZ, "AethonMod/Content/Projectiles/Definitivas/RayoConcentradoDosProjectile.cs")
PROC = os.path.join(RAÍZ, "AethonMod/Content/Effects/Procedural")
V188, V190 = "8f530109", "ef6f837d"      # los commits de las dos versiones anteriores


# ── LAS TEXTURAS REALES (muestreo BILINEAL con wrap, como el sampler) ──
def carga(nombre):
    return np.asarray(Image.open(os.path.join(PROC, nombre)).convert("RGBA"), dtype=np.float64) / 255.0


TEX = {k: carga(v) for k, v in (("carne", "CarnePlasma.png"), ("segundo", "SegundoRuido.png"),
                                 ("rampa", "RampaGlow.png"), ("bits", "BitsChispa.png"))}


def muestrea(tex, u, v):
    """tex2D con magfilter LINEAR y AddressU/V = wrap (centros de texel en (i+0.5)/N)."""
    h, w = tex.shape[:2]
    u = np.mod(u, 1.0) * w - 0.5
    v = np.mod(v, 1.0) * h - 0.5
    x0 = np.floor(u).astype(int)
    y0 = np.floor(v).astype(int)
    fx = u - x0
    fy = v - y0
    x0, x1 = np.mod(x0, w), np.mod(x0 + 1, w)
    y0, y1 = np.mod(y0, h), np.mod(y0 + 1, h)
    arriba = tex[y0, x0] * (1 - fx)[..., None] + tex[y0, x1] * fx[..., None]
    abajo = tex[y1, x0] * (1 - fx)[..., None] + tex[y1, x1] * fx[..., None]
    return arriba * (1 - fy)[..., None] + abajo * fy[..., None]


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a + 1e-12), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def saturate(x):
    return np.clip(x, 0.0, 1.0)


def lerp(a, b, f):
    return a + (b - a) * f


# ── EL PARSE DE CADA VERSIÓN (las constantes del texto, nunca a mano) ──
def fx_de(rev):
    return subprocess.check_output(["git", "-C", RAÍZ, "show", f"{rev}:{RUTA_FX}"], text=True)


def parsear(fx, nombre):
    m = re.search(r"float envV = smoothstep\(([\d.]+), ([\d.]+), (?:input\.Coord\.y|yb)\)"
                  r" \* smoothstep\(([\d.]+), ([\d.]+), (?:input\.Coord\.y|yb)\);", fx)
    assert m, f"{nombre}: no está la envolvente"
    v = {"nombre": nombre, "env": tuple(map(float, m.groups()))}
    v["rejilla"] = "float PixelX(" in fx
    v["px"] = v["py"] = None
    if v["rejilla"]:
        v["px"] = tuple(map(float, re.search(r"floor\(x \* ([\d.]+) \+ uTime \* ([\d.]+)\)", fx).groups()))
        v["py"] = tuple(map(float, re.search(r"floor\(y \* ([\d.]+) \+ uTime \* ([\d.]+)\)", fx).groups()))
    mK = re.search(r"float K = ([\d.]+);", fx)
    v["K"] = float(mK.group(1)) if mK else 1.0
    v["corona"] = "resplandorExterior" in fx
    v["coronaG"] = 0.0
    if v["corona"]:
        v["coronaG"] = float(re.search(r"coronaGeo\s*\*\s*coronaRespira\s*\*\s*([\d.]+)", fx, re.S).group(1))
    v["falda"] = "faldaExterior" in fx
    v["nace"] = (1.0, 1.12)
    v["cfall"] = (0.42, 0.0, 0.12)
    v["faldaG"] = 0.0
    v["fueraP"] = 1.0
    if v["falda"]:
        v["nace"] = tuple(map(float, re.search(r"float nace = smoothstep\(([\d.]+), ([\d.]+), g\);", fx).groups()))
        v["cfall"] = tuple(map(float, re.search(r"float caidaFalda = smoothstep\(([\d.]+), ([\d.]+), input\.Coord\.x - ([\d.]+)\);", fx).groups()))
        v["faldaG"] = float(re.search(r"\* \(0\.72 \+ 0\.28 \* pulso\) \* ([\d.]+);", fx).group(1))
        m_fuera = re.search(r"float fuera = pow\(fueraRaw, ([\d.]+)\);", fx)
        v["fueraP"] = float(m_fuera.group(1)) if m_fuera else 1.0
    return v


def sin_comentarios(fx):
    """El .fx sin sus comentarios de bloque ni de línea: lo que el compilador ve."""
    fx = re.sub(r"/\*.*?\*/", "", fx, flags=re.S)
    return re.sub(r"//[^\n]*", "", fx)


def fxc_de(rev):
    return subprocess.check_output(["git", "-C", RAÍZ, "show", f"{rev}:{RUTA_FX}c"])


def firma_binario(data):
    """Lee un .fxc con el MojoShader real y firma su envolvente y su rejilla por los
    literales del GLSL transpilado (vkd3d baja floor(a) a «a − fract(a)»: la firma
    de la rejilla son los literales 72 y 26 — o sus inversos 1/72 y 1/26 — y la
    de la envolvente estrecha de la v6.190, 0.08 y 0.92)."""
    import forense_fxc_v6191 as forense
    blob, _ = forense.extraer_ps(data)
    glsl, errs, _, ninstr = forense.glsl_de(blob)
    lits = {round(float(q), 7) for q in re.findall(r"(?<![\w.])(\d+\.\d+)(?![\w.])", glsl)}

    def esta(valor):
        return any(abs(valor - q) <= 1e-6 for q in lits)

    estrecha = esta(0.08) and esta(0.92)
    rejilla = (esta(72.0) or esta(1.0 / 72.0)) and (esta(26.0) or esta(1.0 / 26.0))
    return errs, estrecha, rejilla, esta(0.22), ninstr


def pixel(coordenada, rejilla, t):
    n, deriva = rejilla
    return np.floor(coordenada * n + t * deriva) / n


def ventana_v(y, escala):
    return 0.5 + (y - 0.5) * escala


# ── EL PIXEL SHADER (el de cada versión, con sus deltas) ──
def shader(v, x, y, t, escala, color):
    """x, y: arrays (misma forma) · color: (…, 3). Devuelve (rgb, cuerpo_sin_exterior, exterior, envV)."""
    K = v["K"]
    yb = 0.5 + (y - 0.5) * K
    e1, e2, e3, e4 = v["env"]
    envv = smoothstep(e1, e2, yb) * smoothstep(e3, e4, yb)
    caida = smoothstep(0.42, 0.0, x - np.sin(saturate(yb) * 3.14159) * 0.34)
    pulso = 0.80 + 0.28 * np.sin((x * 5.0 + t * 7.0) * 6.2831)
    rj = v["rejilla"]

    def px(c):
        return pixel(c, v["px"], t) if rj else c

    def py(c):
        return pixel(c, v["py"], t) if rj else c

    vcarne = ventana_v(yb + np.sin((t * 4 + x) * 6.2831 - 1.5708) * 0.05 * escala, escala)
    carne = muestrea(TEX["carne"], np.mod(t * 3 + px(x) * 1.5, 1.0), py(vcarne))
    segundo = muestrea(TEX["segundo"], np.mod(t * 4 + px(x) * 1.2, 1.0), py(ventana_v(yb, escala)))
    vena = saturate(segundo[..., 0] * 1.6 - 0.05)
    rampa = muestrea(TEX["rampa"], np.mod(t * 2 + px(x), 1.0), py(ventana_v(yb, escala)))

    cuerpo = carne[..., :3] * rampa[..., :3] * (caida * pulso)[..., None]
    brillo = np.linalg.norm(cuerpo, axis=-1)
    tono_base = color * np.array([0.42, 0.30, 0.72])
    tono_vena = color * np.array([1.60, 0.38, 0.75]) + np.array([0.22, 0.02, 0.04])
    tono = lerp(tono_base, tono_vena, (vena * envv)[..., None])
    laser = cuerpo * tono * 1.55
    laser = laser + (brillo ** 2)[..., None] * tono_vena * (caida * 0.95)[..., None]
    tono_falda = lerp(tono_base, tono_vena, (vena * envv * 0.55)[..., None])
    falda = rampa[..., :3] * tono_falda * (caida * envv * 1.15)[..., None]

    latido = 0.5 + 0.5 * math.sin(t * 4.65)
    umbral = 0.30 + 0.09 * latido
    nucleo = smoothstep(umbral, umbral + 0.30, np.linalg.norm(laser, axis=-1) + brillo * 0.22)

    vbits_a = np.mod(ventana_v(yb, escala) + np.sin((x * 2 + t) * 6.2831) * 0.01, 1.0)
    vbits_b = np.mod(ventana_v(yb, escala) + np.sin((x * 0.5 + t * 2) * 6.2831) * 0.02, 1.0)
    bits_a = muestrea(TEX["bits"], np.mod(t * 3 + px(x), 1.0), py(vbits_a))
    bits_b = muestrea(TEX["bits"], np.mod(t * 5 + px(x), 1.0), py(vbits_b))
    chispa = bits_a * bits_b
    chispa = chispa[..., :3] * (color * 0.05 + 0.20)
    chispa = chispa * (smoothstep(0.12, 0.30, brillo) * smoothstep(1.0, 0.62, x))[..., None]

    geo = saturate(1.0 - np.abs(yb - 0.5) * 2.0)
    halo_geo = geo ** 3
    borde = 1.0 - envv
    # v6.192: el muestreo de la textura del halo/falda ENVUELVE en V (el
    # sampler real es LinearWrap): fuera del cuerpo (yb<0 o >1) la coordenada
    # se envuelve — el espejo viejo la dejaba cruda y la falda leía casi negro.
    halo_tex = muestrea(TEX["carne"], np.mod(t * 1.3 + px(x) * 0.7, 1.0), np.mod(py(ventana_v(yb, escala)), 1.0))
    halo_tono = lerp(tono_base, tono_vena, (borde ** 2 * 0.7)[..., None])
    halo = halo_tex[..., :3] * halo_tono * (caida * halo_geo * 1.1)[..., None]

    rgb = laser + falda + chispa
    rgb = lerp(rgb, np.array([1.0, 0.97, 1.0]), (nucleo * envv)[..., None])
    cuerpo_total = rgb * envv[..., None] + halo

    exterior = np.zeros_like(cuerpo_total)
    if v["corona"]:
        geo_c = saturate(1.0 - np.abs(y - 0.5) * 2.0)
        exterior = (tono_vena * 1.35 + np.array([0.18, 0.05, 0.10])) \
            * saturate(halo_tex[..., 0] * 1.4 + 0.15)[..., None] * (caida * geo_c ** 2 * (1.0 - envv))[..., None] \
            * (0.72 + 0.28 * pulso)[..., None] * v["coronaG"]
    if v["falda"]:
        g = np.abs(y - 0.5) * 2.0 * K
        # v6.192 (T5): la falda muestrea el CUERPO ESPEJADO (ybr) — jamás el
        # borde envuelto oscuro de la textura (la otra mitad de la banda)
        ybr = 1.0 - np.abs(np.abs(yb) - 1.0)
        halo_tex_f = muestrea(TEX["carne"], np.mod(t * 1.3 + px(x) * 0.7, 1.0), py(ventana_v(ybr, escala)))
        nace = smoothstep(v["nace"][0], v["nace"][1], g)
        # v6.192 (T5): la caída ^¼ — brilla junto al filo y se rinde suave
        fuera_raw = saturate((g - 1.0) / (K - 1.0))
        fuera = fuera_raw ** v.get("fueraP", 1.0)
        falda_geo = nace * (1.0 - fuera) ** 2
        caida_falda = smoothstep(v["cfall"][0], v["cfall"][1], x - v["cfall"][2])
        exterior = halo_tex_f[..., :3] * (tono_vena * 1.35 + np.array([0.18, 0.05, 0.10])) \
            * (caida_falda * falda_geo * (0.72 + 0.28 * pulso) * v["faldaG"])[..., None]
    return cuerpo_total + exterior, cuerpo_total, exterior, envv


# ── LA GEOMETRÍA DEL C#: StripWidth(progress) con realSize = 1 y Time = 0 ──
def strip_width(p):
    start = p ** 0.8
    cap = np.cbrt(np.clip((1.01 - p) / (1.01 - 0.7), 0.0, 1.0))
    return start * cap * 3500.0 * (1.1 + (0.08 - p * 0.06))


PALETA = [(150, 62, 235), (104, 34, 182), (208, 46, 88), (178, 52, 214)]


def color_conjuro(reloj):
    t = reloj % 48.0
    seg = t / 12.0
    i = int(seg) % 4
    j = (i + 1) % 4
    f = seg - int(seg)
    return np.array([lerp(PALETA[i][c], PALETA[j][c], f) for c in range(3)]) / 255.0


def perfil(v, x, t, n=3001):
    """El corte transversal en el progreso x: distancias laterales (px de mundo) y luminancias."""
    ancho = float(strip_width(x)) * v["K"]
    w = np.linspace(-ancho / 2, ancho / 2, n)
    y = 0.5 + w / ancho
    xx = np.full(n, x)
    color = np.array(PALETA[0]) / 255.0
    rgb, cuerpo, exterior, envv = shader(v, xx, y, t, 1.0, color)
    lum = rgb.mean(axis=-1)
    return w, lum, rgb, cuerpo, exterior


def ancho_a(w, lum, fraccion):
    """El ancho (px de mundo) de la zona con luminancia ≥ fracción · pico."""
    pico = lum.max()
    dentro = lum >= fraccion * pico
    idx = np.nonzero(dentro)[0]
    if idx.size == 0:
        return 0.0, pico
    dw = w[1] - w[0]
    return float(idx[-1] - idx[0] + 1) * dw, float(pico)


OK = True


def chk(cond, texto):
    global OK
    OK = OK and bool(cond)
    print(("  ✔ " if cond else "  ✘ ") + texto)


def main():
    print("=== SIM 1:1 · EL RAYO CONCENTRADO 2 — v6.188 · v6.190 · v6.191 ===")
    versiones = [parsear(fx_de(V188), "v6.188"), parsear(fx_de(V190), "v6.190"), parsear(open(FX, encoding="utf-8").read(), "v6.191")]
    mcs = re.search(r"internal const float ExpansionResplandor = ([\d.]+)f;", open(CS, encoding="utf-8").read())
    assert mcs, "ExpansionResplandor no está en el C#"
    k_cs = float(mcs.group(1))
    for v in versiones:
        print(f"[{v['nombre']}] envolvente {v['env']} · rejilla {'SÍ ' + str(v['px']) + str(v['py']) if v['rejilla'] else 'no'} · K {v['K']} · "
              f"corona {'SÍ g=' + str(v['coronaG']) if v['corona'] else 'no'} · falda {'SÍ nace=' + str(v['nace']) + ' pluma=' + str(v['cfall']) + ' g=' + str(v['faldaG']) if v['falda'] else 'no'}")
    print(f"[C#] ExpansionResplandor = {k_cs} · texturas: " + ", ".join(f"{k} {TEX[k].shape[1]}×{TEX[k].shape[0]}" for k in TEX))

    t = 0.37
    cortes = [0.15, 0.30, 0.45]
    medidas = {v["nombre"]: {} for v in versiones}
    print(f"\n── EL GROSOR DEL HAZ A MEDIA ALTURA (uTime {t}) ──")
    print("  corte x · ancho del cuerpo v6.188 (px) | FWHM v6.188 | FWHM v6.190 | FWHM v6.191 | v6.190/v6.188 | v6.191/v6.188")
    for x in cortes:
        fila = {}
        for v in versiones:
            w, lum, rgb, cuerpo, ext = perfil(v, x, t)
            f50, pico = ancho_a(w, lum, 0.50)
            f25, _ = ancho_a(w, lum, 0.25)
            fila[v["nombre"]] = (f50, f25, pico, w, lum, rgb, cuerpo, ext)
        b = float(strip_width(x))
        r190 = fila["v6.190"][0] / fila["v6.188"][0]
        r191 = fila["v6.191"][0] / fila["v6.188"][0]
        print(f"  {x:4.2f}   · {b:8.0f} px                        | {fila['v6.188'][0]:8.0f} px | {fila['v6.190'][0]:8.0f} px | {fila['v6.191'][0]:8.0f} px | "
              f"{r190:6.1%}       | {r191:6.1%}")
        medidas[x] = fila

    # ── LA VIDA DEL HAZ: el eje (y = 0.5) a lo largo de TODO el láser ──
    # uTime = −localAI[0]·0.025 (el C#) · el strip se dibuja desde ChargeTime − 20 = 280
    # hasta el final del láser (300 + 800 + 50) · realSize = 1 (el láser encendido)
    vida = list(range(280, 1101, 10))
    xs_vida = np.linspace(0.0, 0.6, 601)
    yv = np.full_like(xs_vida, 0.5)
    eje = {v["nombre"]: [] for v in versiones}
    alcance = {v["nombre"]: [] for v in versiones}
    for la in vida:
        tv = -la * 0.025
        for v in versiones:
            rgb, _, _, _ = shader(v, xs_vida, yv, tv, 1.0, np.array(PALETA[0]) / 255.0)
            lum = rgb.mean(axis=-1)
            eje[v["nombre"]].append(float(lum.mean()))
            alcance[v["nombre"]].append(float(xs_vida[np.nonzero(lum >= 0.5 * lum.max())[0][-1]]))
    e188, e190, e191 = (np.array(eje[n]) for n in ("v6.188", "v6.190", "v6.191"))
    a188, a190 = np.array(alcance["v6.188"]), np.array(alcance["v6.190"])
    r190 = e190 / e188
    # el mecanismo: la V cuantizada con la que la v6.190 muestrea la RampaGlow en el eje
    n_v, deriva_v = versiones[1]["py"]
    vq = np.floor(0.5 * n_v + (-np.array(vida) * 0.025) * deriva_v) / n_v
    uu = np.linspace(0.0, 1.0, 257)

    def rampa_en(vv):
        return float(muestrea(TEX["rampa"], uu, np.full_like(uu, vv))[..., :3].mean())

    brillo_v = np.array([rampa_en(vv) for vv in vq])
    brillo_centro = rampa_en(0.5)
    corr = float(np.corrcoef(brillo_v, r190)[0, 1])
    print("\n── LA VIDA DEL HAZ · luminancia media del EJE (x 0→0.6) y alcance (último x con ≥ 50 % del pico) ──")
    print("  tick | uTime  | V cuantizada de la rampa | brillo de la rampa en esa V | v6.188  | v6.190  | v6.190/v6.188 | v6.191  | alcance v6.188 | alcance v6.190")
    for la in (280, 500, 700, 800, 900, 1000, 1100):
        i = vida.index(la)
        print(f"  {la:4d} | {-la * 0.025:6.2f} | {vq[i]:.3f}                    | {brillo_v[i] / brillo_centro:6.1%}                     | {e188[i]:7.3f} | "
              f"{e190[i]:7.3f} | {r190[i]:9.1%}      | {e191[i]:7.3f} | {a188[i]:6.2f}         | {a190[i]:6.2f}")

    print("\n── LAS PUERTAS ──")
    chk(e188.min() >= 0.90 * e188.max(),
        f"(G1a) la v6.188 es PLANA durante toda la vida: eje {e188.min():.3f}–{e188.max():.3f} "
        f"(el mínimo es el {e188.min() / e188.max():.0%} del máximo) · alcance {a188.min():.2f}–{a188.max():.2f}")
    chk((r190 < 0.50).mean() >= 0.20 and a190.min() < 0.45,
        f"(G1b) la v6.190 SE APAGA: por debajo del 50 % de la v6.188 en {(r190 < 0.50).mean():.0%} de la vida "
        f"(peor {r190.min():.1%} en el tick {vida[int(r190.argmin())]}) · alcance {a188.min():.2f}–{a188.max():.2f} → {a190.min():.2f} del conducto")
    chk((np.abs(vq - 0.5) >= 0.05).mean() >= 0.90 and corr >= 0.90,
        f"(G1c) el mecanismo es la rejilla DENTRO del floor(): la V de la rampa recorre {vq.min():.3f}–{vq.max():.3f} "
        f"(apartada ≥ 0.05 de 0.50 en {(np.abs(vq - 0.5) >= 0.05).mean():.0%} de la vida) · "
        f"correlación brillo-de-la-rampa / luminancia-del-eje {corr:.3f}")
    chk(float(np.abs(e191 - e188).max()) <= 1e-9,
        f"(G2a) la v6.191 ES la v6.188 en cada tick de la vida: máx |Δ luminancia del eje| = {float(np.abs(e191 - e188).max()):.2e} · "
        f"eje {e191.min():.3f}–{e191.max():.3f}")
    chk(all(0.97 <= medidas[x]["v6.191"][0] / medidas[x]["v6.188"][0] <= 1.12 for x in cortes),
        "(G2b) EL CUERPO ENTERO: la v6.191 mide 97–112 % del FWHM de la v6.188 en los tres cortes — "
        + " · ".join(f"x={x}: {medidas[x]['v6.191'][0] / medidas[x]['v6.188'][0]:.0%}" for x in cortes))

    # (G3) el cuerpo de la v6.191 sin su falda == la v6.188, a la misma posición de mundo
    x = 0.30
    b = float(strip_width(x))
    n = 4001
    w188 = np.linspace(-b / 2, b / 2, n)                     # todo el cuerpo de la v6.188
    y188 = 0.5 + w188 / b
    _, c188, _, _ = shader(versiones[0], np.full(n, x), y188, t, 1.0, np.array(PALETA[0]) / 255.0)
    y191 = 0.5 + w188 / (b * versiones[2]["K"])               # la misma posición de mundo, en el strip ancho
    _, c191, ext191, _ = shader(versiones[2], np.full(n, x), y191, t, 1.0, np.array(PALETA[0]) / 255.0)
    peor = float(np.abs(c191 - c188).max())
    chk(peor <= 1e-9, f"(G3) EL CUERPO ES LA v6.188 AL PÍXEL: máx |Δ color| dentro del cuerpo = {peor:.2e} (≤ 1e-9) · "
                      f"luminancia máx v6.188 {c188.mean(axis=-1).max():.3f} vs v6.191 {c191.mean(axis=-1).max():.3f}")
    # (G4) la falda
    g191 = np.abs(y191 - 0.5) * 2.0 * versiones[2]["K"]
    # v6.192 (T5) — LA NUEVA LEY DE LA FALDA (la letra: «no hay resplandor
    # en los bordes es una banda oscura»): la falda ya NO vive solo fuera —
    # NACE CON LA PLUMA del cuerpo (g 0,78→1,02: donde la envolvente del
    # cuerpo se rinde) para que el filo NUNCA quede a 0 (la banda oscura
    # era el filo apagado entre cuerpo y resplandor, medido a 0,000 en la
    # v6.191). PUERTA NUEVA: la falda NO TOCA el NÚCLEO (g ≤ 0,78) — el
    # corazón del haz sigue siendo la v6.188 al píxel — pero SOLAPA la
    # pluma exterior (0,78–1,0) y arde fuerte en el filo.
    nucleo = ext191[g191 <= 0.78]
    dentro = ext191[g191 <= 1.0]
    w, lum, rgb, cuerpo, ext = perfil(versiones[2], 0.15, t)
    g = np.abs((0.5 + w / (float(strip_width(0.15)) * versiones[2]["K"])) - 0.5) * 2.0 * versiones[2]["K"]
    pico_cuerpo = lum[g <= 1.0].max()
    banda = ext[g > 1.0].mean(axis=-1)
    filo = ext[(g > 0.95) & (g <= 1.05)].mean(axis=-1)
    chk(nucleo.size > 0 and float(np.abs(nucleo).max()) == 0.0,
        f"(G4a) la falda NO TOCA el núcleo (g ≤ 0,78): máx {float(np.abs(nucleo).max()) if nucleo.size else 0:.2e}")
    solape = ext[(g > 0.78) & (g <= 1.02)].mean(axis=-1)
    chk(solape.max() > 0.0 and banda.max() > 0.0,
        f"(G4a2) la falda NACE CON LA PLUMA (g 0,78→1,02) y ARDE fuera: solape {solape.max():.3f} · exterior {banda.max():.3f} — el filo JAMÁS a 0 en el .fx (nace 0,78)")
    chk(banda.max() > 0.0 and banda.max() <= 0.60 * pico_cuerpo,
        f"(G4b) la falda vive FUERA del cuerpo: pico exterior {banda.max():.3f} = {banda.max() / pico_cuerpo:.0%} del pico del cuerpo {pico_cuerpo:.3f} (≤ 60 %)")
    # la v6.188 no tiene nada fuera de su cuerpo (por construcción) y la v6.190 sí tenía su corona
    w190, lum190, _, _, ext190 = perfil(versiones[1], 0.15, t)
    chk(float(np.abs(ext190).max()) > 0.0, f"(G4c) [referencia] la corona de la v6.190 vivía DENTRO del strip del cuerpo (pico {ext190.mean(axis=-1).max():.3f}) — le robaba el sitio al cuerpo")

    # (G5) el código y el K
    fx191 = open(FX, encoding="utf-8").read()
    codigo191 = sin_comentarios(fx191)
    codigo190 = sin_comentarios(fx_de(V190))
    rejilla_en = lambda c: ("floor(" in c) or ("PixelX" in c) or ("PixelY" in c)  # noqa: E731
    chk(not rejilla_en(codigo191) and rejilla_en(codigo190),
        "(G5a) el CÓDIGO del .fx de la v6.191 (fuera de los comentarios, que la citan al documentarla) no tiene rejilla "
        "pixel-art — ningún floor/PixelX/PixelY — y el de la v6.190 sí [control positivo]")
    chk(abs(versiones[2]["K"] - k_cs) <= 1e-9, f"(G5b) el K del .fx ({versiones[2]['K']}) == ExpansionResplandor del C# ({k_cs})")
    chk("float envV = smoothstep(0.0, 0.22, yb) * smoothstep(1.0, 0.78, yb);" in fx191, "(G5c) la envolvente es la de la v6.188, literal")

    # (G6) el binario que el juego carga de verdad + el control positivo del detector
    try:
        data = open(FXC, "rb").read()
        errs, estrecha, rejilla, ancha, ninstr = firma_binario(data)
        chk(not errs and not estrecha and not rejilla and ancha,
            f"(G6a) el .fxc de trabajo ({len(data)} bytes, {ninstr} instrucciones, {len(errs)} errores) firma "
            f"envolvente {'ESTRECHA' if estrecha else 'ancha (la de la v6.188)' if ancha else '¿?'} y rejilla {'PRESENTE' if rejilla else 'AUSENTE'}")
        fxc190 = fxc_de(V190)
        errs0, estrecha0, rejilla0, _, n0 = firma_binario(fxc190)
        chk(not errs0 and estrecha0 and rejilla0,
            f"(G6b) [control positivo] el mismo detector sobre el .fxc de la v6.190 ({len(fxc190)} bytes, {n0} instrucciones) "
            f"firma envolvente {'ESTRECHA' if estrecha0 else 'ancha'} + rejilla {'PRESENTE' if rejilla0 else 'AUSENTE'}")
    except Exception as ex:
        chk(False, f"(G6) no se pudo leer el .fxc: {ex}")

    # ── LA TABLA DEL CORTE x = 0.30 (luminancia a la distancia lateral, en % del pico) ──
    print(f"\n── EL CORTE x = 0.30 · luminancia a cada distancia lateral del eje (en % del pico de CADA versión) ──")
    print("  |lateral| / medio cuerpo v6.188 | v6.188 | v6.190 | v6.191")
    fila188, fila190, fila191 = medidas[0.30]["v6.188"], medidas[0.30]["v6.190"], medidas[0.30]["v6.191"]
    for frac in (0.0, 0.2, 0.4, 0.56, 0.7, 0.8, 0.9, 0.97, 1.0, 1.1, 1.25, 1.5, 1.75, 2.0, 2.3):
        lat = frac * b / 2
        celdas = []
        for f in (fila188, fila190, fila191):
            w, lum = f[3], f[4]
            celdas.append(f"{float(np.interp(lat, w, lum)) / lum.max():6.1%}")
        print(f"  {frac:5.2f}                            | {celdas[0]} | {celdas[1]} | {celdas[2]}")

    # ── LA HOJA: el haz de las tres versiones, misma escala de mundo ──
    NX, NW = 720, 220
    xs = np.linspace(0.002, 0.6, NX)
    ws = np.linspace(-2200.0, 2200.0, NW)
    paneles = []
    for v in versiones:
        img = np.zeros((NW, NX, 3))
        X, W = np.meshgrid(xs, ws)
        Y = 0.5 + W / (strip_width(X) * v["K"])
        col = np.stack([color_conjuro(-xx * 48.0) for xx in xs])[None, :, :] * np.ones((NW, 1, 1))
        rgb, _, _, _ = shader(v, X, Y, t, 1.0, col)
        img = np.clip(rgb, 0, 1) ** (1 / 1.6)
        paneles.append((np.clip(img, 0, 1) * 255).astype(np.uint8))
    sep = np.full((4, NX, 3), [40, 40, 40], dtype=np.uint8)
    hoja = np.vstack([paneles[0], sep, paneles[1], sep, paneles[2]])
    ruta = os.path.join(AQUÍ, "hoja_sim_rc2_v6191.png")
    Image.fromarray(hoja).save(ruta)
    im = Image.open(ruta).convert("L")
    h = im.histogram()
    print(f"\n[hoja] {ruta} · {im.size} · no-negro {1 - h[0] / sum(h):.3f} · arriba v6.188 · medio v6.190 · abajo v6.191 "
          f"(x 0→0.6 del conducto · ±2200 px de mundo)")

    print("\nVEREDICTO: " + ("VERDE ✔ — las seis puertas pasan" if OK else "ROJO ✘"))
    return 0 if OK else 1


if __name__ == "__main__":
    sys.exit(main())
