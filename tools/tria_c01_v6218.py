#!/usr/bin/env python3
# tria_c01_v6218.py — v6.218 — MUESTRA CADA SITIO DONDE UN PROYECTIL RECIÉN NACIDO
#   SE USA SIN MIRAR SI VIVE (el grupo C01 del barrido de patrones).
#   Solo lectura. Para cada sitio imprime las líneas, desde el nacimiento del
#   proyectil hasta 18 líneas después, donde aparece la variable del índice:
#   así se ve a simple vista si hay una guarda (< 1000, != 1000, .active).
#   python3 scripts/tria_c01_v6218.py [carpeta_del_mod] [informe.txt]
import pathlib
import re
import sys

RAIZ = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else '/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod')
BARRIDO = pathlib.Path('/home/z/my-project/logs/auditoria_patrones_v6218.txt')
salida = open(sys.argv[2], 'w', encoding='utf-8') if len(sys.argv) > 2 else sys.stdout

texto = BARRIDO.read_text(encoding='utf-8', errors='replace').splitlines()
inicio = next(i for i, l in enumerate(texto) if l.startswith('══ C01'))
fin = next(i for i, l in enumerate(texto) if i > inicio and l.startswith('══ C'))
sitios = []
for l in texto[inicio:fin]:
    m = re.match(r'\s+(\S+?):(\d+) · «(\w+)» se usa tras nacer', l)
    if m:
        sitios.append((m.group(1), int(m.group(2)), m.group(3)))

GUARDA = re.compile(r'(<\s*1000|<=\s*999|!=\s*1000|>\s*-1|>=\s*0|==\s*-1|<\s*0|Main\.projectile\[\w+\]\s*!=\s*null|\.active\b)')
n = 0
for rel, linea, var in sitios:
    L = (RAIZ / rel).read_text(encoding='utf-8', errors='replace').splitlines()
    trozo = L[linea - 1: linea + 20]
    menciones = [(linea + i, t.strip()[:150]) for i, t in enumerate(trozo) if var in t]
    guarda = any(GUARDA.search(t) for _, t in menciones[1:])
    n += 1
    print('── %2d · %s:%d · «%s» · %s' % (n, rel, linea, var, 'HAY GUARDA' if guarda else 'SIN GUARDA A LA VISTA'), file=salida)
    for num, t in menciones[:7]:
        print('       %5d %s' % (num, t), file=salida)
if salida is not sys.stdout:
    salida.close()
    print('escritos %d sitios en %s · sin guarda a la vista: lea el informe' % (n, sys.argv[2]))
