using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  EL GRIMORIO DORMIDO (v6.50.117 — LA CAÍDA).
    //
    // LA LETRA DEL USUARIO: «el grimorio cae y queda FLOTANDO DORMIDO con
    // emoji de sueño (como los NPC de Terraria dormidos — dibuja "Z z z"
    // ascendiendo)», «al TOMARLO sale una VENTANA DE DIÁLOGO como la de
    // los NPC donde el grimorio habla por primera vez y deja claro que
    // hablará con los PENSAMIENTOS del jugador (esos serán los diálogos
    // flotantes que ya tiene el mod — LibreriaDeEcos)».
    //
    // EL TRUCO TÉCNICO: townNPC = true (la ventana vanilla de diálogo lo
    // exige) PERO CanTownNPCSpawn => false (vanilla JAMÁS lo auto-spawnea
    // — solo lo engendra LaCaidaSistema en el cráter de su cometa) y
    // aiStyle = -1 (IA propia: FLOTA con bobbing, no camina, no pide
    // casa). Intocable: su cita es con UNA mano, no con espadas.
    //
    // v6.51.0 — EL DESTINATARIO viaja en npc.ai[1] (el índice — se
    // refresca al reconectar) y en LA PENDIENTE del mundo (el nombre):
    // GivenName YA NO SE ESCRIBE NUNCA (la letra: al pasar el cursor el
    // libro debe decir «El Grimorio Dormido», no el nombre del jugador —
    // vanilla muestra GivenName si no está vacío: lo dejamos vacío para
    // siempre y el rótulo cae al nombre localizado del NPC).
    // v6.241 — precisión: ai[1] NO lo refresca la IA de este libro (su
    // AI no toca ai[1]); lo refresca el reconciliador de
    // LaCaidaSistema (ReconciliarPendientes) cuando el destinatario
    // vuelve a conectarse.
    //
    // v6.50.122 — LA DEVORACIÓN DEL DOBLE (la letra: «el grimorio siempre
    // cae, pero si tienes uno en el inventario, el del inventario hace
    // lo mismo que le hace a los jefes en la primera muerte, se lo come
    // y lo devora como si fuera un jefe»): si el destinatario ya carga
    // un Grimorio del Eterno y SE ACERCA (~420 px), el libro del
    // inventario despierta — SELLOS RÚNICOS + LA SOMBRA DE LA PÁGINA se
    // lo comen (CaidaDevoradaProyectil, el cine). El reloj del festín
    // viaja en ai[2]: todas las pantallas ven temblar al devorado; la
    // AUTORIDAD cierra a los 200 t (LaCaidaSistema.DevorarLibroCaido:
    // marca el alma, apaga la pendiente y el Eterno dice su línea por
    // los PENSAMIENTOS — EcoRed).
    // ======================================================================
    public class GrimorioDormido : ModNPC
    {
        /// <summary>El color del sueño (las ZZZ).</summary>
        private static readonly Color TinteSueño = new(200, 170, 255);

        /// <summary>La altura de la "Z" de la fuente (cacheada UNA vez — la casa no mide en render).</summary>
        private static float _altoZ = -1f;

        // v6.50.124 — LA LETRA: «el grimorio de la caída debe tener el
        // ojo cerrado»: el Nervioso (el libro con el ojo ABIERTO) se
        // cambia por su hermano _Cerrado — el mismo cuerpo, el párpado
        // bajado: DORMIDO de verdad (las Zzz y la luz violeta del sueño
        // siguen intactas — el libro sueña a ojos cerrados).
        public override string Texture => "AethonModPrueba/Content/Weapons/GrimorioHambriento_Cerrado";

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;
            // El DisplayName vive en la localización (NPCs.GrimorioDormido).
            // v6.50.127 — LA LETRA: «el botón de felicidad en el grimorio
            // del eterno es inútil». El botón «Felicidad» de la ventana de
            // diálogo lo dibuja vanilla SIEMPRE que el NPC trae
            // HappinessReport (ShopHelper.ProcessMood — descompilado)… y
            // para un libro DORMIDO el humor es un disparate. El apagón
            // existe y es de fábrica: NoTownNPCHappiness →
            // IsNotReallyTownNPC → ProcessMood retorna con el reporte EN
            // BLANCO → el bloque del botón (que solo se dibuja si
            // HappinessReport != "") se lo salta entero. Una línea, el
            // mecanismo exacto de vanilla (el mismo del mercader
            // esqueleto y las mascotas de pueblo).
            NPCID.Sets.NoTownNPCHappiness[Type] = true;

            // v6.51.1 — EL CENTRADO DE VERDAD (la letra: «no está
            // centrado en su casilla en ninguna de las dos»): la .51.0
            // FORZABA la posición del retrato a (0,0) — el ORIGEN de la
            // caja, no el centro — y eso lo descuadraba TODO. La cura:
            // SIN overrides de posición ni escala — el centrado de
            // vanilla es el correcto; solo se apaga la DERIVA flotante
            // (Velocity 0: posado quieto en ambas casillas).
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,
                new NPCID.Sets.NPCBestiaryDrawModifiers()
                {
                    Velocity = 0f,
                });
        }

        public override void SetDefaults()
        {
            NPC.width = 30;                 // el cuerpo del Nervioso (la textura del Eterno)
            NPC.height = 42;
            // v6.51.0 — EL BESTIARIO DE LA LETRA: «tiene 3 estrellas de 5,
            // el grimorio es algo súper raro, creo que NI 5 ESTRELLAS SON
            // SUFICIENTES para marcar su rareza» — sus stats cuentan una
            // criatura QUE NO DEBE DESPERTARSE (la escala de las estrellas
            // nace de la vida/daño/defensa: 40.000 de vida lo ponen MÁS
            // ALLÁ del Señor de la Luna; sigue sin hacer daño: DUERME).
            NPC.lifeMax = 150000;
            NPC.damage = 0;                 // no hace daño: está DORMIDO
            NPC.defense = 120;
            NPC.dontTakeDamage = true;      // intocable — ni el héroe más tonto
            NPC.knockBackResist = 0f;
            NPC.townNPC = true;             // LA VENTANA DE DIÁLOGO VANILLA
            NPC.aiStyle = -1;               // IA propia (flota, no camina)
            NPC.noGravity = true;
            NPC.noTileCollide = true;       // flota sobre su cráter
            NPC.npcSlots = 0.01f;           // no ocupa la población del mundo
            NPC.netAlways = true;           // su cita es de todos los cables
            NPC.value = 0;                  // no es una presa
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;

            // El libro NO busca casa: su cráter es su hogar (fuera del
            // sistema de housing de vanilla — TownNPCStayingHomeless).
            TownNPCStayingHomeless = true;
        }

        /// <summary>Vanilla JAMÁS lo engendra — solo LaCaidaSistema (y su lista persistente).</summary>
        public override bool CanTownNPCSpawn(int numTownNPCs) => false;

        /// <summary>v6.50.126 — LA INTIMIDAD DEL PACTO (la letra: «en el
        /// lugar de caída estarán todos los grimorios y cada jugador solo
        /// podrá ver SU PROPIO grimorio, no el del resto»): en MP, la
        /// ventana de diálogo (y su burbuja, y el nombre al pasar el
        /// mouse) solo existe para el destinatario — los demás libros
        /// duermen INVISIBLES e inalcanzables en sus cráters. En SP el
        /// libro siempre es tuyo (la ranura del diálogo nunca se cierra).
        /// La revalidación de fondo sigue viva: GetChat/OnChatButtonClicked
        /// ya ignoraban al intruso desde la .117 — esto solo apaga la
        /// puerta de vanilla (CanChat) para que ni la burbuja asome.</summary>
        public override bool CanChat()
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) return true;
            Player yo = Main.LocalPlayer;
            return yo != null && EsDestinatario(yo);
        }

        /// <summary>El libro ESPERA (CheckActive false: ni noche ni distancia lo despide).</summary>
        public override bool CheckActive() => false;

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            // v6.51.2 — LA CIRUGÍA DEL CATÁLOGO (las DOS curas del
            // playtest: «el número 42 aparece» y «sigue teniendo una
            // rareza de 4 de 5 estrellas, no las 10 estrellas que pedí»
            // — investigado al IL de tModLoader 2026.08.3.0):
            //
            //  · EL NÚMERO: lo dibuja UIBestiaryEntryButton leyendo el
            //    ÚNICO elemento NPCNetIdBestiaryInfoElement (su
            //    BestiaryDisplayIndex = el ID de orden del catálogo).
            //    REMOVE ALL: la tarjeta NACE sin número — y de propina
            //    ordena al FINAL del sort por número («el último»).
            //    (El intento v6.51.1 de escribir NpcBestiarySortingId
            //    era código muerto: ModContent.SetupBestiary RECONSTRUYE
            //    el diccionario DESPUÉS de PostSetupContent.)
            //  · LAS ESTRELLAS AMARILLAS: NO las dibuja la tarjeta —
            //    son el NPCPortraitInfoElement de la FICHA, alimentado
            //    por ContentSamples.NpcBestiaryRarityStars (la fórmula
            //    clamp(5): con 150.000 de vida el grimorio da 4). Se
            //    SUSTITUYE por un retrato SIN estrellas (ctor null: el
            //    elemento ni dibuja el contenedor) y las DIEZ NEGRAS
            //    viven en SU elemento, ahora en la MISMA categoría del
            //    retrato (UIBestiaryEntryInfoPage.BestiaryInfoCategory
            //    .Portrait — antes caían en Misc, al fondo de la ficha).
            bestiaryEntry.Info.RemoveAll(e => e is NPCNetIdBestiaryInfoElement);
            int idxRetrato = bestiaryEntry.Info.FindIndex(e => e is NPCPortraitInfoElement);
            if (idxRetrato >= 0)
                bestiaryEntry.Info[idxRetrato] = new NPCPortraitInfoElement(null);

            // v6.51.0 — EL RÓTULO DE SIEMPRE: ∞ · ????? (FUERA DEL
            // CATÁLOGO), el sabor del libro y su rareza IMPOSIBLE.
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                // (v6.51.9 — LA ETIQUETA ✦ LEGENDARIO SUPREMO ✦ MURIÓ de
                // la ficha: la letra — «entonces ya puedes quitar el
                // legendario supremo en el bestiario» — porque AHORA el
                // rótulo vive EN EL NOMBRE DEL ARMA: la etiqueta de la
                // escalera (Legendario Supremo, nivel 95+) con su traje
                // morado-negro y sus destellos — GrimorioEterno +
                // NombreEternoGlobalItem. La ficha queda con sus DIEZ
                // ESTRELLAS NEGRAS de siempre.)
                // v6.51.1 — LAS DIEZ ESTRELLAS NEGRAS (la letra: «10
                // estrellas negras brillantes y titilantes» — ahora en
                // la categoría PORTRAIT: donde estaban las amarillas).
                new global::AethonModPrueba.Content.Bestiary.ElementoDeInformacionDeEstrellasNegras(),
                new FlavorTextBestiaryInfoElement("Mods.AethonModPrueba.NPCs.GrimorioDormido.Numero"),
                new FlavorTextBestiaryInfoElement("Mods.AethonModPrueba.NPCs.GrimorioDormido.Bestiario"),
            });
            // v6.193 (T8) — EL FONDO DEL MUNDO INTERIOR (la letra: para TODOS los monstruos y NPC del mod)
            global::AethonModPrueba.Content.Bestiary.FondoBestiarioInterior.PonerEn(bestiaryEntry);
        }

        // ================================================================
        //  LA IA — flota dormido (bobbing ±6 px, rotación sutil, cero pasos)
        // ================================================================
        public override void AI()
        {
            // === EL PRIMER TICK: las anclas del bobbing ===
            if (NPC.localAI[0] == 0f)
            {
                NPC.localAI[0] = 1f;
                NPC.localAI[1] = NPC.position.Y; // la altura base (donde cayó)
                NPC.localAI[2] = NPC.position.X; // v6.50.122 — la X base (el temblor del devorado)
                NPC.ai[0] = 0f;                  // el reloj compartido del bobbing
                NPC.netUpdate = true;
            }

            // === v6.50.122 — LA DEVORACIÓN DEL DOBLE: cuando su
            //     DESTINATARIO con un Grimorio del Eterno encima se acerca
            //     (~420 px — justo antes del alcance de la charla), el
            //     libro del inventario despierta y se lo COME. La
            //     AUTORIDAD decide (SP/host/server); el reloj del festín
            //     (ai[2]) viaja en el SyncNPC para que todas las pantallas
            //     vean temblar al devorado. ===
            if (NPC.ai[2] <= 0f && Main.netMode != NetmodeID.MultiplayerClient &&
                NPC.ai[0] % 30f == 0f)
            {
                Player hambriento = DestinatarioVivo();
                if (hambriento != null && !hambriento.dead &&
                    Vector2.DistanceSquared(hambriento.Center, NPC.Center) < 420f * 420f &&
                    LaCaidaSistema.TieneGrimorio(hambriento))
                {
                    NPC.ai[2] = 1f;              // el reloj del festín ARRANCA
                    NPC.netUpdate = true;
                    // LA PELÍCULA (netImportant: viaja sola a todas las pantallas)
                    if (Main.projectile.Length > 0)
                    {
                        int pr = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                            NPC.Center, Vector2.Zero,
                            ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Sombras.CaidaDevoradaProyectil>(),
                            0, 0f, Main.myPlayer, NPC.whoAmI, hambriento.whoAmI);
                        if (pr >= 0 && pr < Main.projectile.Length)
                            Main.projectile[pr].timeLeft = 260;
                    }
                }
            }

            // === EL RELOJ DEL SUEÑO (ai[0]: compartido con el cable) ===
            NPC.ai[0] += 1f;

            NPC.velocity = Vector2.Zero;

            if (NPC.ai[2] <= 0f)
            {
                // v6.241 — EL RELOJ DA LA VUELTA: ai[0] es un float, y a
                // los 2^24 ticks (16 777 216 — unas 77 horas de mundo
                // cargado; el libro guarda sus ai con el mundo) ya no puede
                // sumar 1: el reloj se congelaba, el balanceo se paraba y
                // el pulso de la devoración del doble dejaba de disparar.
                // Mientras duerme, el reloj vuelve a 0 cada 20 944 ticks:
                // casi un múltiplo exacto de las dos fases del muelle
                // (100,0002 vueltas del balanceo, 70,0002 de la rotación —
                // el salto al dar la vuelta es de menos de 0,05 px). Los
                // pulsos % 15, % 30 y % 45 NO caen exactos en 20 944: una
                // vez por vuelta el siguiente pulso se adelanta hasta 44
                // ticks (solo el netUpdate y el chequeo de cercanía del
                // festín — invisible; volver a 0 en un múltiplo de 90
                // saltaría el balanceo unos 4 px). Durante el festín
                // (ai[2] > 0) el reloj no se toca.
                if (NPC.ai[0] >= 20944f) NPC.ai[0] %= 20944f;

                // === EL BOBBING: Y ±6 px (sin(t·0.03)) — flota, no camina ===
                NPC.position.Y = NPC.localAI[1] + MathF.Sin(NPC.ai[0] * 0.03f) * 6f;

                // === LA ROTACIÓN SUTIL: se mece como un péndulo perezoso ===
                NPC.rotation = MathF.Sin(NPC.ai[0] * 0.021f) * 0.06f;

                // === LA LUZ VIOLETA DEL SUEÑO (se ve en la noche del cráter) ===
                Lighting.AddLight(NPC.Center, 0.32f, 0.24f, 0.50f);

                // === LA RESPIRACIÓN DEL CABLE (posición por el cable, suave) ===
                if (NPC.ai[0] % 45f == 0f) NPC.netUpdate = true;
            }
            else
            {
                // === v6.50.122 — EL DEVORADO: el reloj del festín corre en
                //     TODAS las máquinas y el libro TIEMBLA cada vez más
                //     desesperado mientras se lo comen — determinista
                //     (senos del reloj, jamás Main.rand: todas las
                //     pantallas ven EL MISMO espasmo). ===
                NPC.ai[2] += 1f;
                float f = MathHelper.Clamp(NPC.ai[2] / 200f, 0f, 1f);
                float temblor = 0.8f + 2.6f * f;
                NPC.position.X = NPC.localAI[2]
                    + MathF.Sin(NPC.ai[2] * 1.7f) * temblor
                    + MathF.Sin(NPC.ai[2] * 3.1f) * temblor * 0.4f;
                NPC.position.Y = NPC.localAI[1] + MathF.Sin(NPC.ai[2] * 2.3f) * temblor * 0.5f;
                NPC.rotation = MathF.Sin(NPC.ai[2] * 0.35f) * 0.10f * f;

                // LA LUZ SE LE MUERE mientras lo comen (la vida se le va
                // por la boca de la sombra).
                Lighting.AddLight(NPC.Center, 0.32f * (1f - f), 0.24f * (1f - f), 0.50f * (1f - f * 0.7f));

                // LA AUTORIDAD CIERRA EL CUENTO a los 200 t (la película
                // llega a su TRAGO y el Eterno se traga al doble).
                if (Main.netMode != NetmodeID.MultiplayerClient && NPC.ai[2] >= 200f)
                    LaCaidaSistema.DevorarLibroCaido(NPC, DestinatarioVivo());

                // v6.50.128 — LA DESPEDIDA DEL DIALOGO: si el jugador local
                // estaba HABLANDO con el libro cuando terminó el festín, la
                // ventana se cierra suave (el libro ya no está — sin el
                // crash del npc[-1]: la misma cura diferida de la toma).
                if (NPC.ai[2] >= 200f && Main.LocalPlayer != null &&
                    Main.LocalPlayer.talkNPC == NPC.whoAmI)
                    CerrarVentana();

                // LA RESPIRACIÓN DEL CABLE (el temblor también viaja).
                if (NPC.ai[0] % 15f == 0f) NPC.netUpdate = true;
            }
        }

        // ================================================================
        //  EL DIÁLOGO — la ventana vanilla habla
        // ================================================================

        /// <summary>v6.51.0 — ¿El jugador local es el destinatario de
        /// ESTE libro? (SIN GivenName: el índice de ai[1] — que viaja en
        /// el SyncNPC y refresca el reconciliador — y de respaldo la
        /// pregunta a LA CAÍDA, que consulta la pendiente del mundo).</summary>
        private bool EsDestinatario(Player p)
        {
            if (p == null) return false;
            // EL ÍNDICE (vivo en todas las máquinas por el cable).
            if ((int)NPC.ai[1] == p.whoAmI && p.active)
            {
                // v6.241 — EN LA AUTORIDAD EL ÍNDICE SE CONFIRMA: la ranura
                // es un asiento y, al irse su dueño, la ocupa otro jugador.
                // Si junto al libro viven pendientes que no lo nombran, el
                // índice ya no es suyo.
                if (IndiceVigente(p)) return true;
                if (Main.netMode != NetmodeID.MultiplayerClient) return false;
            }
            // EL RESPALDO (la pendiente del mundo — en la AUTORIDAD).
            return Systems.LaCaidaSistema.EsElDestinatario(NPC, p);
        }

        /// <summary>v6.241 — ¿El jugador figura POR NOMBRE en una pendiente
        /// de la caída que vive junto a este libro? La ventana es el radar
        /// del reconciliador (±96/±140 px alrededor del centro del libro:
        /// la medida con la que LaCaidaSistema empareja una pendiente con
        /// su libro). No vale la ventana de ±64/±80 del respaldo de
        /// DestinatarioVivo: el libro de una llegada reciente flota a
        /// 130 px del punto de su pendiente y quedaría fuera.
        /// <paramref name="hayPendiente"/> dice si hay alguna pendiente
        /// junto al libro (sin ninguna — mundos antiguos — nada confirma
        /// ni desmiente al índice).</summary>
        private bool PendienteALaVista(Player p, out bool hayPendiente)
        {
            hayPendiente = false;
            try
            {
                var sys = ModContent.GetInstance<Systems.LaCaidaSistema>();
                if (sys == null) return false;
                foreach (var c in sys.CaidasPendientes)
                {
                    if (c == null || string.IsNullOrEmpty(c.Jugador)) continue;
                    if (System.Math.Abs(c.X - NPC.Center.X) > 96f ||
                        System.Math.Abs(c.Y - NPC.Center.Y) > 140f) continue;
                    hayPendiente = true;
                    if (p != null && c.Jugador == p.name) return true;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioDormido", exRegistro); }
            return false;
        }

        /// <summary>v6.241 — ¿La ranura de ai[1] sigue siendo del jugador que
        /// la ocupa? En un cliente solo existe el índice del cable (la
        /// lista de pendientes vive en la autoridad): ahí siempre es
        /// vigente. En la autoridad, sí si el jugador figura por nombre en
        /// una pendiente junto al libro, o si no hay ninguna junto al
        /// libro; no, si las pendientes que viven junto al libro nombran a
        /// otros jugadores.</summary>
        private bool IndiceVigente(Player p)
        {
            if (PendienteALaVista(p, out bool hayPendiente)) return true;
            return !hayPendiente;
        }

        /// <summary>El destinatario VIVO de este libro (el índice de
        /// ai[1] primero — el cable lo trae fresco, y en la autoridad se
        /// confirma contra las pendientes que viven junto al libro; el
        /// respaldo pregunta a LA CAÍDA por la pendiente).</summary>
        private Player DestinatarioVivo()
        {
            int idx = (int)NPC.ai[1];
            if (idx >= 0 && idx < Main.maxPlayers &&
                Main.player[idx] != null && Main.player[idx].active &&
                !string.IsNullOrEmpty(Main.player[idx].name) &&
                IndiceVigente(Main.player[idx]))   // v6.241 — la ranura puede ser ya de otro
                return Main.player[idx];
            // EL RESPALDO: el nombre de la pendiente (solo AUTORIDAD).
            try
            {
                var sys = ModContent.GetInstance<Systems.LaCaidaSistema>();
                if (sys != null)
                {
                    foreach (var c in sys.CaidasPendientes)
                    {
                        if (c == null || string.IsNullOrEmpty(c.Jugador)) continue;
                        if (System.Math.Abs(c.X - NPC.Center.X) > 64f ||
                            System.Math.Abs(c.Y - NPC.Center.Y) > 80f) continue;
                        for (int i = 0; i < Main.maxPlayers; i++)
                        {
                            Player p = Main.player[i];
                            if (p != null && p.active && p.name == c.Jugador)
                                return p;
                        }
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioDormido", exRegistro); }
            return null;
        }

        public override string GetChat()
        {
            Player yo = Main.LocalPlayer;

            // OTRO JUGADOR: el libro ni despierta del todo.
            if (!EsDestinatario(yo))
                return Language.GetTextValue("Mods.AethonModPrueba.Caida.OtroJugador");

            // v6.50.122 — LO ESTÁN DEVORANDO: el Eterno del inventario se
            // lo está comiendo — ya no puede hablar (el festín corre).
            if (NPC.ai[2] > 0f)
                return Language.GetTextValue("Mods.AethonModPrueba.Caida.Devorandose");

            // DESTINATARIO CON GRIMORIO YA: una sola alma, un solo libro.
            // (El caso raro: charló ANTES del pulso de los 30 t del
            // gatillo — al siguiente tick el Eterno lo devora igual.)
            if (LaCaidaSistema.TieneGrimorio(yo))
                return Language.GetTextValue("Mods.AethonModPrueba.Caida.YaTienes");

            // v6.50.127 — LA LISTA EXCLUSIVA DEL DORMIDO (la letra:
            // «mejorar el dialogo del grimorio eterno cuando este
            // dormido y solo debe decir una lista de dialogos exclusiva
            // de esa ocasion, no deben tener nada que ver con otros
            // dialogos»). LA PRIMERA VEZ es la PRESENTACIÓN de siempre
            // (habla por primera vez — el pacto de la .117); la marca
            // viaja en ai[3] con el cable (netAlways: todas las
            // pantallas y la próxima sesión la conocen). DESPUÉS: SOLO
            // el sueño — Caida.Dormido1..8, un repertorio que no se
            // cruza con NINGÚN otro diálogo del mod (ni la voz morada
            // del Eterno despierto, ni los chismes del pueblo, ni los
            // reclamos): puro libro soñando en su cráter.
            if (NPC.ai[3] <= 0f)
            {
                NPC.ai[3] = 1f;
                if (Main.netMode != NetmodeID.MultiplayerClient) NPC.netUpdate = true;
                // v6.243 — EL CLIENTE AVISA A LA AUTORIDAD (hallazgo D11):
                // la marca ai[3] la fija el servidor y su SyncNPC la
                // reparte — sin este aviso, la réplica local se borraba
                // en la siguiente sincronización y el libro se presentaba
                // dos veces.
                else global::AethonModPrueba.Content.Systems.EcoRed.PedirMarcarPresentacion(NPC.whoAmI);
                return Language.GetTextValue("Mods.AethonModPrueba.Caida.Presentacion");
            }
            return Language.GetTextValue(
                $"Mods.AethonModPrueba.Caida.Dormido{1 + Main.rand.Next(8)}");
        }

        public override void SetChatButtons(ref string button, ref string button2)
        {
            button = "";
            button2 = "";
            Player yo = Main.LocalPlayer;

            // EL BOTÓN SOLO PARA LA MANO CORRECTA (y sin libro ya — y sin
            // festín en curso: mientras lo devoran no hay nada que tomar).
            if (EsDestinatario(yo) && NPC.ai[2] <= 0f && !LaCaidaSistema.TieneGrimorio(yo))
                button = Language.GetTextValue("Mods.AethonModPrueba.Caida.BotonTomar");
        }

        public override void OnChatButtonClicked(bool firstButton, ref string shopName)
        {
            if (!firstButton) return;
            Player yo = Main.LocalPlayer;
            if (yo == null) return;

            // LA REVALIDACIÓN DEL CLIC (destinatario + sin libro — el
            // resto lo revalida la AUTORIDAD en TomarElLibro).
            if (!EsDestinatario(yo) || LaCaidaSistema.TieneGrimorio(yo)) return;

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                // MP: la mano se EXTIENDE por el cable — el libro, el ítem
                // y la marca nacen del server (la dádiva regresa al clic).
                EcoRed.PedirTomarCaida();
                CerrarVentana();
                return;
            }

            // SP / HOST: la AUTORIDAD está aquí mismo.
            LaCaidaSistema.TomarElLibro(NPC, yo);
            CerrarVentana();
        }

        /// <summary>v6.50.128 — Cierra la ventana de diálogo SIN el
        /// crash del client.log (la letra: «parece que hubo un error al
        /// agarrar el grimorio del crater»): el clic del botón corre
        /// DENTRO del dibujado del diálogo de vanilla (GUIChatDrawInner)
        /// y la línea SIGUIENTE al OnChatButtonClicked lee
        /// npc[LocalPlayer.talkNPC].type — si cerramos AQUÍ MISMO, vanilla
        /// lee Main.npc[-1] y estalla IndexOutOfRangeException (la
        /// «Excepción silenciosa» del log). LA CURA: el texto se apaga YA
        /// (la caja desaparece este mismo frame — GUIChatDraw solo dibuja
        /// si npcChatText != "") pero talkNPC se cierra EN EL PRÓXIMO
        /// TICK, cuando GUIChatDrawInner ya terminó (QueueMainThreadAction
        /// — la cola de acciones del hilo principal de tML).</summary>
        private static void CerrarVentana()
        {
            try
            {
                Main.npcChatText = "";
                Main.QueueMainThreadAction(() =>
                {
                    try { Main.player[Main.myPlayer].SetTalkNPC(-1, true); }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioDormido", exRegistro); }
                });
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioDormido", exRegistro); }
        }

        // ================================================================
        //  EL DIBUJO — bruma morada + ZZZ + el libro violeta
        // ================================================================
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos,
            Color drawColor)
        {
            if (Main.dedServ) return false;

            // === v6.51.3 — EL DUMMY DEL BESTIARIO (la letra: «el grimorio
            //     sigue sin estar centrado en su casilla» + «al aparecer
            //     todavia aparecen ovalados junto a la bruma» —
            //     investigado al IL: la casilla y el retrato del catálogo
            //     dibujan al NPC vía UnlockableNPCEntryIcon →
            //     Main.DrawNPCDirect → ESTE PreDraw — es decir, el bestiario
            //     también corría LA BRUMA (LibreriaDeSombras.Bruma mide con
            //     Main.screenPosition del MUNDO: en el menú cae donde quiere
            //     — el «óvalo junto a la bruma» de la casilla) y las ZZZ
            //     clipeadas. LA CURA: en el bestiario el libro posa
            //     LIMPIO — SOLO el cuerpo, CENTRADO en su casilla (vanilla
            //     centra a los noGravity en el centro exacto de la caja —
            //     UpdatePosition del IL), con su tinte violeta de siempre y
            //     SIN bruma, SIN ZZZ, SIN el lote propio: ni un óvalo). ===
            if (NPC.IsABestiaryIconDummy)
            {
                try
                {
                    Texture2D texBestiario = Terraria.GameContent.TextureAssets.Npc[Type].Value;
                    if (texBestiario != null)
                    {
                        Color colorBestiario = Color.Lerp(drawColor,
                            new Color(205, 175, 255), 0.5f);
                        spriteBatch.Draw(texBestiario, NPC.Center - screenPos, null,
                            colorBestiario, 0f, texBestiario.Size() * 0.5f, 1f,
                            SpriteEffects.None, 0f);
                    }
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioDormido", exRegistro); }
                return false;
            }

            // === v6.50.126 — LA INTIMIDAD DEL PACTO (la letra: «en el lugar
            //     de caída estarán todos los grimorios y cada jugador solo
            //     podrá ver SU PROPIO grimorio, no el del resto»): en MP,
            //     el libro de OTRO destinatario NO SE DIBUJA — ni su bruma,
            //     ni sus Zzz, ni su cuerpo: el cráter del otro queda como
            //     el cielo lo dejó (y SIN ícono en el minimapa: el libro
            //     no tiene textura de cabeza, el mapa nunca lo supo). En
            //     SP el libro siempre es tuyo. ===
            if (Main.netMode == NetmodeID.MultiplayerClient && !EsDestinatario(Main.LocalPlayer))
                return false;

            // === 1. LA BRUMA MORADA (EfectoDeBruma — la misma llamada de los
            //     jefes: la niebla fría del cráter lo abraza) ===
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                LibreriaDeSombras.Bruma(NPC.Center, 46f, 0.25f,
                    Main.GlobalTimeWrappedHourly, NPC.whoAmI * 31 + 7);
            }
            catch { VFXCore.CerrarLoteSiAbierto(); }
            VFXCore.ReabrirLoteVanilla();

            // === 2. LAS "Z z z" (el sueño de los NPC de vanilla — tres Z
            //     ascendentes, crecientes, con alpha pulsante). v6.50.122 —
            //     SIN ZZZ MIENTRAS LO DEVORAN: al comérselo se le muere el
            //     sueño (solo le queda el espasmo del cuerpo). ===
            if (NPC.ai[2] <= 0f)
            {
                try { DibujarZzz(spriteBatch, screenPos); }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioDormido", exRegistro); }
            }

            // === 3. EL LIBRO: se dibuja AQUÍ (violeta SIEMPRE — el aura
            //     del sueño no se apaga con la luz del mundo) ===
            try
            {
                Texture2D tex = Terraria.GameContent.TextureAssets.Npc[Type].Value;
                Color color = Color.Lerp(drawColor, new Color(205, 175, 255), 0.5f);
                // v6.50.122 — EL DEVORADO SE APAGA: mientras se lo comen,
                // el doble pierde cuerpo (la vida se le va por la boca).
                float fDev = MathHelper.Clamp(NPC.ai[2] / 200f, 0f, 1f);
                color *= 1f - 0.45f * fDev;
                spriteBatch.Draw(tex, NPC.Center - screenPos, null, color,
                    NPC.rotation, tex.Size() * 0.5f, 1f, SpriteEffects.None, 0f);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioDormido", exRegistro); }

            return false; // el libro SE dibuja solo (con su aura)
        }

        /// <summary>Las tres Z del sueño: tamaños 12/16/20, offsets (18,−30)/(26,−46)/(34,−62), flotando con el bobbing.</summary>
        private void DibujarZzz(SpriteBatch sb, Vector2 screenPos)
        {
            // La fuente del sueño (la de los rótulos de la UI de vanilla).
            DynamicSpriteFont fuente = Terraria.GameContent.FontAssets.MouseText.Value;
            if (fuente == null) return;

            // LA MEDIDA, UNA SOLA VEZ (la regla de la casa: cero
            // MeasureString por frame).
            if (_altoZ <= 0f)
            {
                _altoZ = fuente.MeasureString("Z").Y;
                if (_altoZ <= 0f) return;
            }

            float t = Main.GlobalTimeWrappedHourly;
            Vector2 basePos = NPC.Top - screenPos + new Vector2(6f, -4f);

            for (int i = 0; i < 3; i++)
            {
                // EL CICLO ASCENDENTE (cada Z sube y se disuelve, corrida
                // de la anterior — la procesión del sueño).
                float ciclo = (t * 0.42f + i * 0.334f) % 1f;

                float tamaño = 12f + i * 4f;                        // 12 / 16 / 20
                Vector2 off = new Vector2(18f + i * 8f, -30f - i * 16f) // (18,−30) (26,−46) (34,−62)
                    + new Vector2(MathF.Sin(t * 1.3f + i) * 2.5f, -16f * ciclo);
                float pulso = 0.72f + 0.28f * MathF.Sin(t * 2.6f + i * 2.1f);
                byte alfa = (byte)(235f * (1f - ciclo) * pulso);

                sb.DrawString(fuente, "Z", basePos + off,
                    new Color(TinteSueño.R, TinteSueño.G, TinteSueño.B, alfa),
                    0f, Vector2.Zero, tamaño / _altoZ, SpriteEffects.None, 0f);
            }
        }
    }
}
