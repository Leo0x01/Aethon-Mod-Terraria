using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Cosmic
{
    /// <summary>
    /// TruenoPerlinProyectil — v6.50.17 — EL ARCO ELÉCTRICO PERLIN.
    ///
    /// El punto de descarga del Cetro del Trueno Perlin: un ancla viva
    /// sobre el objetivo de la que CUELGA el arco generado con RUIDO
    /// (LibreriaDeTormentas.PerlinBolt — fBm 3 octavas con fase resbalante: el canal
    /// meandra y serpentrea en vez de re-germinarse entero).
    ///
    /// LA VIDA DEL ARCO:
    ///   1. NACE en el cursor (clampeado al alcance del cetro) y durante
    ///      10 ticks SIGUE AL CURSOR (easing suave): arrastras la descarga
    ///      con la mirada — el rayo PERSEGUIDOR de los arcos eléctricos.
    ///   2. EL GOLPE llega al instante de nacer (sin telegraph — la firma
    ///      de ESTE arma frente al Cetro del Trueno Rúnico): radio 100 +
    ///      CADENA a 2 enemigos (60%) + Electrified.
    ///   3. MUERTE VIOLENTA: el DeathGrow revienta el meandro mientras el
    ///      alfa cae — el arco se desharbe RETORCIÉNDOSE, no educadamente.
    ///
    /// v6.50.106 — EL MODO OJO (ai[0]=1): EL MISMO PROYECTIL disparado por
    /// LOS OJOS DEL ETERNO (la letra: «el proyecril que debe usar el minion
    /// debe ser el mismo que Cetro de Trueno de Perlin pero teñido de negro
    /// en el centro y morado en los bordes con bruma en la punta»). El
    /// ancla nace PEGADA a la presa y la SIGUE mientras vive (la bruma en
    /// la punta que toca al monstruo), el arco cuelga del OJO que disparó
    /// (no del bastón) y el canal se dibuja en DOS capas: la funda morada
    /// aditiva (el borde que arde) y encima el NÚCLEO NEGRO en AlphaBlend
    /// (cápsulas que oscurecen el centro — el morado asoma en los bordes).
    /// La .105 dibujaba el núcleo con SoftGlow a escala 5,5 = ¡352 px por
    /// cápsula!: el rayo leía como una NEBLINA gorda — la lección de
    /// «demasiado gruesos». Ahora: cápsulas de 19 px sobre la funda de
    /// 7,5 del cetro (el MISMO grosor del arma que el usuario referenció).
    ///
    /// v6.51.8 — EL MODO RITUAL (ai[0]=2): EL RAYO DEL NACIMIENTO (la
    /// letra: «en el nacimiento de ambos [soles y agujeros] los ojos
    /// correspondientes y de forma aleatoria, deben disparar su rayo de
    /// perlin al punto central del nacimiento siendo de ahi donde nace
    /// el sol runico y los agujeros negros runicos»): el MISMO rayo del
    /// ojo, pero el ANCLA es EL RAYO CONVERGENTE (ai[2] = su whoAmI) —
    /// el rayo se SOSTIENE clavado del ojo al PUNTO CENTRAL del ritual
    /// durante TODA la ceremonia (2 s el sol · 3 s los agujeros) y muere
    /// con él (disolución violenta del meandro de siempre). SIN golpe:
    /// es la reverencia del celebrante, no un ataque — y con el ZAP
    /// suave (nada de ruido: los supremos aprendieron a callar).
    /// </summary>
    public class TruenoPerlinProyectil : ModProjectile
    {
        /// <summary>Ticks que el ancla sigue al cursor.</summary>
        private const int TicksSiguiendo = 10;

        /// <summary>Vida total del arco.</summary>
        private const int TotalLife = 30;

        /// <summary>Regeneración del canal (Hz).</summary>
        private const float FlickHz = 15f;

        /// <summary>Alcance máximo de la persecución del cursor (px).</summary>
        private const float MaxRange = 520f;

        private Vector2 _muzzle;        // la punta del bastón (coords de MUNDO)
        private bool _anchored;

        // === v6.51.8 — EL MODO RITUAL (ai[0]=2): el rayo sostenido del ===
        // === nacimiento — el ancla ES el ritual (ver el header)       ===
        private bool ModoRitual => Projectile.ai[0] >= 2f;
        private int _muerteRitual;      // ticks desde que la ceremonia cumplió

        // === LAS CADENAS — v6.50.109 LA IRA EN CADENA: en modo OJO el
        //     número de saltos lo manda el NIVEL del grimorio (base 2,
        //     +1 cada 20 niveles, tope 7 — EscalaDeArmas.MinionChainCount);
        //     el CETRO propio conserva sus 2 saltos de siempre ===
        private const int MaxCadenasOjo = 7;
        private readonly Vector2[] _chainTo = new Vector2[MaxCadenasOjo];
        private readonly bool[] _chainAlive = new bool[MaxCadenasOjo];

        private float _age;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Projectile.type] = 1;
            // v6.88 — EL FLUFF DEL RAYO LEJANO (la letra: «siento que a
            // veces el rayo perlin de los minions no se ve cuando
            // atacan a objetivos un poco lejos»): el CENTRO de este
            // proyectil es su ANCLA (la PRESA — hasta 1.500 px del ojo);
            // el culling de vanilla solo dibuja el proyectil si su centro
            // está en pantalla — presa fuera de la vista = PreDraw JAMÁS
            // corría y el rayo NACÍA INVISIBLE (el daño golpeaba igual:
            // el síntoma perfecto). 2.600 px de fluff: cubre TODO el
            // rango de detección (500 + nivel/10·100, tope 1.500) con
            // margen — la casa ya usa el truco (RayosPrueba: 5000,
            // MiradaDelEterno: 8000); este rayo era el único largo sin él.
            ProjectileID.Sets.DrawScreenCheckFluff[Projectile.type] = 2600;
        }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            // El daño se aplica a mano (golpe en radio + cadena): sin
            // daño de contacto de vanilla.
            Projectile.friendly = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = TotalLife;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.extraUpdates = 0;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 6;
        }

        /// <summary>Semilla determinista del arco.</summary>
        private int Seed => Math.Max(1, Projectile.identity + 13);

        public override void AI()
        {
            _age += 1f;

            // v6.50.106 — EL MODO OJO: el mismo proyectil, la boca distinta
            bool modoOjo = Projectile.ai[0] >= 1f;

            // === EL ANCLAJE: el proyectil ES el punto de descarga ===
            if (!_anchored)
            {
                _anchored = true;
                if (ModoRitual)
                {
                    // v6.51.8 — LA REVERENCIA DEL CELEBRANTE: el rayo se
                    // clava del ojo al PUNTO CENTRAL del ritual — SIN
                    // golpe (no es un ataque: es el nacimiento), con las
                    // chispas de sombra en la CÓRNEA del ojo.
                    // v6.63 — EL ZAP MURIÓ ENTERO (la letra: «todavía
                    //     sigue apareciendo el original de terraria»):
                    //     el Item12 que sonaba al clavar cada rayo
                    //     celebrante era UN SONIDO DE VANILLA más en el
                    //     parto — calla también (la v6.61 lo había callado
                    //     SOLO para la ceremonia de la ira). El ritual
                    //     entero queda con LA VOZ PROPIA: la carga rúnica
                    //     (RunaCarga, v6.64 — el rugido sostenido que
                    //     SUBE TODO el parto) y el nacimiento
                    //     (RunaNaceSol / RunaNaceVacio) en su tick.
                    Projectile.DamageType = DamageClass.Summon;
                    _muzzle = BocaDelOjo();
                    Projectile.velocity = Vector2.Zero;
                    if (Main.netMode != NetmodeID.Server)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            float ang = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                            Dust d = Dust.NewDustPerfect(_muzzle, DustID.Shadowflame,
                                new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) *
                                Main.rand.NextFloat(1.5f, 4f),
                                128, new Color(128, 64, 200), 0.9f);
                            d.noGravity = true;
                        }
                    }
                }
                else if (modoOjo)
                {
                    // EL OJO: el golpe del cauce del cetro (radio + cadena +
                    // GolpeMotor — el DAÑO DE VERDAD) con el tipo de invocación
                    Projectile.DamageType = DamageClass.Summon;
                    _muzzle = BocaDelOjo();
                    Projectile.velocity = Vector2.Zero;
                    Strike();

                    if (Main.netMode != NetmodeID.Server)
                    {
                        // EL ZAP OSCURO: la mitad del registro del cetro eléctrico
                        // v6.152 — LA SATURACIÓN MUERE: tope 1 instancia
                        //     por estilo (el escuadrón entero dispara y
                        //     el mezclador ya no se llena — la cura del
                        //     audio que sube hasta saturarse)
                        var zapOscuro = SoundID.Item12.WithPitchOffset(-0.15f).WithVolumeScale(0.9f);
                        zapOscuro.MaxInstances = 1;
                        Terraria.Audio.SoundEngine.PlaySound(zapOscuro, Projectile.Center);
                        var truenoOscuro = SoundID.Item122.WithPitchOffset(-0.45f).WithVolumeScale(0.55f);
                        truenoOscuro.MaxInstances = 1;
                        Terraria.Audio.SoundEngine.PlaySound(truenoOscuro, Projectile.Center);

                        // chispas de SOMBRA violeta (la descarga del ojo no es eléctrica)
                        for (int i = 0; i < 12; i++)
                        {
                            float ang = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                            Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Shadowflame,
                                new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) *
                                Main.rand.NextFloat(2f, 6f),
                                128, new Color(128, 64, 200), 1.0f);
                            d.noGravity = true;
                            d.fadeIn = 0f;
                        }
                    }
                }
                else
                {
                    _muzzle = MuzzleDelDueno();
                    Projectile.velocity = Vector2.Zero;
                    Strike();

                    if (Main.netMode != NetmodeID.Server)
                    {
                        // EL ZAP: chasquido eléctrico agudo + trueno corto.
                        // v6.152 — LA SATURACIÓN MUERE (tope 1 por estilo)
                        var zapClaro = SoundID.Item12.WithPitchOffset(0.35f).WithVolumeScale(1.05f);
                        zapClaro.MaxInstances = 1;
                        Terraria.Audio.SoundEngine.PlaySound(zapClaro, Projectile.Center);
                        var truenoClaro = SoundID.Item122.WithPitchOffset(0.3f).WithVolumeScale(0.55f);
                        truenoClaro.MaxInstances = 1;
                        Terraria.Audio.SoundEngine.PlaySound(truenoClaro, Projectile.Center);

                        // Chispas eléctricas del punto de descarga.
                        for (int i = 0; i < 16; i++)
                        {
                            float ang = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                            Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Electric,
                                new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) *
                                Main.rand.NextFloat(2f, 7f),
                                220, new Color(200, 235, 255), 1.2f);
                            d.noGravity = true;
                            d.fadeIn = 0f;
                        }
                    }
                }
            }

            if (modoOjo)
            {
                if (ModoRitual)
                {
                    // === v6.51.8 — EL ANCLA ES EL RITUAL: la punta SIGUE al
                    //     RAYO CONVERGENTE (el punto central del nacimiento
                    //     — de ahí nacen el sol y los agujeros) y el rayo
                    //     VIVE mientras la ceremonia vive; cumplida, se
                    //     disuelve violento (el meandro revienta). ===
                    Projectile ritual = RitualDelAncla();
                    if (ritual != null)
                    {
                        Projectile.Center = Vector2.Lerp(Projectile.Center, ritual.Center, 0.55f);
                        Projectile.timeLeft = 2;      // sostenido TODO el parto
                        _muerteRitual = 0;
                    }
                    else
                    {
                        _muerteRitual++;
                        if (Projectile.timeLeft > 8) Projectile.timeLeft = 8;
                    }
                }
                else
                {
                    // === EL ANCLA PEGADA: la punta SIGUE a su presa mientras
                    //     vive (la bruma en la punta que toca al monstruo) ===
                    NPC presa = PresaDelAncla();
                    if (presa != null)
                        Projectile.Center = Vector2.Lerp(Projectile.Center, presa.Center, 0.55f);
                }

                // LA BOCA DEL ARCO sigue viva (el ojo planea de vuelta a la corona)
                _muzzle = BocaDelOjo();
            }
            else if (_age < TicksSiguiendo && Main.netMode != NetmodeID.Server)
            {
                // === LA PERSECUCIÓN DEL CURSOR (los primeros 10 ticks): el
                //     ancla EASEA hacia la mirada — arrastras el arco. ===
                Player dueno = Main.player[Projectile.owner];
                if (dueno != null && dueno.active && !dueno.dead)
                {
                    Vector2 deseado = Main.MouseWorld;
                    Vector2 desdeDueno = deseado - dueno.Center;
                    float len = desdeDueno.Length();
                    if (len > MaxRange)
                        deseado = dueno.Center + desdeDueno * (MaxRange / len);
                    // easing 0.35: persigue vivo pero sin pegarse al cursor.
                    Projectile.Center = Vector2.Lerp(Projectile.Center, deseado, 0.35f);
                }

                // LA BOCA DEL BASTÓN sigue viva (el dueño puede moverse).
                _muzzle = MuzzleDelDueno();
            }
            else
            {
                // LA BOCA DEL BASTÓN sigue viva (el dueño puede moverse).
                _muzzle = MuzzleDelDueno();
            }

            // === LA LUZ (estrangulada: cada 3 ticks, a lo largo del canal) —
            //     el ojo alumbra VIOLETA (la lectura nocturna del rayo negro) ===
            if (_age % 3f == 0f)
            {
                float amp = 0.12f * LibreriaDeTormentas.DeathGrow(VidaT());
                // el camino perlin estimado para la luz (barato: 12 puntos).
                Vector2[] camino = CaminoPerlin(12, amp);
                if (modoOjo)
                    LibreriaDeTormentas.AddLightAlong(camino, 0.50f, 0.32f, 0.90f, 0.8f, 90f);
                else
                    LibreriaDeTormentas.AddLightAlong(camino, 0.55f, 0.75f, 1f, 0.8f, 90f);
            }
        }

        // ================================================================
        //  v6.50.106 — EL MODO OJO: la boca y la presa
        // ================================================================

        /// <summary>La boca del arco en modo ojo: EL OJO que disparó
        /// (ai[1] = su whoAmI). Si ya murió, la última boca conocida.</summary>
        private Vector2 BocaDelOjo()
        {
            int idx = (int)Projectile.ai[1];
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                Projectile m = Main.projectile[idx];
                if (m != null && m.active &&
                    m.type == ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno>())
                    return m.Center;
            }
            return _muzzle != Vector2.Zero ? _muzzle : Projectile.Center;
        }

        /// <summary>La presa del ancla en modo ojo (ai[2] = su whoAmI):
        /// viva y dañable, o null.</summary>
        private NPC PresaDelAncla()
        {
            int idx = (int)Projectile.ai[2];
            if (idx >= 0 && idx < Main.maxNPCs)
            {
                NPC n = Main.npc[idx];
                if (n != null && n.active && n.life > 0 && !n.dontTakeDamage)
                    return n;
            }
            return null;
        }

        /// <summary>v6.51.8 — EL RITUAL DEL ANCLA (modo ritual): el RAYO
        /// CONVERGENTE al que este rayo se clava (ai[2] = su whoAmI) —
        /// el PUNTO CENTRAL del nacimiento. Null = la ceremonia ya
        /// cumplió (y el rayo se disuelve).
        /// v6.59 — LA CEREMONIA DE LA IRA TAMBIÉN ES ANCLA: los rayos
        /// rituales del escuadrón se sostienen contra la ceremonia de la
        /// Ira de un Ser Exterior (la boca sigue al ojo que gira, la
        /// punta clavada al centro del círculo — TODO el ritual).</summary>
        private Projectile RitualDelAncla()
        {
            int idx = (int)Projectile.ai[2];
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                Projectile r = Main.projectile[idx];
                if (r != null && r.active &&
                    (r.type == ModContent.ProjectileType<RayoConvergenteProyectil>() ||
                     r.type == ModContent.ProjectileType
                        <global::AethonModPrueba.Content.Projectiles.Definitivas.CeremoniaDeLaIraDelSerExteriorProyectil>()))
                    return r;
            }
            return null;
        }

        /// <summary>La vida normalizada 0..1 (v6.51.8 — en MODO RITUAL la
        /// curva es la del parto: encendido rápido, SOSTENIDO mientras la
        /// ceremonia vive — el rayo no se apaga a media gestación — y
        /// disolución violenta al cumplir, el meandro revienta).</summary>
        private float VidaT()
        {
            if (ModoRitual)
            {
                if (RitualDelAncla() != null)
                    return 0.40f * MathHelper.Clamp(_age / 8f, 0f, 1f);
                return 0.40f + 0.60f * MathHelper.Clamp(_muerteRitual / 8f, 0f, 1f);
            }
            return MathHelper.Clamp(_age / TotalLife, 0f, 1f);
        }

        /// <summary>La punta del bastón del dueño (su Center si algo falla).</summary>
        private Vector2 MuzzleDelDueno()
        {
            Player dueno = Main.player[Projectile.owner];
            if (dueno != null && dueno.active && !dueno.dead)
            {
                Vector2 hacia = Projectile.Center - dueno.Center;
                if (hacia.LengthSquared() < 0.01f) hacia = Vector2.UnitX;
                hacia.Normalize();
                return dueno.itemLocation + hacia * 8f;
            }
            return _muzzle != Vector2.Zero ? _muzzle : Projectile.Center;
        }

        /// <summary>EL NIVEL DEL OJO (v6.50.109 — la IRA EN CADENA): el
        /// nivel del grimorio vive en el ai[2] del OJO que disparó (lo
        /// planta SirvienteDeOjoEterno al nacer); con el ojo muerto o
        /// reciclado, nivel 1 (la base de 2 saltos).</summary>
        private int NivelDelOjo()
        {
            int idx = (int)Projectile.ai[1];
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                Projectile m = Main.projectile[idx];
                if (m != null && m.active &&
                    m.type == ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno>()
                    && m.ai[2] >= 1f)
                    return (int)m.ai[2];
            }
            return 1;
        }

        /// <summary>
        /// EL GOLPE: radio 100 en el ancla + cadena (2 saltos — el CETRO;
        /// en MODO OJO la IRA EN CADENA: +1 salto cada 20 niveles del
        /// grimorio, tope 7) + Electrified. v6.50 — GolpeMotor (el cauce
        /// del motor: crítica real, varianza, on-hit y sync MP — resuelto
        /// en el cliente dueño).
        /// </summary>
        private void Strike()
        {
            var golpeados = new System.Collections.Generic.List<NPC>();

            const float BurstR = 100f;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                if ((npc.Center - Projectile.Center).Length() > BurstR) continue;

                Content.Systems.GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 2f, true);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    try { npc.AddBuff(BuffID.Electrified, 300); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("TruenoPerlinProyectil", exRegistro); }
                golpeados.Add(npc);
            }

            // === LA CADENA: hasta 2 saltos (60% del daño) — el CETRO. En
            //     el MODO OJO, LA IRA EN CADENA del grimorio: 2 → 7 saltos
            //     según el nivel (2 + nivel/20, tope 7) ===
            int numCadenas = Projectile.ai[0] >= 1f
                ? Content.Systems.EscalaDeArmas.MinionChainCount(NivelDelOjo())
                : 2;
            int chainDamage = Math.Max(1, (int)(Projectile.damage * 0.60f));
            Vector2 origin = Projectile.Center;
            for (int c = 0; c < numCadenas; c++)
            {
                NPC best = null;
                float bestDist = 280f;
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc) || golpeados.Contains(npc)) continue;
                    float dist = (npc.Center - origin).Length();
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        best = npc;
                    }
                }
                if (best == null) { _chainAlive[c] = false; continue; }

                _chainTo[c] = best.Center;
                _chainAlive[c] = true;
                origin = best.Center;

                Content.Systems.GolpeMotor.Golpear(Projectile, best, chainDamage, 1.2f, true);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    try { best.AddBuff(BuffID.Electrified, 300); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("TruenoPerlinProyectil", exRegistro); }
                golpeados.Add(best);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (!_anchored) return false;

            // CONTRATO DE BATCH (el de la casa): durante PreDraw el batch
            // de tML está ABIERTO; cerrarlo, abrir el pase aditivo, y
            // devolverlo ABIERTO al salir.
            VFXCore.CerrarLoteSiAbierto();

            try
            {
                if (Projectile.ai[0] >= 1f) DrawArcoOjo();
                else DrawArco();
            }
            catch { VFXCore.CerrarLoteSiAbierto(); }

            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        // ------------------------------------------------------------------
        //  v6.50.106 — EL DIBUJO DEL ARCO DEL OJO (negro centro, morado
        //  bordes, bruma en la punta) — el mismo canal del cetro
        // ------------------------------------------------------------------

        private static readonly Color OjoHalo = new(190, 110, 255);     // morado vivo (la funda: el borde)
        private static readonly Color OjoCore = new(240, 224, 255);     // lavanda pálido (la vena)
        private static readonly Color OjoNegro = new(8, 3, 14, 215);    // el núcleo que oscurece

        private void DrawArcoOjo()
        {
            try
            {
                float time = Main.GlobalTimeWrappedHourly;
                int seed = Seed;
                int flick = LibreriaDeTormentas.FlickTick(time, FlickHz);
                Vector2 screen = Main.screenPosition;
                Vector2 boca = _muzzle - screen;                 // EL OJO dispara
                Vector2 ancla = Projectile.Center - screen;      // la punta PEGADA al monstruo

                // v6.51.8 — en MODO RITUAL el ancla es EL PUNTO CENTRAL del
                //     nacimiento: MUCHOS rayos convergen AL MISMO sitio — el
                //     núcleo se ENCOGE (que no reviente la vista) y las
                //     coronas/destellos/bruma de la punta se CALLAN (la cuna
                //     del ritual ya tiene SU bruma — nada de apilar ×8).
                bool ritual = ModoRitual;

                float lifeT = VidaT();
                float fade = 1f - MathHelper.Clamp((lifeT - 0.40f) / 0.60f, 0f, 1f);
                if (fade <= 0.02f) return;

                // EL PARPADEO con apagado (la casa): encendido 7/10.
                bool lit = LibreriaDeTormentas.IsLit(seed, flick, 0.70f);
                float alpha = lit ? 1f : 0.15f;

                // LA MUERTE VIOLENTA: el meandro REVIENTA al disolverse.
                float ampFrac = 0.12f * LibreriaDeTormentas.DeathGrow(lifeT);

                // el canal — el MISMO meandro del cetro (la matemática de
                // PerlinBolt VERBATIM) para poder calcinar el CENTRO encima
                // del MISMO camino
                Vector2[] canal = CanalOjo(boca, ancla, seed, flick, ampFrac);

                // === 1. LA FUNDA MORADA (aditiva — el borde que arde):
                //     v6.50.107 — UN POCO MÁS FINO (la letra: «el proyectil
                //     que usan los minion es muy grueso»): 6,0 (era 7,5).
                //     v6.65 — LIGERAMENTE MÁS DELGADO (la letra: «necesito
                //     que el rayo de perling de los mininion sea ligeramente
                //     mas delgado»): 4,8 — el filo del rayo afina un paso
                //     más sin perder el cuerpo. ===
                Efectos.Cintas.Filamento(canal, 4.8f, OjoHalo, OjoCore,
                    alpha * fade, AfiladoDeTormenta.Center, seed, flick,
                    suavizar: false, crackle: true);
                VFXCore.CerrarLoteSiAbierto();

                // === 2. EL NÚCLEO NEGRO (AlphaBlend: las cápsulas que
                //     OSCURECEN el centro — el morado asoma en los bordes).
                //     LA LECCIÓN de la .105: SoftGlow a escala 5,5 = 352 px
                //     por cápsula — el rayo leía como NEBLINA gorda. La
                //     .106 lo bajó a 19 px; la .107 lo AFILÓ: 15 px (escala
                //     0,235) sobre la funda de 6,0 — y v6.65 lo acompaña:
                //     12 px (escala 0,19) sobre la funda de 4,8 — el filo
                //     negro ~3,6 px con el borde morado asomando (el rayo
                //     ligeramente más delgado de la letra). ===
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                try
                {
                    Texture2D glow = VFXCore.SoftGlow;
                    Vector2 medio = glow.Size() * 0.5f;

                    // el camino a paso fijo (arcos acumulados — O(n), cero O(n²))
                    int n = canal.Length;
                    float[] arcos = new float[n];
                    float total = 0f;
                    for (int i = 1; i < n; i++)
                    {
                        total += Vector2.Distance(canal[i - 1], canal[i]);
                        arcos[i] = total;
                    }
                    int seg = 0;
                    for (float s = 0f; s <= total; s += 2.5f)
                    {
                        while (seg + 1 < n && arcos[seg + 1] < s) seg++;
                        float tramo = arcos[seg + 1] - arcos[seg];
                        float fseg = tramo > 0.1f ? (s - arcos[seg]) / tramo : 0f;
                        Vector2 p = Vector2.Lerp(canal[seg], canal[seg + 1],
                            MathHelper.Clamp(fseg, 0f, 1f));
                        Main.spriteBatch.Draw(glow, p, null, OjoNegro * (alpha * fade), 0f,
                            medio, new Vector2(0.19f, 0.19f), SpriteEffects.None, 0f);
                    }
                }
                finally { Main.spriteBatch.End(); }

                // === 3. LAS CADENAS + EL GORRO DEL OJO + EL ANCLA (aditivo) ===
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                try
                {
                    // las cadenas (arcos perlin cortos hacia los saltos)
                    for (int c = 0; c < _chainAlive.Length; c++)
                    {
                        if (!_chainAlive[c]) continue;
                        if (!LibreriaDeTormentas.IsLit(seed + 47 + c * 31, flick, 0.60f)) continue;
                        Vector2[] canalC = CanalOjo(ancla, _chainTo[c] - screen,
                            seed + 47 + c * 31, flick, 0.10f);
                        Efectos.Cintas.Filamento(canalC, 2.4f, OjoHalo, OjoCore,
                            0.85f * alpha * fade, AfiladoDeTormenta.Center,
                            seed + 47 + c * 31, flick, suavizar: false, crackle: true);
                    }

                    // el gorro del electrodo del OJO (la descarga en la córnea)
                    //     v6.65 — acompaña el afinado: 3,9 (era 4,8).
                    LibreriaDeTormentas.EndCap(Main.spriteBatch, boca, 3.9f, OjoHalo, OjoCore, alpha * fade);

                    // EL ANCLA: el núcleo de descarga en la presa (morado) —
                    //     en ritual, a MEDIA ESCALA (todos al mismo punto).
                    Texture2D texAncla = ModContent.Request<Texture2D>(
                        "AethonModPrueba/Content/Projectiles/Cosmic/TruenoPerlinProyectil").Value;
                    float pulso = 0.80f + 0.20f * MathF.Sin(time * 22f);
                    float escAncla = ritual ? 0.55f : 1.2f;
                    Main.spriteBatch.Draw(texAncla, ancla, null,
                        TintFijo(OjoHalo, 0.9f * alpha * fade * pulso), 0f,
                        texAncla.Size() * 0.5f, escAncla * pulso, SpriteEffects.None, 0f);
                    Main.spriteBatch.Draw(texAncla, ancla, null,
                        TintFijo(OjoCore, 0.95f * alpha * fade), 0f,
                        texAncla.Size() * 0.5f, escAncla * 0.54f, SpriteEffects.None, 0f);

                    // EL ESTALLIDO DE IMPACTO (los primeros ticks — solo en
                    // el modo presa: en ritual los destellos se apilan)
                    float flashI = MathHelper.Clamp(1f - _age / 6f, 0f, 1f);
                    if (flashI > 0f && !ritual)
                        LibreriaDeTormentas.ImpactFlash(Main.spriteBatch, ancla, 38f * (0.6f + 0.4f * flashI),
                            OjoHalo, flashI * alpha * fade, time * 1.1f);

                    // LOS ARCOS DE CORONA (crispados alrededor del ancla — en
                    // ritual se callan: la corona la lleva LA CEREMONIA)
                    if (!ritual && LibreriaDeTormentas.IsLit(seed + 90, flick, 0.65f))
                    {
                        float arcR = 18f + 26f * lifeT;
                        LibreriaDeTormentas.ArcRing(Main.spriteBatch, ancla, arcR,
                            time * 2.4f, time * 2.4f + 1.7f, seed + 90, flick, 2.3f,
                            TintFijo(OjoHalo, 0.6f * fade), TintFijo(OjoCore, 0.9f * fade),
                            1f, 8);
                    }
                }
                finally { Main.spriteBatch.End(); }

                // === 4. LA BRUMA EN LA PUNTA (la que toca al monstruo — en
                //     ritual se calla: la CUNA del nacimiento ya respira su
                //     propia bruma en ese punto exacto) ===
                if (!ritual)
                {
                    float prog = Math.Min(1f, _age / (float)TotalLife);
                    LibreriaDeSombras.Bruma(Projectile.Center, 20f * (0.8f + 0.4f * prog),
                        0.55f * alpha * fade, time, seed + 91,
                        new Vector2(0f, -10f * prog));
                }
            }
            catch
            {
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        /// <summary>
        /// EL CANAL DEL OJO — la matemática del PerlinBolt (LibreriaDeTormentas)
        /// VERBATIM (el tronco de la .105, píxel a píxel): el meandro fBm
        /// 3 octavas + el jitter de 2 + el arco congelado + la envolvente
        /// ^10 + Chaikin. Se calcula AQUÍ (en vez de llamar a PerlinBolt)
        /// para que el NÚCLEO NEGRO calcine el MISMO camino de la funda.
        /// </summary>
        private static Vector2[] CanalOjo(Vector2 start, Vector2 end, int seed, int flick, float ampFrac)
        {
            float len = Vector2.Distance(start, end);
            if (len < 4f) return new Vector2[] { start, end };

            Vector2 dir = (end - start) / len;
            Vector2 perp = new Vector2(-dir.Y, dir.X);

            float a = ampFrac > 0.001f ? ampFrac * len : 0.12f * len;
            a = MathF.Min(a, len * 0.30f);

            float faseM = flick * 0.15f;
            float faseJ = flick * 0.47f;

            const int N = 48;
            var pts = new Vector2[N + 1];
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N;
                float m = (LibreriaDeTormentas.Fbm1D(t * 2.8f + faseM, seed, 3) - 0.5f) * 2f;
                float j = (LibreriaDeTormentas.Fbm1D(t * 10f + faseJ, seed + 77, 2) - 0.5f) * 2f;
                float arco = (LibreriaDeTormentas.Ruido1D(t * 0.5f + seed * 0.013f, seed + 55) - 0.5f) * 2f;
                float d = t - 0.5f;
                float d2 = d * d;
                float d5 = d2 * d2 * d;
                float env = MathF.Exp(-5000f * d5 * d5);
                float off = (m * 0.62f + j * 0.38f) * a + arco * 0.45f * a;
                pts[i] = start + dir * (len * t) + perp * (off * env);
            }
            pts[0] = start;
            pts[N] = end;
            return LibreriaDeTormentas.Chaikin(pts, 1);
        }

        // ------------------------------------------------------------------
        //  EL DIBUJO DEL ARCO PERLIN
        // ------------------------------------------------------------------

        private static readonly Color ArcoHalo = new(120, 190, 255);     // celeste eléctrico
        private static readonly Color ArcoMedio = new(170, 225, 255);   // celeste claro
        private static readonly Color BlancoCaliente = new(255, 252, 245);

        private void DrawArco()
        {
            try
            {
                float time = Main.GlobalTimeWrappedHourly;
                int seed = Seed;
                int flick = LibreriaDeTormentas.FlickTick(time, FlickHz);
                Vector2 screen = Main.screenPosition;
                Vector2 boca = _muzzle - screen;
                Vector2 ancla = Projectile.Center - screen;

                float lifeT = VidaT();
                float fade = 1f - MathHelper.Clamp((lifeT - 0.40f) / 0.60f, 0f, 1f);
                if (fade <= 0.02f) return;

                // EL PARPADEO con apagado (la casa): encendido 7/10.
                bool lit = LibreriaDeTormentas.IsLit(seed, flick, 0.70f);
                float alpha = lit ? 1f : 0.15f;

                // LA MUERTE VIOLENTA: el meandro REVIENTA al disolverse
                // (ampFrac crece con DeathGrow).
                float ampFrac = 0.12f * LibreriaDeTormentas.DeathGrow(lifeT);

                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);

                // === 1. EL ARCO PERLIN (el canal que meandra del bastón al ancla) ===
                LibreriaDeTormentas.PerlinBolt(Main.spriteBatch, boca, ancla, seed, flick,
                    7.5f, ArcoHalo, BlancoCaliente, alpha * fade, ampFrac);

                // === 2. LAS CADENAS (arcos perlin cortos hacia los saltos) ===
                for (int c = 0; c < 2; c++)
                {
                    if (!_chainAlive[c]) continue;
                    if (!LibreriaDeTormentas.IsLit(seed + 47 + c * 31, flick, 0.60f)) continue;
                    LibreriaDeTormentas.PerlinBolt(Main.spriteBatch, ancla, _chainTo[c] - screen,
                        seed + 47 + c * 31, flick, 3.6f, ArcoMedio, BlancoCaliente,
                        0.85f * alpha * fade, 0.10f);
                }

                // === 3. EL ANCLA: el núcleo de descarga en el objetivo ===
                Texture2D texAncla = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/Cosmic/TruenoPerlinProyectil").Value;
                float pulso = 0.80f + 0.20f * MathF.Sin(time * 22f);
                Main.spriteBatch.Draw(texAncla, ancla, null,
                    TintFijo(ArcoMedio, 0.9f * alpha * fade * pulso), 0f,
                    texAncla.Size() * 0.5f, 1.5f * pulso, SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(texAncla, ancla, null,
                    TintFijo(BlancoCaliente, 0.95f * alpha * fade), 0f,
                    texAncla.Size() * 0.5f, 0.8f, SpriteEffects.None, 0f);

                // === 4. EL ESTALLIDO DE IMPACTO (los primeros ticks) ===
                float flashI = MathHelper.Clamp(1f - _age / 6f, 0f, 1f);
                if (flashI > 0f)
                    LibreriaDeTormentas.ImpactFlash(Main.spriteBatch, ancla, 46f * (0.6f + 0.4f * flashI),
                        ArcoMedio, flashI * alpha * fade, time * 1.1f);

                // === 5. LOS ARCOS DE CORONA (crispados alrededor del ancla) ===
                if (LibreriaDeTormentas.IsLit(seed + 90, flick, 0.65f))
                {
                    float arcR = 18f + 26f * lifeT;
                    LibreriaDeTormentas.ArcRing(Main.spriteBatch, ancla, arcR,
                        time * 2.4f, time * 2.4f + 1.7f, seed + 90, flick, 2.8f,
                        TintFijo(ArcoHalo, 0.6f * fade), TintFijo(BlancoCaliente, 0.9f * fade),
                        1f, 8);
                }

                Main.spriteBatch.End();
            }
            catch
            {
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        /// <summary>
        /// EL CAMINO PERLIN estimado (para AddLightAlong — el mismo modelo
        /// del PerlinBolt a baja resolución: meandro + arco con envolvente).
        /// </summary>
        private Vector2[] CaminoPerlin(int n, float ampFrac)
        {
            Vector2 start = _muzzle;
            Vector2 end = Projectile.Center;
            var pts = new Vector2[n + 1];
            Vector2 delta = end - start;
            float len = delta.Length();
            if (len < 1f)
            {
                for (int i = 0; i <= n; i++) pts[i] = start;
                return pts;
            }
            Vector2 dir = delta / len;
            Vector2 perp = new Vector2(-dir.Y, dir.X);
            int flick = LibreriaDeTormentas.FlickTick(Main.GlobalTimeWrappedHourly, FlickHz);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float m = (LibreriaDeTormentas.Fbm1D(t * 2.8f + flick * 0.15f, Seed, 3) - 0.5f) * 2f;
                float arco = (LibreriaDeTormentas.Ruido1D(t * 0.5f + Seed * 0.013f, Seed + 55) - 0.5f) * 2f;
                float d = t - 0.5f;
                float d5 = d * d * d * d * d;
                float env = MathF.Exp(-5000f * d5 * d5);
                float off = (m * 0.62f * ampFrac + arco * 0.45f * ampFrac) * len;
                pts[i] = start + dir * (len * t) + perp * (off * env);
            }
            pts[0] = start;
            pts[n] = end;
            return pts;
        }

        private static Color TintFijo(Color c, float f)
        {
            f = MathHelper.Clamp(f, 0f, 1f);
            return new Color(c.R, c.G, c.B, (byte)(int)(255f * f));
        }

        public override void OnKill(int timeLeft)
        {
            // chispas de despedida en el ancla.
            if (Main.netMode == NetmodeID.Server) return;
            for (int i = 0; i < 8; i++)
            {
                float ang = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Electric,
                    new Vector2((float)Math.Cos(ang) * Main.rand.NextFloat(1.5f, 4.5f),
                                (float)Math.Sin(ang) * Main.rand.NextFloat(1.5f, 4.5f)),
                    200, new Color(190, 230, 255), 1.0f);
                d.noGravity = true;
                d.fadeIn = 0f;
            }
        }
    }
}
