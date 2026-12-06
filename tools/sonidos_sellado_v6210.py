#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sonidos_sellado_v6210.py — LOS CINCO SONIDOS NUEVOS DEL JEFE «AETHON (SELLADO)»
# (v6.210). Un grimorio-dios sellado: runas, tinta, sombras de la página.
#
#   Sellado_TentaculoNace.ogg   (1,60 s)  nace la trampa en espiral
#   Sellado_TentaculoAtrapa.ogg (0,50 s)  el agarre
#   Sellado_Drena.ogg           (5,00 s EXACTAS)  el drenaje
#   Sellado_Presagio.ogg        (1,80 s)  el presagio del rayo devastador
#   Sellado_RayoGuia.ogg        (3,00 s EXACTAS)  el rayo que persigue
#
# Patrón de la casa (sonidos_jefe_v6205.py): síntesis con la forja → master → exportar
# .ogg (44,1 kHz) → qc_sonido SOBRE EL ARCHIVO EXPORTADO → hoja de espectrogramas →
# JSON de fichas. La puerta de calidad común (BASE). Los dos de duración EXACTA se
# miden además con ffprobe y con la decodificación (3 decimales; se falla si se desvían
# más de 0,05 s).
#
# Regla del lote: ningún tono FIJO por encima de 700 Hz vive más de 0,25 s. El zumbido
# eléctrico es una serie armónica de 50 Hz (líneas cada 4,6 bins: la mediana del entorno
# queda a la altura de los hombros → sin TONO PURO SOSTENIDO).
import json
import math
import os
import subprocess
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import numpy as np
import forja_sonido_v6189 as F

SR = F.SR
SONIDOS = os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds")
HOJA = os.path.join(AQUI, "hoja_sonidos_sellado_v6210.png")
JSON_RUTA = os.path.join(AQUI, "sonidos_sellado_v6210.json")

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
    """Fundido de arranque propio (capas que ya suenan en t = 0: la puerta mide el clic)."""
    x = np.array(x, dtype=np.float64)
    n = x.shape[0]
    a = min(n, max(1, int(subida * SR)))
    rampa = 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a)
    if x.ndim == 2:
        x[:a] *= rampa[:, None]
    else:
        x[:a] *= rampa
    return x


def grano_cristal(dur, f0, rng, indice=1.4, tau=0.035, ataque=0.002):
    """GRANO CRISTALINO: tono de vidrio FM (relación 1,41) recortado en 6 kHz + soplo de aire."""
    n = nm(dur)
    t = tl(n)
    tono = F.pasa_bajos(F.fm(f0, f0 * 1.41, indice, t), 6000.0, 2)
    aire = normalizar(F.pasa_banda(F.ruido_rosa(n, rng), min(f0 * 0.5, 4500.0), min(f0 * 2.0, 6200.0), 2))
    return remate(tono * F.golpe(n, tau, ataque) + 0.45 * aire * F.golpe(n, tau * 0.5, ataque))


def rms_db(seg):
    return 20.0 * math.log10(float(np.sqrt(np.mean(np.asarray(seg) ** 2))) + 1e-12)


def envolvente(x, ventana, hp=None):
    """Envolvente RMS (ventana en s) de la mezcla mono; con `hp` se mide solo por encima de esa frecuencia."""
    m = x.mean(axis=1)
    if hp:
        m = F.pasa_altos(m, hp, 2)
    w = max(1, nm(ventana))
    return np.sqrt(np.convolve(m ** 2, np.ones(w) / w, mode="same"))


def duracion_ffprobe(ruta):
    """Duración del contenedor según ffprobe, independiente de la forja."""
    r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", ruta],
                       stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
    try:
        return round(float(r.stdout.strip().split(",")[0]), 3)
    except ValueError:
        return None


def pico_envolvente(x):
    """Instante del máximo de la envolvente (RMS 10 ms suavizada 30 ms) y del pico de muestra."""
    m = x.mean(axis=1)
    w = nm(0.010)
    e = np.sqrt(np.convolve(m ** 2, np.ones(w) / w, mode="same"))
    k = max(3, nm(0.030))
    v = np.hanning(k)
    e = np.convolve(e, v / v.sum(), mode="same")
    return float(np.argmax(e) / SR), float(np.argmax(np.abs(x).max(axis=1)) / SR)


def cresta_en(e, t_desde, t_hasta):
    """Instante del máximo de la envolvente e dentro de [t_desde, t_hasta] s."""
    i1 = max(0, int(t_desde * SR))
    i2 = min(len(e), int(t_hasta * SR))
    return float((i1 + int(np.argmax(e[i1:i2]))) / SR)


# ══════════════════════════ LOS CINCO SONIDOS ══════════════════════════

def tentaculo_nace():
    """NACE LA TRAMPA EN ESPIRAL (1,60 s = cuerpo 1,40 + sala 0,20): susurro de papel
    (rosa 900–5400 Hz con aleteo que se acelera de 6 a 16 Hz y panorama en remolino)
    + silbido oscuro que sube 90→380 Hz (seno con sierra grave por debajo) + viento
    pardo 120→520 Hz. Todo crece hasta t = 1,0, donde la espiral encaja con un chasquido."""
    cuerpo, cola = 1.40, 0.20
    t_pico = 1.0
    fr = F.Forja(cuerpo, semilla=6231)
    t, n, rng = fr.t, fr.n, fr.rng
    env = np.where(t < t_pico, (t / t_pico) ** 1.6, np.exp(-(t - t_pico) / 0.09))
    # EL SUSURRO DE PAPEL
    fase = np.cumsum(6.0 + 10.0 * clip01(t / t_pico)) / SR
    aleteo = 0.55 + 0.45 * (0.5 + 0.5 * np.sin(2 * np.pi * fase)) ** 2
    papel = normalizar(F.pasa_banda(F.ruido_rosa(n, rng), 900.0, 5400.0, 2)) * aleteo * env * liso(t / 0.05) * 0.75
    fr.mezclar(F.panoramica(remate(papel, 0.03), 0.55 * np.sin(2 * np.pi * 0.8 * t)), 0.0, 1.0)
    # EL SILBIDO OSCURO que sube
    fs = expo(90.0, 380.0, t / t_pico)
    silbido = (F.seno(fs, t) + 0.35 * F.pasa_bajos(F.sierra(fs * 0.5, t), 650.0, 4)) * env * liso(t / 0.05) * 0.55
    fr.mezclar(remate(silbido, 0.03), 0.0, 1.0)
    viento = F.filtro_variable(F.ruido_pardo(n, rng), "band", expo(120.0, 520.0, clip01(t / t_pico)), octavas=0.8)
    fr.mezclar(normalizar(viento) * env * liso(t / 0.05) * 0.5, 0.0, 1.0)
    # EL NACIMIENTO: la espiral encaja
    nc = nm(0.08)
    chasquido = normalizar(F.pasa_banda(F.ruido_blanco(nc, rng), 1300.0, 6000.0, 2)) * F.golpe(nc, 0.014, 0.002)
    fr.mezclar(grano_cristal(0.09, 1900.0, rng, indice=1.4, tau=0.018, ataque=0.002) * 0.5, t_pico, 1.0, 0.0, "nace")
    fr.mezclar(chasquido * 0.45, t_pico, 1.0, 0.0)
    espec = dict(BASE, duracion=1.60, actos=[(0.0, "susurro de papel", "hinchazon"), (1.0, "nace")], hinchazon_s=0.85,
                 descripcion="Nace la trampa en espiral — susurro de papel con aleteo 6→16 Hz, silbido oscuro 90→380 Hz, pico en t ≈ 1,0 (v6.210)")
    return fr, espec, dict(sala_mezcla=0.22, sala_cola=cola, t60=0.6, oscuridad=3500.0), dict(techo_db=TECHO, fundido_out=0.05)


def tentaculo_atrapa():
    """EL AGARRE (0,50 s = cuerpo 0,44 + sala 0,06): chasquido húmedo en t = 0 (rosa
    700–3500 Hz + palmada 900→250 Hz, cierre a los 35 ms) + golpe sordo de tinta en
    t = 0,02 (seno 150→55 Hz + charco pardo LP 500 Hz) + chorreo con aleteo de 28 Hz."""
    cuerpo, cola = 0.44, 0.06
    fr = F.Forja(cuerpo, semilla=6232)
    t, n, rng = fr.t, fr.n, fr.rng
    nc = nm(0.07)
    tc = tl(nc)
    chasquido = normalizar(F.pasa_banda(F.ruido_rosa(nc, rng), 700.0, 3500.0, 2)) * F.golpe(nc, 0.018, 0.002)
    palmada = F.seno(expo(900.0, 250.0, tc / 0.04), tc) * F.golpe(nc, 0.020, 0.002) * 0.6
    fr.mezclar(remate(chasquido + palmada, 0.01) * 0.9, 0.0, 1.0, 0.0, "chasquido")
    nc2 = nm(0.04)
    cierre = normalizar(F.pasa_banda(F.ruido_blanco(nc2, rng), 1500.0, 5200.0, 2)) * F.golpe(nc2, 0.008, 0.002) * 0.45
    fr.mezclar(cierre, 0.035, 1.0, 0.3)
    # EL GOLPE SORDO de tinta
    ng = nm(0.30)
    tg = tl(ng)
    tinta = F.seno(expo(150.0, 66.0, tg / 0.08), tg) * F.golpe(ng, 0.065, 0.004)
    charco = normalizar(F.pasa_bajos(F.ruido_pardo(ng, rng), 500.0, 2)) * F.golpe(ng, 0.07, 0.004) * 0.7
    fr.mezclar(remate(tinta), 0.02, 1.0, 0.0, "golpe de tinta")
    fr.mezclar(charco, 0.02, 1.0)
    # EL CHORREO húmedo
    nq = nm(0.36)
    tq = tl(nq)
    chorreo = F.pasa_banda(F.ruido_rosa(nq, rng), 300.0, 1200.0, 2)
    chorreo = normalizar(chorreo) * (0.6 + 0.4 * np.sin(2 * np.pi * 28.0 * tq)) * F.golpe(nq, 0.07, 0.004) * 0.28
    fr.mezclar(chorreo, 0.04, 1.0, -0.15)
    espec = dict(BASE, duracion=0.50, actos=[(0.0, "chasquido"), (0.02, "golpe de tinta")],
                 descripcion="El agarre — chasquido húmedo en t = 0, golpe sordo de tinta 150→55 Hz en t = 0,02, chorreo (v6.210)")
    return fr, espec, dict(sala_mezcla=0.20, sala_cola=cola, t60=0.4, oscuridad=2500.0), dict(techo_db=TECHO, fundido_out=0.03)


def drena():
    """EL DRENAJE (5,00 s EXACTAS, sin cola fuera del buffer): succión pulsante — un lecho
    de ruido rosa cuya banda baja al tragar (1350→430 Hz) y vuelve a subir, con 10
    pulsos uno cada 0,5 s (cresta en cada pulso + «glu» grave 180→95 Hz), nivel parejo,
    arranque ya sonando (fundido de 4 ms) y salida suave en 4,7–5,0."""
    fr = F.Forja(5.00, semilla=6233)
    t, n, rng = fr.t, fr.n, fr.rng
    periodo = 0.5
    fase = np.mod(t, periodo)
    pulso = np.exp(-fase / 0.16)
    anticipo = liso((fase - (periodo - 0.06)) / 0.06)
    ganancia = 0.55 + 0.45 * np.maximum(pulso, anticipo)
    pos_hz = np.where(fase < 0.30, expo(1350.0, 430.0, liso(fase / 0.30)), expo(430.0, 1350.0, liso((fase - 0.30) / 0.20)))
    bordes = [180.0, 320.0, 560.0, 1000.0, 1800.0, 3200.0, 5600.0]
    centros = np.log2(np.sqrt(np.array(bordes[:-1]) * np.array(bordes[1:])))
    lp = np.log2(pos_hz)
    G = np.exp(-((centros[:, None] - lp[None, :]) / 0.45) ** 2)
    succion = normalizar(F.banco_bandas(F.ruido_rosa(n, rng), bordes, G)) * ganancia * 1.6
    latido_grave = F.seno(95.0 * (1.0 + 0.02 * np.sin(2 * np.pi * 4.5 * t)), t) * ganancia * 0.30
    salida = 1.0 - liso((t - 4.7) / 0.3)
    fr.mezclar(arranque(succion * salida, 0.004), 0.0, 1.0, 0.0)
    fr.mezclar(arranque(remate(latido_grave * salida, 0.03), 0.004), 0.0, 1.0)
    actos = []
    for k in range(10):
        nk = nm(0.12)
        tk_ = tl(nk)
        glu = F.seno(expo(180.0, 95.0, tk_ / 0.05), tk_) * F.golpe(nk, 0.045, 0.003) * 0.55
        etiqueta = "pulso %d" % (k + 1)
        fr.mezclar(glu, 0.5 * k, 1.0, 0.0, etiqueta)
        actos.append((0.5 * k, etiqueta))
    espec = dict(BASE, duracion=5.00, actos=actos,
                 descripcion="El drenaje — 5 s exactas de succión pulsante (banda 1350→430 Hz + glu 180→95 Hz), 10 pulsos cada 0,5 s, salida suave 4,7–5,0 (v6.210)")
    return fr, espec, None, dict(techo_db=TECHO, fundido_out=0.03)


def presagio():
    """EL PRESAGIO DEL RAYO DEVASTADOR (1,80 s = cuerpo 1,66 + sala 0,14): alarma que
    sube — seis barridos de 0,25 s con DOS TONOS QUE CONVERGEN (uno sube 520→880 Hz,
    el otro baja 1180→920 Hz; cada barrido un 5 % más agudo) — cuerno oscuro 98→123 Hz,
    aire, y LATIDOS en t = 0 · 0,6 · 1,2 (seno 64→38 Hz). En 1,8 ya está en silencio."""
    cuerpo, cola = 1.66, 0.14
    fr = F.Forja(cuerpo, semilla=6234)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA ALARMA que sube
    ns = nm(0.22)
    ts = tl(ns)
    for k in range(6):
        sube = 1.0 + 0.05 * k
        fA = expo(520.0 * sube, 880.0 * sube, ts / 0.22)
        fB = expo(1180.0 * sube, 920.0 * sube, ts / 0.22)
        env = liso(ts / 0.012) * (1.0 - liso((ts - 0.17) / 0.05))
        alarma = (F.seno(fA, ts) + F.seno(fB, ts)) * env * 0.26 * (0.7 + 0.3 * k / 5.0)
        fr.mezclar(alarma, 0.25 * k, 1.0, -0.25 if k % 2 == 0 else 0.25)
    # EL CUERNO oscuro
    nh = nm(1.56)
    th = tl(nh)
    fh = expo(98.0, 123.5, th / 1.56) * (1.0 + 0.012 * np.sin(2 * np.pi * 5.0 * th))
    cuerno = F.pasa_bajos(F.sierra(fh, th), 650.0, 4) * (th / 1.56) ** 1.2 * liso(th / 0.05) * 0.45
    fr.mezclar(remate(cuerno, 0.08), 0.0, 1.0)
    aire = normalizar(F.pasa_banda(F.ruido_rosa(nh, rng), 1000.0, 5000.0, 2)) * (th / 1.56) ** 1.6 * liso(th / 0.08) * 0.22
    fr.mezclar(remate(aire, 0.08), 0.0, 1.0)
    # LOS LATIDOS
    nl = nm(0.30)
    tl_ = tl(nl)
    latido = F.seno(expo(64.0, 38.0, tl_ / 0.12), tl_) * F.golpe(nl, 0.085, 0.004)
    sordo = normalizar(F.pasa_bajos(F.ruido_pardo(nl, rng), 240.0, 2)) * F.golpe(nl, 0.05, 0.004) * 0.5
    capa = remate(latido + sordo, 0.03)
    actos = []
    for k, t0 in enumerate((0.0, 0.6, 1.2)):
        etiqueta = "latido %d" % (k + 1)
        fr.mezclar(capa, t0, 1.0, 0.0, etiqueta)
        actos.append((t0, etiqueta))
    espec = dict(BASE, duracion=1.80, actos=actos,
                 descripcion="El presagio — alarma que sube con dos tonos que convergen (520→880 y 1180→920 Hz), latidos en t = 0 · 0,6 · 1,2, silencio en 1,8 (v6.210)")
    return fr, espec, dict(sala_mezcla=0.18, sala_cola=cola, t60=0.2, oscuridad=3000.0), dict(techo_db=TECHO, fundido_out=0.05)


def rayo_guia():
    """EL RAYO QUE PERSIGUE (3,00 s EXACTAS, sin cola fuera del buffer): zumbido
    eléctrico — sierra inestable de 50 Hz + su segundo armónico, con parpadeo del arco
    y cama de chispas — con CHASQUIDOS cada 0,25 s (t = 0 … 2,5). En 2,7 el zumbido
    cae (50→22 Hz) y se APAGA en un crepitar (2,7–3,0)."""
    fr = F.Forja(3.00, semilla=6235)
    t, n, rng = fr.t, fr.n, fr.rng
    t_apaga = 2.7
    # EL ZUMBIDO ELÉCTRICO
    f_zumbido = 50.0 * (1.0 + 0.012 * np.sin(2 * np.pi * 0.37 * t) + 0.006 * np.sin(2 * np.pi * 3.1 * t))
    zumbido = F.sierra(f_zumbido, t) + 0.6 * F.sierra(f_zumbido * 2.0, t, 0.25)
    zumbido = F.pasa_bajos(zumbido, 5200.0, 2)
    paso = nm(0.07)
    parpadeo = np.repeat(rng.uniform(0.0, 1.0, size=n // paso + 2), paso)[:n]
    v = np.hanning(nm(0.012))
    parpadeo = np.convolve(parpadeo, v / v.sum(), mode="same")
    parpadeo = 0.82 + 0.18 * (parpadeo - parpadeo.min()) / (parpadeo.max() - parpadeo.min() + 1e-12)
    vida = liso(t / 0.03) * (1.0 - liso((t - t_apaga) / 0.06))
    fr.mezclar(arranque(zumbido * parpadeo * vida * 0.30, 0.004), 0.0, 1.0)
    # LA CAMA DE CHISPAS
    chispa = (rng.random(n) < 0.003).astype(np.float64)
    nucleo = np.exp(-tl(nm(0.03)) / 0.004)
    cama = F.pasa_banda(F.ruido_blanco(n, rng), 2000.0, 6000.0, 2) * normalizar(np.convolve(chispa, nucleo)[:n])
    fr.mezclar(arranque(cama * vida * 0.14, 0.004), 0.0, 1.0)
    # LOS CHASQUIDOS periódicos
    actos = []
    nc = nm(0.07)
    tc = tl(nc)
    for k in range(11):
        fz = 2600.0 + 350.0 * (k % 3)
        chasquido = normalizar(F.pasa_banda(F.ruido_blanco(nc, rng), 1600.0, 5600.0, 2)) * F.golpe(nc, 0.007, 0.002)
        zap = F.pasa_bajos(F.fm(fz, fz * 1.41, 1.2, tc), 5200.0, 4) * F.golpe(nc, 0.014, 0.002)
        tic = F.seno(expo(240.0, 110.0, tc / 0.03), tc) * F.golpe(nc, 0.02, 0.002) * 0.4
        g = 0.55 * (0.9 + 0.2 * rng.random())
        etiqueta = "chasquido %d" % (k + 1)
        fr.mezclar(remate((chasquido + 0.5 * zap + tic) * g), 0.25 * k, 1.0, rng.uniform(-0.3, 0.3), etiqueta)
        actos.append((0.25 * k, etiqueta))
    # LA APAGADA: el zumbido cae y se apaga en un crepitar (2,7 → 3,0)
    nap = nm(0.26)
    tap = tl(nap)
    apagada = F.pasa_bajos(F.sierra(expo(50.0, 22.0, tap / 0.26), tap), 900.0, 2) * F.golpe(nap, 0.09, 0.004) * 0.28
    fr.mezclar(remate(apagada), t_apaga, 1.0)
    crepitar = np.zeros((n, 2))
    for k in range(26):
        tk = t_apaga + 0.02 + 0.26 * rng.random() ** 1.3
        nc3 = nm(0.03)
        crep = normalizar(F.pasa_banda(F.ruido_blanco(nc3, rng), 1800.0, 6000.0, 2)) * F.golpe(nc3, rng.uniform(0.004, 0.010), 0.001)
        g = rng.uniform(0.24, 0.72) * (1.0 - 0.7 * (tk - t_apaga) / 0.28)   # el crepitar se oye sobre el zumbido que muere
        i0 = int(round(tk * SR))
        i1 = min(n, i0 + nc3)
        crepitar[i0:i1] += F.panoramica(remate(crep) * g, rng.uniform(-0.8, 0.8))[: i1 - i0]
    salida = 1.0 - liso((t - 2.84) / 0.16)
    fr.mezclar(crepitar * salida[:, None], 0.0, 1.0)
    espec = dict(BASE, duracion=3.00, actos=actos,
                 descripcion="El rayo que persigue — 3 s exactas de zumbido eléctrico (sierra 50 Hz inestable), chasquidos cada 0,25 s, apagada con crepitar en 2,7–3,0 (v6.210)")
    return fr, espec, None, dict(techo_db=TECHO, fundido_out=0.03)


# ══════════════════════════ revisiones propias de la línea de tiempo ══════════════════════════
def revisar_drena(x):
    """10 pulsos uno cada 0,5 s, nivel parejo, sin silencio al inicio, salida suave en 4,7–5,0."""
    e = envolvente(x, 0.012)
    crestas = [round(cresta_en(e, 0.5 * k - 0.10, 0.5 * k + 0.15), 3) for k in range(10)]
    bloques = [rms_db(x[int(0.5 * k * SR): int(0.5 * (k + 1) * SR)]) for k in range(9)]
    salida = [rms_db(x[int(a * SR): int(b * SR)]) for a, b in ((4.7, 4.8), (4.85, 4.95), (4.95, 5.0))]
    info = dict(crestas_s=crestas, rms_por_bloque_db=[round(b, 2) for b in bloques],
                desnivel_db=round(max(bloques) - min(bloques), 2),
                rms_inicio_50ms_db=round(rms_db(x[:nm(0.05)]), 2), rms_salida_db=[round(s, 1) for s in salida])
    fallos = []
    for k, c in enumerate(crestas):
        if abs(c - 0.5 * k) > 0.03:   # la cresta de una envolvente de 12 ms va unos 10–20 ms por detrás del ataque
            fallos.append("el pulso %d cresta en t=%.3f s (ficha t=%.2f s)" % (k + 1, c, 0.5 * k))
    if max(bloques) - min(bloques) > 3.0:
        fallos.append("nivel desparejo: desnivel %.2f dB entre pulsos" % (max(bloques) - min(bloques)))
    if rms_db(x[:nm(0.05)]) < -30.0:
        fallos.append("silencio al inicio: rms de los primeros 50 ms %.1f dBFS" % rms_db(x[:nm(0.05)]))
    if not (salida[0] > salida[1] > salida[2]):
        fallos.append("la salida 4,7–5,0 no baja de forma suave: %s dBFS" % [round(s, 1) for s in salida])
    return info, fallos


def revisar_presagio(x):
    """Latidos en t = 0 · 0,6 · 1,2 y en 1,8 ya está en silencio."""
    e = envolvente(x, 0.006)
    latidos = [round(cresta_en(e, t0, t0 + 0.08), 3) for t0 in (0.0, 0.6, 1.2)]
    cola = rms_db(x[int(1.70 * SR):])
    fin = rms_db(x[int(1.75 * SR):])
    info = dict(latidos_s=latidos, rms_1_70_1_80_db=round(cola, 1), rms_1_75_1_80_db=round(fin, 1))
    fallos = []
    for t0, c in zip((0.0, 0.6, 1.2), latidos):
        if abs(c - t0) > 0.05:
            fallos.append("latido de t=%.1f s cresta en t=%.3f s" % (t0, c))
    if cola > -45.0:
        fallos.append("en 1,8 NO está en silencio: rms 1,70–1,80 = %.1f dBFS" % cola)
    return info, fallos


def revisar_rayo_guia(x):
    """Chasquidos cada 0,25 s, zumbido sostenido y apagada con crepitar en 2,7–3,0."""
    # la cresta del chasquido se mide por encima de 700 Hz: el «tic» grave haría oscilar la envolvente
    e = envolvente(x, 0.003, hp=700.0)
    crestas = [round(cresta_en(e, 0.25 * k - 0.015, 0.25 * k + 0.05), 3) for k in range(11)]
    zumbido = rms_db(x[int(0.5 * SR): int(2.6 * SR)])
    crepitar = rms_db(x[int(2.74 * SR): int(2.98 * SR)])
    fin = rms_db(x[int(2.96 * SR):])

    def brillo(seg):
        m = seg.mean(axis=1) * np.hanning(len(seg))
        E = np.abs(np.fft.rfft(m)) ** 2
        f = np.fft.rfftfreq(len(m), 1.0 / SR)
        return round(float(E[f > 3000.0].sum() / (E.sum() + 1e-12)), 4)

    info = dict(crestas_s=crestas, rms_zumbido_db=round(zumbido, 2), rms_crepitar_db=round(crepitar, 2),
                brillo_zumbido=brillo(x[int(0.5 * SR): int(2.6 * SR)]), brillo_crepitar=brillo(x[int(2.74 * SR): int(2.98 * SR)]),
                rms_2_96_3_00_db=round(fin, 1))
    fallos = []
    for k, c in enumerate(crestas):
        if abs(c - 0.25 * k) > 0.02:
            fallos.append("chasquido %d cresta en t=%.3f s (ficha t=%.2f s)" % (k + 1, c, 0.25 * k))
    if not (info["brillo_crepitar"] > info["brillo_zumbido"]):
        fallos.append("el final no crepita más que el zumbido (%s vs %s)" % (info["brillo_crepitar"], info["brillo_zumbido"]))
    if fin > -40.0:
        fallos.append("no se apaga: rms 2,96–3,00 = %.1f dBFS" % fin)
    return info, fallos


EXTRAS = {"Sellado_Drena.ogg": revisar_drena, "Sellado_Presagio.ogg": revisar_presagio, "Sellado_RayoGuia.ogg": revisar_rayo_guia}

# (archivo, receta, instante del pico exigido por la ficha o None, nota)
SONIDOS_NUEVOS = [
    ("Sellado_TentaculoNace.ogg", tentaculo_nace, 1.0, "pico en t ≈ 1,0"),
    ("Sellado_TentaculoAtrapa.ogg", tentaculo_atrapa, None, "t = 0 chasquido · t = 0,02 tinta"),
    ("Sellado_Drena.ogg", drena, None, "5,00 s EXACTAS · 10 pulsos cada 0,5 s"),
    ("Sellado_Presagio.ogg", presagio, None, "latidos en t = 0 · 0,6 · 1,2"),
    ("Sellado_RayoGuia.ogg", rayo_guia, None, "3,00 s EXACTAS · chasquidos cada 0,25 s"),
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
        dur_ffprobe = duracion_ffprobe(ruta)
        t_env, t_muestra = pico_envolvente(x)
        propios = []
        if abs(duracion - espec["duracion"]) > 0.05 + 1e-9:
            propios.append("duracion %.3f s se desvía de %.2f s" % (duracion, espec["duracion"]))
        if dur_ffprobe is None or abs(dur_ffprobe - espec["duracion"]) > 0.05 + 1e-9:
            propios.append("duracion ffprobe %s s se desvía de %.2f s" % (dur_ffprobe, espec["duracion"]))
        if pico_en is not None and abs(t_env - pico_en) > 0.05 + 1e-9:
            propios.append("pico de envolvente en t=%.3f s (ficha: t≈%.2f s)" % (t_env, pico_en))
        info_extra = {}
        if nombre in EXTRAS:
            info_extra, fallos_extra = EXTRAS[nombre](x)
            propios += fallos_extra
        veredicto = "OK" if (qc["ok"] and not propios) else "FALLA"
        if veredicto == "OK":
            ok += 1
        fichas.append(dict(archivo=nombre, nota=nota, veredicto=veredicto,
                           duracion_s=round(duracion, 3), duracion_ffprobe_s=dur_ffprobe, pico_dbfs=m["pico_db"],
                           rms_dbfs=m["rms_db"], cresta_db=m["cresta_db"], agudos=m["agudos_ratio"],
                           tono_puro_db=m["tono_puro_db"], pico_envolvente_s=round(t_env, 3), pico_muestra_s=round(t_muestra, 3),
                           fallos=qc["fallos"] + propios, avisos=qc["avisos"], actos=qc["actos"], medidas=m,
                           linea_de_tiempo=info_extra, espec=espec))
        print("[%s] %-26s dur %.3f s (ffprobe %s) · pico %.2f dBFS · rms %.2f · cresta %.2f dB · ataque %.1f ms · agudos %.3f · tono puro %.1f dB (%.0f Hz, t=%.2f s) · pico envolvente t=%.3f · cor %s" % (
            veredicto, nombre, duracion, ("%.3f" % dur_ffprobe) if dur_ffprobe is not None else "?", m["pico_db"], m["rms_db"],
            m["cresta_db"], m["ataque_s"] * 1000, m["agudos_ratio"], m["tono_puro_db"], m["tono_puro_hz"], m["tono_puro_t"], t_env,
            m["correlacion_estereo"]))
        for f_ in qc["fallos"] + propios:
            print("    ✘ " + f_)
        for f_ in qc["avisos"]:
            print("    ⚠ " + f_)
        for ac in qc["actos"]:
            print("    %s acto %-18s t=%6.3f s %s" % ("✔" if ac["ok"] else "✘", ac["etiqueta"], ac["t"],
                                                     ("subida %.4f" % ac["subida"]) if "subida" in ac else ("crece %.4f · tendencia %.2f" % (ac["crece"], ac["tendencia"]))))
        if info_extra:
            print("    línea de tiempo: %s" % json.dumps(info_extra, ensure_ascii=False))
    # LA HOJA de espectrogramas
    hoja = {"ok": False}
    try:
        F.hoja_espectrogramas([os.path.join(SONIDOS, s[0]) for s in SONIDOS_NUEVOS], HOJA,
                              titulo="LOS CINCO SONIDOS NUEVOS DEL SELLADO — v6.210", cols=2)
        hoja = revisar_hoja(HOJA)
        print("hoja: %s · %dx%d px · %d bytes · no blancos %.3f · %s" % (
            HOJA, hoja["ancho"], hoja["alto"], hoja["bytes"], hoja["proporcion_no_blanca"], "OK" if hoja["ok"] else "FALLA"))
    except Exception as e:  # noqa: BLE001
        print("(sin hoja: %s)" % e)
    with open(JSON_RUTA, "w", encoding="utf-8") as f:
        json.dump(dict(version="v6.210", titulo="LOS CINCO SONIDOS NUEVOS DE AETHON (SELLADO)", puerta=BASE,
                       hoja=hoja, total_ok=ok, fichas=fichas), f, ensure_ascii=False, indent=1)
    print("informe:", JSON_RUTA)
    print("SONIDOS DEL SELLADO v6.210: %d/%d OK" % (ok, len(SONIDOS_NUEVOS)))
    return 0 if (ok == len(SONIDOS_NUEVOS) and hoja["ok"]) else 1


if __name__ == "__main__":
    sys.exit(main())
