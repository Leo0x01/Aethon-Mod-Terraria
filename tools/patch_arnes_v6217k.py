#!/usr/bin/env python3
# patch_arnes_v6217k.py — v6.217 — el testigo del hueco viejo deja de provocar
# la excepción.
#
# El parche i llamaba a AddBuff sobre el objeto del arranque del hueco 2 para
# mostrar que revienta (IndexOutOfRangeException: su buffImmune mide 355 y el
# buff de la Presencia es el 373). Era cierto, pero tModLoader anota esa
# excepción en el log del servidor aunque el banco la capture, y el lanzador
# cuenta toda excepción del log como banco en rojo. El testigo pasa a ser una
# lectura: compara el largo del arreglo con el número del buff y dice qué haría
# el reparto del mod (que está protegido y lo salta). Todo o nada.
import pathlib
import sys

V = pathlib.Path('/home/z/my-project/arnes/AethonArnes/V6217.cs')
t = V.read_text(encoding='utf-8')
if 'buffImmune=" + LargoB(viejo?.buffImmune) + " casillas y el buff de la Presencia es el' in t:
    print('el arnés ya tenía el testigo de solo lectura')
    sys.exit(0)

viejo = '''            Player viejo = Main.player[2];
            Registrar("v6.217 · EL HUECO VIEJO (hueco 2, sin conectar): buffImmune=" + LargoB(viejo?.buffImmune) + " casillas · el aliado (hueco 1) trae el buff de la Presencia="
                + TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff));
            try
            {
                viejo?.AddBuff(_presenciaBuff, 90, true);
                Registrar("v6.217 · LA PRUEBA DIRECTA: AddBuff(Presencia) sobre el hueco viejo NO lanzó nada");
            }
            catch (Exception ex) { Registrar("v6.217 · LA PRUEBA DIRECTA: AddBuff(Presencia) sobre el hueco viejo lanzó " + ex.GetType().Name + " (por eso el reparto no llega a un hueco sin conectar)"); }
'''
nuevo = '''            // Solo lectura: provocar la excepción a propósito la dejaba en el
            // log del servidor y el lanzador cuenta toda excepción del log.
            Player viejo = Main.player[2];
            int largoViejo = viejo?.buffImmune?.Length ?? -1;
            Registrar("v6.217 · EL HUECO VIEJO (hueco 2, sin conectar): buffImmune=" + largoViejo + " casillas y el buff de la Presencia es el " + _presenciaBuff
                + (largoViejo <= _presenciaBuff
                    ? " → AddBuff reventaría (IndexOutOfRange): por eso el reparto del mod, que está protegido, lo salta"
                    : " → el reparto del mod sí le llegaría")
                + " · el aliado (hueco 1) trae el buff de la Presencia=" + TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff));
'''
if t.count(viejo) != 1:
    print('FALLA: %d coincidencias del testigo del hueco viejo' % t.count(viejo))
    sys.exit(1)
V.write_text(t.replace(viejo, nuevo), encoding='utf-8')
print('arnés parcheado: el testigo del hueco viejo es de solo lectura')
