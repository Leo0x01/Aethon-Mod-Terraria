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
    /// EnanaBlancaProyectil — v6.26 — LA ENANA BLANCA.
    ///
    /// El rescoldo cristalino: pequeño, denso, paciente.
    ///
    /// FÍSICA:
    ///   · Daño CONSTANTE MODERADO: aura del 45% (el estándar de la
    ///     casa) cada 12 ticks en 90 px — sin picos, sin furia: la
    ///     paciencia de un rescoldo.
    ///   · DERIVA LENTA (freno 0.985, persecución mínima): la enana
    ///     no persigue — CAMINA por el campo.
    ///   · EL ANILLO DE ACRECIÓN: si un enemigo pasa a <150 px, el
    ///     disco se enciende y las MOTAS DE LEECH fluyen del enemigo
    ///     a la estrella (visual determinista del renderer + un +15%
    ///     de daño del aura mientras acrece — "les roba masa").
    ///   · Vida 8 s (la más longeva de la familia compacta).
    ///
    /// Daño — v6.50 — GolpeMotor (el cauce del motor: crítica real,
    /// varianza, on-hit y sync MP del propio motor, resuelto en el cliente
    /// dueño; los debuffs siguen siendo autoridad).
    /// Visual solo cliente (Main.netMode == Server → return).
    /// </summary>
    public class EnanaBlancaProyectil : ModProjectile
    {
        /// <summary>Vida total en ticks (8 s).</summary>
        private const int Lifetime = 480;

        /// <summary>Radio del aura de daño (constante y moderada).</summary>
        private const float AuraRadius = 90f;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Projectile.type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 55;
            Projectile.height = 55;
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

            // === EL POP ELÁSTICO DE APARICIÓN (tranquilo: cristaliza) ===
            Projectile.scale = ElasticOut(Utils.GetLerpValue(0f, 55f, Age, true));

            // === LA DERIVA LENTA: la enana CAMINA, no persigue ===
            Projectile.velocity *= 0.985f;
            // v6.185 — EL SEGUIMIENTO HEREDADO (ai[2] > 0: la velocidad de
            //     caza que presta la estrella del grimorio — «seguira
            //     agresivamente a los enemigos»): 600 px de caza y un empuje
            //     firme; sin ai[2], la deriva de siempre.
            bool heredada = Projectile.ai[2] > 0f;
            NPC prey = FindNearestEnemy(heredada ? 600f : 420f);
            if (prey != null)
            {
                Vector2 toPrey = prey.Center - Projectile.Center;
                float len = toPrey.Length();
                if (len > 80f && len > 0.01f)
                    Projectile.velocity += toPrey / len * (heredada ? 0.80f : 0.25f);
                float tope = heredada ? Projectile.ai[2] : 1.5f;
                if (Projectile.velocity.Length() > tope)
                    Projectile.velocity = Vector2.Normalize(Projectile.velocity) * tope;
            }

            // === ¿ESTÁ ACRECIENDO? (un enemigo a <150 px enciende el disco) ===
            NPC accretionTarget = FindNearestEnemy(RenderizadorDeEnanaBlanca.AccretionRange);

            // === EL AURA CONSTANTE MODERADA (45%, cada 12 ticks, 90 px) —
            //     v6.50 — GolpeMotor: el cauce del motor, resuelto en el
            //     cliente dueño; la quemadura sigue autoridad. ===
            if (Age > 24f && Age % 12f == 0f && Projectile.scale > 0.25f)
            {
                // Mientras ACRECE, el aura sube +15% (la masa robada alimenta).
                float mult = accretionTarget != null ? 0.52f : 0.45f;
                int auraDamage = Math.Max(1, (int)(Projectile.damage * mult));
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    if ((npc.Center - Projectile.Center).Length() > AuraRadius) continue;
                    Content.Systems.GolpeMotor.Golpear(Projectile, npc, auraDamage, 1f, true);
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        try { npc.AddBuff(BuffID.OnFire, 240); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EnanaBlancaProyectil", exRegistro); }   // v6.30: TODO SOL QUEMA — el rescoldo cristalino
                }
            }

            // === LA LUZ: fulgor frío ESTABLE (blanco-azul de enana) ===
            float lightR = 0.62f * Projectile.scale;
            Lighting.AddLight(Projectile.Center, 0.75f * lightR, 0.85f * lightR, 1.05f * lightR);

            // === VISUAL SOLO CLIENTE: el polvo de la acreción ===
            if (Main.netMode == NetmodeID.Server) return;
            if (accretionTarget != null && Age % 6f == 0f)
            {
                // MOTAS físicas cayendo del enemigo a la estrella (el leech
                // que también dibuja el renderer — aquí con polvo de mundo).
                Vector2 from = accretionTarget.Center +
                    new Vector2(Main.rand.NextFloat(-10f, 10f), Main.rand.NextFloat(-10f, 10f));
                Vector2 dir = Projectile.Center - from;
                if (dir.Length() > 4f)
                {
                    Dust d = Dust.NewDustPerfect(from, DustID.BlueTorch,
                        Vector2.Normalize(dir) * Main.rand.NextFloat(2.5f, 5f),
                        150, new Color(200, 230, 255), 0.55f);
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }
            }
        }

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
                // La presa de la acreción (visual determinista del leech):
                // releerla aquí mantiene el render SIN estado compartido.
                NPC prey = FindNearestEnemy(RenderizadorDeEnanaBlanca.AccretionRange);
                Vector2? preyCenter = prey != null ? prey.Center : (Vector2?)null;
                RenderizadorDeEnanaBlanca.Draw(Projectile, LifeT, Seed, preyCenter);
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
            // === EL DAÑO FINAL: el cristal se rompe — v6.50 — GolpeMotor
            //     (el cauce del motor, resuelto en el cliente dueño; la
            //     quemadura sigue autoridad) ===
            int burst = Math.Max(1, (int)(Projectile.damage * 0.8f));
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                if ((npc.Center - Projectile.Center).Length() > 110f) continue;
                Content.Systems.GolpeMotor.Golpear(Projectile, npc, burst, 1.5f, true);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    try { npc.AddBuff(BuffID.OnFire, 240); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EnanaBlancaProyectil", exRegistro); }   // v6.30: TODO SOL QUEMA — el rescoldo cristalino
            }

            if (Main.netMode == NetmodeID.Server) return;

            // === LA ROTURA CRISTALINA: esquirlas blancas-azules ===
            float scale = Math.Max(Projectile.scale, 0.4f);
            PreajustesDeParticulas.RingPulse(Projectile.Center, 80f * scale,
                new Color(210, 235, 255, 220), 20);
            PreajustesDeParticulas.Explosion(Projectile.Center, 60f * scale, 18,
                new Color(250, 252, 255), new Color(150, 200, 255), 30);

            for (int i = 0; i < 22; i++)
            {
                float angle = Main.rand.NextFloat(0, MathHelper.TwoPi);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.BlueTorch,
                    new Vector2(MathF.Cos(angle), MathF.Sin(angle)) *
                    Main.rand.NextFloat(3f, 8f) * scale,
                    210, new Color(220, 240, 255), 0.9f);
                d.noGravity = true;
                d.fadeIn = 0f;
            }

            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item27.WithPitchOffset(0.6f), Projectile.Center);
        }

        /// <summary>Elastic ease-out (curva elástica de aparición).</summary>
        private static float ElasticOut(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            float c = (2f * (float)Math.PI) / 3f;
            return (float)(Math.Pow(2, -10 * t) * Math.Sin((t * 10 - 0.75) * c) + 1);
        }
    }
}
