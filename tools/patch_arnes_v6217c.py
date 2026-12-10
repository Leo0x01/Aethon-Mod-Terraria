#!/usr/bin/env python3
# patch_arnes_v6217c.py — v6.217 — el reloj de la órbita.
#
# Main.DoUpdate fija Main.GlobalTimeWrappedHourly CADA tick desde el tiempo
# total de la partida (leído en el ensamblado real: gameTime.TotalGameTime.
# TotalSeconds % 3600). En el servidor sin cabezas del arnés ese tiempo no
# corre: el reloj se queda en 0 y la órbita no puede girar ahí. El banco le
# presta a los ojos un reloj de verdad justo antes de su IA (el gancho
# GlobalProjectile.AI, que corre antes de la IA del mod): 1/60 por tick desde
# t=360 y un salto de 2 s en t=480. Todo o nada.
import pathlib
import sys

V = pathlib.Path('/home/z/my-project/arnes/AethonArnes/V6217.cs')
t = V.read_text(encoding='utf-8')
if 'RelojEmulado217(' in t:
    print('el arnés ya tenía el reloj prestado')
    sys.exit(0)


def cambia(texto, viejo, nuevo, etiqueta):
    n = texto.count(viejo)
    if n != 1:
        print('FALLA [%s]: %d coincidencias' % (etiqueta, n))
        sys.exit(1)
    return texto.replace(viejo, nuevo)


VIEJO_1 = '            Main.player[0].ownedProjectileCounts[tipo] = n;\n'
NUEVO_1 = '''            // EL RELOJ PRESTADO: Main.GlobalTimeWrappedHourly es el tiempo
            // total de la partida (Main.DoUpdate lo fija CADA tick desde
            // GameTime), y en el servidor sin cabezas ese tiempo no corre: el
            // reloj se queda en 0. Aquí se le presta uno de verdad a los ojos,
            // justo antes de su IA: 1/60 por tick desde t=360 y un salto de
            // 2 s en t=480 (la órbita del mod gira con ese reloj).
            if (_tick >= 360 && _tick <= 493 && pr.type == tipo)
                Main.GlobalTimeWrappedHourly = RelojEmulado217(_tick);
            Main.player[0].ownedProjectileCounts[tipo] = n;
'''
t = cambia(t, VIEJO_1, NUEVO_1, 'el reloj en el gancho de los ojos')

INICIO = '        private static void PruebaDelRelojDeLaOrbita(Player p, int t)\n'
FIN = '        private static float[] AngulosDeLosOjos(Player p)\n'
a = t.index(INICIO)
b = t.index(FIN)
NUEVA_PRUEBA = '''        private static float RelojEmulado217(int t) => t < 360 ? 0f : (t - 360) / 60f + (t >= 480 ? 2f : 0f);

        private static void PruebaDelRelojDeLaOrbita(Player p, int t)
        {
            if (t == 359)
            {
                _relojNatural217 = Main.GlobalTimeWrappedHourly;
                return;
            }
            if (t == 480)
            {
                _orbitaAntes = AngulosDeLosOjos(p); _orbitaReloj = Main.GlobalTimeWrappedHourly;
                return;
            }
            if (t != 493) return;
            float[] ahora = AngulosDeLosOjos(p);
            float relojAhora = Main.GlobalTimeWrappedHourly;
            float justo = (relojAhora - _orbitaReloj) * 0.30f;   // lo que manda el mod: ω = 0,30 rad/s
            float giro = 0f; int n = 0;
            if (_orbitaAntes != null && ahora != null && _orbitaAntes.Length == ahora.Length)
                for (int i = 0; i < ahora.Length; i++)
                {
                    float d = ahora[i] - _orbitaAntes[i];
                    while (d > MathHelper.Pi) d -= MathHelper.TwoPi;
                    while (d < -MathHelper.Pi) d += MathHelper.TwoPi;
                    giro += d; n++;
                }
            float media = n > 0 ? giro / n : 0f;
            Registrar("v6.217 · LA ÓRBITA RESPONDE AL RELOJ: el reloj natural del servidor sin cabezas a t=359 era " + _relojNatural217.ToString("0.000")
                + " (no corre: por eso el banco le presta uno) · con el reloj prestado saltando de " + _orbitaReloj.ToString("0.000") + " a " + relojAhora.ToString("0.000")
                + " s, " + n + " ojos giraron de media " + media.ToString("0.000") + " rad (lo justo: " + justo.ToString("0.000") + " = " + (relojAhora - _orbitaReloj).ToString("0.00")
                + " s × 0,30 rad/s) · dayRate=" + Main.dayRate + " · GameUpdateCount=" + Main.GameUpdateCount);
            if (n < 2 || Math.Abs(media - justo) > 0.08f) FalloSonda(S217, "la órbita no sigue el reloj del juego: giró " + media.ToString("0.000") + " rad en " + n + " ojos");
        }

'''
t = t[:a] + NUEVA_PRUEBA + t[b:]

t = cambia(t, '        private static float[] _orbitaAntes;\n        private static float _orbitaReloj;\n',
           '        private static float[] _orbitaAntes;\n        private static float _orbitaReloj, _relojNatural217 = -1f;\n', 'los campos del reloj')
t = cambia(t, '            _orbitaAntes = null; _orbitaReloj = 0f;\n',
           '            _orbitaAntes = null; _orbitaReloj = 0f; _relojNatural217 = -1f;\n', 'el reinicio del reloj')

V.write_text(t, encoding='utf-8')
print('V6217.cs parcheado: el reloj prestado de la órbita')
