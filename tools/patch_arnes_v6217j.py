#!/usr/bin/env python3
# patch_arnes_v6217j.py — v6.217 — el aliado conectado trae conector de red.
#
# Con el aliado nacido como jugador conectado (parche i) el juego lo actualiza
# cada tick y el mod le manda sus ecos de red (EcoRed.SincronizarLibros,
# SincronizarCronica y SincronizarHambre) con ModPacket.Send(1). La IL real de
# tModLoader dice que Send(toClient) usa Netplay.Clients[toClient].Socket sin
# mirar si existe; en el hueco 1 ese conector es nulo y revienta con un
# NullReferenceException dentro de tModLoader. El banco ya le ponía un conector
# falso al hueco 0 por exactamente el mismo motivo; ahora también al hueco 1.
# Es ruido del banco (un cliente conectado de verdad trae su conector), no un
# fallo del mod. Todo o nada.
import pathlib
import sys

S = pathlib.Path('/home/z/my-project/arnes/AethonArnes/Sistema.cs')
s = S.read_text(encoding='utf-8')
if 'el hueco 1 (el aliado) trae conector' in s:
    print('el arnés ya le ponía el conector falso al aliado')
    sys.exit(0)

viejo = '''            Netplay.Clients[0].Socket ??= new SocketFalso();
            Netplay.Clients[0].Id = 0;
'''
nuevo = '''            Netplay.Clients[0].Socket ??= new SocketFalso();
            Netplay.Clients[0].Id = 0;
            // EL ALIADO CONECTADO (v6.217): el aliado (hueco 1) nace como un
            // jugador conectado de verdad y el juego lo actualiza; el mod le
            // manda sus ecos de red con ModPacket.Send(1), que usa
            // Clients[1].Socket sin mirar si existe. Sin conector es un NRE
            // dentro de tModLoader (ruido del arnés, no del mod: un cliente
            // conectado de verdad trae su conector).
            Netplay.Clients[1].Socket ??= new SocketFalso();
            Netplay.Clients[1].Id = 1;
            Registrar("red: el hueco 1 (el aliado) trae conector falso=" + (Netplay.Clients[1].Socket != null) + " · Id=" + Netplay.Clients[1].Id);
'''
if s.count(viejo) != 1:
    print('FALLA: %d coincidencias del bloque del conector del hueco 0' % s.count(viejo))
    sys.exit(1)
S.write_text(s.replace(viejo, nuevo), encoding='utf-8')
print('arnés parcheado: el hueco del aliado trae conector falso')
