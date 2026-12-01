#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sonidos_sellado_v6189.py — LOS CINCO SONIDOS DEL JEFE AETHON SELLADO (v6.189).
#
# LA LETRA: «crear nuevos efectos de sonido solo para él» — el jefe Aethon
# Sellado: el grimorio sellado (ojos sellados, prismas, bruma, vacío). Los .cs
# que los usan los escriben OTROS agentes con ESTOS nombres fijos:
#   AethonMod/Content/Sounds/Sellado_Telegrafo.wav   (0,60 s) el sello se agrieta
#   AethonMod/Content/Sounds/Sellado_Latigazo.wav    (0,25 s) el látigo de sombra
#   AethonMod/Content/Sounds/Sellado_Implosion.wav   (1,20 s) la esclava implode
#   AethonMod/Content/Sounds/Sellado_Fase.wav        (1,50 s) el cambio de fase
#   AethonMod/Content/Sounds/Sellado_Rayo.wav        (0,30 s) el rayo del sello
#
# Patrón de la casa (sonidos_gigante_v6189.py): síntesis con la Forja → sala →
# master → exportar → qc_sonido SOBRE EL ARCHIVO EXPORTADO → hoja de
# espectrogramas + verificación PIL → JSON de fichas.
#
#   python3 tools/sonidos_sellado_v6189.py     genera + QC + hoja + JSON + copias
import json
import os
import shutil
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import numpy as np
import forja_sonido_v6189 as F

SR = F.SR
SONIDOS = os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds")
HOJA = os.path.join(AQUI, "hoja_sonidos_sellado_v6189.png")
JSON_RUTA = os.path.join(AQUI, "sonidos_sellado_v6189.json")
DESTINO = "/home/z/my-project/download/T8_SonidosSellado"

# LA PUERTA DE CALIDAD común (la letra): duración ±0,05 s · pico −14…−6 dBFS ·
# tono_puro 26 (sin pitidos) · agudos ≤ 0,08 · actos sincronizados donde aplique
BASE = dict(tol_duracion=0.05, pico_min_db=-14.0, pico_max_db=-6.0,
            tono_puro_db=26.0, max_agudos=0.08)


def clip01(x):
    return np.clip(x, 0.0, 1.0)


def expo(a, b, x):
    """Barrido exponencial de a → b sobre x∈[0,1]."""
    return a * (b / a) ** clip01(x)


# ════════════════════════════ LOS CINCO SONIDOS ════════════════════════════

def telegrafo():
    """EL SELLO SE AGRIETA (0,60 s): 3 golpes de madera grave a 0 / 0,18 / 0,36 s
    — cada golpe es un seno que cae de 180 a 70 Hz en 90 ms + la masa de ruido
    pardo corto — y de fondo la campana inharmónica del sello (520 Hz, índice
    1,41) más una bruma oscura que hace de piso (entre golpe y golpe jamás hay
    silencio). El «crac» seco de la madera lleva un pasa-altos SUAVE a 3 kHz y
    queda a −18 dB del golpe: madera que se resiente, SIN agudos fuertes. La
    campana muere pronto a propósito: sus parciales agudos (1040/2023 Hz) no
    llegan a 0,3 s y nunca pueden sonar como un pitido sostenido."""
    dur = 0.60
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA CAMPANA inharmónica del sello, de fondo
    campana = F.campana(520.0, t, 1.41, 0.11) * 0.14
    # LA BRUMA del vacío (piso oscuro)
    bruma = F.pasa_bajos(F.ruido_rosa(n, rng), 500.0, 2) * F.ventana(n, 0.0, 0.58, 0.08) * 0.012
    fr.mezclar(campana, 0.0, 1.0, 0.0, "campana")
    fr.mezclar(bruma, 0.0, 1.0)
    # LOS TRES GOLPES de madera (el sello cede: cada uno más grave y más flojo)
    for k, t0 in enumerate((0.0, 0.18, 0.36)):
        nk = int(0.15 * SR)
        tk = np.arange(nk) / SR
        g = (1.0, 0.94, 0.88)[k]
        cuerpo = F.seno(expo(180.0, 70.0, tk / 0.09), tk) * F.golpe(nk, 0.05, 0.0015)
        masa = F.pasa_bajos(F.ruido_pardo(nk, rng), 900.0, 2) * F.golpe(nk, 0.035, 0.001) * 0.55
        crac = F.pasa_altos(F.ruido_pardo(nk, rng), 3000.0, 1) * F.golpe(nk, 0.018, 0.0005) * 0.12
        fr.mezclar(cuerpo + masa + crac, t0, g, 0.0, "golpe%d" % (k + 1))
    espec = dict(BASE, duracion=0.60,
                 actos=[(0.0, "golpe1"), (0.18, "golpe2"), (0.36, "golpe3")],
                 descripcion="El sello se agrieta — 3 golpes de madera grave + campana inharmónica de fondo (v6.189)")
    return fr, espec, None, dict(techo_db=-10.0, fundido_out=0.03)


def latigazo():
    """EL LÁTIGO DE SOMBRA (0,25 s): ráfaga de ruido rosa pasa-banda que barre
    800→3000 Hz (filtro_variable), ataque de 8 ms y cuerpo rápido; la cola de
    120 ms es la sombra (rosa LP 700 que se hunde en la penumbra antes del
    final, para que el archivo muera de verdad) y un sub de 60 Hz le da peso."""
    dur = 0.25
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    fc = expo(800.0, 3000.0, t / 0.16)
    rafaga = F.filtro_variable(F.ruido_rosa(n, rng), "band", fc, octavas=0.8)
    rafaga = rafaga * F.golpe(n, 0.055, 0.008) * F.ventana(n, 0.0, 0.25, 0.05)
    cola = F.pasa_bajos(F.ruido_rosa(n, rng), 700.0, 2) * F.golpe(n, 0.12, 0.010) * F.ventana(n, 0.0, 0.25, 0.07) * 0.22
    sub = F.seno(60.0, t) * F.golpe(n, 0.05, 0.004) * 0.55
    fr.mezclar(rafaga, 0.0, 1.0, 0.0, "latigazo")
    fr.mezclar(cola, 0.0, 1.0)
    fr.mezclar(sub, 0.0, 1.0)
    espec = dict(BASE, duracion=0.25, actos=[(0.0, "latigazo")],
                 descripcion="El látigo de sombra — barrido 800→3000 Hz, ataque 8 ms, cola 120 ms + sub 60 Hz (v6.189)")
    return fr, espec, None, dict(techo_db=-8.0, fundido_out=0.03)


def implosion():
    """LA IMPLOSIÓN DE LA GIGANTE ESCLAVA (1,20 s = cuerpo 1,05 + sala 0,15):
    el sub se hunde de 120 a 30 Hz (glide de 0,4 s, luego se sostiene y se
    apaga), la bruma de ruido rosa LP 900 Hz crece y muere, y al final el
    «clac» de succión: aire filtrado que CRECE hacia el golpe (un clic filtrado
    invertido: envolvente de golpe al revés) y el golpe seco del vacío al
    cerrarse. Sala corta y oscura: el interior del grimorio."""
    cuerpo, cola = 1.05, 0.15
    fr = F.Forja(cuerpo, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL SUB que se hunde
    fsub = np.where(t < 0.4, expo(120.0, 30.0, t / 0.4), 30.0)
    sub = F.seno(fsub, t) * F.adsr(n, 0.05, 0.15, 0.5, 0.45)
    # LA BRUMA que crece y muere
    bruma = F.pasa_bajos(F.ruido_rosa(n, rng), 900.0, 4) * F.globo(n, 0.45, 0.42, 1.2) * 0.8
    fr.mezclar(sub, 0.0, 1.0, 0.0, "implosiona")
    fr.mezclar(bruma, 0.0, 1.0)
    # EL «CLAC» DE SUCCIÓN (clic filtrado invertido: crece hacia el golpe)
    t_clac = 0.92
    ns = int(0.09 * SR)
    ts = np.arange(ns) / SR
    succion = F.pasa_bajos(F.ruido_blanco(ns, rng), 2600.0, 2)
    succion = succion * np.exp((ts - 0.09) / 0.02) * F.ventana(ns, 0.0, 0.088, 0.01)
    nc = int(0.05 * SR)
    tc = np.arange(nc) / SR
    clac = F.pasa_bajos(F.ruido_blanco(nc, rng), 3000.0, 2) * F.golpe(nc, 0.014, 0.0008)
    clac = clac + 0.5 * F.seno(75.0, tc) * F.golpe(nc, 0.03, 0.001)
    fr.mezclar(succion, t_clac - 0.09, 0.5)
    fr.mezclar(clac, t_clac, 0.85, 0.0, "clac")
    espec = dict(BASE, duracion=1.20, actos=[(t_clac, "clac")],
                 descripcion="La gigante esclava implode — sub 120→30 Hz, bruma LP 900 que crece y muere, clac de succión (v6.189)")
    return fr, espec, dict(sala_mezcla=0.15, sala_cola=cola, t60=0.4, oscuridad=1400.0), dict(techo_db=-9.0, fundido_out=0.03)


def fase():
    """EL CAMBIO DE FASE (1,50 s = cuerpo 1,30 + sala 0,20): la campana grave
    inharmónica de 110 Hz del sello y el coro disonante — 3 sierras desafinadas
    ±0,6 % (107,35 / 108 / 108,65 Hz: baten contra el 110 de la campana)
    pasadas por formantes (banco de bandas 260–700 y 700–1500 Hz) y engrosadas
    con coro (L y R con retardos distintos). El coro SUBE 2 dB del segundo 0,8
    al 1,15 (la fase se impone) y se despide antes del cierre."""
    cuerpo, cola = 1.30, 0.20
    fr = F.Forja(cuerpo, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA CAMPANA grave del sello: EMERGE con el cambio de fase (fundido de
    # entrada de 0,12 s como el coro) — si arranca a plena amplitud, el paso
    # alto del master y la sala dejan un transitorio de asentamiento que el QC
    # lee como DC; un inicio suave es también el gesto correcto del sonido
    campana = F.campana(110.0, t, 1.41, 1.1) * F.ventana(n, 0.0, cuerpo, 0.25) * 0.9
    # EL CORO disonante: 3 sierras ±0,6 % → formantes → coro estéreo
    # (el borde grave del formante está en 50 Hz: un paso-banda que baja hasta
    # 10 Hz tarda cientos de ms en asentarse y deja deriva de media)
    f0 = 108.0
    sierras = (F.sierra(f0 * 0.994, t) + F.sierra(f0, t) + F.sierra(f0 * 1.006, t)) / 3.0
    bordes = [50.0, 260.0, 700.0, 1500.0, 2600.0, 22050.0]
    G = np.stack([np.full(n, g) for g in (0.55, 1.0, 0.8, 0.32, 0.0)], axis=0)
    formante = F.banco_bandas(sierras, bordes, G)
    izq = F.coro(formante, retardo_ms=18.0, profundidad=0.6, velocidad=0.35, mezcla=0.4)
    der = F.coro(formante, retardo_ms=23.0, profundidad=0.6, velocidad=0.31, mezcla=0.4)
    coro = np.stack([izq, der], axis=1)
    # la envolvente del coro: nace lento, SUBE 2 dB hacia el final y se despide
    env = F.ventana(n, 0.0, cuerpo, 0.14) ** 0.9
    sube = 1.0 + 0.259 * clip01((t - 0.80) / 0.35)   # ×1,259 = +2,0 dB
    fr.mezclar(campana, 0.0, 1.0, 0.0, "campana")
    fr.mezclar(coro * (env * sube)[:, None], 0.0, 0.5)
    espec = dict(BASE, duracion=1.50,
                 descripcion="El cambio de fase — campana 110 Hz inharmónica + coro disonante de 3 sierras ±0,6 % que sube 2 dB (v6.189)")
    return fr, espec, dict(sala_mezcla=0.15, sala_cola=cola, t60=0.7, oscuridad=2200.0), dict(techo_db=-12.0, fundido_out=0.03)


def rayo():
    """EL RAYO (0,30 s): un zap de sierra que cae de 1800 a 200 Hz tras un
    filtro variable que le sigue (el brillo se apaga con el tono) y el
    chasquido: ruido blanco pasa-banda centrado en 2 kHz, 60 ms. Una cola
    eléctrica grave se disipa antes del final del archivo."""
    dur = 0.30
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    fzap = expo(1800.0, 200.0, t / dur)
    zap = F.sierra(fzap, t) * F.golpe(n, 0.09, 0.001) * F.ventana(n, 0.0, dur, 0.05)
    zap = F.filtro_variable(zap, "low", np.minimum(fzap * 4.0, 6000.0))
    nc = int(0.06 * SR)
    chasquido = F.pasa_banda(F.ruido_blanco(nc, rng), 1400.0, 2800.0, 2) * F.golpe(nc, 0.02, 0.0008)
    cola = F.pasa_bajos(F.ruido_blanco(n, rng), 800.0, 2) * F.golpe(n, 0.10, 0.002) * F.ventana(n, 0.0, dur, 0.06) * 0.22
    fr.mezclar(zap, 0.0, 0.9, 0.0, "rayo")
    fr.mezclar(chasquido, 0.0, 0.8)
    fr.mezclar(cola, 0.0, 1.0)
    espec = dict(BASE, duracion=0.30, actos=[(0.0, "rayo")],
                 descripcion="El rayo del sello — zap de sierra 1800→200 Hz (filtro variable) + ruido blanco BP 2 kHz 60 ms (v6.189)")
    return fr, espec, None, dict(techo_db=-8.0, fundido_out=0.03)


ACTOS = [
    ("Sellado_Telegrafo.wav", telegrafo, "t = 0 · el sello se agrieta (3 golpes)"),
    ("Sellado_Latigazo.wav", latigazo, "el látigo de sombra"),
    ("Sellado_Implosion.wav", implosion, "la gigante esclava implode"),
    ("Sellado_Fase.wav", fase, "el cambio de fase"),
    ("Sellado_Rayo.wav", rayo, "el rayo del sello"),
]


# ════════════════════════════ MAIN ════════════════════════════
def main(argv):
    rutas, fichas = [], []
    todo_ok = True
    for nombre, fn, rotulo in ACTOS:
        ruta = os.path.join(SONIDOS, nombre)
        fr, espec, sala, master_kw = fn()
        kw = dict(sala_mezcla=0.0, sala_cola=0.0)
        if sala:
            kw = dict(sala_mezcla=sala["sala_mezcla"], sala_cola=sala["sala_cola"],
                      **{k: v for k, v in sala.items() if k in ("t60", "predelay", "oscuridad", "bloques")})
        ficha = fr.exportar(ruta, **dict(kw, **master_kw))
        r = F.qc_sonido(ruta, espec)
        m = r["medidas"]
        todo_ok = todo_ok and r["ok"]
        actos_txt = " ".join("%s t=%.3f" % (a["etiqueta"], a["t"]) for a in r["actos"]) if r["actos"] else "—"
        print("%s %-22s %s · %.3f s · pico %.2f dBFS · tono puro %s dB · agudos %.4f · actos: %s" % (
            "✔" if r["ok"] else "✘", nombre, rotulo, m["duracion"], m["pico_db"], m["tono_puro_db"], m["agudos_ratio"], actos_txt))
        for f_ in r["fallos"]:
            print("    ✘ " + f_)
        for f_ in r["avisos"]:
            print("    ⚠ " + f_)
        for ac in r["actos"]:
            print("    %s acto %-10s t=%6.3f s %s" % ("✔" if ac["ok"] else "✘", ac["etiqueta"], ac["t"],
                                                      ("subida %.4f" % ac["subida"]) if "subida" in ac else ("crece %.4f · tendencia %.2f" % (ac["crece"], ac["tendencia"]))))
        rutas.append(ruta)
        fichas.append({"archivo": nombre, "rotulo": rotulo, "espec": espec,
                       **{k: v for k, v in ficha.items() if k != "marcas"}, "marcas": ficha["marcas"],
                       "qc": {"ok": r["ok"], "fallos": r["fallos"], "medidas": m, "actos": r["actos"]}})

    # ─── LA HOJA de control + verificación PIL (no-blanco > 0,5) ───
    F.hoja_espectrogramas(rutas, HOJA, "Aethon Sellado — los cinco sonidos del jefe (v6.189)", cols=2)
    from PIL import Image
    im = Image.open(HOJA).convert("L")
    h = im.histogram()
    no_blanco = 1.0 - h[255] / float(sum(h))
    hoja_ok = im.size[0] > 0 and no_blanco > 0.5
    print("%s hoja: %s %s · no-blanco %.3f (> 0,5)" % ("✔" if hoja_ok else "✘", os.path.relpath(HOJA, os.path.join(AQUI, "..")), im.size, no_blanco))

    # ─── EL JSON de fichas ───
    with open(JSON_RUTA, "w", encoding="utf-8") as f:
        json.dump({"version": "v6.189", "jefe": "Aethon Sellado — el Grimorio Eterno",
                   "letra": "crear nuevos efectos de sonido solo para él",
                   "archivos": fichas, "hoja": {"png": HOJA, "tamano": list(im.size), "no_blanco": round(no_blanco, 4)}},
                  f, ensure_ascii=False, indent=1)

    # ─── LAS COPIAS para el dueño ───
    os.makedirs(DESTINO, exist_ok=True)
    for ruta in rutas:
        shutil.copy2(ruta, DESTINO)
    shutil.copy2(HOJA, DESTINO)
    print("copias: %s ← %d WAV + hoja" % (DESTINO, len(rutas)))

    todo = todo_ok and hoja_ok
    print("VEREDICTO SONIDOS SELLADO: %s" % ("✔ los cinco en verde" if todo else "✘ hay fallos"))
    return 0 if todo else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
