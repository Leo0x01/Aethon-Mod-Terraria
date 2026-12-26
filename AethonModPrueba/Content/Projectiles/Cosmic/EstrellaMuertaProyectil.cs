using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Buffs;
using AethonModPrueba.Content.SistemaDeParticulas;

namespace AethonModPrueba.Content.Projectiles.Cosmic
{
    /// <summary>
    /// EstrellaMuertaProyectil — v6.26 — LA ESTRELLA MUERTA (LA ENANA NEGRA).
    ///
    /// Un sol que agotó hasta su último fotón: mata LENTO.
    ///
    /// FÍSICA:
    ///   · DAÑO DE ENTROPÍA: 8 p/s constantes en 120 px — GolpeMotor
    ///     (v6.50 — el cauce del motor) con daño BAJO y FRECUENTE
    ///     (cada 15 ticks, ~2 por golpe: la
    ///     entropía deshace, no revienta). Sin debuffs rápidos: la
    ///     muerte por enfriamiento no se apura.
    ///   · DERIVA errática lenta (el vagar de un cadáver: wander
    ///     determinista por senos inconmensurables).
    ///   · LA LUZ: naranja MUY tenue (0.08/0.03/0.01 — el rescoldo);
    ///     el oscurecimiento real del entorno lo hace el aura oscura
    ///     VISUAL del renderer (masa negra en AlphaBlend).
    ///   · Vida 10 s (la más longeva: la muerte es paciente).
    ///
    /// Daño MP-seguro: v6.50 — GolpeMotor (el cauce del motor: crítica
    /// real, varianza, on-hit y sync MP del propio motor).
    /// Visual solo cliente (Main.netMode == Server → return).
    /// </summary>
    public class EstrellaMuertaProyectil : ModProjectile
    {
        /// <summary>Vida total en ticks (10 s — la más paciente).</summary>
        private const int Lifetime = 600;

        /// <summary>Radio del aura de entropía.</summary>
        private const float EntropyRadius = 120f;

        /// <summary>Periodo del tick de entropía (15 ticks → 4 golpes/s).</summary>
        private const int EntropyPeriod = 15;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Projectile.type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 49;
            Projectile.height = 49;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Lifetime;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.extraUpdates = 0;
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            // ai[1] = semilla determinista del disparo (visual).
            if (Projectile.ai[1] <= 0f)
                Projectile.ai[1] = (Projectile.identity % 9973 + 1) * 1f;
        }

        /// <summary>Edad en ticks (ai[0] — determinista, sincronizado).</summary>
        private float Age => Projectile.ai[0];

        /// <summary>Semilla determinista del disparo.</summary>
        private int Seed => Math.Max(1, (int)Projectile.ai[1]) + Projectile.identity;

        /// <summary>0..1 del ciclo de vida.</summary>
        private float LifeT => MathHelper.Clamp(Age / Lifetime, 0f, 1f);

        public override void AI()
        {
            Projectile.ai[0] += 1f;

            // === LA APARICIÓN: sin pop elástico — la muerte EMERGE lenta
            //     (un fade-in de 40 ticks: nadie nace muerto de golpe) ===
            Projectile.scale = MathHelper.Clamp(Age / 40f, 0f, 1f) *
                               (1f + 0.02f * MathF.Sin(Age * 0.05f));

            // === EL VAGAR DEL CADÁVER: deriva errática lenta (senos
            //     inconmensurables — determinista, sin estado) ===
            Projectile.velocity *= 0.98f;
            float wobX = MathF.Sin(Age * 0.021f + Seed * 0.13f);
            float wobY = MathF.Sin(Age * 0.017f + Seed * 0.29f + 2.1f);
            Projectile.velocity += new Vector2(wobX, wobY) * 0.05f;
            if (Projectile.velocity.Length() > 0.8f)
                Projectile.velocity = Vector2.Normalize(Projectile.velocity) * 0.8f;
            // v6.185 — EL SEGUIMIENTO HEREDADO (ai[2] > 0: la velocidad de
            //     caza que presta la estrella del grimorio — «seguira
            //     agresivamente a los enemigos», 10 % menos que sus
            //     hermanas): 600 px de caza y un empuje firme; sin ai[2],
            //     el vagar del cadáver de siempre.
            if (Projectile.ai[2] > 0f)
            {
                NPC presa = FindNearestEnemy(600f);
                if (presa != null)
                {
                    Vector2 hacia = presa.Center - Projectile.Center;
                    float l = hacia.Length();
                    if (l > 0.01f) Projectile.velocity += hacia / l * 0.80f;
                    if (Projectile.velocity.Length() > Projectile.ai[2])
                        Projectile.velocity = Vector2.Normalize(Projectile.velocity) * Projectile.ai[2];
                }
            }

            // === EL DAÑO DE ENTROPÍA: 8 p/s — daño BAJO y FRECUENTE
            //     (v6.50 — GolpeMotor, el cauce del motor: cada 15 ticks,
            //     ~2 por golpe; la quemadura es de servidor) ===
            if (Age > 30f && Age % EntropyPeriod == 0f && Projectile.scale > 0.25f)
            {
                // 4 golpes/s × ~2 = los 8 p/s de la entropía (escala con el
                // arma por un 1% — la muerte no se compra con daño).
                int dot = Math.Max(2, (int)(Projectile.damage * 0.01f));
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    if ((npc.Center - Projectile.Center).Length() > EntropyRadius) continue;
                    Content.Systems.GolpeMotor.Golpear(Projectile, npc, dot, 0f, true);
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        try { npc.AddBuff(ModContent.BuffType<Content.Buffs.QuemaduraVacioExterior>(), 300); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EstrellaMuertaProyectil", exRegistro); }   // v6.30: el fuego de una estrella MUERTA es NEGRO
                }
            }

            // === LA LUZ: el rescoldo (naranja MUY tenue — casi nada) ===
            float ember = 0.5f + 0.5f * MathF.Sin(Age * 0.021f * MathHelper.TwoPi);
            Lighting.AddLight(Projectile.Center,
                0.08f * Projectile.scale * (0.7f + 0.3f * ember),
                0.03f * Projectile.scale,
                0.01f * Projectile.scale);

            // === VISUAL SOLO CLIENTE: las brasas frías cayendo (polvo) ===
            if (Main.netMode == NetmodeID.Server) return;
            if (Age % 11f == 0f && Projectile.scale > 0.3f)
            {
                float ang = Main.rand.NextFloat(0, MathHelper.TwoPi);
                Vector2 rim = Projectile.Center +
                    new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (RenderizadorDeEstrellaMuerta.BodyPx * Projectile.scale);
                Dust d = Dust.NewDustPerfect(rim, DustID.BlueTorch,
                    new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), Main.rand.NextFloat(0.3f, 1.1f)),
                    90, new Color(120, 160, 220), 0.5f);
                d.noGravity = false;   // las brasas CAEN (frías y muertas)
                d.fadeIn = 0f;
            }
        }

        /// <summary>v6.185 — LA PRESA más cercana en un radio (el
        /// seguimiento heredado de la estrella del grimorio).</summary>
        private NPC FindNearestEnemy(float maxRange)
        {
            NPC best = null;
            float bestDist = maxRange;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                float dist = (npc.Center - Projectile.Center).Length();
                if (dist < bestDist) { bestDist = dist; best = npc; }
            }
            return best;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            // ============================================================
            //  CONTRATO DE BATCH A PRUEBA DE BALAS (v6.10): durante PreDraw
            //  el batch de tML está ABIERTO; cerrarlo antes del pase propio.
            // ============================================================
            // v6.50.11 — sonda: cierra el lote del juego SOLO si hay un Begin
            // vivo (el try{End}catch disparaba una first-chance que tML 2026.07
            // registra como "Excepción silenciosa" — 27 stacks únicos en el
            // client.log del usuario, todas capturadas: ruido de diagnóstico).
            VFXCore.CerrarLoteSiAbierto();
            // v6.233 — la ESPALDA de los anillos rúnicos, DETRÁS del sol.
            global::AethonModPrueba.Content.Globals.AnillosSolaresHijosGlobalProjectile.DibujarArosDetras(Projectile);

            try
            {
                RenderizadorDeEstrellaMuerta.Draw(Projectile, LifeT, Seed);
            }
            catch { VFXCore.CerrarLoteSiAbierto(); }

            // v6.50.11 — CURACIÓN: el lote sale SIEMPRE ABIERTO y vanilla (si
            // llegó cerrado por un mod ajeno, se cura — el restore condicional
            // devolvía el veneno y tML mataba al proyectil: active=false).
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        /// <summary>Restaura el SpriteBatch con los parámetros EXACTOS del
        /// pase de proyectiles de vanilla (Main.DrawProjectiles).</summary>
        private static void RestoreSpriteBatch()
        {
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
                null, Main.Transform);
        }

        public override void OnKill(int timeLeft)
        {
            // === EL DAÑO FINAL: el último suspiro (pequeño) — v6.50 —
            //     GolpeMotor (el cauce del motor); la quemadura es de servidor ===
            int burst = Math.Max(1, (int)(Projectile.damage * 0.5f));
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                if ((npc.Center - Projectile.Center).Length() > 100f) continue;
                Content.Systems.GolpeMotor.Golpear(Projectile, npc, burst, 0.5f, true);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    try { npc.AddBuff(ModContent.BuffType<Content.Buffs.QuemaduraVacioExterior>(), 300); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EstrellaMuertaProyectil", exRegistro); }   // v6.30: el fuego de una estrella MUERTA es NEGRO
            }

            if (Main.netMode == NetmodeID.Server) return;

            // === POLVO ERES: humo oscuro + brasas apagándose ===
            float scale = Math.Max(Projectile.scale, 0.4f);
            PreajustesDeParticulas.RingPulse(Projectile.Center, 70f * scale,
                new Color(120, 70, 45, 140), 26);

            for (int i = 0; i < 16; i++)
            {
                float angle = Main.rand.NextFloat(0, MathHelper.TwoPi);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Smoke,
                    new Vector2(MathF.Cos(angle), MathF.Sin(angle)) *
                    Main.rand.NextFloat(1f, 3f) * scale,
                    90, new Color(40, 35, 45), 1.3f);
                d.noGravity = false;
                d.fadeIn = 0f;
            }
            for (int i = 0; i < 10; i++)
            {
                float angle = Main.rand.NextFloat(0, MathHelper.TwoPi);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.BlueTorch,
                    new Vector2(MathF.Cos(angle), MathF.Sin(angle)) *
                    Main.rand.NextFloat(1.5f, 4f) * scale,
                    110, new Color(140, 120, 180), 0.6f);
                d.noGravity = true;
                d.fadeIn = 0f;
            }

            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item62.WithPitchOffset(-0.4f), Projectile.Center);
        }
    }
}
