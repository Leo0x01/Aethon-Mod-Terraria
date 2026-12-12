#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_texturas_v6222.py — v6.222 — LAS TEXTURAS DE LAS ARMAS DE LA LIBRERÍA
COMBINADA Y DE SUS POLVOS.

La letra: «crea nuevas armas al menos 20 con esta nueva librería combinada»,
«crea nuevas texturas de polvo o dust para usar como efectos de polvo» y
«todas las texturas deben estar nombradas en español».

Método propio (el de las armas de la v6.220 y v6.221, sin copiar nada de
fuera): los iconos se componen con DISTANCIAS CON SIGNO (cápsulas, elipses,
cajas giradas, polígonos convexos) sobre un lienzo 4× supermuestreado, con luz
alta-izquierda, contorno oscuro de 1 píxel y halo de color. Los polvos son
MÁSCARAS blancas (la forma vive en el alfa y el juego las tiñe): estrellas
afiladas, glifos, esquirlas, bocanadas irregulares, anillos finos y plumas —
ninguna es un rectángulo ni un círculo plano.

  python3 tools/gen_texturas_v6222.py
"""
import math
import os
import pathlib
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_armas_libreria_v6221 import (  # noqa: E402
    Lienzo, S, sd_capsula, sd_elipse, sd_caja, sd_trayecto,
    ORO, ORO_CLARO, TRUENO, TRUENO_CLARO, LAVA, LAVA_CLARA, HIERRO, HIERRO_OSCURO,
    TINTA, TINTA_CLARA, PLATA, PLATA_SOMBRA, LATON, LATON_OSCURO, MADERA,
    CUERO, CUERO_OSCURO, VIOLETA,
)

RAIZ = pathlib.Path(__file__).resolve().parent.parent
MOD = RAIZ / "AethonMod" / "Content"
HOJA = RAIZ.parent.parent / "download" / "v6.222" / "hoja_texturas_v6.222.png"

IRA = (150, 62, 235)
IRA_CLARA = (214, 170, 255)
ALBA = (255, 196, 84)
ALBA_CLARA = (255, 240, 190)
ECLIPSE = (122, 34, 176)
ECLIPSE_CLARA = (206, 48, 112)
MAREA = (56, 142, 255)
MAREA_CLARA = (96, 232, 236)
ROJO = (208, 46, 88)
HIELO = (120, 200, 255)
HIELO_CLARO = (236, 250, 255)
VERDE = (96, 224, 150)
CRISTAL = (186, 214, 255)


# ── las piezas que faltaban ────────────────────────────────────────────────
def sd_poligono(x, y, puntos):
    """Polígono CONVEXO: el máximo de sus semiplanos (distancia exacta)."""
    area = 0.0
    for i in range(len(puntos)):
        a, b = puntos[i], puntos[(i + 1) % len(puntos)]
        area += a[0] * b[1] - b[0] * a[1]
    lado = 1.0 if area > 0 else -1.0
    d = None
    for i in range(len(puntos)):
        a, b = puntos[i], puntos[(i + 1) % len(puntos)]
        ex, ey = b[0] - a[0], b[1] - a[1]
        largo = math.hypot(ex, ey) or 1.0
        nx, ny = lado * ey / largo, -lado * ex / largo
        di = (x - a[0]) * nx + (y - a[1]) * ny
        d = di if d is None else np.maximum(d, di)
    return d


def sd_estrella(x, y, centro, radio, puntas, cintura, fase=-math.pi / 2):
    """Estrella afilada: la unión de «puntas» rombos alargados."""
    cx, cy = centro
    d = None
    for i in range(puntas):
        a = fase + i * math.tau / puntas
        ca, sa = math.cos(a), math.sin(a)
        rombo = [
            (cx - ca * cintura, cy - sa * cintura),
            (cx + sa * cintura, cy - ca * cintura),
            (cx + ca * radio, cy + sa * radio),
            (cx - sa * cintura, cy + ca * cintura),
        ]
        r = sd_poligono(x, y, rombo)
        d = r if d is None else np.minimum(d, r)
    return d


def sd_anillo(x, y, centro, radio, grosor):
    return np.abs(np.hypot(x - centro[0], y - centro[1]) - radio) - grosor


def regular(centro, radio, lados, fase=-math.pi / 2):
    return [(centro[0] + radio * math.cos(fase + i * math.tau / lados),
             centro[1] + radio * math.sin(fase + i * math.tau / lados)) for i in range(lados)]


def llama(x, y, centro, radio, altura):
    """Una gota de fuego: dos elipses unidas (ninguna es un círculo plano)."""
    ancha = sd_elipse(x, y, (centro[0], centro[1] + altura * 0.25), radio, radio * 1.25)
    alta = sd_elipse(x, y, (centro[0], centro[1] - altura * 0.3), radio * 0.52, altura * 0.7)
    return np.minimum(ancha, alta)


class Mascara:
    """Una textura de polvo: blanca, con la forma en el alfa."""

    def __init__(self, ancho, alto):
        self.w, self.h = ancho, alto
        xs = (np.arange(ancho * S) + 0.5) / S
        ys = (np.arange(alto * S) + 0.5) / S
        self.x, self.y = np.meshgrid(xs, ys)
        self.alfa = np.zeros(self.x.shape)

    def sumar(self, alfa):
        self.alfa = np.maximum(self.alfa, np.clip(alfa, 0.0, 1.0))

    def suave(self, dist, borde=0.6, brillo=0.3):
        """Forma nítida con el borde fundido y un aliento alrededor."""
        self.sumar(np.clip(-dist / borde, 0.0, 1.0) ** 0.8)
        self.sumar(brillo * np.exp(-np.maximum(dist, 0.0) / 1.6) * (dist > -borde * 0.5))

    def imagen(self):
        alto, ancho = self.alfa.shape
        imagen = np.concatenate([np.full((alto, ancho, 3), 255.0), self.alfa[:, :, None] * 255.0], axis=2)
        chica = Image.fromarray(imagen.astype(np.uint8)).resize((self.w, self.h), Image.LANCZOS)
        datos = np.array(chica).astype(float)
        # los píxeles casi transparentes se limpian: la forma muere antes del borde
        datos[:, :, 3] = np.where(datos[:, :, 3] < 5, 0.0, datos[:, :, 3])
        # LA VENTANA DEL LIENZO: el alfa se funde a cero en los últimos tres
        # píxeles (y es cero en la primera fila y columna). Sin ella, el
        # aliento de las formas llegaba al borde y la auditoría v6.222 lo
        # denunciaba como «máscara cortada».
        dx = np.arange(self.w, dtype=float)
        dy = np.arange(self.h, dtype=float)
        al_borde = np.minimum(np.minimum(dx, dx[::-1])[None, :], np.minimum(dy, dy[::-1])[:, None]) + 0.5
        datos[:, :, 3] *= np.clip((al_borde - 0.5) / 3.0, 0.0, 1.0)
        datos[:, :, :3] = 255.0
        return Image.fromarray(np.clip(datos, 0, 255).astype(np.uint8))


# ── LOS POLVOS (máscaras blancas) ──────────────────────────────────────────
def polvo_brasa():
    """La brasa de haz: una estrella de cuatro puntas afilada, sin disco."""
    m = Mascara(32, 32)
    x, y = m.x - 16.0, m.y - 16.0
    astroide = np.abs(x) ** 0.5 + np.abs(y) ** 0.5
        # 9 px de punta a punta de eje: 9^0.5 = 3
    forma = astroide - 3.0
    m.sumar(np.clip(-forma / 0.16, 0.0, 1.0) ** 0.7)
    m.sumar(0.9 * np.exp(-(x * x + y * y) / 9.0))          # el corazón caliente, pequeño
    return m.imagen()


def polvo_chispa():
    """La chispa rúnica: un glifo de tres trazos (una letra que arde)."""
    m = Mascara(24, 24)
    trazo = sd_capsula(m.x, m.y, (9.5, 4.0), (9.5, 20.0), 1.15)
    rama1 = sd_capsula(m.x, m.y, (9.5, 7.5), (17.0, 3.6), 1.0)
    rama2 = sd_capsula(m.x, m.y, (9.5, 12.5), (17.0, 8.6), 1.0)
    m.suave(np.minimum(trazo, np.minimum(rama1, rama2)), borde=0.45, brillo=0.45)
    return m.imagen()


def polvo_fragmento():
    """El fragmento de estela: una esquirla larga y puntiaguda."""
    m = Mascara(32, 10)
    x, y = m.x - 16.0, m.y - 5.0
    cuerpo = np.abs(y) - 1.5 * np.clip(1.0 - (x / 15.0) ** 2, 0.0, 1.0) ** 0.45
    m.suave(cuerpo, borde=0.4, brillo=0.35)
    m.sumar(0.85 * np.exp(-(y * y) / 0.9) * np.clip(1.0 - np.abs(x) / 14.0, 0.0, 1.0))
    return m.imagen()


def polvo_humo():
    """El humo de tinta: una bocanada irregular (siete lóbulos) y grano."""
    m = Mascara(48, 48)
    forma = None
    for cx, cy, r in ((24, 26, 11), (15, 21, 8.5), (33, 21, 8.5), (22, 14, 7.5),
                      (30, 28, 7.5), (14, 30, 6.5), (35, 30, 6.5), (24, 34, 6.0)):
        lobo = sd_elipse(m.x, m.y, (cx, cy), r, r * 0.92)
        forma = lobo if forma is None else np.minimum(forma, lobo)
    grano = (0.5 + 0.22 * np.sin(m.x * 0.95 + 1.3) * np.sin(m.y * 1.1 + 0.7)
             + 0.14 * np.sin(m.x * 1.9 + m.y * 0.8) + 0.14 * np.cos(m.y * 2.3 - m.x * 0.6))
    alfa = np.clip(-forma / 2.6, 0.0, 1.0) ** 0.9 * (0.62 + 0.38 * grano)
    m.sumar(alfa)
    m.sumar(0.35 * np.clip(-forma / 5.0, 0.0, 1.0))
    return m.imagen()


def polvo_anillo():
    """El anillo de onda: un aro fino con el aliento por fuera."""
    m = Mascara(48, 48)
    d = np.hypot(m.x - 24.0, m.y - 24.0) - 19.5
    m.sumar(np.exp(-(d * d) / 0.9))
    m.sumar(0.3 * np.exp(-np.abs(d) / 2.4))
    return m.imagen()


def polvo_pluma():
    """La pluma de luz: un eje y nueve pares de barbas que se acortan."""
    m = Mascara(36, 12)
    eje = sd_capsula(m.x, m.y, (2.0, 6.0), (33.0, 6.0), 0.5)
    m.suave(eje, borde=0.35, brillo=0.2)
    barbas = None
    for i in range(9):
        x0 = 4.0 + i * 3.0
        largo = 4.6 * (1.0 - i / 13.0)
        arriba = sd_capsula(m.x, m.y, (x0, 6.0), (x0 + 4.2, 6.0 - largo), 0.42)
        abajo = sd_capsula(m.x, m.y, (x0, 6.0), (x0 + 4.2, 6.0 + largo), 0.42)
        b = np.minimum(arriba, abajo)
        barbas = b if barbas is None else np.minimum(barbas, b)
    m.suave(barbas, borde=0.3, brillo=0.3)
    return m.imagen()


# ── LOS ICONOS DE LAS ARMAS (40×40) ────────────────────────────────────────
def libro_con_haz(color, clara, tapa=CUERO, tapa_oscura=CUERO_OSCURO):
    """El grimorio abierto y el haz que nace de sus páginas."""
    l = Lienzo(40, 40, (2, 2))
    izq = sd_poligono(l.x, l.y, [(5.5, 14.0), (17.5, 16.5), (17.5, 31.0), (5.5, 28.0)])
    der = sd_poligono(l.x, l.y, [(19.5, 16.5), (31.5, 14.0), (31.5, 28.0), (19.5, 31.0)])
    l.trazo(izq, tapa, luz=0.2, brillo=(166, 112, 74))
    l.trazo(der, tapa_oscura, luz=0.16, brillo=(128, 84, 56))
    l.trazo(sd_capsula(l.x, l.y, (18.5, 16.5), (18.5, 31.0), 1.1), LATON_OSCURO, luz=0.18)
    for dy in (0.0, 2.6, 5.2):
        l.trazo(sd_capsula(l.x, l.y, (8.0, 19.0 + dy), (15.5, 20.2 + dy), 0.32), (214, 200, 166), luz=0.0)
        l.trazo(sd_capsula(l.x, l.y, (21.5, 20.2 + dy), (29.0, 19.0 + dy), 0.32), (196, 182, 150), luz=0.0)
    camino = [(18.5, 17.0), (21.5, 13.0), (26.0, 8.5), (33.0, 3.5)]
    haz = sd_trayecto(l.x, l.y, camino, 1.6)
    l.trazo(haz, color, luz=0.04, nucleo=sd_trayecto(l.x, l.y, camino, 0.55))
    l.trazo(sd_estrella(l.x, l.y, (33.0, 3.5), 3.4, 4, 0.7), clara, luz=0.0)
    l.resplandor(haz, clara, radio=4.0, fuerza=0.6)
    return l.imagen()


def aguja_del_cometa():
    l = Lienzo(40, 40, (2, 2))
    for i, (desde, color) in enumerate((((6.0, 31.0), (150, 70, 30)), ((9.5, 28.0), LAVA))):
        cola = sd_capsula(l.x, l.y, desde, (14.0 + i * 3.0, 23.5 - i * 3.0), 1.5 - i * 0.3)
        l.trazo(cola, color, luz=0.1)
    astil = sd_capsula(l.x, l.y, (13.0, 24.0), (28.0, 9.0), 1.1)
    punta = sd_estrella(l.x, l.y, (30.5, 6.5), 4.6, 4, 0.75, fase=0.0)
    l.trazo(astil, ORO, luz=0.24, nucleo=sd_capsula(l.x, l.y, (14.0, 23.0), (27.0, 10.0), 0.35))
    l.trazo(punta, ORO_CLARO, luz=0.0)
    l.resplandor(punta, (255, 214, 120), radio=4.5, fuerza=0.65)
    return l.imagen()


def prisma():
    l = Lienzo(40, 40, (2, 2))
    cuerpo = sd_poligono(l.x, l.y, regular((18.0, 19.0), 12.5, 6))
    alma = sd_poligono(l.x, l.y, regular((18.0, 19.0), 7.0, 6))
    l.trazo(cuerpo, CRISTAL, luz=0.2, brillo=(236, 244, 255))
    l.trazo(alma, (255, 250, 255), luz=0.04)
    # LOS SIETE ÁNGULOS: una luz distinta en cada esquina y la séptima en el centro
    luces = [(255, 110, 110), (255, 196, 84), (150, 240, 120), (110, 220, 255), (130, 140, 255), (214, 130, 255)]
    for i, c in enumerate(luces):
        a = -math.pi / 2 + i * math.tau / 6
        l.trazo(sd_elipse(l.x, l.y, (18.0 + 12.5 * math.cos(a), 19.0 + 12.5 * math.sin(a)), 1.7, 1.7), c, luz=0.0)
    l.trazo(sd_estrella(l.x, l.y, (18.0, 19.0), 5.4, 7, 1.0), (255, 255, 255), luz=0.0)
    l.resplandor(alma, (190, 210, 255), radio=4.5, fuerza=0.55)
    return l.imagen()


def serpiente():
    l = Lienzo(40, 40, (2, 2))
    puntos = []
    for i in range(15):
        t = i / 14.0
        puntos.append((18.0 + 7.5 * math.sin(t * math.tau * 0.85 + 0.4), 31.0 - 22.0 * t))
    cuerpo = sd_trayecto(l.x, l.y, puntos, 2.3)
    nucleo = sd_trayecto(l.x, l.y, puntos[2:12], 0.8)
    l.trazo(cuerpo, TINTA, luz=0.16, nucleo=nucleo)
    cabeza = sd_elipse(l.x, l.y, (21.5, 7.6), 3.6, 2.6, math.radians(20))
    l.trazo(cabeza, (96, 46, 160), luz=0.1, brillo=TINTA_CLARA)
    l.trazo(sd_elipse(l.x, l.y, (22.6, 6.9), 0.7, 0.7), (255, 250, 255), luz=0.0)
    for c, r in (((10.0, 12.0), 1.2), ((26.5, 18.0), 0.95), ((9.5, 22.0), 0.75)):
        l.trazo(sd_elipse(l.x, l.y, c, r, r * 1.2), (96, 46, 160), luz=0.12, brillo=TINTA)
    l.resplandor(cuerpo, VIOLETA, radio=4.0, fuerza=0.5)
    return l.imagen()


def latigo():
    l = Lienzo(40, 40, (2, 2))
    mango = sd_caja(l.x, l.y, (9.4, 28.6), 2.1, 4.4, math.radians(45))
    l.trazo(mango, MADERA, luz=0.2, brillo=(140, 96, 62))
    l.trazo(sd_caja(l.x, l.y, (12.6, 25.4), 2.4, 0.8, math.radians(45)), LATON, luz=0.16)
    puntos = [(14.0, 24.0), (17.5, 25.0), (21.5, 22.0), (24.0, 16.5), (27.5, 13.0), (31.0, 12.0)]
    lonja = sd_trayecto(l.x, l.y, puntos, 1.15)
    l.trazo(lonja, (150, 70, 40), luz=0.18, nucleo=sd_trayecto(l.x, l.y, puntos[2:], 0.4))
    punta = sd_estrella(l.x, l.y, (32.5, 10.0), 4.2, 4, 0.8)
    l.trazo(punta, ORO_CLARO, luz=0.0)
    l.resplandor(punta, (255, 214, 120), radio=4.5, fuerza=0.6)
    return l.imagen()


def ojos():
    l = Lienzo(40, 40, (2, 2))
    for cx, giro in ((11.0, -1), (25.0, 1)):
        blanca = sd_elipse(l.x, l.y, (cx, 19.0), 7.2, 4.6)
        l.trazo(blanca, (246, 242, 252), luz=0.12, brillo=(255, 255, 255))
        iris = sd_elipse(l.x, l.y, (cx + 1.4 * giro, 19.0), 3.2, 3.2)
        l.trazo(iris, IRA, luz=0.1, nucleo=sd_elipse(l.x, l.y, (cx + 1.4 * giro, 19.0), 1.2, 1.2))
        l.resplandor(iris, IRA_CLARA, radio=3.5, fuerza=0.5)
    hilo = sd_capsula(l.x, l.y, (14.0, 10.5), (22.0, 10.5), 0.5)
    l.trazo(hilo, PLATA, luz=0.0)
    l.trazo(sd_estrella(l.x, l.y, (18.0, 10.5), 2.8, 4, 0.6), PLATA, luz=0.0)
    return l.imagen()


def columna():
    l = Lienzo(40, 40, (2, 2))
    for cx, cy, r in ((12.5, 8.5, 4.2), (18.5, 6.6, 5.0), (24.5, 8.5, 4.2)):
        l.trazo(sd_elipse(l.x, l.y, (cx, cy), r, r * 0.86), (236, 234, 246), luz=0.16, brillo=(255, 255, 255))
    columna = sd_capsula(l.x, l.y, (18.5, 11.0), (18.5, 32.0), 2.7)
    l.trazo(columna, ALBA, luz=0.06, nucleo=sd_capsula(l.x, l.y, (18.5, 12.0), (18.5, 31.0), 0.9))
    rayo = sd_trayecto(l.x, l.y, [(27.0, 11.0), (29.5, 16.0), (27.5, 16.5), (30.5, 22.0)], 0.7)
    l.trazo(rayo, TRUENO_CLARO, luz=0.0)
    l.resplandor(columna, ALBA_CLARA, radio=4.0, fuerza=0.55)
    return l.imagen()


def veredicto():
    l = Lienzo(40, 40, (2, 2))
    sello = sd_anillo(l.x, l.y, (18.0, 19.0), 11.5, 1.5)
    l.trazo(sello, ORO, luz=0.18, brillo=ORO_CLARO)
    estrella = sd_estrella(l.x, l.y, (18.0, 19.0), 8.6, 7, 1.9)
    l.trazo(estrella, ALBA, luz=0.04, nucleo=sd_estrella(l.x, l.y, (18.0, 19.0), 3.0, 7, 1.1))
    for i in range(7):
        a = -math.pi / 2 + i * math.tau / 7
        l.trazo(sd_elipse(l.x, l.y, (18.0 + 11.5 * math.cos(a), 19.0 + 11.5 * math.sin(a)), 1.5, 1.5), ORO_CLARO, luz=0.0)
    l.resplandor(estrella, ALBA_CLARA, radio=4.5, fuerza=0.6)
    return l.imagen()


def hilo():
    l = Lienzo(40, 40, (2, 2))
    aguja = sd_capsula(l.x, l.y, (5.5, 30.5), (24.0, 12.0), 0.85)
    l.trazo(aguja, PLATA, luz=0.2, brillo=(252, 252, 255))
    l.trazo(sd_elipse(l.x, l.y, (6.2, 29.8), 1.3, 1.3), HIERRO_OSCURO, luz=0.1)
    for c in ((13.0, 23.0), (19.5, 16.5), (26.0, 10.0)):
        l.trazo(sd_anillo(l.x, l.y, c, 2.6, 0.55), LATON, luz=0.14)
    cosido = sd_trayecto(l.x, l.y, [(7.0, 31.5), (13.0, 19.0), (19.5, 21.0), (26.0, 5.5), (31.0, 9.0), (34.0, 4.0)], 0.6)
    l.trazo(cosido, ROJO, luz=0.04, brillo=(255, 150, 170))
    l.resplandor(cosido, (255, 120, 150), radio=3.0, fuerza=0.45)
    return l.imagen()


def trueno():
    l = Lienzo(40, 40, (2, 2))
    for radio, alfa in ((5.0, TRUENO_CLARO), (9.0, TRUENO), (13.0, (90, 150, 230))):
        l.trazo(sd_anillo(l.x, l.y, (16.0, 22.0), radio, 0.7), alfa, luz=0.1)
    rayo = sd_trayecto(l.x, l.y, [(17.0, 21.0), (22.0, 15.0), (25.5, 15.5), (31.0, 8.5)], 1.1)
    l.trazo(rayo, TRUENO_CLARO, luz=0.04, nucleo=sd_trayecto(l.x, l.y, [(17.0, 21.0), (22.0, 15.0), (25.5, 15.5), (31.0, 8.5)], 0.35))
    l.resplandor(rayo, TRUENO, radio=4.0, fuerza=0.6)
    return l.imagen()


def pendulo():
    l = Lienzo(40, 40, (2, 2))
    l.trazo(sd_elipse(l.x, l.y, (18.0, 5.5), 2.0, 2.0), LATON, luz=0.16, brillo=(236, 204, 120))
    varilla = sd_capsula(l.x, l.y, (18.0, 6.0), (18.0, 23.0), 0.75)
    l.trazo(varilla, PLATA, luz=0.16)
    pesa = sd_elipse(l.x, l.y, (18.0, 27.5), 5.4, 5.4)
    l.trazo(pesa, MAREA, luz=0.1, nucleo=sd_elipse(l.x, l.y, (16.6, 26.2), 1.8, 1.8))
    l.trazo(sd_anillo(l.x, l.y, (18.0, 27.5), 5.4, 0.5), ORO, luz=0.1)
    for c in ((9.0, 20.0), (27.5, 16.0), (25.0, 31.0)):
        l.trazo(llama(l.x, l.y, c, 1.1, 2.4), MAREA_CLARA, luz=0.02)
    l.resplandor(pesa, MAREA_CLARA, radio=4.0, fuerza=0.55)
    return l.imagen()


def brujula():
    l = Lienzo(40, 40, (2, 2))
    l.trazo(sd_elipse(l.x, l.y, (18.0, 19.0), 13.0, 13.0), LATON, luz=0.2, brillo=(240, 206, 130))
    l.trazo(sd_elipse(l.x, l.y, (18.0, 19.0), 10.0, 10.0), (30, 24, 44), luz=0.12)
    aguja_n = sd_poligono(l.x, l.y, [(16.6, 20.4), (19.4, 20.4), (18.0, 9.5)])
    aguja_s = sd_poligono(l.x, l.y, [(16.6, 17.6), (19.4, 17.6), (18.0, 28.5)])
    l.trazo(aguja_n, ROJO, luz=0.1)
    l.trazo(aguja_s, PLATA, luz=0.1)
    l.trazo(sd_elipse(l.x, l.y, (18.0, 19.0), 1.5, 1.5), ORO_CLARO, luz=0.0)
    for i in range(8):
        a = i * math.tau / 8
        l.trazo(sd_elipse(l.x, l.y, (18.0 + 11.5 * math.cos(a), 19.0 + 11.5 * math.sin(a)), 0.7, 0.7), ORO_CLARO, luz=0.0)
    l.resplandor(aguja_n, (255, 130, 150), radio=3.0, fuerza=0.4)
    return l.imagen()


def reloj_de_las_dos_lunas():
    l = Lienzo(40, 40, (2, 2))
    for cy in (7.2, 31.0):
        l.trazo(sd_caja(l.x, l.y, (18.0, cy), 9.6, 1.9), LATON, luz=0.2, brillo=(240, 206, 130))
    arriba = sd_poligono(l.x, l.y, [(9.6, 9.2), (26.4, 9.2), (18.0, 20.0)])
    abajo = sd_poligono(l.x, l.y, [(18.0, 20.4), (9.6, 29.0), (26.4, 29.0)])
    l.trazo(np.minimum(arriba, abajo), CRISTAL, luz=0.14, brillo=(240, 246, 255))
    arena_arriba = sd_poligono(l.x, l.y, [(11.2, 11.4), (24.8, 11.4), (18.0, 19.6)])
    arena_abajo = sd_poligono(l.x, l.y, [(13.6, 27.8), (22.4, 27.8), (18.0, 22.6)])
    l.trazo(arena_arriba, IRA, luz=0.06)
    l.trazo(arena_abajo, ALBA, luz=0.06)
    l.trazo(sd_capsula(l.x, l.y, (18.0, 19.6), (18.0, 27.4), 0.35), (255, 244, 214), luz=0.0)
    for cx in (7.6, 28.4):
        l.trazo(sd_capsula(l.x, l.y, (cx, 7.6), (cx, 30.6), 0.75), LATON_OSCURO, luz=0.16)
    l.resplandor(arena_arriba, IRA_CLARA, radio=3.5, fuerza=0.45)
    l.resplandor(arena_abajo, ALBA_CLARA, radio=3.5, fuerza=0.45)
    return l.imagen()


def chispa_runica():
    l = Lienzo(40, 40, (2, 2))
    piedra = sd_caja(l.x, l.y, (18.0, 20.0), 8.6, 9.8, math.radians(8))
    l.trazo(piedra, HIERRO, luz=0.2, brillo=(118, 124, 146))
    glifo = np.minimum(sd_capsula(l.x, l.y, (17.0, 12.5), (17.0, 27.5), 1.15),
                       np.minimum(sd_capsula(l.x, l.y, (17.0, 16.0), (23.5, 12.5), 1.0),
                                  sd_capsula(l.x, l.y, (17.0, 20.5), (23.5, 17.0), 1.0)))
    l.trazo(glifo, IRA_CLARA, luz=0.02, nucleo=glifo + 0.6)
    l.resplandor(glifo, IRA, radio=4.0, fuerza=0.65)
    return l.imagen()


def fuego_fatuo():
    l = Lienzo(40, 40, (2, 2))
    l.trazo(sd_capsula(l.x, l.y, (9.0, 33.0), (17.5, 26.5), 1.0), MADERA, luz=0.18)
    l.trazo(sd_capsula(l.x, l.y, (15.0, 34.0), (18.0, 28.0), 0.7), (72, 52, 36), luz=0.1)
    exterior = llama(l.x, l.y, (21.0, 20.0), 5.4, 11.5)
    l.trazo(exterior, (60, 120, 230), luz=0.06)
    interior = llama(l.x, l.y, (21.4, 22.0), 3.2, 7.0)
    l.trazo(interior, (170, 240, 255), luz=0.02)
    corazon = llama(l.x, l.y, (21.6, 23.4), 1.4, 3.2)
    l.trazo(corazon, (255, 255, 255), luz=0.0)
    l.resplandor(exterior, (110, 200, 255), radio=5.0, fuerza=0.65)
    return l.imagen()


def abanico():
    l = Lienzo(40, 40, (2, 2))
    tonos = ((246, 242, 255), (214, 196, 255), (178, 150, 255), (150, 112, 240), (120, 86, 214))
    for i, ang in enumerate((-58, -29, 0, 29, 58)):
        a = math.radians(ang - 90)
        cx = 18.0 + 10.5 * math.cos(a)
        cy = 30.0 + 10.5 * math.sin(a)
        pluma = sd_elipse(l.x, l.y, (cx, cy), 3.0, 10.5, a + math.pi / 2)
        l.trazo(pluma, tonos[i], luz=0.1, brillo=(255, 255, 255))
    l.trazo(sd_elipse(l.x, l.y, (18.0, 30.0), 2.6, 2.6), ORO, luz=0.14, nucleo=sd_elipse(l.x, l.y, (17.4, 29.4), 0.8, 0.8))
    return l.imagen()


def jabalina():
    l = Lienzo(40, 40, (2, 2))
    astil = sd_capsula(l.x, l.y, (6.0, 30.0), (25.0, 11.0), 1.15)
    l.trazo(astil, MADERA, luz=0.2, brillo=(140, 96, 62))
    l.trazo(sd_caja(l.x, l.y, (22.6, 13.4), 2.0, 0.7, math.radians(45)), LATON, luz=0.14)
    cabeza = sd_poligono(l.x, l.y, [(24.0, 12.0), (29.5, 4.0), (32.0, 9.5)])
    l.trazo(cabeza, HIELO, luz=0.06, nucleo=sd_poligono(l.x, l.y, [(25.0, 11.5), (29.2, 5.6), (30.8, 9.4)]))
    for dx, dy in ((-1.6, -1.2), (1.0, 1.8)):
        l.trazo(sd_elipse(l.x, l.y, (28.4 + dx, 8.0 + dy), 0.7, 0.7), HIELO_CLARO, luz=0.0)
    l.resplandor(cabeza, HIELO, radio=4.5, fuerza=0.6)
    return l.imagen()


def relampago_encadenado():
    l = Lienzo(40, 40, (2, 2))
    l.trazo(sd_anillo(l.x, l.y, (9.0, 29.0), 4.2, 1.0), LATON, luz=0.16, brillo=(236, 204, 120))
    l.trazo(sd_anillo(l.x, l.y, (31.0, 10.0), 4.2, 1.0), LATON, luz=0.16, brillo=(236, 204, 120))
    puntos = [(11.5, 26.5), (19.0, 19.0), (16.0, 18.5), (23.5, 11.5), (20.5, 11.0), (28.5, 6.0)]
    rayo = sd_trayecto(l.x, l.y, puntos, 1.15)
    l.trazo(rayo, TRUENO, luz=0.04, nucleo=sd_trayecto(l.x, l.y, puntos, 0.4))
    l.resplandor(rayo, TRUENO_CLARO, radio=4.5, fuerza=0.65)
    return l.imagen()


def cometa_de_tinta():
    l = Lienzo(40, 40, (2, 2))
    cola = sd_trayecto(l.x, l.y, [(25.0, 14.0), (20.0, 20.0), (14.0, 24.0), (7.0, 26.5)], 2.3)
    l.trazo(cola, TINTA, luz=0.1, nucleo=sd_trayecto(l.x, l.y, [(24.0, 15.0), (18.0, 22.0)], 0.7))
    cabeza = sd_elipse(l.x, l.y, (27.0, 12.0), 5.0, 5.0)
    l.trazo(cabeza, (96, 46, 160), luz=0.1, nucleo=sd_elipse(l.x, l.y, (26.0, 11.0), 1.8, 1.8))
    for c, r in (((10.0, 31.0), 1.3), ((19.0, 30.0), 0.9), ((6.5, 19.5), 0.8)):
        l.trazo(sd_elipse(l.x, l.y, c, r, r * 1.15), (96, 46, 160), luz=0.12, brillo=TINTA)
    l.resplandor(cabeza, VIOLETA, radio=4.5, fuerza=0.6)
    return l.imagen()


def anillos():
    l = Lienzo(40, 40, (2, 2))
    l.trazo(sd_anillo(l.x, l.y, (14.0, 23.0), 8.6, 1.25), IRA, luz=0.12, brillo=IRA_CLARA)
    l.trazo(sd_anillo(l.x, l.y, (23.5, 17.0), 8.6, 1.25), (84, 40, 160), luz=0.12, brillo=IRA_CLARA)
    l.trazo(sd_anillo(l.x, l.y, (27.0, 26.5), 5.2, 1.0), ROJO, luz=0.12, brillo=(255, 150, 170))
    l.resplandor(sd_anillo(l.x, l.y, (23.5, 17.0), 8.6, 1.25), IRA_CLARA, radio=3.5, fuerza=0.5)
    return l.imagen()


def vela():
    l = Lienzo(40, 40, (2, 2))
    l.trazo(sd_caja(l.x, l.y, (18.0, 25.0), 4.6, 7.6), (246, 238, 210), luz=0.2, brillo=(255, 252, 240))
    l.trazo(sd_caja(l.x, l.y, (18.0, 31.6), 6.4, 1.5), LATON, luz=0.2, brillo=(240, 206, 130))
    l.trazo(sd_capsula(l.x, l.y, (18.0, 17.4), (18.0, 15.2), 0.35), (70, 56, 44), luz=0.0)
    llama_fuego = llama(l.x, l.y, (18.0, 11.0), 2.9, 6.4)
    l.trazo(llama_fuego, ALBA, luz=0.04, nucleo=llama(l.x, l.y, (18.2, 12.2), 1.2, 2.8))
    for i in range(6):
        a = i * math.tau / 6 + 0.3
        l.trazo(sd_elipse(l.x, l.y, (18.0 + 9.0 * math.cos(a), 10.6 + 9.0 * math.sin(a)), 0.8, 0.8), ALBA_CLARA, luz=0.0)
    l.resplandor(llama_fuego, ALBA_CLARA, radio=5.0, fuerza=0.7)
    return l.imagen()


def cuerno():
    l = Lienzo(40, 40, (2, 2))
    tramos = [((9.0, 30.5), (14.5, 24.5), 2.6), ((14.5, 24.5), (20.5, 18.0), 3.5), ((20.5, 18.0), (28.5, 9.0), 4.6)]
    for (a, b, r) in tramos:
        l.trazo(sd_capsula(l.x, l.y, a, b, r), MAREA, luz=0.16, brillo=MAREA_CLARA)
    l.trazo(sd_elipse(l.x, l.y, (28.5, 9.0), 4.6, 4.6), (40, 90, 190), luz=0.1, brillo=MAREA_CLARA)
    l.trazo(sd_elipse(l.x, l.y, (9.0, 30.5), 3.2, 3.2), (28, 56, 130), luz=0.1)
    for radio in (5.5, 8.5):
        l.trazo(sd_anillo(l.x, l.y, (9.0, 30.5), radio, 0.55), MAREA_CLARA, luz=0.1)
    l.resplandor(sd_elipse(l.x, l.y, (28.5, 9.0), 4.6, 4.6), MAREA_CLARA, radio=4.0, fuerza=0.55)
    return l.imagen()


def arpa():
    l = Lienzo(40, 40, (2, 2))
    marco = sd_trayecto(l.x, l.y, [(10.0, 31.0), (9.5, 11.0), (14.0, 6.5), (24.0, 6.5), (27.5, 11.0)], 1.7)
    l.trazo(marco, ORO, luz=0.2, brillo=ORO_CLARO)
    base = sd_caja(l.x, l.y, (18.5, 31.0), 9.6, 1.9)
    l.trazo(base, LATON_OSCURO, luz=0.16, brillo=(170, 124, 60))
    for x0 in (13.5, 16.5, 19.5, 22.5):
        l.trazo(sd_capsula(l.x, l.y, (x0, 9.4 if x0 < 15 else 8.4), (x0, 29.4), 0.32), PLATA, luz=0.0)
    estrella = sd_estrella(l.x, l.y, (31.0, 7.5), 5.4, 7, 1.2)
    l.trazo(estrella, (255, 250, 255), luz=0.0)
    l.resplandor(estrella, VIOLETA, radio=4.0, fuerza=0.6)
    return l.imagen()


# ── LOS NÚCLEOS DE LOS PROYECTILES ─────────────────────────────────────────
def nucleo_glifo():
    l = Lienzo(22, 22, (1, 1))
    glifo = np.minimum(sd_capsula(l.x, l.y, (8.5, 4.0), (8.5, 18.0), 1.25),
                       np.minimum(sd_capsula(l.x, l.y, (8.5, 7.5), (15.0, 3.6), 1.05),
                                  sd_capsula(l.x, l.y, (8.5, 12.5), (15.0, 8.6), 1.05)))
    l.trazo(glifo, IRA_CLARA, luz=0.02, nucleo=glifo + 0.6)
    l.resplandor(glifo, IRA, radio=3.5, fuerza=0.7)
    return l.imagen()


def nucleo_llama():
    l = Lienzo(22, 28, (1, 1))
    exterior = llama(l.x, l.y, (10.0, 14.0), 5.2, 11.0)
    l.trazo(exterior, (60, 120, 230), luz=0.06)
    interior = llama(l.x, l.y, (10.4, 16.0), 3.1, 6.6)
    l.trazo(interior, (170, 240, 255), luz=0.02, nucleo=llama(l.x, l.y, (10.6, 17.0), 1.3, 3.0))
    l.resplandor(exterior, (110, 200, 255), radio=4.5, fuerza=0.7)
    return l.imagen()


def nucleo_pluma():
    l = Lienzo(30, 12, (1, 1))
    eje = sd_capsula(l.x, l.y, (2.0, 6.0), (27.0, 6.0), 0.55)
    l.trazo(eje, (255, 255, 255), luz=0.0)
    for i in range(7):
        x0 = 3.0 + i * 3.2
        largo = 4.0 * (1.0 - i / 11.0)
        l.trazo(sd_elipse(l.x, l.y, (x0 + 2.0, 6.0 - largo * 0.5), 2.2, 0.75, math.radians(-40)), (226, 214, 255), luz=0.08)
        l.trazo(sd_elipse(l.x, l.y, (x0 + 2.0, 6.0 + largo * 0.5), 2.2, 0.75, math.radians(40)), (200, 180, 255), luz=0.08)
    l.resplandor(eje, VIOLETA, radio=3.0, fuerza=0.55)
    return l.imagen()


def nucleo_jabalina():
    l = Lienzo(34, 12, (1, 1))
    astil = sd_capsula(l.x, l.y, (3.0, 9.5), (21.0, 5.0), 0.95)
    l.trazo(astil, MADERA, luz=0.16)
    cabeza = sd_poligono(l.x, l.y, [(20.5, 5.8), (31.5, 2.2), (26.0, 8.6)])
    l.trazo(cabeza, HIELO, luz=0.04, nucleo=sd_poligono(l.x, l.y, [(21.5, 5.6), (29.4, 3.0), (26.2, 7.6)]))
    l.resplandor(cabeza, HIELO, radio=3.5, fuerza=0.65)
    return l.imagen()


def nucleo_rayo():
    l = Lienzo(30, 16, (1, 1))
    puntos = [(2.0, 12.5), (10.0, 7.5), (12.0, 9.5), (19.0, 4.0), (21.0, 6.0), (28.0, 2.5)]
    rayo = sd_trayecto(l.x, l.y, puntos, 1.0)
    l.trazo(rayo, TRUENO, luz=0.04, nucleo=sd_trayecto(l.x, l.y, puntos, 0.35))
    l.resplandor(rayo, TRUENO_CLARO, radio=3.5, fuerza=0.7)
    return l.imagen()


def nucleo_cometa():
    l = Lienzo(30, 20, (1, 1))
    cola = sd_trayecto(l.x, l.y, [(21.0, 7.5), (15.0, 11.5), (6.0, 15.5)], 1.8)
    l.trazo(cola, TINTA, luz=0.1, nucleo=sd_trayecto(l.x, l.y, [(20.0, 8.0), (13.0, 12.5)], 0.55))
    cabeza = sd_elipse(l.x, l.y, (22.5, 6.5), 4.4, 4.4)
    l.trazo(cabeza, (96, 46, 160), luz=0.1, nucleo=sd_elipse(l.x, l.y, (21.6, 5.6), 1.5, 1.5))
    l.resplandor(cabeza, VIOLETA, radio=3.5, fuerza=0.65)
    return l.imagen()


def nucleo_anillo():
    l = Lienzo(30, 30, (1, 1))
    aro = sd_anillo(l.x, l.y, (13.0, 13.0), 10.0, 1.7)
    l.trazo(aro, IRA, luz=0.1, brillo=IRA_CLARA)
    l.resplandor(aro, IRA_CLARA, radio=3.5, fuerza=0.6)
    return l.imagen()


def nucleo_vela():
    l = Lienzo(18, 26, (1, 1))
    l.trazo(sd_caja(l.x, l.y, (8.0, 18.0), 3.4, 6.4), (246, 238, 210), luz=0.18)
    fuego = llama(l.x, l.y, (8.0, 7.4), 2.6, 5.8)
    l.trazo(fuego, ALBA, luz=0.04, nucleo=llama(l.x, l.y, (8.2, 8.4), 1.0, 2.4))
    l.resplandor(fuego, ALBA_CLARA, radio=4.0, fuerza=0.7)
    return l.imagen()


def nucleo_ola():
    l = Lienzo(32, 20, (1, 1))
    puntos = []
    for i in range(13):
        t = i / 12.0
        puntos.append((3.0 + 26.0 * t, 13.0 - 7.5 * math.sin(t * math.pi)))
    ola = sd_trayecto(l.x, l.y, puntos, 1.5)
    l.trazo(ola, MAREA, luz=0.06, nucleo=sd_trayecto(l.x, l.y, puntos[2:11], 0.5))
    l.resplandor(ola, MAREA_CLARA, radio=3.5, fuerza=0.65)
    return l.imagen()


def nucleo_estrella():
    l = Lienzo(22, 22, (1, 1))
    estrella = sd_estrella(l.x, l.y, (10.0, 10.0), 8.4, 7, 1.9)
    l.trazo(estrella, (255, 250, 255), luz=0.0)
    l.resplandor(estrella, VIOLETA, radio=3.5, fuerza=0.7)
    return l.imagen()


ARMAS = {
    "IraDeUnSerExterior": lambda: libro_con_haz(IRA, IRA_CLARA),
    "IraDeUnSerExteriorAlba": lambda: libro_con_haz(ALBA, ALBA_CLARA),
    "IraDeUnSerExteriorEclipse": lambda: libro_con_haz(ECLIPSE, ECLIPSE_CLARA, (70, 40, 60), (52, 28, 44)),
    "IraDeUnSerExteriorMarea": lambda: libro_con_haz(MAREA, MAREA_CLARA, (40, 62, 110), (30, 44, 84)),
    "AgujaDelCometa": aguja_del_cometa,
    "PrismaDeLosSieteAngulos": prisma,
    "SerpienteDeTinta": serpiente,
    "LatigoDeCometa": latigo,
    "OjosDelEspejo": ojos,
    "ColumnaDelCielo": columna,
    "VeredictoDelAlba": veredicto,
    "HiloQueCose": hilo,
    "TruenoDelEco": trueno,
    "PenduloEmpapado": pendulo,
    "BrujulaQueFija": brujula,
    "RelojDeLasDosLunas": reloj_de_las_dos_lunas,
    "ChispaRunica": chispa_runica,
    "FuegoFatuo": fuego_fatuo,
    "AbanicoDePlumas": abanico,
    "JabalinaDeEscarcha": jabalina,
    "RelampagoEncadenado": relampago_encadenado,
    "CometaDeTinta": cometa_de_tinta,
    "AnillosDelVacio": anillos,
    "VelaDelAlba": vela,
    "CuernoDeLaMarea": cuerno,
    "ArpaDeEstrellas": arpa,
}

NUCLEOS = {
    "ChispaRunicaProyectil": nucleo_glifo,
    "FuegoFatuoProyectil": nucleo_llama,
    "AbanicoDePlumasProyectil": nucleo_pluma,
    "JabalinaDeEscarchaProyectil": nucleo_jabalina,
    "RelampagoEncadenadoProyectil": nucleo_rayo,
    "CometaDeTintaProyectil": nucleo_cometa,
    "AnillosDelVacioProyectil": nucleo_anillo,
    "VelaDelAlbaProyectil": nucleo_vela,
    "CuernoDeLaMareaProyectil": nucleo_ola,
    "ArpaDeEstrellasProyectil": nucleo_estrella,
}

POLVOS = {
    "PolvoBrasaDeHaz": polvo_brasa,
    "PolvoChispaRunica": polvo_chispa,
    "PolvoFragmentoDeEstela": polvo_fragmento,
    "PolvoHumoDeTinta": polvo_humo,
    "PolvoAnilloDeOnda": polvo_anillo,
    "PolvoPlumaDeLuz": polvo_pluma,
}

DESTINOS = {
    "arma": MOD / "Weapons" / "Libreria",
    "nucleo": MOD / "Projectiles" / "Libreria",
    "polvo": MOD / "Dusts",
}


def main():
    todas = ([("arma", n, f) for n, f in ARMAS.items()] + [("nucleo", n, f) for n, f in NUCLEOS.items()]
             + [("polvo", n, f) for n, f in POLVOS.items()])
    columnas = 9
    hoja = Image.new("RGBA", (columnas * 150, ((len(todas) + columnas - 1) // columnas) * 170), (26, 14, 36, 255))
    for i, (clase, nombre, dibujar) in enumerate(todas):
        imagen = dibujar()
        destino = DESTINOS[clase] / (nombre + ".png")
        destino.parent.mkdir(parents=True, exist_ok=True)
        imagen.save(destino)
        # la hoja de revisión: cada dibujo ampliado 4× sobre el fondo del juego
        zoom = 4 if max(imagen.size) <= 40 else 3
        grande = imagen.resize((imagen.width * zoom, imagen.height * zoom), Image.NEAREST)
        hoja.alpha_composite(grande, ((i % columnas) * 150 + (150 - grande.width) // 2,
                                      (i // columnas) * 170 + (170 - grande.height) // 2))
        print(f"{clase:6s} {nombre}.png  {imagen.width}×{imagen.height}  {destino.stat().st_size} B")
    HOJA.parent.mkdir(parents=True, exist_ok=True)
    hoja.save(HOJA)
    print("hoja:", HOJA)


if __name__ == "__main__":
    main()
