#!/usr/bin/env python3
# patch_arnes_v6217g.py — v6.217 — el reloj se presta UN OJO TARDE.
#
# Las lecturas de la prueba f lo mostraron: el primer ojo de cada tick
# entraba en su IA con el reloj NATURAL (0,000) y los demás con el reloj
# prestado por el gancho del ojo anterior. El gancho AI del arnés corre
# DESPUÉS de la IA del mod (tML llama a la IA del ModProjectile en medio de
# la lista de ganchos globales), así que el préstamo llegaba tarde para el
# primer ojo: ese ojo se quedaba clavado en el puesto del reloj 0 y de ahí
# salía el hueco de la rueda. No es un fallo del mod: en una partida el
# reloj lo fija Main.DoUpdate una vez por tick, antes de cualquier ojo.
#
# La corrección del banco: el préstamo pasa al gancho PreAI (corre antes de
# todas las IA), y se retira el relleno del hueco 0 (la prueba del hueco ya
# cumplió: el ojo quieto era el del índice 0, el primero que se actualiza).
# Todo o nada.
import pathlib
import sys

V = pathlib.Path('/home/z/my-project/arnes/AethonArnes/V6217.cs')
t = V.read_text(encoding='utf-8')
if '_prestamoEnPreAI' in t:
    print('el arnés ya prestaba el reloj en PreAI')
    sys.exit(0)


def cambia(texto, viejo, nuevo, etiqueta):
    n = texto.count(viejo)
    if n != 1:
        print('FALLA [%s]: %d coincidencias' % (etiqueta, n))
        sys.exit(1)
    return texto.replace(viejo, nuevo)


# 1) el gancho AI ya no presta el reloj (solo cuenta y anota)
t = cambia(t, '''            // EL RELOJ PRESTADO: Main.GlobalTimeWrappedHourly es el tiempo
            // total de la partida (Main.DoUpdate lo fija CADA tick desde
            // GameTime), y en el servidor sin cabezas ese tiempo no corre: el
            // reloj se queda en 0. Aquí se le presta uno de verdad a los ojos,
            // justo antes de su IA: 1/60 por tick desde t=360 y un salto de
            // 2 s en t=480 (la órbita del mod gira con ese reloj).
            if (_tick >= 360 && _tick <= 493 && pr.type == tipo)
                Main.GlobalTimeWrappedHourly = RelojEmulado217(_tick);
            _preIaReloj[pr.whoAmI] = Main.GlobalTimeWrappedHourly;
''', '''            // EL RELOJ PRESTADO vive AHORA en el gancho PreAI (AntesDeLaIaDelOjo):
            // este gancho AI corre DESPUÉS de la IA del mod, así que prestarlo
            // aquí llegaba tarde para el primer ojo de cada tick (se quedaba
            // clavado en el puesto del reloj 0 y la rueda enseñaba un hueco).
            // Aquí solo se toma nota del reloj que encuentra la IA del mod.
            _preIaReloj[pr.whoAmI] = Main.GlobalTimeWrappedHourly;
''', 'el gancho AI')

# 2) el préstamo en PreAI
t = cambia(t, '''        internal static void AntesDeLaIaDelOjo(Projectile pr)
        {
            if (_modo != "mbanco" || !_preparado || pr.owner != 0) return;
            _preIaNatural[pr.whoAmI] = Main.GlobalTimeWrappedHourly;
        }
''', '''        private const bool _prestamoEnPreAI = true;

        internal static void AntesDeLaIaDelOjo(Projectile pr)
        {
            if (_modo != "mbanco" || !_preparado || pr.owner != 0) return;
            _preIaNatural[pr.whoAmI] = Main.GlobalTimeWrappedHourly;
            int tipo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.OjoEternoMinion>();
            // EL RELOJ PRESTADO: Main.GlobalTimeWrappedHourly es el tiempo total
            // de la partida (Main.DoUpdate lo fija CADA tick desde GameTime), y
            // en el servidor sin cabezas ese tiempo no corre: el reloj se queda
            // en 0. Aquí se le presta uno de verdad a cada ojo ANTES de cualquier
            // IA (PreAI corre antes de las IA del mod): 1/60 por tick desde
            // t=360 y un salto de 2 s en t=480.
            if (_tick >= 360 && _tick <= 493 && pr.type == tipo)
                Main.GlobalTimeWrappedHourly = RelojEmulado217(_tick);
        }
''', 'el préstamo en PreAI')

# 3) fuera el relleno del hueco 0 (la prueba ya cumplió)
t = cambia(t, '''            // EL RELLENO: un proyectil de paja ocupa el hueco 0 de Main.projectile
            // para que los ojos nazcan en los huecos 1…6 (así se sabe si el ojo
            // congelado era el del HUECO 0 o el del índice 0 de la formación)
            if (t == 60)
            {
                _relleno = Projectile.NewProjectile(p.GetSource_FromThis(), p.Center + new Vector2(0f, -400f), Vector2.Zero, ProjectileID.WoodenArrowFriendly, 0, 0f);
                if (_relleno >= 0 && _relleno < Main.maxProjectiles) { Main.projectile[_relleno].friendly = false; Main.projectile[_relleno].hostile = false; Main.projectile[_relleno].tileCollide = false; }
                Registrar("v6.217 · LA PRUEBA DEL HUECO 0: el relleno ocupa el hueco " + _relleno + " de Main.projectile");
                for (int i = 0; i < 6; i++)
''', '''            if (t == 60)
            {
                for (int i = 0; i < 6; i++)
''', 'fuera el relleno')
a = t.index('            if (_relleno >= 0 && _relleno < Main.maxProjectiles && Main.projectile[_relleno].active)')
b = t.index('\n', a) + 1
t = t[:a] + t[b:]
t = cambia(t, '        private static int _relleno = -1;\n', '', 'el campo del relleno')
t = cambia(t, ' _relleno = -1; Array.Clear(_aiOjos', ' Array.Clear(_aiOjos', 'el reinicio del relleno')
if '_relleno' in t:
    print('FALLA: quedan referencias al relleno')
    sys.exit(1)

V.write_text(t, encoding='utf-8')
print('V6217.cs parcheado: el reloj se presta en PreAI, fuera el relleno')
