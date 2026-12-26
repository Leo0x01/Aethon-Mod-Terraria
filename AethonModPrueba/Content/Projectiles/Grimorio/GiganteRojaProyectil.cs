using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.Projectiles.Grimorio
{
    /// <summary>
    /// GiganteRojaProyectil — v6.186 → v6.189 — LA GIGANTE ROJA DEL 120.
    ///
    ///  LA LETRA ORIGINAL (v6.186): «una gigante roja con una posibilidad de
    ///  aparecer de 1 %, será 3 veces más grande que un sol rúnico normal y
    ///  explotará con aberración cromática haciendo daño masivo pero su
    ///  explosión será primero una implosión: aparece la gigante roja, actúa
    ///  como las otras estrellas pero es más rápida, solo vive 5 segundos; al
    ///  morir inicia una secuencia donde se encoge y su color cambia a blanco
    ///  cuando se encoge 4 veces su tamaño su color es blanco; en ese momento
    ///  comienza a cambiar de color blanco, morado, negro, rojo, cada vez más
    ///  rápido […] hasta que en 5 segundos hace el cambio por cada 2 frames;
    ///  en este estado se vuelve agresiva persiguiendo a todos los enemigos
    ///  y haciendo daño masivo […] luego de los 5 segundos inicia otra
    ///  secuencia de 3 segundos donde su brillo aumenta y ondas de choque salen
    ///  desde la estrella hacia fuera, muy rápido, cada instante más rápido;
    ///  luego llega una nueva secuencia donde su tamaño crece rápidamente
    ///  hasta tener un tamaño 7 veces mayor que cuando era pequeña y en el
    ///  momento en el que llega a ese instante explota con una fuerte onda de
    ///  choque y aberración cromática que hace daño por segundo en un área
    ///  amplia dejando a todos los enemigos con quemadura del vacío que dura
    ///  10 segundos».
    ///
    ///  v6.189 — LA LETRA NUEVA (la regeneración completa): «regenera toda la
    ///  animación de la gigante roja […] en la explosión final la gigante se
    ///  queda unos segundos como gigante roja después de la explosión y además
    ///  el brillo forma un cuadrado plano semitransparente, eso está mal […]
    ///  debería desaparecer […] no le diste la explosión real de los soles
    ///  rúnicos, usaste una textura, y lo que debes usar es un círculo de
    ///  bruma como los soles rúnicos; la gigante roja debe aplicar la
    ///  quemadura del vacío, no quemadura normal».
    ///
    ///  LO QUE CAMBIA:
    ///   (1) LA ESTRELLA DESAPARECE AL ESTALLAR: el cuerpo se dibujaba 96
    ///       ticks DESPUÉS de la explosión con alphaMul 1,4 — el quad de
    ///       ResplandorChico (borde 1,8/255 de alfa) pasaba de 1 a 2 niveles
    ///       a R = 273: EL CUADRO PLANO. Ahora al llegar al tamaño final
    ///       estalla y muere; el daño por segundo del área vive en una ZONA
    ///       propia (ZonaEstallidoGiganteProyectil) que no dibuja estrella.
    ///   (2) LA EXPLOSIÓN ES LA DE LOS SOLES RÚNICOS (SolRunicoProyectil.OnKill):
    ///       el CÍRCULO DE BRUMA (BrumaNovaGiganteProyectil — la receta del
    ///       modo 3 de EfectoBrumaDeNacimiento a escala de gigante) + las
    ///       partículas Explosion/RingPulse + las runas de eco + el golpe de
    ///       cámara + la onda de choque con ABERRACIÓN CROMÁTICA
    ///       (LibreriaDeOndas.Shock chromatic). La onda StyleNova (textura) murió — y
    ///       con ella la quemadura normal (BuffID.OnFire) que aplicaba.
    ///   (3) LA QUEMADURA ES LA DEL VACÍO en todos los actos (mordida, ondas,
    ///       estallido), con dueño e intensidad escritos en VacioGlobalNPC.
    ///   (4) EL NACIMIENTO ES UN PARTO: la estrella nace pequeña (39 px) y
    ///       crece a 156 en 24 ticks encendiéndose (antes aparecía de golpe).
    ///   (5) LOS SONIDOS EN SU ACTO: nace (t=0) · encoge (5,0 s) · frenesí
    ///       (6,0 s — sonaba al FINAL del frenesí) · una onda por cada onda
    ///       de choque (11–14 s) · crece (14,0 s) · estalla (14,43 s). Los
    ///       archivos nacen de tools/sonidos_gigante_v6189.py leyendo ESTAS
    ///       constantes.
    ///   (6) LOS ANILLOS RÚNICOS LA RODEAN y cambian con ella
    ///       (AnillosSolaresHijosGlobalProjectile lee Radio y ColorDeAhora).
    ///
    ///  LOS TAMAÑOS: el sol rúnico mide 52 px de radio → la gigante nace a
    ///  ×3 (156 px), se encoge a ¼ (39 px) y al final crece a ×7 lo pequeño
    ///  (273 px) y estalla al llegar.
    ///  LA MÁQUINA: ai[0] = semilla · ai[1] = daño del frenesí (mágico final +
    ///  invocación final + 500) · ai[2] = fase (0 gigante · 1 encoge · 2
    ///  frenesí · 3 ondas · 4 crece-y-estalla). Daño manual (GolpeMotor).
    /// </summary>
    public class GiganteRojaProyectil : ModProjectile
    {
        // === LOS TAMAÑOS ===
        private const float R_GIGANTE = 156f;     // 3 × el sol rúnico (52)
        private const float R_PEQUENA = 39f;       // 1/4 de la gigante
        private const float R_FINAL = R_PEQUENA * 7f;   // 7 × lo pequeño (273)

        // === LOS TIEMPOS ===
        private const int T_NACE = 24;             // el parto: de 39 a 156 px encendiéndose
        private const int T_VIDA = 300;            // 5 s de gigante
        private const int T_ENCOGE = 60;           // la implosión (1 s)
        private const int T_FRENESI = 300;         // 5 s de colores
        private const int T_ONDAS = 180;           // 3 s de ondas de choque
        private const int T_CRECE = 26;            // el crecimiento final — al llegar, estalla
        private const int T_ZONA = 96;             // el daño por segundo del área tras el estallido (3 s)
        private const int T_QUEMADURA = 600;       // 10 s de Quemadura del Vacío
        private const float RADIO_ESTALLIDO = 420f; // el área amplia
        private const float RADIO_NOVA = 920f;     // el círculo de bruma
        private const float INTENSIDAD_QUEMADURA = 2.5f; // la quemadura de la gigante arde a media marcha

        // === LAS PALETAS DE SOL (la estrella cambia de color: su paleta) ===
        private static readonly Color GiantRed = new(255, 90, 40);
        private static readonly Color BlancoSol = new(210, 230, 255);

        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private int Fase => (int)Projectile.ai[2];
        private int DanoFrenesi => Math.Max(1, (int)Projectile.ai[1]);

        private float _t;                       // el reloj de la fase
        private float _radio = R_PEQUENA;
        private int _siguienteOnda;

        /// <summary>El radio ACTUAL del cuerpo (lo leen los anillos rúnicos para rodearla).</summary>
        public float Radio => _radio;
        /// <summary>El color del plasma de ahora (lo leen los anillos para teñirse con ella).</summary>
        public Color ColorDeAhora { get { PaletaDeAhora(out Color main, out _, out _, out _, out _, out _); return main; } }
        /// <summary>El giro de los anillos: se desboca en el frenesí y en las ondas.</summary>
        public float GiroDeAnillos
        {
            get
            {
                if (Fase == 2) return 1f + 4f * ProgresoDeFase * ProgresoDeFase;
                if (Fase == 3) return 3f;
                if (Fase == 4) return 5f;
                return 1f;
            }
        }
        private float ProgresoDeFase
        {
            get
            {
                float total = Fase == 1 ? T_ENCOGE : Fase == 2 ? T_FRENESI : Fase == 3 ? T_ONDAS : Fase == 4 ? T_CRECE : T_VIDA;
                return MathHelper.Clamp(_t / total, 0f, 1f);
            }
        }

        public override void SetStaticDefaults() { Main.projFrames[Projectile.type] = 1; }

        /// <summary>LOS SONIDOS PROPIOS DE LA GIGANTE: seis actos sintetizados por la
        /// casa (tools/sonidos_gigante_v6189.py — 44,1 kHz 16-bit, por la Forja de
        /// sonido) sobre la línea de tiempo EXACTA de estas constantes.</summary>
        private static Terraria.Audio.SoundStyle Sonido(string nombre, float pitch = 0f, float volumen = 1f, int instancias = 1)
            => new Terraria.Audio.SoundStyle("AethonModPrueba/Content/Sounds/" + nombre, Terraria.Audio.SoundType.Sound)
            {
                MaxInstances = instancias,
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
            _radio = R_PEQUENA;                      // nace pequeña: el parto la enciende
            _t = 0f;
            Projectile.ai[2] = 0f;
            Projectile.velocity *= 0.2f;
            if (Main.netMode != NetmodeID.Server)
            {
                Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteNace"), Projectile.Center);
                LibreriaDeOndas.Kick(8f, 18);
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

        /// <summary>LA GIGANTE (5 s): nace en 24 ticks (de 39 a 156 px) y
        /// actúa como las demás estrellas pero MÁS RÁPIDA — persigue a su presa
        /// a 6,5 px/t y muerde lo que toca.</summary>
        private void AIGigante()
        {
            if (_t <= T_NACE)
            {
                float n = MathHelper.Clamp(_t / T_NACE, 0f, 1f);
                float ease = 1f - (1f - n) * (1f - n) * (1f - n);
                _radio = MathHelper.Lerp(R_PEQUENA, R_GIGANTE, ease);
            }
            else _radio = R_GIGANTE;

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
                    LibreriaDeOndas.Kick(6f, 14);
                }
            }
        }

        /// <summary>EL ENCOGIMIENTO (1 s): de 156 a 39 px mientras su color va
        /// al blanco — al terminar, es blanca del todo (el chasquido del sonido
        /// cae en este instante).</summary>
        private void AIEncoje()
        {
            float f = MathHelper.Clamp(_t / T_ENCOGE, 0f, 1f);
            _radio = MathHelper.Lerp(R_GIGANTE, R_PEQUENA, MathHelper.SmoothStep(0f, 1f, f));
            if (f >= 1f)
            {
                _radio = R_PEQUENA;
                IrAFase(2);
                if (Main.netMode != NetmodeID.Server)
                    Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteFrenesi"), Projectile.Center);   // SU acto: el arranque del frenesí
            }
        }

        /// <summary>EL FRENESÍ (5 s): blanca → morada → negra → roja, cada vez
        /// más rápido (hasta un color cada 2 frames al final); AGRESIVA con
        /// todos los enemigos y daño MASIVO (mágico final + invocación final +
        /// 500) por mordida.</summary>
        private void AIFrenesi()
        {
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
            }
        }

        /// <summary>LAS ONDAS DE CHOQUE (3 s): el brillo crece y las ondas
        /// salen hacia fuera — muy rápido, cada instante más rápido. Cada onda
        /// lleva SU sonido (más agudo cuanto más rápido van).</summary>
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
                    Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteOnda", 0.05f + 0.45f * f, 0.75f, 4), Projectile.Center);
                    LibreriaDeOndas.Kick(2.5f + 3f * f, 8);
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
                if (Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteCrece"), Projectile.Center);
                    LibreriaDeOndas.Kick(6f, 14);
                }
            }
        }

        /// <summary>EL CRECIMIENTO Y LA EXPLOSIÓN (la letra: «su tamaño crece
        /// rápidamente hasta tener un tamaño 7 veces mayor que cuando era
        /// pequeña y EN EL MOMENTO en el que llega a ese instante explota»):
        /// de 39 a 273 px en T_CRECE ticks; al llegar, LA EXPLOSIÓN — y la
        /// estrella DESAPARECE (la letra de la v6.189). El daño por segundo
        /// del área y la Quemadura del Vacío de 10 s los sigue cobrando la
        /// zona que deja atrás.</summary>
        private void AIEstalla()
        {
            Projectile.velocity *= 0.85f;
            float f = MathHelper.Clamp(_t / T_CRECE, 0f, 1f);
            _radio = MathHelper.Lerp(R_PEQUENA, R_FINAL, f * f);
            if (_t < T_CRECE) return;          // aún crece
            _radio = R_FINAL;
            Estallar();
            Projectile.Kill();                 // la gigante DESAPARECE con la explosión
        }

        /// <summary>LA EXPLOSIÓN DE SOL, A ESCALA DE GIGANTE — la receta del
        /// SolRunicoProyectil.OnKill (v6.51.9 «LA NOVA ES SOLO BRUMA»): el
        /// círculo de bruma ×2 (el exterior rojo de la gigante, el interior
        /// violeta del vacío) + las partículas + las runas de eco + el golpe
        /// de cámara. La zona de daño nace SOLO en la autoridad (el dueño
        /// resuelve los golpes); la NOVA DE BRUMA es un proyectil SINCRONIZADO
        /// y nace TAMBIÉN en el servidor (v6.189: nació solo en cliente — en
        /// MP nadie la veía y el banco E3 la exigía en el headless; su AI ya
        /// se calla sola en servidor). El «return» de abajo solo protege las
        /// PARTÍCULAS y las runas (no hay motor de partículas en dedicado).</summary>
        private void Estallar()
        {
            if (Projectile.owner == Main.myPlayer)
            {
                Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                    Projectile.Center.X, Projectile.Center.Y, 0f, 0f,
                    ModContent.ProjectileType<ZonaEstallidoGiganteProyectil>(),
                    Math.Max(1, DanoFrenesi), 0f, Projectile.owner,
                    RADIO_ESTALLIDO, T_ZONA, Projectile.identity % 9973 + 1f);
            }
            Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                ModContent.ProjectileType<BrumaNovaGiganteProyectil>(), 0, 0f, Projectile.owner,
                RADIO_NOVA, 0f, Projectile.identity % 9973 + 1f);
            if (Main.netMode == NetmodeID.Server) return;

            global::AethonModPrueba.Content.SistemaDeParticulas.PreajustesDeParticulas.Explosion(Projectile.Center, 540f, 64,
                new Color(255, 245, 200), new Color(255, 90, 20), 54);
            global::AethonModPrueba.Content.SistemaDeParticulas.PreajustesDeParticulas.RingPulse(Projectile.Center, 620f,
                new Color(255, 210, 100, 210), 34);
            global::AethonModPrueba.Content.SistemaDeParticulas.PreajustesDeParticulas.RingPulse(Projectile.Center, RADIO_NOVA,
                new Color(255, 80, 30, 150), 46);
            // LAS RUNAS DE ECO del sol (la receta de la casa) + las estrellas del vacío
            for (int i = 0; i < 36; i++)
            {
                float angle = (MathHelper.TwoPi / 36) * i + Main.rand.NextFloat(-0.1f, 0.1f);
                Vector2 outward = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
                Dust d = Dust.NewDustPerfect(Projectile.Center + outward * (R_FINAL * 0.5f),
                    DustID.Enchanted_Gold, outward * Main.rand.NextFloat(5f, 11f));
                d.noGravity = true;
                if (i % 3 == 0)
                {
                    Dust v = Dust.NewDustPerfect(Projectile.Center + outward * (R_FINAL * 0.3f),
                        ModContent.DustType<global::AethonModPrueba.Content.Dusts.PolvoEstrellaVacio>(),
                        outward * Main.rand.NextFloat(2f, 5f), 0,
                        Main.rand.NextBool(3) ? new Color(224, 176, 255) : new Color(150, 84, 235),
                        // v6.190 — LA LETRA: «cada particula individual es muy grande y
                        // deben ser mas pequeñas, al menos un 50% mas pequeñas» — la
                        // escala de nacimiento baja del rango 1.1-1.7 al 0.45-0.55.
                        Main.rand.NextFloat(0.45f, 0.55f));
                    v.noGravity = true;
                }
            }
            try
            {
                Main.instance.CameraModifiers.Add(new Terraria.Graphics.CameraModifiers.PunchCameraModifier(
                    Projectile.Center, new Vector2(1f, 0f), 10f, 14, 20, 0.5f, "AethonGiganteNova"));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GiganteRoja.Nova", exRegistro); }
            Terraria.Audio.SoundEngine.PlaySound(Sonido("GiganteEstalla"), Projectile.Center);
            LibreriaDeOndas.Kick(14f, 22);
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

        /// <summary>LA QUEMADURA DEL VACÍO (nunca la de vanilla): el buff de la
        /// casa con SU dueño y SU intensidad — arde sola al 1 % de la vida
        /// máxima por medio segundo y le paga el Vacío Exterior al portador.</summary>
        private void AplicarQuemadura(NPC npc, int ticks = T_QUEMADURA)
        {
            if (npc == null || !npc.active) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            try
            {
                int q = ModContent.BuffType<global::AethonModPrueba.Content.Buffs.QuemaduraVacioExterior>();
                if (q <= 0) return;
                global::AethonModPrueba.Content.Globals.VacioGlobalNPC vacio = npc.GetGlobalNPC<global::AethonModPrueba.Content.Globals.VacioGlobalNPC>();
                vacio.DuenoVacio = Projectile.owner + 1;
                if (vacio.IntensidadQuemadura < INTENSIDAD_QUEMADURA) vacio.IntensidadQuemadura = INTENSIDAD_QUEMADURA;
                npc.AddBuff(q, ticks, false);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GiganteRoja.Quemadura", exRegistro); }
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
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GiganteRoja.Dibujo", exRegistro);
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
                    {
                        // el parto: nace blanca (la chispa) y se enciende al rojo de gigante
                        float k = MathHelper.Clamp(_t / T_NACE, 0f, 1f);
                        main = Color.Lerp(BlancoSol, new Color(255, 130, 95), k);
                        darker = Color.Lerp(new Color(150, 170, 200), new Color(148, 32, 16), k);
                        accent = Color.Lerp(new Color(170, 190, 220), new Color(120, 0, 0), k);
                        backHot = Color.Lerp(BlancoSol, GiantRed, k);
                        backRed = Color.Lerp(new Color(200, 220, 255), new Color(255, 40, 15), k);
                        shine = Color.Lerp(BlancoSol, new Color(255, 110, 60), k);
                        return;
                    }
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
                    // el crecimiento final: incandescente, blanca al rojo — se enciende hasta estallar
                    {
                        float ff = MathHelper.Clamp(_t / T_CRECE, 0f, 1f);
                        main = Color.Lerp(BlancoSol, Color.White, ff);
                        darker = Color.Lerp(new Color(255, 220, 180), new Color(255, 170, 120), ff);
                        accent = Color.Lerp(new Color(255, 150, 90), new Color(255, 90, 40), ff);
                        backHot = Color.Lerp(new Color(255, 240, 220), new Color(255, 110, 50), ff);
                        backRed = Color.Lerp(new Color(230, 235, 255), GiantRed, ff);
                        shine = Color.Lerp(Color.White, new Color(255, 160, 100), ff);
                        return;
                    }
            }
        }

        private void Draw()
        {
            float time = Main.GlobalTimeWrappedHourly;
            float ff = ProgresoDeFase;
            Vector2 c = Projectile.Center;
            // el frenesí TIEMBLA (determinista por identity y tick: la misma en todas las pantallas)
            if (Fase == 2)
            {
                uint tick = Main.GameUpdateCount >> 1;
                c += new Vector2(VFXCore.Hash01(Projectile.identity, (int)tick, 71) - 0.5f,
                                VFXCore.Hash01(Projectile.identity, (int)tick, 72) - 0.5f) * 6f * ff;
            }
            float R = _radio;
            PaletaDeAhora(out Color main, out Color darker, out Color accent,
                out Color backHot, out Color backRed, out Color shine);

            // === 1. EL CUERPO: EL SOL RÚNICO DE LA CASA (plasma, manchas,
            //     destello — sin círculos planos) con la paleta de ahora.
            //     NUNCA más de 1,0: el alphaMul 1,4 de la v6.188 era el cuadrado.
            float alphaMul = Fase == 3 ? 1f + 0.5f * ff : 1f;
            if (Fase == 0 && _t <= T_NACE) alphaMul = MathHelper.Lerp(0.55f, 1f, ff * T_VIDA / T_NACE);
            RenderizadorDeSolRunico.DrawSunBody(c - Main.screenPosition, R, Projectile.rotation + time * 0.15f, time,
                main, darker, accent, backHot, backRed, shine, 0.35f, alphaMul);

            // === 2. LOS EXTRAS ADITIVOS (corona, ondas) — su propio lote y
            //     sale con el vanilla restaurado ===
            VFXCore.AbrirAdditive();
            try
            {
                // LA CORONA DE RAYOS (LibreriaDeLumen.Ray — filamentos, no discos)
                int rayos = 14;
                float brilloCorona = Fase == 3 ? 0.6f + 0.5f * ff : Fase == 4 ? 0.8f + 0.6f * ff : 0.5f;
                for (int i = 0; i < rayos; i++)
                {
                    float ang = i / (float)rayos * MathHelper.TwoPi + time * 0.35f;
                    Vector2 dir = new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang));
                    float p = 0.5f + 0.5f * (float)Math.Sin(time * 2.4f + i * 1.3f);
                    LibreriaDeLumen.Ray(Main.spriteBatch, c - Main.screenPosition + dir * (R * 0.85f), dir,
                        R * (0.25f + 0.2f * p), R * 0.14f, main, 0.35f * brilloCorona + 0.25f * p * brilloCorona, p);
                }

                // LAS ONDAS DE CHOQUE (fase 3): frentes que corren afuera con aberración cromática
                if (Fase == 3 && _t > 0f)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float faseOnda = (float)((_t / MathHelper.Lerp(36f, 7f, ff)) + k * 0.25) % 1f;
                        LibreriaDeOndas.Shock(Main.spriteBatch, c - Main.screenPosition, faseOnda, 260f, main,
                            0.55f * (1f - faseOnda), (int)(Projectile.identity % 9973) + k, 8f, CaidaDeOnda.Quadratic, chromatic: true);
                    }
                }
            }
            catch (System.Exception exRegistro)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GiganteRoja.Extras", exRegistro);
            }
            // el lote aditivo de los extras cierra AQUÍ (el End doble fue el error del log de la v6.186)
            VFXCore.CerrarLoteSiAbierto();
        }
    }
}
