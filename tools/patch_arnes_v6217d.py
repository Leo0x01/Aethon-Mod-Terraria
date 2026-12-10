#!/usr/bin/env python3
# patch_arnes_v6217d.py — v6.217 — el diagnóstico de los ojos en órbita.
#
# Con el reloj corriendo la rueda giró pero con huecos (de media el mayor era
# de 77° cuando lo justo son 60°). Para saber de dónde vienen, el banco
# escribe tick a tick lo que le pasa a cada ojo: su índice en la formación
# (minionPos), su error y su retraso respecto del puesto que le da el propio
# mod (SlotDeFormacion, leído por reflexión: no cambia nada) y su velocidad.
# Todo o nada.
import pathlib
import sys

V = pathlib.Path('/home/z/my-project/arnes/AethonArnes/V6217.cs')
t = V.read_text(encoding='utf-8')
if 'DiagnosticoDeOjos217(' in t:
    print('el arnés ya tenía el diagnóstico de los ojos')
    sys.exit(0)


def cambia(texto, viejo, nuevo, etiqueta):
    n = texto.count(viejo)
    if n != 1:
        print('FALLA [%s]: %d coincidencias' % (etiqueta, n))
        sys.exit(1)
    return texto.replace(viejo, nuevo)


t = cambia(t, '            PruebaDelRelojDeLaOrbita(p, t);\n',
           '            PruebaDelRelojDeLaOrbita(p, t);\n            DiagnosticoDeOjos217(p, t);\n', 'la llamada al diagnóstico')

ANCLA = '''        private static float[] AngulosDeLosOjos(Player p)
'''
NUEVO = '''        private static void DiagnosticoDeOjos217(Player p, int t)
        {
            if (!(t == 330 || t == 360 || t == 390 || t == 420 || t == 450 || t == 480 || t == 482 || t == 484
                || t == 486 || t == 488 || t == 490 || t == 492 || t == 493))
                return;
            int tipoOjo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.OjoEternoMinion>();
            MethodInfo puesto = typeof(global::AethonMod.Content.Projectiles.OjoEternoMinion).GetMethod("SlotDeFormacion",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            StringBuilder sb = new StringBuilder();
            sb.Append("v6.217 · DIAGNÓSTICO DE LOS OJOS t=").Append(t).Append(" · reloj=")
              .Append(Main.GlobalTimeWrappedHourly.ToString("0.000")).Append(" · montado=")
              .Append(p.mount.Active && p.mount.Type == ModContent.MountType<global::AethonMod.Content.Mounts.AndarEstelarMount>());
            int k = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || pr.type != tipoOjo || pr.owner != p.whoAmI) continue;
                string dato = "sin puesto";
                try
                {
                    object o = puesto.Invoke(pr.ModProjectile, new object[] { p, null });
                    if (o is Vector2 s)
                    {
                        Vector2 dc = pr.Center - p.MountedCenter, ds = s - p.MountedCenter;
                        float retraso = MathHelper.WrapAngle((float)Math.Atan2(dc.Y, dc.X) - (float)Math.Atan2(ds.Y, ds.X));
                        dato = "error=" + Vector2.Distance(s, pr.Center).ToString("0.00") + " px · retraso=" + MathHelper.ToDegrees(retraso).ToString("0.0")
                            + "° · radios=" + dc.Length().ToString("0.0") + "/" + ds.Length().ToString("0.0");
                    }
                }
                catch (Exception ex) { dato = "el puesto no se pudo leer: " + ex.InnerException?.Message; }
                sb.Append(" · ojo ").Append(k).Append(" (hueco ").Append(i).Append(", idx ").Append((int)pr.minionPos).Append("): ")
                  .Append(dato).Append(" · v=").Append(pr.velocity.Length().ToString("0.00"));
                k++;
            }
            Registrar(sb.ToString());
        }

''' + ANCLA
t = cambia(t, ANCLA, NUEVO, 'el diagnóstico')
V.write_text(t, encoding='utf-8')
print('V6217.cs parcheado: el diagnóstico de los ojos')
