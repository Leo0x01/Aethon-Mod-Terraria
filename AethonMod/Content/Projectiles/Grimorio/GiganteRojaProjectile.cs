using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;
using AethonMod.Content.Systems;

namespace AethonMod.Content.Projectiles.Grimorio
{
    /// <summary>
    /// GiganteRojaProjectile — v6.186 → v6.187 — LA GIGANTE ROJA DEL 120 (la
    ///  letra, segunda versión con correcciones): «una gigante roja con una
    ///  posibilidad de aparecer de 1 %, será 3 veces más grande que un sol
    ///  rúnico normal y explotará con aberración cromática haciendo daño
    ///  masivo pero su explosión será primero una implosión: aparece la
    ///  gigante roja, actúa como las otras estrellas pero es más rápida, solo
    ///  vive 5 segundos; al morir inicia una secuencia donde se encoge y su
    ///  color cambia a blanco cuando se encoge 4 veces su tamaño su color es
    ///  blanco; en ese momento comienza a cambiar de color blanco, morado,
    ///  negro, rojo, cada vez más rápido — para hacer el cambio de color debes
    ///  cambiar el color directamente de la estrella, no agregar nada extra, ya
    ///  el mod cuenta con estrellas de varios colores — hasta que en 5
    ///  segundos hace el cambio por cada 2 frames; en este estado se vuelve
    ///  agresiva persiguiendo a todos los enemigos y haciendo daño masivo que
    ///  será la suma del daño de invocación final más el daño mágico final más
    ///  500; luego de los 5 segundos en ese estado pequeño inicia otra
    ///  secuencia de 3 segundos donde su brillo aumenta y ondas de choque salen
    ///  desde la estrella hacia fuera, muy rápido, cada instante más rápido;
    ///  luego de 3 segundos de ondas de choque llega una nueva secuencia donde
    ///  su tamaño crece rápidamente hasta tener un tamaño 7 veces mayor que
    ///  cuando era pequeña y en el momento en el que llega a ese instante
    ///  explota con una fuerte onda de choque y aberración cromática que hace
    ///  daño por segundo en un área amplia dejando a todos los enemigos con
    ///  quemadura del vacío que dura 10 segundos».
    ///
    ///  v6.187 — LAS DOS CURAS: (1) EL ERROR DEL CLIENT.LOG («hay un error en
    ///  el proyectil de la gigante roja»): «End was called, but Begin has not
    ///  yet been called» ×519 — el dibujo hacía End tras FlushAdditive (que
    ///  ya cierra SU lote). AHORA cada tramo abre su propio lote y sale con
    ///  VFXCore.RestaurarLoteVanilla(). (2) «el brillo que usa es un círculo
    ///  plano, tenemos una librería para crear destellos sin usar círculos
    ///  planos» y «la forma correcta de cambiar el color es cambiando el color
    ///  completo de la estrella, ya tenemos estrellas de otros colores»: la
    ///  estrella ES el sol rúnico de la casa (RuneSunRenderer.DrawSunBody — el
    ///  plasma, las manchas, el destello, sin círculos planos) y su COLOR
    ///  CAMBIA por su PALETA (main/darker/accent/back/shine) — blanco, morado,
    ///  negro y rojo son colores de sol de verdad, no brillos encima.
    ///
    ///  LOS TAMAÑOS: el sol rúnico mide 52 px de radio → la gigante nace a
    ///  ×3 (156 px), se encoge a ¼ (39 px) y al final crece a ×7 lo pequeño
    ///  (273 px) y estalla al llegar.
    ///  LA MÁQUINA: ai[0] = semilla · ai[1] = daño del frenesí (mágico final +
    ///  invocación final + 500) · ai[2] = fase (0 gigante · 1 encoge · 2
    ///  frenesí · 3 ondas · 4 crece-y-estalla · 5 muerta). Daño manual (GolpeMotor).
    /// </summary>
    public class GiganteRojaProjectile : ModProjectile
    {
        // === LOS TAMAÑOS ===
        private const float R_GIGANTE = 156f;     // 3 × el sol rúnico (52)
        private const float R_PEQUENA = 39f;       // 1/4 de la gigante
        private const float R_FINAL = R_PEQUENA * 7f;   // 7 × lo pequeño (273)

        // === LOS TIEMPOS ===
        private const int T_VIDA = 300;            // 5 s de gigante
        private const int T_ENCOGE = 60;           // la implosión (1 s)
        private const int T_FRENESI = 300;         // 5 s de colores
        private const int T_ONDAS = 180;           // 3 s de ondas de choque
        private const int T_CRECE = 26;            // el crecimiento final — al llegar, estalla
        private const int T_ESTALLA = 96;           // la explosión (daño por segundo ×3 + la onda)
        private const float RADIO_ESTALLIDO = 420f; // el área amplia

        // === LAS PALETAS DE SOL (la estrella cambia de color: su paleta) ===
        private static readonly Color GiantRed = new(255, 90, 40);
        private static readonly Color BlancoSol = new(210, 230, 255);

        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

        private int Fase => (int)Projectile.ai[2];
        private int DanoFrenesi => Math.Max(1, (int)Projectile.ai[1]);

        private float _t;                       // el reloj de la fase
        private float _radio = R_GIGANTE;
        private int _siguienteOnda;
        private int _siguienteGolpeArea;

        public override void SetStaticDefaults() { Main.projFrames[Projectile.type] = 1; }

        /// <summary>v6.188 — LOS SONIDOS PROPIOS DE LA GIGANTE (la letra: «para
        /// mejorar a la gigante roja quiero que tenga sus propios efectos de
        /// sonidos, puedes crear efectos de sonidos para la gigante roja»):
        /// cinco actos sintetizados por la casa (tools/sonidos_gigante_v6188.py
        /// — 44,1 kHz 16-bit): el nacimiento, la implosión, el frenesí, la
        /// onda y el estallido.</summary>
        private static Terraria.Audio.SoundStyle Sonido(string nombre, float pitch = 0f, float volumen = 1f)
            => new Terraria.Audio.SoundStyle("AethonMod/Content/Sounds/" + nombre, Terraria.Audio.SoundType.Sound)
            {
                MaxInstances = 1,
                Volume = volumen,
                Pitch = pitch,
            };

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.friendly = false;            // daño manual (GolpeMotor)
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 3600;             // la máquina decide cuándo muere
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            _radio = R_GIGANTE;
            _t = 0f;
            Projectile.ai[2] = 0f;
            Projectile.velocity *= 0.2f;
            if (Main.netMode != NetmodeID.Server)
            {
                Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteNace"), Projectile.Center);
                OndaLib.Kick(10f, 20);
            }
        }

        // ================================================================
        //  LA SECUENCIA
        // ================================================================
        public override void AI()
        {
            _t += 1f;
            switch (Fase)
            {
                case 0: AIGigante(); break;
                case 1: AIEncoje(); break;
                case 2: AIFrenesi(); break;
                case 3: AIOndas(); break;
                case 4: AIEstalla(); break;
                default: Projectile.Kill(); break;
            }
            if (_t % 4f == 0f && Fase <= 4)
                Lighting.AddLight(Projectile.Center, 0.9f, 0.35f, 0.2f);
            if (_t % 10f == 0f) Projectile.netUpdate = true;
        }

        private void IrAFase(int fase)
        {
            Projectile.ai[2] = fase;
            _t = 0f;
            Projectile.netUpdate = true;
        }

        /// <summary>LA GIGANTE (5 s): actúa como las demás estrellas pero
        /// MÁS RÁPIDA — persigue a su presa a 6,5 px/t y muerde lo que toca.</summary>
        private void AIGigante()
        {
            float vel = 6.5f;
            NPC presa = PresaCercana(1400f);
            if (presa != null)
            {
                Vector2 hacia = presa.Center - Projectile.Center;
                float l = hacia.Length();
                if (l > 1f) Projectile.velocity = Vector2.Lerp(Projectile.velocity, hacia / l * vel, 0.18f);
            }
            else Projectile.velocity *= 0.97f;
            if (Projectile.velocity.Length() > vel) Projectile.velocity = Vector2.Normalize(Projectile.velocity) * vel;

            Contacto(Projectile.damage, 0f);

            if (_t >= T_VIDA)
            {
                Projectile.velocity = Vector2.Zero;
                IrAFase(1);
                if (Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteEncoge"), Projectile.Center);
                    OndaLib.Kick(6f, 14);
                }
            }
        }

        /// <summary>EL ENCOGIMIENTO: de 156 a 39 px mientras su color va al
        /// blanco — al terminar, es blanca del todo.</summary>
        private void AIEncoje()
        {
            float f = MathHelper.Clamp(_t / T_ENCOGE, 0f, 1f);
            _radio = MathHelper.Lerp(R_GIGANTE, R_PEQUENA, MathHelper.SmoothStep(0f, 1f, f));
            if (f >= 1f)
            {
                _radio = R_PEQUENA;
                IrAFase(2);
            }
        }

        /// <summary>EL FRENESÍ (5 s): blanca → morada → negra → roja, cada vez
        /// más rápido (hasta un color cada 2 frames al final); AGRESIVA con
        /// todos los enemigos y daño MASIVO (mágico final + invocación final +
        /// 500) por mordida.</summary>
        private void AIFrenesi()
        {
            float f = MathHelper.Clamp(_t / T_FRENESI, 0f, 1f);
            _ = f;
            float vel = 9.5f;
            NPC presa = PresaCercana(1400f);
            if (presa != null)
            {
                Vector2 hacia = presa.Center - Projectile.Center;
                float l = hacia.Length();
                if (l > 1f) Projectile.velocity = Vector2.Lerp(Projectile.velocity, hacia / l * vel, 0.35f);
            }
            else Projectile.velocity *= 0.95f;
            if (Projectile.velocity.Length() > vel) Projectile.velocity = Vector2.Normalize(Projectile.velocity) * vel;

            Contacto(DanoFrenesi, 8f);

            if (_t >= T_FRENESI)
            {
                IrAFase(3);
                _siguienteOnda = 0;
                if (Main.netMode != NetmodeID.Server)
                    Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteFrenesi"), Projectile.Center);
            }
        }

        /// <summary>LAS ONDAS DE CHOQUE (3 s): el brillo crece y las ondas
        /// salen hacia fuera — muy rápido, cada instante más rápido.</summary>
        private void AIOndas()
        {
            Projectile.velocity *= 0.90f;
            if (_t >= _siguienteOnda)
            {
                float f = MathHelper.Clamp(_t / T_ONDAS, 0f, 1f);
                float periodo = MathHelper.Lerp(36f, 7f, f);
                _siguienteOnda = (int)(_t + periodo);
                if (Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteOnda", 0.1f + 0.5f * f, 0.7f), Projectile.Center);
                    OndaLib.Kick(2.5f + 3f * f, 8);
                }
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!EsGolpeable(npc)) continue;
                    if ((npc.Center - Projectile.Center).Length() > 220f) continue;
                    Content.Systems.GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 4f, true);
                    AplicarQuemadura(npc);
                }
            }
            if (_t >= T_ONDAS)
            {
                IrAFase(4);
                _radio = R_PEQUENA;
                _siguienteGolpeArea = 0;
                if (Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteOnda", -0.2f, 0.9f), Projectile.Center);
                    OndaLib.Kick(6f, 14);
                }
            }
        }

        /// <summary>EL CRECIMIENTO Y LA EXPLOSIÓN (la letra: «su tamaño crece
        /// rápidamente hasta tener un tamaño 7 veces mayor que cuando era
        /// pequeña y EN EL MOMENTO en el que llega a ese instante explota»):
        /// de 39 a 273 px en T_CRECE ticks; al llegar, LA EXPLOSIÓN — la onda
        /// de choque con aberración cromática y el daño POR SEGUNDO en un
        /// área amplia, con QUEMADURA DEL VACÍO de 10 s a todos.</summary>
        private void AIEstalla()
        {
            Projectile.velocity *= 0.85f;
            float f = MathHelper.Clamp(_t / T_CRECE, 0f, 1f);
            _radio = MathHelper.Lerp(R_PEQUENA, R_FINAL, f * f);
            if (_t < T_CRECE) return;          // aún crece

            if (_t == T_CRECE)
            {
                _radio = R_FINAL;
                _siguienteGolpeArea = T_CRECE;
                // v6.188 — LA EXPLOSIÓN COMO LA DE LOS SOLES RÚNICOS (la letra:
                //     «cuando termine de crecer la explosión debe ser una
                //     explosión como la que tienen los soles rúnicos, pero más
                //     masiva y cargada»): la receta EXACTA del SunProjectile
                //     (CosmicShockwaveProjectile StyleNova + Explosion +
                //     RingPulse ×2 + los rayos radiales + el golpe de cámara),
                //     escalada a la gigante (radio 920 · explosión 540 · 40
                //     rayos). Nace en la AUTORIDAD; el estallido visual en cada
                //     pantalla lo hace su propio dibujo (abajo).
                ExplotarComoUnSol();
                if (Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteEstalla"), Projectile.Center);
                    OndaLib.Kick(14f, 22);
                }
            }
            if (_t >= _siguienteGolpeArea && _t <= T_CRECE + 90f)
            {
                _siguienteGolpeArea = (int)(_t + 30f);   // un golpe por segundo
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!EsGolpeable(npc)) continue;
                    if ((npc.Center - Projectile.Center).Length() > RADIO_ESTALLIDO) continue;
                    Content.Systems.GolpeMotor.Golpear(Projectile, npc, DanoFrenesi, 5f, true);
                    AplicarQuemadura(npc, 600);
                }
            }
            if (_t >= T_CRECE + T_ESTALLA) Projectile.Kill();
        }

        /// <summary>v6.188 — LA EXPLOSIÓN DE SOL, A ESCALA DE GIGANTE: la
        /// receta de SunProjectile.OnKill (StyleNova + las partículas) con sus
        /// radios multiplicados. Nace en la autoridad; la onda viaja sola.</summary>
        private void ExplotarComoUnSol()
        {
            if (Projectile.owner == Main.myPlayer)
            {
                Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                    Projectile.Center.X, Projectile.Center.Y, 0f, 0f,
                    ModContent.ProjectileType<global::AethonMod.Content.Projectiles.Cosmic.CosmicShockwaveProjectile>(),
                    Math.Max(1, DanoFrenesi), 0f, Projectile.owner,
                    0f, global::AethonMod.Content.Projectiles.Cosmic.CosmicShockwaveProjectile.StyleNova,
                    920f);
            }
            if (Main.netMode == NetmodeID.Server) return;
            global::AethonMod.Content.Particles.ParticlePresets.Explosion(Projectile.Center, 540f, 48,
                new Color(255, 245, 200), new Color(255, 90, 20), 50);
            global::AethonMod.Content.Particles.ParticlePresets.RingPulse(Projectile.Center, 620f,
                new Color(255, 210, 100, 210), 34);
            global::AethonMod.Content.Particles.ParticlePresets.RingPulse(Projectile.Center, 860f,
                new Color(255, 80, 30, 150), 46);
            for (int i = 0; i < 40; i++)
            {
                float angle = (MathHelper.TwoPi / 40) * i + Main.rand.NextFloat(-0.1f, 0.1f);
                Vector2 outward = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
                var p = new global::AethonMod.Content.Particles.ParticleData
                {
                    Position = Projectile.Center + outward * 60f,
                    Velocity = outward * Main.rand.NextFloat(7f, 14f),
                    Scale = new Vector2(3.2f, 0.7f),
                    Rotation = angle,
                    PackedColor = global::AethonMod.Content.Particles.ParticleManager.PackColor(new Color(255, 240, 180, 190)),
                    PackedStartColor = global::AethonMod.Content.Particles.ParticleManager.PackColor(new Color(255, 240, 180, 190)),
                    PackedEndColor = global::AethonMod.Content.Particles.ParticleManager.PackColor(new Color(255, 90, 20, 20)),
                    TimeLeft = 54,
                    Duration = 54,
                    TextureId = global::AethonMod.Content.Particles.ParticleTex.TrailGlow,
                    BlendMode = 1,
                    LayerPriority = global::AethonMod.Content.Particles.LayerPriorities.BeforeProjectiles,
                };
                p.EnableComponent(global::AethonMod.Content.Particles.ComponentFlag.FadeOut);
                p.EnableComponent(global::AethonMod.Content.Particles.ComponentFlag.ColorShift);
                global::AethonMod.Content.Particles.ParticleManager.Spawn(p);
            }
            try
            {
                Main.instance.CameraModifiers.Add(new Terraria.Graphics.CameraModifiers.PunchCameraModifier(
                    Projectile.Center, new Vector2(1f, 0f), 8f, 12, 18, 0.45f, "AethonGiganteNova"));
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("GiganteRoja.Nova", exRegistro); }
        }

        public override void OnKill(int timeLeft) { }

        // ================================================================
        //  LOS AYUDANTES
        // ================================================================
        private NPC PresaCercana(float radio)
        {
            NPC mejor = null;
            float mejorD = radio * radio;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                float d = (npc.Center - Projectile.Center).LengthSquared();
                if (d < mejorD) { mejorD = d; mejor = npc; }
            }
            return mejor;
        }

        private static bool EsGolpeable(NPC npc)
        {
            if (npc == null || !npc.active) return false;
            if (VFXCore.EsObjetivo(npc)) return true;
            return npc.friendly && !npc.townNPC && npc.lifeMax > 5
                   && npc.chaseable && !npc.dontTakeDamage && !npc.immortal;
        }

        private void Contacto(int dano, float cooldown)
        {
            float margen = _radio * 0.55f + 12f;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!EsGolpeable(npc)) continue;
                if ((npc.Center - Projectile.Center).Length() > margen) continue;
                Projectile.localNPCHitCooldown = (int)Math.Max(1f, cooldown);
                Content.Systems.GolpeMotor.Golpear(Projectile, npc, dano, 3f, true);
                AplicarQuemadura(npc, 300);
            }
        }

        private void AplicarQuemadura(NPC npc, int ticks = 600)
        {
            if (npc == null || !npc.active) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            try
            {
                int q = ModContent.BuffType<global::AethonMod.Content.Buffs.QuemaduraVacioExterior>();
                if (q > 0 && !npc.HasBuff(q)) npc.AddBuff(q, ticks);
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("GiganteRoja.Quemadura", exRegistro); }
        }

        // ================================================================
        //  EL DIBUJO — LA ESTRELLA ES EL SOL RÚNICO (sin círculos planos)
        // ================================================================
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                Draw();
            }
            catch (System.Exception exRegistro)
            {
                VFXCore.CerrarLoteSiAbierto();
                global::AethonMod.Content.Systems.RegistroSistema.Fallo("GiganteRoja.Dibujo", exRegistro);
            }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        /// <summary>LA PALETA DE AHORA: la estrella cambia de color CAMBIANDO
        /// SU PROPIO COLOR (la letra) — cada color es una paleta de sol.</summary>
        private void PaletaDeAhora(out Color main, out Color darker, out Color accent,
            out Color backHot, out Color backRed, out Color shine)
        {
            switch (Fase)
            {
                case 0:
                    main = new Color(255, 130, 95); darker = new Color(148, 32, 16); accent = new Color(120, 0, 0);
                    backHot = GiantRed; backRed = new Color(255, 40, 15); shine = new Color(255, 110, 60);
                    return;
                case 1:
                    {
                        float k = MathHelper.Clamp(_t / T_ENCOGE, 0f, 1f);
                        main = Color.Lerp(new Color(255, 130, 95), BlancoSol, k);
                        darker = Color.Lerp(new Color(148, 32, 16), new Color(150, 170, 200), k);
                        accent = Color.Lerp(new Color(120, 0, 0), new Color(170, 190, 220), k);
                        backHot = Color.Lerp(GiantRed, BlancoSol, k);
                        backRed = Color.Lerp(new Color(255, 40, 15), new Color(200, 220, 255), k);
                        shine = Color.Lerp(new Color(255, 110, 60), BlancoSol, k);
                        return;
                    }
                case 2:
                    {
                        float ff = MathHelper.Clamp(_t / T_FRENESI, 0f, 1f);
                        float periodo = MathHelper.Lerp(40f, 2f, ff * ff);
                        int paso = (int)(_t / Math.Max(2f, periodo));
                        switch ((paso % 4))
                        {
                            case 0: main = BlancoSol; darker = new Color(170, 190, 220); accent = new Color(140, 160, 200); backHot = new Color(255, 255, 255); backRed = new Color(220, 230, 255); shine = Color.White; return;
                            case 1: main = new Color(190, 120, 255); darker = new Color(80, 30, 150); accent = new Color(60, 0, 110); backHot = new Color(150, 70, 220); backRed = new Color(100, 40, 180); shine = new Color(225, 200, 255); return;
                            case 2: main = new Color(28, 14, 38); darker = new Color(10, 4, 16); accent = new Color(40, 10, 60); backHot = new Color(70, 30, 110); backRed = new Color(30, 10, 50); shine = new Color(120, 90, 170); return;
                            default: main = new Color(255, 80, 60); darker = new Color(160, 20, 20); accent = new Color(120, 0, 0); backHot = new Color(255, 50, 0); backRed = new Color(255, 30, 10); shine = new Color(255, 160, 120); return;
                        }
                    }
                case 3:
                    {
                        float ff = MathHelper.Clamp(_t / T_ONDAS, 0f, 1f);
                        main = Color.Lerp(new Color(255, 80, 60), BlancoSol, 0.5f + 0.5f * ff);
                        darker = Color.Lerp(new Color(160, 20, 20), new Color(180, 200, 230), 0.5f + 0.5f * ff);
                        accent = new Color(150, 60, 40);
                        backHot = Color.Lerp(new Color(255, 50, 0), Color.White, ff);
                        backRed = Color.Lerp(new Color(255, 30, 10), new Color(220, 230, 255), ff);
                        shine = Color.Lerp(new Color(255, 160, 120), Color.White, ff);
                        return;
                    }
                default:
                    // la explosión: incandescente, blanca
                    main = Color.White; darker = new Color(255, 200, 170); accent = new Color(255, 120, 80);
                    backHot = new Color(255, 255, 255); backRed = new Color(255, 120, 60); shine = Color.White;
                    return;
            }
        }

        private void Draw()
        {
            float time = Main.GlobalTimeWrappedHourly;
            Vector2 c = Projectile.Center;
            float R = _radio;
            PaletaDeAhora(out Color main, out Color darker, out Color accent,
                out Color backHot, out Color backRed, out Color shine);

            // === 1. EL CUERPO: EL SOL RÚNICO DE LA CASA (plasma, manchas,
            //     destello — sin círculos planos) con la paleta de ahora ===
            float alphaMul = Fase == 3 ? 1f + 0.5f * MathHelper.Clamp(_t / T_ONDAS, 0f, 1f) : 1f;
            if (Fase == 4) alphaMul = 1.4f;
            RuneSunRenderer.DrawSunBody(c - Main.screenPosition, R, Projectile.rotation + time * 0.15f, time,
                main, darker, accent, backHot, backRed, shine, 0.35f, alphaMul);

            // === 2. LOS EXTRAS ADITIVOS (corona, ondas, estallido) — cada uno
            //     abre SU lote y sale con el vanilla restaurado ===
            VFXCore.AbrirAdditive();
            try
            {
                // LA CORONA DE RAYOS (LumenLib.Ray — filamentos, no discos)
                int rayos = 14;
                float brilloCorona = Fase == 3 ? 0.6f + 0.5f * MathHelper.Clamp(_t / T_ONDAS, 0f, 1f) : 0.5f;
                for (int i = 0; i < rayos; i++)
                {
                    float ang = i / (float)rayos * MathHelper.TwoPi + time * 0.35f;
                    Vector2 dir = new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang));
                    float p = 0.5f + 0.5f * (float)Math.Sin(time * 2.4f + i * 1.3f);
                    LumenLib.Ray(Main.spriteBatch, c - Main.screenPosition + dir * (R * 0.85f), dir,
                        R * (0.25f + 0.2f * p), R * 0.14f, main, 0.35f * brilloCorona + 0.25f * p * brilloCorona, p);
                }
                // v6.188 — SIN DESTELLO EN EL CENTRO (la letra: «tiene como un brillo
                //     en el centro, ese brillo está mal, no tiene que tener
                //     ningún brillo en el centro»): el LumenLib.Flare del centro
                //     murió — el cuerpo ES el sol rúnico.

                // LAS ONDAS DE CHOQUE (fase 3): frentes que corren afuera
                if (Fase == 3 && _t > 0f)
                {
                    float ff = MathHelper.Clamp(_t / T_ONDAS, 0f, 1f);
                    for (int k = 0; k < 4; k++)
                    {
                        float faseOnda = (float)((_t / MathHelper.Lerp(36f, 7f, ff)) + k * 0.25) % 1f;
                        OndaLib.Shock(Main.spriteBatch, c - Main.screenPosition, faseOnda, 260f, main,
                            0.55f * (1f - faseOnda), (int)Projectile.ai[0] + k, 8f, OndaFalloff.Quadratic, chromatic: true);
                    }
                }

                // v6.188 — LA EXPLOSIÓN YA NO SE DIBUJA AQUÍ: vive en
                //     ExplotarComoUnSol (la receta de los soles rúnicos — la onda
                //     StyleNova y las partículas) nacida al llegar al tamaño.
                //     El ImpactFlash y la Aurora de la v6.187 (la «casilla
                //     cuadrada»: un quad sin bordes difuminados) murieron.
            }
            catch (System.Exception exRegistro)
            {
                global::AethonMod.Content.Systems.RegistroSistema.Fallo("GiganteRoja.Extras", exRegistro);
            }
            // el lote aditivo de los extras cierra AQUÍ (FlushAdditive ya
            // cerraba el suyo en la v6.186: el End doble fue el error del log)
            VFXCore.CerrarLoteSiAbierto();
        }

        private static Color Tint(Color c, float f)
        {
            f = MathHelper.Clamp(f, 0f, 1f);
            return new Color(c.R, c.G, c.B, (byte)(int)(255f * f));
        }
    }
}
