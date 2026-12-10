#!/usr/bin/env python3
# barrido_estaticos_v6218.py — v6.218 — EL BARRIDO DE LO ESTÁTICO QUE RECUERDA.
#   Los campos estáticos viven mientras el proceso vive: si uno guarda un
#   jugador, un ítem, un NPC o un proyectil de una partida, al salir al menú y
#   entrar a OTRO mundo sigue apuntando a la partida vieja (la causa clásica de
#   "me pasa solo cuando cambio de mundo"). Aquí se listan los campos estáticos
#   de ese tipo y dónde se limpian. Solo lectura.
#   python3 scripts/barrido_estaticos_v6218.py [ruta_del_mod]
import pathlib
import re
import sys

RAIZ = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else '/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod')
TIPOS = r'(Player|NPC|Item|Projectile|ModProjectile|ModItem|ModNPC|Projectile\[\]|Item\[\]|NPC\[\]|Player\[\]|List<Player>|List<Item>|List<NPC>|List<Projectile>|Vector2\[\]|float\[\]|int\[\]|Texture2D|RenderTarget2D|Effect|SpriteBatch)'
CAMPO = re.compile(r'^\s*(?:\[[^\]]*\]\s*)*(?:public|internal|private|protected)\s+(?:static\s+)(?:readonly\s+)?(?:[A-Za-z_][\w<>,\.\[\]? ]*?\.)?' + TIPOS + r'\s+(\w+)\s*(=|;)')
LIMPIA = {
    '_centro', 'Main', 'Instance', '纹理', 'Empty', 'Zero', 'Positions', '_rastros',
}


def limpiar(texto):
    """quita cadenas y comentarios para que el regex no vea lo que no es código"""
    out, i, n = [], 0, len(texto)
    while i < n:
        c = texto[i]
        if c == '"':
            j = i + 1
            while j < n and texto[j] != '"':
                j += 2 if texto[j] == '\\' else 1
            out.append('""'); i = j + 1; continue
        if texto.startswith('//', i):
            j = texto.find('\n', i)
            if j < 0:
                break
            i = j; continue
        if texto.startswith('/*', i):
            j = texto.find('*/', i)
            if j < 0:
                break
            out.append(' ' * (j + 2 - i)); i = j + 2; continue
        out.append(c); i += 1
    return ''.join(out)


filas = []
for ruta in sorted(RAIZ.rglob('*.cs')):
    bruto = ruta.read_text(encoding='utf-8', errors='replace')
    limpio = limpiar(bruto)
    for i, l in enumerate(limpio.splitlines()):
        m = CAMPO.match(l)
        if not m:
            continue
        nombre = m.group(2)
        if nombre in LIMPIA:
            continue
        # ¿dónde se vacía? (nombre = null / .Clear() / = new / Array.Clear)
        vaciados = len(re.findall(r'\b' + re.escape(nombre) + r'\s*=\s*(null|new\b)', limpio)) + \
            len(re.findall(r'\b' + re.escape(nombre) + r'\.Clear\(\)', limpio)) + \
            len(re.findall(r'Array\.Clear\(\s*' + re.escape(nombre), limpio))
        asigna = len(re.findall(r'\b' + re.escape(nombre) + r'\s*(\[[^\]]*\])?\s*(\.[\w\[\]]+\s*)*=[^=]', limpio))
        filas.append((str(ruta.relative_to(RAIZ)), i + 1, m.group(1), nombre, vaciados, asigna, l.strip()[:140]))

print('campos estáticos que guardan entidades o datos de una partida: %d' % len(filas))
sin_vaciado = [f for f in filas if f[4] == 0]
print('de ellos, sin ninguna sentencia que los vacíe en su archivo: %d' % len(sin_vaciado))
print()
for f in sin_vaciado:
    print('%s:%d · tipo %s · nombre %s · asignaciones en el archivo: %d' % (f[0], f[1], f[2], f[3], f[5]))
    print('     %s' % f[6])
