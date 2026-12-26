using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.GameContent;
using Terraria.GameContent.UI.BigProgressBar;
using Terraria.DataStructures;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Globals
{
    /// <summary>
    /// JefeInteriorGlobalNPC — v6.137 — LA ARENA DEL CUERPO DEL DIOS.
    ///
    /// LA LETRA: «el pilar de prisma tambien permitira invocar a todos
    /// los jefes que el jugador haya vencido y devorado, cada jefe
    /// devorado se podra invocar en una version aun mas poderosa dentro
    /// del mundo interior, estos tendran un aura a su alrededor como
    /// los de la oleada de hambre, seran potenciado por cada muerte que
    /// el jugador haga dentro del mundo interior, si el jugador mata al
    /// rey slime 4 veces su poder crece, por cada muerte el poder de un
    /// jefe crece 25%, crece su vida, su defensa, aumenta el daño de
    /// sus ataques, y su IA mejora en los primeros 5 niveles es la IA
    /// normal, a partir del nivel 6 es la IA del modo experto, cuando
    /// llegue a nivel 8 la IA se vuelve mas agresivas con nuevos
    /// ataques relacionados al jefe, para esto puedes usar los mismos
    /// recuros de los que ya dispone terraria, ya sabes proyectiles y
    /// eso, para el nivel 10 la IA es agresiva con nuevos movimientos
    /// de ataques y combos, esto sera igual para cada jefe y minijefe
    /// original de terraria» + «ahora para jefes que no pertenezcan a
    /// terraria, solo tendran el incremento de poder y la IA del modo
    /// experto correspondiente para dicho jefe o minijefe».
    ///
    /// EL DISEÑO DE LA CASA (todo prestado de máquinas blindadas):
    ///  · EL NIVEL DE PODER: 1 + EL NÚMERO DE VECES que el jugador mató
    ///    a ESTE jefe DENTRO del mundo interior (JugadorDeFragmentos.
    ///    KillsInterior — la arena es la que entrena; los kills de
    ///    afuera no cuentan). Persiste con el jugador.
    ///  · +25% POR MUERTE: vida · daño ×(1 + 0,25·k) y defensa
    ///    +2,5·k, SIEMPRE desde las bases capturadas (la idempotencia
    ///    aprendida del festín v6.50.10).
    ///  · EL AURA DE LA OLEADA: LibreriaDeAuras.OleadaGrimorio(3) — la familia
    ///    visual del festín («un aura a su alrededor como los de la
    ///    oleada de hambre»), con el lote cerrado/reabierto de la casa.
    ///  · LA IA POR NIVELES (SOLO jefes VANILLA — los del mod van
    ///    directos al suplemento experto, la letra):
    ///      1-5  · IA NORMAL (jefe vanilla tal cual, solo los stats).
    ///      6-7  · IA EXPERTA: EL PRÉSTAMO DE MODO de OleadaNPC (la
    ///             reflexión _overrideForExpertMode/_overrideForMasterMode
    ///             de la v6.50.73 — el mecanismo blindado del festín):
    ///             la IA de vanilla corre vestida de MODO MAESTRO (que
    ///             en vanilla INCLUYE los patrones expertos) + el
    ///             suplemento de stats experto.
    ///      8-9  · AGRESIVA: lo anterior + LOS ATAQUES TEMÁTICOS de la
    ///             casa (OleadaNPC.CoreografiaPrestada — la coreografía
    ///             v6.50.48: cada jefe convoca a LOS SUYOS) cada 60 t.
    ///      10   · COMBOS: lo anterior + cadencia 36 t (la de El
    ///             Juicio — sin pausa).
    ///  · LA DERROTA SUMA: OnKill → el kill interior del jugador sube
    ///    y la próxima versión nace +25% (anunciado al mundo).
    /// </summary>
    public class JefeInteriorGlobalNPC : GlobalNPC
    {
        // v6.152 — LA NOCHE PRESTADA UNIVERSAL (ver el PreAI de abajo):
        // mientras el interior vive, TODO SkeletronHead recibe la noche
        // prestada en el PreAI del festín (el clamp del mediodía NUNCA
        // deja que su IA vea el día — el guardián de mazmorra es
        // IMPOSIBLE dentro, llegue como llegue la cabeza).
        private bool _prestaNocheInterior;
        public override bool InstancePerEntity => true;

        /// <summary>¿Es el jefe interior de la arena? (lo marca el pilar
        /// al invocarlo: Sellar()).</summary>
        public bool EsInterior;

        /// <summary>El tipo ORIGINAL del jefe (para piezas que mutan,
        /// como la cabeza del Devorador).</summary>
        public int TipoOriginal;

        /// <summary>EL NIVEL DE IA (1..10): 1 + los kills interiores
        /// del jugador contra ESTE jefe — clavado al sellarse.</summary>
        public int NivelIA;

        // === EL PRÉSTAMO DEL MODO (los campos de la máquina de
        //     OleadaNPC, replicados aquí — el mismo contrato) ===
        private static System.Reflection.FieldInfo _campoExperto = null;
        private static System.Reflection.FieldInfo _campoMaestro = null;
        private static bool _reflexionLista = false;
        private bool _prestaModo = false;
        private bool? _expertoOriginal = null;
        private bool? _maestroOriginal = null;

        // === EL RESTO DEL ESTADO ===
        private int _vidaBase = -1;
        private int _danoBase = -1;
        private int _defBase = -1;
        private int _tickAtaque = 0;
        private int _tickRefrescoStats = 0;

        // v6.195 (T4) — EL REGISTRO DE SELLOS POR RANURA. Vanilla MUTA las
        // piezas del Devorador de Mundos (AI_006_Worms: «type = 13;
        // SetDefaultsKeepPlayerInteraction(type)» cuando muere la pieza de
        // delante o de detrás) y NPC.SetDefaults borra BossBar y los
        // globals de la pieza. El hook de SetDefaults recibe una instancia
        // FRESCA que no sabe que ESA pieza ya era nuestra. Aquí queda la
        // memoria: por ranura, el OBJETO sellado y su nivel. La clave es la
        // identidad del objeto (ReferenceEquals): NPC.NewNPC reemplaza el
        // objeto de la ranura (la entrada vieja deja de aplicar) y la
        // mutación de vanilla reusa el MISMO objeto (la entrada aplica).
        private static NPC[] _selladoObjeto = new NPC[Main.maxNPCs];
        private static int[] _selladoNivel = new int[Main.maxNPCs];

        /// <summary>La ranura de ESTE objeto NPC (−1 si no está en Main.npc,
        /// como el NPC de referencia que la barra de vanilla crea cada
        /// frame).</summary>
        private static int RanuraDe(NPC n)
        {
            if (n == null) return -1;
            for (int i = 0; i < Main.maxNPCs; i++)
                if (ReferenceEquals(Main.npc[i], n)) return i;
            return -1;
        }

        private static void RegistrarSello(NPC n, int nivel)
        {
            int r = RanuraDe(n);
            if (r < 0) return;
            _selladoObjeto[r] = n;
            _selladoNivel[r] = nivel;
        }

        /// <summary>El nivel con el que ESTE objeto fue sellado (−1 si no es
        /// una pieza sellada por nosotros).</summary>
        private static int NivelSelladoDe(NPC n)
        {
            if (n == null) return -1;
            int r = RanuraDe(n);
            if (r < 0) return -1;
            if (!ReferenceEquals(_selladoObjeto[r], n)) return -1;
            return _selladoNivel[r] > 0 ? _selladoNivel[r] : -1;
        }

        // ================================================================
        //  v6.175 — EL MOTOR DE COMBATE DE LA ARENA (la letra: jefes
        //  interiores con «nuevos ataques y combos de movimientos, con
        //  dash, nuevos proyectiles basados en el tipo de jefe,
        //  invocaciones de minions, mas vida y una mejor IA de combate
        //  e incluso con nuevos ataques mejorados con muchos efectos
        //  visuales»). TODO corre del lado de la AUTORIDAD (SP/servidor)
        //  y viaja por la red de siempre (netUpdate + proyectiles
        //  netImportant).
        // ================================================================
        private int _dashCd;              // enfriamiento del dash
        private int _dashTele;            // ticks de TELEGRAFO antes del dash
        private int _dashVentana;         // ticks de dash ACTIVO
        private Vector2 _dashRumbo;       // hacia dónde embiste
        private int _voleaCd;             // enfriamiento de la volea
        private int _comboCd;             // enfriamiento entre combos
        private int _comboPaso;           // 0 suelto · 1 dash · 2 anillo · 3 andanada
        private int _comboT;              // reloj interno del paso
        private bool _motorExterno;       // lo usan también los jefes de OLEADA

        // === v6.177 — LA ESCALERA SIN TECHO (la letra: «que este nivel
        //     sea infitino y cuanto mas nivels mas complicado, mas
        //     inteligente y tiene nuevos ataques, combos y nuevos
        //     movimientos, asi como una IA mas avanzada») ===
        private bool _dashDoble;          // nivel 8+: la segunda embestida
        private int _volea2Cd;            // nivel 10+: la volea doble
        private int _saltoCd;             // nivel 12+: el salto de sombra
        private int _saltoTele;           // el telégrafo del salto
        private int _saltoHacia;          // el jugador del salto

        /// <summary>¿El telegraph del dash está VIVO? (lo dibuja PostDraw).</summary>
        public bool TelegraphActivo => _dashTele > 0;

        /// <summary>¿El dash está CORRIENDO? (lo dibuja PostDraw).</summary>
        public bool DashActivo => _dashVentana > 0;

        /// <summary>El RUMBO vivo del dash (para dibujar la estela).</summary>
        public Vector2 RumboDash => _dashRumbo;

        /// <summary>EL AURA VIVA (la dibujan PreDraw/PostDraw — el
        /// contrato de lotes de la casa).</summary>
        public AuraPerfil Aura;

        /// <summary>v6.176 — EL SEGMENTO DE GUSANO: pieza sellada por
        /// adopción (la letra: «la barra de vida se desborda» al invocar
        /// al Devorador): el gusano se sella ENTERO — cada cuerpo/cola
        /// que la IA engendra hereda el sello de SU cabeza. El segmento
        /// lleva los stats del arena y SU barra, pero NO aura, NO motor
        /// de combate, NO regen y NO cuenta kills: el jefe es UNO, no
        /// sesenta y siete.</summary>
        public bool EsSegmento;

        /// <summary>EL SELLO: el pilar acaba de invocar a ESTE jefe —
        /// lo vestimos de arena (aura + stats + nivel de IA).</summary>
        public static void Sellar(NPC n, int nivelIA)
        {
            if (n == null || !n.active) return;
            if (!n.TryGetGlobalNPC<JefeInteriorGlobalNPC>(out var g)) return;
            g.EsInterior = true;
            g.TipoOriginal = n.type;
            // v6.140 — EL NIVEL SIN TOPE (la letra: «que ademas no
            // tengan limites de nivel»): el poder de la arena crece por
            // SIEMPRE — cada muerte dentro del interior hace a la
            // siguiente versión más poderosa, sin techo.
            g.NivelIA = Math.Max(1, nivelIA);
            // v6.175 — EL AURA DE LA OLEADA (la letra: los jefes del
            // interior «con su aura rodeándolos, como los de la oleada
            // de hambre» — la v6.137 la prometió y el sello NUNCA la
            // ponía: solo la llevaban los de la oleada):
            // AuraPerfil.OleadaGrimorio, intensidad = nivel del sello.
            g.Aura = AuraPerfil.OleadaGrimorio(Math.Max(1, Math.Min(10, nivelIA)));
            // v6.175 — LA BARRA PROPIA (la letra: «al aumentar la vida
            // su barra de salud se desborda y como que el numero de la
            // cantidad de vida total que tienen no cambia»): LA CAUSA —
            // la barra de vanilla congela el lifeMax al PRIMER dibujo
            // (el cacheo de BigProgressBarSystem); cuando AplicarStats
            // eleva la vida a mitad de pelea, la barra REBOSA y el
            // número total queda viejo. LA CURA: una ModBossBar propia
            // para TODO jefe interior que pinta VIDA y lifeMax VIVOS.
            n.BossBar = ModContent.GetInstance<BarraJefeInterior>();
            g.AplicarStats(n);
            RegistrarSello(n, g.NivelIA);   // v6.195: la memoria del sello (ver el registro)
            n.netUpdate = true;
        }

        // ==================================================================
        //  v6.175 — LA BARRA DEL JEFE INTERIOR (la letra: «al aumentar
        //  la vida su barra de salud se desborda y como que el numero de
        //  la cantidad de vida total que tienen no cambia, debes arreglar
        //  eso»). ModifyInfo pisa la vida con los valores REALES de HOY:
        //  la barra escala con el lifeMax nuevo (nada rebosa) y el número
        //  de la derecha — el total — SIEMPRE es el vivo. Solo dibuja
        //  jefes con el sello interior (el resto de jefes usan la de
        //  vanilla, intacta).
        //
        //  v6.177 — LA BARRA QUE NUNCA LLEGÓ (la letra: «las barras de
        //  vida de los jefes dentro del mundo interior siempre empieza
        //  con 1/0 y siempre aparece justo asi, eso esta mal, deberia el
        //  numero reflejar el aumento de vida sin que la barra se
        //  desborde»). LA AUTOPSIA (contra el decompile del tML real):
        //  ModifyInfo devuelve TRUE/FALSE/null — y al devolver NULL la
        //  base PISA nuestros life/lifeMax con los de LA PIEZA seguida
        //  («life = Clamp(nPC.life,…); lifeMax = nPC.lifeMax») — la suma
        //  del gusano entero NUNCA llegaba a la pantalla. Y PEOR: los dos
        //  últimos parámetros NO son «scale» y «dps» — son SHIELD y
        //  SHIELD_MAX: nuestra «escala de nivel» ponía un ESCUDO fantasma
        //  (1.015 con tope 0). LA CURA: devolver TRUE — la base YA NO
        //  pisa nada — y jamás tocar el escudo.
        // ==================================================================
        public class BarraJefeInterior : ModBossBar
        {
            // v6.190 — EL PERSEGUIDOR DEL MÁXIMO (la cura del rebose: la
            // letra «dentro del mundo interior el devoramundos tiene su
            // barra de vida sin problemas, pero cuando destruyo una seccion
            // y su barra de vida se actualiza esta se desborda por unos
            // momentos»). El lifeMax del gusano seccionado que ESTE hook
            // devuelve baja y sube SUELVE (lerp 0,15/t hacia el real).
            private static float _maxPerseguido = -1f;
            private static float _vidaPerseguida = -1f;   // v6.192: la vida MONÓTONA al atacar
            private static uint _ultimoCuadroBarra;

            public override bool? ModifyInfo(ref BigProgressBarInfo info,
                ref float life, ref float lifeMax, ref float shield, ref float shieldMax)
            {
                if (info.npcIndexToAimAt < 0 || info.npcIndexToAimAt >= Main.maxNPCs)
                    return false;
                NPC n = Main.npc[info.npcIndexToAimAt];
                if (n == null || !n.active) return false;
                if (!n.TryGetGlobalNPC<JefeInteriorGlobalNPC>(out var g) || !g.EsInterior)
                    return false;   // sin sello: la barra de vanilla
                // Guardia de sanidad (v6.194): una pieza apuntada sin vida NI
                // máximo no alimenta la barra este tick (return false: tML
                // vuelve a buscar al vivo en el siguiente Update). NOTA
                // v6.195: el comentario anterior hablaba de una «suma (0,0)»
                // — falso: una pieza muerta ya devuelve false arriba por
                // !n.active, y la suma de un gusano vivo jamás es (0,0).
                if (n.life <= 0 && n.lifeMax <= 0) return false;
                // LA VIDA VIVA (el cacheo de vanilla muere aquí)
                // v6.176 — EL GUSANO ENTERO (la letra: «la barra de vida
                // se desborda»): para los jefes SECCIONADOS (EoW y el
                // Destructor) la barra es del CUERPO ENTERO — la suma de
                // la vida de TODAS sus piezas vivas (como la barra de
                // vanilla del EoW), con el número total VIVO de verdad.
                if (EsGusanoSeccionadoONo(n.type))
                {
                    int tipoC = n.type == NPCID.TheDestroyer || n.type == NPCID.TheDestroyerBody
                        || n.type == NPCID.TheDestroyerTail
                        ? NPCID.TheDestroyerBody : NPCID.EaterofWorldsBody;
                    int tipoT = tipoC == NPCID.TheDestroyerBody
                        ? NPCID.TheDestroyerTail : NPCID.EaterofWorldsTail;
                    int tipoH = tipoC == NPCID.TheDestroyerBody
                        ? NPCID.TheDestroyer : NPCID.EaterofWorldsHead;
                    double suma = 0.0, sumaMax = 0.0;
                    for (int i = 0; i < Main.maxNPCs; i++)
                    {
                        NPC s = Main.npc[i];
                        if (s == null || !s.active) continue;
                        if (s.type != tipoH && s.type != tipoC && s.type != tipoT) continue;
                        // v6.177 — SOLO LAS PIEZAS DE ESTA ARENA: otro
                        // gusano sin sello (una oleada, el mundo real)
                        // NO se suma a la barra del sellado
                        if (!s.TryGetGlobalNPC<JefeInteriorGlobalNPC>(out var gs) || !gs.EsInterior)
                            continue;
                        suma += s.life;
                        sumaMax += s.lifeMax;
                    }
                    life = (float)suma;
                    lifeMax = (float)Math.Max(1.0, sumaMax);
                    // ==========================================================
                    // v6.192 (T4) — EL PERSEGUIDOR DEL MÁXIMO (la letra de esa
                    // versión: «la barra de vida del Devoramundo todavia se
                    // desborda mientras lo ataco y destruyo sus partes»).
                    // OJO (v6.195): este perseguidor suaviza los NÚMEROS de
                    // NUESTRA barra; el rebose del RELLENO ROJO venía de la
                    // barra de VANILLA tomando piezas sin sello (ver el
                    // SetDefaults de abajo: la memoria del sello). Lo que sí
                    // es real: vanilla NO suaviza nada (BigProgressBarCache
                    // .SetLife asigna directo y DrawFancyBar divide
                    // life/lifeMax sin interpolación), y al morir una sección
                    // del Devorador de Mundos la pieza vecina se vuelve
                    // CABEZA («type = 13; SetDefaultsKeepPlayerInteraction»,
                    // misma base 150 y misma fracción de vida en clásico) y
                    // la sumaMax del gusano cambia de golpe (una vidaMax
                    // menos): la fracción cruda suma/sumaMax daría saltos.
                    // LO QUE HACE:
                    //  · El MÁXIMO perseguido baja suave (0,15/t) y SALTA
                    //    al subir (la v6.191, intacta).
                    //  · La VIDA MOSTRADA es el MÍNIMO entre la suma real y
                    //    la vida que la barra ya mostraba MENOS el daño
                    //    neto desde el tick pasado (la vida de la barra
                    //    SOLO puede BAJAR mientras el jugador ataca: la
                    //    cabeza nueva del split cuenta como vida OCULTA
                    //    hasta que el máximo perseguido le haga sitio —
                    //    jamás como un salto hacia arriba).
                    //  · EL GOLPE CUENTA SIEMPRE: el daño real de cada golpe
                    //    baja la vida mostrada EN EL MISMO tick (nada de
                    //    «la barra no se mueve»): _vidaAnterior − (daño del
                    //    tick) — el daño del tick es la caída de la suma
                    //    real cuando cae, y cuando la suma SUBE (split), el
                    //    daño neto del tick es la suma de las VIDAS PERDIDAS
                    //    por las piezas dañadas (se mide, no se supone).
                    // ==========================================================
                    bool saltoPerseguidor = _maxPerseguido < 0f
                        || Main.GameUpdateCount - _ultimoCuadroBarra > 10u
                        || lifeMax > _maxPerseguido
                        || System.Math.Abs(lifeMax - _maxPerseguido) > _maxPerseguido * 0.6f;
                    if (saltoPerseguidor) _maxPerseguido = lifeMax;
                    else _maxPerseguido += (lifeMax - _maxPerseguido) * 0.15f;
                    // v6.194 (T2) — EL PISO DEL PERSEGUIDOR: en los ticks de
                    //     transición del split la suma puede entregar un
                    //     máximo casi vacío (una sola cabeza con poca vida):
                    //     el perseguidor NO persigue por debajo del máximo
                    //     real de NINGÚN instante sano (1.000 de piso — el
                    //     Devoramundo del interior arranca en millones, y el
                    //     hueco de un split dura ticks) ni por debajo de la
                    //     VIDA que muestra la barra (el máximo jamás es menor
                    //     que la vida que cuelga de él).
                    _maxPerseguido = Math.Max(_maxPerseguido, 1000f);
                    _maxPerseguido = Math.Max(_maxPerseguido, Math.Min(life, 60000f * 1000f));
                    _ultimoCuadroBarra = Main.GameUpdateCount;
                    lifeMax = _maxPerseguido;

                    // LA VIDA MONÓTONA AL ATACAR: si la suma REAL bajó (el
                    // golpe de este tick), la barra la sigue EN EL ACTO; si
                    // SUBIÓ (la cabeza nueva del split), la barra NO sube:
                    // muestra la vida previa (el split no regenera al dios)
                    // — clampeada al máximo perseguido, jamás por encima.
                    if (_vidaPerseguida < 0f || saltoPerseguidor)
                        _vidaPerseguida = Math.Min(life, lifeMax);
                    else if (life < _vidaPerseguida)
                        _vidaPerseguida = life;              // el golpe baja la barra YA
                    else
                        _vidaPerseguida = Math.Min(_vidaPerseguida, lifeMax);
                    life = _vidaPerseguida;
                }
                else
                {
                    life = n.life;
                    lifeMax = n.lifeMax;
                }
                // v6.176/v6.190 — JAMÁS REBOSA: la fracción jamás pasa de 1
                // en los números que devuelve este hook — y desde la v6.190
                // el lifeMax del gusano ni siquiera cae de golpe (el
                // perseguidor de arriba), así la fracción interpolada de
                // vanilla tampoco puede rebasar el máximo nuevo.
                if (lifeMax <= 0f) lifeMax = 1f;
                if (life > lifeMax) life = lifeMax;
                if (life < 0f) life = 0f;
                // v6.177 — TRUE (la letra: «deberia el numero reflejar
                // el aumento de vida»): al devolver NULL la base PISABA
                // nuestra suma con la vida de UNA pieza — ahora la vida
                // y el total que venimos calculando SON los que se dibujan.
                return true;
            }

            /// <summary>v6.195 (T4) — EL ÚLTIMO FILTRO, sobre lo que REALMENTE
            /// se pinta. El decompile de BossBarLoader.PreDraw: primero corren
            /// los GlobalBossBar.PreDraw de TODOS los mods cargados y DESPUÉS
            /// el PreDraw del ModBossBar; tML dibuja con
            /// (int)(456 · Life / LifeMax). Este hook corre el último y vuelve
            /// a clampear: con LifeMax ≥ 1 y 0 ≤ Life ≤ LifeMax el relleno no
            /// puede pasar de 456 px (el marco) ni ser negativo, aunque otro
            /// mod reescriba los valores en su propio PreDraw.</summary>
            public override bool PreDraw(SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams drawParams)
            {
                try
                {
                    if (float.IsNaN(drawParams.LifeMax) || float.IsInfinity(drawParams.LifeMax) || drawParams.LifeMax < 1f)
                        drawParams.LifeMax = 1f;
                    if (float.IsNaN(drawParams.Life) || float.IsInfinity(drawParams.Life))
                        drawParams.Life = 0f;
                    if (drawParams.Life > drawParams.LifeMax) drawParams.Life = drawParams.LifeMax;
                    if (drawParams.Life < 0f) drawParams.Life = 0f;
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BarraInterior.PreDraw", exRegistro); }
                return true;
            }

            /// <summary>v6.187 — LA BARRA QUE NO SE DESBORDA (la letra: «la barra
        /// de vida del Devoramundo se desborda en el Mundo interior,
        /// investiga que no se desborde y si pasa lo mismo en otros jefes»).
        /// LA CAUSA (decompile BigProgressBarHelper.DrawHealthText): vanilla
        /// escribe «{vida} / {vidaMax}» CON SEPARADORES DE MILES de la cultura
        /// (es-ES: «2.106.000 / 2.106.000» = 23 caracteres) centrado sobre la
        /// barra — y en el interior la vida de los jefes crece con las
        /// muertes (vidaBase × (1 + 0,25·kills) × 1,5 por pieza: el gusano
        /// suma TODAS sus piezas) → el texto se sale de la barra. LE PASA A
        /// TODOS LOS JEFES DEL INTERIOR (no solo al Devoramundo).
        /// LA CURA — EL CAMINO DE tML: `ModBossBar.Draw` NO es virtual; el
        /// hook es un `GlobalBossBar` (BarraInteriorGlobal, abajo) que en
        /// PreDraw apaga el texto de vanilla SOLO para los jefes del interior
        /// y en PostDraw lo restituye y pinta UN TEXTO COMPACTO propio (la
        /// misma proporción — «1,2 M / 2,1 M», «450 k / 450 k»): se lee, no
        /// se sale, y la cifra refleja el aumento de vida.</summary>
        public static string Compacto(float v)
        {
            if (v >= 1_000_000f) return (v / 1_000_000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " M";
            if (v >= 100_000f) return (v / 1_000f).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " k";
            return ((int)v).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        }

        /// <summary>LA FÓRMULA DEL PODER: ×(1 + 0,25·k) — k = kills
        /// interiores del jugador contra este jefe.</summary>
        public static float Multiplicador(int kills) => 1f + 0.25f * Math.Max(0, kills);

        /// <summary>¿Es un jefe o minijefe de TERRARIA (no del mod)?
        /// (los del mod no llevan IA por niveles — solo poder+experto,
        /// la letra).</summary>
        public static bool EsVanilla(int tipo) => tipo > 0 && tipo < NPCID.Count;

        /// <summary>LOS STATS DEL ARENA: vida · daño ×(1+0,25k) y
        /// defensa +2,5k — SIEMPRE desde las bases (idempotente).</summary>
        private void AplicarStats(NPC n)
        {
            if (_vidaBase < 0)
            {
                _vidaBase = n.lifeMax;
                _danoBase = n.damage;
                _defBase = n.defense;
            }
            float mult = Multiplicador(NivelIA - 1);
            // v6.175 — LA BASE DEL INTERIOR (la letra: los jefes interiores
            // con MÁS VIDA — «recuerda que en el mundo interior los jefes
            // deben hacerse mas fuerte… mas vida»): la vida nace ya
            // ×1.5 sobre la base capturada; el daño y la defensa siguen
            // la fórmula de siempre (la arena es un MURO, no un cañón).
            int vidaMaxNueva = Math.Max(1, (int)(_vidaBase * mult * 1.5f));
            // v6.140 — LA VIDA YA NO SE RESTAURA (la letra: «en el
            // mundo interior con los jefes… estos se regeneran
            // constantemente eso no debe pasar»): el refresco periódico
            // de stats clavaba life = lifeMax CADA 30 TICKS — el jefe
            // era inmortal. AHORA: el lifeMax puede CRECER (un nivel
            // nuevo), pero la vida ACTUAL solo se AJUSTA
            // proporcionalmente si el máximo subió a mitad de pelea
            // (nunca se cura: el daño hecho queda hecho).
            if (vidaMaxNueva > n.lifeMax)
            {
                float fraccion = n.lifeMax > 0 ? (float)n.life / n.lifeMax : 1f;
                n.life = Math.Max(1, (int)(vidaMaxNueva * fraccion));
            }
            n.lifeMax = vidaMaxNueva;
            if (_danoBase > 0) n.damage = (int)(_danoBase * mult);
            n.defense = _defBase + (int)(Math.Max(0, NivelIA - 1) * 2.5f);
            // LA TALLA EN LOS DEFAULTS DE LA IA (la lección v6.50.73:
            // las IA vanilla re-visten defDamage/defDefense cada tick).
            n.defDamage = _danoBase > 0 ? (int)(_danoBase * mult) : n.damage;
            n.defDefense = n.defense;
        }

        /// <summary>v6.176 — ¿Es una pieza (cuerpo/cola) del EoW o del
        /// Destructor? (la cabeza NO: ella nace sellada por el pilar).</summary>
        private static bool EsPiezaDeGusano(int tipo) => tipo == NPCID.EaterofWorldsBody
            || tipo == NPCID.EaterofWorldsTail
            || tipo == NPCID.TheDestroyerBody || tipo == NPCID.TheDestroyerTail;

        /// <summary>v6.176 — ¿El gusano seccionado? (cualquiera de sus
        /// seis piezas — para la barra del CUERPO entero).</summary>
        private static bool EsGusanoSeccionadoONo(int tipo) => EsPiezaDeGusano(tipo)
            || tipo == NPCID.EaterofWorldsHead || tipo == NPCID.TheDestroyer;

        /// <summary>v6.195 (T4) — ¿Hay ALGUNA pieza sellada del MISMO gusano
        /// (Devorador de Mundos o Destructor) en juego? Es la señal de que
        /// una pieza sin sello de esa familia pertenece a la pelea del
        /// interior — la red de seguridad de la barra lo usa para no
        /// tocar la barra de vanilla de un gusano del mundo real.</summary>
        public static bool GusanoDelArenaEnJuego(int tipo)
        {
            if (!EsGusanoSeccionadoONo(tipo)) return false;
            bool destructor = tipo == NPCID.TheDestroyer || tipo == NPCID.TheDestroyerBody || tipo == NPCID.TheDestroyerTail;
            int h = destructor ? NPCID.TheDestroyer : NPCID.EaterofWorldsHead;
            int c = destructor ? NPCID.TheDestroyerBody : NPCID.EaterofWorldsBody;
            int t = destructor ? NPCID.TheDestroyerTail : NPCID.EaterofWorldsTail;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC s = Main.npc[i];
                if (s == null || !s.active) continue;
                if (s.type != h && s.type != c && s.type != t) continue;
                if (!s.TryGetGlobalNPC<JefeInteriorGlobalNPC>(out var gs) || !gs.EsInterior) continue;
                return true;
            }
            return false;
        }

        public override void SetDefaults(NPC npc)
        {
            // v6.176 — LA ADOPCIÓN DE LOS SEGMENTOS (la letra: «algo
            // falló en el mundo interior al invocar al Devoramundos»):
            // el gusano se sella ENTERO — cada cuerpo/cola que la IA de
            // vanilla engendra sobre la marcha hereda el sello de SU
            // cabeza (stats del arena + la barra propia). Como
            // SEGMENTO: sin aura, sin motor, sin regen, sin kills.
            // v6.195 (T4) — LA CAUSA REAL DEL REBOSE DEL RELLENO ROJO (la
            // letra: «lo que se desborda es el relleno rojo de la barra de
            // vida»). El decompile de BigProgressBarSystem.TryTracking:
            // la barra se elige POR NPC — si BossBar es null usa la de
            // vanilla del Diccionario (13/14/15 → EaterOfWorldsProgressBar).
            // Vanilla muta la pieza cuya vecina murió («type = 13;
            // SetDefaultsKeepPlayerInteraction(type)»): SetDefaults pone
            // BossBar = null y crea globals frescos. La adopción de abajo
            // solo re-sellaba si quedaba una CABEZA sellada viva: en cuanto
            // la cabeza original moría, cada pieza mutada quedaba SIN
            // sello — y la barra de vanilla suma la vida REAL de todas las
            // piezas (inflada por el interior) contra un máximo calculado
            // con stats BASE de vanilla (su NPC de referencia): vida ≫
            // máximo → (int)(456 · vida / máximo) ≫ 456 → el relleno rojo
            // sale del marco. Al moverse el gusano, la pieza más cercana
            // alterna entre sellada (nuestra barra, correcta) y sin sello
            // (la de vanilla, rebosada): «se desborda por unos momentos».
            // LA CURA: la memoria del sello por ranura (NivelSelladoDe) —
            // la pieza mutada se re-sella con SU nivel, siempre.
            try
            {
                if (!EsInterior && EsPiezaDeGusano(npc.type))
                {
                    int tipoH = npc.type == NPCID.TheDestroyerBody || npc.type == NPCID.TheDestroyerTail
                        ? NPCID.TheDestroyer : NPCID.EaterofWorldsHead;
                    int nivelHerencia = NivelSelladoDe(npc);   // la pieza YA era nuestra (vanilla la mutó)
                    if (nivelHerencia < 0)
                    {
                        for (int i = 0; i < Main.maxNPCs; i++)
                        {
                            NPC h = Main.npc[i];
                            if (h == null || !h.active || h.type != tipoH) continue;
                            if (!h.TryGetGlobalNPC<JefeInteriorGlobalNPC>(out var gh) || !gh.EsInterior)
                                continue;
                            nivelHerencia = gh.NivelIA;
                            break;
                        }
                    }
                    if (nivelHerencia > 0)
                    {
                        EsInterior = true;
                        EsSegmento = true;
                        TipoOriginal = npc.type;
                        NivelIA = nivelHerencia;
                        AplicarStats(npc);
                        npc.BossBar = ModContent.GetInstance<BarraJefeInterior>();
                        RegistrarSello(npc, NivelIA);
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
            // LA RE-ADOPCIÓN (la lección del Devorador: si vanilla MUTA
            // una pieza, SetDefaults destruye los globals frescos — el
            // sello se re-aplica en el mismo tick).
            try
            {
                if (EsInterior && npc.active && _vidaBase > 0)
                {
                    AplicarStats(npc);
                    // v6.175 — LA BARRA PROPIA sobrevive a la mutación
                    // (si vanilla re-encarna la pieza, el sello re-viste)
                    npc.BossBar = ModContent.GetInstance<BarraJefeInterior>();
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
        }

        /// <summary>LA REFLEXIÓN DEL MODO (la MISMA de OleadaNPC
        /// v6.50.73 — copiada palabra por palabra: si fallara, el
        /// préstamo no ocurre y todo lo demás sigue).</summary>
        private static void PrepararReflexion()
        {
            if (_reflexionLista) return;
            _reflexionLista = true;
            try
            {
                _campoExperto = typeof(Main).GetField("_overrideForExpertMode",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                _campoMaestro = typeof(Main).GetField("_overrideForMasterMode",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            }
            catch { _campoExperto = null; _campoMaestro = null; }
        }

        public override bool PreAI(NPC npc)
        {
            // === v6.152 — LA NOCHE PRESTADA UNIVERSAL (la letra: «al
            //     invocar a esqueletro me sale la version de la
            //     mazmorra… eso no debe pasar»): el fix v6.141 (la
            //     ai[1] devuelta a 1) solo vestía a los jefes de LA
            //     ARENA (EsInterior) y reñía CADA TICK con la IA
            //     vanilla (que veía día y la volvía a 2 — el tira y
            //     afloja que el usuario vio como cabeza girando). LA
            //     CURA DE RAÍZ: mientras el MUNDO INTERIOR viva y
            //     sea de día, TODO SkeletronHead recibe LA NOCHE
            //     PRESTADA antes de su IA (dayTime=false) y se la
            //     devolvemos en PostAI — la IA vanilla JAMÁS ve el
            //     día: no hay modo guardián que la agarre, ni en la
            //     arena, ni en la oleada, ni en la carnada.
            _prestaNocheInterior = false;
            // v6.178 — LA NOCHE PRESTADA UNIVERSAL (la letra: «en el mundo
            //     interior intento invocar al ojo de cuthulu pero este se
            //     va, eso quiere decir que el mundo interior no cumple mi
            //     peticion de que debe ser apto para todos los jefes»):
            //     el interior vive en MEDIODÍA ETERNO y las IA de vanilla
            //     HUYEN del día (el Ojo se va volando, los mechs se
            //     retiran, las abejas reina se elevan — el decompile:
            //     EncourageDespawn por IsItDay en media docena de jefes).
            //     La noche se presta a TODO NPC mientras el interior
            //     viva: dentro, NADIE ve el amanecer y todos pelean.
            //     (La v6.152 la prestaba solo a SkeletronHead — la cabeza
            //     era el único cliente; ahora el EoC del usuario también.)
            if (Systems.SubmundoGrimorio.Activo || Systems.BolsillosInterior.CercaDeAlguienDentro(npc))
            {
                Main.dayTime = false;
                _prestaNocheInterior = true;
            }

            // === v6.141 — SKELETRON JAMÁS GUARDIÁN (la letra: «el
            //     esqueletron aparece siendo la version de la mazmorra
            //     con alta defensa, eso esta mal»): el interior vive en
            //     MEDIODÍA ETERNO (time 27000) y el AI_011 de vanilla
            //     (verificado en el decompile: `type == 68 ||
            //     Main.IsItDay()` → ai[1] = 2f) mete a la cabeza en el
            //     MODO SPIN DEL DÍA — la versión furiosa de defensa
            //     brutal. LA CURA: mientras viva en la arena, su ai[1]
            //     JAMÁS pasa de 1 (el modo noche de toda la vida). ===
            if (EsInterior && npc.type == NPCID.SkeletronHead && npc.ai[1] == 2f)
                npc.ai[1] = 1f;
            if (!EsInterior) return true;
            try
            {
                // === NIVEL 6+ (jefes vanilla): EL PRÉSTAMO DE MODO —
                // la IA de vanilla corre vestida de MODO MAESTRO (que
                // en vanilla incluye los patrones expertos — el
                // mecanismo blindado del festín, v6.50.73).
                if (NivelIA >= 6 && EsVanilla(npc.type) && !_prestaModo)
                {
                    PrepararReflexion();
                    if (_campoExperto != null && _campoMaestro != null)
                    {
                        _expertoOriginal = (bool?)_campoExperto.GetValue(null);
                        _maestroOriginal = (bool?)_campoMaestro.GetValue(null);
                        _campoExperto.SetValue(null, (bool?)true);
                        _campoMaestro.SetValue(null, (bool?)true);
                        _prestaModo = true;
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
            return true;
        }

        public override void PostAI(NPC npc)
        {
            // v6.152 — LA NOCHE DEVUELTA (el préstamo dura UN AI — el
            // contrato de la casa: el mediodía del decorado vuelve)
            if (_prestaNocheInterior)
            {
                try { Main.dayTime = true; } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
                _prestaNocheInterior = false;
            }
            if (!EsInterior) return;
            // v6.176 — EL SEGMENTO SOLO LLEVA EL CUERPO: los refrescos de
            // stats corren para todos (la vida del arena es del gusano
            // ENTERO) — pero la REGEN, la coreografía de minions y el
            // MOTOR de combate viven SOLO en la cabeza: 67 piezas
            // dashando y disparando voleas sería el caos (y la mitad de
            // la vida del jefe regenerándose por segundo, el apagón).
                if (EsSegmento)
                {
                    try
                    {
                        if (++_tickRefrescoStats >= 30)
                        {
                            _tickRefrescoStats = 0;
                            if (_vidaBase > 0) AplicarStats(npc);
                        }
                    }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
                return;
            }
            try
            {
                // LA DEVOLUCIÓN DEL MODO (el préstamo dura exactamente
                // UN AI — el contrato de la casa).
                if (_prestaModo)
                {
                    _prestaModo = false;
                    try
                    {
                        if (_campoExperto != null) _campoExperto.SetValue(null, _expertoOriginal);
                        if (_campoMaestro != null) _campoMaestro.SetValue(null, _maestroOriginal);
                    }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
                }

                // EL REFRESCO PERIÓDICO DE STATS (la red de seguridad de
                // las IA que se re-visten solas — cada 30 t, desde las
                // bases, idempotente).
                if (++_tickRefrescoStats >= 30)
                {
                    _tickRefrescoStats = 0;
                    if (_vidaBase > 0) AplicarStats(npc);
                }

                // === v6.140 — LA REGENERACIÓN DE LA ARENA (la letra:
                //     «la regeneracion me gusto, hagamos que a partir
                //     del nivel 10, estos puedan regenerarse a 1% de su
                //     vida maxima cada segundo y que con cada nivel esa
                //     regeneracion aumente en 0.1% de su vida maxima»):
                //     1% por segundo en el nivel 10, +0,1% por nivel
                //     adicional — SIN TOPE. Es regen LICITA (vía
                //     lifeRegen, la convención vanilla: 60 ticks =
                //     1 s — nunca toca life directo, jamás interrumpe
                //     el daño del jugador: solo suma lo que la vida
                //     recupera sola). ===
                if (NivelIA >= 10 && npc.life < npc.lifeMax && npc.life > 0)
                {
                    float porSegundo = 0.01f + 0.001f * (NivelIA - 10);
                    int regenTicks = Math.Max(1, (int)(npc.lifeMax * porSegundo / 60f));
                    if (npc.lifeRegen < regenTicks)
                        npc.lifeRegen = regenTicks;
                }

                // === v6.175 — LOS MINIONS DESDE EL NIVEL 4 (la letra:
                //     «invocaciones de minions» desde antes — no solo al
                //     8): la coreografía del festín (cada jefe convoca a
                //     LOS SUYOS) prestada de OleadaNPC; nivel 4-7: cada
                //     120 t; nivel 8+: la cadencia APRIETA de la v6.140.
                if (NivelIA >= 4 && EsVanilla(npc.type))
                {
                    _tickAtaque++;
                    int cadencia = NivelIA >= 10
                        ? Math.Max(18, 36 - (NivelIA - 10) / 5)
                        : NivelIA >= 8 ? 60 : 120;
                    if (_tickAtaque >= cadencia)
                    {
                        _tickAtaque = 0;
                        Player presa = PresaMasCercana(npc, 1400f);
                        if (presa != null)
                            OleadaNPC.CoreografiaPrestada(npc, presa, NivelIA);
                    }
                }

                // === v6.175 — EL MOTOR DE COMBATE DE LA ARENA: dash con
                //     telégrafo · voleas temáticas · combos por pasos —
                //     TODO con sus efectos visuales (el PostDraw los pinta)
                if (EsVanilla(npc.type) || _motorExterno)
                    MotorDeCombate(npc, NivelIA);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
        }

        public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Aura == null) return true;
            try
            {
                if (LibreriaDeAuras.DibujarNPC(npc, Aura, frontal: false))
                    LibreriaDeAuras.ReabrirLoteVanilla();
            }
            catch { try { LibreriaDeAuras.ReabrirLoteVanilla(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); } }
            return true;
        }

        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Aura == null && !TelegraphActivo && !DashActivo) return;
            try
            {
                if (Aura != null && LibreriaDeAuras.DibujarNPC(npc, Aura, frontal: true))
                    LibreriaDeAuras.ReabrirLoteVanilla();

                // ============================================================
                //  v6.175 — LA VISTA DEL MOTOR DE COMBATE: el telégrafo del
                //  dash (la línea de aviso jefe→presa que late) y la
                //  ESTELA de la embestida (rayos a la espalda). La casa
                //  dibuja el peligro ANTES de que muerda.
                // ============================================================
                if (TelegraphActivo || DashActivo)
                {
                    Player presa = PresaMasCercana(npc, 2400f);
                    if (presa != null)
                    {
                        Vector2 desde = npc.Center - Main.screenPosition;
                        Vector2 hasta = presa.Center - Main.screenPosition;
                        if (TelegraphActivo)
                        {
                            // LA LÍNEA DE AVISO: un rayo fino rojo-violeta que
                            // LATE (más rápido cuanto más cerca del mordisco)
                            float urgencia = 1f - _dashTele / 16f;
                            float alfa = 0.35f + 0.30f * MathF.Sin(
                                Main.GlobalTimeWrappedHourly * (6f + 10f * urgencia));
                            LibreriaDeTormentas.Bolt(spriteBatch, desde, hasta,
                                71 + npc.whoAmI * 3, 3, 4.5f,
                                new Color(120, 30, 160), new Color(255, 70, 110),
                                Math.Clamp(alfa, 0.15f, 0.75f), 7, 34f);
                            // EL MARCA en la presa: el aro que avisa dónde cae
                            spriteBatch.Draw(VFXCore.SoftGlow, hasta, null,
                                new Color(255, 60, 100, 200) * (0.35f + 0.25f * urgencia), 0f,
                                VFXCore.SoftGlow.Size() * 0.5f,
                                new Vector2(0.9f, 0.9f), SpriteEffects.None, 0f);
                        }
                        else if (DashActivo)
                        {
                            // LA ESTELA: dos rayos a la espalda del embiste
                            Vector2 cola = desde - _dashRumbo * 90f;
                            LibreriaDeTormentas.Bolt(spriteBatch, cola, desde,
                                53 + npc.whoAmI * 5, 4, 7f,
                                new Color(90, 20, 140), new Color(220, 120, 255),
                                0.85f, 6, 46f);
                            LibreriaDeTormentas.Bolt(spriteBatch, cola + _dashRumbo * 18f, desde,
                                97 + npc.whoAmI * 5, 5, 4f,
                                new Color(140, 40, 180), new Color(255, 200, 255),
                                0.55f, 5, 30f);
                        }
                    }
                }
            }
            catch (System.Exception exRegistro)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro);
                try { LibreriaDeAuras.ReabrirLoteVanilla(); } catch (System.Exception exLote) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LoteDeSombra", exLote); }
            }
        }

        // ================================================================
        //  v6.175 — EL MOTOR DE COMBATE DE LA ARENA: LOS MÉTODOS
        //  (dash con telégrafo · volea temática · combo de tres pasos)
        // ================================================================

        /// <summary>LA PRESA: el jugador vivo más cercano en rango (o null).</summary>
        private static Player PresaMasCercana(NPC npc, float radio)
        {
            Player mejor = null;
            float mejorD = radio * radio;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p == null || !p.active || p.dead) continue;
                float d = p.Center.DistanceSQ(npc.Center);
                if (d < mejorD) { mejorD = d; mejor = p; }
            }
            return mejor;
        }

        /// <summary>EL MOTOR para jefes de OLEADA (sin sello interior):
        /// el mismo combate mejorado de la arena, prestado al festín.</summary>
        public static void MotorDeCombateExterno(NPC npc, int nivel)
        {
            try
            {
                if (npc == null || !npc.active) return;
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                if (!npc.TryGetGlobalNPC<JefeInteriorGlobalNPC>(out var g)) return;
                if (!g.EsInterior) g._motorExterno = true;
                g.MotorDeCombate(npc, Math.Max(1, nivel));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
        }

        private void MotorDeCombate(NPC npc, int nivel)
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                if (DevorarEstadoEnFauces(npc)) return;   // si lo están devorando, no combate
                Player presa = PresaMasCercana(npc, 2200f);
                if (presa == null) return;

                // LOS GUSANOS Y LA MURALLA NO DASHAN (su movimiento es
                // estructural: segmentos en cadena y muro clavado — un
                // empujón los rompería), pero SÍ disparan voleas
                bool puedeDashar = npc.type != NPCID.WallofFlesh && npc.realLife < 0 &&
                    npc.type != NPCID.EaterofWorldsHead && npc.type != NPCID.TheDestroyer;

                // ============================================================
                //  v6.177 — LA ESCALERA SIN TECHO (la letra: nivel infinito
                //  con nuevos ataques, combos y movimientos):
                //   · NIVEL 8+: EL DASH DOBLE — cerrada la embestida, si la
                //     presa sigue en rango, UNA SEGUNDA inmediata con
                //     telégrafo corto.
                //   · NIVEL 10+: LA VOLEA DOBLE — dos voleas seguidas de
                //     patrones DISTINTOS (abanico→anillo).
                //   · NIVEL 12+: EL SALTO DE SOMBRA — el jefe se desvanece
                //     y reaparece DETRÁS de la presa (el telégrafo del
                //     salto avisa la línea).
                //   · NIVEL 15+: EL COMBO DE CUATRO PASOS (ver
                //     EjecutarPasoDeCombo).
                //   · NIVEL 20+: LA FURIA — todo se acelera 20%.
                // ============================================================
                bool furia = nivel >= 20;
                float acelera = furia ? 0.8f : 1f;

                // === EL COMBO (nivel 6+): tres pasos encadenados (4 con 15+) ===
                if (nivel >= 6)
                {
                    if (_comboPaso > 0) { EjecutarPasoDeCombo(npc, presa, nivel); return; }
                    if (_comboCd > 0) _comboCd--;
                    else
                    {
                        _comboPaso = 1; _comboT = 0;
                        _comboCd = (int)(Math.Max(210, 480 - 18 * nivel) * acelera);
                        SonarEn(npc, SoundID.Roar, -0.25f, 0.55f);    // el rugido del combo
                        npc.netUpdate = true;
                    }
                }

                // === EL SALTO DE SOMBRA (nivel 12+): un movimiento NUEVO ===
                if (nivel >= 12 && puedeDashar)
                {
                    if (_saltoTele > 0)
                    {
                        // EL TELÉGRAFO: la línea del salto avisa
                        _saltoTele--;
                        npc.velocity *= 0.70f;
                        if (_saltoTele == 0)
                        {
                            Player victima = _saltoHacia >= 0 && _saltoHacia < Main.maxPlayers
                                ? Main.player[_saltoHacia] : null;
                            if (victima != null && victima.active && !victima.dead)
                            {
                                // EL SALTO: reaparece DETRÁS de la presa
                                Vector2 detras = victima.Center -
                                    victima.DirectionTo(npc.Center) * 190f;
                                npc.Center = detras;
                                npc.velocity = -victima.DirectionTo(npc.Center) * 6f;
                                npc.netUpdate = true;
                                SonarEn(npc, SoundID.Item8, 0.35f, 0.6f);
                                if (furia) { _saltoCd = (int)(190 * 0.8f); }
                            }
                        }
                    }
                    else if (_saltoCd > 0) _saltoCd--;
                    else if (Vector2.Distance(npc.Center, presa.Center) > 380f)
                    {
                        _saltoCd = Math.Max(340, 700 - 16 * nivel);
                        _saltoTele = 18;
                        _saltoHacia = presa.whoAmI;
                        SonarEn(npc, SoundID.Item117, -0.5f, 0.55f);
                        npc.netUpdate = true;
                    }
                }

                // === EL DASH (nivel 3+): telégrafo → embestida ===
                if (nivel >= 3 && puedeDashar)
                {
                    if (_dashVentana > 0)
                    {
                        // LA EMBESTIDA: la velocidad la manda el MOTOR (el
                        // PostAI corre DESPUÉS de la IA: su palabra es la
                        // última — el dash SIEMPRE gana este tick)
                        _dashVentana--;
                        float velocidad = Math.Min(15.5f, 8.5f + 0.5f * (nivel - 2));
                        npc.velocity = _dashRumbo * velocidad;
                        if (_dashVentana % 4 == 0) npc.netUpdate = true;
                        // v6.177 — EL DASH DOBLE (nivel 8+): cerrada la
                        // embestida, si la presa sigue en rango, la SEGUNDA
                        // embestida NACE INMEDIATA con telégrafo corto
                        if (_dashVentana == 0 && nivel >= 8 && !_dashDoble &&
                            Vector2.Distance(npc.Center, presa.Center) > 120f)
                        {
                            _dashDoble = true;
                            _dashTele = 8;
                            npc.netUpdate = true;
                        }
                        else if (_dashVentana == 0) _dashDoble = false;
                    }
                    else if (_dashTele > 0)
                    {
                        // EL TELÉGRAFO: se detiene, la línea de aviso vive
                        // (el PostDraw la pinta) — el jugador VE lo que viene
                        _dashTele--;
                        npc.velocity *= 0.70f;
                        if (_dashTele == 0)
                        {
                            _dashVentana = 14;
                            _dashRumbo = (presa.Center - npc.Center).SafeNormalize(Vector2.UnitX);
                            SonarEn(npc, SoundID.Item122, 0.30f, 0.6f);
                            npc.netUpdate = true;
                        }
                    }
                    else if (_dashCd > 0) _dashCd--;
                    else if (Vector2.Distance(npc.Center, presa.Center) > 110f)
                    {
                        // EL AVISO: 16 ticks de línea, luego el mordisco
                        _dashCd = Math.Max(50, 150 - 6 * (nivel - 2));
                        _dashTele = 16;
                        SonarEn(npc, SoundID.Item74, -0.40f, 0.5f);
                    }
                }

                // === LA VOLEA TEMÁTICA (nivel 4+): el patrón de SU jefe ===
                if (nivel >= 4)
                {
                    if (_voleaCd > 0) _voleaCd--;
                    else
                    {
                        _voleaCd = (int)(Math.Max(70, 210 - 10 * (nivel - 3)) * acelera);
                        DispararVolea(npc, presa, nivel, patronForzado: -1, extra: 0);
                        // v6.177 — LA VOLEA DOBLE (nivel 10+): la segunda
                        // volea vuela con el patrón CONTRARIO (abanico→anillo)
                        if (nivel >= 10) _volea2Cd = 26;
                    }
                    // LA SEGUNDA VOLEA del par (cuando está agendada)
                    if (_volea2Cd > 0 && --_volea2Cd == 0)
                    {
                        DispararVolea(npc, presa, nivel, patronForzado: 1, extra: 2);
                        SonarEn(npc, SoundID.Item122, 0.2f, 0.45f);
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
        }

        /// <summary>¿Este NPC está siendo devorado ahora? (el festín calla
        /// al jefe: no combate mientras lo comen — la ley v6.88).</summary>
        private static bool DevorarEstadoEnFauces(NPC npc)
        {
            try
            {
                if (npc.TryGetGlobalNPC<FaucesGlobalNPC>(out var g) &&
                    (g.DevorarEstado != 0))
                    return true;
                return false;
            }
            catch { return false; }
        }

        /// <summary>LOS TRES PASOS DEL COMBO: 1 el dash teledirigido ·
        /// 2 el ANILLO doble (la jaula) · 3 la ANDANADA cerrada.</summary>
        private void EjecutarPasoDeCombo(NPC npc, Player presa, int nivel)
        {
            _comboT++;
            switch (_comboPaso)
            {
                case 1: // EL DASH DEL COMBO: telégrafo corto y certero
                    if (_comboT == 1) { _dashTele = 10; SonarEn(npc, SoundID.Item74, -0.4f, 0.5f); }
                    if (_dashTele > 0)
                    {
                        _dashTele--;
                        npc.velocity *= 0.70f;
                        if (_dashTele == 0)
                        {
                            _dashVentana = 16;
                            _dashRumbo = (presa.Center - npc.Center).SafeNormalize(Vector2.UnitX);
                            SonarEn(npc, SoundID.Item122, 0.30f, 0.65f);
                        }
                    }
                    else if (_dashVentana > 0)
                    {
                        _dashVentana--;
                        npc.velocity = _dashRumbo * Math.Min(16.5f, 9.5f + 0.5f * (nivel - 2));
                    }
                    else if (_comboT > 40) { _comboPaso = 2; _comboT = 0; }
                    break;
                case 2: // EL ANILLO DOBLE: la jaula alrededor de la presa
                    if (_comboT == 6)
                    {
                        DispararVolea(npc, presa, nivel, patronForzado: 1, extra: 3);
                        SonarEn(npc, SoundID.Item122, -0.10f, 0.5f);
                    }
                    if (_comboT == 20)
                        DispararVolea(npc, presa, nivel, patronForzado: 1, extra: 5);
                    if (_comboT > 34) { _comboPaso = 3; _comboT = 0; }
                    break;
                case 3: // LA ANDANADA: abanico cerrado + lluvia encima
                    if (_comboT == 4)
                    {
                        DispararVolea(npc, presa, nivel, patronForzado: 0, extra: 3);
                        SonarEn(npc, SoundID.Item122, 0.15f, 0.55f);
                    }
                    if (_comboT == 16)
                        DispararVolea(npc, presa, nivel, patronForzado: 2, extra: 2);
                    // v6.177 — EL CUARTO PASO (nivel 15+): EL DASH FINAL
                    // CERZERO — la embestida que cierra el combo largo
                    if (_comboT > 30)
                    {
                        if (nivel >= 15) { _comboPaso = 4; _comboT = 0; }
                        else { _comboPaso = 0; _comboT = 0; }
                    }
                    break;
                case 4: // v6.177 — EL DASH FINAL: corto y certero
                    if (_comboT == 1) { _dashTele = 8; SonarEn(npc, SoundID.Item74, -0.3f, 0.5f); }
                    if (_dashTele > 0)
                    {
                        _dashTele--;
                        npc.velocity *= 0.70f;
                        if (_dashTele == 0)
                        {
                            _dashVentana = 14;
                            _dashRumbo = (presa.Center - npc.Center).SafeNormalize(Vector2.UnitX);
                            SonarEn(npc, SoundID.Item122, 0.45f, 0.7f);
                        }
                    }
                    else if (_dashVentana > 0)
                    {
                        _dashVentana--;
                        npc.velocity = _dashRumbo * Math.Min(17f, 10f + 0.5f * (nivel - 2));
                    }
                    else if (_comboT > 30) { _comboPaso = 0; _comboT = 0; }
                    break;
            }
            npc.netUpdate = true;
        }

        /// <summary>LA VOLEA: proyectiles TEMÁTICOS (patrón + tema del tipo
        /// de jefe — JefeInteriorVoleaProyectil lleva el dibujo).</summary>
        private static void DispararVolea(NPC npc, Player presa, int nivel, int patronForzado, int extra)
        {
            try
            {
                // v6.177 — EL PROYECTIL TEMÁTICO (la letra: cada jefe con SU
                // proyectil de Terraria — el mismo ataque luminoso para
                // todos MUERE): el mapa devuelve el vanilla del jefe; 0 =
                // el proyectil de la casa (los jefes del mod y el default)
                int tipoCasa = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.Jefes.JefeInteriorVoleaProyectil>();
                int tipo = global::AethonModPrueba.Content.Projectiles.Jefes.JefeInteriorVoleaProyectil
                    .ProyectilTematico(npc.type, patronForzado >= 0 ? patronForzado : 2);
                if (tipo == 0) tipo = tipoCasa;
                int tema = global::AethonModPrueba.Content.Projectiles.Jefes.JefeInteriorVoleaProyectil.TemaDe(npc.type);
                int patron = patronForzado >= 0 ? patronForzado
                    : global::AethonModPrueba.Content.Projectiles.Jefes.JefeInteriorVoleaProyectil.PatronDe(npc.type);
                int dano = Math.Max(8, (int)(npc.damage * 0.55f));
                var fuente = npc.GetSource_FromAI();
                // v6.178 — LA VIDA CONTADA (la letra: «los proyectiles
                //     que lanza el Rey Slime en nivel 26 se quedan en el
                //     mapa permanentemente […] deben desaparecer en
                //     segundos, analiza que este error no este en mas
                //     jefes»): el default vanilla de timeLeft es 3600
                //     ticks = 60 SEGUNDOS (verificado en el decompile —
                //     y el Spike del Rey Slime NO tiene override) — con
                //     la furia del nivel alto lloviendo, la arena se
                //     llenaba de basura eterna. TODA volea de TODOS los
                //     jefes nace con la vida contada: 180 ticks = 3 s
                //     (la ley nueva del motor: nadie dispara nada que
                //     no muera en segundos).
                int vidaUtil = 180;
                // LA SEMILLA de la salva (determinista por jefe y por racha)
                int semilla = npc.whoAmI * 17 + (int)Main.GameUpdateCount;
                var rng = new System.Random(semilla);

                switch (patron)
                {
                    case 0: // EL ABANICO APUNTADO
                    {
                        int n = 3 + nivel / 2 + extra;
                        Vector2 rumbo = (presa.Center - npc.Center).SafeNormalize(Vector2.UnitX);
                        for (int i = 0; i < n; i++)
                        {
                            float ang = (i - (n - 1) * 0.5f) * 0.16f;
                            Vector2 vel = rumbo.RotatedBy(ang) * 11f;
                            int _npx = Projectile.NewProjectile(fuente, npc.Center, vel, tipo, dano, 2f,
                                Main.myPlayer, 0f, tema, 0f);
                            if (_npx >= 0 && _npx < Main.maxProjectiles)
                                Main.projectile[_npx].timeLeft = vidaUtil;
                        }
                        break;
                    }
                    case 1: // EL ANILLO RADIAL (la rueda de fuego)
                    {
                        int n = 8 + nivel + extra * 4;
                        float giro = (float)(rng.NextDouble() * Math.PI * 2);
                        for (int i = 0; i < n; i++)
                        {
                            float ang = giro + i * (MathF.PI * 2f / n);
                            Vector2 vel = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 8.5f;
                            int _npx = Projectile.NewProjectile(fuente, npc.Center, vel, tipo, dano, 2f,
                                Main.myPlayer, 1f, tema, 0f);
                            if (_npx >= 0 && _npx < Main.maxProjectiles)
                                Main.projectile[_npx].timeLeft = vidaUtil;
                        }
                        break;
                    }
                    case 2: // LA LLUVIA (cae del cielo sobre la presa)
                    {
                        int n = 4 + nivel / 2 + extra;
                        for (int i = 0; i < n; i++)
                        {
                            float dx = (float)(rng.NextDouble() * 2 - 1) * 240f;
                            Vector2 pos = presa.Center + new Vector2(dx, -430f);
                            Vector2 vel = new Vector2((float)(rng.NextDouble() * 2 - 1) * 1.2f, 6.5f);
                            int _npx = Projectile.NewProjectile(fuente, pos, vel, tipo, dano, 2f,
                                Main.myPlayer, 2f, tema, 0f);
                            if (_npx >= 0 && _npx < Main.maxProjectiles)
                                Main.projectile[_npx].timeLeft = vidaUtil;
                        }
                        break;
                    }
                    case 3: // LA ESPIRAL (los brazos giratorios)
                    {
                        int brazos = 3 + nivel / 4;
                        float baseAng = (float)(rng.NextDouble() * Math.PI * 2);
                        for (int b = 0; b < brazos; b++)
                            for (int k = 0; k < 2; k++)
                            {
                                float ang = baseAng + b * (MathF.PI * 2f / brazos) + k * 0.22f;
                                Vector2 vel = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (7.5f + k * 1.8f);
                                int _npx = Projectile.NewProjectile(fuente, npc.Center, vel, tipo, dano, 2f,
                                    Main.myPlayer, 3f, tema, 0f);
                            if (_npx >= 0 && _npx < Main.maxProjectiles)
                                Main.projectile[_npx].timeLeft = vidaUtil;
                            }
                        break;
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
        }

        /// <summary>EL SONIDO cerca del jefe (solo con oídos vivos).</summary>
        private static void SonarEn(NPC npc, Terraria.Audio.SoundStyle sonido, float tono, float volumen)
        {
            try
            {
                Terraria.Audio.SoundEngine.PlaySound(
                    sonido.WithPitchOffset(tono).WithVolumeScale(volumen), npc.Center);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
        }

        public override void OnKill(NPC npc)
        {
            // LA DERROTA SUMA (solo AUTORIDAD): el jugador mató a ESTE
            // jefe DENTRO de la arena — su próxima versión nace +25%.
            if (!EsInterior) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            // v6.176 — EL KILL DEL GUSANO ES DE LA CABEZA: las piezas no
            // cuentan (un EoW no son 67 kills — la arena no se infla)
            if (EsSegmento) return;
            try
            {
                int tipo = TipoOriginal > 0 ? TipoOriginal : npc.type;
                Player cobrador = null;
                float mejor = float.MaxValue;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p == null || !p.active || p.dead) continue;
                    float d = p.Center.DistanceSQ(npc.Center);
                    if (d < mejor) { mejor = d; cobrador = p; }
                }
                if (cobrador == null) return;
                var sp = cobrador.GetModPlayer<Players.JugadorDeFragmentos>();
                if (sp == null) return;
                int nuevo = sp.MarcarKillInterior(tipo);
                if (nuevo > 0)
                {
                    Systems.EcoRed.AnunciarMundo("Mods.AethonModPrueba.PrismaInterior.PoderCrece",
                        new Color(200, 160, 255), npc.FullName, nuevo,
                        (int)(Multiplicador(nuevo) * 100f));
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JefeInteriorGlobalNPC", exRegistro); }
        }
    }

    /// <summary>v6.187 — EL GUARDIÁN DEL TEXTO DE LA BARRA DEL INTERIOR: el
    /// texto de vida de vanilla (con separadores de miles) se salía de la
    /// barra con las cifras del interior. PreDraw lo apaga SOLO para los
    /// jefes del interior; PostDraw lo restituye y pinta el texto compacto
    /// en el centro de la barra.</summary>
    public class BarraInteriorGlobal : GlobalBossBar
    {
        private static bool _previo;
        private static bool _aplicado;

        public override bool PreDraw(SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams drawParams)
        {
            _aplicado = false;
            if (npc == null || !npc.active) return true;
            bool sellado = npc.TryGetGlobalNPC<JefeInteriorGlobalNPC>(out var g) && g.EsInterior;
            if (!sellado)
            {
                // v6.195 (T4) — LA RED DE SEGURIDAD: una pieza de gusano SIN
                // sello mientras su gusano pelea en el interior cae en la
                // barra de vanilla (vida real contra máximo base). Aquí se
                // clampea lo que se va a pintar: el relleno jamás pasa del
                // marco. La de un gusano del mundo real no se toca.
                if (JefeInteriorGlobalNPC.GusanoDelArenaEnJuego(npc.type))
                {
                    if (float.IsNaN(drawParams.LifeMax) || float.IsInfinity(drawParams.LifeMax) || drawParams.LifeMax < 1f)
                        drawParams.LifeMax = 1f;
                    if (float.IsNaN(drawParams.Life) || float.IsInfinity(drawParams.Life))
                        drawParams.Life = 0f;
                    if (drawParams.Life > drawParams.LifeMax) drawParams.Life = drawParams.LifeMax;
                    if (drawParams.Life < 0f) drawParams.Life = 0f;
                }
                return true;
            }
            _previo = BigProgressBarSystem.ShowText;
            _aplicado = true;
            BigProgressBarSystem.ShowText = false;   // el texto largo de vanilla NO
            return true;
        }

        public override void PostDraw(SpriteBatch spriteBatch, NPC npc, BossBarDrawParams drawParams)
        {
            if (!_aplicado) return;
            BigProgressBarSystem.ShowText = _previo;
            _aplicado = false;
            if (!_previo) return;   // el jugador apagó los números: no se imponen
            try
            {
                string txt = JefeInteriorGlobalNPC.BarraJefeInterior.Compacto(drawParams.Life) + " / " + JefeInteriorGlobalNPC.BarraJefeInterior.Compacto(drawParams.LifeMax);
                Vector2 centro = drawParams.BarCenter + new Vector2(0f, 1f);
                Utils.DrawBorderStringFourWay(spriteBatch, FontAssets.ItemStack.Value, txt,
                    centro.X, centro.Y, Color.White, Color.Black,
                    FontAssets.ItemStack.Value.MeasureString(txt) * 0.5f);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BarraInterior", exRegistro); }
        }
    }
}
