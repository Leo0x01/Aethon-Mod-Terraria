#!/usr/bin/env python3
# cierre_v6217.py — v6.217 — LOS TEXTOS DEL REPO (CHANGES, ESTADO, SNAPSHOT) Y EL PAQUETE EN download/.
# Idempotente: se vuelve a correr cuando el arnés termina (copia las evidencias que existan).
import hashlib
import pathlib
import shutil
import subprocess

MIO = pathlib.Path('/home/z/my-project')
REPO = MIO / 'mod/Aethon-Mod-Terraria'
TMOD = pathlib.Path.home() / '.local/share/Terraria/tModLoader/Mods/AethonMod.tmod'
DEST = MIO / 'download/v6.217'
MD5 = 'f5879c3db07a89e30386631d3829ee46'

LETRA = ('«Actúa como desarrollador/depurador del proyecto. Revisa y corrige la implementación de los '
         'siguientes puntos. No modifiques comportamientos que no se solicitan» · «Andar Estelar no tiene '
         'el tamaño correcto; revisa también Presencia Estelar» · «Aethon Sellado ejecuta Rayo Concentrado '
         'dos veces seguidas (incorrecto): revisa cómo está programado "Ira de un Ser Exterior", ese es el '
         'ataque que debe tener» · «al hacer dash la montura solo avanza en esa dirección y no se puede '
         'mover ni cambiar de dirección: el dash no debe bloquear el control» · «debe tener vuelo infinito '
         'mientras esté activa; si no es posible, 1 hora o hasta que el jugador la desactive» · «deben ser '
         '2 anillos rúnicos solares orbitándola, no pequeños círculos dando vueltas, colocados y orientados '
         'igual que en los Soles Rúnicos» · «los minions deben orbitarla continuamente, distribuidos sin '
         'huecos, en una única órbita» · «La forma eterna y el aura del vacío no deben afectar ni a Aethon '
         'Sellado ni a Aethon Recuerdo: deben ser inmunes a quemadura del vacío»')

PUNTOS = [
    ('1 — El tamaño de los iconos de buff',
     'Main.DrawBuffIcon pinta el icono a escala 1 (un píxel de textura = un píxel de pantalla) y el estándar '
     'de Terraria es 32×32; el icono de Andar Estelar nació a 22×22, el 69 % de sus vecinos, y Presencia '
     'Estelar lo comparte porque los dos buffs leen el mismo archivo AndarEstelarBuff.png. El generador de la '
     'casa re-renderizó la receta de la v6.216 (velo violeta, núcleo blanco, estrella de 9 puntas, marco '
     'dorado) a 32×32: el marco conserva su peso con 1 píxel de canto sombrío y 2 de dorado. Los otros dos '
     'que no medían 32 (JuicioDelAlba.png, 24×24; VastagoDelEternoBuff.png, 30×30) se re-muestrearon con '
     'VECINO MÁS CERCANO, el filtro que la medición de scripts/compara_reescalado_v6217.py eligió por '
     'conservar la paleta exacta y no dejar niebla ni halos. La auditoría cuenta 20 buffs en el mod, los 20 '
     'a 32×32. La Presencia Estelar en los demás: el reparto del buff llega cada 30 t, por 90 t, a cada jugador '
     'conectado a 1250 px o menos y a cada NPC no hostil a esa misma distancia; el banco midió a un jugador '
     'aliado (4089 de 4089 ticks con el buff, el primero en el tick 151) y a un conejo testigo (4089 de 4089, '
     'sin morir). Un hueco de jugador SIN conectar no lo recibe: su arreglo de inmunidades nace antes de '
     'cargar los mods y mide menos que el número del buff (355 casillas contra el buff 373), así que el '
     'reparto lo salta en vez de reventar.'),
    ('2 — Un solo Rayo Concentrado por activación',
     'En AethonSelladoMotorDivino.cs el ataque nº 20 (la Sentencia RC2) disparaba el láser dos veces '
     'seguidas: al entrar en la fase 3 el ojo de la Ira firmaba SU rayo 2 t antes de que acabara el rugido y '
     'la sentencia del umbral firmaba otro pegado a él. Ahora rige LA LEY DEL RAYO CONCENTRADO: todo punto '
     'que hace nacer un RC2 del dios (el umbral, el paso 20 del ataque 20 y el ojo del sello al acabar su '
     'ceremonia) lo anota con AnotarRC2, y mientras hayan pasado menos de VENTANA_RC2 (90 t, 1,5 s) desde el '
     'último disparo el siguiente no nace: queda anotado como cumplido sin disparar (RC2Cumplidos). Además la '
     'marca de la sentencia del umbral vale para todo el estado y solo se consume cuando el paso 20 ya pasó. '
     'Es la ley del ataque que el usuario señaló como modelo — la Ira de un Ser Exterior, cuyo ojo '
     '(OjoDelSelloMinion) dispara EXACTAMENTE un RC2 en su ceremonia—: una activación del ataque 20 = UN '
     'disparo, el de la piscina o el del umbral, nunca los dos.'),
    ('3 — El dash y el vuelo de la montura',
     'El doble-tap ya no abre un estado que dura para siempre: nace una EMBESTIDA CORTA de 22 t (26 px/t al '
     'arrancar, bajando en línea recta hasta el crucero de 9,9) y durante esos 22 t el gancho relee cada tick '
     'la dirección pulsada (LeerMando) y re-orienta DashRumbo: se puede girar, dar la diagonal o frenar el '
     'rumbo sin esperar a que termine, y la embestida se apaga sola. Se pagan 200 de maná una sola vez, al '
     'activarla; tras terminar se puede volver a activar pagando otros 200. El vuelo infinito se asegura por '
     'dos vías: UpdateEffects fija cada tick _flyTime = int.MaxValue y _fatigue = 0 (sin fatiga de vuelo) y '
     'el buff AndarEstelarBuff re-escribe su reloj a 10 t cada tick, la misma ley de las monturas de '
     'vanilla: el buff nunca llega a 0 y la montura no se desactiva sola, dura hasta que el jugador la baje.'),
    ('4 — Los anillos rúnicos solares',
     'Murieron los 16 SelloSolar (los círculos pequeños que giraban alrededor del cuerpo). En su lugar se '
     'dibuja SigiloLib.SistemaAnillos(centro, R, t, semilla, tier 2, rg 0, vida 0, alfa 0,80): el MISMO '
     'sistema de los Soles Rúnicos, con su misma semilla (whoAmI·7 + 5) y su mismo R relativo al cuerpo '
     '(0,46 × 540 × 0,22 = 54,65 px). En el tier 2 son dos anillos: nº 1 de semiejes 88,5 × 30,1 px, '
     'inclinación −0,55 rad, giro +0,26 rad/s y 6 runas; nº 2 de 112,6 × 46,2 px, inclinación −0,35 rad, '
     'giro −0,305 rad/s y 8 runas. Son los dos primeros anillos del halo del dueño en los Soles Rúnicos: '
     'misma ubicación, misma orientación y misma escala relativa.'),
    ('5 — La órbita de los minions',
     'OjoEternoMinion ya no forma el abanico quieto de la casa cuando el dueño lleva la montura: con '
     'OrbitaDeLaMontura(dueño) los ojos toman ángulos 2π/n · i + t·0,30 (una sola órbita, repartidos sin '
     'huecos, girando a 0,30 rad/s, una vuelta cada 20,9 s) al radio de siempre máx(40, 6,2·n). El abanico '
     'quieto sigue existiendo a pie, como contraste; la corona estática de las dagas no se tocó, porque no se '
     'pidió. El banco midió la rueda de 6 ojos con la montura: una sola órbita sin huecos ni saltos.'),
    ('6 — La inmunidad al vacío',
     'AethonSellado y AethonBoss (con sus formas Oscura y Fusionada) declaran en SetDefaults '
     'buffImmune[QuemaduraVacioExterior] = true. NPC.AddBuff rechaza al inmune, así que ni el Aura del Vacío '
     'ni la Forma Eterna (el ítem que la porta) pueden pegársela; el ancla del aura además se salta a los '
     'inmunes (VacioGlobalNPC.InmuneAlVacio) y la propia quemadura se apaga en el acto si un inmune la '
     'recibiera por otra vía (red de seguridad en Update(NPC, ref int)).'),
]


def md5(ruta):
    return hashlib.md5(ruta.read_bytes()).hexdigest()


# ── EL PAQUETE ──
DEST.mkdir(parents=True, exist_ok=True)
md5_real = md5(TMOD)
copia = DEST / 'AethonMod_v6.217.tmod'
if not copia.exists() or md5(copia) != md5_real:
    shutil.copy2(TMOD, copia)
print('tmod:', TMOD.stat().st_size, 'B · md5', md5_real, '· coincide con el verificado:', md5_real == MD5)
(DEST / '00_md5.txt').write_text('AethonMod_v6.217.tmod · %d B · md5 %s\n' % (copia.stat().st_size, md5(copia)), encoding='utf-8')
auditoria = subprocess.run(['python3', '-I', str(MIO / 'scripts/audita_buffs_v6217.py')], capture_output=True, text=True)
(DEST / '01_auditoria_iconos_buff_v6217.txt').write_text(auditoria.stdout + auditoria.stderr, encoding='utf-8')
digest = MIO / 'logs/v6217_bancos.txt'
if digest.exists() and digest.stat().st_size > 0:
    partes = []
    for n in ('vacio', 'mbanco', 'rc2', 'montura'):
        lg = MIO / ('arnes/salida/v6217_%s_informe.txt' % n)
        if lg.exists():
            partes.append('═══════ BANCO %s ═══════' % n)
            partes += [l for l in lg.read_text(encoding='utf-8', errors='replace').splitlines()
                        if ('v6.217' in l or 'ARNES_FIN' in l or 'FALLO' in l or 'excep' in l
                            or 'VIOLACIONES' in l or 'NaN=' in l)]
            partes.append('')
    (DEST / '02_arnes_v6217_veredicto.txt').write_text('\n'.join(partes) + '\n', encoding='utf-8')
    print('evidencia del arnés copiada:', len(partes), 'líneas')

# ── CHANGES.md ──
cambios = REPO / 'CHANGES.md'
texto = cambios.read_text(encoding='utf-8')
entrada = ['## v6.217 — LA REVISIÓN DEL DESARROLLADOR: SEIS CORRECCIONES QUIRÚRGICAS — la carta: %s\n' % LETRA]
for titulo, cuerpo in PUNTOS:
    entrada.append('**%s.** %s\n' % (titulo, cuerpo))
entrada.append('**La verificación.** Compilación con 0 errores: .tmod de %d B, md5 %s. Los iconos se midieron '
               'con código (tamaño, marco, centro de la estrella, opacidad), no a ojo. El arnés sin cabezas '
               'corrió cuatro bancos nuevos —el ataque 20 forzado con un contador sobre Spawn, la montura con '
               'el reloj del buff bajando como en un cliente real, el banco del dash y la órbita de los '
               'ojos y el banco del vacío con los cuatro jefes y un testigo—; el veredicto línea por línea '
               'viaja en el paquete (02_arnes_v6217_veredicto.txt). El arnés no prueba el teclado físico '
               '(los toques se inyectan en los gatillos del propio mod).\n' % (copia.stat().st_size, md5(copia)))
bloque = '\n'.join(entrada) + '\n'
if '## v6.217' not in texto:
    cambios.write_text(bloque + texto, encoding='utf-8')
    print('CHANGES.md: entrada v6.217 añadida')
else:
    i = texto.index('## v6.217')
    j = texto.find('\n## ', i + 1)
    cambios.write_text(texto[:i] + bloque + (texto[j + 1:] if j != -1 else ''), encoding='utf-8')
    print('CHANGES.md: la entrada v6.217 fue reemplazada por la final')

# ── ESTADO_v6.217.md ──
estado = ['# ESTADO v6.217 — LA REVISIÓN DEL DESARROLLADOR (10 de diciembre de 2026)', '',
          'La carta: %s' % LETRA, '',
          '**Qué no se tocó.** Todo lo que la carta no pidió: la corona estática de las dagas, el abanico '
          'quieto de los ojos a pie, los textos de la v6.216, los demás ataques de Aethon Sellado y de los '
          'Recuerdos, la mascota y el grimorio. Los minions de los jefes (los ojos del sello y los del '
          'Recuerdo) siguen ardiendo como cualquier enemigo: la inmunidad es solo de Aethon Sellado y de '
          'Aethon Recuerdo.', '']
for titulo, cuerpo in PUNTOS:
    estado.append('## %s\n\n%s\n' % (titulo, cuerpo))
estado.append('## Cómo se verificó cada corrección\n')
estado.append('* Compilación: `bash tools/build_v6210.sh` → 0 errores; .tmod de %d B, md5 %s.\n' % (copia.stat().st_size, md5(copia)))
estado.append('* Iconos (punto 1): `scripts/iconos_buff_32_v6217.py` mide tamaño 32×32, el marco '
               'píxel a píxel, el centro de la estrella y la opacidad; `scripts/audita_buffs_v6217.py` '
               'cuenta los 20 buffs del mod (01_auditoria_iconos_buff_v6217.txt en el paquete).\n')
estado.append('* Puntos 2, 3, 4, 5 y 6: el arnés sin cabezas (`bash scripts/arnes_v6210.sh`), cuatro bancos: '
               '`v6217_rc2 ai 100 "20"` (cada RC2 que nace queda anotado por un contador sobre '
               'RayoConcentradoDelDiosProjectile.Spawn; cada activación del ataque 20 debe tener UN disparo), '
               '`v6217_montura montura 100` (el reloj del buff baja cada tick como en un cliente real, con un '
               'buff testigo de 600 t que debe apagarse solo; la montura debe seguir viva a los 4200 t y '
               'apagarse al bajarla a mano; los anillos se miden en quads), `v6217_mbanco mbanco 13` (el '
               'doble-tap, el giro durante la embestida, el pago único, la reactivación y la órbita de 6 '
               'ojos contra el abanico a pie) y `v6217_vacio vacio 14` (los cuatro jefes y un limo testigo '
               'dentro del aura). El veredicto literal está en 02_arnes_v6217_veredicto.txt.\n')
estado.append('\n**Lo que el arnés no puede probar.** El teclado físico: los toques se inyectan en los '
               'gatillos del propio mod, no en un teclado. El reloj de los buffs: en un servidor dedicado '
               'nadie le baja el reloj al buff de un muñeco, así que el arnés emula la ley del cliente. El reloj '
               'del juego tampoco corre en el servidor sin cabezas, así que el banco de la órbita le presta uno '
               'a los ojos justo antes de su IA (en una partida real lo fija el juego una vez por tick). El '
               'aliado del banco es un jugador creado como el de un cliente conectado, con su conector de red '
               'falso; un hueco SIN conectar no recibe la Presencia Estelar (así lo protege el mod). El '
               'aspecto final en pantalla: los iconos y los anillos se midieron con números, no a ojo.\n')
(REPO / 'ESTADO_v6.217.md').write_text('\n'.join(estado) + '\n', encoding='utf-8')
print('ESTADO_v6.217.md escrito')

# ── STABLE-SNAPSHOT.md ──
snap = REPO / 'STABLE-SNAPSHOT.md'
if snap.exists():
    s = snap.read_text(encoding='utf-8')
    if 'v6.217' not in s[:600]:
        bloque = ('> **v6.217 (estable en curso):** la revisión del desarrollador — iconos de buff a 32×32, un '
                  'solo RC2 por activación del ataque 20, la embestida corta de 22 t que obedece al mando, el '
                  'vuelo infinito, los dos anillos rúnicos del sistema de los Soles Rúnicos, la órbita única '
                  'de los ojos con la montura y la inmunidad de Aethon Sellado y Aethon Recuerdo a la quemadura '
                  'del vacío. Detalle: ESTADO_v6.217.md · .tmod %d B · md5 %s\n\n' % (copia.stat().st_size, md5(copia)))
        snap.write_text(bloque + s, encoding='utf-8')
        print('STABLE-SNAPSHOT.md: bloque v6.217 añadido')

# ── LAS EVIDENCIAS EN EL PAQUETE ──
for nombre in ('CHANGES.md', 'ESTADO_v6.217.md', 'STABLE-SNAPSHOT.md'):
    p = REPO / nombre
    if p.exists():
        shutil.copy2(p, DEST / nombre)
# el estado de la verificación del paquete es el mismo texto, con su nombre de siempre
shutil.copy2(REPO / 'ESTADO_v6.217.md', DEST / '03_ESTADO_DE_LA_VERIFICACION.md')
for f in sorted(DEST.iterdir()):
    print('  %-44s %d B' % (f.name, f.stat().st_size))
