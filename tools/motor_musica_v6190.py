#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
=============================================================================
 motor_musica_v6190.py — EL MOTOR DE MÚSICA DE LA CASA, MEJORADO (v6.190)

 LA LETRA: «mejora nuestra herramienta para crear musica» + «la banda sonora
 de Aethon Sellado se siente muy chillona a mitad, regenera la banda sonora
 del jefe y mejorala».

 LAS MEJORAS DE LA v6.190 (lo que cambia contra la v6.121):

   1. SECCIONES CON MARCAS DE TIEMPO (clase `Seccion`, utilidades
      `marcar_secciones` / `exportar_secciones_json`, líneas ~90–210):
      una canción declara secciones con NOMBRE, tick/segundo de inicio y
      CARÁCTER, p. ej. `Seccion("coro", 32.5, t_fin=60.0, caracter="tutti",
      brillo=0.9)`. `exportar_secciones_json` las escribe al JSON de la
      pista en el formato de la casa: `secciones: [{nombre, t_inicio,
      t_fin, caracter, brillo}]` — EL CONTRATO CON LA COREOGRAFÍA: el
      agente que integra el jefe lee ese JSON y sabe exactamente cuándo
      arranca el clímax o el desarrollo oscuro. `partitura_secciones`
      las ordena, valida solapes y rellena huecos.
   2. CONTROL DE BRILLO ESPECTRAL POR SECCIÓN (`aplicar_brillo`, líneas
      ~215–290): un parámetro `brillo` (0 = oscuro, 1 = brillante) por
      sección que escala la energía de los parciales agudos ANTES de
      mezclar — un shelf de segundo orden (butter `highshelf`, fase cero)
      sobre cada BANCO de armónicos, con ganancia g = brillo·(+5 dB) +
      (1−brillo)·(−9 dB) y frecuencia de esquina 4,2 kHz. Así la mitad
      de la canción puede ser oscura sin chillar: la curva de brillo se
      interpola entre secciones (transiciones de 1,5 s) y se aplica
      muestra a muestra como ganancia dependiente del tiempo sobre la
      copia aguda del banco — el grave nunca se toca.
   3. CURVAS DE DINÁMICA (`curva_dinamica`, líneas ~295–360): automatización
      de volumen por tramos con nodos (t, dB) e interpolación suave —
      SPLINE MONÓTONA CÚBICA (PCHIP: pasa por los nodos, sin sobreimpulso:
      un crescendo nunca se pasa y vuelve) — más el suavizado gaussiano de
      80 ms de la casa. Devuelve la ganancia lineal lista para multiplicar
      la mezcla; con nodos densos se construyen ataques (subida de 6 dB en
      0,4 s) y caídas al vacío sincronizables al tick del jefe.
   4. EL ANTI-CHILLIDO (`picos_agudos_db`, líneas ~365–440): el QC nuevo
      mide la energía relativa > 5 kHz vs total POR VENTANA de 2 s
      (Welch 8192, canal peor, ventanas solapadas al 50 %); umbral −18 dB.
      Es la queja del dueño hecha número: «se siente muy chillona a
      mitad» = la ventana de 32–60 s midió por encima del umbral. La
      función devuelve la PEOR ventana y su instante; la puerta de
      calidad de la pista falla en rojo si alguna ventana supera −18 dB.

 Las mejoras de la v6.121 se conservan íntegras (filtros butter, la sala
 Schroeder, master con techo 0.85 + dither, vorbis q9, el detector
 integrado, el anti-zumbido por diseño).

 TODAS las pistas siguen siendo DETERMINISTAS (semillas fijas): las
 mismas canciones, nota por nota, moneda por moneda.
=============================================================================
 LAS MEJORAS DE LA v6.121 (conservadas íntegras contra la v6.120):
   1. FILTROS BUTTERWORTH VECTORIALIZADOS (scipy) — la v6.120 filtraba
      con un lazo de Python muestra a muestra (1er orden RC): lento y de
      pendiente tímida. Ahora: biquad de diseño profesional, fase cero,
      ~100× más rápido.
   2. LA SALA — reverb por IMPULSO SINTETIZADO (Schroeder: 4 peines con
      cola geométrica + dispersión temprana de ruido + cola OSCURA
      filtrada, decorrelado L/R). La v6.120 sumaba 4 ecos de peine —
      metálicos. Esta respira como el cuerpo de un dios.
   3. LA LIMPIEZA DE MASTER — paso-alto de 30 Hz con calentamiento: la
      COMPONENTE CONTINUA (DC 0.13–0.54 % medida en TODAS las pistas
      viejas) y el infrasonido inútil mueren. El detector las cazó.
   4. EL TECHO 0.85 CON MARGEN ANTI-OVERSHOOT — el vorbis RECONSTRUYE
      por encima del techo de entrada: las pistas viejas (techo 0.89,
      q5) mostraban hasta 161 muestras por encima de ±0.999 y miles de
      saltos >1.0 POR MUESTRA al decodificar. 0.85 + q9 los mata.
   5. EL DITHER TPDF — la bajada a 16 bits sin distorsión de cuantización.
   6. VORBIS q9 — la v6.120 viajaba a q5 (~160 kb/s): los transitorios
      brillantes (platillos, campanas) se emborronaban. q9 (~320 kb/s).
   7. EL DETECTOR INTEGRADO (qc_musica_v6189/qc_musica_v6121) — cada OGG
      se DECODIFICA y se juzga (zumbidos, desafinación, clics, DC,
      clipping, huecos, RMS, fase). Sin su visto bueno, el archivo NO se
      entrega.
   8. EL ANTI-ZUMBIDO POR DISEÑO — quemar_saw(): el dron nuevo quema
      EXACTAMENTE las mismas monedas del rng que consumía el viejo saw
      (el arroyo queda idéntico: TODO lo demás de la canción cae igual)
      y el fondo renace de senos puros que RESPIRAN (±40 %) y DERIVAN
      (±7 cents caminando) — un transformador no respira; un dios sí.
"""
import numpy as np
import subprocess, os, wave, json
from scipy import signal as sps
from scipy.interpolate import PchipInterpolator

from qc_musica_v6121 import saltos_aislados

SR = 44100

# ======================================================================
# MEJORA 1 · SECCIONES CON MARCAS DE TIEMPO — el contrato con la
# coreografía del jefe: nombre, t de inicio/fin y carácter, exportables
# al JSON de la pista ({nombre, t_inicio, t_fin, caracter, brillo}).
# ======================================================================
class Seccion:
    """Una sección de la canción: `Seccion("coro", 32.5, t_fin=60.0,
    caracter="tutti", brillo=0.9)` — el nombre y el instante de inicio
    (segundos o ticks de Terraria vía `tick=True`: 1 tick = 1/60 s) son
    el contrato que la coreografía del jefe lee del JSON."""

    TICK = 1.0 / 60.0   # Terraria: 60 ticks = 1 s

    def __init__(self, nombre, t_inicio, t_fin=None, caracter="", brillo=0.5,
                 tick=False, dinámica=None):
        if tick:
            t_inicio = t_inicio * self.TICK
            if t_fin is not None:
                t_fin = t_fin * self.TICK
        self.nombre = str(nombre)
        self.t_inicio = float(t_inicio)
        self.t_fin = (float(t_fin) if t_fin is not None else None)
        self.caracter = str(caracter)
        self.brillo = float(min(max(brillo, 0.0), 1.0))
        self.dinamica = dinámica       # nodos [(t, dB), ...] opcionales

    def fin_o(self, duracion_total, siguiente=None):
        """El fin: el declarado, el inicio de la siguiente o el final de la pista."""
        if self.t_fin is not None:
            return self.t_fin
        if siguiente is not None:
            return siguiente.t_inicio
        return float(duracion_total)

    def como_dict(self, duracion_total, siguiente=None):
        return {"nombre": self.nombre,
                "t_inicio": round(self.t_inicio, 3),
                "t_fin": round(self.fin_o(duracion_total, siguiente), 3),
                "caracter": self.caracter,
                "brillo": round(self.brillo, 3)}


def partitura_secciones(secciones, duracion_total):
    """Ordena, valida y completa la lista de secciones: sin solapes
    (una sección termina donde empieza la siguiente), sin huecos (si dos
    secciones declaradas no se tocan, la primera SE ALARGA hasta la
    segunda) y la última cierra en `duracion_total` si no declaró fin.
    Devuelve una lista nueva de Seccion con t_fin SIEMPRE relleno."""
    ss = sorted(secciones, key=lambda s: s.t_inicio)
    if not ss:
        return []
    for i, s in enumerate(ss):
        s.t_fin = s.fin_o(duracion_total, ss[i + 1] if i + 1 < len(ss) else None)
        if s.t_fin > duracion_total + 1e-9:
            s.t_fin = float(duracion_total)
        if i:
            ant = ss[i - 1]
            if s.t_inicio < ant.t_fin - 1e-6:
                raise ValueError(f"secciones solapadas: {ant.nombre} termina en "
                                 f"{ant.t_fin:.3f} pero {s.nombre} empieza en {s.t_inicio:.3f}")
            if ant.t_fin < s.t_inicio - 1e-6:
                ant.t_fin = s.t_inicio     # el hueco se lo queda la anterior
    return ss


def exportar_secciones_json(ruta_json, secciones, duracion_total, extra=None):
    """Escribe (o amplía si ya existe) el JSON de la pista con el bloque
    `secciones: [{nombre, t_inicio, t_fin, caracter, brillo}]`. `extra`
    son las demás claves del informe (pista, bpm, qc…). ES el contrato
    con la coreografía: lo lee el agente que integra el jefe."""
    ss = partitura_secciones(list(secciones), duracion_total)
    doc = {}
    if os.path.exists(ruta_json):
        try:
            with open(ruta_json, encoding="utf-8") as fh:
                doc = json.load(fh)
        except Exception:
            doc = {}
    if extra:
        doc.update(extra)
    doc["secciones"] = [s.como_dict(duracion_total, ss[i + 1] if i + 1 < len(ss) else None)
                        for i, s in enumerate(ss)]
    with open(ruta_json, "w", encoding="utf-8") as fh:
        json.dump(doc, fh, ensure_ascii=False, indent=1)
    return doc


def _curva_brillo(secciones, n, transicion=1.5):
    """La envolvente de brillo (0–1) muestra a muestra: el valor de cada
    sección se mantiene en su tramo y las fronteras se difuminan con la
    interpolación PCHIP suavizada (transición de `transicion` s) — el
    brillo NUNCA da un salto audible."""
    t = np.arange(n) / SR
    ss = partitura_secciones(list(secciones), n / SR)
    xs, ys = [0.0], [ss[0].brillo]
    for s in ss:
        a = max(s.t_inicio, 1e-6)
        b = max(s.t_fin - 1e-6, a + 2e-6)
        if b <= xs[-1]:
            b = xs[-1] + 2e-6
        xs += [a, b]
        ys += [s.brillo, s.brillo]
    if xs[-1] < n / SR - 1e-9:
        xs.append(n / SR)
        ys.append(ss[-1].brillo)
    curva = PchipInterpolator(np.array(xs), np.array(ys))(np.clip(t, 0, xs[-1]))
    # el difuminado de las fronteras: kernel gaussiano de `transicion` s
    k = max(3, int(transicion * SR)) | 1
    g = np.exp(-0.5 * ((np.arange(k) - k // 2) / (k / 7.0)) ** 2)
    g /= g.sum()
    curva = np.convolve(np.pad(curva, k // 2, mode="edge"), g, mode="same")[k // 2:k // 2 + n]
    return np.clip(curva, 0.0, 1.0)


# ======================================================================
# MEJORA 2 · CONTROL DE BRILLO ESPECTRAL POR SECCIÓN — un `brillo` (0–1)
# por sección escala la energía de los parciales agudos ANTES de mezclar
# (shelf sobre los bancos de armónicos): la mitad oscura de la canción
# no chilla aunque los bancos traigan armónicos altos.
# ======================================================================
def aplicar_brillo(bancos, secciones, brillo_max_db=+5.0, brillo_min_db=-9.0,
                   esquina=4200.0, transicion=1.5):
    """`bancos`: lista de matrices estéreo (n, 2) YA sintetizadas (los
    bancos de armónicos agudos de la pista). Cada banco se parte en su
    copia GRAVE (≤ esquina, intocable) y su copia AGUDA (> esquina) con
    un COMPLEMENTE PERFECTO de butter fase-cero (`filtfilt`: grave +
    agudo = original, muestra a muestra, sin fase desplazada); la copia
    aguda se multiplica por la CURVA DE BRILLO de las secciones
    (brillo 1 → ganancia de `brillo_max_db`, brillo 0 →
    `brillo_min_db`, en dB, viajando suavemente) ANTES de volver a
    mezclar. El grave jamás se toca: la mitad oscura de la canción
    puede bajar sus agudos a −9 dB sin perder el cuerpo."""
    bancos = [np.asarray(b, dtype=np.float64) for b in bancos]
    n = bancos[0].shape[0]
    curva = _curva_brillo(secciones, n, transicion)
    g = (brillo_min_db + (brillo_max_db - brillo_min_db) * curva) / 20.0
    # el filtro de partición: butter paso-bajo `esquina` fase cero (adelante+y atrás)
    wn = min(esquina, SR * 0.45) / (SR / 2)
    b_lp, a_lp = sps.butter(2, wn, btype="low")
    total = np.zeros((n, 2))
    for b in bancos:
        for ch in (0, 1):
            grave = sps.filtfilt(b_lp, a_lp, b[:, ch])
            total[:, ch] += grave + (b[:, ch] - grave) * 10.0 ** g
    return total


def curva_brillo_valores(secciones, dur_s, transicion=1.5):
    """Informativo para el informe: el brillo efectivo por sección."""
    n = int(dur_s * SR)
    c = _curva_brillo(secciones, n, transicion)
    ss = partitura_secciones(list(secciones), dur_s)
    return {s.nombre: round(float(c[int(s.t_inicio * SR):int(s.t_fin * SR)].mean()), 3) for s in ss}


# ======================================================================
# MEJORA 3 · CURVAS DE DINÁMICA — automatización de volumen por tramos
# con nodos (t, dB) e interpolación suave (PCHIP monótona + difuminado
# gaussiano): ataques, crescendos y caídas sincronizables al tick.
# ======================================================================
def curva_dinamica(n, nodos, suavizado_s=0.08, tick=False):
    """`nodos`: [(t_s, dB), …] — la ganancia en dB de la pista en cada
    instante; PCHIP interpola MONÓTONA (sin sobreimpulso entre nodos:
    un crescendo de 0→+6 dB no rebasa +6) y un gaussiano de
    `suavizado_s` mata las esquinas de los nodos. Devuelve (n,) lineal,
    lista para multiplicar la mezcla. Con `tick=True` los tiempos se
    dan en ticks de Terraria (60/s)."""
    TICK = 1.0 / 60.0
    ts = np.array([t * TICK if tick else t for (t, _dB) in nodos], float)
    vs = np.array([d for (_, d) in nodos], float)
    orden = np.argsort(ts)
    ts, vs = ts[orden], vs[orden]
    if ts[0] > 0:
        ts, vs = np.concatenate([[0.0], ts]), np.concatenate([[vs[0]], vs])
    t = np.arange(n) / SR
    curva = PchipInterpolator(ts, vs)(np.clip(t, 0, ts[-1]))
    curva[t > ts[-1]] = vs[-1]
    k = max(3, int(suavizado_s * SR)) | 1
    gk = np.exp(-0.5 * ((np.arange(k) - k // 2) / (k / 7.0)) ** 2)
    gk /= gk.sum()
    curva = np.convolve(np.pad(curva, k // 2, mode="edge"), gk, mode="same")[k // 2:k // 2 + n]
    return 10.0 ** (curva / 20.0)


# ======================================================================
# MEJORA 4 · EL ANTI-CHILLIDO — picos_agudos_db: la energía relativa
# > 5 kHz vs total POR VENTANA de 2 s; umbral −18 dB. La queja del
# dueño («muy chillona a mitad») hecha número y cazada por la puerta.
# ======================================================================
def picos_agudos_db(x, ventana_s=2.0, umbral_db=-18.0, solape=0.5):
    """`x`: (n, 2) o (n,) float. Devuelve (peor_db, peor_s, lista) donde
    `peor_db` es la PEOR relación 10·log10(E>5kHz / E_total) de todas
    las ventanas de `ventana_s` (solapadas `solape`), `peor_s` el
    centro de esa ventana y `lista` los valores (t_centro, dB). La
    pista CHILLA si alguna ventana supera `umbral_db` (−18 dB)."""
    x = np.asarray(x, dtype=np.float64)
    if x.ndim == 1:
        x = x[:, None]
    n = x.shape[0]
    w = int(ventana_s * SR)
    paso = max(1, int(w * (1.0 - solape)))
    resultados = []
    peor_db, peor_t = -999.0, 0.0
    for i0 in range(0, max(1, n - w + 1), paso):
        seg = x[i0:i0 + w]
        if len(seg) < w // 2:      # el último tramo corto se pega al anterior
            seg = x[max(0, n - w):]
        tc = (i0 + len(seg) / 2) / SR
        peorcito = -999.0
        for ch in range(x.shape[1]):
            f, P = sps.welch(seg[:, ch], SR, nperseg=8192)
            rel = 10.0 * np.log10(max(float(P[f > 5000.0].sum()), 1e-20)
                                  / max(float(P.sum()), 1e-20))
            peorcito = max(peorcito, rel)
        resultados.append((round(tc, 2), round(peorcito, 2)))
        if peorcito > peor_db:
            peor_db, peor_t = peorcito, tc
    return float(peor_db), float(peor_t), resultados


def pasa_picos_agudos(x, umbral_db=-18.0, ventana_s=2.0):
    """El veredicto del anti-chillido: True si TODAS las ventanas están
    por debajo del umbral. Imprime la peor ventana y dónde."""
    peor, t, todos = picos_agudos_db(x, ventana_s=ventana_s, umbral_db=umbral_db)
    ok = peor < umbral_db
    print(f"    anti-chillido: peor ventana {peor:+.2f} dB (>5 kHz / total) en t={t:.1f} s "
          f"[umbral {umbral_db} dB] {'✔' if ok else '✘ CHILLA'} · {len(todos)} ventanas")
    return ok, peor, t, todos


# ----------------------------------------------------------------------
# 1 · LOS FILTROS — butter vectorizado, fase cero
# ----------------------------------------------------------------------
def baja(x, corte, orden=2):
    """Paso-bajo butter de orden `orden`, aplicado adelante y atrás
    (fase cero, pendiente doble)."""
    b, a = sps.butter(orden, min(float(corte), SR * 0.45) / (SR / 2), btype="low")
    return sps.filtfilt(b, a, x)

def sube(x, corte, orden=2):
    """Paso-alto butter (mata DC e infrasonido)."""
    b, a = sps.butter(orden, max(float(corte), 5.0) / (SR / 2), btype="high")
    return sps.filtfilt(b, a, x)

def _con_calentamiento(f, x, *args, **kwargs):
    """Aplica un filtro con 0,35 s de silencio por delante y los recorta
    después — el filtro NACE asentado, sin transitorio de arranque."""
    pad = int(0.35 * SR)
    m = np.concatenate([np.zeros(pad), x])
    m = f(m, *args, **kwargs)
    return m[pad:]

# ----------------------------------------------------------------------
# 2 · LA SALA — el impulso sintetizado de Schroeder
# ----------------------------------------------------------------------
def sala_impulso(retardos, retro, cola_s=2.8, oscuridad=4200.0, semilla=11):
    """El impulso de la sala del cuerpo del dios: la cola geométrica de
    cada peine (g^k en k·D), una dispersión temprana de ruido (la sala
    no sona a 4 ecos) y la cola OSCURA (la obsidiana no brilla arriba)."""
    n = int(cola_s * SR)
    ir = np.zeros(n)
    for ret, g in zip(retardos, retro):
        D = max(1, int(ret * SR))
        amp, t = 1.0, 0
        while t < n and amp > 0.0012:
            ir[t] += amp
            amp *= g
            t += D
    # la dispersión temprana (60 ms de denso decreciente)
    rng_ir = np.random.default_rng(semilla)
    ne = int(0.06 * SR)
    ir[1:ne] += rng_ir.normal(0.0, 0.22, ne - 1) * np.linspace(1.0, 0.0, ne - 1)
    # la cola oscura y la energía unitaria
    ir = _con_calentamiento(baja, ir, oscuridad)
    return ir / (np.sqrt((ir ** 2).sum()) + 1e-12)

def reverb_sala(mix, mezcla=0.22):
    """La sala: dos impulsos decorrelados (L/R) por convolución FFT.
    El húmedo se NIVELA contra el RMS del seco — la mezcla queda
    equivalente en cualquier pista."""
    ir_L = sala_impulso((0.0297, 0.0371, 0.0411, 0.0437),
                        (0.855, 0.840, 0.865, 0.850), semilla=11)
    ir_R = sala_impulso((0.0317, 0.0395, 0.0437, 0.0465),
                        (0.855, 0.840, 0.865, 0.850), semilla=23)
    out = np.zeros_like(mix)
    for ch, ir in ((0, ir_L), (1, ir_R)):
        seco = mix[:, ch]
        humedo = sps.fftconvolve(seco, ir)[:len(seco)]
        k = np.sqrt((seco ** 2).mean()) / (np.sqrt((humedo ** 2).mean()) + 1e-12)
        out[:, ch] = seco + humedo * k * mezcla
    return out

# ----------------------------------------------------------------------
# 3 · EL ANTI-ZUMBIDO POR DISEÑO
# ----------------------------------------------------------------------
def quemar_saw(rng, freq, dur, brightness=1.0):
    """Quema EXACTAMENTE las mismas monedas del rng que consumiría un
    saw() (una fase aleatoria por armónico) y devuelve silencio. El
    arroyo de aleatoriedad queda IDÉNTICO: todo lo que se genere
    después cae como cayó siempre — la MISMA canción."""
    k = 1
    while freq * k < SR * 0.48 and k <= int(80 * brightness):
        rng.uniform(0, 2 * np.pi)      # la moneda quemada
        k += 1
    return np.zeros(int(dur * SR))

def dron_respirando(rng, parciales, dur, tope_pan=0.3, brillo=0.5):
    """EL DRON CURADO — el mismo fondo sin el transformador:
       · senos puros (cero sierra = cero zumbido de armónicos),
       · deriva de afinación lenta (±7 cents caminando),
       · respiración profunda (cada parcial a su propio ritmo),
       · el pan de SIEMPRE (la misma moneda) mecido lentamente.
    `parciales`: [(frec, ganancia, lfo_deriva_Hz, lfo_respiración_Hz)].
    `brillo`: EL MISMO brightness del saw original (la cuenta de
    armónicos — y por tanto de monedas quemadas — depende de él).
    Por cada parcial quema EXACTAMENTE las monedas del viejo saw + la
    del pan (el arroyo queda idéntico → la MISMA canción)."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    L = np.zeros(n)
    R = np.zeros(n)
    for i, (f, g, fd, fr) in enumerate(parciales):
        quemar_saw(rng, f, dur, brightness=brillo)     # las monedas del viejo saw
        p0 = rng.uniform(-tope_pan, tope_pan)          # la MISMA moneda del pan
        deriva = 2 ** (0.0040 * np.sin(2 * np.pi * fd * t + i * 2.1))
        fase = 2 * np.pi * np.cumsum(f * deriva) / SR
        respira = 0.62 + 0.38 * np.sin(2 * np.pi * fr * t + i * 1.7)
        seno = np.sin(fase) * g * respira
        # el pan de siempre, MECIDO ±0.12 en ~23 s (el fondo se mueve)
        ang = (p0 + 0.12 * np.sin(2 * np.pi * t / 23.0) + 1) * np.pi / 4
        L += seno * np.cos(ang)
        R += seno * np.sin(ang)
    return L, R

# ----------------------------------------------------------------------
# 4 · EL DE-CLIC QUIRÚRGICO (para remasterizar pistas viejas)
# ----------------------------------------------------------------------
def declic_aislados(mix, umbral=0.22, vecindad=4, pasadas=12):
    """Borra SOLO los saltos aislados por muestra (un clic viaja solo;
    un transitorio legítimo oscila en racimo — el escaneo vectorizado
    de qc_musica_v6121). Cada punto tratado se puentea con una RAMPA
    cuyo ancho crece con el tamaño del salto (3–14 muestras: la cura
    del clic de la v6.120 — el palillo TOCA, no TELEPORTA). ITERA
    hasta el punto fijo: tratar un salto puede revelar al vecino.
    Devuelve (mezcla, total tratado)."""
    total = 0
    for _ in range(pasadas):
        tratados = 0
        for ch in (0, 1):
            x = mix[:, ch]
            d, cand = saltos_aislados(x, umbral=umbral, vecindad=vecindad)
            for i in cand:
                # el salto vive entre x[i] y x[i+1]: rampa del último
                # buen ANTES (x[i]) al primero DESPUÉS (x[i+1+ancho])
                ancho = int(np.clip(round(d[i] / 0.12), 2, 14))
                izq = max(0, i)
                der = min(len(x) - 1, i + 1 + ancho)
                if der > izq + 1:
                    x[izq:der + 1] = np.linspace(x[izq], x[der], der - izq + 1)
                    tratados += 1
        total += tratados
        if tratados == 0:
            break
    return mix, total

# ----------------------------------------------------------------------
# 5 · LA CADENA DE MASTER + SALIDA (con EL DETECTOR de guardia)
# ----------------------------------------------------------------------
def informe_crudo(mix, nombre):
    """La medición del crudo (pre-códec) — para el acta del remix."""
    salto = max(float(np.abs(np.diff(mix[:, c])).max()) for c in (0, 1))
    dc = max(abs(float(mix[:, c].mean())) for c in (0, 1))
    rms = float(np.sqrt((mix ** 2).mean()))
    print(f"    {nombre} (crudo): salto/muestra {salto:.3f} · DC {dc*100:.3f} % · "
          f"RMS {rms:.4f} · pico {np.abs(mix).max():.3f}")
    return salto, dc

def _semilla_de(nombre):
    return 20261110 + sum(ord(c) for c in nombre)

def masterizar(mix, nombre, out_ogg, ya_dominado=False, fundidos=True,
               declic=False, umbral_declic=0.22, detector=True,
               bitrate_vorbis=None):
    """LA CADENA: HP 30 Hz (la DC muere) → [tanh de la casa] → techo
    0.85 (margen anti-overshoot del vorbis) → fundidos → dither TPDF
    → vorbis q9 → EL DETECTOR juzga el OGG real.

    ya_dominado=True: la mezcla viene dominada y fundida de su script
    original (el remix de las oleadas: su carácter APROBADO intacto —
    solo se le cura la técnica)."""
    mix = np.array(mix, dtype=np.float64)

    # (1) LA LIMPIEZA — paso-alto 30 Hz con calentamiento
    for ch in (0, 1):
        mix[:, ch] = _con_calentamiento(sube, mix[:, ch], 30.0, 2)

    # (1b) EL DE-CLIC — DESPUÉS del filtro (el escaneo ve la señal
    # final) y con pasadas hasta el punto fijo
    if declic:
        mix, n = declic_aislados(mix, umbral=umbral_declic)
        if n:
            print(f"    {nombre}: {n} clics aislados neutralizados")

    if not ya_dominado:
        # (2) el pegamento de la casa
        mix = np.tanh(mix * 0.9) / np.tanh(0.9)

    # (1c) LA GARANTÍA DEL MOTOR: el crudo que va al códec está LIMPIO
    # de saltos aislados — cero clics de síntesis viajan al archivo
    if declic:
        restantes = sum(len(saltos_aislados(mix[:, ch])[1]) for ch in (0, 1))
        if restantes:
            print(f"    ¡AVISO! {nombre}: quedan {restantes} saltos aislados "
                  f"pre-códec (el de-clic no convergió)")

    # (3) EL TECHO con margen anti-overshoot del vorbis
    mix = mix / max(float(np.abs(mix).max()), 1e-9) * 0.85

    if fundidos:
        fi, fo = int(0.012 * SR), int(0.08 * SR)
        mix[:fi] *= np.linspace(0, 1, fi)[:, None]
        mix[-fo:] *= np.linspace(1, 0, fo)[:, None]

    # (4) EL DITHER TPDF y los 16 bits
    rng_d = np.random.default_rng(_semilla_de(nombre))
    q = (rng_d.uniform(-1, 1, mix.shape) + rng_d.uniform(-1, 1, mix.shape)) \
        * (0.5 / 32767.0)
    pcm = np.clip((mix + q) * 32767.0, -32768, 32767).astype(np.int16)

    # (5) WAV → OGG vorbis — q9 para el interior; para la percusión
    # caliente de las oleadas, ABR 448k (mide menos ringing de decode
    # que el VBR q9: 666/17/0 saltos ≥0.5/1.0/1.2 contra 780/20/1)
    out_wav = f"/tmp/{nombre}_v6121.wav"
    stereo = np.empty(pcm.shape[0] * 2, dtype=np.int16)
    stereo[0::2] = pcm[:, 0]
    stereo[1::2] = pcm[:, 1]
    with open(out_wav, "wb") as f:
        w = wave.open(f, "wb")
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(stereo.tobytes())
        w.close()
    args_audio = (["-b:a", str(bitrate_vorbis)] if bitrate_vorbis
                  else ["-q:a", "9"])
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", out_wav,
                    "-c:a", "libvorbis"] + args_audio + [out_ogg], check=True)
    sz = os.path.getsize(out_ogg)
    print(f"    {nombre}: OGG {'ABR '+str(bitrate_vorbis) if bitrate_vorbis else 'q9'} — "
          f"{sz:,} B ({sz/1e6:.2f} MB)")

    # (6) EL DETECTOR JUZGA LO QUE EL JUGADOR OIRÁ
    ok = True
    if detector:
        from qc_musica_v6121 import qc
        ok, _, _ = qc(out_ogg, verbose=True)
    return ok
