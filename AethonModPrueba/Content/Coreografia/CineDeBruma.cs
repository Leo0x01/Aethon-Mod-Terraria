using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Coreografia
{
    /// <summary>
    /// CineDeBruma — v6.201 — LA CÁMARA DE LA PRESENTACIÓN (la carta: «el jefe
    /// necesita una cinematica de presentacion, en donde aparece de un cumulo
    /// de bruma, la camara se centra en el cumulo de bruma y de ahi aparece
    /// el jefe»).
    ///
    /// CÓMO TRABAJA: no tiene estado propio que viajar por la red. Cada frame
    /// BUSCA al dios en su nacimiento (el estado y su reloj ya viajan en los
    /// ai del NPC) y deriva de ahí el peso de la cámara:
    ///
    ///   · 0 → 64 t     LA CÁMARA VA: se desliza hasta el cúmulo.
    ///   · 64 → 246 t   LA CÁMARA EN EL CÚMULO: el dios emerge delante de ella.
    ///   · 246 → 296 t  LA CÁMARA VUELVE al jugador.
    ///
    /// La pantalla solo se toca desde ModifyScreenPosition (el gancho propio
    /// de la cámara): jamás desde la lógica. Un jugador solo o cada cliente
    /// montan SU cine con el reloj que reciben; si el dios desaparece a
    /// mitad (o el jugador local muere), el peso se apaga solo en una
    /// fracción de segundo — sin corte seco.
    /// </summary>
    public class CineDeBruma : ModSystem
    {
        /// <summary>CUÁNTO DURA el nacimiento del dios (ticks) — el reloj de la cinemática.</summary>
        public const int DURACION = 300;
        /// <summary>El dios empieza a salir de la bruma.</summary>
        public const int T_EMERGE = 130;
        /// <summary>LA MIRADA: el ojo se abre y la tinta estalla en anillo.</summary>
        public const int T_MIRADA = 200;
        /// <summary>La cámara empieza a volver.</summary>
        public const int T_VUELTA = 246;

        private const int T_ARRANQUE = 8;      // un respiro antes de moverse
        private const int T_LLEGADA = 64;      // ya está en el cúmulo
        private const int T_FIN = 296;         // ya volvió

        private static float _peso;            // el peso actual de la cámara (0..1)
        private static int _diosVisto = -1;    // el whoAmI del dios de la última búsqueda
        private static float _relojVisto = -1f;
        private static float _reloj;           // el reloj de dibujo (se adelanta entre paquetes)
        private static float _meta;            // el peso que toca este frame
        private static Vector2 _foco;          // el último centro del cúmulo (la cámara vuelve desde él)

        /// <summary>La envolvente del cine: 0 fuera del nacimiento, 1 con la cámara en el cúmulo.</summary>
        public static float Envolvente(float t)
        {
            if (t < T_ARRANQUE) return 0f;
            if (t < T_LLEGADA) return Suave((t - T_ARRANQUE) / (T_LLEGADA - T_ARRANQUE));
            if (t < T_VUELTA) return 1f;
            if (t < T_FIN) return 1f - Suave((t - T_VUELTA) / (T_FIN - T_VUELTA));
            return 0f;
        }

        private static float Suave(float x)
        {
            x = MathHelper.Clamp(x, 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        /// <summary>El dios que está naciendo ahora (null si no hay ninguno).</summary>
        public static NPC DiosNaciendo()
        {
            for (int i = 0; i < Main.npc.Length; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.ModNPC is global::AethonModPrueba.Content.NPCs.AethonSellado dios
                    && dios.EnPresentacion)
                    return n;
            }
            return null;
        }

        public override void ModifyScreenPosition()
        {
            if (Main.gameMenu || Main.netMode == NetmodeID.Server || Main.dedServ) return;
            if (Main.screenWidth <= 0 || Main.screenHeight <= 0) return;

            _meta = 0f;
            NPC dios = DiosNaciendo();
            if (dios != null && !Main.LocalPlayer.dead)
            {
                // EL RELOJ DE DIBUJO: en SP es el ai exacto; en multijugador los
                // ai llegan a saltos y aquí se adelanta un tick por frame
                float relojDios = dios.ai[1];
                if (dios.whoAmI != _diosVisto || relojDios != _relojVisto)
                {
                    _diosVisto = dios.whoAmI;
                    _relojVisto = relojDios;
                    _reloj = relojDios;
                }
                else if (Main.netMode == NetmodeID.MultiplayerClient) _reloj += 1f;

                _meta = Envolvente(_reloj);
                _foco = dios.Center;
            }
            else _diosVisto = -1;
            // SIN DIOS se conserva el ÚLTIMO foco: si el dios se va (o muere el
            // jugador local) a mitad del cine, la cámara vuelve desde donde
            // estaba en vez de saltar hacia el origen del mundo
            Vector2 foco = _foco;

            // el peso persigue su meta (llega en ~6 t, se apaga en ~25: sin saltos)
            _peso += (_meta - _peso) * (_meta > _peso ? 0.20f : 0.14f);
            if (_meta <= 0f && _peso < 0.004f) { _peso = 0f; return; }
            if (_peso <= 0.004f) return;

            // LA LEY: la pantalla se centra en el cúmulo (con tope, por si el
            // jugador se alejó corriendo antes de que naciera)
            Vector2 centroPantalla = Main.screenPosition
                + new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
            Vector2 correccion = (foco - centroPantalla) * _peso;
            float tope = 1500f * _peso;
            if (correccion.LengthSquared() > tope * tope)
                correccion = Vector2.Normalize(correccion) * tope;
            Main.screenPosition += correccion;
        }

        public override void OnWorldUnload() { _peso = 0f; _diosVisto = -1; _foco = Vector2.Zero; }
        public override void Unload() { _peso = 0f; _diosVisto = -1; _foco = Vector2.Zero; }
    }
}
