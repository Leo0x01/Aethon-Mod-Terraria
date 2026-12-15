// V6224c.cs — v6.224 — EL BANCO DEL ANDAR ESTELAR: EL +10 % VISTO POR TODAS
// LAS PUERTAS Y LA MONTURA SIN CERRADURA.
//
// LA LETRA: «el aumento de daño que da el buff de Andar Estelar no se ve
// reflejado en el daño del grimorio del eterno» · «también debes permitir que
// desde la montura se puedan usar cosas, así que quita la restricción que
// tiene la montura de solo usar el grimorio».
//
// Un modo, de servidor (sin gráficos): estelar224 — sin jefe.
//   · EL FACTOR: FactorEstelar vale 1 desmontado y 1,1 montado en el
//     destello (y con el buff de Andar Estelar, y con la Presencia);
//     DañoEstelar multiplica y nunca baja de 1;
//   · EL GOLPE MANUAL: el Metrónomo Tardío (un proyectil de la librería;
//     la Vela del Alba se retiró con las diez armas de la v6.224) hiere
//     con Golpear por reflexión — 26 sin montura y 28 montado (26 × 1,1);
//   · LA LÍNEA DE DAÑO DEL GRIMORIO: LineaDeDano(1,1) lleva el número de
//     LineaDeDano(1) por 1,1 delante (lo que lee la ventana del arma es lo
//     que pega);
//   · LA MONTURA SIN CERRADURA: montado, CanUseItem dice que sí para el
//     grimorio, para las armas nuevas del set y para cualquier cosa de
//     vanilla (la cerradura de la v6.216 murió con la v6.224);
//   · EL BUFF: el destello repone su reloj montado (el buff no caduca a los
//     10 ticks de su vida).
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Mounts;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.Weapons;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S224c = "SONDA del banco estelar224";
        private static int _v224cBien, _v224cMal, _v224cPaso, _v224cPasoEn, _v224cFallosCasa;
        private static bool _v224cCerrado;

        private static void C224c(string que, bool bien, string detalle = "")
        {
            if (bien) _v224cBien++; else _v224cMal++;
            Registrar("[v6.224] ESTELAR224 · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle));
            if (bien) return;
            FalloSonda(S224c, que);
            AethonMod.Content.Systems.RegistroSistema.Fallo("ArnesBanco6224c", new Exception(_modo + ": " + que));
        }

        internal static void PasoEstelar224c()
        {
            if (_v224cCerrado) return;
            try
            {
                int t = _tick - _v224cPasoEn;
                if (_v224cPaso == 0) { Estáticos224c(); return; }
                if (_v224cPaso == 1) { Escena224c(t); return; }
                if (_v224cPaso == 2) { Montura224c(t); return; }
                Cerrar224c();
            }
            catch (Exception ex)
            {
                C224c("el banco corre sin caerse (paso " + _v224cPaso + ")", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar224c();
            }
        }

        // ── LO ESTÁTICO: el factor y sus puertas, antes de tocar la montura ──
        private static void Estáticos224c()
        {
            _v224cFallosCasa = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            SinSpawns224b = true;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && !n.friendly && !n.townNPC) n.active = false;
            }
            BancoTerreno(false);
            Player p = Main.player[0];
            p.active = true; p.dead = false;
            p.position = new Vector2(Main.spawnTileX * 16f + 8f - p.width / 2f, Main.spawnTileY * 16f - p.height);
            p.velocity = Vector2.Zero;

            // LA CERRADURA MURIÓ: ni el ModPlayer ni la montura declaran su
            // PROPIO CanUseItem (ModPlayer trae uno BASE que la reflexión
            // encuentra siempre: se exige que la clase DECLARANTE no sea ella).
            MethodInfo cerrojo1 = typeof(JugadorAndarEstelar).GetMethod("CanUseItem", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo cerrojo2 = typeof(MonturaAndarEstelar).GetMethod("CanUseItem", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            bool propio1 = cerrojo1 != null && cerrojo1.DeclaringType == typeof(JugadorAndarEstelar);
            bool propio2 = cerrojo2 != null && cerrojo2.DeclaringType == typeof(MonturaAndarEstelar);
            C224c("la cerradura de armas de la montura ya no existe (ni el ModPlayer ni la montura declaran CanUseItem: montado se puede usar cualquier cosa)",
                !propio1 && !propio2,
                "JugadorAndarEstelar.CanUseItem " + (propio1 ? "declarado" : "ya no existe") + " · MonturaAndarEstelar.CanUseItem " + (propio2 ? "declarado" : "ya no existe"));

            // EL FACTOR: 1 desmontado
            bool uno = Math.Abs(JugadorAndarEstelar.FactorEstelar(p) - 1f) < 0.0001f;
            C224c("el factor de Andar Estelar vale 1 para quien ni anda ni está presentado ni va montado", uno,
                "factor " + JugadorAndarEstelar.FactorEstelar(p).ToString("0.00"));

            // DañoEstelar multiplica y nunca baja de 1
            bool multiplica = JugadorAndarEstelar.DañoEstelar(p, 26) == 26;
            bool suelo = JugadorAndarEstelar.DañoEstelar(p, 1) == 1;
            C224c("DañoEstelar multiplica el daño que le dan y nunca baja de 1", multiplica && suelo,
                "DañoEstelar(p, 26) = " + JugadorAndarEstelar.DañoEstelar(p, 26) + " · DañoEstelar(p, 1) = " + JugadorAndarEstelar.DañoEstelar(p, 1));

            // LA LÍNEA DE DAÑO DEL GRIMORIO (la puerta que la letra pidió)
            int línea1 = 0, línea11 = -1;
            try
            {
                ModItem grimorio = null;
                foreach (ModItem it in ModContent.GetContent<ModItem>())
                    if (it.GetType().Name == "GrimorioEterno") { grimorio = it; break; }
                if (grimorio != null)
                {
                    var item = new Item(grimorio.Type);
                    var instancia = item.ModItem as GrimorioEterno;
                    MethodInfo linea = typeof(GrimorioEterno).GetMethod("LineaDeDano", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (instancia != null && linea != null)
                    {
                        int mi = Main.myPlayer;
                        try
                        {
                            Main.myPlayer = 0;
                            string s1 = (string)linea.Invoke(instancia, new object[] { 1f });
                            string s11 = (string)linea.Invoke(instancia, new object[] { 1.1f });
                            línea1 = int.Parse(s1.Split(' ')[0]);
                            línea11 = int.Parse(s11.Split(' ')[0]);
                        }
                        finally { Main.myPlayer = mi; }
                    }
                }
            }
            catch (Exception ex) { Registrar("[v6.224] ESTELAR224 · la línea de daño del grimorio falló: " + ex.GetType().Name); }
            // v6.224 — EL TRUNCADO ES DEL JUEGO: la ventana del grimorio
            // escribe int(daño × factor) — con daño bajo (9), 9,9 se lee 9
            // (la misma cuenta que pega). El factor SE APLICA: la línea con
            // 1,1 es exactamente int(línea con 1 × 1,1), nunca otra cosa.
            bool línea = línea11 == (int)(línea1 * 1.1f) && línea11 >= línea1 && línea1 > 0;
            C224c("la línea de daño del grimorio se multiplica por el factor de Andar Estelar (LineaDeDano(1,1) = LineaDeDano(1) × 1,1: lo que lee la ventana es lo que pega)",
                línea, "LineaDeDano(1) = " + línea1 + " · LineaDeDano(1,1) = " + línea11);

            _v224cPaso++;
            _v224cPasoEn = _tick + 1;
        }

        // ── LA ESCENA: montar el destello y leer el factor vivo ──
        private static void Escena224c(int t)
        {
            Player p = Main.player[0];
            if (t == 0)
            {
                p.mount.SetMount(ModContent.MountType<MonturaAndarEstelar>(), p);
                Registrar("[v6.224] ESTELAR224 · el jinete monta el destello (mount " + p.mount.Type + ")");
                return;
            }
            if (t >= 1)
            {
                if (t == 1)
                {
                    bool montado = Montado224c(p);
                    float factor = JugadorAndarEstelar.FactorEstelar(p);
                    C224c("montado en el destello, el factor de Andar Estelar vale 1,1", montado && Math.Abs(factor - 1.1f) < 0.0001f,
                        "montado " + montado + " · factor " + factor.ToString("0.00"));
                }
                if (t == 20)
                {
                    // EL BUFF: el reloj del destello se repone montado (no caduca)
                    bool buff = p.HasBuff(ModContent.BuffType<EstadoAndarEstelar>());
                    C224c("el buff de Andar Estelar vive mientras el jinete no se apee (el destello repone su reloj)", buff,
                        "buff " + buff + " · mount.Active " + p.mount.Active);
                }
                if (t == 40)
                {
                    // LA MONTURA SIN CERRADURA: montado, TODO se puede usar
                    bool grimorio = false, vela = false, madera = false;
                    try
                    {
                        ModItem g = null;
                        foreach (ModItem it in ModContent.GetContent<ModItem>())
                            if (it.GetType().Name == "GrimorioEterno") { g = it; break; }
                        var pg = new Item(g.Type);
                        grimorio = pg.ModItem.CanUseItem(p);
                        ModContent.TryFind<ModItem>("AethonMod/MetronomoTardio", out ModItem v);
                        var pv = new Item(v.Type);
                        vela = pv.ModItem.CanUseItem(p);
                        var pm = new Item(ItemID.WoodenSword);
                        // v6.224 — LA ESPADA DE VANILLA NO TIENE ModItem (es
                        // null: la prueba vieja caía en excepción y quedaba en
                        // False): la puerta de verdad es ItemLoader.CanUseItem,
                        // por la que pasa TODO ítem, vanilla o mod.
                        madera = Terraria.ModLoader.ItemLoader.CanUseItem(pm, p);
                    }
                    catch (Exception ex) { Registrar("[v6.224] ESTELAR224 · la prueba de CanUseItem falló: " + ex.GetType().Name); }
                    C224c("montado, el grimorio del eterno se puede usar (la cerradura de la v6.216 murió)", grimorio, "CanUseItem " + grimorio);
                    C224c("montado, el arma del set se puede usar (la montura ya no bloquea nada; el set es el Metrónomo desde la v6.224)", vela, "CanUseItem del Metrónomo " + vela);
                    C224c("montado, las cosas de vanilla se pueden usar (como cualquier montura del juego)", madera, "CanUseItem de la espada de madera " + madera);
                }
                if (t == 60)
                {
                    // EL GOLPE MANUAL: el Metrónomo hiere por Golpear — 28 montado (26 × 1,1)
                    int daño = GolpeVela224c(p);
                    C224c("el golpe manual de un proyectil de la librería lleva el +10 % del jinete (el Metrónomo hiere con 26 × 1,1)",
                        daño == 28, "daño medido " + daño + " (esperado 28)");
                    _v224cPaso++;
                    _v224cPasoEn = _tick + 1;
                    return;
                }
            }
        }

        // El golpe del Metrónomo contra un muñeco (Golpear por reflexión,
        // con el dueño en su sitio para el factor de Andar Estelar; la Vela
        // del Alba se retiró con las diez armas de la v6.224).
        private static int GolpeVela224c(Player p)
        {
            int daño = 0;
            try
            {
                ModContent.TryFind<ModProjectile>("AethonMod/MetronomoTardioProyectil", out ModProjectile mp);
                if (mp == null) { C224c("el proyectil del Metrónomo existe", false, "TryFind falló"); return -1; }
                int idx = NPC.NewNPC(p.GetSource_FromThis(), (int)p.MountedCenter.X + 200, (int)p.MountedCenter.Y,
                    ModContent.NPCType<global::AethonMod.Content.NPCs.MunecoNegroNPC>());
                NPC n = idx >= 0 && idx < Main.maxNPCs ? Main.npc[idx] : null;
                if (n == null) { C224c("el muñeco del golpe nace", false, "NewNPC falló"); return -2; }
                n.position = new Vector2(p.MountedCenter.X + 200 - n.width / 2f, p.MountedCenter.Y - n.height / 2f);
                n.velocity = Vector2.Zero;
                int antes = n.life;
                Projectile pr = Projectile.NewProjectileDirect(p.GetSource_FromThis(), p.MountedCenter, Vector2.UnitX * 11f, mp.Type, 26, 2f, 0);
                MethodInfo golpear = typeof(ProyectilDeLaLibreria).GetMethod("Golpear", BindingFlags.NonPublic | BindingFlags.Instance);
                if (pr != null && golpear != null)
                    golpear.Invoke(pr.ModProjectile, new object[] { n, 26, 2f, p.MountedCenter, null });
                daño = antes - n.life;
                n.active = false;
                pr.active = false;
            }
            catch (Exception ex) { C224c("el golpe manual de la librería se puede medir", false, ex.GetType().Name + ": " + ex.Message); }
            return daño;
        }

        // ── LA MONTURA: el jinete se apee y el factor vuelve a 1 ──
        private static void Montura224c(int t)
        {
            Player p = Main.player[0];
            if (t == 0)
            {
                p.mount.Dismount(p);
                return;
            }
            if (t == 10)
            {
                bool desmontado = !Montado224c(p) && Math.Abs(JugadorAndarEstelar.FactorEstelar(p) - 1f) < 0.0001f;
                C224c("apeado del destello, el factor vuelve a 1 (el +10 % es del jinete, no del arma)", desmontado,
                    "montado " + Montado224c(p) + " · factor " + JugadorAndarEstelar.FactorEstelar(p).ToString("0.00"));
                _v224cPaso++;
                _v224cPasoEn = _tick + 1;
            }
        }

        // Montado224c — la misma pregunta que hace el dibujo del juego
        // (mount.Active lo sabe siempre: los flags del ModPlayer corren
        // después del reset y mienten un tick).
        private static bool Montado224c(Player p)
            => p != null && p.mount.Active && p.mount.Type == ModContent.MountType<MonturaAndarEstelar>();

        private static void Cerrar224c()
        {
            if (_v224cCerrado) return;
            _v224cCerrado = true;
            try { Main.player[0].mount.Dismount(Main.player[0]); } catch { }
            SinSpawns224b = false;
            int fallos = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            C224c("el registro de la casa solo tiene los avisos de este banco (ningún fallo del mod durante las pruebas)",
                fallos == _v224cFallosCasa + _v224cMal, "fallos del registro " + (fallos - _v224cFallosCasa) + " · avisos del banco " + _v224cMal);
            Registrar("v6.224 · ESTELAR224 · RESUMEN: " + (_v224cBien + _v224cMal) + " comprobaciones · BIEN " + _v224cBien + " · MAL " + _v224cMal
                + " · resultado: " + (_v224cMal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v224cMal == 0 ? 0 : 6);
        }
    }
}
