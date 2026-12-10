#!/usr/bin/env python3
# verifica_lore_v6218.py — v6.218 — COMPRUEBA CON EL ARCHIVO LO QUE EL RESUMEN DEL LORE AFIRMA.
#   Solo lectura. El resumen (logs/resumen_lore_v6218.md) lo escribió un ayudante de
#   lectura: antes de citar el lore en un documento, cada cita y cada contradicción
#   se busca aquí en el archivo de verdad. Imprime la línea hallada (recortada).
#   python3 scripts/verify_lore...  ->  python3 scripts/verifica_lore_v6218.py
import pathlib
import re
import sys

R = pathlib.Path('/home/z/my-project/mod/Aethon-Mod-Terraria')
LOC = R / 'AethonMod/Localization'
ES = (LOC / 'es-MX_Mods.AethonMod.hjson').read_text(encoding='utf-8').splitlines()
EN = (LOC / 'en-US_Mods.AethonMod.hjson').read_text(encoding='utf-8').splitlines()


def hoja(lineas, clave, maximo=3, ancho=330):
    """las líneas cuya clave final es «clave» (con el punto o al inicio de línea)"""
    n = 0
    pat = re.compile(r'(?:^|[.\t ])(' + re.escape(clave) + r')\s*:\s*(.*)$')
    for i, linea in enumerate(lineas, 1):
        m = pat.search(linea)
        if m and not linea.lstrip().startswith('//'):
            n += 1
            if n <= maximo:
                print('     L%d  %s' % (i, linea.strip()[:ancho]))
    if n == 0:
        print('     (no se encontró la clave final «%s»)' % clave)
    elif n > maximo:
        print('     … %d líneas en total' % n)


def cita(nombre, clave, espera):
    print('CITA  %s' % nombre)
    hoja(ES, clave)
    print('      ¿contiene «%s»?: hay que leerlo arriba' % espera)


print('═══ 1. LAS CITAS DEL LORE (es-MX) ═══')
for nombre, clave in [
        ('Cronista.LoreHabla2', 'LoreHabla2'), ('Cronista.LoreHabla3', 'LoreHabla3'),
        ('Cronista.LoreHabla4', 'LoreHabla4'), ('Cronista.LoreHabla6', 'LoreHabla6'),
        ('Cronista.LoreHabla12', 'LoreHabla12'), ('Cronista.LoreHabla14', 'LoreHabla14'),
        ('Cronista.LoreHabla15', 'LoreHabla15'), ('Cronista.LoreHabla19', 'LoreHabla19'),
        ('Cronista.ChatPortador1', 'ChatPortador1'), ('Cronista.ChatObjetos3', 'ChatObjetos3'),
        ('Pergamino.Despertar2', 'Despertar2'), ('Pergamino.LoreAethon2', 'LoreAethon2'),
        ('Pergamino.LoreII_ElDespertar', 'LoreII_ElDespertar'),
        ('Pergamino.LoreV_Larespuestafinal', 'LoreV_Larespuestafinal'),
        ('Pergamino.LoreV_Lassombras', 'LoreV_Lassombras'), ('Pergamino.LorePiezas1', 'LorePiezas1'),
        ('Despertar.HitoMaximo', 'HitoMaximo'), ('Despertar.Escupidizo', 'Escupidizo'),
        ('FormaEterna.TooltipPuerta', 'TooltipPuerta'),
        ('Eco.VozJefe.Aethon2', 'VozJefe.Aethon2'), ('Eco.VozJefe.MoonLord1', 'VozJefe.MoonLord1'),
        ('Eco.Interior1', 'Interior1'), ('Submundo.SoloSP', 'SoloSP'),
        ('Items.GrimoireEternal.Tooltip', 'GrimoireEternal.Tooltip'),
        ('Caida.Presentacion', 'Presentacion'), ('Caida.ElMandatoDelAltar', 'ElMandatoDelAltar'),
        ('NPCs.AethonSellado.Bestiario', 'AethonSellado.Bestiario'),
        ('NPCs.ElCronista.Bestiario', 'ElCronista.Bestiario'),
        ('Pueblo.Inquietud.Nurse1', 'Inquietud.Nurse1'), ('Pueblo.Inquietud.Guide1', 'Inquietud.Guide1')]:
    hoja(ES, clave, 2)

print('\n═══ 2. LA DÁDIVA, LA ÚLTIMA PUERTA Y EL CIERRE (ya vistos arriba: ChatUltimaPuerta, ChatSellado2, ChatCierre1, LoreHabla18) ═══')

print('\n═══ 3. CONTRADICCIONES QUE EL RESUMEN SEÑALA ═══')
print('3a. LA IRA: ¿Despertar 50 o 100?')
hoja(ES, 'AvisoDespertar'); hoja(ES, 'RayoPruebaC.Tooltip')
print('3b. LA FORMA ETERNA: ¿por Nivel (8 piezas) o por Despertar (12 partes)?')
for k in ('HitoPieza1', 'HitoPieza2', 'HitoPieza8', 'HitoManifestacion'):
    hoja(ES, k, 1)
hoja(ES, 'Parte1', 2); hoja(ES, 'Parte12', 2)
print('3c. ¿CIEN o CIENTO VEINTE puertas?')
hoja(ES, 'CieloLaEscalera', 1)
for i, linea in enumerate(ES, 1):
    if 'iento' in linea and 'uerta' in linea and not linea.lstrip().startswith('//'):
        print('     L%d  %s' % (i, linea.strip()[:200]))
print('3d. ¿ONCE o DIECISIETE ojos?')
for i, linea in enumerate(ES, 1):
    if re.search(r'(?:[Oo]nce|[Dd]iecisiete)\s+[Oo]jos', linea) and not linea.lstrip().startswith('//'):
        print('     L%d  %s' % (i, linea.strip()[:230]))
print('3e. EL COMPENDIO: ¿19 o 20 secciones? (los títulos de sección del libro)')
for i, linea in enumerate(ES, 1):
    if re.search(r'(?:^|[.\t ])Lore[A-Z0-9_]+[_:]', linea) and ('Pergamino' in linea or 'Lore' in linea) and i > 0:
        pass
titulos = [(i, l.strip()[:150]) for i, l in enumerate(ES, 1) if re.search(r'^\s*(?:Seccion|Titulo)\d*\s*:', l)]
print('     claves Seccion/TituloN:', len(titulos))
for i, t in titulos[:30]:
    print('     L%d  %s' % (i, t))
print('3f. VALORES EN ESPAÑOL DENTRO DEL ARCHIVO en-US')
for clave in ('OleadaFinal', 'JefeRaro', 'NivelArranque', 'MuertePortador'):
    hoja(EN, clave, 1, 200)

print('\n═══ 4. CLAVES DE ÍTEMS SIN CLASE EN EL CÓDIGO ═══')
src = list((R / 'AethonMod').rglob('*.cs'))
todo = '\n'.join(p.read_text(encoding='utf-8', errors='replace') for p in src)
for nombre in ('RequiemDelPulsar', 'AgujeroAbsoluto'):
    print('   %s: %d apariciones en el código · clave en el hjson: %s'
          % (nombre, todo.count(nombre), any(nombre in l for l in ES)))

print('\n═══ 5. LO QUE DICEN LOS DOCUMENTOS ═══')
def doc(nombre, patron, ancho=260, maximo=6):
    p = R / nombre
    n = 0
    for i, linea in enumerate(p.read_text(encoding='utf-8', errors='replace').splitlines(), 1):
        if re.search(patron, linea):
            n += 1
            if n <= maximo:
                print('     %s:%d  %s' % (nombre, i, linea.strip()[:ancho]))
    if n == 0:
        print('     (%s: no se encontró «%s»)' % (nombre, patron))

print('5a. HOJA DE RUTA: los títulos de las tareas 86 a 103')
doc('HOJA-DE-RUTA.md', r'^#{2,4}\s*(?:Task|Tarea)?\s*\d+\b|^\|\s*\d+\s*\|', 200, 24)
doc('HOJA-DE-RUTA.md', r'DOC HISTÓRICA|históric', 200, 3)
print('5b. PROMPT-MUNDO-INTERIOR: los escalones')
doc('PROMPT-MUNDO-INTERIOR.md', r'^#{1,4}\s|LA CARTOGRAFÍA VIVA|EL PULSO DEL CORAZÓN|LAS VÉRTEBRAS DEL ETERNO|LA LLUVIA DE ESENCIAS|EL JUICIO DEL ECLIPSE|LA SALA DEL FUSIONADO|MULTIJUGADOR|La Página Cerrada', 200, 30)
print('5c. CHANGES: lo pendiente de la v6.201')
doc('CHANGES.md', r'PENDIENTE de esta misma carta', 400, 3)
doc('CHANGES.md', r'^## v6\.21[0-9]', 200, 12)
print('5d. el Compendio en la interfaz: sección 19')
doc('AethonMod/Content/UI/LibroDelEternoUI.cs', r'Lo otro que lleva tu nombre|secci[oó]n 19|19\]', 240, 8)
print('5e. el interior solo en un jugador')
doc('AethonMod/Content/Systems/SubmundoSistema.cs', r'SoloSP|netMode', 200, 8) if (R / 'AethonMod/Content/Systems/SubmundoSistema.cs').exists() else None
for p in src:
    t = p.read_text(encoding='utf-8', errors='replace')
    if 'SoloSP' in t:
        for i, l in enumerate(t.splitlines(), 1):
            if 'SoloSP' in l:
                print('     %s:%d  %s' % (p.relative_to(R), i, l.strip()[:200]))
print('FIN')
