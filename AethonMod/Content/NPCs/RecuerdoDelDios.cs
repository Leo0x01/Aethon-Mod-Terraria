using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  v6.250 — LOS DOS RECUERDOS DEL DIOS (la carta: «ese jefe durante toda
    //  la cinemática se queda sin hacer nada, él es quien debe lanzar
    //  proyectiles y perseguir al jugador, siempre detrás del jugador …
    //  Aethon Recuerdo oscuro debe estar rodeando a Aethon Sellado lanzando
    //  también proyectiles que persiguen al jugador … Aethon Recuerdo luz y
    //  oscuro se meten dentro del grimorio y se apagan desapareciendo, claro
    //  eso si es que están vivos»).
    //
    //  NACEN LOS DOS en cuanto arranca la cinemática, del cuerpo del dios, y
    //  viven hasta su final. Son el mismo sol de código de Aethon Recuerdo
    //  (RecuerdoDelDiosDibujo.cs: sin una sola textura de cuerpo) en sus dos
    //  versiones:
    //
    //    · EL DE LUZ    — el que PERSEGUIE a la presa: su puesto es siempre
    //                      a espaldas del jugador (del lado contrario a donde
    //                      mira), y corre más que él para no quedarse atrás.
    //                      Rodea al jugador en vez de atravesarlo.
    //    · EL OSCURO    — el que RODEA al dios: da una vuelta a su alrededor
    //                      cada cinco segundos.
    //
    //  LOS DOS LANZAN PERNOS QUE BUSCAN AL JUGADOR (PernoDeRecuerdoProyectil
    //  en su modo que persigue): el de luz, tres cada 70 ticks; el oscuro,
    //  dos cada 95. No disparan mientras nacen, ni mientras el dios todavía
    //  tiene aprisionado al jugador (recién cuando lo suelta, en el tick 120
    //  del grito), ni mientras vuelven al grimorio.
    //
    //  EL FINAL: en la fase ENTRADA los recuerdos que siguen vivos dejan su
    //  puesto, se hunden en el cuerpo del dios (el grimorio) apagándose y
    //  desaparecen dentro. No mueren: no hay botín, ni crédito, ni duelo. Si
    //  el jugador los mató antes, el dios no espera nada (salta esa fase).
    //
    //  NO SON JEFES: no llevan corona ni barra de jefe, no sueltan botín, no
    //  cuentan para las puertas del despertar ni para el cazador de jefes y
    //  no tienen música.
    //
    //  ai[0] lleva al dios que lo convocó; ai[1] son los ticks desde su
    //  última andanada; ai[2] es la versión (luz u oscuridad).
    //
    //  LA RED: la IA de un NPC solo corre en la máquina que manda; allí se
    //  mueven y disparan. Las demás máquinas reciben su posición y dibujan
    //  con el reloj del dios (que sí viaja): por eso nacer y entrar se
    //  calculan en el dibujo, no en la IA.
    // ======================================================================
    public partial class RecuerdoDelDios : ModNPC
    {
        /// <summary>La vida del recuerdo como fracción de la vida del dios (el 8 %).</summary>
        public const float FraccionDeVida = 0.08f;

        /// <summary>A cuántos píxeles, a espaldas del jugador, está el puesto
        /// del recuerdo de luz.</summary>
        public const float DetrasDelJugador = 170f;

        /// <summary>El vaivén del puesto, en píxeles.</summary>
        public const float VaivenDelSol = 12f;

        /// <summary>La órbita del recuerdo oscuro alrededor del dios: una
        /// elipse (algo más ancha que alta, para no tapar las figuras).</summary>
        public const float RadioDelOrbitaX = 350f;
        public const float RadioDelOrbitaY = 270f;

        /// <summary>El giro del oscuro: una vuelta entera cada 300 ticks
        /// (cinco segundos).</summary>
        public const float GiroDelOrbitante = MathHelper.TwoPi / 300f;

        /// <summary>Cuántos ticks tarda en nacer: sale del cuerpo del dios
        /// creciendo, y de hierro mientras lo hace.</summary>
        public const int NaceEn = 40;

        /// <summary>Lo más rápido que corre el perseguidor (px por tick): más
        /// que un jugador con botas (21–24), para quedarse siempre detrás.</summary>
        public const float RapidezMaxima = 30f;

        /// <summary>Más cerca que esto del jugador, y con camino hasta su
        /// puesto, el perseguidor va POR EL BORDE: lo rodea en vez de
        /// atravesarlo.</summary>
        public const float Rodeo = 190f;

        /// <summary>Las andanadas: cada cuántos ticks, con cuántos pernos y a
        /// qué velocidad salen.</summary>
        public const int CadaDeLaLuz = 70, PernosDeLaLuz = 3;
        public const int CadaDelOscuro = 95, PernosDelOscuro = 2;
        public const float RapidezDelPerno = 10f;

        /// <summary>El daño de contacto que le dio el dios (lo guarda la IA de
        /// la máquina que manda: la IA lo apaga al nacer y al entrar).</summary>
        private int _danio;

        /// <summary>El tick de la escena de la última andanada (para no
        /// repetirla si el reloj se tropezara).</summary>
        private int _ultimaAndanada = -1;

        /// <summary>Dónde estaba cuando empezó a entrar al grimorio.</summary>
        private Vector2 _puestoAlEntrar;
        private bool _guardoElPuesto;

        private NPC Dios => NPC.ai[0] >= 0 && NPC.ai[0] < Main.npc.Length ? Main.npc[(int)NPC.ai[0]] : null;

        private bool DiosVivo
        {
            get { NPC d = Dios; return d != null && d.active && d.type == ModContent.NPCType<AethonSellado>(); }
        }

        /// <summary>La versión de este recuerdo: luz u oscuridad (cualquier
        /// otra cosa cuenta como luz).</summary>
        internal int Version => (int)NPC.ai[2] == VersionOscuridad ? VersionOscuridad : VersionLuz;

        // El cuerpo es 100% código: la textura del dios de luz solo sirve de
        // ancla al motor (jamás se ve — el PreDraw manda).
        public override string Texture => "AethonMod/Content/NPCs/AethonRecuerdo";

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
            AethonSellado sellado = dios != null && DiosVivo ? dios.ModNPC as AethonSellado : null;
            if (sellado == null) { Desvanecer(false); return; }

            // LA VIDA, EN TODAS LAS MÁQUINAS QUE LO NECESITEN: el dios la fija
            // al convocarlo; si llegó sin ella, se deduce de la del dios.
            if (NPC.lifeMax <= 1 && dios.lifeMax > 0)
            {
                NPC.lifeMax = Math.Max(1, (int)(dios.lifeMax * FraccionDeVida));
                if (NPC.life <= 1 || NPC.life > NPC.lifeMax) NPC.life = NPC.lifeMax;
            }
            if (_danio <= 0 && NPC.damage > 0) _danio = NPC.damage;

            // LA CINEMÁTICA DEL DIOS: desde que arranca hasta la entrada al
            // grimorio. Fuera de ahí se desvanece: dentro del dios si este ya
            // pasó la entrada, en silencio si la cinemática se cortó.
            byte fase = sellado.DefinitivoFase;
            int reloj = sellado.DefinitivoReloj;
            int lugar = AethonSellado.LugarEnLaEscena(fase);
            // EL RELOJ −1 es el tick en que ARRANCA una fase (la IA del dios aún
            // no corrió y lo dejará en 0). El recuerdo que se actualiza DESPUÉS
            // del dios lo ve en cada cambio de fase, y al nacer: ahí sigue
            // dentro de la cinemática, con el primer tick de la fase (si
            // pidiera un reloj de escena válido, se desvanecería en cada cambio).
            bool enLaCinematica = sellado.DefinitivoActivo && lugar >= 0 && lugar <= LugarDeLaEntrada;
            if (!enLaCinematica)
            {
                Desvanecer(sellado.DefinitivoActivo && lugar > LugarDeLaEntrada
                    && lugar <= AethonSellado.LugarEnLaEscena(AethonSellado.D_ESTALLIDO));
                return;
            }
            int escena = EscenaEn(fase, Math.Max(0, reloj));
            float nacio = NacimientoEn(escena);
            float entra = EntradaEn(fase, reloj);
            if (entra >= 1f) { Desvanecer(true); return; }   // ya está dentro: el dios se lo llevó

            // DE HIERRO, SIN MORDER y SIN DISPARAR mientras nace y mientras se mete en el dios
            // (meterse empieza con la fase ENTRADA, arranque incluido: desde ese tick ya no ataca)
            bool metiéndose = fase == AethonSellado.D_ENTRADA;
            NPC.dontTakeDamage = nacio < 1f || metiéndose;
            NPC.damage = nacio >= 1f && !metiéndose ? _danio : 0;
            NPC.spriteDirection = dios.spriteDirection;
            NPC.netUpdate = true;   // su puesto cambia cada tick: las demás máquinas lo ven moverse

            Player presa = PresaDe(dios);
            Vector2 puesto = PuestoDe(presa, sellado.DefinitivoAncla, escena);

            // AL GRIMORIO: deja su puesto y se hunde en el cuerpo del dios
            if (metiéndose)
            {
                if (!_guardoElPuesto) { _guardoElPuesto = true; _puestoAlEntrar = NPC.Center; }
                NPC.Center = Vector2.Lerp(_puestoAlEntrar, dios.Center, entra * entra);
                NPC.velocity = Vector2.Zero;
                return;
            }
            _guardoElPuesto = false;

            // NACE: sale del cuerpo del dios y crece hasta su puesto
            if (nacio < 1f)
            {
                NPC.Center = Vector2.Lerp(dios.Center, puesto, Suave(nacio));
                NPC.velocity = Vector2.Zero;
            }
            else
            {
                MoverseHacia(puesto, presa);
            }

            // LA ESTELA: polvo que se deshace detrás (dorado el de luz,
            // violáceo el oscuro)
            if (!Main.dedServ && Main.rand.NextBool(3))
            {
                bool oscuro = Version == VersionOscuridad;
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(50f, 50f),
                    oscuro ? DustID.PurpleTorch : DustID.GoldFlame, new Vector2(0f, -0.4f), 130,
                    oscuro ? new Color(170, 110, 235) : new Color(255, 200, 90), 0.7f);
                d.noGravity = true;
            }

            // LAS ANDANADAS: solo en la máquina que manda, ya nacido y cuando
            // el dios ya soltó al jugador
            if (Main.netMode != NetmodeID.MultiplayerClient && presa != null)
            {
                NPC.ai[1] += 1f;
                if (escena != _ultimaAndanada && LeToca(Version, escena))
                {
                    _ultimaAndanada = escena;
                    NPC.ai[1] = 0f;
                    Andanada(presa, Version == VersionLuz ? PernosDeLaLuz : PernosDelOscuro);
                }
            }
        }

        // ── EL MOVIMIENTO ────────────────────────────────────────────────

        /// <summary>Corre hacia su puesto, sin pasar de <see cref="RapidezMaxima"/>
        /// (y despacio al llegar, para no pasarse). El de luz, cerca de la
        /// presa y con camino por delante, la RODEA: va por su borde hasta
        /// quedarle a la espalda en vez de atravesarla.</summary>
        private void MoverseHacia(Vector2 puesto, Player presa)
        {
            Vector2 hacia = puesto - NPC.Center;
            float lejos = hacia.Length();
            if (lejos <= 0.5f) { NPC.velocity = Vector2.Zero; return; }
            Vector2 dir = hacia / lejos;

            if (Version == VersionLuz && presa != null && lejos > 120f)
            {
                Vector2 desdeLaPresa = NPC.Center - presa.Center;
                float deLaPresa = desdeLaPresa.Length();
                if (deLaPresa > 1f && deLaPresa < Rodeo)
                {
                    // ¿Por qué lado le queda el puesto? El sentido en que
                    // girando alrededor de la presa se topa con él.
                    Vector2 hastaElPuesto = puesto - presa.Center;
                    float cruz = desdeLaPresa.X * hastaElPuesto.Y - desdeLaPresa.Y * hastaElPuesto.X;
                    Vector2 porElBorde = new Vector2(-desdeLaPresa.Y, desdeLaPresa.X) / deLaPresa * (cruz >= 0f ? 1f : -1f);
                    dir = Vector2.Normalize(Vector2.Lerp(dir, porElBorde, 0.85f));
                }
            }

            float paso = MathHelper.Clamp(lejos * 0.12f + 1.5f, 0f, RapidezMaxima);
            NPC.Center += dir * paso;
            NPC.velocity = Vector2.Zero;
        }

        /// <summary>La presa del dios: la suya si vive; si no, el jugador vivo
        /// más cercano al dios dentro del alcance del aro.</summary>
        private static Player PresaDe(NPC dios)
        {
            if (dios.target >= 0 && dios.target < Main.maxPlayers)
            {
                Player suya = Main.player[dios.target];
                if (suya != null && suya.active && !suya.dead) return suya;
            }
            Player mejor = null;
            float mejorDistancia = global::AethonMod.Content.Players.JugadorPresoDelDefinitivo.AlcanceDelAro;
            for (int j = 0; j < Main.maxPlayers; j++)
            {
                Player p = Main.player[j];
                if (p == null || !p.active || p.dead) continue;
                float lejos = Vector2.Distance(p.Center, dios.Center);
                if (lejos < mejorDistancia) { mejorDistancia = lejos; mejor = p; }
            }
            return mejor;
        }

        // ── LAS CUENTAS PURAS (las lee también el arnés) ──────────────────

        /// <summary>Lo suavizado de 0 a 1 (la curva de los fundidos de la casa).</summary>
        internal static float Suave(float x) => x * x * (3f - 2f * x);

        /// <summary>EL RELOJ DE LA ESCENA: los ticks que han pasado desde que
        /// arrancó la cinemática del dios (−1 si el dios no está en ella). Es
        /// la misma cuenta en todas las máquinas.</summary>
        internal static int EscenaEn(byte fase, int reloj)
        {
            if (reloj < 0) return -1;
            int antes = 0;
            for (int i = 0; i < AethonSellado.FasesDelDefinitivo.Length; i++)
            {
                byte una = AethonSellado.FasesDelDefinitivo[i];
                if (una == fase) return antes + reloj;
                antes += AethonSellado.DuracionDeLaFaseDelDefinitivo(una);
            }
            return -1;
        }

        /// <summary>El tick de la escena en que el dios SUELTA al jugador (el
        /// final del aprisionamiento): los recuerdos no disparan antes.</summary>
        internal static int PrimeraAndanada => EscenaEn(AethonSellado.D_GRITO, AethonSellado.GRITO_SUELTA);

        /// <summary>Lo nacido que está el sol (0 → 1 durante los primeros
        /// <see cref="NaceEn"/> ticks de la escena).</summary>
        internal static float NacimientoEn(int escena)
            => MathHelper.Clamp((escena + 1f) / NaceEn, 0f, 1f);

        /// <summary>Lo metido que está el sol en el dios: 0 hasta la fase
        /// ENTRADA y 1 cuando acaba de meterse.</summary>
        internal static float EntradaEn(byte fase, int reloj)
            => fase == AethonSellado.D_ENTRADA
                ? MathHelper.Clamp(reloj / (float)AethonSellado.FINAL_ENTRADA_TRAGA, 0f, 1f)
                : 0f;

        /// <summary>El puesto del recuerdo de luz: SIEMPRE A LA ESPALDA de la
        /// presa —del lado contrario a donde mira— y algo por encima, con un
        /// vaivén despacio.</summary>
        internal static Vector2 PuestoDelPerseguidor(Vector2 centroDeLaPresa, int haciaDondeMira, int escena)
        {
            float lado = haciaDondeMira < 0 ? -1f : 1f;
            float vaiven = MathF.Sin(escena * 0.05f) * VaivenDelSol;
            return centroDeLaPresa + new Vector2(-lado * DetrasDelJugador, -46f + vaiven);
        }

        /// <summary>El puesto del recuerdo oscuro: dando vueltas alrededor
        /// del dios, una cada 300 ticks.</summary>
        internal static Vector2 PuestoDelOrbitante(Vector2 ancla, int escena)
        {
            float angulo = escena * GiroDelOrbitante;
            return ancla + new Vector2(MathF.Cos(angulo) * RadioDelOrbitaX, MathF.Sin(angulo) * RadioDelOrbitaY);
        }

        /// <summary>El puesto de este recuerdo en este tick de la escena (sin
        /// presa viva, el de luz también rodea al dios).</summary>
        internal Vector2 PuestoDe(Player presa, Vector2 ancla, int escena)
        {
            if (Version == VersionLuz && presa != null)
                return PuestoDelPerseguidor(presa.Center, presa.direction, escena);
            return PuestoDelOrbitante(ancla, escena);
        }

        /// <summary>¿A este recuerdo le toca andanada en este tick de la
        /// escena? Nunca antes de que el dios suelte al jugador.</summary>
        internal static bool LeToca(int version, int escena)
        {
            if (escena < PrimeraAndanada) return false;
            return escena % (version == VersionLuz ? CadaDeLaLuz : CadaDelOscuro) == 0;
        }

        /// <summary>El recuerdo está en su sitio para una fase y un reloj del
        /// dios dados (nació del todo y aún no se ha metido en él). El reloj
        /// −1 (el arranque de una fase) cuenta como su primer tick.</summary>
        internal static bool EnSuPuesto(byte fase, int reloj)
        {
            int lugar = AethonSellado.LugarEnLaEscena(fase);
            if (lugar < 0 || lugar > LugarDeLaEntrada) return false;
            int escena = EscenaEn(fase, Math.Max(0, reloj));
            return NacimientoEn(escena) >= 1f && EntradaEn(fase, reloj) <= 0f;
        }

        /// <summary>El puesto de la fase ENTRADA dentro de la cinemática (hasta
        /// allí viven los recuerdos).</summary>
        private static readonly int LugarDeLaEntrada = AethonSellado.LugarEnLaEscena(AethonSellado.D_ENTRADA);

        /// <summary>LOS PERNOS que persiguen a la presa: salen hacia donde
        /// está, abiertos en abanico, y la buscan (el modo que persigue del
        /// perno). Solo en la máquina que manda.</summary>
        private void Andanada(Player presa, int cuantos)
        {
            float angulo = (presa.Center - NPC.Center).ToRotation();
            float hueco = cuantos > 1 ? 0.16f : 0f;
            int daño = (int)(Math.Max(NPC.damage, _danio) * 0.8f);
            for (int i = 0; i < cuantos; i++)
            {
                float a = angulo + (i - (cuantos - 1) * 0.5f) * hueco;
                Vector2 vuela = a.ToRotationVector2() * RapidezDelPerno;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center.X, NPC.Center.Y, vuela.X, vuela.Y,
                    ModContent.ProjectileType<Projectiles.PernoDeRecuerdoProyectil>(), daño, 0f,
                    Main.myPlayer, NPC.whoAmI, presa.whoAmI, Projectiles.PernoDeRecuerdoProyectil.ModoQuePersigue);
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
            // LA DESPEDIDA (la cura del fantasma de la casa): tras apagar al
            // NPC su netUpdate ya no sirve — el aviso a los clientes va a mano.
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (Main.dedServ) return;
            bool oscuro = Version == VersionOscuridad;
            for (int i = 0; i < 6; i++)
            {
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(60f, 60f),
                    oscuro ? DustID.PurpleTorch : DustID.GoldFlame,
                    Main.rand.NextVector2Circular(2f, 2f), 120,
                    oscuro ? new Color(180, 120, 240) : new Color(255, 210, 120), 0.8f);
                d.noGravity = true;
            }
        }

        public override void OnKill()
        {
            // Lo MATARON durante la cinematografía: el dios lo siente (el
            // duelo espera a que el definitivo acabe). Desvanecerse dentro
            // del dios no pasa por aquí.
            AethonSellado.AvisarPerdidaDelRecuerdo((int)NPC.ai[0], NPC.whoAmI);
        }

        public override bool CheckActive() { return false; }
    }
}
