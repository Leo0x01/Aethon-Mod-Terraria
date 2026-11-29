using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;
using AethonMod.Content.Effects.Bruma;
using AethonMod.Content.Systems;

namespace AethonMod.Content.Projectiles.Grimorio
{
    /// <summary>
    /// GiganteRojaProjectile — v6.186 — LA GIGANTE ROJA DEL 120 (la letra:
    /// «agrega una nueva estrella al despertar 120, esta sera una gigante
    /// roja con una posibilidad de aparecer de 1%, se creara una gigante
    /// roja sera 10 veces mas grande que un sol runico normal y explotara
    /// con aberracion cromatica haciendo daño masivo pero su explocion sera
    /// primero una implosion, siguiendo esta secuencia:
    ///   aparece la gigante roja, actua como las otras estrellas pero es mas
    ///   rapida, solo vive 2 segundos;
    ///   al morir inicia una secuencia donde se encoje y su color cambia a
    ///   blanco cuando se encoja 20 veces su tamaño su color es blanco;
    ///   en ese momento comienza a cambiar de color blanco, morado, negro,
    ///   rojo, cada vez mas rapido hasta que en 5 segundos hace el cambio por
    ///   cada 2 frame un color diferente; en este estado se vuelve agresiva
    ///   persiguiendo a todos enemigos y haciendo daño masivo que sera la
    ///   suma del daño de invocacion final mas el daño magico final mas 500;
    ///   luego de los 5 segundos en ese estado pequeño inicia otra secuencia
    ///   de 3 segundos donde su brillo aumenta y hondas de choque salen desde
    ///   la estrella hacia fuera, muy rapido, cada instante mas rapido;
    ///   luego de los 3 segundos una nueva secuencia donde su tamaño crece
    ///   rapidamente hasta tener un tamaño 20% mayor que cuando era pequeña
    ///   y en el momento en el que llega a ese instante explota con una
    ///   fuerte onda de aberracion cromatica que hace daño por segundo en un
    ///   area amplia dejando a todos los enemigos con quemadura del vacio
    ///   que dura 10 segundos»).
    ///
    ///  EL TAMAÑO: el sol rúnico de la casa mide 52 px de radio (RuneSunRenderer
    ///  R a escala 1) — la gigante nace a ×10 (520 px), se encoge a ×0,5
    ///  (26 px: 1/20 de la gigante) y al final crece al 120 % de la pequeña
    ///  (~31 px) para estallar.
    ///
    ///  LA MÁQUINA: ai[0] = el reloj de la secuencia (ticks) · ai[1] = el
    ///  daño del frenesí (mágico final + invocación final + 500) · ai[2] = la
    ///  fase (0 gigante · 1 encoge · 2 frenesí · 3 ondas · 4 crece · 5 estalla
    ///  · 6 muerta). Daño 100 % manual (GolpeMotor — el cauce de la casa).
    /// </summary>
    public class GiganteRojaProjectile : ModProjectile
    {
        // === LOS TAMAÑOS ===
        private const float R_GIGANTE = 520f;     // 10 × el sol rúnico (52)
        private const float R_PEQUENA = 26f;       // 1/20 de la gigante
        private const float R_FINAL = R_PEQUENA * 1.20f;   // 20 % mayor que la pequeña

        // === LOS TIEMPOS ===
        private const int T_VIDA = 120;           // 2 s de gigante
        private const int T_ENCOGE = 70;          // la implosión (≈1,2 s)
        private const int T_FRENESI = 300;         // 5 s de colores
        private const int T_ONDAS = 180;           // 3 s de ondas de choque
        private const int T_CRECE = 22;            // el crecimiento final
        private const int T_ESTALLA = 110;         // la explosión (daño por segundo ×3 + la onda)
        private const float RADIO_ESTALLIDO = 340f;  // el área amplia

        // === LA PALETA DEL FRENESÍ ===
        private static readonly Color Blanco = new(255, 250, 235);
        private static readonly Color Morado = new(150, 70, 220);
        private static readonly Color Negro = new(28, 14, 38);
        private static readonly Color Rojo = new(215, 48, 56);
        private static readonly Color RojoGigante = new(212, 52, 30);
        private static readonly Color Naranja = new(255, 120, 50);
        private static readonly Color BrumaRoja = new(150, 40, 28);
        private static readonly Color BrumaVioleta = new(110, 60, 160);

        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

        private int Fase => (int)Projectile.ai[2];
        private int DanoFrenesi => Math.Max(1, (int)Projectile.ai[1]);

        private float _t;                       // el reloj de la fase
        private float _radio = R_GIGANTE;
        private int _siguienteOnda;
        private int _siguienteGolpeArea;

        public override void SetStaticDefaults() { Main.projFrames[Projectile.type] = 1; }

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
            Projectile.velocity *= 0.2f;            // la gigante nace casi quieta: se impone
            if (Main.netMode != NetmodeID.Server)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item12.WithPitchOffset(-0.55f).WithVolumeScale(1.1f), Projectile.Center);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar.WithPitchOffset(-0.35f).WithVolumeScale(0.8f), Projectile.Center);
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
                case 4: AICrece(); break;
                case 5: AIEstalla(); break;
                default: Projectile.Kill(); break;
            }

            if (_t % 4f == 0f && Fase <= 5)
                Lighting.AddLight(Projectile.Center, 0.9f, 0.35f, 0.2f);
            if (_t % 10f == 0f) Projectile.netUpdate = true;
        }

        private void IrAFase(int fase)
        {
            Projectile.ai[2] = fase;
            _t = 0f;
            Projectile.netUpdate = true;
        }

        /// <summary>LA GIGANTE (2 s): actúa como las demás estrellas pero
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
                // LA IMPLOSIÓN EMPIEZA (la letra: «su explosión será primero
                // una implosión»)
                Projectile.velocity = Vector2.Zero;
                IrAFase(1);
                if (Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.3f).WithVolumeScale(0.9f), Projectile.Center);
                    OndaLib.Kick(6f, 14);
                }
            }
        }

        /// <summary>EL ENCOGIMIENTO: de 520 a 26 px mientras su color va al
        /// blanco — al terminar, es blanca del todo.</summary>
        private void AIEncoje()
        {
            float f = MathHelper.Clamp(_t / T_ENCOGE, 0f, 1f);
            float suave = MathHelper.SmoothStep(0f, 1f, f);
            _radio = MathHelper.Lerp(R_GIGANTE, R_PEQUENA, suave);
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
            // el ritmo: de un color cada 40 t (≈0,7 s) a uno cada 2 t
            float f = MathHelper.Clamp(_t / T_FRENESI, 0f, 1f);
            float periodo = MathHelper.Lerp(40f, 2f, f * f);
            int paso = (int)(_t / Math.Max(2f, periodo));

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

            // LA MORDIDA MASIVA (inmunidad de 8 t por presa: el motor respeta
            // la inmunidad local del proyectil)
            Contacto(DanoFrenesi, 8f);

            if (_t >= T_FRENESI)
            {
                IrAFase(3);
                _siguienteOnda = 0;
                if (Main.netMode != NetmodeID.Server)
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.2f).WithVolumeScale(0.8f), Projectile.Center);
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
                float periodo = MathHelper.Lerp(36f, 7f, f);   // de 0,6 s a 0,12 s entre ondas
                _siguienteOnda = (int)(_t + periodo);
                if (Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.1f + 0.4f * f).WithVolumeScale(0.5f), Projectile.Center);
                    OndaLib.Kick(2.5f + 3f * f, 8);
                }
                // cada onda EMPUJA y muerde a los cercanos (daño del disparo)
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!EsGolpeable(npc)) continue;
                    float d = (npc.Center - Projectile.Center).Length();
                    if (d > 220f) continue;
                    Content.Systems.GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 4f, true);
                    AplicarQuemadura(npc);
                }
            }
            if (_t >= T_ONDAS)
            {
                IrAFase(4);
                _radio = R_PEQUENA;
            }
        }

        /// <summary>EL CRECIMIENTO FINAL: de 26 px al 120 % (≈31 px) muy
        /// rápido — y al llegar, LA EXPLOSIÓN.</summary>
        private void AICrece()
        {
            float f = MathHelper.Clamp(_t / T_CRECE, 0f, 1f);
            _radio = MathHelper.Lerp(R_PEQUENA, R_FINAL, f * f);
            if (f >= 1f)
            {
                _radio = R_FINAL;
                IrAFase(5);
                _siguienteGolpeArea = 0;
                if (Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item12.WithPitchOffset(-0.2f).WithVolumeScale(1.2f), Projectile.Center);
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.5f).WithVolumeScale(1.0f), Projectile.Center);
                    OndaLib.Kick(14f, 22);
                }
            }
        }

        /// <summary>LA EXPLOSIÓN: la onda de aberración cromática y el daño
        /// POR SEGUNDO en un área amplia (cada 30 t), dejando QUEMADURA DEL
        /// VACÍO de 10 s a todos los enemigos del área.</summary>
        private void AIEstalla()
        {
            Projectile.velocity = Vector2.Zero;
            if (_t >= _siguienteGolpeArea && _t <= 90f)
            {
                _siguienteGolpeArea = (int)(_t + 30f);   // un golpe por segundo
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!EsGolpeable(npc)) continue;
                    if ((npc.Center - Projectile.Center).Length() > RADIO_ESTALLIDO) continue;
                    Content.Systems.GolpeMotor.Golpear(Projectile, npc, DanoFrenesi, 5f, true);
                    AplicarQuemadura(npc, 600);           // 10 segundos
                }
            }
            if (_t >= T_ESTALLA)
            {
                Projectile.Kill();
            }
        }

        public override void OnKill(int timeLeft)
        {
            // la purga de la bruma
            try { EstelaLib.ClearTracks(); }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("GiganteRoja.Purga", exRegistro); }
        }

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

        /// <summary>EL CONTACTO: todo enemigo dentro del cuerpo recibe el
        /// golpe (con la inmunidad del motor — `cooldown` de la casa).</summary>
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
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("GiganteRoja.Quemadura", exRegistro); }
        }

        // ================================================================
        //  EL DIBUJO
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
                RegistroSistema.Fallo("GiganteRoja.Dibujo", exRegistro);
            }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        /// <summary>El color de la fase: roja/naranja de gigante · blanco al
        /// encoger · el ciclo del frenesí (acelerando) · blanca creciente en
        /// las ondas · incandescente al crecer · blanca al estallar.</summary>
        private Color ColorDeAhora(out Color nucleo)
        {
            int f = Fase;
            if (f == 0) { nucleo = Naranja; return RojoGigante; }
            if (f == 1)
            {
                float k = MathHelper.Clamp(_t / T_ENCOGE, 0f, 1f);
                nucleo = Color.Lerp(Naranja, Blanco, k);
                return Color.Lerp(RojoGigante, Blanco, k);
            }
            if (f == 2)
            {
                float ff = MathHelper.Clamp(_t / T_FRENESI, 0f, 1f);
                float periodo = MathHelper.Lerp(40f, 2f, ff * ff);
                int paso = (int)(_t / Math.Max(2f, periodo));
                Color c = (paso % 4) switch { 0 => Blanco, 1 => Morado, 2 => Negro, _ => Rojo };
                nucleo = c == Negro ? Morado : Color.Lerp(c, Blanco, 0.6f);
                return c;
            }
            if (f == 3)
            {
                float ff = MathHelper.Clamp(_t / T_ONDAS, 0f, 1f);
                nucleo = Color.Lerp(Blanco, Naranja, ff * 0.5f);
                return Color.Lerp(Rojo, Blanco, 0.4f + 0.5f * ff);
            }
            if (f == 4) { nucleo = Blanco; return Color.Lerp(Rojo, Naranja, 0.5f); }
            // la explosión: blanca incandescente
            float fe = MathHelper.Clamp(_t / 30f, 0f, 1f);
            nucleo = Blanco;
            return Color.Lerp(Blanco, Naranja, fe);
        }

        private void Draw()
        {
            float time = Main.GlobalTimeWrappedHourly;
            Vector2 c = Projectile.Center - Main.screenPosition;
            Color cuerpo = ColorDeAhora(out Color nucleo);
            float R = _radio;

            // === 1. LA BRUMA que la abraza (pase alfa — masa) ===
            if (Fase <= 1)
            {
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                BrumaFX.Cloud(Projectile.Center - Main.screenPosition, R * 1.15f, BrumaRoja,
                    (int)Projectile.ai[0] + 11, time, puffs: Fase == 0 ? 10 : 6, alpha: 0.30f, worldLit: false);
                Main.spriteBatch.End();
            }

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                null, Main.GameViewMatrix.TransformationMatrix);

            // === 2. EL CUERPO: tres capas (la corona, el plasma y el núcleo) ===
            float pulso = 1f + 0.03f * MathF.Sin(time * 2.1f);
            if (cuerpo == Negro)
            {
                // el negro no suma: el cuerpo se dibuja en pase alfa ( masa
                // oscura con el núcleo morado encima)
                Main.spriteBatch.End();
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                Quad(VFXCore.SoftGlow, c, new Vector2(R * 2.0f, R * 2.0f) * pulso, 0f, new Color(14, 8, 20, 235));
                Quad(VFXCore.SoftGlow, c, new Vector2(R * 0.9f, R * 0.9f), 0f, new Color(70, 30, 100, 255));
                Main.spriteBatch.End();
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                Quad(VFXCore.SoftGlow, c, new Vector2(R * 0.5f, R * 0.5f), 0f, Morado * 0.35f);
            }
            else
            {
                // LA ABERRACIÓN CROMÁTICA del cuerpo (la gigante ya la lleva):
                // tres copias desplazadas (roja · verde · azul) — el halo roto
                float ab = Fase == 5 ? 6f : 2.5f;
                Quad(VFXCore.SoftGlow, c + new Vector2(-ab, 0f), new Vector2(R * 2.0f, R * 2.0f) * pulso, 0f,
                    new Color(cuerpo.R, 0, 0, (byte)(cuerpo.A * 0.35f)));
                Quad(VFXCore.SoftGlow, c + new Vector2(ab, 0f), new Vector2(R * 2.0f, R * 2.0f) * pulso, 0f,
                    new Color(0, cuerpo.G, 0, (byte)(cuerpo.A * 0.35f)));
                Quad(VFXCore.SoftGlow, c + new Vector2(0f, -ab), new Vector2(R * 2.0f, R * 2.0f) * pulso, 0f,
                    new Color(0, 0, cuerpo.B, (byte)(cuerpo.A * 0.35f)));
                // el plasma (cuerpo) y el núcleo
                Quad(VFXCore.SoftGlow, c, new Vector2(R * 1.5f, R * 1.5f) * pulso, 0f, cuerpo * 0.55f);
                Quad(VFXCore.SoftGlow, c, new Vector2(R * 0.85f, R * 0.85f), 0f, cuerpo * 0.85f);
                Quad(VFXCore.SoftGlow, c, new Vector2(R * 0.42f, R * 0.42f), 0f, nucleo);
                Quad(VFXCore.SoftGlow, c, new Vector2(R * 0.18f, R * 0.18f), 0f, Blanco);
            }

            // === 3. LA CORONA DE RAYOS (12 radios girando despacio) ===
            int rayos = 12;
            float brilloCorona = Fase == 3 ? 0.6f + 0.4f * MathHelper.Clamp(_t / T_ONDAS, 0f, 1f) : 0.5f;
            for (int i = 0; i < rayos; i++)
            {
                float ang = i / (float)rayos * MathHelper.TwoPi + time * 0.35f;
                Vector2 dir = new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang));
                float p = 0.5f + 0.5f * (float)Math.Sin(time * 2.4f + i * 1.3f);
                LumenLib.Ray(Main.spriteBatch, c + dir * (R * 0.85f), dir,
                    R * (0.25f + 0.2f * p), R * 0.14f, cuerpo == Negro ? Morado : cuerpo,
                    0.35f * brilloCorona + 0.25f * p * brilloCorona, p);
            }

            // === 4. EL ANILLO RÚNICO (el brillo de los soles rúnicos) ===
            if (Fase <= 1)
                SigiloLib.AnilloRunico(Projectile.Center, R * 1.08f, R * 1.08f * 0.36f, -0.55f,
                    time * 0.22f, 10, Math.Max(R * 1.08f / 52f, 0.25f) * 1.35f, time, 0,
                    SigiloLib.CuerpoOro, SigiloLib.PuntaOro, 0.85f);

            // === 5. LAS ONDAS DE CHOQUE (fase 3): frentes que corren afuera ===
            if (Fase == 3 && _t > 0f)
            {
                for (int k = 0; k < 4; k++)
                {
                    float faseOnda = (float)((_t / MathHelper.Lerp(36f, 7f, MathHelper.Clamp(_t / T_ONDAS, 0f, 1f))) + k * 0.25) % 1f;
                    OndaLib.Shock(Main.spriteBatch, c, faseOnda, 260f, Color.Lerp(Rojo, Naranja, 0.5f),
                        0.55f * (1f - faseOnda), (int)Projectile.ai[0] + k, 8f, OndaFalloff.Quadratic, chromatic: true);
                }
            }

            // === 6. LA EXPLOSIÓN (fase 5): la onda de aberración cromática
            //     fuerte, el destello, la aurora, los rayos radiales ===
            if (Fase == 5)
            {
                float ph = MathHelper.Clamp(_t / 40f, 0f, 1f);
                float fade = 1f - MathHelper.Clamp(_t / T_ESTALLA, 0f, 1f);
                OndaLib.Shock(Main.spriteBatch, c, ph, 520f, Color.Lerp(Blanco, Naranja, 0.4f),
                    1f, (int)Projectile.ai[0] + 99, 12f, OndaFalloff.Quadratic, chromatic: true);
                OndaLib.Shock(Main.spriteBatch, c, MathHelper.Clamp(_t / 70f, 0f, 1f), 340f, Morado,
                    0.8f * fade, (int)Projectile.ai[0] + 77, 10f, OndaFalloff.Quadratic, chromatic: true);
                float flashI = MathHelper.Clamp(1f - _t / 14f, 0f, 1f);
                if (flashI > 0f)
                {
                    StormLib.ImpactFlash(Main.spriteBatch, c, 420f * (0.6f + 0.4f * flashI), Naranja, flashI, time * 0.9f);
                    StormLib.ImpactFlash(Main.spriteBatch, c, 240f, Blanco, flashI * 0.8f, -time * 1.2f);
                }
                LumenLib.Aurora(Main.spriteBatch, c, 180f + 120f * ph, time, 0.05f, 0.5f * fade, 17);
                int flick = StormLib.FlickTick(time, 12f);
                for (int i = 0; i < 8; i++)
                {
                    if (!StormLib.IsLit((int)Projectile.ai[0] + 130 + i * 29, flick, 0.6f)) continue;
                    float ang = i / 8f * MathHelper.TwoPi + time * 0.3f;
                    Vector2 dir = new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang));
                    float inner = R + 40f + 160f * ph;
                    StormLib.MultiBolt(Main.spriteBatch, c + dir * inner, c + dir * (inner + 90f * (1f - ph)),
                        (int)Projectile.ai[0] + 130 + i * 29, flick, 5f,
                        Tint(Naranja, 0.6f * fade), Tint(Rojo, 0.6f * fade), Tint(Blanco, 0.9f * fade),
                        0.9f * fade + 0.1f, 16f, 9);
                }
            }

            VFXCore.FlushAdditive();
            Main.spriteBatch.End();
        }

        private static void Quad(Texture2D tex, Vector2 pos, Vector2 size, float rot, Color tint)
        {
            if (tint.A == 0) return;
            Main.spriteBatch.Draw(tex, pos, null, tint, rot,
                new Vector2(tex.Width, tex.Height) * 0.5f,
                size / new Vector2(tex.Width, tex.Height), SpriteEffects.None, 0f);
        }

        private static Color Tint(Color c, float f)
        {
            f = MathHelper.Clamp(f, 0f, 1f);
            return new Color(c.R, c.G, c.B, (byte)(int)(255f * f));
        }
    }
}
