using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  v6.249 — EL RECUERDO DEL DIOS: el Recuerdo que Aethon Sellado USA en
    //  la cinemática de ataque de las geometrías (la carta: «al usar a Aethon
    //  Recuerdo debe usarse en la cinemática de ataque de las geometrías, y
    //  deben usarse las versiones creadas de luz sin texturas, solo código;
    //  además, una vez termine la cinemática de geometrías, Aethon Recuerdo
    //  desaparece dentro del jefe»).
    //
    //  VIVE SOLO AHÍ. Hasta la v6.246 nacía con un polvo dorado al abrir la
    //  fase 2, orbitaba al dios y se desataba con el rugido de la fase 3.
    //  Ahora el dios lo saca cuando la cinematografía del definitivo llega a
    //  sus figuras: nace DEL CUERPO del dios en cuanto el cubo ocupa el
    //  centro, se pone SOBRE la geometría y desde allí llueve pernos sobre la
    //  presa mientras viven las tres figuras. Con cada figura cambia de
    //  versión (las tres versiones de luz que la casa creó por código, sin
    //  una sola textura de cuerpo):
    //
    //    · EL CUBO        → el dios de LUZ        (AethonRecuerdo)
    //    · EL DODECAEDRO  → el gemelo de OSCURIDAD (AethonRecuerdoOscuro)
    //    · EL ICOSAEDRO   → el RECUERDO COMPLETO   (AethonRecuerdoCompleto:
    //                        el eclipse, más grande)
    //
    //  Y AL TERMINAR SE METE DENTRO DEL JEFE: cuando el icosaedro estalla
    //  (el final de la cinematografía de geometrías), el Recuerdo deja su
    //  puesto, se hunde en el cuerpo del dios encogiéndose y se apaga dentro.
    //  No muere: no hay botín, ni crédito, ni duelo — el dios lo recoge.
    //
    //  NO ES UN JEFE: no lleva corona ni barra de jefe, no suelta botín, no
    //  cuenta para las puertas del despertar ni para el cazador de jefes y no
    //  tiene música. Los sistemas del JEFE Aethon Recuerdo (cielo, llegada,
    //  cazador, crónica, hambre) lo ignoran.
    //  ai[0] lleva al dios que lo convocó; ai[1] es el reloj de sus andanadas.
    //  El dibujo (el sol de código, en sus tres versiones) vive en
    //  RecuerdoDelDiosDibujo.cs.
    // ======================================================================
    public partial class RecuerdoDelDios : ModNPC
    {
        /// <summary>La vida del recuerdo como fracción de la vida del dios (el 8 %).</summary>
        public const float FraccionDeVida = 0.08f;

        /// <summary>A cuántos píxeles sobre el ancla de la cinematografía se
        /// pone el sol (el cubo mide 123 px de circunradio y los ojos giran a
        /// 180: el sol queda por encima de los dos, y aún dentro de lo que se
        /// ve de la cinemática en una ventana de 720 px de alto).</summary>
        public const float AlturaDelSol = 270f;

        /// <summary>El vaivén del sol en su puesto, en píxeles.</summary>
        public const float VaivenDelSol = 12f;

        /// <summary>Cuántos ticks tarda en nacer: sale del cuerpo del dios y
        /// sube a su puesto mientras crece.</summary>
        public const int NaceEn = 40;

        /// <summary>Los ticks en que una versión se funde con la siguiente al
        /// cambiar la figura (no hay un salto de color).</summary>
        public const int FundeEn = 30;

        private NPC Dios => NPC.ai[0] >= 0 && NPC.ai[0] < Main.npc.Length ? Main.npc[(int)NPC.ai[0]] : null;

        private bool DiosVivo
        {
            get { NPC d = Dios; return d != null && d.active && d.type == ModContent.NPCType<AethonSellado>(); }
        }

        // El cuerpo es 100% código: la textura del dios de luz solo sirve de
        // ancla al motor (jamás se ve — el PreDraw manda, como en las tres
        // versiones de Aethon Recuerdo).
        public override string Texture => "AethonMod/Content/NPCs/AethonRecuerdo";

        /// <summary>Lo nacido que está (0 → 1 en los primeros ticks del cubo) y
        /// lo metido que está en el dios (0 → 1 tras el estallido): los lee el
        /// dibujo para crecer y encoger.</summary>
        private float _nacio = 1f;
        private float _entra;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;
            // EL CATÁLOGO: el sol es todo código y no se dibuja en la ficha
            // (la cura de la casa: la pose destilada del dios de luz, como en
            // los tres jefes).
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                CustomTexturePath = "AethonMod/Content/NPCs/AethonRecuerdo_PoseBestiario",
                Scale = 0.30f,
                PortraitScale = 0.95f,
            };
        }

        public override void SetDefaults()
        {
            NPC.width = 120;
            NPC.height = 120;
            NPC.aiStyle = -1;
            NPC.lifeMax = 1;              // el dios la fija al nacer (el 8 % de la suya)
            NPC.damage = 0;               // el dios lo fija al nacer
            NPC.defense = 20;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.boss = false;             // es un minion, no un jefe
            NPC.npcSlots = 1f;
            NPC.value = 0f;               // sin botín
            NPC.HitSound = SoundID.NPCHit54;
            NPC.DeathSound = SoundID.NPCDeath52;
            NPC.scale = 1f;               // nada se dibuja con la escala: el sol la lleva en su código
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                new FlavorTextBestiaryInfoElement("Mods.AethonMod.NPCs.RecuerdoDelDios.Bestiary"),
            });
            global::AethonMod.Content.Bestiary.FondoBestiarioInterior.PonerEn(bestiaryEntry);
        }

        public override void AI()
        {
            // SIN DIOS NO HAY RECUERDO
            NPC dios = Dios;
            if (!DiosVivo) { Desvanecer(false); return; }
            AethonSellado sellado = dios.ModNPC as AethonSellado;

            // LA VIDA, EN TODAS LAS MÁQUINAS: el dios la fija al convocarlo en
            // la suya; las demás la deducen de la suya del dios en su primer
            // tick (la vida del minion no viaja entera por la red).
            if (NPC.lifeMax <= 1 && dios.lifeMax > 0)
            {
                NPC.lifeMax = System.Math.Max(1, (int)(dios.lifeMax * FraccionDeVida));
                if (NPC.life <= 1 || NPC.life > NPC.lifeMax) NPC.life = NPC.lifeMax;
            }

            // VIVE SOLO EN LA CINEMÁTICA DE LAS GEOMETRÍAS: desde que los ojos
            // crean el cubo hasta que estalla el icosaedro. Fuera de ahí (el
            // dios abandonó su definitivo, la presa murió y se cortó, o ya pasó
            // la explosión) se desvanece en silencio. (La fase de los ojos
            // cuenta como dentro: en red el reloj del dios llega con algunos
            // ticks de retraso y el recuerdo ya ha nacido en la máquina que
            // manda; allí todavía no se dibuja.)
            byte fase = sellado.DefinitivoFase;
            int reloj = sellado.DefinitivoReloj;
            bool dentro = sellado.DefinitivoActivo && fase >= AethonSellado.D_OJOS && fase <= AethonSellado.D_EXPLOSION;
            if (!dentro) { Desvanecer(false); return; }
            float nacio = NacimientoEn(fase, reloj);
            float entra = EntradaEn(fase, reloj);
            if (entra >= 1f) { Desvanecer(true); return; }   // ya está dentro: el dios se lo llevó

            // EL PUESTO: sobre la figura, con su vaivén. Sale del cuerpo del
            // dios y, al final, vuelve a hundirse en él. El vaivén va con el
            // reloj del dios (no con un reloj propio): todas las máquinas
            // cuentan el mismo puesto.
            Vector2 puesto = PuestoEn(sellado.DefinitivoAncla, RelojDeLaEscena(fase, reloj) * 0.05f);
            Vector2 cuna = Vector2.Lerp(dios.Center, puesto, Suave(nacio));
            if (entra > 0f) cuna = Vector2.Lerp(puesto, dios.Center, entra * entra);
            NPC.Center = cuna;
            NPC.velocity = Vector2.Zero;
            _nacio = nacio;
            _entra = entra;

            // DE HIERRO mientras nace y mientras se mete en el dios
            NPC.dontTakeDamage = nacio < 1f || entra > 0f;
            NPC.spriteDirection = dios.spriteDirection;

            // LA ESTELA: polvo dorado que se deshace detrás
            if (!Main.dedServ && Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(50f, 50f), DustID.GoldFlame,
                    new Vector2(0f, -0.4f), 130, new Color(255, 200, 90), 0.7f);
                d.noGravity = true;
            }

            // LAS ANDANADAS: cada figura tiene las suyas (más pernos y más
            // seguidos cuanto más completa es la versión), y ninguna mientras
            // nace o mientras se mete en el dios
            if (Main.netMode != NetmodeID.MultiplayerClient && nacio >= 1f && entra <= 0f
                && fase >= AethonSellado.D_CUBO && fase <= AethonSellado.D_ICOSAEDRO)
            {
                NPC.ai[1] += 1f;
                GolpeDe(fase, out int cada, out int cuantos, out float porDelante);
                if (NPC.ai[1] >= cada)
                {
                    NPC.ai[1] = 0f;
                    Andanada(dios, cuantos, porDelante);
                }
            }
        }

        // ── LAS CUENTAS PURAS (las lee también el arnés) ──────────────────

        /// <summary>Lo suavizado de 0 a 1 (la curva de los fundidos de la casa).</summary>
        internal static float Suave(float x) => x * x * (3f - 2f * x);

        /// <summary>El puesto del sol: sobre el ancla, con el vaivén.</summary>
        internal static Vector2 PuestoEn(Vector2 ancla, float vaiven)
            => ancla + new Vector2(0f, -AlturaDelSol + MathF.Sin(vaiven) * VaivenDelSol);

        /// <summary>EL RELOJ DE LA ESCENA: los ticks que han pasado desde que
        /// el cubo ocupó el centro de la cinematografía. En la fase de los
        /// ojos es negativo (el cubo aún no ha nacido); después suma la vida
        /// de cada figura (565 el cubo, 235 el dodecaedro, 445 el icosaedro).</summary>
        internal static int RelojDeLaEscena(byte fase, int reloj)
        {
            switch (fase)
            {
                case AethonSellado.D_OJOS: return reloj - AethonSellado.DURACION_OJOS;
                case AethonSellado.D_CUBO: return reloj;
                case AethonSellado.D_DODECAEDRO: return AethonSellado.DURACION_DEL_CUBO + reloj;
                case AethonSellado.D_ICOSAEDRO: return AethonSellado.DURACION_DEL_CUBO + AethonSellado.DURACION_DEL_DODECAEDRO + reloj;
                default: return AethonSellado.DURACION_DE_LAS_FIGURAS + reloj;
            }
        }

        /// <summary>Lo nacido que está el sol (0 → 1 durante los primeros
        /// <see cref="NaceEn"/> ticks del cubo; antes, 0).</summary>
        internal static float NacimientoEn(byte fase, int reloj)
            => MathHelper.Clamp((RelojDeLaEscena(fase, reloj) + 1f) / NaceEn, 0f, 1f);

        /// <summary>Lo metido que está el sol en el dios: 0 hasta que estalla
        /// el icosaedro y 1 cuando acaba la fase de la explosión.</summary>
        internal static float EntradaEn(byte fase, int reloj)
            => fase == AethonSellado.D_EXPLOSION
                ? MathHelper.Clamp((reloj - AethonSellado.DEF_ESTALLA_EN)
                    / (float)(AethonSellado.DURACION_EXPLOSION - 1 - AethonSellado.DEF_ESTALLA_EN), 0f, 1f)
                : 0f;

        /// <summary>Las andanadas de cada figura: cada cuántos ticks, con
        /// cuántos pernos y por delante de la carrera de la presa (en ticks).</summary>
        internal static void GolpeDe(byte fase, out int cada, out int cuantos, out float porDelante)
        {
            switch (fase)
            {
                case AethonSellado.D_DODECAEDRO: cada = 100; cuantos = 5; porDelante = 12f; break;
                case AethonSellado.D_CUBO: cada = 120; cuantos = 5; porDelante = 0f; break;
                default: cada = 90; cuantos = 7; porDelante = 20f; break;
            }
        }

        /// <summary>El recuerdo está en su sitio para una fase y un reloj del
        /// dios dados (nació del todo y aún no se ha metido en él).</summary>
        internal static bool EnSuPuesto(byte fase, int reloj)
            => NacimientoEn(fase, reloj) >= 1f && EntradaEn(fase, reloj) <= 0f
                && fase >= AethonSellado.D_CUBO && fase <= AethonSellado.D_EXPLOSION;

        /// <summary>LOS PERNOS en abanico hacia la presa; por delante de su
        /// carrera cuando la versión lo persigue.</summary>
        private void Andanada(NPC dios, int cuantos, float porDelante)
        {
            if (dios.target < 0 || dios.target >= Main.maxPlayers) return;
            Player presa = Main.player[dios.target];
            if (presa == null || !presa.active || presa.dead) return;
            float hueco = cuantos >= 7 ? 0.13f : 0.17f;
            Vector2 apuntado = presa.Center;
            if (porDelante > 0f) apuntado += presa.velocity * porDelante;   // donde va a estar, no donde está
            float angulo = (apuntado - NPC.Center).ToRotation();
            for (int i = 0; i < cuantos; i++)
            {
                float a = angulo + (i - (cuantos - 1) * 0.5f) * hueco;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, a.ToRotationVector2() * 9f,
                    ModContent.ProjectileType<Projectiles.PernoDeRecuerdoProyectil>(), (int)(NPC.damage * 0.8f), 0f,
                    Main.myPlayer, NPC.whoAmI, 0f, 0f);
            }
        }

        /// <summary>SE DESVANECE: ni muere ni deja rastro. El dios lo recoge
        /// dentro (o ya no está en su cinematografía): sin botín, sin crédito
        /// y sin duelo. Lo hace cada máquina por su cuenta, leyendo al dios.
        /// <paramref name="loTrago"/> dice si se hundió en el dios (el
        /// catálogo lo anota: se le vio, aunque no se le matara).</summary>
        private void Desvanecer(bool loTrago)
        {
            if (loTrago && Main.netMode != NetmodeID.MultiplayerClient)
            {
                try { Main.BestiaryTracker.Kills.RegisterKill(NPC); }
                catch (Exception ex) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("RecuerdoDelDios", ex); }
            }
            NPC.life = 0;
            NPC.active = false;
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < 6; i++)
            {
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(60f, 60f), DustID.GoldFlame,
                    Main.rand.NextVector2Circular(2f, 2f), 120, new Color(255, 210, 120), 0.8f);
                d.noGravity = true;
            }
        }

        public override void OnKill()
        {
            // Lo MATARON durante la cinematografía: el dios lo siente (el
            // duelo espera a que el definitivo acabe). Desvanecerse dentro
            // del dios no pasa por aquí.
            AethonSellado.AvisarPerdidaDelRecuerdo((int)NPC.ai[0]);
        }

        public override bool CheckActive() { return false; }
    }
}
