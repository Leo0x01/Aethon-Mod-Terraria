#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
forense_fxc_v6191.py — LA AUTOPSIA DEL BINARIO QUE EL JUEGO CARGA (v6.191).

La letra: «revisa bien el codigo ya que solo aparece la mitad del rayo
concentrado 2, compara con la version de commit anteriores el 6.188».

El juego NO lee el .fx: lee el .fxc (el binario fx_2_0 con el ps_3_0 dentro).
Este script saca el bytecode del pixel shader DEL .fxc, lo transpila con el
MOJOSHADER_parse REAL de libFNA3D (el parser del juego) y lista LOS LITERALES
de coma flotante que viven en el shader compilado — así se sabe qué sobres
tiene de verdad el binario, no qué dice el fuente.

  · la v6.190 debe mostrar la envolvente ESTRECHA (0.08 · 0.30 · 0.92 · 0.70)
    y la rejilla pixel-art (72 · 26)  → «solo aparece la mitad»;
  · la v6.191 debe mostrar la envolvente de la v6.188 (0.0/0.22 · 1.0/0.78)
    y NINGÚN literal de rejilla.

Uso: python3 tools/forense_fxc_v6191.py <a.fxc> [b.fxc ...]
"""
import ctypes
import re
import struct
import sys

LIB = "/tmp/tml/Libraries/Native/Linux/libFNA3D.so.0"
lib = ctypes.CDLL(LIB)
lib.MOJOSHADER_parse.restype = ctypes.c_void_p
lib.MOJOSHADER_parse.argtypes = [
    ctypes.c_char_p, ctypes.c_char_p, ctypes.c_char_p, ctypes.c_uint,
    ctypes.c_void_p, ctypes.c_uint, ctypes.c_void_p, ctypes.c_uint,
    ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p]
lib.MOJOSHADER_freeParseData.argtypes = [ctypes.c_void_p]

# EL LAYOUT REAL de MOJOSHADER_parseData en ESTA libFNA3D (medido con
# scripts/depura_parse_v6191.py — la lección: la tabla de 64-bit «de la
# literatura» ponía el output en +120 y aquí el GLSL vive en +24, con su
# longitud en +32 y el perfil en +16): error_count +0 · errors +8 ·
# profile +16 · output +24 · output_len +32 · instruction_count +36.
OFF_PERFIL, OFF_OUT, OFF_LEN = 16, 24, 32


def extraer_ps(data):
    """El objeto grande ps_3_0: [u32 tamaño][token 0xFFFF0300 …]."""
    token = b"\x00\x03\xff\xff"
    idx = data.find(token)
    if idx < 4:
        return None, None
    n = struct.unpack_from("<I", data, idx - 4)[0]
    return data[idx:idx + n], idx


def glsl_de(blob):
    pd = lib.MOJOSHADER_parse(b"glsl", None, blob, len(blob), None, 0, None, 0, None, None, None)
    if not pd:
        return None, ["parse NULL"], "?", 0
    n_err = ctypes.c_int.from_address(pd).value
    errs = []
    if n_err:
        ep = ctypes.c_void_p.from_address(pd + 8).value
        for i in range(n_err):
            m = ctypes.c_char_p.from_address(ep + i * 16 + 8).value
            errs.append(m.decode("utf-8", "replace") if m else "(sin mensaje)")
    perfil = ctypes.c_char_p.from_address(pd + OFF_PERFIL).value
    ptr = ctypes.c_void_p.from_address(pd + OFF_OUT).value
    ln = ctypes.c_int.from_address(pd + OFF_LEN).value
    glsl = ctypes.string_at(ptr, ln).decode("utf-8", "replace") if (ptr and ln > 0) else ""
    ninstr = ctypes.c_int.from_address(pd + 36).value
    lib.MOJOSHADER_freeParseData(pd)
    return glsl, errs, (perfil or b"?").decode(), ninstr


def main():
    if len(sys.argv) < 2:
        print("uso: forense_fxc_v6191.py <a.fxc> [...]")
        return 2
    for ruta in sys.argv[1:]:
        data = open(ruta, "rb").read()
        blob, off = extraer_ps(data)
        print(f"== {ruta} ({len(data)} bytes) · ps_3_0 en +{off} · {len(blob) if blob else 0} bytes")
        if not blob:
            print("  ✘ no se encontró el objeto ps_3_0")
            continue
        glsl, errs, perfil, ninstr = glsl_de(blob)
        if glsl is None:
            print("  ✘", errs)
            continue
        lits = sorted({float(x) for x in re.findall(r"(?<![\w.])(\d+\.\d+)(?![\w.])", glsl)})
        print(f"  perfil {perfil} · GLSL {len(glsl)} caracteres · {ninstr} instrucciones · errores de parse: {len(errs)}")
        print("  literales flotantes del binario: " + ", ".join(f"{v:g}" for v in lits))
        # ── LAS FIRMAS ──
        # las FIRMAS: la v6.190 es la única con las zonas muertas exteriores
        # (0.08 y 0.92 — el cuerpo arranca en 0.08 y muere en 0.92); la
        # envolvente ancha se firma con su pluma 0.22 (el 0.78 se pliega en
        # el recíproco 1/0.22 = 4.54545, presente en las dos).
        estrecha = all(v in lits for v in (0.08, 0.92))
        ancha = (0.22 in lits) and not estrecha
        rejilla = (72.0 in lits) and (26.0 in lits)
        print(f"  envolvente: {'ESTRECHA v6.190 (0.08/0.30 · 0.92/0.70) — el cuerpo al 40 % del strip' if estrecha else ('ANCHA v6.188 (0.0/0.22 · 1.0/0.78) — el cuerpo lleno' if ancha else '¿? revisar a mano')}")
        print(f"  rejilla pixel-art (72 · 26): {'PRESENTE' if rejilla else 'AUSENTE'} · floor() en el GLSL: {len(re.findall(r'\bfloor\b', glsl))}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
