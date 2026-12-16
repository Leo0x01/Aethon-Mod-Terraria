using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.Dusts;
using AethonMod.Content.Effects.Bruma;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// EstallidoDeLaFigura — v6.232 — EL ESTALLIDO DE LAS TRES FIGURAS
    /// SOLARES (la carta: «hay que mejorar las animaciones y explosiones de
    /// los proyectiles de las geometrías, en los 3 casos al explotar usan una
    /// textura semicuadrada y está horrible, para la explosión no debe usar
    /// textura, que sus explosiones sean igual a las explosiones de la
    /// gigante roja, con mucha bruma, además el polvo que deben usar es
    /// PolvoBrasaDeHaz.png y PolvoEstrellaVacio.png, y ambos polvos
    /// pequeños»).
    ///
    /// LA RECETA ES LA DE LA GIGANTE ROJA (BrumaNovaGiganteProyectil, v6.189)
    /// a la escala de las figuras (240 px de radio en vez de 920) y con la
    /// paleta blanco-azul-morada de la casa en vez del rojo de la gigante:
    ///  · LA NUBE MADRE: la figura cerrada disolviéndose en humo índigo con
    ///    el corazón morado del vacío (los primeros 35 % de la vida).
    ///  · EL CÍRCULO EXTERIOR: dieciséis cúmulos que corren al borde
    ///    (easeOutCubic), crecen y derivan tangencialmente.
    ///  · EL CÍRCULO INTERIOR (el 55 % del radio): la bruma morada densa.
    ///  · EL ALIENTO aditivo y el fogonazo: quads de luz de VFXCore.
    ///  · LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA (LibreriaDeOndas.Shock):
    ///    el frente corre al borde en 14 ticks (el «onda 14» del contrato).
    /// Ni un anillo ni un resplandor de textura: solo humo de verdad
    /// (EfectoDeBruma) y quads de luz. Es cosmético: cada pantalla pinta el
    /// suyo; el polvo nace en la IA de la figura.
    ///
    /// EL POLVO son LOS DOS PEQUEÑOS que pide la carta: la brasa de cuatro
    /// puntas (PolvoBrasaDeHaz) nace a 0,30-0,50 de escala (10-16 px) y la
    /// estrellita de siete puntas del vacío (PolvoEstrellaVacio) a 0,50-0,80
    /// (se dibuja a 0,3 de su escala: 5-8 px).
    /// </summary>
    public static class EstallidoDeLaFigura
    {
        /// <summary>LA VIDA DE LA BRUMA: 54 ticks (0,9 s), para que el humo
        /// alcance a abrirse y disolverse. El banco del cubo deja morir a la
        /// esfera hasta 60 ticks después del brillo: la bruma cabe (54).</summary>
        public const int VidaDeLaBruma = 54;

        /// <summary>El frente de la onda de choque llega al borde en 14 ticks
        /// (el «onda 14» del contrato de las tres figuras).</summary>
        public const int TicksDeLaOnda = 14;

        private const int Cumulos = 16;
        private const int CumulosDelVacio = 10;

        /// <summary>La escala de la bruma: la de la gigante es radio/920; la
        /// figura (240 px) usa radio/640 para que su círculo quede MÁS
        /// cargado de humo que el de la gigante, como pide la carta.</summary>
        private const float RadioDeReferencia = 640f;

        // ── LA PALETA DEL ESTALLIDO: el humo del sol blanco-azul-morado apagándose ──
        /// <summary>El humo ÍNDIGO de la figura disuelta (oscuro: la luz la pone el estallido).</summary>
        private static readonly Color Masa = new Color(52, 44, 118);
        /// <summary>El azul claro del interior de los cúmulos.</summary>
        private static readonly Color MasaClara = new Color(128, 146, 232);
        /// <summary>La bruma MORADA del vacío (la quemadura que deja).</summary>
        private static readonly Color MasaVioleta = new Color(92, 54, 158);
        /// <summary>El aliento aditivo de afuera (azul) y el de adentro (morado).</summary>
        private static readonly Color Aliento = new Color(176, 200, 255);
        private static readonly Color AlientoVacio = new Color(178, 124, 255);
        /// <summary>El fogonazo: la primera luz blanca del círculo.</summary>
        private static readonly Color Destello = new Color(255, 246, 255);
        /// <summary>El color de la onda de choque.</summary>
        private static readonly Color ColorDeLaOnda = new Color(214, 206, 255);

        /// <summary>
        /// EL POLVO DEL ESTALLIDO: la ráfaga de las dos clases pequeñas que
        /// pide la carta, lanzada en abanico desde el centro. Las brasas
        /// (26) salen rápidas con los colores del sol de la figura; las
        /// estrellitas del vacío (18) salen más lentas, con sus morados.
        /// </summary>
        public static void SoltarPolvo(Vector2 centro, Color[] tintas)
        {
            if (Main.dedServ || tintas == null || tintas.Length == 0) return;
            for (int i = 0; i < 26; i++)
            {
                float angulo = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 rumbo = new Vector2(MathF.Cos(angulo), MathF.Sin(angulo));
                Vector2 lado = rumbo.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-0.9f, 0.9f);
                Vector2 velocidad = rumbo * Main.rand.NextFloat(2.2f, 5f) + lado;
                Vector2 pos = centro + Main.rand.NextVector2Circular(22f, 22f);
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(pos, velocidad,
                    tintas[Main.rand.Next(tintas.Length)], Main.rand.NextFloat(0.30f, 0.50f));
            }
            for (int i = 0; i < 18; i++)
            {
                float angulo = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 rumbo = new Vector2(MathF.Cos(angulo), MathF.Sin(angulo));
                Vector2 lado = rumbo.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-0.7f, 0.7f);
                Vector2 velocidad = rumbo * Main.rand.NextFloat(1.2f, 3f) + lado;
                Vector2 pos = centro + Main.rand.NextVector2Circular(18f, 18f);
                PolvoDeLaLibreria.Soltar<PolvoEstrellaVacio>(pos, velocidad,
                    PolvoEstrellaVacio.Tono(), Main.rand.NextFloat(0.50f, 0.80f));
            }
        }

        /// <summary>
        /// EL CHISPORROTEO DE LA BRUMA: mientras el humo se abre, suelta un
        /// par (una brasa y una estrellita) dentro del círculo, para que el
        /// estallido siga desprendiendo chispas mientras se disuelve.
        /// «abre» es la fracción del radio que ya ocupa la bruma (0-1).
        /// </summary>
        public static void SoltarChispa(Vector2 centro, float radio, float abre, Color[] tintas)
        {
            if (Main.dedServ || tintas == null || tintas.Length == 0 || abre <= 0f) return;
            Vector2 rumbo = Main.rand.NextVector2Circular(1f, 1f);
            if (rumbo == Vector2.Zero) rumbo = Vector2.UnitX;
            rumbo.Normalize();
            Vector2 pos = centro + rumbo * radio * abre * Main.rand.NextFloat(0.35f, 0.95f);
            Vector2 lado = rumbo.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-0.5f, 0.5f);
            PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(pos, rumbo * Main.rand.NextFloat(0.4f, 1.4f) + lado,
                tintas[Main.rand.Next(tintas.Length)], Main.rand.NextFloat(0.30f, 0.45f));
            PolvoDeLaLibreria.Soltar<PolvoEstrellaVacio>(pos + Main.rand.NextVector2Circular(14f, 14f),
                rumbo * Main.rand.NextFloat(0.2f, 0.9f) - lado, PolvoEstrellaVacio.Tono(), Main.rand.NextFloat(0.50f, 0.70f));
        }

        /// <summary>La fracción del radio que ya ocupa la bruma a una edad
        /// (el easeOutCubic de la gigante: arranca EXPLOTA y frena).</summary>
        public static float Apertura(float edad)
        {
            float vida = MathHelper.Clamp(edad / VidaDeLaBruma, 0f, 1f);
            return 1f - (1f - vida) * (1f - vida) * (1f - vida);
        }

        /// <summary>
        /// PINTA EL ESTALLIDO en el lote de la figura: el humo (lote de masa
        /// alpha), el aliento (quads aditivos) y la onda de choque.
        /// «centro» llega en coordenadas de PANTALLA; el radio, en px del
        /// mundo. Deja el lote vanilla abierto tal como lo encontró.
        /// </summary>
        public static void Dibujar(Vector2 centro, int edad, float radio, int semilla)
        {
            if (Main.dedServ || radio < 4f) return;
            try
            {
                DibujarLaBruma(centro, edad, radio, semilla);
            }
            catch (Exception ex)
            {
                RegistroSistema.Fallo("EstallidoDeLaFigura", ex);
            }
            finally
            {
                VFXCore.RestaurarLoteVanilla();
            }
        }

        private static void DibujarLaBruma(Vector2 centro, int edad, float radio, int semilla)
        {
            float t = Main.GlobalTimeWrappedHourly;
            float vida = MathHelper.Clamp(edad / (float)VidaDeLaBruma, 0f, 1f);
            float fadeIn = MathHelper.Clamp(vida * 5f, 0f, 1f);
            float apagon = 1f - vida;                            // se muere disolviéndose
            if (apagon <= 0.03f) return;

            // EL RADIO DEL CÍRCULO: easeOutCubic — arranca EXPLOTA y frena.
            float abre = Apertura(edad);
            float radioNova = MathHelper.Lerp(0.14f, 1f, abre) * radio;
            float esc = radio / RadioDeReferencia;
            semilla = semilla % 97 + 11;
            // El aliento (VFXCore.Quad) viaja en coordenadas del MUNDO; el
            // humo y la onda de choque, en las de la pantalla.
            Vector2 centroMundo = centro + Main.screenPosition;

            // EL HUMO: el lote de masa de la casa (alpha: el humo que OCLUYE).
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                EfectoDeBruma.BeginMass();
                // LA NUBE MADRE: la figura cerrada disolviéndose.
                if (vida < 0.35f)
                {
                    float corazon = 1f - vida / 0.35f;
                    EfectoDeBruma.Cloud(centro, 300f * esc * (0.6f + 0.4f * corazon), Masa,
                        semilla, t, 5, alpha: 0.55f * apagon * corazon);
                    EfectoDeBruma.Cloud(centro, 170f * esc * (0.6f + 0.4f * corazon), MasaVioleta,
                        semilla + 7, t * 0.9f, 4, alpha: 0.40f * apagon * corazon);
                }
                // EL CÍRCULO EXTERIOR: se expande, SE DESGARRA (crece) y DERIVA tangencialmente.
                for (int k = 0; k < Cumulos; k++)
                {
                    float ang = k / (float)Cumulos * MathHelper.TwoPi
                        + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float tamano = (150f + 130f * vida) * esc;
                    EfectoDeBruma.Cloud(pos, tamano, Masa,
                        semilla + 17 + k * 31, t + k * 0.53f, 3,
                        alpha: 0.58f * apagon * fadeIn);
                    EfectoDeBruma.Cloud(pos, tamano * 0.55f, MasaClara,
                        semilla + 53 + k * 31, t * 0.8f + k * 0.4f, 2,
                        alpha: 0.34f * apagon * fadeIn);
                }
                // EL CÍRCULO INTERIOR (el 55 % — la nova densa de la receta) EN MORADO: el vacío.
                for (int k = 0; k < CumulosDelVacio; k++)
                {
                    float ang = k / (float)CumulosDelVacio * MathHelper.TwoPi
                        + semilla * 0.31f - vida * 0.6f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova * 0.55f;
                    EfectoDeBruma.Cloud(pos, (110f + 80f * vida) * esc, MasaVioleta,
                        semilla + 101 + k * 37, t + k * 0.61f, 3,
                        alpha: 0.46f * apagon * fadeIn);
                }
            }
            finally
            {
                try { Main.spriteBatch.End(); } catch (Exception ex) { RegistroSistema.Fallo("EstallidoDeLaFigura.bruma", ex); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // EL ALIENTO de la nova (toda bruma oscura necesita aliento
            // aditivo para leerse de noche): azul afuera, morado adentro.
            try
            {
                VFXCore.Begin();
                for (int k = 0; k < Cumulos; k++)
                {
                    float ang = k / (float)Cumulos * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 2.1f + k * 1.31f);
                    VFXCore.Quad(pos + Main.screenPosition, Aliento * (0.13f * apagon * fadeIn * late),
                        new Vector2(150f * esc, 150f * esc));
                }
                for (int k = 0; k < CumulosDelVacio; k++)
                {
                    float ang = k / (float)CumulosDelVacio * MathHelper.TwoPi + semilla * 0.31f - vida * 0.6f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova * 0.55f;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 1.7f + k * 2.11f);
                    VFXCore.Quad(pos + Main.screenPosition, AlientoVacio * (0.10f * apagon * fadeIn * late),
                        new Vector2(120f * esc, 120f * esc));
                }
                // EL FOGONAZO INICIAL (la primera luz del círculo).
                if (edad < 12f)
                {
                    float fogonazo = 1f - edad / 12f;
                    VFXCore.Quad(centroMundo, Destello * (0.65f * fogonazo * fogonazo),
                        new Vector2(420f * fogonazo * esc + 40f, 420f * fogonazo * esc + 40f));
                }
                VFXCore.FlushAdditive();
            }
            catch (Exception ex)
            {
                VFXCore.CerrarLoteSiAbierto();
                RegistroSistema.Fallo("EstallidoDeLaFigura.aliento", ex);
            }

            // LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA: el frente corre al
            // borde en 14 ticks.
            float frente = edad / (TicksDeLaOnda + 6f);
            if (frente < 1f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, centro, frente, radio, ColorDeLaOnda,
                        0.75f * (1f - frente), semilla, 14f, CaidaDeOnda.Quadratic, chromatic: true);
                }
                catch (Exception ex)
                {
                    RegistroSistema.Fallo("EstallidoDeLaFigura.onda", ex);
                }
                VFXCore.CerrarLoteSiAbierto();
            }
        }
    }
}
