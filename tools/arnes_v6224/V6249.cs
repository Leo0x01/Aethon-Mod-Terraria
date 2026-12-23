// AethonArnes/V6249.cs — EL BANCO DE LA v6.249 (solo sandbox; NUNCA se publica).
//
//   modo «bolsillo249»: el bolsillo por jugador. Un servidor de Terraria tiene
//   UN solo mundo; el banco entra a dos muñecos y mide que cada uno reciba SU
//   región del cielo (la piel invisible, el llano de obsidiana y el pilar), que
//   la salida de uno no toque el bolsillo del otro, que quien sale vuelva a su
//   punto de entrada con el cielo como estaba, que quien se marcha por su
//   cuenta pierde el bolsillo, que quien se desconecta conserva su punto de
//   entrada y aparece en él al volver, que quien muere dentro sale, y que un
//   bolsillo que quedó estampado al caerse el servidor se limpia al cargar.
//
//   Las medidas del bolsillo (400×150 tiles, llano en la fila 144, pilar en la
//   columna 200, nacimiento en la 205) van escritas a propósito: el banco no
//   debe heredarlas del mod, debe comprobarlas.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using AethonMod.Content.Systems;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const int Ancho249 = 400, Alto249 = 150, Llano249 = 144, Pilar249 = 200, Nace249 = 205;
        private static bool _v249Cerrado;
        private static int _v249Bien, _v249Mal, _v249Tick, _v249Etapa, _v249Desde;
        private static int _v249A = -1, _v249B = -1, _v249Piel, _v249Pilar;
        private static int _v249Ox, _v249Oy, _v249OxB, _v249OyB, _v249Ox2, _v249Oy2, _v249Ox3, _v249Oy3;
        private static Vector2 _v249Casa, _v249Retorno, _v249Nace;
        private static BolsillosInterior _v249Sistema;

        private static void C249(string que, bool bien, string detalle = "")
        {
            _v249Bien += bien ? 1 : 0;
            _v249Mal += bien ? 0 : 1;
            Registrar("[v6.249] BOLSILLO249 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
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
            if (_v249A >= 0 && Main.player[_v249A] != null) Main.player[_v249A].active = false;
            if (_v249B >= 0 && Main.player[_v249B] != null) Main.player[_v249B].active = false;
            _v249Cerrado = true;
            Registrar("v6.249 · BOLSILLO249 · RESUMEN: " + (_v249Bien + _v249Mal) + " comprobaciones · BIEN " + _v249Bien
                + " · MAL " + _v249Mal + " · resultado: " + (_v249Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v249Mal == 0 ? 0 : 7);
        }

        private static void PasoBolsillo249()
        {
            if (_v249Cerrado) return;
            _v249Tick++;
            try { BancoBolsillo249(); }
            catch (Exception ex)
            {
                C249("el banco del bolsillo corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                _v249Etapa = 99;
            }
            if (_v249Etapa >= 98 || _v249Tick > 60 * 60 * 3) Cerrar249();
        }

        // ═══ LAS MEDIDAS ═══
        private static bool Hay249(int x, int y, int tipo)
        {
            Tile t = Main.tile[x, y];
            return t != null && t.HasTile && t.TileType == (ushort)tipo;
        }
        /// <summary>«Limpio»: en esa casilla no queda nada de lo que el bolsillo estampa
        /// (la piel, el pilar, la obsidiana); una nube natural del cielo sí puede seguir ahí.</summary>
        private static bool Aire249(int x, int y)
        {
            Tile t = Main.tile[x, y];
            if (t == null || !t.HasTile) return true;
            ushort tipo = t.TileType;
            return tipo != (ushort)_v249Piel && tipo != (ushort)_v249Pilar && tipo != TileID.Obsidian;
        }
        /// <summary>Las cuatro esquinas de la piel, el llano y el pilar.</summary>
        private static bool Estampado249(int ox, int oy)
        {
            return Hay249(ox, oy, _v249Piel) && Hay249(ox + Ancho249 - 1, oy, _v249Piel)
                && Hay249(ox, oy + Alto249 - 1, _v249Piel) && Hay249(ox + Ancho249 - 1, oy + Alto249 - 1, _v249Piel)
                && Hay249(ox + 100, oy + Llano249, TileID.Obsidian) && Hay249(ox + Pilar249, oy + Llano249 - 1, _v249Pilar);
        }
        private static bool Limpio249(int ox, int oy)
        {
            return Aire249(ox, oy) && Aire249(ox + Ancho249 - 1, oy) && Aire249(ox, oy + Alto249 - 1)
                && Aire249(ox + Ancho249 - 1, oy + Alto249 - 1) && Aire249(ox + 100, oy + Llano249) && Aire249(ox + Pilar249, oy + Llano249 - 1);
        }
        private static bool Cerca249(Vector2 a, Vector2 b, float cuanto) { return Vector2.Distance(a, b) <= cuanto; }
        private static Vector2 Nacimiento249(int ox, int oy)
        {
            return new Vector2((ox + Nace249) * 16f + 8f, (oy + Llano249 - 8) * 16f);
        }
        private static NPC Fantasma249(Vector2 centro)
        {
            NPC n = new NPC();
            n.width = 20;
            n.height = 20;
            n.position = centro - new Vector2(10f, 10f);
            return n;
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

        private static void BancoBolsillo249()
        {
            switch (_v249Etapa)
            {
                case 0:
                {
                    ModSystem sis;
                    bool hay = ModContent.TryFind<ModSystem>("AethonMod", "BolsillosInterior", out sis);
                    C249("el mod trae el sistema de bolsillos por jugador", hay, hay.ToString());
                    if (!hay) { _v249Etapa = 99; return; }
                    _v249Sistema = sis as BolsillosInterior;
                    ModTile piel, pilar;
                    ModContent.TryFind<ModTile>("AethonMod", "BordeDelBolsilloBloque", out piel);
                    ModContent.TryFind<ModTile>("AethonMod", "PilarPrismaBloque", out pilar);
                    C249("la piel invisible del bolsillo y el pilar existen como tiles del mod", piel != null && pilar != null);
                    if (piel == null || pilar == null) { _v249Etapa = 99; return; }
                    _v249Piel = piel.Type;
                    _v249Pilar = pilar.Type;
                    C249("la piel es sólida, deja pasar la luz y nadie la puede romper",
                        Main.tileSolid[_v249Piel] && !Main.tileBlockLight[_v249Piel] && piel.MinPick >= 9999,
                        "sólida " + Main.tileSolid[_v249Piel] + " · bloquea luz " + Main.tileBlockLight[_v249Piel] + " · pico " + piel.MinPick);
                    C249("arranca limpio: ningún bolsillo vivo", BolsillosInterior.Vivos == 0, "vivos " + BolsillosInterior.Vivos);
                    Player a = Muneco249("BolsilloA");
                    Player b = Muneco249("BolsilloB");
                    if (a == null || b == null) { Fallar249("los dos muñecos existen", "sin hueco libre en Main.player"); break; }
                    _v249A = a.whoAmI;
                    _v249B = b.whoAmI;
                    _v249Casa = new Vector2(400f * 16f, (float)(Main.worldSurface - 15.0) * 16f);
                    a.position = _v249Casa;
                    b.position = _v249Casa + new Vector2(32f, 0f);
                    C249("afuera nadie está dentro y el servidor no «ve» el interior como mundo entero",
                        !SubmundoGrimorio.Dentro(a) && !SubmundoGrimorio.Dentro(b) && !BolsillosInterior.HayAlguienDentro
                        && !SubmundoGrimorio.Aqui && !SubmundoGrimorio.Activo);
                    _v249Retorno = a.Center;
                    SubmundoGrimorio.Entrar(a);
                    C249("al entrar, el servidor le da SU bolsillo (y solo a él)",
                        BolsillosInterior.EstaDentro(a) && BolsillosInterior.Vivos == 1 && SubmundoGrimorio.Dentro(a) && !SubmundoGrimorio.Dentro(b),
                        "vivos " + BolsillosInterior.Vivos);
                    JugadorEnBolsillo ja = a.GetModPlayer<JugadorEnBolsillo>();
                    _v249Ox = ja.OrigenX;
                    _v249Oy = ja.OrigenY;
                    C249("el bolsillo nace en el cielo del mundo del servidor",
                        ja.Dentro && _v249Ox > 0 && _v249Oy > 0 && _v249Oy + Alto249 < (int)Main.worldSurface && _v249Ox + Ancho249 < Main.maxTilesX,
                        "origen " + _v249Ox + "," + _v249Oy + " · superficie " + (int)Main.worldSurface);
                    C249("la piel, el llano de obsidiana y el pilar quedan estampados", Estampado249(_v249Ox, _v249Oy),
                        "piel " + _v249Piel + " · pilar " + _v249Pilar);
                    _v249Nace = Nacimiento249(_v249Ox, _v249Oy);
                    C249("el jugador aparece junto al pilar de su bolsillo", Cerca249(a.Center, _v249Nace, 400f),
                        "centro " + a.Center.X + "," + a.Center.Y + " · nacimiento " + _v249Nace.X + "," + _v249Nace.Y);
                    C249("hay alguien dentro y el dios tiene a mano a esa presa",
                        BolsillosInterior.HayAlguienDentro && BolsillosInterior.CercaDeAlguienDentro(Fantasma249(_v249Nace))
                        && ReferenceEquals(BolsillosInterior.PresaDentroMasCercana(Fantasma249(_v249Nace)), a)
                        && !BolsillosInterior.CercaDeAlguienDentro(Fantasma249(_v249Casa)));
                    Etapa249(1);
                    break;
                }
                case 1:
                {
                    if (T249() < 70) break;
                    Player a = Main.player[_v249A];
                    Player b = Main.player[_v249B];
                    C249("el lazo del servidor respeta al que está dentro (la tregua de la llegada no lo suelta)",
                        BolsillosInterior.Vivos == 1 && BolsillosInterior.EstaDentro(a) && Estampado249(_v249Ox, _v249Oy));
                    Vector2 retornoB = b.Center;
                    SubmundoGrimorio.Entrar(b);
                    JugadorEnBolsillo jb = b.GetModPlayer<JugadorEnBolsillo>();
                    _v249OxB = jb.OrigenX;
                    _v249OyB = jb.OrigenY;
                    C249("el segundo jugador recibe OTRO bolsillo, aparte del primero",
                        BolsillosInterior.EstaDentro(b) && BolsillosInterior.Vivos == 2 && jb.Dentro
                        && (jb.OrigenX != _v249Ox || jb.OrigenY != _v249Oy),
                        "A " + _v249Ox + "," + _v249Oy + " · B " + _v249OxB + "," + _v249OyB);
                    C249("el segundo bolsillo queda estampado", Estampado249(_v249OxB, _v249OyB));
                    C249("el primero sigue en el suyo, sin moverse",
                        Estampado249(_v249Ox, _v249Oy) && Cerca249(a.Center, _v249Nace, 400f) && BolsillosInterior.EstaDentro(a));
                    SubmundoGrimorio.Salir(b);
                    C249("quien sale por el pilar vuelve a su punto de entrada y pierde el bolsillo",
                        !BolsillosInterior.EstaDentro(b) && BolsillosInterior.Vivos == 1 && !SubmundoGrimorio.Dentro(b) && Cerca249(b.Center, retornoB - new Vector2(0f, 48f), 16f),
                        "centro " + b.Center.X + "," + b.Center.Y + " · entrada " + retornoB.X + "," + retornoB.Y);
                    C249("su cielo vuelve a estar como estaba y el del otro sigue entero",
                        Limpio249(_v249OxB, _v249OyB) && Estampado249(_v249Ox, _v249Oy) && BolsillosInterior.EstaDentro(a));
                    // Y el primero se marcha por su cuenta (se va volando, sin pasar por el pilar).
                    a.position = _v249Casa;
                    Etapa249(2);
                    break;
                }
                case 2:
                {
                    if (T249() < 100) break;
                    Player a = Main.player[_v249A];
                    C249("quien se marcha por su cuenta pierde el bolsillo y el cielo vuelve a estar limpio",
                        BolsillosInterior.Vivos == 0 && !BolsillosInterior.EstaDentro(a) && !SubmundoGrimorio.Dentro(a) && Limpio249(_v249Ox, _v249Oy),
                        "vivos " + BolsillosInterior.Vivos);
                    // La desconexión dentro: entra, se le corta la conexión y vuelve.
                    a.position = _v249Casa + new Vector2(64f, 0f);
                    _v249Retorno = a.Center;
                    SubmundoGrimorio.Entrar(a);
                    JugadorEnBolsillo ja = a.GetModPlayer<JugadorEnBolsillo>();
                    _v249Ox2 = ja.OrigenX;
                    _v249Oy2 = ja.OrigenY;
                    C249("vuelve a entrar y recibe otro bolsillo", BolsillosInterior.EstaDentro(a) && BolsillosInterior.Vivos == 1 && Estampado249(_v249Ox2, _v249Oy2));
                    BolsillosInterior.Liberar(a, BolsillosInterior.MotivoDeSalida.Desconexion);
                    C249("la desconexión devuelve el cielo y deja al jugador en su punto de entrada",
                        BolsillosInterior.Vivos == 0 && !BolsillosInterior.EstaDentro(a) && Limpio249(_v249Ox2, _v249Oy2) && Cerca249(a.Center, _v249Retorno - new Vector2(0f, 48f), 16f));
                    // La vuelta: un jugador nuevo en la misma casilla, lejos de su punto de entrada.
                    a.position = _v249Casa;
                    a.GetModPlayer<JugadorEnBolsillo>().TicksEnMundo = 0;
                    Etapa249(3);
                    break;
                }
                case 3:
                {
                    if (T249() < 90) break;
                    Player a = Main.player[_v249A];
                    C249("al volver, aparece solo en su punto de entrada (automático) y sin bolsillo",
                        Cerca249(a.Center, _v249Retorno - new Vector2(0f, 48f), 16f) && BolsillosInterior.Vivos == 0 && !BolsillosInterior.EstaDentro(a),
                        "centro " + a.Center.X + "," + a.Center.Y + " · entrada (dos casillas abajo) " + _v249Retorno.X + "," + _v249Retorno.Y);
                    // La muerte dentro.
                    a.dead = false;
                    SubmundoGrimorio.Entrar(a);
                    JugadorEnBolsillo ja = a.GetModPlayer<JugadorEnBolsillo>();
                    _v249Ox3 = ja.OrigenX;
                    _v249Oy3 = ja.OrigenY;
                    C249("entra para la prueba de la muerte", BolsillosInterior.Vivos == 1 && BolsillosInterior.EstaDentro(a) && Estampado249(_v249Ox3, _v249Oy3));
                    Etapa249(4);
                    break;
                }
                case 4:
                {
                    if (T249() < 10) break;
                    Main.player[_v249A].dead = true;
                    Etapa249(5);
                    break;
                }
                case 5:
                {
                    if (T249() < 90) break;
                    Player a = Main.player[_v249A];
                    a.dead = false;
                    C249("quien muere dentro sale del bolsillo y el cielo vuelve a estar limpio",
                        BolsillosInterior.Vivos == 0 && !BolsillosInterior.EstaDentro(a) && Limpio249(_v249Ox3, _v249Oy3),
                        "vivos " + BolsillosInterior.Vivos);
                    // El servidor que se cae con un bolsillo vivo: queda guardado, y al cargar se limpia.
                    TagCompound guardado = new TagCompound();
                    guardado["x"] = _v249Ox3;
                    guardado["y"] = _v249Oy3;
                    guardado["n"] = "Guardado249";
                    guardado["rx"] = 0f;
                    guardado["ry"] = 0f;
                    TagCompound mundo = new TagCompound();
                    mundo["bolsillosVivos"] = new List<TagCompound> { guardado };
                    _v249Sistema.LoadWorldData(mundo);
                    Tile esquina = Main.tile[_v249Ox3, _v249Oy3];
                    esquina.HasTile = true;
                    esquina.TileType = (ushort)_v249Piel;
                    esquina.TileFrameX = 0;
                    esquina.TileFrameY = 0;
                    Tile obelisco = Main.tile[_v249Ox3 + Pilar249, _v249Oy3 + Llano249 - 1];
                    obelisco.HasTile = true;
                    obelisco.TileType = (ushort)_v249Pilar;
                    obelisco.TileFrameX = 0;
                    obelisco.TileFrameY = 0;
                    Tile suelo = Main.tile[_v249Ox3 + 100, _v249Oy3 + Llano249];
                    suelo.HasTile = true;
                    suelo.TileType = TileID.Obsidian;
                    suelo.TileFrameX = 0;
                    suelo.TileFrameY = 0;
                    C249("el bolsillo enterrado está a la vista antes de limpiar", Estampado249(_v249Ox3, _v249Oy3));
                    int limpiados = BolsillosInterior.LimpiarBolsillosGuardados();
                    C249("un bolsillo que quedó enterrado al caerse el servidor se limpia al cargar",
                        limpiados == 1 && Limpio249(_v249Ox3, _v249Oy3), "limpiados " + limpiados);
                    Etapa249(6);
                    break;
                }
                case 6:
                {
                    if (T249() < 30) break;
                    C249("el banco termina sin bolsillos vivos ni muñecos dentro",
                        BolsillosInterior.Vivos == 0 && !BolsillosInterior.HayAlguienDentro, "vivos " + BolsillosInterior.Vivos);
                    Etapa249(98);
                    break;
                }
            }
        }
    }
}
