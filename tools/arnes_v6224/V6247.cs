// AethonArnes/V6247.cs — LOS DOS BANCOS DE LA v6.247 (solo sandbox; NUNCA se publica).
//
//   modo «eventos247»: el grimorio comenta los eventos de Terraria. El banco
//   enciende y apaga las banderas de Terraria en el servidor y mide que cada
//   evento se detecte UNA vez al empezar, que no repita mientras dura, que dos
//   eventos a la vez se digan espaciados, que solo una de cada tres lluvias
//   hable, que sin el libro a la vista no se diga nada, que las 28 frases
//   tengan texto y que el mod no registre ningún fallo.
//   modo «grito247»: el grito del cambio de fase. El dios pelea de verdad
//   contra el muñeco: grita una vez al nacer, otra al entrar en la fase 2 y
//   otra en la 3; pedir el grito de una fase ya gritada no hace nada; las
//   ondas alcanzan las cuatro esquinas de los tres tamaños de mundo y cada
//   fase lanza más frentes que la anterior.
using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.Players;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private static bool _v247Cerrado;
        private static int _v247Bien, _v247Mal, _v247Tick, _v247Etapa, _v247Desde, _v247Presa = -1, _v247Dios = -1, _v247Fallos0;

        private static string Modo247 { get { return _modo == "grito247" ? "GRITO247" : "EVENTOS247"; } }

        private static void C247(string que, bool bien, string detalle = "")
        {
            _v247Bien += bien ? 1 : 0;
            _v247Mal += bien ? 0 : 1;
            Registrar("[v6.247] " + Modo247 + " · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }
        private static void Etapa247(int etapa) { _v247Etapa = etapa; _v247Desde = _v247Tick; }
        private static int T247() { return _v247Tick - _v247Desde; }
        private static bool Vencio247(int ticks) { return T247() > ticks; }
        private static NPC Dios247() { return _v247Dios >= 0 && _v247Dios < Main.maxNPCs ? Main.npc[_v247Dios] : null; }

        /// <summary>Espera una condición (como Vencio246): devuelve true cuando se cumple; si se pasa del plazo, la marca en rojo.</summary>
        private static bool Esperar247(Func<bool> condicion, int maximo, string que)
        {
            if (condicion()) return true;
            if (Vencio247(maximo)) Fallar247(que, "no llegó en " + maximo + " t · " + Cuadro247());
            return false;
        }

        private static void Fallar247(string que, string detalle)
        {
            C247(que, false, "etapa " + _v247Etapa + " · t+" + T247() + " · " + detalle);
            _v247Etapa = 99;
        }

        private static void Cerrar247()
        {
            _v247Cerrado = true;
            Registrar("v6.247 · " + Modo247 + " · RESUMEN: " + (_v247Bien + _v247Mal) + " comprobaciones · BIEN " + _v247Bien
                + " · MAL " + _v247Mal + " · resultado: " + (_v247Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v247Mal == 0 ? 0 : 7);
        }

        // ═══ EL BANCO DE LOS EVENTOS ═══
        private static readonly string[] Bases247 =
        {
            "LunaDeSangre", "Eclipse", "LunaDeCalabaza", "LunaGelida", "LluviaDeSlime", "Lluvia",
            "Gobelinos", "LegionDeEscarcha", "Piratas", "Marcianos", "Pilares",
        };
        private static readonly int[] Variantes247 = { 3, 3, 3, 3, 3, 2, 2, 2, 2, 2, 3 };

        private static int V247(int s) { return VocesDeEventoSistema.VecesPorSuceso[s]; }
        private static int D247(int s) { return VocesDeEventoSistema.VecesDichasPorSuceso[s]; }
        private static int TotalV247() { int n = 0; foreach (int v in VocesDeEventoSistema.VecesPorSuceso) n += v; return n; }
        private static int TotalD247() { int n = 0; foreach (int v in VocesDeEventoSistema.VecesDichasPorSuceso) n += v; return n; }
        private static string Cuadro247()
        {
            var sb = new System.Text.StringBuilder();
            for (int s = 0; s < Bases247.Length; s++) sb.Append(Bases247[s]).Append(' ').Append(V247(s)).Append('/').Append(D247(s)).Append(" · ");
            return sb.ToString() + "lluvias saltadas " + VocesDeEventoSistema.LluviasSaltadas + " · sin libro " + VocesDeEventoSistema.VecesSinLibro
                + " · sin texto " + VocesDeEventoSistema.VecesSinTexto + " · última clave " + VocesDeEventoSistema.UltimaClave;
        }
        private static void Lluvia247(bool encendida)
        {
            Main.raining = encendida;
            Main.rainTime = encendida ? 36000 : 0;
            Main.maxRaining = encendida ? 1f : 0f;
        }

        private static void PasoEventos247()
        {
            if (_v247Cerrado) return;
            _v247Tick++;
            try { BancoEventos247(); }
            catch (Exception ex)
            {
                C247("el banco de los eventos corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                _v247Etapa = 99;
            }
            if (_v247Etapa == 99 || _v247Tick > 60 * 60 * 3) Cerrar247();
        }

        private static void BancoEventos247()
        {
            if (_v247Presa >= 0)
            {
                Player vivo = Main.player[_v247Presa];
                if (vivo.active) { vivo.dead = false; vivo.statLife = vivo.statLifeMax2; }
            }
            switch (_v247Etapa)
            {
                case 0:
                {
                    ModSystem eventos, grito;
                    bool hay = ModContent.TryFind<ModSystem>("AethonMod", "VocesDeEventoSistema", out eventos);
                    bool hayGrito = ModContent.TryFind<ModSystem>("AethonMod", "GritoDeFase", out grito);
                    C247("el mod trae el sistema de voces de evento y el del grito de fase", hay && hayGrito, "voces " + hay + " · grito " + hayGrito);
                    if (!hay) { _v247Etapa = 99; return; }
                    for (int i = 0; i < Main.maxPlayers; i++) if (Main.player[i].active) { _v247Presa = i; break; }
                    Player p0 = Main.player[_v247Presa];
                    p0.statLifeMax2 = Math.Max(p0.statLifeMax2, 20000);
                    p0.statLife = p0.statLifeMax2;
                    p0.inventory[0] = Libro245(1);
                    _v247Fallos0 = RegistroSistema.TotalFallos;
                    C247("arranca limpio: ningún evento contado y el libro del muñeco en la barra rápida",
                        TotalV247() == 0 && TotalD247() == 0 && EcoSistema.TieneLibroVisible(p0), Cuadro247());
                    Etapa247(1);
                    break;
                }
                case 1:   // LA LUNA DE SANGRE QUE EMPIEZA
                {
                    if (T247() < 15) break;   // el sistema aprende el estado del mundo en su primer tick
                    // De día el juego apaga la luna de sangre en cada tic (Main.UpdateTime): primero se hace de noche.
                    if (T247() == 15) { Main.dayTime = false; Main.time = 0.0; Main.bloodMoon = true; }
                    if (!Esperar247(() => V247(0) >= 1 && D247(0) >= 1, 120, "la luna de sangre se dice al empezar")) break;
                    C247("la luna de sangre que empieza: UNA frase, al muñeco con el libro",
                        V247(0) == 1 && D247(0) == 1 && VocesDeEventoSistema.UltimaClave.StartsWith("Mods.AethonMod.Eco.Evento.LunaDeSangre"), Cuadro247());
                    Etapa247(2);
                    break;
                }
                case 2:   // MIENTRAS DURA, CALLA; LUEGO EL ECLIPSE (un evento de día)
                {
                    if (T247() < 100) break;
                    C247("mientras la luna de sangre sigue arriba, el grimorio no repite", V247(0) == 1 && D247(0) == 1 && Main.bloodMoon, Cuadro247());
                    Main.dayTime = true; Main.time = 0.0;     // de noche el juego apaga el eclipse en cada tic
                    Main.eclipse = true;
                    Etapa247(3);
                    break;
                }
                case 3:
                {
                    if (!Esperar247(() => V247(1) >= 1 && D247(1) >= 1, 120, "el eclipse que empieza de día")) break;
                    C247("el eclipse que empieza de día", V247(1) == 1 && D247(1) == 1, Cuadro247());
                    Main.dayTime = false; Main.time = 0.0;    // las lunas solo existen de noche
                    Main.snowMoon = true;
                    Main.slimeRain = true;
                    Main.slimeRainTime = 36000.0;
                    Etapa247(4);
                    break;
                }
                case 4:   // DOS EVENTOS A LA VEZ: LA LUNA GÉLIDA Y LA LLUVIA DE SLIME
                {
                    if (!Esperar247(() => V247(3) >= 1 && V247(4) >= 1, 120, "la luna gélida y la lluvia de slime se detectan")) break;
                    C247("la luna gélida y la lluvia de slime que empiezan a la vez: se detectan las dos", V247(3) == 1 && V247(4) == 1, Cuadro247());
                    if (!Esperar247(() => D247(3) + D247(4) >= 1, 120, "la primera de las dos frases")) break;
                    C247("dos eventos a la vez se dicen espaciados (de momento solo uno)", D247(3) + D247(4) == 1, "gélida " + D247(3) + " · slime " + D247(4));
                    Etapa247(5);
                    break;
                }
                case 5:
                {
                    if (!Esperar247(() => D247(3) >= 1 && D247(4) >= 1, 150, "la segunda frase llega espaciada")) break;
                    C247("la segunda frase llega un momento después, sin encimarse", D247(3) == 1 && D247(4) == 1, "gélida " + D247(3) + " · slime " + D247(4) + " · t+" + T247());
                    Main.snowMoon = false;
                    Main.slimeRain = false;
                    Lluvia247(true);
                    Etapa247(6);
                    break;
                }
                case 6:   // LA PRIMERA LLUVIA HABLA
                {
                    if (!Esperar247(() => V247(5) >= 1 && D247(5) >= 1, 150, "la primera lluvia llama al grimorio")) break;
                    C247("la primera lluvia llama al grimorio", V247(5) == 1 && D247(5) == 1 && VocesDeEventoSistema.LluviasSaltadas == 0, Cuadro247());
                    Lluvia247(false);
                    Etapa247(7);
                    break;
                }
                case 7: if (T247() < 10) break; Lluvia247(true); Etapa247(8); break;
                case 8:
                {
                    if (T247() < 10) break;
                    C247("la segunda lluvia no llama (solo una de cada tres)", V247(5) == 1 && VocesDeEventoSistema.LluviasSaltadas == 1, Cuadro247());
                    Lluvia247(false);
                    Etapa247(9);
                    break;
                }
                case 9: if (T247() < 10) break; Lluvia247(true); Etapa247(10); break;
                case 10:
                {
                    if (T247() < 10) break;
                    C247("la tercera lluvia tampoco", V247(5) == 1 && VocesDeEventoSistema.LluviasSaltadas == 2, Cuadro247());
                    Lluvia247(false);
                    Etapa247(11);
                    break;
                }
                case 11: if (T247() < 10) break; Lluvia247(true); Etapa247(12); break;
                case 12:
                {
                    if (!Esperar247(() => V247(5) >= 2 && D247(5) >= 2, 150, "la cuarta lluvia vuelve a llamar")) break;
                    C247("la cuarta lluvia vuelve a llamar al grimorio", V247(5) == 2 && D247(5) == 2 && VocesDeEventoSistema.LluviasSaltadas == 2, Cuadro247());
                    Lluvia247(false);
                    Main.dayTime = false; Main.time = 0.0;    // las lunas solo existen de noche
                    Main.pumpkinMoon = true;                 // junto a la invasión: dos eventos distintos a la vez
                    Main.invasionType = 1;
                    Main.invasionSize = 1000000;
                    Etapa247(13);
                    break;
                }
                case 13:   // LAS CUATRO INVASIONES (la primera, con la luna de calabaza)
                {
                    if (!Esperar247(() => V247(6) >= 1 && D247(6) >= 1 && V247(2) >= 1 && D247(2) >= 1, 200, "la invasión de los gobelinos y la luna de calabaza")) break;
                    C247("la invasión de los gobelinos y la luna de calabaza, a la vez, se dicen las dos", V247(6) == 1 && D247(6) == 1 && V247(2) == 1 && D247(2) == 1, Cuadro247());
                    Main.invasionType = 2;
                    Etapa247(14);
                    break;
                }
                case 14:
                {
                    if (!Esperar247(() => V247(7) >= 1 && D247(7) >= 1, 150, "la legión de escarcha")) break;
                    C247("la legión de escarcha", V247(7) == 1 && D247(7) == 1, Cuadro247());
                    Main.invasionType = 3;
                    Etapa247(15);
                    break;
                }
                case 15:
                {
                    if (!Esperar247(() => V247(8) >= 1 && D247(8) >= 1, 150, "los piratas")) break;
                    C247("los piratas", V247(8) == 1 && D247(8) == 1, Cuadro247());
                    Main.invasionType = 4;
                    Etapa247(16);
                    break;
                }
                case 16:
                {
                    if (!Esperar247(() => V247(9) >= 1 && D247(9) >= 1, 150, "los marcianos")) break;
                    C247("los marcianos", V247(9) == 1 && D247(9) == 1, Cuadro247());
                    Main.invasionType = 0;
                    NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(), (int)Main.player[_v247Presa].Center.X, (int)Main.player[_v247Presa].Center.Y - 320, NPCID.LunarTowerSolar);
                    NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(), (int)Main.player[_v247Presa].Center.X, (int)Main.player[_v247Presa].Center.Y - 320, NPCID.LunarTowerSolar);
                    NPC.TowerActiveSolar = true;
                    NPC.LunarApocalypseIsUp = true;
                    Etapa247(17);
                    break;
                }
                case 17:   // LOS PILARES
                {
                    if (!Esperar247(() => V247(10) >= 1 && D247(10) >= 1, 150, "los pilares del Apocalipsis Lunar")) break;
                    C247("los cuatro pilares del Apocalipsis Lunar", V247(10) == 1 && D247(10) == 1, Cuadro247());
                    for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == NPCID.LunarTowerSolar) Main.npc[i].active = false;
                    for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == NPCID.LunarTowerSolar) Main.npc[i].active = false;
                    NPC.TowerActiveSolar = false;
                    NPC.LunarApocalypseIsUp = false;
                    Etapa247(18);
                    break;
                }
                case 18:   // EL RECUENTO
                {
                    C247("doce eventos, doce frases: ni una más", TotalV247() == 12 && TotalD247() == 12
                        && VocesDeEventoSistema.VecesSinTexto == 0 && VocesDeEventoSistema.VecesSinLibro == 0, Cuadro247());
                    Main.player[_v247Presa].inventory[0].TurnToAir();
                    Main.pumpkinMoon = false;
                    Main.bloodMoon = true;
                    Etapa247(19);
                    break;
                }
                case 19:   // SIN EL LIBRO A LA VISTA NO SE HABLA
                {
                    if (!Esperar247(() => V247(0) >= 2 && VocesDeEventoSistema.VecesSinLibro >= 1, 200, "el evento sin libro se nota y no se habla")) break;
                    C247("sin el grimorio a la vista en la barra, el evento se nota pero no se habla",
                        V247(0) == 2 && D247(0) == 1 && VocesDeEventoSistema.VecesSinLibro == 1, Cuadro247());
                    Main.bloodMoon = false;
                    Etapa247(20);
                    break;
                }
                case 20:   // LOS TEXTOS Y LOS FALLOS
                {
                    int sinTexto = 0;
                    string falta = "";
                    for (int s = 0; s < Bases247.Length; s++)
                        for (int n = 1; n <= Variantes247[s]; n++)
                        {
                            string clave = "Mods.AethonMod.Eco.Evento." + Bases247[s] + n;
                            if (Language.GetTextValue(clave) == clave) { sinTexto++; falta += clave + " "; }
                        }
                    C247("las 28 frases de evento tienen texto en el idioma del servidor", sinTexto == 0, "sin texto " + sinTexto + (falta.Length > 0 ? " · " + falta : ""));
                    C247("ningún fallo del mod durante el banco", RegistroSistema.TotalFallos == _v247Fallos0, "fallos " + _v247Fallos0 + " → " + RegistroSistema.TotalFallos);
                    _v247Etapa = 99;
                    break;
                }
            }
        }

        // ═══ EL BANCO DEL GRITO ═══
        private static int G247(int fase) { return GritoDeFase.Veces[fase]; }

        private static void PasoGrito247()
        {
            if (_v247Cerrado) return;
            _v247Tick++;
            try { BancoGrito247(); }
            catch (Exception ex)
            {
                C247("el banco del grito corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                _v247Etapa = 99;
            }
            if (_v247Etapa == 99 || _v247Tick > 60 * 60 * 3) Cerrar247();
        }

        private static void BancoGrito247()
        {
            NPC dios = Dios247();
            if (_v247Presa >= 0)
            {
                Player presa = Main.player[_v247Presa];
                if (presa.active) { presa.dead = false; presa.statLife = presa.statLifeMax2; }
            }
            switch (_v247Etapa)
            {
                case 0:
                {
                    for (int i = 0; i < Main.maxPlayers; i++) if (Main.player[i].active) { _v247Presa = i; break; }
                    Player p0 = Main.player[_v247Presa];
                    p0.statLifeMax2 = Math.Max(p0.statLifeMax2, 20000);
                    p0.statLife = p0.statLifeMax2;
                    C247("antes de nacer, el dios no ha gritado", G247(1) == 0 && G247(2) == 0 && G247(3) == 0,
                        "fase 1 " + G247(1) + " · 2 " + G247(2) + " · 3 " + G247(3));
                    _v247Dios = NPC.NewNPC(p0.GetSource_FromThis(), (int)p0.Center.X, (int)p0.Center.Y - 300,
                        ModContent.NPCType<global::AethonMod.Content.NPCs.AethonSellado>(), 0, 0f, 0f, 0f, 0);
                    Main.npc[_v247Dios].target = _v247Presa;
                    _v247Fallos0 = RegistroSistema.TotalFallos;
                    Etapa247(1);
                    break;
                }
                case 1:   // EL PRIMER GRITO: AL NACER
                {
                    if (dios == null || !dios.active) { Fallar247("el dios nace y sigue en pelea", "sin dios"); break; }
                    if (dios.ai[0] == 1f || dios.ai[1] >= 300f)
                    {
                        C247("al nacer, con la mirada abierta, el dios grita UNA vez (fase 1)", G247(1) == 1 && GritoDeFase.UltimaFase == 1,
                            "gritos " + G247(1) + " · cine " + dios.ai[1] + " t · estado " + dios.ai[0]);
                        Etapa247(2);
                    }
                    else if (Vencio247(900)) Fallar247("el nacimiento del dios termina", "cine " + dios.ai[1] + " t · estado " + dios.ai[0]);
                    break;
                }
                case 2:   // LA FASE 2
                {
                    if (dios == null || !dios.active) { Fallar247("el dios sigue en pelea", "sin dios"); break; }
                    if (T247() == 20) dios.life = (int)(dios.lifeMax * 0.60f);
                    if (Entero246(dios.ModNPC, "_mFaseVida") >= 2)
                    {
                        C247("al entrar en la fase 2 el dios grita UNA vez", G247(2) == 1 && G247(1) == 1 && GritoDeFase.UltimaFase == 2,
                            "gritos 1 " + G247(1) + " · 2 " + G247(2) + " · t+" + T247());
                        Etapa247(3);
                    }
                    else if (Vencio247(400)) Fallar247("el 60 % de vida abre la fase 2", Estado246(dios));
                    break;
                }
                case 3:   // NO SE REPITE
                {
                    if (T247() < 30) break;
                    MethodInfo gritar = typeof(global::AethonMod.Content.NPCs.AethonSellado).GetMethod("DetonarElGrito", B246);
                    gritar.Invoke(dios.ModNPC, new object[] { 2 });
                    gritar.Invoke(dios.ModNPC, new object[] { 1 });
                    C247("pedir el grito de una fase ya gritada no hace nada", G247(1) == 1 && G247(2) == 1,
                        "gritos 1 " + G247(1) + " · 2 " + G247(2));
                    Etapa247(4);
                    break;
                }
                case 4:   // LA FASE 3
                {
                    if (dios == null || !dios.active) { Fallar247("el dios sigue en pelea", "sin dios"); break; }
                    if (T247() == 10) dios.life = (int)(dios.lifeMax * 0.30f);
                    if (Entero246(dios.ModNPC, "_mFaseVida") >= 3)
                    {
                        C247("al entrar en la fase 3 el dios grita UNA vez", G247(3) == 1 && G247(2) == 1 && G247(1) == 1 && GritoDeFase.UltimaFase == 3,
                            "gritos 1 " + G247(1) + " · 2 " + G247(2) + " · 3 " + G247(3) + " · t+" + T247());
                        Etapa247(5);
                    }
                    else if (Vencio247(400)) Fallar247("el 30 % de vida abre la fase 3", Estado246(dios));
                    break;
                }
                case 5:   // LA GEOMETRÍA: TODO EL MAPA, EN LOS TRES TAMAÑOS DE MUNDO
                {
                    double ancho = (double)Main.maxTilesX * 16.0, alto = (double)Main.maxTilesY * 16.0;
                    double diagonal = Math.Sqrt(ancho * ancho + alto * alto);
                    C247("la onda alcanza las cuatro esquinas de este mundo", GritoDeFase.RadioMaximo() >= diagonal,
                        "radio máximo " + GritoDeFase.RadioMaximo().ToString("F0") + " px · diagonal " + diagonal.ToString("F0") + " px");
                    double grande = Math.Sqrt((8400.0 * 16.0) * (8400.0 * 16.0) + (2400.0 * 16.0) * (2400.0 * 16.0));
                    int ticksGrande = (int)Math.Ceiling(grande / GritoDeFase.VELOCIDAD);
                    C247("en el mapa grande (8400 × 2400) la onda lo cubre entero en menos de 12 segundos",
                        GritoDeFase.RadioDe(ticksGrande) >= grande && ticksGrande <= 720,
                        "diagonal " + grande.ToString("F0") + " px · " + ticksGrande + " t · " + (GritoDeFase.VELOCIDAD * 60f).ToString("F0") + " px por segundo");
                    C247("cada fase lanza más frentes que la anterior",
                        GritoDeFase.FrentesDe(1) == 2 && GritoDeFase.FrentesDe(2) == 3 && GritoDeFase.FrentesDe(3) == 4,
                        "fase 1 " + GritoDeFase.FrentesDe(1) + " · 2 " + GritoDeFase.FrentesDe(2) + " · 3 " + GritoDeFase.FrentesDe(3));
                    Etapa247(6);
                    break;
                }
                case 6:   // UN SOLO GRITO POR FASE AUNQUE LA PELEA SIGA
                {
                    if (T247() < 300) break;
                    C247("tras 300 t más de pelea, cada fase sigue teniendo un solo grito", G247(1) == 1 && G247(2) == 1 && G247(3) == 1,
                        "gritos 1 " + G247(1) + " · 2 " + G247(2) + " · 3 " + G247(3));
                    C247("ningún fallo del mod durante el banco", RegistroSistema.TotalFallos == _v247Fallos0, "fallos " + _v247Fallos0 + " → " + RegistroSistema.TotalFallos);
                    if (dios != null && dios.active) { dios.life = 0; dios.checkDead(); }
                    _v247Etapa = 99;
                    break;
                }
            }
        }
    }
}
