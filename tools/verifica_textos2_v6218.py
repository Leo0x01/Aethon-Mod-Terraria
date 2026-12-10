#!/usr/bin/env python3
# verifica_textos2_v6218.py — v6.218 — LA SEGUNDA PASADA DE LOS TEXTOS.
#   Solo lectura. Tres dudas que dejó la primera pasada: (1) si los hitos de la
#   Forma Eterna «por nivel» (HitoPieza1..8, HitoManifestacion) los muestra algún
#   sitio del juego; (2) a qué se refiere «los 100 peldaños» de la ventana del
#   Cielo; (3) cuántos ojos orbitan al jefe en el código. Y una medida robusta de
#   cuánto español conserva el archivo en-US (sin depender de un lector de hjson).
import pathlib
import re

R = pathlib.Path('/home/z/my-project/mod/Aethon-Mod-Terraria')
M = R / 'AethonMod'
ESF = M / 'Localization/es-MX_Mods.AethonMod.hjson'
ENF = M / 'Localization/en-US_Mods.AethonMod.hjson'
ES = ESF.read_text(encoding='utf-8').splitlines()
EN = ENF.read_text(encoding='utf-8').splitlines()

print('═══ 1. LOS HITOS «POR NIVEL»: ¿LOS MUESTRA ALGÚN SITIO? ═══')
todo = [(p, p.read_text(encoding='utf-8', errors='replace')) for p in M.rglob('*') if p.is_file() and p.suffix in ('.cs', '.json', '.hjson', '.txt') and p not in (ESF, ENF)]
for nombre in ('HitoPieza', 'HitoManifestacion', 'HitoMaximo', 'HitoEscuadron', 'Despertar.Hito'):
    usos = [(p.relative_to(R), i, l.strip()[:170]) for p, t in todo for i, l in enumerate(t.splitlines(), 1) if nombre in l]
    print('   «%s»: %d apariciones fuera de los archivos de texto' % (nombre, len(usos)))
    for u in usos[:5]:
        print('       %s:%d  %s' % u)
print('   las claves Hito* del bloque Despertar (es-MX) y si alguna aparece en el código:')
claves = [re.match(r'^\s*(Hito\w*)\s*:', l).group(1) for l in ES if re.match(r'^\s*(Hito\w*)\s*:', l)]
codigo = '\n'.join(t for p, t in todo)
for c in claves:
    print('     %-22s usada en código: %s' % (c, c in codigo))

print('\n═══ 2. LA VENTANA DEL CIELO: ¿CUÁNTOS PELDAÑOS DIBUJA? ═══')
u = (M / 'Content/UI/CieloDespiertoUI.cs').read_text(encoding='utf-8', errors='replace').splitlines()
for i, l in enumerate(u, 1):
    if re.search(r'CieloLaEscalera|Peldano|pelda|100|120|MaxNivel|NivelMax|Count', l) and i < 420:
        print('     CieloDespiertoUI.cs:%d  %s' % (i, l.strip()[:190]))
print('   -- los comentarios de cabecera')
for i, l in enumerate(u[:60], 1):
    if l.strip().startswith('//'):
        print('     %d  %s' % (i, l.strip()[:190]))

print('\n═══ 3. EL JEFE: ¿CUÁNTOS OJOS ORBITAN? ═══')
for p in sorted(M.rglob('AethonSellado*.cs')) + sorted(M.rglob('OjoSellado*.cs')):
    t = p.read_text(encoding='utf-8', errors='replace').splitlines()
    for i, l in enumerate(t, 1):
        if re.search(r'\b17\b|diecisiete|Diecisiete|\b11\b|once\b|Once\b|\b3\b ojos|tres ojos|Tres ojos', l):
            print('     %s:%d  %s' % (p.relative_to(R), i, l.strip()[:190]))

print('\n═══ 4. EL ARCHIVO en-US: MEDIDA ROBUSTA ═══')
def midiendo(lineas):
    vivas = [l for l in lineas if l.strip() and not l.lstrip().startswith(('//', '#'))]
    con_letras = [l for l in vivas if re.search(r'[A-Za-zÁÉÍÓÚáéíóúñÑ]', l)]
    espanol = [l for l in con_letras if re.search(r'[áéíóúñ¿¡]', l)]
    return len(vivas), len(con_letras), len(espanol)
for nombre, linea in (('es-MX', ES), ('en-US', EN)):
    v, c, e = midiendo(linea)
    print('   %s: %d líneas con texto · %d con letras · %d con letras españolas (á é í ó ú ñ ¿ ¡) = %.1f %%'
          % (nombre, v, c, e, 100.0 * e / max(1, c)))
iguales = sum(1 for a, b in zip(ES, EN) if a == b and re.search(r'[A-Za-zÁÉÍÓÚáéíóúñÑ]', a))
print('   líneas idénticas en la misma fila de ambos archivos: %d de %d filas de es-MX' % (iguales, len(ES)))
print('   ¿el archivo en-US declara español en algún sitio?')
for i, l in enumerate(EN, 1):
    if re.search(r'espa[ñn]ol|Spanish|sin traducir|not translated|TODO', l, re.I):
        print('     en-US:%d  %s' % (i, l.strip()[:200]))
print('FIN')
