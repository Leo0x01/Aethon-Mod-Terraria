// ============================================================================
//  AndarEstelar — v6.211 — LA MONTURA «ANDAR ESTELAR» Y SU CONSTELACIÓN.
//
//  LA CARTA (textual, en sus partes):
//   «crea una montura que tenga dash, esta montura sera una estrellita
//    cardinal de 9 puntas luminosa y brillante que dejara un rastro de
//    polvo brilloso que seran pequeñas estrellitas de 4 puntas, esta
//    montura tendra un dash donde acelera y particulas luminosas blancas
//    se deslizan hacia atras muy rapidamente, el dash se mantiene si se
//    presiona el boton SHIFT durante 2 segundos, al presionar SHIFT
//    rapido se hace un dash normal, pero si se mantiene 2 segundo se
//    mantiene en dash y volando a esa velocidad, este vuelo de dash
//    consumirá mana a razon de 5 de mana por segundo»
//   «el sprite del item de la montura sera una estrellita cardinal de 9
//    puntas y su lore sera: *cuando se llega a este nivel dejas de ser
//    lo que eras antes y te conviertes en algo mas, perdiendo lo que te
//    hacia humano, ¿Que eres?*»
//   «el nombre de la montura sera *Andar Estelar*»
//   «estar en el modo montura pone un buff que se llama *Andar Estelar*
//    donde se potencian todos los ataques del grimorio del eterno y de
//    los minions, o sea potencia cualquier ataque con un daño adicional
//    del 10%, el buff en el jugador: dirá *en este punto solo eres
//    energia*»
//   «mientras el jugador este en el modo montura solo puede usar el
//    Grimorio del Eterno para atacar, si intenta usar otra arma
//    simplemente no pasara nada ya que no podra atacar con ningun arma,
//    bueno si puede atacar si tiene un arma con Zenith en su nombre»
//   «a los jugadores amigos y npc no hostiles les aplica un buff que se
//    llamara, *Presencia Estelar* y dira, *te encuentras en frente de
//    algo no humano*, este buff para NPC y jugadores amigables da un
//    10% de daño a todos los ataques»
//   «el icono para el buff *Presencia Estelar* y *Andar Estelar* debe
//    ser el mismo»
//
//  LA ARQUITECTURA (la casa: un archivo, una familia):
//   · AndarEstelarMount  — EL CUERPO: la estrella de 9 puntas que flota
//     (MountType), con el DASH DE DOS TIEMPOS: SHIFT corto (< 2 s) es el
//     dash normal (una embestida que se apaga); SHIFT SOSTENIDO 2 s
//     entra en EL VUELO DE DASH: velocidad mantenida mientras quede
//     maná, consumiendo 5 de maná POR SEGUNDO (300 por minuto). El
//     rastro de estrellitas de 4 puntas y las partículas blancas que se
//     deslizan hacia atrás viven aquí (deterministas, R22).
//   · AndarEstelarBuff   — EL BUFF DEL JINETE (+10 % a TODO lo que
//     ataca: el grimorio del eterno, los minions y cualquier arma
//     Zenith — la carta pide «cualquier ataque»).
//   · PresenciaEstelarBuff — EL BUFF DE LA PRESENCIA (los aliados y los
//     NPC no hostiles a 62,5 tiles: +10 % de daño — la carta).
//   · AndarEstelarItem   — EL ÍTEM que invoca (la estrellita de 9 puntas
//     con el lore de la carta).
//   · AndarEstelarPlayer — EL MODO MONTURA: la cerradura de armas (solo
//     el grimorio del eterno y las armas con «Zenith» en el nombre
//     pueden atacar), el +10 % del jinete, el libro del grimorio que
//     ORBITA al jugador o se queda a su lado (la nueva animación), y la
//     Presencia Estelar que se aplica a los cercanos.
// ============================================================================

using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonMod.Content.Mounts
{
    // ════════════════════════════════════════════════════════════════
    //  EL CUERPO — la estrella cardinal de 9 puntas
    // ════════════════════════════════════════════════════════════════
    public class AndarEstelarMount : ModMount
    {
        public override string Texture => "AethonMod/Content/Mounts/AndarEstelar_Montura";

        // ── EL DASH DE DOS TIEMPOS (la carta) ──
        /// <summary>Los ticks que SHIFT lleva presionado (el reloj del dash).</summary>
        public static int ShiftPresionado;          // por jugador no hace falta: la montura es una por jinete
        /// <summary>True durante EL VUELO DE DASH (el sostenido: 2 s y maná).</summary>
        public static bool VueloDash;
        /// <summary>El impulso del dash corto (se apaga solo).</summary>
        public static int DashCorto;
        private const int DASH_CORTO_TICKS = 22;    // ~0,37 s de embestida
        private const float VEL_DASH = 26f;         // px/t del dash (más rápido que todo el juego)
        private const float VEL_VUELO = 21f;        // px/t del vuelo sostenido (5 maná/s)
        private const int MANA_POR_TICK = 5 * 60 / 60;  // 5 por segundo (por tick de 60/s)

        public override void SetStaticDefaults()
        {
            MountData.spawnDust = DustID.Enchanted_Pink;
            MountData.buff = ModContent.BuffType<AndarEstelarBuff>();
            MountData.heightBoost = 14;
            MountData.fallDamage = 0f;
            MountData.runSpeed = 11f;
            MountData.dashSpeed = VEL_DASH;
            MountData.acceleration = 0.19f;
            MountData.jumpHeight = 14;
            MountData.jumpSpeed = 11f;
            MountData.blockExtraJumps = false;
            MountData.totalFrames = 2;               // 0 sereno · 1 el vuelo (rotada 20°)
            MountData.runningFrameCount = 2;
            MountData.flyingFrameCount = 2;
            MountData.inAirFrameCount = 2;
            MountData.idleFrameCount = 2;
            MountData.idleFrameDelay = 18;
            MountData.flyingFrameDelay = 8;
            MountData.inAirFrameDelay = 8;
            MountData.swimFrameCount = 2;
            // EL VUELO TOTAL: la estrella no toca el suelo (la carta: «volando a esa velocidad»)
            MountData.usesHover = true;

            // ── LO QUE EL JUEGO ESPERA DE TODA MONTURA (v6.214) ──
            // El juego solo los rellena para SUS monturas; una de mod debe
            // ponerlos, y SIEMPRE debajo de totalFrames:
            //  · playerYOffsets: Mount.get_PlayerOffset lee
            //    playerYOffsets[_frame] en cuanto _frame < totalFrames. Si
            //    falta o es más corto que totalFrames, montar cierra el
            //    juego (NullReference en la v6.212, IndexOutOfRange en la
            //    v6.213, que lo creó ANTES de valer 2 y quedó de largo 0).
            //  · textureWidth / textureHeight: Mount.Draw corta el frame
            //    como Rectangle(0, alto/totalFrames · frame, textureWidth,
            //    alto/totalFrames) —alto es el de LA IMAGEN, no el campo— y
            //    le quita las dos últimas filas a esa altura. El cuerpo es
            //    la tira vertical AndarEstelar_Montura_Back (tML la busca
            //    con ese nombre: {Textura}_Back).
            MountData.playerYOffsets = new int[MountData.totalFrames];
            for (int i = 0; i < MountData.playerYOffsets.Length; i++)
                MountData.playerYOffsets[i] = 4;
            MountData.textureWidth = ANCHO_FRAME;
            MountData.textureHeight = ALTO_FRAME * MountData.totalFrames;
        }

        /// <summary>El lado de UN frame del cuerpo (la tira _Back mide ancho × alto·totalFrames).</summary>
        private const int ANCHO_FRAME = 100;
        private const int ALTO_FRAME = 100;

        public override bool UpdateFrame(Player mountedPlayer, int state, Vector2 velocity)
        {
            // EL FRAME SIGUE AL DASH: sereno (0) o vuelo (1)
            mountedPlayer.mount._frame = (VueloDash || DashCorto > 0) ? 1 : 0;
            return false;   // la casa elige el frame (nada del animador por defecto)
        }

        public override void UpdateEffects(Player mountedPlayer)
        {
            try
            {
                // ══ (1) EL RELOJ DE SHIFT ══
                bool shift = Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftShift) ||
                             Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightShift);
                if (shift && mountedPlayer.whoAmI == Main.myPlayer)
                {
                    ShiftPresionado++;
                    // EL DASH CORTO salta EN EL PRESSION (una vez por presión)
                    if (ShiftPresionado == 1) DashCorto = DASH_CORTO_TICKS;
                    // ══ (2) EL VUELO DE DASH: a los 2 s sostenidos ══
                    if (ShiftPresionado >= 120 && !VueloDash &&
                        mountedPlayer.statMana > 0)
                    {
                        VueloDash = true;
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item92.WithVolumeScale(0.6f),
                            mountedPlayer.Center);
                    }
                }
                else
                {
                    // SOLTÓ SHIFT: el reloj muere y el vuelo se apaga
                    ShiftPresionado = 0;
                    VueloDash = false;
                }

                // ══ (3) EL VUELO SOSTENIDO (5 de maná por segundo) ══
                if (VueloDash)
                {
                    // EL PAGO: 5 maná/s — repartido por tick (5/60)
                    mountedPlayer.manaRegenDelay = 30;
                    float consumo = MANA_POR_TICK;
                    // cada 60 ticks exactos se descuenta el entero acumulado
                    _deudaMana += consumo;
                    if (_deudaMana >= 1f)
                    {
                        int pago = (int)_deudaMana;
                        _deudaMana -= pago;
                        mountedPlayer.statMana = System.Math.Max(0, mountedPlayer.statMana - pago);
                        if (mountedPlayer.statMana == 0)
                        {
                            VueloDash = false;   // SIN MANÁ NO HAY VUELO (la carta)
                            Terraria.Audio.SoundEngine.PlaySound(SoundID.MaxMana, mountedPlayer.Center);
                        }
                    }
                    // LA VELOCIDAD CONSTANTE del vuelo (en el rumbo que lleva)
                    Vector2 v = mountedPlayer.velocity;
                    if (v.LengthSquared() > 0.01f)
                    {
                        v = Vector2.Normalize(v) * VEL_VUELO;
                        mountedPlayer.velocity = v;
                    }
                    // EL MANÁ QUE SE VE: el destello azul de la casa cada segundo
                    if (mountedPlayer.whoAmI == Main.myPlayer && Main.GameUpdateCount % 60 == 0 && !Main.dedServ)
                    {
                        var d = Dust.NewDustPerfect(mountedPlayer.Center + new Vector2(0f, -30f),
                            DustID.ManaRegeneration, new Vector2(0f, -1.2f), 0, new Color(120, 180, 255), 0.8f);
                        d.noGravity = true;
                    }
                }
                // ══ (4) EL DASH CORTO (la embestida que se apaga) ══
                else if (DashCorto > 0)
                {
                    DashCorto--;
                    // el impulso decae suave (no un frenazo en seco)
                    float f = DashCorto / (float)DASH_CORTO_TICKS;
                    Vector2 rumbo = mountedPlayer.velocity;
                    if (rumbo.LengthSquared() > 0.01f)
                        mountedPlayer.velocity = Vector2.Normalize(rumbo) * (VEL_DASH * (0.45f + 0.55f * f));
                }

                // ══ (5) EL RASTRO (siempre en movimiento; más denso en dash) ══
                if (!Main.dedServ && mountedPlayer.whoAmI == Main.myPlayer)
                {
                    float vel = mountedPlayer.velocity.Length();
                    bool volando = VueloDash || DashCorto > 0;
                    Vector2 detras = vel > 0.01f
                        ? -Vector2.Normalize(mountedPlayer.velocity) : Vector2.UnitY;   // v6.211-b: vive en TODO el bloque
                    if (vel > 3f)
                    {
                        // EL POLVO BRILLANTE: pequeñas ESTRELLITAS DE 4 PUNTAS
                        // (DustID.Enchanted_Gold — la estrella dorada de la casa)
                        int cada = volando ? 2 : 6;
                        if (Main.GameUpdateCount % cada == 0)
                        {
                            Vector2 pos = mountedPlayer.Center + detras * 26f +
                                new Vector2(Main.rand.NextFloat(-14f, 14f), Main.rand.NextFloat(-18f, 18f));
                            var d = Dust.NewDustPerfect(pos, DustID.Enchanted_Gold,
                                detras * Main.rand.NextFloat(0.5f, 1.6f) + new Vector2(0f, -0.4f),
                                0, new Color(255, 236, 170), Main.rand.NextFloat(0.7f, 1.2f));
                            d.noGravity = true;
                            d.fadeIn = 1.3f;   // la estrellita CRECE al morir (el polvo brillante)
                        }
                        // LAS PARTÍCULAS BLANCAS DEL DASH: se deslizan hacia
                        // atrás MUY RÁPIDO (la carta) — solo en dash/vuelo
                        if (volando)
                        {
                            int nRapidas = 3;
                            for (int i = 0; i < nRapidas; i++)
                            {
                                Vector2 pos = mountedPlayer.Center +
                                    new Vector2(Main.rand.NextFloat(-22f, 22f), Main.rand.NextFloat(-26f, 26f));
                                var d = Dust.NewDustPerfect(pos, DustID.AncientLight,
                                    -mountedPlayer.velocity * 0.55f + detras * Main.rand.NextFloat(4f, 9f),
                                    0, new Color(255, 252, 244), 0.65f);
                                d.noGravity = true;
                            }
                        }
                    }
                    // LA LUZ de la estrella (luminosa y brillante — la carta)
                    Lighting.AddLight(mountedPlayer.Center, new Vector3(0.95f, 0.85f, 0.55f) * 0.9f);
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AndarEstelarMount", exRegistro); }
        }

        private static float _deudaMana;

        public override void Dismount(Player mountedPlayer, ref bool skipDust)
        {
            // AL BAJAR: el dash muere con la montura
            VueloDash = false;
            DashCorto = 0;
            ShiftPresionado = 0;
            _deudaMana = 0f;
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  EL BUFF DEL JINETE — «Andar Estelar» (+10 % a TODO ataque)
    // ════════════════════════════════════════════════════════════════
    public class AndarEstelarBuff : ModBuff
    {
        public override string Texture => "AethonMod/Content/Mounts/AndarEstelarBuff";   // EL ICONO COMPARTIDO (la carta)

        public override void SetStaticDefaults()
        {
            // LA CARTA: «los buff no es necesario decir que aumenta el
            // ataque ni nada, solo decir lo que dije que tenia que poner»
            // (DisplayName y Description viven en el .hjson — la casa)
            Main.debuff[Type] = false;
            Main.buffNoTimeDisplay[Type] = true;   // vive mientras la montura
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            // LA POTENCIA vive en AndarEstelarPlayer (el +10 % a TODO:
            // grimorio, minions y armas) — el buff solo EXISTE.
            player.GetModPlayer<AndarEstelarPlayer>().Andando = true;
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  EL BUFF DE LA PRESENCIA — «Presencia Estelar» (+10 % aliados)
    // ════════════════════════════════════════════════════════════════
    public class PresenciaEstelarBuff : ModBuff
    {
        public override string Texture => "AethonMod/Content/Mounts/AndarEstelarBuff";   // EL MISMO ICONO (la carta)

        public override void SetStaticDefaults()
        {
            // (DisplayName y Description viven en el .hjson — la casa)
            Main.debuff[Type] = false;
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            // EL +10 % del aliado (la carta: «da un 10% de daño a todos
            // los ataques») — la misma cerradura del jinete, sin la
            // restricción de armas.
            player.GetModPlayer<AndarEstelarPlayer>().Presenciado = true;
        }

        public override void Update(NPC npc, ref int buffIndex)
        {
            // LOS NPC NO HOSTILES también sienten la Presencia (la carta)
            npc.GetGlobalNPC<PresenciaEstelarGlobalNPC>().Presenciado = true;
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  EL ÍTEM — la estrellita de 9 puntas con su lore
    // ════════════════════════════════════════════════════════════════
    public class AndarEstelarItem : ModItem
    {
        public override string Texture => "AethonMod/Content/Mounts/AndarEstelarItem";

        public override void SetStaticDefaults()
        {
            // (DisplayName y Tooltip viven en el .hjson — la casa:
            //  el lore textual de la carta va allí)
            ItemID.Sets.SortingPriorityMaterials[Item.type] = 58;
        }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 25);
            Item.UseSound = SoundID.Item92;
            Item.mountType = ModContent.MountType<AndarEstelarMount>();
        }

        public override void AddRecipes()
        {
            // LA FORJA DE LA CASA: la estrella se gana con los soles del
            // grimorio (el final del camino del eterno)
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<global::AethonMod.Content.Weapons.GrimoireEternal>())
                .AddIngredient(ItemID.FallenStar, 99)
                .AddIngredient(ItemID.SoulofLight, 20)
                .AddIngredient(ItemID.SoulofNight, 20)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  EL MODO MONTURA — la cerradura, la potencia y el libro que orbita
    // ════════════════════════════════════════════════════════════════
    public class AndarEstelarPlayer : ModPlayer
    {
        /// <summary>EL MODO MONTURA vive (montado en la estrella).</summary>
        public bool Andando;
        /// <summary>La Presencia Estelar del aliado (+10 % sin cerradura).</summary>
        public bool Presenciado;

        // EL LIBRO QUE ORBITA (la nueva animación del grimorio — la carta)
        private double _libroAngulo;
        private int _libroModo;              // 0 orbita · 1 al lado
        private int _libroReloj;

        public override void ResetEffects()
        {
            bool antes = Andando;
            Andando = false;
            Presenciado = false;
            _ = antes;   // (la transición se lee en la montura)
        }

        // ── LA CERRADURA DE ARMAS (la carta: «solo puede usar el Grimorio
        //    del Eterno para atacar […] si puede atacar si tiene un arma
        //    con Zenith en su nombre») ──
        public override bool CanUseItem(Item item)
        {
            if (!Andando) return true;
            // EL GRIMORIO DEL ETERNO: siempre
            if (item.type == ModContent.ItemType<global::AethonMod.Content.Weapons.GrimoireEternal>())
                return true;
            // LAS ARMAS ZENITH (la carta): por NOMBRE, con la cultura actual
            string nombre = Lang.GetItemNameValue(item.type);
            if (nombre != null && nombre.IndexOf("Zenith", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            // TODO LO DEMÁS: no pasa nada (la carta)
            return false;
        }

        // ── LA POTENCIA: +10 % A TODO (jinete y presenciado — la carta) ──
        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (Andando || Presenciado) modifiers.FinalDamage *= 1.10f;
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (Andando || Presenciado) modifiers.FinalDamage *= 1.10f;
        }

        // ── LA PRESENCIA ESTELAR: cada medio segundo, los aliados y los
        //    NPC no hostiles a 62,5 tiles (1250 px) la reciben (la carta) ──
        public override void PostUpdate()
        {
            if (!Andando) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;   // solo la autoridad reparte
            if (Main.GameUpdateCount % 30 != 0) return;

            int buffPresencia = ModContent.BuffType<PresenciaEstelarBuff>();
            int duracion = 90;   // 1,5 s: se renueva mientras estén cerca
            // LOS JUGADORES AMIGOS (no uno mismo — el jinete tiene el suyo)
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player otro = Main.player[i];
                if (i == Player.whoAmI || otro == null || !otro.active || otro.dead) continue;
                if (Vector2.DistanceSquared(otro.Center, Player.Center) > 1250f * 1250f) continue;
                otro.AddBuff(buffPresencia, duracion);
            }
            // LOS NPC NO HOSTILES (la carta: pueblo y bestias tranquilas)
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                // LOS NO HOSTILES (la carta): pueblo, crítters y aliados
                if (n == null || !n.active || !n.friendly && !n.townNPC && n.catchItem <= 0 &&
                    !NPCID.Sets.CountsAsCritter[n.type]) continue;
                if (n.boss) continue;
                if (Vector2.DistanceSquared(n.Center, Player.Center) > 1250f * 1250f) continue;
                n.AddBuff(buffPresencia, duracion);
            }
        }

        // ── EL LIBRO DEL GRIMORIO EN EL MODO MONTURA (la carta: «el
        //    grimorio sale con una nueva animacion en donde estaria
        //    rodeando al jugador o a veces quedándose cerca a su lado») ──
        public override void ModifyDrawInfo(ref PlayerDrawSet drawInfo)
        {
            if (!Andando || Main.dedServ) return;
            try
            {
                _libroReloj++;
                if (_libroReloj % 240 == 0)   // cada 4 s cambia el ánimo del libro
                    _libroModo = Main.rand.Next(2);
                _libroAngulo += _libroModo == 0 ? 0.055 : 0.012;

                // EL PUESTO del libro: orbitando (radio 56) o al lado (flotando)
                Vector2 puesto;
                if (_libroModo == 0)
                    puesto = Player.Center + new Vector2(MathF.Cos((float)_libroAngulo),
                        MathF.Sin((float)_libroAngulo) * 0.72f) * 56f;
                else
                    puesto = Player.Center + new Vector2(Player.direction * 42f,
                        -8f + MathF.Sin((float)_libroReloj * 0.08f) * 7f);

                // LA CARNE del dibujo: solo la ESTELA del libro (el sprite
                // del grimorio entero vive en su proyectil — aquí solo la
                // PRESENCIA: un halo dorado y las hojas de luz)
                if (!Main.dedServ && Main.rand.NextBool(3))
                {
                    var d = Dust.NewDustPerfect(puesto, DustID.Enchanted_Gold,
                        new Vector2(0f, -0.6f), 0, new Color(255, 224, 150), 0.6f);
                    d.noGravity = true;
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AndarEstelarPlayer", exRegistro); }
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  LA PRESENCIA EN LOS NPC — el +10 % de los no hostiles
    // ════════════════════════════════════════════════════════════════
    public class PresenciaEstelarGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public bool Presenciado;

        public override void ResetEffects(NPC npc)
        {
            Presenciado = false;
        }

        public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
        {
            // LOS NO HOSTILES NO GOLPEAN JUGADORES: este gancho existe por
            // si un NPC pacífico se vuelve hostil CON la presencia encima
            if (Presenciado) modifiers.FinalDamage *= 1.10f;
        }

        public override void ModifyHitNPC(NPC npc, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (Presenciado) modifiers.FinalDamage *= 1.10f;
        }
    }
}
