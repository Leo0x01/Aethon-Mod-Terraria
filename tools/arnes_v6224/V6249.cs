// AethonArnes/V6249.cs — EL BANCO DE LA v6.249 (solo sandbox; NUNCA se publica).
//
//   modo «altar249»: la puerta del mundo interior en un SERVIDOR. Un servidor de
//   Terraria solo tiene un mundo, así que en multijugador el libro no abre otro:
//   despierta a Aethon Sellado en el mundo de Terraria. El banco mide que la
//   puerta pide las 1000 esencias del altar y el despertar 119, que sin ellos no
//   abre, que al abrir nace UN solo dios junto al jugador sin bolsillo ninguno,
//   que una segunda petición no crea otro y que el dios sigue vivo persiguiendo
//   a un jugador de verdad.
using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.Players;
using AethonMod.Content.Systems;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private static bool _v249Cerrado;
        private static int _v249Bien, _v249Mal, _v249Tick, _v249Etapa, _v249Desde;
        private static int _v249A = -1, _v249B = -1, _v249Dios, _v249Puerta;
        private static Vector2 _v249Casa;

        private static void C249(string que, bool bien, string detalle = "")
        {
            _v249Bien += bien ? 1 : 0;
            _v249Mal += bien ? 0 : 1;
            Registrar("[v6.249] ALTAR249 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }
        private static void Etapa249(int etapa) { _v249Etapa = etapa; _v249Desde = _v249Tick; }
        private static int T249() { return _v249Tick - _v249Desde; }
        private static void Fallar249(string que, string detalle)
        {
            C249(que, false, "etapa " + _v249Etapa + " · t+" + T249() + " · " + detalle);
            _v249Etapa = 99;
        }

        private static void Cerrar249()
        {
            NPC dios = Dios249();
            if (dios != null) dios.active = false;
            if (_v249A >= 0 && Main.player[_v249A] != null) Main.player[_v249A].active = false;
            if (_v249B >= 0 && Main.player[_v249B] != null) Main.player[_v249B].active = false;
            _v249Cerrado = true;
            Registrar("v6.249 · ALTAR249 · RESUMEN: " + (_v249Bien + _v249Mal) + " comprobaciones · BIEN " + _v249Bien
                + " · MAL " + _v249Mal + " · resultado: " + (_v249Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v249Mal == 0 ? 0 : 7);
        }

        private static void PasoAltar249()
        {
            if (_v249Cerrado) return;
            _v249Tick++;
            try { BancoAltar249(); }
            catch (Exception ex)
            {
                C249("el banco de la puerta corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                _v249Etapa = 99;
            }
            if (_v249Etapa >= 98 || _v249Tick > 60 * 60 * 2) Cerrar249();
        }

        // ═══ LAS MEDIDAS ═══
        private static int CuantosDioses249()
        {
            int cuantos = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == _v249Dios) cuantos++;
            }
            return cuantos;
        }
        private static NPC Dios249()
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == _v249Dios) return n;
            }
            return null;
        }
        private static Player Muneco249(string nombre)
        {
            for (int i = 1; i < Main.maxPlayers; i++)
            {
                if (Main.player[i] != null && Main.player[i].active) continue;
                Player p = new Player();
                p.whoAmI = (byte)i;
                p.name = nombre;
                p.active = true;
                p.dead = false;
                Main.player[i] = p;
                return p;
            }
            return null;
        }
        private static void PuertaEnLaMano249(Player p)
        {
            p.inventory[0] = new Item();
            p.inventory[0].SetDefaults(_v249Puerta);
            p.inventory[0].stack = 1;
        }
        private static void Despertar249(Player p, int nivel)
        {
            // v6.51.6 — el despertar vive EN EL GRIMORIO (el item): el muñeco lleva un
            // Grimorio del Eterno en la segunda casilla y su alma guarda el nivel.
            int eterno = ModContent.ItemType<AethonMod.Content.Weapons.GrimorioEterno>();
            p.inventory[1] = new Item();
            p.inventory[1].SetDefaults(eterno);
            p.inventory[1].stack = 1;
            p.inventory[1].GetGlobalItem<AethonMod.Content.Globals.AlmaEternoGlobalItem>().NivelDespertar = nivel;
        }

        private static void BancoAltar249()
        {
            switch (_v249Etapa)
            {
                case 0:
                {
                    ModNPC dios;
                    ModItem puerta;
                    bool hayDios = ModContent.TryFind<ModNPC>("AethonMod", "AethonSellado", out dios);
                    bool hayPuerta = ModContent.TryFind<ModItem>("AethonMod", "MundoInteriorEterno", out puerta);
                    C249("el mod trae a Aethon Sellado y la puerta del mundo interior", hayDios && hayPuerta);
                    if (!hayDios || !hayPuerta) { _v249Etapa = 99; return; }
                    _v249Dios = dios.Type;
                    _v249Puerta = puerta.Type;
                    C249("el despertar que pide la puerta de multijugador es el 119", SubmundoGrimorio.DespertarDeLlamada == 119,
                        "despertar " + SubmundoGrimorio.DespertarDeLlamada);
                    C249("arranca sin dios en el mundo y sin bolsillos", CuantosDioses249() == 0 && BolsillosInterior.Vivos == 0,
                        "dioses " + CuantosDioses249() + " · vivos " + BolsillosInterior.Vivos);
                    Player a = Muneco249("AltarA");
                    Player b = Muneco249("AltarB");
                    if (a == null || b == null) { Fallar249("los dos muñecos existen", "sin hueco libre en Main.player"); break; }
                    _v249A = a.whoAmI;
                    _v249B = b.whoAmI;
                    _v249Casa = new Vector2(400f * 16f, (float)(Main.worldSurface - 15.0) * 16f);
                    a.position = _v249Casa;
                    b.position = _v249Casa + new Vector2(64f, 0f);
                    string razon;
                    C249("sin las 1000 esencias ni el despertar la puerta no abre y dice por qué",
                        !SubmundoGrimorio.RequisitosDeLlamada(a, out razon) && !string.IsNullOrEmpty(razon), razon);
                    string razonSinNada = razon;
                    PuertaEnLaMano249(a);
                    C249("con la puerta en la mano (las 1000 esencias ya pagadas) pero sin el despertar 119 sigue sin abrir",
                        !SubmundoGrimorio.RequisitosDeLlamada(a, out razon) && !string.IsNullOrEmpty(razon) && razon != razonSinNada, razon);
                    Despertar249(a, 118);
                    C249("con la puerta y el despertar 118 aún no abre", !SubmundoGrimorio.RequisitosDeLlamada(a, out razon), razon);
                    Despertar249(a, 119);
                    C249("con la puerta y el despertar 119 la puerta abre", SubmundoGrimorio.RequisitosDeLlamada(a, out razon) && razon == null,
                        "razón " + (razon ?? "ninguna"));
                    Etapa249(1);
                    break;
                }
                case 1:
                {
                    if (T249() < 10) break;
                    Player a = Main.player[_v249A];
                    Player b = Main.player[_v249B];
                    SubmundoGrimorio.Entrar(a);
                    C249("al abrir en un servidor no nace ningún bolsillo ni mundo interior",
                        BolsillosInterior.Vivos == 0 && !BolsillosInterior.EstaDentro(a) && !SubmundoGrimorio.Activo && !SubmundoGrimorio.Dentro(a),
                        "vivos " + BolsillosInterior.Vivos);
                    C249("nace UN Aethon Sellado", CuantosDioses249() == 1, "dioses " + CuantosDioses249());
                    NPC dios = Dios249();
                    C249("el dios nace en el mundo de Terraria, sobre el jugador que abrió el libro",
                        dios != null && Math.Abs(dios.Center.X - a.Center.X) < 64f && dios.Center.Y < a.Center.Y && a.Center.Y - dios.Center.Y < 700f,
                        dios == null ? "sin dios" : "dios " + dios.Center.X + "," + dios.Center.Y + " · jugador " + a.Center.X + "," + a.Center.Y);
                    PuertaEnLaMano249(b);
                    Despertar249(b, 125);
                    SubmundoGrimorio.Entrar(b);
                    C249("una segunda petición (de otro jugador con los requisitos) no crea un segundo dios", CuantosDioses249() == 1,
                        "dioses " + CuantosDioses249());
                    Etapa249(2);
                    break;
                }
                case 2:
                {
                    if (T249() < 240) break;
                    NPC dios = Dios249();
                    bool presaReal = dios != null && dios.target < Main.maxPlayers && Main.player[dios.target] != null && Main.player[dios.target].active;
                    C249("el dios sigue vivo (no se disuelve) y persigue a un jugador de verdad del mundo",
                        dios != null && CuantosDioses249() == 1 && presaReal,
                        dios == null ? "sin dios" : "objetivo " + dios.target + " · vida " + dios.life);
                    C249("el servidor sigue sin bolsillos ni nadie dentro", BolsillosInterior.Vivos == 0 && !BolsillosInterior.HayAlguienDentro);
                    Etapa249(98);
                    break;
                }
            }
        }
    }
}
