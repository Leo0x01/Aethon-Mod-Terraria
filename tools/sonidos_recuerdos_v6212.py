#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sonidos_recuerdos_v6212.py — LA SEGUNDA VOZ DEL JEFE «FRAGMENTOS DE UN
# RECUERDO LEJANO — AETHON» (v6.212). LA CARTA: «Mejora y cambia todos los
# efectos de sonido de Aethon recuerdos».
#
# La v6.210 les dio la PRIMERA voz (hinchadas etéreas, platillos, rugidos).
# Esta es LA SEGUNDA: el jefe SUENA A RECUERDO — todo el lote se reescribe
# con la firma nueva de la casa:
#   · EL DUALISMO LUZ/SOMBRA: cada sonido lleva SU cara luminosa (granos de
#     vidrio FM, campanillas, coros < 700 Hz) y SU cara oscura (sierras
#     sub-graves 29-58 Hz, masa, gargantas con FM) — el jefe es UN SER DE
#     LUZ Y SOMBRA y cada efecto lo canta entero.
#   · EL TRINO ESTELAR (la firma v6.212): tres granos de vidrio en escala
#     mayor pentatónica (A-C#-E-F#-A) que SIEMPRE suenan juntos con
#     micro-desfases — el «cristal que recuerda» del jefe. Vive en Nace,
#     Fase, Muerte y Fusion.
#   · LOS GLIDES DOBLES: los barridos suben Y bajan (el recuerdo va y viene
#     — nada sube directo: sube, duda, cae un tercio y remata).
#   · LA PUERTA DE CALIDAD COMO ESTABA (BASE): sin tonos fijos > 700 Hz
#     viviendo más de 0,25 s, picos entre -14 y -6 dB, techo -8 dB.
# Patrón de la casa: forja → sala → master → .ogg 44,1 kHz → qc_sonido
# SOBRE EL ARCHIVO EXPORTADO → hoja de espectrogramas → JSON de fichas.
import json
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import numpy as np
import forja_sonido_v6189 as F

SR = F.SR
SONIDOS = os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds")
HOJA = os.path.join(AQUI, "hoja_sonidos_recuerdos_v6212.png")
JSON_RUTA = os.path.join(AQUI, "sonidos_recuerdos_v6212.json")

BASE = dict(tol_duracion=0.05, pico_min_db=-14.0, pico_max_db=-6.0,
            tono_puro_db=26.0, max_agudos=0.08)
TECHO = -8.0


# ══════════════════════════ utilidades del lote ══════════════════════════
def clip01(x):
    return np.clip(x, 0.0, 1.0)


def expo(a, b, x):
    return a * (b / a) ** clip01(x)


def nm(d):
    return int(round(d * SR))


def tl(n):
    return np.arange(n, dtype=np.float64) / SR


def liso(u):
    return 0.5 - 0.5 * np.cos(np.pi * clip01(u))


def normalizar(x):
    return x / (np.max(np.abs(x)) + 1e-12)


def remate(x, cola=0.012):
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
    x = np.array(x, dtype=np.float64)
    n = x.shape[0]
    a = min(n, max(1, int(subida * SR)))
    rampa = 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a)
    if x.ndim == 2:
        x[:a] *= rampa[:, None]
    else:
        x[:a] *= rampa
    return x


def coro_de_senos(n, frecuencias, t, desafin=0.45, desliza=None):
    """EL CORO DE LA CASA: senos desafinados y deslizantes (los recuerdos
    no afinan igual cada vez)."""
    out = np.zeros(n)
    for i, f in enumerate(frecuencias):
        fi = f * (1.0 + (i % 3 - 1) * desafin / 100.0)
        if desliza is not None:
            fi = fi * (1.0 + desliza * np.sin(2 * np.pi * 0.7 * t + i))
        out += np.sin(2 * np.pi * fi * t + i * 1.7)
    return out / max(1, len(frecuencias))


def trino_estelar(rng, dur=0.42, base=880.0, caida_extra=0.0):
    """EL TRINO ESTELAR (la firma v6.212): tres granos de vidrio FM en
    pentatónica mayor (base, ×1,25, ×1,5) con micro-desfases de 12-30 ms —
    el cristal que recuerda. `caida_extra` baja el último grano (la sombra
    del trino: el recuerdo que se apaga)."""
    total = nm(dur)
    out = np.zeros(total)
    grados = [1.0, 1.25, 1.5]
    desfases = [0.000, 0.012, 0.024]
    for g, (grado, desfase) in zip(grados, zip(grados, desfases)):
        n = nm(dur - desfase - 0.06)
        t = tl(n)
        f = base * grado
        if g == grados[-1]:
            f = f * (1.0 - caida_extra)   # la caída del último
        grano = F.fm(f, f * 2.01, 1.8 + rng.random() * 0.5, t)
        grano = grano * F.golpe(n, 0.10 + 0.05 * rng.random(), 0.003)
        i0 = nm(desfase)
        out[i0:i0 + n] += grano * (0.9 - 0.15 * grados.index(grado) * 0.5)
    return remate(out, 0.02)


def pico_envolvente(x):
    if x.ndim == 2:
        x = x.mean(axis=1)
    env = np.abs(x)
    win = nm(0.02)
    if len(env) > win > 1:
        kernel = np.ones(win) / win
        env = np.convolve(env, kernel, mode="same")
    return float(np.argmax(env) / SR)


# ══════════════════════════ las recetas de la segunda voz ══════════════════════════
def nace():
    """EL RECUERDO DESPIERTA (3,10 s): v6.212 — LA INHALACIÓN INVERTIDA:
    en vez de la hinchada etérea lisa, un coro que EMPIEZA fuerte y se
    AHOGA mientras LA SOMBRA crece (sierra 44 Hz con FM creciente — el
    dios tragándose la luz), y EL TRINO ESTELAR en t = 1,70 (la última cosa
    luminosa antes del rugido). EL RUGIDO en t = 2,05: doble — la garganta
    oscura Y la campana quebrada (330 Hz inarmónica cayendo a 240)."""
    cuerpo, cola = 2.55, 0.55
    t_pico = 2.05
    fr = F.Forja(cuerpo, semilla=62121)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA LUZ QUE SE AHOGA (el coro entra fuerte y decae — el inverso de la v6.210)
    coro = F.coro(coro_de_senos(n, [98.0, 146.83, 196.0, 293.66, 392.0], t,
                                desafin=0.6, desliza=0.004),
                  retardo_ms=14.0, profundidad=0.55, velocidad=0.33, mezcla=0.5)
    luz_muere = np.exp(-t / 1.10) * (1.0 - liso(t / 0.10))
    fr.mezclar(arranque(remate(coro * luz_muere * 0.52, 0.03), 0.012), 0.0, 1.0, 0.0)
    # LA SOMBRA QUE CRECE (la sierra sub-grave con FM acelerando)
    sombra = F.sierra(44.0 * (1.0 + 0.04 * np.sin(2 * np.pi * 7.3 * t)), t)
    sombra = F.fm_directo(sombra, 13.0 * liso(t / t_pico), t) if hasattr(F, 'fm_directo') else sombra
    sombra = F.pasa_bajos(sombra, 520.0, 4) * (t / t_pico) ** 2.2 * 0.60
    fr.mezclar(remate(sombra, 0.03), 0.0, 1.0, 0.0)
    # EL TRINO ESTELAR (t = 1,70 — lo último que brilla)
    trino = trino_estelar(rng, 0.46, base=520.0, caida_extra=0.18)
    fr.mezclar(F.pasa_bajos(trino, 7000.0, 2) * 0.38, 1.70, 1.0, 0.0, "EL TRINO")
    # EL RUGIDO DOBLE (t = 2,05)
    ng = nm(0.55)
    tg = tl(ng)
    garganta = F.sierra(52.0 * (1.0 + 0.06 * np.sin(2 * np.pi * 9.0 * tg)), tg)
    garganta = garganta * (1.0 + 1.8 * np.sin(2 * np.pi * 12.0 * tg))
    garganta = F.pasa_bajos(garganta, 640.0, 4) * F.adsr(ng, 0.015, 0.10, 0.55, 0.30)
    masa = F.seno(27.5, tg) * F.golpe(ng, 0.32, 0.004) * 0.85
    fr.mezclar(garganta, t_pico, 1.0, 0.0, "EL RUGIDO")
    fr.mezclar(remate(masa, 0.03), t_pico, 1.0)
    # LA CAMPANA QUEBRADA (330→240 Hz inarmónica — la luz que se rompe)
    nc = nm(0.40)
    fc = expo(330.0, 240.0, tl(nc) / 0.40)
    campana = F.campana(330.0, tl(nc), inarmonico=1.47, decaimiento=0.55)
    campana = campana * F.golpe(nc, 0.05, 0.002) * 0.42
    fr.mezclar(campana, t_pico, 1.0, 0.15)
    # LA CENIZA (rosa agudo que llueve tras el rugido)
    nz = nm(0.50)
    ceniza = normalizar(F.pasa_banda(F.ruido_rosa(nz, rng), 2400.0, 8000.0, 2))
    ceniza = ceniza * np.exp(-tl(nz) / 0.22) * 0.40
    fr.mezclar(remate(ceniza, 0.02), t_pico + 0.10, 1.0, 0.0)
    espec = dict(BASE, duracion=3.10,
                 actos=[(2.05, "EL RUGIDO DOBLE")],
                 descripcion="El recuerdo despierta v6.212 — la luz se ahoga mientras la sombra crece (sierra 44 Hz FM), EL TRINO ESTELAR en 1,70, el RUGIDO DOBLE en 2,05 y la campana quebrada")
    return fr, espec, dict(sala_mezcla=0.32, sala_cola=cola, t60=1.1, oscuridad=5200.0), dict(techo_db=TECHO, fundido_out=0.06)


def carga():
    """EL TELEGRAFO (0,60 s): v6.212 — EL CONTEO DE CRISTAL: el silbido de
    la v6.210 se convierte en TRES pulsos de vidrio que se ACORTAN
    (0,16 → 0,11 → 0,07 s — la cuenta regresiva que aprieta) sobre un
    sub-grave que hincha (36 Hz), y el destello final DOBLE (dos granos
    FM en quinta, el aviso de que ya viene)."""
    cuerpo, cola = 0.50, 0.10
    fr = F.Forja(cuerpo, semilla=62122)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL SUB-GRAVE QUE HINCHA
    sub = F.seno(36.0 + 8.0 * liso(t / 0.5), t) * (t / 0.5) ** 1.8 * 0.50
    fr.mezclar(remate(sub, 0.02), 0.0, 1.0, 0.0)
    # LOS TRES PULSOS DE CRISTAL (cada vez más cortos y agudos)
    pulsos = [(0.02, 0.16, 900.0), (0.21, 0.11, 1130.0), (0.36, 0.07, 1410.0)]
    for (t0, dur, f0) in pulsos:
        np_ = nm(dur)
        tp = tl(np_)
        v = tp / dur
        barra = F.filtro_variable(F.ruido_rosa(np_, rng), "band",
                                  expo(f0 * 0.6, f0 * 2.4, v), octavas=0.8)
        barra = normalizar(barra) * liso(v * 1.4) * (1.0 - liso((v - 0.8) / 0.2)) * 0.55
        fr.mezclar(remate(barra, 0.012), t0, 1.0, 0.0)
    # EL DESTELLO DOBLE (la quinta final)
    nd = nm(0.13)
    td = tl(nd)
    quinto = F.fm(1240.0, 2480.0, 2.2, td) * F.golpe(nd, 0.06, 0.003) * 0.42
    fr.mezclar(F.pasa_bajos(quinto, 7000.0, 2), 0.38, 1.0, 0.0, "el destello doble")
    quinto2 = F.fm(1860.0, 3720.0, 2.0, td) * F.golpe(nd, 0.05, 0.003) * 0.30
    fr.mezclar(F.pasa_bajos(quinto2, 8000.0, 2), 0.40, 1.0, 0.1)
    espec = dict(BASE, duracion=0.60, actos=[(0.02, "el conteo de cristal"), (0.38, "el destello doble")],
                 descripcion="El telégrafo v6.212 — TRES pulsos de vidrio que se acortan (0,16→0,11→0,07 s), sub-grave 36 Hz que hincha y el destello doble en quinta")
    return fr, espec, dict(sala_mezcla=0.20, sala_cola=cola, t60=0.5, oscuridad=5000.0), dict(techo_db=TECHO, fundido_out=0.04)


def embole():
    """LA EMBESTIDA (0,34 s): v6.212 — EL PENDORCHO: el whoosh de la
    v6.210 gana EL ARRANQUE SECO (golpe de presión de 30 ms — el pisotón
    del dios lanzándose) y LA ESTELA METÁLICA (banda 2,4-6 kHz que BARRA
    hacia arriba al pasar — el filo del recuerdo cortando el aire)."""
    cuerpo, cola = 0.24, 0.10
    fr = F.Forja(cuerpo, semilla=62123)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL WHOOSH CENTRAL (rosa que cae — el cuerpo pasando)
    whoosh = F.filtro_variable(F.ruido_rosa(n, rng), "band",
                               expo(1600.0, 320.0, clip01(t / 0.22)), octavas=1.1)
    whoosh = normalizar(whoosh) * F.adsr(n, 0.012, 0.05, 0.35, 0.16) * 0.85
    fr.mezclar(remate(whoosh, 0.02), 0.0, 1.0, 0.0, "el pendorcho")
    # EL ARRANQUE SECO (el pisotón)
    ng = nm(0.030)
    golpe_ = normalizar(F.pasa_bajos(F.ruido_rosa(ng, rng), 700.0, 2)) * F.golpe(ng, 0.012, 0.002) * 0.65
    fr.mezclar(golpe_, 0.0, 1.0, 0.0)
    # LA ESTELA METÁLICA (barre hacia arriba al pasar)
    ne = nm(0.16)
    estela = F.filtro_variable(F.ruido_rosa(ne, rng), "band",
                               expo(2400.0, 6000.0, tl(ne) / 0.16), octavas=0.7)
    estela = normalizar(estela) * np.exp(-tl(ne) / 0.07) * 0.45
    fr.mezclar(remate(estela, 0.012), 0.03, 1.0, -0.15)
    # LA MASA (el sub que empuja)
    nsub = nm(0.14)
    masa = F.seno(48.0, tl(nsub)) * F.golpe(nsub, 0.05, 0.003) * 0.55
    fr.mezclar(remate(masa, 0.015), 0.0, 1.0, 0.0)
    espec = dict(BASE, duracion=0.34, actos=[(0.0, "el arranque seco"), (0.03, "la estela metálica")],
                 descripcion="La embestida v6.212 — el pendorcho: arranque seco de presión, whoosh 1600→320 Hz, estela metálica que barre 2400→6000 Hz y la masa de 48 Hz")
    return fr, espec, dict(sala_mezcla=0.22, sala_cola=cola, t60=0.4, oscuridad=4500.0), dict(techo_db=TECHO, fundido_out=0.03)


def rafaga():
    """LA RÁFAGA (0,30 s): v6.212 — LOS TRES LATIGAZOS DE TINTA: los tres
    golpes de la v6.210 se vuelven latigazos (cada uno con SU chasquido de
    presión ADELANTE — 4 ms de rosa pasa-altos — y su cola de tinta que
    cae), y el TERCERO arrastra (0,05 s más largo — el recuerdo no suelta)."""
    cuerpo, cola = 0.22, 0.08
    fr = F.Forja(cuerpo, semilla=62124)
    rng = fr.rng
    golpes = [(0.00, 0.06), (0.09, 0.06), (0.18, 0.11)]
    for (t0, dur) in golpes:
        ng = nm(dur)
        tg = tl(ng)
        # EL CHASQUIDO (4 ms de agudos — la punta del látigo)
        nc = nm(0.005)
        chasq = arranque(normalizar(F.pasa_altos(F.ruido_rosa(nc, rng), 2600.0, 2)) * 0.70, 0.003)
        fr.mezclar(chasq, t0, 1.0, 0.0)
        # LA COLA DE TINTA (cae y se apaga)
        cola_ = F.filtro_variable(F.ruido_rosa(ng, rng), "band",
                                  expo(1400.0, 260.0, tg / dur), octavas=0.8)
        cola_ = normalizar(cola_) * np.exp(-tg / (dur * 0.42)) * 0.75
        fr.mezclar(remate(cola_, 0.012), t0, 1.0, 0.0)
        # LA MASA DEL GOLPE
        nsub = nm(0.05)
        fr.mezclar(F.seno(55.0, tl(nsub)) * F.golpe(nsub, 0.02, 0.002) * 0.45, t0, 1.0, 0.0)
    espec = dict(BASE, duracion=0.30, actos=[(0.0, "los tres latigazos")],
                 descripcion="La ráfaga v6.212 — tres latigazos de tinta con chasquido de presión (4 ms), cola 1400→260 Hz y masa 55 Hz; el tercero arrastra")
    return fr, espec, dict(sala_mezcla=0.18, sala_cola=cola, t60=0.35, oscuridad=4200.0), dict(techo_db=TECHO, fundido_out=0.05)


def lanza():
    """LA LANZA (0,55 s): v6.212 — EL VIDRIO QUE GIRA: en vez del barrido
    liso 500→1800 Hz, UN TONO QUE GIRA (vibrato de 6 Hz cada vez más ancho
    — el filo girando en el aire) sobre la caída de la lanza, y EL CHOQUE
    DE CRISTAL al final (dos granos en octava cayendo — la lanza clavándose)."""
    cuerpo, cola = 0.45, 0.10
    fr = F.Forja(cuerpo, semilla=62125)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL VIDRIO QUE GIRA (vibrato creciente)
    v = clip01(t / 0.45)
    f_central = expo(500.0, 1800.0, v)
    ancho_vib = 0.02 + 0.09 * v          # el vibrato se abre con el giro
    f_giro = f_central * (1.0 + ancho_vib * np.sin(2 * np.pi * 6.0 * t))
    vidrio = F.fm(f_giro, f_giro * 3.0, 1.5 + v, t) * liso(v * 1.3) * 0.55
    fr.mezclar(arranque(remate(F.pasa_bajos(vidrio, 7500.0, 2), 0.015), 0.008), 0.0, 1.0, 0.0, "el vidrio que gira")
    # LA CAÍDA DE LA LANZA (rosa que desciende debajo)
    caida = F.filtro_variable(F.ruido_rosa(n, rng), "band",
                              expo(900.0, 180.0, v), octavas=1.0)
    caida = normalizar(caida) * liso(v * 1.2) * 0.45
    fr.mezclar(remate(caida, 0.015), 0.0, 1.0, 0.0)
    # EL CHOQUE DE CRISTAL (t = 0,36 — la lanza clavándose)
    nch = nm(0.16)
    tch = tl(nch)
    choque = (F.fm(expo(1800.0, 900.0, tch / 0.16), 3600.0, 2.4, tch)
              + 0.6 * F.fm(expo(900.0, 450.0, tch / 0.16), 1800.0, 2.0, tch))
    choque = choque * F.golpe(nch, 0.04, 0.002) * 0.50
    fr.mezclar(F.pasa_bajos(choque, 8000.0, 2), 0.36, 1.0, 0.0, "el choque")
    # LA MASA DEL CLAVADO
    nsub = nm(0.10)
    fr.mezclar(F.seno(41.0, tl(nsub)) * F.golpe(nsub, 0.04, 0.002) * 0.55, 0.36, 1.0, 0.0)
    espec = dict(BASE, duracion=0.55, actos=[(0.0, "el vidrio que gira", "hinchazon"), (0.36, "el choque de cristal")],
                 descripcion="La lanza v6.212 — vidrio que GIRA (vibrato 6 Hz creciente sobre 500→1800 Hz), caída 900→180 Hz y el choque de cristal en octava descendente en t = 0,36")
    espec["hinchazon_s"] = 0.32
    return fr, espec, dict(sala_mezcla=0.24, sala_cola=cola, t60=0.5, oscuridad=5000.0), dict(techo_db=TECHO, fundido_out=0.055)


def explosion():
    """LA EXPLOSIÓN (1,10 s): v6.212 — EL ESTALLIDO QUE RESPIRA: el boom de
    la v6.210 gana LA SEGUNDA JADEADA (a t = 0,45 la explosión VUELVE a
    hincharse — el recuerdo no muere de una vez) y EL DIENTE DE SIERRA
    (tres chasquidos descendentes en la cola — las esquirlas cayendo)."""
    cuerpo, cola = 0.90, 0.20
    fr = F.Forja(cuerpo, semilla=62126)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL BOOM PRIMERO (masa + cuerpo)
    masa = F.seno(34.0 * np.where(t < 0.10, expo(58.0, 34.0, t / 0.10), 1.0), t)
    masa = masa * np.exp(-t / 0.30) * 0.90
    fr.mezclar(arranque(remate(masa, 0.02), 0.006), 0.0, 1.0, 0.0, "el boom")
    cuerpo_ = F.filtro_variable(F.ruido_rosa(n, rng), "band",
                                expo(1100.0, 150.0, clip01(t / 0.55)), octavas=1.2)
    cuerpo_ = normalizar(cuerpo_) * np.exp(-t / 0.28) * 0.80
    fr.mezclar(remate(cuerpo_, 0.02), 0.0, 1.0, 0.0)
    # LA SEGUNDA JADEADA (t = 0,45 — vuelve a hincharse)
    nj = nm(0.32)
    tj = tl(nj)
    jadeada = F.filtro_variable(F.ruido_rosa(nj, rng), "band",
                                expo(700.0, 110.0, tj / 0.32), octavas=1.0)
    jadeada = normalizar(jadeada) * F.adsr(nj, 0.02, 0.08, 0.40, 0.30) * 0.60
    masa2 = F.seno(30.0, tj) * F.adsr(nj, 0.02, 0.06, 0.35, 0.35) * 0.50
    fr.mezclar(remate(jadeada, 0.02), 0.45, 1.0, 0.0, "la segunda jadeada")
    fr.mezclar(remate(masa2, 0.02), 0.45, 1.0, 0.0)
    # LOS TRES DIENTES (las esquirlas cayendo: chasquidos descendentes)
    for i, (t0, f0) in enumerate([(0.62, 2600.0), (0.74, 1900.0), (0.88, 1300.0)]):
        nc = nm(0.045)
        diente = normalizar(F.pasa_banda(F.ruido_rosa(nc, rng), f0, f0 * 2.2, 2))
        diente = diente * F.golpe(nc, 0.012, 0.002) * (0.42 - 0.10 * i)
        fr.mezclar(diente, t0, 1.0, (i - 1) * 0.2)
    espec = dict(BASE, duracion=1.10, actos=[(0.0, "el boom"), (0.45, "la segunda jadeada"), (0.62, "los dientes")],
                 descripcion="La explosión v6.212 — el estallido que RESPIRA: boom 58→34 Hz, LA SEGUNDA JADEADA en t = 0,45 y tres dientes de sierra (esquirlas) descendentes")
    return fr, espec, dict(sala_mezcla=0.34, sala_cola=cola, t60=1.0, oscuridad=5500.0), dict(techo_db=TECHO, fundido_out=0.06)


def fase():
    """EL CAMBIO DE FASE (2,40 s): v6.212 — LA PÁGINA QUE SE ARRANCA: el
    golpe de la v6.210 gana EL PAPEL (rosa pasa-banda 3-8 kHz que RASGA
    dos veces — la página despegándose) ANTES del golpe, y DESPUÉS EL
    TRINO ESTELAR INVERTIDO (los granos suben en vez de caer — la fase
    nueva naciendo) y la campana rota final."""
    cuerpo, cola = 2.00, 0.40
    t_golpe = 1.60
    fr = F.Forja(cuerpo, semilla=62127)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA TENSIÓN (coro grave que aprieta)
    coro = F.coro(coro_de_senos(n, [73.42, 110.0, 146.83, 220.0], t, desafin=0.5),
                  retardo_ms=13.0, profundidad=0.5, velocidad=0.4, mezcla=0.45)
    tension = coro * (t / t_golpe) ** 1.9 * 0.45
    fr.mezclar(remate(tension, 0.02), 0.0, 1.0, 0.0)
    # EL PAPEL QUE SE ARRANCA (dos rasgados antes del golpe)
    for t0 in (1.28, 1.44):
        npp = nm(0.10)
        papel = normalizar(F.pasa_banda(F.ruido_rosa(npp, rng), 3000.0, 8500.0, 2))
        papel = papel * F.golpe(npp, 0.03, 0.002) * 0.50
        fr.mezclar(remate(papel, 0.008), t0, 1.0, 0.0, "el papel")
    # EL GOLPE (t = 1,60)
    ng = nm(0.55)
    tg = tl(ng)
    golpe_ = (F.sierra(38.0, tg) + 0.6 * F.seno(19.0, tg))
    golpe_ = F.pasa_bajos(golpe_, 900.0, 4) * F.adsr(ng, 0.008, 0.10, 0.45, 0.35) * 0.95
    fr.mezclar(golpe_, t_golpe, 1.0, 0.0, "EL GOLPE")
    brillo = normalizar(F.pasa_banda(F.ruido_rosa(nm(0.20), rng), 1800.0, 7000.0, 2))
    brillo = brillo * F.golpe(nm(0.20), 0.05, 0.002) * 0.60
    fr.mezclar(remate(brillo, 0.01), t_golpe, 1.0, 0.1)
    # EL TRINO INVERTIDO (sube: la fase nueva naciendo) + LA CAMPANA ROTA
    trino = trino_estelar(rng, 0.50, base=660.0, caida_extra=-0.22)
    fr.mezclar(F.pasa_bajos(trino, 7000.0, 2) * 0.40, t_golpe + 0.18, 1.0, 0.0)
    nc = nm(0.55)
    campana = F.campana(220.0, tl(nc), inarmonico=1.52, decaimiento=0.7)
    fr.mezclar(remate(campana * F.golpe(nc, 0.05, 0.002) * 0.40, 0.02), t_golpe + 0.10, 1.0, 0.0)
    espec = dict(BASE, duracion=2.40, actos=[(1.28, "el papel"), (1.60, "EL GOLPE"), (1.78, "el trino invertido")],
                 descripcion="El cambio de fase v6.212 — la página que se arranca: dos rasgados, EL GOLPE en 1,60 (sierra 38 + 19 Hz) y el trino estelar INVERTIDO (la fase nueva naciendo)")
    return fr, espec, dict(sala_mezcla=0.34, sala_cola=cola, t60=1.2, oscuridad=5800.0), dict(techo_db=TECHO, fundido_out=0.06)


def telegrafo():
    """EL TIC (0,22 s): v6.212 — EL TIC DE RELOJERÍA: los dos avisos de la
    v6.210 se vuelven piezas de reloj: EL TIC (madera y metal: golpe seco
    1,2 kHz con su resonancia 2,7 kHz) y EL TAC (medio tono más grave — la
    maquinaria que cuesta)."""
    cuerpo, cola = 0.14, 0.08
    fr = F.Forja(cuerpo, semilla=62128)
    rng = fr.rng
    # EL TIC (madera + metal)
    n1 = nm(0.07)
    t1 = tl(n1)
    tic = arranque(F.fm(980.0, 1960.0, 3.0, t1) * 0.5
           + normalizar(F.pasa_banda(F.ruido_rosa(n1, rng), 850.0, 1250.0, 2)) * 0.5, 0.004)
    tic = tic * F.golpe(n1, 0.010, 0.0015) * 0.75
    fr.mezclar(remate(tic, 0.006), 0.0, 1.0, 0.0, "el tic")
    n2 = nm(0.04)
    res = F.fm(2100.0, 4200.0, 2.0, tl(n2)) * F.golpe(n2, 0.008, 0.001) * 0.28
    fr.mezclar(remate(res, 0.005), 0.004, 1.0, 0.1)
    # EL TAC (medio tono grave)
    n3 = nm(0.07)
    t3 = tl(n3)
    tac = (F.fm(740.0, 1480.0, 3.0, t3) * 0.5
           + normalizar(F.pasa_banda(F.ruido_rosa(n3, rng), 640.0, 940.0, 2)) * 0.5)
    tac = tac * F.golpe(n3, 0.010, 0.0015) * 0.70
    fr.mezclar(remate(tac, 0.006), 0.11, 1.0, 0.0, "el tac")
    n4 = nm(0.04)
    res2 = F.fm(1600.0, 3200.0, 2.0, tl(n4)) * F.golpe(n4, 0.008, 0.001) * 0.26
    fr.mezclar(remate(res2, 0.005), 0.114, 1.0, -0.1)
    espec = dict(BASE, duracion=0.22, actos=[(0.0, "el tic"), (0.11, "el tac")],
                 descripcion="El telégrafo v6.212 — el tic de relojería: TIC (madera+metal 1,15 kHz con resonancia 2,7 kHz) y TAC (medio tono grave 862 Hz)")
    return fr, espec, dict(sala_mezcla=0.16, sala_cola=cola, t60=0.35, oscuridad=4000.0), dict(techo_db=TECHO, fundido_out=0.05)


def muerte():
    """LA MUERTE (3,20 s): v6.212 — EL ÚLTIMO RECUERDO: la disolución de la
    v6.210 gana EL INVENTARIO (las campanillas del jefe pasando lista —
    cinco granos descendentes, uno por fase vivida) sobre la caída final,
    y EL SUSPIRO (rosa grave que EXHALA dos veces — el dios soltando el
    cuerpo). Termina en silencio de verdad (la sala muere con él)."""
    cuerpo, cola = 2.70, 0.50
    fr = F.Forja(cuerpo, semilla=62129)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA CAÍDA (el cuerpo del dios bajando)
    v = clip01(t / 2.7)
    caida = F.filtro_variable(F.ruido_rosa(n, rng), "band",
                              expo(1200.0, 90.0, v ** 0.7), octavas=1.1)
    caida = normalizar(caida) * liso(v * 1.2) * 0.55
    fr.mezclar(arranque(remate(caida, 0.05), 0.010), 0.0, 1.0, 0.0, "la caída")
    masa = F.seno(expo(44.0, 24.0, v), t) * liso(v * 1.3) * 0.50
    fr.mezclar(remate(masa, 0.05), 0.0, 1.0, 0.0)
    # EL INVENTARIO (cinco campanillas pasando lista — una por fase)
    for i in range(5):
        f0 = 1320.0 * (0.84 ** i)          # cada una más grave
        nb = nm(0.30)
        campanilla = F.campana(f0, tl(nb), inarmonico=1.42, decaimiento=0.6)
        campanilla = campanilla * F.golpe(nb, 0.03, 0.002) * (0.42 - 0.05 * i)
        fr.mezclar(remate(campanilla, 0.01), 0.55 + i * 0.28, 1.0, (i % 2) * 0.2 - 0.1, "el inventario" if i == 0 else None)
    # EL SUSPIRO (dos exhalaciones)
    for t0 in (1.90, 2.30):
        ns = nm(0.40)
        suspiro = normalizar(F.pasa_bajos(F.ruido_rosa(ns, rng), 480.0, 2))
        suspiro = suspiro * F.adsr(ns, 0.06, 0.10, 0.35, 0.40) * 0.45
        fr.mezclar(remate(suspiro, 0.02), t0, 1.0, 0.0, "el suspiro" if t0 == 1.90 else None)
    # LA ÚLTIMA NOTA (el 29 Hz final — el corazón apagándose)
    nfin = nm(0.60)
    fin = F.seno(29.0, tl(nfin)) * F.adsr(nfin, 0.05, 0.10, 0.30, 0.55) * 0.40
    fr.mezclar(remate(fin, 0.04), 2.10, 1.0, 0.0)
    espec = dict(BASE, duracion=3.20, actos=[(0.0, "la caída", "hinchazon"), (0.55, "el inventario"), (2.10, "la última nota")],
                 descripcion="La muerte v6.212 — el último recuerdo: caída 1200→90 Hz con masa 44→24 Hz, EL INVENTARIO (cinco campanillas pasando lista), dos suspiros y la última nota de 29 Hz")
    espec["hinchazon_s"] = 1.30
    return fr, espec, dict(sala_mezcla=0.38, sala_cola=cola, t60=1.4, oscuridad=6500.0), dict(techo_db=TECHO, fundido_out=0.10)


def rayo():
    """EL RAYO CONCENTRADO (1,30 s): v6.212 — LA SENTENCIA: el láser
    2400→600 Hz de la v6.210 se vuelve un ENJUICIAMIENTO: la carga con
    TRES ACUMULACIONES (el tono sube en tres escalones — la condena se
    firma por partes), EL DISPARO (láser quecae con su DOBLE hoja: la
    fundamental y su quinta desafilada) y LA SENTENCIA CUMPLIDA (golpe
    seco + campana grave al final — el veredicto)."""
    cuerpo, cola = 1.10, 0.20
    fr = F.Forja(cuerpo, semilla=62130)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA CARGA EN TRES ESCALONES (0-0,45 s)
    for i, (t0, t1, f0, f1) in enumerate([(0.0, 0.15, 300.0, 520.0),
                                          (0.15, 0.30, 520.0, 860.0),
                                          (0.30, 0.45, 860.0, 1500.0)]):
        ne = nm(t1 - t0)
        te = tl(ne)
        escalon = F.filtro_variable(F.ruido_rosa(ne, rng), "band",
                                    expo(f0, f1, te / (t1 - t0)), octavas=0.9)
        escalon = normalizar(escalon) * liso(te / (t1 - t0) * 1.5) * (0.35 + 0.12 * i)
        fr.mezclar(arranque(remate(escalon, 0.012), 0.006) if t0 == 0.0 else remate(escalon, 0.012), t0, 1.0, 0.0, "los escalones" if i == 0 else None)
    # EL DISPARO (0,45 s — láser de doble hoja)
    nd = nm(0.55)
    td = tl(nd)
    f_laser = expo(2400.0, 600.0, td / 0.55)
    hoja1 = F.fm(f_laser, f_laser * 2.0, 2.0, td)
    hoja2 = F.fm(f_laser * 1.5, f_laser * 3.01, 1.7, td)     # la quinta desafilada
    laser = (hoja1 * 0.65 + hoja2 * 0.35) * F.adsr(nd, 0.006, 0.08, 0.50, 0.30) * 0.75
    fr.mezclar(F.pasa_bajos(laser, 6800.0, 2), 0.45, 1.0, 0.0, "el disparo")
    # el aire quemado alrededor
    naire = nm(0.50)
    aire = normalizar(F.pasa_banda(F.ruido_rosa(naire, rng), 1800.0, 5200.0, 2))
    aire = aire * np.exp(-tl(naire) / 0.20) * 0.40
    fr.mezclar(remate(aire, 0.01), 0.45, 1.0, 0.0)
    # LA SENTENCIA CUMPLIDA (t = 0,95 — el veredicto)
    nver = nm(0.30)
    veredicto = (F.seno(52.0, tl(nver)) * F.golpe(nver, 0.03, 0.002) * 0.60
                 + F.campana(104.0, tl(nver), inarmonico=1.4, decaimiento=0.5) * 0.35)
    fr.mezclar(remate(veredicto, 0.02), 0.95, 1.0, 0.0, "el veredicto")
    espec = dict(BASE, duracion=1.30, actos=[(0.0, "los escalones", "hinchazon"), (0.45, "el disparo"), (0.95, "el veredicto")],
                 descripcion="El rayo concentrado v6.212 — LA SENTENCIA: carga en TRES escalones 300→1500 Hz, disparo de doble hoja (fundamental + quinta desafilada 2400→600 Hz) y el veredicto (golpe 52 Hz + campana 104)")
    espec["hinchazon_s"] = 0.40
    return fr, espec, dict(sala_mezcla=0.28, sala_cola=cola, t60=0.6, oscuridad=5000.0), dict(techo_db=TECHO, fundido_out=0.05)


def orbe():
    """EL ORBE (0,50 s): v6.212 — EL CORAZÓN QUE LATE: el «pum + ping» de
    la v6.210 gana EL LATIDO (dos golpes de masa con el intervalo de un
    corazón — tum-TUM) y el ping se vuelve DOBLE (el eco del propio
    latido en el cristal)."""
    cuerpo, cola = 0.40, 0.10
    fr = F.Forja(cuerpo, semilla=62131)
    rng = fr.rng
    # EL LATIDO (tum-TUM)
    for t0, amp in ((0.0, 0.60), (0.13, 0.85)):
        nsub = nm(0.12)
        tum = F.seno(expo(64.0, 40.0, tl(nsub) / 0.12), tl(nsub))
        tum = tum * F.golpe(nsub, 0.030, 0.003) * amp
        fr.mezclar(remate(tum, 0.01), t0, 1.0, 0.0, "el latido" if t0 == 0.0 else None)
    # EL PING DOBLE (el eco en el cristal)
    for t0, f0, amp in ((0.02, 1560.0, 0.45), (0.10, 1240.0, 0.32)):
        np_ = nm(0.18)
        ping = F.fm(f0, f0 * 2.0, 2.2, tl(np_)) * F.golpe(np_, 0.03, 0.002) * amp
        fr.mezclar(F.pasa_bajos(ping, 7000.0, 2), t0, 1.0, 0.0, "el ping doble" if t0 == 0.02 else None)
    # LA BURBUJA (rosa corto que sube — el orbe condensándose)
    nb = nm(0.22)
    burbuja = F.filtro_variable(F.ruido_rosa(nb, rng), "band",
                                expo(500.0, 1900.0, tl(nb) / 0.22), octavas=0.8)
    burbuja = normalizar(burbuja) * F.adsr(nb, 0.02, 0.06, 0.30, 0.25) * 0.35
    fr.mezclar(remate(burbuja, 0.01), 0.0, 1.0, 0.0)
    espec = dict(BASE, duracion=0.50, actos=[(0.0, "el latido"), (0.13, "el TUM")],
                 descripcion="El orbe v6.212 — el corazón que late: tum-TUM (masa 64→40 Hz con intervalo cardíaco) y el ping doble en el cristal (1560/1240 Hz)")
    return fr, espec, dict(sala_mezcla=0.20, sala_cola=cola, t60=0.45, oscuridad=4200.0), dict(techo_db=TECHO, fundido_out=0.03)


def fusion():
    """LA FUSIÓN (2,60 s): v6.212 — LOS DOS SE VUELVEN UNO: el golpe de la
    v6.210 gana EL ENCAJE (dos coros DESAFINADOS que se van AFINANDO hasta
    fundirse — literal: dos senos 98 y 103 Hz convergen a 100) y EL
    ESTALLIDO BLANCO (el momento de la fusión: trino estelar + masa + rosa
    completo a la vez — lo más grande del lote)."""
    cuerpo, cola = 2.20, 0.40
    t_golpe = 1.80
    fr = F.Forja(cuerpo, semilla=62132)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL ENCAJE (dos voces que convergen)
    v = clip01(t / t_golpe)
    f_a = 98.0 + 2.0 * v          # 98 → 100
    f_b = 103.0 - 3.0 * v         # 103 → 100
    voz_a = F.seno(f_a, t) * (0.30 + 0.25 * v)
    voz_b = F.seno(f_b, t) * (0.30 + 0.25 * v)
    batido = (voz_a + voz_b) * liso(v * 1.1)
    batido = F.pasa_bajos(batido, 800.0, 2)
    fr.mezclar(arranque(remate(batido, 0.03), 0.012), 0.0, 1.0, 0.0, "el encaje")
    # el coro alrededor (la tela de la fusión)
    coro = F.coro(coro_de_senos(n, [110.0, 164.81, 220.0], t, desafin=0.4),
                  retardo_ms=15.0, profundidad=0.5, velocidad=0.35, mezcla=0.4)
    fr.mezclar(remate(coro * liso(v) * 0.35, 0.03), 0.0, 1.0, 0.0)
    # EL ESTALLIDO BLANCO (t = 1,80 — todo a la vez)
    ng = nm(0.60)
    tg = tl(ng)
    masa = F.seno(26.0, tg) * F.golpe(ng, 0.35, 0.004) * 0.90
    fr.mezclar(masa, t_golpe, 1.0, 0.0, "EL ESTALLIDO BLANCO")
    blanco = normalizar(F.pasa_bajos(F.ruido_rosa(ng, rng), 9000.0, 2))
    blanco = blanco * F.golpe(ng, 0.10, 0.003) * 0.70
    fr.mezclar(remate(blanco, 0.02), t_golpe, 1.0, 0.0)
    trino = trino_estelar(rng, 0.50, base=880.0, caida_extra=0.10)
    fr.mezclar(F.pasa_bajos(trino, 7500.0, 2) * 0.45, t_golpe + 0.05, 1.0, 0.0)
    # LA CONSAGRACIÓN (la campana del uno nuevo)
    nc = nm(0.70)
    campana = F.campana(140.0, tl(nc), inarmonico=1.45, decaimiento=0.8)
    fr.mezclar(remate(campana * F.golpe(nc, 0.04, 0.002) * 0.45, 0.02), t_golpe + 0.12, 1.0, 0.0)
    espec = dict(BASE, duracion=2.60, actos=[(0.0, "el encaje", "hinchazon"), (1.80, "EL ESTALLIDO BLANCO")],
                 descripcion="La fusión v6.212 — los dos se vuelven uno: EL ENCAJE (dos senos 98/103 Hz convergiendo a 100 — literal) y EL ESTALLIDO BLANCO en 1,80 (masa 26 Hz + rosa + trino estelar)")
    espec["hinchazon_s"] = 1.50
    return fr, espec, dict(sala_mezcla=0.36, sala_cola=cola, t60=1.3, oscuridad=6000.0), dict(techo_db=TECHO, fundido_out=0.08)


def onda():
    """EL ANILLO DE CHOQUE (0,90 s): v6.212 — EL «UUOMP» DE DOS PULMONES:
    el doppler de la v6.210 se canta DOS veces (el anillo IDA y el anillo
    VUELTA — el aire rebotando) con el segundo más grave y flojo, y el
    golpecito de presión se vuelve METÁLICO (banda 2 kHz)."""
    cuerpo, cola = 0.78, 0.12
    fr = F.Forja(cuerpo, semilla=62133)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL PRIMER UUOMP (ida — el de siempre, más presente)
    no = nm(0.50)
    to = tl(no)
    f1 = np.where(to < 0.08, expo(230.0, 112.0, to / 0.08), expo(112.0, 52.0, (to - 0.08) / 0.42))
    uuomp1 = (F.seno(f1, to) + 0.5 * F.seno(f1 * 0.5, to)) * F.adsr(no, 0.014, 0.12, 0.40, 0.25) * 0.80
    fr.mezclar(remate(uuomp1, 0.02), 0.0, 1.0, 0.0, "el primer uuomp")
    # EL SEGUNDO UUOMP (vuelta — más grave y flojo)
    n2 = nm(0.40)
    t2 = tl(n2)
    f2 = np.where(t2 < 0.07, expo(170.0, 88.0, t2 / 0.07), expo(88.0, 42.0, (t2 - 0.07) / 0.33))
    uuomp2 = (F.seno(f2, t2) + 0.4 * F.seno(f2 * 0.5, t2)) * F.adsr(n2, 0.016, 0.10, 0.32, 0.28) * 0.50
    fr.mezclar(remate(uuomp2, 0.02), 0.30, 1.0, 0.0, "el segundo uuomp")
    # EL ANILLO DE AIRE (barra que se aleja)
    na = nm(0.76)
    anillo = F.filtro_variable(F.ruido_rosa(na, rng), "band",
                               expo(1900.0, 240.0, tl(na) / 0.76), octavas=0.9)
    fr.mezclar(normalizar(anillo) * F.adsr(na, 0.02, 0.16, 0.30, 0.22) * 0.55, 0.0, 1.0, 0.0)
    # EL GOLPECITO METÁLICO (banda 2 kHz)
    npr = nm(0.10)
    presion = normalizar(F.pasa_banda(F.ruido_rosa(npr, rng), 1800.0, 2600.0, 2))
    presion = presion * F.golpe(npr, 0.040, 0.003) * 0.45
    fr.mezclar(presion, 0.0, 1.0, 0.0)
    espec = dict(BASE, duracion=0.90, actos=[(0.0, "el primer uuomp"), (0.30, "el segundo uuomp")],
                 descripcion="El anillo de choque v6.212 — el uuomp de DOS pulmones: ida 230→112→52 Hz y vuelta (más grave y flojo) 170→88→42 Hz + golpecito metálico 2 kHz")
    return fr, espec, dict(sala_mezcla=0.28, sala_cola=cola, t60=0.5, oscuridad=4000.0), dict(techo_db=TECHO, fundido_out=0.03)


# ══════════════════════════ LA GENERACIÓN ══════════════════════════
SONIDOS_NUEVOS = [
    ("Recuerdo_Nace.ogg", nace, None, "t = 2,05 · EL RUGIDO DOBLE"),
    ("Recuerdo_Carga.ogg", carga, None, "t = 0,38 · el destello doble"),
    ("Recuerdo_Embole.ogg", embole, None, "t = 0 · el arranque seco"),
    ("Recuerdo_Rafaga.ogg", rafaga, None, "t = 0 · 0,09 · 0,18"),
    ("Recuerdo_Lanza.ogg", lanza, None, "t = 0,36 · el choque de cristal"),
    ("Recuerdo_Explosion.ogg", explosion, None, "t = 0 · el boom · 0,45 la jadeada"),
    ("Recuerdo_Fase.ogg", fase, None, "EL GOLPE en t = 1,60"),
    ("Recuerdo_Telegrafo.ogg", telegrafo, None, "t = 0 · 0,11"),
    ("Recuerdo_Muerte.ogg", muerte, None, "el inventario y la última nota"),
    ("Recuerdo_Rayo.ogg", rayo, None, "t = 0,45 · el disparo de doble hoja"),
    ("Recuerdo_Orbe.ogg", orbe, None, "tum-TUM en t = 0 · 0,13"),
    ("Recuerdo_Fusion.ogg", fusion, None, "EL ESTALLIDO BLANCO en t = 1,80"),
    ("Recuerdo_Onda.ogg", onda, None, "los dos uuomp"),
]


def revisar_hoja(png):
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
        t_env = pico_envolvente(x)
        propios = []
        if abs(duracion - espec["duracion"]) > 0.05 + 1e-9:
            propios.append("duracion %.3f s se desvía de %.2f s" % (duracion, espec["duracion"]))
        if pico_en is not None and abs(t_env - pico_en) > 0.05 + 1e-9:
            propios.append("pico de envolvente en t=%.3f s (ficha: t≈%.2f s)" % (t_env, pico_en))
        veredicto = "OK" if (qc["ok"] and not propios) else "FALLA"
        if veredicto == "OK":
            ok += 1
        fichas.append(dict(archivo=nombre, nota=nota, veredicto=veredicto,
                           medidas=m, propios=propios,
                           qc_completo={k: v for k, v in qc.items() if k != "medidas"}))
        print("  %-26s %s  %s" % (nombre, veredicto, nota))
    def _default(o):
        import numpy as _np
        if isinstance(o, (_np.bool_,)):
            return bool(o)
        if isinstance(o, (_np.integer,)):
            return int(o)
        if isinstance(o, (_np.floating,)):
            return float(o)
        raise TypeError(repr(o))
    json.dump(fichas, open(JSON_RUTA, "w", encoding="utf-8"), ensure_ascii=False, indent=1, default=_default)
    # LA HOJA de espectrogramas (la de la casa)
    try:
        filas = []
        for nombre, _, _, _ in SONIDOS_NUEVOS:
            ruta = os.path.join(SONIDOS, nombre)
            x = F.decodificar(ruta)
            if x.ndim == 2:
                x = x.mean(axis=1)
            filas.append((nombre.replace("Recuerdo_", "").replace(".ogg", ""), x))
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.font_manager as fm
        for f in ["/usr/share/fonts/truetype/chinese/NotoSansSC-Regular.ttf"]:
            try:
                fm.fontManager.addfont(f)
            except Exception:
                pass
        import matplotlib.pyplot as plt
        plt.rcParams["font.sans-serif"] = ["Noto Sans SC", "DejaVu Sans"]
        plt.rcParams["axes.unicode_minus"] = False
        fig, axes = plt.subplots(7, 2, figsize=(11, 16), constrained_layout=True)
        for ax, (titulo, x) in zip(axes.flat, filas):
            ax.specgram(x, NFFT=1024, Fs=SR, noverlap=768, cmap="magma")
            ax.set_title(titulo, fontsize=8)
            ax.tick_params(labelsize=6)
        for ax in axes.flat[len(filas):]:
            ax.axis("off")
        fig.suptitle("Los sonidos del Recuerdo v6.212 — LA SEGUNDA VOZ", fontsize=11)
        fig.savefig(HOJA, dpi=90)
        plt.close(fig)
    except Exception as e:
        print("hoja: %s (no freno)" % e)
    hoja_ok = revisar_hoja(HOJA) if os.path.exists(HOJA) else {"ok": False}
    print("\n%d/%d OK · hoja %s · JSON %s" % (ok, len(SONIDOS_NUEVOS),
          "OK" if hoja_ok.get("ok") else "REVISAR", JSON_RUTA))
    if ok != len(SONIDOS_NUEVOS) or not hoja_ok.get("ok"):
        sys.exit(1)


if __name__ == "__main__":
    main()
