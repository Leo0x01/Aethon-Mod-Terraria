// ============================================================================
//  ProyectilesDelSello — v6.203 — LA FAMILIA DE RUNAS DEL DIOS SELLADO.
//
//  LA CARTA (textual): «los proyectiles que usa Aethon sellado debes
//  cambiarlos, todos sus proyectiles deben ser las runas que usa para los
//  circulos y anillos runicos, que solo lance runas brillantes, diferentes
//  runas, seran como letras del grimorio del eterno ya que es un libro, asi
//  que los proyectiles actuales los puedes borrar, todos los proyectiles del
//  Aethon sellado seran runas de diferente color o tamaño dependiendo del
//  proyectil, ademas tambien debes usar el propio arsenal de proyectiles que
//  tiene el grimorio del eterno y proyectiles de las armas de la casa para
//  complementar a Aethon sellado».
//
//  LA LETRA ES EL PROYECTIL: los MISMOS alfabetos con los que el dios traza
//  sus círculos y anillos rúnicos (LibreriaDeOrbitas.RunasVacio · RunasAbismo ·
//  LibreriaDeSigilos.RunasSolares · RunasCorona) viajan ahora sueltos por la arena.
//  El COLOR y el TAMAÑO dicen quién es cada una (EL RUNARIO, abajo):
//  dorada la letra común · violeta la que curva o caza · azul la lanza
//  estelar · carmín la letal · LILA PÁLIDO el corazón de las estrellas (la
//  casa no usa el blanco). Los antiguos proyectiles de tinta (coágulo, lanza de bruma,
//  colmillo, zarpazo) quedan BORRADOS.
//
//  LA FAMILIA:
//   · RunaDelSelloProyectil — LA LETRA: la bala (recta, curva o cazadora).
//   · LanzaRunicaProyectil — LA LANZA DE RUNAS: la línea de runas que se
//     escribe hasta el FUTURO de la presa y el asta (la runa doble S3) con
//     la cinta de cometa del Grimorio (Efectos.Estelas).
//   · RunaPesadaProyectil — LA RUNA PESADA: el arco parabólico carmín que
//     estalla en letras doradas.
//   · PalabraCortadaDelSelloProyectil — LA PALABRA CORTADA: la palabra se
//     escribe en el aire y un tajo la recorre (el arsenal del Grimorio:
//     PalabraCortada — cinta de tinta con filo de oro).
//   · RunaFiguradaProyectil — LA RUNA DE LA FIGURA: la letra que ocupa su
//     sitio en una GEOMETRÍA analítica — el círculo que se expande girando,
//     la espiral, la ESPIRAL INVERTIDA que converge y la rosa.
//   · EstrellaDeRunasProyectil — LA ESTRELLA DEL GRIMORIO: la estrella del
//     arsenal hecha runa, que estalla en una corona de letras.
//   · PortalRunicoProyectil — EL PORTAL DE RUNAS: el aro que escupe tres
//     tríos de letras cazadoras (el Portal Trío del Grimorio).
//   · SelloDeRunasProyectil — EL SELLO QUE ESTALLA: el círculo carmín que
//     se cierra y revienta en letras radiales.
//   · HazDelSelloProyectil — EL HAZ CONCENTRADO: el filamento de vértices
//     de la casa (nunca una línea) con runas de oro recorriéndolo.
//
//  LAS REGLAS DE LA CASA QUE CUMPLE:
//   · NADA de círculos planos: la runa es TRAZO — una LETRA del abecedario
//     horneado (trazo continuo, cuerpo + filo teñidos), sin disco radial ni
//     perla central.
//   · SIN colmillos, SIN marfil: el tono más claro es el FILO de la runa
//     (dorado pálido · violeta · azul cielo · lila — jamás blanco).
//   · «si ataca con un rayo siempre debe ser un rayo concentrado»: el haz
//     conserva sus tres fundas + el filamento de vértices.
//   · EL CONTRATO DEL LOTE: todo PreDraw sale con el lote de vanilla ABIERTO.
//   · Determinista en el dibujo (Hash01 — cero dados) y el reloj en ai[0].
// ============================================================================

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Effects.Bruma;
using AethonMod.Content.VFX;
using Registro = AethonMod.Content.Systems.RegistroSistema;

namespace AethonMod.Content.Projectiles.Jefes
{
    // ══════════════════════════════════════════════════════════════════════
    //  EL RUNARIO — los alfabetos, los tintes y LA RUNA BRILLANTE
    // ══════════════════════════════════════════════════════════════════════
    /// <summary>
    /// v6.203 — EL RUNARIO DEL DIOS: los mismos glifos de sus círculos y
    /// anillos rúnicos, hechos proyectil. LA RUNA BRILLANTE es una LETRA:
    /// el glifo sale del ABECEDARIO horneado (dos máscaras teñidas, cuerpo y
    /// filo) — jamás un disco radial, jamás una perla central (la lección de
    /// la v6.164: los discos se leen como «círculos planos y feos»).
    /// </summary>
    internal static class RunarioDelSello
    {
        // ── LOS ALFABETOS: los MISMOS glifos de los círculos del dios ──
        public const byte ALF_VACIO = 0;    // las 8 del vacío (los círculos rúnicos de la corona)
        public const byte ALF_ABISMO = 1;   // las 12 del abismo
        public const byte ALF_SOLAR = 2;    // las 8 de los anillos solares
        public const byte ALF_CORONA = 3;   // las 8 de la corona del portador

        // ── LOS TINTES: el color dice QUIÉN es la runa ──
        public const byte TINTE_ORO = 0;      // la letra común
        public const byte TINTE_VIOLETA = 1;  // la letra que curva o caza
        public const byte TINTE_AZUL = 2;     // la lanza estelar
        public const byte TINTE_CARMIN = 3;   // la letra letal
        public const byte TINTE_BLANCA = 4;   // el corazón de las estrellas — LILA PÁLIDO (el nombre queda; el blanco NO es de la casa)

        public static Vector2[][] Alfabeto(byte alfabeto) => alfabeto switch
        {
            ALF_ABISMO => LibreriaDeOrbitas.RunasAbismo,
            ALF_SOLAR => LibreriaDeSigilos.RunasSolares,
            ALF_CORONA => LibreriaDeSigilos.RunasCorona,
            _ => LibreriaDeOrbitas.RunasVacio,
        };

        /// <summary>El glifo `indice` del alfabeto (−1: el que diga la semilla — determinista).</summary>
        public static Vector2[] Glifo(int semilla, int indice, byte alfabeto)
        {
            Vector2[][] abc = Alfabeto(alfabeto);
            if (abc == null || abc.Length == 0) return LibreriaDeOrbitas.RunasVacio[0];
            int g = indice >= 0 ? indice : (int)(VFXCore.Hash01(semilla, 3, 7) * 4096f);
            return abc[((g % abc.Length) + abc.Length) % abc.Length];
        }

        /// <summary>
        /// LA PALETA DE LOS TINTES (v6.203 — TERCERA PASADA): en pantalla una
        /// runa es 0,45 · cuerpo + 0,55 · punta (las dos máscaras del abecedario,
        /// en el lote aditivo), así que los tonos fríos llevan el canal contrario
        /// BAJO a propósito: ni el filo ni el cuerpo pasan de 165 en ese canal y
        /// la suma queda violeta / azul cielo / lila — JAMÁS blanco (con los
        /// tonos pálidos de antes — punta violeta (234,204,255) — la letra
        /// fundía sus trazos en una mancha blanca). El carmesí y el oro son los
        /// de la casa (CarminGigante + PuntaOro, RunaDorada + RunaDoradaTip).
        /// </summary>
        public static void Colores(byte tinte, out Color cuerpo, out Color punta)
        {
            switch (tinte)
            {
                case TINTE_VIOLETA: cuerpo = new Color(160, 90, 225); punta = new Color(225, 165, 255); break;
                case TINTE_AZUL: cuerpo = new Color(90, 150, 240); punta = new Color(150, 210, 255); break;
                case TINTE_CARMIN: cuerpo = LibreriaDeSigilos.CarminGigante; punta = LibreriaDeSigilos.PuntaOro; break;
                case TINTE_BLANCA: cuerpo = new Color(170, 110, 230); punta = new Color(235, 190, 255); break;
                default: cuerpo = LibreriaDeOrbitas.RunaDorada; punta = LibreriaDeOrbitas.RunaDoradaTip; break;
            }
        }

        public static float Suave01(float x)
        {
            x = MathHelper.Clamp(x, 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        /// <summary>v6.203 — LA ESCALA DE LA LETRA: el glifo de la librería (14 px de
        /// alto) queda en 27 px — el tamaño de una letra que SE LEE en la arena.</summary>
        public const float ESCALA_LETRA = 1.9f;

        // ── EL ABECEDARIO HORNEADO (v6.203 — tercera pasada) ──
        // Las 36 runas de la casa (RunasVacio · RunasAbismo · RunasSolares ·
        // RunasCorona, en ese orden) en UNA lámina blanca con dos máscaras por
        // glifo: el CUERPO (trazo grueso + halo tenue) y el FILO (trazo fino,
        // más vivo arriba). La hornea scripts/hornea_abecedario.py con las
        // MISMAS coordenadas de LibreriaDeOrbitas/LibreriaDeSigilos.
        private const int CELDA_ANCHO = 40, CELDA_ALTO = 48, COLUMNAS_ABECEDARIO = 6;
        private const float ALTO_GLIFO_TEXELS = 32f;      // el glifo (y de −7 a 7) dentro de la celda
        private static ReLogic.Content.Asset<Texture2D> _abecedario;
        private static Dictionary<Vector2[], int> _enElAbecedario;

        private static Texture2D Abecedario =>
            (_abecedario ??= ModContent.Request<Texture2D>("AethonMod/Content/Effects/Procedural/AbecedarioRunas")).Value;

        /// <summary>El asiento del glifo en la lámina (−1: un trazo suelto que no es de la casa).</summary>
        private static int AsientoDel(Vector2[] strokes)
        {
            if (_enElAbecedario == null)
            {
                var tabla = new Dictionary<Vector2[], int>(36);
                int n = 0;
                foreach (Vector2[] g in LibreriaDeOrbitas.RunasVacio) tabla[g] = n++;
                foreach (Vector2[] g in LibreriaDeOrbitas.RunasAbismo) tabla[g] = n++;
                foreach (Vector2[] g in LibreriaDeSigilos.RunasSolares) tabla[g] = n++;
                foreach (Vector2[] g in LibreriaDeSigilos.RunasCorona) tabla[g] = n++;
                _enElAbecedario = tabla;
            }
            return strokes != null && _enElAbecedario.TryGetValue(strokes, out int asiento) ? asiento : -1;
        }

        /// <summary>Dos quads teñidos (cuerpo + filo). False si la lámina no llegó a este lado.</summary>
        private static bool PintarDelAbecedario(int asiento, Vector2 pos, float escala,
            Color cuerpo, Color punta, float alfa, float giro)
        {
            Texture2D lamina;
            try { lamina = Abecedario; }
            catch (Exception) { return false; }
            if (lamina == null || lamina.Width < 2) return false;
            float e = escala * ESCALA_LETRA;                      // px por unidad local
            float alOrden = e * 14f / ALTO_GLIFO_TEXELS;          // texels de la lámina → px de pantalla
            int columna = asiento % COLUMNAS_ABECEDARIO, fila = asiento / COLUMNAS_ABECEDARIO;
            int x = columna * CELDA_ANCHO, y = fila * CELDA_ALTO;
            int bloqueFilo = COLUMNAS_ABECEDARIO * CELDA_ANCHO;
            Vector2 origen = new Vector2(CELDA_ANCHO * 0.5f, CELDA_ALTO * 0.5f);
            Vector2 tamano = new Vector2(alOrden, alOrden);
            // v6.232 — LAS RUNAS NÍTIDAS Y FINAS DE LA PRIMERA VERSIÓN (la
            // carta: «parece que la textura AbecedarioRunas.png está dañada ya
            // que las runas se ven muy gordas y algunas no se ven, solo son
            // una mancha, copia la primera versión que se hizo en commits
            // pasados donde estaban runas nítidas y finas»). La lámina NUNCA
            // cambió (una sola versión desde la v6.203, md5 ea18a262759d): lo
            // que las engordó fue el pintado de la v6.210 — el CUERPO
            // FANTASMA (la misma celda repintada un 55 % más grande) y los
            // alfas subidos al 60 % y al 72 %, que fundían los trazos
            // vecinos en una mancha. Vuelven los DOS quads de la v6.203:
            // cuerpo al 45 % y filo al 55 %, al tamaño justo del glifo.
            Main.spriteBatch.Draw(lamina, pos, new Rectangle(x, y, CELDA_ANCHO, CELDA_ALTO),
                LibreriaDeOrbitas.Tint(cuerpo, 0.45f * alfa), giro, origen, tamano, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(lamina, pos, new Rectangle(x + bloqueFilo, y, CELDA_ANCHO, CELDA_ALTO),
                LibreriaDeOrbitas.Tint(punta, 0.55f * alfa), giro, origen, tamano, SpriteEffects.None, 0f);
            return true;
        }

        /// <summary>
        /// LA RUNA BRILLANTE (coords de PANTALLA, sobre un lote ADITIVO abierto).
        /// v6.203 — tercera pasada: ES UNA LETRA. El glifo sale del ABECEDARIO
        /// horneado, en dos quads teñidos (0,45 · cuerpo + 0,55 · filo): el
        /// trazo es continuo y del mismo grosor, las líneas paralelas de la
        /// runa NUNCA se funden y ningún tinte da blanco. Antes cada trazo era
        /// un SoftGlow estirado (un rombo con el centro caliente): a 27 px la
        /// runa quedaba en puntos desvanecidos y los tintes pálidos SUMABAN
        /// una mancha blanca. Los glifos van DE PIE, con un guiño de giro
        /// `giro`. Si el trazo no es de la casa (o la lámina no llegó a este
        /// lado), el camino de las cápsulas lo sigue pintando.
        /// </summary>
        public static void RunaBrillante(Vector2 pos, Vector2[] strokes, float escala,
            Color cuerpo, Color punta, float alfa, float giro, float latido)
        {
            if (strokes == null || strokes.Length < 2 || escala <= 0.02f || alfa <= 0.01f) return;
            float lat = latido <= 0f ? 1f : latido;
            int asiento = AsientoDel(strokes);
            if (asiento >= 0 && PintarDelAbecedario(asiento, pos, escala, cuerpo, punta, alfa * lat, giro)) return;

            // EL CAMINO VIEJO (solo para trazos que no están en la lámina)
            float cos = MathF.Cos(giro), sin = MathF.Sin(giro);
            float e = escala * ESCALA_LETRA;
            float grosor = 3.4f * e;             // el trazo crece CON el glifo (≈ el 9 % de su alto)
            for (int s = 0; s + 1 < strokes.Length; s += 2)
            {
                Vector2 a = strokes[s], b = strokes[s + 1];
                Vector2 pa = pos + new Vector2(a.X * cos - a.Y * sin, a.X * sin + a.Y * cos) * e;
                Vector2 pb = pos + new Vector2(b.X * cos - b.Y * sin, b.X * sin + b.Y * cos) * e;
                Vector2 delta = pb - pa;
                float len = delta.Length();
                if (len < 0.3f) continue;
                Vector2 mid = (pa + pb) * 0.5f;
                float rot = MathF.Atan2(delta.Y, delta.X);
                float localY = ((a.Y + b.Y) * 0.5f + 7f) / 14f;          // 0 arriba · 1 abajo
                Color col = Color.Lerp(cuerpo, punta, (1f - localY) * 0.45f);
                // 1) EL HALO AJUSTADO AL TRAZO (v6.210: 0,10 → 0,16: brilla más
                //    que el entorno sin comerse el filo)
                LibreriaDeOrbitas.Capsule(mid, len, grosor * 2.8f, rot, LibreriaDeOrbitas.Tint(col, 0.16f * alfa * lat));
                // 2) EL CUERPO (v6.210: 0,30 → 0,38)
                LibreriaDeOrbitas.Capsule(mid, len, grosor, rot, LibreriaDeOrbitas.Tint(col, 0.38f * alfa * lat));
                // 3) EL FILO (v6.210: 0,62 → 0,74)
                LibreriaDeOrbitas.Capsule(mid, len, grosor * 0.62f, rot, LibreriaDeOrbitas.Tint(punta, 0.74f * alfa * lat));
            }
        }

        /// <summary>
        /// UN CÍRCULO DE RUNAS de pie alrededor de un punto (el círculo
        /// rúnico del dios hecho de letras): un anillo fino tenue + las runas.
        /// </summary>
        public static void CirculoDeRunas(Vector2 centro, float radio, float giro, int cuenta, byte alfabeto, byte tinte,
            float escala, float alfa, int semilla, float tiempo)
        {
            if (alfa <= 0.02f || radio < 4f || cuenta <= 0) return;
            Colores(tinte, out Color cuerpo, out Color punta);
            LibreriaDeOrbitas.AnilloFino(centro, radio, 0f, LibreriaDeOrbitas.Tint(cuerpo, 0.16f * alfa));
            for (int k = 0; k < cuenta; k++)
            {
                float ang = giro + k * MathHelper.TwoPi / cuenta;
                Vector2 p = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                Vector2[] g = Glifo(semilla, k, alfabeto);
                float late = 0.84f + 0.16f * MathF.Sin(tiempo * 4.5f + k * 1.7f);
                RunaBrillante(p, g, escala, cuerpo, punta, alfa * late, 0f, 1f);
            }
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA BASE — todo lo que comparte la familia
    // ══════════════════════════════════════════════════════════════════════
    public abstract class ProyectilDelSello : ModProjectile
    {
        /// <summary>El whoAmI del dios que lo parió (-1: huérfano).</summary>
        public int Jefe = -1;
        /// <summary>True si a este lado le toca llevar la lógica (SP o servidor).</summary>
        protected static bool LlevaElReloj => Main.netMode != NetmodeID.MultiplayerClient;

        protected NPC Dios => Jefe >= 0 && Jefe < Main.npc.Length ? Main.npc[Jefe] : null;

        /// <summary>LA PRESA: la que mira el dios (su target viaja con él).</summary>
        protected Player Presa
        {
            get
            {
                NPC d = Dios;
                int quien = d != null && d.active ? d.target : -1;
                if (quien < 0 || quien >= Main.maxPlayers) return null;
                Player p = Main.player[quien];
                return p != null && p.active && !p.dead ? p : null;
            }
        }

        private float _relojVisto = -1f;
        private float _reloj;
        /// <summary>
        /// EL RELOJ DE DIBUJO: en el dueño es ai[0] exacto; en los demás
        /// lados ai[0] llega a saltos (los paquetes) y aquí se adelanta un
        /// tick por dibujo para que la animación no tiemble.
        /// </summary>
        protected float Reloj
        {
            get
            {
                if (Projectile.ai[0] != _relojVisto) { _relojVisto = Projectile.ai[0]; _reloj = _relojVisto; }
                else if (!LlevaElReloj) _reloj += 1f;
                return _reloj;
            }
        }

        /// <summary>Avanza el reloj y pide su paquete cada `cada` ticks (0: cada tick).</summary>
        protected void Latir(int cada = 1)
        {
            Projectile.ai[0] += 1f;
            if (cada <= 1 || ((int)Projectile.ai[0] % cada) == 0) Projectile.netUpdate = true;
        }

        /// <summary>EL FUTURO cercano de la presa, con la velocidad acotada a
        /// 22 px por tick (la misma cuenta que hace el dios para apuntar).</summary>
        protected static Vector2 PrediccionDeLaPresa(Player presa, float ticks = 25f)
        {
            Vector2 v = presa != null ? presa.velocity : Vector2.Zero;
            if (v.LengthSquared() > 22f * 22f) v = v * (22f / v.Length());
            return (presa != null ? presa.Center : Vector2.Zero) + v * ticks;
        }

        /// <summary>La semilla de dibujo (determinista: el asiento del proyectil).</summary>
        protected int Semilla => Projectile.whoAmI * 31 + 7;

        /// <summary>v6.221 — LA DENSIDAD DEL DIOS en los estallidos de la familia (la
        /// carta: «necesita lanzar un numero mayor de proyectiles»): un estallido
        /// que soltaba `cantidad` letras suelta las de la fase del dios (×1,5 ·
        /// ×1,75 · ×2 — nunca menos de una más). Sin dios vivo: una más.</summary>
        protected int LetrasDelEstallido(int cantidad)
        {
            NPC dios = Dios;
            if (dios == null || !dios.active) return cantidad + 1;
            return global::AethonMod.Content.NPCs.AethonSellado.Densos(
                global::AethonMod.Content.NPCs.AethonSellado.DensidadDe(dios), cantidad);
        }

        /// <summary>La apagada final (los últimos 20 t de vida se funden).</summary>
        protected float Apagado => Projectile.timeLeft < 20f ? MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f) : 1f;

        /// <summary>Los bordes del mundo se tragan al proyectil.</summary>
        protected bool EsBordeDelMundo()
        {
            return Projectile.Center.X < 80f || Projectile.Center.X > (Main.maxTilesX - 5) * 16f ||
                   Projectile.Center.Y < 80f || Projectile.Center.Y > (Main.maxTilesY - 5) * 16f;
        }

        public override string Texture => "AethonMod/Content/Effects/Procedural/ResplandorSuave";

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.tileCollide = false;
            Projectile.friendly = false;    // JAMÁS daña a un NPC (jamás al dios)
            Projectile.hostile = true;      // daña al JUGADOR
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.netImportant = true;
            Projectile.timeLeft = 300;
        }

        /// <summary>El dibujo entero del proyectil (todo determinista).</summary>
        protected abstract void Pintar(float tiempo);

        // ── v6.221 · EL LOTE ÚNICO DE LA FAMILIA ──────────────────────────────
        // LA LETRA (textual): «el jefe Aethon Sellado necesita lanzar un numero
        // mayor de proyectiles». Con el doble de letras en pantalla, el dibujo
        // de antes (cada proyectil cerraba el lote del juego, abría el suyo
        // aditivo, dibujaba y volvía a abrir el del juego: 4 cambios de lote
        // por proyectil por fotograma) multiplicaba los vaciados de la
        // tarjeta gráfica y podía congelar la pantalla (el precedente de la
        // v6.202). Ahora EL LÍDER PINTA A LA FAMILIA: el juego llama al
        // PreDraw de los proyectiles en orden de asiento; el primero de la
        // familia que ve (el de menor asiento en pantalla) abre UN lote
        // aditivo, dibuja a todos los demás con el mismo lote y lo devuelve
        // al juego como estaba. El dibujo es idéntico (la mezcla aditiva no
        // depende del orden) y los cambios de lote bajan de 4 por proyectil
        // a 3 por fotograma, haya las letras que haya.
        //
        // Lo conservan con su propio lote los miembros que dibujan con
        // primitivas de vértices o con otra mezcla (LotePropio): el haz.
        /// <summary>True en el miembro que abre y cierra SU lote (primitivas de vértices).</summary>
        protected virtual bool LotePropio => false;

        /// <summary>Lo que se ve fuera del borde de la pantalla y todavía se dibuja (px).</summary>
        private const int MargenDeLaFamilia = 320;

        private static int _lider = -1;                       // el asiento del líder de este pase
        private static uint _liderTick = uint.MaxValue;       // el tick del juego en que se eligió
        private static Vector2 _liderCamara = new Vector2(float.NaN, float.NaN);
        private static Vector2 _liderTamano = new Vector2(float.NaN, float.NaN);
        private static bool _pintandoLaFamilia;               // true MIENTRAS el líder pinta a todos

        /// <summary>Diagnóstico (lo lee el arnés): lotes que abrió la familia en su último pase de dibujo (deben ser 1).</summary>
        public static int LotesDelUltimoPase { get; private set; }
        /// <summary>Diagnóstico: miembros que pintó el líder en su último pase.</summary>
        public static int PintadosDelUltimoPase { get; private set; }
        /// <summary>Diagnóstico: pases de dibujo que completó el líder desde que se cargó el mod.</summary>
        public static int PasesDeLaFamilia { get; private set; }
        /// <summary>Diagnóstico: pases que terminaron con el lote del juego cerrado (deben ser 0).</summary>
        public static int PasesRotos { get; private set; }
        /// <summary>Diagnóstico: récord de miembros pintados en un solo pase.</summary>
        public static int MaximoPintadosEnUnPase { get; private set; }

        /// <summary>v6.243 — EL PINTEL SE REINICIA (hallazgo A12): los
        /// contadores del diagnóstico y el líder del pintado no
        /// cruzaban de un mundo a otro.</summary>
        public static void ReiniciarDiagnostico()
        {
            LotesDelUltimoPase = 0; PintadosDelUltimoPase = 0;
            PasesDeLaFamilia = 0; PasesRotos = 0; MaximoPintadosEnUnPase = 0;
            _lider = -1; _liderTick = uint.MaxValue;
            _liderCamara = new Vector2(float.NaN, float.NaN);
            _liderTamano = new Vector2(float.NaN, float.NaN);
            _pintandoLaFamilia = false;
        }

        /// <summary>
        /// El rectángulo de lo que se ve, en coordenadas del mundo: el mismo
        /// con el que el juego decide si dibuja un proyectil (la cámara);
        /// si la cámara no sirve (el servidor del arnés la deja sin estrenar),
        /// el que describen la posición y el tamaño de la pantalla.
        /// </summary>
        private static bool RectanguloDeLaVista(out Rectangle vista)
        {
            Vector2 o = Main.Camera.ScaledPosition;
            Vector2 t = Main.Camera.ScaledSize;
            bool camaraUtil = !float.IsNaN(o.X) && !float.IsNaN(o.Y) && !float.IsNaN(t.X) && !float.IsNaN(t.Y)
                && !float.IsInfinity(o.X) && !float.IsInfinity(o.Y) && !float.IsInfinity(t.X) && !float.IsInfinity(t.Y)
                && t.X > 0f && t.Y > 0f && t.X < 100000f && t.Y < 100000f;
            var dePantalla = new Rectangle((int)Main.screenPosition.X, (int)Main.screenPosition.Y, Main.screenWidth, Main.screenHeight);
            bool pantallaUtil = Main.screenWidth > 0 && Main.screenHeight > 0;
            if (camaraUtil)
            {
                var deCamara = new Rectangle((int)o.X, (int)o.Y, (int)t.X, (int)t.Y);
                // las dos tienen que contar lo mismo: si no, manda la pantalla
                if (!pantallaUtil || deCamara.Intersects(dePantalla)) { vista = deCamara; return true; }
            }
            if (pantallaUtil) { vista = dePantalla; return true; }
            vista = default;
            return false;   // no hay con quién medir: todos cuentan como visibles
        }

        private static Rectangle Crecida(Rectangle r, int margen)
            => new Rectangle(r.X - margen, r.Y - margen, r.Width + margen * 2, r.Height + margen * 2);

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            if (LotePropio)
            {
                // el camino de siempre: el miembro de primitivas abre y cierra SU lote
                VFXCore.CerrarLoteSiAbierto();
                try { Pintar(Main.GlobalTimeWrappedHourly); }
                catch (Exception exRegistro)
                { Registro.Fallo("ProyectilDelSello." + GetType().Name, exRegistro); }
                finally
                {
                    // el cierre extra: un helper de vértices (Efectos.Cintas) puede
                    // dejar un lote ADITIVO abierto — vanilla quiere el suyo
                    VFXCore.CerrarLoteSiAbierto();
                    VFXCore.ReabrirLoteVanilla();
                }
                return false;
            }
            PintarLaFamilia(Main.GlobalTimeWrappedHourly);
            return false;   // lo pinta esta rutina
        }

        /// <summary>
        /// v6.221 — EL LÍDER PINTA A LA FAMILIA. Elige al líder una vez por
        /// fotograma y cámara (el menor asiento de la familia que el juego
        /// va a dibujar) y, si quien llama ES el líder, lo dibuja todo.
        /// </summary>
        private void PintarLaFamilia(float tiempo)
        {
            bool vistaUtil = RectanguloDeLaVista(out Rectangle vista);
            uint tick = Main.GameUpdateCount;
            if (_liderTick != tick || _liderCamara != Main.Camera.ScaledPosition || _liderTamano != Main.Camera.ScaledSize)
            {
                _liderTick = tick;
                _liderCamara = Main.Camera.ScaledPosition;
                _liderTamano = Main.Camera.ScaledSize;
                _lider = -1;
                for (int i = 0; i < Main.maxProjectiles && vistaUtil; i++)
                {
                    Projectile p = Main.projectile[i];
                    // activo, con tipo y no oculto: lo mismo que exige el juego para dibujarlo
                    if (p == null || !p.active || p.hide || !(p.ModProjectile is ProyectilDelSello miembro) || miembro.LotePropio) continue;
                    // la misma cuenta del juego: el hitbox del proyectil contra la cámara crecida por su margen
                    if (!p.Hitbox.Intersects(Crecida(vista, ProjectileID.Sets.DrawScreenCheckFluff[p.type]))) continue;
                    _lider = i;
                    break;
                }
                if (_lider < 0)
                {
                    // la vista no cuadra con quien está recibiendo el trato: no se
                    // puede medir — manda quien llama y se dibuja a toda la familia
                    _lider = Projectile.whoAmI;
                    vistaUtil = false;
                }
            }
            if (Projectile.whoAmI != _lider) return;    // a este lo pinta el líder

            int lotes = 0, pintados = 0, familia = 0;
            _pintandoLaFamilia = true;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                VFXCore.AbrirAdditive();
                lotes++;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active || p.hide || !(p.ModProjectile is ProyectilDelSello miembro) || miembro.LotePropio) continue;
                    if (vistaUtil && !p.Hitbox.Intersects(Crecida(vista, MargenDeLaFamilia + ProjectileID.Sets.DrawScreenCheckFluff[p.type]))) continue;
                    familia++;
                    // un ayudante con lote propio (el pozo del portal) pudo dejar el lote de la familia cerrado
                    if (VFXCore.SondaActiva && !VFXCore.LoteAbierto) { VFXCore.AbrirAdditive(); lotes++; }
                    try { miembro.Pintar(tiempo); pintados++; }
                    catch (Exception exRegistro)
                    {
                        Registro.Fallo("ProyectilDelSello." + miembro.GetType().Name, exRegistro);
                        // no se sabe en qué quedó el lote: se repone limpio y sigue el siguiente
                        VFXCore.CerrarLoteSiAbierto();
                        VFXCore.AbrirAdditive();
                        lotes++;
                    }
                }
            }
            finally
            {
                _pintandoLaFamilia = false;
                // EL CONTRATO DE LA CASA: se sale con el lote del juego ABIERTO
                VFXCore.CerrarLoteSiAbierto();
                VFXCore.ReabrirLoteVanilla();
                LotesDelUltimoPase = lotes;
                PintadosDelUltimoPase = pintados;
                PasesDeLaFamilia++;
                if (pintados > MaximoPintadosEnUnPase) MaximoPintadosEnUnPase = pintados;
                if (VFXCore.SondaActiva && !VFXCore.LoteAbierto) PasesRotos++;
            }
        }

        /// <summary>
        /// ABRE el lote aditivo de la familia (coords de pantalla, la matriz del juego).
        /// v6.221: mientras el líder pinta a todos la familia ya está dentro de UN lote — no hace nada.
        /// </summary>
        protected static void AbrirElLote()
        {
            if (_pintandoLaFamilia) return;
            VFXCore.AbrirAdditive();
        }

        /// <summary>
        /// CIERRA el lote de la familia (por sonda: cero excepciones).
        /// v6.221: lo cierra el líder cuando terminó con TODOS.
        /// </summary>
        protected static void CerrarElLote()
        {
            if (_pintandoLaFamilia) return;
            VFXCore.CerrarLoteSiAbierto();
        }

        /// <summary>
        /// v6.221 — CIERRA el lote para que un ayudante con lote propio (el pozo
        /// de bruma del portal) abra el suyo. Dentro del pase de la familia
        /// cierra el lote compartido; fuera, el que esté vivo.
        /// </summary>
        protected static void CerrarParaUnAjeno() => VFXCore.CerrarLoteSiAbierto();

        /// <summary>
        /// v6.221 — lo contrario: el ayudante ajeno terminó; se cierra lo que
        /// haya dejado abierto y, si la familia estaba en su pase, se vuelve a
        /// abrir el lote compartido para que sigan los demás.
        /// </summary>
        protected static void ReponerTrasUnAjeno()
        {
            VFXCore.CerrarLoteSiAbierto();
            if (_pintandoLaFamilia) VFXCore.AbrirAdditive();
        }

        public override void SendExtraAI(BinaryWriter writer) => writer.Write(Jefe);
        public override void ReceiveExtraAI(BinaryReader reader) => Jefe = reader.ReadInt32();

        /// <summary>El rumbo del proyectil (o hacia arriba si está quieto).</summary>
        protected Vector2 Rumbo => Projectile.velocity.LengthSquared() > 0.04f
            ? Vector2.Normalize(Projectile.velocity) : -Vector2.UnitY;
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA LETRA — la bala de la familia: una runa brillante que vuela
    // ══════════════════════════════════════════════════════════════════════
    public class RunaDelSelloProyectil : ProyectilDelSello
    {
        public byte Alfabeto = RunarioDelSello.ALF_VACIO;
        public byte Tinte = RunarioDelSello.TINTE_ORO;
        public float Escala = 1f;
        public int Glifo = -1;
        public bool Estela = true;

        // ai[0] = reloj · ai[1] = rapidez (≤ 0: libre) ·
        // ai[2] = giro por tick — > 0: curva fija · < 0: CAZA a la presa con ese giro
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 18;
            Projectile.height = 22;
        }

        public override void AI()
        {
            try
            {
                if (!LlevaElReloj) return;
                Latir(30);
                float reloj = Projectile.ai[0];
                float giro = Projectile.ai[2];
                Player presa = Presa;
                bool vuela = Projectile.velocity.LengthSquared() > 0.01f;
                if (giro < 0f && reloj > 30f && presa != null && vuela)
                {
                    // LA CACERÍA TARDÍA (el giro negativo): tras 30 t se
                    // vuelve hacia la presa — nunca del todo: se esquiva cruzando
                    float deseado = (presa.Center - Projectile.Center).ToRotation();
                    float delta = MathHelper.WrapAngle(deseado - Projectile.velocity.ToRotation());
                    Projectile.velocity = Projectile.velocity.RotatedBy(MathHelper.Clamp(delta, giro, -giro));
                }
                else if (giro > 0f && vuela)
                {
                    Projectile.velocity = Projectile.velocity.RotatedBy(giro);
                }
                float rapidez = Projectile.ai[1];
                if (rapidez > 0f && Projectile.velocity.LengthSquared() > 0.01f)
                    Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * rapidez;
                // LOS BORDES del mundo (y la nada LEJANA: a 1200 px del dios ya
                // nadie la ve) se la tragan — la familia nunca satura la pantalla
                if (EsBordeDelMundo()) { Projectile.Kill(); return; }
                NPC dios = Dios;
                if (dios != null && dios.active && Projectile.Center.DistanceSQ(dios.Center) > 1200f * 1200f)
                    Projectile.Kill();
            }
            catch (Exception exRegistro)
            { Registro.Fallo("RunaDelSello", exRegistro); }
        }

        protected override void Pintar(float tiempo)
        {
            Vector2 c = Projectile.Center - Main.screenPosition;
            float apagado = Apagado;
            if (apagado <= 0.02f) return;
            RunarioDelSello.Colores(Tinte, out Color cuerpo, out Color punta);
            Vector2[] glifo = RunarioDelSello.Glifo(Semilla, Glifo, Alfabeto);
            float giro = 0.10f * MathF.Sin(tiempo * 2.2f + Projectile.whoAmI);   // la letra oscila, de pie
            float late = 0.86f + 0.14f * MathF.Sin(tiempo * 6f + Semilla);
            Vector2 rumbo = Rumbo;
            float rap = Projectile.velocity.Length();
            AbrirElLote();
            try
            {
                if (Estela)
                {
                    // LA ESTELA: una cápsula tenue tras la letra (un trazo, no un disco)
                    float largo = MathHelper.Clamp(rap * 5f, 8f, 64f) * Escala;
                    LibreriaDeOrbitas.Capsule(c - rumbo * (largo * 0.5f + 5f * Escala), largo, 8.5f * Escala,
                        rumbo.ToRotation(), LibreriaDeOrbitas.Tint(cuerpo, 0.17f * apagado));
                    if (rap > 3f && Escala >= 1.1f)
                    {
                        // la runa FANTASMA: la misma letra un paso atrás (la estela escribe)
                        RunarioDelSello.RunaBrillante(c - rumbo * MathHelper.Clamp(rap * 2.8f, 16f, 40f) * Escala,
                            glifo, Escala * 0.86f, cuerpo, punta, 0.24f * apagado, giro, 1f);
                    }
                }
                RunarioDelSello.RunaBrillante(c, glifo, Escala, cuerpo, punta, apagado, giro, late);
                // v6.210 — LA LUZ DE LA RUNA (la carta: «debes hacerlas mas
                // brillantes»): la runa ALUMBRa de verdad — una luz cálida del
                // tinte que viaja con la letra, del doble de su escala.
                if (!Main.dedServ)
                {
                    Vector3 brillo = new(cuerpo.R / 255f, cuerpo.G / 255f, cuerpo.B / 255f);
                    Lighting.AddLight(Projectile.Center, brillo * (0.9f + 0.35f * late));
                }
            }
            finally { CerrarElLote(); }
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            base.SendExtraAI(writer);
            writer.Write(Alfabeto);
            writer.Write(Tinte);
            writer.Write(Escala);
            writer.Write(Glifo);
            writer.Write(Estela);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            base.ReceiveExtraAI(reader);
            Alfabeto = reader.ReadByte();
            Tinte = reader.ReadByte();
            Escala = reader.ReadSingle();
            Glifo = reader.ReadInt32();
            Estela = reader.ReadBoolean();
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA LANZA DE RUNAS — la línea de runas que se escribe hasta el FUTURO
    //  de la presa y el asta (la runa doble S3) con la cinta de cometa
    // ══════════════════════════════════════════════════════════════════════
    public class LanzaRunicaProyectil : ProyectilDelSello
    {
        /// <summary>El punto que va a atravesar (la predicción de la presa).</summary>
        public Vector2 Objetivo;
        /// <summary>El daño con el que VUELA (mientras señala no hace daño).</summary>
        public int DañoDeVuelo;

        // ai[0] = reloj · ai[1] = la señal (ticks; 0 = vuela ya) · ai[2] = rapidez
        private bool Vuela => Projectile.velocity.LengthSquared() > 1f;
        private bool _lanzada;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 26;
            Projectile.height = 28;
            Projectile.timeLeft = 600;
        }

        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Projectile.ai[0] += 1f;
                float reloj = Projectile.ai[0];
                if (!_lanzada && reloj <= Projectile.ai[1])
                {
                    // LA SEÑAL: quieta en la mano del dios, la línea de runas se escribe
                    Projectile.damage = 0;
                    Projectile.Center = dios.Center;
                    Projectile.velocity = Vector2.Zero;
                    Projectile.netUpdate = true;
                    return;
                }
                if (!_lanzada)
                {
                    // EL LANZAMIENTO: vuela recta hacia su punto (si el punto
                    // se quedara en el origen del mundo — un dato sin sync —,
                    // apunta a la presa: jamás un asta hacia la nada)
                    if (Objetivo == Vector2.Zero)
                    {
                        Player presa = Presa;
                        Objetivo = presa != null ? PrediccionDeLaPresa(presa) : Projectile.Center + Vector2.UnitY;
                    }
                    _lanzada = true;
                    Projectile.velocity = (Objetivo - Projectile.Center).SafeNormalize(Vector2.UnitX) * Projectile.ai[2];
                    Projectile.damage = DañoDeVuelo;
                    Projectile.timeLeft = 110;
                    Projectile.netUpdate = true;
                }
                else if (reloj % 20f == 0f) Projectile.netUpdate = true;
                if (EsBordeDelMundo()) Projectile.Kill();
            }
            catch (Exception exRegistro)
            { Registro.Fallo("LanzaRunica", exRegistro); }
        }

        /// <summary>La señal viva: mientras no vuela, el punto se re-prueba (el dios la llama).</summary>
        public void Repuntar(Vector2 objetivo) { if (!_lanzada) Objetivo = objetivo; }

        protected override void Pintar(float tiempo)
        {
            Vector2 c = Projectile.Center - Main.screenPosition;
            int sem = Semilla;
            RunarioDelSello.Colores(RunarioDelSello.TINTE_AZUL, out Color cuerpo, out Color punta);
            float apagado = Projectile.timeLeft < 16f ? MathHelper.Clamp(Projectile.timeLeft / 16f, 0f, 1f) : 1f;
            AbrirElLote();
            try
            {
                if (!Vuela)
                {
                    // ══ LA SEÑAL: la línea de runas que se ESCRIBE hasta el punto ══
                    float senal = Projectile.ai[1];
                    float reloj = Reloj;
                    float avance = senal > 0f ? MathHelper.Clamp(reloj / senal, 0f, 1f) : 1f;
                    Vector2 rumboV = Objetivo - Projectile.Center;
                    float largo = Math.Min(rumboV.Length(), 1700f);
                    if (largo < 24f) return;
                    Vector2 rumbo = rumboV / rumboV.Length();
                    float listo = MathHelper.Clamp((reloj - (senal - 12f)) / 12f, 0f, 1f);   // los últimos 12 t: la línea ARDE
                    int letras = System.Math.Clamp((int)(largo / 62f), 2, 16);
                    for (int k = 1; k <= letras; k++)
                    {
                        float f = k / (float)(letras + 1);
                        if (f > avance) break;
                        Vector2 p = c + rumbo * (largo * f);
                        int h = (int)(VFXCore.Hash01(sem, k, 23) * 12f);
                        Vector2[] g = RunarioDelSello.Glifo(sem, h, RunarioDelSello.ALF_SOLAR);
                        float brilla = (0.30f + 0.50f * listo) * (0.75f + 0.25f * MathF.Sin(tiempo * (6f + 14f * listo) + k));
                        RunarioDelSello.RunaBrillante(p, g, 0.80f, cuerpo, punta, brilla, 0f, 1f);
                    }
                    // EL PUNTO SEÑALADO: el círculo de 6 runas que se CIERRA sobre el objetivo
                    Vector2 objetivoP = Objetivo - Main.screenPosition;
                    RunarioDelSello.CirculoDeRunas(objetivoP, MathHelper.Lerp(54f, 24f, RunarioDelSello.Suave01(avance)),
                        tiempo * 0.9f, 6, RunarioDelSello.ALF_SOLAR, RunarioDelSello.TINTE_AZUL, 0.62f,
                        (0.25f + 0.65f * listo) * avance, sem + 5, tiempo);
                    // EL ASTA en la mano del dios: la runa grande que crece antes de salir
                    Vector2[] grande = RunarioDelSello.Glifo(sem, 3, RunarioDelSello.ALF_VACIO);   // S3 LA ESTRELLA DOBLE
                    RunarioDelSello.RunaBrillante(c, grande, 0.45f + 1.25f * RunarioDelSello.Suave01(avance), cuerpo, punta,
                        0.35f + 0.65f * listo, 0f, 1f);
                    return;
                }

                // ══ EL VUELO: el asta es la RUNA DOBLE con la cinta de cometa ══
                Vector2 dir = Rumbo;
                Vector2 lado = new(-dir.Y, dir.X);
                Vector2[] pts = new Vector2[9];
                for (int k = 0; k < pts.Length; k++)
                {
                    float f = k / (float)(pts.Length - 1);     // 0 la cola · 1 la cabeza
                    float onda = MathF.Sin(tiempo * 14f - f * 5f) * 5f * (1f - f);
                    pts[k] = c - dir * (120f * (1f - f)) + lado * onda;
                }
                Efectos.Estelas.Ribbon(Main.spriteBatch, pts, 16f, PerfilDeEstela.Comet, cuerpo, 0.75f * apagado, sem, tiempo, head: true, taper: 0.6f);
                // las dos runas menores que la escoltan
                for (int k = 0; k < 2; k++)
                {
                    float ang = tiempo * 5f + k * MathHelper.Pi;
                    Vector2 p = c + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 30f - dir * 26f;
                    Vector2[] g = RunarioDelSello.Glifo(sem, k, RunarioDelSello.ALF_SOLAR);
                    RunarioDelSello.RunaBrillante(p, g, 1.0f, LibreriaDeOrbitas.RunaDorada, LibreriaDeOrbitas.RunaDoradaTip, 0.85f * apagado, 0f, 1f);
                }
                // LA PUNTA: la runa grande
                Vector2[] puntaGrande = RunarioDelSello.Glifo(sem, 3, RunarioDelSello.ALF_VACIO);
                RunarioDelSello.RunaBrillante(c, puntaGrande, 1.7f, cuerpo, punta, apagado, 0f, 1f);
            }
            finally { CerrarElLote(); }
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            base.SendExtraAI(writer);
            writer.WriteVector2(Objetivo);
            writer.Write(DañoDeVuelo);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            base.ReceiveExtraAI(reader);
            Objetivo = reader.ReadVector2();
            DañoDeVuelo = reader.ReadInt32();
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA RUNA PESADA — el arco parabólico carmín que estalla en letras
    // ══════════════════════════════════════════════════════════════════════
    public class RunaPesadaProyectil : ProyectilDelSello
    {
        /// <summary>El punto donde va a estallar (el FUTURO de la presa) — el círculo que lo anuncia.</summary>
        public Vector2 Objetivo;

        // ai[0] = reloj · ai[1] = gravedad · ai[2] = el vuelo (ticks: al terminar ESTALLA; ≤ 0: no estalla)
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 26;
            Projectile.height = 30;
            Projectile.timeLeft = 400;
        }

        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Latir(8);
                Projectile.velocity.Y += Projectile.ai[1];
                if (Projectile.velocity.Y > 16f) Projectile.velocity.Y = 16f;
                if (Projectile.ai[2] > 0f && Projectile.ai[0] >= Projectile.ai[2]) Estallar();
            }
            catch (Exception exRegistro)
            { Registro.Fallo("RunaPesada", exRegistro); }
        }

        private void Estallar()
        {
            // v6.221 — la runa pesada estalla en 12 · 14 · 16 letras (9 · 11 · 12 la corta)
            int cuantos = LetrasDelEstallido(Projectile.ai[2] <= 52f ? 8 : 6);
            int tipo = ModContent.ProjectileType<RunaDelSelloProyectil>();
            int daño = (int)(Projectile.damage * 0.8f);
            float base0 = VFXCore.Hash01(Projectile.whoAmI, 5, 9) * MathHelper.TwoPi;
            for (int k = 0; k < cuantos; k++)
            {
                float ang = base0 + k * MathHelper.TwoPi / cuantos;
                int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center,
                    ang.ToRotationVector2() * 3.6f, tipo, daño, 0f, Main.myPlayer, 0f, 3.6f, 0.012f * ((k % 2 == 0) ? 1f : -1f));
                if (idx >= 0 && idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RunaDelSelloProyectil hijo)
                {
                    hijo.Jefe = Jefe;
                    hijo.Tinte = RunarioDelSello.TINTE_ORO;
                    hijo.Alfabeto = RunarioDelSello.ALF_SOLAR;
                    hijo.Escala = 0.9f;
                    Main.projectile[idx].netUpdate = true;
                }
            }
            Projectile.Kill();
        }

        protected override void Pintar(float tiempo)
        {
            Vector2 c = Projectile.Center - Main.screenPosition;
            float apagado = Apagado;
            if (apagado <= 0.02f) return;
            RunarioDelSello.Colores(RunarioDelSello.TINTE_CARMIN, out Color cuerpo, out Color punta);
            Vector2[] glifo = RunarioDelSello.Glifo(Semilla, -1, RunarioDelSello.ALF_ABISMO);
            Vector2 rumbo = Rumbo;
            // el latido del estallido inminente (se acelera al acercarse)
            float quedan = Projectile.ai[2] > 0f
                ? MathHelper.Clamp(1f - (Projectile.ai[2] - Projectile.ai[0]) / 30f, 0f, 1f) : 0f;
            AbrirElLote();
            try
            {
                // EL PUNTO ANUNCIADO: el círculo de runas que se cierra sobre el FUTURO de la presa
                if (Objetivo != Vector2.Zero)
                {
                    Vector2 objetivoP = Objetivo - Main.screenPosition;
                    RunarioDelSello.CirculoDeRunas(objetivoP, MathHelper.Lerp(84f, 34f, RunarioDelSello.Suave01(quedan)),
                        tiempo * 0.8f, 5, RunarioDelSello.ALF_SOLAR, RunarioDelSello.TINTE_CARMIN, 0.7f,
                        (0.22f + 0.60f * quedan) * apagado, Semilla + 3, tiempo);
                }
                // LA ESTELA del arco
                float largo = MathHelper.Clamp(Projectile.velocity.Length() * 4.5f, 12f, 70f);
                LibreriaDeOrbitas.Capsule(c - rumbo * (largo * 0.5f + 6f), largo, 11f, rumbo.ToRotation(),
                    LibreriaDeOrbitas.Tint(cuerpo, 0.20f * apagado));
                // LA RUNA PESADA
                float late = 1f + quedan * 0.10f * MathF.Sin(tiempo * (8f + 18f * quedan));
                RunarioDelSello.RunaBrillante(c, glifo, 1.6f * late, cuerpo, punta, apagado,
                    0.06f * MathF.Sin(tiempo * 3f + Semilla), 1f);
            }
            finally { CerrarElLote(); }
        }

        public override void SendExtraAI(BinaryWriter writer) { base.SendExtraAI(writer); writer.WriteVector2(Objetivo); }
        public override void ReceiveExtraAI(BinaryReader reader) { base.ReceiveExtraAI(reader); Objetivo = reader.ReadVector2(); }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA PALABRA CORTADA — la palabra se escribe en el aire y un tajo la
    //  recorre (el arsenal del Grimorio: la cinta de tinta con filo de oro)
    // ══════════════════════════════════════════════════════════════════════
    public class PalabraCortadaDelSelloProyectil : ProyectilDelSello
    {
        /// <summary>El largo de la palabra (px).</summary>
        public float Largo = 320f;
        /// <summary>El rumbo de la palabra, del talón a la punta.</summary>
        public Vector2 Direccion = -Vector2.UnitY;

        // ai[0] = reloj · ai[1] = la escritura (ticks de señal) · ai[2] = (sin uso)
        private const float T_TAJO = 14f;          // el tajo recorre la línea
        private const float T_RESPLANDOR = 20f;    // y la palabra queda ardiendo
        private bool[] _golpeado;                  // solo el lado de la lógica

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.hostile = false;    // el daño va por la LÍNEA del tajo (abajo): la caja no muerde
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.timeLeft = 200;
        }

        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Projectile.velocity = Vector2.Zero;      // la palabra está ESCRITA en el sitio: no viaja
                Latir(4);
                float reloj = Projectile.ai[0];
                float aviso = Projectile.ai[1];
                if (reloj < aviso) return;              // LA ESCRITURA: aún no muerde
                if (_golpeado == null) _golpeado = new bool[Main.maxPlayers];
                float f = MathHelper.Clamp((reloj - aviso) / T_TAJO, 0f, 1f);
                if (f < 1f)
                {
                    // EL DAÑO DE LA LÍNEA: cada jugador UNA vez por palabra
                    Vector2 dir = Direccion.LengthSquared() > 0.5f ? Vector2.Normalize(Direccion) : -Vector2.UnitY;
                    for (int q = 0; q < Main.maxPlayers; q++)
                    {
                        if (_golpeado[q]) continue;
                        Player p = Main.player[q];
                        if (p == null || !p.active || p.dead) continue;
                        Vector2 rel = p.Center - Projectile.Center;
                        float proy = Vector2.Dot(rel, dir);
                        if (proy < -12f || proy > Largo * f + 12f) continue;
                        if (p.Center.DistanceSQ(Projectile.Center + dir * MathHelper.Clamp(proy, 0f, Largo * f)) > 44f * 44f) continue;
                        _golpeado[q] = true;
                        int hacia = p.Center.X < Projectile.Center.X ? -1 : 1;
                        p.Hurt(PlayerDeathReason.ByProjectile(p.whoAmI, Projectile.whoAmI),
                            (int)(Projectile.damage * 0.6f), hacia, false, false, -1, false);
                    }
                }
                if (reloj >= aviso + T_TAJO + T_RESPLANDOR) Projectile.Kill();
            }
            catch (Exception exRegistro)
            { Registro.Fallo("PalabraCortadaDelSello", exRegistro); }
        }

        protected override void Pintar(float tiempo)
        {
            Vector2 origen = Projectile.Center - Main.screenPosition;
            Vector2 dir = Direccion.LengthSquared() > 0.5f ? Vector2.Normalize(Direccion) : -Vector2.UnitY;
            Vector2 lado = new(-dir.Y, dir.X);
            float reloj = Reloj;
            float aviso = Projectile.ai[1];
            float tajo = MathHelper.Clamp((reloj - aviso) / T_TAJO, 0f, 1f);
            float resto = MathHelper.Clamp(1f - (reloj - aviso - T_TAJO) / T_RESPLANDOR, 0f, 1f);
            int letras = System.Math.Clamp((int)(Largo / 52f), 3, 10);
            RunarioDelSello.Colores(RunarioDelSello.TINTE_VIOLETA, out Color cuerpo, out Color punta);
            int sem = Semilla;
            AbrirElLote();
            try
            {
                if (reloj < aviso)
                {
                    // LA PALABRA SE ESCRIBE: las letras van naciendo del talón a la punta
                    float escritura = MathHelper.Clamp(reloj / MathHelper.Max(1f, aviso), 0f, 1f);
                    float arde = MathHelper.Clamp((reloj - (aviso - 10f)) / 10f, 0f, 1f);
                    for (int k = 0; k < letras; k++)
                    {
                        float f = (k + 0.5f) / letras;
                        if (f > escritura + 0.02f) break;
                        Vector2 p = origen + dir * (Largo * f);
                        Vector2[] g = RunarioDelSello.Glifo(sem, k, RunarioDelSello.ALF_VACIO);
                        float late = 0.7f + 0.3f * MathF.Sin(tiempo * (6f + 16f * arde) + k);
                        RunarioDelSello.RunaBrillante(p, g, 1.0f, LibreriaDeOrbitas.RunaDorada, LibreriaDeOrbitas.RunaDoradaTip,
                            (0.30f + 0.60f * arde) * late, 0f, 1f);
                    }
                    // el renglón tenue que las sostiene (un trazo, no un disco)
                    LibreriaDeOrbitas.Capsule(origen + dir * (Largo * escritura * 0.5f), Largo * escritura, 5f,
                        dir.ToRotation(), LibreriaDeOrbitas.Tint(cuerpo, 0.06f + 0.16f * arde));
                    return;
                }

                // EL TAJO: la cinta de tinta del Grimorio + su filo de oro
                float alfa = tajo < 1f ? 1f : resto;
                Vector2[] camino = new Vector2[10];
                float puntaF = Largo * RunarioDelSello.Suave01(tajo);
                for (int k = 0; k < camino.Length; k++)
                {
                    float f = k / (float)(camino.Length - 1);
                    float ondea = MathF.Sin(tiempo * 18f - f * 4f) * 28f * f * (1f - f);
                    camino[k] = origen + dir * (puntaF * f) + lado * ondea;
                }
                Efectos.Estelas.Ribbon(Main.spriteBatch, camino, 26f + 6f * MathF.Sin(tiempo * 20f), PerfilDeEstela.Alive,
                    new Color(150, 92, 240), 0.85f * alfa, sem, tiempo, head: true, taper: 0.55f);
                Efectos.Estelas.Ribbon(Main.spriteBatch, camino, 11f, PerfilDeEstela.Comet,
                    new Color(255, 208, 120), 0.75f * alfa, sem + 7, tiempo, head: true, taper: 0.7f);
                // EL FILO
                LibreriaDeOrbitas.Capsule(origen + dir * (puntaF * 0.5f), puntaF, 3.4f, dir.ToRotation(),
                    LibreriaDeOrbitas.Tint(new Color(255, 245, 220), 0.95f * alfa));
                // LAS LETRAS que quedan ardiendo en el tajo
                for (int k = 0; k < letras; k++)
                {
                    float f = (k + 0.5f) / letras;
                    if (f > tajo) break;
                    Vector2 p = origen + dir * (Largo * f);
                    Vector2[] g = RunarioDelSello.Glifo(sem, k, RunarioDelSello.ALF_VACIO);
                    RunarioDelSello.RunaBrillante(p, g, 1.15f, cuerpo, punta,
                        0.85f * alfa * (0.8f + 0.2f * MathF.Sin(tiempo * 12f + k)), 0f, 1f);
                }
                // LA RUNA GIGANTE que encabeza el tajo
                Vector2 cabeza = origen + dir * puntaF;
                Vector2[] grande = RunarioDelSello.Glifo(sem, -1, RunarioDelSello.ALF_ABISMO);
                RunarioDelSello.RunaBrillante(cabeza, grande, 1.8f, cuerpo, punta, alfa, 0f, 1f);
            }
            finally { CerrarElLote(); }
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            base.SendExtraAI(writer);
            writer.Write(Largo);
            writer.WriteVector2(Direccion);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            base.ReceiveExtraAI(reader);
            Largo = reader.ReadSingle();
            Direccion = reader.ReadVector2();
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA RUNA DE LA FIGURA — la letra que ocupa su sitio en una geometría
    //  analítica: el círculo que se expande girando · la espiral · la
    //  ESPIRAL INVERTIDA que converge · la rosa
    // ══════════════════════════════════════════════════════════════════════
    public class RunaFiguradaProyectil : ProyectilDelSello
    {
        public const byte FIG_CIRCULO = 0;
        public const byte FIG_ESPIRAL = 1;
        public const byte FIG_INVERTIDA = 2;
        public const byte FIG_ROSA = 3;

        public byte Figura = FIG_CIRCULO;
        /// <summary>El centro de la figura (coords de mundo).</summary>
        public Vector2 Ancla = Vector2.Zero;
        /// <summary>El asiento de la runa en la figura (círculo/rosa: su índice · espiral: la vuelta).</summary>
        public int Slot;
        public int Slots = 1;
        /// <summary>El brazo (espirales) o el número de pétalos (rosa).</summary>
        public int Brazo;
        public int Brazos = 1;
        public float Sentido = 1f;
        public float Angulo0;
        public byte Alfabeto = RunarioDelSello.ALF_VACIO;
        public byte Tinte = RunarioDelSello.TINTE_ORO;
        public float Escala = 1.15f;
        public int Glifo = -1;
        /// <summary>v6.203 — DÓNDE nació la runa (una PUNTA de la página) y cuántos ticks
        /// tarda en llegar a su sitio de la figura (0: nació ya en él).</summary>
        public Vector2 Origen = Vector2.Zero;
        public float Vuelo = 0f;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 18;
            Projectile.height = 22;
            Projectile.timeLeft = 480;
        }

        /// <summary>LA GEOMETRÍA (v6.203): la posición analítica de la runa en
        /// la figura — radio y ángulo — con sus derivadas (el rumbo de la estela).</summary>
        private void Geometria(float t, out float radio, out float ang, out float dr, out float dom)
        {
            switch (Figura)
            {
                case FIG_ESPIRAL:
                    // LA ESPIRAL que se abre: cada brazo es un caracol que crece y gira
                    radio = 150f + 62f * Slot + 2.0f * t;
                    ang = Angulo0 + Brazo * MathHelper.TwoPi / Brazos + Slot * 0.46f * Sentido + Sentido * 0.028f * t;
                    dr = 2.0f; dom = Sentido * 0.028f;
                    break;
                case FIG_INVERTIDA:
                {
                    // LA ESPIRAL INVERTIDA: nace ancha (760 px) y CONVERGE
                    // girando al revés — todas las vueltas cierran a la vez
                    float r0 = 760f - 66f * Slot;
                    float vida = MathHelper.Clamp(1f - t / 150f, 0f, 1f);
                    radio = r0 * vida;
                    ang = Angulo0 + Brazo * MathHelper.TwoPi / Brazos - Slot * 0.50f * Sentido + Sentido * 0.020f * t;
                    dr = -r0 / 150f; dom = Sentido * 0.020f;
                    break;
                }
                case FIG_ROSA:
                {
                    // LA ROSA: r = R·cos(n·θ) — los pétalos giran despacio alrededor del ancla
                    float th = Angulo0 + Slot * MathHelper.TwoPi / Slots + Sentido * 0.010f * t;
                    float R = 330f + 1.6f * t;
                    float c = MathF.Cos(Brazos * th);
                    radio = R * c;
                    ang = th;
                    dr = 1.6f * c - R * Brazos * (Sentido * 0.010f) * MathF.Sin(Brazos * th);
                    dom = Sentido * 0.010f;
                    break;
                }
                default:
                    // EL CÍRCULO que se EXPANDE girando (el círculo rúnico del dios, suelto):
                    // nace YA ANCHO (150 px) — las letras se leen como anillo desde el primer tick
                    radio = 150f + 3.0f * t;
                    ang = Angulo0 + Slot * MathHelper.TwoPi / Slots + Sentido * 0.012f * t;
                    dr = 3.0f; dom = Sentido * 0.012f;
                    break;
            }
        }

        /// <summary>El punto donde debe estar la runa: su sitio en la figura o, si nació
        /// lejos (una punta de la página), el tramo del vuelo hasta él.</summary>
        private Vector2 Sitio(float t, float radio, float ang)
        {
            Vector2 sitio = Ancla + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
            if (t < Vuelo) return Vector2.Lerp(Origen, sitio, RunarioDelSello.Suave01(t / Vuelo));
            return sitio;
        }

        public override void AI()
        {
            try
            {
                // EL VUELO NO MUEDE (v6.203: las runas salen de las PUNTAS de la página y
                // TOMAN la figura; muerden solo cuando ya están en su sitio). La cuenta es
                // la misma en todos los lados: el reloj crudo viaja en ai[0]
                bool volando = Projectile.ai[0] < Vuelo;
                Projectile.hostile = !volando;
                if (!volando && Projectile.ai[0] == Vuelo) Projectile.netUpdate = true;   // EL ATERRIZAJE viaja YA
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Latir(volando ? 6 : 12);
                float reloj = Projectile.ai[0];
                Geometria(reloj, out float radio, out float ang, out _, out _);
                // LA VIDA de la figura: 120 t (150 la espiral invertida, que tarda en
                // cerrar) — antes 240: tres figuras se solapaban con el ataque siguiente
                bool muere = radio > 760f || reloj > 300f
                    || (Figura == FIG_INVERTIDA && radio < 70f)
                    || reloj > (Figura == FIG_INVERTIDA ? 150f : 120f);
                if (muere) { Projectile.Kill(); return; }
                // la letra VIAJA por la figura: se coloca en su punto exacto
                // (sin velocidad: vanilla no la mueve — la geometría manda)
                Projectile.velocity = Vector2.Zero;
                Projectile.Center = Sitio(reloj, radio, ang);
            }
            catch (Exception exRegistro)
            { Registro.Fallo("RunaFigurada", exRegistro); }
        }

        protected override void Pintar(float tiempo)
        {
            float reloj = Reloj;
            Geometria(reloj, out float radio, out float ang, out _, out _);
            // EL SITIO SE CALCULA aquí en TODOS los lados (el reloj avanza un tick por
            // dibujo en los clientes): ni el vuelo ni la figura van a saltos
            Geometria(reloj - 3f, out float radioAntes, out float angAntes, out _, out _);
            Vector2 c = Sitio(reloj, radio, ang) - Main.screenPosition;
            Vector2 anclaP = Ancla - Main.screenPosition;
            // el rumbo: los px por tick que lleva la letra (el vuelo desde la punta, o la figura)
            Vector2 v = (Sitio(reloj, radio, ang) - Sitio(reloj - 3f, radioAntes, angAntes)) / 3f;
            float apagado = Apagado;
            if (apagado <= 0.02f) return;
            RunarioDelSello.Colores(Tinte, out Color cuerpo, out Color punta);
            Vector2[] glifo = RunarioDelSello.Glifo(Semilla, Glifo, Alfabeto);
            AbrirElLote();
            try
            {
                // EL ANILLO que la figura traza (solo la runa 0: un trazo fino, nunca un disco)
                if (Slot == 0 && Figura == FIG_CIRCULO)
                    LibreriaDeOrbitas.AnilloFino(anclaP, radio, 0f, LibreriaDeOrbitas.Tint(cuerpo, 0.13f * apagado));
                if (Slot == 0 && Figura == FIG_INVERTIDA)
                {
                    // LA MARCA DEL CENTRO: el sitio del que hay que salir (se cierra con la espiral)
                    RunarioDelSello.CirculoDeRunas(anclaP, 34f + 46f * MathHelper.Clamp(reloj / 150f, 0f, 1f), tiempo * 1.4f, 5,
                        Alfabeto, Tinte, 0.6f, 0.55f * apagado, Semilla + 9, tiempo);
                }
                // LA ESTELA (la cuerda que la letra va trazando)
                float rap = v.Length();
                if (rap > 1.5f)
                {
                    Vector2 rumbo = v / rap;
                    float largo = MathHelper.Clamp(rap * 9f, 10f, 96f);
                    LibreriaDeOrbitas.Capsule(c - rumbo * (largo * 0.5f + 4f), largo, 9f * Escala, rumbo.ToRotation(),
                        LibreriaDeOrbitas.Tint(cuerpo, 0.16f * apagado));
                }
                RunarioDelSello.RunaBrillante(c, glifo, Escala, cuerpo, punta, apagado,
                    0.06f * MathF.Sin(tiempo * 2.6f + Slot), 1f);
            }
            finally { CerrarElLote(); }
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            base.SendExtraAI(writer);
            writer.Write(Figura);
            writer.WriteVector2(Ancla);
            writer.Write(Slot);
            writer.Write(Slots);
            writer.Write(Brazo);
            writer.Write(Brazos);
            writer.Write(Sentido);
            writer.Write(Angulo0);
            writer.Write(Alfabeto);
            writer.Write(Tinte);
            writer.Write(Escala);
            writer.Write(Glifo);
            writer.WriteVector2(Origen);
            writer.Write(Vuelo);
            // v6.203 — si ya muerde: en los clientes la IA no corre y `hostile` no viaja
            // en el paquete de posición; el estado va aquí (mismo cálculo en todos los lados)
            writer.Write(Projectile.ai[0] >= Vuelo);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            base.ReceiveExtraAI(reader);
            Figura = reader.ReadByte();
            Ancla = reader.ReadVector2();
            Slot = reader.ReadInt32();
            Slots = reader.ReadInt32();
            Brazo = reader.ReadInt32();
            Brazos = reader.ReadInt32();
            Sentido = reader.ReadSingle();
            Angulo0 = reader.ReadSingle();
            Alfabeto = reader.ReadByte();
            Tinte = reader.ReadByte();
            Escala = reader.ReadSingle();
            Glifo = reader.ReadInt32();
            Origen = reader.ReadVector2();
            Vuelo = reader.ReadSingle();
            Projectile.hostile = reader.ReadBoolean();
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA ESTRELLA DEL GRIMORIO — la estrella del arsenal hecha runa: vuela
    //  buscando a la presa y estalla en una corona de letras
    // ══════════════════════════════════════════════════════════════════════
    public class EstrellaDeRunasProyectil : ProyectilDelSello
    {
        /// <summary>Ticks de vuelo antes de estallar.</summary>
        public float Vuelo = 110f;
        private bool Estalla => Projectile.localAI[0] > 0f;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 34;
            Projectile.height = 34;
            Projectile.timeLeft = 400;
        }

        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                if (Estalla)
                {
                    Projectile.velocity *= 0.80f;
                    Projectile.localAI[0] += 1f;
                    if (Projectile.localAI[0] >= 14f) Projectile.Kill();
                    return;
                }
                Latir(6);
                float reloj = Projectile.ai[0];
                Player presa = Presa;
                if (reloj < 70f && presa != null && Projectile.velocity.LengthSquared() > 1f)
                {
                    // la busca SUAVE (los primeros 70 t): se esquiva girando alrededor
                    float deseado = (presa.Center - Projectile.Center).ToRotation();
                    float delta = MathHelper.WrapAngle(deseado - Projectile.velocity.ToRotation());
                    Projectile.velocity = Projectile.velocity.RotatedBy(MathHelper.Clamp(delta, -0.035f, 0.035f));
                }
                if (reloj >= Vuelo || EsBordeDelMundo()) Detonar();
            }
            catch (Exception exRegistro)
            { Registro.Fallo("EstrellaDeRunas", exRegistro); }
        }

        private void Detonar()
        {
            if (Estalla) return;
            int daño = (int)(Projectile.damage * 0.8f);
            Projectile.localAI[0] = 1f;
            Projectile.damage = 0;
            Projectile.hostile = false;     // el estallido es solo luz: muerden las letras
            int tipo = ModContent.ProjectileType<RunaDelSelloProyectil>();
            float base0 = VFXCore.Hash01(Projectile.whoAmI, 5, 9) * MathHelper.TwoPi;
            // v6.221 — la estrella estalla en 18 · 21 · 24 letras (antes 12), una de cada cuatro azul
            int cuantos = LetrasDelEstallido(12);
            for (int k = 0; k < cuantos; k++)
            {
                bool azul = k % 4 == 0;
                Vector2 dir = (base0 + k * MathHelper.TwoPi / cuantos).ToRotationVector2();
                float rap = azul ? 8.5f : 5.5f;
                int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, dir * rap, tipo, daño, 0f,
                    Main.myPlayer, 0f, rap, 0f);
                if (idx >= 0 && idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RunaDelSelloProyectil hijo)
                {
                    hijo.Jefe = Jefe;
                    hijo.Tinte = azul ? RunarioDelSello.TINTE_AZUL : RunarioDelSello.TINTE_ORO;
                    hijo.Alfabeto = azul ? RunarioDelSello.ALF_SOLAR : RunarioDelSello.ALF_VACIO;
                    hijo.Escala = azul ? 1.1f : 0.95f;
                    Main.projectile[idx].netUpdate = true;
                }
            }
            Projectile.netUpdate = true;
        }

        protected override void Pintar(float tiempo)
        {
            Vector2 c = Projectile.Center - Main.screenPosition;
            int sem = Semilla;
            float apagado = Apagado;
            if (apagado <= 0.02f) return;

            if (Estalla)
            {
                // EL ESTALLIDO: la onda cromática + el destello (la Estrella del Grimorio)
                float f = MathHelper.Clamp(Projectile.localAI[0] / 14f, 0f, 1f);
                AbrirElLote();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, c, f, 240f, new Color(255, 195, 85), 0.95f * (1f - f * 0.6f), sem, 11f,
                        CaidaDeOnda.Quadratic, true);
                    LibreriaDeLumen.Flare(Main.spriteBatch, c, 150f * (0.5f + f), new Color(255, 250, 235), 0.9f * (1f - f), tiempo * 3f);
                    LibreriaDeTormentas.ImpactFlash(Main.spriteBatch, c, 110f * (0.6f + f), new Color(255, 225, 140), 0.9f * (1f - f), tiempo * 2f);
                }
                finally { CerrarElLote(); }
                return;
            }

            // EL VUELO: el núcleo es la RUNA DE LA ESTRELLA DOBLE (S3) girando
            RunarioDelSello.Colores(RunarioDelSello.TINTE_BLANCA, out Color cuerpo, out Color punta);
            Vector2 dir = Rumbo;
            Vector2 lado = new(-dir.Y, dir.X);
            Vector2[] pts = new Vector2[10];
            for (int k = 0; k < pts.Length; k++)
            {
                float f = k / (float)(pts.Length - 1);
                pts[k] = c - dir * (150f * (1f - f)) + lado * (MathF.Sin(tiempo * 12f - f * 6f) * 6f * (1f - f));
            }
            float late = 0.7f + 0.3f * MathF.Sin(tiempo * 9f);
            float hincha = 1f + 0.35f * MathHelper.Clamp(1f - (Vuelo - Reloj) / 30f, 0f, 1f);   // se hincha al final
            AbrirElLote();
            try
            {
                // la cinta del cometa (el rastro de la Estrella del Grimorio)
                Efectos.Estelas.Ribbon(Main.spriteBatch, pts, 22f, PerfilDeEstela.Comet, new Color(255, 195, 85), 0.60f * apagado,
                    sem + 7, tiempo, head: true, taper: 0.7f);
                // LOS RAYOS de la estrella (LibreriaDeLumen — el arsenal del Grimorio)
                for (int k = 0; k < 4; k++)
                {
                    Vector2 r = (tiempo * 1.6f + k * MathHelper.PiOver2).ToRotationVector2();
                    LibreriaDeLumen.Ray(Main.spriteBatch, c, r, 120f * late, 9f, new Color(255, 225, 140), 0.55f * apagado,
                        0.5f + 0.5f * MathF.Sin(tiempo * 9f + k));
                }
                // LAS TRES RUNAS que la escoltan (órbita cerrada, de pie)
                for (int k = 0; k < 3; k++)
                {
                    float a = tiempo * 3.2f + k * MathHelper.TwoPi / 3f;
                    Vector2 p = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 40f;
                    Vector2[] g = RunarioDelSello.Glifo(sem, k, RunarioDelSello.ALF_VACIO);
                    RunarioDelSello.RunaBrillante(p, g, 1.1f, LibreriaDeOrbitas.RunaDorada, LibreriaDeOrbitas.RunaDoradaTip, 0.9f * apagado, 0f, 1f);
                }
                // EL NÚCLEO
                Vector2[] grande = RunarioDelSello.Glifo(sem, 3, RunarioDelSello.ALF_VACIO);   // S3 LA ESTRELLA DOBLE
                RunarioDelSello.RunaBrillante(c, grande, 1.7f * hincha, cuerpo, punta, apagado, tiempo * 0.9f, late);
            }
            finally { CerrarElLote(); }
        }

        // v6.203 — el estallido NO muerde en NINGÚN lado: el estado viaja (en los clientes
        // la IA no corre y `hostile`/`damage` no van en el paquete de posición)
        public override void SendExtraAI(BinaryWriter writer) { base.SendExtraAI(writer); writer.Write(Vuelo); writer.Write(Estalla); }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            base.ReceiveExtraAI(reader);
            Vuelo = reader.ReadSingle();
            if (reader.ReadBoolean()) { Projectile.hostile = false; Projectile.damage = 0; }
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  EL PORTAL DE RUNAS — el aro que escupe tres tríos de letras cazadoras
    //  (el Portal Trío del Grimorio, hecho círculo rúnico)
    // ══════════════════════════════════════════════════════════════════════
    public class PortalRunicoProyectil : ProyectilDelSello
    {
        private const float VIDA = 170f;
        private const int RONDAS = 3;
        private const float PRIMERA = 40f;
        private const float ENTRE = 30f;

        // ai[0] = reloj · ai[1] = (sin uso) · ai[2] = (sin uso) — el daño del proyectil es el de SUS letras
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.hostile = false;    // el portal NO muerde: muerden sus letras
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.timeLeft = (int)VIDA + 10;
        }

        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Projectile.velocity = Vector2.Zero;
                Latir(6);
                float reloj = Projectile.ai[0];
                for (int r = 0; r < RONDAS; r++)
                    if (reloj == PRIMERA + r * ENTRE) DispararElTrio();
                if (reloj >= VIDA) Projectile.Kill();
            }
            catch (Exception exRegistro)
            { Registro.Fallo("PortalRunico", exRegistro); }
        }

        private void DispararElTrio()
        {
            Player presa = Presa;
            if (presa == null) return;
            float baseAng = (presa.Center - Projectile.Center).ToRotation();
            int tipo = ModContent.ProjectileType<RunaDelSelloProyectil>();
            // v6.221 — cada trío lleva 5 · 5 · 6 letras cazadoras en su mismo arco (±0,24 rad)
            int letras = LetrasDelEstallido(3);
            for (int k = 0; k < letras; k++)
            {
                float ang = baseAng + (k - (letras - 1) * 0.5f) * (0.48f / (letras - 1));
                int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center + ang.ToRotationVector2() * 30f,
                    ang.ToRotationVector2() * 6.5f, tipo, Projectile.damage, 0f, Main.myPlayer, 0f, 6.5f, -0.030f);
                if (idx >= 0 && idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RunaDelSelloProyectil hijo)
                {
                    hijo.Jefe = Jefe;
                    hijo.Tinte = RunarioDelSello.TINTE_VIOLETA;
                    hijo.Alfabeto = RunarioDelSello.ALF_ABISMO;
                    hijo.Escala = 1.2f;
                    Main.projectile[idx].netUpdate = true;
                }
            }
        }

        protected override void Pintar(float tiempo)
        {
            float reloj = Reloj;
            float abre = RunarioDelSello.Suave01(reloj / 18f);                 // el portal se abre
            float cierra = MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f); // y se cierra al final
            float alfa = abre * cierra;
            if (alfa <= 0.02f) return;
            // EL RETRASO de la ronda: el aro late fuerte al disparar
            float chispa = 0f;
            for (int r = 0; r < RONDAS; r++)
                chispa = MathF.Max(chispa, 1f - MathHelper.Clamp(Math.Abs(reloj - (PRIMERA + r * ENTRE)) / 8f, 0f, 1f));
            Vector2 c = Projectile.Center - Main.screenPosition;
            int sem = Semilla;

            // EL POZO (la masa oscura del interior — un lote de masa propio dentro del pase de la familia)
            CerrarParaUnAjeno();
            EfectoDeBruma.BeginMass();
            try
            {
                EfectoDeBruma.Bocanilla(c, 44f * abre, LibreriaDeSombras.HumoNegro, sem, tiempo, 0.70f * alfa, 0.5f, Vector2.Zero);
            }
            catch (Exception exRegistro)
            { Registro.Fallo("PortalRunico.Masa", exRegistro); }
            finally { ReponerTrasUnAjeno(); }

            // LOS DOS AROS de runas (el exterior dorado al derecho · el interior violeta al revés)
            AbrirElLote();
            try
            {
                RunarioDelSello.CirculoDeRunas(c, 46f * abre, tiempo * (0.6f + chispa * 2.5f), 9, RunarioDelSello.ALF_ABISMO,
                    RunarioDelSello.TINTE_ORO, 1.05f, (0.75f + 0.25f * chispa) * alfa, sem, tiempo);
                RunarioDelSello.CirculoDeRunas(c, 30f * abre, -tiempo * 0.9f, 6, RunarioDelSello.ALF_VACIO,
                    RunarioDelSello.TINTE_VIOLETA, 0.8f, 0.65f * alfa, sem + 101, tiempo);
            }
            finally { CerrarElLote(); }
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  EL SELLO QUE ESTALLA — el círculo carmín que se cierra y revienta
    //  en letras radiales
    // ══════════════════════════════════════════════════════════════════════
    public class SelloDeRunasProyectil : ProyectilDelSello
    {
        private const float T_ESTALLIDO = 14f;
        private bool Estalla => Projectile.localAI[0] > 0f;
        private float Carga => Projectile.ai[1] > 0f ? Projectile.ai[1] : 44f;

        // ai[0] = reloj · ai[1] = la carga (ticks) · ai[2] = (sin uso) — el daño es el de sus letras
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.hostile = false;    // la carga NO muerde: muerden las letras del estallido
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.timeLeft = 200;
        }

        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Projectile.velocity = Vector2.Zero;
                Latir(6);
                if (Estalla)
                {
                    Projectile.localAI[0] += 1f;
                    if (Projectile.localAI[0] >= T_ESTALLIDO) Projectile.Kill();
                    return;
                }
                if (Projectile.ai[0] >= Carga) Detonar();
            }
            catch (Exception exRegistro)
            { Registro.Fallo("SelloDeRunas", exRegistro); }
        }

        private void Detonar()
        {
            if (Estalla) return;
            int daño = (int)(Projectile.damage * 0.9f);
            Projectile.localAI[0] = 1f;
            Projectile.damage = 0;
            int tipo = ModContent.ProjectileType<RunaDelSelloProyectil>();
            float base0 = VFXCore.Hash01(Projectile.whoAmI, 7, 3) * MathHelper.TwoPi;
            // v6.221 — el sello revienta en 15 · 18 · 20 letras (antes 10), alternando carmín y violeta
            int cuantos = LetrasDelEstallido(10);
            for (int k = 0; k < cuantos; k++)
            {
                bool violeta = k % 2 == 1;
                Vector2 dir = (base0 + k * MathHelper.TwoPi / cuantos).ToRotationVector2();
                float rap = violeta ? 7f : 9.5f;
                int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, dir * rap, tipo, daño, 0f,
                    Main.myPlayer, 0f, rap, violeta ? -0.016f : 0f);
                if (idx >= 0 && idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RunaDelSelloProyectil hijo)
                {
                    hijo.Jefe = Jefe;
                    hijo.Tinte = violeta ? RunarioDelSello.TINTE_VIOLETA : RunarioDelSello.TINTE_CARMIN;
                    hijo.Alfabeto = violeta ? RunarioDelSello.ALF_ABISMO : RunarioDelSello.ALF_SOLAR;
                    hijo.Escala = 1.1f;
                    Main.projectile[idx].netUpdate = true;
                }
            }
            Projectile.netUpdate = true;
        }

        protected override void Pintar(float tiempo)
        {
            Vector2 c = Projectile.Center - Main.screenPosition;
            int sem = Semilla;
            if (Estalla)
            {
                float fue = MathHelper.Clamp(Projectile.localAI[0] / T_ESTALLIDO, 0f, 1f);
                AbrirElLote();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, c, fue, 170f, LibreriaDeSigilos.CarminGigante, 0.9f * (1f - fue), sem, 9f);
                    LibreriaDeTormentas.ImpactFlash(Main.spriteBatch, c, 90f * (0.6f + fue), new Color(255, 205, 140), 0.8f * (1f - fue), tiempo * 2f);
                }
                finally { CerrarElLote(); }
                return;
            }
            float carga = Carga;
            float f = MathHelper.Clamp(Projectile.ai[0] / carga, 0f, 1f);
            float radio = MathHelper.Lerp(130f, 40f, RunarioDelSello.Suave01(f));
            float alfa = (0.35f + 0.65f * f) * (0.8f + 0.2f * MathF.Sin(tiempo * (6f + 20f * f)));
            AbrirElLote();
            try
            {
                // EL CÍRCULO CARMÍN que se cierra (las runas del sello, de pie, girando)
                RunarioDelSello.CirculoDeRunas(c, radio, tiempo * (0.8f + 3f * f), 10, RunarioDelSello.ALF_SOLAR,
                    RunarioDelSello.TINTE_CARMIN, 1.0f, alfa, sem, tiempo);
                // EL CORAZÓN del sello: la runa que crece hasta reventar
                Vector2[] grande = RunarioDelSello.Glifo(sem, -1, RunarioDelSello.ALF_ABISMO);
                RunarioDelSello.RunaBrillante(c, grande, 0.7f + 0.7f * f, LibreriaDeSigilos.CarminGigante, LibreriaDeSigilos.PuntaOro,
                    0.4f + 0.6f * f, tiempo * 0.6f, 1f);
            }
            finally { CerrarElLote(); }
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  EL HAZ CONCENTRADO — el filamento de vértices de la casa (nunca una
    //  línea) con runas de oro recorriéndolo
    // ══════════════════════════════════════════════════════════════════════
    public class HazDelSelloProyectil : ProyectilDelSello
    {
        /// <summary>El rumbo al nacer (rad).</summary>
        public float Angulo0;

        private static readonly Color VioletaHondo = new(76, 34, 120);
        private static readonly Color Violeta = new(134, 80, 206);
        private static readonly Color MoradoVivo = new(186, 118, 246);
        private static readonly Color Tinta = new(10, 5, 12);
        private static readonly Color Humo = new(28, 15, 40);

        // ai[0] = reloj · ai[1] = giro por tick (rad, con signo) · ai[2] = largo (px)
        private static readonly int[] UltimoGolpe = new int[Main.maxPlayers];

        /// <summary>v6.243 — el diagnóstico del haz también se
        /// reinicia (hallazgo A12): los golpes por jugador no cruzan
        /// de un mundo a otro.</summary>
        public static void ReiniciarGolpes()
        {
            System.Array.Clear(UltimoGolpe, 0, UltimoGolpe.Length);
        }
        /// <summary>v6.221 — el haz dibuja con primitivas de vértices y con tinta en mezcla alfa: conserva SU lote.</summary>
        protected override bool LotePropio => true;
        public override void SetStaticDefaults() { ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3200; }
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 2;       // el daño va por la LÍNEA del haz (abajo)
            Projectile.height = 2;
            Projectile.timeLeft = 1200;
        }
        private float Encendido => MathHelper.Clamp((Projectile.ai[0] - 18f) / 20f, 0f, 1f);
        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Latir(2);
                // LA ANCLA: la boca vive en el dios
                Projectile.Center = dios.Center;
                float ang = Angulo0 + Projectile.ai[1] * Projectile.ai[0];
                float encendido = Encendido;
                if (encendido <= 0f) return;
                Vector2 dir = ang.ToRotationVector2();
                float largo = Projectile.ai[2];
                long ahora = (long)Main.GameUpdateCount;
                // EL DAÑO DE LA LÍNEA (el patrón del haz de la casa): cada
                // jugador del segmento, con su propio compás de golpe
                for (int q = 0; q < Main.maxPlayers; q++)
                {
                    Player p = Main.player[q];
                    if (p == null || !p.active || p.dead) continue;
                    Vector2 rel = p.Center - Projectile.Center;
                    float proyeccion = Vector2.Dot(rel, dir);
                    if (proyeccion < 24f || proyeccion > largo) continue;
                    Vector2 punto = Projectile.Center + dir * proyeccion;
                    float ancho = 20f * encendido;
                    if (p.Center.DistanceSQ(punto) > ancho * ancho) continue;
                    if (ahora - UltimoGolpe[q] < 26L) continue;
                    UltimoGolpe[q] = (int)ahora;
                    int hacia = p.Center.X < Projectile.Center.X ? -1 : 1;
                    p.Hurt(PlayerDeathReason.ByProjectile(p.whoAmI, Projectile.whoAmI),
                        (int)(Projectile.damage * 0.45f), hacia, false, false, -1, false);
                }
            }
            catch (Exception exRegistro)
            { Registro.Fallo("HazDelSello", exRegistro); }
        }
        protected override void Pintar(float tiempo)
        {
            float ang = Angulo0 + Projectile.ai[1] * Reloj;
            float largo = Projectile.ai[2];
            float encendido = Encendido;
            float apagado = Projectile.timeLeft < 24f ? MathHelper.Clamp(Projectile.timeLeft / 24f, 0f, 1f) : 1f;
            float alfa = encendido * apagado;
            if (alfa <= 0.02f) return;
            Vector2 o = Main.screenPosition;
            Vector2 a = Projectile.Center - o;
            Vector2 dir = ang.ToRotationVector2();
            Vector2 b = a + dir * largo;
            Vector2 centro = (a + b) * 0.5f;
            var glow = VFXCore.SoftGlow;
            int sem = Projectile.whoAmI * 31 + 1;
            // LAS TRES FUNDAS (la técnica del haz de la casa) en NEGRO-VIOLETA:
            // la ancha violácea, la media morada y el corazón lavanda
            VFXCore.CerrarLoteSiAbierto();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                null, Main.GameViewMatrix.TransformationMatrix);
            try
            {
                if (glow != null)
                {
                    for (int capa = 0; capa < 3; capa++)
                    {
                        float ancho = capa == 0 ? 64f : capa == 1 ? 34f : 13f;
                        Color c = capa == 0 ? VioletaHondo : capa == 1 ? Violeta : MoradoVivo;
                        float f = capa == 0 ? 0.34f : capa == 1 ? 0.42f : 0.90f;
                        Main.spriteBatch.Draw(glow, centro, null, c * (f * alfa), ang,
                            glow.Size() * 0.5f, new Vector2(largo / glow.Width, ancho / glow.Height),
                            SpriteEffects.None, 0f);
                    }
                }
            }
            finally { VFXCore.CerrarLoteSiAbierto(); }

            // EL FILAMENTO DE VÉRTICES (el rayo concentrado de la casa: nunca
            // una línea) — y encima, el CORAZÓN DE TINTA: un hilo negro que
            // recorre el haz (el negro del dios dentro del morado)
            int nodos = 24;
            Vector2[] pts = new Vector2[nodos];
            int flick = (int)(tiempo * 60f) >> 1;
            for (int k = 0; k < nodos; k++)
            {
                float f = k / (float)(nodos - 1);
                float h1 = VFXCore.Hash01(sem, k, flick & 1023) - 0.5f;
                float h2 = VFXCore.Hash01(sem, k + 97, flick & 1023) - 0.5f;
                Vector2 ladoV = new(-dir.Y, dir.X);
                pts[k] = Vector2.Lerp(a, b, f) + ladoV * (h1 * 9f * (0.3f + 0.7f * f)) + dir * (h2 * 6f);
            }
            Efectos.Cintas.Filamento(pts, 16f, Violeta, MoradoVivo,
                alfa * 0.85f, AfiladoDeTormenta.Linear, sem, flick, suavizar: false, crackle: true);
            VFXCore.CerrarLoteSiAbierto();

            // v6.203 — LAS RUNAS QUE RECORREN EL HAZ (el rayo rúnico de la
            // casa, RayoRunicoProyectil): letras de oro de pie sobre el filamento
            AbrirElLote();
            try
            {
                int letras = Math.Max(3, (int)(largo / 170f));
                float marcha = (Reloj * 0.010f) % 1f;      // viajan de la boca hacia fuera
                for (int k = 0; k < letras; k++)
                {
                    float f = (k + marcha) / letras;
                    if (f <= 0.02f || f >= 0.995f) continue;
                    Vector2 p = Vector2.Lerp(a, b, f);
                    Vector2[] g = RunarioDelSello.Glifo(sem, k, RunarioDelSello.ALF_VACIO);
                    RunarioDelSello.RunaBrillante(p, g, 1.15f, LibreriaDeOrbitas.RunaDorada, LibreriaDeOrbitas.RunaDoradaTip,
                        0.70f * alfa * (1f - f * 0.55f), 0f, 1f);
                }
            }
            finally { CerrarElLote(); }
            VFXCore.CerrarLoteSiAbierto();

            // EL CORAZÓN DE TINTA + LA BOCA (la bruma negra en la mano del dios)
            VFXCore.Begin();
            VFXCore.Line(a, b, Tinta * (0.62f * alfa), 5f);
            VFXCore.Line(a + dir * 6f, a + dir * 46f, Humo * (0.75f * alfa), 34f);
            VFXCore.FlushAlpha();
        }
        public override void SendExtraAI(BinaryWriter writer) { base.SendExtraAI(writer); writer.Write(Angulo0); }
        public override void ReceiveExtraAI(BinaryReader reader) { base.ReceiveExtraAI(reader); Angulo0 = reader.ReadSingle(); }
    }

    // ═══════════════════════════════════════════════════
    //  EL SOL DEL JUICIO (v6.205) — el dios roba EL SOL DEL ARSENAL del
    //  grimorio (el del arma sellada: el disco de oro con SU corona de
    //  lazos) y lo hace LLOVER sobre la presa (A_JUICIO_SOLAR — la carta:
    //  «añadiendo tambien parte del arsenal del grimorio del eterno como
    //  son los soles»). Nace en lo alto sobre el FUTURO de la presa,
    //  cae vertical, telegrafía con su corona dibujándose y ESTRELLA al
    //  clavarse: la onda de choque dorada + el destello + las runas
    //  solares del rocío. El dibujo es EL SOL DE LA CASA: disco núcleo
    //  (blanco-dorado), la corona de lazos que gira lento y el halo que
    //  respira — 100% procedural, determinista (Semilla, cero Main.rand).
    // ═══════════════════════════════════════════════════
    public class SolDelJuicioProyectil : ProyectilDelSello
    {
        private bool Estrella => Projectile.localAI[0] > 0f;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 44;
            Projectile.height = 44;
            Projectile.timeLeft = 260;
        }

        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                if (Estrella)
                {
                    Projectile.velocity *= 0.86f;
                    Projectile.localAI[0] += 1f;
                    if (Projectile.localAI[0] >= 16f) Projectile.Kill();
                    return;
                }
                Latir(4);
                // LA CAÍDA: vertical y ganando peso (la gravedad del juicio)
                Projectile.velocity.Y = MathHelper.Clamp(Projectile.velocity.Y + 0.22f, 8f, 15.5f);
                Projectile.velocity.X *= 0.985f;
                // EL SUELO o el borde: ESTRELLA (Presa puede ser null — el
                // mundo basta)
                Player presa = Presa;
                float suelo = (presa != null ? presa.Center.Y : Projectile.Center.Y) + 480f;
                if (Projectile.Center.Y >= suelo ||
                    Collision.SolidCollision(Projectile.Center - new Vector2(10f, 10f), 20, 20) ||
                    EsBordeDelMundo())
                    Detonar();
            }
            catch (Exception exRegistro)
            { Registro.Fallo("SolDelJuicio", exRegistro); }
        }

        private void Detonar()
        {
            if (Estrella) return;
            Projectile.localAI[0] = 1f;
            int dañoRocío = (int)(Projectile.damage * 0.55f) + 1;
            Projectile.damage = 0;
            Projectile.hostile = false;         // el estallido es LUZ: el rocío muerde
            if (!Main.dedServ)
            {
                Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle(
                    "AethonMod/Content/Sounds/Sellado_EstrellaSol")
                { Volume = 0.85f, MaxInstances = 2 }, Projectile.Center);
                global::AethonMod.Content.VFX.Pantalla.Sacudir(5f, 0.4f, "Sellado-juicio-solar");
            }
            // EL ROCÍO DEL JUICIO: runas solares en abanico (v6.221: 14 · 16 · 18 — antes 9)
            if (LlevaElReloj)
            {
                int tipo = ModContent.ProjectileType<RunaDelSelloProyectil>();
                float base0 = VFXCore.Hash01(Projectile.whoAmI, 7, 21) * MathHelper.TwoPi;
                int cuantos = LetrasDelEstallido(9);
                for (int k = 0; k < cuantos; k++)
                {
                    Vector2 dir = (base0 + k * MathHelper.TwoPi / cuantos).ToRotationVector2();
                    float rap = k % 3 == 0 ? 8f : 5.5f;
                    int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(),
                        Projectile.Center, dir * rap, tipo, dañoRocío, 0f,
                        Main.myPlayer, 0f, rap, 0f);
                    if (idx >= 0 && idx < Main.maxProjectiles &&
                        Main.projectile[idx].ModProjectile is RunaDelSelloProyectil hijo)
                    {
                        hijo.Jefe = Jefe;
                        hijo.Tinte = RunarioDelSello.TINTE_ORO;
                        hijo.Alfabeto = RunarioDelSello.ALF_SOLAR;
                        hijo.Escala = 0.95f;
                        Main.projectile[idx].netUpdate = true;
                    }
                }
            }
            Projectile.netUpdate = true;
        }

        protected override void Pintar(float tiempo)
        {
            Vector2 c = Projectile.Center - Main.screenPosition;
            int sem = Semilla;
            float apagado = Apagado;
            if (apagado <= 0.02f) return;
            float reloj = Reloj;

            if (Estrella)
            {
                // EL ESTRELLAMIENTO: la onda dorada + el destello + el rocío
                float f = MathHelper.Clamp(Projectile.localAI[0] / 16f, 0f, 1f);
                AbrirElLote();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, c, f, 300f, new Color(255, 195, 85),
                        0.95f * (1f - f * 0.6f), sem, 11f, CaidaDeOnda.Quadratic, true);
                    LibreriaDeLumen.Flare(Main.spriteBatch, c, 170f * (0.5f + f), new Color(255, 250, 235),
                        0.9f * (1f - f), tiempo * 3f);
                    LibreriaDeLumen.Bloom(Main.spriteBatch, c, 130f * (0.6f + f * 0.5f), new Color(255, 210, 120),
                        0.8f * (1f - f));
                }
                finally { CerrarElLote(); }
                return;
            }

            // EL SOL DE LA CASA (el del arma, en hostil): el disco núcleo,
            // la CORONA DE LAZOS que gira lento y el halo que respira.
            float giro = tiempo * 0.35f + reloj * 0.004f;
            float latido = 0.92f + 0.08f * MathF.Sin(tiempo * 2.4f + sem);
            AbrirElLote();
            try
            {
                // el halo que respira
                LibreriaDeLumen.Bloom(Main.spriteBatch, c, 150f * latido, new Color(255, 200, 95), 0.55f * apagado);
                // LA CORONA DE LAZOS: 9 puntas de sol (larga-corta alternadas)
                for (int k = 0; k < 9; k++)
                {
                    float ang = giro + k * MathHelper.TwoPi / 9f;
                    bool larga = k % 2 == 0;
                    float len = larga ? 46f : 30f;
                    Vector2 punta = c + ang.ToRotationVector2() * (26f + len * latido);
                    LibreriaDeLumen.Lance(Main.spriteBatch, c + ang.ToRotationVector2() * 26f,
                        ang.ToRotationVector2(), len * latido, 1.4f,
                        larga ? new Color(255, 215, 130) : new Color(255, 235, 180), 0.75f * apagado);
                    LibreriaDeLumen.Bloom(Main.spriteBatch, punta, 22f, new Color(255, 225, 150), 0.5f * apagado);
                }
                // EL DISCO: núcleo blanco-dorado (el corazón del juicio)
                LibreriaDeLumen.Bloom(Main.spriteBatch, c, 74f * latido, new Color(255, 240, 205), 0.95f * apagado, 4);
                LibreriaDeLumen.Flare(Main.spriteBatch, c, 60f * latido, new Color(255, 250, 235), 0.65f * apagado, giro * 0.5f);
            }
            finally { CerrarElLote(); }
            // LA LUZ del mundo (el sol alumbra de verdad mientras cae)
            if (!Main.dedServ && reloj % 3f < 1f)
                Lighting.AddLight(Projectile.Center, new Vector3(0.85f, 0.62f, 0.25f) * 1.4f);
        }
    }
}
