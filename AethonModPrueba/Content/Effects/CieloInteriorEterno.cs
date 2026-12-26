using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Effects.Bruma;

namespace AethonModPrueba.Content.Effects
{
    // ======================================================================
    //  CieloInteriorEterno — v6.118 — EL CIELO DEL CUERPO DEL DIOS.
    //
    //  LA LETRA (el rework del mundo interior): «el fondo del mundo debe
    //  ser un mundo de tentaculos por capas y oscuridad por capas, ademas
    //  de brumas y particulas» + el cuestionario: 3 CAPAS (lejos
    //  siluetas casi negras · medio con ojos que te siguen · cerca
    //  verlet enormes), piel NUEVA («Piel del Eterno» — la de la Forja,
    //  violeta-negro con vetas DORADAS), sol eclipse «EN CAPAS» (el
    //  disco negro vive arriba, abrazado por las capas y las brumas), el
    //  OJO COLOSAL FUERA (los ojos de los tentáculos lo reemplazan —
    //  TODOS te miran), brumas «TODAS» (paralaje + volutas) y polvo
    //  estelar denso en las capas lejanas.
    //
    //  EL VEHÍCULO: el CustomSky de la casa (el hallazgo R59-a de
    //  ColaSierpeSky — SkyManager.DrawToDepth pinta ENTRE LAS CAPAS del
    //  paisaje: el tentáculo queda DETRÁS de las montañas del propio
    //  interior, DELANTE del cielo). El contrato del lote del cielo de
    //  jefe: End del lote de vanilla → lotes propios con LA MATRIZ del
    //  fondo → devolver el lote del fondo ABIERTO (sonda de la casa en
    //  cada cierre). LA BRUMA DEL ASTRO vive en el postfix de
    //  DrawSunAndMoon (la posición EXACTA de vanilla — la misma
    //  matemática de AmbienteOleadaSistema) para abrazar el disco del
    //  eclipse.
    //
    //  LA VIDA: la Piel del Eterno FLUYE por las tiras (bandas de V con
    //  uvFlujo — la textura es periódica), los cercanos son VERLET
    //  (LibreriaDeSombras.ColumnaViva — inercia y overshoot de verdad), TODOS
    //  los ojos siguen al jugador (OjoAbismo, giro ±0.35 rad, parpadeo
    //  por escala Y) y TODO el cielo respira con EL LATIDO DEL CORAZÓN
    //  de amatista (SubmundoGrimorio.PulsoCorazon — el balanceo y los
    //  brillos se hinchan a cada golpe, ~5 s).
    //
    //  v6.120 — LAS CAPAS EN LOOP (la letra: «el fondo deben ser capas
    //  de tentaculos en loop y al menos 3 capas»): las TRES capas de
    //  tentáculos son ahora BANDAS PERIÓDICAS — cada capa tiene su
    //  PERIODO propio en píxeos (lejos 900 · medio 760 · cerca 640) y
    //  SUS tentáculos por periodo (4 · 3 · 2), dibujados en
    //  REPETICIONES que envuelven la pantalla por MÓDULO del paralaje:
    //  camines donde camines por el llano de obsidiana, el cuerpo del
    //  dios SE REPITE idéntico sin costura — el fondo es un LOOP de
    //  verdad (el mundo interior de una entidad cósmica NO TIENE BORDE:
    //  su interior te envuelve entero, siempre).
    //
    //  v6.236 — EL LOOP MURIÓ (la carta: «debes eliminar casi todas las
    //  sombras de la página que están en el fondo del mundo interior en
    //  el mapa, solo deja un máximo de 11»): repetir la población por
    //  periodos llenaba el cielo de más de 150 sombras. Las tres capas
    //  siguen (lejos · medio · cerca) pero cada sombra nace UNA sola
    //  vez, en su franja del ancho de la pantalla: en pantalla hay
    //  EXACTAMENTE la población del despertar — de 1 a 11.
    // ======================================================================
    public class CieloInteriorEterno : CustomSky
    {
        /// <summary>La banda de profundidad del paisaje (la de las montañas).</summary>
        private const float Profundidad = 6.5f;

        private float _alpha = 0f;
        private bool _activo = false;
        private bool _pintadoEsteFrame = false;

        /// <summary>Bandera de descarga (la casa: el cielo muerto jamás toca ModContent).</summary>
        public static bool Descargado = false;

        // === LAS TEXTURAS (lazy, null-safe ante recargas calientes) ===
        // (v6.251 — LA PIEL DEL ETERNO MURIÓ AQUÍ: el telón ya no viste sus
        //  sombras con la piel violeta de vetas doradas — son la masa de
        //  página del arma (VFXCore.Carne, horneada por la librería) y sólo
        //  queda la chispa de las motas de tinta.)
        private static Texture2D _chispa;        // SparkleStar (las motas de tinta)
        private static bool _texturasProbadas;

        // v6.236 — LA POBLACIÓN YA NO SE REPITE: cada sombra del telón vive en
        // SU franja del ancho de la pantalla (SitioDeLaSombra) — una sola vez.
        // Hasta la v6.235 cada capa repetía su población por PERIODO a lo ancho
        // del cielo (un periodo de 900, 760 y 640 px): en un monitor de 1920 px
        // las 30 del despertar 120 eran más de 150 sombras en pantalla.
        private static readonly int[] SemillaLejos = { 7101, 7109, 7117, 7127, 7139, 7149, 7161 };
        private static readonly int[] SemillaMedio = { 7203, 7217, 7233, 7249 };
        private static readonly int[] SemillaCerca = { 7307, 7331, 7353 };

        /// <summary>EL TECHO DEL TELÓN. Hasta la v6.236 era la población misma
        /// (once: «solo deja un máximo de 11»). v6.237 — la población la
        /// mandan los JEFES DEVORADOS y el DESPERTAR (SombrasDelDespertar);
        /// esta constante queda como techo de seguridad — el número de la
        /// casa desde la v6.205 — para que el paisaje no crezca sin fin en
        /// manos de quien ha devorado a muchos jefes.</summary>
        internal const int MAXIMO_DE_SOMBRAS = 33;

        /// <summary>v6.237 — UNA SOMBRA POR CADA 20 NIVELES DE DESPERTAR (la
        /// carta: «eso se le suma 1 sombra de la página por cada 20 niveles
        /// de despertar siendo un total de 6 sombras de la página de fondo
        /// en el paisaje del mundo interior con despertar 120»).</summary>
        internal const int CADA_DESPERTAR_SALE_UNA_SOMBRA = 20;

        /// <summary>v6.237 — LA POBLACIÓN DEL TELÓN: LOS JEFES DEVORADOS MÁS
        /// EL DESPERTAR (la carta: «hagamos que cada sombra que aparezca
        /// represente a un jefe que el jugador a derrotado y el grimorio a
        /// devorado y eso se le suma 1 sombra de la página por cada 20
        /// niveles de despertar»). UNA sombra por cada jefe devorado (cada
        /// tipo cuenta una vez) y UNA por cada 20 niveles de despertar
        /// completos: con el despertar 120 y ningún jefe devorado salen
        /// SEIS; con el 120 y cuatro jefes devorados, diez. Nunca baja de
        /// una (la promesa de la v6.205: en el despertar 0 el paisaje tiene
        /// su sombra) ni sube del techo <see cref="MAXIMO_DE_SOMBRAS"/>.
        /// Función pura: el arnés la comprueba peldaño a peldaño.</summary>
        internal static int SombrasDelDespertar(int despertar, int jefesDevorados)
        {
            int delDespertar = Math.Clamp(despertar, 0, 120) / CADA_DESPERTAR_SALE_UNA_SOMBRA;
            int n = Math.Max(0, jefesDevorados) + delDespertar;
            return Math.Clamp(n, 1, MAXIMO_DE_SOMBRAS);
        }

        /// <summary>v6.250 — LA REGLA DEL MENÚ: UNA SOMBRA POR CADA 10 NIVELES
        /// DE DESPERTAR (la letra: «a mayor nivel de despertar del grimorio
        /// del eterno del jugador la pantalla del menú y fondo del mismo
        /// cambian … aquí sí sería 1 sombra de la página por cada 10 niveles
        /// de despertar»). El mundo interior conserva su regla de siempre
        /// (<see cref="SombrasDelDespertar"/>: una por cada 20).</summary>
        internal const int CADA_DESPERTAR_DEL_MENU_SALE_UNA_SOMBRA = 10;

        /// <summary>v6.250 — LA POBLACIÓN DEL TELÓN EN EL MENÚ: UNA sombra por
        /// cada jefe devorado (cada tipo cuenta una vez) y UNA por cada 10
        /// niveles de despertar completos: con el despertar 120 y ningún jefe
        /// devorado salen DOCE; con el 120 y cuatro jefes devorados,
        /// dieciséis. Nunca baja de una (el paisaje del despertar 0 tiene su
        /// sombra, igual que en el mundo interior) ni sube del techo
        /// <see cref="MAXIMO_DE_SOMBRAS"/>: con 120 y 21 jefes devorados o
        /// más, treinta y tres. Función pura: el arnés la comprueba peldaño
        /// a peldaño.</summary>
        internal static int SombrasDelMenu(int despertar, int jefesDevorados)
        {
            int delDespertar = Math.Clamp(despertar, 0, 120) / CADA_DESPERTAR_DEL_MENU_SALE_UNA_SOMBRA;
            int n = Math.Max(0, jefesDevorados) + delDespertar;
            return Math.Clamp(n, 1, MAXIMO_DE_SOMBRAS);
        }

        /// <summary>Los jefes que el grimorio del jugador local ha devorado
        /// (los tipos canónicos, cada uno UNA vez, en el orden de la
        /// cena). Lista vacía si no hay jugador o hay cualquier fallo.</summary>
        private static int[] JefesDevoradosDelJugador()
        {
            try
            {
                Player jugador = Main.LocalPlayer;
                if (jugador == null || !jugador.active) return Array.Empty<int>();
                var sp = jugador.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorDeFragmentos>();
                if (sp?.JefesDevorados == null) return Array.Empty<int>();
                return sp.JefesDevorados.Distinct().ToArray();
            }
            catch { return Array.Empty<int>(); }
        }

        /// <summary>EL REPARTO EN CAPAS: la población total se parte entre las
        /// tres capas del telón con la forma de la casa — lejos la manada,
        /// medio el corte, cerca los titanes. v6.236 — la proporción 50 % ·
        /// 30 % · 20 % redondeada; v6.237 — la MISMA proporción como regla
        /// (seis · tres · dos para once, la tabla de la v6.236) para
        /// cualquier población. Las tres capas suman EXACTAMENTE la población
        /// en cada nivel. La jerarquía es LEJOS → MEDIO → CERCA (la manada
        /// nace primero; los titanes de cerca son el premio del despertar
        /// alto).</summary>
        private static int CapaDeSombras(string capa, int total)
        {
            int n = Math.Clamp(total, 1, MAXIMO_DE_SOMBRAS);
            // once partes: seis para el lejos, tres para el medio, dos para el cerca
            int lejos = (int)MathF.Round(n * 6f / 11f);
            int medio = (int)MathF.Round(n * 3f / 11f);
            int cerca = Math.Max(0, n - lejos - medio);
            return capa == "lejos" ? lejos : (capa == "medio" ? medio : cerca);
        }

        /// <summary>Lee la población del jugador local: los jefes devorados,
        /// el despertar y el reparto por capas. Con cualquier fallo, la
        /// población mínima (una sombra en el lejos).</summary>
        private static PoblacionDelTelon LeerLaPoblacion()
        {
            try
            {
                int[] jefes = JefesDevoradosDelJugador();
                int despertar = global::AethonModPrueba.Content.Systems.DespertarGrimorio.NivelDe(Main.LocalPlayer);
                return RepartirLaPoblacion(SombrasDelDespertar(despertar, jefes.Length), jefes);
            }
            catch { return RepartirLaPoblacion(1, Array.Empty<int>()); }
        }

        /// <summary>v6.237 — LA SEMILLA DE CADA SOMBRA DEL TELÓN. Las sombras
        /// se cuentan de CERCA a LEJOS (las de cerca, luego las del medio,
        /// luego las del lejos) y las primeras — tantas como jefes ha
        /// devorado el grimorio — REPRESENTAN a cada jefe devorado: nacen de
        /// la semilla de SU tipo, así cada jefe devorado tiene siempre su
        /// propia silueta, y son los titanes más cercanos del paisaje. Las
        /// demás (las del despertar) nacen de las semillas de la casa de
        /// siempre. `capa`: 0 lejos · 1 medio · 2 cerca; `antes`: cuántas
        /// sombras vivían en las capas más cercanas; `k`: el sitio dentro
        /// de la capa.</summary>
        private static int SemillaDelTelon(int capa, int k, int antes, int[] jefes)
        {
            int ordinal = antes + k;
            if (jefes != null && ordinal < jefes.Length)
                return 100003 + jefes[ordinal] * 7919 + capa * 131;
            int[] casa = capa == 0 ? SemillaLejos : capa == 1 ? SemillaMedio : SemillaCerca;
            if (k < casa.Length) return casa[k];
            // si el cupo de la capa crece por encima de sus semillas, nacen de semillas derivadas
            return capa == 0 ? 9400 + k * 37 + (int)(VFXCore.Hash01(k, 1, 941) * 91f)
                : capa == 1 ? 9500 + k * 41 + (int)(VFXCore.Hash01(k, 1, 951) * 97f)
                : 9600 + k * 43 + (int)(VFXCore.Hash01(k, 1, 961) * 89f);
        }

        /// <summary>v6.236 — EL SITIO DE CADA SOMBRA EN EL TELÓN: el ancho de
        /// la pantalla se parte en tantas franjas como sombras tiene la capa
        /// y la sombra «k» nace en la SUYA — en el 25 %–75 % de la franja,
        /// según su azar de siempre. Ninguna se sale de la pantalla y ninguna
        /// se pisa con otra: once sombras a lo sumo, cada una en su sitio.</summary>
        private static float SitioDeLaSombra(int k, int cupo, float azar)
            => (k + 0.25f + 0.5f * azar) / MathF.Max(1, cupo);

        /// <summary>v6.236 — LA DERIVA DEL TELÓN: las sombras ya no dan la
        /// vuelta al cielo en bucle; se mecen despacio con la cámara (un seno
        /// acotado a ±26 px: la paralaje vive, la sombra nunca abandona su
        /// franja).</summary>
        private static float DerivaDelTelon(float camX, int k)
            => MathF.Sin(camX * 0.0009f + k * 1.7f) * 26f;

        // ==================================================================
        //  v6.238 — EL RELOJ DE LA BRUMA Y LAS POSTALES (la carta: «toda la
        //  bruma de fondo en el mundo interior tiene que dejar de moverse, en
        //  el momento de un combate toda la bruma del fondo del paisaje del
        //  mundo interior debe congelarse, esto para mejorar el rendimiento»).
        //
        //  TRES PIEZAS:
        //   1. EL RELOJ DE LA BRUMA (RelojDeLaBruma). La bruma del paisaje —
        //      las bandas de paralaje, el abrazo del sol, las volutas, las
        //      bocanillas de las puntas, el velo y las brumas del mundo — ya
        //      no lee el reloj del mundo: lee EL SUYO, que anda junto al del
        //      mundo mientras no hay combate y se DETIENE mientras lo hay
        //      (HayCombate). Al terminar el combate retoma desde donde se
        //      quedó: ni al congelarse ni al descongelarse da un salto.
        //      Los tentáculos, los recuerdos del libro y las motas de tinta
        //      no son bruma: siguen vivos.
        //   2. LAS POSTALES. La bruma quieta se dibuja UNA sola vez en dos
        //      render objetivos (las bandas de paralaje, que es la bruma más
        //      cara de todo el mod, y el velo) y desde entonces el paisaje
        //      solo pega la postal: una copia de pantalla por fotograma en
        //      lugar de decenas de pantallas de humo tapándose unas a otras.
        //      El resultado es el mismo, píxel a píxel: el humo de la casa es
        //      alfa premultiplicado «encima de», y esa operación se puede
        //      agrupar sin cambiar el resultado (la postal guarda el humo
        //      compuesto sobre transparente y al pegarlo compone lo mismo
        //      sobre el paisaje). Las postales se hornean FUERA del dibujo,
        //      una vez por tick a lo sumo y solo si ningún destino ajeno
        //      está tomado; si algo falla se sueltan, la bruma se dibuja en
        //      vivo (quieta) y se vuelve a intentar cinco segundos después.
        //   3. EL VIENTO. La deriva de la banda media lleva su propia cuenta
        //      (FaseDeLaDeriva) y el viento que lee la bruma mientras está
        //      congelada es el suyo (EfectoDeBruma.VientoCongelado).
        // ==================================================================

        /// <summary>¿Hay combate? Un tick sí y otro también: lo decide
        /// <see cref="HayCombate"/> desde PostUpdateWorld. Mientras lo haya,
        /// la bruma del paisaje no se mueve.</summary>
        internal static bool BrumaCongelada { get; private set; }

        /// <summary>EL RELOJ DE LA BRUMA (segundos de juego). Hasta la
        /// primera pisada vale el del mundo.</summary>
        internal static float RelojDeLaBruma => _relojNacio ? _reloj : Main.GlobalTimeWrappedHourly;

        /// <summary>El viento del mundo en el instante en que se congeló la
        /// bruma (el que ella lee mientras dura el combate).</summary>
        internal static float VientoDeLaBruma { get; private set; }

        /// <summary>EL LATIDO DEL VELO: en combate, el del instante en que
        /// se congeló (la oscuridad del velo deja de engordar y de
        /// adelgazar); fuera de combate, el del corazón.</summary>
        internal static float LatidoDeLaBruma => BrumaCongelada ? _latidoCongelado : SubmundoGrimorio.PulsoCorazon;

        /// <summary>LA DERIVA de la banda media (px): fuera de combate es la
        /// de siempre (viento total × tiempo × un tercio, menos el ajuste que
        /// evita el salto al descongelarse) y en combate queda clavada.</summary>
        internal static float FaseDeLaDeriva { get; private set; }

        /// <summary>La opacidad del cielo con la que deben hornearse las
        /// postales (si el cielo se apaga, la postal ya no vale).</summary>
        internal static float AlfaDelPaisaje { get; private set; }

        /// <summary>Radio (px) alrededor del jugador dentro del cual un
        /// enemigo vivo es un combate.</summary>
        internal const float RadioDeCombate = 3000f;

        /// <summary>Los vientos de las dos bandas de paralaje del paisaje
        /// (los de siempre: la capa 0 a 11 px/s y la capa 1 a 19).</summary>
        private static readonly float[] VientoDeLaBanda = { 11f, 19f };

        private static float _reloj;
        private static float _latidoCongelado;
        private static float _saltoDeLaDeriva;
        private static float _relojAnterior;
        private static bool _relojNacio;
        private static ulong _tickDelReloj = ulong.MaxValue;

        /// <summary>EL CORAZÓN DE LA BRUMA, UNA VEZ POR TICK: mira si hay
        /// combate y, si no lo hay, hace andar el reloj de la bruma junto al
        /// del mundo (por el tiempo de juego transcurrido; el reloj del mundo
        /// da la vuelta cada hora y aquí no importa). En combate no toca
        /// nada: el reloj, el viento, la deriva y el latido se quedan donde
        /// estaban.</summary>
        internal static void PisarElReloj(bool combate, float tiempo, float viento, float latido, float alfaDelCielo)
        {
            ulong tick = Main.GameUpdateCount;
            if (_relojNacio && tick == _tickDelReloj) return;   // dos llamadas en un tick: manda la primera
            _tickDelReloj = tick;

            // El tiempo de juego transcurrido desde la pisada anterior.
            float delta = 0f;
            if (_relojNacio)
            {
                delta = tiempo - _relojAnterior;
                if (delta < -1800f) delta += 3600f;             // el reloj del mundo dio la vuelta
                if (delta < 0f || delta > 60f) delta = 0f;      // un salto raro (una carga): no se recupera
            }
            _relojAnterior = tiempo;
            AlfaDelPaisaje = alfaDelCielo;

            if (!_relojNacio)
            {
                // EL NACIMIENTO: la bruma arranca con el reloj, el viento y la deriva de siempre.
                _relojNacio = true;
                _reloj = tiempo;
                VientoDeLaBruma = viento;
                _latidoCongelado = latido;
                FaseDeLaDeriva = DerivaViva(tiempo, viento);
                _saltoDeLaDeriva = 0f;
            }
            else if (combate)
            {
                if (!BrumaCongelada) _latidoCongelado = latido;   // EL COMBATE EMPIEZA: se congela este instante
            }
            else
            {
                if (BrumaCongelada)
                {
                    // EL COMBATE ACABA: la deriva de siempre se reajusta para
                    // arrancar exactamente donde se quedó (ningún salto).
                    _saltoDeLaDeriva = DerivaViva(tiempo, viento) - FaseDeLaDeriva;
                }
                _reloj += delta;
                if (_reloj >= 3600f) _reloj -= 3600f;
                VientoDeLaBruma = viento;
                FaseDeLaDeriva = DerivaViva(tiempo, viento) - _saltoDeLaDeriva;
            }
            BrumaCongelada = combate;
        }

        /// <summary>La deriva de siempre de la banda media: viento total (el
        /// suyo más el del mundo por cinco) × tiempo × el paralaje de su
        /// capa (la banda media se mueve a un tercio).</summary>
        private static float DerivaViva(float tiempo, float viento)
            => (VientoDeLaBanda[1] + viento * 5f) * tiempo * (1f / 3f);

        /// <summary>¿HAY COMBATE? Algún enemigo vivo (no amistoso, y de los
        /// que cuentan) a menos de <see cref="RadioDeCombate"/> px de este
        /// jugador. En el mundo interior los jefes y las fieras del festín
        /// son los únicos enemigos que hay.</summary>
        internal static bool HayCombate(Player jugador)
        {
            if (jugador == null || !jugador.active) return false;
            Vector2 centro = jugador.Center;
            float alcance2 = RadioDeCombate * RadioDeCombate;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || n.life <= 0 || n.friendly || n.dontCountMe) continue;
                if (Vector2.DistanceSquared(n.Center, centro) <= alcance2) return true;
            }
            return false;
        }

        /// <summary>El reloj vuelve a nacer (otro mundo, otra partida).</summary>
        internal static void ReiniciarElReloj()
        {
            _relojNacio = false;
            _reloj = 0f;
            _saltoDeLaDeriva = 0f;
            FaseDeLaDeriva = 0f;
            BrumaCongelada = false;
        }

        // ── LAS POSTALES ────────────────────────────────────────────────

        /// <summary>EL TAMAÑO DE LA POSTAL: en pantallas de hasta 1080p mide
        /// lo mismo que la pantalla; en las más grandes se reduce (2K a
        /// 0,79; 4K a 0,53) para que nunca pese más que una pantalla de
        /// 1080p — es niebla: al ampliarse no se nota.</summary>
        internal static float EscalaDeLaPostal(int ancho, int alto)
        {
            if (ancho <= 0 || alto <= 0) return 1f;
            return Math.Min(1f, MathF.Sqrt(2300000f / (ancho * (float)alto)));
        }

        /// <summary>LA CLAVE de las postales: todo lo que la bruma quieta
        /// dibuja. Si una sola pieza cambia (el tamaño de la ventana, el
        /// latido, la opacidad del cielo…), la postal ya no vale y se
        /// hornea otra.</summary>
        internal readonly struct ClaveDeLaPostal : IEquatable<ClaveDeLaPostal>
        {
            public readonly int Ancho, Alto;
            public readonly float Escala, Reloj, Viento, Deriva, Alfa, Latido;
            public readonly bool Volteado;

            internal ClaveDeLaPostal(int ancho, int alto, float escala, float reloj, float viento,
                float deriva, float alfa, float latido, bool volteado)
            {
                Ancho = ancho;
                Alto = alto;
                Escala = escala;
                Reloj = reloj;
                Viento = viento;
                Deriva = deriva;
                Alfa = alfa;
                Latido = latido;
                Volteado = volteado;
            }

            public bool Equals(ClaveDeLaPostal otra)
                => Ancho == otra.Ancho && Alto == otra.Alto && Escala == otra.Escala
                    && Reloj == otra.Reloj && Viento == otra.Viento && Deriva == otra.Deriva
                    && Alfa == otra.Alfa && Latido == otra.Latido && Volteado == otra.Volteado;

            public override bool Equals(object objeto) => objeto is ClaveDeLaPostal otra && Equals(otra);

            public override int GetHashCode() => Ancho * 397 ^ Alto;
        }

        /// <summary>La clave de este instante.</summary>
        internal static ClaveDeLaPostal ClaveDeLaPostalDeAhora(int ancho, int alto)
            => new ClaveDeLaPostal(ancho, alto, EscalaDeLaPostal(ancho, alto), RelojDeLaBruma,
                VientoDeLaBruma, FaseDeLaDeriva, AlfaDelPaisaje, LatidoDeLaBruma,
                Main.BackgroundViewMatrix.Effects.HasFlag(SpriteEffects.FlipVertically));

        // Declarados como CAMPOS ESTÁTICOS de tipo GraphicsResource a
        // propósito: el barrido de descarga de AethonModPrueba los soltará solo
        // cuando el mod se descargue (el patrón de la casa).
        private static RenderTarget2D _postalDeLasBandas;
        private static RenderTarget2D _postalDelVelo;
        private static ClaveDeLaPostal _claveHorneada;
        private static bool _postalesListas;
        private static ulong _noHornearHasta;

        private static bool LaPostalEstaAlDia
            => BrumaCongelada && _postalesListas && _postalDeLasBandas != null && _postalDelVelo != null
                && !_postalDeLasBandas.IsDisposed && !_postalDelVelo.IsDisposed
                && ClaveDeLaPostalDeAhora(Main.screenWidth, Main.screenHeight).Equals(_claveHorneada);

        /// <summary>La postal de las bandas de paralaje, si es la de ESTE
        /// instante; si no, null (y el paisaje dibuja la bruma en vivo).</summary>
        internal static Texture2D PostalDeLasBandas => LaPostalEstaAlDia ? _postalDeLasBandas : null;

        /// <summary>La postal de la bruma del velo, si es la de ESTE
        /// instante; si no, null (y el velo dibuja la bruma en vivo).</summary>
        internal static Texture2D PostalDelVelo => LaPostalEstaAlDia ? _postalDelVelo : null;

        /// <summary>LAS BANDAS DE PARALAJE del paisaje (las dos de siempre:
        /// capa 0 y capa 1, entre lo lejano y lo medio). Las dibuja igual el
        /// paisaje en vivo y la cocina de postales; leen el reloj de la bruma
        /// y su deriva.</summary>
        private static void PintarLasBandas(float w, float h, float a)
        {
            Rectangle area = new Rectangle(-260, -160, (int)w + 520, (int)h + 320);
            float tb = RelojDeLaBruma;
            EfectoDeBruma.MistBand(area, new Color(64, 42, 96), 5501, tb,
                wind: VientoDeLaBanda[0], layer: 0, alpha: 0.13f * a, deriva: 0f);
            EfectoDeBruma.MistBand(area, new Color(52, 32, 84), 5507, tb,
                wind: VientoDeLaBanda[1], layer: 1, alpha: 0.11f * a, deriva: FaseDeLaDeriva);
        }

        /// <summary>LA MATRIZ DEL PAISAJE: la reconstrucción EXACTA del lote
        /// del fondo (la misma cuenta de PintarElCuerpo).</summary>
        private static Matrix MatrizDelPaisaje()
        {
            Matrix m = Main.BackgroundViewMatrix.TransformationMatrix;
            m.Translation -= Main.BackgroundViewMatrix.ZoomMatrix.Translation *
                new Vector3(1f,
                    Main.BackgroundViewMatrix.Effects.HasFlag(SpriteEffects.FlipVertically) ? -1f : 1f,
                    1f);
            return m;
        }

        /// <summary>LA COCINA DE LAS POSTALES: dibuja las bandas y la bruma
        /// del velo en sus render objetivos. Corre FUERA del dibujo (una vez
        /// por tick, desde PostUpdateWorld), solo con la bruma congelada y
        /// solo si el destino libre es el back buffer (si algún otro pase
        /// tiene tomado un destino ajeno no se toca nada: la bruma se dibuja
        /// en vivo). Devuelve true si las postales quedaron al día.</summary>
        internal static bool HornearLasPostales()
        {
            if (Main.dedServ || Main.gameMenu || !SubmundoGrimorio.Aqui || !BrumaCongelada) return false;
            if (AlfaDelPaisaje <= 0.01f) return false;
            if (Main.GameUpdateCount < _noHornearHasta) return false;   // un fallo reciente: cinco segundos en vivo
            GraphicsDevice gd = Main.graphics?.GraphicsDevice;
            if (gd == null || gd.IsDisposed) return false;
            int ancho = Main.screenWidth, alto = Main.screenHeight;
            if (ancho <= 0 || alto <= 0) return false;
            ClaveDeLaPostal clave = ClaveDeLaPostalDeAhora(ancho, alto);
            if (_postalesListas && clave.Equals(_claveHorneada)
                && _postalDeLasBandas != null && _postalDelVelo != null
                && !_postalDeLasBandas.IsDisposed && !_postalDelVelo.IsDisposed) return true;

            // SOLO CON EL DESTINO LIBRE: si hay un destino ajeno tomado, o un
            // lote abierto, no se hornea (la bruma de hoy se dibuja en vivo).
            RenderTargetBinding[] previos = gd.GetRenderTargets();
            if ((previos != null && previos.Length != 0) || VFXCore.LoteAbierto) return false;

            float escala = clave.Escala;
            int an = Math.Max(1, (int)(ancho * escala)), al = Math.Max(1, (int)(alto * escala));
            try
            {
                _postalDeLasBandas = AsegurarPostal(gd, _postalDeLasBandas, an, al);
                _postalDelVelo = AsegurarPostal(gd, _postalDelVelo, an, al);
                EfectoDeBruma.VientoCongelado = VientoDeLaBruma;

                // (1) LAS BANDAS, con la matriz del paisaje
                gd.SetRenderTarget(_postalDeLasBandas);
                gd.Clear(Color.Transparent);
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Matrix.CreateScale(escala) * MatrizDelPaisaje());
                try { PintarLasBandas(ancho, alto, AlfaDelPaisaje); }
                finally { VFXCore.CerrarLoteSiAbierto(); }

                // (2) LA BRUMA DEL VELO, en píxeles de pantalla
                gd.SetRenderTarget(_postalDelVelo);
                gd.Clear(Color.Transparent);
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Matrix.CreateScale(escala));
                try { SubmundoGrimorio.DibujarLaBrumaDelVelo(RelojDeLaBruma, LatidoDeLaBruma); }
                finally { VFXCore.CerrarLoteSiAbierto(); }

                _claveHorneada = clave;
                _postalesListas = true;
                return true;
            }
            catch (System.Exception exRegistro)
            {
                // Algo falló (un destino perdido, un tamaño imposible): se
                // sueltan las postales y la bruma quieta se dibuja en vivo.
                SoltarLasPostales();
                _noHornearHasta = Main.GameUpdateCount + 300UL;
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Bruma.Postales", exRegistro);
                return false;
            }
            finally
            {
                EfectoDeBruma.VientoCongelado = null;
                VolverAlBackBuffer(gd);
            }
        }

        /// <summary>La postal del tamaño justo (la vieja se reutiliza si
        /// sirve; si no, se suelta y nace otra).</summary>
        private static RenderTarget2D AsegurarPostal(GraphicsDevice gd, RenderTarget2D vieja, int ancho, int alto)
        {
            if (vieja != null && !vieja.IsDisposed && vieja.Width == ancho && vieja.Height == alto) return vieja;
            try { vieja?.Dispose(); } catch { }
            return new RenderTarget2D(gd, ancho, alto, false, SurfaceFormat.Color,
                DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
        }

        /// <summary>EL REGRESO AL BACK BUFFER con LA VACUNA de la casa
        /// (LibreriaDeResolucionMedia): FNA limpia el back buffer al
        /// bindearlo si su uso es DiscardContents, así que se le presta
        /// PreserveContents solo el instante del re-bind.</summary>
        private static void VolverAlBackBuffer(GraphicsDevice gd)
        {
            try
            {
                RenderTargetUsage usoOriginal = gd.PresentationParameters.RenderTargetUsage;
                try
                {
                    gd.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
                    gd.SetRenderTarget(null);
                }
                finally
                {
                    gd.PresentationParameters.RenderTargetUsage = usoOriginal;
                }
            }
            catch (System.Exception exRegistro)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Bruma.Postales", exRegistro);
            }
        }

        /// <summary>SUELTA las postales (se hornean de nuevo cuando hagan
        /// falta). El Dispose va a la cola del hilo principal, como manda la
        /// casa para los recursos de GPU.</summary>
        internal static void SoltarLasPostales()
        {
            _postalesListas = false;
            RenderTarget2D bandas = _postalDeLasBandas, velo = _postalDelVelo;
            _postalDeLasBandas = null;
            _postalDelVelo = null;
            if (bandas == null && velo == null) return;
            Main.QueueMainThreadAction(() =>
            {
                try { bandas?.Dispose(); } catch { }
                try { velo?.Dispose(); } catch { }
            });
        }

        // ==================================================================
        //  EL CICLO DE VIDA (GameEffect 2026: Activate/Deactivate)
        // ==================================================================
        public override void Activate(Vector2 position, params object[] args) => _activo = true;

        public override void Deactivate(params object[] args) => _activo = false;

        public override void Reset()
        {
            _activo = false;
            _alpha = 0f;
        }

        public override bool IsActive() => _activo || _alpha > 0.001f;

        // accesores internos para el sistema registrador (mismo archivo)
        internal bool ActivoInterno => _activo;
        internal float AlfaInterno => _alpha;

        /// <summary>v6.121 — NACE PLENO: el cuerpo del dios NO hace
        /// fade-in dentro del interior (la letra: el fondo debe estar
        /// LLENO desde el primer frame — el velo de la revelación ya
        /// cubre la llegada; el fade de 2,4 s de la v6.120 dejaba los
        /// primeros segundos en PANTALLA NEGRA, y eso era justo lo que
        /// el jugador veía al entrar). El fundido queda para la SALIDA
        /// (Deactivate), donde sí es de buen tono.</summary>
        internal void NacerPleno()
        {
            if (_activo && _alpha < 1f) _alpha = 1f;
        }

        public override void Update(GameTime gameTime)
        {
            if (Descargado) { _alpha = 0f; return; }
            // EL FADE DE PRESENTACIÓN: 2,4 s de entrante, 1,5 s de salida.
            float objetivo = _activo ? 1f : 0f;
            float paso = _activo ? (1f / 145f) : (1f / 90f);
            _alpha = MathHelper.Clamp(_alpha + MathF.Sign(objetivo - _alpha) * paso, 0f, 1f);
            _pintadoEsteFrame = false;
            // v6.195 (T9) — LOS RECUERDOS DEL LIBRO: se hornea UNA silueta de
            // jefe devorado por tick (en el hilo principal, fuera del dibujo).
            if (_activo) RecuerdosDelLibro.Precalentar();
        }

        // ==================================================================
        //  EL DIBUJO — v6.121 — EN TODAS LAS BANDAS DEL CIELO (la letra:
        //  «el fondo es una pantalla negra y se corta a unos píxeles del
        //  borde — debería ser un fondo lejano lleno de tentáculos»):
        //  la vieja banda de montañas (1.5 < minDepth < 8.2) dejaba el
        //  cielo de vanilla — NEGRO bajo el eclipse — asomando por todo lo
        //  que no fuera esa banda. El cuerpo del dios se pinta EN TODAS
        //  las bandas (la guard _pintadoEsteFrame lo hace UNA vez por
        //  frame, en la primera banda que pregunte: queda detrás del
        //  disco del eclipse y de las brumas — el fondo LEJANO de verdad,
        //  sin cortes ni costuras, de borde a borde).
        // ==================================================================
        public override void Draw(SpriteBatch spriteBatch, float minDepth, float maxDepth)
        {
            if (Descargado || _alpha <= 0.01f || _pintadoEsteFrame) return;
            // v6.123 — LA GUARDIA DE ALTITUD MURIÓ (la cura del cuadrado
            // negro): la vieja guardia («bajo la roca no se pinta el
            // cielo») dejaba el fondo de cueva de vanilla dueño de la
            // pantalla en cuanto el portador bajaba — y ese fondo, en el
            // vacío oscuro del interior, salía NEGRO (el cuadrado
            // reportado). EL CUERPO DEL DIOS ES EL FONDO del interior a
            // TODAS las alturas: la carne llena la pantalla de borde a
            // borde SIEMPRE; donde haya tiles, los tiles la tapan, y
            // donde haya aire, los tentáculos mandan.
            _pintadoEsteFrame = true;

            // La red de seguridad de siempre: el cielo jamás rompe el render.
            // v6.122 — PERO UN SOLO FALLO YA NO MATA EL CIELO PARA SIEMPRE:
            // el catch viejo ponía _activo=false a la PRIMERA excepción y
            // el mundo interior quedaba negro el resto de la partida (el
            // fondo negro reportado). Ahora aguanta 60 fallos consecutivos
            // (un segundo entero de frames malos) antes de rendirse; cualquier
            // frame bueno rearma el contador.
            try { PintarElCuerpo(spriteBatch); _fallosSeguidos = 0; }
            catch
            {
                _fallosSeguidos++;
                if (_fallosSeguidos > 60)
                {
                    _alpha = 0f;
                    _activo = false;
                }
            }
        }

        /// <summary>Contador de fallos consecutivos del pintado (v6.122).</summary>
        private int _fallosSeguidos;

        // ==================================================================
        //  EL CUERPO — tres capas de tentáculos + polvo estelar + brumas
        //  (EL CONTRATO DEL LOTE del cielo de jefe, byte a byte con
        //  ColaSierpeSky: End del fondo → propios con SU matriz → devolver
        //  el fondo ABIERTO)
        // ==================================================================
        private void PintarElCuerpo(SpriteBatch sb)
        {
            if (Main.gameMenu) return;
            if (!AsegurarTexturas()) return;

            float t = Main.GlobalTimeWrappedHourly;
            // v6.238 — EL RELOJ DE LA BRUMA: la bruma del paisaje lee el suyo
            // (se detiene mientras hay combate); lo que no es bruma sigue
            // leyendo el del mundo.
            float w = Main.screenWidth;
            float h = Main.screenHeight;
            // EL LATIDO DEL CORAZÓN (vive en SubmundoGrimorio): el cielo
            // entero se hincha a cada golpe del dios.
            float latido = SubmundoGrimorio.PulsoCorazon;
            float a = _alpha;

            // v6.237 — LA POBLACIÓN DEL TELÓN, LEÍDA UNA VEZ POR FOTOGRAMA:
            // los jefes que el grimorio ha devorado (cada uno con SU sombra)
            // más una por cada 20 niveles de despertar, repartida por capas.
            PoblacionDelTelon poblacion = LeerLaPoblacion();

            // LA MATRIZ DEL PAISAJE (la reconstrucción EXACTA del lote del
            // fondo — la investigación de la casa, byte a byte). La misma
            // cuenta usa la cocina de postales (MatrizDelPaisaje).
            Matrix m = MatrizDelPaisaje();

            // el paralaje propio de cada capa (la cámara separa las
            // profundidades: el lejano apenas se mueve, el cercano vive)
            float camX = Main.screenPosition.X - w * 0.5f;

            // v6.250 — EL TELÓN COMÚN: el mundo interior y el menú pintan el
            // MISMO cuerpo del dios (PintarElTelon); cada uno trae su marco.
            // El del mundo interior: la matriz del paisaje también es la del
            // lote que se devuelve abierto, la postal de las bandas si es la
            // de este instante, las siluetas del jugador local y sin disco
            // del eclipse (el sol de vanilla, prestado, ya está en el cenit).
            PintarElTelon(sb, new MarcoDelTelon(w, h, camX, t, RelojDeLaBruma, latido, a, m, m,
                poblacion, PostalDeLasBandas, null, solDelEclipse: false));
        }

        /// <summary>LA POBLACIÓN leída UNA vez por fotograma (las tres capas
        /// pintan con el mismo reparto y el mismo orden de jefes).</summary>
        internal sealed class PoblacionDelTelon
        {
            public int Total, Lejos, Medio, Cerca;
            public int[] Jefes = Array.Empty<int>();
        }

        /// <summary>EL REPARTO de una población ya contada: las tres capas
        /// con la forma de la casa (seis · tres · dos para once).</summary>
        private static PoblacionDelTelon RepartirLaPoblacion(int total, int[] jefes)
        {
            var p = new PoblacionDelTelon
            {
                Total = Math.Clamp(total, 1, MAXIMO_DE_SOMBRAS),
                Jefes = jefes ?? Array.Empty<int>(),
            };
            p.Lejos = CapaDeSombras("lejos", p.Total);
            p.Medio = CapaDeSombras("medio", p.Total);
            p.Cerca = CapaDeSombras("cerca", p.Total);
            return p;
        }

        /// <summary>v6.250 — LA POBLACIÓN DEL MENÚ: la regla del menú
        /// (<see cref="SombrasDelMenu"/>) sobre el despertar y los jefes que
        /// le pasa el lector de personajes guardados. Función pura.</summary>
        internal static PoblacionDelTelon PoblacionDelMenu(int despertar, int[] jefes)
            => RepartirLaPoblacion(SombrasDelMenu(despertar, jefes?.Length ?? 0), jefes);

        /// <summary>v6.250 — EL MARCO DEL TELÓN: todo lo que el cuerpo pintado
        /// necesita del fuera. El mundo interior lo llena con su cámara, su
        /// latido y la población del jugador local; el menú, con su cámara
        /// lenta, la misma onda del corazón y la población de los personajes
        /// guardados que poseen el grimorio.</summary>
        internal readonly struct MarcoDelTelon
        {
            /// <summary>El ancho y el alto del telón (píxeles de pantalla).</summary>
            public readonly float Ancho, Alto;

            /// <summary>La cámara (px): separa las profundidades de las capas.</summary>
            public readonly float CamaraX;

            /// <summary>El reloj de lo que vive (tentáculos, motas, recuerdos).</summary>
            public readonly float Tiempo;

            /// <summary>El reloj de la bruma (se detiene mientras hay combate).</summary>
            public readonly float Reloj;

            /// <summary>El latido del corazón (0…1).</summary>
            public readonly float Latido;

            /// <summary>La opacidad de todo el telón.</summary>
            public readonly float Alfa;

            /// <summary>La matriz de TODOS los lotes del telón.</summary>
            public readonly Matrix Matriz;

            /// <summary>La matriz del lote que se devuelve ABIERTO al llamador
            /// (el contrato del cielo de jefe: el End de vanilla lo cierra).</summary>
            public readonly Matrix MatrizAlDevolver;

            /// <summary>Las sombras de cada capa y los jefes que representan.</summary>
            public readonly PoblacionDelTelon Poblacion;

            /// <summary>La postal de las bandas de paralaje si es la de este
            /// instante; si es null, la bruma se dibuja en vivo.</summary>
            public readonly Texture2D Postal;

            /// <summary>Los jefes cuyas siluetas viajan a lo lejos; si es
            /// null, las del jugador local.</summary>
            public readonly int[] Recuerdos;

            /// <summary>Si hay que dibujar el disco negro del eclipse: en el
            /// mundo interior lo pone vanilla (el sol prestado, en el cenit);
            /// en el menú no hay sol de vanilla y lo pone el telón.</summary>
            public readonly bool SolDelEclipse;

            internal MarcoDelTelon(float ancho, float alto, float camaraX, float tiempo, float reloj,
                float latido, float alfa, Matrix matriz, Matrix matrizAlDevolver, PoblacionDelTelon poblacion,
                Texture2D postal, int[] recuerdos, bool solDelEclipse)
            {
                Ancho = ancho;
                Alto = alto;
                CamaraX = camaraX;
                Tiempo = tiempo;
                Reloj = reloj;
                Latido = latido;
                Alfa = alfa;
                Matriz = matriz;
                MatrizAlDevolver = matrizAlDevolver;
                Poblacion = poblacion;
                Postal = postal;
                Recuerdos = recuerdos;
                SolDelEclipse = solDelEclipse;
            }
        }

        /// <summary>v6.250 — EL TELÓN COMÚN: el cuerpo del dios de borde a
        /// borde — la página, las tres capas de sombras, las motas de tinta,
        /// los recuerdos del libro, las brumas de paralaje, el abrazo del
        /// eclipse, el brillo húmedo y las volutas — con el marco que traiga
        /// el llamador. LO PINTA IGUAL el cielo del mundo interior (desde
        /// PintarElCuerpo) y el fondo del menú (desde MenuDelEternoSistema).
        ///
        /// EL CONTRATO DEL LOTE del cielo de jefe, byte a byte con
        /// ColaSierpeSky: End del fondo → propios con SU matriz → devolver
        /// el fondo ABIERTO con la matriz del llamador.</summary>
        internal static void PintarElTelon(SpriteBatch sb, MarcoDelTelon marco)
        {
            if (sb == null || marco.Poblacion == null || marco.Alfa <= 0.01f) return;
            float t = marco.Tiempo;
            float tb = marco.Reloj;
            float w = marco.Ancho;
            float h = marco.Alto;
            // EL LATIDO DEL CORAZÓN: todo el cielo se hincha a cada golpe.
            float latido = marco.Latido;
            float hincha = 1f + 0.30f * latido;
            float a = marco.Alfa;
            PoblacionDelTelon poblacion = marco.Poblacion;
            Matrix m = marco.Matriz;
            float camX = marco.CamaraX;

            // v6.238 — EL VIENTO DE LA BRUMA: congelado mientras hay combate
            // (y solo para este paisaje: al salir se devuelve el del mundo).
            float? vientoDeAntes = EfectoDeBruma.VientoCongelado;

            // === 0. CERRAR el lote del fondo de vanilla (llega ABIERTO) ===
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                EfectoDeBruma.VientoCongelado = CieloInteriorEterno.BrumaCongelada
                    ? CieloInteriorEterno.VientoDeLaBruma : vientoDeAntes;
                // ============================================================
                //  v6.121 — (0) LA PÁGINA DEL CUERPO: LA BASE QUE LLENA LA
                //      PANTALLA ENTERA (la letra: «el fondo es una pantalla
                //      negra… debería ser un fondo lejano lleno de
                //      tentáculos»). Antes el cuerpo vivía SOLO en la banda
                //      de montañas y el resto era el cielo de vanilla, NEGRO
                //      bajo el eclipse — el interior parecía una pantalla
                //      negra CORTADA. Ahora la CARNE DEL VACÍO (el gradiente
                //      profundo de la paleta de la casa) cubre TODA la
                //      pantalla DE BORDE A BORDE con un sobregiro de 120 px
                //      por lado que mata el corte en el borde aunque la
                //      matriz desplace unos píxeles — y encima nace el
                //      cuerpo entero de tentáculos.
                // ============================================================
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    Main.Rasterizer, null, m);
                try
                {
                    // v6.251 — LA CARNE ES OPACA Y CONTINUA (la carta: «hay
                    // como líneas horizontales, es como si estuviera creado en
                    // tiras y esas tiras estén mal puestas»). Antes eran DIEZ
                    // franjas PLANAS — el salto de color entre una y la
                    // siguiente se leía como líneas horizontales — y además
                    // medio transparentes (un alfa de 0,88…0,98), con lo que
                    // el panorama de Terraria asomaba por debajo: en el menú
                    // se leía el fondo del juego CON su sol y su luna. Ahora
                    // el degradado nace en franjas FINAS (una cada ~6 px: el
                    // escalón entre dos vecinas ya no lo ve ningún ojo) y la
                    // página es OPACA — sólo el fundido de nacimiento (alfa)
                    // la vuelve transparente. El latido del corazón respira en
                    // el COLOR (la carne brilla), no en la opacidad.
                    int franjas = Math.Max(40, (int)(h / 6f));
                    float y0 = -120f, y1 = h + 120f;
                    float brillo = 0.88f + 0.10f * latido;
                    for (int f = 0; f < franjas; f++)
                    {
                        float uMedio = (f + 0.5f) / franjas;
                        // la carne del vacío: 34,20,58 arriba → 12,6,22 abajo
                        Color carne = Color.Lerp(new Color(34, 20, 58), new Color(12, 6, 22), 0.5f + 0.5f * uMedio);
                        Color franja = new Color(
                            (byte)(carne.R * brillo * a),
                            (byte)(carne.G * brillo * a),
                            (byte)(carne.B * brillo * a),
                            (byte)(255f * a));
                        float ya = y0 + (y1 - y0) * f / franjas;
                        float yb = y0 + (y1 - y0) * (f + 1) / franjas + 1f;
                        sb.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value,
                            new Rectangle(-120, (int)ya, (int)w + 240, (int)(yb - ya) + 2),
                            franja);
                    }
                }
                finally { VFXCore.CerrarLoteSiAbierto(); }

                // ============================================================
                //  (1) LA CAPA LEJANA — v6.121 — EL FONDO DE
                //      TENTÁCULOS, con raíces MUY por encima de la pantalla
                //      (hasta -910) y cabezas que llegan HONDO (hasta el
                //      82 % de la altura). El tinte SUBE (16,9,30 →
                //      46,28,84): lo lejano ahora SE LEE contra la carne —
                //      la vieja silueta casi-negra era INVISIBLE y el fondo
                //      parecía vacío.
                //      v6.236 — SIN PERIODO: la población del despertar
                //      (1→11, repartida por capas) nace UNA vez, cada sombra
                //      en su franja del ancho de la pantalla.
                // ============================================================
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    Main.Rasterizer, null, m);
                try
                {
                    // v6.154 — EL FONDO ES LA PÁGINA (la letra: «cambia
                    //     los tentaculos que hay por sombras de la
                    //     pagina»): la lejanía es TINTA NEGRA LISA — el
                    //     cuerpo de la sombra del arma (SombraPaginaProyectil:
                    //     masa lisa, sin ojos, sin colmillos — la ley
                    //     v6.152), en SU negro-violeta profundo.
                    // v6.236 — SIN PERIODO NI REPETICIÓN: la población del
                    // despertar nace UNA vez, cada sombra en su franja de la
                    // pantalla. v6.237 — la población son los JEFES DEVORADOS
                    // más el despertar (LeerLaPoblacion).
                    int cupoLejos = poblacion.Lejos;   // la manada del fondo
                    for (int k = 0; k < cupoLejos; k++)
                    {
                        // v6.237 — las primeras sombras del orden (de cerca a
                        // lejos) son los jefes devorados: nacen de la semilla
                        // de su tipo; las demás, de las semillas de la casa
                        int sem = SemillaDelTelon(0, k, poblacion.Cerca + poblacion.Medio, poblacion.Jefes);
                        // v6.236 — cada sombra en SU franja de la pantalla
                        // (una sola vez) y con la deriva acotada del telón
                        float fx = SitioDeLaSombra(k, cupoLejos, VFXCore.Hash01(sem, 1, 911));
                        Vector2 raiz = new Vector2(w * fx + DerivaDelTelon(camX, k), -720f - 190f * VFXCore.Hash01(sem, 2, 913));
                        Vector2 cabeza = raiz + new Vector2(
                            (VFXCore.Hash01(sem, 3, 917) - 0.5f) * 320f + MathF.Sin(t * 0.11f + k) * 46f,
                            h * (0.42f + 0.40f * VFXCore.Hash01(sem, 4, 919)) + 720f);
                        // v6.154 — LA FASE DE LA MANADA: cada tinta
                        // ondea en SU momento (k·0,31 + su semilla):
                        // el fondo respira como una manada, no como
                        // una sola onda (la letra de la manada).
                        float tK = t * (0.36f + 0.05f * (k % 4)) + k * 0.31f
                            + VFXCore.Hash01(sem, 7, 943) * 6.2f;
                        Vector2[] espina = LibreriaDeSombras.Columna(raiz, cabeza, tK, sem, 16, 0.16f);
                        // v6.251 — LA SOMBRA DE PÁGINA DE VERDAD (la carta:
                        // «no son verdaderas sombras de la página, lo que se
                        // ve en el fondo son solo tentaculos… deben ser
                        // sombras de las paginas reales iguales a las del
                        // grimorio del eterno o a las de Aethon sellado»):
                        // la piel del Eterno (violeta con vetas DORADAS — un
                        // TENTÁCULO) se jubila del telón; el cuerpo de cada
                        // sombra es AHORA el del arma — la MASA LISA de tinta
                        // del SombraPaginaEterno (VFXCore.Carne: negro de
                        // vacío con vetas carmesí), su velo y sus brumas.
                        DibujarSombraDeLaPagina(sb, espina, 20f, 44f,
                            (0.60f + 0.20f * latido) * a, flujo: tK * 0.026f + k * 0.19f,
                            grosorCentroAlt: 78f);
                    }

                    // v6.151 — EL POLVO ESTELAR MURIÓ (la letra: el fondo
                    //     son «tentaculos de la sombra de la pagina» — el
                    //     interior del dios NO es un cielo estrellado: es
                    //     SU CUERPO de tinta). En su lugar: LAS MOTAS DE
                    //     TINTA — 20 hilos finos que CAEN lento (la página
                    //     deshojándose al fondo del cuerpo), con el mismo
                    //     parpadeo determinista de la casa pero SIN el
                    //     brillo de estrella (tinta tenue, no cielo).
                    for (int s = 0; s < 20; s++)
                    {
                        float sx = VFXCore.Hash01(s * 13 + 1, 0, 961) * w;
                        float sy = (VFXCore.Hash01(s * 17 + 5, 0, 963) * h +
                                    t * (3f + 5f * VFXCore.Hash01(s, 0, 967))) % h;
                        float pal = 0.5f + 0.5f * MathF.Sin(t * (0.4f + VFXCore.Hash01(s, 0, 967) * 1.1f) + s * 2.4f);
                        float tam = 5f + 7f * VFXCore.Hash01(s * 7 + 3, 0, 969);
                        sb.Draw(_chispa, new Vector2(sx, sy), null,
                            new Color(96, 64, 148) * ((0.05f + 0.10f * pal + 0.05f * latido) * a),
                            0f, _chispa.Size() * 0.5f, tam / 64f, SpriteEffects.None, 0f);
                    }
                }
                finally { VFXCore.CerrarLoteSiAbierto(); }

                // ============================================================
                //  (1b) LOS RECUERDOS DEL LIBRO (v6.195, T9 — la letra: la
                //      silueta de cada jefe devorado, a lo lejos en el fondo
                //      del mundo interior, viajando como un recuerdo). Van
                //      ENTRE la lejanía y la niebla de paralaje: los brazos
                //      medios y los titanes cercanos pasan POR DELANTE — el
                //      recuerdo vive al fondo del cuerpo del dios. Su propio
                //      lote (la lección v6.122: el que dibuja, abre su lote).
                // ============================================================
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    Main.Rasterizer, null, m);
                // v6.250 — el marco dice CUYAS siluetas viajan (el mundo
                // interior: las del jugador local; el menú: las de los
                // personajes guardados que poseen el grimorio).
                try { RecuerdosDelLibro.Dibujar(sb, w, h, camX, t, a, marco.Recuerdos); }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("RecuerdosDelLibro", exRegistro); }
                finally { VFXCore.CerrarLoteSiAbierto(); }

                // ============================================================
                //  (2) LAS BRUMAS DE PARALAJE (EfectoDeBruma.MistBand ×3 — la
                //      receta textual de la librería: capas 0/1/2 con
                //      vientos distintos = PROFUNDIDAD) — entre lo lejano y
                //      lo medio, la niebla del cuerpo del dios.
                //
                //      v6.122 — LA CURA DEL FONDO NEGRO: el contrato de
                //      EfectoDeBruma es «dibuja en el lote ABIERTO del llamador»
                //      y estas brumas corrían con el lote CERRADO (entre
                //      el finally de la capa lejana y el Begin de la capa
                //      media) → la primera QuadFrame lanzaba «Draw was
                //      called, but Begin has not yet been called» (el
                //      crash silencioso del client.log al ENTRAR al
                //      interior), el catch de Draw apagaba el cielo para
                //      siempre (_activo = false) y el mundo interior
                //      quedaba NEGRO de por vida. SU PROPIO LOTE con la
                //      matriz del paisaje — la lección v6.119 de Efectos.Rayos:
                //      el que dibuja, abre su lote.
                // ============================================================
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    Main.Rasterizer, null, m);
                try
                {
                    Texture2D postal = marco.Postal;
                    if (postal != null)
                    {
                        // v6.238 — LA POSTAL DE LAS BANDAS: la bruma quieta ya
                        // está dibujada; se pega en el sitio exacto de la
                        // pantalla (una sola copia por fotograma).
                        VFXCore.CerrarLoteSiAbierto();
                        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                            SamplerState.LinearClamp, DepthStencilState.None,
                            RasterizerState.CullNone, null, Matrix.Identity);
                        sb.Draw(postal, new Rectangle(0, 0, (int)w, (int)h), Color.White);
                    }
                    else
                    {
                        PintarLasBandas(w, h, a);
                    }
                }
                finally { VFXCore.CerrarLoteSiAbierto(); }

                // ============================================================
                //  (3) LA CAPA MEDIA — los brazos de tinta de la página
                //      (Columna), sin ojos ni colmillos (v6.150).
                //      v6.236 — SIN PERIODO: nacen una sola vez, cada uno en
                //      su franja de la pantalla (hasta 3).
                // ============================================================
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    Main.Rasterizer, null, m);
                try
                {
                    // v6.150 — SIN OJOS EN EL FONDO (la letra: «deben
                    // estar tentaculos de sombra de la pagina, pero sin
                    // ojos ni colmillos en el fondo»): los brazos medios
                    // son PURA SOMBRA DE PÁGINA — la piel que fluye sin
                    // rostro. Los ojos viven SOLO en los dioses cercanos
                    // de verdad (el pilar, el Eterno), no en el telón.
                    // v6.154 — LA MEDIA, TINTA DE PÁGINA (la letra: el
                    // fondo SON sombras de la página): el violeta claro
                    // (150,96,210 — «niebla morada») MUERE — la capa
                    // media es TINTA, un tono apenas más vivo que la
                    // lejana (la profundidad se lee por oscuridad, no por
                    // color). Población +extra del despertar (la mitad de
                    // las extra viven AQUÍ — la profundidad media).
                    int cupoMedio = poblacion.Medio;   // v6.236: el reparto de la población · v6.237: jefes devorados + despertar
                    for (int k = 0; k < cupoMedio; k++)
                    {
                        int sem = SemillaDelTelon(1, k, poblacion.Cerca, poblacion.Jefes);
                        // v6.236 — cada sombra en SU franja de la pantalla
                        // (una sola vez) y con la deriva acotada del telón
                        float fx = SitioDeLaSombra(k, cupoMedio, VFXCore.Hash01(sem, 1, 931));
                        Vector2 raiz = new Vector2(w * fx + DerivaDelTelon(camX, k + 3), -520f - 120f * VFXCore.Hash01(sem, 2, 933));
                        Vector2 cabeza = raiz + new Vector2(
                            (VFXCore.Hash01(sem, 3, 937) - 0.5f) * 260f + MathF.Sin(t * 0.16f + k * 1.7f) * 60f * hincha,
                            h * (0.46f + 0.42f * VFXCore.Hash01(sem, 4, 939)) + 520f);
                        // LA FASE DE LA MANADA (cada tinta su momento)
                        float tK = t * (0.44f + 0.06f * (k % 3)) + k * 0.27f
                            + VFXCore.Hash01(sem, 7, 953) * 5.1f;
                        Vector2[] espina = LibreriaDeSombras.Columna(raiz, cabeza, tK, sem, 18, 0.19f);
                        // v6.251 — LA MASA DE PÁGINA DEL ARMA (la carta: el
                        // fondo SON sombras de la página de verdad): la
                        // tinta lisa con sus vetas, su velo y sus brumas.
                        DibujarSombraDeLaPagina(sb, espina, 22f, 50f,
                            (0.50f + 0.16f * latido) * a, flujo: tK * 0.020f + k * 0.21f,
                            grosorCentroAlt: 92f);
                    }
                }
                finally { VFXCore.CerrarLoteSiAbierto(); }

                // ============================================================
                //  (4) EL SOL DEL ECLIPSE «EN CAPAS»: el disco negro de
                //      vanilla (Sun3 prestado, clavado en el cenit) BRILLA
                //      entre las capas — aquí su ARO DE BRUMA (el abrazo);
                //      las capas cercanas pasarán por encima.
                //      v6.122 — SU PROPIO LOTE (mismo contrato de EfectoDeBruma:
                //      el catch local tragaba el disparo del lote cerrado,
                //      pero el halo JAMÁS se dibujaba — ni crash ni sol).
                // ============================================================
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    Main.Rasterizer, null, m);
                try
                {
                    Vector2 sol = new Vector2(w * 0.5f, h * 0.16f);  // el cenit (time 27000)
                    // v6.250 — EL DISCO DEL ECLIPSE (solo el menú lo pide):
                    // en el mundo interior el disco negro es el sol de
                    // vanilla (Sun3, el préstamo) clavado en el cenit; en el
                    // menú no hay un sol del interior y el telón lo pone en
                    // el mismo sitio y al mismo tamaño — el tamaño EXACTO de
                    // vanilla en el cenit (el decompile de DrawSunAndMoon:
                    // (1,2 − 0,4·parábola) × ForcedMinimumZoom × 1,1, con la
                    // parábola en cero), con sus dos pasadas (resplandor y
                    // núcleo) y el tinte morado de las oleadas.
                    if (marco.SolDelEclipse)
                    {
                        Texture2D disco = Terraria.GameContent.TextureAssets.Sun3.Value;
                        float escalaDelDisco = 1.2f * Main.ForcedMinimumZoom * 1.1f;
                        Color tinte = global::AethonModPrueba.Content.Systems.AmbienteOleadaSistema.TinteSolEclipse;
                        Color resplandor = new Color(255, tinte.G, tinte.B, 255) * a;
                        Color nucleo = new Color(tinte.R, tinte.G, tinte.B, tinte.B) * a;
                        sb.Draw(disco, sol, null, resplandor, 0f, disco.Size() * 0.5f, escalaDelDisco, SpriteEffects.None, 0f);
                        sb.Draw(disco, sol, null, nucleo, 0f, disco.Size() * 0.5f, escalaDelDisco, SpriteEffects.None, 0f);

                        // v6.251 — NUESTRA LUNA (la carta: «debes desactivar el
                        // sol y la luna y en su lugar debes colocar nuestro sol y
                        // nuestra luna»). Con la matriz del menú y la carne
                        // OPACA, el sol y la luna de Terraria ya no se ven; los
                        // sustituye el cielo del cuerpo del dios con SUS dos
                        // astros: el disco negro del eclipse (arriba) y la luna
                        // del eterno — el disco prestado de vanilla (Moon[0], la
                        // fase llena) teñido con la paleta fría del interior y
                        // abrazado por su bruma. En el menú no hay noche ni
                        // fase: la luna vive SIEMPRE entera, fija en su sitio
                        // con un vaivén apenas perceptible.
                        Texture2D lunaTex = Terraria.GameContent.TextureAssets.Moon[0].Value;
                        int lado = lunaTex.Width;
                        var faseLlena = new Rectangle(0, 0, lado, lado);
                        Vector2 luna = new Vector2(w * 0.78f, h * 0.24f)
                            + new Vector2(0f, MathF.Sin(t * 0.05f) * 7f);
                        float escalaLuna = 0.85f * Main.ForcedMinimumZoom * 1.1f;
                        Color cuerpo = new Color(196, 178, 235);
                        Color velo = new Color(126, 96, 186);
                        sb.Draw(lunaTex, luna, faseLlena, cuerpo * (0.88f * a), 0f,
                            new Vector2(lado * 0.5f, lado * 0.5f), escalaLuna, SpriteEffects.None, 0f);
                        sb.Draw(lunaTex, luna, faseLlena, velo * (0.30f * a), 0f,
                            new Vector2(lado * 0.5f, lado * 0.5f), escalaLuna * 1.22f, SpriteEffects.None, 0f);
                        EfectoDeBruma.Bocanilla(luna, 78f, new Color(84, 58, 132), 8411, tb,
                            alpha: 0.24f * a, quality: 0.45f);
                    }
                    float radio = 92f;
                    EfectoDeBruma.Bocanilla(sol, radio * 1.05f, new Color(96, 62, 158), 4711, tb,
                        alpha: 0.34f * a, quality: 0.7f);
                    EfectoDeBruma.Bocanilla(sol + new Vector2(radio * 0.32f, -radio * 0.2f),
                        radio * 0.8f, new Color(20, 10, 34), 8231, tb + 37f,
                        alpha: 0.30f * a, quality: 0.6f);
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = tb * 0.09f + i * MathHelper.TwoPi / 5f;
                        float r = radio * (1.12f + 0.30f * MathF.Sin(tb * 0.4f + i * 2.1f));
                        Vector2 pos = sol + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.75f) * r;
                        EfectoDeBruma.Bocanilla(pos, radio * 0.55f, (i & 1) == 0
                            ? new Color(96, 62, 158) : new Color(20, 10, 34),
                            9100 + i * 13, tb + i * 2.3f, alpha: 0.24f * a, quality: 0.5f);
                    }
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
                finally { VFXCore.CerrarLoteSiAbierto(); }

                // ============================================================
                //  (5) LA CAPA CERCANA — los TITANES verlet de tinta
                //      (ColumnaViva — inercia y latigazo de verdad) con su
                //      BRILLO HÚMEDO aditivo (las vetas doradas ARDEN) y
                //      bruma en la cabeza.
                //      v6.236 — SIN PERIODO: nacen una sola vez, cada uno en
                //      su franja de la pantalla (hasta 2).
                // ============================================================
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    Main.Rasterizer, null, m);
                try
                {
                    // v6.121 — el overscan de dos periodos también en los
                    // titanes: ningun borde se queda sin dios.
                    // v6.150 — SIN OJOS EN EL FONDO (la letra: «deben
                    // estar tentaculos de sombra de la pagina, pero sin
                    // ojos ni colmillos en el fondo»): los titanes del
                    // telón son PURA SOMBRA — el cuerpo de piel que fluye
                    // sin rostro. El ojo que mira vive en el PILAR (el
                    // minion-ojo de la casa), no en el decorado.
                    // v6.154 — LOS TITANES DE TINTA (la letra: el fondo
                    // SON sombras de la página): el morado claro
                    // (168,112,224) MUERE — los titanes cercanos son
                    // TINTA GRUESA (58,36,96 — la oscuridad que SE LEE
                    // contra la carne), un tono apenas más claro que las
                    // capas de atrás (la profundidad por oscuridad). La
                    // MITAD de las extra del despertar viven aquí — el
                    // dios se cubre de página con cada peldaño.
                    int cupoCerca = poblacion.Cerca;   // v6.236: el reparto de la población · v6.237: jefes devorados + despertar
                    for (int k = 0; k < cupoCerca; k++)
                    {
                        int sem = SemillaDelTelon(2, k, 0, poblacion.Jefes);
                        // v6.236 — cada titán en SU franja de la pantalla
                        // (una sola vez) y con la deriva acotada del telón
                        float fx = SitioDeLaSombra(k, cupoCerca, VFXCore.Hash01(sem, 1, 951));
                        Vector2 raiz = new Vector2(w * fx + DerivaDelTelon(camX, k + 6), -520f - 120f * VFXCore.Hash01(sem, 2, 953));
                        // LA CABEZA VIVA (Lissajous lenta — el verlet hace el resto)
                        Vector2 cabeza = raiz + new Vector2(
                            MathF.Sin(t * 0.14f + k * 2.2f) * 150f * hincha,
                            h * (0.38f + 0.24f * VFXCore.Hash01(sem, 4, 957)) +
                            MathF.Cos(t * 0.10f + k * 1.3f) * 70f * hincha);
                        // LA FASE DE LA MANADA (cada titán su momento)
                        float tK = t * (0.92f + 0.08f * (k % 2)) + k * 0.33f
                            + VFXCore.Hash01(sem, 7, 963) * 4.7f;
                        Vector2[] espina = LibreriaDeSombras.ColumnaViva(raiz, cabeza, tK, sem, 22, 0.24f, gancho: 0.42f);

                        // v6.251 — EL TITÁN, MASA DE PÁGINA (la carta: sombras
                        // de página REALES como las del arma y el jefe): la
                        // carne lisa con su panza — el fusiforme de siempre
                        // (raíz fina → vientre → cabeza), ahora en TINTA.
                        DibujarSombraDeLaPagina(sb, espina, 34f, 96f,
                            (0.78f + 0.14f * latido) * a, flujo: tK * 0.030f + k * 0.29f,
                            grosorCentroAlt: 120f);
                    }
                }
                finally { VFXCore.CerrarLoteSiAbierto(); }

                // v6.251 — EL BRILLO HÚMEDO DE LA PIEL MURIÓ CON LA PIEL: la
                // tira aditiva que hacía ARDER las vetas doradas del Eterno ya
                // no tiene cuerpo que vestir (los titanes son AHORA la masa de
                // página del arma, y SUS vetas carmesí viven en la propia
                // textura de la carne). Del lote aditivo sólo quedan LAS
                // VOLUTAS — la niebla que serpentea entre los cuerpos del dios.
                sb.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    Main.Rasterizer, null, m);
                try
                {
                    // LAS VOLUTAS entre titanes (EfectoDeBruma.Tendril — la niebla
                    // serpentea entre los cuerpos del dios)
                    for (int k = 0; k < 2; k++)
                    {
                        float bx = w * (0.30f + 0.38f * k) - camX * 0.05f;
                        Vector2[] camino = new Vector2[5];
                        for (int p = 0; p < 5; p++)
                        {
                            camino[p] = new Vector2(
                                bx + MathF.Sin(tb * 0.21f + p * 1.9f + k * 3.1f) * (90f + 40f * p),
                                h * (0.22f + 0.13f * p) + MathF.Cos(tb * 0.16f + p * 1.3f + k) * 34f);
                        }
                        EfectoDeBruma.Tendril(camino, 46f, new Color(84, 54, 140), 9700 + k * 7,
                            tb, alpha: 0.20f * a);
                    }
                }
                finally { VFXCore.CerrarLoteSiAbierto(); }
            }
            finally
            {
                EfectoDeBruma.VientoCongelado = vientoDeAntes;
                // === DEVOLVER EL LOTE DEL FONDO ABIERTO (el patrón del cielo
                //     de jefe — el End de vanilla lo cierra con naturalidad) ===
                // v6.250 — con la matriz DEL LLAMADOR: el mundo interior
                //     devuelve la del paisaje y el menú la de su interfaz.
                if (!VFXCore.LoteAbierto)
                {
                    try
                    {
                        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                            SamplerState.LinearClamp, DepthStencilState.None,
                            Main.Rasterizer, null, marco.MatrizAlDevolver);
                    }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
                }
            }
        }

        // ==================================================================
        //  v6.251 — LA SOMBRA DE LA PÁGINA DEL TELÓN: el cuerpo del ARMA
        //  (SombraPaginaEterno — y el de las sombras del jefe,
        //  SombraDeLaPaginaJefeProyectil, que es su copia) traído al cielo.
        //
        //  Hasta la v6.250 el telón vestía sus sombras con la PIEL DEL
        //  ETERNO (violeta con vetas DORADAS): a la distancia se leía como
        //  lo que era — un TENTÁCULO — y la carta pidió «sombras de las
        //  paginas reales iguales a las del grimorio del eterno o a las de
        //  Aethon sellado». LA COPIA FIEL del arma (LibreriaDeSombras.Masa
        //  con lisa: true), en COORDENADAS DE PANTALLA y en el LOTE ABIERTO
        //  del llamador (la lección v6.149: Masa dibuja por VFXCore en
        //  coordenadas de MUNDO con la matriz del juego, y el cielo vive en
        //  la pantalla): la MASA LISA de tinta (VFXCore.Carne — el negro
        //  de vacío con vetas carmesí del arma), su VELO (la misma cinta
        //  ×1,7 de ancho, tenue) y sus BRUMAS (la columna y la cabeza de
        //  bruma de la punta — el hilo que se LEE, el vaho que acompaña).
        // ==================================================================
        private static void DibujarSombraDeLaPagina(SpriteBatch sb, Vector2[] espina, float grosorRaiz,
            float grosorPunta, float alfa, float flujo, float grosorCentroAlt = -1f)
        {
            Texture2D carne = VFXCore.Carne;
            if (espina == null || espina.Length < 3 || alfa <= 0.01f || carne == null) return;
            float tb = RelojDeLaBruma;
            int n = espina.Length;

            // (1) LA MASA LISA — la carne del arma con SU tinte blanco × alfa
            //     (la textura trae el negro de vacío y las vetas carmesí)
            TiraDeCarne(sb, espina, grosorRaiz, grosorPunta, new Color(255, 255, 255) * alfa,
                flujo, grosorCentroAlt, carne);
            // (2) EL VELO — la misma cinta ×1,7 de ancho, tinta negra tenue
            //     (el borde que respira: el halo de la página del arma)
            TiraDeCarne(sb, espina, grosorRaiz * 1.7f, grosorPunta * 1.7f,
                new Color(0, 0, 0) * (0.35f * alfa), flujo,
                grosorCentroAlt > 0f ? grosorCentroAlt * 1.7f : -1f, carne);
            // (3) LA BRUMA DE LA COLUMNA — dos bocanillas a lo largo del hilo
            //     (la BrumaColumna del arma, al alcance del cielo)
            for (int m = 1; m <= 2; m++)
            {
                int idx = n * m / 3;
                EfectoDeBruma.Bocanilla(espina[idx], 34f + 18f * m,
                    m == 1 ? new Color(20, 10, 34) : new Color(84, 54, 140),
                    9300 + m * 17, tb + m * 2.3f,
                    alpha: 0.30f * alfa, quality: 0.35f);
            }
            // (4) LA CABEZA DE BRUMA — el racimo de la punta (la
            //     CabezaDeBruma del arma: el humo que reemplaza la boca)
            Vector2 punta = espina[n - 1];
            Vector2 rumbo = (espina[n - 1] - espina[Math.Max(n - 4, 0)]).SafeNormalize(-Vector2.UnitY);
            float late = 0.85f + 0.15f * MathF.Sin(tb * 3.1f);
            EfectoDeBruma.Bocanilla(punta, 46f * late, new Color(20, 10, 34), 9210, tb,
                alpha: 0.42f * alfa, quality: 0.5f);
            EfectoDeBruma.Bocanilla(punta + rumbo * 14f, 30f, new Color(84, 54, 140), 9211, tb * 0.9f,
                alpha: 0.26f * alfa, quality: 0.4f);
            // LOS ORBITANTES: dos puffs menores girando alrededor de la punta
            // (la cabeza es una NUBE, no una bola — v6.50.69 del arma)
            for (int k = 0; k < 2; k++)
            {
                float ang = tb * (1.2f + 0.3f * k) + k * MathHelper.Pi;
                EfectoDeBruma.Bocanilla(
                    punta + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.8f) * 26f,
                    22f, k == 0 ? new Color(20, 10, 34) : new Color(84, 54, 140),
                    9212 + k, tb * 1.1f + k,
                    alpha: 0.30f * alfa, quality: 0.4f);
            }
        }

        // ==================================================================
        //  LA CINTA DE CARNE — el trazo de siempre (segmentos rotados
        //  solapados muestreando BANDAS de la textura — la tinta FLUYE:
        //  la textura es periódica y las bandas avanzan con el flujo — con
        //  perfil fusiforme: raíz → vientre → cabeza), vestido con la
        //  textura que le pasen (la CARNE del arma en el telón de la v6.251;
        //  antes era la piel del Eterno y se llamaba DibujarTira).
        // ==================================================================
        private static void TiraDeCarne(SpriteBatch sb, Vector2[] espina, float grosorRaiz,
            float grosorPunta, Color tinte, float flujo, float grosorCentroAlt,
            Texture2D piel)
        {
            // v6.149 — LA CURA DEL CIELO MUERTO (la letra: «creo que el
            // problema con el mundo interior es que los tentaculos de
            // sombra de tinta al fondo no se muestran»): la v6.145 vistió
            // la tira con LibreriaDeSombras.Masa, que dibuja por los lotes de
            // VFXCore en COORDENADAS DE MUNDO con la matriz del juego —
            // el cielo vive en COORDENADAS DE PANTALLA con la matriz del
            // paisaje: los tentáculos nacían fuera de pantalla
            // (INVISIBLES) y cada Masa CERRABA el lote del cielo → el
            // polvo estelar lanzaba «Draw was called, but Begin has not
            // yet been called» CADA FRAME → el catch apagaba el cielo a
            // los 60 fallos → el interior quedaba NEGRO. LA CURA: el
            // contrato ORIGINAL de la v6.123 — la cinta se dibuja DIRECTO
            // con el sb del cielo (EN PANTALLA, en el lote del llamador:
            // NI UN Begin NI UN End aquí dentro).
            if (espina == null || espina.Length < 3 || tinte.A == 0 || piel == null || piel.IsDisposed) return;
            int n = espina.Length;
            for (int i = 0; i < n - 1; i++)
            {
                float u = i / (float)(n - 1);
                float u1 = (i + 1) / (float)(n - 1);
                Vector2 a = espina[i];
                Vector2 b = espina[i + 1];
                Vector2 mid = (a + b) * 0.5f;
                float len = Vector2.Distance(a, b) + 2.5f;      // el solape mata las juntas
                if (len < 2f) continue;
                float rot = (b - a).ToRotation() + MathHelper.PiOver2;

                // EL PERFIL FUSIFORME (fina → gorda → fina, como Masa)
                float wU = PerfilFusiforme(u);
                float wU1 = PerfilFusiforme(u1);
                float grosor = MathHelper.Lerp(grosorRaiz, grosorPunta, wU);
                float grosor1 = MathHelper.Lerp(grosorRaiz, grosorPunta, wU1);
                if (grosorCentroAlt > 0f)
                {
                    // el grosor del CENTRO declarado aparte (el vientre del titán)
                    grosor = MathHelper.Lerp(grosor, grosorCentroAlt, PerfilFusiforme(u) * 0.6f);
                    grosor1 = MathHelper.Lerp(grosor1, grosorCentroAlt, PerfilFusiforme(u1) * 0.6f);
                }

                // LAS BANDAS (la carne fluye raíz→cabeza): el muestreo se
                // hace al tamaño REAL de la textura viva (sin hardcode del
                // formato): si la carne cambia de tamaño, sigue viva.
                float v0 = Frac01(u * 2.6f + flujo);
                float v1 = Frac01(u1 * 2.6f + flujo);
                if (v1 <= v0) v1 = v0 + 0.02f;                  // nunca hacia atrás
                int texW = piel.Width, texH = piel.Height;
                int y0 = (int)(v0 * (texH - 2));
                int alto = Math.Max(2, (int)((v1 - v0) * (texH - 2)));
                if (y0 + alto > texH) { y0 = texH - alto; }
                var src = new Rectangle(0, y0, texW, alto);

                sb.Draw(piel, mid, src, tinte, rot,
                    new Vector2(texW * 0.5f, alto * 0.5f),
                    new Vector2(grosor / texW, len / alto),
                    SpriteEffects.None, 0f);
            }
        }

        /// <summary>El perfil fusiforme suave (0 en los extremos, 1 al centro).</summary>
        private static float PerfilFusiforme(float u)
        {
            float f = MathF.Sin(u * MathHelper.Pi);
            return f * f * (0.55f + 0.45f * f);
        }

        private static float Frac01(float x)
        {
            float f = x - MathF.Floor(x);
            return f < 0f ? 0f : (f > 0.999f ? 0.999f : f);
        }

        // v6.236 — EL MÓDULO DEL LOOP (v6.120) MURIÓ con los periodos: el
        // telón ya no repite su población a lo ancho del cielo.

        // v6.150 — DibujarOjo MURIÓ (la letra: «sin ojos ni colmillos en
        // el fondo»): el telón del cuerpo del dios es PURA SOMBRA DE
        // PÁGINA — el ojo que mira vive en el PILAR (el minion-ojo), no
        // en el decorado.

        // ==================================================================
        //  LAS TEXTURAS (lazy + null-safe — la armadura de la casa)
        // ==================================================================
        /// <summary>v6.250 — internas: el telón del menú enciende las motas de
        /// tinta del paisaje (las sombras de página traen SU carne de la
        /// librería, VFXCore.Carne, que se hornea sola).</summary>
        internal static bool AsegurarTexturas()
        {
            if (_texturasProbadas && _chispa == null) return false;
            if (_chispa != null) return true;
            try
            {
                _chispa = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Effects/DestelloDeEstrella", (AssetRequestMode)1).Value;
                return _chispa != null;
            }
            catch
            {
                _texturasProbadas = true;
                return false;
            }
        }
    }

    // ======================================================================
    //  EL REGISTRO + LA BRUMA DEL ASTRO (el abrazo del disco del eclipse)
    // ======================================================================
    public class CieloInteriorSistema : ModSystem
    {
        private static CieloInteriorEterno _cielo;

        public override void Load()
        {
            CieloInteriorEterno.Descargado = false;
            if (Main.dedServ) return;
            try
            {
                _cielo = new CieloInteriorEterno();
                SkyManager.Instance["AethonModPrueba:CieloInteriorEterno"] = _cielo;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
            // v6.238 — si el dispositivo gráfico se reinicia (cambio de
            // resolución, pantalla completa), las postales de la bruma se
            // hornean de nuevo: el reinicio las deja sin contenido.
            try { Main.graphics.DeviceReset += AlReiniciarElGrafico; }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
            // LA BRUMA DEL ASTRO: el postfix de DrawSunAndMoon (la posición
            // EXACTA de vanilla — el mismo contrato de
            // AmbienteOleadaSistema.TintarAstros) abrazca el disco del
            // eclipse del interior con la niebla del grimorio.
            Terraria.On_Main.DrawSunAndMoon += BrumaDelSolInterior;
        }

        public override void Unload()
        {
            CieloInteriorEterno.Descargado = true;
            Terraria.On_Main.DrawSunAndMoon -= BrumaDelSolInterior;
            // v6.238 — las postales se sueltan (los campos siguen siendo
            // estáticos de GPU: el barrido de descarga del mod acaba con
            // ellas si aquí quedara algo vivo)
            CieloInteriorEterno.SoltarLasPostales();
            try { if (!Main.dedServ) Main.graphics.DeviceReset -= AlReiniciarElGrafico; }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
            try { RecuerdosDelLibro.Descargar(); }   // v6.195: las siluetas horneadas mueren con el mod
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("RecuerdosDelLibro", exRegistro); }
            try { _cielo?.Reset(); }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
            _cielo = null;
        }

        public override void OnWorldUnload()
        {
            if (Main.dedServ) return;
            try { SkyManager.Instance.Deactivate("AethonModPrueba:CieloInteriorEterno"); }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
            // v6.238 — el reloj de la bruma vuelve a nacer y las postales se sueltan
            try
            {
                CieloInteriorEterno.ReiniciarElReloj();
                CieloInteriorEterno.SoltarLasPostales();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
            try { _cielo?.Reset(); }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
        }

        /// <summary>
        /// EL ACTIVADOR: el cielo del cuerpo vive mientras el interior viva.
        /// </summary>
        public override void PostUpdateWorld()
        {
            if (Main.dedServ || CieloInteriorEterno.Descargado || Main.gameMenu) return;
            try
            {
                // v6.238 — EL RELOJ DE LA BRUMA (una pisada por tick) y, si
                // hay combate, la cocina de sus postales (fuera del dibujo).
                CieloInteriorEterno.PisarElReloj(CieloInteriorEterno.HayCombate(Main.LocalPlayer),
                    Main.GlobalTimeWrappedHourly, Main.windSpeedCurrent, SubmundoGrimorio.PulsoCorazon,
                    _cielo != null ? _cielo.AlfaInterno : 0f);
                CieloInteriorEterno.HornearLasPostales();

                bool dentro = SubmundoGrimorio.Aqui;
                if (dentro && (_cielo == null || !_cielo.ActivoInterno))
                {
                    SkyManager.Instance.Activate("AethonModPrueba:CieloInteriorEterno");
                    // v6.121 — NACE PLENO: dentro del cuerpo del dios el
                    // fondo existe DESDE EL PRIMER FRAME (el fade de 2,4 s
                    // era la pantalla negra de la que se quejó la letra).
                    _cielo?.NacerPleno();
                }
                else if (!dentro && _cielo != null && _cielo.ActivoInterno &&
                         _cielo.AlfaInterno <= 0.02f)
                    SkyManager.Instance.Deactivate("AethonModPrueba:CieloInteriorEterno");
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
        }

        /// <summary>v6.238 — el dispositivo gráfico se reinició: las postales
        /// de la bruma ya no tienen contenido y se hornean de nuevo.</summary>
        private static void AlReiniciarElGrafico(object remitente, EventArgs argumentos)
        {
            try { CieloInteriorEterno.SoltarLasPostales(); }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
        }

        /// <summary>
        /// LA BRUMA DEL SOL DEL ECLIPSE: en el interior, el disco negro
        /// (Sun3 prestado, clavado en el cenit) vive ABIERTO por un aro de
        /// niebla violeta y negra que respira — el ABRAZO de las capas (el
        /// calco del DibujarBrumaDelAstro de AmbienteOleadaSistema, con la
        /// posición EXACTA del decompile).
        /// </summary>
        private static void BrumaDelSolInterior(Terraria.On_Main.orig_DrawSunAndMoon orig, Terraria.Main self,
            Main.SceneArea sceneArea, Color moonColor, Color sunColor, float tempMushroomInfluence)
        {
            orig(self, sceneArea, moonColor, sunColor, tempMushroomInfluence);
            if (!SubmundoGrimorio.Aqui || Main.gameMenu || Main.netMode == NetmodeID.Server) return;
            // v6.238 — el viento congelado mientras el abrazo pinta su bruma
            float? vientoDeAntes = EfectoDeBruma.VientoCongelado;
            try
            {
                EfectoDeBruma.VientoCongelado = CieloInteriorEterno.BrumaCongelada
                    ? CieloInteriorEterno.VientoDeLaBruma : vientoDeAntes;
                // LA POSICIÓN del sol (decompile 81905-81926, EXACTO — el
                // interior clava time=27000: el cenit)
                Texture2D sol = Terraria.GameContent.TextureAssets.Sun.Value;
                int w = sol.Width;
                int num3 = (int)(Main.time / 54000.0 * (sceneArea.totalWidth + w * 2f)) - w;
                double parab = Math.Pow((Main.time / 54000.0 - 0.5) * 2.0, 2.0);   // time 27000 → 0
                int num4 = (int)(sceneArea.bgTopY + parab * 250.0 + 180.0);
                float escala = (float)(1.2 - parab * 0.4) * Main.ForcedMinimumZoom * 1.1f;
                Vector2 pos = new Vector2(num3, num4 + Main.sunModY) + sceneArea.SceneLocalScreenPositionOffset;

                // v6.238 — la bruma del abrazo lee EL RELOJ DE LA BRUMA (se
                // detiene mientras hay combate) y el viento congelado.
                float t = CieloInteriorEterno.RelojDeLaBruma;
                float radio = sol.Width * 0.5f * escala;

                // v6.147 — EL LOTE PROPIO (la cura del crash silencioso del
                // client.log: «Draw was called, but Begin has not yet been
                // called» ×2 al ENTRAR al mundo interior): vanilla llama a
                // DrawSunAndMoon FUERA de su lote de fondo (el hook es de
                // posicionamiento — el disco se dibuja después en lote
                // aparte), y EfectoDeBruma.Bocanilla dibuja DIRECTO sobre
                // Main.spriteBatch → el primer Bocanilla corría con el lote
                // CERRADO y la excepción silenciosa apagaba el cielo (60
                // fallos = _activo=false, el fondo negro de por vida). LA
                // LECCIÓN v6.122 DEL PROPIO ARCHIVO: el que dibuja, abre su
                // lote — SU PROPIO Begin/End con la matriz del juego, y se
                // devuelve EL ESTADO EXACTO que había (abierto→abierto).
                bool loteEstabaAbierto = VFXCore.LoteAbierto;
                if (loteEstabaAbierto) VFXCore.CerrarLoteSiAbierto();
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                try
                {
                // EL NÚCLEO morado que CUBRE el disco + EL VELO negro algo
                // descentrado + EL ANILLO de satélites que orbitan
                EfectoDeBruma.Bocanilla(pos, radio * 1.15f, new Color(96, 62, 158), 4711, t,
                    alpha: 0.50f, quality: 0.8f);
                EfectoDeBruma.Bocanilla(pos + new Vector2(radio * 0.3f, -radio * 0.18f),
                    radio * 0.9f, new Color(20, 10, 34), 8231, t + 37f,
                    alpha: 0.44f, quality: 0.7f);
                for (int i = 0; i < 5; i++)
                {
                    float ang = t * 0.10f + i * MathHelper.TwoPi / 5f;
                    float r = radio * (1.1f + 0.3f * MathF.Sin(t * 0.4f + i * 2.1f));
                    Vector2 p = pos + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.75f) * r;
                    EfectoDeBruma.Bocanilla(p, radio * 0.6f, (i & 1) == 0
                        ? new Color(96, 62, 158) : new Color(20, 10, 34),
                        4700 + i * 11, t + i * 1.7f, alpha: 0.34f, quality: 0.5f);
                }
                }
                finally
                {
                    EfectoDeBruma.VientoCongelado = vientoDeAntes;
                    try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro); }
                    // devolver el estado que vanilla traía (abierto→abierto,
                    // con los parámetros del pase de fondo de vanilla)
                    if (loteEstabaAbierto)
                        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                            SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer,
                            null, Main.Transform);
                }
            }
            catch (System.Exception exRegistro)
            {
                EfectoDeBruma.VientoCongelado = vientoDeAntes;
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CieloInteriorEterno", exRegistro);
            }
        }
    }
}
