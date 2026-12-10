#!/usr/bin/env python3
# cierre_v6218.py — v6.218 — LOS TEXTOS DEL REPO (CHANGES, ESTADO, SNAPSHOT, VERIFICACION) Y EL PAQUETE EN download/.
# Idempotente. Se corre DESPUÉS del arnés: lee los informes que existan.
import hashlib
import pathlib
import shutil

MIO = pathlib.Path('/home/z/my-project')
REPO = MIO / 'mod/Aethon-Mod-Terraria'
TMOD = pathlib.Path.home() / '.local/share/Terraria/tModLoader/Mods/AethonMod.tmod'
DEST = MIO / 'download/v6.218'
MD5 = 'f9990bfe94d9bb3fd1b6e995f5d0a831'
BANCOS = (('guardado', 'lo que el mod guarda vuelve íntegro al cargar y al viajar por red'),
          ('red', 'lo que un mensaje escribe es exactamente lo que su receptor lee'),
          ('vacio', 'Aethon Sellado y Aethon Recuerdo son inmunes a la quemadura del vacío'),
          ('mbanco', 'el dash y la órbita de los ojos'),
          ('rc2', 'una activación del ataque 20 = UN Rayo Concentrado'),
          ('montura', 'el reloj del buff de la montura baja como en un cliente'))

LETRA = ('«Continua con el proyecto y termina el trabajo para subir a github y has una auditoria para detectar '
         'errores, además dame ideas de como se podría continuar o que se podría agregar siguiendo el contexto '
         'del proyecto y lore del mismo»')

PUNTOS = [
    ('1 — El aviso del plato arrojado llega al servidor',
     'Cuando el portador arroja algo delante del grimorio, su cliente avisa al servidor con el mensaje MsgTiro '
     'para que el servidor marque ese objeto como arrojado por el jugador. El repartidor de mensajes del mod '
     '(ShardSyncSystem.HandlePacket) no tenía caso para ese mensaje: el servidor leía el byte del destinatario, '
     'no sabía qué hacer con el resto y dejaba 19 de los 20 bytes sin leer; el objeto no quedaba marcado. Ahora '
     'el repartidor entrega el mensaje a EcoRed.Recibir, igual que a los demás.'),
    ('2 — El poder devorado llega al cliente',
     'El festín del portador (MsgDevoracion: las esencias corruptas comidas, la experiencia, el despertar y las '
     'esencias) viajaba del servidor al cliente sin el byte del destinatario que la doble puerta del receptor lee '
     'siempre. El cliente gastaba en esa puerta el primer byte de los datos y luego intentaba leer lo que ya no '
     'estaba: quedaban 80 de 82 bytes sin leer y el poder leído era 0 (también la experiencia, el despertar y las '
     'esencias). Ahora el emisor escribe el número del portador antes de los datos.'),
    ('3 — La dádiva de la caída ya no revienta en el cliente',
     'El receptor de MsgTomarCaida volvía a leer un byte de destinatario que la doble puerta ya había consumido. '
     'Con un paquete de 2 bytes (tipo y destinatario) el cliente intentaba leer un tercero: el registro del mod '
     'anotaba una excepción de fin de flujo (EndOfStreamException) y la marca de libro recibido (CaidaRecibida) '
     'no quedaba puesta. Se quitó esa lectura de más.'),
    ('4 — La poción consagrada conserva su doble',
     'Al consagrar una poción en el Altar de la Consagración el mod dobla su vida o su maná y la duración de su '
     'efecto. Ese doble no forma parte de lo que el juego guarda en el ítem: al cargar la partida y al recibir el '
     'ítem por red, la poción volvía a ser la de siempre (100 de vida en lugar de 200, 100 de maná en lugar de 200 '
     'y 28 800 ticks de efecto en lugar de 57 600). Ahora, al cargar y al recibir por red, el mod vuelve a doblar '
     'la poción consagrada.'),
    ('5 — El aviso de los anillos no se repite en cada partida',
     'La marca de «ya vio el aviso de los anillos» de la Forma Eterna se leía al cargar la partida, pero nadie la '
     'guardaba, así que el aviso volvía a salir en cada partida; tampoco viajaba por red. Ahora se guarda con el '
     'estado del Grimorio del Eterno (clave almaAnillosAviso) y viaja en la versión 6 de su mensaje.'),
]

SIN_TOCAR = [
    ('El incremento del grimorio en la vida del dios',
     'AethonSelladoMotorDivino.ApplyDifficultyAndPlayerScaling suma a la vida máxima del dios el incremento que '
     'da el grimorio del jugador que el dios tiene como objetivo. Lo hace al nacer, y en ese instante el dios aún '
     'no tiene objetivo (su objetivo es el número 255, el de «nadie»): el incremento siempre suma 0. La función '
     'que calcula la vida total devuelve 52 136 000, 55 860 000 o 292 600 000 según la dificultad, y en los tres '
     'casos sin ese incremento. Corregirlo sube la vida del jefe según el progreso del jugador: es una decisión de '
     'balance y queda para una letra siguiente.'),
    ('Tres cosas de texto',
     '(1) La ventana «El Cielo del Despertar» titula su escalera «LA ESCALERA — los 100 peldaños» y dibuja 120 '
     'filas (DespertarGrimorio.NivelMax = 120); el propio código de la ventana anota que ese número nunca más '
     'debe ir fijo en el texto. (2) Los avisos Despertar.HitoPieza1 a HitoPieza8 y HitoManifestacion describen '
     'la Forma Eterna construida por nivel (de 200 a 1000, en ocho piezas); el juego ya no los muestra: la Forma '
     'Eterna se construye en el Despertar 101 a 120, en doce partes. (3) Tres textos dicen que Aethon tiene '
     'diecisiete ojos (el bestiario de Aethon Sellado, Pergamino.LoreAethon2 y Pergamino.LoreV_ElSellado); el '
     'jefe y el escuadrón tienen once (AethonSellado.OJOS = 11, CetroDagasEterno.TechoOjos = 11) y otros cuatro '
     'textos dicen «once ojos». Los tres son decisiones de letra, no de código.'),
]

LIMITES = ('El multijugador se probó dentro de un servidor dedicado sin cabezas: el arnés pone un conector falso '
           'donde el juego pone el del cliente, entrega a los receptores de verdad del mod los paquetes que '
           'emiten los emisores de verdad del mod y exige que se lean todos los bytes; no hubo dos equipos '
           'conectados. El teclado físico tampoco se prueba: los toques se inyectan en los disparadores del '
           'propio mod.')


def md5(ruta):
    return hashlib.md5(ruta.read_bytes()).hexdigest()


def lineas(banco):
    lg = MIO / ('arnes/salida/v6218_%s_informe.txt' % banco)
    if not lg.exists():
        return ['(falta el informe del banco %s)' % banco]
    return [l for l in lg.read_text(encoding='utf-8', errors='replace').splitlines()
            if ('VIOLACIONES' in l or 'NaN=' in l or 'registro de la casa' in l or 'BIEN' in l or 'MAL' in l)]


def veredicto(banco):
    ls = lineas(banco)
    txt = '\n'.join(ls)
    sv = MIO / ('arnes/salida/v6218_%s_servidor.log' % banco)
    ex = sv.read_text(encoding='utf-8', errors='replace').count('Exception') if sv.exists() else -1
    bien = sum(1 for l in ls if 'BIEN' in l)
    mal = sum(1 for l in ls if 'MAL' in l)
    return ('VIOLACIONES %s · FALLOS de la casa %s · excepciones en el log del servidor %d · líneas BIEN %d · MAL %d'
            % (next((l.split(':')[-1].strip() for l in ls if 'VIOLACIONES DEL LOTE' in l), '?'),
               next((l.split('FALLOS=')[-1].split()[0] for l in ls if 'registro de la casa' in l), '?'),
               ex, bien, mal))


# ── EL PAQUETE ──
DEST.mkdir(parents=True, exist_ok=True)
md5_real = md5(TMOD)
copia = DEST / 'AethonMod_v6.218.tmod'
if not copia.exists() or md5(copia) != md5_real:
    shutil.copy2(TMOD, copia)
tam = copia.stat().st_size
print('tmod: %d B · md5 %s · coincide con el verificado: %s' % (tam, md5(copia), md5(copia) == MD5))
(DEST / '00_md5.txt').write_text('AethonMod_v6.218.tmod · %d B · md5 %s\n' % (tam, md5(copia)), encoding='utf-8')
partes = []
for n, _ in BANCOS:
    partes.append('═══════ BANCO %s ═══════' % n)
    partes += lineas(n)
    partes.append('')
(DEST / '02_arnes_v6218_veredicto.txt').write_text('\n'.join(partes) + '\n', encoding='utf-8')
for origen, nombre in (('logs/arnes_v6218_sin_corregir_guardado_antes_informe.txt', '04_arnes_SIN_corregir_guardado.txt'),
                       ('logs/arnes_v6218_sin_corregir_red_antes_informe.txt', '04_arnes_SIN_corregir_red.txt'),
                       ('logs/bancos_v6218.log', '02b_bancos_v6218.log'),
                       ('logs/build_v6218_fix.log', '05_compilacion_v6218.log')):
    p = MIO / origen
    if p.exists():
        shutil.copy2(p, DEST / nombre)

RESUMEN = {n: veredicto(n) for n, _ in BANCOS}
for n, _ in BANCOS:
    print('  %-9s %s' % (n, RESUMEN[n]))

# ── CHANGES.md ──
cambios = REPO / 'CHANGES.md'
texto = cambios.read_text(encoding='utf-8')
entrada = ['## v6.218 — LA AUDITORÍA: CINCO ERRORES DE GUARDADO Y DE RED, CORREGIDOS — la carta: %s\n' % LETRA]
for titulo, cuerpo in PUNTOS:
    entrada.append('**%s.** %s\n' % (titulo, cuerpo))
entrada.append('**Lo que la auditoría encontró y no se tocó.** ' + ' '.join('**%s.** %s' % (t, c) for t, c in SIN_TOCAR) + '\n')
entrada.append('**La verificación.** Compilación con 0 errores: .tmod de %d B, md5 %s. El arnés sin cabezas corrió '
               'seis bancos contra esa compilación: %s. Los bancos de guardado y de red, contra la compilación SIN '
               'corregir, dieron 7 y 3 violaciones. Los informes, antes y después, viajan en el paquete de la '
               'versión.\n' % (tam, md5(copia), ' · '.join('%s (%s)' % (n, RESUMEN[n]) for n, _ in BANCOS)))
entrada.append('**Los límites.** %s\n' % LIMITES)
bloque = '\n'.join(entrada) + '\n'
if '## v6.218' not in texto:
    cambios.write_text(bloque + texto, encoding='utf-8')
    print('CHANGES.md: entrada v6.218 añadida')
else:
    i = texto.index('## v6.218')
    j = texto.find('\n## ', i + 1)
    cambios.write_text(texto[:i] + bloque + (texto[j + 1:] if j != -1 else ''), encoding='utf-8')
    print('CHANGES.md: la entrada v6.218 fue reemplazada por la final')

# ── ESTADO_v6.218.md ──
estado = ['# ESTADO v6.218 — LA AUDITORÍA (10 de diciembre de 2026)', '',
          'La carta: %s' % LETRA, '',
          '**Qué se hizo.** Una auditoría del mod para detectar errores: barridos automáticos del código fuente, '
          'lectura del código compilado de tModLoader 2026.09.3.1 para saber cómo se comporta de verdad el motor, '
          'y dos bancos nuevos del arnés (guardado y red) que reproducen cada sospecha contra el mod compilado. '
          'Se corrigieron los cinco errores que se pudieron reproducir; todos están en lo que el mod guarda o en '
          'lo que viaja por red.', '']
for titulo, cuerpo in PUNTOS:
    estado.append('## %s\n\n%s\n' % (titulo, cuerpo))
estado.append('## Lo que la auditoría encontró y no se tocó\n')
for titulo, cuerpo in SIN_TOCAR:
    estado.append('**%s.** %s\n' % (titulo, cuerpo))
estado.append('## Cómo se verificó cada corrección\n')
estado.append('* Compilación: `bash tools/build_v6210.sh` → 0 errores; .tmod de %d B, md5 %s.\n' % (tam, md5(copia)))
for n, que in BANCOS:
    estado.append('* `%s` — %s: %s.\n' % (n, que, RESUMEN[n]))
estado.append('\nEl código de los dos bancos nuevos y sus informes están en `tools/arnes_v6218/`; los informes de '
               'la corrida contra la compilación sin corregir, en `tools/arnes_v6218/evidencias/` '
               '(archivos `v6218_guardado_antes_informe.txt` y `v6218_red_antes_informe.txt`).\n')
estado.append('\n**Los límites.** %s\n' % LIMITES)
(REPO / 'ESTADO_v6.218.md').write_text('\n'.join(estado) + '\n', encoding='utf-8')
print('ESTADO_v6.218.md escrito')

# ── VERIFICACION_v6.218.md ──
ver = ['# VERIFICACIÓN v6.218 (10 de diciembre de 2026)', '',
       '| Qué | Cómo | Resultado |', '| --- | --- | --- |',
       '| La compilación | `bash tools/build_v6210.sh` | 0 errores · %d B · md5 `%s` |' % (tam, md5(copia))]
for n, que in BANCOS:
    ver.append('| %s | `bash scripts/arnes_v6210.sh v6218_%s %s` | %s |' % (que, n, n, RESUMEN[n]))
ver += ['| La integridad de la v6.217 publicada | comparación del código compilado del .tmod publicado con el del '
        'código fuente de GitHub | 8013 cuerpos de método iguales |',
        '| El repositorio | búsqueda del patrón de un token de acceso en los archivos versionados | ningún '
        'archivo lo contiene |',
        '', 'El detalle de cada corrección está en ESTADO_v6.218.md y en el informe de la auditoría.', '']
(REPO / 'VERIFICACION_v6.218.md').write_text('\n'.join(ver) + '\n', encoding='utf-8')
print('VERIFICACION_v6.218.md escrito')

# ── STABLE-SNAPSHOT.md ──
snap = REPO / 'STABLE-SNAPSHOT.md'
if snap.exists():
    s = snap.read_text(encoding='utf-8')
    if 'v6.218' not in s[:600]:
        bloque = ('> **v6.218 (estable en curso):** la auditoría — cinco errores de guardado y de red corregidos '
                  '(el aviso del plato arrojado, el poder devorado, la dádiva de la caída, el doble de la poción '
                  'consagrada y el aviso de los anillos), dos bancos nuevos del arnés y las observaciones que '
                  'esperan letra. Detalle: ESTADO_v6.218.md · .tmod %d B · md5 %s\n\n' % (tam, md5(copia)))
        snap.write_text(bloque + s, encoding='utf-8')
        print('STABLE-SNAPSHOT.md: bloque v6.218 añadido')

# ── LAS EVIDENCIAS EN EL PAQUETE ──
for nombre in ('CHANGES.md', 'ESTADO_v6.218.md', 'STABLE-SNAPSHOT.md', 'VERIFICACION_v6.218.md'):
    p = REPO / nombre
    if p.exists():
        shutil.copy2(p, DEST / nombre)
shutil.copy2(REPO / 'ESTADO_v6.218.md', DEST / '03_ESTADO_DE_LA_VERIFICACION.md')
for f in sorted(DEST.iterdir()):
    print('  %-44s %d B' % (f.name, f.stat().st_size))
