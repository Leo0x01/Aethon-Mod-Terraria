using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Effects.Bruma;
using AethonMod.Content.VFX;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  v6.237 — LAS BRUMAS DEL ATAQUE DEFINITIVO.
    //
    //  La carta: «este grito y ondas expansivas hacen que del centro del
    //  jefe una onda densa de bruma se expanda hasta mas alla de los bordes
    //  de la pantalla y es esta onda de bruma densa la que creara los limites
    //  circulares»; «cuando el jefe se oculta dentro de la geometria este
    //  debe desaparecer en bruma densa, la bruma lo oculta y cuando se va la
    //  bruma ya no esta ahi, solo esta la geometria»; «al crear la geometria
    //  esta se crea en bruma y cada cambio tambien se hace con una transicion
    //  de brumas».
    //
    //  TODO ES DIBUJO: no guarda estado entre frames. Cada bruma sale del
    //  RELOJ DE LA FASE (que corre también en los clientes), así que en
    //  todas las máquinas se ve lo mismo:
    //
    //   · LA OLA DEL GRITO — un frente denso que nace en el centro del dios,
    //     crece linealmente hasta 2600 px (más allá de la pantalla) en 110
    //     ticks y se disipa en 40. El aro nace cuando este frente pasa por
    //     sus 2000 px (AethonSellado.AlfaDelAroEn).
    //   · EL DIOS QUE SE FUNDE — la nube que cubre el ancla mientras el
    //     libro se apaga y el cubo nace; al irse la bruma solo queda la
    //     geometría rodeada por los ojos.
    //   · LAS FIGURAS — cada figura nace entre brumas y muere entre brumas
    //     (la implosión), y la bruma de una muerte es la del nacimiento
    //     siguiente: el cambio de figura nunca se ve en seco.
    //   · EL ESTALLIDO — la nube violenta del final de la explosión.
    //   · EL REGRESO — la bruma entrega al dios en la fase CÁMARA y lo
    //     acompaña unos ticks en el grimorio.
    //
    //  UN SOLO LOTE DE MASA para todas (EfectoDeBruma.BeginMass): sale con
    //  el lote del juego CERRADO — el PreDraw lo devuelve al final.
    // ======================================================================
    public partial class AethonSellado
    {
        /// <summary>Los jirones del frente de la ola del grito (cuando el
        /// frente es pequeño se usan menos: se apiñan en el centro).</summary>
        private const int JironesDeLaOla = 72;

        /// <summary>(los clientes) cuántas ondas del grito ya se oyeron y
        /// dibujaron en esta fase: la IA del dios no corre en su máquina.</summary>
        private int _defOndasVistas;
        private bool _defGritoVisto;

        /// <summary>LA OLA DEL GRITO: cuánto dura la bruma de su frente (0..1).
        /// Nace con el grito, está entera hasta el tick 110 (2600 px) y se
        /// disipa en los 40 ticks siguientes.</summary>
        internal static float DensidadDeLaOlaDelGrito(int reloj)
        {
            if (reloj < 0) return 0f;
            float sube = MathHelper.Clamp(reloj / 20f, 0f, 1f);
            float baja = 1f - Suave01((reloj - GRITO_BRUMA_TERMINA) / (float)GRITO_BRUMA_SE_VA);
            return sube * baja;
        }

        /// <summary>LA BRUMA DEL CENTRO (el ancla: el dios y la geometría):
        /// cuánto lo cubre (0..1) en cada fase y tick.</summary>
        internal static float DensidadDeLaBrumaDelCentro(byte fase, int reloj)
        {
            if (reloj < 0) return 0f;
            switch (fase)
            {
                case D_OJOS:
                    // el dios se funde (30 → 60), la bruma lo tapa mientras el
                    // cubo nace y sube, y se va (100 → 130): queda la geometría
                    return Suave01((reloj - DEF_RAYOS_NACEN) / 30f) * (1f - Suave01((reloj - 100f) / 30f));
                case D_CUBO:
                case D_DODECAEDRO:
                case D_ICOSAEDRO:
                {
                    // nace entre brumas y muere entre brumas
                    float nace = 1f - Suave01(reloj / (fase == D_CUBO ? 40f : 60f));
                    int implosion = EntraLaImplosion(fase);
                    float muere = implosion > 0 ? Suave01((reloj - implosion) / 30f) : 0f;
                    return MathF.Max(nace, muere);
                }
                case D_EXPLOSION:
                {
                    float nace = 1f - Suave01(reloj / 30f);
                    float estalla = Suave01((reloj - DEF_ESTALLA_EN) / 10f) * (1f - Suave01((reloj - DEF_ESTALLA_EN - 10f) / 40f));
                    return MathF.Max(nace, estalla);
                }
                case D_CAMARA:
                    return MathHelper.Lerp(1f, 0.45f, Suave01(reloj / 30f));
                case D_GRIMORIO:
                    return reloj < 30 ? 0.45f * (1f - Suave01(reloj / 30f)) : 0f;
                default:
                    return 0f;
            }
        }

        /// <summary>LA ENTRADA: las brumas del definitivo de este frame (y, en
        /// los clientes, el eco del grito y de sus ondas). Lo llama PreDraw,
        /// encima del dios.</summary>
        private void DibujarLaBrumaDelDefinitivo(float t)
        {
            if (Main.netMode == NetmodeID.Server) return;
            if (!DefinitivoActivo)
            {
                _defOndasVistas = 0;
                _defGritoVisto = false;
                return;
            }
            if (Main.netMode == NetmodeID.MultiplayerClient) EcoDelGritoEnLaRed();

            int r = Math.Max(0, _mDefReloj);
            int semilla = NPC.whoAmI * 31 + 7;
            float ola = _mDefFase == D_GRITO ? DensidadDeLaOlaDelGrito(r) : 0f;
            float centro = DensidadDeLaBrumaDelCentro(_mDefFase, r);
            if (ola <= 0.01f && centro <= 0.01f) return;

            Vector2 pantalla = Main.screenPosition;
            Vector2 ancla = _mDefAncla - pantalla;
            // en el grimorio el dios ya persigue a su presa: su bruma lo sigue
            Vector2 nudo = _mDefFase == D_GRIMORIO ? NPC.Center - pantalla : ancla;
            Vector2 cuadro = new Vector2(Main.screenWidth, Main.screenHeight);

            VFXCore.CerrarLoteSiAbierto();
            try
            {
                EfectoDeBruma.BeginMass();
                if (ola > 0.01f) DibujarLaOlaDelGrito(ancla, cuadro, ola, RadioDelFrenteDeBruma(r), t, semilla);
                if (centro > 0.01f) DibujarLaBrumaDelCentro(nudo, centro, t, semilla);
            }
            catch (Exception ex)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.Definitivo.Bruma", ex); }
            finally
            {
                try { Main.spriteBatch.End(); }
                catch (Exception ex)
                { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.Definitivo.Bruma", ex); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        /// <summary>LA OLA DEL GRITO: jirones densos sobre el frente que se
        /// expande (dos filas: el frente y su cola), más gruesos cuanto más
        /// lejos — la circunferencia crece. Solo se dibujan los que caen en
        /// la pantalla.</summary>
        private static void DibujarLaOlaDelGrito(Vector2 ancla, Vector2 cuadro, float densidad, float frente, float t, int semilla)
        {
            int jirones = (int)(JironesDeLaOla * MathHelper.Clamp(frente / 300f, 0.15f, 1f));
            float paso = MathHelper.TwoPi / jirones;
            float tam = MathF.Max(54f, frente * 0.085f);
            float margen = tam * 1.6f;
            for (int k = 0; k < jirones; k++)
            {
                float h1 = VFXCore.Hash01(semilla, k, 211);
                float h2 = VFXCore.Hash01(semilla, k, 223);
                float ang = k * paso + t * (0.05f + 0.06f * h2);
                Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                for (int fila = 0; fila < 2; fila++)
                {
                    float radio = frente - fila * 130f * (0.6f + 0.8f * h1);
                    if (radio < 0f) continue;
                    Vector2 p = ancla + dir * radio * (0.94f + 0.12f * h2);
                    if (p.X < -margen || p.Y < -margen || p.X > cuadro.X + margen || p.Y > cuadro.Y + margen) continue;
                    EfectoDeBruma.Cloud(p, tam * (fila == 0 ? 1f : 0.8f) * (0.8f + 0.4f * h1),
                        (k + fila) % 3 == 0 ? LibreriaDeSombras.HumoVioleta : LibreriaDeSombras.HumoNegro,
                        semilla + 700 + k + fila * 100, t, 2, (fila == 0 ? 0.80f : 0.42f) * densidad);
                }
            }
        }

        /// <summary>LA BRUMA DEL CENTRO: el corazón denso del ancla (con su
        /// aliento violáceo) y seis satélites a su alrededor; mientras el
        /// cubo nace, otra nube en su cuna debajo del dios.</summary>
        private void DibujarLaBrumaDelCentro(Vector2 ancla, float densidad, float t, int semilla)
        {
            float late = 1f + 0.05f * MathF.Sin(t * 1.9f);
            NubeDensa(ancla, 118f * late, densidad, t, semilla + 900, 7);
            for (int k = 0; k < 6; k++)
            {
                float h1 = VFXCore.Hash01(semilla, k, 251);
                float h2 = VFXCore.Hash01(semilla, k, 257);
                Vector2 p = ancla + new Vector2((h1 - 0.5f) * 190f * late, (h2 - 0.5f) * 160f * late)
                    + new Vector2(MathF.Sin(t * 0.8f + k * 2.1f) * 9f, MathF.Cos(t * 0.7f + k * 1.7f) * 7f);
                NubeDensa(p, 46f + 30f * h1, densidad, t, semilla + 950 + k, 3);
            }
            // LA CUNA DEL CUBO: la bruma también cubre el punto donde nace y
            // sube (la fase de los ojos, del tick 60 al 110)
            int r = _mDefReloj;
            if (_mDefFase == D_OJOS && r >= DEF_CUBO_NACE && r < DEF_RAYOS_MUEREN)
            {
                float sube = Suave01((r - DEF_CUBO_NACE) / (float)(DEF_RAYOS_MUEREN - DEF_CUBO_NACE));
                Vector2 cuna = ancla + new Vector2(0f, DEF_NACIMIENTO_Y * (1f - sube));
                NubeDensa(cuna, 104f * late, densidad, t, semilla + 980, 5);
            }
        }

        /// <summary>Una nube densa de la casa: la masa negra (la tinta) con
        /// su núcleo violáceo — el mismo par del cúmulo del nacimiento.</summary>
        private static void NubeDensa(Vector2 p, float radio, float densidad, float t, int semilla, int racimos)
        {
            if (densidad <= 0.01f) return;
            EfectoDeBruma.Cloud(p, radio, LibreriaDeSombras.HumoNegro, semilla, t, racimos, alpha: 0.74f * densidad);
            EfectoDeBruma.Cloud(p + new Vector2(MathF.Sin(t * 0.7f) * 12f, -10f), radio * 0.66f,
                LibreriaDeSombras.HumoVioleta, semilla + 31, t * 0.85f, 3, alpha: 0.32f * densidad);
        }

        /// <summary>v6.237 — EL ECO DEL GRITO EN LOS CLIENTES: la IA del dios
        /// solo corre en la máquina que manda, así que el temblor, el flash,
        /// el rugido y los frentes visibles de las ondas se disparan aquí,
        /// con el reloj de la fase que el cliente adelanta en el dibujo.</summary>
        private void EcoDelGritoEnLaRed()
        {
            if (_mDefFase != D_GRITO)
            {
                _defOndasVistas = 0;
                _defGritoVisto = false;
                return;
            }
            if (!_defGritoVisto)
            {
                _defGritoVisto = true;
                SonarJefe("Sellado_Rugido", 1.0f);
                Pantalla.Sacudir(7f, 0.7f, "Sellado-grito");
                Pantalla.Flash(new Color(255, 226, 150), 0.35f, 0.4f);
                Pantalla.Vineta(0.5f, 2.5f);
            }
            while (_defOndasVistas < GRITO_ONDAS
                && _mDefReloj >= GRITO_ONDA_PRIMERA + _defOndasVistas * GRITO_ONDA_CADA)
            {
                int onda = _defOndasVistas++;
                SonarJefe("Sellado_Rugido", 0.75f, 0.22f * onda);
                Pantalla.OndaExpansiva(_mDefAncla, GRITO_ONDA_ALCANCE,
                    GRITO_ONDA_ALCANCE / GRITO_ONDA_POR_TICK / 60f, new Color(255, 226, 150), 26f);
            }
        }
    }
}
