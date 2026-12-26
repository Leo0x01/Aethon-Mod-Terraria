// AethonArnes/Sistema.cs — v2 del arnés (solo sandbox; NUNCA se publica).
// Corre en el servidor dedicado de tModLoader: invoca al jefe, mantiene vivo a
// un JUGADOR FALSO, fuerza las fases, MIDE (contactos geométricos, distancias,
// natalidad de los tentáculos, línea de tiempo de ataques) y en modo dibujo
// ejecuta los PreDraw/PostDraw con un SpriteBatch REAL bajo el protocolo de
// lote de vanilla, con las texturas de la casa inyectadas en el servidor.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.NPCs;
using AethonMod.Content.Projectiles.Jefes;
using AethonMod.Content.VFX;
using Fna3d = Microsoft.Xna.Framework.Graphics.FNA3D;
using DrawData = Terraria.DataStructures.DrawData;
using PlayerDrawSet = Terraria.DataStructures.PlayerDrawSet;

namespace AethonArnes
{
    public partial class ArnesSistema : ModSystem
    {
        // ── la configuración (variables de entorno ARNES_*) ──
        private static string _modo = "ai";
        private static string _nombre = "arnes";
        private static string _raizMod = "/home/z/my-project/mod/AethonMod";
        private static int _total, _fase2, _fase3, _cada;
        private static bool _forzarFases = true, _dibujarCine = true, _texturasListas;
        private static readonly string Salida = "/home/z/my-project/arnes/salida";

        // ── la medición ──
        private sealed class Estadistica
        {
            public int Ticks, Veces, ContactoProy, EventosProy, ContactoTentaculo, ContactoCuerpo, Pico;
            public long Potencial;
            public float DistMin = float.MaxValue, DistMax, DistSum;
            public int DistN;
            public readonly List<int> Duraciones = new();
            public override string ToString()
            {
                string dur = Duraciones.Count > 0 ? string.Join("/", Duraciones) : "—";
                string dist = DistN > 0
                    ? DistMin.ToString("0") + ".." + DistMax.ToString("0") + " (media " + (DistSum / DistN).ToString("0") + ")"
                    : "—";
                return Veces + " ejec. · duración " + dur + " t · pico proyectiles " + Pico
                    + " · CONTACTO proyectiles " + ContactoProy + " t / " + EventosProy + " eventos (potencial " + Potencial + ")"
                    + " · contacto tentáculos " + ContactoTentaculo + " t · contacto cuerpo " + ContactoCuerpo + " t"
                    + " · distancia jefe-presa " + dist;
            }
        }

        private sealed class Rastro
        {
            public bool Visto;
            public Vector2 Nacio;
            public float DistJefe, DistMuñeco;
            public int SinContacto = 999;
        }

        private static int _tick, _idxJefe = -1, _vidaAntes = -1, _maxProys, _maxTentaculos, _nan, _autoVeces, _fotos, _fase = 1;
        private static int _amistosos, _nacenDelJugador, _esbirrosMax, _esbirrosNacidos, _autoEsbirro;
        // v6.205 — LA LEY DE LA DISTANCIA y EL JUICIO SOLAR, vigilados
        private static float _velJefeMax;             // la velocidad de crucero más alta vista
        private static int _velFallos;                // cuántas veces rompió el tope de 17,5 px/t
        private static int _solesNacidos, _solesEstrellados;   // el juicio solar: la lluvia y los impactos
        // v6.207 — LA BOLSA DE LA SFORJA: llegó al entrar · abierta y verificada
        // (v6.210 — _bolsaLlegó/_bolsaVerificada MURIERON con la bolsa de la SForja)
        private static readonly bool[] _solEstrelladoVisto = new bool[Main.maxProjectiles];
        private static int _tickNacio, _tickPeleo, _rugidoDesde = -1, _rugidos, _tentaculosAhora;
        private static int _ultimoEstado = -1, _estadoDesde, _ultimoAtaque = -1, _ataqueDesde;
        private static int _pintadosMin = int.MaxValue, _pintadosSum, _dibujadosTotal;
        private static int _fallosCasaVistos = -1;
        private static long _autoTotal, _potencialTotal, _potencialTentaculos;
        private static float _distJefeAlNacerMin = float.MaxValue, _distJefeAlNacerMax, _distMuñecoAlNacerMin = float.MaxValue;
        private static int _nacimientosTentaculo;
        private static Vector2 _centro;
        private static bool _forzada2, _forzada3, _terminado, _preparado, _hiloApagado, _jefeTocado;
        private static readonly HashSet<int> _ataquesVistos = new();
        private static readonly HashSet<string> _tiposVistos = new(), _tiposAmistosos = new(), _esbirrosVistos = new();
        private static readonly HashSet<string> _firmasViolacion = new(), _avisos = new();
        private static readonly HashSet<int> _esbirrosConocidos = new();
        private static readonly List<string> _lineas = new();
        private static readonly Dictionary<int, Estadistica> _porAtaque = new();
        private static readonly Dictionary<string, int> _nacimientosPorTipo = new();
        private static Rastro[] _rastros;
        private static Estadistica _actual;

        // ── el gestor gráfico prestado y el detector de saltos (v6.201) ──
        // El servidor dedicado NUNCA crea Main.graphics (Main.cs: «if (!dedServ)
        // graphics = new GraphicsDeviceManager(this)») y las bibliotecas de la casa
        // que dibujan PRIMITIVAS (Efectos.Cintas) lo leen. Sin prestarlo, el arnés
        // acusaba «FALLO en Efectos.Cintas» de un dibujo que en el cliente real funciona.
        private static GraphicsDeviceManager _graficos;
        private static Vector2 _jefeAntes, _muñecoAntes;
        private static bool _huboAntes;
        private static int _saltos;
        // v6.235 — el banco del definitivo lo suelta mientras las sombras de la
        // página ARRASTRAN al muñeco hasta debajo del dios (si el arnés lo
        // sujetara del óvalo, el arrastre no se dejaría medir).
        private static bool _muñecoSuelto;

        // ── v6.203 — LA CINEMÁTICA DE MUERTE (ARNES_MUERTE_SEG · ARNES_MUERTE_MODO),
        //    EL ATAQUE FORZADO (ARNES_ATAQUE) y EL ESTIRAMIENTO DE LAS SOMBRAS ──
        private const int BRUMAS_ESPERADAS = 80;                 // BrumaDeLaMuerteProyectil.CUANTAS
        private static int _muerteEn = -1;                       // el tick del golpe letal (−1: no hay cine de muerte)
        private static bool _muerteDirecta;                      // B: life = 0 + checkDead (el golpe real) · A: la vida queda en 1
        private static bool _muerteDisparada, _muerteJefeCaido, _muerteVioUnaBruma;
        private static int _muerteTickDisparo = -1, _muerteTickCaida = -1, _muerteTickFinBrumas = -1, _muerteTickPrimeraBruma = -1;
        private static int _muerteBrumasMax, _muerteSinEstado, _muerteFallo, _muerteVivasAlCerrar = -1;
        private static int _muerteTragoVistas;
        private static float _muerteDistTragoMax, _muerteDistTragoSum;
        private static int _muerteDistTragoN;
        private static Vector2 _centroMuñecoDuranteIA;           // el centro del muñeco cuando corrió la IA de los proyectiles
        private static readonly int[] _muertePorFase = new int[5];
        private static readonly int[] _muertePrimeraEnFase = { -1, -1, -1, -1, -1 };
        private static int _ataqueForzado = -1, _ataqueForzadoVeces;      // (el PUESTO dentro de _ataqueLista)
        private static int[] _ataqueLista = new int[0];
        private static bool _ataqueForzadoVisto;
        private static int _ataqueForzadoRacha;
        private static int _forzarDesde;                                  // el tick desde el que se impone la lista
        private static System.Reflection.FieldInfo _campoAtaque, _campoPaso;
        private static System.Reflection.MethodInfo _metodoDespedir;   // DespedirLasFiguras (el cambio de ataque de verdad)
        // la distancia PUNTA–DIOS de las sombras de la corona (Total > 1), por modo:
        // 0 órbita · 1 latigazo · 2 extendida (la página gigante) · 3 recogerse
        private static readonly List<float>[] _sombraDist = { new List<float>(), new List<float>(), new List<float>(), new List<float>() };
        private static readonly int[] _sombraModoVisto = new int[Main.maxProjectiles];   // por sombra: el modo que tenía el tick anterior
        private static readonly int[] _sombraModoDesde = new int[Main.maxProjectiles];   // por sombra: desde qué tick está en ese modo
        // v6.203 — LAS RUNAS DE LAS FIGURAS (nacen en las puntas y vuelan sin morder hasta su sitio)
        private static readonly bool[] _figuraVista = new bool[Main.maxProjectiles];
        private static int _figurasNacidas, _figurasMax, _figurasAhora, _figurasVolando, _figurasVolandoHostil;

        // ── v6.215 — EL BANCO DE VUELO (modo «banco» · ARNES_MONTURA = «escoba» o «mod») ──
        // La verdad del juego sobre UNA montura, medida con el código del juego: monta
        // al muñeco, lo deja en el aire SIN teletransportarlo y aprieta y suelta los
        // controles por fases. Anota tick a tick el estado de animación que el juego
        // le dio a la montura, si el juego dice que puede flotar, su velocidad y su
        // fatiga. Nació para responder, sin adivinar, «¿cómo vuela la escoba de bruja?».
        private static string _bancoMontura = "escoba";
        private static readonly List<string> _bancoLineas = new();
        private static int _bancoFase = -1;
        private static Vector2 _bancoY0;
        private const int BANCO_INICIO = 40, BANCO_FASE_TICKS = 60, BANCO_FASES = 19;
        private static readonly string[] BANCO_NOMBRES =
        {
            "en el aire: salto apretado", "sin controles", "abajo apretado", "abajo apretado (2)",
            "abajo apretado (3): hasta el suelo", "en el suelo: nada", "en el suelo: derecha", "en el suelo: nada (frenar)",
            "en el suelo: salto apretado", "en el aire: izquierda + salto", "abajo apretado", "abajo apretado (2)",
            "abajo apretado (3): hasta el suelo", "en el suelo: arriba (despegue)", "sin controles", "abajo apretado",
            "abajo apretado (2)", "abajo apretado (3): hasta el suelo", "en el suelo: derecha (bloque a media altura y rampa)"
        };
        // una línea por tick con lo que el juego dejó (para comparar dos corridas número a número)
        private static readonly List<string> _bancoTraza = new();

        // EL TERRENO DE PRUEBA: a la derecha del punto de aparición, sobre la fila del suelo,
        // cuatro bloques en rampa (columnas +12..+15), hechos con la función del juego que los
        // martilla. Con «poner=false» la rampa vuelve a ser un bloque entero.
        private static string BancoTerreno(bool poner)
        {
            int fx = Main.spawnTileX, fy = Main.spawnTileY;
            var hecho = new StringBuilder();
            var tierra = new StringBuilder();

            // v6.215 — EL TERRENO DETERMINISTA: el banco compara la escoba y
            // la montura del mod TICK A TICK, y el mundo que genera el server
            // es distinto en cada corrida (el muñeco de la escoba corría y
            // CHOCABA contra una colina del azar más allá de la pista corta:
            // 318 px y frenazo). LA CURA: el banco SE FABRICA su pista —
            // fila del suelo LLENA (columnas −4..+120: sin huecos ni colinas
            // bajo el muñeco EN TODO su recorrido), 60 filas DESPEJADAS
            // encima (el vuelo nunca choca con un techo del azar) y sin
            // líquidos (el agua haría «mojado», otro estado). Todo con las
            // escrituras crudas del Tile (HasTile/BlockType/LiquidAmount)
            // para que la colisión sea la de verdad.
            int cambios = 0;
            for (int dx = -4; dx <= 120; dx++)
            {
                // LA PISTA: la fila del suelo, de tierra, SIN huecos
                Tile suelo = Main.tile[fx + dx, fy];
                if (!suelo.HasTile || suelo.BlockType != BlockType.Solid)
                { suelo.HasTile = true; suelo.BlockType = BlockType.Solid; suelo.TileType = TileID.Dirt; cambios++; }
                // EL CIELO: 60 filas encima, limpias de bloques y de líquidos
                for (int dy = 1; dy <= 60; dy++)
                {
                    Tile aire = Main.tile[fx + dx, fy - dy];
                    if (aire.HasTile && Main.tileSolid[aire.TileType] && !Main.tileSolidTop[aire.TileType])
                    { aire.HasTile = false; cambios++; }
                    if (aire.LiquidAmount > 0) { aire.LiquidAmount = 0; cambios++; }
                }
            }
            for (int i = 1; i <= 18; i++)
                if (Main.tile[fx + i, fy].HasTile) tierra.Append('+');
                else tierra.Append('.');
            for (int i = 12; i <= 15; i++)
            {
                if (!Main.tile[fx + i, fy].HasTile) continue;
                bool ok = WorldGen.SlopeTile(fx + i, fy, poner ? (int)SlopeType.SlopeDownRight : (int)SlopeType.Solid, false);
                hecho.Append(" +").Append(i).Append(ok ? "r" : "¡fallo!");
            }
            Registrar("BANCO TERRENO: fila " + fy + " · pista determinista (" + cambios + " toques) · suelo en las columnas +1..+18: " + tierra + " · rampa " + (poner ? "puesta" : "quitada") + " en" + hecho);
            return hecho.ToString();
        }

        private static void Registrar(string texto)
        {
            string linea = "[t=" + (_tick / 60.0).ToString("0.00") + "s] " + texto;
            _lineas.Add(linea);
            Console.WriteLine("ARNES " + linea);
        }

        private static void AvisoUnaVez(string firma, string texto)
        {
            if (_avisos.Add(firma)) Registrar("AVISO: " + texto);
        }

        // ── EL LATIDO DEL SERVIDOR ──
        // Un servidor dedicado sin clientes NO actualiza el mundo: su bucle solo
        // llama a Main.Update si Netplay.HasClients, y su hilo propio desactiva a
        // Main.player[i] de cada hueco sin conexión. El arnés apaga ese hilo y
        // marca HasClients en cada latido para que el mundo tickee.
        private static void Latido()
        {
            if (!_hiloApagado)
            {
                _hiloApagado = true;
                Netplay.Disconnect = true;
                System.Threading.Thread.Sleep(300);
                Netplay.Disconnect = false;
            }
            Netplay.HasClients = true;
        }

        public override void OnWorldLoad()
        {
            Main.OnTickForThirdPartySoftwareOnly += Latido;
        }

        // ── LA SONDA DEL MOTOR DE HACES (v6.222) ────────────────────────────
        // El ancho de un haz de la librería (Efectos.Conducto.AnchoDe) tiene un
        // factor Utils.GetLerpValue(1.01f, 0.7f, progreso) con from > to: la
        // documentación del juego no dice qué devuelve en ese caso y del
        // resultado depende si el haz del jefe hiere donde se ve. Se mide AQUÍ,
        // dentro del juego de verdad, y se registra el semiancho que hiere a
        // 3000 px de la boca (el banco «densidad» de la v6.221 medía el cono
        // del haz VIEJO del Sello; esto mide el motor NUEVO de la librería).
        private static void SondaDelMotorDeHaces()
        {
            float a1 = Utils.GetLerpValue(1.01f, 0.7f, 0.2f, true);
            float a2 = Utils.GetLerpValue(1.01f, 0.7f, 0.5f, true);
            float a3 = Utils.GetLerpValue(1.01f, 0.7f, 0.7f, true);
            float a4 = Utils.GetLerpValue(1.01f, 0.7f, 0.84f, true);
            float cierre = Utils.GetLerpValue(360f, 300f, 200f, true);   // el cierre del motor: debería ser 1
            Registrar("SONDA DEL MOTOR · GetLerpValue(1.01→0.7) en 0.2/0.5/0.7/0.84 = "
                + a1.ToString("0.###", CultureInfo.InvariantCulture) + " / "
                + a2.ToString("0.###", CultureInfo.InvariantCulture) + " / "
                + a3.ToString("0.###", CultureInfo.InvariantCulture) + " / "
                + a4.ToString("0.###", CultureInfo.InvariantCulture)
                + " · cierre (360→300) en t=200 = " + cierre.ToString("0.###", CultureInfo.InvariantCulture)
                + " (debería ser 1)");
            // El semiancho que hiere a 3000 px de la boca con el perfil del haz
            // del jefe (Ira: Ancho 0.85 · Aguja 1): AnchoDe tal cual el motor.
            global::AethonMod.Content.VFX.PerfilDeHaz perfil =
                new global::AethonMod.Content.VFX.ConductaIraDelJefe().Perfil;
            for (int k = 1; k <= 3; k++)
            {
                float distancia = 1000f * k;
                float progreso = distancia / perfil.Largo;
                float semiancho = SemianchoDeHaces(perfil, progreso);
                Registrar("SONDA DEL MOTOR · el haz del jefe a " + distancia.ToString("0", CultureInfo.InvariantCulture)
                    + " px de la boca (fracción " + progreso.ToString("0.###", CultureInfo.InvariantCulture)
                    + " de un conducto de " + perfil.Largo.ToString("0", CultureInfo.InvariantCulture)
                    + " px): semiancho que hiere " + semiancho.ToString("0", CultureInfo.InvariantCulture)
                    + " px · ángulo " + (MathHelper.ToDegrees(MathF.Atan2(semiancho, distancia))).ToString("0.0", CultureInfo.InvariantCulture)
                    + "° · el cono VIEJO del RC2 tenía media apertura de 0,20 rad (11,5°)");
            }
        }

        /// <summary>Efectos.Conducto.AnchoDe con tiempo 0, tamaño 1 y sin
        /// cierre: el ancho en pleno disparo (lo que el banco lateral mide).</summary>
        private static float SemianchoDeHaces(global::AethonMod.Content.VFX.PerfilDeHaz perfil, float progreso)
        {
            float arranque = MathF.Pow(MathF.Max(0f, progreso), 0.8f);
            float tope = MathF.Cbrt(Utils.GetLerpValue(1.01f, 0.7f, progreso, true));
            float aguja = MathHelper.Lerp(1f, perfil.Aguja,
                MathF.Pow(Utils.GetLerpValue(0.84f, 1f, progreso, true), 1.35f));
            return arranque * tope * aguja * 3500f * perfil.Ancho
                * (1.1f + MathF.Cos(0f) * (0.08f - progreso * 0.06f));
        }

        public override void OnWorldUnload()
        {
            Main.OnTickForThirdPartySoftwareOnly -= Latido;
            Netplay.HasClients = false;
            _tick = 0; _idxJefe = -1; _vidaAntes = -1; _maxProys = 0; _maxTentaculos = 0; _nan = 0; _autoVeces = 0; _fotos = 0;
            _autoTotal = 0; _potencialTotal = 0; _potencialTentaculos = 0; _fase = 1;
            _amistosos = 0; _nacenDelJugador = 0; _esbirrosMax = 0; _esbirrosNacidos = 0; _autoEsbirro = 0;
            _tickNacio = 0; _tickPeleo = 0; _rugidoDesde = -1; _rugidos = 0; _tentaculosAhora = 0;
            _velJefeMax = 0f; _velFallos = 0; _solesNacidos = 0; _solesEstrellados = 0;
            Array.Clear(_solEstrelladoVisto, 0, _solEstrelladoVisto.Length);

            _ultimoEstado = -1; _estadoDesde = 0; _ultimoAtaque = -1; _ataqueDesde = 0;
            _pintadosMin = int.MaxValue; _pintadosSum = 0; _dibujadosTotal = 0; _fallosCasaVistos = -1;
            _distJefeAlNacerMin = float.MaxValue; _distJefeAlNacerMax = 0; _distMuñecoAlNacerMin = float.MaxValue; _nacimientosTentaculo = 0;
            _forzada2 = _forzada3 = _terminado = _preparado = _hiloApagado = _jefeTocado = _texturasListas = false;
            _ataquesVistos.Clear(); _tiposVistos.Clear(); _tiposAmistosos.Clear(); _esbirrosVistos.Clear(); _esbirrosConocidos.Clear();
            _firmasViolacion.Clear(); _avisos.Clear(); _lineas.Clear(); _porAtaque.Clear(); _nacimientosPorTipo.Clear();
            _rastros = null; _actual = null;
            _muerteEn = -1; _muerteDirecta = _muerteDisparada = _muerteJefeCaido = _muerteVioUnaBruma = false;
            _muerteTickDisparo = _muerteTickCaida = _muerteTickFinBrumas = _muerteTickPrimeraBruma = -1;
            _muerteBrumasMax = _muerteSinEstado = _muerteFallo = _muerteTragoVistas = _muerteDistTragoN = 0;
            _muerteDistTragoMax = _muerteDistTragoSum = 0f; _muerteVivasAlCerrar = -1;
            Array.Clear(_muertePorFase, 0, _muertePorFase.Length);
            for (int i = 0; i < _muertePrimeraEnFase.Length; i++) _muertePrimeraEnFase[i] = -1;
            _ataqueForzado = -1; _ataqueForzadoVeces = 0; _centroMuñecoDuranteIA = Vector2.Zero;
            _ataqueLista = new int[0]; _ataqueForzadoVisto = false; _ataqueForzadoRacha = 0; _forzarDesde = 0;
            _figurasNacidas = _figurasMax = _figurasAhora = _figurasVolando = _figurasVolandoHostil = 0; Array.Fill(_figuraVista, false);
            for (int i = 0; i < 4; i++) _sombraDist[i].Clear();
            Array.Fill(_sombraModoVisto, -1); Array.Fill(_sombraModoDesde, 0);
        }

        public override void PostUpdateWorld()
        {
            if (Main.netMode != NetmodeID.Server || _terminado) return;
            try { Paso(); }
            catch (Exception ex)
            {
                Registrar("FALLO DEL ARNÉS: " + ex);
                Terminar(3);
            }
        }

        private static void Preparar()
        {
            _modo = (Environment.GetEnvironmentVariable("ARNES_MODO") ?? "ai").Trim().ToLowerInvariant();
            // v6.215 — el banco de vuelo: qué montura se prueba
            _bancoMontura = (Environment.GetEnvironmentVariable("ARNES_MONTURA") ?? "escoba").Trim().ToLowerInvariant();
            _nombre = (Environment.GetEnvironmentVariable("ARNES_NOMBRE") ?? "arnes").Trim();
            _raizMod = (Environment.GetEnvironmentVariable("ARNES_RAIZ_MOD") ?? _raizMod).Trim();
            int segundos = int.TryParse(Environment.GetEnvironmentVariable("ARNES_SEGUNDOS"), out int s) ? s : 60;
            int f2 = int.TryParse(Environment.GetEnvironmentVariable("ARNES_FASE2_SEG"), out int a) ? a : 18;
            int f3 = int.TryParse(Environment.GetEnvironmentVariable("ARNES_FASE3_SEG"), out int b) ? b : 38;
            _cada = int.TryParse(Environment.GetEnvironmentVariable("ARNES_CADA"), out int c) ? c : 30;
            _forzarFases = (Environment.GetEnvironmentVariable("ARNES_SINFASE") ?? "0").Trim() != "1";
            _dibujarCine = (Environment.GetEnvironmentVariable("ARNES_CINE") ?? "1").Trim() != "0";
            // v6.203 — LA CINEMÁTICA DE MUERTE: a los ARNES_MUERTE_SEG segundos el dios recibe el golpe
            // letal (A: su vida queda en 1 — el caso de la carta · B: life = 0 + checkDead, el golpe real);
            // el arnés NO corta cuando el dios cae: sigue midiendo las brumas hasta que no quede ninguna
            _muerteEn = int.TryParse(Environment.GetEnvironmentVariable("ARNES_MUERTE_SEG"), out int muerteSeg) && muerteSeg > 0 ? muerteSeg * 60 : -1;
            _muerteDirecta = (Environment.GetEnvironmentVariable("ARNES_MUERTE_MODO") ?? "a").Trim().ToLowerInvariant().StartsWith("b");
            // v6.203 — EL ATAQUE FORZADO: un número («15») o una LISTA («1;2;3;4;17»): cada
            // uno corre UNA vez, en orden, y al agotarse la elección vuelve a ser del dios
            string textoAtaques = (Environment.GetEnvironmentVariable("ARNES_ATAQUE") ?? "").Trim();
            if (textoAtaques.Length > 0)
            {
                string[] piezas = textoAtaques.Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                _ataqueLista = Array.FindAll(Array.ConvertAll(piezas, p => int.TryParse(p, out int v) ? v : -1), v => v >= 0);
            }
            _ataqueForzado = _ataqueLista.Length > 0 ? 0 : -1;
            _forzarDesde = int.TryParse(Environment.GetEnvironmentVariable("ARNES_FORZAR_DESDE_SEG"), out int desdeSeg) ? desdeSeg * 60 : 0;
            _total = segundos * 60; _fase2 = f2 * 60; _fase3 = b * 60;
            if (_muerteEn > 0 && _total < _muerteEn + 3600) _total = _muerteEn + 3600;   // un minuto de margen para el cine
            Directory.CreateDirectory(Salida);
            foreach (string f in Directory.GetFiles(Salida, _nombre + "_*.png")) File.Delete(f);

            // el búfer de red del hueco 0: sin él, los sistemas de eco del mod
            // no encuentran el mensaje del jugador falso y ensucian el log (ruido del arnés).
            // (en un servidor sin clientes los huecos de red vienen vacíos)
            int huecos = 0;
            for (int i = 0; i < 256; i++)
            {
                if (NetMessage.buffer[i] == null) { NetMessage.buffer[i] = new MessageBuffer(); huecos++; }
                if (Netplay.Clients[i] == null) { Netplay.Clients[i] = new RemoteClient(); huecos++; }
            }
            Registrar("red: huecos de red creados por el arnés = " + huecos + " · Clients[0]=" + (Netplay.Clients[0] != null)
                + " · buffer[0]=" + (NetMessage.buffer[0] != null) + " · broadcast[0]=" + NetMessage.buffer[0].broadcast);
            // el conector falso del hueco 0: los sistemas de red del mod hacen
            // Clients[i].Socket.AsyncSend al mandar un eco, y el hueco sin
            // conector es un NRE (ruido del arnés, no del mod)
            Netplay.Clients[0].Socket ??= new EnchufeFalso();
            Netplay.Clients[0].Id = 0;
            // EL ALIADO CONECTADO (v6.217): el aliado (hueco 1) nace como un
            // jugador conectado de verdad y el juego lo actualiza; el mod le
            // manda sus ecos de red con ModPacket.Send(1), que usa
            // Clients[1].Socket sin mirar si existe. Sin conector es un NRE
            // dentro de tModLoader (ruido del arnés, no del mod: un cliente
            // conectado de verdad trae su conector).
            Netplay.Clients[1].Socket ??= new EnchufeFalso();
            Netplay.Clients[1].Id = 1;
            Registrar("red: el hueco 1 (el aliado) trae conector falso=" + (Netplay.Clients[1].Socket != null) + " · Id=" + Netplay.Clients[1].Id);

            _centro = new Vector2(Main.spawnTileX * 16f + 8f, Main.spawnTileY * 16f + 8f);
            // el JUGADOR FALSO (hueco 0): vivo, con mucha vida, sin defensa
            Player p = Main.player[0];
            p.whoAmI = 0;
            p.active = true;
            p.dead = false;
            p.statLifeMax = p.statLifeMax2 = 1000000;
            p.statLife = 1000000;
            p.Center = _centro;

            // v6.215 — EL BANCO DE VUELO no pelea: sin jefe, y el muñeco nace en el aire
            if (_modo == "banco")
            {
                _idxJefe = -1;
                _rastros = new Rastro[Main.maxProjectiles];
                Registrar("modo=banco · sin jefe · montura a probar=" + _bancoMontura
                    + " · mundo " + (Main.expertMode ? "experto" : "normal"));
                _preparado = true;
                return;
            }

            // v6.218 — los bancos «guardado» y «red» tampoco necesitan jefe
            if (_modo == "vacio" || _modo == "mbanco" || _modo == "guardado" || _modo == "red") { PrepararSinJefeV6217(); return; }   // v6.217
            if (_modo == "vidadios") { PrepararSinJefeV6217(); return; }   // v6.219: el banco del nacer (mide la vida AL NACER; no pelea)
            if (_modo == "estelas") { PrepararSinJefeV6217(); return; }
            if (_modo == "recuerdo222") { PrepararSinJefeV6217(); return; }   // v6.222: los seis haces nuevos del jefe Aethon Recuerdo (el banco crea a su propio jefe)
            if (_modo == "runas222") { PrepararSinJefeV6217(); return; }   // v6.222: la capa de runas del Recuerdo y sus tres polvos (auditoría de texturas y física de polvo)
            if (_modo == "cubosolar224") { PrepararSinJefeV6217(); return; }   // v6.224: el Cubo Solar rehecho (siete texturas, el contrato del cubo 3D, fases, multi-hit, estallido y entrega)
            if (_modo == "armas225") { PrepararSinJefeV6217(); return; }       // v6.225: el borrado de las diez armas de estela y el Cubo Solar visible
            if (_modo == "sonda227") { PrepararSinJefeV6217(); return; }       // v6.227: la sonda y la telemetría del cubo, en el dispositivo de software
            if (_modo == "dodecaedro230") { PrepararSinJefeV6217(); return; }   // v6.230: el Dodecaedro Solar (geometría, texturas, sonidos y vuelo)
            if (_modo == "icosaedro231") { PrepararSinJefeV6217(); return; }   // v6.231: el Icosaedro Solar (la tercera figura)
            if (_modo == "figuras233") { PrepararSinJefeV6217(); return; }   // v6.233: la carta de las figuras, el Arsenal y el linaje
            if (_modo == "estelar224") { PrepararSinJefeV6217(); return; }     // v6.224: el Andar Estelar (daño +10 % en el grimorio y uso libre desde la montura)
            if (_modo == "llegada240") { PrepararSinJefeV6217(); return; }     // v6.240: la llegada sin jefe (la tinta al entrar, los tres caminos al cielo, el libro y el altar, la toma sin fantasma)
            if (_modo == "cima244") { PrepararSinJefeV6217(); return; }         // v6.244: la cima del dios (la puerta 120, el crédito, el botín, el Recuerdo sin corona, los relojes por red y el encuentro de dos Eternos)
            if (_modo == "hambre245") { PrepararSinJefeV6217(); return; }       // v6.245: los dos relojes del hambre (la tabla, la decisión, el reloj interno de PostUpdate, la saciedad y cada jugador con su reloj)
            if (_modo == "fases246") { PrepararSinJefeV6217(); return; }         // v6.246: las tres fases y su coreografía (la rueda solar, el recuerdo convocado, el frenesí, el duelo)
            if (_modo == "eventos247") { PrepararSinJefeV6217(); return; }       // v6.247: las frases del grimorio en los eventos de Terraria
            if (_modo == "grito247") { PrepararSinJefeV6217(); return; }         // v6.247: el grito de cambio de fase con ondas de mapa entero
            if (_modo == "burla248") { PrepararSinJefeV6217(); return; }
            if (_modo == "altar249") { PrepararSinJefeV6217(); return; }
            if (_modo == "menu250") { PrepararSinJefeV6217(); return; }   // v6.250: el telón del menú sobre los personajes guardados (el banco no pelea)
            if (_modo == "final250") { PrepararSinJefeV6217(); return; }   // v6.250: el final del definitivo y los pernos que persiguen   // v6.249: la puerta en multijugador   // v6.248: la burla ante la muerte (una de cada diez muertes, por la voz, nunca por chat)
            if (_modo == "pelea251") { PrepararSinJefeV6217(); return; }   // v6.251: el juez del exterior, la toma del grimorio y el deambular del recuerdo de luz
            if (_modo == "llegada251") { PrepararSinJefeV6217(); return; }   // v6.251: la llegada del dios al mundo normal en multijugador (la escena entera)
            if (_modo == "prueba06251") { PrepararSinJefeV6217(); return; }   // v6.251: la versión de prueba 0.6.251 (cero regalos, sólo La Llegada)
            if (_modo == "carta252") { PrepararSinJefeV6217(); return; }   // v6.252: la carta del menú y del sello (todo estático)
            SondaDelMotorDeHaces();   // v6.222 — la medida del GetLerpValue del juego y del semiancho del haz del jefe (una vez por corrida)
            InstalarContadorRC2();   // v6.217: cada RC2 que nace queda anotado
            // EL JEFE: nace 300 px sobre el punto de aparición en estado NACER (lo
            // mismo que hace AethonSellado.Invocar)
            _idxJefe = NPC.NewNPC(p.GetSource_FromThis(), (int)_centro.X, (int)_centro.Y - 300,
                ModContent.NPCType<AethonSellado>(), 0, 0f, 0f, 0f, 0);
            _tickNacio = _tick;
            _rastros = new Rastro[Main.maxProjectiles];
            Registrar("modo=" + _modo + " · jefe en el hueco " + _idxJefe + " · mundo "
                + (Main.expertMode ? "experto" : "normal") + " · vida del jefe " + Main.npc[_idxJefe].lifeMax
                + " · daño del jefe " + Main.npc[_idxJefe].damage + " · forzar fases=" + _forzarFases);
            if (_muerteEn > 0)
                Registrar("CINE DE MUERTE: el golpe letal llega en el tick " + _muerteEn + " ("
                    + (_muerteDirecta ? "B: life = 0 + checkDead" : "A: la vida queda en 1") + ")");
            if (_ataqueForzado >= 0)
                Registrar("ATAQUE FORZADO: " + string.Join(" → ", _ataqueLista) + " (en pelea desde el tick " + _forzarDesde + ": uno cada vez, en orden)");
            _preparado = true;
        }

        private static void Paso()
        {
            _tick++;
            if (!_preparado)
            {
                if (_tick < 30) return;
                ReiniciarV6217();   // v6.217
                Preparar();
                return;
            }
            // v6.215 — EL BANCO DE VUELO corre aparte (sin jefe, sin teletransportar al muñeco)
            if (_modo == "banco") { PasoBanco(); return; }
            if (_modo == "mbanco") { PasoMBanco(); return; }   // v6.217
            if (_modo == "vacio") { PasoVacio(); return; }     // v6.217
            if (_modo == "guardado") { PasoGuardado(); return; }   // v6.218: lo guardado vuelve íntegro
            if (_modo == "red") { PasoRed(); return; }             // v6.218: lo escrito es lo leído
            if (_modo == "vidadios") { PasoVidaDios219(); return; }   // v6.219: el incremento del grimorio en la vida del dios
            if (_modo == "estelas") { PasoEstelas220(); return; }
            if (_modo == "recuerdo222") { PasoRecuerdo222(); return; }   // v6.222: los seis haces nuevos del jefe Aethon Recuerdo
            if (_modo == "runas222") { PasoRunas222(); return; }   // v6.222: la capa de runas del Recuerdo y sus tres polvos
            if (_modo == "cubosolar224") { PasoCubosolar224b(); return; }   // v6.224: el Cubo Solar rehecho (cubrimiento del cubo 3D)
            if (_modo == "armas225") { PasoArmas225(); return; }           // v6.225: el borrado de las diez armas de estela y el Cubo Solar visible
            if (_modo == "sonda227") { PasoSonda227(); return; }           // v6.227: la sonda y la telemetría del cubo, en el dispositivo de software
            if (_modo == "dodecaedro230") { PasoDodecaedro230(); return; }     // v6.230: el Dodecaedro Solar
            if (_modo == "icosaedro231") { PasoIcosaedro231(); return; }     // v6.231: el Icosaedro Solar
            if (_modo == "figuras233") { PasoFiguras233(); return; }     // v6.233: la carta de las figuras, el Arsenal y el linaje
            if (_modo == "definitivo238") { PasoDefinitivo238(); return; }   // v6.238: el ataque definitivo de Aethon Sellado (el giro a la mitad, el techo de daño y la bruma congelada; sustituye a definitivo237)
            if (_modo == "estelar224") { PasoEstelar224c(); return; }       // v6.224: el Andar Estelar
            if (_modo == "llegada240") { PasoLlegada240(); return; }         // v6.240: la llegada sin jefe
            if (_modo == "cima244") { PasoCima244(); return; }               // v6.244: la cima del dios
            if (_modo == "hambre245") { PasoHambre245(); return; }           // v6.245: los dos relojes del hambre
            if (_modo == "fases246") { PasoFases246(); return; }             // v6.246: las tres fases y su coreografía
            if (_modo == "eventos247") { PasoEventos247(); return; }             // v6.247: las frases del grimorio en los eventos de Terraria
            if (_modo == "grito247") { PasoGrito247(); return; }                 // v6.247: el grito de cambio de fase con ondas de mapa entero
            if (_modo == "burla248") { PasoBurla248(); return; }
            if (_modo == "altar249") { PasoAltar249(); return; }
            if (_modo == "menu250") { PasoMenu250(); return; }   // v6.250: el telón del menú
            if (_modo == "final250") { PasoFinal250(); return; }   // v6.250: el final del definitivo   // v6.249: la puerta en multijugador   // v6.248: la burla ante la muerte
            if (_modo == "pelea251") { PasoPelea251(); return; }   // v6.251: el juez del exterior, la toma del grimorio y el deambular
            if (_modo == "llegada251") { PasoLlegada251(); return; }   // v6.251: la llegada del dios al mundo normal en multijugador
            if (_modo == "prueba06251") { PasoPrueba06251(); return; }   // v6.251: la versión de prueba 0.6.251 (cero regalos)
            if (_modo == "carta252") { PasoCarta252(); return; }   // v6.252: la carta del menú y del sello (todo estático)
            if (_tick >= _total)
            {
                Informe(_idxJefe >= 0 && _idxJefe < Main.maxNPCs ? Main.npc[_idxJefe] : null);
                Terminar(_sondaFallos > 0 || _entregasFallos > 0 ? 6 : 0);
                return;   // v6.219 — sin jefe (vidadios) también hay que cerrar limpio
            }
            if (_idxJefe < 0 || _idxJefe >= Main.maxNPCs) { Registrar("no se pudo crear el jefe"); Terminar(2); return; }
            NPC jefe = Main.npc[_idxJefe];
            if ((!jefe.active || jefe.life <= 0) && !_muerteDisparada)
            {
                Registrar("el jefe dejó de estar activo (¿murió o se disolvió?) vida=" + jefe.life);
                Informe(jefe);
                Terminar(2);
                return;
            }
            // v6.203 — en el cine de muerte el dios cae A PROPÓSITO: se anota y SE SIGUE midiendo
            if (_muerteDisparada && !_muerteJefeCaido && (!jefe.active || jefe.life <= 0))
            {
                _muerteJefeCaido = true; _muerteTickCaida = _tick;
                Registrar("MUERTE: el dios cayó de verdad (activo=" + jefe.active + " · vida=" + jefe.life + ") en el tick " + _tick
                    + " — " + (_tick - _muerteTickDisparo) + " t tras el golpe letal");
            }

            // v6.203 — el centro del muñeco TAL COMO ESTABA cuando corrió la IA de los
            // proyectiles de este tick: el que tiene al ENTRAR aquí. La física de vanilla
            // puede moverlo desde el destino del latido anterior (cae, se desliza) y el
            // muñeco se recoloca justo después, en Muñeco(). Comparar contra el destino
            // anterior medía el desplazamiento de la FÍSICA, no el error de la bruma.
            _centroMuñecoDuranteIA = Main.player[0].Center;
            Muñeco();
            if (_modo == "montura") RelojDelCliente(Main.player[0]);   // v6.217: el reloj del cliente
            SeguirRC2(_idxJefe >= 0 && _idxJefe < Main.maxNPCs ? Main.npc[_idxJefe] : null);   // v6.217: un RC2 por activación

            // v6.214 — LAS ENTREGAS al entrar al mundo (una vez) y LA SONDA DE LA
            // MONTURA (solo en su modo, cada segundo, a partir del tick 60)
            if (_tick == 100) SondaEntregas();
            if (_modo == "montura" && _tick >= 60 && _tick % 60 == 0 && _tick < _desmontarEn) SondaMontura();
            // v6.216 — LOS CHEQUEOS DIFERIDOS de la sonda (pago único del dash,
            // vuelo infinito a los +900, Presencia Estelar): el bucle REAL los mira
            if (_modo == "montura") ChequeosPosterioresV6216(Main.player[0]);

            // v6.203 — EL GOLPE LETAL
            if (_muerteEn > 0 && !_muerteDisparada && _tick >= _muerteEn)
            {
                _muerteDisparada = true; _muerteTickDisparo = _tick; _jefeTocado = true;
                if (_muerteDirecta)
                {
                    jefe.life = 0;
                    jefe.checkDead();   // el mismo camino que recorre el juego con un golpe letal (devuelve void)
                    Registrar("MUERTE — GOLPE LETAL REAL: life = 0 + checkDead() · vida=" + jefe.life
                        + " · activo=" + jefe.active + " · estado=" + (jefe == null ? -1 : jefe.ai[0]) + " · fase=" + _fase
                        + " · sombras vivas=" + _tentaculosAhora);
                }
                else
                {
                    jefe.life = 1;   // «se queda con 1 de vida y no muere»: el caso exacto de la carta
                    Registrar("MUERTE — LA VIDA QUEDA EN 1: vida=" + jefe.life + " · estado=" + (jefe == null ? -1 : jefe.ai[0]) + " · fase=" + _fase
                        + " · sombras vivas=" + _tentaculosAhora);
                }
            }
            // …y el dios DEBE entrar en EST_MUERTE (2) al tick siguiente: si no, es el bug de la carta
            if (_muerteDisparada && !_muerteJefeCaido && _tick > _muerteTickDisparo && jefe.active && jefe.life <= 1 && jefe.ai[0] != 2f)
            {
                _muerteSinEstado++;
                if (_muerteSinEstado <= 3)
                    Registrar("DIAGNÓSTICO MUERTE: el dios sigue con vida " + jefe.life + " SIN entrar en EST_MUERTE (estado="
                        + jefe.ai[0] + ") en el tick " + _tick);
            }
            if (_muerteDisparada)
            {
                int brumasAhora = ContarBrumas();
                if (brumasAhora > _muerteBrumasMax) _muerteBrumasMax = brumasAhora;
            }

            // LAS FASES: la vida se fuerza a los umbrales (la transición real corre sola)
            if (_forzarFases && !_forzada2 && _tick >= _fase2 && !_muerteDisparada)
            {
                _forzada2 = true;
                jefe.life = (int)(jefe.lifeMax * 0.66f) - 1;
                _jefeTocado = true;
                _fase = 2;
                Registrar("=== FASE 2 forzada (vida al 66 %) ===");
            }
            if (_forzarFases && !_forzada3 && _tick >= _fase3 && !_muerteDisparada)
            {
                _forzada3 = true;
                jefe.life = (int)(jefe.lifeMax * 0.33f) - 1;
                _jefeTocado = true;
                _fase = 3;
                Registrar("=== FASE 3 forzada (vida al 33 %) ===");
            }

            // v6.203 — EL ATAQUE FORZADO: en pelea; cuando el dios termina el de la lista,
            // se le impone el siguiente (desde su paso 0); agotada la lista, él decide
            if (_ataqueForzado >= 0 && !_muerteDisparada && jefe.active && jefe.life > 0 && jefe.ai[0] == 1f && _tick >= _forzarDesde)
            {
                if (AethonSellado.EstadoDivino == _ataqueLista[_ataqueForzado]) _ataqueForzadoVisto = true;
                else
                {
                    if (_ataqueForzadoVisto || _ataqueForzadoRacha > 60)
                    {
                        if (!_ataqueForzadoVisto)
                            Registrar("AVISO: el ataque " + _ataqueLista[_ataqueForzado] + " no llegó a correr en 60 intentos: se salta");
                        if (_ataqueForzado + 1 < _ataqueLista.Length) _ataqueForzado++;
                        else
                        {
                            Registrar("ATAQUE FORZADO: lista agotada (" + string.Join(" → ", _ataqueLista) + ") — la elección vuelve a ser del dios");
                            _ataqueForzado = -1;
                        }
                    }
                    if (_ataqueForzado >= 0) ForzarAtaque(jefe, _ataqueLista[_ataqueForzado]);
                }
            }

            MedirFiguras();
            Medir(jefe);
            if (_modo == "densidad") PasoDensidad221(jefe);

            if (_modo == "dibujo")
            {
                // durante la presentación, una foto cada poco (para ver el cúmulo)
                bool naciendo = jefe.ai[0] == 0f;
                // v6.203: durante el cine de muerte, una foto cada 4 ticks (la bruma llena al dios, estalla, viaja y desaparece)
                int cada = naciendo ? Math.Max(4, _cada / 5) : (_muerteDisparada ? 4 : _cada);
                if (_tick % cada == 0) Render(jefe);
            }

            if (_tick % 120 == 0)
                Registrar("resumen: fase=" + _fase + " estado=" + jefe.ai[0] + " ataque=" + AethonSellado.EstadoDivino
                    + " sombras=" + _tentaculosAhora + " proys=" + ContarProys()
                    + " vidaJefe=" + (jefe.lifeMax > 0 ? ((float)jefe.life / jefe.lifeMax).ToString("0.000") : "?")
                    + " potencialAlMuñeco=" + _potencialTotal + " pos=(" + jefe.Center.X.ToString("0") + "," + jefe.Center.Y.ToString("0") + ")");

            // v6.203 — EL FIN DEL CINE DE MUERTE: el dios cayó y ya no queda ninguna bruma (30 t de margen)
            if (_muerteDisparada && _muerteJefeCaido && ContarBrumas() == 0)
            {
                if (_muerteTickFinBrumas < 0)
                {
                    _muerteTickFinBrumas = _tick;
                    Registrar("MUERTE: ya no queda ninguna bruma en el tick " + _tick + " — " + (_tick - _muerteTickDisparo) + " t tras el golpe letal");
                }
                else if (_tick - _muerteTickFinBrumas >= 30)
                {
                    Informe(jefe);
                    Terminar(_muerteFallo > 0 ? 5 : 0);
                    return;
                }
            }

            if (_tick >= _total)
            {
                if (_muerteDisparada && ContarBrumas() > 0)
                    Registrar("FALLO: se acabó el tiempo con " + ContarBrumas() + " brumas de la muerte todavía vivas");
                Informe(jefe);
                // v6.214 — un fallo de las sondas cierra el arnés en ROJO (código 6)
                Terminar(_sondaFallos > 0 || _entregasFallos > 0 ? 6 : (_muerteDisparada ? 4 : 0));
            }
        }

        // ════════════════════════════════════════════════════════════
        //  v6.215 — EL BANCO DE VUELO (modo «banco»)
        //  El muñeco se monta UNA vez y después nadie lo toca: cada tick lo
        //  actualiza el juego solo (Player.Update, con PlayerFrame dentro). El
        //  banco solo aprieta controles por fases de 60 t y mira lo que el juego
        //  dejó: el estado de animación de la montura (0 parada · 1 corriendo ·
        //  2 en el aire · 3 en vuelo de cohete · 4 nadando), si el juego dice
        //  que puede flotar, la velocidad y la fatiga.
        // ════════════════════════════════════════════════════════════
        private static readonly HashSet<int>[] _bancoEstados = new HashSet<int>[BANCO_FASES];
        private static readonly float[] _bancoVyMin = new float[BANCO_FASES], _bancoVyMax = new float[BANCO_FASES], _bancoVxMax = new float[BANCO_FASES];
        private static readonly float[] _bancoDyMin = new float[BANCO_FASES], _bancoDyMax = new float[BANCO_FASES];
        private static int[] _bancoFlota = new int[BANCO_FASES], _bancoTicks = new int[BANCO_FASES];

        private static void BancoReiniciar()
        {
            _bancoTraza.Clear();
            for (int f = 0; f < BANCO_FASES; f++)
            {
                _bancoEstados[f] = new HashSet<int>();
                _bancoVyMin[f] = float.MaxValue; _bancoVyMax[f] = float.MinValue;
                _bancoVxMax[f] = 0f; _bancoDyMin[f] = float.MaxValue; _bancoDyMax[f] = float.MinValue;
                _bancoFlota[f] = 0; _bancoTicks[f] = 0;
            }
        }

        private static void PasoBanco()
        {
            Player p = Main.player[0];
            int t = _tick;
            if (t == BANCO_INICIO)
            {
                bool delMod = _bancoMontura == "mod";
                // la escoba de bruja de Terraria es la montura 23 (MountID.WitchBroom) y su bendición la 230
                int tipo = delMod ? ModContent.MountType<global::AethonMod.Content.Mounts.MonturaAndarEstelar>() : 23;
                int buff = delMod ? ModContent.BuffType<global::AethonMod.Content.Mounts.EstadoAndarEstelar>() : 230;
                p.active = true;
                p.dead = false;
                p.statLifeMax = p.statLifeMax2 = 1000000;
                p.statLife = 1000000;
                p.statManaMax2 = 400; p.statMana = 400;
                p.Center = _centro - new Vector2(0f, 520f);   // nace EN EL AIRE
                p.velocity = Vector2.Zero;
                p.mount.SetMount(tipo, p);
                p.AddBuff(buff, 3600);
                _bancoY0 = p.Center;
                BancoReiniciar();
                Mount.MountData d = p.mount._data;
                Registrar("BANCO: montura tipo " + tipo + " · activa=" + p.mount.Active + " · nace en el aire en " + p.Center);
                Registrar("BANCO DATOS: spawnDust=" + d.spawnDust + " buff=" + d.buff + " heightBoost=" + d.heightBoost + " runSpeed=" + d.runSpeed
                    + " dashSpeed=" + d.dashSpeed + " acceleration=" + d.acceleration + " jumpHeight=" + d.jumpHeight + " jumpSpeed=" + d.jumpSpeed
                    + " swimSpeed=" + d.swimSpeed + " blockExtraJumps=" + d.blockExtraJumps + " flightTimeMax=" + d.flightTimeMax
                    + " fatigueMax=" + d.fatigueMax + " usesHover=" + d.usesHover + " emitsLight=" + d.emitsLight + " totalFrames=" + d.totalFrames
                    + " fallDamage=" + d.fallDamage + " constantJump=" + d.constantJump);
                BancoTerreno(true);
            }
            if (t <= BANCO_INICIO) return;

            int desde = t - BANCO_INICIO;
            // la última fase (caminar hasta la rampa) dura más: el muñeco aterriza lejos del punto de partida
            const int FASE_LARGA = BANCO_FASES - 1, TICKS_LARGA = 180;
            int fase = desde <= FASE_LARGA * BANCO_FASE_TICKS ? (desde - 1) / BANCO_FASE_TICKS : FASE_LARGA;
            // LOS CONTROLES de esta fase (nada más que un mando): el juego los lee en el tick siguiente
            p.controlLeft = p.controlRight = p.controlUp = p.controlDown = p.controlJump = false;
            switch (fase)
            {
                case 0: p.controlJump = true; break;                              // subir apretando salto
                case 2: p.controlDown = true; break;                             // bajar
                case 3: p.controlDown = true; break;                             // bajar
                case 4: p.controlDown = true; break;                             // bajar hasta tocar el suelo
                case 6: p.controlRight = true; break;                            // correr en el suelo
                case 8: p.controlJump = true; break;                             // saltar desde el suelo
                case 9: p.controlLeft = true; p.controlJump = true; break;       // girar en el aire
                case 10: p.controlDown = true; break;                            // bajar
                case 11: p.controlDown = true; break;                            // bajar
                case 12: p.controlDown = true; break;                            // bajar hasta tocar el suelo
                case 13: p.controlUp = true; p.releaseUp = true; break;          // despegar desde el suelo con «arriba»
                case 15: p.controlDown = true; break;                            // bajar
                case 16: p.controlDown = true; break;                            // bajar
                case 17: p.controlDown = true; break;                            // bajar hasta tocar el suelo
                case 18: p.controlRight = true; break;                           // caminar por bloques a media altura y una rampa
            }

            // LO QUE EL JUEGO HIZO con los controles del tick anterior
            Mount m = p.mount;
            bool activa = m.Active;
            if (activa)
            {
                if (fase != _bancoFase) _bancoFase = fase;
                _bancoTicks[fase]++;
                _bancoEstados[fase].Add(m._frameState);
                if (m.CanHover()) _bancoFlota[fase]++;
                float vy = p.velocity.Y, vx = Math.Abs(p.velocity.X), dy = p.Center.Y - _bancoY0.Y;
                if (vy < _bancoVyMin[fase]) _bancoVyMin[fase] = vy;
                if (vy > _bancoVyMax[fase]) _bancoVyMax[fase] = vy;
                if (vx > _bancoVxMax[fase]) _bancoVxMax[fase] = vx;
                if (dy < _bancoDyMin[fase]) _bancoDyMin[fase] = dy;
                if (dy > _bancoDyMax[fase]) _bancoDyMax[fase] = dy;
            }
            // v6.215 — la traza con TODA la precisión (el freno del suelo se
            // pierde con 2 decimales: la sonda de 0.001 y el realineamiento
            // sub-píxel de la colisión son parte de la física de la escoba).
            // LA SONDA DE ATERRIZAJE: la misma pregunta que le hace el juego
            // en Mount.TryLanding (¿hay suelo a 4 px abajo?) — para ver SIN
            // adivinar por qué una montura aterriza y la otra no.
            Vector2 sondaAterr = Terraria.Collision.TileCollision(p.position, Vector2.UnitY * p.gravDir * 4f,
                p.width, p.height, false, false, (int)p.gravDir);
            _bancoTraza.Add(t + " " + fase + " " + m._frameState + " " + p.velocity.X.ToString("0.####", CultureInfo.InvariantCulture) + " "
                + p.velocity.Y.ToString("0.####", CultureInfo.InvariantCulture) + " " + (p.Center.X - _bancoY0.X).ToString("0.####", CultureInfo.InvariantCulture) + " "
                + (p.Center.Y - _bancoY0.Y).ToString("0.####", CultureInfo.InvariantCulture) + " " + p.jump + " " + (p.sliding ? 1 : 0)
                + " " + m._frame + " " + p.position.X.ToString("0.####", CultureInfo.InvariantCulture) + " " + p.position.Y.ToString("0.####", CultureInfo.InvariantCulture)
                + " " + sondaAterr.Y.ToString("0.####", CultureInfo.InvariantCulture));
            bool primero = (desde - 1) % BANCO_FASE_TICKS == 0;
            if (desde <= 20 || desde % 10 == 0 || primero || !activa)
                _bancoLineas.Add("  t=" + t + " · " + BANCO_NOMBRES[fase]
                    + " · estado=" + m._frameState + " · frame=" + m._frame
                    + " · puedeFlotar=" + (activa && m.CanHover())
                    + " · v=(" + p.velocity.X.ToString("0.00") + "," + p.velocity.Y.ToString("0.00") + ")"
                    + " · dy=" + (p.Center.Y - _bancoY0.Y).ToString("0.0")
                    + " · fatiga=" + m._fatigue.ToString("0.0") + "/" + m._fatigueMax
                    + " · mojado=" + p.wet + " · jump=" + p.jump + " · tiempoVuelo=" + m._flyTime
                    + " · activa=" + activa + " · buff=" + (m._data != null && p.HasBuff(m._data.buff)));

            if (t >= BANCO_INICIO + (BANCO_FASES - 1) * BANCO_FASE_TICKS + 180 + 5)
            {
                BancoTerreno(false);
                InformeBanco();
                Terminar(0);
            }
        }

        private static void InformeBanco()
        {
            var sb = new StringBuilder();
            sb.AppendLine("BANCO DE VUELO — montura=" + _bancoMontura + " · estado de animación: 0 parada · 1 corriendo · 2 en el aire · 3 vuelo de cohete · 4 nadando");
            sb.AppendLine("el muñeco nace en el aire 520 px sobre el punto de aparición y nadie lo teletransporta: todo lo que pasa lo hace el juego");
            for (int f = 0; f < BANCO_FASES; f++)
            {
                if (_bancoTicks[f] == 0) { sb.AppendLine("  fase " + f + " (" + BANCO_NOMBRES[f] + "): no hubo lecturas"); continue; }
                var estados = new SortedSet<int>(_bancoEstados[f]);
                sb.AppendLine("  fase " + f + " (" + BANCO_NOMBRES[f] + "): estados vistos {" + string.Join(",", estados) + "}"
                    + " · puedeFlotar en " + _bancoFlota[f] + " de " + _bancoTicks[f] + " t"
                    + " · vY " + _bancoVyMin[f].ToString("0.00") + " .. " + _bancoVyMax[f].ToString("0.00")
                    + " · |vX| máx " + _bancoVxMax[f].ToString("0.00")
                    + " · alto " + _bancoDyMin[f].ToString("0") + " .. " + _bancoDyMax[f].ToString("0") + " px");
            }
            sb.AppendLine("── la traza (un renglón por tick: t · fase · estado · vX · vY · dx · dy) ──");
            foreach (string l in _bancoTraza) sb.AppendLine(l);
            sb.AppendLine("── las lecturas ──");
            foreach (string l in _bancoLineas) sb.AppendLine(l);
            sb.AppendLine("── las líneas ──");
            foreach (string l in _lineas) sb.AppendLine(l);
            File.WriteAllText(Path.Combine(Salida, _nombre + "_informe.txt"), sb.ToString());
            Console.WriteLine(sb.ToString());
        }

        private static void Muñeco()
        {
            Player p = Main.player[0];
            // EL DETECTOR DE DESPLAZAMIENTOS: si algo ajeno al arnés movió al
            // muñeco entre dos latidos (muerte, reaparición, empuje), queda anotado
            if (_huboAntes && Vector2.Distance(p.Center, _muñecoAntes) > 200f && _saltos < 10)
            {
                _saltos++;
                NPC j = Main.npc[_idxJefe];
                Registrar("DIAGNÓSTICO: el muñeco se desplazó " + Vector2.Distance(p.Center, _muñecoAntes).ToString("0")
                    + " px entre dos latidos (sin el arnés: " + _muñecoAntes + " → " + p.Center + " · dead=" + p.dead
                    + " · vida=" + p.statLife + ") · ataque=" + AethonSellado.EstadoDivino
                    + " · jefe=" + (j.active ? j.Center.ToString() : "(inactivo)"));
            }
            p.active = true;
            p.dead = false;
            if (_muñecoSuelto)
            {
                // v6.235 — SUELTO: algo del juego (las sombras del definitivo)
                // está moviendo al muñeco; el arnés solo lo mantiene vivo.
                _muñecoAntes = p.Center;
                _huboAntes = true;
                return;
            }
            float t = _tick / 60f;
            // el muñeco se mueve despacio en un óvalo (con velocidad real para los ataques predictivos)
            Vector2 destino = _centro + new Vector2(MathF.Sin(t * 0.9f) * 260f, MathF.Sin(t * 1.7f) * 60f);
            p.velocity = destino - p.Center;
            p.Center = destino;
            _muñecoAntes = destino;
            _huboAntes = true;

            // (v6.210 — LA BOLSA DE LA SFORJA MURIÓ con las 13 armas: la carta
            //  mandó borrarlas y volver a la SForja de la v6.188. El bloque
            //  que la entregaba y la abría aquí se retiró.)

            // ══ v6.211 — EL MODO MONTURA: el muñeco CABALGA LA ESTRELLA ══
            if (_modo == "montura" && _tick == 40)
            {
                int itemMontura = ModContent.ItemType
                    <global::AethonMod.Content.Mounts.AndarEstelar>();
                p.inventory[49] = new Item(itemMontura);
                // MONTAR por código (el camino del ítem, sin UI)
                p.mount.SetMount(ModContent.MountType
                    <global::AethonMod.Content.Mounts.MonturaAndarEstelar>(), p);
                p.AddBuff(ModContent.BuffType
                    <global::AethonMod.Content.Mounts.EstadoAndarEstelar>(), 600);
                p.statManaMax2 = 400; p.statMana = 400;
                Registrar("MONTURA: el muñeco cabalga Andar Estelar (montado="
                    + p.mount.Active + " · tipo=" + p.mount.Type + ")");
            }
            if (_modo == "montura" && _tick > 40 && _tick % 30 == 0)
            {
                Player p2 = Main.player[0];
                bool buffJinete = p2.HasBuff(ModContent.BuffType
                    <global::AethonMod.Content.Mounts.EstadoAndarEstelar>());
                // LA CERRADURA: se pregunta al ModPlayer del modo montura (el
                // mismo gancho que el juego llama al usar un ítem)
                var modo = p2.GetModPlayer<global::AethonMod.Content.Mounts.JugadorAndarEstelar>();
                bool espadaUsable = modo.CanUseItem(new Item(ItemID.CopperShortsword));
                bool grimorioUsable = modo.CanUseItem(new Item(ModContent.ItemType
                    <global::AethonMod.Content.Weapons.GrimorioEterno>()));
                Registrar($"MONTURA t={_tick}: buffJinete={buffJinete} · montado={p2.mount.Active}"
                    + $" · maná={p2.statMana} · espadaUsable={espadaUsable} (debe False)"
                    + $" · grimorioUsable={grimorioUsable} (debe True)");
            }
        }

        private static int BuscarHueco(Player p, int tipo)
        {
            for (int s = 0; s < 58; s++)
                if (p.inventory[s] != null && !p.inventory[s].IsAir && p.inventory[s].type == tipo)
                    return s;
            return -1;
        }

        private static int ContarProys()
        {
            int n = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (Main.projectile[i] != null && Main.projectile[i].active && Main.projectile[i].hostile) n++;
            return n;
        }

        private static int ContarBrumas()
        {
            int n = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr != null && pr.active && pr.ModProjectile is BrumaDeLaMuerteProyectil) n++;
            }
            return n;
        }

        private static string FaseBruma(int f)
            => f == 0 ? "LLENANDO" : f == 1 ? "ESTALLANDO" : f == 2 ? "VIAJANDO" : f == 3 ? "TRAGADA (en el centro del jugador)" : "DISOLVIENDO";

        /// <summary>v6.203 — cada bruma de la muerte vista en el tick: su fase, la primera vez que
        /// aparece cada fase y — LAS QUE YA LLEGARON (el trago) — a qué distancia están del CENTRO
        /// del muñeco (el centro de cuando corrió la IA de los proyectiles de ese tick).</summary>
        private static void MedirBruma(BrumaDeLaMuerteProyectil bruma, Projectile pr)
        {
            if (!_muerteVioUnaBruma)
            {
                _muerteVioUnaBruma = true; _muerteTickPrimeraBruma = _tick;
                Registrar("MUERTE: nace la primera bruma en el tick " + _tick + " — " + (_tick - _muerteTickDisparo) + " t tras el golpe letal");
            }
            int fase = Math.Clamp((int)bruma.Fase, 0, _muertePorFase.Length - 1);
            _muertePorFase[fase]++;
            if (_muertePrimeraEnFase[fase] < 0)
            {
                _muertePrimeraEnFase[fase] = _tick;
                Registrar("MUERTE: primera bruma en la fase " + FaseBruma(fase) + " — tick " + _tick + " (" + (_tick - _muerteTickDisparo) + " t tras el golpe)");
            }
            if (fase != BrumaDeLaMuerteProyectil.FASE_TRAGADA) return;
            _muerteTragoVistas++;
            float d = Vector2.Distance(pr.Center, _centroMuñecoDuranteIA);
            if (d > _muerteDistTragoMax) _muerteDistTragoMax = d;
            _muerteDistTragoSum += d; _muerteDistTragoN++;
        }

        /// <summary>v6.203 — el ataque forzado: los campos privados del motor, por reflexión.
        /// Como en el juego: si el ataque CAMBIA, primero el dios despide lo del anterior
        /// (DespedirLasFiguras — la piedad por solape), y después se impone el nuevo.</summary>
        private static void ForzarAtaque(NPC jefe, int ataque)
        {
            try
            {
                _campoAtaque ??= typeof(AethonSellado).GetField("_mAtaque", BindingFlags.NonPublic | BindingFlags.Instance);
                _campoPaso ??= typeof(AethonSellado).GetField("_mPaso", BindingFlags.NonPublic | BindingFlags.Instance);
                if (_campoAtaque == null || _campoPaso == null) throw new InvalidOperationException("no están los campos _mAtaque/_mPaso");
                if ((byte)_campoAtaque.GetValue(jefe.ModNPC) != (byte)ataque)
                {
                    _metodoDespedir ??= typeof(AethonSellado).GetMethod("DespedirLasFiguras", BindingFlags.NonPublic | BindingFlags.Instance);
                    _metodoDespedir?.Invoke(jefe.ModNPC, null);
                }
                _campoAtaque.SetValue(jefe.ModNPC, (byte)ataque);
                _campoPaso.SetValue(jefe.ModNPC, -1);
                _ataqueForzadoVeces++;
                _ataqueForzadoVisto = false;
                _ataqueForzadoRacha++;
                if (_ataqueForzadoVeces <= 2 || _ataqueForzadoVeces % 10 == 0)
                    Registrar("ATAQUE FORZADO → " + ataque + " (veces: " + _ataqueForzadoVeces + ")");
            }
            catch (Exception ex)
            {
                AvisoUnaVez("forzar-ataque", "no se pudo forzar el ataque: " + ex.Message);
                _ataqueForzado = -1;
            }
        }

        /// <summary>v6.203 — LAS RUNAS DE LAS FIGURAS: nacen en las puntas de la página, VUELAN
        /// (sin morder) hasta su sitio y allí muerden. Cuenta nacimientos, máximo a la vez y
        /// si alguna runa mordiera volando (debe ser 0).</summary>
        private static void MedirFiguras()
        {
            _figurasAhora = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active) { _figuraVista[i] = false; continue; }
                if (!(pr.ModProjectile is RunaFiguradaProyectil figura)) continue;
                if (!_figuraVista[i]) { _figuraVista[i] = true; _figurasNacidas++; }
                _figurasAhora++;
                if (pr.ai[0] < figura.Vuelo)
                {
                    _figurasVolando++;
                    if (pr.hostile) _figurasVolandoHostil++;
                }
            }
            if (_figurasAhora > _figurasMax) _figurasMax = _figurasAhora;
        }

        private static string NombreModoSombra(int m)
            => m == 0 ? "ÓRBITA (la corona estirada)" : m == 1 ? "LATIGAZO" : m == 2 ? "EXTENDIDA (la página gigante)" : "RECOGERSE";

        private static void VerMuerte(ref int fallos, StringBuilder sb, string que, bool ok)
        {
            if (!ok) fallos++;
            sb.AppendLine("    " + (ok ? "✔ " : "✘ FALLO — ") + que);
        }

        private static bool EsNan(Vector2 v) => float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsInfinity(v.X) || float.IsInfinity(v.Y);

        private static Estadistica De(int ataque)
        {
            if (!_porAtaque.TryGetValue(ataque, out Estadistica e))
            {
                e = new Estadistica();
                _porAtaque[ataque] = e;
            }
            return e;
        }

        // ════════════════════════════════════════════════════════════
        //  LA MEDICIÓN — todo geométrico (el servidor no aplica daño)
        // ════════════════════════════════════════════════════════════
        private static void Medir(NPC jefe)
        {
            Player muñeco = Main.player[0];
            Rectangle caja = muñeco.Hitbox;

            // ── la línea de tiempo (estado · ataque · rugido) ──
            int estado = (int)jefe.ai[0];
            if (estado != _ultimoEstado)
            {
                if (_ultimoEstado >= 0)
                    Registrar("ESTADO " + NombreEstado(_ultimoEstado) + " → " + NombreEstado(estado)
                        + " (duró " + (_tick - _estadoDesde) + " t)");
                else Registrar("ESTADO inicial " + NombreEstado(estado));
                if (estado == 1) _tickPeleo = _tick;
                _ultimoEstado = estado; _estadoDesde = _tick;
            }
            int ataque = AethonSellado.EstadoDivino;
            if (ataque != _ultimoAtaque)
            {
                if (_ultimoAtaque >= 0)
                {
                    De(_ultimoAtaque).Duraciones.Add(_tick - _ataqueDesde);
                    Registrar("ATAQUE " + _ultimoAtaque + " → " + ataque + " (el " + _ultimoAtaque + " duró " + (_tick - _ataqueDesde) + " t)");
                }
                else if (estado == 1) Registrar("ATAQUE primero " + ataque);
                _ultimoAtaque = ataque; _ataqueDesde = _tick;
                if (estado == 1) De(ataque).Veces++;
            }
            _ataquesVistos.Add(ataque);
            _actual = estado == 1 ? De(ataque) : null;

            int rugido = AethonSellado.RugidoSelladoActivo;
            if (rugido != 0 && _rugidoDesde < 0) { _rugidoDesde = _tick; _rugidos++; Registrar("RUGIDO empieza (" + rugido + ")"); }
            if (rugido == 0 && _rugidoDesde >= 0) { Registrar("RUGIDO termina (duró " + (_tick - _rugidoDesde) + " t)"); _rugidoDesde = -1; }

            // ── NaN y vida del jefe ──
            if (EsNan(jefe.position) || EsNan(jefe.velocity) || EsNan(jefe.Center)) _nan++;

            // ── EL DETECTOR DE SALTOS DEL JEFE: ningún ataque del dios pasa de
            //    ~40 px por tick; un salto mayor es un fallo de robustidad ──
            if (_huboAntes && Vector2.Distance(jefe.Center, _jefeAntes) > 150f && _saltos < 10)
            {
                _saltos++;
                Registrar("DIAGNÓSTICO: el JEFE saltó " + Vector2.Distance(jefe.Center, _jefeAntes).ToString("0")
                    + " px en un tick (" + _jefeAntes + " → " + jefe.Center + " · vel=" + jefe.velocity
                    + " · vel del muñeco=" + muñeco.velocity + " · ataque=" + AethonSellado.EstadoDivino + ")");
            }
            _jefeAntes = jefe.Center;

            // ── v6.205 — LA LEY DE LA DISTANCIA (el arnés la vigila): el
            //    dios JAMÁS persigue a más de 17,5 px/t (VELOCIDAD_MAX del
            //    motor) — si la velocidad de crucero la supera, es un fallo
            //    de la ley que el jugador notaría como «no puedo esquivar».
            //    (los SALTOS los caza el detector de arriba; esto es la
            //    velocidad sostenida tick a tick) ──
            float velJefe = jefe.velocity.Length();
            if (velJefe > _velJefeMax) _velJefeMax = velJefe;
            // (17,75 = el tope 17,5 + el margen de redondeo del flotante: el
            // FlotarHacia SATURADO corre a 17,5 exacto y eso ES la ley viva)
            if (velJefe > 17.75f && velJefe < 150f && _velFallos < 10)
            {
                _velFallos++;
                Registrar("LEY DE DISTANCIA ROTA: el dios corrió a " + velJefe.ToString("0.0")
                    + " px/t (tope 17,5) · ataque=" + AethonSellado.EstadoDivino
                    + " · tick=" + _tick);
            }
            if (_vidaAntes >= 0 && jefe.life < _vidaAntes && !_jefeTocado && !_muerteDisparada)   // v6.203: en el cine la vida la baja el propio dios
            {
                _autoVeces++;
                _autoTotal += _vidaAntes - jefe.life;
            }
            _jefeTocado = false;
            _vidaAntes = jefe.life;

            // ── distancia jefe-presa ──
            float dist = Vector2.Distance(jefe.Center, muñeco.Center);
            if (_actual != null)
            {
                _actual.Ticks++;
                if (dist < _actual.DistMin) _actual.DistMin = dist;
                if (dist > _actual.DistMax) _actual.DistMax = dist;
                _actual.DistSum += dist; _actual.DistN++;
                if (jefe.Hitbox.Intersects(caja)) _actual.ContactoCuerpo++;
            }

            // ── proyectiles ──
            int vivos = 0, tentaculos = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active) { if (_rastros[i] != null) _rastros[i] = null; continue; }
                if (EsNan(pr.position) || EsNan(pr.velocity) || EsNan(pr.Center)) _nan++;
                string tipo = pr.ModProjectile != null ? pr.ModProjectile.GetType().Name : ("vanilla#" + pr.type);
                if (pr.friendly)
                {
                    _amistosos++;
                    if (_tiposAmistosos.Add(tipo))
                    {
                        // v6.201 — LA AUTOPSÍA DE LA FLECHA FANTASMA: qué lleva el
                        // muñeco en ese instante y qué townNPC vive cerca (Projectile
                        // no expone su source en tML 2026, así que se deduce).
                        var inv = new System.Text.StringBuilder();
                        try
                        {
                            Player m = Main.player[0];
                            for (int s = 0; s < 10; s++)
                                if (m.inventory[s] != null && m.inventory[s].active && !m.inventory[s].IsAir)
                                    inv.Append('[').Append(s).Append("]=").Append(m.inventory[s].Name).Append(' ');
                            if (inv.Length == 0) inv.Append("(vacío)");
                        }
                        catch { inv.Append("(ex)"); }
                        var cerca = new System.Text.StringBuilder();
                        try
                        {
                            for (int s = 0; s < Main.maxNPCs; s++)
                            {
                                NPC n = Main.npc[s];
                                if (n == null || !n.active) continue;
                                float d = Vector2.Distance(n.Center, pr.Center);
                                if (d < 1400f)
                                    cerca.Append(n.GivenOrTypeName).Append("(@").Append((int)d).Append("px) ");
                            }
                            if (cerca.Length == 0) cerca.Append("(nadie)");
                        }
                        catch { cerca.Append("(ex)"); }
                        Registrar("AVISO: proyectil AMISTOSO (cae sobre NPCs = puede morder al jefe): " + tipo
                            + " · hueco=" + i + " · dueño=" + pr.owner + " · aiStyle=" + pr.aiStyle
                            + " · hostil=" + pr.hostile + " · vida=" + pr.timeLeft
                            + " · pos=" + pr.Center + " · vel=" + pr.velocity + " · daño=" + pr.damage
                            + " · inventario0=" + inv + " · NPCs≤1400px=" + cerca);
                    }
                }
                // v6.203 — LAS BRUMAS DE LA MUERTE no son hostiles (no muerden): se miden aparte
                if (pr.ModProjectile is BrumaDeLaMuerteProyectil bruma) { MedirBruma(bruma, pr); continue; }
                // v6.206 — EL SOL DEL JUICIO se cuenta ANTES del filtro hostil:
                // al estrellarse se vuelve hostile=false (el estallido es luz,
                // el rocío muerde) y el continue de abajo se lo comía — el
                // informe decía «estrellados=0» con el juego funcionando bien.
                if (pr.ModProjectile is SolDelJuicioProyectil sol)
                {
                    _solesNacidos++;
                    int huecoSol = Math.Clamp(pr.whoAmI, 0, _solEstrelladoVisto.Length - 1);
                    if (sol.Projectile.localAI[0] > 0f && !_solEstrelladoVisto[huecoSol])
                    {
                        _solEstrelladoVisto[huecoSol] = true;
                        _solesEstrellados++;
                    }
                }
                if (!pr.hostile) continue;
                vivos++;
                _tiposVistos.Add(tipo);
                // v6.202 — la sombra de la página del jefe (la copia del arma):
                // el tentáculo viejo murió; la familia es ahora ella
                bool esTentaculo = pr.ModProjectile is SombraDeLaPaginaJefeProyectil;
                if (esTentaculo) tentaculos++;
                // v6.203 — EL ESTIRAMIENTO: la distancia PUNTA–DIOS de cada sombra de la corona, por su modo
                if (pr.ModProjectile is SombraDeLaPaginaJefeProyectil sombra && sombra.Total > 1)
                {
                    // solo sombras MADURAS: 30 t o más en su modo actual (al nacer, al
                    // teletransportarse el dios o al cambiar de modo la punta está de paso)
                    int modoSombra = Math.Clamp((int)sombra.ModoSombra, 0, 3);
                    int hueco = Math.Clamp(pr.whoAmI, 0, _sombraModoVisto.Length - 1);
                    if (_sombraModoVisto[hueco] != modoSombra) { _sombraModoVisto[hueco] = modoSombra; _sombraModoDesde[hueco] = _tick; }
                    if (_tick - _sombraModoDesde[hueco] >= 30 && _sombraDist[modoSombra].Count < 400000)
                        _sombraDist[modoSombra].Add(Vector2.Distance(pr.Center, jefe.Center));
                }

                Rastro r = _rastros[i] ?? (_rastros[i] = new Rastro());
                if (!r.Visto)
                {
                    r.Visto = true;
                    r.Nacio = pr.Center;
                    r.DistJefe = Vector2.Distance(pr.Center, jefe.Center);
                    r.DistMuñeco = Vector2.Distance(pr.Center, muñeco.Center);
                    _nacimientosPorTipo.TryGetValue(tipo, out int n);
                    _nacimientosPorTipo[tipo] = n + 1;
                    if (_actual != null) Acreditar221(jefe, _ultimoAtaque, pr.ModProjectile);
                    if (esTentaculo)
                    {
                        _nacimientosTentaculo++;
                        if (r.DistJefe < _distJefeAlNacerMin) _distJefeAlNacerMin = r.DistJefe;
                        if (r.DistJefe > _distJefeAlNacerMax) _distJefeAlNacerMax = r.DistJefe;
                        if (r.DistMuñeco < _distMuñecoAlNacerMin) _distMuñecoAlNacerMin = r.DistMuñeco;
                        if (r.DistMuñeco < 80f && r.DistJefe > 240f)
                        {
                            _nacenDelJugador++;
                            AvisoUnaVez("nace-del-jugador", "un tentáculo NACIÓ pegado al jugador (" + r.DistMuñeco.ToString("0")
                                + " px) y lejos del jefe (" + r.DistJefe.ToString("0") + " px)");
                        }
                    }
                }

                // el contacto: la caja del proyectil contra la caja del muñeco
                if (_actual != null && pr.Hitbox.Intersects(caja))
                {
                    if (esTentaculo) { _actual.ContactoTentaculo++; _potencialTentaculos += pr.damage; }
                    else
                    {
                        _actual.ContactoProy++;
                        _actual.Potencial += pr.damage;
                        _potencialTotal += pr.damage;
                    }
                    if (r.SinContacto >= 12 && !esTentaculo) _actual.EventosProy++;
                    r.SinContacto = 0;
                }
                else r.SinContacto++;
            }
            _tentaculosAhora = tentaculos;
            if (vivos > _maxProys) _maxProys = vivos;
            if (tentaculos > _maxTentaculos) _maxTentaculos = tentaculos;
            if (_actual != null && vivos > _actual.Pico) _actual.Pico = vivos;

            // ── los demás NPC (esbirros del MOD: los de vanilla que viven cerca
            //    del punto de aparición no son del jefe y no se cuentan) ──
            int esbirros = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || i == _idxJefe || n.ModNPC == null) continue;
                string tipo = n.ModNPC.GetType().Name;
                if (n.friendly) AvisoUnaVez("npc-amistoso", "NPC AMISTOSO: " + tipo);
                if (EsNan(n.position) || EsNan(n.velocity)) _nan++;
                _esbirrosVistos.Add(tipo);
                if (n.ModNPC is SirvienteDeOjoDelSello) esbirros++;
                if (_esbirrosConocidos.Add(i))
                {
                    _esbirrosNacidos++;
                    if (n.ModNPC is SirvienteDeOjoDelSello)
                        Registrar("IRA: nace el colosal " + tipo + " (sombras vivas=" + _tentaculosAhora + ", hueco " + i + ")");
                }
                if (n.life < n.lifeMax - 1)
                {
                    _autoEsbirro++;
                    AvisoUnaVez("vida-esbirro", "un esbirro (" + tipo + ") pierde vida solo: " + n.life + "/" + n.lifeMax);
                }
                if (_actual != null && n.Hitbox.Intersects(caja)) _actual.ContactoCuerpo++;
            }
            if (esbirros > _esbirrosMax) _esbirrosMax = esbirros;

            // ── el registro de fallos de la casa: un FALLO dentro de un try/catch
            //    del mod no llega al arnés como excepción, pero ES un fallo ──
            int fallosCasa = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            if (fallosCasa != _fallosCasaVistos)
            {
                if (_fallosCasaVistos >= 0)
                    Violacion("registro de la casa", "el mod registró " + (fallosCasa - _fallosCasaVistos) + " FALLO(s) nuevos (t=" + _tick + "): "
                        + AethonMod.Content.Systems.RegistroSistema.Resumen());
                _fallosCasaVistos = fallosCasa;
            }
        }

        private static string NombreEstado(int e) => e == 0 ? "NACER" : e == 1 ? "PELEA" : e == 2 ? "MUERTE" : ("?" + e);

        // ════════════════════════════════════════════════════════════
        //  EL PASE DE DIBUJO — el mismo protocolo que Main.DrawNPCs y
        //  Main.DrawProjectiles (lote de vanilla, try/catch por entidad,
        //  desactivación, y el End final FUERA del try)
        // ════════════════════════════════════════════════════════════
        private static void Violacion(string quien, string que)
        {
            string firma = quien + " · " + que;
            if (_firmasViolacion.Add(firma)) Registrar("VIOLACIÓN DEL LOTE en " + firma);
        }

        /// <summary>EL GESTOR GRÁFICO PRESTADO: un GraphicsDeviceManager de FNA
        /// sin constructor, cuyo dispositivo es el del arnés. Sin constructor
        /// porque el de FNA exige un Game con ventana (el servidor no la tiene);
        /// con «disposed» ya marcado porque el finalizador de FNA llama a
        /// Dispose y, en un objeto sin construir, eso sería un NRE del hilo del GC.</summary>
        private static GraphicsDeviceManager PrestarGestor(GraphicsDevice dispositivo)
        {
            try
            {
                Type tipo = typeof(GraphicsDeviceManager);
                object gestor = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(tipo);
                const BindingFlags privado = BindingFlags.NonPublic | BindingFlags.Instance;
                tipo.GetField("graphicsDevice", privado).SetValue(gestor, dispositivo);
                tipo.GetField("disposed", privado).SetValue(gestor, true);
                GraphicsDevice leido = ((GraphicsDeviceManager)gestor).GraphicsDevice;
                if (leido != dispositivo) throw new InvalidOperationException("el gestor prestado no devuelve el dispositivo del arnés");
                Registrar("gestor gráfico prestado a Main.graphics (los filamentos de primitivas de la casa ya pueden dibujar)");
                return (GraphicsDeviceManager)gestor;
            }
            catch (Exception ex)
            {
                AvisoUnaVez("gestor", "no se pudo prestar Main.graphics (los filamentos de primitivas de la casa no se verán en las fotos): "
                    + ex.GetType().Name + " " + ex.Message);
                return null;
            }
        }

        private static string Arriba(Exception ex)
        {
            string[] tramas = (ex.StackTrace ?? "").Split('\n');
            var sb = new StringBuilder();
            for (int i = 0; i < tramas.Length && i < 3; i++) sb.Append(" | ").Append(tramas[i].Trim());
            return sb.ToString();
        }

        /// <summary>Las texturas de la casa, dentro del servidor: tML NO carga
        /// recursos en dedicado (AssetRepository sin lectores). El arnés decodifica
        /// cada PNG con LA MISMA llamada nativa que ImageIO.ToRaw y lo entrega al
        /// recurso por su vía interna.</summary>
        private static void CargarTexturas()
        {
            MethodInfo entregar = typeof(Asset<Texture2D>).GetMethod("SubmitLoadedContent",
                BindingFlags.Instance | BindingFlags.NonPublic);
            GraphicsDevice gd = Gl.Dispositivo;
            int hechas = 0, fallos = 0;
            if (!Directory.Exists(_raizMod)) { Registrar("raíz del mod no encontrada: " + _raizMod); return; }
            foreach (string ruta in Directory.EnumerateFiles(_raizMod, "*.png", SearchOption.AllDirectories))
            {
                string rel = ruta.Substring(_raizMod.Length + 1).Replace('\\', '/');
                string nombre = "AethonMod/" + rel.Substring(0, rel.Length - 4);
                try
                {
                    Asset<Texture2D> activo = ModContent.Request<Texture2D>(nombre);
                    if (activo.IsLoaded) continue;
                    using (var ms = new MemoryStream(File.ReadAllBytes(ruta)))
                    {
                        nint p = Fna3d.ReadImageStream(ms, out int w, out int h, out int len);
                        if (p == nint.Zero) { fallos++; continue; }
                        var datos = new byte[len];
                        Marshal.Copy(p, datos, 0, len);
                        Fna3d.FNA3D_Image_Free(p);
                        // lo mismo que ImageIO.ToRaw: el píxel transparente vale cero
                        for (int i = 3; i < len; i += 4)
                            if (datos[i] == 0) { datos[i - 3] = 0; datos[i - 2] = 0; datos[i - 1] = 0; }
                        var tex = new Texture2D(gd, w, h, false, SurfaceFormat.Color);
                        tex.SetData(datos);
                        entregar.Invoke(activo, new object[] { tex, null });
                        hechas++;
                    }
                }
                catch (Exception ex)
                {
                    fallos++;
                    if (fallos <= 5) Registrar("textura fallida " + nombre + ": " + ex.GetType().Name + ": " + ex.Message);
                }
            }
            _texturasListas = true;
            // el píxel de vanilla: la casa lo usa para los filamentos y los
            // trazos (TextureAssets.MagicPixel) y en servidor nunca se carga
            try
            {
                // (en servidor el campo nace NULO: no hay constructor del Asset
                //  público — se crea por su constructor interno)
                var tipoAsset = typeof(Asset<Texture2D>);
                var pixel = Terraria.GameContent.TextureAssets.MagicPixel
                    ?? (Asset<Texture2D>)Activator.CreateInstance(tipoAsset,
                        BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { "Images/MagicPixel" }, null);
                Terraria.GameContent.TextureAssets.MagicPixel = pixel;
                if (!pixel.IsLoaded)
                {
                    var texPixel = new Texture2D(gd, 2, 2, false, SurfaceFormat.Color);
                    var blanco = new Color[4];
                    for (int i = 0; i < 4; i++) blanco[i] = Color.White;
                    texPixel.SetData(blanco);
                    entregar.Invoke(pixel, new object[] { texPixel, null });
                    hechas++;
                }
                if (Terraria.GameContent.TextureAssets.MagicPixel == null || pixel.Value == null)
                    throw new Exception("el recurso del píxel sigue nulo tras entregarlo");
            }
            catch (Exception ex) { fallos++; Registrar("píxel de vanilla no entregado: " + ex.GetType().Name + ": " + ex.Message); }

            // v6.216 — EL PELO DEL MUÑECO: BoringSetup_2 llama Main.LoadHair
            // con el pelo del jugador, y en el server el arreglo PlayerHair
            // viene con Assets NULOS (las texturas de pelo viven en el
            // cliente). Se prestan el pelo 0 y el alternativo: UNA textura
            // blanca de 2×2 (invisible en el dibujo del arnés — el pelo
            // prestado nunca se ve, solo evita el NullReference del
            // camino de dibujo que la sonda recorre).
            try
            {
                var tipoAsset = typeof(Asset<Texture2D>);
                for (int pelo = 0; pelo < 2; pelo++)
                {
                    var arreglo = pelo == 0
                        ? Terraria.GameContent.TextureAssets.PlayerHair
                        : Terraria.GameContent.TextureAssets.PlayerHairAlt;
                    if (arreglo == null || arreglo.Length == 0) continue;
                    if (arreglo[0] != null && arreglo[0].IsLoaded) continue;
                    var asset = (Asset<Texture2D>)Activator.CreateInstance(tipoAsset,
                        BindingFlags.Instance | BindingFlags.NonPublic, null,
                        new object[] { pelo == 0 ? "Images/PlayerHair_0" : "Images/PlayerHairAlt_0" }, null);
                    var texPelo = new Texture2D(gd, 2, 2, false, SurfaceFormat.Color);
                    var vacio = new Color[4];      // TRANSPARENTE: el pelo prestado no se ve
                    texPelo.SetData(vacio);
                    entregar.Invoke(asset, new object[] { texPelo, null });
                    arreglo[0] = asset;
                    hechas++;
                }
            }
            catch (Exception ex) { fallos++; Registrar("pelo prestado no entregado: " + ex.GetType().Name + ": " + ex.Message); }

            Registrar("texturas de la casa entregadas al servidor: " + hechas + " · fallos: " + fallos);
        }

        private static void DibujarVanillaNpc(NPC n, Color color)
        {
            if (n.ModNPC == null) return;
            Asset<Texture2D> activo = ModContent.Request<Texture2D>(n.ModNPC.Texture);
            if (!activo.IsLoaded) return;
            Texture2D tex = activo.Value;
            int alto = tex.Height / Math.Max(1, Main.npcFrameCount[n.type]);
            int fila = n.frame.Height > 0 ? n.frame.Y / Math.Max(1, n.frame.Height) : 0;
            fila = Math.Clamp(fila, 0, tex.Height / Math.Max(1, alto) - 1);
            var marco = new Rectangle(0, fila * alto, tex.Width, alto);
            Main.spriteBatch.Draw(tex, n.position - Main.screenPosition, marco, color * n.Opacity, n.rotation,
                Vector2.Zero, n.scale, n.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }

        private static void DibujarVanillaProyectil(Projectile pr, Color color)
        {
            if (pr.ModProjectile == null) return;
            Asset<Texture2D> activo = ModContent.Request<Texture2D>(pr.ModProjectile.Texture);
            if (!activo.IsLoaded) return;
            Texture2D tex = activo.Value;
            int alto = tex.Height / Math.Max(1, Main.projFrames[pr.type]);
            var marco = new Rectangle(0, 0, tex.Width, alto);
            Main.spriteBatch.Draw(tex, pr.Center - Main.screenPosition, marco, color * pr.Opacity, pr.rotation,
                marco.Size() * 0.5f, pr.scale, pr.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }

        private static void Render(NPC jefe)
        {
            string error = Gl.Asegurar();
            if (error != null) { AvisoUnaVez("sin-graficos", "sin gráficos: " + error + " (sigo midiendo la IA)"); _modo = "ai"; return; }
            // v6.208 — LAS TEXTURAS PRIMERO: aunque el LOTE no exista (el
            // Effect de FNA muere en servidor), CargarTexturas crea las
            // Texture2D REALES en el device — la prueba del client.log
            // (ninguna textura de más de 16384 px) corre igual.
            if (!_texturasListas) CargarTexturas();
            SpriteBatch lote = Gl.Lote;
            if (lote == null)
            {
                AvisoUnaVez("sin-lote", "sin SpriteBatch (el Effect de FNA no vive en servidor): texturas verificadas, sin fotos");
                _modo = "ai";   // la IA se sigue midiendo; las fotos no
                return;
            }
            if (_graficos == null) _graficos = PrestarGestor(Gl.Dispositivo);

            int ancho = Gl.Ancho, alto = Gl.Alto;
            GraphicsDevice gd = Gl.Dispositivo;
            Player muñeco = Main.player[0];

            // ── la guarda: el servidor vuelve a ser servidor al salir ──
            SpriteBatch loteViejo = Main.spriteBatch;
            int netViejo = Main.netMode, myViejo = Main.myPlayer, swViejo = Main.screenWidth, shViejo = Main.screenHeight;
            bool dedViejo = Main.dedServ;
            Vector2 scrViejo = Main.screenPosition;
            GraphicsDeviceManager grafViejo = Main.graphics;
            float tiempoViejo = Main.GlobalTimeWrappedHourly;
            var rasterViejo = Main.Rasterizer;

            Main.spriteBatch = lote;
            Main.graphics = _graficos;       // null si no se pudo prestar: como estaba
            Main.netMode = NetmodeID.SinglePlayer;
            Main.dedServ = false;
            Main.myPlayer = 0;
            Main.screenWidth = ancho;
            Main.screenHeight = alto;
            Main.GlobalTimeWrappedHourly = _tick / 60f;
            // la cámara: entre el jefe y el muñeco
            Vector2 foco = jefe != null ? Vector2.Lerp(jefe.Center, muñeco.Center, 0.45f) : muñeco.Center;
            Main.screenPosition = foco - new Vector2(ancho * 0.5f, alto * 0.5f);
            // la matriz de vista del servidor nace SIN dispositivo gráfico (acceder a
            // su transformación sería un NRE): se presta una de verdad y se devuelve
            var vistaVieja = Main.GameViewMatrix;
            Main.GameViewMatrix = new Terraria.Graphics.SpriteViewMatrix(Gl.Dispositivo);
            Main.GameViewMatrix.Zoom = Vector2.One;
            if (Main.Rasterizer == null) Main.Rasterizer = new RasterizerState { CullMode = CullMode.None };
            // el chat del servidor no tiene tipografías: los avisos de la casa
            // (RegistroSistema.Fallo → Main.NewText) irían a un NRE del arnés
            var chatViejo = Main.chatMonitor;
            Main.chatMonitor = _chatMudo ?? (_chatMudo = new ChatMudo());

            // ── LA CÁMARA DE CINE: los mismos ganchos que corre el cliente ──
            if (_dibujarCine)
            {
                foreach (ModSystem s in ModContent.GetContent<ModSystem>())
                {
                    string nombre = s.GetType().Name;
                    if (nombre != "CamaraCine" && nombre != "CineDeBruma" && nombre != "SistemaDeOndas") continue;
                    try { s.ModifyScreenPosition(); }
                    catch (Exception ex) { Violacion("ModSystem " + nombre, "ModifyScreenPosition LANZÓ " + ex.GetType().Name + ": " + ex.Message); }
                }
            }

            try
            {
                gd.Clear(new Color(26, 14, 36));
                SamplerState muestreo = Main.DefaultSamplerState ?? SamplerState.LinearClamp;
                Matrix mtx = Main.GameViewMatrix.TransformationMatrix;

                // ── PASADA DE LOS NPC (Main.DrawNPCs: lote del mundo, cada NPC
                //    en try/catch, el End final fuera) ──
                lote.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, muestreo, DepthStencilState.None,
                    Main.Rasterizer, null, mtx);
                int npcs = 0;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || n.ModNPC == null) continue;
                    string quien = "NPC " + n.ModNPC.GetType().Name;
                    Vector2 screenPos = n.position - Main.screenPosition;
                    try
                    {
                        bool propio = n.ModNPC.PreDraw(lote, screenPos, Color.White);
                        if (!VFXCore.LoteAbierto) Violacion(quien, "salió del PreDraw con el lote CERRADO");
                        if (propio) DibujarVanillaNpc(n, Color.White);
                        npcs++;
                    }
                    catch (Exception ex)
                    {
                        Violacion(quien, "PreDraw/PostDraw LANZÓ " + ex.GetType().Name + ": " + ex.Message + Arriba(ex));
                        n.active = false;      // lo que hace vanilla en el cliente real
                    }
                }
                try { lote.End(); }
                catch (Exception ex) { Violacion("Main.DrawNPCs", "End LANZÓ " + ex.GetType().Name + ": " + ex.Message + " ← EL JUEGO MUERE"); }

                
                // v6.221 — el banco de las armas pinta ANTES las estelas de la librería (el mismo sitio del juego: detrás de todo)
                if (_v221PintarEstelas)
                {
                    try
                    {
                        foreach (ModSystem s221 in ModContent.GetContent<ModSystem>())
                            if (s221 is global::AethonMod.Content.VFX.SistemaDeEstelas e221) e221.PostDrawTiles();
                    }
                    catch (Exception ex221) { Violacion("SistemaDeEstelas", "PostDrawTiles LANZÓ " + ex221.GetType().Name + ": " + ex221.Message); }
                    try { if (VFXCore.LoteAbierto) lote.End(); } catch { }
                }
// ── PASADA DE LOS PROYECTILES (Main.DrawProjectiles) ──
                lote.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, muestreo, DepthStencilState.None,
                    Main.Rasterizer, null, mtx);
                int dibujados = 0;
                Color luz = Color.White;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || pr.ModProjectile == null) continue;
                    string quien = "Proyectil " + pr.ModProjectile.GetType().Name;
                    try
                    {
                        bool propio = pr.ModProjectile.PreDraw(ref luz);
                        if (!VFXCore.LoteAbierto) Violacion(quien, "salió del PreDraw con el lote CERRADO");
                        if (propio) DibujarVanillaProyectil(pr, luz);
                        pr.ModProjectile.PostDraw(luz);
                        if (!VFXCore.LoteAbierto) Violacion(quien, "salió del PostDraw con el lote CERRADO");
                        dibujados++;
                    }
                    catch (Exception ex)
                    {
                        Violacion(quien, "PreDraw/PostDraw LANZÓ " + ex.GetType().Name + ": " + ex.Message + Arriba(ex));
                        pr.active = false;     // lo que hace tML en el cliente real
                    }
                }
                
// EL CIERRE DE VANILLA: si el lote no está abierto, aquí el juego real muere
                try { lote.End(); }
                catch (Exception ex) { Violacion("Main.DrawProjectiles", "End LANZÓ " + ex.GetType().Name + ": " + ex.Message + " ← EL JUEGO MUERE"); }

                _fotos++;
                _dibujadosTotal += dibujados + npcs;
                string ruta = Path.Combine(Salida, _nombre + "_" + _tick.ToString("D6") + ".png");
                int pintados = Gl.GuardarPng(ruta);
                if (pintados < _pintadosMin) _pintadosMin = pintados;
                _pintadosSum += pintados;
                if (_fotos % 6 == 1)
                    Registrar("foto " + Path.GetFileName(ruta) + " · npcs=" + npcs + " proyectiles dibujados=" + dibujados
                        + " · píxeles pintados=" + pintados + " · estado=" + (jefe == null ? -1 : jefe.ai[0]) + " ataque=" + AethonSellado.EstadoDivino);
            }
            finally
            {
                // el contrato del arnés: devuelve el estado del servidor tal cual estaba
                try { if (VFXCore.LoteAbierto) lote.End(); } catch { }
                Main.spriteBatch = loteViejo;
                Main.graphics = grafViejo;
                Main.netMode = netViejo;
                Main.dedServ = dedViejo;
                Main.myPlayer = myViejo;
                Main.screenPosition = scrViejo;
                Main.screenWidth = swViejo;
                Main.screenHeight = shViejo;
                Main.GameViewMatrix = vistaVieja;
                Main.GlobalTimeWrappedHourly = tiempoViejo;
                Main.Rasterizer = rasterViejo;
                Main.chatMonitor = chatViejo;
            }
        }

        // ════════════════════════════════════════════════════════════
        //  v6.214 — LA SONDA DE LA MONTURA Y DE LAS ENTREGAS
        //  La v6.213 se dio por curada con una prueba que NUNCA pasó por
        //  el sitio donde se cerraba el juego (PlayerDrawSet.BoringSetup →
        //  Player.HeightOffsetVisual → Mount.PlayerOffset). La sonda
        //  recorre AHORA ese camino con las funciones del juego de verdad:
        //  la estructura de MountData, los getters frame por frame, el
        //  BoringSetup del dibujo y las dos capas que dibujan la montura.
        // ════════════════════════════════════════════════════════════
        private const string SONDA_MONTURA = "SONDA de la montura";
        private const string SONDA_ENTREGAS = "SONDA de las entregas";
        /// <summary>La línea de PlayerDrawSet.cs donde la v6.213 cerraba el juego («mountOffSet =
        /// drawPlayer.HeightOffsetVisual», dentro de BoringSetup_2), en el tModLoader de estas pruebas.</summary>
        private const int LINEA_DEL_CIERRE = 297;
        private static readonly List<string> _sondaEstado = new();          // el último retrato de la montura
        private static readonly HashSet<string> _sondaFallosTexto = new();  // cada fallo distinto, una vez
        private static readonly List<string> _entregasEstado = new();
        private static readonly HashSet<string> _entregasFallosTexto = new();
        private static int _sondaVeces, _sondaPruebas, _sondaFallos, _sondaPintados = -1;
        private static int _entregasFallos, _entregasEnInventario = -1, _entregasEnElSuelo = -1;
        private static bool _entregasProbadas;

        /// <summary>Un fallo de las sondas cuenta como VIOLACIÓN DEL LOTE (el veredicto del arnés la exige en 0) y queda, además, en su propia sección del informe.</summary>
        private static void FalloSonda(string sonda, string que)
        {
            int antes = _firmasViolacion.Count;
            Violacion(sonda, que);
            if (_firmasViolacion.Count == antes) return;
            if (sonda == SONDA_MONTURA) { _sondaFallos++; _sondaFallosTexto.Add("  ✘ FALLO — " + que); }
            else { _entregasFallos++; _entregasFallosTexto.Add("  ✘ FALLO — " + que); }
        }

        /// <summary>¿La excepción nació en los GETTERS DEL OFFSET de la montura? Es el sitio exacto del cierre que reportó el usuario.</summary>
        private static bool EsCierreDelOffset(Exception ex)
        {
            string trama = ex.StackTrace ?? "";
            return trama.Contains("Mount.get_PlayerOffset") || trama.Contains("Mount.get_PlayerOffsetHitbox")
                || trama.Contains("Player.get_HeightOffsetVisual") || trama.Contains("Player.get_HeightOffsetHitboxCenter");
        }

        /// <summary>Los píxeles visibles (alfa > 0) de un rectángulo de una textura. El servidor de
        /// pruebas no deja leer de vuelta una Texture2D (GetData contesta todo cero aunque la imagen
        /// esté pintada): se cuentan en los BYTES que el arnés subió a la GPU, que son los mismos
        /// del PNG del fuente que el juego cargaría en el cliente.</summary>
        private static int PixelesPintados(Texture2D tex, Rectangle marco)
        {
            byte[] px;
            int ancho;
            if (_bytesSubidos.TryGetValue(tex, out var subido)) { px = subido.datos; ancho = subido.ancho; }
            else { px = new byte[tex.Width * tex.Height * 4]; tex.GetData(px); ancho = tex.Width; }
            if (px == null) return -1;
            int altoTotal = px.Length / 4 / Math.Max(1, ancho);
            int n = 0;
            for (int y = Math.Max(0, marco.Top); y < marco.Bottom && y < altoTotal; y++)
                for (int x = Math.Max(0, marco.Left); x < marco.Right && x < ancho; x++)
                    if (px[(y * ancho + x) * 4 + 3] > 0) n++;
            return n;
        }

        /// <summary>Lo que el arnés subió a cada Texture2D prestada (los bytes decodificados del PNG).</summary>
        private static readonly Dictionary<Texture2D, (int ancho, byte[] datos)> _bytesSubidos = new();

        /// <summary>Entrega a UN recurso de la casa la Texture2D real de su PNG del fuente
        /// (el mismo reparto de CargarTexturas, dirigido al recurso exacto que el juego lee).</summary>
        private static bool EntregarTextura(Asset<Texture2D> activo, string relPng)
        {
            try
            {
                string ruta = Path.Combine(_raizMod, relPng);
                if (!File.Exists(ruta)) return false;
                MethodInfo entregar = typeof(Asset<Texture2D>).GetMethod("SubmitLoadedContent",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                using (var ms = new MemoryStream(File.ReadAllBytes(ruta)))
                {
                    nint p = Fna3d.ReadImageStream(ms, out int w, out int h, out int len);
                    if (p == nint.Zero) return false;
                    var datos = new byte[len];
                    Marshal.Copy(p, datos, 0, len);
                    Fna3d.FNA3D_Image_Free(p);
                    for (int i = 3; i < len; i += 4)
                        if (datos[i] == 0) { datos[i - 3] = 0; datos[i - 2] = 0; datos[i - 1] = 0; }
                    var tex = new Texture2D(Gl.Dispositivo, w, h, false, SurfaceFormat.Color);
                    tex.SetData(datos);
                    entregar.Invoke(activo, new object[] { tex, null });
                    _bytesSubidos[tex] = (w, datos);
                    return true;
                }
            }
            catch (Exception ex)
            {
                AvisoUnaVez("entregar-" + relPng, "no se pudo entregar la textura " + relPng + ": " + ex.Message);
                return false;
            }
        }

        /// <summary>El cuerpo de la montura COMO LO TIENE EL CLIENTE. En servidor toda textura de
        /// montura se queda en Asset&lt;Texture2D&gt;.Empty (ModContent.HasAsset devuelve false en
        /// dedicado y tML no carga imágenes). Si el .tmod trae el archivo, el arnés crea el recurso
        /// con el nombre que le daría el cliente y le entrega la Texture2D real. Devuelve false si
        /// el mod NO trae el archivo: entonces el juego no tiene cuerpo que dibujar.</summary>
        private static bool PrestarCuerpo(Mount.MountData datos, string nombre)
        {
            Mod mod = ModLoader.GetMod("AethonMod");
            string rel = nombre.Substring("AethonMod/".Length);
            if (mod == null || (!mod.FileExists(rel + ".png") && !mod.FileExists(rel + ".rawimg"))) return false;
            if (datos.backTexture != null && !ReferenceEquals(datos.backTexture, Asset<Texture2D>.Empty)) return true;
            var tipoAsset = typeof(Asset<Texture2D>);
            var nuevo = (Asset<Texture2D>)Activator.CreateInstance(tipoAsset,
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { nombre }, null);
            if (!EntregarTextura(nuevo, rel + ".png")) return false;
            datos.backTexture = nuevo;
            return true;
        }

        /// <summary>Recorre con las funciones DEL JUEGO el camino que recorría el cliente cada fotograma montado.</summary>
        private static void SondaMontura()
        {
            Player p = Main.player[0];
            _sondaVeces++;
            _sondaEstado.Clear();
            if (!p.mount.Active)
            {
                FalloSonda(SONDA_MONTURA, "el muñeco no está montado (mount.Active=false) en el tick " + _tick);
                return;
            }
            // los datos de LA MONTURA QUE CABALGA el muñeco: los mismos que lee el juego al dibujar
            Mount.MountData datos = p.mount._data;
            int total = Math.Max(1, datos.totalFrames);

            // (1) LA ESTRUCTURA que el juego lee al dibujar
            if (datos.totalFrames < 1) FalloSonda(SONDA_MONTURA, "MountData.totalFrames=" + datos.totalFrames);
            if (datos.playerYOffsets == null)
                FalloSonda(SONDA_MONTURA, "MountData.playerYOffsets es NULL: el juego muere con NullReference al montar");
            else if (datos.playerYOffsets.Length < datos.totalFrames)
                FalloSonda(SONDA_MONTURA, "playerYOffsets mide " + datos.playerYOffsets.Length + " y hay " + datos.totalFrames
                    + " frames: Mount.PlayerOffset lee playerYOffsets[_frame] y muere con IndexOutOfRange (EL CIERRE DE LA v6.213)");
            if (datos.textureWidth < 1 || datos.textureHeight < Math.Max(1, datos.totalFrames))
                FalloSonda(SONDA_MONTURA, "MountData.textureWidth/textureHeight=" + datos.textureWidth + "×" + datos.textureHeight
                    + ": Mount.Draw cortaría un frame sin píxeles");
            // el cuerpo: MountData.backTexture, el recurso que el juego llena con el archivo «{Texture}_Back»
            if (!_texturasListas) CargarTexturas();
            var montura = new List<global::AethonMod.Content.Mounts.MonturaAndarEstelar>(
                ModContent.GetContent<global::AethonMod.Content.Mounts.MonturaAndarEstelar>())[0];
            string nombreCuerpo = montura.Texture + "_Back";
            bool cuerpoEnElMod = PrestarCuerpo(datos, nombreCuerpo);
            Asset<Texture2D> cuerpo = datos.backTexture;
            if (!cuerpoEnElMod)
                FalloSonda(SONDA_MONTURA, "el mod NO trae el archivo «" + nombreCuerpo + "»: el juego no tiene cuerpo que dibujar (la estrella nunca se veía)");
            _sondaPruebas += 4;
            _sondaEstado.Add("  estructura: totalFrames=" + datos.totalFrames + " · playerYOffsets="
                + (datos.playerYOffsets == null ? "NULL" : datos.playerYOffsets.Length.ToString())
                + " · textureWidth×textureHeight=" + datos.textureWidth + "×" + datos.textureHeight
                + " · cuerpo «_Back»: " + (!cuerpoEnElMod ? "NO ESTÁ EN EL MOD" : cuerpo != null && cuerpo.IsLoaded ? "cargado" : "sin cargar"));

            // (2) LOS GETTERS DEL CIERRE, frame por frame
            for (int f = 0; f < total; f++)
            {
                p.mount._frame = f;
                try
                {
                    int offset = p.mount.PlayerOffset;              // aquí moría la v6.213
                    int hitbox = p.mount.PlayerOffsetHitbox;
                    float visual = p.HeightOffsetVisual;
                    float centro = p.HeightOffsetHitboxCenter;
                    Vector2 montado = p.MountedCenter;
                    _sondaPruebas += 5;
                    if (float.IsNaN(visual) || float.IsNaN(centro) || EsNan(montado)) FalloSonda(SONDA_MONTURA, "frame " + f + ": los getters del juego devuelven NaN");
                    int esperado = datos.playerYOffsets != null && f < datos.playerYOffsets.Length ? datos.playerYOffsets[f] : int.MinValue;
                    if (offset != esperado)
                        FalloSonda(SONDA_MONTURA, "frame " + f + ": Mount.PlayerOffset=" + offset + " y playerYOffsets[" + f + "]=" + esperado);
                    _sondaEstado.Add("  frame " + f + ": PlayerOffset=" + offset + " · PlayerOffsetHitbox=" + hitbox + " · HeightOffsetVisual=" + visual
                        + " · HeightOffsetHitboxCenter=" + centro + " · MountedCenter=(" + montado.X.ToString("0.0") + "," + montado.Y.ToString("0.0") + ")");
                }
                catch (Exception ex)
                {
                    FalloSonda(SONDA_MONTURA, "frame " + f + ": LOS GETTERS DEL JUEGO LANZARON " + ex.GetType().Name + ": " + ex.Message + Arriba(ex)
                        + (EsCierreDelOffset(ex) ? " ← EL CIERRE QUE REPORTÓ EL USUARIO" : ""));
                    break;
                }
            }

            // (3) EL SITIO EXACTO DEL CIERRE: la cadena con la que el cliente
            //     prepara el dibujo del jugador
            var dibujos = new List<DrawData>();
            PlayerDrawSet info = default;
            info.drawPlayer = p;               // por si la cadena se detiene antes de llenarlo
            bool cadena = false, pasoElCierre = false;
            string dondeSeDetuvo = "";
            try
            {
                // el servidor no tiene motor de luz (Lighting.GetColor moriría en NullReference):
                // con Main.gameMenu prestado el juego contesta como en su propio menú
                bool menuViejo = Main.gameMenu;
                Main.gameMenu = true;
                // v6.216 — EL PELO PRESTADO: BoringSetup_2 llama Main.LoadHair
                // cuando el jinete tiene un pelo que el server NO cargó (las
                // texturas de pelo viven en el cliente). El pelo 0 (el calvo
                // de siempre) EXISTE en el server: se le pide prestado al
                // muñeco para que la cadena llegue al final (el pelo real
                // se restaura al salir).
                int peloViejo = p.hair;
                if (p.hair != 0) p.hair = 0;
                try
                {
                    info.BoringSetup(p, dibujos, new List<int>(), new List<int>(), p.position, 0f, 0f, default(Vector2));
                }
                finally
                {
                    Main.gameMenu = menuViejo;
                    p.hair = peloViejo;
                }
                cadena = true;
                pasoElCierre = true;
                _sondaPruebas++;
            }
            catch (Exception ex)
            {
                // ¿LLEGÓ a pasar el sitio del cierre? En el código del juego el cierre está en la
                // línea 297 de PlayerDrawSet.cs (mountOffSet = drawPlayer.HeightOffsetVisual). Si la
                // trama dice que la cadena iba MÁS ABAJO (por ejemplo en Main.LoadHair, línea 665:
                // el pelo de vanilla, que el servidor no carga), el sitio se pasó. Si el error nació
                // en los getters del offset, o la cadena se detuvo en una línea anterior, NO.
                int linea = LineaDelDibujo(ex);
                if (EsCierreDelOffset(ex))
                    FalloSonda(SONDA_MONTURA, "PlayerDrawSet.BoringSetup LANZÓ " + ex.GetType().Name + ": " + ex.Message + Arriba(ex)
                        + " ← EL CIERRE QUE REPORTÓ EL USUARIO, REPRODUCIDO");
                else if (linea == 0 || linea > LINEA_DEL_CIERRE)
                {
                    pasoElCierre = true;
                    dondeSeDetuvo = SitioDelFallo(ex);
                }
                else
                    FalloSonda(SONDA_MONTURA, "PlayerDrawSet.BoringSetup se detuvo ANTES de llegar al sitio del cierre (iba por la línea "
                        + linea + " de PlayerDrawSet.cs y el cierre es la " + LINEA_DEL_CIERRE + "): " + ex.GetType().Name + ": " + ex.Message + Arriba(ex));
            }
            _sondaEstado.Add("  PlayerDrawSet.BoringSetup (el sitio exacto del cierre es su línea " + LINEA_DEL_CIERRE + "): "
                + (cadena ? "corrió entera sin detenerse (Main.gameMenu prestado: el servidor no tiene motor de luz)"
                : pasoElCierre ? "PASÓ el sitio del cierre y siguió hasta " + dondeSeDetuvo
                    + " — un recurso de vanilla que el servidor no carga (el servidor no dibuja); el resto del dibujo de la montura se recorre abajo con Mount.Draw"
                : "NO pasó el sitio del cierre (ver los fallos)"));

            // (3b) EL GANCHO QUE EL CLIENTE LLAMA ANTES DE LAS CAPAS: los
            //      ModifyDrawInfo de los mods (la casa tiene dos)
            try
            {
                Terraria.ModLoader.PlayerLoader.ModifyDrawInfo(ref info);
                _sondaPruebas++;
            }
            catch (Exception ex)
            {
                FalloSonda(SONDA_MONTURA, "PlayerLoader.ModifyDrawInfo (los ganchos de dibujo de los mods) LANZÓ " + ex.GetType().Name + ": " + ex.Message + Arriba(ex));
            }

            // (4) EL DIBUJO DE VERDAD: Mount.Draw es LA función con la que las dos
            //     capas del cliente dibujan la montura (la 02 detrás del jinete, con
            //     los tipos 0 y 1; la 23 delante, con los tipos 2 y 3). Si la cadena
            //     anterior llegó hasta el final se llama a las capas; si no, a
            //     Mount.Draw con los mismos cuatro tipos y argumentos neutros.
            Texture2D textura = cuerpo != null && cuerpo.IsLoaded ? cuerpo.Value : null;
            for (int f = 0; f < total; f++)
            {
                p.mount._frame = f;
                var lista = new List<DrawData>();
                try
                {
                    if (cadena)
                    {
                        PlayerDrawSet capas = info;          // una copia de la estructura, con SU lista de dibujos
                        capas.DrawDataCache = lista;
                        Terraria.DataStructures.PlayerDrawLayers.DrawPlayer_02_MountBehindPlayer(ref capas);
                        Terraria.DataStructures.PlayerDrawLayers.DrawPlayer_23_MountFront(ref capas);
                    }
                    else
                    {
                        Vector2 sitio = p.position;
                        for (int capa = 0; capa <= 3; capa++) p.mount.Draw(lista, capa, p, sitio, Color.White, SpriteEffects.None, 0f);
                    }
                    _sondaPruebas++;
                }
                catch (Exception ex)
                {
                    FalloSonda(SONDA_MONTURA, "frame " + f + ": EL DIBUJO DE LA MONTURA (Mount.Draw, los tipos 0 a 3) LANZÓ " + ex.GetType().Name + ": " + ex.Message + Arriba(ex)
                        + (EsCierreDelOffset(ex) ? " ← EL CIERRE QUE REPORTÓ EL USUARIO, REPRODUCIDO" : ""));
                    continue;
                }
                // Mount.Draw corta el cuerpo así: alto = textura.Height / totalFrames;
                // rectángulo = (0, alto·frame, MountData.textureWidth, alto), y a ese cuerpo le
                // quita las dos últimas filas (Height − 2): el origen es el centro del frame.
                int delCuerpo = 0, pintados = -1;
                Rectangle? cortadoReal = null;
                if (textura != null)
                {
                    int alto = Math.Max(1, textura.Height / total);
                    var pleno = new Rectangle(0, alto * f, datos.textureWidth, alto);
                    var recortado = new Rectangle(0, alto * f, datos.textureWidth, Math.Max(1, alto - 2));
                    var origenEsperado = new Vector2(textura.Width / 2f, textura.Height / (2f * total));
                    foreach (DrawData d in lista)
                    {
                        if (d.texture != textura) continue;
                        delCuerpo++;
                        Rectangle? cortado = d.sourceRect;
                        cortadoReal ??= cortado;
                        if (!cortado.HasValue || (cortado.Value != pleno && cortado.Value != recortado))
                            FalloSonda(SONDA_MONTURA, "frame " + f + ": el juego corta el cuerpo con el rectángulo " + cortado + " y debe ser " + pleno
                                + " (o el mismo sin sus dos últimas filas, " + recortado + ")");
                        if (d.origin != origenEsperado)
                            FalloSonda(SONDA_MONTURA, "frame " + f + ": el origen del dibujo es " + d.origin + " y debería ser " + origenEsperado);
                        if (EsNan(d.position)) FalloSonda(SONDA_MONTURA, "frame " + f + ": el dibujo de la montura cae en una posición NaN");
                    }
                    if (cortadoReal.HasValue)
                        try { pintados = PixelesPintados(textura, cortadoReal.Value); }
                        catch (Exception ex) { AvisoUnaVez("pixeles-montura", "no se pudieron leer los píxeles del cuerpo: " + ex.Message); }
                }
                _sondaEstado.Add("  frame " + f + ": dibujos del cuerpo=" + delCuerpo + " de " + lista.Count + " DrawData"
                    + (cadena ? " (las capas 02 y 23 del cliente)" : " (Mount.Draw con los tipos 0 a 3)")
                    + (cortadoReal.HasValue ? " · rectángulo cortado=" + cortadoReal.Value.Width + "×" + cortadoReal.Value.Height + " en Y=" + cortadoReal.Value.Y : "")
                    + (pintados >= 0 ? " · píxeles con alfa dentro=" + pintados + " de " + (cortadoReal.Value.Width * cortadoReal.Value.Height) : ""));
                if (delCuerpo == 0)
                    FalloSonda(SONDA_MONTURA, "frame " + f + ": el dibujo de la montura (Mount.Draw) no produce NINGÚN dibujo del cuerpo (la estrella no se vería)");
                if (pintados == 0)
                    FalloSonda(SONDA_MONTURA, "frame " + f + ": el rectángulo que el juego corta está vacío (0 píxeles con alfa)");
                if (pintados > _sondaPintados) _sondaPintados = pintados;
            }

            // ════════════════════════════════════════════════════════
            //  (5) v6.215 — EL JUGADOR DESAPARECE AL MONTAR. La carta:
            //  «al usar la montura el jugador desaparece (se convierte
            //  en la montura)». LA MISMA CADENA DEL CLIENTE, sin
            //  adivinar: GetDrawLayers resetea la visibilidad de TODAS
            //  las capas y llama a los HideDrawLayers de los mods (el
            //  de la casa esconde todo menos la del grimorio) — aquí se
            //  cuenta lo que QUEDÓ VISIBLE montado. La capa del libro
            //  (GrimorioMonturaLayer) DEBE verse; las del cuerpo del
            //  jugador NO.
            // ════════════════════════════════════════════════════════
            try
            {
                // EL ORDEN IMPORTA (v6.215-c): GetDrawLayers RESETEA la
                // visibilidad de TODAS las capas (los objetos capa son los
                // mismos en cada pase). El BUSTO se pregunta PRIMERO y el
                // CUERPO AL FINAL: así el conteo del cuerpo lee el resultado
                // de SU pase, no el reset del busto.
                var capasOrden = Terraria.ModLoader.PlayerDrawLayerLoader.DrawOrder;
                var visiblesCuerpo = new List<string>();
                var visiblesCabeza = new List<string>();
                PlayerDrawSet infoCapas = info;
                infoCapas.drawPlayer = p;
                infoCapas.headOnlyRender = false;
                PlayerDrawSet infoCabeza = info;
                infoCabeza.drawPlayer = p;
                infoCabeza.headOnlyRender = true;
                // GetDrawLayers es PUBLIC en este tML (la primera versión de la
                // sonda lo buscaba solo como NonPublic y caía al respaldo que
                // NUNCA llama a los HideDrawLayers de los mods — falso fallo)
                var mGet = typeof(Terraria.ModLoader.PlayerDrawLayerLoader).GetMethod("GetDrawLayers",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                PlayerDrawLayer[] delCuerpo = null, deLaCabeza = null;
                if (mGet != null)
                {
                    // 1) EL BUSTO (primero: su reset no estropea el pase del cuerpo)
                    deLaCabeza = (PlayerDrawLayer[])mGet.Invoke(null, new object[] { infoCabeza });
                    foreach (PlayerDrawLayer capa in deLaCabeza)
                        if (capa.Visible && capa.IsHeadLayer) visiblesCabeza.Add(capa.Name);
                    // 2) EL CUERPO (el pase que el cliente dibuja de verdad)
                    delCuerpo = (PlayerDrawLayer[])mGet.Invoke(null, new object[] { infoCapas });
                    foreach (PlayerDrawLayer capa in delCuerpo)
                        if (capa.Visible) visiblesCuerpo.Add(capa.Name);
                }
                else
                {
                    // sin reflexión: se recorren las capas registradas a mano
                    foreach (PlayerDrawLayer capa in capasOrden)
                        if (capa.GetDefaultVisibility(infoCapas)) visiblesCuerpo.Add(capa.Name);
                }
                _sondaPruebas += delCuerpo != null ? 3 : 1;
                _sondaEstado.Add("  EL JUGADOR DESAPARECE: visibles montado=" + visiblesCuerpo.Count
                    + (visiblesCuerpo.Count > 0 ? " [" + string.Join(", ", visiblesCuerpo) + "]" : "")
                    + " · visibles en el busto=" + visiblesCabeza.Count
                    + " · capas registradas=" + capasOrden.Count + " (las de MODS solo existen en el CLIENTE)");
                // LAS CAPAS DEL CUERPO DEL JUGADOR: todas escondidas.
                // (v6.216: la capa del grimorio en modo montura SE RETIRÓ
                //  de la casa — la carta: «quitalo que no es necesario».
                //  Montado, el jinete ES el destello, sin libro.)
                bool monturaVisible = visiblesCuerpo.Exists(n => n.Contains("MountBack") || n.Contains("MountFront"));
                if (visiblesCuerpo.Exists(n => n.EndsWith("+Head") || n.EndsWith(": Head") || n.EndsWith("+Torso") || n.EndsWith("+Skin")))
                    FalloSonda(SONDA_MONTURA, "montado quedó visible el CUERPO del jugador (cabeza/torso): no desapareció — visibles: "
                        + string.Join(", ", visiblesCuerpo));
                if (monturaVisible)
                    FalloSonda(SONDA_MONTURA, "montado quedaron visibles las capas de la MONTURA (MountBack/MountFront): la textura del cuerpo se dibujaría encima del destello");
                // LA CAPA DEL GRIMORIO YA NO EXISTE (v6.216): si algún día
                // vuelve a registrarse, la sonda debe enterarse — el
                // jinete montado viaja SIN libro (la carta).
                var capaLibro = new List<PlayerDrawLayer>(
                    Terraria.ModLoader.PlayerDrawLayerLoader.DrawOrder)
                    .FindAll(c => c.Name.Contains("GrimorioMonturaLayer"));
                if (capaLibro.Count > 0)
                    FalloSonda(SONDA_MONTURA, "la capa del grimorio en modo montura SIGUE REGISTRADA (v6.216: la carta mandó retirarla)");
                _sondaEstado.Add("  EL GRIMORIO EN MODO MONTURA: retirado (la carta v6.216) · capas que lo mencionan: " + capaLibro.Count);
                // EL BUSTO: el jinete conserva su cara en el mapa/inventario
                if (deLaCabeza != null && visiblesCabeza.Count == 0)
                    FalloSonda(SONDA_MONTURA, "el BUSTO del mapa/inventario quedó vacío (headOnlyRender): el jinete perdería su cara en la interfaz");
            }
            catch (Exception ex)
            {
                FalloSonda(SONDA_MONTURA, "LA SONDA DE CAPAS (GetDrawLayers + HideDrawLayers) LANZÓ " + ex.GetType().Name + ": " + ex.Message + Arriba(ex));
            }

            // ════════════════════════════════════════════════════════
            //  (6) v6.215 — EL DESTELLO DEL CUERPO. El mismo dibujo de
            //  la mascota (DestelloAethon, el helper compartido): aquí
            //  se llena el búfer de la casa y se cuenta que quede algo
            //  (si Dibujar lanza o produce 0 quads, el jinete montado
            //  sería INVISIBLE — el bug silencioso más feo posible).
            // ════════════════════════════════════════════════════════
            try
            {
                VFXCore.Begin();
                global::AethonMod.Content.VFX.DestelloAethon.Dibujar(
                    p.Center, Main.GlobalTimeWrappedHourly, 0f, 1f, 1f, 1f, 1f, 1f,
                    global::AethonMod.Content.Mounts.MonturaAndarEstelar.Rastro, p.velocity.Length());
                // el conteo real: QuadCount del búfer (public en la casa)
                int enBuffer = VFXCore.QuadCount;
                _sondaPruebas++;
                _sondaEstado.Add("  EL DESTELLO DEL CUERPO: quads en el búfer=" + enBuffer
                    + " (velo + halo + 10 rayos + 26 perlas + 6 chispas + núcleo ≈ 110)");
                if (enBuffer < 50)
                    FalloSonda(SONDA_MONTURA, "el destello del cuerpo puso " + enBuffer + " quads en el búfer (se esperaban ~110): montado, el jinete sería un punto");
                // LA LIMPIEZA SEGURA en el server: FlushAdditive vacía el búfer
                // (Begin() solo lo re-crea: los quads muertos se contaban en el
                // presupuesto del frame siguiente — la «VIOLACIÓN DEL LOTE»
                // que la propia sonda provocaba en la primera versión)
                VFXCore.FlushAdditive(null, false);
            }
            catch (Exception ex)
            {
                FalloSonda(SONDA_MONTURA, "EL DESTELLO DEL CUERPO (DestelloAethon.Dibujar) LANZÓ " + ex.GetType().Name + ": " + ex.Message + Arriba(ex));
                try { VFXCore.Begin(); } catch { }
            }

            // ════════════════════════════════════════════════════════
            //  (7) v6.216 — LA CARTA NUEVA, PROBADA POR CÓDIGO:
            //   · EL DASH: el pago y el rumbo se prueban DIRECTO (lo
            //     mismo que ejecuta el doble-tap cuando lo toca el
            //     humano — aquí con las manos del arnés). EL MANÁ: se
            //     activa con 400 y tras 120 ticks del arnés (el bucle
            //     normal del server) el maná debe seguir EN 200: UN
            //     solo pago (la carta).
            //   · EL VUELO INFINITO: tras 900 ticks del arnés volando,
            //     el reloj de vuelo (_flyTime) sigue LLENO, la fatiga
            //     en 0 y la montura sigue activa (la queja: «tras un
            //     tiempo esta se desactiva»).
            //   · LA PRESENCIA ESTELAR: un segundo jugador cerca del
            //     jinete recibe el buff EstadoPresenciaEstelar.
            //  (el anillo de soles rúnicos es DIBUJO: los quads cuentan
            //   en el búfer del destello, en el chequeo (6) de arriba)
            // ════════════════════════════════════════════════════════
            try
            {
                // ── EL DASH: activación por código (el camino del mod) ──
                int manaAntes = p.statMana;
                p.statManaMax2 = 400;   // el tope del muñeco también (si no, el
                p.statMana = 400;       // juego lo re-clampa a su max viejo)
                // LA ACTIVACIÓN (lo que el doble-tap ejecuta en el mod)
                SondaDashV6217(p);   // v6.217: una sola vez, rumbo Vector2, se apaga sola
                // EL CHEQUEO DEL PAGO ÚNICO y del VUELO INFINUTO viven en
                // ChequeosPosterioresV6216 (abajo): el arnés corre su bucle
                // normal y ahí se mira el maná a los +120 y la montura a los
                // +900 — sin simular ticks a mano (el server YA los da).
                _dashTickPago = _tick;
                _dashManaAlPagar = p.statMana;
                _vueloInfinitoTick = _tick;
                _vueloInfinitoVisto = false;
                _chequeoPresencia = false;

                // ── LA PRESENCIA ESTELAR (la carta: los aliados cerca del
                //    jinete reciben su buff) — un segundo jugador al lado.
                //    OJO DEL SERVER: el jugador 1 NO es el del cliente: sus
                //    arreglos vienen VACÍOS (FindBuffIndex lee buffType[n]
                //    y muere si la lista no está llena) — se le regala el
                //    ANCHO REAL que usa el juego (Player.maxBuffs) ──
                // EL JUGADOR DE VERDAD (v6.217): el objeto que el arranque deja en
                // cada hueco nace ANTES de cargar los mods y su buffImmune mide
                // el largo original del juego (355), así que AddBuff con un buff
                // del mod (el 373) revienta y el reparto, que está protegido,
                // lo salta. Cuando un cliente se conecta de verdad el juego
                // vuelve a crear el jugador del hueco (MessageBuffer.GetData y
                // RemoteClient.Reset: Main.player[n] = new Player()); aquí se
                // hace lo mismo, para medir al aliado de verdad.
                Player aliado = Main.player[1];
                if (aliado == null || aliado.buffImmune == null || aliado.buffImmune.Length < global::Terraria.ModLoader.BuffLoader.BuffCount)
                {
                    aliado = new Player();
                    aliado.whoAmI = 1;
                    Main.player[1] = aliado;
                    Registrar("v6.217 · el aliado nace como un jugador conectado de verdad (new Player): buffImmune=" + aliado.buffImmune.Length
                        + " casillas · buffs cargados=" + global::Terraria.ModLoader.BuffLoader.BuffCount);
                }
                aliado.active = true;
                aliado.dead = false;
                // LA VIDA DEL MILLÓN (como el muñeco): el modo montura pelea,
                // y un aliado muerto (dead=true) ya no recibe el reparto
                aliado.statLifeMax = aliado.statLifeMax2 = 1000000;
                aliado.statLife = 1000000;
                aliado.Center = p.Center + new Vector2(60f, 0f);
                // OJO DEL SERVER: el jugador 1 NUNCA pasó por el cliente:
                // sus arreglos (buff E inventario — HeldItem lee
                // inventory[58] y muere con el inventario nulo) vienen
                // VACÍOS. Se copian los del muñeco (los que el juego le
                // dio al jugador 0): el aliado queda COMPLETO.
                if (aliado.buffType == null || aliado.buffType.Length == 0)
                {
                    aliado.buffType = new int[p.buffType.Length];
                    aliado.buffTime = new int[p.buffType.Length];
                }
                if (aliado.buffImmune == null || aliado.buffImmune.Length == 0)
                    aliado.buffImmune = new bool[p.buffImmune.Length];
                // LOS MODPLAYERS (v6.216): GetModPlayer lee
                // modPlayers[instancia.Index] (campo interno de tML) y el
                // aliado fantasma los trae NULOS (se crean al montar el
                // jugador de verdad). Se prestan LOS DEL MUÑECO por
                // reflexión (mismos índices, otro jugador).
                try
                {
                    var campoMP = typeof(Player).GetField("modPlayers",
                        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    var delMuñeco = (ModPlayer[])campoMP?.GetValue(p);
                    var suyos = (ModPlayer[])campoMP?.GetValue(aliado);
                    if (delMuñeco != null && delMuñeco.Length > 0 && (suyos == null || suyos.Length == 0))
                        campoMP.SetValue(aliado, delMuñeco);
                }
                catch { /* el aliado ya tiene los suyos */ }
                if (aliado.inventory == null || aliado.inventory.Length < 58 || aliado.inventory[0] == null)
                {
                    aliado.inventory = new Item[p.inventory.Length];
                    for (int k = 0; k < aliado.inventory.Length; k++)
                        aliado.inventory[k] = new Item();
                    aliado.trashItem = new Item();
                }
                int buffPresencia = ModContent.BuffType<global::AethonMod.Content.Mounts.EstadoPresenciaEstelar>();
                // LA ENTREGA corre cada 30 ticks (JugadorAndarEstelar.PreUpdate):
                // se espera a que el bucle del arnés la reparta y se anota
                _presenciaBuff = buffPresencia;
                _presenciaJugador = 1;
                _sondaEstado.Add("  LA PRESENCIA ESTELAR: el aliado nace a 60 px del jinete (el buff llega en el bucle del arnés)");
            }
            catch (Exception ex)
            {
                FalloSonda(SONDA_MONTURA, "LA SONDA v6.216 (dash/presencia) LANZÓ " + ex.GetType().Name + ": " + ex.Message + Arriba(ex));
            }

            p.mount._frame = 0;
        }

        // ── LOS CHEQUEOS DIFERIDOS de la sonda v6.216: el arnés corre su
        //    bucle normal (Paso()) y ESTOS se miran en cada tick ──
        private static int _dashTickPago = -1;
        private static int _dashManaAlPagar = -1;
        private static int _vueloInfinitoTick = -1;
        private static bool _vueloInfinitoVisto;
        private static bool _chequeoPresencia;
        private static int _presenciaBuff = -1;
        private static int _presenciaJugador = -1;

        /// <summary>Los chequeos que esperan ticks del bucle real del arnés.</summary>
        private static void ChequeosPosterioresV6216(Player p)
        {
            if (_modo != "montura" || p == null || !p.mount.Active) return;
            try
            {
                // ── A LOS +120 TICKS DEL DASH: el maná NO bajó (pago único) ──
                if (_dashTickPago >= 0 && _tick - _dashTickPago >= 120)
                {
                    int manaAhora = p.statMana;
                    _sondaPruebas++;
                    _sondaEstado.Add("  EL PAGO ÚNICO DEL DASH (+120 ticks): maná=" + manaAhora
                        + " (pagó " + _dashManaAlPagar + ") · dash vivo=" + global::AethonMod.Content.Mounts.MonturaAndarEstelar.VueloDash);
                    if (manaAhora < _dashManaAlPagar)
                        FalloSonda(SONDA_MONTURA, "el vuelo de dash SIGUE GASTANDO maná (" + _dashManaAlPagar + " → " + manaAhora + "): la carta dice UN pago de 200 y luego nada");
                    _dashTickPago = -1;   // una sola vez
                }
                // ── A LOS +900 TICKS: la montura SIGUE viva (vuelo infinito) ──
                if (_vueloInfinitoTick >= 0 && _tick - _vueloInfinitoTick >= 900 && !_vueloInfinitoVisto)
                {
                    _vueloInfinitoVisto = true;
                    _sondaPruebas += 2;
                    _sondaEstado.Add("  EL VUELO INFINUTO (+900 ticks): montado=" + p.mount.Active
                        + " · _flyTime=" + p.mount._flyTime + " · _fatigue=" + p.mount._fatigue
                        + " (la queja era «tras un tiempo se desactiva»)");
                    if (!p.mount.Active)
                        FalloSonda(SONDA_MONTURA, "la montura SE DESACTIVÓ tras 900 ticks: la carta pide VUELO INFINITO");
                    if (p.mount._fatigue > 0)
                        FalloSonda(SONDA_MONTURA, "la fatiga de la montura subió a " + p.mount._fatigue + ": el vuelo se caería");
                    _vueloInfinitoTick = -1;
                }
                // ── LA PRESENCIA: el aliado cercano tiene el buff (una vez) ──
                if (!_chequeoPresencia && _presenciaJugador >= 0 && _tick % 60 == 0 && _tick > 60)
                {
                    Player aliado = Main.player[_presenciaJugador];
                    if (aliado.active)
                    {
                        // EL ALIADO SIGUE AL JINETE (a 60 px: el muñeco vuela
                        // en su óvalo y el aliado nació una sola vez)
                        aliado.dead = false;
                        aliado.Center = p.Center + new Vector2(60f, 0f);
                        aliado.velocity = Vector2.Zero;
                        // LA TRAZA DEL REPARTO (una vez por segundo): qué ve el
                        // PreUpdate del mod cuando va a repartir
                        if (_tick % 300 == 0)
                        {
                            var mpJinete = p.GetModPlayer<global::AethonMod.Content.Mounts.JugadorAndarEstelar>();
                            Registrar("PRESENCIA t=" + _tick + " · Andando=" + mpJinete.Andando
                                + " · GameUpdateCount=" + Main.GameUpdateCount
                                + " (%30=" + (Main.GameUpdateCount % 30) + ")"
                                + " · dist=" + (int)Vector2.Distance(aliado.Center, p.Center)
                                + " · buffsDelAliado=" + (aliado.buffType != null ? aliado.buffType.Length.ToString() : "null"));
                        }
                        // EL ESCANEO DIRECTO del arreglo (sin HasBuff: su
                        // FindBuffIndex toca buffImmune, que en el aliado
                        // del server puede venir corto — la lectura a mano
                        // es el camino del juego, sin sorpresas)
                        bool tiene = false;
                        if (aliado.buffType != null)
                            for (int b = 0; b < aliado.buffType.Length; b++)
                                if (aliado.buffType[b] == _presenciaBuff && aliado.buffTime[b] > 0) { tiene = true; break; }
                        if (tiene)
                        {
                            _chequeoPresencia = true;
                            _sondaPruebas++;
                            _sondaEstado.Add("  LA PRESENCIA ESTELAR: el aliado a 60 px RECIBIÓ el buff (tick " + _tick + ")");
                        }
                        else if (_tick > 900)
                        {
                            _chequeoPresencia = true;
                            FalloSonda(SONDA_MONTURA, "el aliado a 60 px del jinete NUNCA recibió la Presencia Estelar (15 s esperando)");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                FalloSonda(SONDA_MONTURA, "LOS CHEQUEOS DIFERIDOS v6.216 LANZARON " + ex.GetType().Name + ": " + ex.Message + Arriba(ex));
            }
        }

        /// <summary>La línea de PlayerDrawSet.cs donde iba BoringSetup_2 cuando saltó el error.
        /// 0 si BoringSetup_2 ya había terminado (el error nació después); −1 si la trama no lo dice.</summary>
        private static int LineaDelDibujo(Exception ex)
        {
            string trama = ex.StackTrace ?? "";
            int desde = trama.IndexOf("PlayerDrawSet.BoringSetup_2(", StringComparison.Ordinal);
            if (desde < 0) return 0;
            var m = System.Text.RegularExpressions.Regex.Match(trama.Substring(desde), @"PlayerDrawSet\.cs:line (\d+)");
            return m.Success ? int.Parse(m.Groups[1].Value) : -1;
        }

        /// <summary>«Método (archivo, línea N)» del primer tramo de una trama: dónde se detuvo.</summary>
        private static string SitioDelFallo(Exception ex)
        {
            string primera = (ex.StackTrace ?? "").Split('\n')[0].Trim();
            var metodo = System.Text.RegularExpressions.Regex.Match(primera, @"at ([^\s(]+)");
            var sitio = System.Text.RegularExpressions.Regex.Match(primera, @"in ([^:]+):line (\d+)");
            string quien = metodo.Success ? metodo.Groups[1].Value : "un método del juego";
            string donde = sitio.Success ? " (" + sitio.Groups[1].Value.Replace("tModLoader\\", "").Replace("Terraria\\", "").Replace('\\', '/') + ", línea " + sitio.Groups[2].Value + ")" : "";
            return quien + donde;
        }

        private static int ContarEnInventario(Player p, int tipo)
        {
            int n = 0;
            for (int k = 0; k < 58; k++)
                if (p.inventory[k] != null && !p.inventory[k].IsAir && p.inventory[k].type == tipo) n++;
            return n;
        }

        private static int ContarEnElSuelo(int tipo)
        {
            int n = 0;
            for (int i = 0; i < Main.maxItems; i++)
                if (Main.item[i] != null && Main.item[i].active && Main.item[i].type == tipo) n++;
            return n;
        }

        private static MethodInfo _metodoRecoger;

        /// <summary>La rutina de recogida DEL JUEGO (Player.GrabItems): en el servidor
        /// ningún jugador la invoca, y sin ella la Flor nacida a los pies del muñeco
        /// se quedaría en el suelo. Al recoger, el juego anuncia lo cogido con un texto
        /// flotante que mide con la tipografía de vanilla (PopupText.NewText); el servidor
        /// no la tiene, así que la sonda le presta la opción del propio juego de no mostrar
        /// esos textos (Main.showItemText = false) y la devuelve como estaba.</summary>
        private static void RecogerDelSuelo(Player p)
        {
            _metodoRecoger ??= typeof(Player).GetMethod("GrabItems", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { typeof(int) }, null);
            if (_metodoRecoger == null) throw new MissingMethodException("Player.GrabItems");
            // el envoltorio de la reflexión se conserva (la trama de dentro es la que vale)
            bool textosViejos = Main.showItemText;
            Main.showItemText = false;
            try { _metodoRecoger.Invoke(p, new object[] { 0 }); }
            finally { Main.showItemText = textosViejos; }
        }

        /// <summary>Las entregas al entrar al mundo, con el gancho REAL de la casa (JugadorDePruebas.OnEnterWorld).</summary>
        private static void SondaEntregas()
        {
            _entregasProbadas = true;
            _entregasEstado.Clear();
            try
            {
                Player p = Main.player[0];
                // (a) LA SENTENCIA DEL AMANECER YA NO EXISTE en el mod (por nombre:
                //     el arnés tiene que compilar también contra la v6.213, donde vive)
                bool sentencia = ModContent.TryFind<ModItem>("AethonMod/SentenciaDelAmanecer", out ModItem _);
                foreach (ModItem it in ModContent.GetContent<ModItem>())
                    if (it.GetType().Name.Contains("SentenciaDelAmanecer")) sentencia = true;
                _entregasEstado.Add("  La Sentencia del Amanecer en el mod: " + (sentencia ? "SIGUE EXISTIENDO" : "ya no existe (ni el ítem ni su clase)"));
                if (sentencia) FalloSonda(SONDA_ENTREGAS, "La Sentencia del Amanecer sigue existiendo en el mod");

                // (b) LA FLOR DEL RECUERDO LLEGA al entrar al mundo
                int tipoFlor = -1;   // v6.232: la Flor del Recuerdo ya no existe — el contador debe quedar en 0
                int antes = ContarEnInventario(p, tipoFlor) + ContarEnElSuelo(tipoFlor);
                var deLaCasa = p.GetModPlayer<global::AethonMod.Content.Players.JugadorDePruebas>();
                // El jugador de verdad juega en partida INDIVIDUAL: allí el juego reserva para
                // «mi jugador» todo lo que nace (Item.NewItem_Inner solo lo hace con netMode 0) y su
                // propia rutina de recogida (Player.GrabItems) lo mete en el inventario. El servidor
                // no reserva nada para nadie (netMode 2), así que la sonda le presta el modo de
                // partida individual durante el gancho y hace de «mi jugador» con el muñeco.
                int enInventario, enElSuelo, trasEntrar, trasSegunda;
                int myViejo = Main.myPlayer, redVieja = Main.netMode;
                try
                {
                    Main.myPlayer = 0;
                    Main.netMode = 0;
                    deLaCasa.OnEnterWorld();                   // el mismo gancho que el juego llama al entrar
                    trasEntrar = ContarEnInventario(p, tipoFlor) + ContarEnElSuelo(tipoFlor);
                    RecogerDelSuelo(p);                        // Player.GrabItems: la recogida DEL JUEGO
                    enInventario = ContarEnInventario(p, tipoFlor);
                    enElSuelo = ContarEnElSuelo(tipoFlor);
                    deLaCasa.OnEnterWorld();                   // entrar otra vez no debe duplicarla
                    trasSegunda = ContarEnInventario(p, tipoFlor) + ContarEnElSuelo(tipoFlor);
                }
                finally { Main.myPlayer = myViejo; Main.netMode = redVieja; }
                _entregasEnInventario = enInventario;
                _entregasEnElSuelo = enElSuelo;
                _entregasEstado.Add("  La Flor del Recuerdo ya no existe (v6.232) · nacerían " + (trasEntrar - antes) + " (deben ser 1) · tras la recogida del juego: "
                    + enInventario + " en el inventario y " + enElSuelo + " en el suelo · al entrar una segunda vez: " + (trasSegunda - trasEntrar) + " de más");
                if (tipoFlor >= 0 && trasEntrar - antes != 1) FalloSonda(SONDA_ENTREGAS, "al entrar al mundo nacen " + (trasEntrar - antes) + " Flores del Recuerdo y deben ser 1");
                if (tipoFlor >= 0 && enInventario != 1) FalloSonda(SONDA_ENTREGAS, "tras la recogida del juego el jugador lleva " + enInventario + " Flores del Recuerdo en el inventario y deben ser 1");
                if (enInventario >= 1 && trasSegunda != trasEntrar) FalloSonda(SONDA_ENTREGAS, "entrar al mundo otra vez entrega " + (trasSegunda - trasEntrar) + " Flores del Recuerdo de más");
            }
            catch (Exception ex)
            {
                Exception causa = ex;                              // lo que lanzó DE VERDAD (sin el envoltorio de la reflexión)
                while (causa is System.Reflection.TargetInvocationException && causa.InnerException != null) causa = causa.InnerException;
                FalloSonda(SONDA_ENTREGAS, "LA SONDA DE LAS ENTREGAS SE DETUVO CON " + causa.GetType().Name + ": " + causa.Message + Arriba(causa));
            }
        }

        /// <summary>El error de verdad, sin el envoltorio con que la reflexión (Invoke) entrega el de dentro.</summary>
        private static Exception SinEnvoltorio(Exception ex)
        {
            Exception causa = ex;
            while (causa is System.Reflection.TargetInvocationException && causa.InnerException != null) causa = causa.InnerException;
            return causa;
        }

        private static ChatMudo _chatMudo;

        /// <summary>El chat mudo del arnés (el del servidor no tiene tipografías).</summary>
        private sealed class ChatMudo : Terraria.GameContent.UI.Chat.IChatMonitor
        {
            public void NewText(string newText, byte R = byte.MaxValue, byte G = byte.MaxValue, byte B = byte.MaxValue) { }
            public void NewTextMultiline(string text, bool force = false, Color c = default, int WidthLimit = -1) { }
            public void DrawChat(bool drawingPlayerChat) { }
            public void Clear() { }
            public void Update() { }
            public void Offset(int linesOffset) { }
            public void ResetOffset() { }
            public void OnResolutionChange() { }
        }

        /// <summary>El conector falso del hueco 0: acepta todo lo que el mod
        /// quiera mandar (no hay nadie al otro lado) y nunca entrega datos.</summary>
        private sealed class EnchufeFalso : Terraria.Net.Sockets.ISocket
        {
            public void Close() { }
            public bool IsConnected() => true;
            public void Connect(Terraria.Net.RemoteAddress address) { }
            public void AsyncSend(byte[] data, int offset, int size, Terraria.Net.Sockets.SocketSendCallback callback, object state = null)
                => callback?.Invoke(state);
            public void AsyncReceive(byte[] data, int offset, int size, Terraria.Net.Sockets.SocketReceiveCallback callback, object state = null) { }
            public bool IsDataAvailable() => false;
            public void SendQueuedPackets() { }
            public bool StartListening(Terraria.Net.Sockets.SocketConnectionAccepted callback) => true;
            public void StopListening() { }
            public Terraria.Net.RemoteAddress GetRemoteAddress()
                => _direccion ?? (_direccion = new Terraria.Net.TcpAddress(System.Net.IPAddress.Loopback, 7777));
            private Terraria.Net.RemoteAddress _direccion;
        }

        private static void Informe(NPC jefe)
        {
            if (_ultimoAtaque >= 0 && _ultimoEstado == 1) De(_ultimoAtaque).Duraciones.Add(_tick - _ataqueDesde);
            var sb = new StringBuilder();
            sb.AppendLine("ARNÉS DE AETHON SELLADO — modo " + _modo + " · " + _lineas.Count + " líneas");
            sb.AppendLine("ticks=" + _tick + " · fase final=" + _fase + " · fotos=" + _fotos);
            sb.AppendLine("NaN=" + _nan + " · auto-daño al jefe: " + _autoVeces + " veces / " + _autoTotal + " de vida · esbirros que pierden vida solos: " + _autoEsbirro);
            sb.AppendLine("PRESENTACIÓN: NACER duró " + (_tickPeleo > 0 ? (_tickPeleo - _tickNacio) : -1) + " t · la pelea empezó en el tick " + _tickPeleo);
            sb.AppendLine("daño potencial al muñeco (contacto geométrico Σ daño): proyectiles=" + _potencialTotal + " · tentáculos=" + _potencialTentaculos);
            sb.AppendLine("máximo de proyectiles hostiles a la vez=" + _maxProys + " · máximo de tentáculos vivos=" + _maxTentaculos
                + " · nacimientos de tentáculo=" + _nacimientosTentaculo);
            // v6.205 — LA LEY DE LA DISTANCIA y EL JUICIO SOLAR en el informe
            sb.AppendLine("LEY DE DISTANCIA: velocidad de crucero máx del dios=" + _velJefeMax.ToString("0.0")
                + " px/t (tope 17,5 · fallos=" + _velFallos + ") · JUICIO SOLAR: soles nacidos=" + _solesNacidos
                + " · estrellados=" + _solesEstrellados);
            sb.AppendLine("  el tope de tentáculos de la v6.205 es 10 (máximo vivo arriba)"
                + (_maxTentaculos > 10 ? "  *** PASADO DEL TOPE ***" : "  — dentro del tope"));
            sb.AppendLine("  los tentáculos nacen a " + (_nacimientosTentaculo > 0 ? _distJefeAlNacerMin.ToString("0") + ".." + _distJefeAlNacerMax.ToString("0") : "—")
                + " px del jefe y como mínimo a " + (_nacimientosTentaculo > 0 ? _distMuñecoAlNacerMin.ToString("0") : "—")
                + " px del jugador · nacidos pegados al jugador: " + _nacenDelJugador);
            sb.AppendLine("proyectiles AMISTOSOS vistos: " + _amistosos + " ticks · " + string.Join(",", new SortedSet<string>(_tiposAmistosos)));
            sb.AppendLine("esbirros: nacidos " + _esbirrosNacidos + " · máximo a la vez " + _esbirrosMax + " · tipos: " + string.Join(",", new SortedSet<string>(_esbirrosVistos)));
            sb.AppendLine("── v6.203/v6.210 — LAS SOMBRAS DE LA PÁGINA (distancia PUNTA–DIOS en px; solo sombras con ≥ 30 t en su modo: p5 · mediana · p95) ──");
            float coronaP5 = -1f, paginaP5 = -1f;
            for (int m = 0; m < 4; m++)
            {
                List<float> medidas = _sombraDist[m];
                if (medidas.Count == 0) { sb.AppendLine("  " + NombreModoSombra(m) + ": — (no vista)"); continue; }
                medidas.Sort();
                float p5 = medidas[medidas.Count / 20], p50 = medidas[medidas.Count / 2], p95 = medidas[medidas.Count - 1 - medidas.Count / 20];
                if (m == 0) coronaP5 = p5;
                if (m == 2) paginaP5 = p5;
                sb.AppendLine("  " + NombreModoSombra(m) + ": p5 " + p5.ToString("0") + " · mediana " + p50.ToString("0") + " · p95 " + p95.ToString("0")
                    + " (" + medidas.Count + " lecturas)");
            }
            // v6.210 — LA CORONA YA NO SE MUESTRA (la carta: «quitalas no
            // necesitan mostrarse»): vive PLEGADA e invisible fuera del
            // ataque de LA TRAMPA ESPIRAL — que NO SE VEA es la ley nueva
            // (la vieja, la órbita ≥ 180 px, murió con la corona visible).
            bool coronaPlegada = coronaP5 < 0f;
            sb.AppendLine("    " + (coronaPlegada ? "✔ " : "✘ FALLO — ") + "v6.210 LA CORONA YA NO SE MUESTRA (plegada fuera de la trampa; la órbita visible murió con la carta): "
                + (coronaPlegada ? "no vista fuera de la trampa" : "p5 = " + coronaP5.ToString("0") + " px"));
            sb.AppendLine("    " + (paginaP5 < 0f ? "— " : paginaP5 >= 420f ? "✔ " : "✘ FALLO — ") + "LA PÁGINA GIGANTE CUBRE LA PANTALLA (p5 ≥ 420 px): p5 = " + paginaP5.ToString("0") + " px");
            sb.AppendLine("── v6.203 — LAS FIGURAS DE RUNAS (nacen en las puntas, vuelan sin morder y muerden en su sitio) ──");
            sb.AppendLine("  runas nacidas " + _figurasNacidas + " · máximo a la vez " + _figurasMax + " · lecturas de runas volando " + _figurasVolando
                + " · runas volando CON daño (debe ser 0): " + _figurasVolandoHostil + (_figurasVolandoHostil == 0 ? " ✔" : " ✘ FALLO"));
            if (_ataqueLista.Length > 0)
                sb.AppendLine("ataque forzado: " + string.Join(" → ", _ataqueLista) + " · veces impuesto: " + _ataqueForzadoVeces);
            if (_muerteDisparada)
            {
                _muerteVivasAlCerrar = ContarBrumas();
                int nacidas = BrumaDeLaMuerteProyectil.Nacidas, llegadas = BrumaDeLaMuerteProyectil.Llegadas, disueltas = BrumaDeLaMuerteProyectil.Disueltas;
                sb.AppendLine("── v6.203 — LA CINEMÁTICA DE MUERTE (golpe letal en el tick " + _muerteTickDisparo + " · modo "
                    + (_muerteDirecta ? "B: life = 0 + checkDead, el golpe real" : "A: la vida queda en 1") + ") ──");
                sb.AppendLine("  entró en EST_MUERTE: " + (_muerteSinEstado == 0 ? "SÍ, desde el tick siguiente" : "NO — " + _muerteSinEstado + " ticks con vida ≤ 1 sin el estado 2 (EL BUG DE LA CARTA)"));
                sb.AppendLine("  el dios murió de verdad: " + (_muerteJefeCaido ? "SÍ — cayó en el tick " + _muerteTickCaida + " (" + (_muerteTickCaida - _muerteTickDisparo) + " t tras el golpe)" : "NO"));
                sb.AppendLine("  brumas: nacidas " + nacidas + " (esperadas " + BRUMAS_ESPERADAS + ") · máximo a la vez " + _muerteBrumasMax
                    + " · llegaron al jugador " + llegadas + " · disueltas " + disueltas + " · vivas al cerrar " + _muerteVivasAlCerrar);
                sb.AppendLine("  lecturas por fase (llenando/estallando/viajando/tragada/disolviendo): " + string.Join("/", _muertePorFase)
                    + " · la primera bruma de cada fase (t tras el golpe): "
                    + string.Join("/", Array.ConvertAll(_muertePrimeraEnFase, t => t < 0 ? "—" : (t - _muerteTickDisparo).ToString())));
                sb.AppendLine("  EL CENTRO EXACTO: brumas vistas en el trago " + _muerteTragoVistas + " · su distancia al centro del muñeco: máximo "
                    + _muerteDistTragoMax.ToString("0.00") + " px · media " + (_muerteDistTragoN > 0 ? (_muerteDistTragoSum / _muerteDistTragoN).ToString("0.00") : "—") + " px");
                sb.AppendLine("  primera bruma en el tick " + _muerteTickPrimeraBruma + " (" + (_muerteTickPrimeraBruma - _muerteTickDisparo) + " t tras el golpe)"
                    + " · sin ninguna bruma desde el tick " + _muerteTickFinBrumas + " (" + (_muerteTickFinBrumas > 0 ? (_muerteTickFinBrumas - _muerteTickDisparo) : -1) + " t tras el golpe)");
                _muerteFallo = 0;
                VerMuerte(ref _muerteFallo, sb, "el dios entra en EST_MUERTE", _muerteSinEstado == 0);
                VerMuerte(ref _muerteFallo, sb, "el dios muere de verdad", _muerteJefeCaido);
                VerMuerte(ref _muerteFallo, sb, "nacen las " + BRUMAS_ESPERADAS + " brumas", nacidas == BRUMAS_ESPERADAS);
                VerMuerte(ref _muerteFallo, sb, "las " + BRUMAS_ESPERADAS + " están vivas a la vez (el llenado)", _muerteBrumasMax == BRUMAS_ESPERADAS);
                VerMuerte(ref _muerteFallo, sb, "todas llegan al jugador (ninguna se disuelve)", llegadas == nacidas && disueltas == 0);
                VerMuerte(ref _muerteFallo, sb, "desaparecen EN el centro del jugador (≤ 0,5 px)", _muerteTragoVistas > 0 && _muerteDistTragoMax <= 0.5f);
                VerMuerte(ref _muerteFallo, sb, "no queda ninguna bruma", _muerteVivasAlCerrar == 0);
                VerMuerte(ref _muerteFallo, sb, "la primera bruma nace en ≤ 3 t tras el golpe", _muerteTickPrimeraBruma >= 0 && _muerteTickPrimeraBruma - _muerteTickDisparo <= 3);
                sb.AppendLine("  RESULTADO DEL CINE DE MUERTE: " + (_muerteFallo == 0 ? "VERDE" : "ROJO") + " — " + _muerteFallo + " fallos");
            }
            sb.AppendLine("rugidos: " + _rugidos);
            sb.AppendLine("ataques vistos: " + string.Join(",", new SortedSet<int>(_ataquesVistos)));
            sb.AppendLine("tipos de proyectil hostiles vistos: " + string.Join(",", new SortedSet<string>(_tiposVistos)));
            sb.AppendLine("nacimientos por tipo: " + string.Join(", ", _nacimientosPorTipo));
            sb.AppendLine("── LA TABLA POR ATAQUE (t = ticks; el contacto es geométrico, el servidor no aplica daño) ──");
            foreach (var kv in new SortedDictionary<int, Estadistica>(_porAtaque))
                sb.AppendLine("  ATAQUE " + kv.Key + ": " + kv.Value);
            // v6.214 — LA SONDA DE LA MONTURA Y DE LAS ENTREGAS
            if (_sondaVeces > 0)
            {
                sb.AppendLine("── v6.214 — LA SONDA DE LA MONTURA (el camino del dibujo del jugador montado, con las funciones del juego) ──");
                sb.AppendLine("  corrió " + _sondaVeces + " veces · comprobaciones " + _sondaPruebas + " · fallos distintos " + _sondaFallos
                    + " · píxeles con alfa del mejor frame=" + _sondaPintados
                    + " · resultado: " + (_sondaFallos == 0 ? "VERDE" : "ROJO"));
                foreach (string l in _sondaEstado) sb.AppendLine(l);
                foreach (string l in _sondaFallosTexto) sb.AppendLine(l);
            }
            else sb.AppendLine("── v6.214 — LA SONDA DE LA MONTURA: no corrió (modo " + _modo + "; solo corre en el modo «montura») ──");
            if (_entregasProbadas)
            {
                sb.AppendLine("── v6.214 — LAS ENTREGAS AL ENTRAR AL MUNDO (el gancho real JugadorDePruebas.OnEnterWorld) ──");
                sb.AppendLine("  fallos distintos " + _entregasFallos + " · resultado: " + (_entregasFallos == 0 ? "VERDE" : "ROJO"));
                foreach (string l in _entregasEstado) sb.AppendLine(l);
                foreach (string l in _entregasFallosTexto) sb.AppendLine(l);
            }
            sb.AppendLine("VIOLACIONES DEL LOTE: " + _firmasViolacion.Count);
            foreach (string v in _firmasViolacion) sb.AppendLine("  " + v);
            sb.AppendLine("registro de la casa: FALLOS=" + AethonMod.Content.Systems.RegistroSistema.TotalFallos
                + " · AVISOS=" + AethonMod.Content.Systems.RegistroSistema.TotalAvisos);
            foreach (string p in AethonMod.Content.Systems.RegistroSistema.Peores(12)) sb.AppendLine("  " + p);
            if (_fotos > 0)
                sb.AppendLine("fotos=" + _fotos + " · entidades dibujadas en total=" + _dibujadosTotal
                    + " · píxeles pintados: mínimo " + _pintadosMin + " · media " + (_pintadosSum / _fotos));
            sb.AppendLine("── las líneas ──");
            foreach (string l in _lineas) sb.AppendLine(l);
            File.WriteAllText(Path.Combine(Salida, _nombre + "_informe.txt"), sb.ToString());
            Console.WriteLine(sb.ToString());
        }

        private static void Terminar(int codigo)
        {
            _terminado = true;
            Console.WriteLine("ARNES_FIN " + codigo);
            Console.Out.Flush();
            Environment.Exit(codigo);
        }
    }
}
