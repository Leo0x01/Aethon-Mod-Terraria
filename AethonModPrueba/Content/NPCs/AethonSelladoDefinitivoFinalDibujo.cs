using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Effects.Bruma;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  v6.250 — EL DIBUJO DEL FINAL DEL ATAQUE DEFINITIVO.
    //
    //  Lo llama el PreDraw del dios, justo después de sus brumas (que salen
    //  con el lote del juego CERRADO): este archivo también sale con el lote
    //  CERRADO, que es lo que el resto del PreDraw espera.
    //
    //  TODO SALE DEL RELOJ DE LA FASE: ninguna máquina guarda estado de este
    //  dibujo, así que en todas se ve lo mismo.
    //
    //   · LA BRUMA QUE SE TRAGA AL DIOS — en el grito final el cuerpo se
    //     deshace en una nube densa que crece hasta 440 px; en la fase BRUMA
    //     esa nube se contrae, cada vez más rápido, hasta un punto, y el
    //     último resto se apaga alrededor del agujero que nace.
    //   · LO QUE TRAGA EL AGUJERO — 150 motas doradas dibujadas por código
    //     (inofensivas: las que hieren son proyectiles de verdad) que caen en
    //     espiral, despacio al principio y disparadas al llegar a la garganta.
    //   · EL ESTALLIDO — el chispazo del primer momento y los diez anillos de
    //     las ondas, dibujados EXACTAMENTE donde está cada frente (la misma
    //     cuenta que hiere y empuja: lo que se ve es lo que golpea).
    // ======================================================================
    public partial class AethonSellado
    {
        /// <summary>«se contrae en un punto»: el radio al que llega la nube
        /// antes de apagarse (más chica ya no se ve como bruma).</summary>
        internal const float FINAL_BRUMA_PUNTO = 64f;

        /// <summary>Las motas doradas (inofensivas) que caen al agujero.</summary>
        private const int MOTAS_TRAGADAS = 150;

        /// <summary>Los rayos del chispazo con que arranca el estallido.</summary>
        private const int RAYOS_DEL_ESTALLIDO = 48;

        /// <summary>LOS TICKS DEL AGUJERO desde que nace (sigue contando en
        /// la implosión y en el colapso: las motas no empiezan de cero). Es
        /// −1 si el agujero todavía no nació o ya murió.</summary>
        internal static int EdadDelAgujeroFinal(byte fase, int reloj)
        {
            if (reloj < 0) return -1;
            if (fase == D_AGUJERO) return reloj;
            if (fase == D_IMPLOSION) return DURACION_AGUJERO + reloj;
            if (fase == D_COLAPSO) return DURACION_AGUJERO + DURACION_IMPLOSION + reloj;
            return -1;
        }

        /// <summary>EL RADIO DE LA BRUMA DEL FINAL (px) en cada fase y tick
        /// (0 si no hay nube). Cuenta pura del reloj.</summary>
        internal static float RadioDeLaBrumaFinal(byte fase, int reloj)
        {
            if (reloj < 0) return 0f;
            switch (fase)
            {
                case D_GRITO_FINAL:
                    // el cuerpo se parte desde el tick 10: la nube nace chica y
                    // crece hasta su tamaño pleno
                    return MathHelper.Lerp(46f, FINAL_BRUMA_RADIO,
                        Suave01(MathHelper.Clamp((reloj - FINAL_EL_CUERPO_SE_PARTE) / 30f, 0f, 1f)));
                case D_BRUMA:
                    // «se empieza a contraer en un punto justo en el centro»:
                    // suave al principio, cada vez más rápida hacia el punto
                    return MathHelper.Lerp(FINAL_BRUMA_RADIO, FINAL_BRUMA_PUNTO,
                        Suave01(reloj / (float)(DURACION_BRUMA - 1)));
                case D_AGUJERO:
                    // el último resto se apaga alrededor del agujero que nace
                    return reloj < FINAL_BRUMA_RESIDUO
                        ? FINAL_BRUMA_PUNTO * (1f - Suave01(reloj / (float)FINAL_BRUMA_RESIDUO))
                        : 0f;
                default:
                    return 0f;
            }
        }

        /// <summary>Cuánto cubre LA BRUMA DEL FINAL (0..1) en cada fase y
        /// tick. Cuenta pura del reloj.</summary>
        internal static float DensidadDeLaBrumaFinal(byte fase, int reloj)
        {
            if (reloj < 0) return 0f;
            switch (fase)
            {
                case D_GRITO_FINAL:
                    return Suave01(MathHelper.Clamp((reloj - 4f) / 14f, 0f, 1f));
                case D_BRUMA:
                    return 1f;
                case D_AGUJERO:
                    return reloj < FINAL_BRUMA_RESIDUO ? 1f - Suave01(reloj / (float)FINAL_BRUMA_RESIDUO) : 0f;
                default:
                    return 0f;
            }
        }

        /// <summary>Dónde está la mota <paramref name="k"/> del enjambre: el
        /// radio al que nace y lo que tarda en caer (deterministas).</summary>
        private static void LeyDeLaMota(int semilla, int k, out float periodo, out float lejos, out float giro)
        {
            periodo = MathHelper.Lerp(46f, 96f, VFXCore.Hash01(semilla, k, 281));
            lejos = MathHelper.Lerp(360f, 980f, VFXCore.Hash01(semilla, k, 293));
            giro = VFXCore.Hash01(semilla, k, 283) * MathHelper.TwoPi;
        }

        /// <summary>El punto de la espiral de una mota cuando ha recorrido
        /// <paramref name="u"/> de su caída (0..1): cae despacio y se
        /// dispara al llegar a la garganta, girando cada vez más rápido.</summary>
        private static Vector2 PuntoDeLaMota(Vector2 ancla, float lejos, float giro, float u)
        {
            float radio = (lejos - FINAL_LA_GARGANTA) * (1f - u * u) + FINAL_LA_GARGANTA;
            float angulo = giro + u * u * 3.4f;
            return ancla + angulo.ToRotationVector2() * radio;
        }

        /// <summary>LA ENTRADA DEL FINAL: el dibujo del dios lo llama después
        /// de sus brumas. Sale con el lote del juego CERRADO.</summary>
        private void DibujarElFinalDelDefinitivo(float t)
        {
            if (Main.netMode == NetmodeID.Server || !DefinitivoActivo) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) EcoDelFinalEnLaRed();

            byte fase = _mDefFase;
            int r = Math.Max(0, _mDefReloj);
            float nube = DensidadDeLaBrumaFinal(fase, r);
            float radioDeLaNube = RadioDeLaBrumaFinal(fase, r);
            int edadDelAgujero = EdadDelAgujeroFinal(fase, r);
            bool estallando = fase == D_ESTALLIDO;
            if (nube <= 0.01f && edadDelAgujero < 0 && !estallando) return;

            Vector2 ancla = _mDefAncla - Main.screenPosition;
            Vector2 cuadro = new Vector2(Main.screenWidth, Main.screenHeight);
            int semilla = NPC.whoAmI * 31 + 7;

            VFXCore.CerrarLoteSiAbierto();
            try
            {
                // LA NUBE: el mismo lote de masa (AlphaBlend: el humo que
                // oculta) de las demás brumas del dios
                if (nube > 0.01f)
                {
                    EfectoDeBruma.BeginMass();
                    DibujarLaNubeDelFinal(ancla, radioDeLaNube, nube, t, semilla);
                    Main.spriteBatch.End();
                    VFXCore.CerrarLoteSiAbierto();
                }

                // LAS LÍNEAS: un solo lote aditivo de mundo
                if (edadDelAgujero >= 0 || estallando)
                {
                    Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                        SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                        null, Main.GameViewMatrix.TransformationMatrix);
                    if (edadDelAgujero >= 0) DibujarLasMotasTragadas(ancla, edadDelAgujero, cuadro, semilla);
                    if (estallando) DibujarElEstallidoDelFinal(ancla, r, t, cuadro, semilla);
                    Main.spriteBatch.End();
                }
            }
            catch (Exception ex)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Definitivo.Final", ex); }
            finally
            {
                try { VFXCore.CerrarLoteSiAbierto(); }
                catch (Exception exCierre)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Definitivo.Final", exCierre); }
            }
        }

        /// <summary>LA NUBE DEL FINAL: el corazón denso y sus satélites
        /// repartidos por el radio (la nube se encoge entera: todo escala con
        /// el radio, así el punto final es de verdad un punto).</summary>
        private static void DibujarLaNubeDelFinal(Vector2 centro, float radio, float densidad, float t, int semilla)
        {
            if (radio < 4f) return;
            float late = 1f + 0.05f * MathF.Sin(t * 1.9f);
            float R = radio * late;
            NubeDensa(centro, R * 0.60f, densidad, t, semilla + 1200, 7);
            int satelites = R > 220f ? 10 : 6;
            for (int k = 0; k < satelites; k++)
            {
                float h1 = VFXCore.Hash01(semilla, k, 271);
                float h2 = VFXCore.Hash01(semilla, k, 277);
                float angulo = k * MathHelper.TwoPi / satelites + t * 0.12f + h1;
                Vector2 p = centro + angulo.ToRotationVector2() * (R * (0.42f + 0.22f * h2));
                NubeDensa(p, R * (0.34f + 0.14f * h1), densidad, t, semilla + 1250 + k, 4);
            }
        }

        /// <summary>LAS MOTAS QUE CAEN AL AGUJERO: cada una nace lejos, tarda
        /// su propio periodo en caer y vuelve a nacer (el enjambre no se
        /// apaga en los cinco segundos). Se dibujan como un trazo corto
        /// detrás de la mota. Sobre el lote ADITIVO de mundo.</summary>
        private static void DibujarLasMotasTragadas(Vector2 ancla, int edad, Vector2 cuadro, int semilla)
        {
            for (int k = 0; k < MOTAS_TRAGADAS; k++)
            {
                LeyDeLaMota(semilla, k, out float periodo, out float lejos, out float giro);
                float u = ((edad + VFXCore.Hash01(semilla, k, 297) * periodo) % periodo) / periodo;
                Vector2 p = PuntoDeLaMota(ancla, lejos, giro, u);
                if (p.X < -60f || p.Y < -60f || p.X > cuadro.X + 60f || p.Y > cuadro.Y + 60f) continue;

                float uAtras = Math.Max(0f, u - 5f / periodo);
                Vector2 cola = PuntoDeLaMota(ancla, lejos, giro, uAtras);
                if (Vector2.DistanceSquared(cola, p) < 0.5f) continue;

                float a = Suave01(u / 0.12f) * (0.55f + 0.45f * u);
                Color otra = new Color(255, 214, 150, 0);
                Color punta = new Color(255, 214 + (int)(35f * u), 150, (int)(215f * a));
                Terraria.Utils.DrawLine(Main.spriteBatch, cola, p, otra, punta, 1.6f + 1.8f * u);
            }
        }

        /// <summary>EL ESTALLIDO: el chispazo de rayos del arranque y los
        /// diez anillos de las ondas. Sobre el lote ADITIVO de mundo.</summary>
        private static void DibujarElEstallidoDelFinal(Vector2 ancla, int r, float t, Vector2 cuadro, int semilla)
        {
            // EL CHISPAZO
            if (r < 30)
            {
                float avanza = Suave01(r / 30f);
                float seApaga = 1f - avanza;
                for (int k = 0; k < RAYOS_DEL_ESTALLIDO; k++)
                {
                    float h1 = VFXCore.Hash01(semilla, k, 307);
                    float h2 = VFXCore.Hash01(semilla, k, 311);
                    float h3 = VFXCore.Hash01(semilla, k, 313);
                    Vector2 dir = (k * MathHelper.TwoPi / RAYOS_DEL_ESTALLIDO + h1 * 0.12f).ToRotationVector2();
                    float punta = MathHelper.Lerp(150f, 430f, h2) * avanza;
                    float cola = punta - MathHelper.Lerp(70f, 150f, h3) * seApaga;
                    Terraria.Utils.DrawLine(Main.spriteBatch, ancla + dir * cola, ancla + dir * punta,
                        new Color(255, 240, 210, 0), new Color(255, 250, 235, (int)(215f * seApaga)), 2.4f + 2.6f * seApaga);
                }
            }

            // LOS ANILLOS: donde está cada frente (RadioDeLaOndaFinal, la
            // misma ley que hiere y empuja). Rápidas en oro claro, medianas
            // en violeta y lentas en violeta profundo.
            for (int onda = 0; onda < FINAL_ONDAS; onda++)
            {
                float radio = RadioDeLaOndaFinal(r, onda);
                if (radio < 0f || radio >= FINAL_ONDA_ALCANCE) continue;
                bool rapida = onda < FINAL_ONDAS_RAPIDAS;
                bool mediana = !rapida && onda < FINAL_ONDAS_RAPIDAS + FINAL_ONDAS_MEDIANAS;
                Color tinta = rapida ? new Color(255, 236, 170) : mediana ? new Color(206, 160, 255) : new Color(150, 120, 255);
                float seApaga = 1f - Suave01(MathHelper.Clamp((radio - (FINAL_ONDA_ALCANCE - 420f)) / 420f, 0f, 1f));
                float giro = t * (mediana || !rapida ? -0.3f : 0.2f) + onda;
                VFXCore.RingQuad(ancla, radio, giro, tinta * (0.85f * seApaga));
                VFXCore.RingQuad(ancla, Math.Max(6f, radio - 22f), -giro, tinta * (0.38f * seApaga));
            }
        }
    }
}
