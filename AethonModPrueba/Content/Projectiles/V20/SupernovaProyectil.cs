using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.SistemaDeParticulas;
using AethonModPrueba.Content.Projectiles.Cosmic;

namespace AethonModPrueba.Content.Projectiles.V20
{
    /// <summary>
    /// SupernovaProyectil — estrella que colapsa durante 3 segundos y luego
    /// estalla en una supernova masiva (v5.85, reescrito).
    ///
    /// v5.95 — LA CARGA VA DETRÁS DEL SOL (petición del usuario: "sus efectos
    /// BastonDeSupernova y BastonDeNovaDelFenix deben estar detrás de él"): la hija
    /// del sol (ai[2]=1) va con hide=true (nadie más la dibuja
    /// tML: el bucle principal solo excluye a `hide`, así que antes la nova,
    /// con índice MAYOR que el sol, se pintaba ENCIMA de la estrella) y el
    /// SOL dibuja su halo de carga él mismo, antes de sus propias capas
    /// (SolProyectil.DrawStarVisuals → DrawChargeSprites), escalando con el
    /// tamaño real de la estrella (crece con la gigante roja). Lanzada sola
    /// (BastonDeSupernova, ai[2]=0) se dibuja a sí misma normalmente.
    ///
    /// v5.95 — ONDAS STANDALONE REDIMENSIONADAS: 360/450/540 → 240/300/360 y
    /// AoE 340 → 260 (mismo criterio que la v5.94 aplicó al sol — la nova
    /// suelta quedó pendiente de aquel redimensionado).
    ///
    /// v5.91 — LA EXPLOSIÓN FINAL DEL SOL (BastonDeSupernova): el SolProyectil
    /// la invoca en su segundo 7 con el flag ai[2]=1 (SunInvoked) y la mata
    /// EN SU MISMO TICK de muerte → sincronización POR CONSTRUCCIÓN. Cuando
    /// es hija del sol, esta supernova NO genera sus propias ondas/AoE (el
    /// OnKill del SOL es la autoridad: él genera las 3 ondas de fuego con daño
    /// cada 0.1 s + quemadura 10 s y el AoE del núcleo) — la hija aporta EL
    /// ESPECTÁCULO FINAL: flash blanco, estallido, viento estelar y temblor.
    /// Lanzada sola (BastonDeSupernova, ai[2]=0) conserva su explosión COMPLETA.
    ///
    /// v5.91 — PARTÍCULAS DEL COLOR DEL SOL (petición del usuario): la carga ya
    /// NO se blanquea hacia el azul — el halo pasa de dorado (255, 200, 90) a
    /// BLANCO DORADO incandescente (255, 235, 115), el núcleo es blanco-dorado
    /// (255, 250, 215) y la luz se mantiene en la familia cálida de la estrella
    /// (amarillo-oro-naranja, como la corona del SunShader).
    ///
    /// CICLO (180 ticks = 3 segundos exactos):
    ///   - CARGA (0..180): contrae acelerando y se vuelve blanco-dorado,
    ///     atrae enemigos con fuerza CRECIENTE (0.5 → 2.2), genera GoldFlame
    ///     en espiral hacia dentro cada vez más rápido, y tiembla con
    ///     sacudidas de cámara que anticipan el estallido.
    ///   - ONKILL (tick 180): EXPLOSIÓN MASIVA (v5.86/v5.91):
    ///       * [solo standalone] 3 ONDAS EXPANSIVAS DE FUEGO (OndaDeChoqueCosmicaProyectil
    ///         estilo 2, escalonadas): cada una BARRA dañando cada 0.1 s a medida
    ///         que avanza y aplica QUEMADURA (OnFire, 10 s) a los enemigos barridos.
    ///       * [solo standalone] AoE del núcleo de 340 px + quemadura 10 s.
    ///       * Flash blanco gigante + destello de destellos (SparkleStar)
    ///       * 70 lenguas de GoldFlame + 25 chispas blancas + brasas + humo
    ///       * Temblor de cámara fuerte (PunchCameraModifier)
    ///
    /// INTEGRACIÓN CON EL SOL (SolProyectil): el sol la invoca en su segundo 7,
    /// la mantiene centrada y ambos explotan SIMULTÁNEAMENTE en el segundo 10 —
    /// el sol mata a la nova en su propio OnKill (v5.91) y genera las ondas de
    /// fuego él mismo: la explosión final SIEMPRE sale sincronizada.
    /// La fuerza de succión durante la carga se suma a la gravedad creciente
    /// del propio sol → los enemigos son arrastrados al centro de la nova.
    /// </summary>
    public class SupernovaProyectil : ModProjectile
    {
        /// <summary>Duración total de la carga: 3 segundos.</summary>
        private const int ChargeDuration = 180;

        private float Age { get => Projectile.ai[0]; set => Projectile.ai[0] = value; }

        /// <summary>
        /// v5.91 — ¿Fue invocada por el sol? (ai[2] = 1). Las hijas del sol NO
        /// generan ondas/AoE al morir — el OnKill del SOL es la autoridad de la
        /// explosión final (las genera él, sincronizadas con su muerte). Las
        /// novas standalone (BastonDeSupernova, ai[2] = 0) conservan la explosión
        /// completa con ondas y AoE propios.
        /// </summary>
        private bool SunInvoked => Projectile.ai[2] == 1f;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Projectile.type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 80;
            Projectile.height = 80;
            Projectile.tileCollide = false;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = ChargeDuration;
            Projectile.light = 0f;
            Projectile.alpha = 0;
            Projectile.aiStyle = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 30;
            Projectile.ignoreWater = true;
        }

        public override bool? CanCutTiles() => false;

        public override void AI()
        {
            try
            {
                // v5.95 — HIJA DEL SOL: OCULTA — su carga la dibuja el SOL
                // detrás de su propio disco (hide solo afecta al render; el
                // gameplay de la nova no cambia).
                if (SunInvoked)
                    Projectile.hide = true;

                Age += 1f;
                Projectile.velocity *= 0.92f;

                // Progreso de carga: 0 → 1 durante los 3 segundos (con aceleración final).
                float charge = MathHelper.Clamp(Age / ChargeDuration, 0f, 1f);
                // Ease-in cuadrático: los primeros instantes son calma, el final es frenesí.
                float chargeEased = charge * charge;

                // === CARGA: atracción de enemigos con fuerza creciente ===
                float pullRadius = 300f;
                float pullStrength = 0.5f + chargeEased * 1.7f; // 0.5 → 2.2
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    Vector2 toCenter = Projectile.Center - npc.Center;
                    float dist = toCenter.Length();
                    if (dist > pullRadius || dist < 5f) continue;
                    float strength = (1f - dist / pullRadius) * pullStrength;
                    if (toCenter.LengthSquared() > 0.01f)
                    {
                        toCenter.Normalize();
                        npc.velocity += toCenter * strength;
                    }
                }

                // === CARGA: materia dorada en espiral hacia el núcleo ===
                if (Main.netMode != NetmodeID.Server)
                {
                    int spiralCount = 2 + (int)(chargeEased * 2f); // 2 → 4 por frame
                    for (int i = 0; i < spiralCount; i++)
                    {
                        float angle = Age * (0.18f + chargeEased * 0.14f) + i * MathHelper.Pi;
                        float maxDist = 110f - chargeEased * 30f;
                        float dist = maxDist * (1f - charge * 0.55f) + Main.rand.NextFloat(-8f, 8f);
                        Vector2 spawnPos = Projectile.Center + new Vector2(
                            (float)Math.Cos(angle) * dist,
                            (float)Math.Sin(angle) * dist);
                        Vector2 toCenter = Projectile.Center - spawnPos;
                        if (toCenter.LengthSquared() > 0.01f)
                        {
                            toCenter.Normalize();
                            Vector2 tangent = new Vector2(-toCenter.Y, toCenter.X);
                            float speed = 3.5f + chargeEased * 4.5f;
                            Vector2 vel = toCenter * speed + tangent * speed * 0.45f;
                            Dust d = Dust.NewDustPerfect(spawnPos, DustID.GoldFlame,
                                vel, 200, new Color(255, 220, 150), 1.1f);
                            d.noGravity = true;
                            d.fadeIn = 0f;
                        }
                    }

                    // Sacudidas anticipatorias: cada 40 ticks, cada vez más fuertes.
                    if (Age % 40f == 0f && Age > 20f)
                    {
                        try
                        {
                            float rumble = 1.5f + chargeEased * 4.5f;
                            Main.instance.CameraModifiers.Add(new Terraria.Graphics.CameraModifiers.PunchCameraModifier(
                                Projectile.Center, new Vector2(1f, 0f), rumble, 6, 8, 0.3f,
                                "AethonSupernovaCharge"));
                        }
                        catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SupernovaProyectil", exRegistro); }
                    }
                }

                // === CARGA: luz que se INTENSIFICA EN LA FAMILIA CÁLIDA DEL SOL ===
                // v5.91 — sin azul: la luz blanquea dentro de la paleta dorada
                // de la estrella (partículas del color del sol).
                float lightIntensity = 1f + chargeEased * 1.6f;
                Lighting.AddLight(Projectile.Center,
                    new Vector3(1f, 0.85f - 0.05f * chargeEased, 0.55f - 0.1f * chargeEased) * lightIntensity);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SupernovaProyectil", exRegistro); }
        }

        // ================================================================
        //  EXPLOSIÓN MASIVA (OnKill, sincronizada con el sol en el segundo 10)
        // ================================================================
        public override void OnKill(int timeLeft)
        {
            // === v5.91 — HIJA DEL SOL: SOLO ESPECTÁCULO ===
            // Cuando el sol la mata (TryKillSupernova en el OnKill del sol),
            // ESTA nova aporta el flash + estallido + viento estelar — las ONDAS
            // DE FUEGO y el AoE del núcleo los genera EL SOL (autoridad de la
            // sincronización): cero dobles explosiones. Las novas standalone
            // (BastonDeSupernova) conservan su explosión completa.
            if (!SunInvoked)
            {
                // === v5.86/v5.91 — 3 ONDAS EXPANSIVAS DE FUEGO (solo standalone) ===
                // La onda final de la explosión: tres frentes ardientes
                // escalonados (retardo de 8 ticks) con triple anillo rojo/naranja/
                // amarillo y llamas a lo largo del frente. CADA UNA barre daño
                // de área cada 0.1 s a medida que avanza y aplica QUEMADURA
                // (OnFire, 10 s — v5.91: era 5 s).
                // v5.95 — redimensionadas (criterio v5.94 del sol: 360/450/540
                // → 240/300/360, a escala justa).
                // v6.50.2 — FIX (ondas fantasma en MP): gate de MÁQUINA DUEÑA
                // (el patrón de los agujeros) — el server con owner=índice de
                // jugador jamás difunde el NewProjectile; lo engendra el
                // cliente dueño y el propio spawn sincroniza.
                if (Projectile.owner == Main.myPlayer)
                {
                    int waveDamage = Math.Max(1, (int)(Projectile.damage * 0.5f));
                    float[] radii = { 240f, 300f, 360f };
                    for (int i = 0; i < 3; i++)
                    {
                        Projectile.NewProjectile(
                            Projectile.GetSource_FromThis(),
                            Projectile.Center.X, Projectile.Center.Y, 0f, 0f,
                            ModContent.ProjectileType<OndaDeChoqueCosmicaProyectil>(),
                            waveDamage, 0f, Projectile.owner,
                            -i * 8f,                                      // edad: retardo escalonado
                            OndaDeChoqueCosmicaProyectil.StyleFire,
                            radii[i]);                                    // radio máximo
                    }
                }

                // Daño AoE del núcleo de la nova — v6.50 — GolpeMotor (el
                // cauce del motor: crítica real, varianza, on-hit y sync MP
                // del propio motor, resuelto en el cliente dueño; standalone
                // — la hija del sol deja este golpe al OnKill del sol).
                // v5.95: 340 → 260 (mismo criterio v5.94 del sol).
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    float dist = (npc.Center - Projectile.Center).Length();
                    if (dist < 260f)
                    {
                        Content.Systems.GolpeMotor.Golpear(Projectile, npc, Projectile.damage,
                            Projectile.knockBack, true);
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                            npc.AddBuff(BuffID.OnFire, 600); // quemadura 10 s (v5.91)
                    }
                }
            }

            if (Main.netMode == NetmodeID.Server) return;

            // === v6.50.27 — EL DESTELLO DE RAYOS ESTELARES (el reporte, 3ª
            // vez: «el destello final en Sol se ve horrible, sigue siendo
            // un círculo grande y liso, lo mejor es quitarlo o crear un
            // sprite de destello que se vea bien»). LA CAUSA: NovaBurst ES
            // un disco de gradiente radial — dibujado a 560 px se lee
            // EXACTAMENTE como «un círculo grande y liso» (un degradado ES
            // un círculo por definición). LA SOLUCIÓN (la letra del
            // usuario): UN SPRITE DE DESTELLO DE VERDAD — DestelloFinal,
            // la CRUZ DE 8 RAYOS (4 largos en los ejes + 4 cortos en las
            // diagonales + corazón caliente): la forma del lens-flare del
            // cine. El velo de Pantalla.Flash sigue dando el golpe
            // instantáneo; los rayos dan la FORMA. ===
            PreajustesDeParticulas.DestelloFinal(Projectile.Center, 620f,
                new Color(255, 255, 248), new Color(255, 206, 120), 12);

            // Ráfaga de núcleo: interpolación blanco → naranja profundo.
            // v6.50.17 — 46 → 30: el preset ya es un ANILLO (rodea el
            // gradiente, no lo tapa) y la cuenta baja para que la pila
            // no vuelva a clipear.
            PreajustesDeParticulas.Explosion(Projectile.Center, 210f, 30,
                new Color(255, 250, 220), new Color(255, 100, 30), 42);

            // === VIENTO ESTELAR: estelas radiales largas ===
            for (int i = 0; i < 26; i++)
            {
                float angle = (MathHelper.TwoPi / 26) * i + Main.rand.NextFloat(-0.08f, 0.08f);
                Vector2 outward = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
                var p = new DatosDeParticula
                {
                    Position = Projectile.Center + outward * 24f,
                    Velocity = outward * Main.rand.NextFloat(4.5f, 8.5f),
                    Scale = new Vector2(2.6f, 0.55f),
                    Rotation = angle,
                    PackedColor = AdministradorDeParticulas.PackColor(new Color(255, 245, 200, 220)),
                    PackedStartColor = AdministradorDeParticulas.PackColor(new Color(255, 245, 200, 220)),
                    PackedEndColor = AdministradorDeParticulas.PackColor(new Color(255, 90, 20, 20)),
                    TimeLeft = 44,
                    Duration = 44,
                    TextureId = TexturaDeParticula.TrailGlow,
                    BlendMode = 1,
                    LayerPriority = PrioridadesDeCapa.BeforeProjectiles,
                };
                p.EnableComponent(MarcaDeComponente.FadeOut);
                p.EnableComponent(MarcaDeComponente.ColorShift);
                AdministradorDeParticulas.Spawn(p);
            }

            // === v6.43 — PANTALLALIB: EL GOLPE DE PANTALLA COMPLETO ===
            // (sustituye al PunchCameraModifier "AethonSupernovaBlast":
            // misma magnitud 10 en la nueva sacudida de modelo trauma +
            // viñeta + onda expansiva de la librería de pantalla de la
            // casa — el estallido cinematográfico entero).
            // v6.50.28 — EL VELO BLANCO MUERE: Pantalla.Flash dibujaba UN
            // DISCO NovaBurst de ~750 px de radio EN LA CAPA DE UI,
            // ENCIMA de la cruz de rayos (el reporte 4ª vez: «todavía el
            // destello se ve como un círculo plano… no le atinas al
            // destello correctamente del Sol»). El destello final del Sol
            // YA ES la cruz de DestelloFinal de arriba; quedan viñeta +
            // onda + sacudir (los gestos de pantalla que NO son círculos).
            Pantalla.Vineta(0.5f, 1.2f);
            Pantalla.OndaExpansiva(Projectile.Center, 460f, 0.5f, new Color(255, 180, 80), 60f);
            Pantalla.Sacudir(10f, 0.5f);

            // === DUSTS FRONTALES: 70 lenguas de fuego ===
            // v6.50.17 — NACEN EN ANILLO (30-90 px del epicentro): antes
            // nacían TODAS en el centro y el primer frame era una bola
            // sólida — parte de la meseta del «círculo blanco». El frente
            // de fuego nace YA expandiéndose.
            for (int i = 0; i < 70; i++)
            {
                float angle = (MathHelper.TwoPi / 70) * i + Main.rand.NextFloat(-0.1f, 0.1f);
                float speed = Main.rand.NextFloat(7f, 14f);
                Vector2 vel = new Vector2(
                    (float)Math.Cos(angle) * speed,
                    (float)Math.Sin(angle) * speed);
                Color color = Main.rand.NextBool(3)
                    ? new Color(255, 245, 190)
                    : new Color(255, 230, 150);
                Vector2 outward = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
                Dust d = Dust.NewDustPerfect(
                    Projectile.Center + outward * Main.rand.NextFloat(55f, 110f),
                    DustID.GoldFlame, vel, 240, color, 1.8f);
                d.noGravity = true;
                d.fadeIn = 0f;
            }

            // 25 chispas blancas encantadas (nacidas alrededor, no encima)
            for (int i = 0; i < 25; i++)
            {
                Vector2 v = new Vector2(
                    Main.rand.NextFloat(-10f, 10f),
                    Main.rand.NextFloat(-10f, 10f));
                Dust d = Dust.NewDustPerfect(
                    Projectile.Center + v * 4f,
                    DustID.Enchanted_Gold, v, 255, Color.White, 1.2f);
                d.noGravity = true;
                d.fadeIn = 0f;
            }

            // 18 brasas de fuego (con gravedad: llueven tras la nova)
            for (int i = 0; i < 18; i++)
            {
                float angle = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Torch,
                    new Vector2((float)Math.Cos(angle) * Main.rand.NextFloat(4f, 8f),
                                (float)Math.Sin(angle) * Main.rand.NextFloat(4f, 8f)),
                    210, new Color(255, 160, 60), 1.5f);
                d.noGravity = false;
                d.fadeIn = 0f;
            }

            // 14 volutas de humo ascendentes
            for (int i = 0; i < 14; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Smoke,
                    new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-5f, -1f)),
                    110, new Color(130, 80, 50), 1.2f);
                d.noGravity = false;
                d.fadeIn = 0f;
            }

            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item45, Projectile.Center);
        }

        // ================================================================
        //  RENDER DE LA CARGA (contracción + blanco caliente + temblor final)
        // ================================================================
        public override bool PreDraw(ref Color lightColor)
        {
            // v5.95 — HIJA DEL SOL: la carga la dibuja EL SOL, detrás de su
            // propio disco (DrawStarVisuals → DrawChargeSprites). Con
            // hide=true: el juego jamás la pinta (el bucle principal
            // solo excluye a `hide` — antes la nova, de índice MAYOR que el
            // sol, caía ENCIMA de la estrella).
            if (SunInvoked)
                return false;

            try
            {
                Vector2 drawPos = Projectile.Center - Main.screenPosition;

                // v6.50.11 — sonda (el End pelado disparaba first-chance
                // cuando el lote llegó cerrado — el catch lo tragaba, pero
                // tML 2026.07 lo registra como "Excepción silenciosa").
                VFXCore.CerrarLoteSiAbierto();
                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);

                DrawChargeSprites(Projectile, drawPos, 1f);

                Main.spriteBatch.End();
            }
            catch
            {
                // v5.90 — cierre defensivo solo si una excepción cortó el Begin
                // (el try{End} incondicional de v5.88 disparaba una first-chance
                // cada frame que tML registraba como "Excepción silenciosa").
                VFXCore.CerrarLoteSiAbierto();
            }

            // v6.50.11 — curación con sonda (antes Begin incondicional pelado:
            // Main.Rasterizer/Main.Transform via CullCounterClockwise/
            // GameViewMatrix — equivalentes en juego, pero sin el guard de
            // no-pisar-un-Begin-vivo ni el try interno).
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        // ================================================================
        //  SPRITES DE LA CARGA (v5.95)
        // ================================================================

        /// <summary>
        /// v5.95 — Sprites de la CARGA de la supernova: los dibuja EL SOL
        /// detrás de su propio disco (DrawStarVisuals, capa 0 — escalando con
        /// el tamaño real de la estrella) o el propio proyectil cuando va
        /// suelta con BastonDeSupernova (PreDraw standalone, sizeMult=1).
        /// Requiere un batch ADITIVO ya abierto — lo gestiona el llamador.
        /// Halo dorado condensándose (2.0 → 0.6) + núcleo blanco-dorado que
        /// crece con la masa + temblor de anticipación en el tramo final.
        /// </summary>
        internal static void DrawChargeSprites(Projectile p, Vector2 drawPos, float sizeMult)
        {
            Texture2D softGlow = ModContent.Request<Texture2D>(
                "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave").Value;
            if (softGlow == null) return;

            float age = p.ai[0];
            float charge = MathHelper.Clamp(age / ChargeDuration, 0f, 1f);
            float chargeEased = charge * charge;

            // Temblor de anticipación en el último tramo de la carga.
            if (charge > 0.6f)
            {
                float shake = (charge - 0.6f) / 0.4f;
                // v6.36 — LA REGLA DE LA CASA (cero Main.rand en el render):
                // el temblor pasa a ser DETERMINISTA — dos senos
                // inconmensurables por eje (se lee igual de nervioso pero
                // todas las máquinas dibujan el MISMO temblor).
                float t = Main.GlobalTimeWrappedHourly;
                drawPos += new Vector2(
                    (float)Math.Sin(t * 31.7f) * shake * 1.6f +
                    (float)Math.Sin(t * 47.3f) * shake * 0.6f,
                    (float)Math.Cos(t * 37.9f) * shake * 1.6f +
                    (float)Math.Sin(t * 41.1f) * shake * 0.6f);
            }

            Vector2 glowOrigin = softGlow.Size() * 0.5f;

            // === Halo contraído: de dorado (2.0) a BLANCO DORADO compacto (0.6) ===
            // v5.91 — partículas del color del sol: el halo ya NO se
            // desplaza al blanco-AZUL (255,255,245 de la v5.88) — se
            // condensa en BLANCO DORADO (255, 235, 115), la paleta cálida
            // de la corona del SunShader.
            float scale = 2.0f - chargeEased * 1.4f;
            int r = 255;
            int g = (int)(200 + 35 * chargeEased);  // 200 → 235 (dorado → dorado claro)
            int b = (int)(90 + 25 * chargeEased);   // 90 → 115 (sin azul)
            Color halo = new Color(r, g, b, 220);
            // Pulso creciente cerca del estallido.
            float pulse = 1f + (float)Math.Sin(age * (0.25f + chargeEased * 0.5f)) * 0.06f * (1f + chargeEased * 2f);
            Main.spriteBatch.Draw(softGlow, drawPos, null, halo, 0f, glowOrigin,
                scale * pulse * sizeMult, SpriteEffects.None, 0f);

            // Núcleo BLANCO-DORADO que crece en proporción (la masa se condensa).
            float coreScale = 0.4f + chargeEased * 0.28f;
            Color core = new Color(255, 250, 215, 240);
            Main.spriteBatch.Draw(softGlow, drawPos, null, core, 0f, glowOrigin,
                coreScale * pulse * sizeMult, SpriteEffects.None, 0f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            try
            {
                // La materia estellar inflama al contacto (10 s: v5.91 — la
                // quemadura de la nova final acompaña a la de sus ondas).
                target.AddBuff(BuffID.OnFire, 600);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SupernovaProyectil", exRegistro); }
        }
    }
}
