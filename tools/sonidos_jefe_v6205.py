#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sonidos_jefe_v6205.py — LOS SEIS SONIDOS NUEVOS DEL JEFE AETHON SELLADO
# (v6.205 — la carta: «con respecto al jefe aethon deberias crear efectos
# de sonidos nuevos para él»).
#
# Los cinco de la v6.189 (Telegrafo · Latigazo · Implosion · Fase · Rayo)
# siguen vivos. ESTOS son los de la coreografía nueva:
#   Sellado_Rugido.ogg        (1,60 s) el rugido del sello (el arranque de la corona)
#   Sellado_PaginaGira.ogg    (1,80 s) la página giratoria (el molino de sombras)
#   Sellado_EstrellaSol.ogg   (0,70 s) el estrellamiento del sol invocado
#   Sellado_Teletransporte.ogg(0,55 s) el dios se disuelve en bruma y reaparece
#   Sellado_LatigazoDoble.ogg (0,60 s) el látigo de DOS manos (vuelta y vuelta)
#   Sellado_SombrasNacen.ogg  (1,10 s) la corona de sombras despierta
#
# Patrón de la casa (sonidos_sellado_v6189.py): síntesis con la forja →
# sala → master → exportar .ogg → qc_sonido SOBRE EL ARCHIVO EXPORTADO →
# hoja de espectrogramas → JSON de fichas. La puerta de calidad común.
import json
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import numpy as np
import forja_sonido_v6189 as F

SR = F.SR
SONIDOS = os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds")
HOJA = os.path.join(AQUI, "hoja_sonidos_jefe_v6205.png")
JSON_RUTA = os.path.join(AQUI, "sonidos_jefe_v6205.json")

BASE = dict(tol_duracion=0.05, pico_min_db=-14.0, pico_max_db=-6.0,
            tono_puro_db=26.0, max_agudos=0.08)


def clip01(x):
    return np.clip(x, 0.0, 1.0)


def expo(a, b, x):
    return a * (b / a) ** clip01(x)


# ══════════════════════════ LOS SEIS SONIDOS ══════════════════════════

def rugido():
    """EL RUGIDO DEL SELLO (1,60 s = cuerpo 1,45 + sala 0,15): el dios
    inhala la página (ruido pardo que CRECE 0,5 s hacia el golpe, con un
    filtro que se abre de 300 a 1400 Hz) y suelta EL RUGIDO: sierra de 55 Hz
    con vibrato de 5,5 Hz y FM de índice 1,8 (la garganta inharmónica del
    grimorio), doblada una octava abajo (27,5 Hz, la masa del libro); el
    parche de aire rosa LP 2 kHz lleva el golpe seco. La garganta SE APAGA
    en el segundo 1,25: muere de verdad, no se evapora."""
    cuerpo, cola = 1.45, 0.15
    fr = F.Forja(cuerpo, semilla=6205)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA INHALACIÓN: ruido pardo que crece hacia el golpe, filtro que se abre
    ni = int(0.50 * SR)
    ti = np.arange(ni) / SR
    fc_in = expo(300.0, 1400.0, ti / 0.5)
    inhalacion = F.filtro_variable(F.ruido_pardo(ni, rng), "band", fc_in, octavas=0.9)
    inhalacion = inhalacion * np.exp(ti / 0.07) * F.ventana(ni, 0.0, 0.50, 0.02) * 0.16
    fr.mezclar(inhalacion, 0.0, 1.0)
    # LA GARGANTA: sierra 55 Hz con vibrato + FM (inharmónica), 0,9 s de cuerpo
    ng = int(0.90 * SR)
    tg = np.arange(ng) / SR
    f_garganta = 55.0 * (1.0 + 0.06 * np.sin(2 * np.pi * 5.5 * tg))
    garganta = F.sierra(f_garganta, tg)
    garganta = garganta * (1.0 + 1.8 * np.sin(2 * np.pi * 11.0 * tg))       # FM de la carne
    garganta = F.pasa_bajos(garganta, 750.0, 2)                             # sin agudos de sierra
    garganta = garganta * F.adsr(ng, 0.03, 0.20, 0.55, 0.22)
    masa = F.seno(27.5, tg) * F.adsr(ng, 0.05, 0.25, 0.5, 0.20) * 0.85      # la masa del libro
    parche = F.pasa_bajos(F.ruido_rosa(ng, rng), 2000.0, 2) * F.golpe(ng, 0.10, 0.006) * 0.55
    fr.mezclar(garganta, 0.50, 1.0, 0.0, "rugido")
    fr.mezclar(masa, 0.50, 1.0)
    fr.mezclar(parche, 0.50, 1.0)
    # el pilar de la caída: la garganta se hunde de 55 a 38 Hz en el último medio segundo
    nc = int(0.45 * SR)
    tc = np.arange(nc) / SR
    f_caida = expo(55.0, 38.0, tc / 0.45) * (1.0 + 0.04 * np.sin(2 * np.pi * 4.0 * tc))
    caida = F.pasa_bajos(F.sierra(f_caida, tc), 600.0, 2) * F.golpe(nc, 0.30, 0.012) * 0.6
    fr.mezclar(caida, 1.0, 1.0)
    espec = dict(BASE, duracion=1.60, actos=[(0.50, "rugido")],
                 descripcion="El rugido del sello — inhalación parda 300→1400 Hz, garganta sierra 55 Hz con vibrato+FM, masa 27,5 Hz, caída 55→38 Hz (v6.205)")
    return fr, espec, dict(sala_mezcla=0.14, sala_cola=cola, t60=0.35, oscuridad=1200.0), dict(techo_db=-8.0, fundido_out=0.03)


def pagina_gira():
    """LA PÁGINA GIRATORIA (1,80 s = cuerpo 1,62 + sala 0,18): el molino de
    sombras. EL CUERPO: ruido rosa pasa-banda cuyo filtro RESPIRA al ritmo
    del giro (0,8 Hz — una vuelta cada 4,8 s comprimida al oído: el vaivén
    700↔1600 Hz en 3 olas), más el CRUJIDO del papel gigante: 9 chasquidos
    de ruido blanco HP 1,5 kHz con envolvente de 25 ms, cada 0,18 s y con
    pan alternado (la página cruje por los dos lados al girar). EL SUB de
    45 Hz da la masa del molino y muere con él."""
    cuerpo, cola = 1.62, 0.18
    fr = F.Forja(cuerpo, semilla=6205)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL VAIVÉN del filtro (3 olas de 0,8 Hz)
    olas = 3.0
    fase_giro = t * 0.8
    fc = 700.0 + 450.0 * (1.0 + np.sin(2 * np.pi * fase_giro))
    cuerpo_ruido = F.filtro_variable(F.ruido_rosa(n, rng), "band", fc, octavas=0.7)
    cuerpo_ruido = cuerpo_ruido * F.globo(n, 0.75, 0.55, 1.1) * 0.8
    fr.mezclar(cuerpo_ruido, 0.0, 1.0)
    # LOS CRUJIDOS del papel (9, pan alternado)
    for k in range(9):
        t0 = 0.10 + k * 0.18
        nc = int(0.025 * SR)
        crujido = F.pasa_altos(F.ruido_blanco(nc, rng), 1500.0, 1) * F.golpe(nc, 0.008, 0.001) * 0.42
        fr.mezclar(crujido, t0, 1.0, 0.35 if k % 2 == 0 else -0.35)
    # EL SUB del molino
    sub = F.seno(45.0, t) * F.globo(n, 0.8, 0.5, 1.0) * 0.5
    fr.mezclar(sub, 0.0, 1.0)
    # LA PARADA: el molino frena — el vaivén se apaga y un último crujido cierra
    nult = int(0.05 * SR)
    ultimo = F.pasa_altos(F.ruido_blanco(nult, rng), 1200.0, 1) * F.golpe(nult, 0.012, 0.001) * 0.5
    fr.mezclar(ultimo, 1.52, 1.0, 0.0, "para")
    espec = dict(BASE, duracion=1.80, actos=[(0.10, "primer crujido"), (1.52, "para")],
                 descripcion="La página giratoria — rosa banda con filtro en 3 olas (700↔1600 Hz), 9 crujidos HP 1,5 kHz a 0,18 s con pan alternado, sub 45 Hz (v6.205)")
    return fr, espec, dict(sala_mezcla=0.18, sala_cola=cola, t60=0.5, oscuridad=2000.0), dict(techo_db=-8.5, fundido_out=0.04)


def estrella_sol():
    """EL ESTRELLAMIENTO DEL SOL (0,70 s = cuerpo 0,62 + sala 0,08): el sol
    invocado cae y ESTALLA. EL SILENCIO DEL CIELO (0,12 s): un seno de 210 Hz
    que baja rápido (la caída) con envolvente corta. EL ESTALLIDO (0,12 s):
    golpe de masa — sub 90→35 Hz en 90 ms + el rayo de aire blanco HP 3 kHz
    con 30 ms + la CAMPANA DEL JUICIO (520 Hz, índice 1,41 — la misma campana
    del sello, la firma de la casa) que resuena por la sala y muere antes del
    final. Sin cola larga: el impacto es SECO, como el juicio."""
    cuerpo, cola = 0.62, 0.08
    fr = F.Forja(cuerpo, semilla=6205)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA CAÍDA
    nc = int(0.12 * SR)
    tc = np.arange(nc) / SR
    caida = F.seno(expo(210.0, 90.0, tc / 0.12), tc) * F.golpe(nc, 0.09, 0.004) * 0.5
    fr.mezclar(caida, 0.0, 1.0)
    # EL ESTALLIDO (a los 0,12 s)
    ne = int(0.30 * SR)
    te = np.arange(ne) / SR
    fsub = expo(90.0, 35.0, np.minimum(te / 0.09, 1.0))
    masa = F.seno(fsub, te) * F.golpe(ne, 0.12, 0.003)
    aire = F.pasa_altos(F.ruido_blanco(ne, rng), 3000.0, 1) * F.golpe(ne, 0.030, 0.001) * 0.40
    fr.mezclar(masa, 0.12, 1.0, 0.0, "estalla")
    fr.mezclar(aire, 0.12, 1.0)
    # LA CAMPANA DEL JUICIO (la firma del sello)
    nb = int(0.48 * SR)
    tb = np.arange(nb) / SR
    campana = F.campana(520.0, tb, inarmonico=1.41, decaimiento=2.4) * F.golpe(nb, 0.30, 0.002) * 0.30
    fr.mezclar(campana, 0.12, 1.0)
    espec = dict(BASE, duracion=0.70, actos=[(0.12, "estalla")],
                 descripcion="El sol estrella — caída 210→90 Hz, masa 90→35 Hz, aire HP 3 kHz, campana del juicio 520 Hz índice 1,41 (v6.205)")
    return fr, espec, dict(sala_mezcla=0.16, sala_cola=cola, t60=0.3, oscuridad=1600.0), dict(techo_db=-7.5, fundido_out=0.03)


def teletransporte():
    """EL TELETRANSPORTE (0,55 s): el dios se disuelve en bruma y reaparece.
    PARTE A (0→0,28): el DISSOLVE — ocho gotas de seno con glissando
    descendente (750→180 Hz, cada una 40 ms y 30 ms de separación, ganancia
    decreciente: el cuerpo se cae a trozos) + ruido violeta LP 1,2 kHz que
    crece. PARTE B (0,28→0,55): EL VACÍO — 60 ms de silencio casi total con
    un sub de 35 Hz, y EL RESTALLIDO de la reaparición: rosa banda 500 Hz
    con ataque de 5 ms + la campanita del sello (1,1 kHz, índice 1,38) que
    anuncia al dios ya entero."""
    cuerpo, cola = 0.55, 0.0
    fr = F.Forja(cuerpo, semilla=6205)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL DISSOLVE (8 gotas con glissando)
    for k in range(8):
        t0 = k * 0.035
        ngota = int(0.040 * SR)
        tg = np.arange(ngota) / SR
        f_g = expo(750.0 - k * 40.0, 180.0, tg / 0.04)
        gota = F.seno(f_g, tg) * F.golpe(ngota, 0.020, 0.002) * (0.55 - k * 0.05)
        fr.mezclar(gota, t0, 1.0, -0.2 + k * 0.06)
    # LA BRUMA que crece
    bruma = F.pasa_bajos(F.ruido_rosa(n, rng), 1200.0, 2) * np.exp(t / 0.09) * F.ventana(n, 0.0, 0.28, 0.03) * 0.30
    fr.mezclar(bruma, 0.0, 1.0)
    # EL VACÍO (sub apenas audible)
    nv = int(0.06 * SR)
    tv = np.arange(nv) / SR
    vacio = F.seno(35.0, tv) * np.exp(-tv / 0.02) * 0.35
    fr.mezclar(vacio, 0.28, 1.0)
    # EL RESTALLIDO de la reaparición
    nr = int(0.24 * SR)
    tr = np.arange(nr) / SR
    restallo = F.filtro_variable(F.ruido_rosa(nr, rng), "band", 500.0, octavas=0.6)
    restallo = restallo * F.golpe(nr, 0.06, 0.005) * 0.85
    campanita = F.campana(1100.0, tr, inarmonico=1.38, decaimiento=3.2) * F.golpe(nr, 0.15, 0.002) * 0.22
    fr.mezclar(restallo, 0.34, 1.0, 0.0, "reaparece")
    fr.mezclar(campanita, 0.34, 1.0)
    espec = dict(BASE, duracion=0.55, actos=[(0.0, "dissolve"), (0.34, "reaparece")],
                 descripcion="El teletransporte — 8 gotas glissando 750→180 Hz, bruma que crece, vacío con sub 35 Hz, restallo banda 500 Hz + campanita 1,1 kHz (v6.205)")
    return fr, espec, None, dict(techo_db=-8.0, fundido_out=0.03)


def latigazo_doble():
    """EL LÁTIGO DE DOS MANOS (0,60 s): vuelta y vuelta. DOS látigos de la
    casa (el de la v6.189: rosa banda 800→3000 Hz, ataque 8 ms) separados
    0,32 s — el segundo con el pan INVERTIDO (la sombra vuelve por el otro
    lado) y el tono un poco más grave (el cansancio de la carne: el barrido
    600→2400 Hz) — y entre ambos el SILBIDO de la vuelta: seno con glissando
    300→900→300 Hz y vibrato rápido (la sombra cortando el aire al girar)."""
    cuerpo, cola = 0.60, 0.0
    fr = F.Forja(cuerpo, semilla=6205)
    t, n, rng = fr.t, fr.n, fr.rng
    # LÁTIGO 1 (el de la casa, idéntico en espíritu)
    n1 = int(0.25 * SR)
    t1 = np.arange(n1) / SR
    fc1 = expo(800.0, 3000.0, t1 / 0.16)
    latigo1 = F.filtro_variable(F.ruido_rosa(n1, rng), "band", fc1, octavas=0.8)
    latigo1 = latigo1 * F.golpe(n1, 0.055, 0.008) * F.ventana(n1, 0.0, 0.25, 0.05)
    sub1 = F.seno(60.0, t1) * F.golpe(n1, 0.05, 0.004) * 0.55
    fr.mezclar(latigo1, 0.0, 1.0, -0.25, "latigazo 1")
    fr.mezclar(sub1, 0.0, 1.0, -0.25)
    # EL SILBIDO de la vuelta (entre los dos)
    ns = int(0.20 * SR)
    ts = np.arange(ns) / SR
    f_silb = 300.0 + 600.0 * np.sin(np.pi * np.minimum(ts / 0.20, 1.0)) ** 2
    f_silb = f_silb * (1.0 + 0.05 * np.sin(2 * np.pi * 22.0 * ts))
    silbido = F.seno(f_silb, ts) * F.globo(ns, 0.10, 0.06, 1.0) * 0.22
    fr.mezclar(silbido, 0.10, 1.0)
    # LÁTIGO 2 (más grave, pan invertido — la carne se cansa)
    n2 = int(0.25 * SR)
    t2 = np.arange(n2) / SR
    fc2 = expo(600.0, 2400.0, t2 / 0.16)
    latigo2 = F.filtro_variable(F.ruido_rosa(n2, rng), "band", fc2, octavas=0.8)
    latigo2 = latigo2 * F.golpe(n2, 0.055, 0.008) * F.ventana(n2, 0.0, 0.25, 0.05)
    sub2 = F.seno(55.0, t2) * F.golpe(n2, 0.05, 0.004) * 0.5
    fr.mezclar(latigo2, 0.32, 1.0, 0.25, "latigazo 2")
    fr.mezclar(sub2, 0.32, 1.0, 0.25)
    espec = dict(BASE, duracion=0.60, actos=[(0.0, "latigazo 1"), (0.32, "latigazo 2")],
                 descripcion="El látigo de dos manos — rosa banda 800→3000 Hz y 600→2400 Hz a 0,32 s de distancia con pan invertido, silbido de vuelta 300↔900 Hz (v6.205)")
    return fr, espec, None, dict(techo_db=-8.0, fundido_out=0.03)


def sombras_nacen():
    """LAS SOMBRAS DESPIERTAN (1,10 s = cuerpo 0,95 + sala 0,15): la corona
    de tentáculos nace del cuerpo del dios. EL DESPERTAR: seis «pulsos de
    carne» (seno 70 Hz con FM suave, cada 0,14 s, ganancia creciente — el
    latido del grimorio que llama a sus sombras) sobre una bruma parda que
    crece; EL NACIMIENTO (a los 0,55 s): seis LATIGAZOS de aire cortos (el
    de la casa comprimido a 90 ms) con pan en abanico (−0,6…+0,6 — las
    sombras nacen por todos los lados a la vez) y la campana del sello
    (520 Hz) que dobla el momento."""
    cuerpo, cola = 0.95, 0.15
    fr = F.Forja(cuerpo, semilla=6205)
    t, n, rng = fr.t, fr.n, fr.rng
    # LOS PULSOS de carne (6, crecientes)
    for k in range(6):
        t0 = k * 0.14
        npul = int(0.12 * SR)
        tp = np.arange(npul) / SR
        pulso = F.seno(70.0, tp) * (1.0 + 0.35 * np.sin(2 * np.pi * 14.0 * tp))
        pulso = pulso * F.golpe(npul, 0.05, 0.004) * (0.35 + k * 0.09)
        fr.mezclar(pulso, t0, 1.0)
    # LA BRUMA que crece
    bruma = F.pasa_bajos(F.ruido_pardo(n, rng), 800.0, 2) * np.exp(t / 0.22) * F.ventana(n, 0.0, 0.55, 0.04) * 0.42
    fr.mezclar(bruma, 0.0, 1.0)
    # EL NACIMIENTO: 6 latigazos cortos en abanico + la campana
    for k in range(6):
        t0 = 0.55 + k * 0.018
        nl = int(0.09 * SR)
        tl = np.arange(nl) / SR
        fcl = expo(900.0, 2600.0, tl / 0.05)
        latigo = F.filtro_variable(F.ruido_rosa(nl, rng), "band", fcl, octavas=0.7)
        latigo = latigo * F.golpe(nl, 0.03, 0.004) * (0.5 - k * 0.04)
        fr.mezclar(latigo, t0, 1.0, -0.6 + k * 0.24)
    nb = int(0.35 * SR)
    tb = np.arange(nb) / SR
    campana = F.campana(520.0, tb, inarmonico=1.41, decaimiento=2.2) * F.golpe(nb, 0.25, 0.002) * 0.26
    fr.mezclar(campana, 0.55, 1.0, 0.0, "nacen")
    espec = dict(BASE, duracion=1.10, actos=[(0.0, "pulsos"), (0.55, "nacen")],
                 descripcion="Las sombras despiertan — 6 pulsos de carne 70 Hz con FM crecientes, bruma parda, 6 latigazos de 90 ms en abanico de pan, campana 520 Hz (v6.205)")
    return fr, espec, dict(sala_mezcla=0.15, sala_cola=cola, t60=0.35, oscuridad=1300.0), dict(techo_db=-8.0, fundido_out=0.03)


# ══════════════════════════ LA GENERACIÓN ══════════════════════════

SONIDOS_NUEVOS = [
    ("Sellado_Rugido.ogg", rugido, "t = 0,50 · el rugido del sello"),
    ("Sellado_PaginaGira.ogg", pagina_gira, "la página giratoria (el molino)"),
    ("Sellado_EstrellaSol.ogg", estrella_sol, "t = 0,12 · el sol invocado estrella"),
    ("Sellado_Teletransporte.ogg", teletransporte, "dissolve → vacío → restallo"),
    ("Sellado_LatigazoDoble.ogg", latigazo_doble, "t = 0 y 0,32 · vuelta y vuelta"),
    ("Sellado_SombrasNacen.ogg", sombras_nacen, "t = 0,55 · la corona despierta"),
]


def main():
    os.makedirs(SONIDOS, exist_ok=True)
    fichas = []
    ok = 0
    for nombre, fn, acto in SONIDOS_NUEVOS:
        fr, espec, sala_kw, master_kw = fn()
        ruta = os.path.join(SONIDOS, nombre)
        if sala_kw:
            fr.exportar(ruta, **sala_kw, **master_kw)
        else:
            fr.exportar(ruta, **master_kw)
        qc = F.qc_sonido(ruta, espec=espec)
        estado = "OK" if qc["ok"] else "FALLA"
        if qc["ok"]:
            ok += 1
        fichas.append(dict(archivo=nombre, acto=acto, qc=qc))
        print("[%s] %-28s %s · pico %.1f dBFS · %s" % (
            estado, nombre, qc.get("duracion", "?"), qc.get("pico_db", 0.0),
            qc.get("fallos", "")[:80] if not qc["ok"] else "puerta superada"))
    with open(JSON_RUTA, "w", encoding="utf-8") as f:
        json.dump(fichas, f, ensure_ascii=False, indent=1)
    # LA HOJA de espectrogramas
    try:
        F.hoja_espectrogramas([os.path.join(SONIDOS, n) for n, _, _ in SONIDOS_NUEVOS], HOJA,
                              titulo="LOS SEIS SONIDOS NUEVOS DEL JEFE — v6.205")
        print("hoja: %s" % HOJA)
    except Exception as e:  # noqa: BLE001
        print("(sin hoja: %s)" % e)
    print("SONIDOS DEL JEFE v6.205: %d/%d OK" % (ok, len(SONIDOS_NUEVOS)))
    return 0 if ok == len(SONIDOS_NUEVOS) else 1


if __name__ == "__main__":
    sys.exit(main())
