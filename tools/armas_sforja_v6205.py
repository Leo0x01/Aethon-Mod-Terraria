#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# armas_sforja_v6205.py — LAS TRECE ARMAS DE LA GALERÍA PIXELFX (v6.205).
#
# LA CARTA: «usando la nueva SForja crea un nuevo proyectil para el arma
# Sol Coronado (un sol con corona solar y todo eso); crea una nueva arma
# que lance rayos de energía (un rayo corto que viaja a gran velocidad y
# al chocar explota en una explosión de energía); crea otra arma: una
# bola de energía con un centro brillante que expulsa arcos eléctricos
# con una esfera que los contiene; y crea 10 armas más investigando
# ataques de magos en animes, ángeles y ataques divinos — TODAS con
# proyectiles y efectos creados con SForja».
#
# QUÉ HACE: hornea con la GALERÍA PIXELFX de la SForja (el core real de
# patch-gg/pixelfx) los efectos de cada arma, en LA PALETA DE LA CASA
# (vacio · oro · hielo · carmin · sombra · bruma · fuego · grimorio), y
# los deja en el formato del mod:
#   <efecto>_tira.png   la tira vertical tML (Main.projFrames)
#   <efecto>_Glow.png   la máscara de glow (tML la dibuja a brillo)
#   <efecto>_hoja.png   el spritesheet cuadrado
#   <efecto>.json       el Aseprite JSON (frames · meta.pixelfx · act)
#   manifiesto_sforja.json (hitbox sugerida · pivote · QA)
#
# LA TABLA: arma → efecto pixelfx → paleta de la casa. El diseño de las
# 10 extra viene de la investigación (Kamehameha · Trompetas · Metatrón
# · Excalibur · Puerta de Babilonia · Escalera de Jacob · Gáe Bolg ·
# Gojo · Jajanken · Miguel — ver INFORME en download/).
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
from sforja_pixelfx import hornear  # noqa: E402

DESTINO = '/tmp/sforja_armas_v6205'

# ════════════════ LA TABLA DE LAS TRECE ARMAS ════════════════
# (arma, efecto pixelfx, paleta de la casa, nota)
ARMAS = [
    # — LA CARTA, PARTE 1: el Sol Coronado («un sol correcto con corona
    #    solar y todo eso») — el sol del arma vestido de ORO, el disco
    #    con su corona de puntas: sunburst ES eso.
    ('SolCoronado',      'holy/sunburst',           'oro',      'EL SOL CON CORONA — el proyectil del arma'),
    # — LA CARTA, PARTE 2: el rayo de energía corto y veloz que explota
    #    al chocar (el proyectil: laser-bolt corto y rápido; la
    #    explosión: el estallido de energía que lo recibe).
    ('RayoVeloz',        'projectiles/laser-bolt',  'hielo',    'EL RAYO CORTO VELOZ'),
    ('ExplosionRayo',    'explosions/small-explosion', 'hielo',  'LA EXPLOSIÓN DE ENERGÍA al chocar'),
    # — LA CARTA, PARTE 3: la bola de energía con centro brillante que
    #    expulsa arcos eléctricos dentro de una esfera contenedora:
    #    ball-lightning ES exactamente eso.
    ('BolaTormenta',     'lightning/ball-lightning', 'hielo',   'LA BOLA DE ENERGÍA con arcos dentro de la esfera'),
    # — LAS DIEZ DE LA INVESTIGACIÓN (anime · ángeles · divino) —
    ('OndaDelAlba',      'arcane/arcane-beam',      'bruma',    'el Kamehameha: el haz grueso que perfora'),
    ('ClamorSeptimo',    'explosions/barrel-explosion', 'fuego', 'la Trompeta: la montaña ardiente que llueve'),
    ('SelloDelEscriba',  'arcane/arcane-orb',       'oro',      'el Cubo de Metatrón: el anillo de nodos'),
    ('FiloTreintaSoles', 'melee/heavy-cleave',      'oro',      'Excalibur: la media luna de luz perforante'),
    ('BovedaDelRey',     'scifi/teleporter-pad',    'vacio',    'la Puerta de Babilonia: el portal que llueve espadas'),
    ('EscaleraBethel',   'holy/holy-pillar',        'bruma',    'la Escalera de Jacob: la columna con ángeles'),
    ('LanzaDolor',       'projectiles/homing-missile', 'carmin', 'Gáe Bolg: la lanza imposible de esquivar'),
    ('PurpuraImposible', 'shadow/black-hole',       'vacio',    'Gojo: implosión → estallido'),
    ('BalanzaArcangel',  'holy/blessing',           'oro',      'Miguel: el juicio que pesa las almas'),
]


def main():
    ok, mal = 0, []
    for arma, efecto, paleta, nota in ARMAS:
        try:
            m = hornear(efecto, DESTINO, paleta=paleta, gif=True)
            if m['qa']['vacio'] is False:
                mal.append((arma, m['qa']['fallos']))
            else:
                ok += 1
                print('✔ %-18s ← %-28s %s\n   %3d frames %4dx%-4d %s · %s' % (
                    arma, efecto, ('[%s]' % paleta).ljust(9),
                    m['frames'], m['w'], m['h'],
                    ('%.1fs' % m['duracion']).rjust(6), nota))
        except Exception as ex:  # noqa: BLE001
            mal.append((arma, [str(ex)]))
            print('✘ %-18s ← %s: %s' % (arma, efecto, ex))
    print('\nARMAS HORNEADAS: %d/%d' % (ok, len(ARMAS)))
    for arma, errores in mal:
        print('  ✘ %s → %s' % (arma, '; '.join(errores)))
    return 1 if mal else 0


if __name__ == '__main__':
    sys.exit(main())
