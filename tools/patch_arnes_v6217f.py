#!/usr/bin/env python3
# patch_arnes_v6217f.py — v6.217 — ¿qué reloj ve el ojo dentro de su IA?
#
# La prueba del hueco 0 descartó el hueco: el ojo que se congela es el del
# índice 0 de la formación (con un relleno en el hueco 0, los ojos nacen en
# los huecos 1…6 y el del idx 0 sigue quieto). Su IA corre (ai[1] avanza),
# pero se queda clavado en el puesto que le tocaría con el reloj en 0. Para
# ver si su IA lee otro reloj, el banco toma nota ojo por ojo en tres
# momentos: antes de la IA (gancho PreAI), justo antes de la IA del mod (el
# gancho AI, que presta el reloj) y justo después (gancho PostAI: reloj,
# velocidad y distancia al puesto). Todo o nada.
import pathlib
import sys

V = pathlib.Path('/home/z/my-project/arnes/AethonArnes/V6217.cs')
t = V.read_text(encoding='utf-8')
if '_postIaReloj' in t:
    print('el arnés ya medía el reloj dentro de la IA')
    sys.exit(0)


def cambia(texto, viejo, nuevo, etiqueta):
    n = texto.count(viejo)
    if n != 1:
        print('FALLA [%s]: %d coincidencias' % (etiqueta, n))
        sys.exit(1)
    return texto.replace(viejo, nuevo)


# 1) el gancho AI toma nota del reloj ANTES de prestarlo
t = cambia(t, '            _aiOjos[pr.whoAmI]++;\n',
           '            _preIaReloj[pr.whoAmI] = Main.GlobalTimeWrappedHourly;\n'
           '            _aiOjos[pr.whoAmI]++;\n', 'el reloj antes del préstamo')

# 2) los ganchos PreAI y PostAI de la clase de proyectil
t = cambia(t, '''    public class OjosV6217 : GlobalProjectile
    {
        public override void AI(Projectile projectile)
        {
            ArnesSistema.LosOjosDelMuñeco(projectile);
        }
''', '''    public class OjosV6217 : GlobalProjectile
    {
        public override bool PreAI(Projectile projectile)
        {
            ArnesSistema.AntesDeLaIaDelOjo(projectile);
            return true;
        }

        public override void AI(Projectile projectile)
        {
            ArnesSistema.LosOjosDelMuñeco(projectile);
        }

        public override void PostAI(Projectile projectile)
        {
            ArnesSistema.DespuesDeLaIaDelOjo(projectile);
        }
''', 'los ganchos')

# 3) las dos funciones y la lectura del puesto
ANCLA = '        private static void DiagnosticoDeOjos217(Player p, int t)\n'
NUEVO = '''        private static MethodInfo _puesto217;

        private static float DistanciaAlPuesto217(Projectile pr, Player p)
        {
            try
            {
                _puesto217 ??= typeof(global::AethonMod.Content.Projectiles.OjoEternoMinion).GetMethod("SlotDeFormacion",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                object o = _puesto217.Invoke(pr.ModProjectile, new object[] { p, null });
                return o is Vector2 s ? Vector2.Distance(s, pr.Center) : -1f;
            }
            catch { return -1f; }
        }

        internal static void AntesDeLaIaDelOjo(Projectile pr)
        {
            if (_modo != "mbanco" || !_preparado || pr.owner != 0) return;
            _preIaNatural[pr.whoAmI] = Main.GlobalTimeWrappedHourly;
        }

        internal static void DespuesDeLaIaDelOjo(Projectile pr)
        {
            if (_modo != "mbanco" || !_preparado || pr.owner != 0) return;
            int tipo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.OjoEternoMinion>();
            if (pr.type != tipo) return;
            _postIaReloj[pr.whoAmI] = Main.GlobalTimeWrappedHourly;
            _postIaV[pr.whoAmI] = pr.velocity.Length();
            _postIaDist[pr.whoAmI] = DistanciaAlPuesto217(pr, Main.player[0]);
        }

''' + ANCLA
t = cambia(t, ANCLA, NUEVO, 'las lecturas antes y después')

# 4) el diagnóstico escribe las tres lecturas
t = cambia(t, '''                  .Append(" · activo=").Append(pr.active);''',
           '''                  .Append(" · activo=").Append(pr.active)
                  .Append(" · reloj antes de la IA=").Append(_preIaNatural[i].ToString("0.000"))
                  .Append(" / al prestarlo=").Append(_preIaReloj[i].ToString("0.000"))
                  .Append(" / tras la IA=").Append(_postIaReloj[i].ToString("0.000"))
                  .Append(" · v tras la IA=").Append(_postIaV[i].ToString("0.00"))
                  .Append(" · dist al puesto tras la IA=").Append(_postIaDist[i].ToString("0.00"));''', 'las lecturas en el diagnóstico')

# 5) los campos y su reinicio
t = cambia(t, '        private static int[] _aiOjos = new int[Main.maxProjectiles];\n',
           '        private static int[] _aiOjos = new int[Main.maxProjectiles];\n'
           '        private static float[] _preIaNatural = new float[Main.maxProjectiles];\n'
           '        private static float[] _preIaReloj = new float[Main.maxProjectiles];\n'
           '        private static float[] _postIaReloj = new float[Main.maxProjectiles];\n'
           '        private static float[] _postIaV = new float[Main.maxProjectiles];\n'
           '        private static float[] _postIaDist = new float[Main.maxProjectiles];\n', 'los campos')
t = cambia(t, 'Array.Clear(_aiOjos, 0, _aiOjos.Length);\n',
           'Array.Clear(_aiOjos, 0, _aiOjos.Length);\n'
           '            Array.Clear(_preIaNatural, 0, _preIaNatural.Length); Array.Clear(_preIaReloj, 0, _preIaReloj.Length);\n'
           '            Array.Clear(_postIaReloj, 0, _postIaReloj.Length); Array.Clear(_postIaV, 0, _postIaV.Length); Array.Clear(_postIaDist, 0, _postIaDist.Length);\n',
           'el reinicio')

V.write_text(t, encoding='utf-8')
print('V6217.cs parcheado: el reloj dentro de la IA de cada ojo')
