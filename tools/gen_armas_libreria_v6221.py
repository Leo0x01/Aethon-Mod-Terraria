#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_armas_libreria_v6221.py — v6.221 — LAS TEXTURAS DE LAS ARMAS DE LA LIBRERÍA
DE EFECTOS (la letra: «con lo nuevo crea nuevas armas, luego ponlas en una
bolsa y dasela al jugador»).

Método propio (el mismo de las máscaras de la v6.220): cada sprite se
compone con DISTANCIAS con signo (cápsulas, elipses, cajas giradas, discos
recortados) sobre un lienzo 4× supermuestreado, con luz alta-izquierda,
contorno oscuro de 1 píxel y un halo de color fuera del cuerpo. Después se
reduce con Lanczos. Nada se copia de fuera: los dibujos salen de estas
funciones y llevan nombre en español.

  python3 tools/gen_armas_libreria_v6221.py
"""
import math
import pathlib

import numpy as np
from PIL import Image, ImageFilter

RAIZ = pathlib.Path(__file__).resolve().parent.parent
MOD = RAIZ / "AethonMod" / "Content"
DESTINOS = {
    "armas": MOD / "Weapons" / "Libreria",
    "proyectiles": MOD / "Projectiles" / "Libreria",
    "bolsas": MOD / "Items" / "Bolsas",
}
HOJA = RAIZ.parent.parent / "download" / "v6.221" / "hoja_armas_libreria_v6.221.png"

S = 4                                   # supermuestreo (4×4 muestras por píxel)
CONTORNO = np.array([10.0, 7.0, 20.0])  # el borde oscuro de la casa


# ── las distancias con signo ───────────────────────────────────────────────
def sd_capsula(x, y, a, b, r):
    """Distancia a un segmento AB menos su radio (una cápsula)."""
    px, py = x - a[0], y - a[1]
    bx, by = b[0] - a[0], b[1] - a[1]
    h = np.clip((px * bx + py * by) / max(1e-9, bx * bx + by * by), 0.0, 1.0)
    return np.hypot(px - bx * h, py - by * h) - r


def sd_elipse(x, y, c, rx, ry, ang=0.0):
    """Elipse (aproximada): elipse girada «ang» radianes."""
    ca, sa = math.cos(-ang), math.sin(-ang)
    u = (x - c[0]) * ca - (y - c[1]) * sa
    v = (x - c[0]) * sa + (y - c[1]) * ca
    k = np.hypot(u / rx, v / ry)
    return (k - 1.0) * min(rx, ry)


def sd_caja(x, y, c, hw, hh, ang=0.0):
    """Caja girada (medias caras hw y hh)."""
    ca, sa = math.cos(-ang), math.sin(-ang)
    u = np.abs((x - c[0]) * ca - (y - c[1]) * sa) - hw
    v = np.abs((x - c[0]) * sa + (y - c[1]) * ca) - hh
    return np.hypot(np.maximum(u, 0.0), np.maximum(v, 0.0)) + np.minimum(np.maximum(u, v), 0.0)


def sd_trayecto(x, y, puntos, r):
    """La unión de varias cápsulas que siguen una línea de puntos."""
    d = None
    for i in range(len(puntos) - 1):
        c = sd_capsula(x, y, puntos[i], puntos[i + 1], r)
        d = c if d is None else np.minimum(d, c)
    return d


class Lienzo:
    """Un sprite: cuerpo pintado por capas, halo de color y contorno."""

    def __init__(self, ancho, alto, origen=(0.0, 0.0)):
        self.w, self.h = ancho, alto
        # «origen» desplaza el dibujo: cada sprite lleva 2 px de margen para el
        # contorno y el halo, y así nada se corta en el borde del lienzo
        xs = (np.arange(ancho * S) + 0.5) / S - origen[0]
        ys = (np.arange(alto * S) + 0.5) / S - origen[1]
        self.x, self.y = np.meshgrid(xs, ys)
        self.rgb = np.zeros(self.x.shape + (3,))
        self.cuerpo = np.zeros(self.x.shape, dtype=bool)
        self.halo = np.zeros(self.x.shape + (4,))   # r, g, b, alfa (aditivo)

    def trazo(self, dist, color, luz=0.22, brillo=None, nucleo=None):
        """Pinta una forma: «color» (RGB 0..255) sombreado con la luz alta-izquierda.
        «nucleo» = distancia de una zona más clara en el centro de la forma."""
        dentro = dist <= 0.0
        if not dentro.any():
            return
        # la luz: el borde alto-izquierdo de la forma es lo más cercano a la luz
        gx = np.roll(dist, -1, axis=1) - np.roll(dist, 1, axis=1)
        gy = np.roll(dist, -1, axis=0) - np.roll(dist, 1, axis=0)
        pend = np.hypot(gx, gy)
        cerca_luz = pend > 1e-6
        factor = np.full(dist.shape, 0.86)
        if cerca_luz.any():
            nx = np.where(cerca_luz, -gx / np.maximum(pend, 1e-9), 0.0)
            ny = np.where(cerca_luz, -gy / np.maximum(pend, 1e-9), 0.0)
            # la normal apunta hacia FUERA; la luz viene de arriba-izquierda (−0.6, −0.8)
            lambert = np.clip((nx * -0.6 + ny * -0.8 - 0.15) / 0.85, 0.0, 1.0)
            factor = 0.64 + luz + (0.36 - luz) * lambert
        tono = np.array(color, dtype=float)[None, None, :] * factor[:, :, None]
        if brillo is not None:
            chispa = dentro & (factor > 0.64 + luz + (0.36 - luz) * 0.88)
            tono = np.where(chispa[:, :, None], np.array(brillo, dtype=float)[None, None, :], tono)
        if nucleo is not None:
            t = np.clip(1.0 + nucleo / 2.0, 0.0, 1.0)[:, :, None]   # 1 en el centro → 0 a 2 px
            claro = tono * 0.35 + np.array([255.0, 255.0, 255.0]) * 0.65
            tono = tono * (1.0 - t) + claro * t
        self.rgb = np.where(dentro[:, :, None], tono, self.rgb)
        self.cuerpo |= dentro

    def resplandor(self, dist, color, radio=3.0, fuerza=0.55):
        """Halo suave alrededor de una forma (fuera del cuerpo)."""
        d = np.maximum(dist, 0.0)
        alfa = fuerza * np.clip(1.0 - d / radio, 0.0, 1.0) ** 2
        alfa = np.where(self.cuerpo, 0.0, alfa)
        mejor = alfa > self.halo[:, :, 3]
        self.halo[:, :, :3] = np.where(mejor[:, :, None], np.array(color, dtype=float)[None, None, :], self.halo[:, :, :3])
        self.halo[:, :, 3] = np.maximum(self.halo[:, :, 3], alfa)

    def imagen(self):
        """Baja a 1× con contorno oscuro de 1 píxel y el halo por fuera."""
        cuerpo = Image.fromarray((self.cuerpo * 255).astype(np.uint8))
        # el contorno: el cuerpo dilatado 1 píxel (un cuadrado de 2·S+1 muestras)
        dilatado = np.array(cuerpo.filter(ImageFilter.MaxFilter(2 * S + 1))) > 0
        rgb = np.where(self.cuerpo[:, :, None], self.rgb, CONTORNO[None, None, :])
        alfa = dilatado.astype(float)
        alto, ancho = alfa.shape
        # el halo se suma después del cuerpo: dentro del contorno no se ve
        mezcla = self.halo[:, :, 3:4]
        rgb = rgb * (1.0 - mezcla) + self.halo[:, :, :3] * mezcla
        alfa = np.maximum(alfa, self.halo[:, :, 3])
        imagen = np.concatenate([np.clip(rgb, 0, 255), np.clip(alfa[:, :, None] * 255.0, 0, 255)], axis=2)
        chica = Image.fromarray(imagen.astype(np.uint8)).resize((self.w, self.h), Image.LANCZOS)
        # los píxeles casi transparentes se limpian (evita flecos de color)
        datos = np.array(chica).astype(float)
        a = datos[:, :, 3:4] / 255.0
        datos[:, :, :3] = np.where(a > 0.004, datos[:, :, :3] / np.maximum(a, 0.004), 0.0)
        datos[:, :, 3] = np.where(a[:, :, 0] < 0.08, 0.0, datos[:, :, 3])
        return Image.fromarray(np.clip(datos, 0, 255).astype(np.uint8))


# ── las paletas ────────────────────────────────────────────────────────────
ORO = (236, 196, 92)
ORO_CLARO = (255, 244, 196)
TRUENO = (128, 200, 255)
TRUENO_CLARO = (236, 250, 255)
LAVA = (255, 132, 36)
LAVA_CLARA = (255, 224, 140)
HIERRO = (78, 82, 98)
HIERRO_OSCURO = (48, 50, 62)
TINTA = (126, 62, 200)
TINTA_CLARA = (206, 168, 255)
PLATA = (226, 224, 244)
PLATA_SOMBRA = (150, 132, 222)
LATON = (198, 152, 72)
LATON_OSCURO = (124, 88, 40)
MADERA = (104, 68, 44)
CUERO = (128, 82, 54)
CUERO_OSCURO = (92, 56, 38)
PLASMA = (255, 170, 60)
ESCRACHA = (120, 200, 255)
VIOLETA = (160, 118, 255)


def aguja_del_alba():
    l = Lienzo(40, 40, (2, 2))
    astil = sd_capsula(l.x, l.y, (7.5, 29.5), (26.0, 11.0), 1.25)
    punta = sd_elipse(l.x, l.y, (28.6, 8.4), 4.6, 2.1, math.radians(-45))
    l.trazo(astil, ORO, luz=0.26, brillo=ORO_CLARO)
    l.trazo(punta, ORO_CLARO, luz=0.1, nucleo=sd_elipse(l.x, l.y, (28.6, 8.4), 2.2, 0.9, math.radians(-45)))
    # el penacho: tres plumitas de oro en la cola
    for dx, dy in ((-2.6, 2.4), (0.2, 3.6), (2.6, 1.6)):
        pluma = sd_elipse(l.x, l.y, (7.5 + dx, 29.5 + dy), 2.4, 1.15, math.radians(-45))
        l.trazo(pluma, (214, 164, 70), luz=0.2, brillo=ORO)
    l.resplandor(punta, (255, 214, 120), radio=4.0, fuerza=0.5)
    return l.imagen()


def dardo_del_trueno():
    l = Lienzo(40, 40, (2, 2))
    puntos = [(9.0, 30.0), (18.0, 21.5), (13.5, 17.5), (24.5, 7.5)]
    rayo = sd_trayecto(l.x, l.y, puntos, 1.7)
    nucleo = sd_trayecto(l.x, l.y, puntos, 0.6)
    l.trazo(rayo, TRUENO, luz=0.2, nucleo=nucleo)
    cabeza = sd_elipse(l.x, l.y, (26.2, 6.0), 3.4, 1.9, math.radians(-47))
    l.trazo(cabeza, TRUENO_CLARO, luz=0.05)
    l.resplandor(rayo, (120, 190, 255), radio=4.0, fuerza=0.55)
    return l.imagen()


def farol_de_lava():
    l = Lienzo(40, 40, (2, 2))
    # el cuerpo de hierro y su vidrio de lava
    cuerpo = sd_caja(l.x, l.y, (18.0, 20.5), 7.4, 8.2)
    l.trazo(cuerpo, HIERRO, luz=0.2, brillo=(118, 124, 146))
    vidrio = sd_elipse(l.x, l.y, (18.0, 20.5), 4.6, 5.6)
    l.trazo(vidrio, LAVA, luz=0.08, nucleo=sd_elipse(l.x, l.y, (18.0, 21.0), 2.0, 2.6))
    # las rejas del farol (dos barras de hierro sobre el vidrio)
    for dx in (-2.3, 2.3):
        barra = sd_caja(l.x, l.y, (18.0 + dx, 20.5), 0.55, 5.8)
        l.trazo(barra, HIERRO_OSCURO, luz=0.1)
    tapa = sd_caja(l.x, l.y, (18.0, 10.9), 5.6, 2.1)
    l.trazo(tapa, HIERRO_OSCURO, luz=0.18, brillo=(96, 100, 118))
    base = sd_caja(l.x, l.y, (18.0, 29.6), 6.2, 1.5)
    l.trazo(base, HIERRO_OSCURO, luz=0.16, brillo=(96, 100, 118))
    aro = sd_elipse(l.x, l.y, (18.0, 6.6), 2.3, 2.5)
    hueco = sd_elipse(l.x, l.y, (18.0, 6.3), 1.0, 1.2)
    l.trazo(aro, LATON, luz=0.2, brillo=(236, 204, 120))
    l.trazo(hueco, (0, 0, 0), luz=0.0)
    l.resplandor(vidrio, LAVA, radio=4.5, fuerza=0.6)
    return l.imagen()


def silaba_suelta():
    l = Lienzo(40, 40, (2, 2))
    # la letra que se escapa: una ese de tinta
    puntos = []
    for i in range(13):
        t = i / 12.0
        puntos.append((18.0 + 5.4 * math.sin(t * math.tau), 9.5 + 16.5 * t))
    letra = sd_trayecto(l.x, l.y, puntos, 1.9)
    nucleo = sd_trayecto(l.x, l.y, puntos[2:10], 0.7)
    l.trazo(letra, TINTA, luz=0.16, nucleo=nucleo)
    # el remate y las gotas
    remate = sd_capsula(l.x, l.y, (24.0, 10.2), (27.5, 12.6), 1.9)
    l.trazo(remate, TINTA, luz=0.16, brillo=TINTA_CLARA)
    for c, r in (((14.6, 30.4), 1.25), ((22.6, 29.2), 0.95), ((19.4, 32.0), 0.7)):
        gota = sd_elipse(l.x, l.y, c, r, r * 1.15)
        l.trazo(gota, (96, 46, 160), luz=0.14, brillo=TINTA)
    l.resplandor(letra, VIOLETA, radio=4.0, fuerza=0.5)
    return l.imagen()


def barrido_de_cometa(n=36, escala=1.0, origen=(0, 0)):
    """La hoja en media luna (el mismo dibujo para el arma y su proyectil)."""
    l = Lienzo(n + 2 * int(origen[0]), n + 2 * int(origen[1]), origen)
    m = escala
    c = n * 0.5
    luna = np.maximum(sd_elipse(l.x, l.y, (c, c), 12.5 * m, 12.5 * m),
                     -sd_elipse(l.x, l.y, (c + 5.2 * m, c - 5.0 * m), 11.4 * m, 11.4 * m))
    filo = np.maximum(sd_elipse(l.x, l.y, (c, c), 12.5 * m, 12.5 * m),
                      -sd_elipse(l.x, l.y, (c + 4.2 * m, c - 4.0 * m), 12.2 * m, 12.2 * m))
    l.trazo(luna, PLATA_SOMBRA, luz=0.12)
    l.trazo(filo, PLATA, luz=0.1, brillo=(252, 252, 255))
    # la cabeza del cometa: el cuerno de abajo a la izquierda
    cabeza = sd_elipse(l.x, l.y, (c - 7.6 * m, c + 8.2 * m), 3.1 * m, 3.1 * m)
    l.trazo(cabeza, (255, 250, 236), luz=0.05)
    l.resplandor(luna, VIOLETA, radio=4.5, fuerza=0.5)
    return l.imagen()


def faro(color, clara):
    l = Lienzo(40, 40, (2, 2))
    ang = math.radians(-46)
    mango = sd_caja(l.x, l.y, (10.6, 27.4), 2.5, 4.6, ang)
    l.trazo(mango, MADERA, luz=0.2, brillo=(140, 96, 62))
    cuerpo = sd_caja(l.x, l.y, (16.4, 21.2), 5.6, 7.2, ang)
    l.trazo(cuerpo, LATON, luz=0.2, brillo=(240, 206, 130))
    # la abrazadera oscura del cuerpo
    abrazadera = sd_caja(l.x, l.y, (13.6, 24.4), 5.7, 1.0, ang)
    l.trazo(abrazadera, LATON_OSCURO, luz=0.12, brillo=(170, 124, 60))
    bocel = sd_elipse(l.x, l.y, (25.4, 11.6), 5.2, 5.2)
    l.trazo(bocel, LATON_OSCURO, luz=0.16, brillo=(170, 124, 60))
    lente = sd_elipse(l.x, l.y, (25.4, 11.6), 3.5, 3.5)
    l.trazo(lente, color, luz=0.05, nucleo=sd_elipse(l.x, l.y, (25.4, 11.6), 1.4, 1.4))
    l.resplandor(lente, clara, radio=5.5, fuerza=0.65)
    return l.imagen()


def bolsa():
    l = Lienzo(36, 36, (2, 2))
    cuerpecillo = sd_caja(l.x, l.y, (16.0, 19.5), 9.2, 7.6)
    l.trazo(cuerpecillo, CUERO, luz=0.18, brillo=(166, 112, 74))
    solapa = sd_caja(l.x, l.y, (16.0, 13.6), 9.8, 3.9)
    l.trazo(solapa, CUERO_OSCURO, luz=0.16, brillo=(128, 84, 56))
    correa = sd_trayecto(l.x, l.y, [(7.4, 11.2), (11.0, 5.2), (16.0, 3.6), (21.0, 5.2), (24.6, 11.2)], 1.25)
    l.trazo(correa, (58, 36, 26), luz=0.14, brillo=(96, 62, 44))
    broche = sd_elipse(l.x, l.y, (16.0, 16.6), 2.1, 2.1)
    l.trazo(broche, ORO, luz=0.14, nucleo=sd_elipse(l.x, l.y, (15.6, 16.2), 0.7, 0.7))
    # LA CINTA DE LUZ: las tres familias de la librería (fuego, tinta, escarcha)
    tramos = [
        ([(6.8, 24.2), (11.0, 22.4)], (255, 170, 60)),
        ([(11.0, 22.4), (16.0, 21.6), (21.0, 22.4)], VIOLETA),
        ([(21.0, 22.4), (25.2, 24.2)], ESCRACHA),
    ]
    for puntos, color in tramos:
        cinta = sd_trayecto(l.x, l.y, puntos, 1.15)
        l.trazo(cinta, color, luz=0.04, brillo=(255, 255, 255))
        l.resplandor(cinta, color, radio=3.0, fuerza=0.45)
    return l.imagen()


def nucleo_aguja():
    l = Lienzo(33, 14, (2, 2))
    astil = sd_capsula(l.x, l.y, (3.0, 5.0), (18.0, 5.0), 1.05)
    punta = sd_elipse(l.x, l.y, (21.0, 5.0), 4.2, 1.9)
    l.trazo(astil, ORO, luz=0.2, nucleo=sd_capsula(l.x, l.y, (4.0, 5.0), (17.0, 5.0), 0.35))
    l.trazo(punta, ORO_CLARO, luz=0.04)
    l.resplandor(punta, (255, 220, 130), radio=3.5, fuerza=0.55)
    return l.imagen()


def nucleo_dardo():
    l = Lienzo(33, 16, (2, 2))
    puntos = [(3.0, 7.6), (9.0, 4.6), (13.0, 6.6)]
    rayo = sd_trayecto(l.x, l.y, puntos, 1.35)
    l.trazo(rayo, TRUENO, luz=0.16, nucleo=sd_trayecto(l.x, l.y, puntos, 0.45))
    cabeza = sd_elipse(l.x, l.y, (19.2, 6.0), 6.2, 2.6)
    l.trazo(cabeza, TRUENO_CLARO, luz=0.04)
    l.resplandor(cabeza, (140, 205, 255), radio=3.5, fuerza=0.6)
    return l.imagen()


def nucleo_lava():
    l = Lienzo(26, 26, (2, 2))
    # la bola de lava: naranja vivo con centro caliente y costras oscuras
    bola = sd_elipse(l.x, l.y, (11.0, 11.0), 7.6, 7.6)
    l.trazo(bola, LAVA, luz=0.06, nucleo=sd_elipse(l.x, l.y, (10.4, 10.4), 3.2, 3.2))
    for c, r in (((6.4, 7.0), 1.5), ((15.2, 13.8), 1.8), ((9.4, 16.6), 1.2), ((14.6, 5.6), 1.0)):
        costra = sd_elipse(l.x, l.y, c, r, r * 0.8)
        l.trazo(costra, (132, 52, 20), luz=0.08, brillo=(180, 84, 30))
    l.resplandor(bola, LAVA, radio=4.5, fuerza=0.6)
    return l.imagen()


def nucleo_silaba():
    l = Lienzo(28, 28, (2, 2))
    puntos = []
    for i in range(13):
        t = i / 12.0
        puntos.append((12.0 + 4.4 * math.sin(t * math.tau), 4.6 + 14.8 * t))
    letra = sd_trayecto(l.x, l.y, puntos, 2.0)
    l.trazo(letra, TINTA, luz=0.12, nucleo=sd_trayecto(l.x, l.y, puntos[2:10], 0.7))
    l.resplandor(letra, VIOLETA, radio=4.0, fuerza=0.55)
    return l.imagen()


def nucleo_faro():
    l = Lienzo(24, 24, (2, 2))
    bocel = sd_elipse(l.x, l.y, (10.0, 10.0), 7.4, 7.4)
    l.trazo(bocel, LATON_OSCURO, luz=0.16, brillo=(170, 124, 60))
    lente = sd_elipse(l.x, l.y, (10.0, 10.0), 5.2, 5.2)
    l.trazo(lente, (255, 250, 240), luz=0.02, nucleo=sd_elipse(l.x, l.y, (10.0, 10.0), 2.0, 2.0))
    l.resplandor(lente, (255, 236, 200), radio=5.0, fuerza=0.6)
    return l.imagen()


SPRITES = {
    "armas/AgujaDelAlba": aguja_del_alba,
    "armas/DardoDelTrueno": dardo_del_trueno,
    "armas/FarolDeLava": farol_de_lava,
    "armas/SilabaSuelta": silaba_suelta,
    "armas/BarridoDeCometa": lambda: barrido_de_cometa(36, 1.0, (2, 2)),
    "armas/FaroDePlasma": lambda: faro(PLASMA, (255, 190, 110)),
    "armas/FaroDeEscarcha": lambda: faro(ESCRACHA, (170, 226, 255)),
    "proyectiles/AgujaDelAlbaProyectil": nucleo_aguja,
    "proyectiles/DardoDelTruenoProyectil": nucleo_dardo,
    "proyectiles/FarolDeLavaProyectil": nucleo_lava,
    "proyectiles/SilabaSueltaProyectil": nucleo_silaba,
    "proyectiles/BarridoDeCometaProyectil": lambda: barrido_de_cometa(36, 1.12, (2, 2)),
    "proyectiles/FaroDePlasmaProyectil": nucleo_faro,
    "bolsas/BolsaDeLasArmasDeEfectos": bolsa,
}


def main():
    hoja = Image.new("RGBA", (len(SPRITES) * 132, 300), (26, 14, 36, 255))
    for i, (nombre, dibujar) in enumerate(SPRITES.items()):
        carpeta, archivo = nombre.split("/")
        imagen = dibujar()
        destino = DESTINOS[carpeta] / (archivo + ".png")
        destino.parent.mkdir(parents=True, exist_ok=True)
        imagen.save(destino)
        # la hoja de revisión: cada sprite a 6× (o menos si pasa del alto)
        zoom = min(6, 240 // max(imagen.size))
        grande = imagen.resize((imagen.width * zoom, imagen.height * zoom), Image.NEAREST)
        hoja.alpha_composite(grande, (i * 132 + (120 - grande.width) // 2, (250 - grande.height) // 2))
        print(f"{nombre}.png  {imagen.width}×{imagen.height}  {destino.stat().st_size} B")
    HOJA.parent.mkdir(parents=True, exist_ok=True)
    hoja.save(HOJA)
    print("hoja:", HOJA)


if __name__ == "__main__":
    main()
