// AethonArnes/V6249.cs — EL BANCO DE LA v6.249 (solo sandbox; NUNCA se publica).
//
//   modo «altar249»: la puerta del mundo interior en un SERVIDOR. Un servidor de
//   Terraria solo tiene un mundo, así que en multijugador el libro no abre otro
//   (el mundo interior queda desactivado): la puerta desata LA LLEGADA DEL DIOS
//   sobre el mundo de Terraria. El banco mide que la puerta pide las 1000
//   esencias del altar y el despertar 119, que sin ellos no abre, y luego la
//   escena entera: el tiempo corre hacia la mañana del día nuevo (de noche se
//   hace de día; de día transcurre una noche completa y la luna madura), el
//   bioma de las oleadas de hambre viste el mundo, la bruma del nacimiento
//   cubre el punto y Aethon Sellado nace UNO solo en el pico de la bruma, sin
//   bolsillo ninguno; una segunda petición no crea otra escena ni otro dios; el
//   ambiente se queda mientras el dios vive y se va cuando muere; y el dios
//   sigue vivo persiguiendo a un jugador de verdad.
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
        private static int _v249A = -1, _v249B = -1, _v249Dios, _v249Puerta, _v249Bruma;
        private static Vector2 _v249Casa;
        private static int _v249RelojAlNacer = -1, _v249LunaAntes = -1;
        private static bool _v249PasoPorLaNoche;
        private static double _v249NocheInicial = -1.0;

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
            if (_v249Etapa >= 98 || _v249Tick > 60 * 60 * 3) Cerrar249();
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
        private static int Brumas249()
        {
            int cuantos = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr != null && pr.active && pr.type == _v249Bruma) cuantos++;
            }
            return cuantos;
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
        private static string Escena249()
        {
            return "fase " + LlegadaDelDiosSistema.FaseActual + " · reloj " + LlegadaDelDiosSistema.RelojActual
                + " · en marcha " + LlegadaDelDiosSistema.EnMarcha + " · ambientada " + LlegadaDelDiosSistema.Ambientada
                + " · " + (Main.dayTime ? "día" : "noche") + " t" + (int)Main.time
                + " · dioses " + CuantosDioses249() + " · brumas " + Brumas249();
        }

        private static void BancoAltar249()
        {
            switch (_v249Etapa)
            {
                case 0:
                {
                    ModNPC dios;
                    ModItem puerta;
                    ModProjectile bruma;
                    bool hayDios = ModContent.TryFind<ModNPC>("AethonMod", "AethonSellado", out dios);
                    bool hayPuerta = ModContent.TryFind<ModItem>("AethonMod", "MundoInteriorEterno", out puerta);
                    bool hayBruma = ModContent.TryFind<ModProjectile>("AethonMod", "BrumaDeLaInvocacionProyectil", out bruma);
                    C249("el mod trae a Aethon Sellado, la puerta del mundo interior y la bruma de la invocación",
                        hayDios && hayPuerta && hayBruma);
                    if (!hayDios || !hayPuerta || !hayBruma) { _v249Etapa = 99; return; }
                    _v249Dios = dios.Type;
                    _v249Puerta = puerta.Type;
                    _v249Bruma = bruma.Type;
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
                    PuertaEnLaMano249(b);
                    Despertar249(b, 125);
                    // LA PRIMERA ESCENA ARRANCA DE NOCHE (22:00 — quedan 3,5 h de reloj por correr)
                    Main.dayTime = false;
                    Main.time = 20000.0;
                    Etapa249(1);
                    break;
                }
                case 1:   // DE NOCHE: LA PUERTA ABRE Y EL TIEMPO CORRE
                {
                    // la puerta se abre UNA vez (en el tic 10) y la hora inicial se guarda
                    // UNA vez: leerla en cada tic comparaba la hora consigo misma.
                    if (T249() == 10)
                    {
                        _v249NocheInicial = Main.time;
                        SubmundoGrimorio.Entrar(Main.player[_v249A]);
                    }
                    if (T249() < 31) break;
                    Player a = Main.player[_v249A];
                    C249("al abrir en un servidor no nace ningún bolsillo ni mundo interior",
                        BolsillosInterior.Vivos == 0 && !BolsillosInterior.EstaDentro(a) && !SubmundoGrimorio.Activo && !SubmundoGrimorio.Dentro(a),
                        "vivos " + BolsillosInterior.Vivos);
                    C249("el dios ya no nace en el acto: la escena de la llegada corre primero",
                        CuantosDioses249() == 0 && LlegadaDelDiosSistema.EnMarcha && LlegadaDelDiosSistema.FaseActual == 1,
                        Escena249());
                    C249("el tiempo corre hacia adelante sin importar que sea de noche",
                        Main.time != _v249NocheInicial || Main.dayTime,
                        "noche t" + (int)_v249NocheInicial + " → " + (Main.dayTime ? "día" : "noche") + " t" + (int)Main.time);
                    Etapa249(2);
                    break;
                }
                case 2:   // DE NOCHE SE HACE DE DÍA: LA MAÑANA DEL DÍA NUEVO
                {
                    if (!Main.dayTime) _v249PasoPorLaNoche = true;
                    if (LlegadaDelDiosSistema.FaseActual != 2) { if (Vencio249(420)) Fallar249("la escena llega al amanecer (≤ 7 s)", Escena249()); break; }
                    C249("de noche se hace de día: la escena clava la mañana del día nuevo",
                        Main.dayTime && Main.time <= 90.0 && !Main.bloodMoon,
                        (Main.dayTime ? "día" : "noche") + " t" + (int)Main.time + " · " + Escena249());
                    C249("el bioma de las oleadas de hambre viste el mundo durante la llegada",
                        LlegadaDelDiosSistema.Ambientada, Escena249());
                    C249("la bruma del nacimiento cubre el punto donde va a nacer el dios",
                        Brumas249() == 1 && Vector2.Distance(BuscarBruma249().Center, LlegadaDelDiosSistema.PuntoActual) < 500f,
                        "brumas " + Brumas249() + " · punto " + LlegadaDelDiosSistema.PuntoActual.X + "," + LlegadaDelDiosSistema.PuntoActual.Y);
                    C249("antes del pico de la bruma el dios no ha nacido",
                        CuantosDioses249() == 0 && LlegadaDelDiosSistema.RelojActual < 180, Escena249());
                    Etapa249(3);
                    break;
                }
                case 3:   // EL DIOS NACE EN EL PICO DE LA BRUMA
                {
                    if (CuantosDioses249() > 0 && _v249RelojAlNacer < 0) _v249RelojAlNacer = LlegadaDelDiosSistema.RelojActual;
                    if (_v249RelojAlNacer < 0) { if (Vencio249(240)) Fallar249("el dios nace en el pico de la bruma", Escena249()); break; }
                    Player a = Main.player[_v249A];
                    NPC dios = Dios249();
                    C249("nace UN Aethon Sellado en el pico de la bruma",
                        CuantosDioses249() == 1 && _v249RelojAlNacer >= 178 && _v249RelojAlNacer <= 190,
                        "dioses " + CuantosDioses249() + " · nacido en el reloj " + _v249RelojAlNacer + " (el pico es 180)");
                    C249("el dios nace en el mundo de Terraria, sobre el jugador que abrió el libro",
                        dios != null && Math.Abs(dios.Center.X - a.Center.X) < 64f && dios.Center.Y < a.Center.Y && a.Center.Y - dios.Center.Y < 700f,
                        dios == null ? "sin dios" : "dios " + dios.Center.X + "," + dios.Center.Y + " · jugador " + a.Center.X + "," + a.Center.Y);
                    C249("la bruma sigue cubriendo el nacimiento mientras el dios asoma",
                        Brumas249() == 1, "brumas " + Brumas249());
                    Player b = Main.player[_v249B];
                    SubmundoGrimorio.Entrar(b);
                    C249("una segunda petición (de otro jugador con los requisitos) no crea un segundo dios",
                        CuantosDioses249() == 1, "dioses " + CuantosDioses249() + " · " + Escena249());
                    Etapa249(4);
                    break;
                }
                case 4:   // LA ESCENA TERMINA; EL BIOMA SE QUEDA CON EL DIOS
                {
                    if (T249() < 300) break;
                    C249("la escena termina tras el amanecer (y la segunda petición no desató otra)",
                        !LlegadaDelDiosSistema.EnMarcha && LlegadaDelDiosSistema.FaseActual == 0, Escena249());
                    C249("el bioma de las oleadas se queda mientras el dios vive",
                        LlegadaDelDiosSistema.Ambientada && CuantosDioses249() == 1, Escena249());
                    NPC dios = Dios249();
                    bool presaReal = dios != null && dios.target < Main.maxPlayers && Main.player[dios.target] != null && Main.player[dios.target].active;
                    C249("el dios sigue vivo (no se disuelve) y persigue a un jugador de verdad del mundo",
                        dios != null && CuantosDioses249() == 1 && presaReal,
                        dios == null ? "sin dios" : "objetivo " + dios.target + " · vida " + dios.life);
                    C249("el servidor sigue sin bolsillos ni nadie dentro", BolsillosInterior.Vivos == 0 && !BolsillosInterior.HayAlguienDentro);
                    NPC d = Dios249();
                    if (d != null) { d.life = 0; d.checkDead(); }
                    Etapa249(5);
                    break;
                }
                case 5:   // EL BIOMA SE VA CUANDO EL DIOS MUERE
                {
                    if (LlegadaDelDiosSistema.Ambientada) { if (Vencio249(420)) Fallar249("el ambiente se va cuando el dios muere", Escena249()); break; }
                    C249("el ambiente se va cuando el dios muere (la luna de sangre y la niebla se disuelven)",
                        !LlegadaDelDiosSistema.Ambientada && CuantosDioses249() == 0, Escena249());
                    C249("el día nuevo clavado por la escena sigue ahí",
                        Main.dayTime && Main.time > 90.0, (Main.dayTime ? "día" : "noche") + " t" + (int)Main.time);
                    // LA SEGUNDA ESCENA ARRANCA DE DÍA (la mañana siguiente): debe transcurrir una noche completa
                    _v249LunaAntes = Main.moonPhase;
                    _v249PasoPorLaNoche = false;
                    Player b = Main.player[_v249B];
                    SubmundoGrimorio.Entrar(b);
                    Etapa249(6);
                    break;
                }
                case 6:   // DE DÍA: TRANSCURRE UNA NOCHE COMPLETA Y LLEGA EL NUEVO DÍA
                {
                    if (!Main.dayTime) _v249PasoPorLaNoche = true;
                    if (LlegadaDelDiosSistema.FaseActual != 2) { if (Vencio249(420)) Fallar249("de día la escena también llega al amanecer (≤ 7 s)", Escena249()); break; }
                    C249("si es de día, transcurre una noche completa y llega el nuevo día",
                        Main.dayTime && Main.time <= 90.0 && _v249PasoPorLaNoche,
                        (Main.dayTime ? "día" : "noche") + " t" + (int)Main.time + " · pasó por la noche " + _v249PasoPorLaNoche);
                    C249("la noche que transcurre madura la luna",
                        (Main.moonPhase + 8 - _v249LunaAntes) % 8 == 1,
                        "luna " + _v249LunaAntes + " → " + Main.moonPhase);
                    C249("la segunda llegada también viste el bioma y su bruma cubre el punto",
                        LlegadaDelDiosSistema.Ambientada && Brumas249() == 1, Escena249());
                    Etapa249(7);
                    break;
                }
                case 7:   // EL SEGUNDO DIOS
                {
                    if (CuantosDioses249() == 0) { if (Vencio249(240)) Fallar249("el segundo dios nace en el pico de su bruma", Escena249()); break; }
                    C249("el segundo dios también nace UNO solo entre las brumas",
                        CuantosDioses249() == 1, "dioses " + CuantosDioses249() + " · " + Escena249());
                    Etapa249(98);
                    break;
                }
            }
        }

        private static bool Vencio249(int ticks) { return T249() > ticks; }
        private static Projectile BuscarBruma249()
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr != null && pr.active && pr.type == _v249Bruma) return pr;
            }
            return null;
        }
    }
}
