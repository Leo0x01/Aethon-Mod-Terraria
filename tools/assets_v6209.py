#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# assets_v6209.py — v6.209 — LOS ASSETS DE LAS ARMAS DE LA SFORJA, SANOS.
#
#   python3 tools/assets_v6209.py todo                 (lo que se corrió para la v6.209)
#   python3 tools/assets_v6209.py items                los 12 sprites de item
#   python3 tools/assets_v6209.py hojas                las tiras gigantes → hojas
#   python3 tools/assets_v6209.py verificar            EL FRENO: sale 1 si algo está mal
#
# EL client.log del usuario (AethonMod 6.207) tenía dos familias de error:
#  A) 12 × AssetLoadException: los ModItem de las 12 armas no tenían PNG.
#  B) 8 × «Texture2D creation failed (0x80070057)»: las tiras de 4 efectos
#     (y su _Glow) median 24592-39120 px de alto; la GPU rechaza cualquier
#     lado > 16384 px (las de perfil 10, > 8192).
# C) LO QUE LA v6.208 ROMPIÓ (descartada): supuso frames CUADRADOS y cambió
#    los Frames a ojo. FALSO: el manifiesto armas_sforja_v6205.json trae el
#    alto real de cada frame (300×240, 192×232…) y los Frames del .cs
#    coinciden con él en las 18 tiras. Aquí no se toca ningún Frames.
#
# LA REGLA DE LAS HOJAS (la que el .cs espera — ProyectilSForja.Libro):
#  · la hoja 0 lleva EL NOMBRE DE SIEMPRE (ExplosionRayo.png): es lo que tML
#    carga solo por ModProjectile.Texture — si no existe, el mod no carga;
#  · las siguientes son ExplosionRayo_1.png, _2.png… (y _Glow, _Glow_1…);
#  · todas menos la última traen POR_HOJA = techo(frames / nº de hojas)
#    frames completos, sin pasar de TOPE_LADO px de alto;
#  · el nº de hojas es el mínimo que cabe, así el .cs lo deduce solo.
import glob
import importlib.util
import json
import os
import sys
from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ_MOD = os.path.join(os.path.dirname(AQUI), 'AethonMod')
EFECTOS = os.path.join(RAIZ_MOD, 'Content', 'Effects', 'ArmasSForja')
MANIFIESTO = os.path.join(AQUI, 'armas_sforja_v6205.json')
INFORME = os.path.join(AQUI, 'sforja_hojas_v6209.json')
TOPE_LADO = 8192          # el límite de las GPUs de perfil 10: vale para todas
Image.MAX_IMAGE_PIXELS = None


def _cargar(nombre_py):
    espejo = importlib.util.spec_from_file_location(nombre_py[:-3], os.path.join(AQUI, nombre_py))
    modulo = importlib.util.module_from_spec(espejo)
    espejo.loader.exec_module(modulo)
    return modulo


def items():
    print('=== A) LOS 12 SPRITES DE ITEM QUE FALTABAN ===')
    _cargar('items_sforja_v6208.py').main()


def _geometria(frames, alto_frame):
    """El mínimo nº de hojas cuyo bloque de frames cabe en TOPE_LADO px."""
    import math
    hojas = 1
    while math.ceil(frames / hojas) * alto_frame > TOPE_LADO:
        hojas += 1
    return hojas, math.ceil(frames / hojas)


def _tira_completa(base, ancho, alto_total):
    """La tira entera: la original (alta) o la reconstruida desde sus hojas,
    para que rebañar dos veces dé exactamente lo mismo."""
    im = Image.open(os.path.join(EFECTOS, base + '.png')).convert('RGBA')
    if im.size == (ancho, alto_total):
        return im
    partes, k = [im], 1
    while os.path.exists(os.path.join(EFECTOS, f'{base}_{k}.png')):
        partes.append(Image.open(os.path.join(EFECTOS, f'{base}_{k}.png')).convert('RGBA'))
        k += 1
    im = Image.new('RGBA', (ancho, alto_total))
    y = 0
    for parte in partes:
        im.paste(parte, (0, y))
        y += parte.size[1]
    assert y == alto_total, f'{base}: las hojas previas suman {y} px, no {alto_total}'
    return im


def hojas():
    print('=== B) LAS TIRAS GIGANTES → HOJAS (nombre canónico en la hoja 0) ===')
    manifiesto = json.load(open(MANIFIESTO, encoding='utf-8'))
    if isinstance(manifiesto, dict):          # {"version":…, "armas":[…]} o {nombre: {…}}
        manifiesto = manifiesto.get('armas') or [dict(nombre=k, **v) for k, v in manifiesto.items()
                                                 if isinstance(v, dict)]
    informe = {}
    for arma in manifiesto:
        nombre, frames, alto, ancho = (arma['nombre'], int(arma['frames']),
                                       int(arma['h']), int(arma['w']))
        n_hojas, por_hoja = _geometria(frames, alto)
        fichas = {}
        for variante, base in (('tira', nombre), ('glow', nombre + '_Glow')):
            if n_hojas == 1:
                ruta = os.path.join(EFECTOS, base + '.png')
                assert Image.open(ruta).size == (ancho, frames * alto), \
                    f'{base}: {Image.open(ruta).size} != {(ancho, frames * alto)}'
                fichas[variante] = [base + '.png']
                continue
            im = _tira_completa(base, ancho, frames * alto)   # entera y en memoria
            nombres = []
            for i in range(n_hojas):
                desde = i * por_hoja
                hasta = min(frames, desde + por_hoja)
                # la hoja 0 se guarda ENCIMA de la tira original (ya está leída)
                destino = base + ('.png' if i == 0 else f'_{i}.png')
                im.crop((0, desde * alto, ancho, hasta * alto)).save(os.path.join(EFECTOS, destino))
                nombres.append(destino)
            fichas[variante] = nombres
        informe[nombre] = {'frames': frames, 'w': ancho, 'h': alto, 'porHoja': por_hoja,
                           'hojas': fichas['tira']}
        print(f'  {nombre}: {frames} f de {ancho}×{alto} → {n_hojas} hojas de {por_hoja} f '
              f'({por_hoja * alto} px) · {" ".join(fichas["tira"])}')
    json.dump(informe, open(INFORME, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print('→', os.path.relpath(INFORME, os.path.dirname(AQUI)))


def verificar():
    """EL FRENO: sale con 1 si hay algo que la GPU o tML no van a poder cargar."""
    import re
    fallos = []
    pngs = sorted(glob.glob(os.path.join(RAIZ_MOD, '**', '*.png'), recursive=True))
    for ruta in pngs:
        w, h = Image.open(ruta).size
        if max(w, h) > TOPE_LADO:
            fallos.append(f'{os.path.relpath(ruta, RAIZ_MOD)} mide {w}×{h}: un lado pasa de {TOPE_LADO} px')
    # el .cs y las hojas deben contar lo mismo
    if os.path.exists(INFORME):
        for nombre, d in json.load(open(INFORME, encoding='utf-8')).items():
            # tira: Nombre.png, Nombre_1.png… · glow: Nombre_Glow.png, Nombre_Glow_1.png…
            for i in range(len(d['hojas'])):
                for sufijo in ('', '_Glow'):
                    pagina = f'{nombre}{sufijo}' + ('.png' if i == 0 else f'_{i}.png')
                    ruta = os.path.join(EFECTOS, pagina)
                    if not os.path.exists(ruta):
                        fallos.append(f'falta la hoja {pagina}')
                        continue
                    esperado = (d['w'], (min(d['frames'], (i + 1) * d['porHoja']) - i * d['porHoja']) * d['h'])
                    if Image.open(ruta).size != esperado:
                        fallos.append(f'{os.path.basename(ruta)}: {Image.open(ruta).size} != {esperado}')
            # el Frames del .cs = los frames del manifiesto
            for cs in glob.glob(os.path.join(RAIZ_MOD, 'Content', '**', '*.cs'), recursive=True):
                texto = open(cs, encoding='utf-8-sig', errors='replace').read()
                m = re.search(r'Asset\s*=>\s*"' + re.escape(nombre) + r'"\s*;\s*\n\s*.*?Frames\s*=>\s*(\d+)', texto)
                if m and int(m.group(1)) != d['frames']:
                    fallos.append(f'{os.path.basename(cs)}: {nombre} declara {m.group(1)} frames y su tira tiene {d["frames"]}')
    for nombre in ('RayoVelozItem', 'BolaTormentaItem', 'OndaDelAlbaItem', 'ClamorSeptimoItem',
                   'SelloDelEscribaItem', 'FiloTreintaSolesItem', 'BovedaDelReyItem', 'EscaleraBethelItem',
                   'LanzaDolorItem', 'PurpuraImposibleItem', 'BalanzaArcangelItem', 'JuegoDelCazadorItem'):
        if not os.path.exists(os.path.join(RAIZ_MOD, 'Content', 'Weapons', 'ArmasSForja', nombre + '.png')):
            fallos.append(f'falta el sprite del item {nombre}')
    print(f'=== EL FRENO: {len(pngs)} PNG revisados · {len(fallos)} fallos ===')
    for f in fallos:
        print('  ✗', f)
    return 1 if fallos else 0


if __name__ == '__main__':
    orden = sys.argv[1] if len(sys.argv) > 1 else 'todo'
    if orden in ('todo', 'items'):
        items()
    if orden in ('todo', 'hojas'):
        hojas()
    if orden in ('todo', 'items', 'hojas'):
        orden = 'verificar'
    sys.exit(verificar())
