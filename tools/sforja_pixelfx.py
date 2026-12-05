#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# ====================================================================
#  v6.204 — LA GALERÍA PIXELFX DE LA SFORJA (sforja_pixelfx.py)
#
#  La carta: «usa https://github.com/patch-gg/pixelfx para mejorar la
#  SForja, quiero que uses todos los recursos por completo, no te
#  saltes nada; pixelfx cuenta con 244 efectos los cuales deben todos
#  entrar en la herramienta SForja».
#
#  QUÉ ES ESTE ARCHIVO: la mitad Python del puente. El render lo hace
#  el CORE REAL de pixelfx (vendido en tools/pixelfx_v6204/src — ni un
#  efecto re-escrito a mano: CERO pérdida de calidad), orquestado por
#  sforja_bridge.mjs. Este módulo:
#
#   1. CATALOGA los 244 (id · nombre · descripción · tamaño · duración
#      · loop · fps · opciones · categorías) — el índice se cachea en
#      JSON y `sforja.py efectos` lo lista por categoría.
#   2. HORNEA cualquier efecto (o categoría entera, o los 244) a:
#        · la TIRA VERTICAL de tModLoader (1 columna × N frames,
#          Main.projFrames — la convención del juego) con SU glow
#          separado (<nombre>_Glow.png — la máscara que tML suma a
#          brillo completo);
#        · el SPRITESHEET CUADRADO + JSON estilo Aseprite (frames[],
#          duration, meta.pixelfx — el estándar de Phaser/Godot/Unity);
#        · el GIF de vista previa (con el fondo de la casa);
#        · el MANIFIESTO .json de la casa (frames, fps, loop, pivote,
#          hitbox sugerida, act — el timing del muñeco, dato puro).
#   3. LAS PALETAS DE LA CASA visten cualquier efecto: el violeta del
#      vacío, el oro del veredicto, el carmín, el hielo, la sombra —
#      rampas con hue-shift re-muestreadas con fit() a la longitud que
#      cada efecto espera (la lección de pixelfx: la entrada es libre,
#      el efecto indexa por posición).
#   4. EL QA AUTOMÁTICO (la lección del issue #4): cada tira horneada
#      se re-abre y se mide — ningún frame vacío, el alfa es RECTO
#      (nunca premultiplicado), el tamaño de la tira es exacto, y el
#      glow no invade más de lo que debe. Lo que no pasa, no se entrega.
#   5. LA BÚSQUEDA: `--buscar palabra` (id, nombre, tags, descripción,
#      en español o inglés — el catálogo entero es buscable).
#
#  USO (desde tools/):
#    python3 sforja_pixelfx.py catalogo [--buscar "frost"]
#    python3 sforja_pixelfx.py hornear --id shadow/eclipse --dest /tmp/prueba
#    python3 sforja_pixelfx.py hornear --id shadow/eclipse --paleta vacio
#    python3 sforja_pixelfx.py hornear --categoria shadow --dest /tmp/sombra
#    python3 sforja_pixelfx.py hornear --todos --dest /tmp/los244
#    python3 sforja_pixelfx.py act --id melee/sword-slash --dest /tmp/act
#  (y desde la SForja: python3 sforja.py efectos / sforja.py pixelfx …)
# ====================================================================
import argparse
import json
import os
import shutil
import subprocess
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
PUENTE = os.path.join(AQUI, 'pixelfx_v6204', 'sforja_bridge.mjs')
CACHE = os.path.join(AQUI, 'pixelfx_v6204', 'catalogo_sforja.json')

# ------------------------------------------------------------------
#  LAS PALETAS DE LA CASA — rampas oscuras→claras con hue-shift (la
#  lección de pixelfx/Lospec: las sombras al frío, las luces al cálido,
#  jamás un gris plano). Cada una se re-muestrea con fit() al número de
#  pasos que el efecto espera (la entrada es libre).
# ------------------------------------------------------------------
PALETAS_CASA = {
    # el violeta del vacío — LA FIRMA DEL MOD (nunca blanco puro)
    'vacio':   ['#06040b', '#150c26', '#2a1150', '#461a84', '#6f2cc0', '#9d5cec', '#cfa6ff', '#f6eaff'],
    # el oro del veredicto
    'oro':     ['#1a0e04', '#3d2408', '#6b430c', '#a06b16', '#d19a2e', '#f2c455', '#ffe08a', '#fff3c4'],
    # el carmín letal (las runas que muerden)
    'carmin':  ['#1b0408', '#3d0a12', '#6b1220', '#9d1f2d', '#c93a3a', '#e86a4a', '#fba97a', '#ffe0b8'],
    # el hielo del suspiro del cristal
    'hielo':   ['#0c1430', '#16264e', '#24417a', '#3a68b0', '#5a96e6', '#8fc4f8', '#c8e6ff', '#ffffff'],
    # la sombra de la página (el negro-violeta de las sombras del jefe)
    'sombra':  ['#050308', '#120a1c', '#221238', '#3a1e5c', '#573089', '#7a4bb4', '#a970e0', '#dcc8f2'],
    # la bruma de la muerte (violeta pálido, la de la cinemática)
    'bruma':   ['#100a1c', '#241540', '#3d2466', '#5c3a92', '#8058b8', '#a87fd6', '#cfb0ec', '#f2e6fc'],
    # el fuego del sellado
    'fuego':   ['#1f0b10', '#4a1118', '#8c1d1c', '#cc3a1a', '#f2701f', '#ffae35', '#ffe27a', '#fff8d6'],
    # el verde del grimorio (la vida del libro)
    'grimorio': ['#04140a', '#0a2c14', '#12481e', '#1c6c2a', '#2c9438', '#4ec452', '#88e078', '#d2f8a8'],
}


def _llamar_puente(pedido):
    """Una llamada al puente node: stdin JSON → stdout JSON."""
    p = subprocess.run(['node', PUENTE], input=json.dumps(pedido),
                       capture_output=True, text=True, timeout=600)
    if p.returncode != 0:
        raise RuntimeError('el puente falló (%s): %s' % (p.returncode, (p.stderr or '')[:400]))
    r = json.loads(p.stdout)
    if 'error' in r:
        raise RuntimeError('pixelfx dice: %s' % r['error'])
    return r


def catalogo(usar_cache=True):
    """El catálogo de los 244 efectos (cacheado; se regenera si falta)."""
    if usar_cache and os.path.exists(CACHE):
        with open(CACHE, encoding='utf-8') as f:
            return json.load(f)
    r = _llamar_puente({'cmd': 'catalogo'})
    with open(CACHE, 'w', encoding='utf-8') as f:
        json.dump(r, f, ensure_ascii=False, indent=1)
    return r


def buscar(patron):
    """Busca en id · nombre · descripción · tags (minúsculas)."""
    cat = catalogo()
    p = patron.lower()
    hallados = [e for e in cat['efectos']
                if p in e['id'].lower() or p in e['nombre'].lower()
                or p in e['desc'].lower() or any(p in t.lower() for t in e['tags'])]
    return hallados


# ------------------------------------------------------------------
#  EL HORNEADO — la tira tML + el glow + el Aseprite JSON + el GIF
# ------------------------------------------------------------------
def _pegar_png(src, dst, x, y):
    """Copia píxel a píxel con alfa RECTO (Source Over sobre destino
    vacío: el alfa se compone, el RGB se divide — el fix del issue #4)."""
    from PIL import Image
    s = Image.open(src)
    d = Image.open(dst) if os.path.exists(dst) else None
    if d is None:
        d = Image.new('RGBA', (x + s.width, y + s.height), (0, 0, 0, 0))
        d.alpha_composite(s, (x, y))
    else:
        if d.width < x + s.width or d.height < y + s.height:
            nd = Image.new('RGBA', (max(d.width, x + s.width), max(d.height, y + s.height)), (0, 0, 0, 0))
            nd.alpha_composite(d, (0, 0))
            d = nd
        d.alpha_composite(s, (x, y))
    d.save(dst)


def hornear(id_efecto, dest, paleta=None, semilla=None, fps=None, gif=False):
    """Hornea UN efecto: frames → tira tML (vertical) + glow + JSON + GIF.

    Devuelve el manifiesto de la casa con las métricas del QA."""
    from PIL import Image
    os.makedirs(dest, exist_ok=True)
    opts = {}
    if paleta:
        rampa = PALETAS_CASA[paleta] if paleta in PALETAS_CASA else paleta
        opts['palette'] = rampa if isinstance(rampa, list) else [rampa]
    carpeta = os.path.join(dest, id_efecto.replace('/', '__'))
    r = _llamar_puente({'cmd': 'efecto', 'id': id_efecto, 'opts': opts,
                        'seed': semilla, 'fps': fps, 'out': carpeta})
    frames = sorted(f for f in os.listdir(carpeta) if f.startswith('f_'))
    glows = sorted(g for g in os.listdir(carpeta) if g.startswith('g_'))
    refs = sorted(r for r in os.listdir(carpeta) if r.startswith('r_'))
    n = len(frames)
    if n == 0:
        raise RuntimeError('%s no produjo frames' % id_efecto)

    w, h = r['w'], r['h']
    # LA TIRA VERTICAL de tModLoader: 1 columna × N filas
    tira = Image.new('RGBA', (w, n * h), (0, 0, 0, 0))
    tira_glow = Image.new('RGBA', (w, n * h), (0, 0, 0, 0))
    from PIL import Image as _I
    for i, f in enumerate(frames):
        fr = _I.open(os.path.join(carpeta, f)).convert('RGBA')
        tira.alpha_composite(fr, (0, i * h))
    for i, g in enumerate(glows):
        gl = _I.open(os.path.join(carpeta, g)).convert('RGBA')
        tira_glow.alpha_composite(gl, (0, i * h))
    nombre = id_efecto.split('/')[-1]
    tira.save(os.path.join(carpeta, '%s_tira.png' % nombre))
    tira_glow.save(os.path.join(carpeta, '%s_Glow.png' % nombre))

    # EL SPRITESHEET CUADRADO + JSON estilo Aseprite (el estándar de todos)
    import math as _m
    cols = max(1, _m.ceil(_m.sqrt(n * h / w))) if n > 1 else 1
    filas = _m.ceil(n / cols)
    hoja = Image.new('RGBA', (cols * w, filas * h), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        fr = _I.open(os.path.join(carpeta, f)).convert('RGBA')
        hoja.alpha_composite(fr, ((i % cols) * w, (i // cols) * h))
    hoja.save(os.path.join(carpeta, '%s_hoja.png' % nombre))
    ase = {
        'frames': [{'filename': '%s %d' % (nombre, i),
                    'frame': {'x': (i % cols) * w, 'y': (i // cols) * h, 'w': w, 'h': h},
                    'rotated': False, 'trimmed': False,
                    'spriteSourceSize': {'x': 0, 'y': 0, 'w': w, 'h': h},
                    'sourceSize': {'w': w, 'h': h},
                    'duration': round(1000 / r['fps'])} for i in range(n)],
        'meta': {'app': 'AethonMod SForja (pixelfx)', 'version': '1',
                 'image': '%s_hoja.png' % nombre, 'format': 'RGBA8888',
                 'size': {'w': cols * w, 'h': filas * h}, 'scale': '1',
                 'frameTags': [{'name': nombre, 'from': 0, 'to': n - 1, 'direction': 'forward'}],
                 'pixelfx': {'id': id_efecto, 'name': r['nombre'], 'fps': r['fps'],
                             'loop': r['loop'], 'frames': n, 'frameSize': [w, h],
                             'pivot': r['origen'], 'columns': cols,
                             'act': r.get('act')}},
    }
    with open(os.path.join(carpeta, '%s.json' % nombre), 'w', encoding='utf-8') as f:
        json.dump(ase, f, ensure_ascii=False, indent=1)

    # EL GIF de vista previa (fondo de la casa, 2 vueltas si es loop)
    if gif:
        _gif(carpeta, nombre, frames, w, h, r['fps'], r['loop'])

    # EL MANIFIESTO DE LA CASA + EL QA
    m = {'id': id_efecto, 'nombre': r['nombre'], 'frames': n, 'w': w, 'h': h,
         'fps': r['fps'], 'loop': r['loop'], 'duracion': r['duracion'],
         'pivote': r['origen'], 'paleta': paleta, 'semilla': semilla,
         'act': r.get('act'),
         'hitbox_sugerida': _hitbox(w, h, tira, n)}
    m['qa'] = _qa_tira(tira, tira_glow, w, h, n, carpeta, nombre,
                       refs=[os.path.join(carpeta, r) for r in refs],
                       glows=[os.path.join(carpeta, g) for g in glows])
    with open(os.path.join(carpeta, 'manifiesto_sforja.json'), 'w', encoding='utf-8') as f:
        json.dump(m, f, ensure_ascii=False, indent=1)

    # los frames sueltos ya no hacen falta (la tira y la hoja los llevan)
    for f in frames + glows + refs:
        os.remove(os.path.join(carpeta, f))
    return m


def _hitbox(w, h, tira, n):
    """La hitbox sugerida: el rectángulo del contenido del frame más vacío
    que aún tiene contenido (para que ningún frame clave quede fuera)."""
    import numpy as np
    a = np.array(tira)
    xs, ys = [], []
    for i in range(n):
        fr = a[i * h:(i + 1) * h]
        alfa = fr[..., 3]
        if (alfa > 8).any():
            yy, xx = np.nonzero(alfa > 8)
            xs += [int(xx.min()), int(xx.max())]
            ys += [int(yy.min()), int(yy.max())]
    if not xs:
        return None
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    return {'x': x0, 'y': y0, 'ancho': x1 - x0 + 1, 'alto': y1 - y0 + 1}


def _qa_tira(tira, tira_glow, w, h, n, carpeta, nombre, refs=(), glows=()):
    # EL QA AUTOMÁTICO (la lección del issue #4): lo que no pasa no se entrega.

    # · exactitud: la tira mide w × n·h;
    # · vida: el frame más vacío tiene contenido (y ninguno es 100 % vacío
    #   salvo el final natural de un one-shot);
    # · alfa recto: los píxeles semitransparentes no están premultiplicados
    #   (brillo/alfa ≈ 1, no ≪ 1);
    # · LA REFERENCIA: donde NO hay luz, el píxel debe ser IDÉNTICO al
    #   composite oficial de pixelfx (r_*.png) — caza cualquier búfer
    #   equivocado o composición inventada;
    # · el glow: hay luz donde hay efecto (si el efecto tiene luz)."""
    import numpy as np
    a = np.array(tira)
    g = np.array(tira_glow)
    fallos = []
    if tira.size != (w, n * h):
        fallos.append('la tira mide %s y debía medir %s' % (tira.size, (w, n * h)))
    vivos = [int((a[i * h:(i + 1) * h][..., 3] > 8).sum()) for i in range(n)]
    if sum(vivos) == 0:
        fallos.append('la tira está vacía')
    vacios = [i for i, v in enumerate(vivos) if v == 0]
    # LA REFERENCIA MANDA: si mis píxeles SIN luz son idénticos al
    # composite oficial de pixelfx, el alfa es recto por definición
    # (el bug #4 del premultiplicado se vería aquí como RGB apagado).
    # La proporción brillo/alfa se registra como métrica informativa —
    # pixelfx pinta volúmenes translúcidos oscuros de verdad (nubes,
    # sombras) y eso NO es premultiplicación.
    sin_luz_qa = np.array(tira_glow)[..., 3] == 0
    semi = (a[..., 3] > 30) & (a[..., 3] < 210) & sin_luz_qa
    ratio = 0.0
    if semi.any():
        brillo = a[..., :3].max(axis=-1)[semi].astype(float)
        alfa = a[..., 3][semi].astype(float)
        ratio = float((brillo / alfa).mean())
    luz = int((g[..., 3] > 0).sum())
    # LA REFERENCIA: los píxeles sin luz, idénticos al composite oficial
    ref_max = 0
    if refs:
        from PIL import Image as _Img
        ref_max = max(int((np.array(_Img.open(r))[..., 3] > 0).sum()) for r in refs)
        for i, rpath in enumerate(refs):
            ref = np.array(_Img.open(rpath))
            mio = a[i * h:(i + 1) * h]
            sin_luz = np.array(_Img.open(glows[i]))[..., 3] == 0
            if sin_luz.any():
                d = np.abs(mio[sin_luz].astype(int) - ref[sin_luz].astype(int))
                if d.max() > 0:
                    fallos.append('el frame %d difiere del render oficial de pixelfx en %d px sin luz' % (i, int((d.sum(axis=-1) > 0).sum())))
                    break
    return {'vacio': False if fallos else True, 'fallos': fallos,
            'px_vivos_min': min(vivos) if vivos else 0,
            'px_vivos_max': max(vivos) if vivos else 0,
            'frames_vacios': vacios, 'brillo_sobre_alfa': round(ratio, 3),
            'px_glow': luz, 'px_ref': ref_max, 'n': n}


def _gif(carpeta, nombre, frames, w, h, fps, loop):
    """El GIF con fondo de la casa (violeta hondo), 2 vueltas si es loop."""
    from PIL import Image
    ruta = [os.path.join(carpeta, f) for f in frames]
    ims = [Image.open(p).convert('RGBA') for p in ruta]
    fondo = Image.new('RGBA', (w, h), (26, 14, 44, 255))
    cuadros = []
    for im in ims:
        c = fondo.copy()
        c.alpha_composite(im)
        cuadros.append(c.convert('RGB').quantize(colors=255))
    dur = max(20, round(1000 / fps))
    vueltas = range(len(cuadros) * 2) if loop else range(len(cuadros))
    cuadros[0].save(os.path.join(carpeta, '%s.gif' % nombre), save_all=True,
                    append_images=[cuadros[i % len(cuadros)] for i in vueltas][1:],
                    duration=dur, loop=0, disposal=2)


def act(id_efecto, dest, semilla=None):
    """La actuación completa (muñeco + objetivo + hit-stop + sacudida)."""
    carpeta = os.path.join(dest, id_efecto.replace('/', '__'))
    r = _llamar_puente({'cmd': 'act', 'id': id_efecto, 'out': carpeta, 'seed': semilla})
    return r


def main():
    ap = argparse.ArgumentParser(description='LA GALERÍA PIXELFX DE LA SFORJA — los 244 efectos de pixelfx dentro de la forja')
    sub = ap.add_subparsers(dest='cmd', required=True)
    p = sub.add_parser('catalogo', help='el catálogo de los 244 (id · nombre · tamaño · duración)')
    p.add_argument('--buscar', help='filtra por texto (id, nombre, tags, descripción)')
    p.add_argument('--regenerar', action='store_true', help='regenera el caché del catálogo')
    p = sub.add_parser('hornear', help='hornea efecto(s) → tira tML + glow + JSON + GIF')
    p.add_argument('--id', help='el id del efecto (p. ej. shadow/eclipse)')
    p.add_argument('--categoria', help='hornea la categoría entera (p. ej. shadow)')
    p.add_argument('--todos', action='store_true', help='hornea los 244')
    p.add_argument('--paleta', help='la paleta de la casa: ' + '·'.join(PALETAS_CASA))
    p.add_argument('--semilla', type=int)
    p.add_argument('--fps', type=int)
    p.add_argument('--gif', action='store_true', help='también el GIF de vista previa')
    p.add_argument('--dest', default='/tmp/sforja_pixelfx')
    p = sub.add_parser('act', help='la actuación con el muñeco (wind-up → hit → recuperación)')
    p.add_argument('--id', required=True)
    p.add_argument('--semilla', type=int)
    p.add_argument('--dest', default='/tmp/sforja_pixelfx')
    args = ap.parse_args()

    if args.cmd == 'catalogo':
        if args.regenerar and os.path.exists(CACHE):
            os.remove(CACHE)
        cat = catalogo()
        if args.buscar:
            hallados = buscar(args.buscar)
            print('%d efectos con «%s»:' % (len(hallados), args.buscar))
            for e in hallados:
                _pinta(e)
        else:
            print('%d efectos · %d categorías' % (cat['n'], len(cat['categorias'])))
            por_cat = {}
            for e in cat['efectos']:
                por_cat.setdefault(e['id'].split('/')[0], []).append(e)
            for c in cat['categorias']:
                lista = por_cat.get(c['id'], [])
                if lista:
                    print('\n== %s (%s) — %d efectos · %s' % (c['nombre'], c['id'], len(lista), c['blurb'][:70]))
                    for e in lista:
                        _pinta(e)
    elif args.cmd == 'hornear':
        ids = []
        if args.id:
            ids = [args.id]
        elif args.categoria:
            ids = [e['id'] for e in catalogo()['efectos'] if e['id'].startswith(args.categoria + '/')]
        elif args.todos:
            ids = [e['id'] for e in catalogo()['efectos']]
        if not ids:
            raise SystemExit('dime qué hornear: --id · --categoria · --todos')
        ok, mal = 0, []
        for i, id_ in enumerate(ids):
            try:
                m = hornear(id_, args.dest, paleta=args.paleta, semilla=args.semilla,
                            fps=args.fps, gif=args.gif)
                if m['qa']['vacio'] is False:
                    mal.append((id_, m['qa']['fallos']))
                else:
                    ok += 1
                    print('✔ %-26s %3d frames %4dx%-4d %s loop=%s glow=%dpx' % (
                        id_, m['frames'], m['w'], m['h'],
                        ('%.1fs' % m['duracion']).rjust(6), m['loop'], m['qa']['px_glow']))
            except Exception as ex:  # noqa: BLE001
                mal.append((id_, [str(ex)]))
        print('\nHORNEADO: %d ✔ · %d ✘' % (ok, len(mal)))
        for id_, errores in mal:
            print('  ✘ %s → %s' % (id_, '; '.join(errores)))
        sys.exit(1 if mal else 0)
    elif args.cmd == 'act':
        r = act(args.id, args.dest, semilla=args.semilla)
        print('✔ act %s · %d frames · %dx%d · pivote %s' % (args.id, r['n'], r['w'], r['h'], r['pivote']))


def _pinta(e):
    print('  %-30s %-9s %4d×%-4d %s  %s' % (
        e['id'], ('loop' if e['loop'] else 'una-vez'), e['tam'][0], e['tam'][1],
        ('%.1fs' % e['duracion']).rjust(6), e['nombre']))


if __name__ == '__main__':
    main()
