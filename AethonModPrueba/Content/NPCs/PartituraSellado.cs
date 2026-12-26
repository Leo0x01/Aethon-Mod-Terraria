// =====================================================================
//  PartituraSellado.cs — v6.191 (N5): LA PARTITURA DE LA BANDA, EN C#.
//  Generado por tools/gen_partitura_sellado_v6191.py desde
//  tools/musica_aethonsellado_v6191.json (la fuente de la verdad).
//  NO EDITAR A MANO: cambiar la banda = regenerar este archivo.
//
//  LA IDEA: la coreografía del dios YA NO respira con su propio reloj
//  sino con EL PULSO DE LA MÚSICA. El reloj: el dios fija t0 el primer
//  tick en que Main.curMusic == su slot (verificado en el IL de
//  Main.UpdateAudio 2026.09.3.1: curMusic = newMusic y el Play() del
//  track ocurren EN EL MISMO TICK — scripts/reloj_musical_v6191.py);
//  en servidor dedicado UpdateAudio no corre y el reloj nace con el
//  dios. El pulso de 100 BPM = 36 ticks (0,6 s) y TODO lo coreográfico
//  se cuenta en pulsos: el telegrafo dura un número ENTERO de pulsos,
//  el impacto cae EN el pulso (el tiempo fuerte), el brío y el color
//  de los ataques siguen la SECCIÓN que suena.
// =====================================================================

using Microsoft.Xna.Framework;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.NPCs
{
    /// <summary>La banda «Aethon Sellado» v6.191 tal como la lee el dios:
    /// secciones con su color y su brío, y los golpes de la percusión
    /// en ticks. Es el ESPEJO C# del JSON de la banda (el sim lo
    /// verifica 1:1).</summary>
    public static class PartituraSellado
    {
        /// <summary>Los ticks por pulso (100.0 BPM → 36 t).</summary>
        public const int TickPorPulso = 36;
        /// <summary>Los ticks del compás (4/4 → 144 t).</summary>
        public const int TicksPorCompas = 144;
        /// <summary>La vuelta entera de la pista (4608 t = 76.8 s).</summary>
        public const int TicksVuelta = 4608;

        /// <summary>Las secciones de la banda (el orden ES el índice).</summary>
        public enum Seccion : byte
        {
            Ninguna = 0,   // sin música (o sin reloj)
            Despierta = 1,   // El Sello Despierta · 0–576 t
            Tema = 2,   // El Tema del Grimorio · 576–1728 t
            Vacio = 3,   // El Vacío Mira · 1728–2880 t
            Climax = 4,   // El Clímax del Sello · 2880–4032 t
            SilencioFinal = 5,   // El Silencio Sellado · 4032–4608 t
        }

        // ── LOS LÍMITES (en ticks, sobre la vuelta) ──
        public static readonly int[] SeccionDesde = { -1,
            0, 576, 1728, 2880, 4032 };
        public static readonly int[] SeccionHasta = { -1,
            576, 1728, 2880, 4032, 4608 };
        // ── LOS COLORES (la sección pinta el cine del dios) ──
        public static readonly Color[] SeccionColor = { Color.White,
            new Color(128, 96, 255), new Color(255, 176, 64), new Color(96, 200, 255), new Color(255, 80, 80), new Color(205, 205, 225) };
        // ── EL BRÍO (0 = quieta · 1 = clímax: mueve la frecuencia de los
        //    ataques y el ánimo del vuelo) ──
        public static readonly float[] SeccionBrio = { 0f,
            0.15f, 0.45f, 0.65f, 1.00f, 0.20f };

        /// <summary>Los 293 golpes de la percusión (tick → la
        /// sección/impacto que el dios acentúa). Banco «bat».</summary>
        public static readonly int[] GolpeTick = new int[]
        {
            432, 441, 450, 459, 468, 477, 486, 495, 504, 513, 522, 531,
            540, 549, 558, 567, 576, 576, 576, 576, 612, 630, 648, 648,
            684, 684, 702, 720, 720, 720, 756, 774, 792, 792, 828, 828,
            846, 864, 864, 864, 900, 918, 936, 936, 972, 972, 990, 1008,
            1008, 1008, 1044, 1062, 1080, 1080, 1116, 1116, 1116, 1120, 1125, 1130,
            1134, 1134, 1138, 1143, 1148, 1152, 1152, 1152, 1188, 1206, 1224, 1224,
            1260, 1260, 1278, 1296, 1296, 1296, 1332, 1350, 1368, 1368, 1404, 1404,
            1422, 1440, 1440, 1440, 1476, 1494, 1512, 1512, 1548, 1548, 1566, 1584,
            1584, 1584, 1620, 1638, 1656, 1656, 1692, 1692, 1692, 1696, 1701, 1706,
            1710, 1710, 1714, 1719, 1724, 1728, 1962, 2250, 2304, 2538, 2736, 2745,
            2754, 2763, 2772, 2781, 2790, 2799, 2808, 2817, 2826, 2826, 2835, 2844,
            2853, 2862, 2871, 2880, 2880, 2880, 2880, 2880, 2880, 2907, 2916, 2916,
            2916, 2934, 2952, 2952, 2952, 2970, 2988, 2988, 2988, 3006, 3015, 3024,
            3024, 3024, 3051, 3060, 3060, 3060, 3078, 3096, 3096, 3096, 3114, 3132,
            3132, 3132, 3150, 3159, 3168, 3168, 3168, 3195, 3204, 3204, 3204, 3222,
            3240, 3240, 3240, 3258, 3276, 3276, 3276, 3294, 3303, 3312, 3312, 3312,
            3339, 3348, 3348, 3348, 3366, 3384, 3384, 3384, 3402, 3420, 3420, 3420,
            3420, 3424, 3429, 3434, 3438, 3438, 3442, 3447, 3447, 3452, 3456, 3456,
            3456, 3456, 3483, 3492, 3492, 3492, 3510, 3528, 3528, 3528, 3546, 3564,
            3564, 3564, 3582, 3591, 3600, 3600, 3600, 3627, 3636, 3636, 3636, 3654,
            3672, 3672, 3672, 3690, 3708, 3708, 3708, 3726, 3735, 3744, 3744, 3744,
            3771, 3780, 3780, 3780, 3798, 3816, 3816, 3816, 3834, 3852, 3852, 3852,
            3870, 3879, 3888, 3888, 3888, 3915, 3924, 3924, 3924, 3942, 3960, 3960,
            3960, 3978, 3996, 3996, 3996, 3996, 4000, 4005, 4010, 4014, 4014, 4018,
            4023, 4023, 4028, 4032, 4032,
        };

        /// <summary>La sección que suena en el tick t de la vuelta
        /// (mod TicksVuelta). Ninguna (0) si el reloj no arrancó.</summary>
        public static Seccion SeccionEn(int t)
        {
            int u = ((t % TicksVuelta) + TicksVuelta) % TicksVuelta;
            for (int i = 1; i < SeccionDesde.Length; i++)
            {
                if (u >= SeccionDesde[i] && u < SeccionHasta[i])
                    return (Seccion)i;
            }
            return Seccion.Ninguna;
        }

        /// <summary>El brío de la sección que suena (0 si silencio).</summary>
        public static float BrioEn(int t)
        {
            int i = (int)SeccionEn(t);
            return i <= 0 ? 0f : SeccionBrio[i];
        }

        /// <summary>El color de la sección que suena.</summary>
        public static Color ColorEn(int t)
        {
            int i = (int)SeccionEn(t);
            return i <= 0 ? Color.White : SeccionColor[i];
        }

        /// <summary>¿El tick t ES un golpe de la percusión? (búsqueda
        /// lineal por ventana: los golpes están ordenados).</summary>
        public static bool EsGolpe(int t, int ventana = 3)
        {
            int u = ((t % TicksVuelta) + TicksVuelta) % TicksVuelta;
            for (int i = 0; i < GolpeTick.Length; i++)
            {
                int g = GolpeTick[i];
                if (g > u + ventana) return false;
                if (u >= g - ventana && u <= g + ventana) return true;
            }
            return false;
        }

        /// <summary>El PRÓXIMO golpe en o después del tick t (para
        /// cuantizar un impacto al golpe más cercano).</summary>
        public static int ProximoGolpe(int t)
        {
            int u = ((t % TicksVuelta) + TicksVuelta) % TicksVuelta;
            foreach (int g in GolpeTick)
                if (g >= u) return g;
            return GolpeTick.Length > 0 ? GolpeTick[0] + TicksVuelta : u;
        }
    }
}
