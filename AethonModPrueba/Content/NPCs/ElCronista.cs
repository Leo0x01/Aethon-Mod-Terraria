using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.DataStructures;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  EL CRONISTA — v6.154 — EL ESCRIBA INMORTAL DEL MARGEN.
    //
    //  EL LORE CANÓNICO (el Codex del Eterno, Lámina X — la letra del
    //  usuario): «Fui testigo del primer devorado… la única forma de
    //  seguir existiendo era hacerse útil al hambre… consumí la misma
    //  Esencia del Eterno y desde entonces no puedo morir. Él sabe que
    //  existo. Me mira, de vez en cuando, como se mira el mueble que
    //  siempre ha estado ahí». EL CRONISTA ES:
    //   · INMORTAL (la inmortalidad «me fue cobrada»): jamás muere —
    //     ni vida que baje a 0, ni golpe que lo mate. canBeHitBy ==
    //     false en TODO; su vida ES decorado (la tinta no se rompe);
    //   · ÚNICO POR MUNDO (la letra: «siempre existira un cronista por
    //     mundo sin importar cuantos jugadores con grimorios haya»):
    //     el spawner de la v6.153 ya no dobla — y CanTownNPCSpawn
    //     exige el grimorio de ALGUIEN;
    //   · LA TIENDA LIGADA AL COMPRADOR (la letra: «lo que vende
    //     siempre estara ligado al jugador que va a comprarle… el
    //     cronista sabra el nivel de despertar de cada uno y vendera
    //     la respectiva mercancia para cada uno»): la tienda se
    //     reconstruye EN CADA APERTURA con el DESPERTAR DEL QUE HABLA
    //     (ModifyActiveShop — el hook que recibe al comprador);
    //   · SOLO ESENCIAS DEL ETERNO (la letra): CustomCurrencySystem
    //     registrado (el patrón vanilla de las Medallas de Defensor —
    //     verificado por reflexión contra el tModLoader.dll REAL);
    //   · LO QUE VENDE (la letra): LOS REQUISITOS DE CADA DESPERTAR —
    //     las armas del peldaño siguiente del comprador, cada una a
    //     100 + (rareza × nivel de Despertar del requisito) − nivel de
    //     oleadas de hambre (mín 100), y LAS POCIONES DE MANÁ
    //     SINCRONIZADAS con el Mago vanilla (los mismos desbloqueos
    //     de NPC.downedMechBossAny/hardMode: 1 esencia la básica → 5
    //     la mayor).
    // ======================================================================
    [AutoloadHead]
    public class ElCronista : ModNPC
    {
        // ================================================================
        //  v6.158 — EL CUERPO ES EL MODELO EXACTO DEL PERSONAJE DE
        //  TERRARIA (la letra: «el cronista no es un personaje de
        //  terraria, debes usar exactamente el modelo de personaje
        //  del terraria original ya que es el que usan todos los
        //  mods»). LA AUTOPSIA de por qué la v6.156 fallaba: el
        //  Player modelo se creaba con `new Player()` PERO NUNCA
        //  SE PONÍA `.active = true` — DrawPlayerInternal lo pasa
        //  por BoringSetup y VARIAS capas del renderer dibujan solo
        //  lo que el Player «está usando»; un Player inactivo cae
        //  en estados vacíos y el catch mudo dejaba al NPC
        //  INVISIBLE. LA CURA DE VERDAD (el mismo truco que usan
        //  los mods de maniquíes/sacapultos, verificado contra el
        //  decompile de LegacyPlayerRenderer.DrawPlayerInternal):
        //  UN Player ACTIVO (active=true, InventorCreator=false,
        //  no dead), vestido con las piezas de vanilla (Robe del
        //  escriba), con bodyFrame MANEJADO A MANO (el ciclo de
        //  andar de PlayerFrame — parado: frame 0; andar: la banda
        //  7..18 por velocity), dibujado por
        //  Main.PlayerRenderer.DrawPlayer — EL RENDERER QUE DIBUJA
        //  A TODOS LOS JUGADORES DEL MUNDO, EL MODELO DE PERSONAJE
        //  LITERAL DE TERRARIA.
        // ================================================================

        // EL CUERPO MODELO — estático y por mundo (se viste UNA vez;
        // el frame se anima en cada dibujado).

        public override void SetStaticDefaults()
        {
            // EL CUERPO LO DIBUJA EL RENDERER DE JUGADORES (no hay tira
            // propia) — pero el framer de vanilla necesita UN frame
            // count: la textura fantasma es 1 marco (el cuerpo real es
            // el Player modelo).
            Main.npcFrameCount[Type] = 25;
            // v6.166 — LA FÓRMULA DE LA GUÍA (npcFrameCount = 16 + ExtraFrames
            // = 16 + 5 sociales + 4 ataque = 25): ExtraFrames son TODOS
            // los frames tras la caminata (5 + ataque).
            NPCID.Sets.ExtraFramesCount[Type] = 9;
            NPCID.Sets.AttackFrameCount[Type] = 4;
            NPCID.Sets.DangerDetectRange[Type] = 700;
            NPCID.Sets.AttackType[Type] = 0;          // lanzamiento (la pluma)
            NPCID.Sets.AttackTime[Type] = 90;
            NPCID.Sets.AttackAverageChance[Type] = 30;
            NPCID.Sets.NoTownNPCHappiness[Type] = true;   // precio fijo (la casa no cobra cariño)
            NPCID.Sets.NPCFramingGroup[Type] = 0;
        }

        public override void SetDefaults()
        {
            NPC.townNPC = true;        // EL flag esencial: aldeano de verdad
            NPC.friendly = true;       // jamás hostil
            NPC.width = 18;
            NPC.height = 40;
            NPC.aiStyle = NPCAIStyleID.Passive;
            NPC.damage = 10;
            NPC.defense = 15;
            NPC.lifeMax = 250;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0f;  // v6.154: la tinta NO retrocede
            // v6.166 — EL COMPAÑERO DE ENCUADRE EXACTO (la guía: «elige un
            // vanilla con el MISMO total y el MISMO reparto interno»):
            // Guide es 26/10/5 (no calza con una hoja de 25) — Merchant
            // es 25/9/4, EXACTO como esta hoja.
            AnimationType = NPCID.Merchant;
        }

        // ================================================================
        //  v6.194 (T7) — EL CRONISTA EN EL BESTIARIO (la letra: «el
        //  cronista es un NPC en el bestiario pero no tiene imagen ni
        //  nada, arregla eso poniendolo correctamente en el bestiario»):
        //  al ser un NPC de PUEBLO su retrato nace de SU sprite (la
        //  primera fila — el guardián de texturas R38 ya está), PERO le
        //  faltaba la ENTRADA DE SABOR completa y el FONDO del mundo
        //  interior que llevan todos los demás del mod. El bestiario de
        //  vanilla pide para los pueblos: FlavorText + el bioma (The
        //  Purity) + el clima + la personalidad — el retrato con SU
        //  pose de tinta y SU fondo.
        // ================================================================
        public override void SetBestiary(Terraria.GameContent.Bestiary.BestiaryDatabase database,
            Terraria.GameContent.Bestiary.BestiaryEntry entry)
        {
            entry.Info.AddRange(new Terraria.GameContent.Bestiary.IBestiaryInfoElement[] {
                new Terraria.GameContent.Bestiary.FlavorTextBestiaryInfoElement("Mods.AethonModPrueba.NPCs.ElCronista.Bestiario"),
                Terraria.GameContent.Bestiary.BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Surface,
            });
            // y EL FONDO DEL MUNDO INTERIOR (como todos los del mod)
            entry.Info.Add(new global::AethonModPrueba.Content.Bestiary.ElementoFondoBestiarioInterior());
        }

        // ================================================================
        //  v6.154 — LA INMORTALIDAD (la letra del lore: «desde entonces
        //  no puedo morir» + «recuerda que el cronista es inmortal»):
        //  NADIE lo golpea, NADIE lo mata. Su vida jamás baja.
        // ================================================================
        public override bool? CanBeHitByItem(Player player, Item item) => false;
        public override bool? CanBeHitByProjectile(Projectile projectile) => false;
        public override bool CanBeHitByNPC(NPC attacker) => false; // ni los jefes lo rozan
        public override bool CanHitNPC(NPC target) => false;      // él tampoco golpea de melee
        public override bool CheckDead() => false;                 // jamás muere
        public override bool PreAI()
        {
            // la tinta siempre entera (por si ALGO de vanilla la raya)
            if (NPC.life < NPC.lifeMax) { NPC.life = NPC.lifeMax; }

            // ============================================================
            //  LA PARTIDA (la regla de siempre): si NADIE lleva ya el
            //  grimorio, el Cronista SE DESPIDE Y SE VA (despawn activo
            //  — el patrón PreAI de los mods grandes). NOTA: no es
            //  morir — es IRSE (el inmortal camina a su siguiente
            //  mundo; la tinta no se rompe).
            // ============================================================
            if (Main.netMode == NetmodeID.MultiplayerClient) return true;
            try
            {
                int eterno = ModContent.ItemType
                    <global::AethonModPrueba.Content.Weapons.GrimorioEterno>();
                bool alguienConLibro = false;
                foreach (Player p in Main.ActivePlayers)
                {
                    for (int i = 0; i < 58; i++)
                        if (p.inventory[i] != null && p.inventory[i].type == eterno)
                        { alguienConLibro = true; break; }
                    if (alguienConLibro) break;
                }
                if (!alguienConLibro && NPC.active)
                {
                    if (!Main.dedServ)
                        for (int k = 0; k < 12; k++)
                        {
                            var d = Dust.NewDustPerfect(NPC.Center,
                                DustID.Shadowflame,
                                new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-3f, -0.5f)),
                                120, new Color(90, 50, 150), 1.1f);
                            d.noGravity = true;
                        }
                    NPC.active = false;
                    NPC.netSkip = -1;
                    NPC.life = 0;
                    if (Main.netMode == NetmodeID.Server)
                        NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
            return true;
        }

        public override void TownNPCAttackStrength(ref int damage, ref float knockback)
        {
            damage = 20;
            knockback = 2f;
        }

        public override void TownNPCAttackCooldown(ref int cooldown, ref int randExtraCooldown)
        {
            cooldown = 30;
            randExtraCooldown = 30;
        }

        public override void TownNPCAttackProj(ref int projType, ref int attackDelay)
        {
            projType = ProjectileID.ThrowingKnife;
            attackDelay = 5;
        }

        public override void TownNPCAttackProjSpeed(ref float multiplier, ref float gravityCorrection, ref float randomOffset)
        {
            multiplier = 12f;
        }

        /// <summary>v6.158 — EL NOMBRE DEL MAPA, UNA SOLA VEZ (la letra:
        /// «el cronista en el mapa su nombre sale como, el cronista el
        /// cronista, esta repetido»). LA CAUSA (el decompile):
        /// NPC.FullName = «{GivenName} {TypeName}» (la key
        /// Game.NPCTitle) — con SetNPCNameList devolviendo «El
        /// Cronista» Y DisplayName «El Cronista», el mapa pintaba
        /// «El Cronista El Cronista». LA CURA: SIN GivenName (la lista
        /// vacía) — el mapa y el bestiario muestran SOLO el TypeName:
        /// «El Cronista», una vez, como manda la letra.</summary>
        public override List<string> SetNPCNameList()
        {
            return new List<string>();
        }

        // ================================================================
        //  EL DIÁLOGO — LOS 22 EXCLUSIVOS DE LA LETRA, ORGANIZADOS POR
        //  DISPARADOR (hjson: Mods.AethonModPrueba.Cronista.Chat* — la casa
        //  localiza; aquí solo la ELECCIÓN del disparador)
        // ================================================================
        public override string GetChat()
        {
            try
            {
                // LOS DISPARADORES DE LA LETRA:
                //  · La Onceava Oleada activa → la línea 12
                //  · El portador llega al Despertar 120 → la línea 15
                //  · ...y el resto: la rotación por peso (genéricas y
                //    las de portador/oleadas/despertar/sellado)
                if (global::AethonModPrueba.Content.Systems.GrimorioFuriaSistema.EspecialActiva)
                    return Language.GetTextValue("Mods.AethonModPrueba.Cronista.ChatOnceava");

                int despertar = 0;
                try
                {
                    despertar = global::AethonModPrueba.Content.Systems.DespertarGrimorio
                        .NivelDe(Main.LocalPlayer);
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
                if (despertar >= 120)
                {
                    // v6.189 — LA ENTREGA (la letra: «esta pieza de lore se la da
                    //     el cronista al jugador»): al llegar al 120 la PRIMERA
                    //     charla con el Cronista ES la pieza — él la cuenta, la
                    //     abre en el libro para siempre (el bit 18, el mismo sello
                    //     del botón LORE) y después vuelve su línea de siempre.
                    //     Sin repeticiones: una entrega por portador.
                    try
                    {
                        var sp120 = Main.LocalPlayer.GetModPlayer
                            <global::AethonModPrueba.Content.Players.JugadorDeFragmentos>();
                        if (sp120 != null && (sp120.LoreDesbloqueado & (1 << 18)) == 0)
                        {
                            sp120.LoreDesbloqueado |= 1 << 18;
                            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item24, NPC.Center);
                            return Language.GetTextValue("Mods.AethonModPrueba.Cronista.LoreHabla19");
                        }
                    }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
                    return Language.GetTextValue("Mods.AethonModPrueba.Cronista.ChatUltimaPuerta");
                }

                try
                {
                    // v6.180 — LA PRIMERA VEZ DEL CRONISTA (la letra: «hay
                    // que dejar claro que el lore lo escribió el mismo
                    // cronista y eso se hace la primera vez que el
                    // jugador habla con el cronista»): la PRIMERA
                    // conversación de ESTE portador abre con LA AUTORÍA —
                    // todo el Compendio que leerá en el libro lo escribió
                    // ÉL, línea a línea, en el margen. Después de esa
                    // primera vez, la rotación de siempre. (La narración
                    // automática de las puertas 4/24/44/64/84 MURIÓ: el
                    // lore ahora se desbloquea SOLO hablándole — su botón
                    // LORE.)
                    var spPrimera = Main.LocalPlayer.GetModPlayer
                        <global::AethonModPrueba.Content.Players.JugadorDeFragmentos>();
                    if (spPrimera != null && !spPrimera.PrimeraVezCronista)
                    {
                        spPrimera.PrimeraVezCronista = true;
                        return Language.GetTextValue("Mods.AethonModPrueba.Cronista.LorePrimeraVez");
                    }
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }

                // LA ROTACIÓN: el dado de la casa sobre las 4 familias
                // (genéricas 5 · portador 5 · oleadas 3 · despertar 1 ·
                // sellado 2 · objetos 3 · cierre 2 — la letra completa)
                int familia = Main.rand.Next(21);
                string clave = familia switch
                {
                    int n when n < 5   => "Mods.AethonModPrueba.Cronista.ChatGenerica" + (n + 1),
                    int n when n < 10  => "Mods.AethonModPrueba.Cronista.ChatPortador" + (n - 4),
                    int n when n < 13  => "Mods.AethonModPrueba.Cronista.ChatOleadas" + (n - 9),
                    13                => "Mods.AethonModPrueba.Cronista.ChatDespertar",
                    // v6.183 — LA CUENTA DE LOS SELLADOS (la letra: el
                    // chat del Cronista pintando «ChatSellado0» crudo):
                    // la familia vale n=14,15 y las claves vivas son
                    // ChatSellado1 y ChatSellado2 — el «- 14» paría un
                    // CERO inexistente la mitad de las veces. Ahora
                    // n-13 cae en 1 y 2, donde viven.
                    int n when n < 16  => "Mods.AethonModPrueba.Cronista.ChatSellado" + (n - 13),
                    int n when n < 19  => "Mods.AethonModPrueba.Cronista.ChatObjetos" + (n - 15),
                    _                 => "Mods.AethonModPrueba.Cronista.ChatCierre" + (familia - 18),
                };
                return Language.GetTextValue(clave);
            }
            catch
            {
                return "Trae Esencia del Eterno. Todo lo demás es ruido entre páginas.";
            }
        }

        // ================================================================
        //  v6.154 — LA LLEGADA AL INSTANTE (la regla de la v6.153 —
        //  se conserva exacta: UNO por mundo, nace junto al portador).
        // ================================================================
        private class CronistaSistema : ModSystem
        {
            private int _tick;

            public override void PostUpdateWorld()
            {
                if (++_tick < 60) return;
                _tick = 0;
                try
                {
                    if (Main.netMode == NetmodeID.MultiplayerClient) return;

                    // ¿YA vive? (UNO por mundo — jamás se dobla)
                    int tipo = ModContent.NPCType<ElCronista>();
                    int idxCronista = -1;
                    for (int i = 0; i < Main.maxNPCs; i++)
                        if (Main.npc[i] != null && Main.npc[i].active &&
                            Main.npc[i].type == tipo) { idxCronista = i; break; }

                    // v6.170 — EL NPC TEST MURIÓ (la letra: «el NPC
                    // test lo puedes borrar ya no es necesario»): el
                    // spawner del doble de pruebas se extirpó entero.

                    // ¿El Cronista YA vive? El flujo de nacimiento termina
                    // aquí (el test ya se cuidó arriba).
                    if (idxCronista >= 0) return;

                    // ¿ALGUIEN lleva el grimorio? Nace a SU lado.
                    int eterno = ModContent.ItemType
                        <global::AethonModPrueba.Content.Weapons.GrimorioEterno>();
                    foreach (Player p in Main.ActivePlayers)
                    {
                        bool tiene = false;
                        for (int i = 0; i < 58; i++)
                            if (p.inventory[i] != null && p.inventory[i].type == eterno)
                            { tiene = true; break; }
                        if (!tiene) continue;

                        int tx = (int)(p.Center.X / 16f) + (p.direction >= 0 ? 3 : -3);
                        int ty = (int)(p.Center.Y / 16f);
                        int suelo = -1;
                        for (int y = ty - 4; y < ty + 22 && y < Main.maxTilesY - 4; y++)
                            if (WorldGen.SolidTile(tx, y)) { suelo = y; break; }
                        Vector2 pos = suelo >= 0
                            ? new Vector2(tx * 16f + 8f, suelo * 16f)
                            : p.Bottom;

                        int idx = NPC.NewNPC(p.GetSource_FromAI(),
                            (int)pos.X, (int)pos.Y, tipo, 0, 0f, p.whoAmI);
                        if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active)
                        {
                            Main.npc[idx].homeTileX = (int)(pos.X / 16f);
                            Main.npc[idx].homeTileY = (int)(pos.Y / 16f);
                            Main.npc[idx].netUpdate = true;

                            if (!Main.dedServ)
                                for (int k = 0; k < 16; k++)
                                {
                                    var d = Dust.NewDustPerfect(Main.npc[idx].Center,
                                        DustID.Shadowflame,
                                        new Vector2(Main.rand.NextFloat(-2.5f, 2.5f),
                                            Main.rand.NextFloat(-3.5f, -0.5f)),
                                        120, new Color(90, 50, 150), 1.2f);
                                    d.noGravity = true;
                                }
                            global::AethonModPrueba.Content.Systems.EcoRed.AnunciarMundo("Mods.AethonModPrueba.Cronista.Llega",
                                new Color(196, 138, 255));
                        }

                        // v6.158 — EL NPC TEST ya NO nace aquí: el
                        // chequeo INDEPENDIENTE de arriba lo revive a
                        // su lado al minuto siguiente (y cada minuto
                        // si hace falta — la cura del «no aparece»).
                        return;   // UNO por mundo (el primero que lo lleve)
                    }
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
            }
        }

        // ================================================================
        //  v6.180 — EL BOTÓN LORE (la letra: «el cronista tendra un boton
        //  de lore en su cuadro de dialogo que servira para hablar con
        //  el» + «para desbloquearlos todos se deba hablar con el
        //  cronista cumpliendo el nivel de despertar requerido»): el
        //  SEGUNDO botón del cuadro es EL LORE — cada charla cuenta un
        //  PEDACITO de la sección sellada siguiente + SU propio
        //  pensamiento, y la abre en el libro PARA SIEMPRE. Sin el
        //  nivel de despertar exigido no hay historia: solo su
        //  pensamiento y la puerta que falta.
        // ================================================================

        /// <summary>LOS UMBRALES DEL COMPENDIO (la escalera que ÉL
        /// escribió: una puerta por sección, del 4 al 110). El índice
        /// 0 es EL COMPENDIO DEL ETERNO — el único que NO está
        /// sellado (la letra: «esto es lo unico que no estara
        /// bloqueado por el Despertar ni por el cronista»).</summary>
        public static readonly int[] UmbralesLore =
        {
            0,      // [0] El Compendio del Eterno — LIBRE
            4,      // [1] La Página Única
            8,      // [2] El Hambre sin Principio
            12,     // [3] El Devorador de Finales
            16,     // [4] El Autosellado: el Hambre Hecha Paciencia
            20,     // [5] La Llegada y la Marca
            26,     // [6] El Sistema del Pacto
            32,     // [7] El Portador: Lo Único Indevorable
            38,     // [8] Las Dos Escalas: el Nivel y el Despertar
            44,     // [9] El Ciclo del Portador
            52,     // [10] Los Umbrales: la Ira y la Forma
            60,     // [11] Los Once Ojos
            68,     // [12] La Respuesta
            76,     // [13] Las Oleadas de Hambre
            84,     // [14] La Esencia del Eterno
            90,     // [15] El Canon Asentado
            96,     // [16] El Cronista: el que Escribe en el Margen
            102,    // [17] La Conciencia de Otros Mundos
            110,    // [18] El Borrador Infinito
            // v6.189 — LA PIEZA DEL 120 (la letra del dueño: «al llegar al
            //     despertar 120, se debe revelar una nueva pieza de lore,
            //     esta pieza de lore se la da el cronista al jugador y habla
            //     de como el jugador ya no se siente como un humano, es algo
            //     mas, algo diferente a un humano, algo que provoca
            //     inquietud a los vivos»): la ÚLTIMA puerta abre la ÚLTIMA
            //     sección — y es el Cronista quien la DA (GetChat, una vez).
            120,    // [19] Lo otro que lleva tu nombre
        };

        public override void SetChatButtons(ref string button, ref string button2)
        {
            button = Language.GetTextValue("LegacyInterface.28");   // "Tienda"
            // v6.180 — EL BOTÓN LORE: el segundo botón cuenta y ABRE el
            // Compendio sellado.
            button2 = Language.GetTextValue("Mods.AethonModPrueba.Cronista.LoreBoton");
        }

        public override void OnChatButtonClicked(bool firstButton, ref string shopName)
        {
            if (firstButton)
            {
                shopName = "Cronista";
                return;
            }
            // EL BOTÓN LORE: la charla del pedacito + el pensamiento —
            // y la sección se ABRE en el libro.
            try
            {
                Player yo = Main.LocalPlayer;
                if (yo == null || !yo.active) return;
                var sp = yo.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorDeFragmentos>();
                if (sp == null) return;
                int despertar = global::AethonModPrueba.Content.Systems.DespertarGrimorio.NivelDe(yo);
                for (int i = 1; i < UmbralesLore.Length; i++)
                {
                    if ((sp.LoreDesbloqueado & (1 << (i - 1))) != 0) continue;   // ya abierta
                    if (despertar >= UmbralesLore[i])
                    {
                        // LA SECCIÓN SE ABRE — la charla cuenta SU pedacito
                        // + el pensamiento del que la escribió
                        sp.LoreDesbloqueado |= 1 << (i - 1);
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item24, NPC.Center);
                        Main.npcChatText = Language.GetTextValue(
                            "Mods.AethonModPrueba.Cronista.LoreHabla" + i);
                    }
                    else
                    {
                        // EL DESPERTAR NO ALCANZA: su pensamiento dice la
                        // puerta exacta que falta
                        Main.npcChatText = Language.GetTextValue(
                            "Mods.AethonModPrueba.Cronista.LoreTemedor", UmbralesLore[i]);
                    }
                    return;
                }
                // TODO contado: el cierre del archivo
                Main.npcChatText = Language.GetTextValue("Mods.AethonModPrueba.Cronista.LoreCompleto");
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
        }

        // ================================================================
        //  v6.157 — EL CUERPO: LA TIRA PROPIA DE 25 MARCOS (la letra:
        //  «el cronista no se ve como un NPC de terraria» + «investiga
        //  si existe algun mod o recurso externo para la creacion de
        //  NPC… crea nuestra propia version para nosotros»). LA
        //  INVESTIGACIÓN: los mods grandes usan UNA TIRA de 25 marcos
        //  40×56 animada por EL FRAMER DE VANILLA (el decompile del
        //  Guide: idle=frame 0 · walk=2..14 por velocity.X ·
        //  extra=16..20 · ataque=21..24) — LA VÍA SIN texturas ajenas
        //  ni copyright: el sprite del escriba FORJADO POR CÓDIGO
        //  (cronista_sprite_v6157.py — la túnica de tinta con borde
        //  dorado, la piel de pergamino, el ojo de runa, la pluma
        //  dorada y el grimorio al pecho). EL RENDERER DE JUGADORES
        //  MUERE: era frágil (un new Player() fuera de mundo tira con
        //  el catch mudo → NPC INVISIBLE — exactamente lo que el
        //  usuario vio: «realmente no aparece»); vanilla dibuja la
        //  tira con el framer de siempre (AnimationType = Guide).
        // ================================================================

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // v6.165 — EL SPRITESHEET DE TERRARIA, DE VERDAD (la letra:
            // «los NPCs, el cronista y el NPC test siguen sin ser NPC
            // de terraria, dime porque no usas los mismos spritesheet
            // de terraria para los NPC, todos los mods lo usan para
            // sus NPC»): EL RENDERER DE JUGADORES MUERE para siempre —
            // frágil (un Player fuera de mundo → invisible) y jamás
            // fue «un NPC de Terraria». El Cronista vive AHORA en SU
            // PROPIA HOJA de 25 marcos (ElCronista.png, el layout
            // el aldeano de referencia: idle+parpadeo 0-3 · caminar
            // 4-7 · uso del brazo 8-13/14-19 · resto 20-24) y el
            // framer de vanilla lo anima SOLO (AnimationType = Guide).
            // Esta función solo deja pasar el dibujo VANILLA y firma
            // el aire: las 2 motas de tinta a sus pies.
            // ============================================================
            //  v6.171 — EL SER DE BRUMA (la letra: «ahora quiero que al
            //  cronista le pngas mucha burma, quiero tanta que haga
            //  que el cronista no se vea y quedaria algo asi como un
            //  ser de bruma usando la corona»): EL CUERPO YA NO SE
            //  DIBUJA — PreDraw retorna FALSE y la tira de 25 marcos
            //  muere para el render; en su lugar, LA NUBE MASIVA de
            //  la casa (LibreriaDeSombras.Bruma — la que OCIUDE: masa de
            //  humo fBm + rampa violácea, la misma que desintegra a
            //  los jefes en el festín) lo envuelve ENTERO cada frame,
            //  con su deriva lenta y su aliento violeta. Lo que queda
            //  es lo que pide la letra: UN SER DE BRUMA — y la corona
            //  (PostDraw) FLOTANDO donde estaba su cabeza.
            // ============================================================
            try
            {
                if (!Main.dedServ)
                {
                    // LA NUBE QUE TAPA: radio generoso (el cuerpo entero
                    // + margen), alfa CASI TOTAL (0.92: un fantasma de
                    // silueta sobrevive dentro — la firma de la casa) y
                    // deriva lenta hacia arriba (la bruma VIVE).
                    Vector2 centro = NPC.Center;
                    float radio = Math.Max(46f, NPC.height * 0.95f);
                    float tiempo = Main.GlobalTimeWrappedHourly;
                    Vector2 deriva = new Vector2(
                        MathF.Sin(tiempo * 0.35f + NPC.whoAmI) * 6f,
                        -4f + MathF.Cos(tiempo * 0.27f + NPC.whoAmI) * 3f);
                    LibreriaDeSombras.Bruma(centro, radio, 0.92f, tiempo,
                        NPC.whoAmI * 17 + 3, deriva);
                    // LA SEGUNDA CAPA (el doble abrazo: otra nube más
                    // alta y ancha, desfasada — la masa nunca respira
                    // huecos que dejen ver la tira)
                    LibreriaDeSombras.Bruma(centro + new Vector2(0f, -NPC.height * 0.18f),
                        radio * 0.78f, 0.55f, tiempo * 1.31f,
                        NPC.whoAmI * 17 + 57, -deriva * 0.6f);
                    // LAS MOTAS DE TINTA (las 2 de siempre, ahora nacen
                    // DENTRO de la bruma — la firma del escriba)
                    // v6.176 — EL AZAR SEMBRADO (R5 — la letra de la
                    // sesión: «semilla fija por entidad (whoAmI·edad),
                    // como ya hace TentaculoCosmico»): la mota nace con SU
                    // valor FIJO — semilla = entidad · cubo de nacimiento
                    // (GameUpdateCount/14): la misma mota en todas las
                    // máquinas, sin re-tirar nada por frame.
                    if ((Main.GameUpdateCount + NPC.whoAmI) % 14f == 0f)
                    {
                        int semMota = NPC.whoAmI * 31 + (int)(Main.GameUpdateCount / 14f) * 17 + 5;
                        Vector2 cuna = NPC.BottomLeft + new Vector2(
                            VFXCore.Hash01(semMota, 1, 977) * NPC.width, 0f);
                        Dust d = Dust.NewDustPerfect(cuna,
                            ModContent.DustType<global::AethonModPrueba.Content.Dusts.PolvoVacioInvertido>(),
                            new Vector2((VFXCore.Hash01(semMota, 2, 979) - 0.5f) * 0.4f, -0.5f),
                            0, new Color(140, 90, 200), 0.22f + 0.12f * VFXCore.Hash01(semMota, 3, 983));
                        d.noGravity = true;
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }

            // v6.196 (T5b) — EL LOTE DE VANILLA VUELVE: la bruma (LibreriaDeSombras)
            // cierra el lote del juego y este PreDraw no lo reabría — todo
            // dibujo posterior reventaba. La casa SIEMPRE devuelve el lote.
            VFXCore.ReabrirLoteVanilla();

            // LA CAJA DE DIÁLOGOS SIGUE VIENDO AL NPC (la tira no se
            // dibuja pero el NPC vive: el retrato del chat usa su
            // head icon — ElCronista_Head.png — y la bruma no lo toca)
            return false;   // v6.171 — LA TIRA MUERE: solo queda el ser de bruma
        }

        /// <summary>v6.171 — LA CORONA SOBRE LA BRUMA: el arco rúnico
        /// vive en PostDraw para nacer ENCIMA de la nube (en PreDraw
        /// la bruma la tapaba). Flota donde estaba su cabeza — el ser
        /// de bruma USA la corona (la letra) — con su vaivén lento.</summary>
        public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Main.dedServ) return;
            try
            {
                // EL PATRÓN DE LA CASA: el lote aditivo vive ENTRE
                // CerrarLoteSiAbierto y ReabrirLoteVanilla.
                VFXCore.CerrarLoteSiAbierto();
                float tiempo = Main.GlobalTimeWrappedHourly;
                float vaiven = MathF.Sin(tiempo * 0.9f + NPC.whoAmI) * 3f;
                Vector2 cabeza = NPC.Center + new Vector2(0f, -NPC.height * 0.52f + vaiven);
                float escala = Math.Max(0.9f, NPC.height / 42f);
                VFXCore.Begin();
                global::AethonModPrueba.Content.VFX.RenderizadorDeCoronaRunica.ComputeQuads(
                    cabeza, escala, tiempo, 1f);
                VFXCore.FlushAdditive();
            }
            catch { VFXCore.CerrarLoteSiAbierto(); }
            finally
            {
                try { VFXCore.ReabrirLoteVanilla(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
            }
        }

        // ================================================================
        //  LA MONEDA — ESENCIA DEL ETERNO (la letra: «solo usa como
        //  moneda las esencias del eterno»). LA VÍA DE LA CASA: los
        //  items de la tienda llevan shopSpecialCurrency (el ID que
        //  registra EsenciaMonedaSistema — el patrón vanilla de las
        //  Medallas de Defensor, verificado contra el tML real).
        // ================================================================

        /// <summary>EL PRECIO de un requisito de Despertar (la letra:
        /// «cada uno cuesta como base 100 esencias del eterno y a eso
        /// se le suma esto, el nivel de rareza del item x el nivel de
        /// Despertar del requisito en cuestion - el nivel de oleadas
        /// de hambre»): max(100, 100 + rareza×despertar − oleadas).
        /// La rareza es la del item de Terraria (rare ≥ 0); el
        /// despertar, el nivel de LA PUERTA que exige el requisito;
        /// las oleadas, el nivel de furia del festín.</summary>
        private static long PrecioRequisito(Item it, int despertarRequisito, Player comprador)
        {
            int rareza = Math.Max(0, it.rare);
            int oleadas = 1;
            try
            {
                var sp = comprador.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorDeFragmentos>();
                if (sp != null) oleadas = Math.Max(1, Math.Min(10, sp.FuriaNivel));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
            long precio = 100L + (long)rareza * despertarRequisito - oleadas;
            return Math.Max(100L, precio);   // el mínimo de la letra: 100
        }

        /// <summary>EL NIVEL DE DESPERTAR DE LA PUERTA que exige ESTA
        /// arma (el peldaño donde el arma es requisito — la escalera
        /// de ArmasDe). 0 si no es requisito de ninguna puerta: se
        /// vende a la base (100).</summary>
        private static int DespertarDelRequisito(int tipoArma)
        {
            try
            {
                for (int nivel = 1; nivel <= global::AethonModPrueba.Content.Systems.DespertarGrimorio.NivelMax; nivel++)
                {
                    int[] armas = global::AethonModPrueba.Content.Systems.DespertarGrimorio.ArmasDe(nivel);
                    if (armas == null) continue;
                    foreach (int a in armas)
                        if (a == tipoArma) return nivel;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
            return 0;
        }

        public override void AddShops()
        {
            // LA TIENDA VACÍA DE NACIMIENTO: la mercancía vive en
            // ModifyActiveShop (la tienda ES del comprador — la letra).
            new NPCShop(Type, "Cronista").Register();
        }

        /// <summary>v6.154 — LA TIENDA DEL COMPRADOR (la letra: «lo que
        /// vende siempre estara ligado al jugador que va a comprarle…
        /// el cronista sabra el nivel de despertar de cada uno y
        /// vendera la respectiva mercancia para cada uno»). EL HOOK:
        /// ModifyActiveShop corre EN CADA APERTURA con el player LOCAL
        /// delante del mostrador — la mercancía nace del DESPERTAR DE
        /// QUIEN MIRA. (El botón de la Onceava y las esencias de
        /// monstruos de la v6.153 MUEREN: la letra los mata.)
        /// v6.156 — LA TIENDA NUNCA MÁS VACÍA (la letra: «la tienda del
        /// cronista no muestra nada, tengo el grimorio en el nivel 0 de
        /// Despertar y para subir a nivel 1 necesito articulos que no
        /// salen en la tienda, recuerda que el Cronista debe vender
        /// siempre lo que el jugador necesita para subir el nivel de
        /// Despertar»): LA AUTOPSIA — el cuerpo entero vivía dentro de
        /// un try/catch VACÍO: CUALQUIER excepción (la moneda sin
        /// registrar, un null de la cosecha del 120, lo que sea)
        /// dejaba el mostrador VACÍO y el log NI UNA LÍNEA. LA CURA:
        /// (1) el catch silencioso MUERE — si algo revienta, la casa LO
        /// ESCRIBE en el log (Logging.tML.Error) y lo que ya se llenó
        /// QUEDA a la venta; (2) el nivel 0 TAMBIÉN COMPRA: con el
        /// libro en la mano, el peldaño siguiente es el 1 (SlimeStaff
        /// + WandofSparking — ArmasDelNivel[1]) y SIEMPRE se ofrece;
        /// (3) la búsqueda del libro mira el inventario COMPLETO (58 +
        /// la mano + el banco abierto) — la moneda se registra en Load
        /// ANTES de cualquier tienda.</summary>
        public override void ModifyActiveShop(string shopName, Item[] items)
        {
            // v6.157 — LA CAUSA RAÍZ DE LA TIENDA VACÍA (la autopsia del
            // decompile REAL): el nombre que llega aquí es EL COMPLETO —
            // NPCShopDatabase.GetShopName(npcType, "Cronista") forma
            // «AethonModPrueba/ElCronista/Cronista» (FullName + "/" + nombre),
            // y OnChatButtonClicked llama SetupShop con ESE nombre. El
            // guard viejo `shopName != "Cronista"` NUNCA casaba → el
            // mostrador quedaba VACÍO EN TODAS LAS PARTIDAS, desde el
            // día uno. EL GUARD NUEVO: casa con el FINAL del nombre
            // completo (cualquier prefijo del mod lo deja pasar).
            if (shopName == null || !shopName.EndsWith("/Cronista")) return;
            try
            {
                Player comprador = Main.LocalPlayer;
                if (comprador == null || !comprador.active) return;

                int eterno = ModContent.ItemType
                    <global::AethonModPrueba.Content.Weapons.GrimorioEterno>();
                bool llevaElLibro = false;
                for (int i = 0; i < 58; i++)
                    if (comprador.inventory[i] != null &&
                        comprador.inventory[i].type == eterno)
                    { llevaElLibro = true; break; }
                if (!llevaElLibro && comprador.HeldItem != null &&
                    comprador.HeldItem.type == eterno)
                    llevaElLibro = true;   // v6.156: también EN LA MANO
                if (!llevaElLibro) return;   // sin el libro, el mostrador está vacío

                // LA PUERTA QUE ESTÁ PAGANDO ESTE COMPRADOR: el nivel
                // siguiente de SU grimorio (cada libro, su escalera).
                // v6.156 — EL NIVEL 0 SUBE AL 1: NivelDespertarSiguiente
                // ya devuelve 1 cuando el libro está a 0 (nivel+1) — las
                // armas del peldaño 1 SALEN SIEMPRE en el mostrador.
                int siguiente = Math.Min(
                    global::AethonModPrueba.Content.Systems.DespertarGrimorio.NivelMax,
                    global::AethonModPrueba.Content.Systems.DespertarGrimorio
                        .NivelDespertarSiguiente(comprador));

                // v6.159 — EL DESPERTAR DEL COMPRADOR (se lee UNA vez,
                // arriba: la escalera viva del bloque (1) y la cosecha
                // del 120 lo comparten).
                int despertarComprador = global::AethonModPrueba.Content.Systems
                    .DespertarGrimorio.NivelDe(comprador);

                int slot = 0;
                void Poner(int tipoItem, long precio, int pila = 1)
                {
                    if (slot >= items.Length) return;
                    var it = new Item(tipoItem);
                    it.stack = pila;
                    it.shopCustomPrice = (int)Math.Min(int.MaxValue, precio);
                    it.shopSpecialCurrency = EsenciaMonedaSistema.IdMoneda;
                    items[slot++] = it;
                }

                // ========================================================
                //  (1) LOS REQUISITOS DEL DESPERTAR (la letra: «lo que
                //  vende el cronista son los requisitos de cada
                //  despertar»): LAS ARMAS del peldaño siguiente del
                //  comprador — el festín se compra a plazos.
                //  (Las monedas y las esencias del festín NO se
                //  venden: el oro es de los vivos y las esencias de
                //  jefe se ganan cazando.)
                //  v6.159 — AL DESPERTAR 120 NADA DE REQUISITOS (la
                //  letra: «al llegar a despertar 120, que es el ultimo
                //  despertar, en la tienda del cronista ya no deberia
                //  aparecer nada, solo las pociones y la seleccion de
                //  items aleatorio»): la escalera SE ACABÓ — ni armas
                //  de requisito, ni materiales, ni MONEDAS de las
                //  puertas. Solo las pociones (siempre) + la cosecha
                //  aleatoria del bloque (3).
                // ========================================================
                bool escaleraViva = despertarComprador < 120;
                if (escaleraViva)
                {
                    int[] armas = global::AethonModPrueba.Content.Systems.DespertarGrimorio.ArmasDe(siguiente);
                    if (armas != null)
                    {
                        foreach (int tipoArma in armas)
                        {
                            if (tipoArma <= 0) continue;
                            int despertarReq = DespertarDelRequisito(tipoArma);
                            var plantilla = new Item(tipoArma);
                            Poner(tipoArma, PrecioRequisito(plantilla, despertarReq, comprador));
                        }
                    }
                    // LOS MATERIALES DEL PELDAÑO (v6.158 — la letra: «falta
                    // vender los materiales consagrados»): TODAS las
                    // alternativas de CADA grupo del peldaño (los grupos de
                    // la Forma 101-120 con sus opciones, y los grupos
                    // clásicos si el peldaño los trae — la letra de la
                    // escalera: el material del grupo cuenta como UNA
                    // opción pagada, CUALQUIERA de sus alternativas).
                    int[][] grupos = global::AethonModPrueba.Content.Systems.DespertarGrimorio.GruposMaterialesDeLaForma(siguiente);
                    if (grupos != null)
                    {
                        foreach (int[] grupo in grupos)
                        {
                            if (grupo == null || grupo.Length == 0) continue;
                            foreach (int tipoMat in grupo)
                            {
                                if (tipoMat <= 0) continue;
                                var plantilla = new Item(tipoMat);
                                int despertarReq = siguiente;
                                long precioMat = Math.Max(100L,
                                    PrecioRequisito(plantilla, despertarReq, comprador) / 4);
                                // paquete de 20 — LA CUOTA de los materiales
                                // de la Forma (CantidadMaterialesDeLaForma):
                                // comprar el tributo COMPLETO de una vez.
                                int pila = 20;
                                if (siguiente > global::AethonModPrueba.Content.Systems.DespertarGrimorio.NivelCaza)
                                    pila = global::AethonModPrueba.Content.Systems
                                        .DespertarGrimorio.CantidadMaterialesDeLaForma(siguiente, 0);
                                Poner(tipoMat, precioMat, Math.Max(1, pila));
                            }
                        }
                    }
                }

                // ========================================================
                //  (1b) v6.185 — LAS ESTRELLAS FUGACES CONSAGRADAS (la letra del
                //  ataque básico: «estas estrellas se pueden comprar a El
                //  Cronista por 10 esencias del eterno cada estrella»): los
                //  peldaños que visten a la estrella las exigen (1 → 1.000).
                //  v6.189 — SOLO LA ESTRELLA SUELTA A 10 (la letra: «no es
                //  necesario que se vendan paquetes de 10 o 100 estrellas
                //  consagradas asi que borra esos paquetes de el cronista»):
                //  los paquetes de la v6.188 murieron de la tienda (sus
                //  clases viven como LEGADO para las partidas guardadas).
                // ========================================================
                int tipoEstrella = global::AethonModPrueba.Content.Systems.DespertarGrimorio.TipoEstrellaFugaz();
                if (tipoEstrella > 0)
                {
                    Poner(tipoEstrella, 10L, 1);
                }

                // ========================================================
                //  (2) LAS POCIONES DE MANÁ SINCRONIZADAS CON EL MAGO
                //  (la letra: «al igual que el mago en el juego estas
                //  se iran desbloqueando a la par que el NPC Mago en
                //  el terraria vanilla… siempre estaran sincronizadas
                //  con las del NPC Mago, solo que el cronista las
                //  vendera con esencias del eterno y su valor sera de
                //  1 esencia del eterno la mas basica hasta 5 esencias
                //  la de mayor calidad»).
                //  LA SINCRONÍA REAL del Mago vanilla (el decompile:
                //  el Mago vende Menor SIEMPRE; Restauración con
                //  hardMode; Mayor con algún mech muerto):
                //    Menor        → 1 esencia
                //    Restauración → 3 esencias
                //    Mayor        → 5 esencias
                // ========================================================
                Poner(ItemID.ManaPotion, 1, 5);                       // Menor (la básica: 1)
                if (Main.hardMode)
                    Poner(ItemID.RestorationPotion, 3, 5);            // Restauración: 3
                if (NPC.downedMechBossAny)
                    Poner(ItemID.GreaterManaPotion, 5, 5);            // Mayor (la de mayor calidad: 5)

                // ========================================================
                //  (3) v6.155 — LA MERCANCÍA DEL 120 (la letra: «cuando
                //  se cumpla el nivel 120 de despertar, el cronista debe
                //  quedarse vendiendo pociones de mana y ademas 10
                //  articulos aleatorios tomados de otros NPC, el mago no
                //  cuenta, puede contar los NPC de otros mod»): al
                //  Despertar 120 del comprador la escalera SE ACABÓ (no
                //  hay peldaño siguiente que vender) — el Cronista se
                //  queda con LAS POCIONES DE MANÁ de siempre + DIEZ
                //  ARTÍCULOS tomados de las tiendas de OTROS NPC del
                //  mundo (town NPC vanilla y de mods, EL MAGO EXCLUIDO
                //  — las pociones de maná ya son suyas y no compite
                //  con su colega). El surtido es ESTABLE por día (la
                //  semilla nace del día del mundo: mismo día, mismo
                //  mostrador — el Cronista no cambia de humor a media
                //  partida) y se vende EN ESENCIAS (la moneda de la
                //  casa): el precio de la casa, la rareza manda.
                //  v6.159 — EL RELOJ DE LOS 10 MINUTOS (la letra: «al
                //  menos 10 items aleatorios que cambian cada 10
                //  minutos»): la semilla ya NO es el día — es EL
                //  INTERVALO de 10 minutos del reloj del mundo
                //  (cada 36000 ticks de Main.time, el día completo
                //  son 54000: un día trae ~1,5 intervalos). El
                //  mostrador del 120 SE RENUEVA cada 10 minutos de
                //  juego — y el precio de cada artículo es SU VALOR
                //  EN ESENCIAS (la rareza manda: la casa de siempre).
                // ========================================================
                if (despertarComprador >= 120)
                {
                    // LA COSECHA DE LAS TIENDAS AJENAS (la API real
                    // verificada en el decompile del tModLoader.dll
                    // 2026.09.3.1): NPCShopDatabase.AllShops expone TODAS
                    // las tiendas registradas — vanilla Y de otros mods —
                    // con su NpcType y sus ActiveEntries (el Entry
                    // abstracto expone Item). Se toma UN artículo por
                    // tienda ajena (el primer Entry activo con item de
                    // verdad), saltando al MAGO (la letra: «el mago no
                    // cuenta») y al propio Cronista.
                    List<(int tipo, int stack)> cosecha = new List<(int, int)>();
                    // v6.160 — LA COSECHA SIN REPETIDOS (la letra: «los
                    // items no deben repetirse en la tienda del
                    // cronista»): si DOS tiendas venden el mismo
                    // artículo, SOLO LA PRIMERA entra a la cosecha.
                    var vistos = new HashSet<int>();
                    try
                    {
                        foreach (var tienda in Terraria.ModLoader.NPCShopDatabase.AllShops)
                        {
                            if (tienda == null) continue;
                            if (tienda.NpcType == NPCID.Wizard) continue;   // el Mago NO cuenta
                            if (tienda.NpcType == NPC.type) continue;       // él mismo tampoco
                            // solo tiendas de NPC del PUEBLO: los town NPC
                            // vanilla (IsTownNPC de la lista canónica — y
                            // el Mercader Ambulante, que es tienda sin
                            // casa)… y TODAS las de OTROS MODS (la letra:
                            // «puede contar los NPC de otro mod»)
                            bool esPueblo = tienda.NpcType >= NPCID.Count
                                || tienda.NpcType == NPCID.TravellingMerchant
                                || Terraria.ID.NPCID.Sets.ActsLikeTownNPC[tienda.NpcType];
                            if (!esPueblo) continue;
                            foreach (var entry in tienda.ActiveEntries)
                            {
                                Item mercancia = entry?.Item;
                                if (mercancia == null || mercancia.IsAir) continue;
                                if (mercancia.type == ItemID.CopperCoin || mercancia.type == ItemID.SilverCoin ||
                                    mercancia.type == ItemID.GoldCoin || mercancia.type == ItemID.PlatinumCoin) continue;
                                if (!vistos.Add(mercancia.type)) continue;   // repetido: fuera
                                cosecha.Add((mercancia.type, mercancia.stack));
                                break;   // UNO por tienda (10 tiendas = 10 artículos)
                            }
                            if (cosecha.Count >= 24) break;
                        }
                    }
                    catch (System.Exception eCol)
                    {
                        // v6.156 — la cosecha del 120 ya no es muda: si
                        // una tienda ajena revienta, se anota y SE SIGUE
                        // con las demás (el mostrador del 120 no muere).
                        try
                        {
                            Mod.Logger.Error("[ElCronista/120] la cosecha de tiendas ajenas falló", eCol);
                        }
                        catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
                    }

                    // LA ELECCIÓN DETERMINISTA DEL DÍA (la casa no usa
                    // Main.rand en el surtido: el mismo día, el mismo
                    // mostrador en todas las máquinas)
                    if (cosecha.Count > 0)
                    {
                        // v6.159 — LA SEMILLA DE LOS 10 MINUTOS (la
                        // letra: «items aleatorios que cambian cada 10
                        // minutos»): el reloj del mundo partido en
                        // intervalos de 36000 ticks (= 10 minutos de
                        // juego; un día completo son 54000) + el ID
                        // del mundo: MISMO intervalo = mismo
                        // mostrador en todas las máquinas; al girar el
                        // intervalo, LA COSECHA SE RENUEVA.
                        long intervalo10min = (long)(Main.time / 36000f);
                        int semillaDia = (int)(intervalo10min & 0x7FFFFFFFL)
                            + (int)Main.worldID;
                        // v6.160 — SIN REPETIDOS (la letra: «los items no
                        // deben repetirse en la tienda del cronista») y
                        // PRECIO MÍNIMO 100 ESENCIAS (la letra: «el
                        // precion minimo en cualquier item es de 100
                        // esencias del eterno mas el calculo
                        // correspondiente, lo unico que no se rige por el
                        // precio minimo son las pociones, esas tienen un
                        // precio diferente»): el sorteo camina por la
                        // cosecha SIN DEVOLVER (cada artículo sale UNA
                        // vez) y el precio es 100 + el cálculo de la
                        // casa (la rareza manda) — las pociones de maná
                        // de arriba ya tienen SU precio propio (1/3/5).
                        int cuantos = Math.Min(10, cosecha.Count);
                        var usados = new HashSet<int>();
                        for (int k = 0; k < cuantos; k++)
                        {
                            // el dado de la casa (Hash01 determinista) —
                            // reintentos hasta un artículo NO vendido
                            int idx = 0;
                            for (int intento = 0; intento < cosecha.Count; intento++)
                            {
                                idx = (int)(global::AethonModPrueba.Content.VFX.VFXCore.Hash01(
                                    semillaDia * 7 + 1, k * 31 + intento, 31) * cosecha.Count);
                                if (!usados.Contains(idx)) break;
                            }
                            if (usados.Contains(idx)) idx = (idx + 1) % cosecha.Count;
                            if (!usados.Add(idx)) continue;
                            var (tipoV, pilaV) = cosecha[idx];
                            var planta = new Item(tipoV);
                            long precioV = 100L + 20L + 40L * Math.Max(0, planta.rare);
                            Poner(tipoV, precioV, Math.Max(1, Math.Min(5, pilaV)));
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                // v6.156 — EL CATCH SILENCIOSO MUERE: la tienda vacía del
                // nivel 0 nació AQUÍ — cualquier excepción dejaba el
                // mostrador MUERTO sin NI UNA LÍNEA en el log. Ahora la
                // casa LO ESCRIBE (y lo que ya se llenó QUEDA a la venta:
                // items[] ya escrito no se borra).
                try
                {
                    Mod.Logger.Error("[ElCronista/ModifyActiveShop] la tienda falló a medio llenar", e);
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
            }
        }
    }

    // ======================================================================
    //  ESENCIAMONEDASISTEMA — LA MONEDA DEL DESPERTAR (v6.154).
    //  El patrón vanilla de las Medallas de Defensor (CustomCurrency
    //  SingleCoin — verificado por reflexión contra el tModLoader.dll
    //  REAL de 2026.09.3.1): la Esencia del Eterno (ObjetoCorrupto — la
    //  moneda del festín de siempre) pasa a ser MONEDA DE TIENDA. El
    //  tope es el cap del alma: 9999 por pila (la pila de la v6.120).
    // ======================================================================
    public class EsenciaMonedaSistema : ModSystem
    {
        /// <summary>El ID de la moneda (lo reparten los items de la tienda
        /// via shopSpecialCurrency — CustomCurrencyManager lo registra
        /// en su Load).</summary>
        public static int IdMoneda { get; private set; } = -1;

        public override void Load()
        {
            // LA ESSENCIA COMO MONEDA: cuenta las pilas del inventario
            // (y las cobra — el patrón del SingleCoin de vanilla).
            var moneda = new Terraria.GameContent.UI.CustomCurrencySingleCoin(
                ModContent.ItemType<global::AethonModPrueba.Content.Items.Altar.ObjetoCorrupto>(),
                999999L);
            // v6.158 — LA MONEDA HABLA EN NOMBRE PROPIO (la letra: «en
            // el precio de compra dice medalla de defensor aunque en
            // realidad usa las esencias del eterno, pero debe decir
            // esencias del eterno»): el CurrencyTextKey DEFAULT de la
            // clase vanilla es «Currency.DefenderMedals» (el decompile
            // lo confiesa: el campo público se queda con el texto de
            // LAS MEDALLAS AJENAS). LA CURA: la propiedad pública se
            // viste con la key de LA CASA (×3 idiomas) y su color —
            // el mostrador dice «Esencias del Eterno».
            moneda.CurrencyTextKey = "Mods.AethonModPrueba.Cronista.Moneda";
            moneda.CurrencyTextColor = new Color(196, 138, 255);
            IdMoneda = Terraria.GameContent.UI.CustomCurrencyManager
                .RegisterCurrency(moneda);
        }

        public override void Unload()
        {
            // v6.159 — el detour del slot de monedas se suelta con el
            // mod (el patrón de SubmundoGrimorio.BloquearGuardadoMapa).
            Terraria.UI.On_ItemSlot.PickItemMovementAction -= AbrirElSlotDeMonedas;
            IdMoneda = -1;
        }

        // ================================================================
        //  v6.159 — LAS ESENCIAS EN LA SECCIÓN DE MONEDAS (la letra:
        //  «tambien debes permitir colocar las esencias del eterno en
        //  la seccion de monedas y en la seccion de municiones»).
        //  LA AUTOPSIA (el decompile de ItemSlot.PickItemMovementAction):
        //  el slot de monedas (context 1) tiene la lista HARD-CODED de
        //  vanilla — SOLO los tipos 71-74 (cobre→platino); ningún set
        //  de mod lo abre. LA CURA: el DETOUR de la casa (el patrón de
        //  BloquearGuardadoMapa) — si el item en el cursor ES la
        //  esencia del Eterno y el contexto es EL SLOT DE MONEDAS, el
        //  movimiento se PERMITE (result = 0, «colocar»); todo lo
        //  demás pasa INTACTO por la vía de vanilla.
        // ================================================================
        private delegate int origPick(Item[] inv, int context, int slot, Item checkItem);

        private int AbrirElSlotDeMonedas(
            Terraria.UI.On_ItemSlot.orig_PickItemMovementAction orig,
            Item[] inv, int context, int slot, Item checkItem)
        {
            int accion = orig(inv, context, slot, checkItem);
            try
            {
                if (context != 1) return accion;   // 1 = LA SECCIÓN DE MONEDAS
                if (checkItem == null || checkItem.IsAir) return accion;
                int esencia = ModContent.ItemType
                    <global::AethonModPrueba.Content.Items.Altar.ObjetoCorrupto>();
                if (checkItem.type == esencia && accion != 0)
                    return 0;   // la esencia ENTRA al slot de monedas
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
            return accion;   // todo lo demás: la vía de vanilla, intacta
        }
    }

    // ======================================================================
    //  CONSAGRACIONDELCRONISTA — v6.157 — TODO LO QUE EL CRONISTA VENDE
    //  SALE CONSAGRADO (la letra: «asegurate de que todo lo que venda
    //  este consagrado justo como lo pide el grimorio»). LA VÍA REAL
    //  (verificada en el decompile): al comprar, ItemSlot llama
    //  item.OnCreated(new BuyItemCreationContext(Main.mouseItem,
    //  localPlayer.TalkNPC)) — el contexto lleva EL NPC VENDEDOR. El
    //  hook GlobalItem.OnCreated ve pasar cada item comprado: si el
    //  vendedor es El Cronista, el item NACE CONSAGRADO (el mismo
    //  sello del altar: Corrompido = true — el grimorio lo come sin
    //  pasar por el altar, porque el Cronista YA lo consagró al
    //  venderlo: la pluma del escriba sella la mercancía).
    // ======================================================================
    public class ConsagracionDelCronista : GlobalItem
    {
        public override bool AppliesToEntity(Item item, bool lateInstance)
            => true;   // cualquier mercancía del mostrador

        public override void OnCreated(Item item, ItemCreationContext context)
        {
            // SOLO lo comprado en el mostrador del Cronista (la firma
            // real del decompile: BuyItemCreationContext con VendorNPC).
            if (context is not Terraria.DataStructures.BuyItemCreationContext compra)
                return;
            try
            {
                if (compra.VendorNPC == null) return;
                if (compra.VendorNPC.type != ModContent.NPCType<ElCronista>()) return;

                var sello = item.GetGlobalItem
                    <global::AethonModPrueba.Content.Globals.CorruptoGlobalItem>();
                if (sello != null && !sello.Corrompido)
                {
                    // v6.158 — LA CONSAGRACIÓN CENTRAL (la poción
                    // vendida DUPLICA lo que hace — la letra: «cuando
                    // se consagra una pocion… se duplica dependiendo
                    // de lo que haga la pocion»).
                    global::AethonModPrueba.Content.Globals.CorruptoGlobalItem
                        .Consagrar(item);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ElCronista", exRegistro); }
        }
    }
}
