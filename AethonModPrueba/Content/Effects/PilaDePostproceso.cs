using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.Effects
{
    /// <summary>
    /// PilaDePostproceso — v6.194 (T11) — LA MISMA CÁMARA PARA TODO EL MOD.
    ///
    /// LA IDEA (la que el dueño aceptó): «Un solo PilaDePostproceso — hoy
    /// cada efecto abre/cierra lotes; un stack ordenado (bloom suave
    /// propio → aberración → viñeta leve del interior) unificado daría
    /// coherencia de "misma cámara" a todo el mod. Es la mejora visual
    /// con mejor relación esfuerzo/impacto.»
    ///
    /// DÓNDE VIVE: en el MISMO hook EndCapture de la casa
    /// (SistemaLenteDeAgujeroNegro ya es el dueño de ese punto — el stack se
    /// aplica DESPUÉS de la distorsión de lente, ANTES de que vanilla
    /// componga su cadena: la lección v6.78 — dos hooks peleándose el
    /// finalTexture se rompen). SistemaLenteDeAgujeroNegro lo llama en
    /// AplicarElStack().
    ///
    /// QUÉ HACE (UN pase, UN shader — PostProcessShader.fx):
    ///  1. EL BLOOM SUAVE PROPIO — lo que brilla respira con el tinte
    ///     violeta de la casa (bajo: NUNCA lava los medios).
    ///  2. LA ABERRACIÓN CROMÁTICA — el filo de lente (1,2 px máx):
    ///     la cámara del mundo interior es una lente VIEJA.
    ///  3. LA VIÑETA DEL INTERIOR — el marco oscuro que late en las
    ///     esquinas (el libro visto desde dentro — leve, nunca tapa).
    ///
    /// LA INTENSIDAD VIVE CON EL MUNDO: en el interior del grimorio el
    /// stack va a tope (es SU cámara); en el mundo de superficie solo
    /// el filo suave (la cámara del mundo real es limpia) — la misma
    /// cámara que se digna salir del libro.
    /// </summary>
    public static class PilaDePostproceso
    {
        private static ReLogic.Content.Asset<Effect> _shader;
        private static bool _cargado;

        // las intensidades vivas (el mundo las empuja — vanilla deja pasar)
        private static float _bloom = 0.30f;
        private static float _aberracion = 0.9f;
        private static float _vineta = 0.24f;

        /// <summary>¿El stack puede dibujarse? (shader vivo y pantalla sana).</summary>
        public static bool Activo
        {
            get
            {
                if (!_cargado) Cargar();
                return _shader != null && _shader.Value != null && CanRender();
            }
        }

        private static bool CanRender()
            => Main.graphics != null && Main.graphics.GraphicsDevice != null &&
               Main.screenTarget != null && !Main.screenTarget.IsDisposed &&
               Main.instance != null && !Main.gameMenu;

        private static void Cargar()
        {
            try
            {
                _shader = ModContent.Request<Effect>(
                    "AethonModPrueba/Content/Effects/Shaders/PostProcessShader");
                _cargado = true;
            }
            catch (System.Exception exRegistro)
            { RegistroSistema.Fallo("PostStack.Cargar", exRegistro); }
        }

        /// <summary>LA INTENSIDAD DEL STACK según el mundo (la misma
        /// cámara se digna salir del libro): el interior va a tope, el
        /// mundo real solo lleva el filo suave — lo llama el sistema de
        /// spawn del interior y la salida.</summary>
        public static void ModoInterior(bool dentro)
        {
            if (dentro)
            {
                _bloom = 0.34f;      // el resplandor del interior
                _aberracion = 1.2f;  // el filo de la lente vieja
                _vineta = 0.28f;     // el marco del libro
            }
            else
            {
                _bloom = 0.16f;      // un aliento (la cámara acompañando)
                _aberracion = 0.7f;  // el filo apenas
                _vineta = 0.0f;      // el mundo real NO tiene marco
            }
        }

        /// <summary>EL PASE: copia la pantalla fuente a SU PROPIO buffer con
        /// el stack aplicado (UN draw full-screen — lo llama
        /// SistemaLenteDeAgujeroNegro dentro de SU hook, con la cadena de vanilla
        /// intacta después).</summary>
        /// <remarks>v6.197 — LA CURA DE LA PANTALLA NEGRA DE LOS AGUJEROS:
        /// antes el caller pasaba <c>screenTarget2</c> (el buffer de trabajo
        /// de la cadena de filtros de vanilla) como destino y luego
        /// <c>orig(..., conStack, screenTarget2, ...)</c> — la cadena leía y
        /// escribía EL MISMO render target y componía sobre NEGRO (solo el
        /// agujero y la UI sobrevivían — la letra: «toda la pantalla se
        /// vuelve negra y solo se ve el agujero negro y la interfaz»).
        /// AHORA el stack vive en SU PROPIO target (el mismo tamaño que la
        /// pantalla, recreado al redimensionar) y vanilla recibe dos
        /// buffers DISTINTOS, como en la v6.188.</remarks>
        private static RenderTarget2D _propio;

        public static RenderTarget2D Aplicar(GraphicsDevice gd, RenderTarget2D fuente,
            RenderTarget2D destino)
        {
            try
            {
                if (!Activo || gd == null || fuente == null || fuente.IsDisposed ||
                    destino == null || destino.IsDisposed) return fuente;

                // v6.197 — NUNCA el buffer de vanilla: si el destino que
                // llega es el buffer de trabajo de la cadena (o ya se usó),
                // el stack dibuja a SU PROPIO target del mismo tamaño.
                if (ReferenceEquals(destino, fuente) || destino.Tag as string == "vanilla")
                {
                    destino = null;
                }
                if (destino == null)
                {
                    if (_propio == null || _propio.IsDisposed ||
                        _propio.Width != fuente.Width || _propio.Height != fuente.Height)
                    {
                        _propio?.Dispose();
                        _propio = new RenderTarget2D(gd, fuente.Width, fuente.Height,
                            false, SurfaceFormat.Color, DepthFormat.None, 0,
                            RenderTargetUsage.DiscardContents);
                    }
                    destino = _propio;
                }

                // el binding del pase: hacia el DESTINO (la fuente NUNCA se
                // re-bindea: la lección v6.79 de la pantalla negra)
                gd.SetRenderTarget(destino);
                gd.Clear(Color.Transparent);

                var sb = Main.spriteBatch;
                sb.Begin(SpriteSortMode.Immediate, BlendState.Opaque,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    RasterizerState.CullNone);

                Effect s = _shader.Value;
                s.Parameters["uTamano"].SetValue(new Vector2(
                    fuente.Width, fuente.Height));
                s.Parameters["uBloom"].SetValue(_bloom);
                s.Parameters["uAberracion"].SetValue(_aberracion);
                s.Parameters["uVineta"].SetValue(_vineta);
                s.Parameters["uTinteR"].SetValue(0.72f);   // el violeta de la casa
                s.Parameters["uTinteG"].SetValue(0.55f);
                s.Parameters["uTinteB"].SetValue(0.95f);
                s.Parameters["uTiempo"].SetValue(Main.GlobalTimeWrappedHourly);
                s.CurrentTechnique.Passes[0].Apply();

                sb.Draw(fuente, Vector2.Zero, Color.White);
                sb.End();

                // el resultado es el destino (la cadena de vanilla sigue
                // componiendo SOBRE él)
                return destino;
            }
            catch (System.Exception exRegistro)
            {
                RegistroSistema.Fallo("PostStack.Aplicar", exRegistro);
                return fuente;
            }
        }
    }
}
