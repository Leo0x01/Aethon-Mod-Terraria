#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
=============================================================================
 detector_lengua_v6191.py — EL DETECTOR DE LENGÜETA Y ÓRGANO (motor de música
 v6.191 · la mejora 0 de la herramienta)
=============================================================================
 LA LETRA (v6.191, N4): «lo que la hace chillona es eso que tiene a medias
 un acordeón u órgano muy molesto, así que borra esa banda sonora y crea una
 nueva, pero antes mejora la herramienta de creación de música».

 QUÉ MIDE — sobre el AUDIO EXPORTADO (nunca la señal interna), por sección,
 la ESTÁTICA que distingue una lengüeta o un órgano de una orquesta. Los
 parciales se SIGUEN bin a bin (±1 bin, con su frecuencia instantánea
 absoluta): medir en un bin fijo revienta cuando el pico salta de bin.

   · PAREJAS DE LENGÜETA: dos parciales que viven juntos ≥ 0,8 s, separados
     0,25–2,5 % (4–43 cents), de nivel parecido (≤ 8 dB) y con la MISMA
     deriva (su distancia en cents no cambia más de 6: se mueven JUNTOS). Es
     el musette del acordeón.
   · EL RACIMO (batido proporcional): una nota cuyos armónicos 3…16 LATEN.
     Una pila de lengüetas desafinadas Δf produce en cada armónico m un
     batido de AMPLITUD a f_batido(m) = m·Δf — la tasa crece con el número
     de armónico. Se mide la envolvente de potencia de cada banda armónica
     (ventana corta), debe hundirse ≥ 50 %, ser periódica (autocorrelación
     ≥ 0,6 en 1,4–29 Hz) y ≥ 6 armónicos deben batir a la MISMA tasa básica
     (±15 %). Tiene o no tenga vibrato la pila (el vibrato común no mueve la
     energía de banda: es FM, no AM). Un acorde se queda en ≤ 5.
   · ARMÓNICOS DE ÓRGANO: ≥ 3 parciales quietos (frecuencia ±1,5 cents, nivel ±6 dB
     y SIN apagarse ni crecer — deriva ≤ 3 dB en la ventana —, durante ≥ 0,8 s,
     vivos el 80 % de la ventana) en relación armónica con una referencia
     (2f…12f ± 1,5 %) y SIN vibrato (su frecuencia instantánea en la ventana corta
     de 93 ms no se mueve ±4 cents). Es el sostén del órgano. La deriva separa el
     arpa y la campana (que decaen) del órgano (que se sostiene).

 Un instrumento de verdad VIBRA: la ventana corta sigue su frecuencia
 instantánea (±0,3–0,5 % = 5–9 cents) → nunca cuenta como órgano. El ritmo no
 engaña al detector: mide espectro quieto, no envolvente (un ostinato en
 corcheas es un control NEGATIVO obligatorio).

 HASTA DÓNDE LLEGA (medido, no supuesto): el detector NO DESMEZCLA. En la
 mezcla completa de la v6.190 sale VERDE en sus cinco secciones, porque el
 ostinato de cuerdas se sienta encima de la familia armónica del órgano y
 ningún parcial queda quieto. En cambio el ÓRGANO REAL de la v6.190 con su
 partitura de verdad (aislado al renderizar: control_positivo_v6190_v6191)
 sale ROJO (11 armónicos, 7 % de los frames en sujeto épico y clímax); y en
 el banco «meta» vuelve a VERDE porque las sierras sub-octava de los
 metales cubren TODA la familia f/4 con su vibrato. Por eso:
   1) la prueba positiva es el órgano real aislado (no la mezcla);
   2) la garantía de la banda nueva es el VETO DE FAMILIAS del motor
      (motor_musica_v6191: sin lengüeta, sin órgano, sin pilas de sierra ni
      ondas cuadradas; vibrato antes de 0,25 s en toda voz que se sostenga);
   3) el detector se exige VERDE en la mezcla Y EN CADA BANCO por separado.

 ES UNA MEDIDA DE SÍNTOMAS, no un oráculo.

 USO:
   python3 tools/detector_lengua_v6191.py --autoprueba
   python3 tools/detector_lengua_v6191.py --ogg AethonMod/Music/AethonSellado.ogg \
          [--json tools/musica_aethonsellado_v6191.json] [--informe salida.json]
=============================================================================
"""
import os, sys, json, argparse
import numpy as np
from scipy import ndimage as ndi

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
from forja_sonido_v6189 import (SR, seno, sierra, adsr, pasa_banda, pasa_bajos, pasa_altos, tanh,
                                ruido_blanco, decodificar)

# ── LOS UMBRALES (calibrados con los controles de --autoprueba) ────────────
FMIN, FMAX = 100.0, 6000.0      # donde viven la lengüeta y el órgano (el sub-drón queda fuera)
PAREJA_FMAX = 3500.0            # más arriba los armónicos 40 y 41 ya caen dentro del 2,5 %
NL, HL = 8192, 1024             # la ventana LARGA: 186 ms — separa parciales (5,4 Hz por bin)
NC, HC = 4096, 512              # la ventana CORTA: 93 ms — sigue el vibrato (10,8 Hz por bin)
VENTANA_S = 0.8                 # cuánto debe vivir todo para contar
TOL_CENTS = 1.5                 # lo quieto en frecuencia: ±1,5 cents. La ventana larga (186 ms)
                                # promedia un vibrato de 5 Hz: ±6 cents se miden como ~6,6 de rango
QUIETO_DB = 6.0                 # lo quieto en nivel: ±6 dB (otro instrumento se sienta encima
                                # del parcial en la mezcla real y lo hace oscilar)
DERIVA_DB = 3.0                 # y además no se apaga ni crece: cambia ≤ 3 dB dentro de la ventana
VIBRA_CENTS = 4.0               # la ventana corta (93 ms) sigue el vibrato: si la frecuencia se
                                # mueve más de ±4 cents (rango > 8), VIBRA
PAREJA_SEP = 0.025              # separación máxima de la pareja (2,5 %)
PAREJA_DB = 8.0                 # diferencia máxima de nivel entre las dos
PAREJA_DERIVA_CENTS = 3.0       # la distancia entre las dos no cambia más de 6 cents (dos voces
                                # con vibrato independiente se separan y se juntan ±10)
PAREJA_NIVEL_DB = 8.0           # cada miembro puede ondular (el vibrado barre los bins)
RACIMO_ARMONICOS = 6            # armónicos que baten a tasa proporcional a m: el racimo de lengüeta
                                # (los positivos llegan a 7–14; un acorde donde sus notas coinciden se queda en 5)
RACIMO_HUNDIMIENTO = 0.5        # la envolvente de la banda se hunde ≥ 50 % de su media en la ventana
RACIMO_PERIODICIDAD = 0.6       # autocorrelación de esa envolvente ≥ 0,6 en 1,4–29 Hz
RACIMO_TOLERANCIA = 0.15        # «proporcional»: f_batido(m)/m igual en todos, ±15 %
N_PAREJAS, N_ARMONICOS = 2, 3
FRACCION_MIN = 0.05             # al menos el 5 % de los frames de la sección
PISO_DB = 45.0                  # un parcial 45 dB bajo el máximo de la sección no existe
TOL_ARMONICO = 0.015            # la relación armónica: 2f…12f ± 1,5 %

SECCIONES_V6190 = [("intro_ominosa", 0, 12.5), ("sujeto_epico", 12.5, 32.5),
                   ("desarrollo_oscuro", 32.5, 60), ("climax_epico", 60, 80), ("final_vacio", 80, 90)]


def _mono(seg):
    """El mono con el paso-alto de 30 Hz del master: la continua de un control
    crudo (o de una pista sin limpiar) no puede cegar el piso relativo."""
    seg = np.asarray(seg, dtype=np.float64)
    x = seg.mean(axis=1) if seg.ndim == 2 else seg
    return pasa_altos(x, 30.0, 2, bidireccional=True)


def _stft(mono, N, H, kmax, por_bloque=128):
    """El STFT con su frecuencia instantánea (phase vocoder): (Mdb, C, PK, t_centro).
    C = desvío de la frecuencia instantánea respecto al centro del bin, en cents."""
    idx = np.arange(0, len(mono) - N + 1, H)
    F = len(idx)
    win = np.hanning(N)
    k = np.arange(kmax, dtype=np.float64)
    fk = k * SR / N
    Mdb = np.zeros((F, kmax), np.float32)
    C = np.zeros((F, kmax), np.float32)
    PK = np.zeros((F, kmax), bool)
    prev = None
    giro = np.exp(-2j * np.pi * np.arange(kmax) * H / N)     # el avance de fase del CENTRO del bin en un salto
    for c0 in range(0, F, por_bloque):
        ii = idx[c0:c0 + por_bloque]
        X = np.fft.rfft(np.stack([mono[i:i + N] for i in ii]) * win, axis=1)[:, :kmax]
        mag, phi = np.abs(X), np.angle(X)
        Mdb[c0:c0 + len(ii)] = 20.0 * np.log10(mag + 1e-9)
        dd = np.empty_like(phi)
        if prev is None:
            dd[0] = 0.0
        else:
            dd[0] = np.angle(X[0] * np.conj(prev) * giro)
        if len(ii) > 1:
            dd[1:] = np.angle(X[1:] * np.conj(X[:-1]) * giro[None, :])
        # frecuencia instantánea = centro del bin + (avance de fase − el del centro) · SR/(2π·H)
        finst = fk[None, :] + dd * SR / (2.0 * np.pi * H)
        C[c0:c0 + len(ii)] = 1200.0 * np.log2(np.maximum(finst, 1.0) / (fk[None, :] + 1e-9))
        pk = np.zeros_like(PK[:len(ii)])
        pk[:, 1:-1] = (mag[:, 1:-1] > mag[:, :-2]) & (mag[:, 1:-1] >= mag[:, 2:])
        PK[c0:c0 + len(ii)] = pk
        prev = phi[-1]
    if F > 1:
        C[0] = C[1]
    return Mdb, C, PK, (idx + N / 2.0) / SR


def _rango(x, W):
    """Máximo menos mínimo de `x` a lo largo del tiempo en una ventana centrada de W frames.
    (Los máximos/mínimos de scipy ignoran NaN; el aviso de «invalid value» de una
    referencia con huecos NaN se apaga aquí, donde se sabe que es inocuo.)"""
    with np.errstate(invalid="ignore"):
        return (ndi.maximum_filter1d(x, W, axis=0, mode="nearest")
                - ndi.minimum_filter1d(x, W, axis=0, mode="nearest"))


def _deriva(x, W):
    """Cuánto cambia el nivel DENTRO de la ventana: media del último cuarto menos media
    del primero. Un arpa o una campana se APAGAN (deriva negativa constante); el órgano
    se sostiene (deriva ~0 aunque tiemble). Un rango pequeño no los distingue: la deriva sí."""
    q = max(3, W // 4)
    m = ndi.uniform_filter1d(x, q, axis=0, mode="nearest")
    k = max(1, (W - q) // 2)
    arriba = np.concatenate([m[k:], np.repeat(m[-1:], k, axis=0)], axis=0)
    abajo = np.concatenate([np.repeat(m[:1], k, axis=0), m[:-k]], axis=0)
    return arriba - abajo


def _racimos(t, Mdb, vivo, ref, ref_v, Wl, Mc, tc):
    """El racimo, frame a frame: (racimo_n, racimo_s) = cuántos armónicos de UNA
    nota laten a una tasa PROPORCIONAL al número de armónico, y esa tasa base (Hz).

    POR QUÉ LA AMPLITUD Y NO LOS PICOS: a la resolución de la ventana larga un
    tono CON VIBRATO ya es un racimo (sus bandas laterales de FM, ±5 Hz ≈ 1 bin,
    se resuelven como picos separados a la misma distancia relativa en todos sus
    armónicos). Lo que la lengüeta hace y el vibrato no es BATIR: varias voces
    desafinadas a la misma nota suman y restan en la banda de CADA armónico, a
    una tasa f_batido(m) = m·Δf. El vibrato es FM: la energía de la banda no se
    mueve. Un acorde sostenido bate también, pero solo donde sus notas coinciden
    (3–4 armónicos) y a una tasa que deambula con la diferencia de vibratos. Un
    ostinato bate en todos los armónicos a la MISMA tasa (no proporcional a m).

    Una fundamental manda en su frame (100–520 Hz, a ≤ 30 dB del máximo); su
    armónico m ocupa la banda m·f0 ± 3 % de la ventana corta (93 ms, salto 11,6
    ms). En la ventana de 0,8 s la envolvente de la banda debe hundirse al menos
    la mitad de su media, ser periódica (autocorrelación ≥ 0,6 en 1,4–29 Hz) y
    los dos mejores picos de esa autocorrelación dan las tasas candidatas."""
    F, kmax = Mdb.shape
    k0min, k0max = max(2, int(FMIN * NL / SR) - 1), int(520.0 * NL / SR)
    h = Wl // 2
    # la potencia acumulada por bin de la ventana corta: una banda es una resta
    P = np.cumsum(10.0 ** (Mc.astype(np.float64) / 10.0), axis=1)
    P = np.concatenate([np.zeros((len(tc), 1)), P], axis=1)
    bin_c = SR / NC
    dt = HC / SR
    lags = np.arange(max(2, int(1.0 / (29.0 * dt))), int(1.0 / (1.4 * dt)) + 1)
    racimo_n = np.zeros(F, np.int32)
    racimo_s = np.full(F, np.nan)
    for fr in range(F):
        ks = np.nonzero(vivo[fr])[0]
        if len(ks) == 0:
            continue
        c0, c1 = int(np.searchsorted(tc, t[fr] - VENTANA_S / 2.0)), int(np.searchsorted(tc, t[fr] + VENTANA_S / 2.0))
        if c1 - c0 < 8:
            continue
        techo = float(Mdb[fr].max())
        mejor, mejor_q = 0, np.nan
        for k0 in ks[(ks >= k0min) & (ks <= k0max)]:
            if Mdb[fr, k0] < techo - 30.0:
                continue
            f0 = float(np.nanmedian(ref_v[max(0, fr - h):fr + h + 1, k0]))
            if not np.isfinite(f0):
                f0 = ref[fr, k0]
            if not (FMIN <= f0 <= 520.0):
                continue
            candidatos = []                              # por armónico: (m, [tasas/m de sus 2 picos])
            for m in range(3, 17):
                fm = m * f0
                if fm > FMAX:
                    break
                lo, hi = int(np.floor(fm * 0.97 / bin_c)), int(np.ceil(fm * 1.03 / bin_c))
                if hi >= P.shape[1]:
                    break
                e = P[c0:c1, hi] - P[c0:c1, lo]
                if not np.all(np.isfinite(e)) or e.mean() <= 1e-12:
                    continue
                e = e / e.mean()
                if e.max() - e.min() < RACIMO_HUNDIMIENTO:
                    continue
                x = e - 1.0
                ac = np.correlate(x, x, mode="full")[len(x) - 1:]
                ac = ac / (ac[0] + 1e-12)
                lg = lags[lags < len(ac)]          # al borde de la pista la ventana es más corta
                if len(lg) == 0:
                    continue
                r = ac[lg]
                tasas = 1.0 / (lg * dt)
                picos = [i for i in range(len(r)) if r[i] >= RACIMO_PERIODICIDAD
                         and (i == 0 or r[i] >= r[i - 1]) and (i == len(r) - 1 or r[i] >= r[i + 1])]
                if not picos:
                    continue
                picos = sorted(picos, key=lambda i: -r[i])[:2]
                candidatos.append((m, [tasas[i] / m for i in picos]))
            if len(candidatos) >= RACIMO_ARMONICOS:
                # la serie de batido: una tasa base q tal que f_batido(m) = m·q en ≥ 5 armónicos (±15 %)
                for q in np.unique(np.round(np.concatenate([c for _, c in candidatos]), 3)):
                    n = sum(any(abs(v - q) <= 0.15 * q for v in c) for _, c in candidatos)
                    if n > mejor:
                        mejor, mejor_q = n, float(q)
        racimo_n[fr], racimo_s[fr] = mejor, mejor_q
    return racimo_n, racimo_s


def _seguir(Mdb, C, N):
    """Sigue cada parcial por su vecindad (±1 bin): el bin más fuerte de las tres
    casillas, su nivel y su frecuencia ABSOLUTA (cents respecto al centro del bin
    central). Medir en un bin fijo explota cuando el pico salta al vecino — por
    vibrato, o porque otro instrumento se le sienta encima en la mezcla real."""
    F, kmax = Mdb.shape
    fk = np.arange(kmax) * SR / N
    vec = np.stack([Mdb[:, :-2], Mdb[:, 1:-1], Mdb[:, 2:]], axis=2)
    idx = vec.argmax(axis=2)                                   # (F, kmax−2) ∈ {0,1,2}
    lvl = np.take_along_axis(vec, idx[..., None], axis=2)[..., 0]
    kb = np.arange(1, kmax - 1)[None, :] + (idx - 1)
    vecC = np.stack([C[:, :-2], C[:, 1:-1], C[:, 2:]], axis=2)
    cts = np.take_along_axis(vecC, idx[..., None], axis=2)[..., 0]
    base = fk[1:kmax - 1].copy()
    base[0] = fk[1]                        # el bin 1 se mide contra sí mismo: sin log2(1/0)
    with np.errstate(divide="ignore"):     # el vecino más fuerte puede ser el bin 0 (0 Hz): rel = −inf
        rel = 1200.0 * np.log2((fk[kb] * 2.0 ** (cts / 1200.0)) / base[None, :])   # = «no quieto»; mismos valores, sin aviso
    return (np.pad(lvl, ((0, 0), (1, 1))).astype(np.float32),
            np.pad(rel, ((0, 0), (1, 1))).astype(np.float32))


def sosten(seg):
    """El mapa de lo quieto: por frame de la ventana larga (23 ms) cuántos parciales
    hay vivos, cuántas PAREJAS de lengüeta forman y cuántos ARMÓNICOS de órgano."""
    mono = _mono(seg)
    kmax = min(NL // 2, int(FMAX * NL / SR) + 3)
    kmin = max(2, int(FMIN * NL / SR) - 1)
    Mdb, C, PK, t = _stft(mono, NL, HL, kmax)
    F = len(t)
    k = np.arange(kmax)
    fk = k * SR / NL
    Wl = int(round(VENTANA_S * SR / HL)) | 1
    vivo = PK & (Mdb > float(Mdb.max()) - PISO_DB)
    vivo[:, :kmin] = False
    lvl, cts = _seguir(Mdb, C, NL)                 # el parcial seguido: nivel y frecuencia absoluta
    ref = fk * 2.0 ** (cts / 1200.0)
    ref_v = np.where(vivo, ref, np.nan)
    # vivo en ≥ 80 % de la ventana (un 100 % exiguo se cae con cualquier colisión)
    queda = ndi.uniform_filter1d(vivo.astype(np.float32), Wl, axis=0, mode="nearest") >= 0.8
    # ── LO QUIETO: frecuencia y nivel no se mueven (el nivel admite ±6 dB: el ostinato
    #    de la mezcla real se sienta encima del órgano y lo hace oscilar) NI SE APAGAN
    #    (deriva ≤ 3 dB por ventana: un tono que decae es un arpa, no un órgano) ──
    quieto = (queda & (_rango(cts, Wl) <= 2.0 * TOL_CENTS) & (_rango(lvl, Wl) <= 2.0 * QUIETO_DB)
              & (np.abs(_deriva(lvl, Wl)) <= DERIVA_DB))
    # ── EL VIBRATO (la ventana corta): la frecuencia instantánea del parcial se mueve ──
    kcmax = min(NC // 2, int(FMAX * NC / SR) + 3)
    Mc, Cc, _, tc = _stft(mono, NC, HC, kcmax)
    Wc = int(round(VENTANA_S * SR / HC)) | 1
    _, cts_c = _seguir(Mc, Cc, NC)
    rango_corto = _rango(cts_c, Wc)                # (frames cortos, bins cortos)
    fc_idx = np.clip(np.round((t - VENTANA_S / 2.0 - (NC / 2.0) / SR) * SR / HC).astype(int) + Wc // 2,
                     0, len(tc) - 1)
    kc = np.clip(np.round(k * (NC / NL)).astype(int), 1, kcmax - 2)
    vibra = rango_corto[fc_idx][:, kc] > 2.0 * VIBRA_CENTS
    # ── LAS PAREJAS: dos vivos con la misma deriva ──
    vivo_par = queda & (_rango(lvl, Wl) <= 2.0 * PAREJA_NIVEL_DB)
    kpar = int(PAREJA_FMAX * NL / SR) + 1
    parejas = np.zeros(F, np.int32)
    dmax = int(kpar * PAREJA_SEP) + 1
    for dlt in range(1, dmax + 1):
        if dlt >= kpar:
            break
        juntos = vivo_par[:, :kpar - dlt] & vivo_par[:, dlt:kpar]
        if not juntos.any():
            continue
        val = (dlt <= k[:kpar - dlt] * PAREJA_SEP + 1e-9)
        deriva = _rango(cts[:, dlt:kpar] - cts[:, :kpar - dlt], Wl) <= 2.0 * PAREJA_DERIVA_CENTS
        nivel = np.abs(lvl[:, dlt:kpar] - lvl[:, :kpar - dlt]) <= PAREJA_DB
        parejas += (juntos & val[None, :] & deriva & nivel).sum(axis=1)
    # ── EL RACIMO DE LENGÜETA: los armónicos de UNA nota baten a tasa proporcional
    #    a m (f_batido(m) = m·Δf) durante la ventana: las voces desafinadas se
    #    mueven JUNTAS; el vibrato, que es FM, no mueve la energía de la banda ──
    racimo_n, racimo_s = _racimos(t, Mdb, vivo, ref, ref_v, Wl, Mc, tc)
    racimo = racimo_n >= RACIMO_ARMONICOS
    # ── LOS ARMÓNICOS DE ÓRGANO: quietos, SIN vibrato, en relación armónica ──
    organo_est = quieto & ~vibra
    estables = int(quieto.sum(axis=1).max() + 0.5) if F else 0
    armonicos = np.zeros(F, np.int32)
    for fr in np.nonzero(organo_est.sum(axis=1) >= N_ARMONICOS)[0]:
        j = np.nonzero(organo_est[fr])[0]
        fref = ref[fr, j]
        mejor = 0
        # la referencia puede ser un sub-armónico (la quinta 1,5f del órgano es la serie de f/2)
        for f0 in np.concatenate([fref, fref / 2.0, fref / 3.0]):
            if f0 < FMIN / 3.0:
                continue
            m = fref / f0
            ent = np.maximum(np.round(m), 1.0)
            n = int(((np.abs(m / ent - 1.0) <= TOL_ARMONICO) & (np.round(m) >= 2.0) & (np.round(m) <= 12.0)).sum())
            mejor = max(mejor, n)
        armonicos[fr] = mejor
    return dict(t=t, estables=quieto.sum(axis=1).astype(np.int32), parejas=parejas,
                racimos=racimo_n.astype(np.int32),
                armonicos=armonicos, organo_estables=organo_est.sum(axis=1).astype(np.int32),
                frames=F, max_estables=estables)


def analizar(x, secciones):
    """El veredicto por sección y el de la pista: (rojo, [informes])."""
    st = sosten(x)
    out = []
    for nombre, t0, t1 in secciones:
        m = (st["t"] >= t0) & (st["t"] < t1)
        if not m.any():
            continue
        par, arm, rac = st["parejas"][m], st["armonicos"][m], st["racimos"][m]
        f_par, f_arm = float((par >= N_PAREJAS).mean()), float((arm >= N_ARMONICOS).mean())
        f_rac = float((rac >= RACIMO_ARMONICOS).mean())
        lenguet, organo = (f_par >= FRACCION_MIN) or (f_rac >= FRACCION_MIN), f_arm >= FRACCION_MIN
        out.append(dict(nombre=nombre, t_inicio=t0, t_fin=t1, frames=int(m.sum()),
                        estables_max=int(st["estables"][m].max()),
                        parejas_max=int(par.max()), parejas_fraccion=round(f_par, 4),
                        racimos_max=int(rac.max()), racimos_fraccion=round(f_rac, 4),
                        armonicos_max=int(arm.max()), armonicos_fraccion=round(f_arm, 4),
                        lenguet=lenguet, organo=organo,
                        veredicto="ROJO" if (lenguet or organo) else "VERDE"))
    return any(o["veredicto"] == "ROJO" for o in out), out


def imprimir(titulo, rojo, out):
    print(f"\n■ {titulo} → {'ROJO (hay lengüeta/órgano estático)' if rojo else 'VERDE (no hay estática de lengüeta ni órgano)'}")
    print("  sección               quietos  parejas (fracción)  racimos (fracción)  armónicos (fracción)  veredicto")
    for o in out:
        print(f"  {o['nombre']:20s} {o['estables_max']:6d}   {o['parejas_max']:3d} ({o['parejas_fraccion']:6.1%})       "
              f"{o['racimos_max']:3d} ({o['racimos_fraccion']:6.1%})        "
              f"{o['armonicos_max']:3d} ({o['armonicos_fraccion']:6.1%})        {o['veredicto']}")
    return rojo, out


# ══════════════════════════ LOS CONTROLES (la Forja) ════════════════════════
def _norm(x):
    return x / (np.abs(x).max() + 1e-12)


def _st(x):
    return np.stack([x, x], axis=1)


def acordeon_sintetico(f=330.0, dur=3.0):
    """El musette: dos lengüetas a ±0,4 % (la receta que el dueño no quiere)."""
    n = int(dur * SR); t = np.arange(n) / SR
    x = sierra(f * 1.004, t, 0.1) + sierra(f * 0.996, t, 0.5) + 0.6 * sierra(f, t, 0.3)
    x = 0.5 * pasa_bajos(x, 5200) + 0.5 * pasa_banda(x, 500, 3000)
    return _st(_norm(x * adsr(n, 0.03, 0.1, 0.9, 0.1)))


def pila_desafinada(f=220.0, dur=2.5, vibrato=True):
    """EL «METAL» DE LA v6.190: 4 sierras a −0,4/−0,15/+0,15/+0,4 % con vibrato común tardío."""
    n = int(dur * SR); t = np.arange(n) / SR
    vib = 1 + 0.0035 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.35) / 0.3, 0, 1) if vibrato else 1.0
    x = sum(sierra(f * (1.0 + d) * vib, t, ph) for d, ph in zip((-0.004, -0.0015, 0.0015, 0.004), (0.1, 0.5, 0.3, 0.8))) / 4.0
    x = pasa_bajos(tanh(x, 1.6), 2600)
    return _st(_norm(x * adsr(n, 0.045, 0.12, 0.82, 0.14)))


def organo_sintetico(f=110.0, dur=3.0):
    """EL ÓRGANO DE LA v6.190: senos en octavas y quintas, trémolo del 10 %, sin vibrato."""
    n = int(dur * SR); t = np.arange(n) / SR
    x = seno(f, t) + 0.6 * seno(2 * f, t) + 0.45 * seno(3 * f, t) + 0.4 * seno(1.5 * f, t) + 0.3 * seno(4 * f, t)
    trem = 0.9 + 0.1 * np.sin(2 * np.pi * 5.0 * t)
    return _st(_norm(x * trem * adsr(n, 0.05, 0.1, 0.9, 0.1)))


def cuerda_vibrato(f=330.0, dur=3.0, ataque=0.12, retardo=0.2, rampa=0.25):
    """El arco de la casa: UNA sierra, vibrato ±0,35 % desde `retardo` s, ruido de arco."""
    n = int(dur * SR); t = np.arange(n) / SR
    vib = 1 + 0.0035 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - retardo) / rampa, 0, 1)
    x = sierra(f * vib, t, 0.2) + 0.25 * sierra(2 * f * vib, t, 0.7)
    x = pasa_bajos(x, 4500) + 0.06 * pasa_banda(ruido_blanco(n, np.random.default_rng(3)), 1500, 4200)
    return _st(_norm(x * adsr(n, ataque, 0.2, 0.85, 0.2)))


def metal_camara(f=220.0, dur=3.0):
    """El metal de cámara: scoop de −45 cents, filtro que se abre, vibrato tardío ±0,3 %."""
    n = int(dur * SR); t = np.arange(n) / SR
    cents = -45.0 * np.exp(-t / 0.05)
    fr = f * 2.0 ** (cents / 1200.0) * (1 + 0.003 * np.sin(2 * np.pi * 4.8 * t) * np.clip((t - 0.35) / 0.3, 0, 1))
    env = adsr(n, 0.04, 0.12, 0.9, 0.15)
    x = pasa_bajos(tanh(sierra(fr, t, 0.4), 1.5), 3000)
    return _st(_norm(x * env))


def arpa(f=440.0, dur=3.0):
    """El arpa: 10 armónicos exactos que decaen (los agudos primero)."""
    n = int(dur * SR); t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * k * t) / k ** 1.3 * np.exp(-t / (0.9 / k)) for k in range(1, 11))
    return _st(_norm(x * adsr(n, 0.002, 0.0, 1.0, 0.05)))


def ostinato(f=330.0, dur=6.0):
    """El control del RITMO: la cuerda re-atacada en corcheas a 100 BPM (0,3 s por
    nota, el vibrato entra enseguida) — el ritmo no es batido de lengüeta."""
    n = int(dur * SR); paso = 0.3
    y = np.zeros(n); t0 = 0.0
    while t0 < dur - 0.05:
        x = cuerda_vibrato(f, 0.27, ataque=0.01, retardo=0.03, rampa=0.08)[:, 0]
        i0 = int(t0 * SR); i1 = min(n, i0 + len(x)); y[i0:i1] += x[:i1 - i0] * 0.5
        t0 += paso
    return _st(_norm(y))


def vibrato_de_voz(n, g, prof=(0.003, 0.005), tasa=(4.6, 6.0)):
    """El vibrato de UNA voz de verdad: la fase integra una tasa que deambula
    ±6 % (ningún cantante es un LFO perfecto), la profundidad ondula ±20 % y
    el vibrato entra a los 0,10–0,25 s (REGLA DEL BANCO: ningún sostén pasa de
    0,25 s sin vibrato, o el detector lo lee como órgano). Devuelve el factor."""
    t = np.arange(n) / SR
    r = g.uniform(*tasa)
    fase = 2 * np.pi * np.cumsum(r * (1 + 0.06 * np.sin(2 * np.pi * g.uniform(0.11, 0.33) * t + g.uniform(0, 6.3)))) / SR
    profundidad = g.uniform(*prof) * (1 + 0.2 * np.sin(2 * np.pi * g.uniform(0.5, 0.9) * t + g.uniform(0, 6.3)))
    return 1 + profundidad * np.sin(fase) * np.clip((t - g.uniform(0.10, 0.25)) / 0.3, 0, 1)


def coro_vibrato(notas=(220.0, 277.18, 329.63), dur=4.0, unisono=False):
    """El coro de la casa: UNA voz por nota, cada una con su vibrato propio; el
    ancho viene del movimiento y de las octavas (que se funden con los armónicos
    pares: no parten nada). Con `unisono=True` dobla cada nota a la misma altura
    con vibratos independientes: también es VERDE (su batido es irregular, no
    la serie f_batido(m) = m·Δf), pero la casa no lo escribe: suena a barritado."""
    n = int(dur * SR); t = np.arange(n) / SR
    g = np.random.default_rng(7)
    x = np.zeros(n)
    for f in notas:
        for v in range(2 if unisono else 1):
            x += sierra(f * vibrato_de_voz(n, g), t, g.uniform(0, 1))
    x = 0.5 * pasa_bajos(x, 900) + 1.5 * pasa_banda(x, 600, 1200) + 0.6 * pasa_banda(x, 2400, 3200)
    return _st(_norm(tanh(x / (2 * len(notas)), 1.3) * adsr(n, 0.3, 0.2, 0.9, 0.4)))


CONTROLES = [  # (nombre,_constructor,esperado)
    ("acordeón sintético (musette ±0,4 %)", acordeon_sintetico, "ROJO"),
    ("pila desafinada v6.190 con vibrato (el «metal»)", pila_desafinada, "ROJO"),
    ("pila desafinada SIN vibrato", lambda: pila_desafinada(vibrato=False), "ROJO"),
    ("órgano sintético (senos + trémolo, sin vibrato)", organo_sintetico, "ROJO"),
    ("unísono de 2 voces con vibrato independiente (barritado irregular)", lambda: coro_vibrato(unisono=True), "VERDE"),
    ("cuerda con vibrato (el arco de la casa)", cuerda_vibrato, "VERDE"),
    ("metal de cámara (scoop + vibrato tardío)", metal_camara, "VERDE"),
    ("arpa (armónicos que decaen)", arpa, "VERDE"),
    ("ostinato en corcheas (el control del RITMO)", ostinato, "VERDE"),
    ("coro de la casa (una voz por nota, vibrato propio, sin unísonos)", coro_vibrato, "VERDE"),
]


def autoprueba():
    print("AUTOPRUEBA DEL DETECTOR DE LENGÜETA Y ÓRGANO ·", len(CONTROLES), "controles · "
          f"ventana {VENTANA_S} s · quieta ±{TOL_CENTS} cents/±{QUIETO_DB} dB · vibra >{VIBRA_CENTS} cents")
    ok = 0
    for nombre, ctor, esperado in CONTROLES:
        rojo, out = analizar(ctor(), [("todo", 0.0, 1e9)])
        imprimir(nombre, rojo, out)
        ok += ("ROJO" if rojo else "VERDE") == esperado
    print(f"\nAUTOPRUEBA DEL DETECTOR: {'✔' if ok == len(CONTROLES) else '✘'} {ok}/{len(CONTROLES)}")
    return ok == len(CONTROLES)


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument("--autoprueba", action="store_true")
    ap.add_argument("--ogg", default=None)
    ap.add_argument("--json", default=os.path.join(AQUI, "musica_aethonsellado_v6191.json"),
                    help="el JSON de la pista (sus `secciones`); si no existe, las 5 de la v6.190")
    ap.add_argument("--informe", default=None)
    a = ap.parse_args(argv)
    if a.autoprueba:
        sys.exit(0 if autoprueba() else 1)
    if not a.ogg:
        ap.error("falta --ogg (o --autoprueba)")
    secciones = SECCIONES_V6190
    if os.path.exists(a.json):
        with open(a.json, encoding="utf-8") as fh:
            doc = json.load(fh)
        if "secciones" in doc:
            secciones = [(s["nombre"], s["t_inicio"], s["t_fin"]) for s in doc["secciones"]]
    print(f"DETECTOR DE LENGÜETA Y ÓRGANO · {a.ogg} · {len(secciones)} secciones")
    x = decodificar(a.ogg)
    rojo, out = analizar(x, secciones)
    imprimir(os.path.basename(a.ogg), rojo, out)
    if a.informe:
        with open(a.informe, "w", encoding="utf-8") as fh:
            json.dump(dict(archivo=a.ogg, rojo=rojo, secciones=out), fh, ensure_ascii=False, indent=1)
        print("  informe:", a.informe)
    print("VEREDICTO DETECTOR: " + ("ROJO" if rojo else "VERDE"))
    sys.exit(1 if rojo else 0)


if __name__ == "__main__":
    main()
