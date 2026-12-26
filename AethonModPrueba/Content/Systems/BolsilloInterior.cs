using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  JugadorEnBolsillo — v6.249 — EL ESTADO POR JUGADOR del mundo
    //  interior en multijugador. Un servidor de Terraria tiene UN solo
    //  mundo: el «cambio de mundo» de la partida individual no puede
    //  ser distinto para cada jugador. Cada jugador que entra recibe un
    //  BOLSILLO (un pedazo del cielo del propio mundo) y esta clase
    //  guarda LO SUYO: si está dentro, dónde está su bolsillo y cómo va
    //  su ciclo de oleadas. La autoridad es el servidor; el cliente
    //  recibe el estado por paquete (BolsillosInterior.MsgEstado).
    // ======================================================================
    public class JugadorEnBolsillo : ModPlayer
    {
        /// <summary>¿El jugador está dentro de su bolsillo?</summary>
        public bool Dentro;

        /// <summary>La esquina (en tiles) de su bolsillo.</summary>
        public int OrigenX;
        public int OrigenY;

        /// <summary>El reloj de calma del ciclo eterno de oleadas (lo cuenta el servidor).</summary>
        public int Calma;

        /// <summary>Cuántos festines ha servido su bolsillo.</summary>
        public int Ciclos;

        /// <summary>Los ticks que el jugador lleva activo en el mundo (la red de la reconexión espera a que termine de cargar).</summary>
        public int TicksEnMundo;

        /// <summary>Los ticks que el jugador lleva dentro (el servidor le deja un segundo de gracia antes de mirar si sigue en su bolsillo: su posición viaja por la red).</summary>
        public int TicksDentro;

        public override void Initialize()
        {
            Dentro = false;
            OrigenX = 0;
            OrigenY = 0;
            Calma = 0;
            Ciclos = 0;
            TicksEnMundo = 0;
            TicksDentro = 0;
        }

        /// <summary>LA DESCONEXIÓN: dentro del bolsillo, el servidor devuelve
        /// el cielo a su sitio y deja apuntado el punto de entrada — al
        /// volver, el jugador aparece allí (nadie reaparece colgado del
        /// aire); fuera, su retorno pendiente ya no hace falta.</summary>
        public override void PlayerDisconnect()
        {
            if (Main.netMode != NetmodeID.Server) return;
            if (Dentro)
                BolsillosInterior.Liberar(Player, BolsillosInterior.MotivoDeSalida.Desconexion);
            else
                BolsillosInterior.OlvidarRetorno(Player);
        }
    }

    // ======================================================================
    //  BolsillosInterior — v6.249 — EL BOLSILLO POR JUGADOR.
    //
    //  LA LETRA: «creo que para multijugador lo mejor es que todos puedan
    //  entrar al mismo mundo interior… lo mejor sería el Bolsillo por
    //  jugador». CÓMO ES:
    //
    //  · Un bolsillo es una caja de 400×150 tiles en la BANDA DEL CIELO
    //    del mundo del servidor: el llano de obsidiana a 144 tiles de la
    //    esquina superior y el pilar prisma en el centro — la misma
    //    llanura y la misma puerta de siempre, en pequeño.
    //  · La piel de la caja (BordeDelBolsilloBloque) es invisible,
    //    sólida e irrompible: el techo, los costados y el fondo; el
    //    suelo es el propio llano. De afuera solo se ve una losa de
    //    obsidiana flotando con su pilar.
    //  · Al ENTRAR, el servidor busca una ranura libre (solo aire o
    //    nubes: sin islas flotantes, sin cofres, sin construcciones,
    //    lejos de los demás jugadores), guarda UNA FOTO de los tiles
    //    que había, estampa el bolsillo y teletransporta al jugador.
    //  · Al SALIR (el pilar, la muerte, la desconexión o un
    //    teletransporte ajeno) el servidor devuelve la foto: el cielo
    //    queda EXACTAMENTE como estaba.
    //  · Cada jugador tiene el suyo: pueden entrar dos, tres o todos a
    //    la vez, cada uno en su bolsillo — y si solo entra uno, los
    //    demás no notan nada (solo un aviso en el chat).
    //  · Las oleadas del hambre: el motor del festín es UNO por
    //    servidor (un portador a la vez) — los bolsillos esperan turno.
    // ======================================================================
    public class BolsillosInterior : ModSystem
    {
        /// <summary>Cliente → servidor: «sácame del bolsillo».</summary>
        public const byte MsgSalir = 22;

        /// <summary>Servidor → cliente: dentro o fuera, y la esquina del bolsillo.</summary>
        public const byte MsgEstado = 23;

        /// <summary>Cliente → servidor: «despierta a Aethon en el pilar de mi bolsillo».</summary>
        public const byte MsgInvocar = 24;
        
        /// <summary>v6.249 — el cliente pide entrar en su bolsillo.</summary>
        public const byte MsgEntrar = 25;

        public const int Ancho = 400;
        public const int Alto = 150;

        /// <summary>La primera fila sólida del llano, contada desde la esquina superior del bolsillo.</summary>
        public const int Llano = 144;

        /// <summary>La columna del pilar (su origen), contada desde la esquina izquierda.</summary>
        public const int PilarX = 200;

        /// <summary>El nacimiento: al lado del pilar, en el aire limpio sobre el llano.</summary>
        public const int NaceX = 205;

        /// <summary>El aire que separa un bolsillo del siguiente.</summary>
        public const int Margen = 24;

        /// <summary>El ciclo de calma entre oleadas (~2,5 min — el mismo reloj del interior de siempre).</summary>
        public const int CalmaTicks = 60 * 60 * 5 / 2;

        /// <summary>Los ticks de espera antes de llevar a un jugador reconectado a su punto de entrada.</summary>
        public const int EsperaDeReunion = 30;

        /// <summary>La gracia de la entrada (en ticks): el servidor espera antes de dar por hecho que el jugador se fue de su bolsillo.</summary>
        public const int GraciaDeEntrada = 60;

        public enum MotivoDeSalida { Entrada, Puerta, Muerte, Desconexion, SeFuePorSuCuenta }

        private class Bolsillo
        {
            public int X;
            public int Y;
            public int Dueno;
            public string Nombre;
            public Vector2 Retorno;
            public Tile[] Foto;
        }

        private static readonly List<Bolsillo> _vivos = new List<Bolsillo>();

        /// <summary>Los jugadores que se fueron sin pasar por la puerta (desconexión o caída del servidor): al volver aparecen en su punto de entrada.</summary>
        private static readonly Dictionary<string, Vector2> _pendientes = new Dictionary<string, Vector2>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Lo que trae el archivo del mundo: bolsillos que seguían vivos cuando el servidor dejó de guardar (una caída).</summary>
        private static readonly List<TagCompound> _cargados = new List<TagCompound>();

        /// <summary>Cuántos bolsillos hay vivos ahora mismo.</summary>
        public static int Vivos => _vivos.Count;

        // ==================================================================
        //  QUIÉN ESTÁ DENTRO
        // ==================================================================

        /// <summary>Los jugadores de huecos que nunca recibieron a un cliente de verdad no traen los
        /// ModPlayer de los mods: el juego crea esos jugadores al arrancar y los vuelve a crear cuando
        /// alguien se conecta. Se recuerda el que falló para no volver a preguntarle.</summary>
        private static readonly HashSet<Player> _sinModPlayers = new HashSet<Player>();

        /// <summary>El estado de bolsillo del jugador, o null si su jugador no trae los datos de los mods.</summary>
        private static JugadorEnBolsillo EstadoDe(Player jugador)
        {
            if (jugador == null || _sinModPlayers.Contains(jugador)) return null;
            try { return jugador.GetModPlayer<JugadorEnBolsillo>(); }
            catch (IndexOutOfRangeException) { _sinModPlayers.Add(jugador); return null; }
        }

        /// <summary>¿El jugador está dentro de un bolsillo? (la partida individual no usa bolsillos: su mundo entero ES el interior.)</summary>
        public static bool EstaDentro(Player jugador)
        {
            if (Main.netMode != NetmodeID.Server && Main.netMode != NetmodeID.MultiplayerClient) return false;
            if (jugador == null || !jugador.active) return false;
            JugadorEnBolsillo jp = EstadoDe(jugador);
            return jp != null && jp.Dentro;
        }

        /// <summary>¿La pantalla de ESTA máquina está dentro de un bolsillo? (el cliente: su LocalPlayer.)</summary>
        public static bool LocalDentro
        {
            get
            {
                if (Main.netMode != NetmodeID.MultiplayerClient || Main.gameMenu) return false;
                return EstaDentro(Main.LocalPlayer);
            }
        }

        /// <summary>¿Algún jugador está dentro de un bolsillo?</summary>
        public static bool HayAlguienDentro
        {
            get
            {
                for (int i = 0; i < Main.maxPlayers; i++)
                    if (EstaDentro(Main.player[i])) return true;
                return false;
            }
        }

        /// <summary>¿El NPC tiene cerca a un jugador dentro de su bolsillo? (la noche que el interior le presta a los jefes, sin tocarle el día a los de afuera).</summary>
        public static bool CercaDeAlguienDentro(NPC npc)
        {
            if (npc == null) return false;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (!EstaDentro(p)) continue;
                if (Math.Abs(p.Center.X - npc.Center.X) < 2600f && Math.Abs(p.Center.Y - npc.Center.Y) < 2000f)
                    return true;
            }
            return false;
        }

        // ==================================================================
        //  LA RANURA — dónde cabe un bolsillo
        // ==================================================================

        /// <summary>¿El tile es cielo limpio? (aire, nube, muro de nube o ninguno — cualquier otra cosa es una isla, un cofre o una construcción).</summary>
        internal static bool EsCielo(ushort tipo, ushort muro)
        {
            bool tileDeCielo = tipo == 0 || tipo == TileID.Cloud || tipo == TileID.RainCloud || tipo == TileID.SnowCloud;
            return tileDeCielo && (muro == 0 || muro == WallID.Cloud);
        }

        /// <summary>¿El punto (centro, en píxeles) cae dentro del rectángulo del bolsillo ampliado por el margen (en tiles)?</summary>
        internal static bool Contiene(int ox, int oy, Vector2 centro, int margenTiles)
        {
            float x0 = (ox - margenTiles) * 16f;
            float x1 = (ox + Ancho + margenTiles) * 16f;
            float y0 = (oy - margenTiles) * 16f;
            float y1 = (oy + Alto + margenTiles) * 16f;
            return centro.X >= x0 && centro.X < x1 && centro.Y >= y0 && centro.Y < y1;
        }

        /// <summary>El centro del punto de nacimiento del bolsillo (el aire sobre el llano, al lado del pilar).</summary>
        internal static Vector2 PuntoDeNacimiento(int ox, int oy)
        {
            return new Vector2((ox + NaceX) * 16f + 8f, (oy + Llano - 8) * 16f);
        }

        /// <summary>La huella del nombre (la misma en cualquier máquina: reparte por dónde empieza a buscar cada jugador).</summary>
        internal static int HuellaDelNombre(string nombre)
        {
            uint h = 2166136261u;
            if (nombre != null)
            {
                for (int i = 0; i < nombre.Length; i++)
                {
                    h ^= nombre[i];
                    h *= 16777619u;
                }
            }
            return (int)(h % 1000003u);
        }

        /// <summary>Las alturas candidatas de la esquina superior (de la más cómoda hacia arriba).</summary>
        internal static int[] AlturasCandidatas()
        {
            int ws = (int)Main.worldSurface;
            return new int[]
            {
                ws - 80 - Llano,
                ws - 110 - Llano,
                ws - 55 - Llano,
                ws - 140 - Llano,
                ws - 30 - Llano,
                ws - 170 - Llano,
                ws - 20 - Llano,
            };
        }

        /// <summary>¿La ranura está libre? (solo cielo en todo el rectángulo, nadie cerca, ningún bolsillo vivo encima).</summary>
        internal static bool RanuraLibre(int ox, int oy)
        {
            if (ox < 6 || oy < 6) return false;
            if (ox + Ancho + 6 > Main.maxTilesX || oy + Alto + 6 > Main.maxTilesY) return false;
            for (int x = ox; x < ox + Ancho; x++)
            {
                for (int y = oy; y < oy + Alto; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t == null) return false;
                    ushort tipo = t.HasTile ? t.TileType : (ushort)0;
                    if (!EsCielo(tipo, t.WallType)) return false;
                    if (!t.HasTile && t.LiquidAmount > 0) return false;   // agua suelta en el cielo
                }
            }
            for (int i = 0; i < _vivos.Count; i++)
            {
                Bolsillo v = _vivos[i];
                bool choca = ox < v.X + Ancho + Margen && ox + Ancho + Margen > v.X &&
                             oy < v.Y + Alto + Margen && oy + Alto + Margen > v.Y;
                if (choca) return false;
            }
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p != null && p.active && Contiene(ox, oy, p.Center, 40)) return false;
            }
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && Contiene(ox, oy, n.Center, 8)) return false;
            }
            return true;
        }

        /// <summary>Busca una ranura libre para el jugador: empieza por la que señala la huella de su nombre y recorre todas las de cada altura.</summary>
        internal static bool BuscarRanura(string nombre, out int ox, out int oy)
        {
            ox = 0;
            oy = 0;
            int paso = Ancho + Margen;
            int cuantas = (Main.maxTilesX - 20 - Ancho) / paso + 1;
            if (cuantas <= 0) return false;
            int primera = HuellaDelNombre(nombre) % cuantas;
            int[] alturas = AlturasCandidatas();
            for (int a = 0; a < alturas.Length; a++)
            {
                int y = alturas[a];
                if (y < 6) continue;
                for (int k = 0; k < cuantas; k++)
                {
                    int x = 10 + ((primera + k) % cuantas) * paso;
                    if (!RanuraLibre(x, y)) continue;
                    ox = x;
                    oy = y;
                    return true;
                }
            }
            return false;
        }

        // ==================================================================
        //  LA FOTO, EL ESTAMPADO Y LA DEVOLUCIÓN
        // ==================================================================

        private static void SacarFoto(Bolsillo b)
        {
            b.Foto = new Tile[Ancho * Alto];
            for (int x = 0; x < Ancho; x++)
                for (int y = 0; y < Alto; y++)
                    b.Foto[x * Alto + y] = (Tile)Main.tile[b.X + x, b.Y + y].Clone();
        }

        private static void Poner(int x, int y, int tipo)
        {
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.TileType = (ushort)tipo;
            t.TileFrameX = 0;
            t.TileFrameY = 0;
        }

        /// <summary>Estampa el bolsillo: la piel invisible en el contorno, el llano de obsidiana y el pilar.</summary>
        private static void Estampar(Bolsillo b)
        {
            int tipoPiel = ModContent.TileType<Tiles.BordeDelBolsilloBloque>();
            int ox = b.X;
            int oy = b.Y;
            for (int x = ox; x < ox + Ancho; x++)
                for (int y = oy; y < oy + Alto; y++)
                    Main.tile[x, y].ClearEverything();

            for (int x = ox; x < ox + Ancho; x++)
            {
                Poner(x, oy, tipoPiel);
                Poner(x, oy + Alto - 1, tipoPiel);
            }
            for (int y = oy; y < oy + Alto; y++)
            {
                Poner(ox, y, tipoPiel);
                Poner(ox + Ancho - 1, y, tipoPiel);
            }
            for (int x = ox + 1; x < ox + Ancho - 1; x++)
                for (int y = oy + Llano; y < oy + Alto - 1; y++)
                    Poner(x, y, TileID.Obsidian);

            // EL PILAR: con Origin (1,4), PlaceObject(x, Llano−1) lo apoya con su fila de abajo en el primer aire sobre el llano.
            try
            {
                WorldGen.PlaceObject(ox + PilarX, oy + Llano - 1,
                    ModContent.TileType<Tiles.PilarPrismaBloque>(), false, 0);
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
            EnviarRectangulo(ox, oy);
        }

        /// <summary>Devuelve la foto: el cielo queda exactamente como estaba.</summary>
        private static void Restaurar(Bolsillo b)
        {
            if (b.Foto == null) return;
            for (int x = 0; x < Ancho; x++)
            {
                for (int y = 0; y < Alto; y++)
                {
                    Tile vivo = Main.tile[b.X + x, b.Y + y];
                    Tile foto = b.Foto[x * Alto + y];
                    // EL CIELO TAL CUAL ESTABA: nada de lo estampado, y lo que había
                    // (una nube, un muro de nube, su líquido) de vuelta en su sitio.
                    if (foto == null || !foto.HasTile) vivo.ClearEverything();
                    else
                    {
                        vivo.HasTile = true;
                        vivo.TileType = foto.TileType;
                        vivo.TileFrameX = foto.TileFrameX;
                        vivo.TileFrameY = foto.TileFrameY;
                    }
                    if (foto != null)
                    {
                        vivo.WallType = foto.WallType;
                        vivo.LiquidAmount = foto.LiquidAmount;
                    }
                }
            }
            b.Foto = null;
            EnviarRectangulo(b.X, b.Y);
        }

        /// <summary>Avisa a los clientes que tienen cargada esa zona de que el cielo cambió (en bloques de 64×64).</summary>
        private static void EnviarRectangulo(int ox, int oy)
        {
            const int paso = 64;
            if (Main.netMode != NetmodeID.Server) return;
            for (int x = 0; x < Ancho; x += paso)
                for (int y = 0; y < Alto; y += paso)
                    NetMessage.SendTileSquare(-1, ox + x, oy + y,
                        Math.Min(paso, Ancho - x), Math.Min(paso, Alto - y));
        }

        /// <summary>Los datos del bolsillo vivo número <paramref name="indice"/> (de 0 a Vivos−1).</summary>
        public static bool DatosDelVivo(int indice, out int ox, out int oy, out string nombre)
        {
            ox = 0;
            oy = 0;
            nombre = null;
            if (indice < 0 || indice >= _vivos.Count) return false;
            ox = _vivos[indice].X;
            oy = _vivos[indice].Y;
            nombre = _vivos[indice].Nombre;
            return true;
        }

        // ==================================================================
        //  LAS PUERTAS
        // ==================================================================

        /// <summary>EL PEDIDO DE ENTRADA (el cliente): «quiero entrar en mi bolsillo».
        /// La herramienta de entrada corre solo en el cliente; el servidor se entera aquí.</summary>
        public static void PedirEntrar()
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) return;
            ModPacket paquete = AethonModPrueba.Instance.GetPacket();
            paquete.Write(MsgEntrar);
            paquete.Send();
        }

        /// <summary>LA PRESA DEL DIOS EN MULTIJUGADOR: el jugador vivo más cercano que esté
        /// dentro de un bolsillo (null si no hay ninguno). Así el dios de un bolsillo no
        /// persigue a quien está en el mundo real.</summary>
        public static Player PresaDentroMasCercana(NPC n)
        {
            Player mejor = null;
            float mejorDistancia = float.MaxValue;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p == null || !p.active || p.dead || !EstaDentro(p)) continue;
                float distancia = Vector2.DistanceSquared(n.Center, p.Center);
                if (distancia < mejorDistancia) { mejorDistancia = distancia; mejor = p; }
            }
            return mejor;
        }

        /// <summary>El punto de entrada donde el libro devuelve al jugador (encima de donde estaba, dos tiles arriba — como en la partida individual).</summary>
        internal static Vector2 PuntoDeRetorno(Player p)
        {
            return p.Center - new Vector2(0f, 48f);
        }

        /// <summary>Lleva al jugador a un punto (el centro). El servidor mueve su copia; la posición
        /// manda el cliente dueño del jugador, y ese se coloca solo cuando le llega MsgEstado.</summary>
        internal static void Llevar(Player p, Vector2 centro)
        {
            p.Teleport(centro - new Vector2(p.width * 0.5f, p.height * 0.5f), 1, 0);
            p.velocity = Vector2.Zero;
        }

        /// <summary>EL FESTÍN NO CRUZA LA PUERTA — solo el SUYO: el de otro jugador sigue en su bolsillo.</summary>
        private static void DetenerSuFestin(Player p)
        {
            try
            {
                if (GrimorioFuriaSistema.Portador == p) GrimorioFuriaSistema.DetenerFestin();
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
        }

        private static void Anunciar(Player p, MotivoDeSalida motivo)
        {
            string clave;
            switch (motivo)
            {
                case MotivoDeSalida.Entrada: clave = "Mods.AethonModPrueba.Submundo.AvisoEntrar"; break;
                case MotivoDeSalida.Desconexion: clave = "Mods.AethonModPrueba.Submundo.AvisoDesconexion"; break;
                case MotivoDeSalida.Muerte: clave = "Mods.AethonModPrueba.Submundo.AvisoMuerte"; break;
                case MotivoDeSalida.SeFuePorSuCuenta: clave = "Mods.AethonModPrueba.Submundo.AvisoSeFue"; break;
                default: clave = "Mods.AethonModPrueba.Submundo.AvisoSalir"; break;
            }
            EcoRed.AnunciarMundo(clave, new Color(200, 160, 255), p.name);
        }

        /// <summary>ENTRAR (solo el servidor): reserva la ranura, hace la foto, estampa y teletransporta.</summary>
        public static bool Entrar(Player p)
        {
            if (Main.netMode != NetmodeID.Server) return false;
            if (p == null || !p.active) return false;
            JugadorEnBolsillo jp = p.GetModPlayer<JugadorEnBolsillo>();
            if (jp.Dentro) return true;
            int ox, oy;
            if (!BuscarRanura(p.name, out ox, out oy))
            {
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Submundo.FalloPuerta", new Color(196, 110, 228));
                return false;
            }
            Bolsillo b = new Bolsillo();
            b.X = ox;
            b.Y = oy;
            b.Dueno = p.whoAmI;
            b.Nombre = p.name;
            b.Retorno = PuntoDeRetorno(p);
            SacarFoto(b);
            Estampar(b);
            _vivos.Add(b);
            DetenerSuFestin(p);
            jp.Calma = 0;
            jp.Ciclos = 0;
            jp.OrigenX = ox;
            jp.OrigenY = oy;
            jp.Dentro = true;
            jp.TicksDentro = 0;
            Llevar(p, PuntoDeNacimiento(ox, oy));
            EnviarEstado(p, true, ox, oy, 0f, 0f);
            Anunciar(p, MotivoDeSalida.Entrada);
            return true;
        }

        /// <summary>SALIR por la puerta del pilar (solo el servidor): devuelve el cielo y lleva al jugador a su punto de entrada.</summary>
        public static void Salir(Player p)
        {
            if (Main.netMode != NetmodeID.Server || p == null) return;
            Liberar(p, MotivoDeSalida.Puerta);
        }

        /// <summary>Libera el bolsillo de un jugador por el motivo que sea: el cielo vuelve a su sitio y el estado se avisa al dueño.</summary>
        public static void Liberar(Player p, MotivoDeSalida motivo)
        {
            if (Main.netMode != NetmodeID.Server || p == null) return;
            JugadorEnBolsillo jp = p.GetModPlayer<JugadorEnBolsillo>();
            Bolsillo b = null;
            for (int i = 0; i < _vivos.Count; i++)
            {
                if (_vivos[i].Dueno != p.whoAmI) continue;
                b = _vivos[i];
                break;
            }
            if (b == null)
            {
                jp.Dentro = false;
                return;
            }
            _vivos.Remove(b);
            Restaurar(b);
            jp.Dentro = false;
            jp.TicksDentro = 0;
            jp.Calma = 0;
            jp.Ciclos = 0;
            DetenerSuFestin(p);
            bool seVaDelMundo = motivo == MotivoDeSalida.Desconexion || motivo == MotivoDeSalida.Muerte;
            if (seVaDelMundo)
            {
                // el punto de entrada queda apuntado y el cuerpo del servidor ya está en él: al volver, el jugador aparece allí — nunca colgado del cielo.
                _pendientes[p.name] = b.Retorno;
                p.position = b.Retorno - new Vector2(p.width * 0.5f, p.height * 0.5f);
                p.velocity = Vector2.Zero;
            }
            else
            {
                _pendientes.Remove(p.name);
            }
            if (motivo == MotivoDeSalida.Puerta) Llevar(p, b.Retorno);
            EnviarEstado(p, false, 0, 0, b.Retorno.X, b.Retorno.Y);
            Anunciar(p, motivo);
        }

        /// <summary>El jugador se fue del mundo SIN estar dentro: su retorno pendiente ya no hace falta.</summary>
        public static void OlvidarRetorno(Player p)
        {
            if (p == null) return;
            _pendientes.Remove(p.name);
        }

        /// <summary>¿El jugador tiene un retorno apuntado (se fue sin pasar por la puerta)?</summary>
        internal static bool HayRetornoPendiente(string nombre, out Vector2 retorno)
        {
            return _pendientes.TryGetValue(nombre ?? "", out retorno);
        }

        // ==================================================================
        //  LOS PAQUETES
        // ==================================================================

        /// <summary>El cliente pide salir por la puerta del pilar.</summary>
        public static void PedirSalir()
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) return;
            ModPacket paquete = AethonModPrueba.Instance.GetPacket();
            paquete.Write(MsgSalir);
            paquete.Send();
        }

        /// <summary>El cliente pide despertar a Aethon en el pilar de su bolsillo.</summary>
        public static void PedirInvocar()
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) return;
            ModPacket paquete = AethonModPrueba.Instance.GetPacket();
            paquete.Write(MsgInvocar);
            paquete.Send();
        }

        private static void EnviarEstado(Player p, bool dentro, int ox, int oy, float rx, float ry)
        {
            try
            {
                ModPacket paquete = AethonModPrueba.Instance.GetPacket();
                paquete.Write(MsgEstado);
                paquete.Write(dentro);
                paquete.Write(ox);
                paquete.Write(oy);
                paquete.Write(rx);
                paquete.Write(ry);
                if (Netplay.Clients[p.whoAmI].IsConnected()) paquete.Send(p.whoAmI);   // sin cliente conectado no hay a quién mandar
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
        }

        /// <summary>El reparto de los tres paquetes del bolsillo (lo llama el enrutador de la casa).</summary>
        public static void Recibir(byte tipo, BinaryReader lector, int quien)
        {
                    if (tipo == MsgEntrar)
            {
                // El servidor recibe el pedido de entrada y hace todo (ranura, foto,
                // estampado y teletransporte); la respuesta vuelve por MsgEstado.
                if (Main.netMode == NetmodeID.Server && quien >= 0 && quien < Main.maxPlayers)
                    SubmundoGrimorio.Entrar(Main.player[quien]);
                return;
            }
            try
            {
                bool autoridad = Main.netMode == NetmodeID.Server && quien >= 0 && quien < Main.maxPlayers;
                if (tipo == MsgSalir)
                {
                    if (autoridad) Salir(Main.player[quien]);
                    return;
                }
                if (tipo == MsgInvocar)
                {
                    if (autoridad) NPCs.AethonSellado.InvocarEnLaAutoridad(Main.player[quien]);
                    return;
                }
                if (tipo != MsgEstado || Main.netMode != NetmodeID.MultiplayerClient) return;
                bool dentro = lector.ReadBoolean();
                int ox = lector.ReadInt32();
                int oy = lector.ReadInt32();
                float rx = lector.ReadSingle();
                float ry = lector.ReadSingle();
                Player yo = Main.LocalPlayer;
                if (yo == null) return;
                JugadorEnBolsillo jp = yo.GetModPlayer<JugadorEnBolsillo>();
                bool yaEstaba = jp.Dentro;
                jp.Dentro = dentro;
                jp.OrigenX = dentro ? ox : 0;
                jp.OrigenY = dentro ? oy : 0;
                if (dentro && !yaEstaba) SubmundoGrimorio.LlegadaAlBolsillo(ox, oy);
                else if (!dentro && yaEstaba) SubmundoGrimorio.VueltaDelBolsillo(rx, ry);
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
        }

        // ==================================================================
        //  EL CICLO DEL SERVIDOR — cada tick
        // ==================================================================
        public override void PostUpdateWorld()
        {
            try { ActualizarBolsillos(); }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
        }

        /// <summary>El lazo del servidor: la vuelta de los desconectados, la muerte dentro,
        /// la salida por su cuenta y el reloj de calma de cada bolsillo.</summary>
        private void ActualizarBolsillos()
        {
            if (Main.netMode != NetmodeID.Server) return;
            try
            {
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p == null || !p.active) continue;
                    JugadorEnBolsillo jp = EstadoDe(p);
                    if (jp == null) continue;   // un hueco sin cliente de verdad no trae sus datos
                    jp.TicksEnMundo++;
                    if (!jp.Dentro)
                    {
                        // LA REUNIÓN: quien vuelve después de irse sin pasar por la puerta aparece en su punto de entrada.
                        Vector2 retorno;
                        if (jp.TicksEnMundo >= EsperaDeReunion && jp.TicksEnMundo <= EsperaDeReunion + 300 &&
                            _pendientes.TryGetValue(p.name, out retorno))
                        {
                            _pendientes.Remove(p.name);
                            Llevar(p, retorno);
                        }
                        continue;
                    }
                    if (p.dead)
                    {
                        Liberar(p, MotivoDeSalida.Muerte);
                        continue;
                    }
                    jp.TicksDentro++;
                    if (jp.TicksDentro > GraciaDeEntrada && !Contiene(jp.OrigenX, jp.OrigenY, p.Center, 6))
                    {
                        // se fue por otro camino (espejo, poción de regreso, otro mod): su bolsillo se devuelve
                        Liberar(p, MotivoDeSalida.SeFuePorSuCuenta);
                        continue;
                    }

                    // EL CICLO ETERNO DE LAS OLEADAS DEL HAMBRE — el mismo reloj de la partida individual, por jugador.
                    bool festinVivo;
                    try { festinVivo = GrimorioFuriaSistema.Activo; } catch { festinVivo = false; }
                    if (festinVivo)
                    {
                        jp.Calma = 0;
                        continue;
                    }
                    bool mundoLibre;
                    try { mundoLibre = GrimorioFuriaSistema.MundoLibre(); } catch { mundoLibre = false; }
                    if (!mundoLibre) continue;
                    if (++jp.Calma < CalmaTicks) continue;
                    jp.Calma = 0;
                    int nivel = 2;
                    try
                    {
                        Players.JugadorDeFragmentos sp = p.GetModPlayer<Players.JugadorDeFragmentos>();
                        if (sp != null) nivel = Math.Max(2, Math.Min(10, sp.FuriaNivel));
                    }
                    catch (Exception exRegistro) { RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
                    GrimorioFuriaSistema.Provocar(p, nivel, natural: false);
                    jp.Ciclos++;
                }
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
        }

        // ==================================================================
        //  EL ARCHIVO DEL MUNDO
        // ==================================================================
        public override void SaveWorldData(TagCompound tag)
        {
            try
            {
                List<TagCompound> vivos = new List<TagCompound>();
                for (int i = 0; i < _vivos.Count; i++)
                {
                    Bolsillo b = _vivos[i];
                    vivos.Add(new TagCompound
                    {
                        ["x"] = b.X,
                        ["y"] = b.Y,
                        ["n"] = b.Nombre ?? "",
                        ["rx"] = b.Retorno.X,
                        ["ry"] = b.Retorno.Y,
                    });
                }
                tag["bolsillosVivos"] = vivos;
                List<TagCompound> pendientes = new List<TagCompound>();
                foreach (KeyValuePair<string, Vector2> kv in _pendientes)
                {
                    pendientes.Add(new TagCompound
                    {
                        ["n"] = kv.Key,
                        ["x"] = kv.Value.X,
                        ["y"] = kv.Value.Y,
                    });
                }
                tag["retornosPendientes"] = pendientes;
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
        }

        public override void LoadWorldData(TagCompound tag)
        {
            _cargados.Clear();
            _pendientes.Clear();
            try
            {
                IList<TagCompound> vivos = tag.GetList<TagCompound>("bolsillosVivos");
                for (int i = 0; i < vivos.Count; i++) _cargados.Add(vivos[i]);
                IList<TagCompound> pendientes = tag.GetList<TagCompound>("retornosPendientes");
                for (int i = 0; i < pendientes.Count; i++)
                {
                    string n = pendientes[i].GetString("n");
                    if (string.IsNullOrEmpty(n)) continue;
                    _pendientes[n] = new Vector2(pendientes[i].GetFloat("x"), pendientes[i].GetFloat("y"));
                }
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
        }

        /// <summary>Los bolsillos que el archivo trajo vivos (el servidor se cayó con alguien dentro) se borran del cielo y sus dueños pasan a la lista de retornos.</summary>
        public static int LimpiarBolsillosGuardados()
        {
            int limpiados = 0;
            try
            {
                int piel = ModContent.TileType<Tiles.BordeDelBolsilloBloque>();
                int pilar = ModContent.TileType<Tiles.PilarPrismaBloque>();
                for (int i = 0; i < _cargados.Count; i++)
                {
                    TagCompound t = _cargados[i];
                    int x = t.GetInt("x");
                    int y = t.GetInt("y");
                    if (x < 1 || y < 1 || x + Ancho + 1 > Main.maxTilesX || y + Alto + 1 > Main.maxTilesY) continue;
                    for (int tx = x; tx < x + Ancho; tx++)
                    {
                        for (int ty = y; ty < y + Alto; ty++)
                        {
                            Tile tile = Main.tile[tx, ty];
                            if (!tile.HasTile) continue;
                            ushort tipo = tile.TileType;
                            if (tipo == piel || tipo == pilar || tipo == TileID.Obsidian) tile.ClearEverything();
                        }
                    }
                    EnviarRectangulo(x, y);
                    string n = t.GetString("n");
                    if (!string.IsNullOrEmpty(n)) _pendientes[n] = new Vector2(t.GetFloat("rx"), t.GetFloat("ry"));
                    limpiados++;
                }
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("BolsillosInterior", exRegistro); }
            _cargados.Clear();
            return limpiados;
        }

        public override void OnWorldLoad()
        {
            if (Main.netMode == NetmodeID.Server) LimpiarBolsillosGuardados();
            else _cargados.Clear();
        }

        public override void ClearWorld()
        {
            _vivos.Clear();
            _pendientes.Clear();
            _cargados.Clear();
            _sinModPlayers.Clear();
        }
    }
}
