using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Cosmetic
{
    /// <summary>
    /// MiniEstallidoPet — v6.50.55 — LA MINI-EXPLOSIÓN DE LA MASCOTA (la
    /// letra del usuario: «puede hacer la misma explosion de luz que el
    /// jefe original, solo que esta explocion es muy pequeña y solo
    /// ilumina, y hace muy poco daño a los enemigos, tambien cura un 1%
    /// de salud al jugador si golpea a un enemigo»).
    ///
    /// ES EL ESTALLIDO RADIANTE DEL JEFE (la .53) EN MINIATURA, a ~0.13×:
    /// los RAYOS (14 de 34-130 px: línea núcleo blanca + halo
    /// oro→ámbar→brasa, cada rayo su vida propia), LA CRUZ ANAMÓRFICA,
    /// EL NÚCLEO que inunda (Bloom hasta ~130 px), LA ESTRELLA de 8 rayos
    /// (DestelloFinal), LA ONDA expansiva y LAS BOKEH que titilan — más
    /// LA LUZ DE MUNDO pequeña y el estampido chiquito (Item122 agudo y
    /// bajito + kick de 2 px).
    ///
    /// v6.50.56 — LA LETRA NUEVA: «la explocion debe seguir a la mascota
    /// no quedarse atras… parece tener un halo circular, quitalo, solo
    /// debe estar el brillo». (1) CABALGA CON LA MASCOTA: ai[1] lleva el
    /// whoAmI del AethonMenorPet y el destello LE PEGA el centro a su
    /// fuente mientras viva (determinista: lee el proyectil sincronizado
    /// en TODAS las pantallas). (2) EL ARO CIRCULAR MURIÓ: ni el límite
    /// de la carga ni el anillo segmentado del estallido — SOLO BRILLO
    /// (rayos, cruz, núcleo, estrella, onda y bokeh).
    ///
    /// LA RECOGIDA (45 t): la regla de la casa — el telegrafo es
    /// TRANSLÚCIDO e inofensivo (el núcleo que se llena y LAS 6 AGUJAS
    /// convergiendo). EL ESTALLIDO: daño 15 (MUY poco — es decorativo)
    /// en la hitbox HONESTA de radio 135 SOLO los primeros 8 t de onda,
    /// y LA GRATITUD: cada enemigo tocado cura el 1% de la vida MÁXIMA
    /// del dueño (tope 5% por estallido — la sanación de la casa: solo
    /// el cliente del dueño escribe su vida).
    ///
    /// TODO determinista: la semilla viaja en ai[0] y cada pantalla dibuja
    /// EL MISMO estallido (Hash01 — el patrón de la .53). Nace del
    /// AethonMenorPet (su IA la siembra solo en el cliente del dueño) y
    /// la semilla la lee también el dibujado del pet para ENGORDAR su
    /// brillo mientras carga (ver EdadPublica).
    /// </summary>
    public class MiniEstallidoPet : ModProjectile
    {
        // === LA PALETA DEL ESTALLIDO DEL JEFE (sus mismos colores) ===
        private static readonly Color AmbarEstelar = new(255, 178, 96);
        private static readonly Color EmberPortador = new(255, 120, 60);
        private static readonly Color OroGrimorio = new(245, 196, 81);
        private static readonly Color BlancoCaliente = new(255, 240, 190);

        /// <summary>La edad en ticks (determinista en TODAS las pantallas:
        /// velocidad 0 y cero azar en la IA — cada cliente cuenta igual).</summary>
        public float EdadPublica => _edad;

        private float _edad;    // el compás del mini-estallido
        private int _curas;     // el tope de gratitud (5 × 1%)

        /// <summary>v6.186 — EL MODO IRA (ai[1] = -4): la edad a la que el
        /// haz de la Ira murió (-1 = aún vive). El destello SE SOSTIENE en su
        /// auge mientras el haz viva y se apaga en 30 t después.</summary>
        private float _muereHaz = -1f;

        /// <summary>El factor de apagado del modo Ira: 1 mientras el haz
        /// vive; de 1 a 0 en los 30 t siguientes a su muerte.</summary>
        private float FactorIra
        {
            get
            {
                if (Projectile.ai[1] != -4f) return 1f;
                if (_muereHaz < 0f) return 1f;
                return Math.Max(0f, 1f - (_edad - _muereHaz) / 30f);
            }
        }

        /// <summary>El tiempo del espectáculo del modo Ira: CONGELADO a los
        /// 50 t del ardor mientras el haz viva (el brillo se sostiene).</summary>
        private float TbDelModo(float tB)
        {
            if (Projectile.ai[1] != -4f) return tB;
            if (_muereHaz < 0f) return Math.Min(tB, 50f);
            return 50f;   // apagado: se mantiene en el auge y lo desvanece FactorIra
        }

        /// <summary>v6.185 — EL INICIO DEL ESTALLIDO: 45 ticks de recogida
        /// (el contrato de la mascota)… o 0 en el modo NACIMIENTO INMEDIATO
        /// (ai[1] = -3 — la letra del Rayo de Prueba C: «al momento de
        /// aparecer en la base use una explosión de luz»: sin telegrafo,
        /// la luz estalla EN el tick de nacer). Estático en su punto (no
        /// cabalga ninguna fuente) y con la escala abierta de ai[2].</summary>
        private float Inicio => Projectile.ai[1] == -3f ? 0f : 45f;

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            // el modo inmediato vive lo que dura su espectáculo (12 de
            // crecimiento + 50 de ardor + 70 de disolución + margen)
            if (Projectile.ai[1] == -3f) Projectile.timeLeft = 140;
        }
        // v6.156 — EL BARRIDO DE LA MANIFESTACIÓN: el frente de la onda
        // de aberración cromática (px de radio — crece a GRAN velocidad
        // barriendo la pantalla; -1 = todavía no nació).
        private float _frenteAberracion = -1f;

        public override string Texture => "AethonMod/Content/NPCs/AethonBoss";

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.friendly = true;             // toca a los enemigos (muy poco)
            Projectile.hostile = false;
            Projectile.damage = 15;                 // MUY poco — es un adorno que golpea
            Projectile.knockBack = 1.5f;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 165;              // 45 de recogida + 120 de espectáculo
            Projectile.tileCollide = false;         // la luz atraviesa el mundo
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;         // tML la sincroniza
            // cada enemigo UNA sola vez en toda la vida del destello
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI()
        {
            _edad++;

            // === v6.50.56 — LA EXPLOSIÓN CABALGA CON LA MASCOTA (la letra:
            //     «la explocion debe seguir a la mascota no quedarse atras»)
            //     — ai[1] lleva el whoAmI del AethonMenorPet que la sembró:
            //     mientras viva, el destello LE PEGA el centro a su fuente
            //     (determinista en TODAS las pantallas: lee el proyectil
            //     SINCRONIZADO — el mismo patrón del _miniCerca del pet). Si
            //     la mascota murió, el destello queda donde estaba.
            // === v6.155 — ai[1] = -2: EL MODO MANIFESTACIÓN (la letra:
            //     «la explocion de luz final… debe siempre perseguir al
            //     jugador»): el estallido de la Forma Eterna PERSIGUE A
            //     SU DUEÑO — le pega el centro al portador VIVO mientras
            //     dure el destello (el nacimiento del dios lo SIGUE a
            //     todas partes, no se queda en el punto donde nació). ===
            int quienPet = (int)Projectile.ai[1];
            // ================================================================
            //  v6.186 — ai[1] = -4: EL DESTELLO DE LA IRA (la letra: «el
            //  destello debe seguir siempre al centro del círculo de minions,
            //  debe moverse con el ataque […] mantenerse hasta medio segundo
            //  después de que el ataque de la ira acabe»). localAI[0] lleva
            //  el whoAmI del HAZ de esta pantalla (la ceremonia lo siembra
            //  en cada máquina — el slot es local, no viaja). Mientras el
            //  haz viva: el destello lo sigue y su timeLeft se refresca
            //  (jamás muere antes que el ataque); al morir el haz, _muereHaz
            //  queda marcado y FactorIra lo apaga en 30 t.
            // ================================================================
            if (quienPet == -4)
            {
                int idxHaz = (int)Projectile.localAI[0];
                Projectile haz = idxHaz >= 0 && idxHaz < Main.maxProjectiles
                    ? Main.projectile[idxHaz] : null;
                bool hazVivo = haz != null && haz.active
                    && haz.type == ModContent.ProjectileType
                        <global::AethonMod.Content.Projectiles.Definitivas.RayosPruebaProjectile>();
                if (hazVivo)
                {
                    Projectile.Center = haz.Center;   // el centro del círculo de los minions
                    Projectile.velocity = Vector2.Zero;
                    Projectile.timeLeft = 30;           // vive mientras el ataque viva (y +30 t)
                }
                else if (_muereHaz < 0f)
                {
                    _muereHaz = _edad;                   // el ataque acabó: medio segundo de brillo
                }
            }
            else if (quienPet == -2)
            {
                Player dueno = Main.player[Projectile.owner];
                if (dueno != null && dueno.active)
                {
                    Projectile.Center = dueno.MountedCenter;
                    Projectile.velocity = Vector2.Zero;
                }
            }
            else if (quienPet >= 0 && quienPet < Main.maxProjectiles)
            {
                Projectile pet = Main.projectile[quienPet];
                if (pet != null && pet.active &&
                    pet.type == ModContent.ProjectileType<AethonMenorPet>())
                {
                    Projectile.Center = pet.Center;
                    Projectile.velocity = Vector2.Zero;
                }
            }

            if (_edad < Inicio)
            {
                // === LA RECOGIDA: la luz crece y las motas caen al centro ===
                float c = _edad / MathF.Max(1f, Inicio);
                Lighting.AddLight(Projectile.Center,
                    0.40f + 0.75f * c, 0.34f + 0.64f * c, 0.22f + 0.42f * c);

                if (!Main.dedServ && Main.rand.NextBool(2))
                {
                    float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                    float r = 58f + Main.rand.NextFloat(44f);
                    Vector2 pos = Projectile.Center +
                        new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r;
                    Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame,
                        -pos.DirectionTo(Projectile.Center) * (r / 14f),
                        160, new Color(255, 244, 200), 0.65f);
                    d.noGravity = true;
                }
            }
            else
            {
                // === EL ESTALLIDO: la ventana de la onda y el espectáculo ===
                float tB = _edad - Inicio;

                // el daño VIVE solo en la ventana de la onda (8 t) — después
                // el cuerpo es puro espectáculo (la regla de la .53).
                if (tB > 8f)
                    Projectile.friendly = false;

                // ============================================================
                //  v6.156 — LA MANIFESTACIÓN BARRIE EL MUNDO (la letra:
                //  «en la explosion al final de la construccion debe
                //  morir todo lo que toque y ademas una onda expansiva
                //  en forma de aberracion cromatica debe extenderse
                //  hacia fuera a gran velocidad barriendo con todos los
                //  enemigos causando daño masivo»): en modo dios
                //  (ai[1]=-2) nace LA ONDA DE ABERRACIÓN CROMÁTICA —
                //  un frente que corre del centro hacia afuera a GRAN
                //  velocidad (42 px/tick ≈ 2520 px/s: cruza una
                //  pantalla completa en ~ medio segundo) y TODO lo que
                //  toca MUERE (daño masivo: 999999 — la sentencia del
                //  dios que despierta, no un golpe más).
                // ============================================================
                if (Projectile.ai[1] == -2f && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (_frenteAberracion < 0f && tB >= 0f)
                        _frenteAberracion = 0f;    // la onda nace con el estallido
                    if (_frenteAberracion >= 0f)
                    {
                        float prevFrente = _frenteAberracion;
                        _frenteAberracion += 42f;  // GRAN velocidad (px/t)
                        // LA COSECHA DEL FRENTE: todo enemigo dentro del
                        // anillo [prevFrente, frente] MUERE — la onda lo
                        // barre al pasar (una sola vez cada uno: si ya
                        // está detrás del frente, ya está muerto).
                        float rMax = 2600f;        // ~ media pantalla grande
                        for (int i = 0; i < Main.maxNPCs; i++)
                        {
                            NPC n = Main.npc[i];
                            if (n == null || !n.active || n.life <= 0) continue;
                            if (n.friendly || n.townNPC) continue;   // el pueblo no juega
                            float d = Vector2.Distance(n.Center, Projectile.Center);
                            if (d > prevFrente && d <= _frenteAberracion && d <= rMax)
                            {
                                // DAÑO MASIVO: la sentencia del despertar —
                                // NPC.HitInfo directo (el patrón de la casa
                                // para las ejecuciones del Juicio; la firma
                                // REAL del decompile: StrikeNPC(HitInfo,
                                // fromNet, noPlayerInteraction) y el campo
                                // es Knockback — con K minúscula).
                                n.StrikeNPC(new NPC.HitInfo
                                {
                                    Damage = 999999,
                                    Knockback = 8f,
                                    HitDirection = (n.Center.X < Projectile.Center.X) ? -1 : 1,
                                    Crit = false,
                                    InstantKill = true,   // «debe morir todo lo que toque»
                                }, fromNet: false, noPlayerInteraction: true);
                                n.netUpdate = true;
                            }
                        }
                        if (_frenteAberracion > rMax)
                            _frenteAberracion = rMax + 1f;   // la onda se apaga
                    }
                }

                // LA LUZ QUE INUNDA (pequeña — la mascota alumbra, no ciega).
                tB = TbDelModo(tB);   // v6.186 — el modo Ira sostiene su auge
                float auge = (tB < 45f ? 1f : Math.Max(0f, 1f - (tB - 45f) / 70f)) * FactorIra;
                Lighting.AddLight(Projectile.Center,
                    1.25f * auge + 0.30f, 1.08f * auge + 0.26f, 0.70f * auge + 0.18f);

                // las chispas que vuelan (los primeros 20 t).
                if (!Main.dedServ && tB < 20f && Main.rand.NextBool(2))
                {
                    float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                    Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame,
                        new Vector2(MathF.Cos(ang), MathF.Sin(ang)) *
                        Main.rand.NextFloat(1.4f, 3.4f),
                        170, new Color(255, 244, 200), 0.85f);
                    d.noGravity = true;
                }

                // EL ESTAMPIDO CHIQUITO (UNA vez — el mismo del jefe, agudo
                // y bajito: es una miniatura, no un cañón) + su kick de 2 px.
                if (tB <= 1f && !Main.dedServ && Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(
                        SoundID.Item122.WithVolumeScale(0.35f).WithPitchOffset(0.42f),
                        Projectile.Center);
                    OndaLib.Kick(2f, 5);
                }
            }
        }

        /// <summary>
        /// LA HONESTIDAD DE LA CASA (la regla de la .53): golpea lo que SE
        /// VE que golpea — los rayos llegan a ~130 px y el aro telegrafiado
        /// marcó 135: la onda es la hitbox de 270×270, SOLO en su ventana.
        /// </summary>
        public override void ModifyDamageHitbox(ref Rectangle hitbox)
        {
            if (_edad > Inicio && _edad <= Inicio + 8f)
            {
                const int inflar = 250; // 20 → 270 px de onda (radio 135)
                hitbox.X -= inflar / 2;
                hitbox.Y -= inflar / 2;
                hitbox.Width += inflar;
                hitbox.Height += inflar;
            }
        }

        /// <summary>
        /// LA GRATITUD: si la luz toca a un enemigo, el dueño sana el 1% de
        /// su vida MÁXIMA (tope 5 curas — 5% — por estallido: es un adorno,
        /// no una fuente de vida). La sanación de la casa: solo el cliente
        /// del dueño escribe su vida (HealEffect + statLife, el patrón de
        /// WeaponScaling).
        /// </summary>
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.dedServ) return;
            if (_curas >= 5) return;
            Player duenio = Main.player[Projectile.owner];
            if (duenio == null || !duenio.active || duenio.dead) return;
            if (duenio.whoAmI != Main.myPlayer) return;

            int cura = Math.Max(1, (int)(duenio.statLifeMax2 * 0.01f));
            _curas++;
            duenio.HealEffect(cura);
            duenio.statLife += cura;
            if (duenio.statLife > duenio.statLifeMax2)
                duenio.statLife = duenio.statLifeMax2;
        }

        // ==================================================================
        //  EL DIBUJADO — EL ESTALLIDO DEL JEFE EN MINIATURA. El contrato de
        //  la casa (la .50/.53): FASE 1 los quads de mundo (búfer aditivo),
        //  FlushAdditive, FASE 2 el lote de las librerías en pantalla, End,
        //  y el finally devuelve SIEMPRE el lote vanilla ABIERTO.
        // ==================================================================
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;

            // v6.155 — LA ESCALA DE LA MANIFESTACIÓN (la letra: «la
            // explocion de luz final debe ser al menos 500% mas grande»):
            // en modo manifestación (ai[1] = -2) TODO el dibujo crece
            // ×6.0 — el 500% pedido + el colchón de la casa. El mismo
            // arte del estallido de la mascota, EN TAMAÑO DIOS de
            // verdad: los rayos de 130 px llegan a 780, el núcleo que
            // inunda pasa de 130 a 780 px, la onda barre media ciudad.
            float escDios = Projectile.ai[1] == -2f ? 6.0f
                // v6.184 — LA ESCALA ABIERTA (la letra de la explosión
                // canónica: «solo debes escalar su tamaño»): quien la
                // siembre puede pedir SU tamaño en ai[2] (0 o 1 = la de
                // la mascota tal cual — el contrato de siempre)
                : (Projectile.ai[2] > 0f ? Projectile.ai[2] : 1f);

            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                int seed = (int)Projectile.ai[0];
                Vector2 pos = Projectile.Center - Main.screenPosition;

                // === FASE 1 — LOS QUADS (coords de MUNDO) ===
                if (_edad < Inicio)
                {
                    // LA RECOGIDA: el núcleo que se llena y LAS 6 AGUJAS
                    // convergiendo (la .53 a escala de bolsillo).
                    float c = _edad / MathF.Max(1f, Inicio);
                    VFXCore.Quad(Projectile.Center, OroGrimorio * (0.20f + 0.25f * c),
                        new Vector2((30f + 34f * c) * escDios, (30f + 34f * c) * escDios));
                    for (int i = 0; i < 6; i++)
                    {
                        float angA = i * MathHelper.TwoPi / 6f + t * 0.35f;
                        float rA = MathHelper.Lerp(120f, 26f, c) * escDios;
                        Vector2 punta = Projectile.Center +
                            new Vector2(MathF.Cos(angA), MathF.Sin(angA)) * rA;
                        VFXCore.Quad(punta, BlancoCaliente * (0.35f + 0.30f * c),
                            new Vector2(14f * escDios, 5f * escDios), angA);
                    }
                }
                else
                {
                    float tB = TbDelModo(_edad - Inicio);   // v6.186 — el modo Ira se sostiene
                    // EL TEMPO del jefe: crece (12 t), ARDE (50) y se disuelve.
                    float crec = Math.Min(1f, tB / 12f);
                    float fade = (tB < 50f ? 1f : Math.Max(0f, 1f - (tB - 50f) / 70f)) * FactorIra;
                    float giro = tB * 0.0045f;   // la rotación LENTA de la imagen

                    // === (a) LOS RAYOS (14 — el corazón de la imagen) ===
                    for (int i = 0; i < 14; i++)
                    {
                        float h0 = VFXCore.Hash01(seed, i, 10);
                        float h1 = VFXCore.Hash01(seed, i, 11);
                        float h2 = VFXCore.Hash01(seed, i, 12);
                        float h3 = VFXCore.Hash01(seed, i, 13);
                        float ang = giro + i * MathHelper.TwoPi / 14f +
                            (h0 - 0.5f) * (MathHelper.TwoPi / 14f) * 1.15f;
                        // el largo: de 34 (el rayo corto) a 130 px — la
                        // VARIANZA de la imagen, en miniatura honesta.
                        float largo = (34f + 96f * h1) * crec * escDios;
                        // la vida propia: cada rayo muere a SU tiempo.
                        float vidaR = 60f + 40f * h2;
                        float alfaR = fade * (tB < vidaR ? 1f :
                            Math.Max(0f, 1f - (tB - vidaR) / 20f));
                        if (alfaR <= 0.02f || largo < 4f) continue;
                        Vector2 dirR = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                        // LA LÍNEA NÚCLEO (blanca — la doble línea de la imagen).
                        VFXCore.Quad(Projectile.Center + dirR * (7f + largo * 0.5f),
                            BlancoCaliente * (0.85f * alfaR),
                            new Vector2(largo, (1.8f + 1.4f * h3) * escDios), ang);
                        // EL HALO (más corto, más ancho — y CALIENTE:
                        // el degradé blanco→oro→ámbar→brasa del jefe).
                        Color cHalo = Color.Lerp(OroGrimorio,
                            Color.Lerp(AmbarEstelar, EmberPortador, h3 * 0.7f),
                            0.35f + 0.45f * h3);
                        VFXCore.Quad(Projectile.Center + dirR * (5f + largo * 0.34f),
                            cHalo * (0.40f * alfaR),
                            new Vector2(largo * 0.68f, (6.5f + 4.5f * h0) * escDios), ang);
                    }

                    // === (b) v6.50.56 — EL ANILLO SEGMENTADO MURIÓ (la
                    //     letra: «la explocion parece tener un halo circular,
                    //     quitalo, solo debe estar el brillo»): quedan LOS
                    //     RAYOS, la cruz, el núcleo que inunda, la estrella,
                    //     la onda y las bokeh — SOLO BRILLO, cero aros. ===

                    // === (c) LA CRUZ ANAMÓRFICA (el bloom estirado en H y V
                    //     — vive solo en el AUGE, muere a los 50 t) ===
                    float alfaC = Math.Max(0f, 1f - tB / 50f) * 0.55f;
                    if (alfaC > 0.02f)
                    {
                        VFXCore.Quad(Projectile.Center, BlancoCaliente * alfaC,
                            new Vector2(155f * crec * escDios, 3f * escDios));
                        VFXCore.Quad(Projectile.Center, BlancoCaliente * alfaC,
                            new Vector2(3f * escDios, 155f * crec * escDios));
                        VFXCore.Quad(Projectile.Center, OroGrimorio * (alfaC * 0.6f),
                            new Vector2(100f * crec * escDios, 7f * escDios));
                        VFXCore.Quad(Projectile.Center, OroGrimorio * (alfaC * 0.6f),
                            new Vector2(7f * escDios, 100f * crec * escDios));
                    }
                }

                VFXCore.FlushAdditive(null, false);

                // === FASE 2 — EL LOTE ADITIVO DE LAS LIBRERÍAS (PANTALLA) ===
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);

                if (_edad < Inicio)
                {
                    // LA RECOGIDA: v6.50.56 — EL ARO DEL LÍMITE MURIÓ (la
                    // letra: «quitalo, solo debe estar el brillo»): queda el
                    // NÚCLEO que se llena (las agujas convergentes viven en
                    // la FASE 1 — son líneas, no aros).
                    float c = _edad / MathF.Max(1f, Inicio);
                    LumenLib.Bloom(Main.spriteBatch, pos, (22f + 26f * c) * escDios,
                        OroGrimorio, 0.35f + 0.35f * c, 3);

                    // ====================================================
                    //  v6.157 — LA CARGA DE LA MANIFESTACIÓN (la letra:
                    //  «en el momento de la explosion tiene que haber un
                    //  momento en donde la explosion cargue con
                    //  particulas hiendo al jugador y luego explotando
                    //  como dije»): en modo dios, la FASE DE RECOGIDA es
                    //  LA CARGA DE VERDAD — LLUVIA DENSA de partículas
                    //  doradas que CAEN HACIA EL JUGADOR desde toda la
                    //  pantalla (nacen en anillo ancho y VIAJAN AL
                    //  CENTRO, acelerando al final — la respiración
                    //  antes del estallido del dios).
                    // ====================================================
                    if (Projectile.ai[1] == -2f)
                    {
                        int semilla = (int)Projectile.ai[0];
                        int cuantas = 26 + (int)(c * 18f);   // más denso al final
                        for (int i = 0; i < cuantas; i++)
                        {
                            float h0 = VFXCore.Hash01(semilla, i, 70);
                            float h1 = VFXCore.Hash01(semilla, i, 71);
                            float h2 = VFXCore.Hash01(semilla, i, 72);
                            float h3 = VFXCore.Hash01(semilla, i, 73 + (int)(_edad * 0.5f));
                            // cada partícula nace en SU anillo y CAE al
                            // centro con easing (rápida al final — la
                            // succión del despertar)
                            float nace = (h0 * 0.92f + 0.04f) * c;
                            float rIni = (360f + 480f * h1) * nace;
                            float viaje = MathF.Pow(c, 0.55f);   // acelera al final
                            float rAhora = rIni + (26f - rIni) * viaje;
                            float ang = h2 * MathHelper.TwoPi + t * (0.3f + 0.5f * h0);
                            Vector2 pp = pos + new Vector2(
                                MathF.Cos(ang), MathF.Sin(ang) * 0.82f) * rAhora;
                            // la estela: más pequeña y brillante al acercarse
                            float cerca = 1f - Math.Clamp(rAhora / 800f, 0f, 1f);
                            LumenLib.Bloom(Main.spriteBatch, pp,
                                (5f + 9f * h3) * (0.6f + cerca * 0.8f),
                                (h3 > 0.5f) ? OroGrimorio : AmbarEstelar,
                                (0.30f + 0.55f * cerca) * (0.5f + 0.5f * nace), 2);
                        }
                    }
                }
                else
                {
                    float tB = TbDelModo(_edad - Inicio);   // v6.186 — el modo Ira se sostiene
                    float crecS = Math.Min(1f, tB / 14f);
                    float fadeS = (tB < 50f ? 1f : Math.Max(0f, 1f - (tB - 50f) / 70f)) * FactorIra;
                    float respira = 0.95f + 0.05f * MathF.Sin(t * 4.2f);

                    // EL NÚCLEO INUNDANDO (el blanco que crece hasta ~130 px
                    // RESPIRANDO — el corazón que se queda viendo).
                    LumenLib.Bloom(Main.spriteBatch, pos,
                        (26f + 104f * crecS) * respira * escDios, BlancoCaliente,
                        0.95f * fadeS, 4);
                    LumenLib.BloomPulse(Main.spriteBatch, pos,
                        (22f + 26f * crecS) * escDios, OroGrimorio, 0.55f * fadeS, t, 2.6f);

                    // LA ESTRELLA DE DESTELLO (el flare de 8 rayos girando
                    // LENTO — el lens-flare del cine, a escala de bolsillo).
                    Texture2D dest = VFXCore.DestelloFinal;
                    if (dest != null)
                    {
                        float esc = (210f * crecS * escDios) / dest.Width *
                            (0.92f + 0.08f * MathF.Sin(t * 3.4f));
                        Main.spriteBatch.Draw(dest, pos, null,
                            OrbitaLib.Tint(BlancoCaliente, 0.60f * fadeS),
                            t * 0.06f,
                            new Vector2(dest.Width, dest.Height) * 0.5f, esc,
                            SpriteEffects.None, 0f);
                    }

                    // LA ONDA EXPANSIVA (el frente que barre — una sola,
                    // clara: el golpe ya pasó, esto es la firma).
                    if (tB < 70f)
                        OndaLib.Pulse(Main.spriteBatch, pos, tB / 70f, 105f * escDios,
                            OroGrimorio, 0.50f * (1f - tB / 70f), seed);

                    // ====================================================
                    //  v6.157 — LA ONDA DE ABERRACIÓN CROMÁTICA DE LA
                    // LIBRERÍA (la letra: «no tiene onda expansiva
                    // cromatica, creo que hay librerias para eso en
                    // nuestro proyecto» — HAY: OndaLib.Shock con
                    // chromatic:true, la onda de choque ROTA de la casa
                    // con SUS FRANJAS R/B de verdad — la usan el Ciclo
                    // Estelar y la Supergigante Roja). El frente triple
                    // casero de la v6.156 (3×Pulse desfasados) MUERE:
                    // LA ONDA REAL, dibujada EN el radio del barrido
                    // (42 px/t) con el grosor y el falloff de la casa.
                    // ====================================================
                    if (Projectile.ai[1] == -2f && _frenteAberracion >= 0f)
                    {
                        float frente = _frenteAberracion;
                        float rMaxOnda = 2600f;
                        if (frente <= rMaxOnda)
                        {
                            float alfaOnda = 0.95f * Math.Max(0f,
                                1f - frente / rMaxOnda);
                            if (alfaOnda > 0.02f)
                            {
                                // EL PROGRESO de la onda EN el radio real
                                // del barrido: Expansion(p)=1-(1-p)^2.2 →
                                // el inverso pone el frente DONDE toca.
                                float pInv = 1f -
                                    MathF.Pow(1f - Math.Min(1f, frente / rMaxOnda), 1f / 2.2f);
                                OndaLib.Shock(Main.spriteBatch, pos, pInv,
                                    frente, BlancoCaliente, alfaOnda, seed,
                                    thickness: 16f, OndaFalloff.Quadratic,
                                    chromatic: true);
                            }
                        }
                    }

                    // LAS BOKEH (los puntos de luz dispersos de la imagen:
                    // 8 chispas fijas que giran despacito y titilan).
                    for (int i = 0; i < 8; i++)
                    {
                        float h0 = VFXCore.Hash01(seed, i, 30);
                        float h1 = VFXCore.Hash01(seed, i, 31);
                        float tw = 0.35f + 0.65f *
                            (0.5f + 0.5f * MathF.Sin(t * 2.6f + i * 1.9f));
                        float rB = (12f + 88f * h1) * crecS * escDios;
                        float angB = h0 * MathHelper.TwoPi + t * 0.05f;
                        Vector2 b = pos + new Vector2(MathF.Cos(angB), MathF.Sin(angB)) * rB;
                        LumenLib.Bloom(Main.spriteBatch, b, (4f + 6f * h1) * escDios,
                            (i % 2 == 0) ? OroGrimorio : AmbarEstelar,
                            0.45f * fadeS * tw, 2);
                    }
                }

                Main.spriteBatch.End();
            }
            catch
            {
                VFXCore.CerrarLoteSiAbierto();
            }
            finally
            {
                // el contrato de la casa: salir SIEMPRE con el lote vanilla
                // ABIERTO (la lección de la .50).
                VFXCore.ReabrirLoteVanilla();
            }
            return false;
        }
    }
}
