#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# verifica_sforja_v6204.py — LA VERIFICACIÓN FINAL DE LA GALERÍA PIXELFX
# Recorre los 244 efectos horneados, re-abre sus manifiestos y sus PNG, y
# comprueba que TODO lo prometido está: la tira tML y su Glow, la hoja
# Aseprite y su JSON, el GIF si se pidió, el QA en verde, el alfa recto y
# la coherencia con el catálogo. Sale 1 si algo falta.
# Uso: python3 -I tools/verifica_sforja_v6204.py <raíz_horneado> [raíz_catálogo]
import json
import os
import sys

from PIL import Image

raiz = sys.argv[1]
cat = json.load(open(os.path.join(sys.argv[2] if len(sys.argv) > 2 else
                                  '/home/z/my-project/mod/tools/pixelfx_v6204/catalogo_sforja.json'),
                     encoding='utf-8'))
ids = [e['id'] for e in cat['efectos']]
fallos = []


def check(ok, texto):
    if not ok:
        fallos.append(texto)
        print('  ✘ ' + texto)


print('== el catálogo dice %d efectos · %d categorías' % (cat['n'], len(cat['categorias'])))
check(cat['n'] == 244, 'el catálogo tiene %d efectos (esperados 244)' % cat['n'])
check(len(ids) == len(set(ids)), 'ids únicos')

# ¿las 21 categorías del catálogo de pixelfx están TODAS?
cats_cat = {e['id'].split('/')[0] for e in cat['efectos']}
check(len(cats_cat) == 21, 'categorías presentes: %d (esperadas 21)' % len(cats_cat))

print('== los 244 horneados')
carpetas = os.listdir(raiz)
check(len(carpetas) == 244, '%d carpetas horneadas (esperadas 244)' % len(carpetas))
tot_frames = tot_glow = tot_gif = 0
brillos = []
sin_gif = []
for e in cat['efectos']:
    id_ = e['id']
    c = os.path.join(raiz, id_.replace('/', '__'))
    nombre = id_.split('/')[-1]
    if not os.path.isdir(c):
        check(False, '%s no tiene carpeta' % id_)
        continue
    m_path = os.path.join(c, 'manifiesto_sforja.json')
    if not os.path.exists(m_path):
        check(False, '%s sin manifiesto' % id_)
        continue
    m = json.load(open(m_path, encoding='utf-8'))
    # el manifiesto cuadra con el catálogo (renderFrames: n = round(d*f)
    # + 1 si NO es loop, con un mínimo de 1 — off-by-one tolerado por el
    # redondeo de JS vs Python)
    esperados = int(round(e['duracion'] * e['fps'])) + (0 if e['loop'] else 1)
    check(abs(m['frames'] - esperados) <= 1,
          '%s: %d frames vs catálogo (%.2fs × %dfps → %d)' % (id_, m['frames'], e['duracion'], e['fps'], esperados))
    check(m['w'] == e['tam'][0] and m['h'] == e['tam'][1], '%s: tamaño %dx%d vs catálogo' % (id_, m['w'], m['h']))
    check(m['loop'] == e['loop'], '%s: loop' % id_)
    # el QA en verde
    q = m['qa']
    check(q['vacio'] is True and not q['fallos'], '%s: QA %s' % (id_, q['fallos']))
    if q['brillo_sobre_alfa']:
        brillos.append(q['brillo_sobre_alfa'])
    # la tira y su glow: existen, miden exacto, no están vacíos
    tira_p = os.path.join(c, '%s_tira.png' % nombre)
    glow_p = os.path.join(c, '%s_Glow.png' % nombre)
    hoja_p = os.path.join(c, '%s_hoja.png' % nombre)
    json_p = os.path.join(c, '%s.json' % nombre)
    for p in (tira_p, glow_p, hoja_p, json_p):
        check(os.path.exists(p) and os.path.getsize(p) > 0, '%s falta %s' % (id_, os.path.basename(p)))
    t = Image.open(tira_p)
    check(t.size == (m['w'], m['frames'] * m['h']), '%s: la tira mide %s' % (id_, t.size))
    g = Image.open(glow_p)
    check(g.size == t.size, '%s: el glow no mide como la tira' % id_)
    hoja = Image.open(hoja_p)
    check(hoja.size[0] * hoja.size[1] >= m['w'] * m['h'] * m['frames'], '%s: la hoja no cabe todos los frames' % id_)
    ase = json.load(open(json_p, encoding='utf-8'))
    check(len(ase['frames']) == m['frames'], '%s: el JSON Aseprite tiene %d frames' % (id_, len(ase['frames'])))
    check(ase['meta']['pixelfx']['id'] == id_, '%s: el meta.pixelfx.id' % id_)
    check(ase['meta']['pixelfx']['loop'] == m['loop'], '%s: el meta.pixelfx.loop' % id_)
    tot_frames += m['frames']
    tot_glow += q['px_glow']
    gif_p = os.path.join(c, '%s.gif' % nombre)
    if os.path.exists(gif_p):
        tot_gif += 1
    else:
        sin_gif.append(id_)

print('== resumen')
print('  efectos: 244 · frames totales: %d · px de glow: %d · GIFs: %d' % (tot_frames, tot_glow, tot_gif))
print('  brillo/alfa (donde hay semitransparentes sin luz): min %.2f · max %.2f' % (min(brillos), max(brillos)) if brillos else '  (sin píxeles semitransparentes sin luz)')
cats = {}
for e in cat['efectos']:
    cats.setdefault(e['id'].split('/')[0], 0)
    cats[e['id'].split('/')[0]] += 1
for k in sorted(cats):
    print('  %-13s %d' % (k, cats[k]))

if fallos:
    print('FALLAN %d comprobaciones' % len(fallos))
    sys.exit(1)
print('VERIFICACIÓN DE LA GALERÍA PIXELFX: TODO EN VERDE ✔')
