#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sonidos_recuerdos_v6210.py — LOS TRECE SONIDOS DEL JEFE «FRAGMENTOS DE UN RECUERDO
# LEJANO — AETHON» (v6.210). Un ser de luz y sombra: el recuerdo de un dios.
#
# Patrón de la casa (sonidos_jefe_v6205.py): síntesis con la forja → sala → master →
# exportar .ogg (44,1 kHz) → qc_sonido SOBRE EL ARCHIVO EXPORTADO → hoja de
# espectrogramas → JSON de fichas. La puerta de calidad común (BASE).
#
# Regla de la casa para este lote: ningún tono FIJO por encima de 700 Hz vive más de
# 0,25 s (los tonos que suben o caen se mueven de bin en bin; los acordes se quedan
# por debajo de 700 Hz). Así el detector de TONO PURO SOSTENIDO no tiene dónde agarrarse.
import json
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import numpy as np
import forja_sonido_v6189 as F

SR = F.SR
SONIDOS = os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds")
HOJA = os.path.join(AQUI, "hoja_sonidos_recuerdos_v6210.png")
JSON_RUTA = os.path.join(AQUI, "sonidos_recuerdos_v6210.json")

BASE = dict(tol_duracion=0.05, pico_min_db=-14.0, pico_max_db=-6.0,
            tono_puro_db=26.0, max_agudos=0.08)
TECHO = -8.0


# ══════════════════════════ utilidades del lote ══════════════════════════
def clip01(x):
    return np.clip(x, 0.0, 1.0)


def expo(a, b, x):
    return a * (b / a) ** clip01(x)


def nm(d):
    """Duración en segundos → número de muestras."""
    return int(round(d * SR))


def tl(n):
    return np.arange(n, dtype=np.float64) / SR


def liso(u):
    """Coseno elevado 0→1: subida suave, sin pendiente brusca."""
    return 0.5 - 0.5 * np.cos(np.pi * clip01(u))


def normalizar(x):
    return x / (np.max(np.abs(x)) + 1e-12)


def remate(x, cola=0.012):
    """Fundido de salida en la propia capa: NINGUNA capa termina de golpe."""
    x = np.array(x, dtype=np.float64)
    n = x.shape[0]
    r = min(n, max(1, int(cola * SR)))
    rampa = 0.5 + 0.5 * np.cos(np.pi * np.arange(r) / r)
    if x.ndim == 2:
        x[n - r:] *= rampa[:, None]
    else:
        x[n - r:] *= rampa
    return x


def arranque(x, subida=0.004):
    """Fundido de arranque propio (para las capas que ya suenan en t = 0: la puerta mide el clic)."""
    x = np.array(x, dtype=np.float64)
    n = x.shape[0]
    a = min(n, max(1, int(subida * SR)))
    rampa = 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a)
    if x.ndim == 2:
        x[:a] *= rampa[:, None]
    else:
        x[:a] *= rampa
    return x


def grano_cristal(dur, f0, rng, indice=1.4, tau=0.035, caida=0.0, ataque=0.002):
    """GRANO CRISTALINO: tono de vidrio FM (relación inharmónica 1,41 — sin línea espectral
    fija), con caída de tono opcional, más un soplo de aire rosa. Muere dentro de `dur`."""
    n = nm(dur)
    t = tl(n)
    fc = f0 * (1.0 - caida * t / dur)
    tono = F.pasa_bajos(F.fm(fc, fc * 1.41, indice, t), 6000.0, 2)
    aire = normalizar(F.pasa_banda(F.ruido_rosa(n, rng), min(f0 * 0.5, 4500.0), min(f0 * 2.0, 6200.0), 2))
    y = tono * F.golpe(n, tau, ataque) + 0.45 * aire * F.golpe(n, tau * 0.5, ataque)
    return remate(y)


def coro_de_senos(n, frecuencias, t, desafin=0.45, desliza=None):
    """Acorde de senos puros con pares desafinados (el latido lento del coro). TODAS < 700 Hz."""
    y = np.zeros(n)
    for f0 in frecuencias:
        for d in (-desafin, desafin):
            f = f0 if desliza is None else f0 * desliza
            y += np.sin(2.0 * np.pi * np.cumsum(f + d) / SR + f0 * 0.37 + d)
    return y / (2.0 * len(frecuencias))


def pico_envolvente(x):
    """Instante del máximo de la envolvente (RMS 10 ms suavizada 30 ms) y del pico de muestra."""
    m = x.mean(axis=1)
    w = nm(0.010)
    e = np.sqrt(np.convolve(m ** 2, np.ones(w) / w, mode="same"))
    k = max(3, nm(0.030))
    v = np.hanning(k)
    e = np.convolve(e, v / v.sum(), mode="same")
    return float(np.argmax(e) / SR), float(np.argmax(np.abs(x).max(axis=1)) / SR)


# ══════════════════════════ LOS TRECE SONIDOS ══════════════════════════

def nace():
    """EL RECUERDO DESPIERTA (2,60 s = cuerpo 2,10 + sala 0,50): hinchada etérea
    (acorde de senos con coro, todo por debajo de 700 Hz) + platillo invertido (rosa
    banda con filtro que se abre 500→3800 Hz y se estrangula en el clímax) + EL RUGIDO
    DEL RECUERDO en t = 1,55: oscuro (sierra 58 Hz con vibrato y FM, masa de 29 Hz)
    y luminoso (destello de vidrio FM que sube 900→3200 Hz, brillo y campanilla breve)."""
    cuerpo, cola = 2.10, 0.50
    t_pico = 1.55
    fr = F.Forja(cuerpo, semilla=6211)
    t, n, rng = fr.t, fr.n, fr.rng
    u = np.clip(t / t_pico, 0.0, 1.0)
    hinchada = (u ** 2.4) * np.where(t < t_pico, 1.0, np.exp(-(t - t_pico) / 0.30))
    # LA HINCHADA ETÉREA
    coro = F.coro(coro_de_senos(n, [110.0, 164.81, 220.0, 329.63, 440.0], t),
                  retardo_ms=16.0, profundidad=0.6, velocidad=0.4, mezcla=0.5)
    fr.mezclar(remate(coro * hinchada * 0.55, 0.03), 0.0, 1.0, 0.0)
    eter = F.pasa_bajos(F.ruido_rosa(n, rng), 3200.0, 2) * hinchada * 0.22
    fr.mezclar(remate(eter, 0.03), 0.0, 1.0, 0.0)
    # EL PLATILLO INVERTIDO
    nd = nm(t_pico)
    td = tl(nd)
    v = (td / t_pico) ** 1.5
    platillo = F.filtro_variable(F.ruido_rosa(nd, rng), "band", expo(500.0, 3800.0, v), octavas=1.0)
    platillo = normalizar(platillo) * (v ** 2.6) * 0.75
    platillo = platillo * (1.0 - liso((td - (t_pico - 0.05)) / 0.05))
    fr.mezclar(platillo, 0.0, 1.0, 0.0)
    # EL RUGIDO DEL RECUERDO — lo oscuro
    ng = nm(0.55)
    tg = tl(ng)
    f_garganta = 58.0 * (1.0 + 0.05 * np.sin(2 * np.pi * 5.5 * tg))
    garganta = F.sierra(f_garganta, tg) * (1.0 + 1.6 * np.sin(2 * np.pi * 11.0 * tg))
    garganta = F.pasa_bajos(garganta, 680.0, 4) * F.adsr(ng, 0.02, 0.12, 0.6, 0.25)
    masa = F.seno(29.0, tg) * F.golpe(ng, 0.30, 0.004) * 0.8
    fr.mezclar(garganta, t_pico, 1.0, 0.0, "EL RUGIDO")
    fr.mezclar(remate(masa, 0.03), t_pico, 1.0)
    # EL RUGIDO DEL RECUERDO — lo luminoso
    nl = nm(0.52)
    ttl = tl(nl)
    f_luz = expo(900.0, 3200.0, ttl / 0.52)
    luz = F.fm(f_luz, f_luz * 1.5, 2.0, ttl) * F.golpe(nl, 0.20, 0.004)
    fr.mezclar(F.pasa_bajos(luz, 6000.0, 2) * 0.30, t_pico, 1.0, 0.2)
    brillo = normalizar(F.pasa_banda(F.ruido_rosa(nl, rng), 1500.0, 6200.0, 2)) * F.golpe(nl, 0.14, 0.004) * 0.55
    fr.mezclar(brillo, t_pico, 1.0, -0.1)
    nb = nm(0.30)
    campana = F.campana(330.0, tl(nb), inarmonico=1.38, decaimiento=0.5) * F.golpe(nb, 0.06, 0.002) * 0.35
    fr.mezclar(campana, t_pico, 1.0, 0.0)
    espec = dict(BASE, duracion=2.60,
                 actos=[(0.0, "la hinchada etérea", "hinchazon"), (1.55, "EL RUGIDO")], hinchazon_s=1.2,
                 descripcion="El recuerdo despierta — hinchada etérea (acorde < 700 Hz con coro), platillo invertido 500→3800 Hz, EL RUGIDO en t = 1,55: sierra 58 Hz + masa 29 Hz + luz FM 900→3200 Hz (v6.210)")
    return fr, espec, dict(sala_mezcla=0.30, sala_cola=cola, t60=1.0, oscuridad=5000.0), dict(techo_db=TECHO, fundido_out=0.06)


def carga():
    """EL TELEGRAFO DE LA EMBESTIDA (0,55 s = cuerpo 0,45 + sala 0,10): silbido que SUBE
    (ruido rosa barra 300→3000 Hz con filtro variable, 0,8 octavas), tono de tensión
    160→660 Hz por debajo, y EL DESTELLO cristalino en t = 0,34 (grano de vidrio FM
    2,4 kHz + ping 3,3 kHz). La sala respira 0,10 s: el final llega muerto."""
    cuerpo, cola = 0.45, 0.10
    t_destello = 0.34
    fr = F.Forja(cuerpo, semilla=6212)
    t, n, rng = fr.t, fr.n, fr.rng
    ns = nm(t_destello)
    ts = tl(ns)
    fc = expo(300.0, 3000.0, (ts / t_destello) ** 1.25)
    silbido = F.filtro_variable(F.ruido_rosa(ns, rng), "band", fc, octavas=0.8)
    silbido = normalizar(silbido) * liso(ts / 0.04) * (ts / t_destello) ** 1.2
    silbido = silbido * (1.0 - liso((ts - (t_destello - 0.03)) / 0.03)) * 0.85
    fr.mezclar(silbido, 0.0, 1.0, 0.0)
    tension = F.seno(expo(160.0, 660.0, ts / t_destello), ts) * (ts / t_destello) ** 2 * liso(ts / 0.04) * 0.30
    fr.mezclar(remate(tension * (1.0 - liso((ts - (t_destello - 0.03)) / 0.03)), 0.02), 0.0, 1.0, 0.0)
    # EL DESTELLO cristalino
    destello = grano_cristal(0.10, 2400.0, rng, indice=1.5, tau=0.040, ataque=0.002)
    fr.mezclar(destello, t_destello, 1.0, 0.0, "destello")
    npg = nm(0.10)
    ping = F.seno(3300.0, tl(npg)) * F.golpe(npg, 0.035, 0.002) * 0.35
    fr.mezclar(ping, t_destello, 1.0, 0.15)
    espec = dict(BASE, duracion=0.55, actos=[(0.34, "destello")],
                 descripcion="Telegrafo de la embestida — silbido que sube 300→3000 Hz, tensión 160→660 Hz, destello cristalino en t = 0,34 (v6.210)")
    return fr, espec, dict(sala_mezcla=0.18, sala_cola=cola, t60=0.25, oscuridad=5000.0), dict(techo_db=TECHO, fundido_out=0.03)


def embole():
    """LA EMBESTIDA (0,70 s = cuerpo 0,62 + sala 0,08): silbido aéreo que se acerca
    (barra 260→1500 Hz hasta t = 0,10) y pasa de largo (1500→280 Hz después), con
    envolvente en t = 0,10 y panorama izquierda→derecha; un «piu» de seno 2200→800 Hz
    (doppler) y el golpe de presión del aire."""
    cuerpo, cola = 0.62, 0.08
    t_pico = 0.10
    fr = F.Forja(cuerpo, semilla=6213)
    t, n, rng = fr.t, fr.n, fr.rng
    nw = nm(0.60)
    tw = tl(nw)
    cerca = tw < t_pico
    fca = np.where(cerca, expo(260.0, 1500.0, tw / t_pico), expo(1500.0, 280.0, (tw - t_pico) / (0.60 - t_pico)))
    silbido = F.filtro_variable(F.ruido_rosa(nw, rng), "band", fca, octavas=0.9)
    env = np.where(cerca, liso(tw / t_pico) ** 1.2, np.exp(-(tw - t_pico) / 0.17))
    silbido = normalizar(silbido) * env * 0.90
    fr.mezclar(F.panoramica(remate(silbido, 0.03), -0.7 + 1.4 * liso(tw / 0.30)), 0.0, 1.0)
    piu = F.seno(expo(2200.0, 800.0, tw / 0.50), tw) * env * 0.11
    fr.mezclar(remate(piu, 0.03), 0.0, 1.0, 0.0)
    nf = nm(0.12)
    flick = F.pasa_banda(F.ruido_rosa(nf, rng), 1000.0, 4200.0, 2)
    fr.mezclar(normalizar(flick) * F.golpe(nf, 0.045, 0.003) * 0.50, t_pico, 1.0, 0.1)
    npres = nm(0.25)
    presion = F.seno(expo(110.0, 50.0, tl(npres) / 0.12), tl(npres)) * F.golpe(npres, 0.07, 0.006) * 0.45
    fr.mezclar(remate(presion), 0.0, 1.0, 0.0)
    espec = dict(BASE, duracion=0.70, actos=[(0.0, "la embestida", "hinchazon")], hinchazon_s=0.10,
                 descripcion="La embestida — silbido aéreo 260→1500→280 Hz con pico en t ≈ 0,10, «piu» doppler 2200→800 Hz, golpe de presión (v6.210)")
    return fr, espec, dict(sala_mezcla=0.20, sala_cola=cola, t60=0.35, oscuridad=5000.0), dict(techo_db=TECHO, fundido_out=0.03)


def rafaga():
    """LA ANDANADA DE PERNOS DE LUZ (0,45 s = cuerpo 0,38 + sala 0,07): tres PLACAS
    cristalinas en arpegio (t = 0 · 0,09 · 0,18; vidrio FM 1,5 · 1,9 · 2,4 kHz) con su
    cuerpo grave (330→130 Hz) y el aire de la andanada debajo."""
    cuerpo, cola = 0.38, 0.07
    fr = F.Forja(cuerpo, semilla=6214)
    t, n, rng = fr.t, fr.n, fr.rng
    aire = normalizar(F.pasa_banda(F.ruido_rosa(n, rng), 700.0, 5200.0, 2)) * F.adsr(n, 0.004, 0.10, 0.55, 0.16) * 0.16
    fr.mezclar(aire, 0.0, 1.0, 0.0)
    nc = nm(0.09)
    tc = tl(nc)
    for k, (t0, f0) in enumerate(((0.0, 1500.0), (0.09, 1900.0), (0.18, 2400.0))):
        placa = grano_cristal(0.12, f0, rng, indice=1.5, tau=0.030, ataque=0.003)
        cuerpo_placa = F.seno(expo(330.0 - 30.0 * k, 130.0, tc / 0.09), tc) * F.golpe(nc, 0.028, 0.003) * 0.55
        g = 1.0 - 0.12 * k
        pan = -0.35 + 0.35 * k
        fr.mezclar(placa * g, t0, 1.0, pan, "placa %d" % (k + 1))
        fr.mezclar(cuerpo_placa * g, t0, 1.0, pan)
    espec = dict(BASE, duracion=0.45, actos=[(0.0, "placa 1"), (0.09, "placa 2"), (0.18, "placa 3")],
                 descripcion="La andanada — tres placas de vidrio FM (1,5 · 1,9 · 2,4 kHz) en t = 0 · 0,09 · 0,18, cuerpo grave y aire (v6.210)")
    return fr, espec, dict(sala_mezcla=0.25, sala_cola=cola, t60=0.3, oscuridad=5500.0), dict(techo_db=TECHO, fundido_out=0.03)


def lanza():
    """EL LANZAMIENTO DE LA LANZA ETÉREA (0,90 s = cuerpo 0,78 + sala 0,12): tono de
    vidrio FM que sube 500→1800 Hz en 0,45 s (y sigue elevándose al apagarse), aire
    del lanzamiento y la cola de destellos (16 granos 1,5–4,2 kHz en abanico)."""
    cuerpo, cola = 0.78, 0.12
    fr = F.Forja(cuerpo, semilla=6215)
    t, n, rng = fr.t, fr.n, fr.rng
    nt = nm(0.62)
    tt = tl(nt)
    f_vidrio = np.where(tt < 0.45, expo(500.0, 1800.0, (tt / 0.45) ** 0.9), expo(1800.0, 2350.0, (tt - 0.45) / 0.17))
    vidrio = F.fm(f_vidrio, f_vidrio * 1.41, 1.5, tt)
    vidrio = F.pasa_bajos(vidrio, 6000.0, 2) * F.adsr(nt, 0.012, 0.18, 0.45, 0.14) * 0.75
    fr.mezclar(vidrio, 0.0, 1.0, 0.0, "la lanza")
    aire = F.filtro_variable(F.ruido_rosa(nt, rng), "band", expo(500.0, 3600.0, liso(tt / 0.30)), octavas=0.9)
    fr.mezclar(normalizar(aire) * F.golpe(nt, 0.20, 0.015) * 0.38, 0.0, 1.0, 0.0)
    # LA COLA DE DESTELLOS
    nd = 16
    for k in range(nd):
        uk = k / (nd - 1.0)
        t0 = 0.26 + 0.46 * uk ** 1.25 + rng.uniform(-0.008, 0.008)
        f0 = expo(1500.0, 4200.0, rng.random())
        g = 0.16 * (1.0 - 0.5 * uk) * rng.uniform(0.7, 1.0)
        grano = grano_cristal(0.10, f0, rng, indice=1.3, tau=rng.uniform(0.028, 0.05), ataque=0.002)
        fr.mezclar(grano * g, max(0.0, t0), 1.0, rng.uniform(-0.7, 0.7))
    espec = dict(BASE, duracion=0.90, actos=[(0.0, "la lanza")],
                 descripcion="La lanza etérea — vidrio FM 500→1800 Hz en 0,45 s, aire, cola de 16 destellos (v6.210)")
    return fr, espec, dict(sala_mezcla=0.25, sala_cola=cola, t60=0.5, oscuridad=6000.0), dict(techo_db=TECHO, fundido_out=0.03)


def explosion():
    """LA EXPLOSIÓN LUMINOSA (1,30 s = cuerpo 1,10 + sala 0,20): admisión de 50 ms,
    EL ESTALLIDO en t = 0,05 (golpe grave 115→45 Hz + bombo + ráfaga brillante
    1,2–6,2 kHz + crujido) y la cola de campanillas que caen (11, de grave a agudo)."""
    cuerpo, cola = 1.10, 0.20
    t0 = 0.05
    fr = F.Forja(cuerpo, semilla=6216)
    t, n, rng = fr.t, fr.n, fr.rng
    na = nm(t0)
    ta = tl(na)
    admision = normalizar(F.pasa_bajos(F.ruido_rosa(na, rng), 1800.0, 2)) * (ta / t0) ** 2 * liso(ta / 0.004) * 0.35
    fr.mezclar(admision, 0.0, 1.0, 0.0)
    # EL GOLPE GRAVE
    ng = nm(0.55)
    tg = tl(ng)
    masa = F.seno(expo(115.0, 45.0, tg / 0.22), tg) * F.golpe(ng, 0.07, 0.003)
    bombo = normalizar(F.pasa_bajos(F.ruido_rosa(ng, rng), 900.0, 2)) * F.golpe(ng, 0.07, 0.003) * 0.6
    fr.mezclar(remate(masa, 0.03), t0, 1.0, 0.0, "ESTALLA")
    fr.mezclar(bombo, t0, 1.0)
    # LA RÁFAGA brillante
    nr = nm(0.50)
    rf = normalizar(F.pasa_banda(F.ruido_rosa(nr, rng), 1200.0, 6200.0, 2)) * F.golpe(nr, 0.15, 0.004) * 0.62
    crujido = normalizar(F.pasa_bajos(F.ruido_blanco(nr, rng), 5200.0, 2)) * F.golpe(nr, 0.025, 0.003) * 0.45
    fr.mezclar(rf, t0, 1.0, -0.15)
    fr.mezclar(crujido, t0, 1.0, 0.15)
    # LA COLA DE CAMPANILLAS
    nb = nm(0.22)
    for k in range(11):
        tk = 0.14 + 0.60 * (k / 10.0) ** 1.3 + rng.uniform(-0.012, 0.012)
        f0 = expo(560.0, 1250.0, rng.random())
        campanilla = F.campana(f0, tl(nb), inarmonico=rng.uniform(1.25, 1.45), decaimiento=0.35) * F.golpe(nb, 0.045, 0.002)
        fr.mezclar(campanilla * rng.uniform(0.12, 0.20), tk, 1.0, rng.uniform(-0.7, 0.7))
    espec = dict(BASE, duracion=1.30, actos=[(0.05, "ESTALLA")],
                 descripcion="La explosión luminosa — golpe grave 115→45 Hz, ráfaga 1,2–6,2 kHz, crujido y cola de 11 campanillas; pico en t ≈ 0,05 (v6.210)")
    return fr, espec, dict(sala_mezcla=0.22, sala_cola=cola, t60=0.5, oscuridad=5500.0), dict(techo_db=TECHO, fundido_out=0.04)


def fase():
    """EL CAMBIO DE FASE (3,40 s = cuerpo 3,10 + sala 0,30): EL VIDRIO SE QUIEBRA
    (grieta + 38 granos cristalinos), LA HINCHADA GRAVE (retumbo pardo, sierra
    52→64 Hz, inhalación 1500→320 Hz) de 0,55 a 2,0 s, EL GOLPE en t = 2,0 y la cola
    (brillo que baja 5200→700 Hz, tono grave final)."""
    cuerpo, cola = 3.10, 0.30
    t_golpe = 2.0
    fr = F.Forja(cuerpo, semilla=6217)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL VIDRIO SE QUIEBRA
    nc = nm(0.06)
    grieta = normalizar(F.pasa_bajos(F.ruido_blanco(nc, rng), 5600.0, 2)) * F.golpe(nc, 0.014, 0.003) * 0.8
    fr.mezclar(grieta, 0.0, 1.0, 0.0, "se quiebra")
    # el primer cascote de vidrio: el golpe seco de la quiebra
    fr.mezclar(grano_cristal(0.12, 2800.0, rng, indice=1.5, tau=0.022, ataque=0.003) * 0.55, 0.0, 1.0, 0.0)
    for k in range(38):
        tk = 0.02 + 0.88 * rng.random() ** 1.7
        f0 = expo(1800.0, 5200.0, rng.random())
        g = rng.uniform(0.12, 0.40) * (1.0 - 0.6 * tk / 0.9)
        grano = grano_cristal(0.09, f0, rng, indice=1.3, tau=rng.uniform(0.012, 0.030), ataque=0.002)
        fr.mezclar(grano * g, tk, 1.0, rng.uniform(-0.8, 0.8))
    nle = nm(0.95)
    lecho = normalizar(F.pasa_banda(F.ruido_rosa(nle, rng), 2600.0, 6000.0, 2)) * F.golpe(nle, 0.22, 0.004) * 0.10
    fr.mezclar(lecho, 0.0, 1.0, 0.0)
    # LA HINCHADA GRAVE (0,55 → 2,0; se funde con el golpe)
    nh = nm(1.72)
    th = tl(nh)
    t_rel = 1.45
    uh = np.minimum(th, t_rel) / t_rel
    crece = uh ** 2.4 * liso(th / 0.05) * np.where(th > t_rel, np.exp(-(th - t_rel) / 0.13), 1.0)
    retumbo = normalizar(F.pasa_bajos(F.ruido_pardo(nh, rng), 220.0, 2)) * crece * 0.9
    f_bajo = expo(52.0, 64.0, uh) * (1.0 + 0.03 * np.sin(2 * np.pi * 6.0 * th))
    bajo = F.pasa_bajos(F.sierra(f_bajo, th), 650.0, 4) * crece * 0.55
    inhala = F.filtro_variable(F.ruido_rosa(nh, rng), "band", expo(1500.0, 320.0, uh), octavas=0.8)
    fr.mezclar(retumbo, 0.55, 1.0, 0.0)
    fr.mezclar(bajo, 0.55, 1.0, 0.0)
    fr.mezclar(normalizar(inhala) * crece * 0.30, 0.55, 1.0, 0.0)
    # EL GOLPE de la fase nueva
    ng = nm(1.05)
    tg = tl(ng)
    masa = F.seno(expo(125.0, 40.0, tg / 0.14), tg) * F.golpe(ng, 0.30, 0.003)
    fr.mezclar(remate(masa, 0.03), t_golpe, 1.0, 0.0, "EL GOLPE")
    fg = 62.0 * (1.0 + 0.05 * np.sin(2 * np.pi * 5.0 * tg))
    rugido = F.pasa_bajos(F.sierra(fg, tg), 600.0, 4) * F.adsr(ng, 0.01, 0.25, 0.5, 0.35) * 0.7
    fr.mezclar(rugido, t_golpe, 1.0, 0.0)
    rf = normalizar(F.pasa_banda(F.ruido_rosa(ng, rng), 1000.0, 6200.0, 2)) * F.golpe(ng, 0.12, 0.004) * 0.55
    fr.mezclar(rf, t_golpe, 1.0, 0.0)
    nb = nm(0.40)
    for f0, g in ((330.0, 0.30), (220.0, 0.24), (415.3, 0.16)):
        campana = F.campana(f0, tl(nb), inarmonico=1.38, decaimiento=0.6) * F.golpe(nb, 0.075, 0.002) * g
        fr.mezclar(campana, t_golpe, 1.0, 0.0)
    # LA COLA
    ns = nm(1.00)
    ts = tl(ns)
    cola_brillo = F.filtro_variable(F.ruido_rosa(ns, rng), "band", expo(5200.0, 700.0, ts / 1.0), octavas=0.9)
    fr.mezclar(normalizar(cola_brillo) * F.golpe(ns, 0.32, 0.02) * 0.22, 2.05, 1.0, 0.0)
    nbj = nm(1.05)
    bajo_final = F.seno(expo(55.0, 40.0, tl(nbj) / 1.05), tl(nbj)) * F.golpe(nbj, 0.33, 0.01) * 0.5
    fr.mezclar(remate(bajo_final, 0.03), t_golpe, 1.0, 0.0)
    espec = dict(BASE, duracion=3.40,
                 actos=[(0.0, "el vidrio se quiebra"), (1.0, "hinchada grave", "hinchazon"), (2.0, "EL GOLPE")], hinchazon_s=0.9,
                 descripcion="El cambio de fase — vidrio que se quiebra (38 granos), hinchada grave, EL GOLPE en t = 2,0, cola (v6.210)")
    return fr, espec, dict(sala_mezcla=0.32, sala_cola=cola, t60=1.1, oscuridad=5000.0), dict(techo_db=TECHO, fundido_out=0.06)


def telegrafo():
    """EL AVISO (0,30 s = cuerpo 0,25 + sala 0,05): dos ticks cristalinos altos
    (vidrio FM 2,6 y 3,4 kHz + ping + chasquido + golpe seco) en t = 0 y t = 0,12."""
    cuerpo, cola = 0.25, 0.05
    fr = F.Forja(cuerpo, semilla=6218)
    t, n, rng = fr.t, fr.n, fr.rng
    aire = normalizar(F.pasa_banda(F.ruido_rosa(n, rng), 1000.0, 4200.0, 2)) * F.adsr(n, 0.004, 0.05, 0.6, 0.10) * 0.07
    fr.mezclar(aire, 0.0, 1.0, 0.0)
    nt = nm(0.11)
    tt = tl(nt)
    for k, (t0, f0) in enumerate(((0.0, 2600.0), (0.12, 3400.0))):
        tick = F.pasa_bajos(F.fm(f0, f0 * 1.41, 1.3, tt), 5200.0, 4) * F.golpe(nt, 0.022, 0.002)
        ping = F.seno(f0 * 0.72, tt) * F.golpe(nt, 0.030, 0.002) * 0.5
        click = normalizar(F.pasa_banda(F.ruido_blanco(nt, rng), 2000.0, 5200.0, 2)) * F.golpe(nt, 0.006, 0.002) * 0.45
        seco = F.seno(expo(330.0, 150.0, tt / 0.03), tt) * F.golpe(nt, 0.018, 0.002) * 0.45
        # el primer tick entra más suave (−5 dB y arranque de 3 ms): el pre-eco del códec no puede con él
        capa = remate(tick + ping + click + seco, 0.01) * (0.55 if k == 0 else 1.0)
        if k == 0:
            capa = arranque(capa, 0.003)
        fr.mezclar(capa, t0, 1.0, -0.2 + 0.4 * k, "tick %d" % (k + 1))
    espec = dict(BASE, duracion=0.30, actos=[(0.0, "tick 1"), (0.12, "tick 2")],
                 descripcion="El aviso — dos ticks cristalinos altos (2,6 y 3,4 kHz) en t = 0 y t = 0,12 (v6.210)")
    return fr, espec, dict(sala_mezcla=0.30, sala_cola=cola, t60=0.2, oscuridad=4500.0), dict(techo_db=TECHO, fundido_out=0.03)


def muerte():
    """LA MUERTE DEL RECUERDO (4,20 s = cuerpo 3,00 + sala 1,20): EL GOLPE de la
    muerte, LA DISOLUCIÓN grande (acorde de la luz que resbala una octava abajo
    mientras la bruma se cierra 6000→380 Hz), los DESTELLOS QUE CAEN (30 granos,
    del agudo al grave) y el tono grave final; cola larga de sala (t60 1,6 s)."""
    cuerpo, cola = 3.00, 1.20
    fr = F.Forja(cuerpo, semilla=6219)
    t, n, rng = fr.t, fr.n, fr.rng
    ng = nm(0.50)
    tg = tl(ng)
    masa = F.seno(expo(95.0, 32.0, tg / 0.20), tg) * F.golpe(ng, 0.24, 0.004)
    rf = normalizar(F.pasa_banda(F.ruido_rosa(ng, rng), 900.0, 6000.0, 2)) * F.golpe(ng, 0.09, 0.004) * 0.45
    fr.mezclar(remate(masa, 0.03), 0.0, 1.0, 0.0, "muere")
    fr.mezclar(rf, 0.0, 1.0, 0.0)
    # LA DISOLUCIÓN grande
    nd = nm(1.80)
    td = tl(nd)
    desliza = 2.0 ** (-(td / 1.80))
    disolucion = F.coro(coro_de_senos(nd, [220.0, 277.18, 329.63, 440.0, 554.37], td, desliza=desliza),
                        retardo_ms=18.0, profundidad=0.6, velocidad=0.35, mezcla=0.5)
    fr.mezclar(disolucion * F.adsr(nd, 0.03, 0.45, 0.35, 0.80) * 0.55, 0.0, 1.0, 0.0)
    nn = nm(1.90)
    bruma = F.filtro_variable(F.ruido_rosa(nn, rng), "low", expo(6000.0, 380.0, tl(nn) / 1.90))
    fr.mezclar(normalizar(bruma) * F.golpe(nn, 0.55, 0.012) * 0.45, 0.0, 1.0, 0.0)
    # LOS DESTELLOS QUE CAEN
    for k in range(30):
        uk = k / 29.0
        tk = 0.25 + 2.25 * uk ** 1.15 + rng.uniform(-0.03, 0.03)
        f0 = expo(4200.0, 1100.0, uk) * rng.uniform(0.8, 1.25)
        g = rng.uniform(0.07, 0.17) * (1.0 - 0.45 * uk)
        grano = grano_cristal(0.13, f0, rng, indice=1.3, tau=rng.uniform(0.025, 0.055), caida=0.35, ataque=0.002)
        fr.mezclar(grano * g, tk, 1.0, rng.uniform(-0.8, 0.8))
    # EL TONO GRAVE final
    nf = nm(1.30)
    ultimo = F.seno(expo(55.0, 41.2, tl(nf) / 1.30), tl(nf)) * F.adsr(nf, 0.25, 0.30, 0.6, 0.55) * 0.40
    fr.mezclar(ultimo, 1.60, 1.0, 0.0)
    espec = dict(BASE, duracion=4.20, actos=[(0.0, "muere")],
                 descripcion="La muerte — golpe, disolución (acorde que baja una octava, bruma 6000→380 Hz), 30 destellos que caen, cola de sala t60 1,6 s (v6.210)")
    return fr, espec, dict(sala_mezcla=0.40, sala_cola=cola, t60=1.6, oscuridad=5500.0), dict(techo_db=TECHO, fundido_out=0.12)


def rayo():
    """EL DISPARO DEL HAZ (1,40 s = cuerpo 1,20 + sala 0,20): barrido láser FM que baja
    2400→600 Hz en 0,6 s, chasquido de disparo, aire, descarga grave y el zumbido
    del haz (600→540 Hz, por debajo de 700 Hz) que se apaga."""
    cuerpo, cola = 1.20, 0.20
    fr = F.Forja(cuerpo, semilla=6220)
    t, n, rng = fr.t, fr.n, fr.rng
    nl = nm(0.74)
    tlb = tl(nl)
    f_laser = np.where(tlb < 0.60, expo(2400.0, 600.0, tlb / 0.60), 600.0)
    laser = F.fm(f_laser, f_laser * 0.5, 2.2, tlb)
    laser = F.pasa_bajos(laser, 6500.0, 2) * F.adsr(nl, 0.010, 0.20, 0.55, 0.08) * 0.62
    fr.mezclar(laser, 0.0, 1.0, 0.0, "el disparo")
    na = nm(1.10)
    aire = normalizar(F.pasa_banda(F.ruido_rosa(na, rng), 800.0, 5200.0, 2)) * F.golpe(na, 0.20, 0.012) * 0.40
    fr.mezclar(aire, 0.0, 1.0, 0.0)
    nch = nm(0.05)
    chasquido = normalizar(F.pasa_bajos(F.ruido_blanco(nch, rng), 5200.0, 2)) * F.golpe(nch, 0.012, 0.002) * 0.55
    fr.mezclar(chasquido, 0.0, 1.0, 0.0)
    ndc = nm(0.20)
    descarga = F.seno(72.0, tl(ndc)) * F.golpe(ndc, 0.07, 0.004) * 0.45
    fr.mezclar(remate(descarga), 0.0, 1.0, 0.0)
    nz = nm(0.60)
    zumbe = F.seno(expo(600.0, 540.0, tl(nz) / 0.60), tl(nz)) * F.golpe(nz, 0.22, 0.01) * 0.30
    fr.mezclar(zumbe, 0.60, 1.0, 0.0)
    espec = dict(BASE, duracion=1.40, actos=[(0.0, "el disparo")],
                 descripcion="El haz de luz — barrido láser FM 2400→600 Hz en 0,6 s, chasquido, aire, zumbido 600→540 Hz (v6.210)")
    return fr, espec, dict(sala_mezcla=0.26, sala_cola=cola, t60=0.6, oscuridad=5500.0), dict(techo_db=TECHO, fundido_out=0.04)


def orbe():
    """EL DISPARO DEL ORBE (0,35 s = cuerpo 0,30 + sala 0,05): «pum» redondo y suave
    (seno 260→85 Hz, ataque 6 ms) + ping brillante (vidrio FM 2,1 kHz + seno 3,14 kHz)."""
    cuerpo, cola = 0.30, 0.05
    fr = F.Forja(cuerpo, semilla=6221)
    t, n, rng = fr.t, fr.n, fr.rng
    npum = nm(0.24)
    pum = F.seno(expo(260.0, 85.0, tl(npum) / 0.11), tl(npum)) * F.golpe(npum, 0.065, 0.006)
    fr.mezclar(remate(pum), 0.0, 1.0, 0.0, "pum")
    ping = grano_cristal(0.12, 2100.0, rng, indice=1.2, tau=0.030, ataque=0.002) * 0.42
    nbr = nm(0.10)
    brillo = F.seno(3140.0, tl(nbr)) * F.golpe(nbr, 0.028, 0.002) * 0.22
    aire = normalizar(F.pasa_bajos(F.ruido_rosa(n, rng), 3200.0, 2)) * F.golpe(n, 0.05, 0.006) * 0.12
    fr.mezclar(ping, 0.012, 1.0, 0.25)
    fr.mezclar(brillo, 0.012, 1.0, -0.2)
    fr.mezclar(aire, 0.0, 1.0, 0.0)
    espec = dict(BASE, duracion=0.35, actos=[(0.0, "pum")],
                 descripcion="El orbe — «pum» 260→85 Hz y ping brillante 2,1/3,14 kHz (v6.210)")
    return fr, espec, dict(sala_mezcla=0.30, sala_cola=cola, t60=0.3, oscuridad=5500.0), dict(techo_db=TECHO, fundido_out=0.03)


def fusion():
    """LA FUSIÓN DE LAS DOS MITADES (3,80 s = cuerpo 3,30 + sala 0,50): LA HINCHADA
    DEL CORO (mitad oscura 98–196 Hz y mitad luminosa 349–523 Hz, con coro, suben
    una quinta y casi una tercera hasta 2,2 s acercándose; inhalación 200→680 Hz y
    aire 300→3000 Hz), EL GOLPE unificado en t = 2,2 y la cola radiante (22 granos
    + resplandor)."""
    cuerpo, cola = 3.30, 0.50
    t_golpe = 2.2
    fr = F.Forja(cuerpo, semilla=6222)
    t, n, rng = fr.t, fr.n, fr.rng
    nh = nm(2.60)
    th = tl(nh)
    uh = np.minimum(th, t_golpe) / t_golpe
    hinchada = uh ** 2.2 * liso(th / 0.06) * np.where(th > t_golpe, np.exp(-(th - t_golpe) / 0.14), 1.0)
    oscura = np.zeros(nh)
    luminosa = np.zeros(nh)
    for f0 in (98.0, 147.0, 196.0):
        for d in (-0.4, 0.4):
            oscura += F.seno(expo(f0, f0 * 1.5, uh) + d, th)
    for f0 in (349.23, 440.0, 523.25):
        for d in (-0.55, 0.55):
            luminosa += F.seno(expo(f0, f0 * 1.3, uh) + d, th)
    oscura = F.coro(oscura / 6.0, 17.0, profundidad=0.6, velocidad=0.4, mezcla=0.5) * hinchada * 0.75
    luminosa = F.coro(luminosa / 6.0, 13.0, profundidad=0.6, velocidad=0.6, mezcla=0.5) * hinchada * 0.42
    fr.mezclar(F.panoramica(remate(oscura, 0.03), -0.45 * (1.0 - uh)), 0.0, 1.0)
    fr.mezclar(F.panoramica(remate(luminosa, 0.03), 0.45 * (1.0 - uh)), 0.0, 1.0)
    inhala = F.seno(expo(200.0, 680.0, uh), th) * hinchada * 0.20
    fr.mezclar(remate(inhala, 0.03), 0.0, 1.0, 0.0)
    aire = F.filtro_variable(F.ruido_rosa(nh, rng), "band", expo(300.0, 3000.0, uh), octavas=0.9)
    fr.mezclar(normalizar(aire) * hinchada * 0.35, 0.0, 1.0, 0.0)
    # EL GOLPE unificado
    ng = nm(1.05)
    tg = tl(ng)
    masa = F.seno(expo(130.0, 42.0, tg / 0.15), tg) * F.golpe(ng, 0.34, 0.003)
    fr.mezclar(remate(masa, 0.03), t_golpe, 1.0, 0.0, "EL GOLPE")
    fu = 73.42 * (1.0 + 0.05 * np.sin(2 * np.pi * 5.5 * tg))
    unisono = F.pasa_bajos(F.sierra(fu, tg), 600.0, 4) * F.adsr(ng, 0.01, 0.22, 0.5, 0.40) * 0.70
    fr.mezclar(unisono, t_golpe, 1.0, 0.0)
    rf = normalizar(F.pasa_banda(F.ruido_rosa(ng, rng), 1400.0, 6200.0, 2)) * F.golpe(ng, 0.16, 0.004) * 0.58
    fr.mezclar(rf, t_golpe, 1.0, 0.0)
    nb = nm(0.40)
    for f0, g in ((440.0, 0.30), (349.23, 0.24), (523.25, 0.18)):
        campana = F.campana(f0, tl(nb), inarmonico=1.38, decaimiento=0.5) * F.golpe(nb, 0.08, 0.002) * g
        fr.mezclar(campana, t_golpe, 1.0, 0.0)
    # LA COLA RADIANTE
    for k in range(22):
        uk = k / 21.0
        tk = t_golpe + 0.10 + 0.70 * uk ** 1.2 + rng.uniform(-0.015, 0.015)
        f0 = expo(1500.0, 5000.0, rng.random())
        g = rng.uniform(0.10, 0.22) * (1.0 - 0.6 * uk)
        grano = grano_cristal(0.11, f0, rng, indice=1.3, tau=rng.uniform(0.025, 0.05), ataque=0.002)
        fr.mezclar(grano * g, tk, 1.0, rng.uniform(-0.8, 0.8))
    nres = nm(0.90)
    resplandor = normalizar(F.pasa_banda(F.ruido_rosa(nres, rng), 2000.0, 6000.0, 2)) * F.golpe(nres, 0.30, 0.02) * 0.14
    fr.mezclar(resplandor, 2.30, 1.0, 0.0)
    espec = dict(BASE, duracion=3.80,
                 actos=[(0.0, "hinchada del coro", "hinchazon"), (2.2, "EL GOLPE")], hinchazon_s=1.8,
                 descripcion="La fusión — hinchada de coro (dos mitades que suben y se acercan) hasta t = 2,2, EL GOLPE unificado, cola radiante (v6.210)")
    return fr, espec, dict(sala_mezcla=0.36, sala_cola=cola, t60=1.3, oscuridad=6500.0), dict(techo_db=TECHO, fundido_out=0.08)


def onda():
    """EL ANILLO DE CHOQUE (0,90 s = cuerpo 0,78 + sala 0,12): el «uuomp» — seno
    230→112 Hz rápido y luego 112→52 Hz lento (la caída por doppler) con su segundo
    armónico grave — el anillo de aire (barra 1900→240 Hz que se aleja) y el golpe
    de presión."""
    cuerpo, cola = 0.78, 0.12
    fr = F.Forja(cuerpo, semilla=6223)
    t, n, rng = fr.t, fr.n, fr.rng
    no = nm(0.74)
    to = tl(no)
    f_uomp = np.where(to < 0.08, expo(230.0, 112.0, to / 0.08), expo(112.0, 52.0, (to - 0.08) / 0.66))
    uomp = (F.seno(f_uomp, to) + 0.5 * F.seno(f_uomp * 0.5, to)) * F.adsr(no, 0.014, 0.14, 0.45, 0.24) * 0.80
    fr.mezclar(uomp, 0.0, 1.0, 0.0, "la onda")
    na = nm(0.76)
    anillo = F.filtro_variable(F.ruido_rosa(na, rng), "band", expo(1900.0, 240.0, tl(na) / 0.76), octavas=0.9)
    fr.mezclar(normalizar(anillo) * F.adsr(na, 0.02, 0.16, 0.30, 0.22) * 0.60, 0.0, 1.0, 0.0)
    npr = nm(0.12)
    presion = normalizar(F.pasa_bajos(F.ruido_rosa(npr, rng), 900.0, 2)) * F.golpe(npr, 0.045, 0.004) * 0.55
    fr.mezclar(presion, 0.0, 1.0, 0.0)
    espec = dict(BASE, duracion=0.90, actos=[(0.0, "la onda")],
                 descripcion="El anillo de choque — «uuomp» 230→112→52 Hz (doppler), anillo de aire 1900→240 Hz, golpe de presión (v6.210)")
    return fr, espec, dict(sala_mezcla=0.28, sala_cola=cola, t60=0.5, oscuridad=4000.0), dict(techo_db=TECHO, fundido_out=0.03)


# ══════════════════════════ LA GENERACIÓN ══════════════════════════
# (archivo, receta, instante del pico exigido por la ficha o None, nota)
SONIDOS_NUEVOS = [
    ("Recuerdo_Nace.ogg", nace, None, "t = 1,55 · EL RUGIDO DEL RECUERDO"),
    ("Recuerdo_Carga.ogg", carga, None, "t = 0,34 · el destello cristalino"),
    ("Recuerdo_Embole.ogg", embole, 0.10, "pico en t ≈ 0,10"),
    ("Recuerdo_Rafaga.ogg", rafaga, None, "t = 0 · 0,09 · 0,18"),
    ("Recuerdo_Lanza.ogg", lanza, None, "vidrio 500→1800 Hz"),
    ("Recuerdo_Explosion.ogg", explosion, 0.05, "pico en t ≈ 0,05"),
    ("Recuerdo_Fase.ogg", fase, None, "EL GOLPE en t = 2,0"),
    ("Recuerdo_Telegrafo.ogg", telegrafo, None, "t = 0 · 0,12"),
    ("Recuerdo_Muerte.ogg", muerte, None, "disolución y cola larga"),
    ("Recuerdo_Rayo.ogg", rayo, None, "láser 2400→600 Hz"),
    ("Recuerdo_Orbe.ogg", orbe, None, "«pum» + ping"),
    ("Recuerdo_Fusion.ogg", fusion, None, "EL GOLPE en t = 2,2"),
    ("Recuerdo_Onda.ogg", onda, None, "«uuomp» con doppler"),
]


def revisar_hoja(png):
    """La hoja existe, pesa y NO está en blanco (proporción de píxeles no blancos > 0,15)."""
    from PIL import Image
    im = Image.open(png).convert("RGB")
    a = np.asarray(im)
    no_blanco = float(np.mean(np.any(a < 245, axis=2)))
    return {"ancho": im.size[0], "alto": im.size[1], "bytes": os.path.getsize(png),
            "proporcion_no_blanca": round(no_blanco, 4), "ok": os.path.getsize(png) > 0 and no_blanco > 0.15}


def main():
    os.makedirs(SONIDOS, exist_ok=True)
    fichas, ok = [], 0
    for nombre, fn, pico_en, nota in SONIDOS_NUEVOS:
        fr, espec, sala_kw, master_kw = fn()
        ruta = os.path.join(SONIDOS, nombre)
        if sala_kw:
            fr.exportar(ruta, **sala_kw, **master_kw)
        else:
            fr.exportar(ruta, **master_kw)
        qc = F.qc_sonido(ruta, espec=espec)
        m = qc["medidas"]
        x = F.decodificar(ruta)
        duracion = len(x) / SR
        t_env, t_muestra = pico_envolvente(x)
        # la línea de tiempo del lote: duración exacta y, si la ficha lo exige, el instante del pico
        propios = []
        if abs(duracion - espec["duracion"]) > 0.05 + 1e-9:
            propios.append("duracion %.3f s se desvía de %.2f s" % (duracion, espec["duracion"]))
        if pico_en is not None and abs(t_env - pico_en) > 0.05 + 1e-9:
            propios.append("pico de envolvente en t=%.3f s (ficha: t≈%.2f s)" % (t_env, pico_en))
        veredicto = "OK" if (qc["ok"] and not propios) else "FALLA"
        if veredicto == "OK":
            ok += 1
        fichas.append(dict(archivo=nombre, nota=nota, veredicto=veredicto,
                           duracion_s=round(duracion, 3), pico_dbfs=m["pico_db"], rms_dbfs=m["rms_db"],
                           cresta_db=m["cresta_db"], agudos=m["agudos_ratio"],
                           tono_puro_db=m["tono_puro_db"], pico_envolvente_s=round(t_env, 3), pico_muestra_s=round(t_muestra, 3),
                           fallos=qc["fallos"] + propios, avisos=qc["avisos"], actos=qc["actos"], medidas=m,
                           espec=espec))
        print("[%s] %-24s dur %.3f s · pico %.2f dBFS · rms %.2f · cresta %.2f dB · ataque %.1f ms · agudos %.3f · tono puro %.1f dB (%.0f Hz, t=%.2f s) · pico envolvente t=%.3f · cor %s" % (
            veredicto, nombre, duracion, m["pico_db"], m["rms_db"], m["cresta_db"], m["ataque_s"] * 1000,
            m["agudos_ratio"], m["tono_puro_db"], m["tono_puro_hz"], m["tono_puro_t"], t_env, m["correlacion_estereo"]))
        for f_ in qc["fallos"] + propios:
            print("    ✘ " + f_)
        for f_ in qc["avisos"]:
            print("    ⚠ " + f_)
        for ac in qc["actos"]:
            print("    %s acto %-22s t=%6.3f s %s" % ("✔" if ac["ok"] else "✘", ac["etiqueta"], ac["t"],
                                                     ("subida %.4f" % ac["subida"]) if "subida" in ac else ("crece %.4f · tendencia %.2f" % (ac["crece"], ac["tendencia"]))))
    # LA HOJA de espectrogramas
    hoja = {"ok": False}
    try:
        F.hoja_espectrogramas([os.path.join(SONIDOS, s[0]) for s in SONIDOS_NUEVOS], HOJA,
                              titulo="LOS TRECE SONIDOS DEL RECUERDO LEJANO — v6.210", cols=2)
        hoja = revisar_hoja(HOJA)
        print("hoja: %s · %dx%d px · %d bytes · no blancos %.3f · %s" % (
            HOJA, hoja["ancho"], hoja["alto"], hoja["bytes"], hoja["proporcion_no_blanca"], "OK" if hoja["ok"] else "FALLA"))
    except Exception as e:  # noqa: BLE001
        print("(sin hoja: %s)" % e)
    with open(JSON_RUTA, "w", encoding="utf-8") as f:
        json.dump(dict(version="v6.210", titulo="LOS TRECE SONIDOS DEL RECUERDO LEJANO", puerta=BASE,
                       hoja=hoja, total_ok=ok, fichas=fichas), f, ensure_ascii=False, indent=1)
    print("informe:", JSON_RUTA)
    print("SONIDOS DEL RECUERDO v6.210: %d/%d OK" % (ok, len(SONIDOS_NUEVOS)))
    return 0 if (ok == len(SONIDOS_NUEVOS) and hoja["ok"]) else 1


if __name__ == "__main__":
    sys.exit(main())
