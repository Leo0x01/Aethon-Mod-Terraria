#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# jajanken_sforja_v6206.py — EL JUEGO DEL CAZADOR (v6.206).
#
# LA CARTA (v6.205, lo que quedó a medias): «El Juego del Cazador
# (Jajanken) quedó DISEÑADO pero su item de 3 modos no llegó a
# escribirse por tiempo». ESTE es su horno.
#
# EL DISEÑO (la investigación Hunter × Hunter): el Jajanken de Gon es
# Piedra/Papel/Tijera — Piedra (Gu): el puño potenciado con aura, corto
# alcance; Tijera (Choki): la espada transmutada de los dedos, media
# distancia; Papel (Pa): la bola de aura emitida, largo alcance. En el
# mod: UN ARMA DE CARGA — mantén pulsado y el aura crece en la mano
# (spell-charge); al SOLTAR, el tiempo cargado decide el gesto:
#   < 45 t   → PIEDRA   (el puño de corto alcance, sword-combo corto)
#   45-89 t  → TIJERA   (la espada de los dedos, double-slash a media distancia)
#   ≥ 90 t   → PAPEL    (la bola de aura emitida, magic-missile a larga distancia)
# y la explosión pequeña (small-explosion) recibe el impacto de la
# Piedra contra el suelo.
#
# TODO el arte nace de LA SFORJA (galería pixelfx) en la paleta ORO de
# la casa (el aura del cazador es dorada) — la misma vía de las 13
# armas de la v6.205 (tools/armas_sforja_v6205.py).
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
from sforja_pixelfx import hornear  # noqa: E402

DESTINO = '/tmp/sforja_jajanken_v6206'

# arma/efecto → (efecto pixelfx, paleta)
EFECTOS = [
    # LA CARGA DEL RITUAL — el aura que crece en la mano cerrada
    ('JuegoCazadorCarga',  'arcane/spell-charge',       'oro'),
    # PIEDRA (Gu) — el puño potenciado de corto alcance
    # (OJO: el efecto vive en moves/, no en melee/ — el ENOENT de la
    # primera hornada era este id mal escrito)
    ('JuegoCazadorPiedra', 'moves/sword-combo',          'oro'),
    # TIJERA (Choki) — la espada transmutada de los dedos
    ('JuegoCazadorTijera', 'melee/double-slash',        'oro'),
    # PAPEL (Pa) — la bola de aura emitida
    ('JuegoCazadorPapel',  'projectiles/magic-missile', 'oro'),
    # EL ESTALLIDO de la Piedra contra el suelo
    ('JuegoCazadorGolpe',  'explosions/small-explosion', 'oro'),
]


def main():
    ok, mal = 0, []
    for nombre, efecto, paleta in EFECTOS:
        try:
            m = hornear(efecto, DESTINO, paleta=paleta, gif=True)
            if m['qa']['vacio'] is False:
                mal.append(nombre)
            else:
                ok += 1
                print('✔ %-20s ← %-28s [%s] %3d frames %4dx%-4d %s' % (
                    nombre, efecto, paleta, m['frames'], m['w'], m['h'],
                    'loop' if m['loop'] else 'una-vez'))
        except Exception as ex:  # noqa: BLE001
            mal.append(nombre)
            print('✘ %-20s ← %s: %s' % (nombre, efecto, ex))
    print('\nJAJANKEN: %d/%d' % (ok, len(EFECTOS)))
    return 1 if mal else 0


if __name__ == '__main__':
    sys.exit(main())
