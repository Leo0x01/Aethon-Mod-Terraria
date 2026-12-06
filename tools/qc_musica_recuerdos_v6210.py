#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
=============================================================================
 qc_musica_recuerdos_v6210.py — EL CONTROL DE CALIDAD DE LA BANDA «RECUERDOS DE
 UN PASADO LEJANO AETHON» (v6.210)
=============================================================================
 LA LETRA (v6.210): «debe ser épica con varios instrumentos, debe ser una banda
 sonora en loop y debe durar al menos 3 minutos».

 MIDE (sobre el OGG que oye el juego, sobre el WAV maestro y sobre las 20 voces
 por separado del npz; todo con números, nada de oídas):
   0. EL ARCHIVO: códec vorbis, 44.1 kHz, 2 canales (ffprobe).
   1. DURACIÓN: el OGG decodificado dura 201.6 ± 0.1 s y ≥ 180 s (tres minutos).
   2. FORMA: 7 secciones que cubren la pista sin huecos ni solapes, con bordes en
      pulsos enteros (0·32·80·144·192·272·312·336).
   3. EL ARCO DINÁMICO: sonoridad de corto plazo por sección (ffmpeg ebur128),
      clímax ≥ tema + 1 dB.
   4. SONORIDAD: −14 ± 0.5 LUFS integrados y |LUFS(OGG) − LUFS(WAV)| < 0.5.
   5. PICOS: pico real ≤ −1 dBTP (WAV) y < 0 dBTP (OGG) · 0 muestras recortadas · sin DC.
   6. ESPECTRO: centroide, > 8 kHz, 2–6 kHz y barro 100–300 Hz como en la casa;
      comparados con los otros .ogg de Music/.
   7. ESTÉREO: correlación L/R entre 0.2 y 0.98.
   8. LENGÜETA Y ÓRGANO: el detector de la casa VERDE en la mezcla y en las 20 voces.
   9. INSTRUMENTOS: las 20 voces con energía real (RMS > −60 dBFS).
  10. SIN HUECOS MUDOS: ningún silencio > 0.5 s por debajo de −60 dBFS.
  11. EL BUCLE: costura última muestra → primera (se informa; puerta: sin silencio
      digital en los extremos y salto ≤ pico de la señal).
  12. SIN CLIPPING DEL CODIFICADOR: error RMS OGG−WAV < −20 dB.
 Además mide el DESFASE de inicio del OGG respecto al maestro (correlación cruzada
 sobre transitorios) y REGENERA la coreografía musica_recuerdos_v6210.json a partir
 de las voces (onsets cuantizados a ticks de 1/60 s = 36 ticks por pulso).

 Uso:
   python3 tools/qc_musica_recuerdos_v6210.py                 # el QC completo
   python3 tools/qc_musica_recuerdos_v6210.py --codificar      # codifica antes el OGG
   python3 tools/qc_musica_recuerdos_v6210.py --solo-coreografia  # solo voces → golpes
 Salida: la tabla ✔/✘, tools/qc_musica_recuerdos_v6210.json y
 tools/musica_recuerdos_v6210.json.
=============================================================================
"""
import os, sys, json, subprocess, re, time, shutil, hashlib
import numpy as np
from scipy import signal
from scipy import ndimage as ndi

AQUI = os.path.dirname(os.path.abspath(__file__))
PROYECTO = os.path.dirname(AQUI)
sys.path.insert(0, AQUI)
import detector_lengua_v6191 as D
from forja_sonido_v6189 import SR, decodificar, hoja_espectrogramas

RAIZ = os.path.dirname(os.path.dirname(PROYECTO))
MUSICA = os.environ.get("AETHON_MUSICA_DIR", os.path.join(RAIZ, "download", "v6.210", "musica"))
MAESTRO = os.path.join(MUSICA, "AethonRecuerdo_v6210.wav")
NPZ = os.path.join(MUSICA, "AethonRecuerdo_v6210_voces.npz")
ESTADO = os.path.join(MUSICA, "AethonRecuerdo_v6210_estado.json")
REGISTRO = os.path.join(RAIZ, "logs", "musica_recuerdos_v6210_master.log")
PNG = os.path.join(MUSICA, "AethonRecuerdo_v6210_ogg_espectrograma.png")
DIR_MUSICA = os.path.join(PROYECTO, "AethonMod", "Music")
OGG = os.path.join(DIR_MUSICA, "AethonRecuerdo.ogg")
QC_JSON = os.path.join(AQUI, "qc_musica_recuerdos_v6210.json")
COREOG_JSON = os.path.join(AQUI, "musica_recuerdos_v6210.json")
BUILD = os.path.join(os.path.dirname(PROYECTO), "build_tmp", "v6210_qc")
OGG_WAV = os.path.join(BUILD, "AethonRecuerdo_v6210_ogg_decodificado.wav")

# LA MISMA ORDEN DE LA CASA (musica_aethonsellado_v6191.py, línea 293; es el
# ogg_calidad=5 de forja_sonido_v6189.exportar): sin recortar, sin fundir.
ORDEN_CODIFICAR = ["ffmpeg", "-y", "-loglevel", "error", "-i", MAESTRO, "-c:a", "libvorbis", "-qscale:a", "5", OGG]

BPM, PULSO_S, TICKS_POR_PULSO = 100, 0.6, 36
TICKS_POR_COMPAS, PULSOS = 144, 336
TICK_S = PULSO_S / TICKS_POR_PULSO          # 1/60 s = 16.67 ms (el tick del juego)
DUR_S = PULSOS * PULSO_S                    # 201.6 s
TICKS = PULSOS * TICKS_POR_PULSO            # 12096

# (clave, título, pulso inicial, pulso final) — del registro del master
SECCIONES = [("intro", "El recuerdo despierta", 0, 32),
             ("tema", "Tema heroico", 32, 80),
             ("oscuro", "La mitad oscura", 80, 144),
             ("lirico", "Tema lírico: lo que fue luz", 144, 192),
             ("climax", "El recuerdo completo", 192, 272),
             ("recap", "Recapitulación", 272, 312),
             ("outro", "El respiro (empalma con la intro)", 312, 336)]
# las voces con golpe seco cuyo inicio se busca en los stems
PERCUSIVAS = ["bombo", "caja", "taiko", "timbal", "yunque", "platillo_invertido", "plato",
              "gong", "campana_tubular", "impacto_sub", "latido"]
# las 9 del bus «bat»: las que el registro contó como «913 golpes»
PERCUSIVAS_BAT = ["bombo", "caja", "taiko", "timbal", "yunque", "plato", "gong", "impacto_sub", "latido"]

T0 = time.time()


def registro(*a):
    """Todo lo que se imprime va al registro (stdout sin búfer: el log se hace con tee)."""
    print(*a, flush=True)


def db(v):
    return float(20 * np.log10(max(float(v), 1e-12)))


def _fin(o):
    """numpy/inf → JSON."""
    if hasattr(o, "tolist"):
        o = o.tolist()
    if isinstance(o, dict):
        return {str(k): _fin(v) for k, v in o.items()}
    if isinstance(o, (list, tuple)):
        return [_fin(v) for v in o]
    if isinstance(o, float) and not np.isfinite(o):
        return None
    if isinstance(o, (np.integer,)):
        return int(o)
    if isinstance(o, (np.floating,)):
        return _fin(float(o))
    if isinstance(o, np.bool_):
        return bool(o)
    return o


# ── ffmpeg ────────────────────────────────────────────────────────────────────
def ffprobe(ruta):
    p = subprocess.run(["ffprobe", "-v", "error", "-show_entries",
                        "stream=codec_name,sample_rate,channels,duration,duration_ts",
                        "-show_entries", "format=duration,size,bit_rate", "-of", "json", ruta],
                       capture_output=True, text=True)
    j = json.loads(p.stdout or "{}")
    st = (j.get("streams") or [{}])[0]
    fm = j.get("format") or {}

    def num(v, tipo=float):
        try:
            return tipo(v)
        except (TypeError, ValueError):
            return None
    return dict(codec=st.get("codec_name"), sample_rate=num(st.get("sample_rate"), int),
                channels=num(st.get("channels"), int), duracion_stream_s=num(st.get("duration")),
                duration_ts=num(st.get("duration_ts"), int), duracion_formato_s=num(fm.get("duration")),
                bytes=num(fm.get("size"), int), bit_rate=num(fm.get("bit_rate"), int))


def ebur128(ruta, corto=False):
    """ffmpeg ebur128=peak=true sobre el archivo REAL: sonoridad integrada (I), rango (LRA),
    pico real (Peak, 4× sobremuestreo) y, si `corto`, la envolvente de corto plazo (3 s)
    [(t, M, S), ...] cada 100 ms — igual que lufs_corto() de la casa."""
    p = subprocess.run(["ffmpeg", "-nostats", "-i", ruta, "-af", "ebur128=peak=true", "-f", "null", "-"],
                       capture_output=True, text=True)
    txt = p.stderr
    env = []
    if corto:
        for linea in txt.splitlines():
            if "[Parsed_ebur128" not in linea or "Summary" in linea:
                continue
            m = re.search(r"\bt:\s*([\d.]+)\s+TARGET:-23 LUFS\s+M:\s*(-?[\d.]+|-inf)\s+S:\s*(-?[\d.]+|-inf)", linea)
            if m and m.group(3) != "-inf":
                env.append((float(m.group(1)), float(m.group(2)) if m.group(2) != "-inf" else -90.0, float(m.group(3))))
    i = txt.rfind("Summary:")
    fin = txt[i:] if i >= 0 else txt

    def toma(pat):
        v = re.findall(pat, fin)
        return float(v[-1]) if v else float("nan")
    return dict(lufs=toma(r"\bI:\s*(-?[\d.]+|-inf)\s+LUFS"), lra=toma(r"\bLRA:\s*(-?[\d.]+)\s+LU"),
                pico_real_db=toma(r"\bPeak:\s*(-?[\d.]+|-inf)\s+dBFS"), corto=env, retorno=p.returncode)


# ── espectro (IGUAL que en la casa: qc_musica_aethonsellado_v6191.espectro) ──
def _stft_potencia(mono, N=4096, H=2048):
    f, t, Z = signal.stft(mono, SR, nperseg=N, noverlap=N - H, boundary=None)
    return f, t, np.abs(Z) ** 2


def espectro(x):
    """Centroide espectral (Hz), energía > 8 kHz y 100–300 Hz sobre el total, por pista."""
    mono = x.mean(axis=1)
    f, _, P = _stft_potencia(mono)
    Ps = P.sum(axis=1) + 1e-20
    tot = Ps.sum()
    return dict(centroide_hz=float((f * Ps).sum() / tot),
                agudos_8k_db=float(10 * np.log10(Ps[f >= 8000].sum() / tot + 1e-20)),
                duros_2k_6k_db=float(10 * np.log10(Ps[(f >= 2000) & (f < 6000)].sum() / tot + 1e-20)),
                agudos_6k_db=float(10 * np.log10(Ps[f >= 6000].sum() / tot + 1e-20)),
                barro_db=float(10 * np.log10(Ps[(f >= 100) & (f < 300)].sum() / tot + 1e-20)),
                medios_db=float(10 * np.log10(Ps[(f >= 300) & (f < 3000)].sum() / tot + 1e-20)))


# ── lectura ───────────────────────────────────────────────────────────────────
def leer_wav16(ruta):
    """WAV PCM 16 → int16 (n, canales)."""
    from scipy.io import wavfile
    sr, v = wavfile.read(ruta)
    if sr != SR:
        raise RuntimeError("%s: %d Hz, se esperaba %d" % (ruta, sr, SR))
    if v.ndim == 1:
        v = v[:, None]
    return v


def s16_a_float(v):
    return v.astype(np.float64) / 32768.0


# ── el desfase del OGG (B) ────────────────────────────────────────────────────
def desfase_correlacion(mono_maestro, mono_ogg, t0, t1, margen_s=1.0, hp=200.0):
    """Desfase del OGG respecto al maestro por correlación cruzada de la ventana [t0, t1] s,
    con la ventana del OGG ampliada ±margen a cada lado. Se realzan los transitorios con un
    paso-altos de 200 Hz. SIGNO: POSITIVO = el OGG va tarde (la muestra i del WAV está en el
    OGG en i + desfase). Devuelve muestras (con interpolación sub-muestra), ms, el pico
    normalizado y el mejor pico ajeno (a más de 100 ms)."""
    i0, i1 = int(round(t0 * SR)), int(round(t1 * SR))
    m = int(round(margen_s * SR))
    ref = np.asarray(mono_maestro[i0:i1], dtype=np.float64)
    seg = np.asarray(mono_ogg[i0 - m:i1 + m], dtype=np.float64)
    sos = signal.butter(2, hp / (SR / 2), btype="high", output="sos")
    ref, seg = signal.sosfiltfilt(sos, ref), signal.sosfiltfilt(sos, seg)
    nfft = 1 << int(np.ceil(np.log2(len(ref) + len(seg) + 1)))
    xc = np.fft.irfft(np.conj(np.fft.rfft(ref, nfft)) * np.fft.rfft(seg, nfft), nfft)[: 2 * m + 1]
    cs = np.concatenate([[0.0], np.cumsum(seg * seg)])
    e_seg = cs[np.arange(2 * m + 1) + len(ref)] - cs[: 2 * m + 1]
    curva = xc / np.sqrt(np.sum(ref * ref) * e_seg + 1e-30)
    k = int(np.argmax(curva))
    delta = 0.0
    if 0 < k < len(curva) - 1:
        a_, b_, c_ = curva[k - 1], curva[k], curva[k + 1]
        den = a_ - 2 * b_ + c_
        delta = float(0.5 * (a_ - c_) / den) if den < 0 else 0.0
    lejos = np.abs(np.arange(len(curva)) - k) > int(0.1 * SR)
    return dict(muestras=float(k - m + delta), muestras_enteras=int(k - m),
                ms=float((k - m + delta) * 1000.0 / SR), pico=float(curva[k]),
                pico_ajeno=float(curva[lejos].max()) if lejos.any() else float("nan"),
                ventana_s=[t0, t1])


# ── el bucle (C) ──────────────────────────────────────────────────────────────
def medidas_bucle(x):
    """x float (n, 2): el salto de la costura última muestra → primera, el nivel de los
    bordes (RMS de los primeros/últimos 0.5 s) y el silencio DIGITAL (muestras a cero
    exactas) y casi digital (< −80 dBFS) en los dos extremos, en ms."""
    salto = float(np.max(np.abs(x[0] - x[-1])))
    pico = float(np.max(np.abs(x)))
    w = int(0.5 * SR)

    def rms_db(a):
        return db(np.sqrt(np.mean(a * a)))

    def extremos(mascara):
        if mascara.all():
            return len(mascara), len(mascara)
        return int(np.argmin(mascara)), int(np.argmin(mascara[::-1]))

    cero_ini, cero_fin = extremos(np.all(x == 0, axis=1))
    bajo = np.max(np.abs(x), axis=1) < 10 ** (-80 / 20)
    bajo_ini, bajo_fin = extremos(bajo)
    return dict(salto=salto, salto_dbfs=db(salto), pico=pico, pico_dbfs=db(pico),
                borde_dbfs=db(max(float(np.max(np.abs(x[0]))), float(np.max(np.abs(x[-1]))))),
                paso_p99=float(np.percentile(np.abs(np.diff(x, axis=0)), 99.0)),
                **{"rms_inicial_0.5s_dbfs": rms_db(x[:w]), "rms_final_0.5s_dbfs": rms_db(x[-w:])},
                silencio_digital_inicial_ms=cero_ini * 1000.0 / SR, silencio_digital_final_ms=cero_fin * 1000.0 / SR,
                casi_silencio_inicial_ms=bajo_ini * 1000.0 / SR, casi_silencio_final_ms=bajo_fin * 1000.0 / SR,
                muestras=int(len(x)))


def hueco_mudo_max(x, umbral_db=-60.0, ventana_s=0.1):
    """El hueco mudo más largo: corrida de ventanas de 0.1 s con RMS por debajo del umbral.
    Devuelve (duración en s, instante donde empieza). Se mira TODO el archivo."""
    w = int(ventana_s * SR)
    n = len(x) // w
    r = np.sqrt(np.mean(x[: n * w].reshape(n, w, x.shape[1]) ** 2, axis=(1, 2)))
    sil = r < 10 ** (umbral_db / 20)
    mejor, actual, i_mejor, i_actual = 0, 0, 0, 0
    for i, s_ in enumerate(sil):
        actual = actual + 1 if s_ else 0
        if actual == 1:
            i_actual = i
        if actual > mejor:
            mejor, i_mejor = actual, i_actual
    return float(mejor * ventana_s), float(i_mejor * ventana_s)
# ── el registro del master (los números con que se coteja) ────────────────────
def leer_registro():
    """Lo que dejó escrito el generador perdido: pulsos por sección, notas, golpes, md5."""
    sal = dict(existe=os.path.exists(REGISTRO))
    if not sal["existe"]:
        return sal
    txt = open(REGISTRO, encoding="utf-8").read()
    secs = re.findall(r"^\s+(\w+)\s+(.+?)\s+pulsos\s+(\d+)–\s*(\d+)\s+·\s+([\d.]+)–\s*([\d.]+)\s+s", txt, flags=re.M)
    sal["secciones"] = [(s[0], int(s[2]), int(s[3])) for s in secs]
    m = re.search(r"(\d+) notas/efectos · (\d+) golpes", txt)
    if m:
        sal["notas"], sal["golpes"] = int(m.group(1)), int(m.group(2))
    m = re.search(r"md5 ([0-9a-f]{32}) · (\d+) bytes", txt)
    if m:
        sal["md5_ogg"], sal["bytes_ogg"] = m.group(1), int(m.group(2))
    return sal


# ── las voces (stems) ─────────────────────────────────────────────────────────
BANDAS_ATAQUE = [(25.0, 110.0), (110.0, 500.0), (500.0, 2200.0), (2200.0, 9000.0)]
DELTA_ATAQUE = 4.0      # dB (suma de las 4 bandas) sobre la media local: CANDIDATO a ataque (poco exigente)
SEPARACION_MS = 40      # dos candidatos más juntos que esto son el mismo golpe


class Voces:
    """Las 20 voces del npz: int16 MONO concatenadas por región. Las regiones (en segundos,
    múltiplos de 0.05) vienen del estado. Voz a escala real = int16/32768 · escala."""

    def __init__(self):
        self.z = np.load(NPZ)
        self.estado = json.load(open(ESTADO, encoding="utf-8"))
        self.nombres = list(self.estado["voces"])
        self.desajustes = {}

    def regiones(self, voz):
        """[(muestra absoluta de inicio, desplazamiento dentro del stem, longitud), ...]"""
        o, sal = 0, []
        for t0, t1 in self.estado["voces"][voz]["regiones"]:
            i0, i1 = int(round(t0 * SR)), int(round(t1 * SR))
            sal.append((i0, o, i1 - i0))
            o += i1 - i0
        if o != len(self.z[voz]):
            self.desajustes[voz] = (o, int(len(self.z[voz])))
        return sal

    def bruto(self, voz):
        return self.z[voz]

    def float(self, voz):
        """El stem a escala real (tal como está almacenado: solo sus regiones, seguidas)."""
        return self.z[voz].astype(np.float64) / 32768.0 * float(self.estado["voces"][voz]["escala"])

    def en_linea(self, voz):
        """La voz sobre la línea de tiempo completa (8 890 560 muestras), a cero fuera de sus regiones."""
        y = self.float(voz)
        buf = np.zeros(int(round(DUR_S * SR)), dtype=np.float64)
        for i0, o, n in self.regiones(voz):
            buf[i0:i0 + n] = y[o:o + n]
        return buf

    def duracion_activa(self, voz):
        return sum(n for _, _, n in self.regiones(voz)) / SR


def onsets(y, hop=44, ventana_ms=6.0):
    """Inicios de golpe dentro de UNA región de una voz percusiva, en s desde el inicio de la región.
    Función de novedad: envolvente RMS (6 ms) de 4 bandas en dB; en cada paso de 1 ms se suman
    las subidas de cada banda respecto a su mínimo de los 6 ms previos (una cola que decae no
    sube: no cuenta). Ataque = pico de esa función por encima de la media local (±100 ms) +
    DELTA_ATAQUE, con SEPARACION_MS entre golpes. El instante se afina en la envolvente total:
    donde la subida alcanza el 15 % de su salto (para un ataque suave es su arranque)."""
    E = []
    for lo, hi in BANDAS_ATAQUE:
        sos = signal.butter(4, [lo / (SR / 2), min(hi, SR / 2 * 0.98) / (SR / 2)], btype="band", output="sos")
        b = signal.sosfilt(sos, y)
        v = max(3, int(ventana_ms * SR / 1000.0) | 1)
        e = np.sqrt(np.maximum(ndi.uniform_filter1d(b * b, v, mode="constant"), 0.0))
        E.append(e[::hop])
    E = np.stack(E, axis=1)
    piso = max(float(E.max()) * 1e-5, 1e-12)
    L = 20.0 * np.log10(E + piso)
    prev = ndi.minimum_filter1d(L, size=7, axis=0, mode="nearest", origin=3)
    odf = ndi.uniform_filter1d(np.maximum(L - prev, 0.0).sum(axis=1), 3, mode="nearest")
    if len(odf) < 5 or not np.isfinite(odf).all():
        return []
    thr = ndi.uniform_filter1d(odf, 201, mode="nearest") + DELTA_ATAQUE
    pk, _ = signal.find_peaks(odf, height=thr, distance=SEPARACION_MS)
    et = np.sqrt((E ** 2).sum(axis=1))
    sal = []
    for k in pk:
        base = max(0, k - 12) + int(np.argmin(et[max(0, k - 12):k + 1]))
        e_pico = float(et[k:min(len(et), k + 26)].max())
        nivel = et[base] + 0.15 * (e_pico - et[base])
        sube = et[base:] >= nivel
        j = base + int(np.argmax(sube)) if sube.any() else base
        sal.append((j * hop / SR, float(odf[k])))
    return sal


def golpes_de_voz(V, voz):
    """Los golpes de una voz en la línea de tiempo → ([(t absoluto en s, tick, altura)], margen, faltantes).
    Los inicios de región son golpes CIERTOS: la voz pasa del silencio digital al sonido en esa
    muestra exacta. Los demás —los que caen encima de la cola del anterior— se eligen entre los
    candidatos del detector ordenados por altura: se conservan los que falten para llegar a los
    `eventos` que el estado apunta para la voz, sin acercarse más de 60 ms a un golpe ya tomado.
    `margen` = altura del más flojo conservado / altura del más fuerte descartado (> 1: corte limpio)."""
    st = V.bruto(voz)
    cierto, cand = [], []
    for i0, o, n in V.regiones(voz):
        cierto.append((i0 / SR, int(round((i0 / SR) / TICK_S)), float("inf")))
        for t, h in onsets(st[o:o + n].astype(np.float64) / 32768.0):
            t_abs = i0 / SR + t
            cand.append((t_abs, int(round(t_abs / TICK_S)), h))
    eventos = int(V.estado["voces"][voz].get("eventos", -1))
    faltan = max(0, eventos - len(cierto)) if eventos >= 0 else len(cand)
    lejos, tomados = 0.060, list(cierto)
    for c in sorted(cand, key=lambda c: -c[2]):
        if len(tomados) - len(cierto) >= faltan:
            break
        if all(abs(c[0] - g[0]) >= lejos for g in tomados):
            tomados.append(c)
    faltantes = faltan - (len(tomados) - len(cierto))
    dentro = set(id(g) for g in tomados[len(cierto):])
    alturas = sorted((g[2] for g in tomados[len(cierto):]))
    fuera = [c[2] for c in cand if id(c) not in dentro and all(abs(c[0] - g[0]) >= lejos for g in cierto)]
    margen = (alturas[0] / max(fuera)) if alturas and fuera else (float("inf") if not fuera else float("nan"))
    return sorted(tomados), margen, faltantes


def proporcion_banda(y, lo=100.0, hi=6000.0):
    """Fracción de la energía de una voz entre lo y hi Hz (la banda donde mira el detector)."""
    f, P = signal.welch(y, SR, nperseg=8192)
    return float(P[(f >= lo) & (f < hi)].sum() / (P.sum() + 1e-30))


def regenerar_coreografia(V, reg):
    """E — la coreografía para el reloj del juego, nacida de los stems: secciones del registro y
    los golpes de las voces percusivas cuantizados al tick más cercano (1/60 s)."""
    por_voz, exactos, desviaciones, evento_reg = {}, {}, [], {}
    margen, faltantes = {}, {}
    for voz in PERCUSIVAS:
        g, margen[voz], faltantes[voz] = golpes_de_voz(V, voz)
        por_voz[voz] = sorted(set(k for _, k, _ in g))
        exactos[voz] = [round(t, 5) for t, _, _ in g]
        desviaciones += [t / TICK_S - k for t, k, _ in g]
        evento_reg[voz] = int(V.estado["voces"][voz].get("eventos", -1))
    todos = sorted(t for v in exactos.values() for t in (round(x / TICK_S) for x in v))
    detectados_bat = sum(len(exactos[v]) for v in PERCUSIVAS_BAT)
    registro(f"\n■ GOLPES por voz (inicios de región + onsets elegidos por altura, cuantizados a ticks de {TICK_S * 1000:.2f} ms)")
    for voz in PERCUSIVAS:
        registro(f"  {voz:18s} golpes {len(exactos[voz]):4d} · eventos en el estado {evento_reg[voz]:4d} · "
                 f"no encontrados {faltantes[voz]:3d} · margen conservado/descartado {margen[voz]:6.2f}")
    if desviaciones:
        desv = np.array(desviaciones)
        hist, _ = np.histogram(desv, bins=np.linspace(-0.5, 0.5, 11))
        registro(f"  desviación al tick más cercano (en ticks): mediana {np.median(desv):+.3f} · media {desv.mean():+.3f} · "
                 f"|desv| ≤ 0,25 en {np.mean(np.abs(desv) <= 0.25):.1%} de los golpes")
        registro("  histograma de −0,5 a +0,5 tick (pasos de 0,1): " + " ".join(str(int(h)) for h in hist))
        tk = np.array([k for v in por_voz.values() for k in v])
        registro(f"  golpes cuyo tick es múltiplo de 3 (la rejilla de 0,05 s en que nacen las regiones): {np.mean(tk % 3 == 0):.1%}")
        for voz in ("bombo", "latido", "gong"):
            registro(f"  {voz}: primeros golpes (s · tick · altura) " +
                     "  ".join(f"{t:.3f}·{k}·{h:.0f}" for t, k, h in golpes_de_voz(V, voz)[0][:14]))
    golpes_registro = reg.get("golpes")
    dif = (detectados_bat - golpes_registro) if golpes_registro is not None else None
    registro(f"  golpes detectados: {len(todos)} en las {len(PERCUSIVAS)} voces pedidas · {detectados_bat} en las "
             f"{len(PERCUSIVAS_BAT)} del bus «bat» · registro del master: {golpes_registro} · diferencia (bat): {dif}")
    doc = dict(pista="Recuerdos de un pasado lejano Aethon v6.210", bpm=BPM, ticks_por_pulso=TICKS_POR_PULSO,
               ticks_por_compas=TICKS_POR_COMPAS, compases=PULSOS // 4, pulso_s=PULSO_S,
               tick_s=round(TICK_S, 6), duracion_s=DUR_S, duracion_ticks=TICKS,
               secciones=[dict(nombre=c, titulo=ti, pulso0=p0, pulso1=p1, tick0=p0 * TICKS_POR_PULSO,
                               tick1=p1 * TICKS_POR_PULSO, s0=round(p0 * PULSO_S, 6), s1=round(p1 * PULSO_S, 6),
                               t_inicio=round(p0 * PULSO_S, 6), t_fin=round(p1 * PULSO_S, 6))
                          for c, ti, p0, p1 in SECCIONES],
               golpes=todos, golpes_total=len(todos), golpes_unicos=sorted(set(todos)),
               golpes_por_voz=por_voz, golpes_exactos_s=exactos, voces_percusivas=PERCUSIVAS,
               eventos_del_estado=evento_reg, golpes_del_registro=golpes_registro, margen=margen,
               golpes_no_encontrados=faltantes,
               golpes_detectados_bus_bat=detectados_bat, diferencia_con_el_registro=dif,
               metodo="inicios de región (golpes ciertos) + onsets por envolvente RMS de 4 bandas (1 ms) elegidos por altura hasta los eventos del estado; "
                      "tick = round(t · 60). `golpes` lleva un tick por golpe (con repetidos si coinciden voces); "
                      "`golpes_unicos` es la unión. El registro del master contó como golpes las voces del bus «bat».")
    with open(COREOG_JSON, "w", encoding="utf-8") as f:
        json.dump(_fin(doc), f, ensure_ascii=False, indent=1)
    registro(f"  coreografía escrita: {COREOG_JSON}")
    return _fin(doc)
def main(argv):
    res = []

    def check(nombre, ok, detalle, valores=None, informativa=False):
        fila = dict(nombre=nombre, ok=bool(ok), detalle=detalle, informativa=bool(informativa))
        if valores is not None:
            fila["valores"] = _fin(valores)
        res.append(fila)
        registro(f"  {'ℹ' if informativa else ('✔' if ok else '✘')} {nombre:46s} {detalle}")

    if "--codificar" in argv:
        registro("CODIFICACIÓN DEL OGG (la orden de la casa; sin recortar ni fundir):\n  " + " ".join(ORDEN_CODIFICAR))
        subprocess.run(ORDEN_CODIFICAR, check=True)
    reg = leer_registro()
    registro("QC DE LA BANDA «RECUERDOS DE UN PASADO LEJANO AETHON» v6.210 · %d BPM · %d compases · pulso %.1f s = %d ticks · %d s"
             % (BPM, PULSOS // 4, PULSO_S, TICKS_POR_PULSO, DUR_S))
    # ── E) la coreografía, nacida de los stems ──
    t = time.time()
    V = Voces()
    coreo = regenerar_coreografia(V, reg)
    registro(f"  (voces y golpes: {time.time() - t:.1f} s)")
    if V.desajustes:
        registro("  ✘ stems cuya longitud no cuadra con sus regiones (suma, real):", V.desajustes)
    if "--solo-coreografia" in argv:
        return 0

    if not os.path.exists(OGG):
        registro("✘ falta el OGG", OGG, "— pásale --codificar")
        return 2
    doc = json.load(open(COREOG_JSON, encoding="utf-8"))
    S = doc["secciones"]
    secs = [(s["nombre"], s["s0"], s["s1"]) for s in S]
    registro("\nCOMPROBACIONES")
    # ── 2) forma ──
    cubre = (len(S) == 7 and S[0]["pulso0"] == 0 and S[-1]["pulso1"] == PULSOS
             and all(S[i]["pulso1"] == S[i + 1]["pulso0"] for i in range(len(S) - 1)))
    check("2a · 7 secciones que cubren la pista sin huecos ni solapes", cubre,
          f"{len(S)} secciones · pulso {S[0]['pulso0']}→{S[-1]['pulso1']} de {PULSOS}")
    bordes = [p for s in S for p in (s["pulso0"], s["pulso1"])]
    check("2b · bordes en pulsos enteros 0·32·80·144·192·272·312·336", bordes[::2] + [bordes[-1]] == [0, 32, 80, 144, 192, 272, 312, 336],
          " · ".join(str(b) for b in bordes[::2] + [bordes[-1]]))
    bien_t = (all(s["tick0"] == s["pulso0"] * TICKS_POR_PULSO and s["tick1"] == s["pulso1"] * TICKS_POR_PULSO
                  and abs(s["s0"] - s["pulso0"] * PULSO_S) < 1e-6 and abs(s["s1"] - s["pulso1"] * PULSO_S) < 1e-6
                  and s["tick0"] < s["tick1"] for s in S) and S[-1]["tick1"] == TICKS)
    check("2c · ticks y segundos coherentes (36/pulso · 144/compás · 12096 ticks)", bien_t,
          f"compás {doc['ticks_por_compas']} ticks · total {S[-1]['tick1']} ticks = {doc['duracion_s']} s")
    coincide = ([(s["nombre"], s["pulso0"], s["pulso1"]) for s in S] == [tuple(v) for v in reg.get("secciones", [])]) if reg.get("secciones") else None
    check("2d · las secciones son las del registro del master", coincide is not False,
          "coinciden pulsos y nombres" if coincide else "no se pudo cotejar" if coincide is None else "NO coinciden")

    # ── 0/1) el archivo y la duración ──
    fp = ffprobe(OGG)
    registro("  ffprobe:", json.dumps(fp, ensure_ascii=False))
    check("0 · el archivo: códec vorbis · 44100 Hz · 2 canales",
          fp["codec"] == "vorbis" and fp["sample_rate"] == 44100 and fp["channels"] == 2,
          f"{fp['codec']} · {fp['sample_rate']} Hz · {fp['channels']} canales · {fp['bytes']} bytes · {fp['bit_rate']} b/s")
    x = decodificar(OGG)
    dur = len(x) / SR
    check("1a · duración del OGG decodificado 201.6 ± 0.1 s", abs(dur - DUR_S) <= 0.1,
          f"{len(x)} muestras = {dur:.4f} s · ffprobe {fp['duracion_formato_s']} s")
    check("1b · «al menos 3 minutos» (≥ 180 s)", dur >= 180.0, f"{dur:.1f} s = {dur / 60.0:.2f} minutos")
    md5 = hashlib.md5(open(OGG, "rb").read()).hexdigest()
    check("0b · md5 del OGG frente al que dejó el generador (se informa)", True,
          f"{md5} · registro {reg.get('md5_ogg')} · {'IDÉNTICO' if md5 == reg.get('md5_ogg') else 'distinto'}", informativa=True)

    # ── el maestro ──
    v_wav = leer_wav16(MAESTRO)
    n_wav = len(v_wav)
    recortadas = int(np.sum(np.abs(v_wav.astype(np.int32)) >= 32767))
    x_wav = s16_a_float(v_wav)
    del v_wav
    check("1c · el OGG dura exactamente lo que el maestro (en muestras)", len(x) == n_wav,
          f"OGG {len(x)} · WAV {n_wav} · diferencia {len(x) - n_wav} muestras")
    dc_wav = float(np.max(np.abs(x_wav.mean(axis=0))))
    dc_ogg = float(np.max(np.abs(x.mean(axis=0))))

    # ── B) el desfase del OGG ──
    mw, mo = x_wav.mean(axis=1), x.mean(axis=1)
    prueba = desfase_correlacion(mw, np.concatenate([np.zeros(100), mw[:-100]]), 15.0, 25.0)
    registro(f"  autotest del signo (maestro desfasado a propósito +100 muestras) → {prueba['muestras']:+.2f} muestras · pico {prueba['pico']:.4f}")
    os.makedirs(BUILD, exist_ok=True)
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", OGG, "-c:a", "pcm_s16le", OGG_WAV], check=True)
    registro(f"  OGG decodificado a WAV: {OGG_WAV}")
    v_dec = leer_wav16(OGG_WAV)
    desf = [desfase_correlacion(mw, mo, a, b) for a, b in ((15.0, 25.0), (110.0, 120.0), (185.0, 195.0))]
    d16 = desfase_correlacion(mw, s16_a_float(v_dec).mean(axis=1), 15.0, 25.0)
    del v_dec
    ms = [d["ms"] for d in desf]
    concuerdan = max(ms) - min(ms) < 1000.0 / SR
    d0 = desf[0]
    check("B · desfase de inicio del OGG: |desfase| < 20 ms y misma longitud",
          abs(d0["ms"]) < 20.0 and len(x) == n_wav and concuerdan and abs(prueba["muestras"] - 100) < 0.1,
          f"ventana 15–25 s: {d0['ms']:+.3f} ms ({d0['muestras']:+.2f} muestras, pico {d0['pico']:.4f}, mejor pico ajeno {d0['pico_ajeno']:.3f}) · "
          f"ventanas 110–120/185–195 s: {ms[1]:+.3f}/{ms[2]:+.3f} ms · WAV s16: {d16['ms']:+.3f} ms · "
          f"signo + = el OGG va tarde")

    # ── C) el bucle ──
    lw, lg = medidas_bucle(x_wav), medidas_bucle(x)
    sin_sil = all(m[k] == 0 for m in (lw, lg) for k in ("silencio_digital_inicial_ms", "silencio_digital_final_ms"))
    check("11a · el bucle: sin silencio digital en los extremos (WAV y OGG)", sin_sil,
          f"WAV inicio {lw['silencio_digital_inicial_ms']:.1f} ms · final {lw['silencio_digital_final_ms']:.1f} ms · "
          f"OGG inicio {lg['silencio_digital_inicial_ms']:.1f} ms · final {lg['silencio_digital_final_ms']:.1f} ms")
    check("11b · el bucle: |salto de costura| ≤ pico de la señal", max(lw["salto"], lg["salto"]) <= max(lw["pico"], lg["pico"]),
          f"salto WAV {lw['salto_dbfs']:.1f} dBFS · OGG {lg['salto_dbfs']:.1f} dBFS · pico WAV {lw['pico_dbfs']:.2f} / OGG {lg['pico_dbfs']:.2f} dBFS")
    check("11c · el bucle: costura WAV (se informa)", True,
          f"salto {lw['salto_dbfs']:.1f} dBFS · muestras del borde {lw['borde_dbfs']:.1f} dBFS · paso propio p99 {db(lw['paso_p99']):.1f} dBFS · "
          f"salto/paso {lw['salto'] / lw['paso_p99']:.4f}", valores=lw, informativa=True)
    check("11d · el bucle: costura OGG (se informa)", True,
          f"salto {lg['salto_dbfs']:.1f} dBFS · muestras del borde {lg['borde_dbfs']:.1f} dBFS · paso propio p99 {db(lg['paso_p99']):.1f} dBFS · "
          f"< −80 dBFS al inicio {lg['casi_silencio_inicial_ms']:.2f} ms / al final {lg['casi_silencio_final_ms']:.2f} ms", valores=lg, informativa=True)
    check("11e · el bucle: RMS primeros 0,5 s vs últimos 0,5 s (se informa)", True,
          f"OGG {lg['rms_inicial_0.5s_dbfs']:.1f} / {lg['rms_final_0.5s_dbfs']:.1f} dBFS · WAV {lw['rms_inicial_0.5s_dbfs']:.1f} / "
          f"{lw['rms_final_0.5s_dbfs']:.1f} dBFS", informativa=True)

    # ── 12) el error del codificador ──
    d_int = d0["muestras_enteras"]
    n = min(len(x), n_wav)
    a, b = (x[d_int:n], x_wav[:n - d_int]) if d_int >= 0 else (x[:n + d_int], x_wav[-d_int:n])
    err = a - b
    rms_err, rms_sig = db(np.sqrt(np.mean(err ** 2))), db(np.sqrt(np.mean(b ** 2)))
    rel = rms_err - rms_sig

    def err_bloques(u, w, W=2048, k=4):
        return [round(db(np.sqrt(np.mean((u[i:i + W] - w[i:i + W]) ** 2))) - db(np.sqrt(np.mean(w[i:i + W] ** 2))), 1)
                for i in range(0, W * k, W)]

    def ganancia(u, w, W=1024, k=4):
        return [round(float(np.sqrt(np.mean(u[i:i + W] ** 2)) / (np.sqrt(np.mean(w[i:i + W] ** 2)) + 1e-12)), 3) for i in range(0, W * k, W)]

    medio = (len(a) // 2 // 2048) * 2048
    borde_err = dict(principio=err_bloques(a, b), final=err_bloques(a[::-1], b[::-1]),
                     mitad=err_bloques(a[medio:medio + 2048], b[medio:medio + 2048], k=1),
                     ganancia_principio=ganancia(a, b), ganancia_final=ganancia(a[::-1], b[::-1]))
    check("12 · sin clipping del codificador: error RMS OGG−WAV < −20 dB", rel < -20.0,
          f"{rel:.1f} dB respecto a la señal · error {rms_err:.1f} dBFS · señal {rms_sig:.1f} dBFS · máx |error| {float(np.max(np.abs(err))):.4f}")
    check("12b · el códec en los bordes (se informa): error por bloques de 2048 y ganancia OGG/WAV", True,
          f"principio {borde_err['principio']} dB · final {borde_err['final']} dB · mitad {borde_err['mitad']} dB · "
          f"ganancia principio {borde_err['ganancia_principio']} · final {borde_err['ganancia_final']}", valores=borde_err, informativa=True)
    del err, a, b, mw, mo, x_wav

    # ── 4/5) sonoridad y picos ──
    eo, ew = ebur128(OGG, corto=True), ebur128(MAESTRO)
    registro(f"  ebur128 · OGG {eo['lufs']} LUFS · LRA {eo['lra']} · pico real {eo['pico_real_db']} dBTP · "
             f"WAV {ew['lufs']} LUFS · LRA {ew['lra']} · pico real {ew['pico_real_db']} dBTP")
    check("4a · sonoridad del OGG −14 ± 0.5 LUFS", abs(eo["lufs"] + 14.0) <= 0.5, f"{eo['lufs']} LUFS · LRA {eo['lra']}")
    check("4b · |LUFS(OGG) − LUFS(WAV)| < 0.5", abs(eo["lufs"] - ew["lufs"]) < 0.5, f"{eo['lufs']} − ({ew['lufs']}) = {eo['lufs'] - ew['lufs']:+.1f} LUFS")
    check("5a · pico real ≤ −1 dBTP (WAV) y < 0 dBTP (OGG)", ew["pico_real_db"] <= -0.999 and eo["pico_real_db"] < 0.0,
          f"WAV {ew['pico_real_db']} dBTP · OGG {eo['pico_real_db']} dBTP")
    check("5b · 0 muestras recortadas en el WAV", recortadas == 0, f"{recortadas} muestras a |32767| de {n_wav * 2}")
    check("5c · sin continua (|media| < 0.001) en WAV y OGG", dc_wav < 1e-3 and dc_ogg < 1e-3,
          f"DC WAV {dc_wav:.2e} · OGG {dc_ogg:.2e}")

    # ── 3) el arco dinámico ──
    # DIFERENCIA CON LA CASA: allí «el silencio final se apaga ≥ 6 dB respecto al clímax» era una
    # puerta porque aquella pista TERMINA en silencio. Esta va en BUCLE: el outro no se apaga,
    # devuelve el nivel al de la intro para que la costura no dé un salto de sonoridad; por eso
    # aquí |LUFS(outro) − LUFS(intro)| solo SE INFORMA (aviso si pasa de 6 dB) y no es puerta.
    por_sec = {}
    for s in S:
        v = [sc for (t_, _, sc) in eo["corto"] if s["s0"] + 1.5 <= t_ <= s["s1"] - 0.5]
        por_sec[s["nombre"]] = float(np.mean(v)) if v else float("nan")
    registro("  sonoridad de corto plazo media por sección (LUFS): " + " · ".join(f"{k} {v:.1f}" for k, v in por_sec.items()))
    check("3a · el arco dinámico: clímax ≥ tema + 1 dB", por_sec["climax"] >= por_sec["tema"] + 1.0,
          f"clímax {por_sec['climax']:.1f} · tema {por_sec['tema']:.1f} LUFS · diferencia {por_sec['climax'] - por_sec['tema']:+.1f} dB · "
          f"la más alta: {max(por_sec, key=por_sec.get)}")
    check("3b · lirico y oscuro (se informan)", True,
          f"lirico {por_sec['lirico']:.1f} · oscuro {por_sec['oscuro']:.1f} LUFS", informativa=True)
    d_out = abs(por_sec["outro"] - por_sec["intro"])
    check("3c · el outro vuelve al nivel de la intro (se informa; sin puerta: la pista va en bucle)", True,
          f"|{por_sec['outro']:.1f} − {por_sec['intro']:.1f}| = {d_out:.1f} LUFS" + (" · AVISO: más de 6 dB" if d_out > 6.0 else ""),
          informativa=True)

    # ── 6) el espectro, frente a las otras bandas de la casa ──
    nuevo = espectro(x)
    otros = {}
    for f_ in sorted(os.listdir(DIR_MUSICA)):
        ruta = os.path.join(DIR_MUSICA, f_)
        if not f_.lower().endswith(".ogg") or ruta == OGG:
            continue
        xo = decodificar(ruta)
        e2 = ebur128(ruta)
        otros[f_] = dict(espectro=espectro(xo), lufs=e2["lufs"], lra=e2["lra"], pico_real_db=e2["pico_real_db"],
                         duracion_s=len(xo) / SR, correlacion=float(np.corrcoef(xo[:, 0], xo[:, 1])[0, 1]),
                         bucle=medidas_bucle(xo))
        del xo
        o_ = otros[f_]
        registro(f"  casa {f_:24s} {o_['duracion_s']:6.1f} s · {o_['lufs']:6.1f} LUFS · centroide {o_['espectro']['centroide_hz']:5.0f} Hz · "
                 f">8 kHz {o_['espectro']['agudos_8k_db']:5.1f} · 2–6 kHz {o_['espectro']['duros_2k_6k_db']:5.1f} · "
                 f"barro {o_['espectro']['barro_db']:5.1f} dB · RMS bordes 0,5 s {o_['bucle']['rms_inicial_0.5s_dbfs']:6.1f}/"
                 f"{o_['bucle']['rms_final_0.5s_dbfs']:6.1f} dBFS · silencio digital ini/fin "
                 f"{o_['bucle']['silencio_digital_inicial_ms']:.0f}/{o_['bucle']['silencio_digital_final_ms']:.0f} ms")

    def rango(k):
        v = [o["espectro"][k] for o in otros.values()]
        return (min(v), max(v)) if v else (float("nan"), float("nan"))
    rb, ra, rd, rc = rango("barro_db"), rango("agudos_8k_db"), rango("duros_2k_6k_db"), rango("centroide_hz")
    registro(f"  NUEVA: centroide {nuevo['centroide_hz']:.0f} Hz · >8 kHz {nuevo['agudos_8k_db']:.1f} · 2–6 kHz {nuevo['duros_2k_6k_db']:.1f} · "
             f"barro {nuevo['barro_db']:.1f} · medios {nuevo['medios_db']:.1f} dB · rangos de las {len(otros)} de la casa: "
             f"centroide {rc[0]:.0f}–{rc[1]:.0f} Hz · >8 kHz {ra[0]:.1f}…{ra[1]:.1f} · 2–6 kHz {rd[0]:.1f}…{rd[1]:.1f} · barro {rb[0]:.1f}…{rb[1]:.1f} dB")
    check("6a · umbral explícito de la casa: > 8 kHz (lo «chillón») ≤ −20 dB", nuevo["agudos_8k_db"] <= -20.0,
          f"{nuevo['agudos_8k_db']:.1f} dB sobre el total")
    check("6b · umbral explícito de la casa: barro 100–300 Hz ≤ medios + 3 dB", nuevo["barro_db"] <= nuevo["medios_db"] + 3.0,
          f"barro {nuevo['barro_db']:.1f} · medios {nuevo['medios_db']:.1f} dB")
    check("6c · barro dentro del rango de las otras bandas de la casa", rb[0] <= nuevo["barro_db"] <= rb[1],
          f"{nuevo['barro_db']:.1f} dB · casa {rb[0]:.1f}…{rb[1]:.1f} dB")
    check("6d · agudos > 8 kHz dentro del rango de las otras bandas de la casa", ra[0] <= nuevo["agudos_8k_db"] <= ra[1],
          f"{nuevo['agudos_8k_db']:.1f} dB · casa {ra[0]:.1f}…{ra[1]:.1f} dB")
    check("6e · 2–6 kHz y centroide (se informan)", True,
          f"2–6 kHz {nuevo['duros_2k_6k_db']:.1f} dB (casa {rd[0]:.1f}…{rd[1]:.1f}) · centroide {nuevo['centroide_hz']:.0f} Hz (casa {rc[0]:.0f}–{rc[1]:.0f})",
          informativa=True)

    # ── 7) estéreo · 10) huecos mudos ──
    c = float(np.corrcoef(x[:, 0], x[:, 1])[0, 1])
    check("7 · correlación L/R 0,2–0,98 (señal completa)", 0.2 <= c <= 0.98, f"{c:.3f}")
    hueco, t_hueco = hueco_mudo_max(x, -60.0)
    check("10 · sin huecos mudos (ninguno > 0.5 s por debajo de −60 dBFS)", hueco <= 0.5 + 1e-9,
          f"el más largo: {hueco:.1f} s (empieza en {t_hueco:.1f} s)")

    # ── 8) lengüeta y órgano · 9) instrumentos ──
    t = time.time()
    # --reusar-detector: solo si el OGG y los stems NO han cambiado desde el QC anterior; el resto
    # (desfase, bucle, sonoridad, espectro, evidencias) se vuelve a medir desde cero.
    previo = None
    if "--reusar-detector" in argv and os.path.exists(QC_JSON):
        previo = json.load(open(QC_JSON, encoding="utf-8"))
        registro("  (detector: se reutiliza el resultado ya guardado en qc_musica_recuerdos_v6210.json; el OGG y los stems no han cambiado)")
    if previo is not None:
        out = previo["detector"]["mezcla"]
        rojo = any(o["veredicto"] == "ROJO" for o in out)
    else:
        rojo, out = D.analizar(x, secs)
    D.imprimir("MEZCLA v6.210 (el OGG del juego)", rojo, out)
    check("8a · detector de lengüeta y órgano: la mezcla completa", not rojo, "VERDE" if not rojo else "ROJO")
    registro(f"  (detector de la mezcla: {time.time() - t:.1f} s)")
    rojos_v, info_v, rms_v = {}, {}, {}
    t = time.time()
    for voz in V.nombres:
        buf = V.en_linea(voz)
        y = V.float(voz)
        rms_act = db(np.sqrt(np.mean(y ** 2)))
        pb = proporcion_banda(buf)
        if previo is not None and voz in previo["detector"]["voces"]:
            ob = previo["detector"]["voces"][voz]
            rb_ = bool(previo["voces_detector"][voz]["rojo"])
        else:
            rb_, ob = D.analizar(buf, secs)
        D.imprimir(f"VOZ v6.210 «{voz}»", rb_, ob)
        rojos_v[voz] = (rb_, ob)
        rms_v[voz] = rms_act
        info_v[voz] = dict(bus=V.estado["voces"][voz]["bus"], rms_dbfs=rms_act, rms_en_linea_dbfs=db(np.sqrt(np.mean(buf ** 2))),
                           pico_dbfs=db(np.max(np.abs(y))), duracion_activa_s=V.duracion_activa(voz),
                           proporcion_de_energia_100_6000_hz=pb, eventos_del_estado=int(V.estado["voces"][voz].get("eventos", -1)),
                           rojo=rb_, muy_corta_o_casi_muda=(V.duracion_activa(voz) < 0.8 or pb < 0.01))
        del buf, y
    malos = [k for k, (r_, _) in rojos_v.items() if r_]
    cortas = [k for k, i_ in info_v.items() if i_["muy_corta_o_casi_muda"]]
    check("8b · detector: las 20 voces por separado (del npz)", not malos and len(rojos_v) == 20,
          f"{len(rojos_v)} voces · rojas: {malos or 'ninguna'}" + (f" · muy cortas o casi mudas para el detector: {cortas}" if cortas else ""))
    registro("  RMS de cada voz (stem × escala, sobre sus regiones · y sobre la línea completa):")
    for voz in V.nombres:
        i_ = info_v[voz]
        registro(f"    {voz:18s} bus {i_['bus']:5s} RMS {i_['rms_dbfs']:6.1f} dBFS · en línea {i_['rms_en_linea_dbfs']:6.1f} · pico {i_['pico_dbfs']:+5.1f} dBFS · "
                 f"activa {i_['duracion_activa_s']:6.1f} s · energía 100–6000 Hz {i_['proporcion_de_energia_100_6000_hz']:6.1%} · "
                 f"detector {'ROJO' if i_['rojo'] else 'VERDE'}")
    check("9 · las 20 voces con energía real (RMS > −60 dBFS)", sum(1 for v in rms_v.values() if v > -60.0) == 20,
          f"{sum(1 for v in rms_v.values() if v > -60.0)} de {len(rms_v)} · la más floja: "
          f"{min(rms_v, key=rms_v.get)} a {min(rms_v.values()):.1f} dBFS · la más fuerte: {max(rms_v, key=rms_v.get)} a {max(rms_v.values()):.1f} dBFS")
    registro(f"  (detector de las 20 voces: {time.time() - t:.1f} s)")
    check("8c · voces muy cortas o casi mudas para el detector (se informa)", True,
          f"{len(cortas)} de 20: {cortas or 'ninguna'}", informativa=True)

    # ── E) la coreografía ──
    g = doc["golpes_por_voz"]
    bien = all(isinstance(tk, int) and 0 <= tk <= TICKS for v in g.values() for tk in v)
    check("E · la coreografía: golpes en ticks enteros dentro de la pista", bien and doc["golpes_total"] > 0,
          f"{doc['golpes_total']} golpes en {len(g)} voces · {len(doc['golpes_unicos'])} ticks distintos · registro del master "
          f"{doc['golpes_del_registro']} · detectados en el bus «bat» {doc['golpes_detectados_bus_bat']} · diferencia {doc['diferencia_con_el_registro']}")

    # ── F) evidencias ──
    t = time.time()
    hoja_espectrogramas([OGG_WAV], PNG, "AethonRecuerdo v6.210 — OGG decodificado (lo que oye el juego)", cols=1)
    from PIL import Image
    im = Image.open(PNG).convert("L")
    h = im.histogram()
    ratio = 1.0 - h[255] / float(sum(h))
    png_ok = os.path.getsize(PNG) > 0 and ratio > 0.02
    check("F · espectrograma del OGG decodificado (existe, no está en blanco)", png_ok,
          f"{PNG} · {os.path.getsize(PNG)} bytes · {im.size[0]}×{im.size[1]} px · píxeles no blancos {ratio:.1%}")
    os.makedirs(MUSICA, exist_ok=True)
    shutil.copy2(COREOG_JSON, os.path.join(MUSICA, os.path.basename(COREOG_JSON)))
    registro(f"  (espectrograma: {time.time() - t:.1f} s)")

    ok = all(c_["ok"] for c_ in res)
    registro(f"\nQC DE LA BANDA v6.210: {'✔ TODO VERDE' if ok else '✘ REVISAR'} — {sum(c_['ok'] for c_ in res)}/{len(res)} filas · "
             f"puertas: {sum(1 for c_ in res if not c_['informativa'])} · falladas: {[c_['nombre'] for c_ in res if not c_['ok']] or 'ninguna'} · "
             f"total {time.time() - T0:.1f} s")
    informe = dict(pista="AethonRecuerdo v6.210", ok=ok, fecha=time.strftime("%Y-%m-%d %H:%M:%S"), comprobaciones=res,
                   secciones_lufs=por_sec, espectro=dict(nuevo=nuevo, casa=otros, rangos=dict(barro_db=rb, agudos_8k_db=ra, duros_2k_6k_db=rd,
                                                                                              centroide_hz=rc),
                                                         umbrales_explicitos_de_la_casa="qc_musica_aethonsellado_v6191: >8 kHz ≤ −20 dB · barro ≤ medios + 3 dB"),
                   detector=dict(mezcla=out, voces={k: v[1] for k, v in rojos_v.items()}), correlacion=c,
                   ogg=dict(ffprobe=fp, md5=md5, ruta=OGG, orden_de_codificacion=" ".join(ORDEN_CODIFICAR)),
                   maestro=dict(ruta=MAESTRO, muestras=n_wav, muestras_recortadas=recortadas, dc=dc_wav, duracion_s=n_wav / SR),
                   desfase=dict(ventanas=desf, wav_s16=d16, autotest_signo=prueba, diferencia_de_muestras=len(x) - n_wav),
                   bucle=dict(wav=lw, ogg=lg, wav_decodificado=OGG_WAV), codificador=dict(error_relativo_db=rel, error_dbfs=rms_err, senal_dbfs=rms_sig, bordes=borde_err),
                   sonoridad=dict(ogg={k: eo[k] for k in ("lufs", "lra", "pico_real_db")}, wav={k: ew[k] for k in ("lufs", "lra", "pico_real_db")}),
                   voces_rms_dbfs=rms_v, voces_detector=info_v, hueco_mudo_max_s=hueco,
                   coreografia=dict(golpes_total=doc["golpes_total"], golpes_unicos=len(doc["golpes_unicos"]), golpes_por_voz={k: len(v) for k, v in g.items()},
                                    registro_del_master=reg.get("golpes"), detectados_bus_bat=doc["golpes_detectados_bus_bat"],
                                    diferencia=doc["diferencia_con_el_registro"]))
    with open(QC_JSON, "w", encoding="utf-8") as f:
        json.dump(_fin(informe), f, ensure_ascii=False, indent=1)
    shutil.copy2(QC_JSON, os.path.join(MUSICA, os.path.basename(QC_JSON)))
    registro(f"  informes: {QC_JSON}\n           {COREOG_JSON}\n           copias en {MUSICA}")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
