// ============================================================================
//  AndarEstelar — v6.215 — LA MONTURA «ANDAR ESTELAR»: EL DESTELLO QUE
//  VUELA COMO UNA ESCOBA.
//
//  LA CARTA (textual, en sus partes):
//   «la montura debe funcionar igual que la escoba de bruja de terraria»
//   «la montura NO sera una estrellita […] sera un destello de luz igual
//    a la mascota Pequeño Fragmento de Aethon, con brillitos de soles
//    rúnicos»
//   «al usar la montura el jugador desaparece (se convierte en la
//    montura)»
//   «el grimorio del eterno sale con una nueva animacion en donde
//    estaria rodeando al jugador o a veces quedándose cerca a su lado»
//   (v6.211, vigente) «esta montura tendra un dash donde acelera […]
//    el dash se mantiene si se presiona el boton SHIFT durante 2
//    segundos […] este vuelo de dash consumirá mana a razon de 5 de
//    mana por segundo» — EL DASH DE SHIFT SE CONSERVA: es la
//    característica especial de esta montura (carta de la v6.215).
//
//  LA ARQUITECTURA (la casa: un archivo, una familia):
//   · AndarEstelarMount  — EL CUERPO: EL VUELO DE LA ESCOBA (montura 23
//     del juego, copiada campo por campo del Mount.Initialize real) con
//     EL DASH DE DOS TIEMPOS encima: SHIFT corto (< 2 s) es el dash
//     normal; SHIFT SOSTENIDO 2 s mantiene el vuelo de dash (5 maná/s).
//     EL DESTELLO: el mismo dibujo de la mascota (DestelloAethon, el
//     helper compartido) con brillitos de soles rúnicos (SigiloLib.
//     SelloSolar) — NO hay estrella sprite: la textura _Back queda
//     INVISIBLE y el cuerpo ES LA LUZ.
//   · AndarEstelarBuff   — EL BUFF DEL JINETE (+10 % a TODO lo que
//     ataca: el grimorio del eterno, los minions y cualquier arma
//     Zenith).
//   · PresenciaEstelarBuff — EL BUFF DE LA PRESENCIA (los aliados y los
//     NPC no hostiles a 62,5 tiles: +10 % de daño).
//   · AndarEstelarItem   — EL ÍTEM que invoca (la estrellita de 9 puntas
//     con el lore de la carta).
//   · AndarEstelarPlayer — EL MODO MONTURA: la cerradura de armas (solo
//     el grimorio del eterno y las «Zenith»), el +10 % del jinete, EL
//     JUGADOR QUE DESAPARECE (todas las capas del dibujo del jugador se
//     esconden al montar — la carta: «el jugador desaparece, se
//     convierte en la montura»), el libro del grimorio en MODO MONTURA
//     (rodea al jugador o se queda a su lado) y la Presencia Estelar.
// ============================================================================

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Mounts
{
    // ════════════════════════════════════════════════════════════════
    //  EL CUERPO — el destello de luz que vuela como la escoba (23)
    // ════════════════════════════════════════════════════════════════
    public class AndarEstelarMount : ModMount
    {
        public override string Texture => "AethonMod/Content/Mounts/AndarEstelar_Montura";

        // ── EL DASH DE DOS TIEMPOS (la carta — SE CONSERVA) ──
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

        /// <summary>El lado de UN frame de la tira (la textura es invisible: solo la audita el juego).</summary>
        private const int ANCHO_FRAME = 100;
        private const int ALTO_FRAME = 100;

        // ── EL RASTRO del destello (las posiciones recientes: los
        //    corazones dorados del vuelo — los mismos del helper) ──
        public static readonly Vector2[] Rastro = new Vector2[6];
        private static int _tickRastro;

        public override void SetStaticDefaults()
        {
            // ════════════════════════════════════════════════════════
            //  v6.215 — LA CARTA: «la montura debe funcionar IGUAL que
            //  la escoba de bruja de terraria». No «parecida»: IGUAL.
            //  Éstos son LOS NÚMEROS DE LA ESCOBA (montura 23),
            //  copiados uno a uno del Terraria.Mount.Initialize real
            //  (leídos con el desensamblador de la casa — il_dump):
            //  heightBoost 0 · flightTimeMax 320 · fatigueMax 320 ·
            //  fallDamage 0 · usesHover true · runSpeed 9 · dashSpeed
            //  9 · acceleration 0.16 · jumpHeight 10 · jumpSpeed 4 ·
            //  blockExtraJumps TRUE · spawnDust 43 (sin gravedad) ·
            //  xOffset −2 · bodyFrame 0 · yOffset 8 · head 0 · frames
            //  de la escoba: todo 1, salvo inAir (6 c/8 de delay).
            //  LA EXENCIÓN DE FATIGA de la escoba (vuela SIN cansarse:
            //  Hover no le cobra _flyTime ni _fatigue) vive en el
            //  método PRIVADO Mount.DoesHoverIgnoresFatigue, que solo
            //  la concede a las monturas 7, 8, 12, 23, 44 y 49: la
            //  nuestra entra por EL GANCHO de abajo (mismo trato).
            // ════════════════════════════════════════════════════════
            MountData.buff = ModContent.BuffType<AndarEstelarBuff>();
            MountData.heightBoost = 0;              // la escoba no levanta al jinete
            MountData.fallDamage = 0f;              // la escoba no daña al caer
            MountData.usesHover = true;             // EL VUELO DE LA ESCOBA (sube/baja con el ratón)
            MountData.runSpeed = 9f;                // la escoba
            MountData.dashSpeed = 9f;               // la escoba (¡el SHIFT es de la casa!)
            MountData.acceleration = 0.16f;          // la escoba
            MountData.jumpHeight = 10;              // la escoba
            MountData.jumpSpeed = 4f;               // la escoba
            MountData.blockExtraJumps = true;        // la escoba (el salto del jinete no apila)
            MountData.spawnDust = DustID.Enchanted_Pink;  // el polvo al invocar (43 en la escoba)
            MountData.spawnDustNoGravity = true;
            MountData.totalFrames = 2;               // la tira es de 2 frames (invisible al dibujar)

            // ── LOS FRAMES, como la escoba: quietos en el suelo, SOLO
            //    el aire anima (la escoba: 6 frames cada 8 ticks) ──
            MountData.standingFrameCount = 1;
            MountData.standingFrameDelay = 0;
            MountData.standingFrameStart = 0;
            MountData.runningFrameCount = 1;
            MountData.runningFrameDelay = 0;
            MountData.runningFrameStart = 0;
            MountData.flyingFrameCount = 1;
            MountData.flyingFrameDelay = 0;
            MountData.flyingFrameStart = 0;
            MountData.inAirFrameCount = 2;           // la tira de la casa (la escoba: 6)
            MountData.inAirFrameDelay = 8;           // la escoba
            MountData.inAirFrameStart = 0;
            MountData.idleFrameCount = 0;
            MountData.idleFrameDelay = 0;
            MountData.idleFrameStart = 0;
            MountData.idleFrameLoop = true;
            MountData.swimFrameCount = 0;
            MountData.swimFrameDelay = 0;
            MountData.swimFrameStart = 0;

            // ── LO QUE EL JUEGO ESPERA DE TODA MONTURA (v6.214) ──
            // El juego solo los rellena para SUS monturas; una de mod debe
            // ponerlos, y SIEMPRE debajo de totalFrames:
            //  · playerYOffsets: Mount.get_PlayerOffset lee
            //    playerYOffsets[_frame] en cuanto _frame < totalFrames. Si
            //    falta o es más corto que totalFrames, montar cierra el
            //    juego (NullReference en la v6.212, IndexOutOfRange en la
            //    v6.213). La escoba los usa TODOS en 6: el jinete SE PISA
            //    el cuerpo de la escoba — el nuestro es INVISIBLE y el
            //    jinete no se dibuja: 0 en todos (nadie se sienta en la luz).
            //  · textureWidth / textureHeight: Mount.Draw corta el frame
            //    como Rectangle(0, alto/totalFrames · frame, textureWidth,
            //    alto/totalFrames) —alto es el de LA IMAGEN, no el campo—.
            MountData.playerYOffsets = new int[MountData.totalFrames];
            for (int i = 0; i < MountData.playerYOffsets.Length; i++)
                MountData.playerYOffsets[i] = 0;
            MountData.xOffset = -2;                  // la escoba
            MountData.bodyFrame = 0;                 // la escoba
            MountData.yOffset = 8;                   // la escoba
            MountData.playerHeadOffset = 0;          // la escoba
            MountData.textureWidth = ANCHO_FRAME;
            MountData.textureHeight = ALTO_FRAME * MountData.totalFrames;

            // ════════════════════════════════════════════════════════
            //  EL GANCHO DE LA EXENCIÓN — v6.215. La escoba vuela sin
            //  cansarse porque Mount.Hover le PERDONA el _flyTime y el
            //  _fatigue (¿DoesHoverIgnoresFatigue? → true para 7, 8,
            //  12, 23, 44 y 49 — leído en el desensamblado real). El
            //  número de NUESTRA montura no está en esa lista, así que
            //  la casa lo ENTRA por un detour del método privado
            //  (MonoModHooks.Add, la vía oficial de tML): el juego
            //  pregunta y la casa contesta «sí, es de las mías». Sin
            //  esto el vuelo se caería a los 320 ticks (5,3 s), como
            //  le pasa a una montura de mod común — y la carta pide
            //  IGUAL que la escoba. try/catch: si un tML futuro cambia
            //  el método, el mod VIVE (vuela con fatiga) y el fallo se
            //  registra (RegistroSistema.Fallo).
            // ════════════════════════════════════════════════════════
            try
            {
                var metodo = typeof(Terraria.Mount).GetMethod("DoesHoverIgnoresFatigue",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Public);
                if (metodo != null)
                {
                    var gancho = (Func<Func<Terraria.Mount, bool>, Terraria.Mount, bool>)
                        ((orig, m) => m.Type == Type || orig(m));
                    Terraria.ModLoader.MonoModHooks.Add(metodo, gancho);
                }
                else
                {
                    global::AethonMod.Content.Systems.RegistroSistema.Fallo(
                        "AndarEstelarMount",
                        new System.Exception("DoesHoverIgnoresFatigue no existe en este tML: el vuelo tendrá fatiga"));
                }
            }
            catch (System.Exception exGancho)
            {
                global::AethonMod.Content.Systems.RegistroSistema.Fallo("AndarEstelarMount", exGancho);
            }
        }

        // ── EL ANIMADOR DEL JUEGO, SIN CERROJO (v6.215) ──
        // v6.211-devolvía-false: el animador de la casa congelaba el
        // _frameState en 0 y EL HOVER DE LA ESCOBA NUNCA ARRANCABA (el
        // aire es estado 2; Hover solo actúa en 2/4 — la CAUSA RAÍZ del
        // «vuela distinto»). Ahora el juego MANTIENE el estado (como
        // con la escoba) y la casa solo ELIGE el frame de la tira.
        public override bool UpdateFrame(Player mountedPlayer, int state, Vector2 velocity)
        {
            // EL FRAME SIGUE AL DASH: sereno (0) o vuelo (1)
            mountedPlayer.mount._frame = (VueloDash || DashCorto > 0) ? 1 : 0;
            return true;    // el juego anima (el estado del aire es SUYO)
        }

        public override void UpdateEffects(Player mountedPlayer)
        {
            try
            {
                // ══ (1) EL RELOJ DE SHIFT (LA CARTA: SE CONSERVA) ══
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

                // ══ (5) EL RASTRO DEL DESTELLO (las posiciones para los
                //     corazones dorados del helper — cada 3 ticks, como
                //     la mascota) ══
                if (!Main.dedServ)
                {
                    if (++_tickRastro >= 3)
                    {
                        _tickRastro = 0;
                        for (int r = Rastro.Length - 1; r > 0; r--)
                            Rastro[r] = Rastro[r - 1];
                        Rastro[0] = mountedPlayer.Center;
                    }

                    // EL POLVO BRILLANTE: pequeñas ESTRELLITAS DE 4 PUNTAS
                    // (la carta v6.211 — el rastro del destello de luz)
                    float vel = mountedPlayer.velocity.Length();
                    bool volando = VueloDash || DashCorto > 0;
                    Vector2 detras = vel > 0.01f
                        ? -Vector2.Normalize(mountedPlayer.velocity) : Vector2.UnitY;
                    if (mountedPlayer.whoAmI == Main.myPlayer && vel > 3f)
                    {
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

                    // ══ (6) LOS BRILLITOS DE SOLES RÚNICOS (la carta
                    //     v6.215: «con brillitos de soles rúnicos») — el
                    //     sello solar pequeño de la casa estampándose y
                    //     apagándose alrededor del destello. v6.215-b: SOLO
                    //     se ANOTAN aquí (posiciones y nacimiento —
                    //     simulación); EL DIBUJO vive en DrawPlayer junto
                    //     al destello (SelloSolar llena el BÚFER de la
                    //     casa: llamarlo desde UpdateEffects violaría el
                    //     contrato del lote cada tick en el cliente). ══
                    if (mountedPlayer.whoAmI == Main.myPlayer &&
                        (Main.GameUpdateCount % 22 == 0 || volando && Main.GameUpdateCount % 9 == 0))
                    {
                        Soles.Add((mountedPlayer.Center + new Vector2(
                            Main.rand.NextFloat(-30f, 30f), Main.rand.NextFloat(-30f, 30f)),
                            Main.GlobalTimeWrappedHourly));
                    }
                    for (int s = Soles.Count - 1; s >= 0; s--)
                    {
                        if (Main.GlobalTimeWrappedHourly - Soles[s].inicio > 0.55f) Soles.RemoveAt(s);
                    }

                    // ══ (7) LA LUZ DEL DESTELLO (la misma de la mascota:
                    //     1.35/1.15/0.78 — el rango de un antorcha solar) ══
                    Lighting.AddLight(mountedPlayer.Center, 1.35f, 1.15f, 0.78f);
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AndarEstelarMount", exRegistro); }
        }

        private static float _deudaMana;
        /// <summary>v6.215 — LAS NOTAS DE LOS SOLES RÚNICOS (posiciones y nacimiento);
        /// las dibuja DrawPlayer con el destello (la simulación no dibuja).</summary>
        public static readonly List<(Vector2 pos, float inicio)> Soles = new List<(Vector2, float)>();

        public override void Dismount(Player mountedPlayer, ref bool skipDust)
        {
            // AL BAJAR: el dash muere con la montura
            VueloDash = false;
            DashCorto = 0;
            ShiftPresionado = 0;
            _deudaMana = 0f;
            Array.Clear(Rastro, 0, Rastro.Length);
            Soles.Clear();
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
    //  EL MODO MONTURA — la desaparición, la cerradura, la potencia
    //  y el libro que rodea al jinete
    // ════════════════════════════════════════════════════════════════
    public class AndarEstelarPlayer : ModPlayer
    {
        /// <summary>EL MODO MONTURA vive (montado en el destello).</summary>
        public bool Andando;
        /// <summary>La Presencia Estelar del aliado (+10 % sin cerradura).</summary>
        public bool Presenciado;

        /// <summary>v6.215 — ¿ESTE jugador cabalga el destello? El dibujo NO
        /// puede depender del orden del tick: mount.Active lo sabe SIEMPRE
        /// (la sonda del arnés pilló a Andando en false al dibujar en el
        /// server: los buffs corren después del reset — montado es montado).</summary>
        internal static bool Montado(Player p)
            => p != null && p.mount.Active &&
               p.mount.Type == ModContent.MountType<AndarEstelarMount>();

        // ── EL LIBRO EN MODO MONTURA (la nueva animación de la carta:
        //    «rodeando al jugador o a veces quedándose cerca a su lado»).
        //    El PUESTO se calcula AQUÍ (la lógica es del jugador); el
        //    DIBUJO vive en la capa GrimorioMonturaLayer (debajo). ──
        internal double _libroAngulo;
        internal int _libroModo;              // 0 rodea · 1 al lado
        internal int _libroReloj;

        public override void ResetEffects()
        {
            bool antes = Andando;
            Andando = false;
            Presenciado = false;
            if (antes) { _libroAngulo = 0; _libroModo = 0; _libroReloj = 0; }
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
        public override void PreUpdate()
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

        // ── EL RELOJ DEL LIBRO (el puesto lo dibuja la capa) ──
        public override void PostUpdate()
        {
            if (!Andando || Main.dedServ) return;
            try
            {
                _libroReloj++;
                if (_libroReloj % 240 == 0)   // cada 4 s cambia el ánimo del libro
                    _libroModo = Main.rand.Next(2);
                _libroAngulo += _libroModo == 0 ? 0.055 : 0.012;
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AndarEstelarPlayer", exRegistro); }
        }

        // ════════════════════════════════════════════════════════════
        //  v6.215 — EL JUGADOR DESAPARECE (la carta: «al usar la
        //  montura el jugador desaparece, se convierte en la montura»).
        //  LA VÍA OFICIAL: PlayerDrawLayerLoader.GetDrawLayers llama
        //  PlayerLoader.HideDrawLayers ANTES de dibujar capa por capa
        //  (leído en el desensamblado real) — ahí la casa esconde TODAS
        //  las capas del jugador y de la montura (el cuerpo ES el
        //  destello de luz, dibujado aparte en DrawPlayer).
        //  LAS EXCEPCIONES:
        //   · headOnlyRender (el busto del mapa y del inventario): el
        //     jinete SIGUE SIENDO ÉL en la interfaz — la desaparición
        //     es del MUNDO, no del personaje (y una interfaz sin cara
        //     rompería el mapa del juego).
        //   · dead / stoned: el cadáver y la estatua del juego se
        //     dibujan por su propio camino (DrawPlayerFull no pasa por
        //     capas cuando estás muerto o petrificado) — nadie debería
        //     INVISIBLEARSE al morir: se vería el destello flotando con
        //     un cadáver invisible debajo.
        //   · ghost y el resto de copias del jugador (armaduras de
        //     sombra, esquiva, etc.) llaman a este mismo camino: al
        //     estar montado esas copias no existen (no hay sets de
        //     sombra que se dibujen MIENTRAS vuelas el destello… y si
        //     los hay, también son EL destello).
        // ════════════════════════════════════════════════════════════
        public override void HideDrawLayers(PlayerDrawSet drawInfo)
        {
            if (!(Andando || Montado(drawInfo.drawPlayer)) || drawInfo.drawPlayer != Player) return;   // solo EL JINETE
            if (drawInfo.headOnlyRender) return;                     // el busto de la interfaz vive
            Player p = drawInfo.drawPlayer;
            if (p.dead || p.stoned) return;                           // el cuerpo vuelve para morir

            // TODAS las capas registradas (las del juego Y las de mods —
            // DrawOrder es el arreglo completo que GetDrawLayers recorre)
            var capas = Terraria.ModLoader.PlayerDrawLayerLoader.DrawOrder;
            if (capas != null)
            {
                for (int i = 0; i < capas.Count; i++)
                {
                    var capa = capas[i];
                    if (capa == null) continue;
                    // EL LIBRO DEL GRIMORIO EN MODO MONTURA SE DIBUJA
                    // (la carta): el grimorio acompaña al jinete.
                    if (capa is GrimorioMonturaLayer) continue;
                    capa.Hide();
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        //  v6.215 — EL DESTELLO DEL CUERPO. DrawPlayer corre dentro de
        //  DrawPlayerFull DESPUÉS del Begin del pase de jugador
        //  (AlphaBlend + Main.Transform, leído en el desensamblado) —
        //  EL CONTRATO DE LA CASA: cerrar ese lote, volar NUESTRO
        //  aditivo con la matriz del mundo (GameViewMatrix) y reabrir
        //  el lote del pase EXACTO (ReabrirLoteVanilla: AlphaBlend +
        //  Main.Transform). La primera copia (i==0) es el CUERPO; las
        //  demás (sombras de armadura, esquivas) NO: el destello ES
        //  UNO (el jinete no deja copias de luz).
        //  LA SINTONÍA CON LA MASCOTA: mismo reloj, mismo latido, mismo
        //  estirón al correr, misma inclinación al vuelo — ES SU
        //  RETRATO, y el rastro de corazones del vuelo también vive.
        // ════════════════════════════════════════════════════════════
        public override void DrawPlayer(Terraria.Graphics.Camera camera)
        {
            if (Main.dedServ || !(Andando || Montado(Player)) || Player.dead || Player.stoned) return;
            try
            {
                // EL DESTELLO DEL CUERPO (el mismo dibujo de la mascota)
                float t = Main.GlobalTimeWrappedHourly;
                float velocidad = Player.velocity.Length();
                float inclinacion = MathHelper.Clamp(Player.velocity.X * 0.018f, -0.30f, 0.30f);
                float estiro = 1f + MathHelper.Clamp(velocidad * 0.010f, 0f, 0.22f);
                float animo = AndarEstelarMount.VueloDash || AndarEstelarMount.DashCorto > 0 ? 1.8f : 1f;

                VFXCore.CerrarLoteSiAbierto();      // el lote del pase (sonda: solo si está vivo)
                try
                {
                    VFXCore.Begin();
                    DestelloAethon.Dibujar(Player.Center, t, inclinacion, estiro, animo,
                        1f, 1f, 1f, AndarEstelarMount.Rastro, velocidad);

                    // LOS BRILLITOS DE SOLES RÚNICOS (la carta): el sello
                    // solar pequeño estampándose y apagándose alrededor del
                    // destello — se dibujan AQUÍ, en el mismo lote aditivo
                    // del cuerpo (v6.215-b: antes vivían en UpdateEffects y
                    // tocaban el búfer de dibujo desde la simulación).
                    foreach (var sol in AndarEstelarMount.Soles)
                    {
                        float edad = t - sol.inicio;
                        if (edad <= 0f || edad > 0.55f) continue;
                        SigiloLib.SelloSolar(sol.pos, 10f + 14f * edad, t,
                            (int)(sol.inicio * 97f),
                            alpha: 0.55f * (1f - edad / 0.55f), giro: 0.55f);
                    }

                    VFXCore.FlushAdditive(null, false);   // el lote del pase YA está cerrado
                }
                catch { VFXCore.CerrarLoteSiAbierto(); }
                VFXCore.ReabrirLoteVanilla();        // el pase del jugador vuelve, tal cual estaba
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AndarEstelarPlayer", exRegistro); }
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  EL GRIMORIO EN MODO MONTURA — el libro que RODEA al jinete o
    //  se queda a su lado (la carta), dibujado como DrawData del
    //  jugador (el camino oficial — como GrimorioFlotante, su hermano
    //  del suelo). Va en AfterParent(MountFront): flota POR ENCIMA del
    //  destello.
    // ════════════════════════════════════════════════════════════════
    public class GrimorioMonturaLayer : PlayerDrawLayer
    {
        private static Microsoft.Xna.Framework.Graphics.Texture2D _libro;

        public override Position GetDefaultPosition()
            => new AfterParent(PlayerDrawLayers.MountFront);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
        {
            Player p = drawInfo.drawPlayer;
            if (p == null || !p.active || p.dead || p.stoned) return false;
            return p.GetModPlayer<AndarEstelarPlayer>().Andando || AndarEstelarPlayer.Montado(p);
        }

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            Player p = drawInfo.drawPlayer;
            var mp = p.GetModPlayer<AndarEstelarPlayer>();
            float t = Main.GlobalTimeWrappedHourly + p.whoAmI * 1.7f;

            // EL PUESTO: rodeando (elipse 60×43) o al lado (flotando)
            Vector2 puesto;
            if (mp._libroModo == 0)
                puesto = p.Center + new Vector2(MathF.Cos((float)mp._libroAngulo),
                    MathF.Sin((float)mp._libroAngulo) * 0.72f) * 60f;
            else
                puesto = p.Center + new Vector2(p.direction * 46f,
                    -10f + MathF.Sin(mp._libroReloj * 0.08f) * 7f);
            puesto += new Vector2(0f, p.gfxOffY);

            try
            {
                if (_libro == null)
                    _libro = ModContent.Request<Microsoft.Xna.Framework.Graphics.Texture2D>(
                        "AethonMod/Content/Weapons/GrimorioHambrientoNervioso").Value;

                Vector2 pos = puesto - Main.screenPosition;
                var orig = _libro.Size() * 0.5f;
                float esc = 0.9f;
                float dirX = p.direction == 1 ? 1f : -1f;
                float tilt = 0.10f * MathF.Sin(t * 0.9f);

                // EL HALO del libro (la casa: el mismo del GrimorioFlotante)
                var glow = VFXCore.SoftGlow;
                var origG = glow.Size() * 0.5f;
                drawInfo.DrawDataCache.Add(new DrawData(
                    glow, pos, null, new Color(150, 90, 220) * 0.30f, 0f,
                    origG, 1.1f, SpriteEffects.None, 0f));

                // EL LIBRO (el sprite del Nervioso — la misma fuente del Eterno)
                drawInfo.DrawDataCache.Add(new DrawData(
                    _libro, pos, null, Color.White, tilt, orig,
                    esc * dirX, SpriteEffects.None, 0f));
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("GrimorioMonturaLayer", exRegistro); }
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
