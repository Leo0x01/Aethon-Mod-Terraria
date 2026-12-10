#!/usr/bin/env python3
# verifica_hallazgos_v6218.py — v6.218 — MUESTRA EL CÓDIGO DE CADA HALLAZGO PARA CONFIRMARLO A MANO.
#   Solo lectura.  python3 scripts/verifica_hallazgos_v6218.py [ruta_del_mod]
import pathlib
import re
import sys

RAIZ = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else '/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod')


def ver(rel, a, b):
    L = (RAIZ / rel).read_text(encoding='utf-8', errors='replace').splitlines()
    print('──── %s:%d-%d' % (rel, a, b))
    for i in range(max(0, a - 1), min(len(L), b)):
        print('%5d %s' % (i + 1, L[i][:175]))


def donde(rel, patron):
    L = (RAIZ / rel).read_text(encoding='utf-8', errors='replace').splitlines()
    print('──── %s · líneas con /%s/' % (rel, patron))
    for i, l in enumerate(L):
        if re.search(patron, l):
            print('%5d %s' % (i + 1, l.strip()[:165]))


E = 'Content/Systems/EcoRed.cs'
donde(E, r'MsgTiro|MsgDevoracion|MsgTomarCaida')
donde('Content/Systems/ShardSyncSystem.cs', r'case EcoRed\.')
ver(E, 440, 460)
ver(E, 556, 572)
ver(E, 596, 604)
ver(E, 630, 650)
ver(E, 896, 908)
ver(E, 1004, 1040)
ver('Content/Globals/CorruptoGlobalItem.cs', 46, 58)
ver('Content/Globals/CorruptoGlobalItem.cs', 108, 120)
donde('Content/Globals/AlmaEternoGlobalItem.cs', r'almaAnillosAviso|AnillosAvisoVivido')
