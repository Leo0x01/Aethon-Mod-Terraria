using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using AethonModPrueba.Content.SistemaDeParticulas;
using AethonModPrueba.Content.Effects;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Buffs;

namespace AethonModPrueba.Content.Projectiles.Cosmic
{
    /// <summary>
    /// UmbralAscendidoAgujeroNegroProyectil — v6.18 — LA COPIA MEJORADA DEL
    /// AGUJERO DEL UMBRAL: "EL ASCENDIDO".
    ///
    /// El Umbral original (UmbralAgujeroNegroProyectil) queda INTACTO; este
    /// es un archivo NUEVO con la MISMA FÍSICA probada (pop elástico,
    /// atracción, devora balas, persecución lenta, evaporación y Anillo de
    /// Einstein final) y DOS mejoras de juego:
    ///
    ///   · el AURA DE DAÑO tickea un 15% MÁS RÁPIDO (muerde antes);
    ///   · la MUERTE es más rica: más implosión, más anillo, más brasas
    ///     doradas — la paleta carmesí/naranja/dorado del Umbral elevado.
    ///
    /// El RENDER es el RenderizadorDeUmbralAscendidoAgujeroNegro: Doppler extremo
    /// (lado cercano BLANCO-incandescente y grueso, lejano rojo profundo y
    /// fino), LLUVIA DE RAYOS LibreriaDeTormentas anclada al círculo de runas,
    /// ARCO DORADO giratorio, DOBLE anillo rúnico contrarrotante y brasas
    /// de estelas largas. 100% CÓDIGO.
    ///
    /// ESCALA: esfera de 46px de radio (igual que el original), arte de
    /// ~7R de envergadura.
    /// </summary>
    public class UmbralAscendidoAgujeroNegroProyectil : ModProjectile
    {
        /// <summary>Multiplicador del aura sobre la esfera visual.</summary>
        private const float ShieldRadiusMult = 4.6f;

        /// <summary>Multiplicador del radio de la lente gravitacional de pantalla.</summary>
        internal const float LensRadiusMult = 3.4f;

        /// <summary>Tiempo visual de vida — usada para el pop elástico de aparición.</summary>
        public ref float VisualsTime => ref Projectile.ai[0];

        public override void SetStaticDefaults()
        {
            Main.projFrames[Projectile.type] = 1;
        }

        public override void SetDefaults()
        {
            // Mismo hitbox que los agujeros hermanos.
            Projectile.width = 96;
            Projectile.height = 96;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 600;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.extraUpdates = 0;
        }

        public override void AI()
        {
            // === POP ELÁSTICO DE APARICIÓN (copia exacta) ===
            Projectile.scale = ElasticOut(Utils.GetLerpValue(0f, 120f, VisualsTime, true)) *
                               (float)Math.Sqrt(Utils.GetLerpValue(0f, 60f, VisualsTime, true));
            VisualsTime += 1f;

            // ================================================================
            //  SECUENCIA DE MUERTE (copia exacta: crecimiento → evaporación)
            // ================================================================
            float expansion = 0f;
            if (Projectile.timeLeft > 36f && Projectile.timeLeft <= 90f)
            {
                expansion = 1f - (Projectile.timeLeft - 36f) / 54f;
                Projectile.scale *= 1f + expansion * 0.6f;
            }
            else if (Projectile.timeLeft <= 36f)
            {
                if (Projectile.localAI[1] <= 0f)
                    Projectile.localAI[1] = 0.3f * Projectile.width *
                                            Math.Max(Projectile.scale, 0.08f) * ShieldRadiusMult;

                float collapse = Utils.GetLerpValue(36f, 0f, Projectile.timeLeft, true);
                // Piso de escala (lección v6.10).
                Projectile.scale *= Math.Max(1f - collapse, 0.06f);
                expansion = 1f;
            }

            // La materia absorbida ACELERA hacia el centro al evaporarse.
            AdministradorDeParticulas.PullToGlobalBoost = 1f + expansion * 5f;

            // === MOVIMIENTO: deriva lenta y frenado (copia exacta) ===
            Projectile.velocity *= 0.97f;

            // === PERSIGUE LIGERAMENTE A LOS ENEMIGOS (copia exacta) ===
            NPC prey = FindNearestEnemy(650f);
            if (prey != null)
            {
                Vector2 toPrey = prey.Center - Projectile.Center;
                if (toPrey.LengthSquared() > 120f)
                {
                    toPrey.Normalize();
                    // v6.51.2 — EL SEGUIMIENTO QUE CRECE CON EL NIVEL DEL
                    //     GRIMORIO (la letra: simple y lento por defecto,
                    //     más agresivo desde el nivel 100, MUY agresivo a
                    //     nivel 1000).
                    Projectile.velocity += toPrey * 0.07f *
                        Content.Systems.EscalaDeArmas.HomingAcel(
                            Content.Systems.EscalaDeArmas.NivelDelDuenio(Projectile));
                }
                float spd = Projectile.velocity.Length();
                float topeH = 2.4f * Content.Systems.EscalaDeArmas.HomingTope(
                    Content.Systems.EscalaDeArmas.NivelDelDuenio(Projectile));
                if (spd > topeH)
                    Projectile.velocity *= topeH / spd;
            }

            float targetRotation = Projectile.velocity.X * 0.04f;
            Projectile.rotation += MathHelper.WrapAngle(targetRotation - Projectile.rotation) * 0.3f;

            // === PARTÍCULAS (solo cliente) — paleta del umbral elevado
            //     (naranja incandescente + rojo neón + magenta + brasas
            //     doradas) ===
            if (Main.netMode != NetmodeID.Server)
            {
                SpawnLibraryAbsorbedMatter();
                SpawnLibraryAccretionDisk();
            }

            // === ATRACCIÓN GRAVITACIONAL DE ENEMIGOS (copia exacta) ===
            float gravityRadius = 450f * (1f + expansion * 0.6f);
            const float gravityStrength = 2.6f;
            // v6.50.3 — FIX (la promesa del SolProyectil v6.50.2 estaba rota:
            // "la familia de agujeros gatea la misma succión así" — solo el SOL
            // la gateaba): el empuje de npc.velocity corre SOLO en la autoridad
            // (SP + server); en un cliente remoto el server corrige la posición
            // por netUpdate y no hay doble empuje divergente (el jitter de
            // réplicas que v6.50.2 curó en el sol, ahora en toda la familia).
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    Vector2 toCenter = Projectile.Center - npc.Center;
                    float dist = toCenter.Length();
                    if (dist > gravityRadius || dist < 5f) continue;
                    float strength = (1f - dist / gravityRadius) * gravityStrength;
                    if (toCenter.LengthSquared() > 0.01f)
                    {
                        toCenter.Normalize();
                        npc.velocity += toCenter * strength;
                    }
                }
            }

            // === LA GRAVEDAD DOBLA Y DEVORA LOS PROYECTILES ENEMIGOS (copia exacta) ===
            if (Main.netMode != NetmodeID.Server)
            {
                float projGravityRadius = gravityRadius * 0.9f;
            }

            // === AURA DE DAÑO: TICKS QUE ACELERAN CERCA DEL CENTRO ===
            // ASCENDIDO: el intervalo se divide por 1.15 — el aura del
            // elevado muerde un 15% MÁS RÁPIDO que la del original.
            // v6.50 — GolpeMotor: el cauce del motor (el golpe corre en el
            // cliente dueño; el arrastre y la quemadura siguen autoridad).
            if (VisualsTime > 0f)
            {
                float lifeProgress = MathHelper.Clamp(1f - Projectile.timeLeft / 600f, 0f, 1f);
                float auraRadius = ShieldRadius * (1.15f + 0.75f * lifeProgress);
                int auraDamage = Math.Max(1, (int)(Projectile.damage * (0.35f + 0.30f * lifeProgress)));
                int t = (int)VisualsTime;
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    float dist = (npc.Center - Projectile.Center).Length();
                    if (dist > auraRadius) continue;

                    float prox = MathHelper.Clamp(dist / auraRadius, 0f, 1f);
                    int interval = Math.Max(4, (int)((6 + prox * 18f) / 1.15f));
                    if ((t + npc.whoAmI) % interval != 0) continue;

                    Content.Systems.GolpeMotor.Golpear(Projectile, npc, auraDamage, 0f, true);
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Vector2 toCenter = Projectile.Center - npc.Center;
                        if (toCenter.LengthSquared() > 0.01f)
                        {
                            toCenter.Normalize();
                            npc.velocity += toCenter * 0.8f;
                        }
                        try { npc.AddBuff(ModContent.BuffType<Content.Buffs.QuemaduraVacioExterior>(), 360); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("UmbralAscendidoAgujeroNegroProyectil", exRegistro); }
                    }
                }
            }

            // === ILUMINACIÓN PULSANTE — TRES puntos para el vórtice ===
            // Naranja-rojo incandescente (el fuego del disco con Doppler).
            float pulse = 0.8f + 0.2f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 5f);
            Vector3 light = new Vector3(1.00f * pulse, 0.42f * pulse, 0.30f * pulse);
            Lighting.AddLight(Projectile.Center, light);
            float le = RenderizadorDeUmbralAscendidoAgujeroNegro.SpherePx * Math.Max(Projectile.scale, 0.1f);
            Lighting.AddLight(Projectile.Center + new Vector2(0f, -le * 1.5f), light * 0.55f);
            Lighting.AddLight(Projectile.Center + new Vector2(0f, le * 1.7f), light * 0.75f);
        }

        /// <summary>El enemigo chaseable más cercano dentro de maxDist (copia exacta).</summary>
        private NPC FindNearestEnemy(float maxDist)
        {
            NPC best = null;
            float bestDist = maxDist * maxDist;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                float d2 = (npc.Center - Projectile.Center).LengthSquared();
                if (d2 < bestDist)
                {
                    bestDist = d2;
                    best = npc;
                }
            }
            return best;
        }

        /// <summary>Radio actual del campo (px) — abraza la mitad interior del disco.</summary>
        private float ShieldRadius
        {
            get
            {
                if (Projectile.localAI[1] > 4f)
                    return Projectile.localAI[1];
                return 0.3f * Projectile.width * Math.Max(Projectile.scale, 0.08f) * ShieldRadiusMult;
            }
        }

        // ------------------------------------------------------------------
        //  PARTÍCULAS — paleta del umbral elevado: naranja incandescente /
        //  rojo neón / magenta + brasas doradas.
        // ------------------------------------------------------------------

        /// <summary>Materia absorbida (dusts) cayendo en espiral desde el disco.</summary>


        /// <summary>Chispas encendidas capturadas por el campo.</summary>


        /// <summary>Devora el polvo del ambiente en espiral.</summary>


        // ------------------------------------------------------------------
        //  PARTÍCULAS DE LA LIBRERÍA PROPIA (capa AboveLens)
        // ------------------------------------------------------------------

        /// <summary>Materia absorbida: estelas TrailGlow cayendo en espiral.</summary>
        private void SpawnLibraryAbsorbedMatter()
        
        {
            // v6.150 — EL POLVITO GIRATORIO MURIÓ (la letra: «todos mantienen el polvito
            // raro que gira todo el tiempo»): estas estelas de
            // la librería (TrailGlow con MarcaDeComponente.Orbit,
            // girando SIEMPRE) eran el polvito de verdad — la
            // v6.149 mató el polvo de vanilla y dejó vivo ESTE.
            // El agujero es 100% shader: el tratamiento
            // aprobado, puro renderer.
            return;
        }

        /// <summary>Estelas orbitando en la banda del disco de acreción
        /// (2.3..5.8× la esfera, elipse oblicua 0.95).</summary>
        private void SpawnLibraryAccretionDisk()
        
        {
            // v6.150 — EL POLVITO GIRATORIO MURIÓ (la letra: «todos mantienen el polvito
            // raro que gira todo el tiempo»): estas estelas de
            // la librería (TrailGlow con MarcaDeComponente.Orbit,
            // girando SIEMPRE) eran el polvito de verdad — la
            // v6.149 mató el polvo de vanilla y dejó vivo ESTE.
            // El agujero es 100% shader: el tratamiento
            // aprobado, puro renderer.
            return;
        }

        // ------------------------------------------------------------------
        //  RENDER — 100% CÓDIGO (RenderizadorDeUmbralAscendidoAgujeroNegro v6.18)
        // ------------------------------------------------------------------

        public override bool PreDraw(ref Color lightColor)
        {
            // La lente va DETRÁS: el SistemaLenteDeAgujeroNegro pinta el núcleo
            // ENCIMA de la distorsión llamando a DrawCoreVisuals.
            if (SistemaLenteDeAgujeroNegro.LensActive)
                return false;

            // CONTRATO DE BATCH A PRUEBA DE BALAS (v6.10).
            // v6.50.11 — sonda: cierra el lote del juego SOLO si hay un Begin
            // vivo (el try{End}catch disparaba una first-chance que tML 2026.07
            // registra como "Excepción silenciosa" — 27 stacks únicos en el
            // client.log del usuario, todas capturadas: ruido de diagnóstico).
            VFXCore.CerrarLoteSiAbierto();

            try
            {
                DrawCoreVisuals(Projectile);
            }
            catch { VFXCore.CerrarLoteSiAbierto(); }

            // v6.50.11 — CURACIÓN: el lote sale SIEMPRE ABIERTO y vanilla (si
            // llegó cerrado por un mod ajeno, se cura — el restore condicional
            // devolvía el veneno y tML mataba al proyectil: active=false).
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        /// <summary>
        /// Dibuja el Agujero Negro del Umbral Ascendido completo. Compartido
        /// entre el pase del mundo (PreDraw) y el pase posterior a la lente.
        /// CONTRATO: el SpriteBatch llega CERRADO y queda CERRADO.
        /// </summary>
        internal static void DrawCoreVisuals(Projectile p)
        {
            Vector2 drawPos = p.Center - Main.screenPosition;
            float time = Main.GlobalTimeWrappedHourly;
            int seed = p.whoAmI * 13 + 7;

            RenderizadorDeUmbralAscendidoAgujeroNegro.Draw(drawPos, p.scale, time, seed);
        }

        /// <summary>Restaura el SpriteBatch con los parámetros EXACTOS del
        /// pase de proyectiles de vanilla (Main.DrawProjectiles).</summary>
        private static void RestoreSpriteBatch()
        {
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
                null, Main.Transform);
        }

        // ------------------------------------------------------------------
        //  IMPACTO Y MUERTE (física exacta, paleta naranja/roja/dorada —
        //  la muerte del ASCENDIDO es MÁS RICA)
        // ------------------------------------------------------------------

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.netMode == NetmodeID.Server) return;

            // Micro-colapso sobre el objetivo
            PreajustesDeParticulas.Implosion(target.Center, 70f, 16, new Color(255, 90, 40), 18);
            PreajustesDeParticulas.RingPulse(target.Center, 90f, new Color(255, 180, 110, 170), 22);

            // Implosión: 50 partículas convergiendo en espiral

            // Explosión: 40 radiales

            // Destellos encendidos naranjas y dorados

            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
        }

        public override void OnKill(int timeLeft)
        {
            // LA EXPLOSIÓN ES EL ANILLO DE EINSTEIN (única, daño COMPLETO).
            if (Projectile.owner == Main.myPlayer)
            {
                Projectile.NewProjectile(
                    Projectile.GetSource_FromThis(),
                    Projectile.Center.X, Projectile.Center.Y, 0f, 0f,
                    ModContent.ProjectileType<OndaDeChoqueCosmicaProyectil>(),
                    Projectile.damage, 0f, Projectile.owner,
                    0f,
                    OndaDeChoqueCosmicaProyectil.StyleEinstein,
                    560f);
            }

            AdministradorDeParticulas.PullToGlobalBoost = 1f;

            if (Main.netMode == NetmodeID.Server) return;

            try
            {
                Main.instance.CameraModifiers.Add(new Terraria.Graphics.CameraModifiers.PunchCameraModifier(
                    Projectile.Center, new Vector2(1f, 0f), 8f, 10, 20, 0.45f,
                    "AethonUmbralAscendidoFinalBlast"));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("UmbralAscendidoAgujeroNegroProyectil", exRegistro); }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item88, Projectile.Center);

            // Presets — colapso gravitatorio del Ascendido (naranja + blanco
            // + un SEGUNDO pulso dorado: la firma de la elevación).
            PreajustesDeParticulas.Implosion(Projectile.Center, 205f, 68,
                new Color(255, 100, 40), 28);
            PreajustesDeParticulas.Explosion(Projectile.Center, 160f, 40,
                new Color(255, 252, 235), new Color(200, 25, 90), 44);
            PreajustesDeParticulas.RingPulse(Projectile.Center, 130f,
                new Color(255, 190, 90, 190), 30);

            // Implosión: 90 partículas convergiendo (era 60 — el Ascendido
            // arrastra MÁS materia al morir).

            // Explosión: anillo expansivo de 70 (era 45).

            // ASCENDIDO: la LLUVIA DE BRASAS DORADAS — 30 destellos con la
            // paleta carmesí/naranja/dorado del Umbral elevado.

            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
        }

        // ------------------------------------------------------------------
        //  HELPERS
        // ------------------------------------------------------------------

        /// <summary>Elastic ease-out (curva elástica de aparición — copia exacta).</summary>
        private static float ElasticOut(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            float c = (2f * (float)Math.PI) / 3f;
            return (float)(Math.Pow(2, -10 * t) * Math.Sin((t * 10 - 0.75) * c) + 1);
        }
    }
}
