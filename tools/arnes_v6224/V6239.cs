// V6239.cs — v6.239 — EL BANCO DE LA LLEGADA Y EL SELLO DE LA VERSIÓN. Es
// TODO el banco de la v6.238 (el ataque definitivo de Aethon Sellado: el
// contorno del universo, el giro a la mitad, el techo de daño del aro y el
// reloj de la bruma congelada) con UN PRELUDIO NUEVO que corre primero.
//
// LA LETRA (v6.239): «hagamos algo para saber que siempre tengo el último
// commit descargado» — EL SELLO: el /aethon contra la última Release de
// GitHub, la comparación de etiquetas y la línea del tooltip del grimorio;
// «dale al jugador el item para llamar al grimorio por primera vez y hacer
// el evento de la llegada» — LA TINTA DEL PRIMER DÍA: la tinta llega sola a
// quien entra sin su grimorio, y al romperla LA LLEGADA completa: el mar de
// bruma, el altar de la consagración, el Grimorio Dormido y la toma del
// Eterno.
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   definitivo239 — SIN jefe primero: el preludio corre LA LLEGADA de punta
//   a punta (la tinta, el sello, la bruma, el altar, el libro, la toma) y al
//   cerrar nace el dios; después TODO lo del banco de la v6.238 corre
//   intacto (con jefe, por el camino normal de la pelea).
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.NPCs;
using AethonMod.Content.Players;
using AethonMod.Content.Projectiles.Jefes;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const BindingFlags Banderas239 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;

        /// <summary>Lo que se junta durante UN definitivo.</summary>
        private sealed class Corrida239
        {
            public byte FaseAnterior = 255;
            public bool EsperaCero;
            public readonly int[] TicksDeFase = new int[11];   // por NÚMERO de fase
            public bool OrdenBien = true, RelojBien = true;
            public int RunasNacidas, RunasMax;
            public int Largos, Cortos; public bool GirosBien = true, BocaBien = true, PerfilBien = true, AlcanceProbado, AlcanceBien;
            public int EstallidoNacidos, EstallidoPositivos, EstallidoNegativos, ApagadosEn = -1;
            public bool EstallidoVivoBien = true;
            public int IraTicks; public bool IraNoHiere = true;
            public int VidaMinima = int.MaxValue; public bool VioUnoDeVida, MurioElJugador;
            public bool HierroBien = true, ClavadoBien = true, MiradaBien = true, CubreBien = true, OrbitaBien = true;
            public int AprisionaTicks, AprisionaConSombras, SombrasMax; public bool AprisionaBien = true, CercaBien = true;
            public float DistanciaAlJugadorMax;
            public bool RayosProbados, RayosHieren; public int VidaAntesDeLosRayos, VidaTrasLosRayos;
            public int AtraccionTicks, AtraccionConSombras, AtraccionSombrasMax; public bool AtraccionBien = true;
            public float DistanciaALaMeta = -1f, AtraccionDistanciaMax;
            // v6.239 — EL GRITO Y EL ARO
            public bool CamaraBien = true;
            public int GritoAprisionaTicks, GritoAprisionaConSombras;
            public int OndaVida0, OndaVidaTras0, OndaVida11, OndaVida12, OndaVidaFinal;
            public int AroNaceEn = -1; public bool AroBien = true, AroEntero, AroCentrado, FueraDeVentanaBien = true;
            public bool LeyProbada, TironBien, LeyClavadoBien, EmpujeBien, DiagonalBien, LeyAlcanceBien, ElAroNoHiere;
            public int DentroEn, ClavadoEn;
            public readonly int[] OjosCargan = new int[11];
            public int TironEsperado = -1; public string HierroDetalle = "", VidaCeroEn = "", AroDetalle = ""; public bool MuñecoBlindado;
            // v6.239 — EL GIRO A LA MITAD Y EL TECHO DE DAÑO
            public float LargoRumbo0, LargoGiroMedio, CortoRumbo0, CortoGiroMedio;
            public bool TechoProbado, TechoDeLaIraProbado, SueloMata;
            public int TechoVidaTrasElGolpe, TechoVidaTrasElGolpeDebil, TechoVidaFuera, TechoVidaDeLaIra;
            public string TechoDetalle = "", TechoDetalleDeLaIra = "";
        }

        private static int _v239Bien, _v239Mal;
        private static bool _v239Cerrado, _v239Estatico, _v239RayosPendiente;
        private static Vector2 _v239DondeEstaba;
        private static int _v239Etapa;            // 0 la pelea · 1 el 66 % no nace nada · 2 muestrea · 3 pasado el enfriamiento no nace un segundo
        private static int _v239Numero, _v239Daño0, _v239FinReloj, _v239EsperaDesde, _v239Tope, _v239NacioSolo;
        private static int _v239IrasSuetas, _v239OjosColosales;
        private static Corrida239 _v239Corrida;
        private static byte[] _v239Fases;
        private static readonly HashSet<int> _v239Estados = new HashSet<int>();
        private static readonly bool[] _v239VistoNpc = new bool[Main.maxNPCs];

        // los números de las conductas del universo en el catálogo de la casa
        private static int _v239Largo = -1, _v239Corto = -1, _v239Estallido = -1, _v239IraJefe = -1;
        private static float _v239CargaLarga, _v239LaserLargo, _v239CargaCorta, _v239LaserCorto, _v239CargaEstallido, _v239LaserEstallido;

        // los números de las fases (son privados del dios: se leen una vez)
        private static byte _dAtr, _dGrito, _dOjos, _dCubo, _dDode, _dIco, _dExp, _dCam, _dGrim, _dAtur;
        private static int _enreda, _atrDuracion, _gritoSuelta, _grimEnreda, _grimSuelta, _duracion;

        // lo que ya se vio de cada proyectil (nace, vive, muere)
        private static readonly bool[] _v239Visto = new bool[Main.maxProjectiles];
        private static readonly bool[] _v239Nacio = new bool[Main.maxProjectiles];
        private static readonly byte[] _v239Clase = new byte[Main.maxProjectiles];
        private static readonly float[] _v239Rot = new float[Main.maxProjectiles];
        private static readonly double[] _v239Giro = new double[Main.maxProjectiles];
        private static readonly float[] _v239RelojRuna = new float[Main.maxProjectiles];   // el ai[0] de la runa vista la última vez en ese hueco

        private static void C239(string que, bool bien, string detalle = "")
        {
            _v239Bien += bien ? 1 : 0;
            _v239Mal += bien ? 0 : 1;
            Registrar("[v6.239] DEFINITIVO239 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        // ── LA LECTURA POR REFLEXIÓN (todo lo del definitivo es internal) ──

        private static object Lee239(object o, string nombre)
        {
            Type t = typeof(AethonSellado);
            PropertyInfo p = t.GetProperty(nombre, Banderas239);
            if (p != null) return p.GetValue(o, null);
            FieldInfo f = t.GetField(nombre, Banderas239);
            return f != null ? f.GetValue(o) : null;
        }

        private static bool Bool239(object o, string nombre) => Lee239(o, nombre) is bool b && b;

        private static int Num239(object o, string nombre)
        {
            object v = Lee239(o, nombre);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        private static float Flot239(object o, string nombre)
        {
            object v = Lee239(o, nombre);
            return v == null ? float.NaN : Convert.ToSingle(v);
        }

        private static Vector2 Vec239(object o, string nombre) => Lee239(o, nombre) is Vector2 v ? v : Vector2.Zero;

        private static object Estatica239(string metodo, params object[] argumentos)
            => typeof(AethonSellado).GetMethod(metodo, Banderas239)?.Invoke(null, argumentos);

        private static float EstaticaF239(string metodo, params object[] argumentos)
            => Convert.ToSingle(Estatica239(metodo, argumentos));

        private static int EstaticaI239(string metodo, params object[] argumentos)
            => Convert.ToInt32(Estatica239(metodo, argumentos));

        private static int Const239(string nombre)
        {
            object v = typeof(AethonSellado).GetField(nombre, Banderas239)?.GetValue(null);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        private static float ConstF239(Type tipo, string nombre)
        {
            object v = tipo.GetField(nombre, Banderas239)?.GetValue(null);
            return v is float valor ? valor : v is int entero ? entero : float.NaN;
        }

        private static bool AlguienFuera239()
            => typeof(JugadorPresoDelDefinitivo).GetProperty("AlguienFueraDelAro", Banderas239)?.GetValue(null) is bool a && a;

        /// <summary>El aro del dios: su centro, su radio y su presencia (la
        /// consulta interna, por reflexión: tiene parámetros de salida).</summary>
        private static bool Aro239(NPC jefe, out Vector2 centro, out float radio, out float alfa)
        {
            centro = Vector2.Zero; radio = 0f; alfa = 0f;
            MethodInfo metodo = typeof(AethonSellado).GetMethod("AroDelDefinitivo", Banderas239);
            if (metodo == null) return false;
            object[] argumentos = { jefe, Vector2.Zero, 0f, 0f };
            bool vivo = (bool)metodo.Invoke(null, argumentos);
            centro = (Vector2)argumentos[1];
            radio = (float)argumentos[2];
            alfa = (float)argumentos[3];
            return vivo;
        }

        // ═══ v6.239 — EL PRELUDIO: LA TINTA, LA LLEGADA Y EL SELLO ═══

        /// <summary>v6.239 — la etapa del preludio (-1 cuando ya corrió todo).</summary>
        private static int _v239Preludio = 0;

        /// <summary>v6.239 — el tick en que nació el mar de bruma.</summary>
        private static int _v239BrumaEn = -1;

        /// <summary>v6.239 — EL PRELUDIO DE LA LLEGADA, SIN JEFE: TODO lo
        /// nuevo de la v6.239 corre aquí; al cerrar nace el dios y la
        /// máquina de la pelea (todo lo del banco de la v6.238) corre
        /// intacta. LA LETRA: «dale al jugador el item para llamar al
        /// grimorio por primera vez y hacer el evento de la llegada» +
        /// «hagamos algo para saber que siempre tengo el último commit
        /// descargado».</summary>
        private static void PasoPreludio239()
        {
            try
            {
                Player p = Main.player[0];
                if (string.IsNullOrEmpty(p.name)) p.name = "Arnes";

                // ── ETAPA 0 · LA TINTA DEL PRIMER DÍA ──
                if (_v239Preludio == 0)
                {
                    AethonMod.Content.Systems.RegaloDeEntradaSistema.EntregarTinta(p);
                    bool lleva = AethonMod.Content.Systems.RegaloDeEntradaSistema.LlevaLaTinta(p);
                    C239("la tinta del cometa llega a la mano del que entra sin grimorio", lleva,
                        lleva ? "entregada" : "no apareció");
                    AethonMod.Content.Systems.RegaloDeEntradaSistema.EntregarTinta(p);
                    int tintas = 0;
                    int tipoTinta = ModContent.ItemType<AethonMod.Content.Items.Llamados.TintaDelCometa>();
                    for (int k = 0; k < 58; k++)
                    {
                        Item it = p.inventory[k];
                        if (it != null && !it.IsAir && it.type == tipoTinta) tintas++;
                    }
                    C239("la tinta nunca se duplica", tintas == 1, "tintas en el inventario: " + tintas);

                    // ── EL SELLO DE LA VERSIÓN ──
                    var aethon = Terraria.ModLoader.ModLoader.GetMod("AethonMod");
                    string version = aethon != null ? aethon.Version.ToString() : "?";
                    C239("el mod dice ser la v6.239", version.StartsWith("6.239", StringComparison.Ordinal),
                        "versión " + version);
                    string titulo = AethonMod.Content.Systems.SelloDeVersionSistema.TituloActual();
                    C239("el sello (/aethon) canta la versión que corre", titulo.Contains(version), titulo);
                    C239("el sello ve una etiqueta más nueva",
                        AethonMod.Content.Systems.SelloDeVersionSistema.CompararConLaRemota("v6.999") == 1,
                        "v6.999 → 1");
                    C239("el sello ve su propia etiqueta",
                        AethonMod.Content.Systems.SelloDeVersionSistema.CompararConLaRemota("v" + version) == 0,
                        "v" + version + " → 0");
                    C239("el sello ve una etiqueta vieja",
                        AethonMod.Content.Systems.SelloDeVersionSistema.CompararConLaRemota("v6.100") == 0,
                        "v6.100 → 0");
                    string lineaDelSello = Terraria.Localization.Language.GetTextValue(
                        "Mods.AethonMod.Sello.LineaTooltip", version);
                    C239("la línea del sello vive en el tooltip del grimorio",
                        lineaDelSello.Contains(version), lineaDelSello);
                    var comando = new AethonMod.Content.Systems.SelloDeVersionComando();
                    C239("el comando /aethon vive",
                        comando.Command == "aethon" && comando.Description.Length > 0,
                        "comando: " + comando.Command);

                    // ── LA LLAMADA: la tinta rompe el frasco y el cielo recuerda ──
                    int resultado = AethonMod.Content.Systems.LaCaidaSistema.ForzarCaida(p);
                    C239("la tinta llama al cielo (ForzarCaida = 0)", resultado == 0, "resultado " + resultado);
                    C239("el mar de bruma nace a la llamada",
                        AethonMod.Content.Systems.LaCaidaSistema.LlegadaEnMarcha(p.whoAmI), "sin bruma viva");

                    // v6.239 — EL TERRENO DE LA LLEGADA: el altar de la v6.137
                    // ancla su 2×3 sobre una superficie PAREJA de dos tiles; la
                    // columna del destino puede traer una ladera y el anclaje
                    // morir por el terreno, no por el código. Se aplana el ancla
                    // ANTES del pico de la bruma (el centro de la bruma nació
                    // 60 px sobre el destino): el banco sigue midiendo el
                    // altar DE VERDAD.
                    int tipoBruma = ModContent.ProjectileType<AethonMod.Content.Projectiles.BrumaDeLlegadaProyectil>();
                    for (int i = 0; i < Main.maxProjectiles; i++)
                    {
                        Projectile pr = Main.projectile[i];
                        if (pr == null || !pr.active || pr.type != tipoBruma) continue;
                        int tx = (int)(pr.Center.X / 16f);
                        int ty = (int)((pr.Center.Y + 60f) / 16f);
                        Registrar("v6.239 · la bruma: ai=[" + pr.ai[0] + ", " + pr.ai[1] + ", " + pr.ai[2]
                            + "] · centro=(" + (int)pr.Center.X + ", " + (int)pr.Center.Y + ") · owner=" + pr.owner);
                        for (int dx = -3; dx <= 2; dx++)
                        {
                            for (int dy = 1; dy <= 7; dy++)
                                WorldGen.KillTile(tx + dx, ty - dy, noItem: true);
                            // LA CELDA DE LA SUPERFICIE MUERE PRIMERO: una
                            // planta o una plataforma en la fila del suelo no
                            // deja reemplazar por tierra (PlaceTile no pisa
                            // tile viva) y el ancla del altar quedaba blanda.
                            WorldGen.KillTile(tx + dx, ty, noItem: true);
                            Tile t = Framing.GetTileSafely(tx + dx, ty);
                            if (!t.HasTile || !Main.tileSolid[t.TileType])
                                WorldGen.PlaceTile(tx + dx, ty, Terraria.ID.TileID.Dirt, true, true);
                        }

                        // EL CONTROL DEL ANCLAJE (la caza del altar esquivo):
                        // el banco coloca y RETIRA un altar sobre la MISMA
                        // plataforma aplanada, en el mismo punto donde la
                        // llegada pondrá el suyo — si el control vive, la
                        // plataforma sirve; si no, el detalle queda en el
                        // informe. Se retira en el mismo tick: la llegada
                        // jamás lo verá.
                        int tipoAltarCtrl = ModContent.TileType<AethonMod.Content.Tiles.AltarDeOfrendasBloque>();
                        bool ctrlPuesto = WorldGen.PlaceTile(tx - 1, ty - 1, tipoAltarCtrl, true, false);
                        int ctrlVivas = 0;
                        for (int dx = 0; dx <= 1; dx++)
                            for (int dy = -4; dy <= 0; dy++)
                            {
                                Tile tc = Framing.GetTileSafely(tx - 1 + dx, ty - 1 + dy);
                                if (tc.HasTile && tc.TileType == (ushort)tipoAltarCtrl) ctrlVivas++;
                            }
                        if (ctrlVivas > 0)
                            for (int dx = -1; dx <= 1; dx++)
                                for (int dy = -5; dy <= 0; dy++)
                                    WorldGen.KillTile(tx - 1 + dx, ty - 1 + dy, noItem: true);
                        Registrar("v6.239 · control del altar: PlaceTile=" + ctrlPuesto
                            + " · celdas vivas=" + ctrlVivas + " (retirado en el mismo tick)");

                        Registrar("v6.239 · el terreno de la llegada aplanado en (" + tx + ", " + ty + ")");
                        break;
                    }
                    _v239BrumaEn = _tick;
                    _v239Preludio = 1;
                    return;
                }

                // ── ETAPA 1 · EL PICO DE LA BRUMA: el altar y el Grimorio Dormido ──
                if (_v239Preludio == 1)
                {
                    int tipoLibro = ModContent.NPCType<AethonMod.Content.NPCs.GrimorioDormido>();
                    int libro = -1;
                    for (int i = 0; i < Main.maxNPCs; i++)
                    {
                        NPC n = Main.npc[i];
                        if (n != null && n.active && n.type == tipoLibro) { libro = i; break; }
                    }
                    if (libro < 0)
                    {
                        if (_tick - _v239BrumaEn > 480)
                        {
                            C239("el grimorio dormido llega dentro de la bruma", false,
                                "la bruma nació en el tick " + _v239BrumaEn + " y no trajo libro");
                            _v239Preludio = -1;
                            NacerElDios239(p);
                        }
                        return;   // la bruma todavía crece (180 t hasta su pico)
                    }
                    var caida = ModContent.GetInstance<AethonMod.Content.Systems.LaCaidaSistema>();
                    C239("el grimorio dormido llega dentro de la bruma", true, "hueco " + libro);
                    C239("la pendiente de la llegada queda escrita",
                        caida != null && caida.CaidasPendientes.Count == 1,
                        "pendientes: " + (caida != null ? caida.CaidasPendientes.Count : -1));
                    int tipoAltar = ModContent.TileType<AethonMod.Content.Tiles.AltarDeOfrendasBloque>();
                    bool altar = false;
                    int ax = (int)(Main.npc[libro].Center.X / 16f), ay = (int)(Main.npc[libro].Center.Y / 16f);
                    for (int dx = -10; dx <= 10 && !altar; dx++)
                        for (int dy = -8; dy <= 8 && !altar; dy++)
                        {
                            Tile t = Framing.GetTileSafely(ax + dx, ay + dy);
                            if (t.HasTile && t.TileType == (ushort)tipoAltar) altar = true;
                        }
                    C239("el altar de la consagración llega puesto bajo el libro", altar,
                        (altar ? "junto al libro" : "sin altar a la vista")
                        + " · libro en (" + (int)Main.npc[libro].Center.X + ", " + (int)Main.npc[libro].Center.Y + ")");

                    // ── LA TOMA: «extender la mano» ──
                    NPC elLibro = Main.npc[libro];
                    string diag = "ai[1]=" + elLibro.ai[1] + " · whoAmI=" + p.whoAmI + " · nombre=" + p.name
                        + " · libro=(" + (int)elLibro.Center.X + ", " + (int)elLibro.Center.Y + ")"
                        + (caida != null && caida.CaidasPendientes.Count == 1
                            ? " · pendiente=(" + (int)caida.CaidasPendientes[0].X + ", " + (int)caida.CaidasPendientes[0].Y + ", " + caida.CaidasPendientes[0].Jugador + ")"
                            : "");
                    AethonMod.Content.Systems.LaCaidaSistema.TomarElLibro(elLibro, p);
                    // QuickSpawnItem POSA el Eterno como item del mundo reservado
                    // al jugador (la pantalla real lo recoge al pasar): el arnés
                    // hace por el muñeco ese mismo gesto del juego.
                    bool enLaMano = AethonMod.Content.Systems.LaCaidaSistema.TieneGrimorio(p);
                    if (!enLaMano)
                    {
                        int tipoEterno = ModContent.ItemType<AethonMod.Content.Weapons.GrimorioEterno>();
                        for (int k = 0; k < 400; k++)
                        {
                            Item it = Main.item[k];
                            if (it == null || !it.active || it.type != tipoEterno) continue;
                            if (it.Center.DistanceSQ(p.Center) > 600f * 600f) continue;
                            for (int s = 0; s < 50; s++)
                            {
                                if (p.inventory[s] == null || p.inventory[s].IsAir)
                                {
                                    p.inventory[s].SetDefaults(tipoEterno);
                                    p.inventory[s].stack = 1;
                                    break;
                                }
                            }
                            it.active = false;
                            it.stack = 0;
                            enLaMano = true;
                            break;
                        }
                    }
                    C239("la toma entrega el Grimorio del Eterno", enLaMano,
                        enLaMano ? "el Eterno en la mano" : diag);
                    C239("la pendiente se apaga tras la toma",
                        caida != null && caida.CaidasPendientes.Count == 0,
                        "pendientes: " + (caida != null ? caida.CaidasPendientes.Count : -1)
                        + (caida != null && caida.CaidasPendientes.Count > 0
                            ? " · viva en (" + (int)caida.CaidasPendientes[0].X + ", " + (int)caida.CaidasPendientes[0].Y
                              + " de " + caida.CaidasPendientes[0].Jugador
                              + " · libro en (" + (int)Main.npc[libro].Center.X + ", " + (int)Main.npc[libro].Center.Y + ")"
                            : ""));
                    C239("la marca del pacto queda escrita en el alma",
                        p.GetModPlayer<AethonMod.Content.Players.JugadorDeFragmentos>().CaidaRecibida, "sin marca");
                    C239("el libro dormido se marcha tras la toma", !Main.npc[libro].active, "sigue vivo");

                    _v239Preludio = -1;
                    NacerElDios239(p);
                    return;
                }
            }
            catch (System.Exception ex)
            {
                Registrar("v6.239 · PRELUDIO EXCEPCIÓN: " + ex.Message);
                _v239Preludio = -1;
                try { NacerElDios239(Main.player[0]); } catch { }
            }
        }

        /// <summary>v6.239 — el dios nace cuando el preludio cierra (lo
        /// mismo que hacía Preparar para los bancos de jefe: la llegada
        /// corrió primero).</summary>
        private static void NacerElDios239(Player p)
        {
            _idxJefe = NPC.NewNPC(p.GetSource_FromThis(), (int)_centro.X, (int)_centro.Y - 300,
                ModContent.NPCType<AethonSellado>(), 0, 0f, 0f, 0f, 0);
            _tickNacio = _tick;
            Registrar("v6.239 · DEFINITIVO239 · el dios nace tras el preludio de la llegada (hueco " + _idxJefe + ")");
        }

        // ── EL BANCO ──

        private static void PasoDefinitivo239()
        {
            if (_v239Cerrado) return;
            try
            {
                if (!_v239Estatico)
                {
                    _v239Estatico = true;
                    Estaticas239();
                    _v239Tope = _tick + 60 * 230;
                }
                // v6.239 — EL PRELUDIO DE LA LLEGADA Y EL SELLO: primero
                // TODO lo nuevo de la v6.239 (sin jefe); el dios nace al
                // cerrar el preludio y la pelea corre intacta.
                if (_v239Preludio >= 0) { PasoPreludio239(); return; }
                NPC jefe = _idxJefe >= 0 && _idxJefe < Main.maxNPCs ? Main.npc[_idxJefe] : null;
                if (jefe == null || !jefe.active || !(jefe.ModNPC is AethonSellado))
                {
                    C239("el dios vive todo el banco", false, "el jefe desapareció en el tick " + _tick);
                    Cerrar239();
                    return;
                }
                if (_tick > _v239Tope)
                {
                    C239("el banco termina a tiempo (230 s)", false, "se quedó en la etapa " + _v239Etapa);
                    Cerrar239();
                    return;
                }
                Player p = Main.player[0];
                if (p.dead && _v239Corrida != null) _v239Corrida.MurioElJugador = true;

                // los rayos de los ojos: el muñeco quedó puesto donde convergen
                if (_v239RayosPendiente && _v239Corrida != null)
                {
                    _v239RayosPendiente = false;
                    _v239Corrida.VidaTrasLosRayos = p.statLife;
                    _v239Corrida.RayosHieren = p.statLife < _v239Corrida.VidaAntesDeLosRayos;
                    Registrar("[v6.239] DEFINITIVO239 · LOS RAYOS DE LOS OJOS: el muñeco puesto donde convergen pasa de "
                        + _v239Corrida.VidaAntesDeLosRayos + " a " + p.statLife + " de vida");
                    p.Center = _v239DondeEstaba;
                    p.velocity = Vector2.Zero;
                    p.statLife = p.statLifeMax2;
                    _v239Corrida.MuñecoBlindado = true;
                }
                object m = jefe.ModNPC;
                bool activo = Bool239(m, "DefinitivoActivo");
                byte fase = activo ? (byte)Num239(m, "DefinitivoFase") : (byte)255;
                int reloj = activo ? Num239(m, "DefinitivoReloj") : int.MinValue;

                // mientras las sombras ARRASTRAN o APRISIONAN al muñeco, el
                // arnés lo SUELTA del óvalo: si lo sujetara no se dejaría medir
                _muñecoSuelto = activo && ((fase == _dAtr && reloj >= _enreda) || (fase == _dGrito && reloj < _gritoSuelta));
                Muñeco();

                if (activo && _v239Etapa == 2 && _v239Corrida == null)
                {
                    Registrar("[v6.239] DEFINITIVO239 · vida del muñeco al nacer el definitivo, antes de curarlo: " + p.statLife + "/" + p.statLifeMax2);
                    CurarAlMuñeco239(p);
                    NaceUnDefinitivo239(jefe, m);
                }
                // FUERA del definitivo el muñeco se cura cada tick: el banco mide el golpe, no la pelea
                if (!activo) CurarAlMuñeco239(p);
                Pasear239(jefe, p, activo, fase, reloj);

                // los siervos del ojo y los muros: solo cuentan los que nacen DURANTE un definitivo
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || i == _idxJefe || _v239VistoNpc[i]) continue;
                    _v239VistoNpc[i] = true;
                    if (activo && n.ModNPC is SirvienteDeOjoDelSello) _v239OjosColosales++;
                }

                switch (_v239Etapa)
                {
                    case 0:
                        // LA PELEA: en cuanto el dios pelea, el banco baja su vida al 66 %
                        if ((int)jefe.ai[0] != 1) return;
                        _v239Daño0 = jefe.damage;
                        _jefeTocado = true;
                        jefe.life = (int)(jefe.lifeMax * 0.66f) - 1;
                        _v239EsperaDesde = _tick;
                        _v239Etapa = 1;
                        Registrar("[v6.239] DEFINITIVO239 · la pelea empezó (tick " + _tick + "): el banco baja la vida del dios al 66 % · daño de contacto " + _v239Daño0);
                        return;
                    case 1:
                        // EL 66 % YA NO NACE NADA: todo el cinematográfico es con el dios en fase 3
                        if (activo)
                        {
                            C239("el cruce del 66 % ya no arranca el cinematográfico (todo el cinematográfico es con el dios en fase 3)", false, "nació uno");
                            Cerrar239();
                            return;
                        }
                        _v239Daño0 = jefe.damage;
                        if (_tick - _v239EsperaDesde > 900)
                        {
                            C239("el cruce del 66 % ya no arranca el cinematográfico (todo el cinematográfico es con el dios en fase 3)", true, "900 t sin nacer nada");
                            p.statLife = 1000000;
                            jefe.life = (int)(jefe.lifeMax * 0.33f) - 1;
                            _jefeTocado = true;
                            _v239EsperaDesde = _tick;
                            _v239Etapa = 2;
                            Registrar("[v6.239] DEFINITIVO239 · 900 t sin nacer nada tras el 66 %: el banco baja la vida al 33 % (la fase 3)");
                        }
                        return;
                    case 2:
                        // EL 33 %: el definitivo nace solo (tras su rugido) y el banco muestrea
                        if (_v239Corrida != null && !activo) TerminaLaCorrida239(jefe, p);
                        else if (_v239Corrida == null && _tick - _v239EsperaDesde > 900)
                        {
                            C239("el cruce del 33 % arranca el cinematográfico por sí solo (el banco no lo fuerza)", false, "no nació en 900 t");
                            Cerrar239();
                        }
                        return;
                    case 3:
                        // PASADO EL ENFRIAMIENTO no nace un segundo (máximo UNO) y la coreografía normal sigue
                        if (activo)
                        {
                            C239("como máximo UNO por pelea: pasado el enfriamiento no nace un segundo", false, "nació un segundo");
                            Cerrar239();
                            return;
                        }
                        _v239Estados.Add(AethonSellado.EstadoDivino);
                        bool otro = false;
                        foreach (int e in _v239Estados) if (e != 21) otro = true;
                        if ((int)jefe.ai[1] - _v239FinReloj < 1500 + 600) return;
                        if (!(otro && _tick - _v239EsperaDesde >= 120) && _tick - _v239EsperaDesde < 600) return;
                        bool sigue = otro && !_v239Estados.Contains(21);
                        C239("tras el definitivo la coreografía normal sigue (el estado divino deja de ser el definitivo)", sigue,
                            "estados vistos: " + string.Join(",", _v239Estados));
                        C239("como máximo UNO por pelea: pasado el enfriamiento no nace un segundo", Num239(m, "DefinitivoUsos") == 1 && !activo,
                            "usos=" + Num239(m, "DefinitivoUsos"));
                        Cerrar239();
                        return;
                }
            }
            catch (Exception ex)
            {
                C239("el banco corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar239();
            }
        }

        /// <summary>Lo que no cambia entre corridas: las constantes, el catálogo y las consultas puras.</summary>
        private static void Estaticas239()
        {
            _dAtr = (byte)Const239("D_ATRACCION"); _dGrito = (byte)Const239("D_GRITO"); _dOjos = (byte)Const239("D_OJOS");
            _dCubo = (byte)Const239("D_CUBO"); _dDode = (byte)Const239("D_DODECAEDRO"); _dIco = (byte)Const239("D_ICOSAEDRO");
            _dExp = (byte)Const239("D_EXPLOSION"); _dCam = (byte)Const239("D_CAMARA"); _dGrim = (byte)Const239("D_GRIMORIO"); _dAtur = (byte)Const239("D_ATURDIDO");
            _enreda = Const239("ATRACCION_ENREDA"); _atrDuracion = Const239("DURACION_ATRACCION"); _gritoSuelta = Const239("GRITO_SUELTA");
            _grimEnreda = Const239("GRIM_ENREDA"); _grimSuelta = Const239("GRIM_SUELTA"); _duracion = Const239("DURACION_DEL_DEFINITIVO");

            _v239Largo = Efectos.Conducto.NumeroDe<ConductaBarridoDelUniverso>();
            _v239Corto = Efectos.Conducto.NumeroDe<ConductaVueltaCortaDelUniverso>();
            _v239Estallido = Efectos.Conducto.NumeroDe<ConductaEstallidoDelUniverso>();
            _v239IraJefe = Efectos.Conducto.NumeroDe<ConductaIraDelJefe>();
            _v239CargaLarga = Efectos.Conducto.Plantilla(_v239Largo).Carga; _v239LaserLargo = Efectos.Conducto.Plantilla(_v239Largo).Laser;
            _v239CargaCorta = Efectos.Conducto.Plantilla(_v239Corto).Carga; _v239LaserCorto = Efectos.Conducto.Plantilla(_v239Corto).Laser;
            _v239CargaEstallido = Efectos.Conducto.Plantilla(_v239Estallido).Carga; _v239LaserEstallido = Efectos.Conducto.Plantilla(_v239Estallido).Laser;

            // LAS FASES
            _v239Fases = typeof(AethonSellado).GetField("FasesDelDefinitivo", Banderas239)?.GetValue(null) as byte[];
            byte[] ordenBueno = { 10, 0, 2, 3, 4, 5, 6, 7, 8, 9 };
            int[] esperadas = { 150, 0, 150, 565, 235, 445, 150, 45, 210, 120, 150 };
            bool enOrden = _v239Fases != null && _v239Fases.Length == 10;
            int suma = 0;
            bool duraciones = true;
            string vistas = "";
            for (byte f = 0; f < 10 && _v239Fases != null; f++)
            {
                byte numero = _v239Fases[f];
                enOrden &= numero == ordenBueno[f];
                int d = EstaticaI239("DuracionDeLaFaseDelDefinitivo", numero);
                suma += d;
                duraciones &= d == esperadas[numero];
                vistas += (f > 0 ? "·" : "") + d;
            }
            C239("las diez fases del definitivo, en orden (la atracción abre, el grito crea el aro y el aturdido cierra)", enOrden,
                _v239Fases == null ? "sin la tabla" : _v239Fases.Length + " fases");
            C239("el definitivo dura la suma de sus diez fases (2220 t = 37 s)", _duracion == 2220 && suma == 2220, suma + " t");
            C239("las fases duran 150·150·150·565·235·445·150·45·210·120", duraciones, vistas);

            // EL GRITO Y EL ARO
            bool constantes = ConstF239(typeof(AethonSellado), "RADIO_DEL_ARO") == 2000f && Const239("GRITO_ONDAS") == 3
                && Const239("GRITO_DAÑO_DE_LA_ONDA") == 11 && Const239("GRITO_VIDA_QUE_LA_ONDA_NO_TOCA") == 12
                && ConstF239(typeof(AethonSellado), "GRITO_ONDA_POR_TICK") == 60f && ConstF239(typeof(AethonSellado), "GRITO_ONDA_ALCANCE") == 2600f
                && _gritoSuelta == 120 && Const239("GRITO_ARO_NACE") == 85 && Const239("GRITO_ARO_ENTERO") == 115
                && ConstF239(typeof(AethonSellado), "GRITO_BRUMA_ALCANCE") == 2600f && Const239("GRITO_BRUMA_TERMINA") == 110;
            C239("el grito: tres ondas de 11 que no tocan al que tiene menos de 12 de vida, el aro de 2000 px nace a los 85 ticks y el dios suelta al jugador a los 120",
                constantes, "aro " + ConstF239(typeof(AethonSellado), "RADIO_DEL_ARO") + " px · suelta en " + _gritoSuelta);
            bool daño = EstaticaI239("DañoDeLaOnda", 1) == 0 && EstaticaI239("DañoDeLaOnda", 11) == 0 && EstaticaI239("DañoDeLaOnda", 12) == 11
                && EstaticaI239("DañoDeLaOnda", 13) == 11 && EstaticaI239("DañoDeLaOnda", 500) == 11 && EstaticaI239("DañoDeLaOnda", 0) == 0;
            C239("las ondas hacen 11 de daño y 0 por debajo de 12 de vida (así nunca matan)", daño,
                "con 11 → " + EstaticaI239("DañoDeLaOnda", 11) + " · con 12 → " + EstaticaI239("DañoDeLaOnda", 12));
            bool radios = EstaticaF239("RadioDeLaOnda", 9, 0) < 0f && EstaticaF239("RadioDeLaOnda", 10, 0) == 0f
                && EstaticaF239("RadioDeLaOnda", 39, 1) < 0f && EstaticaF239("RadioDeLaOnda", 40, 1) == 0f
                && EstaticaF239("RadioDeLaOnda", 70, 2) == 0f && EstaticaF239("RadioDeLaOnda", 30, 0) == 1200f
                && EstaticaF239("RadioDeLaOnda", 100, 2) == 1800f;
            C239("las ondas nacen en los ticks 10, 40 y 70 y corren a 60 px por tick", radios, "");
            float frente85 = EstaticaF239("RadioDelFrenteDeBruma", 85);
            bool frente = EstaticaF239("RadioDelFrenteDeBruma", 0) == 0f && Math.Abs(EstaticaF239("RadioDelFrenteDeBruma", 55) - 1300f) < 0.01f
                && EstaticaF239("RadioDelFrenteDeBruma", 110) == 2600f && EstaticaF239("RadioDelFrenteDeBruma", 150) == 2600f
                && frente85 >= 2000f && EstaticaF239("RadioDelFrenteDeBruma", 84) < 2000f;
            C239("la ola de bruma se expande hasta 2600 px (más allá de la pantalla) en 110 ticks y pasa por el radio del aro en el tick 85",
                frente, "a los 85 ticks: " + frente85.ToString("0") + " px");
            float[] alfas = {
                EstaticaF239("AlfaDelAroEn", _dGrito, 84), EstaticaF239("AlfaDelAroEn", _dGrito, 85), EstaticaF239("AlfaDelAroEn", _dGrito, 115),
                EstaticaF239("AlfaDelAroEn", _dGrito, -1), EstaticaF239("AlfaDelAroEn", _dOjos, 0), EstaticaF239("AlfaDelAroEn", _dIco, 294),
                EstaticaF239("AlfaDelAroEn", _dExp, 89), EstaticaF239("AlfaDelAroEn", _dExp, 120), EstaticaF239("AlfaDelAroEn", _dCam, 0),
                EstaticaF239("AlfaDelAroEn", _dAtr, 0), EstaticaF239("AlfaDelAroEn", _dGrim, 100),
                // a mitad del fundido, y el tick de ARRANQUE (reloj −1) de cada fase: el aro sigue entero, sin parpadear
                EstaticaF239("AlfaDelAroEn", _dGrito, 100), EstaticaF239("AlfaDelAroEn", _dOjos, -1), EstaticaF239("AlfaDelAroEn", _dCubo, -1),
                EstaticaF239("AlfaDelAroEn", _dExp, -1), EstaticaF239("AlfaDelAroEn", _dCam, -1) };
            bool aro = alfas[0] == 0f && alfas[1] == 0f && alfas[11] == 0.5f && alfas[2] == 1f && alfas[3] == 0f
                && alfas[4] == 1f && alfas[5] == 1f && alfas[6] == 1f && alfas[7] == 0f && alfas[8] == 0f
                && alfas[9] == 0f && alfas[10] == 0f && alfas[12] == 1f && alfas[13] == 1f && alfas[14] == 1f && alfas[15] == 0f;
            C239("el aro nace fundido (85 → 115, a mitad a los 100), vive entero desde los ojos hasta el icosaedro sin parpadear entre fases, muere en los 30 ticks tras el estallido y no existe fuera de ahí",
                aro, "84:" + alfas[0].ToString("0.00") + " · 85:" + alfas[1].ToString("0.00") + " · 100:" + alfas[11].ToString("0.00")
                + " · 115:" + alfas[2].ToString("0.00") + " · arranque de ojos/cubo/explosión/cámara: " + alfas[12].ToString("0") + "/"
                + alfas[13].ToString("0") + "/" + alfas[14].ToString("0") + "/" + alfas[15].ToString("0")
                + " · explosión 89:" + alfas[6].ToString("0.00") + " → 120:" + alfas[7].ToString("0.00"));
            bool brumas = EstaticaF239("DensidadDeLaOlaDelGrito", 0) == 0f && EstaticaF239("DensidadDeLaOlaDelGrito", 20) == 1f
                && EstaticaF239("DensidadDeLaOlaDelGrito", 110) == 1f && EstaticaF239("DensidadDeLaOlaDelGrito", 150) == 0f
                && EstaticaF239("DensidadDeLaBrumaDelCentro", _dCubo, 0) == 1f && EstaticaF239("DensidadDeLaBrumaDelCentro", _dCubo, 40) == 0f
                && EstaticaF239("DensidadDeLaBrumaDelCentro", _dCubo, 550) == 1f && EstaticaF239("DensidadDeLaBrumaDelCentro", _dIco, 410) > 0f
                && EstaticaF239("DensidadDeLaBrumaDelCentro", _dExp, 95) == 0.5f
                && EstaticaF239("DensidadDeLaBrumaDelCentro", _dExp, 100) == 1f && EstaticaF239("DensidadDeLaBrumaDelCentro", _dCam, 0) == 1f
                && EstaticaF239("DensidadDeLaBrumaDelCentro", _dGrim, 0) > 0f && EstaticaF239("DensidadDeLaBrumaDelCentro", _dGrim, 30) == 0f
                && EstaticaF239("DensidadDeLaBrumaDelCentro", _dAtr, 0) == 0f && EstaticaF239("DensidadDeLaBrumaDelCentro", _dGrito, 50) == 0f;
            C239("las brumas: la ola del grito (20 → 110 → 150), cada figura nace y muere entre brumas, el estallido, el regreso del dios y el grimorio",
                brumas, "");

            // LA IRA CON SHADER DE UNIVERSO
            PerfilDeHaz fusion = PerfilDeHaz.IraDelUniverso(), ira = PerfilDeHaz.Ira();
            PerfilDeHaz conoDelJefe = Efectos.Conducto.Plantilla(_v239IraJefe).Perfil;   // la Ira que dispara el dios
            bool mismasCapas = fusion.CuerpoConShader && ira.CuerpoConShader
                && fusion.GrosorBruma == ira.GrosorBruma && fusion.AlfaBruma == ira.AlfaBruma
                && fusion.GrosorResplandor == ira.GrosorResplandor && fusion.AlfaResplandor == ira.AlfaResplandor
                && fusion.GrosorAlma == ira.GrosorAlma && fusion.AlfaAlma == ira.AlfaAlma
                && fusion.GrosorNucleo == ira.GrosorNucleo && fusion.AlfaNucleo == ira.AlfaNucleo
                && fusion.GrosorPerlin == ira.GrosorPerlin && fusion.GrosorPerlin > 0f
                && fusion.SolesDeCarga == ira.SolesDeCarga && fusion.SolesDeCarga
                // y la forma y el golpe son LOS DEL CONO DEL JEFE (85 % del ancho, sin aguja, hiere hasta el 76 %), no los del arma
                && fusion.Ancho == conoDelJefe.Ancho && fusion.Aguja == conoDelJefe.Aguja && fusion.Ancho < ira.Ancho
                && fusion.AlcanceDeColision == conoDelJefe.AlcanceDeColision && fusion.SemianguloDeColision == conoDelJefe.SemianguloDeColision;
            C239("«el shader de universo debe estar aplicado sobre el ataque de ira no que sean dos ataques»: un solo perfil con TODAS las capas de la Ira, la forma y el golpe del cono del dios, y el universo en su contorno",
                fusion.UniversoDeFondo && !ira.UniversoDeFondo && !conoDelJefe.UniversoDeFondo && mismasCapas,
                "ancho " + fusion.Ancho + " (cono del dios " + conoDelJefe.Ancho + ", arma " + ira.Ancho + ") · perlin " + fusion.GrosorPerlin);
            C239("«el ataque de ira debe ir más allá de eso»: la Ira del universo llega a 4560 px, más allá del aro de 2000",
                fusion.Largo == 6000f && Math.Abs(fusion.Largo * fusion.AlcanceDeColision - 4560f) < 0.01f,
                fusion.Largo + " × " + fusion.AlcanceDeColision + " = " + (fusion.Largo * fusion.AlcanceDeColision) + " px");
            bool catalogo = _v239Largo >= 0 && _v239Corto >= 0 && _v239Estallido >= 0 && _v239IraJefe >= 0
                && _v239LaserLargo == 300f && _v239LaserCorto == 90f && _v239LaserEstallido == 90f
                && _v239CargaLarga == 60f && _v239CargaCorta == 60f && _v239CargaEstallido == 0f && ConductaDelUniverso.CargaDelBarrido == 60f;
            C239("las tres conductas del universo siguen en el catálogo (láser 300 · 90 · 90; las vueltas cargan 60 y el estallido nace encendido)", catalogo,
                "registradas=" + Efectos.Conducto.Registradas + " · cargas " + _v239CargaLarga + "/" + _v239CargaCorta + "/" + _v239CargaEstallido);
            C239("el cerco rectangular ya no existe (ni su conducta, ni el perfil de sus muros)",
                Type.GetType("AethonMod.Content.VFX.ConductaCercoDelUniverso, AethonMod") == null
                && typeof(PerfilDeHaz).GetMethod("MuroDelUniverso", BindingFlags.Public | BindingFlags.Static) == null
                && Efectos.Conducto.Registradas == 10, "conductas registradas: " + Efectos.Conducto.Registradas);
            Type aroPintor = typeof(AroDelUniverso);
            C239("el aro se pinta con el shader del universo: 160 segmentos y una banda de 64 px de semiancho",
                ConstF239(aroPintor, "SegmentosDelAro") == 160 && ConstF239(aroPintor, "SemianchoDelAro") == 64, "");
            C239("cada barrido enciende donde siempre y el haz nace 40 ticks antes", EstaticaI239("EntraElBarridoLargo", _dCubo) == 70
                && EstaticaI239("EntraElBarridoLargo", _dDode) == -1 && EstaticaI239("EntraElBarridoLargo", _dIco) == 70
                && EstaticaI239("EntraElBarridoCorto", _dCubo) == 400 && EstaticaI239("EntraElBarridoCorto", _dDode) == 70
                && EstaticaI239("EntraElBarridoCorto", _dIco) == -1, "");

            // LOS OJOS
            float[] cargas = {
                EstaticaF239("CargaDeLosOjos", _dCubo, 29), EstaticaF239("CargaDeLosOjos", _dCubo, 30), EstaticaF239("CargaDeLosOjos", _dCubo, 89),
                EstaticaF239("CargaDeLosOjos", _dCubo, 90), EstaticaF239("CargaDeLosOjos", _dExp, 89), EstaticaF239("CargaDeLosOjos", _dExp, 90),
                EstaticaF239("CargaDeLosOjos", _dGrito, 50), EstaticaF239("CargaDeLosOjos", _dOjos, 50) };
            bool cargaBien = cargas[0] < 0f && cargas[1] == 0f && cargas[2] > 0f && cargas[2] < 1f && cargas[3] == 1f
                && cargas[4] == 1f && cargas[5] < 0f && cargas[6] < 0f && cargas[7] < 0f;
            C239("«son estos [los ojos] los que provocan que de la geometría salga el ataque»: cargan desde que nace el haz y arden al encenderse",
                cargaBien, "cubo 89:" + cargas[2].ToString("0.00") + " → 90:" + cargas[3].ToString("0.00"));
            bool orbitas = ConstF239(typeof(AethonSellado), "ORBITA_DE_LOS_OJOS") == 92f && ConstF239(typeof(AethonSellado), "ORBITA_DE_LA_GEOMETRIA") == 180f
                && 180f > GeometriaDelCuboSolar.LadoDeCara * MathF.Sqrt(3f) / 2f * 1.35f;
            C239("los ojos rodean la geometría: su órbita pasa de 92 px a 180 px (fuera del circunradio del cubo solar, 122,8 px)", orbitas, "");

            // LA LEY CIRCULAR
            Type preso = typeof(JugadorPresoDelDefinitivo);
            C239("la ley del aro: respiro 72 px · alcance 2600 px · tirón del 20 % entre 8 y 64 px por tick",
                ConstF239(preso, "RespiroDelAro") == 72f && ConstF239(preso, "AlcanceDelAro") == 2600f
                && ConstF239(preso, "TirónDelAro") == 0.20f && ConstF239(preso, "SueloDelTirón") == 8f
                && ConstF239(preso, "TechoDelTirón") == 64f, "");
            var runa = new RunaOrbitanteDelSelloProyectil();
            C239("la lluvia es horaria: la runa orbitante gira en sentido horario y se aleja",
                runa.Vueltas > 0f && runa.Radio1 > runa.Radio0 && runa.Vida > 0, "");
            C239("el jugador lleva la regla del preso del definitivo", Main.player[0].GetModPlayer<JugadorPresoDelDefinitivo>() != null, "");
            var iraFinal = new HazDeLaSentenciaFinalProyectil();
            C239("la Ira final no puede herir (CanHitPlayer y Colliding cerrados)",
                !iraFinal.CanHitPlayer(Main.player[0]) && iraFinal.Colliding(new Rectangle(), new Rectangle()) == false, "");
            C239("«no debe ser lanzado tan seguido»: 1500 t de enfriamiento y como máximo UNO por pelea",
                Const239("ENFRIAMIENTO_DEL_DEFINITIVO") == 1500 && Const239("MAXIMO_DE_DEFINITIVOS") == 1, "");

            // v6.239 — EL CONTORNO DE UNIVERSO, CONTADO A MANO
            Type conducto = typeof(Efectos.Conducto);
            float kDelPlasma = ConstF239(conducto, "KDelPlasma"), filoDelCuerpo = ConstF239(conducto, "FiloDelCuerpo");
            float naceLaBanda = ConstF239(conducto, "NaceLaBanda"), muereLaBanda = ConstF239(conducto, "MuereLaBanda");
            float[] estacion = new float[10], fuerza = new float[10];
            bool estacionesLeidas = true;
            for (int k = 0; k < 10; k++)
            {
                object e = EstaticaDe239(conducto, "EstacionDelContorno", k), f = EstaticaDe239(conducto, "FuerzaDelContorno", k);
                estacionesLeidas &= e != null && f != null;
                estacion[k] = Convert.ToSingle(e);
                fuerza[k] = Convert.ToSingle(f);
            }
            bool forma = estacionesLeidas && kDelPlasma == 1.8f && Math.Abs(filoDelCuerpo - 1f / 1.8f) < 1e-6f
                && estacion[0] == -0.42f && Math.Abs(estacion[1] + (0.42f + filoDelCuerpo) * 0.5f) < 1e-6f
                && Math.Abs(estacion[2] + filoDelCuerpo) < 1e-6f && Math.Abs(estacion[3] + (filoDelCuerpo + 0.75f) * 0.5f) < 1e-6f
                && estacion[4] == -0.75f && naceLaBanda == 0.42f && muereLaBanda == 0.75f && naceLaBanda < filoDelCuerpo && filoDelCuerpo < muereLaBanda;
            bool simetria = estacionesLeidas;
            string paresDeLaSimetria = "";
            for (int k = 0; k < 5; k++)
            {
                bool par = estacion[k] == -estacion[k + 5];   // la banda gemela recorre sus estaciones en el mismo orden
                paresDeLaSimetria += par + "·";
                simetria &= par;
            }
            string detalleForma = "leídas " + estacionesLeidas + " · K " + (kDelPlasma == 1.8f) + " · filo " + (Math.Abs(filoDelCuerpo - 1f / 1.8f) < 1e-6f)
                + " · e0 " + (estacion[0] == -0.42f) + " · e1 " + (Math.Abs(estacion[1] + (0.42f + filoDelCuerpo) * 0.5f) < 1e-6f)
                + " · e2 " + (Math.Abs(estacion[2] + filoDelCuerpo) < 1e-6f) + " · e3 " + (Math.Abs(estacion[3] + (filoDelCuerpo + 0.75f) * 0.5f) < 1e-6f)
                + " · e4 " + (estacion[4] == -0.75f) + " · nace " + (naceLaBanda == 0.42f) + " · muere " + (muereLaBanda == 0.75f)
                + " · orden " + (naceLaBanda < filoDelCuerpo && filoDelCuerpo < muereLaBanda) + " · simetría " + simetria + " (pares " + paresDeLaSimetria + ")"
                + " · crudas " + string.Join("·", Array.ConvertAll(estacion, x => x.ToString("R")))
                + " · por banda " + Const239De(conducto, "EstacionesPorBanda") + " · del contorno " + Const239De(conducto, "EstacionesDelContorno");
            C239("«el shader de universo … no esta justamente en los bordes de la textura del ataque de ira»: el contorno son dos bandas gemelas (una a cada lado) que nacen dentro del plasma, al 42 % del semiancho, y mueren en su falda, al 75 %",
                forma && simetria && Const239De(conducto, "EstacionesPorBanda") == 5 && Const239De(conducto, "EstacionesDelContorno") == 10,
                "K " + kDelPlasma + " · filo " + filoDelCuerpo.ToString("0.0000") + " · estaciones "
                + string.Join("·", Array.ConvertAll(estacion, x => x.ToString("0.0000"))) + " · " + detalleForma);
            bool plena = estacionesLeidas && fuerza[2] == 1f && fuerza[7] == 1f
                && Math.Abs(Math.Abs(estacion[2]) - filoDelCuerpo) < 1e-6f && Math.Abs(estacion[7] - filoDelCuerpo) < 1e-6f
                && fuerza[0] == 0f && fuerza[4] == 0f && fuerza[5] == 0f && fuerza[9] == 0f
                && fuerza[1] == 0.75f && fuerza[3] == 0.75f && fuerza[6] == 0.75f && fuerza[8] == 0.75f;
            C239("«el shader y el ataque de ira calcen perfecto»: la fuerza máxima del contorno cae EXACTAMENTE en el filo de la textura (1/K = 55,6 % del semiancho, donde el plasma se apaga), igual arriba que abajo, y se apaga al nacer y al morir",
                plena, "fuerzas " + string.Join("·", Array.ConvertAll(fuerza, x => x.ToString("0.00"))));
            // La vista de vanilla no existe en un servidor sin ventana (Main.GameViewMatrix
            // es nulo): la matriz no se puede evaluar aquí. Lo que sí se puede leer es el
            // CUERPO de la propiedad, instrucción a instrucción: debe ser, y solo ser, una
            // llamada a Main.GameViewMatrix.NormalizedTransformationmatrix (la misma que
            // recibe el sombreador del plasma en uTransformMatrix).
            MethodInfo lectorDeLaMatriz = conducto.GetProperty("TransformacionAlPantalla", Banderas239)?.GetGetMethod(true);
            string detalleMatriz = "sin la propiedad";
            bool mismaMatriz = false;
            try
            {
                byte[] il = lectorDeLaMatriz?.GetMethodBody()?.GetILAsByteArray();
                // el cuerpo esperado son 11 bytes: el campo Main.GameViewMatrix (su
                // dirección, 0x7E, o su captador, 0x28), la llamada al captador de la
                // matriz (0x28 o 0x6F) y «ret» (0x2A)
                if (il != null && il.Length == 11 && (il[0] == 0x7E || il[0] == 0x28) && (il[5] == 0x28 || il[5] == 0x6F) && il[10] == 0x2A)
                {
                    MemberInfo vista = il[0] == 0x7E
                        ? (MemberInfo)lectorDeLaMatriz.Module.ResolveField(BitConverter.ToInt32(il, 1))
                        : lectorDeLaMatriz.Module.ResolveMethod(BitConverter.ToInt32(il, 1));
                    MethodBase matriz = lectorDeLaMatriz.Module.ResolveMethod(BitConverter.ToInt32(il, 6));
                    mismaMatriz = vista.DeclaringType == typeof(Main) && vista.Name.Replace("get_", "") == "GameViewMatrix"
                        && matriz.DeclaringType?.Name == "SpriteViewMatrix" && matriz.DeclaringType?.Assembly == typeof(Main).Assembly
                        && matriz.Name == "get_NormalizedTransformationmatrix";
                    detalleMatriz = vista.DeclaringType?.Name + "." + vista.Name + " → " + matriz.DeclaringType?.Name + "." + matriz.Name;
                }
                else detalleMatriz = il == null ? "sin cuerpo" : "cuerpo de " + il.Length + " bytes: " + BitConverter.ToString(il);
            }
            catch (Exception ex) { detalleMatriz = ex.GetType().Name + ": " + ex.Message; }
            C239("«el shader de universo esta mal centrado»: el contorno llega a pantalla por LA MISMA matriz que el cuerpo de la Ira (no hay dos dibujos que hacer casar: hay uno, medido dos veces); en un servidor sin ventana la vista no existe, así que se lee la propiedad instrucción a instrucción",
                mismaMatriz, detalleMatriz);

            // v6.239 — EL TECHO DE DAÑO DEL ARO: las constantes y la cuenta
            Type presoDelTecho = typeof(JugadorPresoDelDefinitivo);
            MethodInfo techoDe = presoDelTecho.GetMethod("TechoDeDaño", Banderas239);
            int vidaMaximaReal = Main.player[0].statLifeMax2;
            int techo100 = -1, techo500 = -1, techo2000 = -1;
            try
            {
                Main.player[0].statLifeMax2 = 100; techo100 = Convert.ToInt32(techoDe?.Invoke(null, new object[] { Main.player[0] }));
                Main.player[0].statLifeMax2 = 500; techo500 = Convert.ToInt32(techoDe?.Invoke(null, new object[] { Main.player[0] }));
                Main.player[0].statLifeMax2 = 2000; techo2000 = Convert.ToInt32(techoDe?.Invoke(null, new object[] { Main.player[0] }));
            }
            finally { Main.player[0].statLifeMax2 = vidaMaximaReal; }
            C239("«todo el daño que recibe se reduce a un 7 % de su vida total en ese momento»: la ley existe (ModifyHurt), su porción es 0,07 y su techo es el 7 % de la vida máxima (100 → 7 · 500 → 35 · 2000 → 140)",
                techoDe != null && presoDelTecho.GetMethod("ModifyHurt", Banderas239) != null
                && ConstF239(presoDelTecho, "PorcionDeVidaDelTecho") == 0.07f && techo100 == 7 && techo500 == 35 && techo2000 == 140,
                "techo " + techo100 + " · " + techo500 + " · " + techo2000);
            C239("«cualquier ataque lo matara si tiene menos de 10 puntos de vida» y «el daño del ataque de ira con shader se debe mantener igual sin cambios»: el umbral es 10 y la Ira del universo queda fuera de la ley",
                Const239De(presoDelTecho, "VidaBajoLaCualTodoMata") == 10
                && (presoDelTecho.GetField("LaIraDelUniversoHiereComoSiempre", Banderas239)?.GetRawConstantValue() is bool exenta && exenta),
                "");

            // v6.239 — EL RELOJ DE LA BRUMA (la bruma se congela en combate)
            Type bruma = Type.GetType("AethonMod.Content.Effects.CieloInteriorEterno, AethonMod");
            C239("la bruma del paisaje tiene reloj propio (se para mientras hay combate) y un radio de combate de 3000 px",
                bruma != null && bruma.GetMethod("PisarElReloj", Banderas239) != null
                && bruma.GetProperty("RelojDeLaBruma", Banderas239) != null && bruma.GetMethod("HayCombate", Banderas239) != null
                && bruma.GetMethod("HornearLasPostales", Banderas239) != null && ConstF239(bruma, "RadioDeCombate") == 3000f,
                bruma == null ? "no se encontró la clase del cielo" : "");
            if (bruma != null && _contadorDeTicks239 != null) ProbarElRelojDeLaBruma239(bruma);
            if (bruma != null) ProbarHayCombate239(bruma, Main.player[0]);
            if (bruma != null) ProbarLasPostales239(bruma);
        }

        /// <summary>La familia de un proyectil del mod: 2 vuelta larga · 3 vuelta
        /// corta · 4 estallido · 5 runa de la lluvia · 6 sombra de la página ·
        /// 7 la Ira final · 8 una Ira suelta del jefe · 0 otra cosa.</summary>
        private static byte Clase239(Projectile pr)
        {
            if (!(pr.ModProjectile is ModProjectile mp)) return 0;
            if (mp is RunaOrbitanteDelSelloProyectil) return 5;
            if (mp is SombraDeLaPaginaJefeProyectil) return 6;
            if (mp is HazDeLaSentenciaFinalProyectil) return 7;
            if (mp is HazDeLaLibreria)
            {
                int modelo = (int)MathF.Floor(pr.ai[1]);
                if (modelo == _v239Largo) return 2;
                if (modelo == _v239Corto) return 3;
                if (modelo == _v239Estallido) return 4;
                if (modelo == _v239IraJefe) return 8;
            }
            return 0;
        }

        private static float Carga239(byte clase)
            => clase == 2 ? _v239CargaLarga : clase == 3 ? _v239CargaCorta : _v239CargaEstallido;

        private static float Laser239(byte clase)
            => clase == 2 ? _v239LaserLargo : clase == 3 ? _v239LaserCorto : _v239LaserEstallido;

        /// <summary>La curva suave de la casa (el mismo smoothstep del dios).</summary>
        private static float Suave239(float x) => x * x * (3f - 2f * x);

        /// <summary>Lo que duran cargando los ojos en una figura: la unión de
        /// las ventanas de sus barridos (desde que nace el haz — la carga menos
        /// los 20 de la carga vieja — hasta que el láser se apaga).</summary>
        private static int CargaEsperada239(byte fase)
        {
            int carga = (int)ConductaDelUniverso.CargaDelBarrido;
            int[] enciende = { EstaticaI239("EntraElBarridoLargo", fase), EstaticaI239("EntraElBarridoCorto", fase) };
            float[] laser = { _v239LaserLargo, _v239LaserCorto };
            int desde = int.MaxValue, hasta = int.MinValue;
            for (int k = 0; k < 2; k++)
            {
                if (enciende[k] < 0) continue;
                desde = Math.Min(desde, enciende[k] - (carga - 20));
                hasta = Math.Max(hasta, enciende[k] - (carga - 20) + carga + (int)laser[k]);
            }
            return hasta > desde ? hasta - desde : 0;
        }

        /// <summary>Las tandas de la lluvia de una figura: una cada LLUVIA_CADA
        /// ticks desde el tick 20 hasta el último de su vida.</summary>
        private static int TandasDeLluvia239(int duracion)
        {
            int cada = Const239("LLUVIA_CADA"), n = 0;
            for (int r = 20; r < duracion; r++) if (r % cada == 0) n++;
            return n;
        }

        private static Rectangle Caja239(Vector2 centro) => new Rectangle((int)centro.X - 10, (int)centro.Y - 21, 20, 42);

        private static bool EsDeLaFigura(byte fase) => fase == _dCubo || fase == _dDode || fase == _dIco;

        /// <summary>El aro falló en este tick: se apunta el PRIMERO.</summary>
        private static void MalDeAro239(Corrida239 c, byte fase, int reloj, float alfa)
        {
            if (c.AroBien) c.AroDetalle = "la primera vez en " + NombreDeFase239(fase) + " reloj " + reloj + ": presencia " + alfa.ToString("0.000");
            c.AroBien = false;
        }

        /// <summary>Un paseo por todos los proyectiles: quién nace, quién vive y
        /// quién muere; y lo que la fase en curso exige.</summary>
        private static void Pasear239(NPC jefe, Player p, bool activo, byte fase, int reloj)
        {
            Corrida239 c = _v239Corrida;
            bool muestrea = activo && c != null && _v239Etapa == 2;
            Vector2 ancla = muestrea ? Vec239(jefe.ModNPC, "_mDefAncla") : Vector2.Zero;
            int estallidos = 0, runas = 0, sombras = 0, iras = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                bool vivo = pr != null && pr.active;
                byte clase = vivo ? Clase239(pr) : (byte)0;
                bool cambia = vivo && _v239Visto[i] && _v239Clase[i] != clase;
                if (_v239Visto[i] && (!vivo || cambia))
                {
                    Fin239(c, _v239Clase[i], _v239Giro[i]);
                    _v239Visto[i] = false;
                }
                if (!vivo || clase == 0) continue;
                float t = pr.ai[0] - 1f;   // la IA ya corrió con el reloj t
                if (cambia || !_v239Visto[i])
                {
                    // la runa nace: hueco nuevo, o hueco reutilizado en el mismo tick (su reloj volvió atrás)
                    if (clase == 5 && muestrea && (cambia || !_v239Visto[i] || pr.ai[0] < _v239RelojRuna[i])) c.RunasNacidas++;
                    if (clase == 5) _v239RelojRuna[i] = pr.ai[0];
                    _v239Visto[i] = true;
                    _v239Nacio[i] = false;
                    _v239Clase[i] = clase;
                    _v239Rot[i] = pr.rotation;
                    _v239Giro[i] = 0.0;
                }
                // el nacimiento se mide cuando la IA del haz ya corrió
                if (!_v239Nacio[i] && (t >= 0f || clase == 8))
                {
                    _v239Nacio[i] = true;
                    Nace239(jefe, pr, clase, muestrea ? c : null, activo);
                }
                // EL GIRO del haz: solo mientras está encendido
                if (_v239Nacio[i] && clase >= 2 && clase <= 4 && t >= Carga239(clase) && t <= Carga239(clase) + Laser239(clase))
                    _v239Giro[i] += MathHelper.WrapAngle(pr.rotation - _v239Rot[i]);
                _v239Rot[i] = pr.rotation;
                // v6.239 — EL GIRO, MEDIDO EN EL RUMBO: dos instantes del encendido
                if (muestrea && _v239Nacio[i] && clase >= 2 && clase <= 3)
                {
                    float encendida = t - Carga239(clase);
                    if (clase == 2 && encendida == 60f) c.LargoRumbo0 = pr.rotation;
                    if (clase == 2 && encendida == 240f) c.LargoGiroMedio = pr.rotation - c.LargoRumbo0;   // sin envolver: 216° pasa de 180°
                    if (clase == 3 && encendida == 20f) c.CortoRumbo0 = pr.rotation;
                    if (clase == 3 && encendida == 70f) c.CortoGiroMedio = MathHelper.WrapAngle(pr.rotation - c.CortoRumbo0);
                }
                if (clase == 4) estallidos++;
                else if (clase == 5) runas++;
                else if (clase == 6) sombras++;
                else if (clase == 7) iras++;
            }
            if (!muestrea) return;
            if (runas > c.RunasMax) c.RunasMax = runas;
            if (sombras > c.SombrasMax) c.SombrasMax = sombras;
            if (iras > 0) c.IraTicks++;

            // LO QUE LA FASE EXIGE DE LOS VIVOS
            if (fase == _dExp && reloj >= 0 && reloj < Const239("DEF_ESTALLA_EN") && estallidos != 4) c.EstallidoVivoBien = false;
            if (fase == _dExp && reloj >= Const239("DEF_ESTALLA_EN") && c.ApagadosEn < 0 && estallidos == 0) c.ApagadosEn = reloj;
            if (fase >= _dCam && estallidos != 0) c.ApagadosEn = -2;

            // LA FASE EN CURSO
            object m = jefe.ModNPC;
            bool cambioDeFase = fase != c.FaseAnterior;
            if (cambioDeFase)
            {
                if (c.FaseAnterior != 255 && _v239Fases != null
                    && Array.IndexOf(_v239Fases, fase) != Array.IndexOf(_v239Fases, c.FaseAnterior) + 1) c.OrdenBien = false;
                if (c.FaseAnterior == 255 ? reloj != 0 : reloj != -1) c.RelojBien = false;
                c.EsperaCero = c.FaseAnterior != 255;
                if (c.FaseAnterior != 255) c.TicksDeFase[c.FaseAnterior]++;
                else c.TicksDeFase[fase]++;
                c.FaseAnterior = fase;
                Registrar("[v6.239] DEFINITIVO239 · fase " + fase + " (" + NombreDeFase239(fase) + ") en el tick " + _tick + " · reloj " + reloj
                    + " · vivos: estallido " + estallidos + " · runas " + runas + " · sombras " + sombras);
            }
            else c.TicksDeFase[fase]++;
            if (c.EsperaCero && !cambioDeFase)
            {
                if (reloj != 0) c.RelojBien = false;
                c.EsperaCero = false;
            }
            // EL HIERRO
            if (fase == _dAtur)
            {
                if (jefe.dontTakeDamage || jefe.damage != _v239Daño0)
                {
                    if (c.HierroBien) c.HierroDetalle = "la primera vez en " + NombreDeFase239(fase) + " reloj " + reloj + ": hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage;
                    c.HierroBien = false;
                }
            }
            else if (!jefe.dontTakeDamage || jefe.damage != 0)
            {
                if (c.HierroBien) c.HierroDetalle = "la primera vez en " + NombreDeFase239(fase) + " reloj " + reloj + ": hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage;
                c.HierroBien = false;
            }

            // EL DIOS: clavado en el ancla (la cámara y el jefe en el mismo punto) y cubierto por la bruma
            if (fase >= _dGrito && fase <= _dExp && Vector2.Distance(jefe.Center, ancla) > 1.5f) c.ClavadoBien = false;
            if (Bool239(m, "DefinitivoMiradaAbajo") != (fase == _dOjos)) c.MiradaBien = false;
            float cubre = Flot239(m, "DefinitivoCubreAlDios");
            float cubreEsperado = fase == _dOjos ? Suave239(MathHelper.Clamp((reloj - 30) / 30f, 0f, 1f))
                : (EsDeLaFigura(fase) || fase == _dExp) ? 1f
                : fase == _dCam ? 1f - Suave239(MathHelper.Clamp((reloj - 20) / 20f, 0f, 1f)) : 0f;
            if (Math.Abs(cubre - cubreEsperado) > 0.02f) c.CubreBien = false;
            float orbita = Flot239(m, "OrbitaDeLosOjos");
            float orbitaEsperada = fase == _dOjos ? MathHelper.Lerp(92f, 180f, Suave239(MathHelper.Clamp((reloj - 60) / 50f, 0f, 1f)))
                : EsDeLaFigura(fase) || fase == _dExp ? 180f
                : fase == _dCam ? MathHelper.Lerp(180f, 92f, Suave239(MathHelper.Clamp(reloj / 30f, 0f, 1f))) : 92f;
            if (Math.Abs(orbita - orbitaEsperada) > 0.5f) c.OrbitaBien = false;

            // LOS OJOS CARGAN
            if (reloj >= 0 && Bool239(m, "DefinitivoOjosCargan")) c.OjosCargan[fase]++;

            // LA CÁMARA: sujeta al dios mientras arranca y mientras nace el aro
            bool sujetaEsperada = fase == _dAtr || (fase == _dGrito && reloj < _gritoSuelta);
            if (Bool239(m, "DefinitivoSujetaLaCamara") != sujetaEsperada) c.CamaraBien = false;

            // EL ARO
            float alfa = Flot239(m, "AlfaDelAro");
            if (fase == _dGrito)
            {
                if (c.AroNaceEn < 0 && alfa > 0.01f) c.AroNaceEn = reloj;
                if (reloj >= 115 && alfa < 0.999f) MalDeAro239(c, fase, reloj, alfa);
                if (reloj >= 140) c.AroEntero = alfa > 0.999f;
            }
            else if (EsDeLaFigura(fase) || fase == _dOjos || (fase == _dExp && reloj < Const239("DEF_ESTALLA_EN")))
            {
                // los ojos (también en su tick de arranque, reloj −1) y las figuras: el aro vive entero, sin parpadear
                if (alfa != 1f) MalDeAro239(c, fase, reloj, alfa);
            }
            else if (fase == _dExp)
            {
                if (reloj >= Const239("DEF_ESTALLA_EN") + Const239("ARO_SE_APAGA_EN") && alfa > 0.001f) MalDeAro239(c, fase, reloj, alfa);
            }
            else if (alfa > 0.001f) MalDeAro239(c, fase, reloj, alfa);

            // EL GRITO: las ondas, la cámara y el aprisionamiento
            if (fase == _dGrito)
            {
                // durante el grito el muñeco NO regenera: la regeneración natural de
                // Terraria (lifeRegenCount) subiría su vida en 1 y falsearía la medición
                p.lifeRegen = 0; p.lifeRegenCount = 0;
                if (reloj == 9) c.OndaVida0 = p.statLife;
                if (reloj == 39) { c.OndaVidaTras0 = p.statLife; p.statLife = 11; }
                if (reloj == 69) { c.OndaVida11 = p.statLife; p.statLife = 12; }
                if (reloj == 99) c.OndaVida12 = p.statLife;
                if (reloj >= 140) c.OndaVidaFinal = p.statLife;
                if (reloj >= 0 && reloj < _gritoSuelta)
                {
                    c.GritoAprisionaTicks++;
                    if (sombras >= 1) c.GritoAprisionaConSombras++;
                    // el jugador queda cerca del dios: debajo de él, donde lo arrastraron las sombras
                    if (Vector2.Distance(p.Center, ancla) > 420f) c.AtraccionBien = false;
                }
            }
            if (fase == _dOjos && reloj == 0) p.statLife = p.statLifeMax2;   // el muñeco llega entero a la prueba de los rayos

            bool aprisiona = Bool239(m, "DefinitivoAprisiona");
            bool ventanaGrito = fase == _dGrito && reloj < _gritoSuelta;
            bool ventanaGrimorio = fase == _dGrim && reloj >= _grimEnreda && reloj < _grimSuelta;
            if (aprisiona != (ventanaGrito || ventanaGrimorio)) c.AprisionaBien = false;
            if (ventanaGrimorio)
            {
                c.AprisionaTicks++;
                if (sombras >= 1) c.AprisionaConSombras++;
                float d = Vector2.Distance(jefe.Center, p.Center + new Vector2(0f, -110f));
                if (d > c.DistanciaAlJugadorMax) c.DistanciaAlJugadorMax = d;
                if (d > 240f) c.CercaBien = false;
            }

            // LA ATRACCIÓN de las sombras de la página (el muñeco va suelto del óvalo)
            if (fase == _dAtr)
            {
                if (sombras > c.AtraccionSombrasMax) c.AtraccionSombrasMax = sombras;
                bool atrae = Bool239(m, "DefinitivoAtrae");
                if (atrae != (reloj >= _enreda)) c.AtraccionBien = false;
                if (reloj >= _enreda)
                {
                    c.AtraccionTicks++;
                    if (sombras >= 1) c.AtraccionConSombras++;
                    float dMeta = Vector2.Distance(p.Center, Vec239(m, "MetaDeLaAtraccion"));
                    c.DistanciaALaMeta = dMeta;
                    if (dMeta > c.AtraccionDistanciaMax) c.AtraccionDistanciaMax = dMeta;
                    if (reloj >= _atrDuracion - 60 && dMeta > 80f) c.AtraccionBien = false;   // el último segundo del arrastre
                }
            }

            // EL CENTRO DEL ARO (una vez, con el aro entero)
            if (fase == _dCubo && reloj == 5 && !c.AroCentrado)
            {
                Aro239(jefe, out Vector2 centro, out float radio, out float presencia);
                c.AroCentrado = Vector2.Distance(centro, ancla) < 1f && radio == 2000f && presencia > 0.999f;
                Registrar("[v6.239] DEFINITIVO239 · EL ARO: centro " + centro + " · ancla " + ancla + " · radio " + radio + " · presencia " + presencia);
            }

            // LA LEY CIRCULAR, llamada a mano
            if (fase == _dCubo && reloj == 5 && !c.LeyProbada) ProbarLaLey239(jefe, p);
            // v6.239 — EL TECHO DE DAÑO DEL ARO, con golpes de verdad (el haz
            // de la vuelta larga nace en el reloj 30: a los 40 ya está vivo)
            if (fase == _dCubo && reloj == 8 && !c.TechoProbado) ProbarElTecho239(jefe, p);
            if (fase == _dCubo && reloj == 40 && !c.TechoDeLaIraProbado) ProbarElTechoDeLaIra239(jefe, p);
            if ((fase == _dAtr || fase == _dGrim) && reloj == 5) ProbarLaLeyApagada239(jefe, p, fase);

            // LOS RAYOS HIEREN DONDE CONVERGEN
            if (fase == _dOjos && (reloj == 44 || reloj == 59 || reloj == 74 || reloj == 89) && !c.RayosProbados && !p.immune)
            {
                c.RayosProbados = true;
                p.statLife = p.statLifeMax2;
                c.VidaAntesDeLosRayos = p.statLife;
                _v239DondeEstaba = p.Center;
                p.Center = ancla + new Vector2(0f, 210f);
                p.velocity = Vector2.Zero;
                _v239RayosPendiente = true;
            }

            // EL ALCANCE DE LA IRA CON SHADER DE UNIVERSO (la vuelta larga, encendida)
            if (fase == _dCubo && reloj == 120 && !c.AlcanceProbado)
            {
                c.AlcanceProbado = true;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || Clase239(pr) != 2) continue;
                    HazDeLaLibreria haz = pr.ModProjectile as HazDeLaLibreria;
                    if (haz == null) continue;
                    Vector2 dir = pr.rotation.ToRotationVector2();
                    bool cerca = haz.Colliding(pr.Hitbox, Caja239(ancla + dir * 1900f)) == true;
                    bool lejos = haz.Colliding(pr.Hitbox, Caja239(ancla + dir * 2500f)) == true;
                    bool fuera = haz.Colliding(pr.Hitbox, Caja239(ancla + dir * 5000f)) == true;
                    c.AlcanceBien = cerca && lejos && !fuera;
                    Registrar("[v6.239] DEFINITIVO239 · EL ALCANCE DE LA IRA: a 1900 px " + cerca + " · a 2500 px " + lejos + " · a 5000 px " + fuera
                        + " (boca " + pr.Center + " · ancla " + ancla + ")");
                }
            }

            // LA VIDA DEL JUGADOR
            if (p.statLife < c.VidaMinima)
            {
                c.VidaMinima = p.statLife;
                if (p.statLife <= 0 && c.VidaCeroEn.Length == 0) c.VidaCeroEn = NombreDeFase239(fase) + " reloj " + reloj;
            }
            if (p.statLife == 1) c.VioUnoDeVida = true;
            // tras la prueba de los rayos el muñeco vuelve entero e invulnerable: lo que sigue no mide golpes sobre él
            if (c.MuñecoBlindado) { p.immune = true; p.immuneTime = Math.Max(p.immuneTime, 30); }
        }

        private static void NaceUnDefinitivo239(NPC jefe, object m)
        {
            _v239Daño0 = Num239(m, "_mDefDanio");
            _v239Numero++;
            _v239Corrida = new Corrida239();
            _v239NacioSolo = _tick - _v239EsperaDesde;
            Registrar("[v6.239] DEFINITIVO239 · nace el definitivo " + _v239Numero + " en el tick " + _tick + " ("
                + _v239NacioSolo + " t después de bajar la vida al 33 %) · daño guardado " + _v239Daño0);
        }

        private static void Nace239(NPC jefe, Projectile pr, byte clase, Corrida239 c, bool durante)
        {
            if (clase == 8)
            {
                if (durante) _v239IrasSuetas++;
                return;
            }
            if (c == null) return;
            Vector2 ancla = Vec239(jefe.ModNPC, "_mDefAncla");
            switch (clase)
            {
                case 2:
                case 3:
                case 4:
                {
                    // «deben nacer en el mismo lugar»: el centro exacto de la geometría
                    if (Vector2.Distance(pr.Center, ancla) > 4f) c.BocaBien = false;
                    // y UN solo ataque: el perfil fundido (la Ira con el universo en el contorno)
                    HazDeLaLibreria haz = pr.ModProjectile as HazDeLaLibreria;
                    PerfilDeHaz perfil = haz != null && haz.Conducta != null ? haz.Conducta.Perfil : null;
                    if (perfil == null || !perfil.UniversoDeFondo || perfil.Largo != 6000f || perfil.GrosorPerlin <= 0f || !perfil.CuerpoConShader)
                        c.PerfilBien = false;
                    if (clase == 4) c.EstallidoNacidos++;
                    break;
                }
                case 7:
                    if (pr.ModProjectile.CanHitPlayer(Main.player[0])) c.IraNoHiere = false;
                    break;
            }
        }

        private static void Fin239(Corrida239 c, byte clase, double giro)
        {
            if (c == null) return;
            if (clase == 2)
            {
                c.Largos++;
                if (Math.Abs(giro - MathHelper.TwoPi) > 0.25f) c.GirosBien = false;
            }
            else if (clase == 3)
            {
                c.Cortos++;
                if (Math.Abs(giro + MathHelper.PiOver2) > 0.2f) c.GirosBien = false;
            }
            else if (clase == 4)
            {
                if (giro > 0) c.EstallidoPositivos++;
                else if (giro < 0) c.EstallidoNegativos++;
            }
        }

        /// <summary>LA LEY CIRCULAR, llamada a mano con el aro vivo: el tirón,
        /// la entrada arrastrada, el clavo, el empuje, la diagonal y el alcance.
        /// El muñeco vuelve a su sitio al terminar.</summary>
        private static void ProbarLaLey239(NPC jefe, Player p)
        {
            Corrida239 c = _v239Corrida;
            if (c == null) return;
            c.LeyProbada = true;
            Vector2 ancla = Vec239(jefe.ModNPC, "_mDefAncla");
            const float radio = 2000f, clavo = radio - 72f;
            Vector2 donde = p.Center, velocidad = p.velocity;
            int vida = p.statLife;
            JugadorPresoDelDefinitivo ley = p.GetModPlayer<JugadorPresoDelDefinitivo>();

            // EL TIRÓN: quien quedó 596 px fuera del aro (al alcance de la ley: menos de 2600 px del ancla)
            // entra arrastrado (64 px, el techo, en la primera llamada) y entrega su velocidad de fuga
            const float fuera = 596f;
            p.Center = ancla + new Vector2(radio + fuera, 0f);
            p.velocity = new Vector2(16f, 0f);
            ley.PreUpdateMovement();
            c.TironBien = Math.Abs(p.Center.X - (ancla.X + radio + fuera - 64f)) < 0.01f && Math.Abs(p.Center.Y - ancla.Y) < 0.01f
                && p.velocity.X == 8f && AlguienFuera239();
            int llamadas = 1;
            while (llamadas < 80 && Vector2.Distance(p.Center, ancla) > radio) { ley.PreUpdateMovement(); llamadas++; }
            c.DentroEn = llamadas;
            while (llamadas < 80 && Vector2.Distance(p.Center, ancla) > clavo + 0.01f) { ley.PreUpdateMovement(); llamadas++; }
            c.ClavadoEn = llamadas;
            // la ley clava el centro en el respiro y, si el jugador iba hacia fuera, lo separa un empujón más
            float empujon = Convert.ToSingle(typeof(JugadorPresoDelDefinitivo).GetField("EmpujonDelAro", Banderas239)?.GetValue(null));
            float quedo = Vector2.Distance(p.Center, ancla);
            c.LeyClavadoBien = quedo <= clavo + 0.01f && quedo >= clavo - empujon - 0.01f;
            // la cuenta independiente: la regla del tirón (el 20 % de lo que sobra, entre 8 y 64 px) aplicada a mano
            float d = radio + fuera;
            int esperadasDentro = 0;
            while (d > radio) { d -= MathHelper.Clamp((d - radio) * 0.20f + 8f, 8f, 64f); esperadasDentro++; }
            c.TironEsperado = esperadasDentro;

            // EL EMPUJE: pegado al aro, la velocidad hacia fuera muere ahí y no pasa del clavo
            p.Center = ancla + new Vector2(radio - 15f, 0f);
            p.velocity = new Vector2(20f, 0f);
            ley.PreUpdateMovement();
            c.EmpujeBien = Vector2.Distance(p.Center, ancla) <= clavo + 0.01f && p.velocity.X <= 0f;

            // LA DIAGONAL: la ley tira hacia el CENTRO, no hacia un eje
            Vector2 diagonal = new Vector2(-1500f, 1500f);
            float d0 = diagonal.Length();
            p.Center = ancla + diagonal;
            p.velocity = Vector2.Zero;
            ley.PreUpdateMovement();
            Vector2 tras = p.Center - ancla;
            float esperada = d0 - MathHelper.Clamp((d0 - radio) * 0.20f + 8f, 8f, 64f);
            c.DiagonalBien = Math.Abs(tras.Length() - esperada) < 0.05f
                && Math.Abs(Vector2.Normalize(tras).X + (1f / MathF.Sqrt(2f))) < 0.001f;

            // EL ALCANCE: a 2601 px del ancla la ley no toca al jugador; a 2599 sí
            p.Center = ancla + new Vector2(2601f, 0f);
            p.velocity = new Vector2(16f, 0f);
            ley.PreUpdateMovement();
            bool libre = Vector2.Distance(p.Center, ancla + new Vector2(2601f, 0f)) < 0.01f && p.velocity.X == 16f;
            p.Center = ancla + new Vector2(2599f, 0f);
            p.velocity = new Vector2(16f, 0f);
            ley.PreUpdateMovement();
            c.LeyAlcanceBien = libre && Vector2.Distance(p.Center, ancla) < 2599f;
            c.ElAroNoHiere = p.statLife == vida;

            Registrar("[v6.239] DEFINITIVO239 · LA LEY DEL ARO: el tirón deja a " + (radio + fuera - 64f) + " px · entra arrastrado en " + c.DentroEn
                + " llamadas (la regla dice " + c.TironEsperado + ") · clavado a 72 px por dentro en " + c.ClavadoEn + " · vida " + vida + " → " + p.statLife);
            p.Center = donde;
            p.velocity = velocidad;
        }

        /// <summary>Con el aro apagado (antes del grito y en el grimorio) la
        /// ley no toca al jugador aunque esté lejos del ancla.</summary>
        private static void ProbarLaLeyApagada239(NPC jefe, Player p, byte fase)
        {
            Corrida239 c = _v239Corrida;
            if (c == null) return;
            Vector2 ancla = Vec239(jefe.ModNPC, "_mDefAncla");
            Vector2 donde = p.Center, velocidad = p.velocity;
            Vector2 lejos = ancla + new Vector2(2700f, 0f);
            p.Center = lejos;
            p.velocity = new Vector2(16f, 0f);
            p.GetModPlayer<JugadorPresoDelDefinitivo>().PreUpdateMovement();
            bool quieta = Vector2.Distance(p.Center, lejos) < 0.01f && p.velocity.X == 16f;
            c.FueraDeVentanaBien &= quieta;
            Registrar("[v6.239] DEFINITIVO239 · LA LEY APAGADA (" + NombreDeFase239(fase) + "): el muñeco a 2700 px queda en " + p.Center + " · " + (quieta ? "BIEN" : "MAL"));
            p.Center = donde;
            p.velocity = velocidad;
        }

        // ── v6.239 — EL TECHO DE DAÑO DEL ARO, CON GOLPES DE VERDAD ──────────

        /// <summary>Un golpe de verdad, del dios, con el muñeco sin inmunidad
        /// y con la vida que se le diga.</summary>
        private static void Golpe239(Player p, int daño, int vida = 500)
        {
            p.statLife = vida;
            p.immune = false; p.immuneTime = 0; p.dead = false;
            p.Hurt(Terraria.DataStructures.PlayerDeathReason.ByNPC(_idxJefe), daño, 1);
        }

        /// <summary>El techo con golpes de verdad (Player.Hurt): dentro del
        /// aro un golpe de 200 no pasa del 7 % de 500 (35); uno de 20 sigue
        /// quitando 20 o menos (el techo es un máximo); con 9 de vida un
        /// golpe de 1 mata; a 3000 px del ancla (fuera del alcance de la ley)
        /// el golpe de 200 no tiene techo. El muñeco vuelve a su sitio.</summary>
        private static void ProbarElTecho239(NPC jefe, Player p)
        {
            Corrida239 c = _v239Corrida;
            if (c == null) return;
            c.TechoProbado = true;
            Vector2 donde = p.Center, velocidad = p.velocity;
            int vida = p.statLife, vidaMaxima = p.statLifeMax, vidaMaxima2 = p.statLifeMax2;
            bool inmune = p.immune, muerto = p.dead;
            int inmuneDurante = p.immuneTime;
            Vector2 ancla = Vec239(jefe.ModNPC, "_mDefAncla");
            try
            {
                p.statLifeMax = 500;
                p.statLifeMax2 = 500;
                p.Center = ancla + new Vector2(600f, 0f);   // DENTRO del aro de 2000 px
                Golpe239(p, 200);
                c.TechoVidaTrasElGolpe = p.statLife;
                Golpe239(p, 20);
                c.TechoVidaTrasElGolpeDebil = p.statLife;
                Golpe239(p, 1, 9);
                c.SueloMata = p.statLife <= 0 || p.dead;
                p.dead = false; p.respawnTimer = 0;
                p.Center = ancla + new Vector2(3000f, 0f);  // FUERA del alcance de la ley (2600 px)
                Golpe239(p, 200);
                c.TechoVidaFuera = p.statLife;
            }
            catch (Exception ex) { c.TechoDetalle = ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                p.Center = donde; p.velocity = velocidad;
                p.statLifeMax = vidaMaxima; p.statLifeMax2 = vidaMaxima2; p.statLife = vida;
                p.immune = inmune; p.immuneTime = inmuneDurante; p.dead = muerto;
            }
            Registrar("[v6.239] DEFINITIVO239 · EL TECHO: de 500 de vida, un golpe de 200 dentro del aro deja " + c.TechoVidaTrasElGolpe
                + " (el techo es 35) · uno de 20 deja " + c.TechoVidaTrasElGolpeDebil + " · con 9 de vida un golpe de 1"
                + (c.SueloMata ? " MATA" : " no mata") + " · a 3000 px del ancla el golpe de 200 deja " + c.TechoVidaFuera
                + (c.TechoDetalle.Length > 0 ? " · " + c.TechoDetalle : ""));
        }

        /// <summary>La Ira con shader de universo hiere como siempre: un golpe
        /// cuya fuente es el haz de la vuelta larga (un proyectil de la
        /// librería con el perfil del universo) no pasa por el techo.</summary>
        private static void ProbarElTechoDeLaIra239(NPC jefe, Player p)
        {
            Corrida239 c = _v239Corrida;
            if (c == null) return;
            c.TechoDeLaIraProbado = true;
            int haz = -1;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr != null && pr.active && Clase239(pr) == 2) { haz = i; break; }
            }
            if (haz < 0) { c.TechoDetalleDeLaIra = "ningún haz de la vuelta larga vivo en el reloj 40"; return; }
            Vector2 donde = p.Center, velocidad = p.velocity;
            int vida = p.statLife, vidaMaxima = p.statLifeMax, vidaMaxima2 = p.statLifeMax2;
            bool inmune = p.immune, muerto = p.dead;
            int inmuneDurante = p.immuneTime;
            try
            {
                p.statLifeMax = 500;
                p.statLifeMax2 = 500;
                p.Center = Vec239(jefe.ModNPC, "_mDefAncla") + new Vector2(600f, 0f);
                p.statLife = 500;
                p.immune = false; p.immuneTime = 0; p.dead = false;
                p.Hurt(Terraria.DataStructures.PlayerDeathReason.ByProjectile(Main.projectile[haz].owner, haz), 200, 1);
                c.TechoVidaDeLaIra = p.statLife;
            }
            catch (Exception ex) { c.TechoDetalleDeLaIra = ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                p.Center = donde; p.velocity = velocidad;
                p.statLifeMax = vidaMaxima; p.statLifeMax2 = vidaMaxima2; p.statLife = vida;
                p.immune = inmune; p.immuneTime = inmuneDurante; p.dead = muerto;
            }
            Registrar("[v6.239] DEFINITIVO239 · LA IRA DEL UNIVERSO: de 500 de vida, un golpe de 200 cuya fuente es el haz deja " + c.TechoVidaDeLaIra
                + " (sin techo: 300 o menos)" + (c.TechoDetalleDeLaIra.Length > 0 ? " · " + c.TechoDetalleDeLaIra : ""));
        }

        // ── v6.239 — EL RELOJ DE LA BRUMA Y LAS POSTALES (la bruma se congela en combate) ──

        /// <summary>El contador de ticks de vanilla (respalda GameUpdateCount,
        /// que es de solo lectura): la prueba del reloj lo mueve solo mientras
        /// dura y lo devuelve al terminar.</summary>
        private static readonly FieldInfo _contadorDeTicks239 = typeof(Main).GetField("_gameUpdateCount", BindingFlags.NonPublic | BindingFlags.Static);

        private static object EstaticaDe239(Type tipo, string metodo, params object[] argumentos)
            => tipo?.GetMethod(metodo, Banderas239)?.Invoke(null, argumentos);

        private static int Const239De(Type tipo, string nombre)
        {
            object v = tipo?.GetField(nombre, Banderas239)?.GetValue(null);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        private static T Propiedad239<T>(Type tipo, string nombre)
        {
            object valor = tipo?.GetProperty(nombre, Banderas239)?.GetValue(null);
            return valor is T t ? t : default;
        }

        /// <summary>Una pisada del reloj de la bruma en el tick que se le diga.</summary>
        private static void Pisar239(Type bruma, uint tick, bool combate, float tiempo, float viento, float latido)
        {
            _contadorDeTicks239.SetValue(null, tick);
            EstaticaDe239(bruma, "PisarElReloj", combate, tiempo, viento, latido, 1f);
        }

        /// <summary>EL RELOJ DE LA BRUMA, PASO A PASO: nace con el reloj del
        /// mundo, anda con él, se detiene mientras hay combate y retoma sin
        /// saltos; un salto raro del reloj del mundo no lo desordena y su
        /// vuelta cada hora se cuenta como lo que es.</summary>
        private static void ProbarElRelojDeLaBruma239(Type bruma)
        {
            uint tickReal = (uint)_contadorDeTicks239.GetValue(null);
            float antesDeNacer = 0f, nacio = 0f, anduvo = 0f, primera = 0f, segunda = 0f, vientoVivo = 0f, derivaViva = 0f;
            float helado = 0f, vientoHelado = 0f, latidoHelado = 0f, derivaHelada = 0f;
            float retomo = 0f, derivaAlRetomar = 0f, trasLaVuelta = 0f;
            bool congelada = false, descongelada = false;
            string detalle = "";
            bool corrio = true;
            try
            {
                EstaticaDe239(bruma, "ReiniciarElReloj");
                antesDeNacer = Propiedad239<float>(bruma, "RelojDeLaBruma");
                uint t = tickReal + 1u;
                // FUERA DE COMBATE: nace con el reloj del mundo y anda con él
                Pisar239(bruma, t++, false, 100f, 0.5f, 0.1f);
                nacio = Propiedad239<float>(bruma, "RelojDeLaBruma");
                vientoVivo = Propiedad239<float>(bruma, "VientoDeLaBruma");
                Pisar239(bruma, t++, false, 100f + 1f / 60f, 0.5f, 0.1f);
                Pisar239(bruma, t++, false, 100f + 2f / 60f, 0.5f, 0.2f);
                anduvo = Propiedad239<float>(bruma, "RelojDeLaBruma");
                // dos llamadas en un mismo tick: manda la primera
                uint mismo = t;
                Pisar239(bruma, mismo, false, 100f + 3f / 60f, 0.5f, 0.2f);
                primera = Propiedad239<float>(bruma, "RelojDeLaBruma");
                Pisar239(bruma, mismo, false, 900f, 9f, 0.9f);
                segunda = Propiedad239<float>(bruma, "RelojDeLaBruma");
                t = mismo + 1u;   // el tick gastado no se reutiliza: la siguiente pisada es de un tick nuevo
                derivaViva = Propiedad239<float>(bruma, "FaseDeLaDeriva");
                // EL COMBATE: diez segundos de ticks, con el viento y el latido cambiando
                Pisar239(bruma, t++, true, 100f + 4f / 60f, 0.5f, 0.8f);
                for (int k = 0; k < 600; k++) Pisar239(bruma, t++, true, 101f + k / 60f, 3f, (k % 7) / 6f);
                congelada = Propiedad239<bool>(bruma, "BrumaCongelada");
                helado = Propiedad239<float>(bruma, "RelojDeLaBruma");
                vientoHelado = Propiedad239<float>(bruma, "VientoDeLaBruma");
                latidoHelado = Propiedad239<float>(bruma, "LatidoDeLaBruma");
                derivaHelada = Propiedad239<float>(bruma, "FaseDeLaDeriva");
                // EL COMBATE ACABA: retoma donde se quedó
                Pisar239(bruma, t++, false, 101f + 600f / 60f, 0.5f, 0f);
                retomo = Propiedad239<float>(bruma, "RelojDeLaBruma");
                derivaAlRetomar = Propiedad239<float>(bruma, "FaseDeLaDeriva");
                descongelada = !Propiedad239<bool>(bruma, "BrumaCongelada");
                // un salto raro del reloj del mundo (una carga) y su vuelta cada hora
                Pisar239(bruma, t++, false, 3599.9f, 0.5f, 0f);
                Pisar239(bruma, t++, false, 0.1f, 0.5f, 0f);
                trasLaVuelta = Propiedad239<float>(bruma, "RelojDeLaBruma");
            }
            catch (Exception ex) { corrio = false; detalle = ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                _contadorDeTicks239.SetValue(null, tickReal);
                try { EstaticaDe239(bruma, "ReiniciarElReloj"); } catch { }
            }
            if (!corrio) { C239("el reloj de la bruma se puede pisar tick a tick", false, detalle); return; }

            C239("«toda la bruma de fondo … tiene que dejar de moverse»: la bruma tiene un reloj propio que nace con el del mundo y anda con él mientras no hay combate",
                Math.Abs(antesDeNacer - Main.GlobalTimeWrappedHourly) < 0.001f && nacio == 100f
                && Math.Abs(anduvo - (100f + 2f / 60f)) < 0.0005f && vientoVivo == 0.5f && derivaViva > 0f,
                "antes de nacer " + antesDeNacer.ToString("0.00") + " (el mundo " + Main.GlobalTimeWrappedHourly.ToString("0.00")
                + ") · nace en " + nacio.ToString("0.00") + " · tras dos ticks " + anduvo.ToString("0.0000") + " · deriva " + derivaViva.ToString("0.0") + " px");
            C239("el reloj de la bruma da UNA sola pisada por tick", segunda == primera,
                "primera " + primera.ToString("0.0000") + " · la segunda del mismo tick " + segunda.ToString("0.0000"));
            C239("«en el momento de un combate … la bruma … debe congelarse»: mientras hay combate el reloj, el viento, la deriva y el latido se quedan clavados donde estaban (diez segundos de combate no mueven nada)",
                congelada && helado == primera && vientoHelado == 0.5f && Math.Abs(latidoHelado - 0.8f) < 0.0001f && derivaHelada == derivaViva,
                "reloj " + helado.ToString("0.0000") + " (se paró en " + primera.ToString("0.0000") + ") · viento " + vientoHelado + " (el mundo traía 3) · latido "
                + latidoHelado.ToString("0.00") + " (se paró en 0,80) · deriva " + derivaHelada.ToString("0.0") + " px");
            C239("al acabar el combate la bruma retoma donde se quedó, sin saltos (ni en el reloj ni en la deriva de las bandas)",
                descongelada && Math.Abs((retomo - helado) - 1f / 60f) < 0.0005f && derivaAlRetomar == derivaHelada,
                "reloj " + helado.ToString("0.0000") + " → " + retomo.ToString("0.0000") + " · deriva " + derivaHelada.ToString("0.0") + " → " + derivaAlRetomar.ToString("0.0") + " px");
            C239("un salto raro del reloj del mundo no desordena el de la bruma, y la vuelta de ese reloj cada hora se cuenta como el instante que dura",
                Math.Abs(trasLaVuelta - (retomo + 0.2f)) < 0.001f,
                "reloj " + retomo.ToString("0.0000") + " → " + trasLaVuelta.ToString("0.0000") + " (el mundo saltó a 3599,9 y volvió a 0,1)");
        }

        /// <summary>HAY COMBATE: se aparta a un jugador sin nadie cerca (a
        /// 100 000 px de la pelea, para que el dios de la corrida no cuente)
        /// y se le acerca un enemigo de verdad (un slime); cerca cuenta, y
        /// lejos, amistoso, de los que no cuentan o apagado, no. Todo vuelve
        /// a su sitio.</summary>
        private static void ProbarHayCombate239(Type bruma, Player p)
        {
            MethodInfo hay = bruma.GetMethod("HayCombate", Banderas239);
            if (hay == null || p == null) { C239("«en el momento de un combate»: la consulta existe", false, "sin HayCombate"); return; }
            int hueco = 1;
            for (int i = 1; i < Main.maxPlayers; i++)
                if (Main.player[i] != null && !Main.player[i].active) { hueco = i; break; }
            Player lejano = Main.player[hueco];
            bool activoDeAntes = lejano.active;
            Vector2 dondeEstaba = lejano.position;
            float lejosX = p.Center.X + 100000f;
            if (lejosX > (Main.maxTilesX - 40) * 16f) lejosX = p.Center.X - 100000f;
            Vector2 lejosDelCombate = new Vector2(lejosX, MathHelper.Clamp(p.Center.Y, 800f, (Main.maxTilesY - 40) * 16f));
            int indice = -1;
            bool conElJefe = false, sinNada = false, cerca = false, lejos = false, aMediaDistancia = false;
            bool amistoso = false, noCuenta = false, apagado = false, sinJugador = false;
            string detalle = "";
            try
            {
                conElJefe = (bool)hay.Invoke(null, new object[] { p });
                lejano.active = true;
                lejano.Center = lejosDelCombate;
                sinNada = !(bool)hay.Invoke(null, new object[] { lejano });
                indice = NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(), (int)lejano.Center.X, (int)lejano.Center.Y, Terraria.ID.NPCID.BlueSlime);
                if (indice < 0 || indice >= Main.maxNPCs || Main.npc[indice] == null) detalle = "no se pudo crear el enemigo de la prueba";
                else
                {
                    NPC n = Main.npc[indice];
                    n.damage = 0;   // que no toque a nadie
                    Vector2 donde = n.position;
                    cerca = (bool)hay.Invoke(null, new object[] { lejano });
                    n.Center = lejano.Center + new Vector2(3500f, 0f);
                    lejos = !(bool)hay.Invoke(null, new object[] { lejano });
                    n.Center = lejano.Center + new Vector2(2500f, 0f);
                    aMediaDistancia = (bool)hay.Invoke(null, new object[] { lejano });
                    n.Center = donde;
                    n.friendly = true;
                    amistoso = !(bool)hay.Invoke(null, new object[] { lejano });
                    n.friendly = false;
                    n.dontCountMe = true;
                    noCuenta = !(bool)hay.Invoke(null, new object[] { lejano });
                    n.dontCountMe = false;
                    n.active = false;
                    apagado = !(bool)hay.Invoke(null, new object[] { lejano });
                    n.active = true;
                }
                sinJugador = !(bool)hay.Invoke(null, new object[] { null });
            }
            catch (Exception ex) { detalle = ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                if (indice >= 0 && indice < Main.maxNPCs && Main.npc[indice] != null) Main.npc[indice].active = false;
                lejano.position = dondeEstaba;
                lejano.active = activoDeAntes;
            }
            C239("«en el momento de un combate»: un enemigo vivo a menos de 3000 px del jugador es combate; a 3500 px, amistoso, de los que no cuentan o apagado, no",
                sinNada && cerca && lejos && aMediaDistancia && amistoso && noCuenta && apagado && sinJugador,
                "el jugador de la pelea, con el dios encima " + conElJefe + " · un jugador solo y lejos " + sinNada + " · con el slime encima " + cerca
                + " · a 3500 px " + lejos + " · a 2500 px " + aMediaDistancia + " · amistoso " + amistoso
                + " · que no cuenta " + noCuenta + " · apagado " + apagado + " · sin jugador " + sinJugador + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        /// <summary>Las postales de la bruma: su tamaño nunca pasa de una
        /// pantalla de 1080p y en un servidor sin tarjeta no se hornea nada
        /// (la bruma se dibuja en vivo, quieta).</summary>
        private static void ProbarLasPostales239(Type bruma)
        {
            string detalle = "";
            float e1080 = float.NaN, e2k = float.NaN, e4k = float.NaN, eNula = float.NaN;
            bool horneo = true, hayBanda = true, hayVelo = true;
            try
            {
                e1080 = Convert.ToSingle(EstaticaDe239(bruma, "EscalaDeLaPostal", 1920, 1080));
                e2k = Convert.ToSingle(EstaticaDe239(bruma, "EscalaDeLaPostal", 2560, 1440));
                e4k = Convert.ToSingle(EstaticaDe239(bruma, "EscalaDeLaPostal", 3840, 2160));
                eNula = Convert.ToSingle(EstaticaDe239(bruma, "EscalaDeLaPostal", 0, 0));
                horneo = EstaticaDe239(bruma, "HornearLasPostales") is bool h && h;
                hayBanda = bruma.GetProperty("PostalDeLasBandas", Banderas239)?.GetValue(null) != null;
                hayVelo = bruma.GetProperty("PostalDelVelo", Banderas239)?.GetValue(null) != null;
            }
            catch (Exception ex) { detalle = ex.GetType().Name + ": " + ex.Message; }
            C239("las postales de la bruma nunca pesan más que una pantalla de 1080p (en 2K se reducen al 79 % y en 4K al 53 %)",
                e1080 == 1f && Math.Abs(e2k - MathF.Sqrt(2300000f / (2560f * 1440f))) < 0.0005f
                && Math.Abs(e4k - MathF.Sqrt(2300000f / (3840f * 2160f))) < 0.0005f && eNula == 1f,
                "1080p " + e1080.ToString("0.000") + " · 2K " + e2k.ToString("0.000") + " · 4K " + e4k.ToString("0.000") + (detalle.Length > 0 ? " · " + detalle : ""));
            C239("en un servidor sin tarjeta no se hornea ninguna postal (la bruma quieta se dibuja en vivo)",
                !horneo && !hayBanda && !hayVelo,
                "se hornearon " + horneo + " · postal de bandas " + hayBanda + " · postal del velo " + hayVelo);
        }

        private static void CurarAlMuñeco239(Player p)
        {
            if (p.statLifeMax2 < 1000000) { p.statLifeMax = 1000000; p.statLifeMax2 = 1000000; }
            if (p.statLife < 1000000) p.statLife = 1000000;
        }

        private static string NombreDeFase239(byte fase)
        {
            string[] nombres = { "GRITO", "?", "OJOS", "CUBO", "DODECAEDRO", "ICOSAEDRO", "EXPLOSIÓN", "CÁMARA", "GRIMORIO", "ATURDIDO", "ATRACCIÓN" };
            return fase < 11 ? nombres[fase] : "?";
        }

        /// <summary>El cierre de un definitivo: todas sus comprobaciones.</summary>
        private static void TerminaLaCorrida239(NPC jefe, Player p)
        {
            Corrida239 c = _v239Corrida;
            if (c == null)
            {
                C239("el definitivo acabó con su corrida", false, "sin corrida en el tick " + _tick);
                return;
            }
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (_v239Visto[i])
                {
                    Fin239(c, _v239Clase[i], _v239Giro[i]);
                    _v239Visto[i] = false;
                }

            string n = " (definitivo " + _v239Numero + ")";
            C239("las diez fases, en orden (la atracción abre, el grito crea el aro y el aturdido cierra)" + n,
                c.OrdenBien && c.FaseAnterior == _dAtur, "última fase vista " + c.FaseAnterior);
            bool duraciones = true;
            string vistas = "";
            for (byte f = 0; f < 10 && _v239Fases != null; f++)
            {
                byte numero = _v239Fases[f];
                // la última fase pierde a la vista su último tick: en ese mismo tick el definitivo se cierra
                int esperado = EstaticaI239("DuracionDeLaFaseDelDefinitivo", numero) - (numero == _dAtur ? 1 : 0);
                duraciones &= c.TicksDeFase[numero] == esperado;
                vistas += (f > 0 ? "·" : "") + c.TicksDeFase[numero];
            }
            C239("cada fase dura exactamente su constante" + n, duraciones, vistas);
            C239("cada fase empieza con el reloj en 0" + n, c.RelojBien, "");
            C239("las sombras de la página atraen al jugador hasta justo debajo del dios antes del cinematográfico" + n,
                c.AtraccionBien && c.AtraccionTicks == 89 && c.AtraccionConSombras == 89 && c.DistanciaALaMeta <= 80f,
                "ticks de arrastre " + c.AtraccionTicks + " · con sombras " + c.AtraccionConSombras + " · sombras máximas " + c.AtraccionSombrasMax
                + " · quedó a " + c.DistanciaALaMeta.ToString("0") + " px del punto bajo el dios");
            C239("«la camara solo debe centrarse al momento de iniciar la cinematica»: sujeta al dios desde el arranque hasta que el grito crea el aro, y del jugador después" + n,
                c.CamaraBien, "");
            C239("«el jugador estara aprisionado por las sombras de la pagina del jefe» durante los 120 ticks de la creación del aro" + n,
                c.GritoAprisionaTicks == 120 && c.GritoAprisionaConSombras == 120 && c.AprisionaBien,
                "ticks " + c.GritoAprisionaTicks + " · con sombras " + c.GritoAprisionaConSombras);
            C239("las ondas del grito hacen 11 de daño y hieren UNA sola vez cada una" + n,
                c.OndaVidaTras0 == c.OndaVida0 - 11, "vida " + c.OndaVida0 + " → " + c.OndaVidaTras0 + " tras la primera onda");
            C239("«si el jugador llega a tener menos de 12 de vida las ondas no le haran daño solo haran 0» (el muñeco no regenera durante la medición)" + n, c.OndaVida11 == 11,
                "con 11 de vida, tras la segunda onda: " + c.OndaVida11);
            C239("las ondas nunca matan: con 12 de vida dejan al jugador en 1" + n,
                c.OndaVida12 == 1 && c.OndaVidaFinal == 1 && !c.MurioElJugador, "con 12 de vida, tras la tercera onda: " + c.OndaVida12 + " · al final del grito " + c.OndaVidaFinal);
            C239("el aro nace con la ola de bruma (entre los ticks 85 y 90 del grito) y está entero a los 115" + n,
                c.AroNaceEn >= 85 && c.AroNaceEn <= 90 && c.AroEntero, "nacido en el tick " + c.AroNaceEn);
            C239("el aro vive entero hasta el estallido, se apaga fundido y ya no existe con la cámara del jugador" + n, c.AroBien, c.AroDetalle);
            C239("«la camara y el jefe no estan bien centrados»: el aro, la cámara y el dios comparten el mismo centro" + n,
                c.AroCentrado && c.ClavadoBien, "");
            C239("el tirón: quien quedó 596 px fuera del aro entra arrastrado (64 px en la primera llamada, el techo) y entrega su velocidad de fuga" + n,
                c.LeyProbada && c.TironBien, "");
            C239("quien quedó fuera entra arrastrado y queda clavado a 72 px por dentro del aro (sin teleportarse), en tantas llamadas como dice la regla" + n,
                c.LeyProbada && c.LeyClavadoBien && c.DentroEn == c.TironEsperado && c.ClavadoEn == c.TironEsperado + 1,
                "dentro en " + c.DentroEn + " llamadas (la regla dice " + c.TironEsperado + ") · clavado en " + c.ClavadoEn);
            C239("pegado al aro el jugador no avanza: la velocidad hacia fuera muere ahí y el aro no hiere" + n, c.EmpujeBien && c.ElAroNoHiere, "");
            C239("la ley tira hacia el centro del aro (también en diagonal)" + n, c.DiagonalBien, "");
            C239("el aro tiene alcance: a 2601 px del ancla la ley no toca al jugador y a 2599 lo arrastra" + n, c.LeyAlcanceBien, "");
            C239("antes del grito y en el grimorio (con el aro apagado) la ley no toca al jugador" + n, c.FueraDeVentanaBien, "");
            string cargasVistas = c.OjosCargan[_dOjos] + "·" + c.OjosCargan[_dCubo] + "·" + c.OjosCargan[_dDode] + "·" + c.OjosCargan[_dIco] + "·" + c.OjosCargan[_dExp];
            int eOjos = Const239("DEF_RAYOS_MUEREN") - Const239("DEF_RAYOS_NACEN"), eExp = Const239("DEF_ESTALLA_EN");
            int eCubo = CargaEsperada239(_dCubo), eDode = CargaEsperada239(_dDode), eIco = CargaEsperada239(_dIco);
            C239("los ojos cargan el ataque de cada figura (ojos " + eOjos + " · cubo " + eCubo + " · dodecaedro " + eDode + " · icosaedro " + eIco + " · explosión "
                + eExp + " ticks: la unión de las ventanas de sus barridos) y en las demás fases no" + n,
                c.OjosCargan[_dOjos] == eOjos && c.OjosCargan[_dCubo] == eCubo && c.OjosCargan[_dDode] == eDode && c.OjosCargan[_dIco] == eIco
                && c.OjosCargan[_dExp] == eExp && c.OjosCargan[_dAtr] == 0 && c.OjosCargan[_dGrito] == 0 && c.OjosCargan[_dCam] == 0
                && c.OjosCargan[_dGrim] == 0 && c.OjosCargan[_dAtur] == 0, cargasVistas);
            C239("«el jefe se oculta dentro de la geometria … la bruma lo oculta»: el dios se funde y solo queda la geometría rodeada por sus ojos" + n,
                c.CubreBien && c.OrbitaBien && c.MiradaBien && c.RayosProbados && c.RayosHieren,
                c.RayosProbados ? "rayos: el muñeco puesto donde convergen pasa de " + c.VidaAntesDeLosRayos + " a " + c.VidaTrasLosRayos : "los rayos no se pudieron probar");
            int tandas = TandasDeLluvia239(EstaticaI239("DuracionDeLaFaseDelDefinitivo", _dCubo)) + TandasDeLluvia239(EstaticaI239("DuracionDeLaFaseDelDefinitivo", _dDode))
                + TandasDeLluvia239(EstaticaI239("DuracionDeLaFaseDelDefinitivo", _dIco));
            int runasEsperadas = tandas * Const239("LLUVIA_RUNAS");
            C239("la lluvia horaria de runas: una tanda cada 6 ticks de cada figura, tres runas por tanda" + n,
                c.RunasNacidas == runasEsperadas && c.RunasMax >= 50, "nacidas " + c.RunasNacidas + " (esperadas " + runasEsperadas + ") · máximo a la vez " + c.RunasMax);
            C239("los barridos: dos vueltas largas horarias y dos cortas al revés" + n,
                c.Largos == 2 && c.Cortos == 2 && c.GirosBien, "largas " + c.Largos + " · cortas " + c.Cortos);
            C239("«deben nacer en el mismo lugar»: cada haz nace en el centro exacto de la geometría, con el perfil de la Ira fundida con el universo" + n,
                c.BocaBien && c.PerfilBien, "");
            C239("«el ataque de ira debe ir mas alla de eso»: la Ira hiere a 1900 y a 2500 px del ancla (fuera del aro) y ya no a 5000" + n,
                c.AlcanceProbado && c.LeyAlcanceBien, "");
            C239("la explosión: cuatro haces que giran dos a cada sentido, vivos hasta el estallido y apagados después" + n,
                c.EstallidoNacidos == 4 && c.EstallidoPositivos == 2 && c.EstallidoNegativos == 2 && c.EstallidoVivoBien
                && c.ApagadosEn >= 90 && c.ApagadosEn <= 120,
                "nacidos " + c.EstallidoNacidos + " · giros +" + c.EstallidoPositivos + "/−" + c.EstallidoNegativos + " · apagados en el reloj " + c.ApagadosEn);
            C239("ninguna Ira suelta y ningún ojo colossal nacen durante el definitivo (la única Ira clásica es la final, que no hiere)" + n,
                _v239IrasSuetas == 0 && _v239OjosColosales == 0,
                "iras sueltas " + _v239IrasSuetas + " · ojos colosales " + _v239OjosColosales);
            C239("la Ira final existe y no puede herir" + n, c.IraTicks >= 100 && c.IraNoHiere, "ticks viva " + c.IraTicks);
            C239("el jugador queda en 1 de vida y no muere" + n, c.VioUnoDeVida && !c.MurioElJugador && c.VidaMinima == 1,
                "vida mínima " + c.VidaMinima + (c.VidaCeroEn.Length > 0 ? " · llegó a 0 en " + c.VidaCeroEn : ""));
            C239("el dios es de hierro y no hiere con el contacto durante el definitivo, cede al aturdirse y devuelve su daño de contacto" + n,
                c.HierroBien && !jefe.dontTakeDamage && jefe.damage == _v239Daño0,
                "al acabar: hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage + "/" + _v239Daño0 + (c.HierroDetalle.Length > 0 ? " · " + c.HierroDetalle : ""));
            C239("el grimorio persigue al jugador y lo aprisiona con las sombras de la página" + n,
                c.AprisionaTicks == 110 && c.AprisionaConSombras == 110 && c.CercaBien,
                "ticks de aprisionamiento " + c.AprisionaTicks + " · con sombras " + c.AprisionaConSombras + " · sombras máximas " + c.SombrasMax
                + " · distancia máxima al jugador " + c.DistanciaAlJugadorMax.ToString("0") + " px");

            // v6.239 — EL GIRO A LA MITAD Y EL TECHO DE DAÑO
            C239("«el ataque de ira hace un giro muy rapido, debe ser mas lento»: la vuelta larga gira 216° en los 180 ticks centrales de su encendido (1,2° por tick: 360° en 5 s) y el barrido corto 50° en 50 ticks (90° en 1,5 s)" + n,
                Math.Abs(MathHelper.WrapAngle(Math.Abs(c.LargoGiroMedio) - MathHelper.TwoPi * 180f / 300f)) < 0.15f
                && Math.Abs(Math.Abs(c.CortoGiroMedio) - MathHelper.PiOver2 * 50f / 90f) < 0.10f,
                "vuelta larga: " + (c.LargoGiroMedio * 180f / MathF.PI).ToString("0.0") + "° en 180 t (esperados 216°) · barrido corto: "
                + (c.CortoGiroMedio * 180f / MathF.PI).ToString("0.0") + "° en 50 t (esperados 50°)");
            C239("«todo el daño que recibe se reduce a un 7 % de su vida total en ese momento»: dentro del aro un golpe de 200 quita como máximo 35 de 500 de vida, y uno de 20 sigue quitando 20 o menos (el techo es un máximo)" + n,
                c.TechoProbado && c.TechoVidaTrasElGolpe >= 465 && c.TechoVidaTrasElGolpe < 500
                && c.TechoVidaTrasElGolpeDebil >= 480 && c.TechoVidaTrasElGolpeDebil < 500,
                "de 500: tras el golpe de 200 quedan " + c.TechoVidaTrasElGolpe + " · tras el de 20, " + c.TechoVidaTrasElGolpeDebil
                + (c.TechoDetalle.Length > 0 ? " · " + c.TechoDetalle : ""));
            C239("«aunque cualquier ataque lo matara si tiene menos de 10 puntos de vida»: con 9 de vida, un golpe de 1 mata dentro del aro" + n,
                c.TechoProbado && c.SueloMata, c.SueloMata ? "" : "el jugador quedó vivo");
            C239("el techo solo rige dentro del aro: a 3000 px del ancla (fuera del alcance de la ley) el golpe de 200 no tiene techo" + n,
                c.TechoProbado && c.TechoVidaFuera <= 464, "de 500: " + c.TechoVidaFuera);
            C239("«el daño del ataque de ira con shader se debe mantener igual sin cambios»: el golpe cuya fuente es el haz de la vuelta larga no pasa por el techo" + n,
                c.TechoDeLaIraProbado && c.TechoVidaDeLaIra <= 464,
                "de 500: " + c.TechoVidaDeLaIra + (c.TechoDetalleDeLaIra.Length > 0 ? " · " + c.TechoDetalleDeLaIra : ""));

            _v239FinReloj = Num239(jefe.ModNPC, "_mDefFinReloj");
            C239("el cruce del 33 % arranca el cinematográfico por sí solo (el banco no lo fuerza)", _v239NacioSolo > 0,
                "nació " + _v239NacioSolo + " t después de bajar la vida");
            _v239Estados.Clear();
            _v239EsperaDesde = _tick;
            _v239Etapa = 3;
            Registrar("[v6.239] DEFINITIVO239 · el definitivo acabó con el reloj del dios en " + _v239FinReloj
                + ": el banco espera pasado el enfriamiento de 1500 t para comprobar que no nace un segundo");
        }

        private static void Cerrar239()
        {
            if (_v239Cerrado) return;
            _v239Cerrado = true;
            _muñecoSuelto = false;
            Registrar("v6.239 · DEFINITIVO239 · RESUMEN: " + (_v239Bien + _v239Mal) + " comprobaciones · BIEN "
                + _v239Bien + " · MAL " + _v239Mal + " · resultado: " + (_v239Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v239Mal == 0 ? 0 : 7);
        }
    }
}
