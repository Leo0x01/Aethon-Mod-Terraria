#!/usr/bin/env python3
# gen_mascaras_v6220.py — v6.220 — GENERADOR PROPIO DE LAS MÁSCARAS DE EFECTOS.
#
# Lee las RECETAS (solo números y nombres en español) y crea cada imagen desde cero:
# perfiles analíticos + ruido procedural propio. No necesita ningún archivo ajeno:
# con este archivo y las recetas se regeneran todas las texturas del mod.
#
#   Modelos (cada cuadro = ENVOLVENTE × DETALLE):
#     separable — envolvente perfilX(x) × perfilY(y) (líneas de brillo, barridos).
#     radial    — envolvente perfil por radio × perfil por ángulo (brillos, anillos, destellos).
#     rayo      — cresta brillante que sigue la fila medida + resplandor transversal.
#     ruido     — envolvente separable con detalle dominante (humo, fuego, chispas, lava).
#     degradado — rampa de color por columna.
#     punto     — 1×1.
#   El DETALLE es la dispersión residual medida del original, hecha con ruido procedural
#   propio (nubes, crestas o células): 0 = textura lisa.
#
# Uso: python3 -I gen_mascaras_v6220.py <recetas.json> <raiz_del_mod>
import hashlib
import json
import os
import sys

import numpy as np
from PIL import Image

RAIZ_TEXTURAS = "Content/Effects/Mascaras"


def semilla(texto):
    return int(hashlib.md5(texto.encode("utf-8")).hexdigest()[:8], 16)


def perfil(valores, t):
    """Perfil de n muestras evaluado en posiciones t (0..1, centro del píxel)."""
    n = len(valores)
    return np.interp(t * n - 0.5, np.arange(n), valores)


# ----------------------------------------------------------------------------
#  RUIDO PROPIO
# ----------------------------------------------------------------------------

def ruido_valores(h, w, celdas, rng, per_x, per_y):
    """Ruido de valores con suavizado quíntico sobre una retícula de celdas cuadradas."""
    celdas = max(1, int(celdas))
    filas = max(1, int(round(celdas * h / w)))
    retic = rng.random((filas + 1, celdas + 1))
    if per_x:
        retic[:, -1] = retic[:, 0]
    if per_y:
        retic[-1, :] = retic[0, :]
    gx = np.linspace(0, celdas, w, endpoint=False)
    gy = np.linspace(0, filas, h, endpoint=False)
    x0 = np.floor(gx).astype(int)
    y0 = np.floor(gy).astype(int)
    fx = gx - x0
    fy = gy - y0
    fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10)
    fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10)
    a = retic[y0][:, x0]
    b = retic[y0][:, x0 + 1]
    c = retic[y0 + 1][:, x0]
    d = retic[y0 + 1][:, x0 + 1]
    return (a * (1 - fx) + b * fx) * (1 - fy[:, None]) + (c * (1 - fx) + d * fx) * fy[:, None]


def ruido_celulas(h, w, celdas, rng, per_x, per_y):
    """Células: 1 − distancia al punto más cercano de una retícula de puntos al azar."""
    celdas = max(1, int(celdas))
    filas = max(1, int(round(celdas * h / w)))
    puntos = rng.random((filas, celdas, 2))
    gx = np.linspace(0, celdas, w, endpoint=False)
    gy = np.linspace(0, filas, h, endpoint=False)
    x0 = np.floor(gx).astype(int)
    y0 = np.floor(gy).astype(int)
    fx = (gx - x0)[None, :]
    fy = (gy - y0)[:, None]
    mejor = np.full((h, w), 9.0)
    for oy in (-1, 0, 1):
        for ox in (-1, 0, 1):
            cx = x0[None, :] + ox
            cy = y0[:, None] + oy
            ix = cx % celdas if per_x else np.clip(cx, 0, celdas - 1)
            iy = cy % filas if per_y else np.clip(cy, 0, filas - 1)
            dx = ox + puntos[iy, ix, 0] - fx
            dy = oy + puntos[iy, ix, 1] - fy
            mejor = np.minimum(mejor, dx * dx + dy * dy)
    return 1.0 - np.sqrt(mejor) / 1.2


def fbm(h, w, celdas, rng, octavas, per_x, per_y, forma):
    """Suma de octavas (frecuencia ×2, amplitud ÷2) de ruido propio, en 0..1."""
    total = np.zeros((h, w), np.float64)
    amp, norma = 1.0, 0.0
    for o in range(octavas):
        c = celdas * (2 ** o)
        if c > max(w, h):
            break
        if forma == "celulas":
            n = ruido_celulas(h, w, c, rng, per_x, per_y)
        else:
            n = ruido_valores(h, w, c, rng, per_x, per_y)
            if forma == "crestas":
                n = 1.0 - np.abs(2.0 * n - 1.0)
        total += amp * n
        norma += amp
        amp *= 0.5
    return total / max(norma, 1e-6)


def estandarizar(n, dispersion, tope=1.6):
    """Ruido con media 1 y dispersión relativa pedida."""
    d = float(n.std())
    if d < 1e-6:
        return np.ones_like(n)
    k = min(dispersion, tope) / d
    return np.maximum(0.02, 1.0 + (n - n.mean()) * k)


# ----------------------------------------------------------------------------
#  CONSTRUCCIÓN DE UN CUADRO
# ----------------------------------------------------------------------------

def rodilla(x, techo):
    """Comprime por encima del 70 % del techo, sin recortar en seco: los picos llegan al techo."""
    k = 0.7 * techo
    exceso = np.maximum(x - k, 0.0)
    return np.minimum(x, k) + exceso / (1.0 + exceso / (0.3 * techo))


def brillo(receta, m, w, h):
    """Campo de brillo visible (0..máximo) de un cuadro: ENVOLVENTE × DETALLE.

    La envolvente es la forma medida (separable, radial o rayo); el detalle es ruido propio
    con la dispersión residual que tenía el original (0 = textura lisa).
    """
    yy, xx = np.mgrid[0:h, 0:w]
    tx = (np.arange(w) + 0.5) / w
    ty = (np.arange(h) + 0.5) / h
    px = perfil(m["x"], tx)
    py = perfil(m["y"], ty)
    per_x, per_y = m["enlosa_x"], m["enlosa_y"]
    modelo = receta["modelo"]
    media = max(m["lum_media"], 1e-4)
    techo = max(m["lum_max"], 1e-4)

    if modelo == "radial":
        dx = (xx + 0.5 - w / 2.0) / w
        dy = (yy + 0.5 - h / 2.0) / h
        r = np.sqrt(dx * dx + dy * dy) / 0.70710678
        ang = np.arctan2(dy, dx)
        rad = perfil(m["r"], np.clip(r, 0, 1))
        n_a = len(m["ang"])
        a_med = float(np.mean(m["ang"]))
        anillos = np.array(m["ang"] + m["ang"][:1])
        anv = np.interp(((ang + np.pi) / (2 * np.pi) * n_a) % n_a, np.arange(n_a + 1), anillos)
        env = rad * (anv / a_med if a_med > 1e-6 else 1.0)
    elif modelo == "rayo":
        fila = perfil(m["cresta"], tx)[None, :]
        grosor = np.maximum(perfil(m["grosor"], tx), 0.006)[None, :]
        nucleo = np.exp(-((ty[:, None] - fila) / grosor) ** 2)
        resplandor = py[:, None] / max(py.max(), 1e-6)
        # el brillo a lo largo (px) modula cresta y resplandor
        pxn = px / max(px.mean(), 1e-6)
        env = (0.55 * resplandor + 0.9 * nucleo) * pxn[None, :]
    else:
        env = np.outer(py, px)
    if env.mean() > 1e-9:
        env = env / env.mean()

    disp = float(receta.get("detalle") or 0.0)
    if disp > 0.02:
        rng = np.random.default_rng(semilla(receta["nombre"] + "#" + str(receta["medidas"].index(m))))
        celdas = 4 + round(m["rugosidad"] * 10)
        forma = "crestas" if m["asimetria"] > 0.8 else ("celulas" if m["asimetria"] < -0.3 else "nubes")
        n = fbm(h, w, celdas, rng, 5, per_x, per_y, forma)
        campo = env * estandarizar(n, disp)
    else:
        campo = env
    # el ruido es nuevo, pero los perfiles medidos deben respetarse
    if modelo in ("separable", "ruido"):
        for _ in range(3):
            campo *= env.mean(0)[None, :] / np.maximum(campo.mean(0, keepdims=True), 1e-9)
            campo *= env.mean(1)[:, None] / np.maximum(campo.mean(1, keepdims=True), 1e-9)
    elif modelo == "rayo":
        # el grosor de la cresta varía por columna: se reajusta el brillo a lo largo
        objetivo = px * (campo.sum() / max(px.sum(), 1e-9))
        campo *= objetivo[None, :] / np.maximum(campo.mean(0, keepdims=True), 1e-9)

    if campo.mean() > 1e-9:
        campo = campo * (media / campo.mean())
    # los picos se acercan al techo medido sin pasarse; el brillo medio se conserva
    for _ in range(2):
        campo = rodilla(campo, techo)
        if campo.mean() > 1e-9:
            campo = campo * (media / campo.mean())
    return np.clip(campo, 0.0, techo), (w, h)


def colorear(campo, receta, m):
    """Brillo visible → RGBA (alfa recto: tModLoader premultiplica al cargar).

    El color de cada nivel de brillo es el que tenía el original en ese nivel (bandas);
    el nivel máximo toma el color de los picos, así el brillo máximo se conserva.
    """
    maximo = max(m["lum_max"], 1e-4)
    if m.get("campo_alfa"):
        # forma negra con alfa: el color es negro y la forma va en el alfa
        rgb = np.array(m["color"], np.float64)[None, None, :] * np.ones(campo.shape + (3,))
        rgba = np.concatenate([rgb, np.clip(campo, 0.0, m["alfa_max"])[..., None]], -1)
        return np.clip(np.round(rgba * 255.0), 0, 255).astype(np.uint8)
    t = np.clip(campo / maximo, 0.0, 1.0)
    bandas = m.get("bandas") or []
    paradas = m.get("bandas_lum") or []
    if len(bandas) >= 2 and len(paradas) == len(bandas):
        # el negro puro es el nivel 0; los picos toman su color medido
        colores = np.array([[0.0, 0.0, 0.0]] + bandas + [m.get("pico") or bandas[-1]], np.float64)
        paradas = np.array([0.0] + paradas + [1.0], np.float64)
        paradas = np.maximum.accumulate(paradas + np.arange(len(paradas)) * 1e-4)
        rgb = np.stack([np.interp(t, paradas, colores[:, c]) for c in range(3)], -1)
    else:
        tinte = np.array(m["color"], np.float64)
        tinte = tinte / max(float(tinte.max()), 1e-3)
        rgb = tinte[None, None, :] * np.ones(campo.shape + (3,))
        if not receta["con_alfa"]:
            rgb = rgb * t[..., None]
    if receta["con_alfa"]:
        brillo_color = np.maximum(rgb.max(-1), 0.05)
        alfa = np.clip(campo / brillo_color, 0.0, m["alfa_max"])
        rgba = np.concatenate([rgb, alfa[..., None]], -1)
    else:
        rgba = np.concatenate([rgb, np.ones(campo.shape + (1,))], -1)
    return np.clip(np.round(rgba * 255.0), 0, 255).astype(np.uint8)


def cuadro(receta, indice):
    m = receta["medidas"][indice]
    w, h = receta["tam"]
    if receta["modelo"] == "degradado":
        cols = np.array(m["columnas"], np.float64)
        t = (np.arange(w) + 0.5) / w
        rgb = np.stack([np.interp(t * len(cols) - 0.5, np.arange(len(cols)), cols[:, c]) for c in range(3)], -1)
        fila = np.concatenate([rgb, np.ones((w, 1))], -1)
        return np.clip(np.round(np.repeat(fila[None, :, :], 8, axis=0) * 255.0), 0, 255).astype(np.uint8)
    campo, (w, h) = brillo(receta, m, w, h)
    if m["niveles"] <= 16 and max(w, h) <= 256 and m["lum_max"] > 0 and receta["modelo"] != "degradado":
        # arte de píxeles: se cuantiza al mismo número de tonos del original
        niveles = max(2, m["niveles"])
        campo = np.round(campo / m["lum_max"] * (niveles - 1)) / (niveles - 1) * m["lum_max"]
    return colorear(campo, receta, m)


def generar(recetas, raiz_mod):
    hechas, total_bytes = [], 0
    nombres = set()
    for receta in recetas:
        assert receta["nombre"] not in nombres, "nombre repetido: " + receta["nombre"]
        nombres.add(receta["nombre"])
        if receta["modelo"] == "punto":
            w, h = receta["tam"]
            c = np.array(receta["color"]) * 255.0
            a = receta["alfa"] * 255.0
            arr = np.zeros((h, w, 4), np.uint8)
            arr[..., :3] = np.clip(np.round(c), 0, 255)
            arr[..., 3] = np.clip(np.round(a), 0, 255)
            imagen = Image.fromarray(arr)
        elif receta["cuadros"] > 1:
            frames = [cuadro(receta, i) for i in range(receta["cuadros"])]
            imagen = Image.fromarray(np.concatenate(frames, 0))
        else:
            imagen = Image.fromarray(cuadro(receta, 0))
        destino = os.path.join(raiz_mod, RAIZ_TEXTURAS, receta["carpeta"], receta["nombre"] + ".png")
        os.makedirs(os.path.dirname(destino), exist_ok=True)
        imagen.save(destino, optimize=True)
        total_bytes += os.path.getsize(destino)
        hechas.append((receta["nombre"], imagen.size))
    return hechas, total_bytes


def escribir_cs(recetas, raiz_mod):
    """El catálogo en C# (constantes con nombre en español) — generado, no editable a mano."""
    lineas = [
        "// ARCHIVO GENERADO por tools/gen_mascaras_v6220.py (v6.220). No editar a mano:",
        "// se regenera desde tools/recetas_mascaras_v6220.json.",
        "namespace AethonMod.Content.VFX",
        "{",
        "    /// <summary>",
        "    /// EL CATÁLOGO DE MÁSCARAS: una constante por textura de efectos del mod.",
        "    /// El valor es la ruta relativa dentro de Content/Effects/Mascaras.",
        "    /// </summary>",
        "    public static class Mascaras",
        "    {",
    ]
    for r in recetas:
        lineas.append('        public const string %s = "%s/%s";' % (r["nombre"], r["carpeta"], r["nombre"]))
    lineas += [
        "",
        "        /// <summary>Ficha de cada máscara, en el mismo orden que las constantes.</summary>",
        "        public static readonly FichaMascara[] Todas = new FichaMascara[]",
        "        {",
    ]
    for r in recetas:
        m = r.get("medidas", [{}])[0] if r.get("medidas") else {}
        lineas.append('            new FichaMascara("%s", "%s", "%s", %d, %s, %s, %s),' % (
            r["nombre"], r["carpeta"], r["modelo"], r["cuadros"],
            "true" if m.get("enlosa_x") else "false", "true" if m.get("enlosa_y") else "false",
            "true" if r["con_alfa"] else "false"))
    lineas += ["        };", "    }", "}", ""]
    destino = os.path.join(raiz_mod, "Content/VFX/Mascaras.Generado.cs")
    with open(destino, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(lineas))


def main():
    recetas = json.load(open(sys.argv[1], encoding="utf-8"))
    raiz_mod = sys.argv[2]
    hechas, total = generar(recetas, raiz_mod)
    escribir_cs(recetas, raiz_mod)
    print("texturas generadas:", len(hechas), "· bytes:", total)
    grandes = sorted(hechas, key=lambda h: -h[1][0] * h[1][1])[:5]
    print("las más grandes:", grandes)


if __name__ == "__main__":
    main()
