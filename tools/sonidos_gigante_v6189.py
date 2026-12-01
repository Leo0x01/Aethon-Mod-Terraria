#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sonidos_gigante_v6189.py — LOS SEIS SONIDOS DE LA GIGANTE ROJA, DESDE CERO (v6.189).
#
# LA LETRA: «los sonidos de la gigante roja debes regenerarlos por completo desde
# cero, algunos no cuadran con la animación y los efectos de sonidos deben cuadrar
# con la animación de la gigante roja».
#
# La línea de tiempo NO se inventa: se LEE de las constantes del proyectil
# (GiganteRojaProjectile.cs) con la Forja de sonido (forja_sonido_v6189.py), que
# es la herramienta de la casa desde esta versión. Cada archivo dura lo que dura
# SU acto y sus golpes caen en el segundo exacto en que la animación los hace:
#
#   t = 0,000 s              GIGANTE NACE      el parto (T_NACE = 24 ticks creciendo)
#   t = T_VIDA   = 5,000 s   GIGANTE ENCOGE    la implosión (T_ENCOGE = 60 ticks) + el chasquido al llegar al blanco
#   t = +T_ENCOGE = 6,000 s  GIGANTE FRENESÍ   5 s (T_FRENESI) de colores cada vez más rápidos
#   t = 11,000 s → 14,000 s  GIGANTE ONDA      una por cada onda de choque (periodo 36 → 7 ticks; el juego lo afina)
#   t = 14,000 s             GIGANTE CRECE     el crecimiento final (T_CRECE = 26 ticks)
#   t = 14,433 s             GIGANTE ESTALLA   la nova de bruma (el cuerpo desaparece aquí)
#
#   python3 tools/sonidos_gigante_v6189.py            genera + QC + hoja de control
#   python3 tools/sonidos_gigante_v6189.py --qc      solo el QC de lo que ya existe
import os
import sys
import json
import math

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import numpy as np
import forja_sonido_v6189 as F

SR = F.SR
CS = os.path.join(AQUI, "..", "AethonMod", "Content", "Projectiles", "Grimorio", "GiganteRojaProjectile.cs")
SONIDOS = os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds")
HOJA = os.path.join(AQUI, "hoja_sonidos_gigante_v6189.png")


def clip01(x):
    return np.clip(x, 0.0, 1.0)


def expo(a, b, x):
    """Barrido exponencial de a → b sobre x∈[0,1]."""
    return a * (b / a) ** clip01(x)


# ════════════════════════════ LOS SEIS ACTOS ════════════════════════════

def nace(K):
    """EL PARTO (1,6 s + sala): un sub que sube de 36 a 58 Hz mientras el cuerpo
    crece (T_NACE), un ruido que se abre de 200 a 2.500 Hz, un retumbo pardo y,
    al terminar de crecer, el ENCENDIDO: una flor FM inarmónica (la chispa del sol)."""
    dur, cola = 1.6, 1.2
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    T_nace = F.ticks(K["T_NACE"])
    g = clip01(t / T_nace)
    # EL SUB de la masa que llega: 36 → 58 Hz durante el parto y se sostiene
    sub = F.seno(36.0 + 22.0 * g, t) * F.adsr(n, 0.30, 0.30, 0.50, 0.85)
    # EL RETUMBO pardo (la gravedad de la estrella)
    retumbo = F.pasa_bajos(F.ruido_pardo(n, rng), 180.0, 2) * F.adsr(n, 0.25, 0.2, 0.6, 1.0)
    # EL RUIDO que se abre (120 → 1.800 Hz en 0,5 s; entra después del sub: nace GRAVE)
    fc = expo(120.0, 1800.0, t / 0.5)
    abre = F.filtro_variable(F.ruido_blanco(n, rng), "band", fc, octavas=1.2) * F.golpe(n, 0.38, 0.012) * clip01(t / 0.15)
    # EL ENCENDIDO al terminar el parto: campana inarmónica + FM que se apaga
    tb = np.maximum(t - T_nace, 0.0)
    dentro = t >= T_nace
    flor = F.campana(330.0, tb, 1.41, 0.45) * dentro
    flor += 0.55 * F.fm(440.0, 110.0, 3.0 * np.exp(-tb / 0.05), tb) * dentro * np.exp(-tb / 0.25)
    fr.mezclar(sub, 0.0, 1.0, 0.0, "nace")
    fr.mezclar(retumbo, 0.0, 0.5)
    fr.mezclar(abre, 0.0, 0.45, -0.15)
    fr.mezclar(flor, 0.0, 0.40, 0.2, "enciende")
    return fr, dur + cola, {"actos": [(0.0, "nace", "hinchazon"), (T_nace, "enciende")], "ataque_min_s": 0.04,
                            "centroide_inicial": (80, 1400)}, dict(sala_mezcla=0.25, sala_cola=cola, t60=1.4)


def encoge(K):
    """LA IMPLOSIÓN (T_ENCOGE = 1 s + 0,6 s de cola): una INHALACIÓN — ruido de banda
    que sube de 300 a 3.200 Hz y crece hasta el final, un sine que sube de 180 a 760
    Hz — y al llegar el CHASQUIDO del blanco (la estrella se cierra)."""
    T = F.ticks(K["T_ENCOGE"])
    dur, cola = T + 0.6, 0.8
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    g = clip01(t / T)
    ventana = F.ventana(n, 0.0, T, 0.008)
    inhala = F.filtro_variable(F.ruido_blanco(n, rng), "band", expo(300.0, 3200.0, g), octavas=0.8) * (g ** 1.6) * ventana
    glide = F.seno(expo(180.0, 760.0, g), t) * (g ** 1.3) * ventana
    # EL CHASQUIDO: una ráfaga de 12 ms + una campana corta y aguda
    ns = int(0.4 * SR)
    ts = np.arange(ns) / SR
    chasquido = F.ruido_blanco(ns, rng) * F.golpe(ns, 0.012, 0.0005)
    chasquido += 0.45 * F.campana(1760.0, ts, 1.0, 0.06) + 0.3 * F.campana(2637.0, ts, 1.0, 0.04)
    fr.mezclar(inhala, 0.0, 0.7, 0.0, "inhala")
    fr.mezclar(glide, 0.0, 0.32)
    fr.mezclar(chasquido, T, 0.9, 0.0, "chasquido")
    return fr, dur + cola, {"actos": [(0.0, "inhala", "hinchazon"), (T, "chasquido")],
                            "centroide_inicial": (200, 1200), "centroide_final": (1500, 12000)}, dict(sala_mezcla=0.18, sala_cola=cola, t60=0.9)


def frenesi(K):
    """EL FRENESÍ (T_FRENESI = 5 s + 0,6 s): la estrella cambia de color cada vez más
    rápido — cada color es un PULSO FM cuyo periodo va de 40 ticks a 2 (la MISMA
    ley del dibujo: Lerp(40, 2, ff²)) y cuyo tono sube; debajo, un dron de dos
    sierras desafinadas y una tensión de banda que sube de 400 a 4.000 Hz."""
    T = F.ticks(K["T_FRENESI"])
    dur, cola = T + 0.6, 0.8
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    ff = clip01(t / T)
    # EL DRON: dos sierras desafinadas (55 y 55,7 Hz) filtradas — la masa que se agita
    dron = (F.sierra(55.0, t) + F.sierra(55.7, t)) * 0.5
    dron = F.pasa_bajos(dron, 420.0, 2) * (0.35 + 0.65 * ff) * F.adsr(n, 0.08, 0.0, 0.75, 0.5)
    # LA TENSIÓN: ruido de banda que sube 400 → 4.000 Hz con el frenesí
    tension = F.filtro_variable(F.ruido_blanco(n, rng), "band", expo(400.0, 4000.0, ff), octavas=0.7) * (ff ** 1.4) * 0.5
    tension *= F.ventana(n, 0.0, T + 0.3, 0.05)
    fr.mezclar(dron, 0.0, 0.55, 0.0)
    fr.mezclar(tension, 0.0, 0.5, 0.1)
    # LOS PULSOS DE COLOR: la ley del dibujo (periodo Lerp(40, 2, ff²))
    def periodo_ticks(x):
        return 40.0 + (2.0 - 40.0) * (x * x)
    tp, k = 0.0, 0
    while tp < T:
        x = tp / T
        f0 = expo(300.0, 1400.0, x)
        npul = int(0.09 * SR)
        tpx = np.arange(npul) / SR
        pulso = F.fm(f0, f0 * 1.5, 2.6 * np.exp(-tpx / 0.02), tpx) * F.golpe(npul, 0.03, 0.002)
        pan = 0.6 * math.sin(k * 2.1)
        fr.mezclar(pulso, tp, 0.5, pan)
        tp += F.ticks(periodo_ticks(x))
        k += 1
    fr.marcas.append((0.0, "arranque"))
    return fr, dur + cola, {"actos": [(0.0, "arranque")], "tono_puro_db": 24, "max_agudos": 0.2,
                            "centroide_inicial": (150, 1500), "centroide_final": (600, 9000)}, dict(sala_mezcla=0.15, sala_cola=cola, t60=0.8)


def onda(K):
    """UNA ONDA DE CHOQUE (0,5 s): el «whoomp» — un sine que cae de 180 a 60 Hz en
    0,15 s, un soplo de ruido grave y, muy quedo, el brillo de la aberración
    cromática (dos sines vecinos que baten). El juego lo afina de +0,05 a +0,5 de
    tono conforme las ondas se aceleran."""
    dur = 0.5
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    cuerpo = F.seno(expo(180.0, 60.0, t / 0.15), t) * F.golpe(n, 0.11, 0.003)
    soplo = F.pasa_bajos(F.ruido_blanco(n, rng), 1200.0, 2) * F.golpe(n, 0.07, 0.001)
    croma = (F.seno(2200.0, t) + 0.7 * F.seno(2330.0, t)) * F.golpe(n, 0.045, 0.002)
    fr.mezclar(cuerpo, 0.0, 0.95, 0.0, "golpe")
    fr.mezclar(soplo, 0.0, 0.7, 0.0)
    fr.mezclar(croma, 0.0, 0.10, 0.25)
    return fr, dur, {"actos": [(0.0, "golpe")], "centroide_inicial": (150, 2500), "centroide_final": (100, 1200)}, None


def crece(K):
    """EL CRECIMIENTO FINAL (T_CRECE = 26 ticks = 0,433 s): una hinchazón que sube
    sin parar — banda de 300 a 6.000 Hz, un sine de 100 a 900 Hz — y se corta al
    llegar al tamaño: el estallido es OTRO archivo en el segundo exacto."""
    T = F.ticks(K["T_CRECE"])
    dur = T + 0.12
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    g = clip01(t / T)
    ventana = F.ventana(n, 0.0, T, 0.004)
    hinchazon = F.filtro_variable(F.ruido_blanco(n, rng), "band", expo(300.0, 6000.0, g), octavas=1.0) * (g ** 1.8) * ventana
    glide = F.seno(expo(100.0, 900.0, g), t) * (g ** 2.0) * ventana
    fr.mezclar(hinchazon, 0.0, 0.8, 0.0, "crece")
    fr.mezclar(glide, 0.0, 0.45)
    return fr, dur, {"actos": [(0.0, "crece", "hinchazon")], "centroide_inicial": (200, 1500), "centroide_final": (1500, 11000),
                      "ataque_min_s": 0.02}, None


def estalla(K):
    """EL ESTALLIDO (2,4 s + 1,6 s de sala): LA NOVA DE BRUMA — el crujido seco
    (sub de 150 a 28 Hz + ráfaga con barrido grave), y DEPUÉS el rugido del
    círculo de bruma que se hincha a los 0,25 s (el rosa), las campanas del sol,
    y en la cola el latido del VACÍO (66 y 66,7 Hz batiendo)."""
    dur, cola = 2.4, 1.6
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    sub = F.seno(expo(150.0, 28.0, t / 0.3), t) * F.golpe(n, 0.09, 0.002)
    # la ráfaga del crujido: CORTA y grave (3.000 → 150 Hz) — el peso manda sobre el brillo
    rafaga = F.filtro_variable(F.ruido_blanco(n, rng), "low", expo(150.0, 3000.0, 1.0 - clip01(t / 1.0))) * F.golpe(n, 0.07, 0.001)
    # LA BRUMA: nace a 0,25 s, se hincha hasta 0,75 s (MÁS fuerte que el crujido: el rugido
    # del círculo) y se apaga lenta; rosa filtrado para que la cola se vaya a los graves
    t0 = 0.25
    nb = n - int(t0 * SR)
    bruma = F.pasa_bajos(F.ruido_rosa(nb, rng), 1200.0, 4) * F.adsr(nb, 0.55, 0.3, 0.6, 1.1, curva=1.3)
    campanas = np.zeros(n)
    for f0 in (220.0, 277.0, 330.0, 415.0):
        campanas += F.campana(f0, t, 1.41, 0.18)
    campanas *= 0.08 * F.golpe(n, 0.18, 0.002)
    vacio = (F.seno(66.0, t) + F.seno(66.7, t)) * 0.5 * F.adsr(n, 0.8, 0.0, 0.5, 1.2) * 0.32
    fr.mezclar(sub, 0.0, 0.9, 0.0, "estallido")
    fr.mezclar(rafaga, 0.0, 0.8)
    fr.mezclar(campanas, 0.0, 1.0, 0.0)
    fr.mezclar(bruma, t0, 2.4, 0.0, "bruma")
    fr.mezclar(vacio, 0.0, 1.0)
    # el RUGIDO se hace dueño del sonido a los 0,35 s (el crujido ya cayó): la hinchazón se mide desde ahí
    return fr, dur + cola, {"actos": [(0.0, "estallido"), (0.35, "bruma", "hinchazon")], "hinchazon_s": 0.45,
                            "centroide_inicial": (150, 2500), "centroide_final": (60, 1300), "cresta_min_db": 3.0}, dict(sala_mezcla=0.38, sala_cola=cola, t60=1.9, oscuridad=1500.0)


ACTOS = [
    ("GiganteNace.wav", nace, "t = 0 · el parto"),
    ("GiganteEncoge.wav", encoge, "t = T_VIDA · la implosión"),
    ("GiganteFrenesi.wav", frenesi, "t = T_VIDA+T_ENCOGE · el frenesí"),
    ("GiganteOnda.wav", onda, "t = 11 s → 14 s · una por onda"),
    ("GiganteCrece.wav", crece, "t = 14 s · el crecimiento final"),
    ("GiganteEstalla.wav", estalla, "t = 14,433 s · la nova de bruma"),
]


def linea_de_tiempo(K):
    t = 0.0
    t_nace = t
    t_encoge = F.ticks(K["T_VIDA"])
    t_frenesi = t_encoge + F.ticks(K["T_ENCOGE"])
    t_ondas = t_frenesi + F.ticks(K["T_FRENESI"])
    t_crece = t_ondas + F.ticks(K["T_ONDAS"])
    t_estalla = t_crece + F.ticks(K["T_CRECE"])
    return {"nace": t_nace, "encoge": t_encoge, "frenesi": t_frenesi, "ondas": t_ondas, "crece": t_crece, "estalla": t_estalla}


def main(argv):
    solo_qc = "--qc" in argv
    K = F.leer_constantes(CS, ["T_NACE", "T_VIDA", "T_ENCOGE", "T_FRENESI", "T_ONDAS", "T_CRECE"])
    L = linea_de_tiempo(K)
    print("LÍNEA DE TIEMPO (leída de GiganteRojaProjectile.cs):")
    for k, v in L.items():
        print("   %-8s t = %7.3f s" % (k, v))
    rutas, specs, fichas = [], {}, []
    todo_ok = True
    for nombre, fn, rotulo in ACTOS:
        ruta = os.path.join(SONIDOS, nombre)
        if not solo_qc:
            fr, dur_total, espec, sala = fn(K)
            kw = dict(sala_mezcla=0.0, sala_cola=0.0)
            if sala:
                kw = dict(sala_mezcla=sala["sala_mezcla"], sala_cola=sala["sala_cola"],
                          **{k: v for k, v in sala.items() if k in ("t60", "predelay", "oscuridad", "bloques")})
            ficha = fr.exportar(ruta, **kw)
            fichas.append({"archivo": nombre, "rotulo": rotulo, **{k: v for k, v in ficha.items() if k != "marcas"}, "marcas": ficha["marcas"]})
        espec = dict(espec or {})
        espec.setdefault("duracion", dur_total)
        espec.setdefault("tol_duracion", 0.15)
        r = F.qc_sonido(ruta, espec)
        m = r["medidas"]
        todo_ok = todo_ok and r["ok"]
        print("%s %-20s %s · %.2f s · pico %.2f dB · rms %.2f dB · cresta %.1f dB · ataque %.1f ms · centroides %d→%d Hz · agudos %.3f · tono puro %s" % (
            "✔" if r["ok"] else "✘", nombre, rotulo, m["duracion"], m["pico_db"], m["rms_db"], m["cresta_db"], m["ataque_s"] * 1000,
            m["centroide_inicial_hz"], m["centroide_final_hz"], m["agudos_ratio"], m["tono_puro_db"]))
        for f_ in r["fallos"]:
            print("    ✘ " + f_)
        for f_ in r["avisos"]:
            print("    ⚠ " + f_)
        for ac in r["actos"]:
            print("    %s acto %-10s t=%6.3f s %s" % ("✔" if ac["ok"] else "✘", ac["etiqueta"], ac["t"], ("subida %.4f" % ac["subida"]) if "subida" in ac else ("crece %.4f · tendencia %.2f" % (ac["crece"], ac["tendencia"]))))
        rutas.append(ruta)
    if not solo_qc:
        F.hoja_espectrogramas(rutas, HOJA, "La Gigante Roja — los seis actos (v6.189)", cols=2)
        with open(os.path.join(AQUI, "sonidos_gigante_v6189.json"), "w", encoding="utf-8") as f:
            json.dump({"linea_de_tiempo": L, "archivos": fichas}, f, ensure_ascii=False, indent=1)
        from PIL import Image
        im = Image.open(HOJA).convert("L")
        h = im.histogram()
        print("hoja: %s %s · no-blanco %.3f" % (os.path.relpath(HOJA), im.size, 1 - h[255] / sum(h)))
    print("VEREDICTO SONIDOS GIGANTE: %s" % ("✔ los seis en verde" if todo_ok else "✘ hay fallos"))
    return 0 if todo_ok else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
