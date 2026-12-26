// ============================================================================
//  AndarEstelar — v6.217 — LA MONTURA «ANDAR ESTELAR»: EL DESTELLO QUE
//  VUELA COMO UNA ESCOBA.
//
//  LA CARTA (textual, en sus partes):
//   «la montura debe funcionar igual que la escoba de bruja de terraria»
//   «la montura NO sera una estrellita […] sera un destello de luz igual
//    a la mascota Pequeño Fragmento de Aethon, con brillitos de soles
//    rúnicos»
//   «al usar la montura el jugador desaparece (se convierte en la
//    montura)»
//   (v6.216) «el grimorio no entra en modo montura, pero esta bien asi
//    […] quitalo que no es necesario» — LA CAPA DEL LIBRO SE RETIRA.
//   (v6.216) «la montura al moverse tiene particulas amarillas, deben
//    ser entre moradas y blancas» — el polvo pasa del dorado al
//    VIOLETA/BLANCO.
//   (v6.216) «el dash ya no sera con SHIFT, ahora sera tocando 2 veces
//    el boton para la direccion que quieres que vaya la montura, o sea
//    las teclas WASD» + «que gaste 200 de mana la primera vez que se
//    activa y ya luego que no gaste mas mana hasta que no se vuelva a
//    activar» + «dale a la montura un poco mas de velocidad, tal vez un
//    10% mas de velocidad» + «cuando haga el Dash necesita particulas
//    que reflejen su velocidad de movimiento».
//   (v6.216) «la montura tiene como pequeñas explosiones o apariciones
//    donde salen circulos runicos, eso quitalo».
//   ── LA CARTA v6.217 (la revisión) ──
//   «al hacer dash la montura solo avanza en esa dirección y no se puede
//    mover ni cambiar de dirección hasta que termina → el dash no debe
//    bloquear el control»: EL RUMBO SE GUIÑA tick a tick con el control
//    (diagonales incluidas) y la embestida TERMINA SOLA.
//   «la montura no tiene vuelo infinito, después de un tiempo se
//    desactiva → debe tener uso/vuelo infinito mientras esté activa»:
//    el reloj del buff de montura se repone cada tick (la causa raíz era
//    el AddBuff de 60 s de Mount.SetMount, que el buff de mod jamás
//    renovaba).
//   «ahora tiene pequeños círculos rúnicos girando (incorrecto). Deben
//    ser 2 anillos rúnicos solares orbitándola, no pequeños anillos dando
//    vueltas. Los anillos deben colocarse/orientarse igual que en los
//    "Soles Rúnicos"»: LOS DOS PRIMEROS AROS del sistema de anillos de
//    los Soles Rúnicos (LibreriaDeSigilos.SistemaAnillos, tier 2) orbitando el
//    destello.
//
//  LA ARQUITECTURA (la casa: un archivo, una familia):
//   · MonturaAndarEstelar  — EL CUERPO: EL VUELO DE LA ESCOBA (montura 23
//     del juego, copiada campo por campo del Mount.Initialize real) con
//     EL DASH DE DOBLE-TAP WASD encima (la carta v6.216).
//     EL DESTELLO: el mismo dibujo de la mascota (DestelloAethon, el
//     helper compartido) — NO hay estrella sprite: la textura _Back
//     queda INVISIBLE y el cuerpo ES LA LUZ. Los DOS ANILLOS rúnicos
//     solares del sistema de los Soles Rúnicos la orbitan (lo que la
//     distingue de la mascota).
//   · EstadoAndarEstelar   — EL BUFF DEL JINETE (+10 % a TODO lo que
//     ataca: el grimorio del eterno, los minions y cualquier arma
//     Zenith).
//   · EstadoPresenciaEstelar — EL BUFF DE LA PRESENCIA (los aliados y los
//     NPC no hostiles a 62,5 tiles: +10 % de daño).
//   · AndarEstelar   — EL ÍTEM que invoca (la estrellita de 9 puntas
//     con el lore de la carta).
//   · JugadorAndarEstelar — EL MODO MONTURA: la cerradura de armas (solo
//     el grimorio del eterno y las «Zenith»), el +10 % del jinete, EL
//     JUGADOR QUE DESAPARECE (todas las capas del dibujo del jugador se
//     esconden al montar) y la Presencia Estelar.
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
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Mounts
{
    // ════════════════════════════════════════════════════════════════
    //  EL CUERPO — el destello de luz que vuela como la escoba (23)
    // ════════════════════════════════════════════════════════════════
    public class MonturaAndarEstelar : ModMount
    {
        public override string Texture => "AethonModPrueba/Content/Mounts/AndarEstelar_Montura";

        // ── EL DASH DE DOBLE-TAP (la carta v6.216: «tocando 2 veces el
        //    boton para la direccion que quieres que vaya la montura, o
        //    sea las teclas WASD») ──
        /// <summary>El tick del último tap de cada dirección (W/A/S/D — el reloj del doble-tap).</summary>
        /// <summary>True durante EL VUELO DE DASH (el sostenido del doble-tap, sin maná continuo).</summary>
        public static bool VueloDash;
        /// <summary>El RUMBO del dash activo (vector UNITARIO: hacia dónde
        /// va la embestida). v6.217 — YA NO ES UN CANDADO: cada tick el rumbo
        /// se GUIÑA con el control del jinete (la carta: «el dash no debe
        /// bloquear el control»).</summary>
        public static Vector2 DashRumbo = -Vector2.UnitY;
        /// <summary>El impulso del dash corto (se apaga solo).</summary>
        public static int DashCorto;
        private const int DASH_CORTO_TICKS = 22;    // ~0,37 s de embestida
        private const float VEL_DASH = 26f;         // px/t del arranque del dash
        private const float VEL_CRUCERO = 9.9f;    // px/t al soltar el dash (la velocidad de la escoba +10 %: sin frenazo en seco)
        private const int MANA_ACTIVACION = 200;    // LA CARTA: 200 UNA vez por activación
        private const double TAP_VENTANA = 0.29;    // s entre tap y tap (el doble-tap)
        /// <summary>El tick del último tap de cada dirección (el reloj del doble-tap).</summary>
        private static readonly int[] _ultimoTap = new int[4];
        /// <summary>El estado anterior de cada gatillo (para el flanco del tap).</summary>
        private static readonly bool[] _tapAntes = new bool[4];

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
            MountData.buff = ModContent.BuffType<EstadoAndarEstelar>();
            MountData.heightBoost = 0;              // la escoba no levanta al jinete
            MountData.fallDamage = 0f;              // la escoba no daña al caer
            MountData.usesHover = true;             // EL VUELO DE LA ESCOBA (sube/baja con el ratón)
            // v6.216 — LA CARTA: «la montura no tiene vuelo infinto,
            // tras un tiempo esta se desactiva y esta mal, debes darle
            // vuelo infinito». El reloj de vuelo: ENORME (un seguro
            // más; el que de verdad apagaba la montura era el reloj del
            // BUFF de montura — véase EstadoAndarEstelar.Update).
            MountData.flightTimeMax = int.MaxValue;  // el reloj de vuelo: ENORME
            MountData.runSpeed = 9f;                // la escoba + el 10 % de la carta v6.216 (abajo, en vivo)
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
                    global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo(
                        "MonturaAndarEstelar",
                        new System.Exception("DoesHoverIgnoresFatigue no existe en este tML: el vuelo tendrá fatiga"));
                }
            }
            catch (System.Exception exGancho)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("MonturaAndarEstelar", exGancho);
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
                // ══ (0) EL RELOJ DE VUELO LLENO — el reloj de vuelo del
                //     jinete se mantiene LLENO mientras la montura viva
                //     (el segundo seguro; el primero es el gancho de la
                //     exención de fatiga de SetStaticDefaults).
                //     (v6.217 — LA ACLARACIÓN: esto NO era lo que
                //     «desactivaba la montura tras un tiempo» — ese reloj
                //     no es el que la apagaba. La causa raíz era el buff de
                //     60 s de Mount.SetMount, que el buff de mod jamás
                //     renovaba: la cura vive en EstadoAndarEstelar.Update.
                //     Esto se queda como seguro del vuelo.) ══
                mountedPlayer.mount._flyTime = int.MaxValue;
                if (mountedPlayer.mount._fatigue > 0)
                    mountedPlayer.mount._fatigue = 0;

                // ══ (0b) EL +10 % DE VELOCIDAD (la carta v6.216: «dale
                //     a la montura un poco mas de velocidad, tal vez un
                //     10% mas de velocidad») — los topes de la casa se
                //     suben EN VIVO sobre los de la escoba: correr 9,9
                //     y dash 9,9 (la escoba: 9/9). ══
                if (mountedPlayer.mount._data != null)
                {
                    mountedPlayer.mount._data.runSpeed = 9.9f;
                    mountedPlayer.mount._data.dashSpeed = 9.9f;
                }

                // ══ (1) EL DASH DE DOBLE-TAP WASD (la carta v6.216) ══
                // Si el jugador TOCA DOS VECES la misma dirección dentro
                // de la ventana (~0,29 s), el dash nace hacia allá — el
                // pago es UNA vez (200 maná), nada de gasto continuo.
                if (mountedPlayer.whoAmI == Main.myPlayer && !Main.dedServ)
                {
                    int ahora = (int)Main.GameUpdateCount;
                    // LOS GATILLOS DE MOVIMIENTO del jugador (W/A/S/D — y
                    // las flechas: el mismo gatillo; respetan su re-mapeo)
                    bool[] gatillo = new bool[4];
                    gatillo[0] = Terraria.GameInput.PlayerInput.Triggers.Current.Up;
                    gatillo[1] = Terraria.GameInput.PlayerInput.Triggers.Current.Left;
                    gatillo[2] = Terraria.GameInput.PlayerInput.Triggers.Current.Down;
                    gatillo[3] = Terraria.GameInput.PlayerInput.Triggers.Current.Right;
                    for (int dir = 0; dir < 4; dir++)
                    {
                        // EL FLANCO: la tecla SE ACABA DE PRESENTAR (tap)
                        if (gatillo[dir] && !_tapAntes[dir])
                        {
                            if (_ultimoTap[dir] > 0 && ahora - _ultimoTap[dir] <= (int)(TAP_VENTANA * 60.0))
                            {
                                // ¡DOBLE-TAP! (la carta: «tocando 2 veces el
                                // boton para la direccion que quieres que
                                // vaya la montura»)
                                if (!VueloDash && DashCorto <= 0 &&
                                    mountedPlayer.statMana >= MANA_ACTIVACION)
                                {
                                    // EL PAGO ÚNICO (la carta: 200 UNA vez
                                    // por activación, luego nada hasta la
                                    // próxima)
                                    mountedPlayer.statMana -= MANA_ACTIVACION;
                                    mountedPlayer.manaRegenDelay = 60;
                                    VueloDash = true;
                                    DashRumbo = RumboDelTap(dir);
                                    DashCorto = DASH_CORTO_TICKS;
                                    Terraria.Audio.SoundEngine.PlaySound(
                                        SoundID.Item92.WithVolumeScale(0.6f), mountedPlayer.Center);
                                }
                                _ultimoTap[dir] = 0;   // el triple-tap no re-dispara
                            }
                            else
                                _ultimoTap[dir] = ahora;
                        }
                        _tapAntes[dir] = gatillo[dir];
                    }
                }

                // ══ (2) EL VUELO DE DASH (sin maná continuo — la carta:
                //     «ya luego que no gaste mas mana hasta que no se
                //     vuelva a activar el Dash») ══
                if (VueloDash)
                {
                    // v6.217 — LA CARTA: «al hacer dash la montura solo
                    // avanza en esa dirección y no se puede mover ni
                    // cambiar de dirección hasta que termina → el dash
                    // no debe bloquear el control». EL RUMBO YA NO ES UN
                    // CANDADO: cada tick el dash MIRA el control del
                    // jinete; si hay una dirección apretada, GIRA al
                    // instante hacia ella (las diagonales cuentan, a la
                    // misma velocidad); sin input, la embestida sigue su
                    // último rumbo (el doble-tap es un TOQUE: no puede
                    // morirse por soltar la tecla).
                    Vector2 mando = LeerMando(mountedPlayer);
                    if (mando != Vector2.Zero)
                        DashRumbo = Vector2.Normalize(mando);

                    // LA EMBESTIDA: arranca a VEL_DASH y frena suave hasta
                    // VEL_CRUCERO (la velocidad de la escoba) — y TERMINA
                    // SOLA: al apagarse, el control de la escoba recibe
                    // la montura sin frenazo en seco
                    float f = DashCorto > 0 ? DashCorto / (float)DASH_CORTO_TICKS : 0f;
                    mountedPlayer.velocity = DashRumbo * MathHelper.Lerp(VEL_CRUCERO, VEL_DASH, f);
                    if (DashCorto > 0) DashCorto--;
                    if (DashCorto <= 0)
                        VueloDash = false;   // el dash terminó: la escoba vuelve a mandar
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

                    // EL POLVO BRILLANTE — v6.216 (la carta: «la montura
                    // al moverse tiene particulas amarillas, deben ser
                    // entre moradas y blancas»): estrellitas de 4 puntas
                    // que ALTERNAN entre VIOLETA y BLANCO (mitad y mitad)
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
                            bool blanca = Main.rand.NextBool();   // mitad moradas, mitad blancas
                            var d = Dust.NewDustPerfect(pos,
                                blanca ? DustID.AncientLight : DustID.Enchanted_Pink,
                                detras * Main.rand.NextFloat(0.5f, 1.6f) + new Vector2(0f, -0.4f),
                                0,
                                blanca ? new Color(255, 252, 244) : new Color(196, 130, 255),
                                Main.rand.NextFloat(0.7f, 1.2f));
                            d.noGravity = true;
                            d.fadeIn = 1.3f;   // la estrellita CRECE al morir (el polvo brillante)
                        }
                        // LAS PARTÍCULAS DEL DASH (la carta v6.216:
                        // «cuando haga el Dash necesita particulas que
                        // reflejen su velocidad de movimiento»): MOTES
                        // VIOLETAS Y BLANCOS que se disparan hacia ATRÁS
                        // a la velocidad del vuelo — el ojo lee la
                        // ESTELA DE VELOCIDAD del destello
                        if (volando)
                        {
                            int nRapidas = 3;
                            for (int i = 0; i < nRapidas; i++)
                            {
                                Vector2 pos = mountedPlayer.Center +
                                    new Vector2(Main.rand.NextFloat(-22f, 22f), Main.rand.NextFloat(-26f, 26f));
                                bool blancaR = Main.rand.NextBool();
                                // LA ESTELA: salen a CONTRA-VELOZ — la
                                // velocidad del jinete ES el efecto
                                var d = Dust.NewDustPerfect(pos,
                                    blancaR ? DustID.AncientLight : DustID.Enchanted_Pink,
                                    -mountedPlayer.velocity * (0.55f + 0.30f * Main.rand.NextFloat()) + detras * Main.rand.NextFloat(4f, 9f),
                                    0,
                                    blancaR ? new Color(255, 252, 244) : new Color(190, 120, 255),
                                    0.65f);
                                d.noGravity = true;
                            }
                        }
                    }

                    // ══ (6) LOS ANILLOS RÚNICOS SOLARES — v6.217: son LOS
                    //     DOS PRIMEROS aros del sistema de los Soles
                    //     Rúnicos (LibreriaDeSigilos.SistemaAnillos, tier 2) que
                    //     ORBITAN el destello — los dibuja DrawPlayer con el
                    //     cuerpo (véase JugadorAndarEstelar). Aquí no hay
                    //     nada que animar: el giro vive en el reloj del
                    //     sistema. ══

                    // ══ (7) LA LUZ DEL DESTELLO (la misma de la mascota:
                    //     1.35/1.15/0.78 — el rango de un antorcha solar) ══
                    Lighting.AddLight(mountedPlayer.Center, 1.35f, 1.15f, 0.78f);
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("MonturaAndarEstelar", exRegistro); }
        }

        /// <summary>El rumbo UNITARIO del doble-tap (W arriba, A izquierda,
        /// S abajo, D derecha — el índice del gatillo).</summary>
        private static Vector2 RumboDelTap(int dir) => dir switch
        {
            0 => -Vector2.UnitY,
            1 => -Vector2.UnitX,
            2 => Vector2.UnitY,
            _ => Vector2.UnitX
        };

        /// <summary>
        /// El mando de movimiento del jinete en este tick (vector crudo:
        /// derecha/izquierda ±1 en X, abajo/arriba ±1 en Y; cero = suelto).
        /// El cliente local lee los GATILLOS de verdad (el mismo reloj del
        /// doble-tap); los demás —el server, los jugadores remotos y el
        /// muñeco del arnés— leen el control SINCRONIZADO del juego.
        /// </summary>
        private static Vector2 LeerMando(Player jinete)
        {
            bool arriba, abajo, izq, der;
            if (jinete.whoAmI == Main.myPlayer && !Main.dedServ)
            {
                var g = Terraria.GameInput.PlayerInput.Triggers.Current;
                arriba = g.Up; abajo = g.Down; izq = g.Left; der = g.Right;
            }
            else
            {
                arriba = jinete.controlUp; abajo = jinete.controlDown;
                izq = jinete.controlLeft; der = jinete.controlRight;
            }
            return new Vector2((der ? 1f : 0f) - (izq ? 1f : 0f),
                               (abajo ? 1f : 0f) - (arriba ? 1f : 0f));
        }

        public override void Dismount(Player mountedPlayer, ref bool skipDust)
        {
            // AL BAJAR: el dash muere con la montura
            VueloDash = false;
            DashCorto = 0;
            DashRumbo = -Vector2.UnitY;
            Array.Clear(_ultimoTap, 0, _ultimoTap.Length);
            Array.Clear(_tapAntes, 0, _tapAntes.Length);
            Array.Clear(Rastro, 0, Rastro.Length);
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  EL BUFF DEL JINETE — «Andar Estelar» (+10 % a TODO ataque)
    // ════════════════════════════════════════════════════════════════
    public class EstadoAndarEstelar : ModBuff
    {
        public override string Texture => "AethonModPrueba/Content/Mounts/EstadoAndarEstelar";   // EL ICONO COMPARTIDO (la carta)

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
            // LA POTENCIA vive en JugadorAndarEstelar (el +10 % a TODO:
            // grimorio, minions y armas) — el buff solo EXISTE.
            player.GetModPlayer<JugadorAndarEstelar>().Andando = true;

            // ══ v6.217 — LA CARTA: «la montura no tiene vuelo infinito,
            //     después de un tiempo se desactiva → debe tener uso/vuelo
            //     infinito mientras esté activa».
            //     LA CAUSA RAÍZ (leída en el desensamblado real): el juego
            //     monta con AddBuff(buff de la montura, 3600) — 60 s — y el
            //     reloj del buff BAJA cada tick en el jugador local
            //     (Player.UpdateBuffs: «buffTime[j]--»). Las monturas de
            //     vanilla NO se desmontan porque UpdateBuffs les repone
            //     «buffTime[j] = 10» CADA TICK (BuffID.Sets.BasicMountData
            //     — solo buffs de vanilla); a las de mod ese ramal no las
            //     toca y su Update tiene que reponer el reloj (el patrón
            //     de los buffs de montura del ExampleMod). El nuestro no lo
            //     hacía: a los 3600 ticks el buff moría, ResetEffects lo
            //     borraba y mount.CheckMountBuff desmontaba — «tras un
            //     tiempo se desactiva».
            //     LA CURA: el reloj del buff se repone aquí, tick a tick:
            //     la montura vive mientras su jinete no la baje a mano
            //     (el reloj de VUELO ya era infinito: el gancho de la
            //     fatiga + flightTimeMax de SetStaticDefaults).
            //     El índice llega sano (UpdateBuffs solo llama a este Update
            //     con buffType[j] > 0 y buffTime[j] > 0); el guard responde
            //     por si un tML futuro cambia el contrato. ══
            if (buffIndex >= 0 && buffIndex < player.buffTime.Length &&
                buffIndex < player.buffType.Length &&
                player.buffType[buffIndex] == Type)
                player.buffTime[buffIndex] = 10;
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  EL BUFF DE LA PRESENCIA — «Presencia Estelar» (+10 % aliados)
    // ════════════════════════════════════════════════════════════════
    public class EstadoPresenciaEstelar : ModBuff
    {
        public override string Texture => "AethonModPrueba/Content/Mounts/EstadoAndarEstelar";   // EL MISMO ICONO (la carta)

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
            player.GetModPlayer<JugadorAndarEstelar>().Presenciado = true;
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
    public class AndarEstelar : ModItem
    {
        public override string Texture => "AethonModPrueba/Content/Mounts/AndarEstelar";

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
            Item.mountType = ModContent.MountType<MonturaAndarEstelar>();
        }

        public override void AddRecipes()
        {
            // LA FORJA DE LA CASA: la estrella se gana con los soles del
            // grimorio (el final del camino del eterno)
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<global::AethonModPrueba.Content.Weapons.GrimorioEterno>())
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
    public class JugadorAndarEstelar : ModPlayer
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
               p.mount.Type == ModContent.MountType<MonturaAndarEstelar>();

        /// <summary>
        /// v6.217 — LA BASE del sistema de anillos de la montura: la ley de
        /// los Soles Rúnicos (R = 0,46 × el tamaño del cuerpo — véase
        /// AureolaAnillosSolRunico: R = alto × 0,46) sobre el cuerpo del
        /// DESTELLO. El cuerpo ya no es un sprite de 42 px: es el retrato
        /// del jefe a 0,22 (DestelloAethon.ESCALA), cuyo velo mide 540 px
        /// → 119 px. Con la ley medida sobre los 42 px del jinete los aros
        /// medían 31 y 40 px: ENTERRADOS en la luz del núcleo (brillante
        /// hasta ~26 px del centro) y con glifos de 7 px — «pequeños
        /// anillos». Sobre los 119 px del destello miden 88 y 113 px
        /// (fuera de los rayos, que llegan a 76) con glifos de 21 px:
        /// orbitan TODO el destello.
        /// </summary>
        internal static float RadioDelSistema() =>
            0.46f * 540f * DestelloAethon.ESCALA;   // 54,65 px

        // ── (v6.216 — LA CARTA: «el grimorio no entra en modo montura,
        //    pero esta bien asi […] si hay codigo del grimorio del
        //    eterno en modo montura quitalo que no es necesario»: LA
        //    CAPA DEL LIBRO Y SU RELOJ SE RETIRAN — montado, el jinete
        //    ES el destello, sin su libro.) ──

        public override void ResetEffects()
        {
            Andando = false;
            Presenciado = false;
        }

        // ── (v6.224 — LA CERRADURA DE ARMAS MURIÓ: la letra: «también
        //    debes permitir que desde la montura se puedan usar cosas,
        //    así que quita la restricción que tiene la montura de solo
        //    usar el grimorio». El jinete del destello puede usar CUAL-
        //    QUIER cosa, como cualquier montura de vanilla. El override
        //    entero se retira: sin él, CanUseItem vuelve a su valor de
        //    fábrica (true) y la montura ya no bloquea nada.) ──

        // ── LA POTENCIA: +10 % A TODO (jinete y presenciado — la carta) ──
        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            float factor = FactorEstelar(Player);
            if (factor != 1f) modifiers.FinalDamage *= factor;   // v6.216: la puerta canónica también aquí
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            float factor = FactorEstelar(Player);
            if (factor != 1f) modifiers.FinalDamage *= factor;   // v6.216: la puerta canónica también aquí
        }

        /// <summary>
        /// v6.224 — EL FACTOR DE ANDAR ESTELAR, EN UN SOLO SITIO (la letra:
        /// «el aumento de daño que da el buff de Andar Estelar no se ve
        /// reflejado en el daño del grimorio del eterno»). El +10 % solo
        /// llegaba a los golpes que pasan por el pipeline del jugador; los
        /// golpes MANUALES de la casa (el daño por roce del grimorio, los de
        /// las sombras de la página, el de la palabra cortada, el de los
        /// proyectiles de la librería) y la línea de daño del grimorio no lo
        /// veían. Cualquiera puede preguntar aquí qué factor lleva un
        /// jugador: 1,1 si anda, está presentado o va montado; 1 si no.
        /// </summary>
        public static float FactorEstelar(Player p)
        {
            if (p == null) return 1f;
            JugadorAndarEstelar modPlayer = p.GetModPlayer<JugadorAndarEstelar>();
            if (!modPlayer.Andando && !modPlayer.Presenciado && !Montado(p)) return 1f;
            return 1.1f;
        }

        /// <summary>
        /// v6.224 — El daño de un golpe manual ya con el factor de Andar
        /// Estelar del dueño (nunca por debajo de 1).
        /// </summary>
        public static int DañoEstelar(Player dueño, int daño)
        {
            return Math.Max(1, (int)(daño * FactorEstelar(dueño)));
        }

        // ── LA PRESENCIA ESTELAR: cada medio segundo, los aliados y los
        //    NPC no hostiles a 62,5 tiles (1250 px) la reciben (la carta) ──
        public override void PreUpdate()
        {
            // LA PUERTA (v6.216): el reparto ya no depende SOLO de Andando
            // (el flag del buff, que el orden de ganchos puede dejar en
            // false un frame): MONTADO es la pregunta del dibujo — mount
            // .Active lo sabe SIEMPRE. Juntos no se escapa ninguno.
            if (!(Andando || Montado(Player))) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;   // solo la autoridad reparte
            if (Main.GameUpdateCount % 30 != 0) return;
            try
            {
            int buffPresencia = ModContent.BuffType<EstadoPresenciaEstelar>();
            int duracion = 90;   // 1,5 s: se renueva mientras estén cerca
            // LOS JUGADORES AMIGOS (no uno mismo — el jinete tiene el suyo)
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player otro = Main.player[i];
                if (i == Player.whoAmI || otro == null || !otro.active || otro.dead) continue;
                // EL CERROJO DEL SERVER (v6.216): un jugador que NUNCA pasó
                // por el cliente puede traer sus arreglos de buff VACÍOS
                // (largo 0 — AddBuff toca buffImmune[type] Y buffType[n],
                // y muere con IndexOutOfRange). Solo se reparte a quien
                // tiene los arreglos SANOS (el juego los llena al crear
                // al jugador de verdad). QUIET: en el server el anuncio de
                // texto flotante toca la tipografía del cliente — no hay.
                if (otro.buffType == null || otro.buffType.Length == 0) continue;
                if (otro.buffImmune == null || otro.buffImmune.Length <= buffPresencia) continue;
                if (Vector2.DistanceSquared(otro.Center, Player.Center) > 1250f * 1250f) continue;
                otro.AddBuff(buffPresencia, duracion, quiet: true);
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
            catch (System.Exception exPresencia)
            {
                // el fallo se REGISTRA con la trama del MOD (la casa):
                // sin este try/catch, PlayerLoader se lo traga inlined y
                // el arnés no sabe de dónde vino.
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("PresenciaEstelar", exPresencia);
            }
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
                    // (v6.216: la excepción de la capa del libro se RETIRÓ
                    //  — la carta: «quitalo que no es necesario»)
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
                float animo = MonturaAndarEstelar.VueloDash || MonturaAndarEstelar.DashCorto > 0 ? 1.8f : 1f;

                VFXCore.CerrarLoteSiAbierto();      // el lote del pase (sonda: solo si está vivo)
                try
                {
                    VFXCore.Begin();
                    DestelloAethon.Dibujar(Player.Center, t, inclinacion, estiro, animo,
                        1f, 1f, 1f, MonturaAndarEstelar.Rastro, velocidad);

                    // ══ v6.217 — LOS DOS ANILLOS RÚNICOS SOLARES (la carta:
                    //    «ahora tiene pequeños círculos rúnicos girando
                    //    (incorrecto). Deben ser 2 anillos rúnicos solares
                    //    orbitándola, no pequeños anillos dando vueltas. Los
                    //    anillos deben colocarse/orientarse igual que en los
                    //    "Soles Rúnicos"»). LOS DIECISÉIS SOLES SUELTOS de
                    //    la v6.216 (circulitos de SelloSolar dando vueltas en
                    //    dos elipsas) SE RETIRAN.
                    //    LO QUE QUEDA ES EL SISTEMA DE ANILLOS DE LOS SOLES
                    //    RÚNICOS — LibreriaDeSigilos.SistemaAnillos, el mismo trazo
                    //    del halo del accesorio y de la Forma Eterna
                    //    (AureolaAnillosSolRunico) — en su tier 2: sus DOS
                    //    PRIMEROS aros, con la MISMA UBICACIÓN (centrados en
                    //    el cuerpo), la MISMA ORIENTACIÓN (los planos −0,55 y
                    //    −0,35 rad, con giros contrapuestos +0,26 / −0,305
                    //    rad/s) y la MISMA ESCALA RELATIVA (R = 0,46 × el
                    //    tamaño del cuerpo; semiejes 1,62·R y 2,06·R; 6 y 8
                    //    glifos). El cuerpo aquí es el DESTELLO (540·ESCALA
                    //    = 119 px de velo, el retrato del jefe a 0,22), así
                    //    que los aros miden lo suyo y ORBITAN TODO el
                    //    destello — no anillos enterrados en su luz. ══
                    LibreriaDeSigilos.SistemaAnillos(Player.Center, RadioDelSistema(), t,
                        Player.whoAmI * 7 + 5, tier: 2, rg: 0f, lifeT: 0f, alpha: 0.80f);

                    VFXCore.FlushAdditive(null, false);   // el lote del pase YA está cerrado
                }
                catch { VFXCore.CerrarLoteSiAbierto(); }
                VFXCore.ReabrirLoteVanilla();        // el pase del jugador vuelve, tal cual estaba
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JugadorAndarEstelar", exRegistro); }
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
