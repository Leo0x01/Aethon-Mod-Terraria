#!/usr/bin/env python3
# patch_arnes_v6217h.py — v6.217 — ¿por qué el aliado no recibe la Presencia?
#
# El banco nuevo vio que el jugador aliado (vivo, a 60 px del jinete cada tick)
# no recibe nunca la Presencia Estelar mientras el conejo testigo sí (4089 de
# 4089 ticks). El reparto (AndarEstelarPlayer.PreUpdate) salta a un jugador si
# sus arreglos de buff no alcanzan el número del buff. La IL real de tML
# (scripts/lee_arrays_tml.py) dice que buffType tiene 44 casillas (las ranuras
# de buff) y buffImmune se dimensiona con BuffID.Count (con los buffs del mod).
# Este banco escribe, para el jinete y para el aliado, el largo de cada arreglo
# y las condiciones del reparto una por una. Todo o nada.
import pathlib
import sys

V = pathlib.Path('/home/z/my-project/arnes/AethonArnes/V6217.cs')
t = V.read_text(encoding='utf-8')
if 'DiagnosticoDelAliado217(' in t:
    print('el arnés ya tenía el diagnóstico del aliado')
    sys.exit(0)


def cambia(texto, viejo, nuevo, etiqueta):
    n = texto.count(viejo)
    if n != 1:
        print('FALLA [%s]: %d coincidencias' % (etiqueta, n))
        sys.exit(1)
    return texto.replace(viejo, nuevo)


# 1) la llamada, junto al resto de la sonda de la Presencia
t = cambia(t, '            PresenciaV6217(p, t);\n',
           '            PresenciaV6217(p, t);\n            DiagnosticoDelAliado217(p, t);\n', 'la llamada al diagnóstico')

# 2) el diagnóstico
ANCLA = '''        private static bool TieneElBuff217(int[] tipos, int[] tiempos, int buff)
'''
NUEVO = '''        private static int _aliadoLeido;

        private static void DiagnosticoDelAliado217(Player p, int t)
        {
            if (_aliadoLeido != 0 || t < 300 || _presenciaJugador < 0 || _presenciaBuff <= 0) return;
            _aliadoLeido = t;
            Player aliado = Main.player[_presenciaJugador];
            if (aliado == null) return;
            string Largo(int[] a) => a == null ? "nulo" : "" + a.Length;
            string LargoB(bool[] a) => a == null ? "nulo" : "" + a.Length;
            var mp = p.GetModPlayer<global::AethonMod.Content.Mounts.AndarEstelarPlayer>();
            Registrar("v6.217 · DIAGNÓSTICO DEL ALIADO t=" + t + " · buff de la Presencia=" + _presenciaBuff
                + " · BuffID.Count=" + BuffID.Count + " · hueco del aliado=" + _presenciaJugador + " · hueco del jinete=" + p.whoAmI
                + " · el jinete reparte: Andando=" + mp.Andando + " montado=" + (p.mount.Active && p.mount.Type == ModContent.MountType<global::AethonMod.Content.Mounts.AndarEstelarMount>())
                + " red=" + Main.netMode
                + " · JINETE: buffType=" + Largo(p.buffType) + " buffTime=" + Largo(p.buffTime) + " buffImmune=" + LargoB(p.buffImmune)
                + " · ALIADO: buffType=" + Largo(aliado.buffType) + " buffTime=" + Largo(aliado.buffTime) + " buffImmune=" + LargoB(aliado.buffImmune)
                + " · las condiciones del reparto sobre el aliado: es el jinete=" + (_presenciaJugador == p.whoAmI)
                + " activo=" + aliado.active + " muerto=" + aliado.dead
                + " distancia=" + (int)Vector2.Distance(aliado.Center, p.Center) + " px (el tope es 1250)"
                + " buffImmune más corto que el buff=" + (aliado.buffImmune == null || aliado.buffImmune.Length <= _presenciaBuff));
            // LA PRUEBA DIRECTA: el mismo AddBuff que usa el reparto, aislado
            try
            {
                aliado.AddBuff(_presenciaBuff, 90, true);
                Registrar("v6.217 · LA PRUEBA DIRECTA: AddBuff(Presencia, 90) sobre el aliado desde el arnés → lo tiene="
                    + TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff));
            }
            catch (Exception ex) { Registrar("v6.217 · LA PRUEBA DIRECTA: AddBuff(Presencia) sobre el aliado lanzó " + ex.GetType().Name + ": " + ex.Message); }
        }

''' + ANCLA
t = cambia(t, ANCLA, NUEVO, 'el diagnóstico del aliado')
t = cambia(t, '_presTestigo = -1; _presMuertes = _npcVivos', '_aliadoLeido = 0; _presTestigo = -1; _presMuertes = _npcVivos', 'el reinicio')

V.write_text(t, encoding='utf-8')
print('V6217.cs parcheado: el diagnóstico del aliado')
