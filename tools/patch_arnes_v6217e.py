#!/usr/bin/env python3
# patch_arnes_v6217e.py — v6.217 — ¿por qué se congela el ojo del hueco 0?
#
# El diagnóstico vio que el ojo que ocupa el hueco 0 de Main.projectile se
# queda quieto mientras los otros cinco siguen su puesto. Para saber si la
# causa es el hueco 0 o el índice 0 de la formación, el banco ocupa primero el
# hueco 0 con un proyectil de relleno (los ojos pasan a los huecos 1…6) y
# cuenta, ojo por ojo, cuántas veces corre su IA. Todo o nada.
import pathlib
import sys

V = pathlib.Path('/home/z/my-project/arnes/AethonArnes/V6217.cs')
t = V.read_text(encoding='utf-8')
if '_aiOjos' in t:
    print('el arnés ya tenía la prueba del hueco 0')
    sys.exit(0)


def cambia(texto, viejo, nuevo, etiqueta):
    n = texto.count(viejo)
    if n != 1:
        print('FALLA [%s]: %d coincidencias' % (etiqueta, n))
        sys.exit(1)
    return texto.replace(viejo, nuevo)


# 1) el relleno en el hueco 0, antes de que nazcan los ojos
t = cambia(t, '''            if (t == 60)
            {
                for (int i = 0; i < 6; i++)
                {
                    int id = Projectile.NewProjectile(p.GetSource_FromThis(), p.Center + new Vector2(40f * i, -90f), Vector2.Zero, tipoOjo, 10, 0f);
''', '''            // EL RELLENO: un proyectil de paja ocupa el hueco 0 de Main.projectile
            // para que los ojos nazcan en los huecos 1…6 (así se sabe si el ojo
            // congelado era el del HUECO 0 o el del índice 0 de la formación)
            if (t == 60)
            {
                _relleno = Projectile.NewProjectile(p.GetSource_FromThis(), p.Center + new Vector2(0f, -400f), Vector2.Zero, ProjectileID.WoodenArrowFriendly, 0, 0f);
                if (_relleno >= 0 && _relleno < Main.maxProjectiles) { Main.projectile[_relleno].friendly = false; Main.projectile[_relleno].hostile = false; Main.projectile[_relleno].tileCollide = false; }
                Registrar("v6.217 · LA PRUEBA DEL HUECO 0: el relleno ocupa el hueco " + _relleno + " de Main.projectile");
                for (int i = 0; i < 6; i++)
                {
                    int id = Projectile.NewProjectile(p.GetSource_FromThis(), p.Center + new Vector2(40f * i, -90f), Vector2.Zero, tipoOjo, 10, 0f);
''', 'el relleno')
t = cambia(t, '            if (t >= 360 && t <= 480) VentanaDeOjos(p);\n',
           '            if (_relleno >= 0 && _relleno < Main.maxProjectiles && Main.projectile[_relleno].active) { Main.projectile[_relleno].timeLeft = 60; Main.projectile[_relleno].velocity = Vector2.Zero; Main.projectile[_relleno].position = p.Center + new Vector2(0f, -400f); }\n'
           '            if (t >= 360 && t <= 480) VentanaDeOjos(p);\n', 'el relleno vivo')

# 2) el contador de IA en el gancho
t = cambia(t, '            Main.player[0].ownedProjectileCounts[tipo] = n;\n',
           '            _aiOjos[pr.whoAmI]++;\n'
           '            Main.player[0].ownedProjectileCounts[tipo] = n;\n', 'el contador de IA')
t = cambia(t, '''                  .Append(dato).Append(" · v=").Append(pr.velocity.Length().ToString("0.00"));''',
           '''                  .Append(dato).Append(" · v=").Append(pr.velocity.Length().ToString("0.00")).Append(" · IA llamada ")
                  .Append(_aiOjos[i]).Append(" veces · modo=").Append(pr.ai[0]).Append(" · t=").Append(pr.ai[1]).Append(" · vida=").Append(pr.timeLeft)
                  .Append(" · activo=").Append(pr.active);''', 'la IA en el diagnóstico')

# 3) los campos
t = cambia(t, '        private static float[] _orbitaAntes;\n',
           '        private static int _relleno = -1;\n        private static int[] _aiOjos = new int[Main.maxProjectiles];\n        private static float[] _orbitaAntes;\n', 'los campos')
t = cambia(t, '            _orbitaAntes = null; _orbitaReloj = 0f; _relojNatural217 = -1f;\n',
           '            _orbitaAntes = null; _orbitaReloj = 0f; _relojNatural217 = -1f; _relleno = -1; Array.Clear(_aiOjos, 0, _aiOjos.Length);\n', 'el reinicio')

V.write_text(t, encoding='utf-8')
print('V6217.cs parcheado: la prueba del hueco 0 y el contador de IA')
