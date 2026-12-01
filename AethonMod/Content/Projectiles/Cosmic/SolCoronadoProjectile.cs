using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Effects.Bruma;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Cosmic
{
    /// <summary>
    /// SolCoronadoProjectile — v6.189 — EL SOL RÚNICO CON CORONA SOLAR.
    ///
    /// LA LETRA: «crea una nueva arma, sera un sol runico pero intenta ponerle
    /// una corona solar, arcos solares como un sol real, o sea eso seria una
    /// bruma detras del sol con una turbulencia suave y muy concentrada».
    ///
    /// TRES CAPAS, en este orden de dibujo (PreDraw devuelve false: el sol no
    /// tiene sprite — lo pinta todo el código):
    ///  · (a) LA CORONA DE BRUMA, DETRÁS del cuerpo: <see cref="NubesCorona"/>
    ///    nubes pequeñas de BrumaFX (humo de verdad — R3) en PANTALLA, pegadas al
    ///    limbo, que giran lentamente, aparecen y se disuelven. Luminosas
    ///    (BeginGlow): la corona es plasma que brilla; una masa (BeginMass)
    ///    ocluiría el cielo y apagaría el sol. Su brillo integrado queda por
    ///    debajo del cuerpo (el sim tools/sim_solcoronado_v6189.py lo mide).
    ///  · (b) EL CUERPO con RuneSunRenderer.DrawSunBody (el plasma de la casa)
    ///    y su anillo rúnico (SigiloLib.AnilloRunico, en coords de MUNDO —
    ///    igual que las estrellas hijas).
    ///  · (c) LOS ARCOS SOLARES (protuberancias): <see cref="Arcos"/> lazos que
    ///    nacen de dos puntos del limbo separados 40–70°, suben en semicírculo y
    ///    vuelven a caer; cada uno vive 2–4 s y nace desfasado.
    ///
    /// TODO el dibujo es determinista: la semilla (ai[0]) y el reloj propio
    /// (localAI[0], en segundos) deciden cada píxel — cero Main.rand en Draw
    /// (R5/R22). El contacto lo resuelve GolpeMotor con SU cooldown por
    /// enemigo; al morir estalla en una nova de bruma dorada.
    /// </summary>
    public class SolCoronadoProjectile : ModProjectile
    {
        // ══════════════════════════════════════════════════════════════════════
        //  LAS CONSTANTES DE LA CORONA — PÚBLICAS: el sim lee ESTE archivo
        //  (tools/sim_solcoronado_v6189.py) y comprueba la geometría antes de
        //  que el sol llegue al juego.
        // ══════════════════════════════════════════════════════════════════════
        public const float Radio = 34f;
        public const int Vida = 300;
        public const int NubesCorona = 10;
        public const float NubeRadioMin = 0.35f;
        // v6.189 — EL AJUSTE DEL SIM (tools/sim_solcoronado_v6189.py): con radio
        // 0,60 y alfa 0,18–0,35 la corona OPACABA al sol (brillo integrado 96 %
        // del cuerpo de máx, 62 % de media; la letra pide que la bruma quede
        // DETRÁS como fondo). Con estas tres cotas el sim mide 35,6 % de máx y
        // 25,7 % de media (2000 instantes × 50 semillas): la bruma se lee, el sol manda.
        public const float NubeRadioMax = 0.46f;
        public const float NubeDistMin = 1.05f;
        public const float NubeDistMax = 1.45f;
        public const float NubeAlfaMin = 0.11f;
        public const float NubeAlfaMax = 0.20f;
        public const float NubePeriodoMin = 1.5f;
        public const float NubePeriodoMax = 3f;
        public const float NubeGiroMin = 0.08f;
        public const float NubeGiroMax = 0.14f;
        public const int Arcos = 6;
        public const float ArcoAlturaMin = 1.5f;
        public const float ArcoAlturaMax = 1.9f;
        public const float ArcoVidaMin = 2f;
        public const float ArcoVidaMax = 4f;

        /// <summary>Ticks entre golpes al MISMO enemigo (≥ 12: el contacto no
        /// golpea cada tick; 24 = 0,4 s).</summary>
        public const int GolpeCooldown = 24;

        private const float RotacionPropia = 0.02f;      // rad/tick — el plasma gira sobre sí mismo
        private const int PuntosArco = 28;               // los 24–32 puntos del arco elíptico
        private const int BrumaPuffs = 3;                // cúmulos por nube: pequeña y concentrada

        /// <summary>El sol no tiene sprite: toma la textura del ítem (asset que
        /// YA vive en el .tmod — R38); PreDraw devuelve false y la pinta el código.</summary>
        public override string Texture => "AethonMod/Content/Weapons/Cosmic/SolCoronado";

        /// <summary>El cooldown de golpe por enemigo (whoAmI → tick en que vuelve a poder golpearse).</summary>
        private readonly Dictionary<int, uint> _proximoGolpe = new Dictionary<int, uint>();

        /// <summary>La semilla de ESTE sol: la echa el disparo (ai[0]); si el
        /// cable la trajo vacía, nace del identity — nunca del azar del dibujo.</summary>
        private int Semilla => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : Projectile.identity % 9973 + 1;

        /// <summary>EL RELOJ PROPIO: segundos de vida contados en localAI[0].</summary>
        private float Reloj => Projectile.localAI[0] / 60f;

        public override void SetStaticDefaults() { Main.projFrames[Type] = 1; }

        public override void SetDefaults()
        {
            Projectile.width = (int)(Radio * 2f);
            Projectile.height = (int)(Radio * 2f);
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Vida;                 // R23: nace sabiendo morir (5 s)
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;              // muere al chocar con los tiles → nova
            Projectile.light = 1.2f;
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            Projectile.timeLeft = Vida;
        }

        /// <summary>El pase de vanilla queda EN SILENCIO (el patrón de SakugaDelCielo):
        /// el contacto lo resuelve GolpeMotor con su cooldown por enemigo. Mientras
        /// dura el golpe del motor la puerta se abre SOLO para el blanco exacto —
        /// el motor llama a p.Damage() y necesita la colisión.</summary>
        public override bool? CanHitNPC(NPC target)
            => GolpeMotor.EnCurso(Projectile.whoAmI) && GolpeMotor.EsObjetivo(target.whoAmI);

        public override void AI()
        {
            // EL RELOJ: cada sol cuenta sus ticks desde que nace — la corona, los
            // lazos y el giro leen ESTE reloj (nada de azar en el dibujo: R5/R22).
            Projectile.localAI[0] += 1f;
            Projectile.rotation += RotacionPropia;
            if (Main.netMode != NetmodeID.Server)
                Lighting.AddLight(Projectile.Center, 1.0f, 0.78f, 0.38f);

            // EL CONTACTO: por el cauce del motor, con cooldown propio por enemigo.
            uint ahora = Main.GameUpdateCount;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                int id = npc.whoAmI;
                if (_proximoGolpe.TryGetValue(id, out uint hasta) && ahora < hasta) continue;
                if (!Projectile.Hitbox.Intersects(npc.Hitbox)) continue;
                GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 4f, true);
                _proximoGolpe[id] = ahora + (uint)GolpeCooldown;
            }
            // la higiene del diccionario: sin enemigos que limpiar, no crece
            if (_proximoGolpe.Count > 64) _proximoGolpe.Clear();
        }

        public override void OnKill(int timeLeft)
        {
            Vector2 centro = Projectile.Center;
            // === LA NOVA: el daño del estallido en UNA pasada por el motor (como
            //     la familia: RuneSunProjectile.OnKill) — el radio entero de la bruma.
            try
            {
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    if ((npc.Center - centro).Length() < SolCoronadoNovaProjectile.Radio)
                    {
                        GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 5f, true);
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                            npc.AddBuff(BuffID.OnFire, 180);
                    }
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Nova", exRegistro); }

            if (Main.netMode == NetmodeID.Server) return;

            // === EL NACIMIENTO DE LA NOVA: SOLO EL DUEÑO (R44 — el patrón de la
            //     casa `owner == Main.myPlayer`): si el sol muere por tiempo en
            //     un cliente, la nova la pare UNO y el alambre la lleva al resto.
            //     La onda de choque vive dentro de la nova (OndaLib.Shock). ===
            try
            {
                if (Projectile.owner == Main.myPlayer)
                {
                    Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), centro, Vector2.Zero,
                        ModContent.ProjectileType<SolCoronadoNovaProjectile>(), 0, 0f, Projectile.owner,
                        SolCoronadoNovaProjectile.Radio, 0f, Semilla);
                }
                OndaLib.Kick(3f, 8);
                Terraria.Audio.SoundEngine.PlaySound(new SoundStyle("AethonMod/Content/Sounds/SolCoronadoNova", SoundType.Sound)
                {
                    Volume = 0.9f,
                    PitchVariance = 0.04f,
                    MaxInstances = 2,
                }, centro);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Nova.Visual", exRegistro); }
        }

        // ================================================================
        //  EL DIBUJO — corona (bruma) → cuerpo (shader + anillo) → arcos
        // ================================================================
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                DibujarCorona();
                DibujarCuerpoYAnillo();
                DibujarArcos();
            }
            catch (System.Exception exRegistro)
            {
                VFXCore.CerrarLoteSiAbierto();
                RegistroSistema.Fallo("SolCoronado.Dibujo", exRegistro);
            }
            // R21/R49: TODO PreDraw sale con el lote de vanilla ABIERTO y válido
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        /// <summary>El fundido de vida: nace encendiéndose (12 ticks) y muere
        /// apagándose (los últimos 30 ticks); si lo mata un tile, estalla entero.</summary>
        private float AlphaDeAhora
        {
            get
            {
                float nace = MathHelper.Clamp(Projectile.localAI[0] / 12f, 0f, 1f);
                float muere = MathHelper.Clamp(Projectile.timeLeft / 30f, 0f, 1f);
                return MathHelper.Lerp(0.6f, 1f, nace) * MathHelper.Lerp(0.5f, 1f, muere);
            }
        }

        // ── (a) LA CORONA DE BRUMA — en PANTALLA, DETRÁS del cuerpo ─────────────
        // La secuencia de lotes de BrumaNovaGiganteProjectile: cerrar el lote
        // ajeno → abrir el lote de bruma → las nubes → End → cerrar por si acaso.
        private void DibujarCorona()
        {
            Vector2 centro = Projectile.Center - Main.screenPosition;
            float t = Reloj;
            int semilla = Semilla;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                BrumaFX.BeginGlow();
                for (int i = 0; i < NubesCorona; i++)
                {
                    float giro = MathHelper.Lerp(NubeGiroMin, NubeGiroMax, VFXCore.Hash01(semilla, i, 4));
                    float periodo = MathHelper.Lerp(NubePeriodoMin, NubePeriodoMax, VFXCore.Hash01(semilla, i, 5));
                    float fase = VFXCore.Hash01(semilla, i, 1) * MathHelper.TwoPi;
                    // el ángulo: su puesto en la corona + el giro lento + la TURBULENCIA suave (0,25 rad)
                    float ang = i / (float)NubesCorona * MathHelper.TwoPi + giro * t
                        + 0.25f * MathF.Sin(MathHelper.TwoPi * t / periodo + fase);
                    float dist = MathHelper.Lerp(NubeDistMin, NubeDistMax, VFXCore.Hash01(semilla, i, 2)) * Radio;
                    float radio = MathHelper.Lerp(NubeRadioMin, NubeRadioMax, VFXCore.Hash01(semilla, i, 3)) * Radio;
                    // aparece y se disuelve: el alfa respira en SU período, desfasado
                    float alfa = MathHelper.Lerp(NubeAlfaMin, NubeAlfaMax,
                        0.5f + 0.5f * MathF.Sin(MathHelper.TwoPi * t / periodo + fase));
                    Color color = Color.Lerp(new Color(255, 160, 60), new Color(255, 200, 110), VFXCore.Hash01(semilla, i, 6));
                    BrumaFX.Cloud(centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist, radio, color,
                        semilla + i * 31, t, BrumaPuffs, alpha: alfa);
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Corona", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Corona", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        // ── (b) EL CUERPO: el plasma de la casa + el anillo rúnico ─────────────
        private void DibujarCuerpoYAnillo()
        {
            float t = Reloj;
            float alphaMul = AlphaDeAhora;
            // la paleta dorada: disco dorado, limbo naranja
            RuneSunRenderer.DrawSunBody(Projectile.Center - Main.screenPosition, Radio, Projectile.rotation, t,
                new Color(255, 200, 70), new Color(255, 120, 30), new Color(255, 90, 20),
                new Color(255, 210, 120), new Color(255, 120, 50), new Color(255, 230, 160),
                0.9f, alphaMul);

            // EL ANILLO RÚNICO — el lote aditivo de la casa (Begin/FlushAdditive),
            // centro en MUNDO como las estrellas hijas (AnillosSolaresHijos).
            float a = Radio * 1.18f;
            VFXCore.Begin();
            SigiloLib.AnilloRunico(Projectile.Center, a, a * 0.38f, -0.55f, t * 0.45f, 8, 0.8f, t, 0,
                SigiloLib.CuerpoOro, SigiloLib.PuntaOro, alphaMul);
            VFXCore.FlushAdditive();
        }

        // ── (c) LOS ARCOS SOLARES — protuberancias que suben y vuelven a caer ──
        private void DibujarArcos()
        {
            Vector2 centro = Projectile.Center - Main.screenPosition;
            float t = Reloj;
            int semilla = Semilla;
            float fade = AlphaDeAhora;
            // lo que va DIRECTO al lote (Capsule) se dibuja TRAS AbrirAdditive (R49)
            VFXCore.AbrirAdditive();
            try
            {
                for (int i = 0; i < Arcos; i++)
                {
                    float vida = MathHelper.Lerp(ArcoVidaMin, ArcoVidaMax, VFXCore.Hash01(semilla, i, 7));
                    float fase = VFXCore.Hash01(semilla, i, 7);
                    float altura = MathHelper.Lerp(ArcoAlturaMin, ArcoAlturaMax, VFXCore.Hash01(semilla, i, 8)) * Radio;
                    float separacion = MathHelper.Lerp(MathHelper.ToRadians(40f), MathHelper.ToRadians(70f), VFXCore.Hash01(semilla, i, 9));
                    float ancho = MathHelper.Lerp(1.5f, 2.5f, VFXCore.Hash01(semilla, i, 10));
                    // el lazo nace en SU puesto de la corona y deriva lentamente con el sol
                    float angBase = i / (float)Arcos * MathHelper.TwoPi
                        + VFXCore.Hash01(semilla, i, 11) * (MathHelper.TwoPi / Arcos) * 0.5f
                        + Projectile.rotation * 0.3f;
                    Color color = Color.Lerp(new Color(255, 150, 60), new Color(255, 220, 140), VFXCore.Hash01(semilla, i, 12));

                    // EL CICLO DEL LAZO (el reloj determinista): crece 0→1 en el primer 30 %,
                    // brilla del 30 al 60 % y se disuelve en el último 40 %.
                    float ciclo = (t / vida + fase) % 1f;
                    float e;
                    if (ciclo < 0.3f) e = Suave(ciclo / 0.3f);
                    else if (ciclo < 0.6f) e = 1f;
                    else e = 1f - Suave((ciclo - 0.6f) / 0.4f);
                    if (e <= 0.01f) continue;

                    // LA ERUPCIÓN: el lazo SUBE desde el limbo (0,6 → 1,0 de su altura) y cae
                    float alturaAhora = altura * (0.6f + 0.4f * e);
                    Vector2 n = new Vector2(MathF.Cos(angBase), MathF.Sin(angBase));   // la radial del lazo
                    Vector2 u = new Vector2(-n.Y, n.X);                                 // la tangencial
                    float piesR = Radio * MathF.Cos(separacion * 0.5f);
                    float semiCuerda = Radio * MathF.Sin(separacion * 0.5f);
                    Vector2 medio = centro + n * piesR;                                // el pie medio del lazo
                    float semiMenor = alturaAhora - piesR;                             // hasta el apogeo exacto

                    Vector2 anterior = Vector2.Zero;
                    bool hayAnterior = false;
                    for (int k = 0; k <= PuntosArco; k++)
                    {
                        float s = k / (float)PuntosArco;
                        float phi = MathF.PI * s;
                        Vector2 p = medio + u * (MathF.Cos(phi) * semiCuerda) + n * (MathF.Sin(phi) * semiMenor);
                        if (hayAnterior)
                        {
                            Vector2 seg = p - anterior;
                            float len = seg.Length();
                            if (len > 0.05f)
                            {
                                // fino en los pies, grueso en el apogeo
                                float grosor = ancho * (0.55f + 0.45f * MathF.Sin(phi));
                                // el plasma RECORRE el lazo: una onda que sube con el reloj
                                float flujo = 0.7f + 0.3f * MathF.Sin(MathHelper.TwoPi * (s * 1.5f - t * 0.6f) + fase * 6.28f);
                                float alfa = e * flujo * fade * 0.55f;
                                VFXCore.Capsule((p + anterior) * 0.5f, len, grosor, MathF.Atan2(seg.Y, seg.X),
                                    VFXCore.Tint(color, alfa));
                            }
                        }
                        anterior = p;
                        hayAnterior = true;
                    }
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Arcos", exRegistro); }
            // el lote aditivo de los arcos cierra AQUÍ (jamás un End a mano tras un Flush: R49)
            VFXCore.CerrarLoteSiAbierto();
        }

        private static float Suave(float x)
        {
            x = MathHelper.Clamp(x, 0f, 1f);
            return x * x * (3f - 2f * x);
        }
    }

    /// <summary>
    /// SolCoronadoNovaProjectile — v6.189 — LA NOVA DE BRUMA DORADA del Sol Coronado.
    /// La receta de BrumaNovaGiganteProjectile a escala pequeña: la nube MADRE
    /// (el cuerpo disolviéndose) + DIEZ cúmulos que corren al borde, crecen y
    /// derivan; encima el aliento aditivo y el fogonazo; y la onda de choque con
    /// aberración cromática (OndaLib.Shock). Radio 260 px, 40 ticks. Es
    /// cosmética: el daño lo resolvió el sol en su OnKill.
    /// ai[0] = radio en px · ai[2] = semilla.
    /// </summary>
    public class SolCoronadoNovaProjectile : ModProjectile
    {
        public const int Radio = 260;
        public const int Vida = 40;
        private const int T_ONDA = 16;
        private const int CUMULOS = 10;

        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

        private float RadioNova => MathHelper.Clamp(Projectile.ai[0], 60f, 600f);

        public override void SetStaticDefaults() { Main.projFrames[Type] = 1; }

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Vida;
            Projectile.netImportant = true;        // la pare el dueño: el alambre la lleva a todos
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            Projectile.timeLeft = Vida;
            Projectile.velocity = Vector2.Zero;
        }

        public override void AI()
        {
            if (Main.netMode == NetmodeID.Server) return;
            float f = MathHelper.Clamp((Vida - Projectile.timeLeft) / (float)Vida, 0f, 1f);
            float arde = (1f - f) * (f < 0.15f ? f / 0.15f : 1f);
            Lighting.AddLight(Projectile.Center, 0.95f * arde, 0.70f * arde, 0.30f * arde);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.Server) return false;
            try
            {
                DibujarNova();
            }
            catch (System.Exception exRegistro)
            {
                RegistroSistema.Fallo("SolCoronadoNova", exRegistro);
            }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        private void DibujarNova()
        {
            float t = Main.GlobalTimeWrappedHourly;
            float edad = Vida - Projectile.timeLeft;
            float vida = MathHelper.Clamp(edad / Vida, 0f, 1f);
            float fadeIn = MathHelper.Clamp(vida * 5f, 0f, 1f);
            float apagon = 1f - vida;                            // se muere disolviéndose
            if (apagon <= 0.03f) return;

            float abre = 1f - (1f - vida) * (1f - vida) * (1f - vida);   // easeOutCubic
            float radioNova = MathHelper.Lerp(0.14f, 1f, abre) * RadioNova;
            float esc = RadioNova / 260f;
            int semilla = (int)Projectile.ai[2] % 97 + 11;

            Vector2 centro = Projectile.Center - Main.screenPosition;
            Color masaOro = new Color(150, 85, 20);        // el humo DORADO (oscuro: la luz la pone el estallido)
            Color masaClara = new Color(210, 140, 50);     // el ámbar del interior

            VFXCore.CerrarLoteSiAbierto();
            try
            {
                BrumaFX.BeginMass();
                // LA NUBE MADRE: el cuerpo del sol disolviéndose en humo dorado.
                if (vida < 0.35f)
                {
                    float corazon = 1f - vida / 0.35f;
                    BrumaFX.Cloud(centro, 110f * esc * (0.6f + 0.4f * corazon), masaOro,
                        semilla, t, 5, alpha: 0.55f * apagon * corazon);
                }
                // EL CÍRCULO EXTERIOR: diez cúmulos que corren al borde, crecen y derivan
                for (int k = 0; k < CUMULOS; k++)
                {
                    float ang = k / (float)CUMULOS * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float tamano = (70f + 60f * vida) * esc;
                    BrumaFX.Cloud(pos, tamano, masaOro, semilla + 17 + k * 31, t + k * 0.53f, 3,
                        alpha: 0.58f * apagon * fadeIn);
                    BrumaFX.Cloud(pos, tamano * 0.55f, masaClara, semilla + 53 + k * 31, t * 0.8f + k * 0.4f, 2,
                        alpha: 0.34f * apagon * fadeIn);
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // EL ALIENTO dorado (la lectura nocturna: toda bruma oscura necesita
            // aliento aditivo) + el fogonazo inicial
            try
            {
                VFXCore.Begin();
                Color aliento = new Color(255, 200, 110);
                for (int k = 0; k < CUMULOS; k++)
                {
                    float ang = k / (float)CUMULOS * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 2.1f + k * 1.31f);
                    VFXCore.Quad(pos, aliento * (0.13f * apagon * fadeIn * late),
                        new Vector2(70f * esc, 70f * esc));
                }
                if (edad < 10f)
                {
                    float fogonazo = 1f - edad / 10f;
                    VFXCore.Quad(Projectile.Center,
                        new Color(255, 240, 200) * (0.65f * fogonazo * fogonazo),
                        new Vector2(200f * fogonazo * esc + 40f, 200f * fogonazo * esc + 40f));
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro) { VFXCore.CerrarLoteSiAbierto(); RegistroSistema.Fallo("SolCoronadoNova.Aliento", exRegistro); }

            // LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA (la firma de la casa)
            float frente = edad / (T_ONDA + 6f);
            if (frente < 1f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    OndaLib.Shock(Main.spriteBatch, centro, frente, RadioNova, new Color(255, 200, 150),
                        0.6f * (1f - frente), semilla, 10f, OndaFalloff.Quadratic, chromatic: true);
                }
                catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova.Onda", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }
    }
}
