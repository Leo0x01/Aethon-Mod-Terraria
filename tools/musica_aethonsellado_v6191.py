#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
=============================================================================
 musica_aethonsellado_v6191.py — LA BANDA SONORA NUEVA DE «AETHON SELLADO»
=============================================================================
 LA LETRA (v6.191, N4): «la banda sonora del Sellado debes cambiarla por completo,
 hacerla épica, hacer otra que sea diferente y lo que la hace chillona es eso que
 tiene a medias un acordeón u órgano muy molesto, así que borra esa banda sonora y
 crea una nueva».

 QUÉ ES — una obra NUEVA de 32 compases a 100 BPM (76,8 s; pulso = 0,6 s = 36
 ticks exactos), en re menor, para orquesta sintética del motor v6.191: metales
 (trompas y trompetas), cuerdas, coro, contrabajo, arpa, campana tubular, taiko,
 bombo, caja, timbal, gong, plato, yunque y los efectos del vacío. SIN lengüeta,
 SIN órgano, SIN pilas de sierras ni ondas cuadradas, SIN unísonos sostenidos:
 el registro del motor lo veta y el control de calidad lo mide.

 LA FORMA (cinco movimientos que la coreografía del jefe lee como fases):
   A  El Sello Despierta    c.  1– 4   0,0– 9,6 s    campana, latido, drón, viento
   B  El Tema del Grimorio  c.  5–12   9,6–28,8 s    el tema heroico en los metales
   C  El Vacío Mira         c. 13–20  28,8–48,0 s    oscuro: bajo pedal, coro «u», yunque
   D  El Clímax del Sello   c. 21–28  48,0–67,2 s    el tema a toda orquesta
   E  El Silencio Sellado   c. 29–32  67,2–76,8 s    el impacto final y la campana sola
 La armonía del tema es el LAMENTO (D–C–Bb–A: bajo descendente), no la de la v6.190.

 SALIDAS: AethonMod/Music/AethonSellado.ogg (lo que oye el juego) · el WAV y el
 espectrograma en download/ · tools/musica_aethonsellado_v6191.json (la rejilla,
 las secciones y los golpes, para la coreografía del N5) · los bancos rendereados
 para el control de calidad (fuera del repositorio).
=============================================================================
"""
import os, sys, json, time, hashlib
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
PROYECTO = os.path.dirname(AQUI)
sys.path.insert(0, AQUI)
import motor_musica_v6191 as M
from motor_musica_v6191 import Rejilla, Partitura, Mezcla, midi_a_hz, SR
from forja_sonido_v6189 import _pcm16

BPM, COMPASES = 100.0, 32
BUSES = ["bat", "bajo", "cuer", "meta", "coro", "arpa", "fx"]
GAN = dict(bat=0.85, bajo=0.78, cuer=0.58, meta=0.52, coro=0.46, arpa=0.42, fx=0.62)
ENVIO = dict(bat=0.12, bajo=0.04, cuer=0.30, meta=0.30, coro=0.45, arpa=0.38, fx=0.55)
EQ = {"cuer": dict(agudos=(7000.0, -4.0), graves=(120.0, -2.0)),
      "meta": dict(medios=(2800.0, -2.0, 1.2), agudos=(7000.0, -3.5), graves=(90.0, -3.0)),
      "coro": dict(medios=(320.0, 1.5, 1.0), agudos=(6000.0, -3.5)),
      "bat": dict(graves=(45.0, -2.0), medios=(350.0, -2.0, 1.0), agudos=(7000.0, -6.0)),
      "arpa": dict(agudos=(6000.0, -3.0)),
      "bajo": dict(graves=(50.0, -1.5)),
      "fx": dict(agudos=(8000.0, -3.0))}
OBJETIVO_LUFS = -14.0

# ── la dinámica entre secciones (dB por banco; el clímax es la referencia 0) ──
# El tema va 1 dB por debajo de su primer mezclado: el QC exige clímax ≥ tema + 2 dB y el
# segundo render dio +1,8 dB. El tema conserva todos sus elementos; solo cede el puesto.
DINAMICA = {
    "bat":  dict(despierta=-3.0, tema=-3.0, vacio=-5.0, climax=0.0, silencio=-1.0),
    "bajo": dict(despierta=-1.0, tema=-3.0, vacio=-3.0, climax=0.0, silencio=-4.0),
    "cuer": dict(despierta=-6.0, tema=-3.5, vacio=-4.0, climax=0.0, silencio=-6.0),
    "meta": dict(despierta=-8.0, tema=-3.5, vacio=-8.0, climax=0.0, silencio=-8.0),
    "coro": dict(despierta=-4.0, tema=-3.5, vacio=-3.0, climax=0.0, silencio=-5.0),
    "arpa": dict(despierta=-3.0, tema=-4.0, vacio=-3.0, climax=0.0, silencio=-2.0),
    "fx":   dict(despierta=-2.0, tema=-3.0, vacio=-1.0, climax=0.0, silencio=-1.0),
}
APAGADO_FINAL = dict(bajo=-10.0, cuer=-12.0, coro=-12.0, arpa=-10.0, fx=-8.0)   # los 2 últimos compases se apagan


def puntos_de(bus, r):
    """Los puntos (t_s, dB) del volumen automatizado de un banco: un escalón suave (60 ms)
    en cada frontera de sección y el apagado final en los dos últimos compases."""
    puntos = []
    for i, (nombre, clave, b0, b1, color, animo) in enumerate(SECCIONES):
        t0 = r.s(b0)
        db = DINAMICA[bus][clave]
        if i > 0:
            puntos.append((t0 - 0.03, DINAMICA[bus][SECCIONES[i - 1][1]]))
        else:
            puntos.append((0.0, db))
        puntos.append((t0 + 0.03, db))
    t_fade = r.s(r.compases * r.compas - 2 * r.compas)
    puntos.append((t_fade, DINAMICA[bus]["silencio"]))
    puntos.append((r.dur_s, DINAMICA[bus]["silencio"] + APAGADO_FINAL.get(bus, 0.0)))
    return puntos

# ── la forma ────────────────────────────────────────────────────────────────
SECCIONES = [  # nombre, clave, beat0, beat1, color (RGB), ánimo 0–1 para la coreografía
    ("El Sello Despierta", "despierta", 0, 16, (128, 96, 255), 0.15),
    ("El Tema del Grimorio", "tema", 16, 48, (255, 176, 64), 0.45),
    ("El Vacío Mira", "vacio", 48, 80, (96, 200, 255), 0.65),
    ("El Clímax del Sello", "climax", 80, 112, (255, 80, 80), 1.0),
    ("El Silencio Sellado", "silencio", 112, 128, (205, 205, 225), 0.2),
]

# ── la armonía ──────────────────────────────────────────────────────────────
ACORDES = {  # triadas en la octava 3 (para el coro y las cuerdas, se transportan)
    "Dm": (50, 53, 57), "C": (48, 52, 55), "Bb": (46, 50, 53), "A": (45, 49, 52),
    "Gm": (43, 46, 50), "F": (41, 45, 48), "Eb": (51, 55, 58), "D": (50, 54, 57),
}
RAIZ = dict(Dm=38, C=36, Bb=34, A=33, Gm=31, F=29, Eb=39, D=38)      # octava 2 para el contrabajo
LAMENTO = ["Dm", "C", "Bb", "A"]                                     # el bajo desciende D–C–Bb–A
PROG_TEMA = LAMENTO + LAMENTO                                        # B: 8 compases
PROG_VACIO = ["Dm", "Dm", "Eb", "Eb", "Bb", "Bb", "A", "A"]          # C: la napolitana (Eb) oscurece
PROG_CLIMAX = ["Dm", "Bb", "Gm", "A", "Dm", "Bb", "C", "A"]          # D: sube hasta el silencio

# ── el tema (pulso del compás, duración en pulsos, MIDI) ───────────────────
TEMA = [  # el TEMA DEL GRIMORIO: fanfarria de tres notas que cae en el lamento
    [(0, 1, 69), (1, 1, 74), (2, 2, 77)],
    [(0, 1.5, 76), (1.5, .5, 74), (2, 2, 72)],
    [(0, 1, 74), (1, 1, 77), (2, 2, 82)],
    [(0, 2, 81), (2, 1, 79), (3, 1, 76)],
    [(0, 1, 74), (1, 1, 69), (2, 1, 74), (3, 1, 77)],
    [(0, 3, 76), (3, 1, 72)],
    [(0, 1, 70), (1, 1, 74), (2, 1, 77), (3, 1, 81)],
    [(0, 1, 79), (1, 1, 76), (2, 2, 73)],
]



def construir():
    r = Rejilla(BPM, 4, COMPASES)
    P = Partitura(r, BUSES, semilla=6191)
    for nombre, clave, b0, b1, color, animo in SECCIONES:
        P.seccion(nombre, clave, b0, b1, color, animo)

    # ═══════ A · EL SELLO DESPIERTA (c. 1–4) ═══════
    P.efecto("fx", "dron_sub", 0, 17, 0.85, f=36.7)
    P.efecto("fx", "viento_del_vacio", 0.5, 15.5, 0.55)
    for c in range(4):
        b = 4 * c
        P.golpe("fx", "latido", b + 0.0, 0.55 + 0.1 * c, 0.0)
        P.golpe("fx", "latido", b + 2.0, 0.5 + 0.1 * c, 0.0)
    P.nota("arpa", "campana_tubular", 0, 4, 62, 0.8, 0.0)      # la campana de D3
    P.nota("arpa", "campana_tubular", 8, 4, 69, 0.7, 0.2)       # la campana de A3
    P.nota("arpa", "campana_tubular", 12, 4, 74, 0.75, -0.2)    # la campana de D4
    P.acorde("coro", "coro", 4, 4, [50, 57], 0.45, ancho=0.5, vocal="u")
    P.acorde("coro", "coro", 8, 8, [50, 53, 57], 0.5, ancho=0.6, vocal="u")
    # el redoble de timbales del compás 4: 16 semicorcheas en crescendo hacia el tema
    for i in range(16):
        P.golpe("bat", "timbal", 12 + i * 0.25, 0.25 + 0.5 * i / 15.0, -0.1 + 0.2 * (i % 2), f=73.4)
    P.efecto("fx", "platillo_invertido", 12, 4, 0.7)

    # ═══════ B · EL TEMA DEL GRIMORIO (c. 5–12) ═══════
    P.golpe("bat", "gong", 16, 1.0, 0.0, f=55.0)
    P.efecto("fx", "dron_sub", 16, 33, 0.8, f=36.7)
    for c in range(8):
        b = 16 + 4 * c
        ac = PROG_TEMA[c]
        raiz = RAIZ[ac]
        # el bajo: negra en pulso y contratiempo, con la quinta
        for bt, m in ((0, raiz), (1, raiz + 7), (2, raiz), (3, raiz + 12)):
            P.nota("bajo", "contrabajo", b + bt, 0.95, m, 0.85)
        # el tema en los metales
        for bt, d, m in TEMA[c]:
            P.nota("meta", "metales", b + bt, d * 0.98, m, 0.88, 0.05)
        # el ostinato de cuerdas: corchea-corchea-negra sobre la fundamental
        pad = [n + 12 for n in ACORDES[ac]]
        P.acorde("cuer", "cuerdas", b, 4, pad, 0.62, ancho=0.5, brillo=0.8)
        ost = [0, 12, 7, 12, 0, 12, 7, 7]
        for i, s in enumerate(ost):
            P.nota("cuer", "cuerdas_marcato", b + i * 0.5, 0.45, pad[0] + s, 0.78 + 0.1 * (i % 2 == 0), -0.25)
        # el coro sostiene la triada
        P.acorde("coro", "coro", b, 4, [n + 12 for n in ACORDES[ac]], 0.62, ancho=0.6, vocal="a")
        # el arpa despliega el acorde en corcheas
        arp = [pad[0] + 12, pad[1] + 12, pad[2] + 12, pad[0] + 24, pad[2] + 12, pad[1] + 12, pad[0] + 12, pad[1] + 12]
        for i, m in enumerate(arp):
            P.nota("arpa", "arpa", b + i * 0.5, 0.5, m, 0.55 + 0.12 * (i % 4 == 0), 0.3 * np.sin(i))
        # la percusión: taiko, bombo, caja, timbal
        for bt, v in ((0, 1.0), (1.5, .75), (2, .9), (3, .6), (3.5, .8)):
            P.golpe("bat", "taiko", b + bt, v, -0.12 if bt % 1 == 0 else 0.12)
        for bt in (0, 2):
            P.golpe("bat", "bombo", b + bt, 1.0 if bt == 0 else 0.85)
        for bt in (1, 3):
            P.golpe("bat", "caja", b + bt, 0.6, 0.1)
        P.golpe("bat", "timbal", b, 0.8, 0.0, f=midi_a_hz(raiz + 12))
        if c % 4 == 3:                                       # redoble de caja al final de la frase
            for i in range(8):
                P.golpe("bat", "caja", b + 3 + i * 0.125, 0.5 + 0.4 * i / 7.0, 0.1)
    P.efecto("fx", "riser", 44, 4, 0.6)

    # ═══════ C · EL VACÍO MIRA (c. 13–20) ═══════
    P.golpe("fx", "impacto_sub", 48, 1.0)
    P.efecto("fx", "viento_del_vacio", 48, 31, 0.7)
    P.efecto("fx", "dron_sub", 48, 33, 0.85, f=36.7)
    for c in range(8):
        b = 48 + 4 * c
        ac = PROG_VACIO[c]
        raiz = RAIZ[ac]
        P.nota("bajo", "contrabajo", b, 4, raiz, 0.8)                         # el pedal
        P.acorde("coro", "coro", b, 4, ACORDES[ac], 0.55, ancho=0.7, vocal="u")  # coro grave
        P.acorde("cuer", "cuerdas", b, 4, [n - 12 for n in ACORDES[ac]], 0.5, ancho=0.5, brillo=0.5)
        for i in range(4):
            P.nota("cuer", "cuerdas_marcato", b + i + 0.5, 0.4, ACORDES[ac][i % 3] + 12, 0.6, -0.2)
        P.golpe("fx", "latido", b, 0.6, 0.0)
        P.golpe("fx", "latido", b + 2, 0.5, 0.0)
        if c % 2 == 1:
            P.golpe("bat", "yunque", b + 2.5, 0.7, 0.3, f=523.25)
            P.nota("arpa", "campana_tubular", b, 4, 62 if ac != "A" else 69, 0.6, -0.3)
        if c in (0, 4):
            P.golpe("bat", "gong", b, 0.8, 0.0, f=49.0)
    P.efecto("fx", "riser", 72, 8, 0.75)
    P.efecto("fx", "platillo_invertido", 76, 4, 0.8)
    for i in range(16):
        P.golpe("bat", "timbal", 76 + i * 0.25, 0.3 + 0.6 * i / 15.0, -0.1 + 0.2 * (i % 2), f=73.4)

    # ═══════ D · EL CLÍMAX DEL SELLO (c. 21–28) ═══════
    P.golpe("bat", "plato", 80, 1.0, -0.2)
    P.golpe("bat", "plato", 80, 0.9, 0.2)
    P.golpe("bat", "gong", 80, 1.0, 0.0, f=55.0)
    P.efecto("fx", "dron_sub", 80, 33, 0.9, f=36.7)
    for c in range(8):
        b = 80 + 4 * c
        ac = PROG_CLIMAX[c]
        raiz = RAIZ[ac]
        for i in range(8):                                     # el bajo en corcheas
            m = raiz + (0 if i % 4 in (0, 1, 2) else 7)
            P.nota("bajo", "contrabajo", b + i * 0.5, 0.45, m, 0.9 if i % 2 == 0 else 0.75)
        for bt, d, m in TEMA[c]:                               # el tema en los metales, forte
            P.nota("meta", "metales", b + bt, d * 0.98, m, 0.95, 0.05)
        P.nota("meta", "metales", b, 4, raiz + 12, 0.85, -0.15)   # la trompeta grave sostiene la fundamental
        pad = [n + 12 for n in ACORDES[ac]]
        P.acorde("cuer", "cuerdas", b, 4, pad, 0.85, ancho=0.6, brillo=1.0)
        for i, s in enumerate([0, 12, 7, 12, 0, 12, 7, 12]):
            P.nota("cuer", "cuerdas_marcato", b + i * 0.5, 0.45, pad[0] + s, 0.85, 0.25)
        for bt, d, m in TEMA[c]:                               # el coro canta el tema (una voz por nota)
            P.nota("coro", "coro", b + bt, d * 0.98, m, 0.8, 0.0, vocal="a")
        arp = [pad[0] + 12, pad[2] + 12, pad[1] + 24, pad[2] + 12] * 2
        for i, m in enumerate(arp):
            P.nota("arpa", "arpa", b + i * 0.5, 0.5, m, 0.65 + 0.15 * (i % 4 == 0), 0.35)
        for bt, v in ((0, 1.0), (0.75, .5), (1.0, .6), (1.5, .75), (2, .9), (2.5, .6), (3, .6), (3.5, .8), (3.75, .5)):
            P.golpe("bat", "taiko", b + bt, v, -0.12 if bt % 1 == 0 else 0.12)
        for bt in range(4):
            P.golpe("bat", "bombo", b + bt, 1.0 if bt % 2 == 0 else 0.85)
        for bt in (1, 3):
            P.golpe("bat", "caja", b + bt, 0.7, 0.1)
        P.golpe("bat", "timbal", b, 0.9, 0.0, f=midi_a_hz(raiz + 12))
        P.golpe("bat", "timbal", b + 2, 0.6, 0.0, f=midi_a_hz(raiz + 19))
        if c % 4 == 3:
            P.golpe("bat", "plato", b + 4, 1.0, 0.2)
            for i in range(8):
                P.golpe("bat", "caja", b + 3 + i * 0.125, 0.6 + 0.4 * i / 7.0, 0.1)
    P.efecto("fx", "riser", 108, 4, 0.8)

    # ═══════ E · EL SILENCIO SELLADO (c. 29–32) ═══════
    P.golpe("bat", "gong", 112, 1.0, 0.0, f=43.65)
    P.golpe("fx", "impacto_sub", 112, 1.0)
    P.golpe("fx", "sello", 112, 1.0, 0.0)
    P.efecto("fx", "dron_sub", 112, 16, 0.9, f=36.7)          # termina con la pista: su fundido es el final
    P.nota("arpa", "campana_tubular", 112, 4, 62, 1.0, 0.0)
    P.nota("arpa", "campana_tubular", 120, 4, 62, 0.8, 0.0)
    P.acorde("coro", "coro", 112, 8, [50, 57, 62], 0.6, ancho=0.6, vocal="u")
    P.acorde("coro", "coro", 120, 8, [50, 53, 57, 62], 0.5, ancho=0.6, vocal="u")
    P.acorde("cuer", "cuerdas", 112, 8, [38 + 12, 45 + 12, 50 + 12], 0.5, ancho=0.6, brillo=0.5)
    P.nota("bajo", "contrabajo", 112, 16, 38, 0.7)
    P.golpe("fx", "latido", 114, 0.5, 0.0)
    P.golpe("fx", "latido", 118, 0.4, 0.0)
    P.golpe("fx", "latido", 122, 0.3, 0.0)
    P.efecto("fx", "viento_del_vacio", 116, 12, 0.5)
    return r, P


def main():
    t0 = time.time()
    r, P = construir()
    print(f"Partitura: {len(P.ev)} notas · {len(P.golpes)} golpes · {len(P.secciones)} secciones · "
          f"{r.dur_s:.1f} s · pulso {r.beat_s} s = {r.beat_ticks} ticks", flush=True)
    P.humanizar(tempo_ms=7.0, vel_pct=0.06, pan=0.04)
    unisonos = P.revisar(detener=False)
    if unisonos:
        print(f"✘ {len(unisonos)} unísonos sostenidos: {[(u[0]['bus'], u[0]['midi'], u[0]['beat'], u[1]['beat']) for u in unisonos[:6]]}")
        return 1
    reg = M.revisar_registro(detalle=False)
    print(f"Registro: {'✔' if reg['ok'] else '✘'} · unísonos sostenidos 0", flush=True)
    B = P.render()
    print(f"Render de los bancos: {time.time() - t0:.1f} s", flush=True)
    mez = Mezcla(BUSES, GAN, ENVIO, t60=3.2, cola=3.6, predelay=0.022, semilla=6191, eq=EQ, humedo=0.32, duck_db=1.5,
                 automatizacion_={k: puntos_de(k, r) for k in BUSES})
    y, info = mez.master(B, objetivo_lufs=OBJETIVO_LUFS)
    # la pista dura exactamente la rejilla: la cola de la sala se corta con un fundido de 60 ms
    n = int(round(r.dur_s * SR))
    y = y[:n].copy()
    fi, fo = int(0.005 * SR), int(0.06 * SR)
    y[:fi] *= (0.5 - 0.5 * np.cos(np.pi * np.arange(fi) / fi))[:, None]
    y[n - fo:] *= (0.5 + 0.5 * np.cos(np.pi * np.arange(fo) / fo))[:, None]
    import soundfile as sf
    os.makedirs(os.path.join(PROYECTO, "..", "build_tmp"), exist_ok=True)
    wav = os.path.join(PROYECTO, "..", "build_tmp", "AethonSellado_v6191.wav")
    sf.write(wav, _pcm16(y), SR, subtype="PCM_16")
    ogg = os.path.join(PROYECTO, "AethonMod", "Music", "AethonSellado.ogg")
    import subprocess
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-qscale:a", "5", ogg], check=True)
    son = M.sonoridad(ogg)
    with open(ogg, "rb") as f:
        md5 = hashlib.md5(f.read()).hexdigest()
    np.savez_compressed(os.path.join(PROYECTO, "..", "build_tmp", "v6191_bancos.npz"),
                        **{k: v for k, v in B.items() if np.abs(v).max() > 1e-7})
    informe = dict(pista="AethonSellado v6.191", bpm=BPM, compases=COMPASES, dur_s=r.dur_s,
                   sonoridad=dict(lufs=son["lufs"], lra=son["lra"], pico_real_db=son["pico_db"]),
                   master=dict(lufs=info["lufs"], lra=info["lra"], pico_real_db=info["pico_real_db"],
                               pasadas=len(info["pasadas"]), muestras_recortadas=info["muestras_recortadas"],
                               reduccion_compresor_db=info["reduccion_max_db"],
                               reduccion_limitador_db=info["reduccion_limitador_db"],
                               tiempo_limitado_pct=info["tiempo_limitado_pct"]),
                   dinamica=DINAMICA, apagado_final=APAGADO_FINAL,
                   ogg=dict(ruta="AethonMod/Music/AethonSellado.ogg", md5=md5, bytes=os.path.getsize(ogg)),
                   buses={k: float(np.sqrt(np.mean(B[k] ** 2))) for k in BUSES},
                   ganancias=GAN, envios=ENVIO, eq=EQ, objetivo_lufs=OBJETIVO_LUFS)
    doc = P.exportar_json(os.path.join(AQUI, "musica_aethonsellado_v6191.json"), extra=informe)
    print(f"Mezcla: {info['lufs']:.1f} LUFS (objetivo {OBJETIVO_LUFS}) · pico real {info['pico_real_db']:.2f} dBTP · "
          f"pasadas {len(info['pasadas'])} · recortadas {info['muestras_recortadas']} · compresor máx "
          f"{info['reduccion_max_db']:.1f} dB · limitador máx {info['reduccion_limitador_db']:.1f} dB "
          f"({info['tiempo_limitado_pct']:.1f} % del tiempo)")
    print(f"OGG: {son['lufs']} LUFS · pico real {son['pico_db']} dBFS · LRA {son['lra']} · md5 {md5} · "
          f"{os.path.getsize(ogg)} bytes")
    print(f"Golpes exportados: {len(doc['golpes'])} · secciones: {[(s['clave'], s['tick0'], s['tick1']) for s in doc['secciones']]}")
    print(f"Total: {time.time() - t0:.1f} s")
    return 0


if __name__ == "__main__":
    sys.exit(main())
