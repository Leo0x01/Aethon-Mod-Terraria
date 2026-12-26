using System;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Globals
{
    /// <summary>
    /// EfectoAvanzadoDePrueba v5.46 (v6.01 — los modos 5004-5007 de las armas de
    /// COLOR fueron ELIMINADOS junto a ellas: limpieza del arsenal)
    ///
    /// Flags:
    /// 3003 = AnilloMagicoDePrueba
    /// 3004 = DestelloDePrueba
    /// 4006 = AnilloMagicoDePruebaV2
    /// </summary>
    public class EfectoAvanzadoDePrueba : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        public override bool AppliesToEntity(Projectile projectile, bool lateInstantiation)
        { return projectile.type == 931; }

        public override void AI(Projectile projectile)
        {
            // Sparkle stars (3004)
            if (projectile.ai[1] == 3004 && Main.rand.NextBool(4))
            {
                Dust d = Dust.NewDustPerfect(projectile.Center, DustID.Enchanted_Gold,
                    new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(-1.5f, 1.5f)),
                    200, new Color(255, 255, 255), 0.8f);
                d.noGravity = true; d.fadeIn = 1.5f;
            }

            // MagicRingV2 (4006) — sparkles en anillo
            if (projectile.ai[1] == 4006 && Main.rand.NextBool(6))
            {
                float angle = Main.rand.NextFloat(0, System.MathF.PI * 2);
                float dist = 35f;
                Vector2 pos = projectile.Center + new Vector2(
                    (float)System.Math.Cos(angle) * dist, (float)System.Math.Sin(angle) * dist);
                Dust d = Dust.NewDustPerfect(pos, DustID.Enchanted_Gold, Vector2.Zero, 200, new Color(255, 255, 255), 0.5f);
                d.noGravity = true; d.fadeIn = 0f;
            }
        }

        public override bool PreDraw(Projectile projectile, ref Color lightColor)
        {
            float t = Main.GameUpdateCount;

            // === TEST MAGIC RING (3003) ===
            if (projectile.ai[1] == 3003)
            {
                DrawTex("AethonModPrueba/Content/Effects/AnilloMagico", projectile.Center, 0.6f, new Color(0, 255, 255, 180), t * 0.05f);
                DrawTex("AethonModPrueba/Content/Effects/AnilloMagicoDorado", projectile.Center, 0.8f, new Color(255, 217, 61, 100), -t * 0.035f);
                DrawTex("AethonModPrueba/Content/Effects/CirculoDeResplandorDorado", projectile.Center, 0.5f, new Color(255, 217, 61, 120), 0f);
                return true; // dibujar sprite original
            }

            // === TEST SPARKLE (3004) ===
            if (projectile.ai[1] == 3004)
            {
                DrawTex("AethonModPrueba/Content/Effects/CirculoDeResplandorDorado", projectile.Center, 0.7f, new Color(255, 217, 61, 130), 0f);
                return true;
            }

            // === PROJ BEAM (4001) ===
            if (projectile.ai[1] == 4001)
            {
                float pulse = 0.8f + 0.2f * (float)System.Math.Sin(t * 0.15f);
                DrawTex("AethonModPrueba/Content/Effects/CirculoDeResplandorBlanco", projectile.Center, 1.2f * pulse, new Color(255, 255, 255, 180), 0f);
                DrawTex("AethonModPrueba/Content/Effects/CirculoDeResplandorCian", projectile.Center, 0.8f * pulse, new Color(0, 255, 255, 100), 0f);
                for (int i = 0; i < 6; i++)
                {
                    float angle = (System.MathF.PI * 2 / 6) * i + t * 0.02f;
                    DrawTex("AethonModPrueba/Content/Effects/HazCian", projectile.Center, 0.8f * pulse,
                        new Color(0, 255, 255, 80), angle);
                }
                return true;
            }

            // === TEST MAGIC RING V2 (4006) ===
            if (projectile.ai[1] == 4006)
            {
                float hue = (t * 0.005f) % 1f;
                Color c1 = Main.hslToRgb(hue, 1f, 0.5f);
                Color c2 = Main.hslToRgb((hue + 0.33f) % 1f, 1f, 0.5f);
                Color c3 = Main.hslToRgb((hue + 0.66f) % 1f, 1f, 0.5f);

                DrawTex("AethonModPrueba/Content/Effects/AnilloMagico", projectile.Center, 0.6f, new Color(c1.R, c1.G, c1.B, 200), t * 0.05f);
                DrawTex("AethonModPrueba/Content/Effects/AnilloMagicoDorado", projectile.Center, 0.85f, new Color(c2.R, c2.G, c2.B, 150), -t * 0.035f);
                DrawTex("AethonModPrueba/Content/Effects/AnilloMagico", projectile.Center, 1.1f, new Color(c3.R, c3.G, c3.B, 100), t * 0.025f);

                float pulse = 0.7f + 0.3f * (float)System.Math.Sin(t * 0.1f);
                DrawTex("AethonModPrueba/Content/Effects/CirculoDeResplandorBlanco", projectile.Center, 0.5f * pulse, new Color(255, 255, 255, 150), 0f);
                DrawTex("AethonModPrueba/Content/Effects/CirculoDeResplandorDorado", projectile.Center, 0.3f * pulse, new Color(255, 217, 61, 80), 0f);
                return true;
            }

            return true; // default: dibujar sprite original
        }

        // === HELPER: dibuja textura con additive blending ===
        // v6.50.3 — FIX (el único archivo legacy que quedó FUERA de la
        // migración v6.10 del contrato de lote): cerraba el lote del pase de
        // proyectiles y lo reabría con Begin de 2 ARGUMENTOS (sin matriz: con
        // zoom≠100% el FX se dibujaba desplazado) y el restore pelado en
        // Identity dejaba TODO lo posterior del pase (el sprite original del
        // 931 incluido) sin zoom. Ahora: additive con el estado del pase de
        // entidades + Main.Transform, y restore con el patrón v6.50.2
        // (LibreriaDeAuras.ReabrirLoteVanilla — sampler/rasterizer medidos en el IL).
        private void DrawTex(string path, Vector2 worldPos, float scale, Color color, float rotation)
        {
            try
            {
                Texture2D tex = ModContent.Request<Texture2D>(path).Value;
                if (tex == null) return;
                Vector2 origin = new Vector2(tex.Width / 2f, tex.Height / 2f);
                Vector2 drawPos = worldPos - Main.screenPosition;
                // v6.50.11 — sonda: cierra el lote del pase SOLO si hay Begin
                // vivo (cero first-chance; el heal final lo hace 131).
                VFXCore.CerrarLoteSiAbierto();
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
                    null, Main.Transform);
                Main.spriteBatch.Draw(tex, drawPos, null, color, rotation, origin, scale, SpriteEffects.None, 0f);
                Main.spriteBatch.End();
                LibreriaDeAuras.ReabrirLoteVanilla();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EfectoAvanzadoDePrueba", exRegistro); }
            finally
            {
                // v6.198 — EL CONTRATO DEL LOTE (R21/R49): aun con
                // excepción, el lote de vanilla vuelve ABIERTO.
                VFXCore.ReabrirLoteVanilla();
            }
        }
    }
}
