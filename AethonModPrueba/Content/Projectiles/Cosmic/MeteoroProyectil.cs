using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.SistemaDeParticulas;

namespace AethonModPrueba.Content.Projectiles.Cosmic
{
    /// <summary>
    /// MeteoroProyectil — LA PIEDRA QUE CAE (hija de la Lluvia).
    ///
    /// Nace 420 px ARRIBA del punto determinista que le marcó el director
    /// y cae en DIAGONAL constante. Lleva una LENGUA DE FUEGO (LibreriaDePyra)
    /// anclada en la cabeza apuntando CONTRA la caída + ascuas que va
    /// soltando. Al tocar suelo o enemigo EXPLOTA: onda pequeña + chispas,
    /// daño ×1.0 radio 70 + Quemadura del vacío exterior 3 s.
    /// </summary>
    public class MeteoroProyectil : ModProjectile
    {
        /// <summary>Radio del impacto.</summary>
        private const float RadioExplosion = 70f;

        /// <summary>Ticks de la animación de la explosión.</summary>
        private const int BoomTicks = 16;

        /// <summary>Vida de vuelo (failsafe si nunca toca nada).</summary>
        private const int VidaTicks = 80;

        // === LA PALETA (fuego solar) ===
        private static readonly Color ColorAmbar = new(255, 190, 90);
        private static readonly Color ColorBlanco = new(255, 250, 230);

        private float _age;
        private bool _nacio;
        private int _idx;
        private bool _explotada;
        private float _explAge;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Projectile.type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            // Daño 100% manual (escuela A): sin contacto de vanilla.
            Projectile.friendly = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = VidaTicks;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.extraUpdates = 0;
        }

        /// <summary>Semilla determinista (identidad de red).</summary>
        private int Seed => Math.Max(1, Projectile.identity + 61);

        public override void AI()
        {
            _age += 1f;

            if (!_nacio)
            {
                _nacio = true;
                _idx = (int)Projectile.ai[0];
            }

            if (!_explotada)
            {
                Volar();
            }
            else
            {
                // ========================================================
                //  EL IMPACTO: la onda crece y muere (24→16 ticks).
                // ========================================================
                _explAge += 1f;
                if (_explAge >= BoomTicks)
                    Projectile.Kill();
            }
        }

        /// <summary>LA CAÍDA: diagonal constante hasta tocar suelo o enemigo.</summary>
        private void Volar()
        {
            // La luz cálida del trozo de sol que cae.
            LibreriaDePyra.Light(Projectile.Center, 110f, PaletasDePyra.SolarFire, 0.9f);

            // Las ascuas que va soltando (deterministas, cliente).
            if (Main.netMode != NetmodeID.Server && (int)_age % 5 == 0)
            {
                LibreriaDePyra.Sparks(Projectile.Center, -Projectile.velocity, 2, PaletasDePyra.SolarFire,
                    Seed + (int)_age, out DatosDeParticula[] ascuas);
                if (ascuas != null)
                    for (int i = 0; i < ascuas.Length; i++)
                        AdministradorDeParticulas.Spawn(ascuas[i]);
            }

            bool tocaPared = Collision.SolidCollision(Projectile.Center - Vector2.One * 6f, 12, 12);
            bool tocaEnemigo = false;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                float alcance = 16f + Math.Max(npc.width, npc.height) * 0.5f;
                if (Vector2.DistanceSquared(npc.Center, Projectile.Center) < alcance * alcance)
                {
                    tocaEnemigo = true;
                    break;
                }
            }

            if (tocaPared || tocaEnemigo || _age >= VidaTicks - 2f)
                Explotar();
        }

        /// <summary>EL IMPACTO: ×1.0 radio 70 + Quemadura del vacío exterior 3 s + la onda pequeña.</summary>
        private void Explotar()
        {
            _explotada = true;
            _explAge = 0f;
            Projectile.velocity = Vector2.Zero;
            Projectile.timeLeft = BoomTicks + 2;

            // v6.50 — GolpeMotor (el cauce del motor: crítica real, varianza,
            // on-hit y sync MP del propio motor); la quemadura, server/SP.
            {
                int dmg = Math.Max(1, Projectile.damage);
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    float alcance = RadioExplosion + Math.Max(npc.width, npc.height) * 0.5f;
                    if (Vector2.DistanceSquared(npc.Center, Projectile.Center) > alcance * alcance) continue;
                    Content.Systems.GolpeMotor.Golpear(Projectile, npc, dmg, 3f, true);
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        try { npc.AddBuff(ModContent.BuffType<Content.Buffs.QuemaduraVacioExterior>(), 180); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("MeteoroProyectil", exRegistro); }
                }
            }

            if (Main.netMode != NetmodeID.Server)
            {
                LibreriaDeOndas.Kick(1.4f, 8);
                LibreriaDeOndas.Flash(ColorAmbar, 0.10f, 6, Projectile.Center);
                try
                {
                    Terraria.Audio.SoundEngine.PlaySound(
                        SoundID.Item14.WithPitchOffset(-0.25f + _idx * 0.06f), Projectile.Center);
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("MeteoroProyectil", exRegistro); }
                LibreriaDePyra.Sparks(Projectile.Center, Vector2.Zero, 14, PaletasDePyra.SolarFire,
                    Seed + 5, out DatosDeParticula[] ascuas);
                if (ascuas != null)
                    for (int i = 0; i < ascuas.Length; i++)
                        AdministradorDeParticulas.Spawn(ascuas[i]);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;

            // ============================================================
            //  CONTRATO DE BATCH v6.10: cerrar, dibujar, restaurar.
            // ============================================================
            // v6.50.11 — sonda: cierra el lote del juego SOLO si hay un Begin
            // vivo (el try{End}catch disparaba una first-chance que tML 2026.07
            // registra como "Excepción silenciosa" — 27 stacks únicos en el
            // client.log del usuario, todas capturadas: ruido de diagnóstico).
            VFXCore.CerrarLoteSiAbierto();

            try { DrawMeteoro(); }
            catch { VFXCore.CerrarLoteSiAbierto(); }

            VFXCore.ReabrirLoteVanilla(); // v6.50.11 — curación (lote siempre abierto y vanilla)
            return false;
        }

        private static void RestauraBatch()
        {
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
                null, Main.Transform);
        }

        private void DrawMeteoro()
        {
            float time = Main.GlobalTimeWrappedHourly;
            int seed = Seed;
            Vector2 drawPos = Projectile.Center - Main.screenPosition;

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                null, Main.GameViewMatrix.TransformationMatrix);

            if (!_explotada)
            {
                // ========================================================
                //  LA PIEDRA: lengua de fuego CONTRA la caída + cabeza
                //  blanca-caliente con halo ámbar.
                // ========================================================
                if (Projectile.velocity.LengthSquared() > 0.5f)
                {
                    Vector2 atras = -Vector2.Normalize(Projectile.velocity);
                    LibreriaDePyra.Tongue(Main.spriteBatch, drawPos, 54f, 15f, PaletasDePyra.SolarFire,
                        0.92f, seed, time, 0.9f, 0f, 1f, atras.ToRotation() + MathHelper.PiOver2);
                }

                LibreriaDeLumen.Bloom(Main.spriteBatch, drawPos, 30f, ColorAmbar, 0.75f, 3);

                var orbSize = new Vector2(VFXCore.GlowOrb.Width, VFXCore.GlowOrb.Height);
                Main.spriteBatch.Draw(VFXCore.GlowOrb, drawPos, null,
                    Tint(ColorBlanco, 0.92f), 0f, orbSize * 0.5f,
                    new Vector2(15f, 15f) / orbSize, SpriteEffects.None, 0f);
            }
            else
            {
                // ========================================================
                //  EL IMPACTO: onda de choque pequeña ámbar-blanca.
                // ========================================================
                float progreso = MathHelper.Clamp(_explAge / BoomTicks, 0f, 1f);
                float caida = 1f - progreso * progreso;

                LibreriaDeOndas.Shock(Main.spriteBatch, drawPos, progreso, RadioExplosion,
                    ColorAmbar, 0.85f * caida, seed, 9f);
                LibreriaDeOndas.Shock(Main.spriteBatch, drawPos, MathHelper.Clamp(progreso * 1.15f, 0f, 1f),
                    RadioExplosion * 0.66f, ColorBlanco, 0.55f * caida, seed + 7, 5f);

                LibreriaDeLumen.Bloom(Main.spriteBatch, drawPos,
                    RadioExplosion * (0.35f + 0.65f * caida), ColorAmbar, 0.40f * caida, 3);
            }

            Main.spriteBatch.End();
        }

        /// <summary>Tinte de intensidad LINEAL de la casa (v6.50.3 — el Additive
        /// de FNA es (SourceAlpha, One): el alfa GATEA; RGB intacto, alfa=f).</summary>
        private static Color Tint(Color c, float f)
        {
            f = MathHelper.Clamp(f, 0f, 1f);
            // v6.50.7 — REVERSIÓN AL PREMULTIPLICADO (la sonda v6.50.3
            // estaba incompleta): el pipeline REAL premultiplica los PNG al
            // cargar (ReLogic PngReader.PreMultiplyAlpha, verificado en el
            // decompilado del tML 2026.07.3.0) y el AlphaBlend de FNA es
            // (One, InvSourceAlpha) — compositing PREMULTIPLICADO, donde el
            // RGB del tinte ES la intensidad. El tinte lineal dejaba el
            // color SIN escalar en los lotes de masa (bruma fantasma
            // saturada) y sobrealimentaba los aditivos hasta ×10 (destellos
            // que inundaban la pantalla). El (RGB·f, A·f) de v6.25 es el
            // correcto para AMBOS presets de FNA.
            return new Color(
                (byte)(int)(c.R * f), (byte)(int)(c.G * f), (byte)(int)(c.B * f),
                (byte)(int)(255f * f));
        }
    }
}
