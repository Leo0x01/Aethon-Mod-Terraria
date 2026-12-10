#!/usr/bin/env python3
# patch_arnes_v6217b.py — v6.217 — los bancos del arnés, segunda vuelta.
#
#   1) EL CONTADOR DE RC2 se atribuye por el SEGUNDO argumento de Spawn (el
#      ojo del sello llama Spawn(dios, ojo, …): el dios va de primero). Antes
#      miraba el primero y le cargaba al dios el disparo del ojo.
#   2) LA LEY DEL RC2 (un disparo por ciclo): separación mínima 90 t entre dos
#      disparos del dios, cuerpo u ojos, y lectura de RC2Cumplidos.
#   3) EL BANCO DEL DASH: el maná se pone justo antes de cada llamada al gancho
#      (el juego re-clampa el del muñeco a su máximo viejo: 20).
#   4) LA ÓRBITA: se mide el reloj del juego en el servidor y se prueba la
#      órbita con el reloj adelantado a mano.
#   5) LA PRESENCIA ESTELAR: el aliado vivo cada tick y un conejo testigo
#      (NPC no hostil).
# Todo o nada: si un ancla no casa, no se escribe nada.
import pathlib
import sys

V = pathlib.Path('/home/z/my-project/arnes/AethonArnes/V6217.cs')


def cambia(texto, viejo, nuevo, etiqueta):
    n = texto.count(viejo)
    if n != 1:
        print('FALLA [%s]: %d coincidencias' % (etiqueta, n))
        sys.exit(1)
    return texto.replace(viejo, nuevo)


t = V.read_text(encoding='utf-8')
if 'AnotarRC2(dios, ojo, idx >= 0)' in t:
    print('el arnés ya tenía la segunda vuelta')
    sys.exit(0)

# ── 1) el gancho y el anotador ──────────────────────────────────────────
t = cambia(t, '                    try { AnotarRC2(dios); }\n',
           '                    try { AnotarRC2(dios, ojo, idx >= 0); }\n', 'el gancho')

INICIO = '        private static void AnotarRC2(NPC dios)\n'
FIN = '        private static void SeguirRC2(NPC jefe)\n'
a = t.index(INICIO)
b = t.index(FIN)
NUEVO_ANOTADOR = '''        private static void AnotarRC2(NPC dios, NPC ojo, bool nacio)
        {
            if (dios == null || !nacio) return;
            if (dios.whoAmI != _idxJefe || !(dios.ModNPC is AethonSellado)) return;
            // El ojo del sello dispara con Spawn(dios, ojo, …): el dios va de
            // PRIMERO, así que el disparo se atribuye por el SEGUNDO. (La
            // primera vuelta del contador miraba el primero y le cargaba al
            // dios el disparo del ojo.)
            bool delOjo = ojo != null && ojo != dios && ojo.ModNPC is OjoDelSelloMinion;
            // LA LEY DEL MOD (v6.217): ningún RC2 del dios nace pegado a otro
            // — cuerpo y ojos por igual.
            if (_rc2Ultimo > -100000) _rc2Separacion = Math.Min(_rc2Separacion, _tick - _rc2Ultimo);
            _rc2Ultimo = _tick;
            if (delOjo)
            {
                int c; _rc2PorOjo.TryGetValue(ojo.whoAmI, out c);
                _rc2PorOjo[ojo.whoAmI] = c + 1;
                _rc2Ojos.Add("t=" + _tick + " el ojo de la Ira nº " + ojo.whoAmI + " dispara SU RC2 (el fin de su ceremonia)");
                return;
            }
            _rc2Total++;
            int paso = Lee217(dios.ModNPC, "_mPaso", -1);
            _rc2Notas.Add("t=" + _tick + " el CUERPO del dios dispara SU RC2, firmado por "
                + (paso == 20 ? "el paso 20 del ataque 20 (la piscina)" : "la sentencia del umbral")
                + " · ataque=" + Lee217(dios.ModNPC, "_mAtaque", -1) + " paso=" + paso
                + " firmada=" + Lee217(dios.ModNPC, "_mSentenciaYaFirmada", 0)
                + " pendiente=" + Lee217(dios.ModNPC, "_mSentenciaPendiente", 0));
            if (_rc2En20) { _acNacidos++; _acPaso = paso; }
        }

'''
t = t[:a] + NUEVO_ANOTADOR + t[b:]

# ── 2) el veredicto del RC2 ─────────────────────────────────────────────
t = cambia(t, '            int ojos = 0, ojosBien = 0;\n',
           '            int ojos = 0, ojosBien = 0, ojosDisparos = 0;\n', 'ojosDisparos')
t = cambia(t, '            foreach (KeyValuePair<int, int> kv in _rc2PorOjo) { ojos++; if (kv.Value == 1) ojosBien++; }\n',
           '            foreach (KeyValuePair<int, int> kv in _rc2PorOjo) { ojos++; ojosDisparos += kv.Value; if (kv.Value == 1) ojosBien++; }\n'
           '            int cumplidos = -1;\n'
           '            if (_idxJefe >= 0 && _idxJefe < Main.maxNPCs && Main.npc[_idxJefe] != null && Main.npc[_idxJefe].active && Main.npc[_idxJefe].ModNPC is AethonSellado diosVivo)\n'
           '                cumplidos = Lee217(diosVivo, "RC2Cumplidos", -1);\n', 'el foreach de los ojos')
t = cambia(t, '" · RC2 del jefe=" + _rc2Total + (_rc2Total > 1 ? " · separación mínima entre dos=" + _rc2Separacion + " t" : "")',
           '" · RC2 del CUERPO del dios=" + _rc2Total + " · RC2 de los ojos de la Ira=" + ojosDisparos'
           ' + " · separación mínima entre dos disparos (cuerpo u ojos)="'
           ' + (_rc2Separacion == int.MaxValue ? "—" : "" + _rc2Separacion + " t (la ley pide 90 o más)")'
           ' + " · disparos que NO nacieron porque otro del dios acababa de salir=" + cumplidos', 'la línea del veredicto')
t = cambia(t, '            if (_rc2Separacion < 30) FalloSonda(S217, "dos RC2 del jefe seguidos: " + _rc2Separacion + " t de separación");\n',
           '            if (_rc2Separacion < 90) FalloSonda(S217, "dos RC2 nacieron pegados: " + _rc2Separacion + " t de separación (la ley del mod pide 90 como mínimo)");\n'
           '            if (cumplidos < 0) FalloSonda(S217, "no se pudo leer RC2Cumplidos del dios");\n', 'la ley de los 90 t')

# ── 3) el maná del banco del dash ───────────────────────────────────────
t = cambia(t, '''            if (t == 100 || t == 108 || t == 200 || t == 208) LlamarAlGancho217(p, "Right");
            if (t == 104 || t == 204) LlamarAlGancho217(p, "");
            if (t == 112) LlamarAlGancho217(p, "Left");
            if (t == 116) LlamarAlGancho217(p, "LeftUp");
''', '''            // EL MANÁ: el juego re-clampa el del muñeco a su máximo viejo (20)
            // en cuanto puede; se pone justo antes de cada llamada al gancho,
            // como hace la sonda de la montura.
            if (t == 100 || t == 108 || t == 200 || t == 208) { Mana217(p, 400); LlamarAlGancho217(p, "Right"); }
            if (t == 104 || t == 204) { Mana217(p, 400); LlamarAlGancho217(p, ""); }
            if (t == 112) { Mana217(p, 200); LlamarAlGancho217(p, "Left"); _mbManaTrasGirar = p.statMana; }
            if (t == 116) { Mana217(p, 200); LlamarAlGancho217(p, "LeftUp"); _mbManaTrasDiagonal = p.statMana; }
''', 'las llamadas al gancho')
t = cambia(t, '                if (r.X > -0.99f) FalloSonda(S217, "la embestida bloquea el mando: sigue el rumbo viejo tras pulsar la otra dirección");\n',
           '                if (r.X > -0.99f) FalloSonda(S217, "la embestida bloquea el mando: sigue el rumbo viejo tras pulsar la otra dirección");\n'
           '                if (_mbManaTrasGirar != 200) FalloSonda(S217, "girar la embestida volvió a cobrar maná: " + _mbManaTrasGirar);\n', 'el giro')
t = cambia(t, '                if (Math.Abs(r.X + 0.707f) > 0.06f || Math.Abs(r.Y + 0.707f) > 0.06f) FalloSonda(S217, "la embestida no acepta la diagonal");\n',
           '                if (Math.Abs(r.X + 0.707f) > 0.06f || Math.Abs(r.Y + 0.707f) > 0.06f) FalloSonda(S217, "la embestida no acepta la diagonal");\n'
           '                if (_mbManaTrasDiagonal != 200) FalloSonda(S217, "la diagonal de la embestida volvió a cobrar maná: " + _mbManaTrasDiagonal);\n', 'la diagonal')
t = cambia(t, '                if (p.statMana < 200) FalloSonda(S217, "la embestida volvió a cobrar maná: " + p.statMana);\n', '', 'el maná a t=160')
t = cambia(t, '            if (t == 196) p.statMana = 400;\n', '', 'el maná de t=196')
t = cambia(t, 'doble-toque D en t=200 y t=208, maná devuelto a 400 en t=196)', 'doble-toque D en t=200 y t=208, maná puesto a 400 justo antes de cada toque)', 'el rótulo de la reactivación')
t = cambia(t, '                if (p.statMana < 200) FalloSonda(S217, "la segunda embestida cobró más de 200: " + p.statMana);\n', '', 'el maná a t=245')

# ── 4) la órbita y el reloj del juego ───────────────────────────────────
t = cambia(t, '            if (t >= 360 && t <= 480) VentanaDeOjos(p);\n            if (t == 482) CierreDeOjos(true);\n',
           '            if (t >= 360 && t <= 480) VentanaDeOjos(p);\n            if (t == 481) CierreDeOjos(true);\n'
           '            PruebaDelRelojDeLaOrbita(p, t);\n', 'la ventana de la órbita')
t = cambia(t, '            _ojoTicks++; _ojoN = Math.Max(_ojoN, n);\n',
           '            _ojoTicks++; _ojoN = Math.Max(_ojoN, n);\n'
           '            if (_ojoTicks == 1) _ojoRelojInicio = Main.GlobalTimeWrappedHourly;\n'
           '            _ojoRelojFin = Main.GlobalTimeWrappedHourly;\n', 'el reloj en la ventana')
t = cambia(t, ' px · giro " + radPorSegundo.ToString("0.000") + " rad/s");\n',
           ' px · giro " + radPorSegundo.ToString("0.000") + " rad/s · el reloj del juego avanzó "\n'
           '                + (_ojoRelojFin - _ojoRelojInicio).ToString("0.000") + " en " + _ojoTicks + " t (a 60 t/s serían "\n'
           '                + (_ojoTicks / 60f).ToString("0.000") + ")");\n', 'la línea de la órbita')
t = cambia(t, '            if (Math.Abs(radPorSegundo - 0.30f) > 0.10f) FalloSonda(S217, "la órbita no gira: " + radPorSegundo.ToString("0.000") + " rad/s");\n',
           '            // el giro solo se exige si el reloj del juego avanzó en el servidor\n'
           '            if (_ojoRelojFin - _ojoRelojInicio > 1f && Math.Abs(radPorSegundo - 0.30f) > 0.10f)\n'
           '                FalloSonda(S217, "la órbita no gira: " + radPorSegundo.ToString("0.000") + " rad/s");\n', 'la ley del giro')

# ── 5) la Presencia Estelar en el aliado y en el NPC testigo ────────────
t = cambia(t, '            if (_dash217 > 0 && _dash217Visto == 0 && t >= _dash217 + 60)\n',
           '            PresenciaV6217(p, t);\n'
           '            if (_dash217 > 0 && _dash217Visto == 0 && t >= _dash217 + 60)\n', 'la sonda de la presencia')
t = cambia(t, '                if (!viva) FalloSonda(S217, "LA MONTURA SE DESACTIVÓ sola a los " + (t - _relojControl) + " t");\n',
           '                if (!viva) FalloSonda(S217, "LA MONTURA SE DESACTIVÓ sola a los " + (t - _relojControl) + " t");\n'
           '                VeredictoPresencia217();\n', 'el veredicto de la presencia')
AYUDAS = '''        private static void SondaDashV6217(Player p)
'''
AYUDAS_NUEVAS = '''        private static int _mbManaTrasGirar = -1, _mbManaTrasDiagonal = -1;
        private static void Mana217(Player p, int cantidad)
        {
            p.statManaMax2 = 400;
            p.statMana = cantidad;
        }

        // ── LA PRESENCIA ESTELAR (la carta: los aliados y los NPC no hostiles
        //    la reciben). El aliado fantasma del arnés se mantenía vivo un
        //    tick por segundo; el reparto del mod ocurre cada 30 t. Ahora se
        //    le tiene vivo y al lado CADA tick, y se añade un conejo (NPC no
        //    hostil) como segundo testigo. ──
        private static int _presTestigo = -1, _presMuertes, _npcVivos, _npcConBuff, _aliadoVivos, _aliadoConBuff, _presVisto, _aliadoApagado;
        private static void PresenciaV6217(Player p, int t)
        {
            if (_presenciaJugador < 0 || _presenciaBuff <= 0) return;
            Player aliado = Main.player[_presenciaJugador];
            if (aliado != null)
            {
                if (!aliado.active || aliado.dead) _aliadoApagado++;
                aliado.active = true; aliado.dead = false;
                if (aliado.statLife <= 0) aliado.statLife = 1000;
                aliado.Center = p.Center + new Vector2(60f, 0f); aliado.velocity = Vector2.Zero;
                if (t > 150)
                {
                    _aliadoVivos++;
                    if (TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff)) { _aliadoConBuff++; if (_presVisto == 0) _presVisto = t; }
                }
            }
            if (_presTestigo < 0 && t == 120)
            {
                _presTestigo = NPC.NewNPC(p.GetSource_FromThis(), (int)p.Center.X + 100, (int)p.Center.Y, NPCID.Bunny);
                Registrar("v6.217 · el testigo de la Presencia Estelar: nace un conejo (NPC no hostil) a 100 px del jinete · hueco=" + _presTestigo);
            }
            if (_presTestigo < 0 || _presTestigo >= Main.maxNPCs) return;
            NPC n = Main.npc[_presTestigo];
            if (!n.active)
            {
                if (t % 30 == 0) { _presTestigo = NPC.NewNPC(p.GetSource_FromThis(), (int)p.Center.X + 100, (int)p.Center.Y, NPCID.Bunny); _presMuertes++; }
                return;
            }
            n.Center = p.Center + new Vector2(100f, 0f); n.velocity = Vector2.Zero;
            n.lifeMax = Math.Max(n.lifeMax, 100000); n.life = n.lifeMax;   // un conejo de 5 de vida muere al primer golpe del jefe
            if (t > 150)
            {
                _npcVivos++;
                if (TieneElBuff217(n.buffType, n.buffTime, _presenciaBuff)) _npcConBuff++;
            }
        }

        private static bool TieneElBuff217(int[] tipos, int[] tiempos, int buff)
        {
            if (tipos == null || tiempos == null) return false;
            for (int b = 0; b < tipos.Length && b < tiempos.Length; b++)
                if (tipos[b] == buff && tiempos[b] > 0) return true;
            return false;
        }

        private static void VeredictoPresencia217()
        {
            Player aliado = Main.player[_presenciaJugador];
            bool tiene = aliado != null && TieneElBuff217(aliado.buffType, aliado.buffTime, _presenciaBuff);
            Registrar("v6.217 · LA PRESENCIA ESTELAR EN LOS ALIADOS Y LOS NPC: el jugador aliado, vivo y a 60 px del jinete cada tick, tiene el buff=" + tiene
                + " · ticks con el buff=" + _aliadoConBuff + " de " + _aliadoVivos + " (el primero en el tick " + _presVisto + ")"
                + " · ticks en que el juego lo tenía apagado o muerto antes de recogerlo=" + _aliadoApagado
                + " · el conejo testigo (NPC no hostil, a 100 px): ticks con el buff=" + _npcConBuff + " de " + _npcVivos + " vivos · muertes del conejo=" + _presMuertes);
            if (_aliadoVivos < 300 || _aliadoConBuff < _aliadoVivos * 9 / 10) FalloSonda(S217, "el aliado vivo y a 60 px no recibe la Presencia Estelar: " + _aliadoConBuff + " de " + _aliadoVivos + " ticks");
            if (_npcVivos < 300 || _npcConBuff < _npcVivos * 9 / 10) FalloSonda(S217, "el NPC no hostil no recibe la Presencia Estelar: " + _npcConBuff + " de " + _npcVivos + " ticks");
        }

        // ── LA ÓRBITA Y EL RELOJ DEL JUEGO: la órbita de los ojos gira con
        //    Main.GlobalTimeWrappedHourly. Se lee cuánto avanza ese reloj en
        //    el servidor del arnés y, aparte, se adelanta 2 s de golpe: los
        //    ojos deben girar 2 s × 0,30 rad/s = 0,600 rad. ──
        private static float[] _orbitaAntes;
        private static float _orbitaReloj;
        private static void PruebaDelRelojDeLaOrbita(Player p, int t)
        {
            if (t == 480)
            {
                _orbitaAntes = AngulosDeLosOjos(p); _orbitaReloj = Main.GlobalTimeWrappedHourly;
                return;
            }
            if (t >= 481 && t <= 492) { Main.GlobalTimeWrappedHourly = _orbitaReloj + 2f; return; }
            if (t != 493) return;
            float[] ahora = AngulosDeLosOjos(p);
            Main.GlobalTimeWrappedHourly = _orbitaReloj + 13f / 60f;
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
            Registrar("v6.217 · LA ÓRBITA RESPONDE AL RELOJ: con el reloj del juego adelantado 2 s de golpe, " + n + " ojos giraron de media "
                + media.ToString("0.000") + " rad (lo justo son 0,600: 2 s × 0,30 rad/s) · reloj " + _orbitaReloj.ToString("0.000") + " → " + (_orbitaReloj + 2f).ToString("0.000")
                + " · dayRate=" + Main.dayRate + " · GameUpdateCount=" + Main.GameUpdateCount);
            if (n < 2 || Math.Abs(media - 0.60f) > 0.08f) FalloSonda(S217, "la órbita no sigue el reloj del juego: giró " + media.ToString("0.000") + " rad en " + n + " ojos");
        }

        private static float[] AngulosDeLosOjos(Player p)
        {
            int tipoOjo = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.OjoEternoMinion>();
            List<Projectile> ojos = new();
            for (int i = 0; i < Main.maxProjectiles; i++) { Projectile pr = Main.projectile[i]; if (pr != null && pr.active && pr.type == tipoOjo && pr.owner == p.whoAmI) ojos.Add(pr); }
            Vector2 centro = p.MountedCenter;
            float[] ang = new float[ojos.Count];
            for (int i = 0; i < ojos.Count; i++) ang[i] = (float)Math.Atan2(ojos[i].Center.Y - centro.Y, ojos[i].Center.X - centro.X);
            return ang;
        }

''' + AYUDAS
t = cambia(t, AYUDAS, AYUDAS_NUEVAS, 'las ayudas nuevas')

# los campos nuevos del reloj y la limpieza al reiniciar
t = cambia(t, '        private static float _ojoHuecoSuma, _ojoHuecoMax, _ojoRadio, _ojoRot, _ojoRadioMedio;\n',
           '        private static float _ojoHuecoSuma, _ojoHuecoMax, _ojoRadio, _ojoRot, _ojoRadioMedio;\n'
           '        private static float _ojoRelojInicio, _ojoRelojFin;\n', 'los campos del reloj')
t = cambia(t, '            _ojoAngAntes = null; _ojoTicks = _ojoN = 0; _ojoHuecoSuma = _ojoHuecoMax = _ojoRadio = _ojoRot = _ojoRadioMedio = 0f;\n',
           '            _ojoAngAntes = null; _ojoTicks = _ojoN = 0; _ojoHuecoSuma = _ojoHuecoMax = _ojoRadio = _ojoRot = _ojoRadioMedio = 0f;\n'
           '            _ojoRelojInicio = _ojoRelojFin = 0f;\n'
            '            _mbManaTrasGirar = _mbManaTrasDiagonal = -1; _presTestigo = -1; _presMuertes = _npcVivos = _npcConBuff = _aliadoVivos = _aliadoConBuff = _presVisto = _aliadoApagado = 0;\n'
           '            _orbitaAntes = null; _orbitaReloj = 0f;\n', 'el reinicio')

V.write_text(t, encoding='utf-8')
print('V6217.cs parcheado: contador del RC2, ley de los 90 t, maná del dash, reloj de la órbita y Presencia Estelar')
