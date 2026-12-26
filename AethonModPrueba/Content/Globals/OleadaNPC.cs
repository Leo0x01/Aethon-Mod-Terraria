using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.DataStructures;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.Items.Esencias;

namespace AethonModPrueba.Content.Globals
{
    /// <summary>
    /// OleadaNPC — EL SELLO DE LAS OLEADAS DEL GRIMORIO. Todo monstruo o
    /// jefe que el libro hambriento CONVOCA lleva esta marca:
    ///
    /// - v6.50.29 — EL MOTOR NATURAL DE VANILLA (la orden del usuario:
    ///   «investiga cómo funcionan las oleadas reales en terraria y usa
    ///   su mismo sistema»): las lunas de calabaza/escamarcha NO
    ///   engendran a nadie — multiplican el MOTOR NATURAL (spawnRate ×
    ///   0.2, maxSpawns × 2) y le REEMPLAZAN el pool. ESTA clase hace
    ///   EXACTAMENTE eso mientras la furia vive (EditSpawnRate +
    ///   EditSpawnPool): el motor de vanilla elige el tile en el anillo
    ///   0.52–0.7× pantalla del jugador (JUSTO FUERA DEL CUADRO —
    ///   «deberían estar más cerca»), valida suelo/aire/agua/lava (jamás
    ///   nacen en pared — la ruina de la cuna manual) y respeta los
    ///   límites del mundo. OnSpawn sella a los que el motor trae.
    /// - STATS ENFURECIDAS (v6.48, LA LETRA DEL USUARIO): la oleada k
    ///   multiplica la vida Y el ataque por ×(k+1) — la 1 golpea ×2 y la
    ///   10 ×11, monstruos Y jefes; LA OLEADA ESPECIAL (11) los viste a
    ///   ×15. La defensa sigue escalando aparte (chusma +2k, jefes +6k).
    /// - LA PROGRESIÓN ES DE MUERTES (v6.50.29 — como vanilla): cada
    ///   chusma sellada que cae suma su punto en OnKill →
    ///   GrimorioFuriaSistema.PuntoDeMuerte → el indicador y el avance
    ///   de oleada (el waveKills de las lunas de vanilla).
    /// - AGRESIÓN REAL (v6.48, CRECIENTE): la chusma re-objetiva y
    ///   empuja hacia la presa MÁS FUERTE con cada oleada (empuje
    ///   0.16+0.02k, techo 10+0.5k); los JEFES ya no son sagrados:
    ///   re-objetivo cada 20 ticks, los que surcan tiles HOMING hacia la
    ///   presa y los embistes (el lunge de la furia), y TODOS disparan
    ///   sus DIENTES (AtaqueOleadaProyectil — los ataques nuevos de
    ///   librería) con cadencia que crece con la oleada.
    /// - EL AURA (LibreriaDeAuras, la octava librería): capa trasera ANTES del
    ///   cuerpo (PreDraw) y el VELO frontal al 6% DESPUÉS (PostDraw) —
    ///   gris-blanca, en la 10 gris-negra con bordes rojo oscuro y en la
    ///   ESPECIAL el JUICIO (negra, rojo intenso, chispas carmesí).
    ///   Las partículas corren por Actualizar (AI, no render).
    /// - LA XP DE LA OLEADA: GlobalNPCDeExperiencia multiplica el cobro por
    ///   MultiplicadorXP() — oleada k paga ×(k+1), la ESPECIAL ×15.
    /// - EL PAGO EN METALES (v6.48): cada monstruo muerto suelta k
    ///   MONEDAS DE ORO y cada jefe de oleada k MONEDAS DE PLATINO (la
    ///   especial: 15) — la furia del libro paga lo que come. Los jefes
    ///   además dejan caer SU ESENCIA (EsenciaDeJefe — un nivel
    ///   completo para el libro).
    ///
    /// PROPAGACIÓN: los segmentos que los jefes-gusano y sus sirvientes
    /// engendran a su lado HEREDAN el sello al nacer (OnSpawn) — el
    /// Devorador entero y los Creepers del Cerebro visten el aura y la
    /// furia de su convocador. (Consecuencia querida y documentada: la
    /// marca también salta a los spawns NATURALES que caigan cerca de
    /// una oleada — el hambre del libro es contagiosa, y paga más XP Y
    /// más peligro: el sello es el sello.)
    ///
    /// LOTES (el contrato de la casa en PreDraw/PostDraw): LibreriaDeAuras vuelca
    /// su lote aditivo cerrando el activo; aquí se REABRE el lote del
    /// sprite de vanilla justo después (Deferred/AlphaBlend/LinearClamp
    /// con la matriz del mundo — el estado del dibujado de NPCs).
    ///
    /// v6.50.48 — LA QUINTA RONDA (la petición literal): «todos esas
    /// formas de ataques extras de los jefes, o sea los proyectiles
    /// brillantes y los tajos que tienen no combinan nada con el jefe»:
    /// LOS DIENTES DE LIBRERÍA MUEREN para los seis guardianes y nacen
    /// LAS COREOGRAFÍAS TEMÁTICAS — cada jefe invoca a LOS SUYOS (los
    /// monstruos y proyectiles ORIGINALES de Terraria): la Abeja Reina
    /// suelta ENJAMBRES de abejas vanilla, el Ojo convoca a sus
    /// Sirvientes, el Rey Gelatina escupe BOLAS DE GEL (el ítem Gel
    /// dibujado como proyectil) al saltar y aterrizar, el Cerebro
    /// ENGENDRA más Creepers + los monstruos del Carmesí, el Devorador
    /// se hace 3 VECES MÁS LARGO + los monstruos de la Corrupción, y
    /// Skeletron invoca esqueletos y lanza HUESOS (el proyectil vanilla
    /// del ítem Hueso). Y LOS TRES FIXES de la oleada: el préstamo de
    /// zona (el Devorador y el Cerebro ya NO SE VAN), el día ya no
    /// encierra a Skeletron en 9999 de defensa, y la BARRA DE VIDA de
    /// los jefes multi-pieza vuelve a caber en su marco.
    ///
    /// v6.50.73 — EL AMBIENTE PROPIO (la petición literal): «tanto el
    /// Ojo de Cthulhu como otros jefes, en las oleadas no tienen
    /// limitacion de dia, noche o bioma, la oleada es su propio ambiente
    /// ya que son jefes modificados... a cada jefe de oleada dale la IA
    /// que usa Terraria en el modo maestro, pero con las mejoras
    /// actuales que tiene». EL AMBIENTE PRESTADO (PreAI→PostAI): la IA
    /// de cada guardián corre con LOS OVERRIDES DE EXPERTO+MAESTRO (la
    /// IA maestra de vanilla ES la rama experta — master escala stats,
    /// y las stats ya las pone el sello), NOCHE PERPETUA para el Ojo y
    /// Skeletron (ya no huye del sol ni despierta el guardián de 9999),
    /// la JUNGLA prestada a la Reina, la NIEVE a Deerclops, la
    /// SUPERFICIE prestada para que la Reina jamás se encore, y la
    /// talla del sello ahora TAMBIÉN en defDamage/defDefense (las IA
    /// que se re-visten cada tick ya no borran la oleada). EL OJO YA NO
    /// SE DESPEGA: fuera del homing/embite inyectado (que lo
    /// sobre-empujaba a 600-1000 px de la presa en oleadas altas) y con
    /// EL ANCLA — más de 900 px y el libro lo trae de la mano.
    /// </summary>
    public class OleadaNPC : GlobalNPC
    {
        /// <summary>v6.151 — TRUE mientras un jefe de oleada pelea con
        /// LA NOCHE PRESTADA (el Skeletron/Ojo de la furia del grimorio).
        /// Lo lee SubmundoGrimorio.PreUpdateWorld: el mediodía eterno del
        /// mundo interior NO pisa el préstamo — el guardián pelea NORMAL
        /// (cero modo mazmorra dentro del dios).</summary>
        public static bool NochePrestadaActiva;
        public override bool InstancePerEntity => true;

        /// <summary>¿Este NPC fue convocado por la furia del grimorio?</summary>
        public bool EsDeOleada = false;
        /// <summary>El número de oleada que lo convocó (1..11).</summary>
        public int Oleada = 0;
        /// <summary>
        /// v6.50.59 — EL NIVEL DE FURIA del festín que lo convocó (1..10):
        /// el castigo del portador — TODAS las criaturas del festín escalan
        /// vida/daño/defensa/agresión con ÉL, además de la oleada interna.
        /// </summary>
        public int Nivel = 1;
        /// <summary>¿Es la VERSIÓN ESPECIAL del jefe de la oleada?</summary>
        public bool EsJefeDeOleada = false;
        /// <summary>
        /// v6.48 — ¿Es de LA OLEADA ESPECIAL (11 — El Juicio)? Todos los
        /// jefes juntos a ×15: stats, XP y aura del JUICIO.
        /// </summary>
        public bool EsEspecial = false;
        /// <summary>El perfil del aura que viste (null = sin aura).</summary>
        public AuraPerfil Aura = null;

        // ================================================================
        //  v6.50.116 — EL SELLO RESERVADO (la letra: «los jefes de las
        //  oleadas no deben contar para los cambios del mundo… todos
        //  los jefes de oleadas son de oleadas y están separados de
        //  los logros de sus versiones originales así que no afectan
        //  la progresión del juego, solo afectan al grimorio como tal
        //  y su propia progresión así como al hambre entre otras cosas
        //  del grimorio»). El jefe de oleada muere con su IDENTIDAD
        //  vanilla guardada AQUÍ y el NPC entregado a vanilla con
        //  type/netID en 0: NI flags de mundo (downedBoss3 y la
        //  mazmorra abierta por el esqueletrón de la letra), NI
        //  meteorito (downedBoss2/spawnMeteor), NI logros
        //  (CountKillForAchievements→NotifyNPCKilled), NI
        //  celebración, NI loot vanilla (el solver cae por netID) —
        //  los SEIS jefes del festín pagan SOLO lo del grimorio:
        //  platino, esencia, XP y hambre (todo el mod lee SU verdad
        //  por TipoVerdadero/JefeVerdadero).
        //  VERIFICADO al IL de ESTE tML (2026.08.3.0): NPCLoader.
        //  CheckDead corre ANTES de NPCLoot; dentro de NPCLoot el
        //  orden es CountKillForAchievements → bestiario → PreKill →
        //  loot → OnKill (AQUÍ pagan el mod) → DoDeathEvents (los
        //  flags — con type 0 el switch no casa NINGÚN caso) →
        //  dinero (por value, intacto). El netID 0 tiene entrada en
        //  ContentSamples.NpcBestiaryCreditIdsByNpcNetIds (el bucle
        //  de Initialize arranca en −65: RegisterKill(0) no truena,
        //  cuenta en una entrada invisible).
        // ================================================================

        /// <summary>El type REAL del jefe de oleada aislado (0 = sin
        /// reservar — vivo o muerto por camino no aislado).</summary>
        public int TipoReservado = 0;
        /// <summary>El flag boss REAL del jefe de oleada aislado.</summary>
        public bool JefeReservado = false;

        private int _tickAggro = 0;
        private int _tickAtaque = 0;   // el tempo de los dientes
        private int _tickLunge = 0;    // el tempo de los embites
        private int _tickEscupe = 0;   // v6.50.59 — el tempo del escupitajo del Devorador

        // v6.50.10 — LAS BASES DEL SELLO (idempotencia de Marcar): las
        // stats capturadas en la PRIMERA marca; toda re-marca recalcula
        // desde aquí — nunca encadena multiplicadores (ver Marcar).
        private int _vidaBase = -1;
        private int _danoBase = 0;
        private int _defensaBase = 0;
        private float _kbBase = 1f;

        // v6.50.48 — EL PRE-ESCALADO DEL HOOK DE LA BARRA: si este NPC
        // nació (SetDefaults) mientras la barra de su familia estaba
        // viva, su lifeMax llegó YA multiplicado — Marcar lo DESHACE para
        // no encadenar el multiplicador (la pieza real queda a SU talla;
        // la referencia de la barra, que nunca pasa por Marcar, conserva
        // la escala y el denominador de la barra casa con el numerador).
        private float _preEscala = 1f;

        // v6.50.48 — EL PRÉSTAMO DE ZONA (el fix del jefe que SE VA):
        // el estado del flag original del jugador mientras dura el AI
        // de esta pieza (PreAI lo presta, PostAI lo devuelve).
        // v6.50.93 — EL PRÉSTAMO ES A TODA LA MESA (la letra del usuario:
        // «los jefes y monstruos invocados en las oleadas no se vean
        // afectados por los parametros de biomas o climas que sus
        // versiones originales, ten en cuenta que las versiones de oleada
        // son entidades separadas de las originales por lo tanto no se ven
        // afectadas"): la IA vanilla del Devorador pregunta «¿ALGUIEN vive
        // en la Corrupción?» (barrido por TODOS los jugadores) y su
        // chequeo puede correr con target=255 (el primer tick de un
        // recién nacido) o con el target muerto — el préstamo ya NO
        // depende del npc.target: se prestan las zonas a TODOS los vivos
        // y el chequeo de vanilla SIEMPRE encuentra a su gente. (A un
        // jugador muerto no se le presta nada: ni vanilla ni nosotros lo
        // contamos — que el jefe espere al resucitado.)
        private bool _zonaPrestada = false;
        private readonly List<Player> _presasDeZonas = new List<Player>(8);
        private readonly List<bool> _zoCrimson = new List<bool>(8);
        private readonly List<bool> _zoCorrupt = new List<bool>(8);
        private readonly List<bool> _zoJungla = new List<bool>(8);
        private readonly List<bool> _zoNieve = new List<bool>(8);

        // v6.50.93 — EL REGISTRO DE LOS QUE MUTAN (LA CURA DEL DEVORADOR
        // QUE SE FUE — la letra: «en la oleada el devorador de mundo
        // aparecio y se fue»). LA CAUSA RAÍZ (decompile de NPC.cs): al
        // PARTIR al gusano, vanilla MUTA el cuerpo huérfano en CABEZA
        // («type = 13; SetDefaultsKeepPlayerInteraction(13)») — y
        // NPC.SetDefaults ARRANCA CON «_globals = null»: los globals del
        // NPC se DESTRUYEN y se re-instancian FRESCOS. El sello de la
        // oleada muere con la instancia: la cabeza nueva nace SIN
        // EsDeOleada (sin CheckActive, sin stats del festín, sin aura),
        // SIN préstamo de zona — y su IA vanilla («¿nadie vive en la
        // Corrupción?») la entierra hacia abajo y, pasada la mitad de la
        // roca, APAGA LA CADENA ENTERA con active=false DIRECTO (ningún
        // hook lo detiene). El jugador mata la cabeza, el resto del
        // gusano «se va». LA CURA: este registro recuerda el sello POR
        // SLOT (whoAmI) y SetDefaults lo RE-ADOPTA al ver la mutación —
        // la cabeza partida vuelve al festín en el MISMO tick.
        private sealed class SelloVivo
        {
            public int Oleada;
            public bool Jefe;
            public bool Especial;
            public int Nivel;
            public uint Tick;
        }
        private static readonly Dictionary<int, SelloVivo> _sellados = new Dictionary<int, SelloVivo>(64);
        // 15 s sin refresco (un NPC muerto no corre PreAI) = el slot ya no es del festín
        private const uint TTL_SELLO = 900u;

        // ==================================================================
        //  v6.50.73 — EL AMBIENTE PRESTADO DE LA OLEADA (la letra: «tanto
        //  el Ojo de Cthulhu como otros jefes, en las oleadas no tienen
        //  limitacion de dia, noche o bioma, la oleada es su propio
        //  ambiente ya que son jefes modificados... a cada jefe de oleada
        //  dale la IA que usa Terraria en el modo maestro, pero con las
        //  mejoras actuales que tiene»).
        //
        //  Durante el AI de un JEFE DE OLEADA el mundo se VISTE de SU
        //  ambiente y PostAI lo devuelve TODO (el préstamo dura
        //  exactamente UN AI):
        //  · LA IA DEL MODO MAESTRO — Main.expertMode/masterMode son en
        //    tML PROPIEDADES de solo lectura respaldadas por los campos
        //    PRIVADOS _overrideForExpertMode/_overrideForMasterMode (el
        //    mecanismo del slider del modo viaje — decompile
        //    confirmado). El préstamo escribe ESOS overrides: la IA
        //    vanilla del jefe corre sus ramas EXPERTAS (en vanilla LA IA
        //    MAESTRA ES LA RAMA EXPERTA — master solo escala stats y
        //    afina los lerps de daño al 100%) y el mundo real queda
        //    intocado al devolverlos.
        //  · LA NOCHE PERPETUA — el Ojo huye del sol (velocity.Y-0.04 +
        //    EncourageDespawn al leer Main.IsItDay()) y Skeletron se
        //    viste de guardián (damage 1000/defense 9999, el giro
        //    eterno): para SU IA siempre es de noche (Main.dayTime
        //    prestado — nace y pelea a cualquier hora).
        //  · LA COLMENA FLOTANTE — la Reina se encoraja (+1 nivel de
        //    furia) cuando su cuerpo cruza Main.worldSurface: prestamos
        //    la línea para que NUNCA esté «sobre la superficie».
        //  · LAS ZONAS DEL GUARDIÁN — Carmesí para el Cerebro,
        //    Corrupción para el Devorador (v6.50.48) y NUEVAS: Jungla
        //    para la Reina, Nieve para Deerclops: la IA de vanilla lee
        //    SU bioma y ni se van ni se encoran.
        // ==================================================================
        private bool _prestaDia = false;         // ¿prestó Main.dayTime?
        private bool _diaOriginal = true;
        private bool _prestaSuperficie = false;  // ¿prestó Main.worldSurface?
        private double _superficieOriginal = 0.0;
        private bool _prestaModo = false;        // ¿prestó experto/maestro?
        private bool? _expertoOriginal = null;   // _overrideForExpertMode
        private bool? _maestroOriginal = null;   // _overrideForMasterMode

        // v6.50.73 — LA RED DEL PRÉSTAMO ATASCADO: si la IA vanilla TRUENA
        // entre PreAI y PostAI (tML traga la excepción y sigue), el mundo
        // quedaría vestido de ambiente prestado PARA SIEMPRE (día robado =
        // noche eterna). EL AUTO-CURADO: el préstamo vive en UN SOLO SLOT
        // estático — el próximo PreAI de cualquier jefe devuelve el
        // préstamo viejo ANTES de vestir el nuevo, y el vigía del festín
        // (GrimorioFuriaSistema.PostUpdateWorld → VigilarPrestamo) lo
        // revisa cada tick. Los préstamos son SECUENCIALES por
        // construcción (la IA de cada NPC corre completa antes de la del
        // siguiente): jamás hay dos abiertos a la vez.
        private static OleadaNPC _prestamoAbierto = null;

        // v6.50.73 — LA REFLEXIÓN DEL MODO (cacheada una sola vez): los
        // campos privados bool? de Terraria.Main que respaldan las
        // propiedades expertMode/masterMode.
        private static System.Reflection.FieldInfo _campoExperto = null;
        private static System.Reflection.FieldInfo _campoMaestro = null;
        private static bool _reflexionLista = false;

        // v6.50.48 — EL RITMO DEL REY (la física del salto leída de la
        // velocidad, no de su ai[]): la caída y el aterrizaje del Rey
        // Gelatina escupen las BOLAS DE GEL.
        private float _prevVelY = 0f;
        private bool _prevEnSuelo = false;
        // v6.50.56 — EL TELETRANSPORTE DEL REY (ai[1] de su aiStyle 15:
        // 5 = desvaneciendo, 6 = materializando, 0-3 = ciclo de saltos):
        // leer el ESTADO además de la velocidad — el teletransporte ES su
        // «salto» más firma y la velocidad lo atraviesa sin verlo.
        private float _prevAi1Rey = 0f;

        // ==================================================================
        //  EL SELLADO
        // ==================================================================

        /// <summary>
        /// Marca este NPC como criatura de la oleada k (especial=true →
        /// la 11, EL JUICIO) y aplica TODAS las consecuencias: stats
        /// enfurecidos, aura y knockback resistido. Llamado por
        /// GrimorioFuriaSistema JUSTO DESPUÉS de NPC.NewNPC (OnSpawn
        /// corre DENTRO de NewNPC — todavía no existía la marca).
        /// v6.50.59 — EL NIVEL: el festín de nivel N escala TODO con N
        /// (la oleada interna k sigue escalando también — el castigo se
        /// compone: la oleada 5 de un festín de nivel 5 pega ×6·×1.8).
        /// </summary>
        public void Marcar(NPC npc, int oleada, bool jefe, bool especial = false, int nivel = 1)
        {
            // v6.152 — LA IDENTIDAD DEL GUARDIÁN DE OLEADA (la letra:
            //     «debe estar identificado como esqueletro mazmorra,
            //     ya que es diiferente al esqueletron normal»): el
            //     SkeletronHead del festín es SU PROPIA CRIATURA — la
            //     versión de mazmorra con el sello del grimorio — y se
            //     LLAMA distinto: el jugador sabe a cuál enfrenta.
            if (jefe && npc.type == NPCID.SkeletronHead)
                npc.GivenName = "Esqueletron Mazmorra";
            try
            {
                // v6.50.48 — EL DESHACE DEL PRE-ESCALADO: si el hook de la
                // barra ya multiplicó este lifeMax en su nacimiento (la
                // referencia fresca de la familia), las BASES se capturan
                // SIN la escala — la pieza real queda a SU talla exacta y
                // la referencia de la barra conserva la suya.
                float esc = _preEscala > 1f ? _preEscala : 1f;
                _preEscala = 1f;

                // v6.50.10 — IDEMPOTENCIA (EL FIX DE LA CORRUPCIÓN DEL
                // FESTÍN): Marcar podía llegar DOS VECES al mismo NPC.
                // La herencia de OnSpawn corre DENTRO de NPC.NewNPC y
                // sella PRIMERO (el anillo de la chusma nace a 380-700px
                // del portador — casi siempre a <800px de un marcado:
                // hereda el sello); y el convocador (SpawnMonstruo /
                // SpawnJefeOleada / el Juicio) sella DESPUÉS al volver de
                // NewNPC. El cuerpo viejo re-escalaba lifeMax/damage desde
                // los valores YA escalados y re-multiplicaba
                // knockBackResist → ×(k+1)² de vida y daño (×121 en la
                // oleada 10, ×225 en El Juicio) con el knockback resistido
                // al 12%: monstruos inmortales de 4-5 cifras que no se
                // interrumpen — "se corrompe el mundo" durante el festín.
                // AHORA la PRIMERA marca captura las stats BASE y toda
                // re-marca recalcula DESDE ELLAS con el sello FINAL (el
                // convocador manda: su oleada/jefe/especial pisan a la
                // herencia — la cabeza del jefe queda con stats de JEFE,
                // no de chusma contagiada).
                if (!EsDeOleada || _vidaBase < 0)
                {
                    _vidaBase = esc > 1f ? Math.Max(1, (int)(npc.lifeMax / esc)) : npc.lifeMax;
                    _danoBase = npc.damage;
                    _defensaBase = npc.defense;
                    _kbBase = npc.knockBackResist;
                }

                EsDeOleada = true;
                EsEspecial = especial;
                Oleada = especial ? 11 : (oleada < 1 ? 1 : (oleada > 10 ? 10 : oleada));
                EsJefeDeOleada = jefe;
                // v6.50.59 — EL NIVEL DEL FESTÍN (1..10): la marca manda
                // (la herencia y el convocador viajan con él).
                Nivel = Math.Max(1, Math.Min(10, nivel));

                // === STATS: LA LETRA DEL USUARIO (v6.48 + v6.50.59) ===
                // La oleada k: vida Y daño ×(k+1) — la 1 ×2, la 10 ×11,
                // para chusma Y jefes. LA ESPECIAL: ×15.
                // v6.50.59 — EL NIVEL ENCIMA (la letra: «la fuerza, poder,
                // vida y defensa de los monstruos aumenta en consecuencia
                // del nivel de las oleadas»): ×(1 + 0.20·(nivel−1)) — un
                // festín de nivel 5 golpea ×1.8 MÁS, de nivel 10 ×2.8.
                // (v6.50.10: siempre DESDE LAS BASES — jamás encadenado.)
                float mult = MultiplicadorStats;

                int nuevaVida = (int)(_vidaBase * mult);
                if (nuevaVida < 1) nuevaVida = 1;
                npc.lifeMax = nuevaVida;
                npc.life = nuevaVida;
                if (_danoBase > 0)
                    npc.damage = (int)(_danoBase * mult);
                // v6.50.59 — LA DEFENSA ESCALA CON LA OLEADA Y EL NIVEL (la
                // letra: «todos los monstruos o jefes de las oleadas deben
                // ver su defensa aumentada en consecuencia del numero de
                // oleadas»): chusma +2k+3(n−1) · jefes +6k+8(n−1).
                npc.defense = _defensaBase + DefensaExtra(jefe);
                npc.knockBackResist = _kbBase * 0.35f; // la furia no se interrumpe

                // v6.50.73 — LA TALLA DEL SELLO EN LOS DEFAULTS DE LA IA:
                // las IA vanilla se re-visten cada tick desde
                // defDamage/defDefense (Skeletron: «defense = defDefense;
                // damage = defDamage» al tope de su AI; la Reina experta:
                // «defense = defDefense + rampa») — esos defaults nacían
                // VAINILLA (ScaleStats solo los llena en mundos
                // experto/maestro) y BORRABAN el sello cada tick: el
                // Skeletron de la oleada 10 peleaba con SU daño de
                // siempre. Ahora los defaults SON el sello y las
                // modificaciones de estado de la IA (el −10 del giro, el
                // +25 por mano del experto, la rampa de la Reina) se
                // aplican ENCIMA de la talla de la oleada — la IA
                // maestra CON las mejoras actuales, como pidió la letra.
                npc.defDamage = _danoBase > 0 ? (int)(_danoBase * mult) : npc.damage;
                npc.defDefense = npc.defense;

                // === EL AURA ===
                Aura = AuraPerfil.OleadaGrimorio(Oleada);
                Aura.Radio = RadioSegun(npc, jefe);

                npc.netUpdate = true; // MP: mejor esfuerzo de la casa (SP-first)

                // v6.153 — EL BOLETO ETERNO DEL GUARDIÁN (la letra:
                // «todos los jefes de las oleadas […] no se vayan sin
                // importar si es de dia o no»): los jefes sellados
                // nacen con SU BOLETO ALTO — vanilla retira como
                // 'fantasmas' a los que dejan caducar timeLeft (el
                // Deerclops raro, que sobrevive AL festín, era el que
                // se esfumaba). El PreAI lo RENUEVA cada tick (abajo).
                if (jefe)
                {
                    npc.timeLeft = int.MaxValue / 2;
                    npc.netAlways = true;
                }

                // v6.50.48 — EL CENSO DE LAS PIEZAS (la maquinaria del
                // fix de la barra): cada pieza de multi-jefe (segmentos
                // del Devorador, Creepers del Cerebro) que nace sellada
                // se cuenta — el denominador de la barra de vanilla
                // (vida de una pieza FRESCA × número ASUMIDO de piezas)
                // se recalibra con el multiplicador y el largo REAL.
                if (npc.type == NPCID.EaterofWorldsHead || npc.type == NPCID.EaterofWorldsBody ||
                    npc.type == NPCID.EaterofWorldsTail)
                    GrimorioFuriaSistema.PiezaDevoradorNacio(MultiplicadorStats);
                else if (npc.type == NPCID.Creeper)
                    GrimorioFuriaSistema.PiezaCerebroNacio(MultiplicadorStats);

                // v6.50.93 — EL REGISTRO DEL SELLO (por SLOT): si vanilla
                // MUTA esta pieza (cuerpo→cabeza al partir al Devorador),
                // SetDefaults borra este global y re-adopta desde aquí.
                _sellados[npc.whoAmI] = new SelloVivo
                {
                    Oleada = Oleada,
                    Jefe = EsJefeDeOleada,
                    Especial = EsEspecial,
                    Nivel = Nivel,
                    Tick = Main.GameUpdateCount
                };
            }
            catch { EsDeOleada = false; }
        }

        // ==================================================================
        //  v6.50.48 - EL HOOK DE LA BARRA (EL FIX DEL DESBORDE)
        // ==================================================================

        /// <summary>
        /// LA REFERENCIA DE LA BARRA, ESCALADA COMO SUS PIEZAS.
        ///
        /// LA CAUSA (decompile de EaterOfWorldsProgressBar y
        /// BrainOfCthuluBigProgressBar): la barra de vida de vanilla para
        /// los jefes multi-pieza divide la suma de las vidas ACTUALES
        /// (que la oleada multiplica x(k+1)) entre la vida de una pieza
        /// FRESCA (SetDefaults(14/267) cada frame, vida VAINILLA) x un
        /// numero ASUMIDO de piezas. Con la oleada 2 (x3) el relleno ya
        /// se salia del marco; en la 10 (x11) la barra media ONCE
        /// marcos. EL FIX: este hook ve nacer ESA referencia (tML pasa
        /// por los GlobalNPC.SetDefaults de TODO NPC, incluida la
        /// efimera de la barra) y la multiplica por EL MISMO
        /// multiplicador de la oleada y por el FACTOR DE LARGO REAL
        /// (piezas nacidas / piezas asumidas): el denominador vuelve a
        /// casa con el numerador y el relleno NUNCA supera el marco.
        /// Las piezas REALES que nacen mientras la barra vive tambien
        /// pasan por aqui: llegan pre-escaladas y Marcar las deshace
        /// (nunca se encadena el multiplicador).
        /// </summary>
        public override void SetDefaults(NPC npc)
        {
            try
            {
                // v6.50.93 — LA RE-ADOPCIÓN DEL SELLO (LA MUTACIÓN DEL
                // DEVORADOR — la letra: «el devorador de mundo aparecio y
                // se fue»). Al partir al gusano, vanilla corre
                // «type = 13; SetDefaultsKeepPlayerInteraction(13)» — y
                // SetDefaults DESTRUYE los globals del NPC (_globals =
                // null en el decompile) para re-instanciarlos FRESCOS:
                // ESTE hook corre sobre la instancia fresca de la cabeza
                // mutada (el NPC sigue ACTIVO y con SU whoAmI — los
                // NewNPC normales pasan por aquí con active=false y la
                // referencia efímera de la barra viene apagada: jamás
                // adoptan). El registro devuelve el sello en el MISMO
                // tick: stats del festín, CheckActive, aura, préstamo de
                // zona — la cabeza partida SIGUE SIENDO DE LA OLEADA (y
                // vanilla ya no la entierra: su chequeo de Corrupción
                // siempre encuentra a la mesa prestada).
                if (npc.active && npc.whoAmI >= 0 && npc.whoAmI < Main.maxNPCs &&
                    npc.type == NPCID.EaterofWorldsHead && GrimorioFuriaSistema.Activo &&
                    _sellados.TryGetValue(npc.whoAmI, out SelloVivo previo) &&
                    Main.GameUpdateCount - previo.Tick <= TTL_SELLO)
                {
                    Marcar(npc, previo.Oleada, previo.Jefe, previo.Especial, previo.Nivel);
                }

                // EL DEVORADOR: la barra referencia un CUERPO fresco (14)
                // y asume GetEaterOfWorldsSegmentsCount()+2 piezas.
                if (npc.type == NPCID.EaterofWorldsBody)
                {
                    float escala = GrimorioFuriaSistema.EscalaBarraDevorador();
                    if (escala > 1f)
                    {
                        npc.lifeMax = Math.Max(1, (int)(npc.lifeMax * escala));
                        npc.life = npc.lifeMax;
                        _preEscala = escala;
                    }
                }
                // EL CEREBRO: la barra referencia un CREEPER fresco (267)
                // y asume GetBrainOfCthuluCreepersCount() creepers.
                else if (npc.type == NPCID.Creeper)
                {
                    float escala = GrimorioFuriaSistema.EscalaBarraCerebro();
                    if (escala > 1f)
                    {
                        npc.lifeMax = Math.Max(1, (int)(npc.lifeMax * escala));
                        npc.life = npc.lifeMax;
                        _preEscala = escala;
                    }
                }
            }
            catch { _preEscala = 1f; }
        }

        /// <summary>
        /// EL MULTIPLICADOR DE STATS: ×(oleada+1) — la 1 ×2 … la 10 ×11;
        /// la OLEADA ESPECIAL ×15 (la letra del usuario). v6.50.59 — EL
        /// NIVEL ENCIMA: ×(1 + 0.20·(nivel−1)) — la oleada 5 del festín de
        /// nivel 5 pega ×6·×1.8 = ×10.8 (la especial se queda ×15 PLANO:
        /// el Juicio es el Juicio).
        /// </summary>
        public float MultiplicadorStats
        {
            get
            {
                if (EsEspecial) return 15f;
                float porOleada = Oleada + 1f;
                float porNivel = 1f + 0.20f * (Nivel - 1);
                return porOleada * porNivel;
            }
        }

        /// <summary>
        /// v6.50.59 — LA DEFENSA EXTRA DEL SELLO: crece con la OLEADA y con
        /// EL NIVEL (la letra: «todos deben ver su defensa aumentada en
        /// consecuencia del numero de oleadas… y la fuerza, poder, vida y
        /// defensa aumenta en consecuencia del nivel»).
        /// </summary>
        public int DefensaExtra(bool jefe)
        {
            if (EsEspecial) return 6 * 11;              // el Juicio como siempre
            int n = Math.Max(1, Nivel);
            return jefe ? 6 * Oleada + 8 * (n - 1) : 2 * Oleada + 3 * (n - 1);
        }

        /// <summary>
        /// EL MULTIPLICADOR DE XP (lo lee GlobalNPCDeExperiencia): ×(oleada+nivel) — la
        /// 1 de nivel 1 paga ×2, la 5 de nivel 5 ×10; la ESPECIAL ×15.
        /// </summary>
        public int MultiplicadorXP => EsEspecial ? 15 : Oleada + Math.Max(1, Nivel);

        /// <summary>El radio del aura según el tamaño del bicho (los jefes visten más grande).</summary>
        private static float RadioSegun(NPC npc, bool jefe)
        {
            float baseR = (npc.width + npc.height) * 0.45f + 26f;
            if (jefe) baseR *= 1.35f;
            return baseR;
        }

        /// <summary>
        /// v6.50.29 — EL SELLO EN EL NACIMIENTO (el motor natural trae a la
        /// horda — el sello la viste):
        ///
        /// · MIENTRAS LA CHUSMA ESTÁ EN MARCHA (fase Monstruos): TODO hostil
        ///   no-town no-jefe que nace — el natural del motor reemplazado,
        ///   el de una estatua, el colado — queda sellado como chusma de la
        ///   oleada actual: el festín es del mundo, el mundo entero es
        ///   comida. (Los spawns del motor ya son SOLO del pool de la furia
        ///   para el portador — esto sella también a los que nazcan de otra
        ///   ventana.)
        /// · HERENCIA POR PADRE (cualquier fase): los segmentos que los
        ///   jefes engendran (el Devorador, los Creepers del Cerebro, los
        ///   Sirvientes del Ojo…) heredan el sello DEL PADRE — el festín no
        ///   regala XP ni monedas por las piezas en cascada.
        /// </summary>
        public override void OnSpawn(NPC npc, IEntitySource source)
        {
            try
            {
                if (EsDeOleada) return; // ya sellado por su convocador

                // LA HERENCIA POR PADRE (segmentos de gusano, Creepers,
                // Sirvientes): el sello del que los escupe — v6.50.59:
                // TAMBIÉN EL NIVEL (el castigo se hereda completo).
                if (source is EntitySource_Parent padre && padre.Entity is NPC papi &&
                    papi.active)
                {
                    // v6.51.2 — TryGet (la lectura segura: un padre aislado
                    // ya no tiene el global legible y GetGlobal lanzaba).
                    if (papi.TryGetGlobalNPC<OleadaNPC>(out var selloPapi) &&
                        selloPapi.EsDeOleada)
                    {
                        Marcar(npc, selloPapi.Oleada, selloPapi.EsJefeDeOleada, selloPapi.EsEspecial,
                            selloPapi.Nivel);
                        return;
                    }
                }

                // EL SELLO DE LA FURIA (fase de chusma): todo hostil nuevo
                // es comida del libro (v6.50.59 — al NIVEL del festín).
                if (GrimorioFuriaSistema.ChusmaEnMarcha &&
                    !npc.friendly && !npc.townNPC && !npc.boss && !npc.SpawnedFromStatue)
                {
                    Marcar(npc, GrimorioFuriaSistema.OleadaActual, jefe: false,
                        nivel: GrimorioFuriaSistema.NivelFuriaPublico);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        // ==================================================================
        //  EL VIAJE DEL SELLO POR LA RED (v6.50.1 — flags con el NPC)
        // ==================================================================

        /// <summary>
        /// v6.50.1 — FIX: los flags de oleada viajan con el NPC (el aura del
        /// JUICIO se dibuja en los clientes de MP — antes solo el server los
        /// tenía: los GlobalNPC de instancia NO viajan solos). Corre cuando
        /// el NPC se sincroniza (MessageID.SyncNPC: netUpdate, creación y
        /// jugadores que entran a media oleada). ESCRITURA SIMÉTRICA
        /// EXACTA con ReceiveExtraAI (mismo orden y tipos).
        /// v6.50.2 — LOS STATS ESCALADOS TAMBIÉN CAMINAN: el msg 23 de
        /// vanilla NO lleva damage/defense/lifeMax (solo life, con el bit
        /// life==lifeMax fijando life=lifeMax VAINILLA) — el daño
        /// NPC→jugador se evalúa en el CLIENTE con SU copia → los remotos
        /// recibían daño ×1 (la promesa "la 10 golpea ×11" no existía en
        /// MP). Con el 4º bit se envían los 5 stats EXACTOS del server y
        /// el cliente los ASIGNA (idempotente por construcción: cada sync
        /// re-asigna los mismos valores — nunca se re-multiplican).
        /// </summary>
        public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter writer)
        {
            // v6.50.15 — ARMADURA (auditoría R55-c): tML NO envuelve el
            // SendExtraAI (el receive sí lo captura) — una excepción aquí
            // rompería la sincronización del NPC en toda la sesión MP.
            try
            {
                bitWriter.WriteBit(EsDeOleada);
                bitWriter.WriteBit(EsEspecial);
                bitWriter.WriteBit(EsJefeDeOleada);
                bitWriter.WriteBit(EsDeOleada); // lleva stats: solo las bestias del festín
                writer.Write((byte)Oleada);
                writer.Write((byte)Math.Max(1, Nivel)); // v6.50.59 — el nivel del festín
                if (EsDeOleada)
                {
                    // Los stats ESCALADOS de la autoridad (tal cual los tiene).
                    writer.Write(npc.lifeMax);
                    writer.Write(npc.life);
                    writer.Write(npc.damage);
                    writer.Write(npc.defense);
                    writer.Write(npc.knockBackResist);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        /// <summary>
        /// v6.50.1 — FIX (el simétrico de SendExtraAI): el cliente asigna los
        /// flags de instancia con los datos leídos Y reconstruye el aura —
        /// PreDraw/PostDraw leen Aura en el cliente y sin reconstruirla el
        /// sello llegaba pero el JUICIO seguía invisible.
        /// v6.50.2 — ASIGNA los stats escalados (exactos del server): el
        /// handler del msg 23 corre ANTES de este hook (life incluida — el
        /// bit life==lifeMax del vanilla fija una lifeMax SIN escalar: esta
        /// asignación la corrige con el valor real). Asignación, nunca
        /// multiplicación: cada sync deja la copia idéntica a la autoridad.
        /// </summary>
        public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader reader)
        {
            // v6.50.15 — ARMADURA (auditoría R55-c): si el paquete llega
            // truncado/corrupto (versión mixta, desconexión a mitad de
            // sync), degrada a "NPC sin festín" en vez de envenenar el
            // estado de la sesión.
            try
            {
                EsDeOleada = bitReader.ReadBit();
                EsEspecial = bitReader.ReadBit();
                EsJefeDeOleada = bitReader.ReadBit();
                bool llevaStats = bitReader.ReadBit();
                Oleada = reader.ReadByte();
                Nivel = Math.Max(1, (int)reader.ReadByte()); // v6.50.59 — el nivel del festín

                if (llevaStats)
                {
                    npc.lifeMax = reader.ReadInt32();
                    npc.life = reader.ReadInt32();
                    npc.damage = reader.ReadInt32();
                    npc.defense = reader.ReadInt32();
                    npc.knockBackResist = reader.ReadSingle();
                }

                if (EsDeOleada && Aura == null)
                {
                    Aura = AuraPerfil.OleadaGrimorio(Oleada);
                    Aura.Radio = RadioSegun(npc, EsJefeDeOleada);
                }
            }
            catch
            {
                EsDeOleada = false;
                EsEspecial = false;
                EsJefeDeOleada = false;
                Oleada = 0;
                Nivel = 1;
                Aura = null;
            }
        }

        // ==================================================================
        //  LA AGRESIÓN (chusma Y jefes — la furia crece con la oleada)
        // ==================================================================

        // ==================================================================
        //  v6.50.27 — LA INMUNIDAD DE DESPAWN (LA CAUSA RAÍZ del reporte
        //  «las oleadas sigue sin funcionar, la activo y no veo enemigos»)
        //  ==================================================================

        // ==================================================================
        //  v6.50.29 — LOS MANDOS DEL MOTOR NATURAL DE VANILLA
        //  (el mismo asiento que usan las lunas de calabaza/escamarcha:
        //  NPC.SpawnNPC consulta estos hooks ANTES de elegir el tile y
        //  la criatura — la furia solo APRIETA el acelerador y cambia
        //  el menú; el MOTOR de vanilla hace TODO el trabajo de siempre:
        //  el anillo 0.52-0.7 pantalla, el suelo, el aire, el agua)
        //  ==================================================================

        /// <summary>
        /// EL ACELERADOR: mientras la chusma está en marcha, el motor
        /// natural del portador se MULTIPLICA como el de las lunas de
        /// vanilla (spawnRate × 0.2 — la furia aprieta MÁS con cada
        /// oleada: la 10 corre a ×0.08, un monstruo cada ~1.2 s por
        /// intento de tick) y el tope de vivos crece con la oleada
        /// (10+4k: la 1 sostiene 14, la 10 sostiene 50 — «cada oleada
        /// salen MÁS enemigos»). Solo el ciclo del PORTADOR (la comida
        /// es suya); los demás jugadores ven el mundo normal.
        /// </summary>
        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            try
            {
                if (!GrimorioFuriaSistema.ChusmaEnMarcha) return;
                Player portador = GrimorioFuriaSistema.Portador;
                if (portador == null || player == null || player.whoAmI != portador.whoAmI) return;

                int k = GrimorioFuriaSistema.OleadaActual;
                float mult = GrimorioFuriaSistema.MultiplicadorSpawnRate(k);
                if (spawnRate > 1)
                    spawnRate = Math.Max(1, (int)(spawnRate * mult));
                maxSpawns = Math.Max(maxSpawns, GrimorioFuriaSistema.TopeVivos(k));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        /// <summary>
        /// EL MENÚ: mientras la chusma está en marcha, el pool de spawns
        /// del portador es REEMPLAZADO por el menú del bioma (el mismo
        /// reemplazo que hace la luna de calabaza con sus rutinas — aquí
        /// con el pool ponderado de tModLoader). El motor de vanilla
        /// sigue eligiendo DÓNDE (anillo 0.52-0.7× pantalla: justo fuera
        /// del cuadro, MÁS CERCA que la cuna manual de 1300-1600 px) y
        /// VALIDANDO el tile (suelo/aire/agua/lava — jamás en pared).
        /// </summary>
        public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
        {
            try
            {
                if (!GrimorioFuriaSistema.ChusmaEnMarcha) return;
                Player portador = GrimorioFuriaSistema.Portador;
                if (portador == null || spawnInfo.Player == null ||
                    spawnInfo.Player.whoAmI != portador.whoAmI) return;

                // ==============================================================
                //  v6.50.56 — LA CASA DE LA CHUSMA: ni entre muros ni bajo
                //  tierra (la letra: «algunos enemigos de las oleadas se
                //  siguen generando entre los muros y bajo tierra entre la
                //  tierra»). El motor natural de vanilla puede elegir
                //  bolsas de aire SUBTERRÁNEAS del anillo de spawn (la
                //  cueva sellada bajo tus pies, el hueco entre los muros
                //  de una estructura): mientras el portador esté en la
                //  SUPERFICIE, todo intento de nacimiento en un tile con
                //  MURO de fondo (muro natural = dentro de la tierra;
                //  muro colocado = dentro de una casa) o claramente POR
                //  DEBAJO de sus pies VACÍA el menú — este intento no nace
                //  nada y el motor reintenta en otro tile al próximo tick
                //  (como toda invasión: la chusma llega POR EL AIRE
                //  LIBRE). En el subsuelo (el portador abajo) la cueva es
                //  su casa y el motor sigue como siempre.
                // ==============================================================
                Player pl = spawnInfo.Player;
                bool portadorEnSuperficie = !pl.ZoneDirtLayerHeight && !pl.ZoneRockLayerHeight &&
                                             !pl.ZoneUnderworldHeight && !pl.ZoneDungeon;
                // v6.50.60 — LA CAPA DE TIERRA YA NO ES TIERRA DE NADIE (la
                // letra: «en algunos niveles de la oleada los monstruos
                // siguen apareciendo entre los muros y bajo tierra»): el
                // chequeo de la .56 SOLO corría con el portador en la
                // SUPERFICIE — en cuanto pisaba la capa de tierra
                // (ZoneDirtLayerHeight: la entrada de la cueva, la casa
                // cavada en la loma) la protección moría ENTERA y el motor
                // sembraba bolsas de aire en la roca PROFUNDA. AHORA la
                // capa de tierra tiene SU REGLA: los muros son su casa
                // (cueva es cueva) PERO nada nace MÁS ABAJO de su propio
                // suelo (margen 10 tiles — la chusma nace en TU nivel de
                // cueva, no en bolsas bajo tus pies).
                bool portadorEnTierra = pl.ZoneDirtLayerHeight && !pl.ZoneRockLayerHeight &&
                                         !pl.ZoneUnderworldHeight && !pl.ZoneDungeon;
                if (portadorEnSuperficie || portadorEnTierra)
                {
                    int sx = spawnInfo.SpawnTileX, sy = spawnInfo.SpawnTileY;
                    bool bajoTierra = sy > spawnInfo.PlayerFloorY +
                        (portadorEnSuperficie ? 6 : 10);
                    bool entreMuros = false;
                    if (sx > 5 && sx < Main.maxTilesX - 5 && sy > 5 && sy < Main.maxTilesY - 5)
                    {
                        Tile tl = Main.tile[sx, sy];
                        entreMuros = tl != null && tl.WallType != 0;  // muro natural o colocado = DENTRO de algo
                    }
                    // Superficie: ni muros ni sótano. Capa de tierra: SOLO
                    // se veta lo que nace bajo tu propio suelo (la cueva al
                    // nivel del portador es su casa).
                    if (bajoTierra || (portadorEnSuperficie && entreMuros))
                    {
                        pool.Clear();   // este intento no nace: el motor prueba otro tile
                        return;
                    }
                }

                var menu = GrimorioFuriaSistema.PoolDeOleada;
                if (menu == null || menu.Count == 0) return;

                // EL MENÚ DEL FESTÍN (limpio y PONDERADO — v6.50.59: el
                // bioma del portador pesa EL DOBLE que los acompañantes del
                // nivel): el motor solo escupe la comida del libro mientras
                // la oleada viva — y el menú CAMBIA EN VIVO cuando el
                // portador se muda de bioma (GrimorioFuriaSistema reconstruye
                // el pool cada medio segundo).
                pool.Clear();
                foreach (var par in menu)
                    pool[par.Key] = par.Value;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        /// <summary>
        /// EL SELLO NO SE APAGA SOLO: NPC.CheckActive desactiva a cualquier
        /// hostil que pase 750 ticks (12,5 s) fuera del rectángulo
        /// pantalla+tamaño de TODOS los jugadores (verificado en el
        /// decompile: timeLeft-- hasta 0 → active=false). La cuna del
        /// festín nace FUERA de ese rectángulo por diseño («fuera de
        /// pantalla»): la chusma despertaba condenada — los limos saltaban
        /// tras la colina durante 12,5 segundos y DESAPARECÍAN sin que el
        /// jugador viera UNO. Mientras el festín vive, los convocados por
        /// el libro son del EVENTO: viven hasta que los maten o la furia
        /// termine. (Terminado el festín, este hook devuelve true y los
        /// sobrevivientes se apagan por el camino de vanilla.)
        /// </summary>
        public override bool CheckActive(NPC npc)
        {
            try
            {
                if (EsDeOleada && GrimorioFuriaSistema.Activo) return false;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
            return true;
        }

        // ==================================================================
        //  v6.50.73 — LA MAQUINARIA DEL PRÉSTAMO
        // ==================================================================

        /// <summary>
        /// v6.50.73 — LA REFLEXIÓN DEL MODO MAESTRO (una sola vez):Main.
        /// expertMode/masterMode son PROPIEDADES de solo lectura en tML,
        /// respaldadas por los campos PRIVADOS _overrideForExpertMode/
        /// _overrideForMasterMode (bool? — el mecanismo del slider de
        /// dificultad del modo viaje). Si la reflexión fallara (tML de un
        /// futuro que los renombrara), el préstamo del modo simplemente
        /// no ocurre — TODO lo demás del mod sigue igual.
        /// </summary>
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

        /// <summary>
        /// v6.50.73 — LA DEVOLUCIÓN DEL AMBIENTE (idempotente y global-
        /// segura): devuelve el día robado, la línea de la superficie, el
        /// modo REAL del mundo y las zonas del jugador. La llama PostAI
        /// (el camino de siempre) y la red del préstamo atascado (el
        /// auto-curado del PreAI + el vigía del festín).
        /// </summary>
        private static void DevolverAmbiente()
        {
            OleadaNPC p = _prestamoAbierto;
            if (p == null) return;
            _prestamoAbierto = null;
            try
            {
                if (p._prestaModo)
                {
                    p._prestaModo = false;
                    if (_campoExperto != null) _campoExperto.SetValue(null, p._expertoOriginal);
                    if (_campoMaestro != null) _campoMaestro.SetValue(null, p._maestroOriginal);
                }
                if (p._prestaDia)
                {
                    p._prestaDia = false;
                    Main.dayTime = p._diaOriginal;
                    // v6.151 — el anuncio MUERE con el préstamo (nadie
                    // más tiene la noche: el mediodía del interior vuelve)
                    if (NochePrestadaActiva) NochePrestadaActiva = false;
                }
                if (p._prestaSuperficie)
                {
                    p._prestaSuperficie = false;
                    Main.worldSurface = p._superficieOriginal;
                }
                // v6.50.93 — LA MESA ENTERA: cada jugador prestado recobra
                // SUS cuatro zonas (el préstamo ya no es del target solo)
                if (p._presasDeZonas.Count > 0)
                {
                    for (int i = 0; i < p._presasDeZonas.Count; i++)
                    {
                        Player pl = p._presasDeZonas[i];
                        if (pl != null && pl.active)
                        {
                            pl.ZoneCrimson = p._zoCrimson[i];
                            pl.ZoneCorrupt = p._zoCorrupt[i];
                            pl.ZoneJungle = p._zoJungla[i];
                            pl.ZoneSnow = p._zoNieve[i];
                        }
                    }
                    p._presasDeZonas.Clear();
                    p._zoCrimson.Clear();
                    p._zoCorrupt.Clear();
                    p._zoJungla.Clear();
                    p._zoNieve.Clear();
                    p._zonaPrestada = false;
                }
            }
            catch
            {
                // la devolución NUNCA puede fallar a medias sin dejar rastro:
                // se apagan los flags y el vigía del próximo tick re-ensaya
                p._prestaModo = false;
                p._prestaDia = false;
                p._prestaSuperficie = false;
                p._presasDeZonas.Clear();
                p._zoCrimson.Clear();
                p._zoCorrupt.Clear();
                p._zoJungla.Clear();
                p._zoNieve.Clear();
                p._zonaPrestada = false;
            }
        }

        /// <summary>
        /// v6.50.73 — EL VIGÍA DEL PRÉSTAMO (lo llama GrimorioFuriaSistema
        /// cada tick del mundo): si una IA truena entre PreAI y PostAI, el
        /// préstamo puede quedar VESTIDO — aquí se devuelve. El auto-curado
        /// del PreAI cubre el caso común; esta es la red del mundo entero.
        /// </summary>
        internal static void VigilarPrestamo()
        {
            if (_prestamoAbierto != null) DevolverAmbiente();
        }

        /// <summary>
        /// v6.241 — OLVIDAR EL PRÉSTAMO (lo llama
        /// AmbienteOleadaSistema.OnWorldUnload): la marca
        /// <c>NochePrestadaActiva</c> y el préstamo abierto sobrevivían al
        /// mundo que se descarga. Aquí NO se devuelve nada: los valores
        /// originales eran del mundo que se va; solo se suelta la
        /// referencia y se apaga la marca para que el mundo siguiente
        /// empiece limpio.
        /// </summary>
        public static void OlvidarPrestamo()
        {
            _prestamoAbierto = null;
            NochePrestadaActiva = false;
        }

        /// <summary>
        /// PreAI v6.50.73 — EL AMBIENTE PRESTADO DE LA OLEADA (la letra:
        /// «la oleada es su propio ambiente ya que son jefes modificados»
        /// + «dale la IA que usa Terraria en el modo maestro, pero con
        /// las mejoras actuales que tiene»).
        ///
        /// v6.50.48 — EL PRÉSTAMO DE ZONA (el fix de los dos jefes que SE
        /// VAN): la IA vanilla del Cerebro (aiStyle 26) sube al jefe hacia
        /// el cielo y lo hace FANTASMA cuando su presa NO está en el
        /// Carmesí, y la del Devorador (aiStyle 6) MATA la cadena si
        /// NINGÚN jugador vive en la Corrupción — el préstamo les da la
        /// zona de su guardián. v6.50.73 LE SUMA: la JUNGLA para la Reina
        /// (sin ella se encora fuera de su colmena) y la NIEVE para
        /// Deerclops (sin ella «debería irse a casa»).
        ///
        /// v6.50.73 — LA NOCHE PERPETUA: el Ojo de Cthulhu HUYE del sol
        /// (velocity.Y −= 0.04 + EncourageDespawn al leer Main.IsItDay())
        /// y Skeletron se VISTE DE GUARDIÁN de día (damage 1000 / defense
        /// 9999, el giro eterno — su aiStyle 11 fuerza ai[1]=2 al amanecer).
        /// La oleada ES su propio ambiente: durante el AI de esos dos,
        /// Main.dayTime se presta en FALSO — nacen, pelean y CAEN a
        /// cualquier hora. (El sorteo de JefeDeLaOleada ya no veta al Ojo
        /// de día — ver GrimorioFuriaSistema.)
        ///
        /// v6.50.73 — LA COLMENA FLOTANTE: la Reina se encora (+1 nivel de
        /// furia: más y más rápidas cargas) cuando su cuerpo está sobre la
        /// línea de la superficie — se presta Main.worldSurface para que su
        /// IA nunca la cruce.
        ///
        /// v6.50.73 — LA IA DEL MODO MAESTRO: se prestan los overrides de
        /// experto+maestro y la IA vanilla del jefe corre SUS RAMAS EXPERTAS
        /// con los lerps de daño al 100% (en vanilla la IA maestra ES la
        /// rama experta — el decompile no tiene UNA sola rama masterMode en
        /// estas IA; master escala stats, que aquí ya pone el sello): el
        /// Ojo acelera sus sirvientes/embestidas y transforma al 65% con
        /// acelerones por distancia; Skeletron lanza HUESOS y gana defensa
        /// por mano viva; la Reina sube defensa con cada golpe y carga más
        /// y más rápido; el Rey escupe limos con PÚAS; el Devorador cría a
        /// los voladores de su bioma; el Cerebro teje SUS ILUSIONES;
        /// Deerclops suelta las MANOS DE SOMBRA. LAS MEJORAS ACTUALES
        /// VIVEN ENCIMA: el sello (stats ×(k+1)·nivel, defensa, aura,
        /// coreografías) y, desde hoy, la talla también en
        /// defDamage/defDefense (ver Marcar) — la IA maestra de un jefe
        /// MODIFICADO, no la de un jefe de museo.
        /// </summary>
        public override bool PreAI(NPC npc)
        {
            try
            {
                // v6.50.73 — EL AUTO-CURADO (por si una IA truena entre
                // PreAI y PostAI): el préstamo viejo se devuelve ANTES de
                // vestir el nuevo — el mundo jamás queda vestido.
                if (_prestamoAbierto != null) DevolverAmbiente();

                // v6.50.93 — EL REGISTRO VIVO: el sello de ESTE slot
                // refresca su hora (un NPC muerto ya no corre PreAI) y,
                // cada ~8,5 s, los sellos sin frescura expiran (slots
                // reciclados por NewNPC — el barrido los olvida antes de
                // que alguien ajeno herede un sello por accidente).
                if (EsDeOleada && _sellados.TryGetValue(npc.whoAmI, out SelloVivo vivo))
                    vivo.Tick = Main.GameUpdateCount;
                if ((Main.GameUpdateCount & 511u) == 0u && _sellados.Count > 0)
                {
                    List<int> vencidos = null;
                    foreach (var par in _sellados)
                    {
                        if (Main.GameUpdateCount - par.Value.Tick > TTL_SELLO)
                        {
                            if (vencidos == null) vencidos = new List<int>();
                            vencidos.Add(par.Key);
                        }
                    }
                    if (vencidos != null)
                        for (int i = 0; i < vencidos.Count; i++)
                            _sellados.Remove(vencidos[i]);
                }

                if (EsDeOleada)
                {
                    // LOS GUARDIANES DE VERDAD (los tipos del festín —
                    // ni las manos de Skeletron ni las piezas en
                    // cascada, aunque hereden el sello de jefe)
                    bool esGuardian =
                        npc.type == NPCID.KingSlime ||
                        npc.type == NPCID.EyeofCthulhu ||
                        npc.type == NPCID.QueenBee ||
                        npc.type == NPCID.BrainofCthulhu ||
                        npc.type == NPCID.EaterofWorldsHead ||
                        npc.type == NPCID.SkeletronHead ||
                        npc.type == NPCID.Deerclops;
                    bool algoPrestado = false;

                    // === v6.50.93 — LAS ZONAS DE LA OLEADA, A TODA LA MESA
                    //     (la letra del usuario: «los jefes y monstruos
                    //     invocados en las oleadas no se vean afectados por
                    //     los parametros de biomas o climas que sus
                    //     versiones originales, ten en cuenta que las
                    //     versiones de oleada son entidades separadas de
                    //     las originales por lo tanto no se ven afectadas»).
                    //     EL DEVORADOR DE OLEADA — y los Devoradores que
                    //     escupe en el subsuelo — NO leen la Corrupción
                    //     del mundo: su IA vanilla pregunta «¿ALGUIEN vive
                    //     en la Corrupción?» y, sin respuesta, lo entierra
                    //     y APAGA la cadena entera (active=false directo,
                    //     que ningún hook detiene). Se presta la zona a
                    //     TODOS los vivos durante su AI, SIN target (su
                    //     chequeo nace con target=255 en el primer tick y
                    //     con el target muerto cuando alguien cae). El
                    //     Cerebro su Carmesí, la Reina su Jungla, Deerclops
                    //     su Nieve: la oleada ES su propio ambiente. ===
                    bool prestaCorrupt = npc.type == NPCID.EaterofWorldsHead ||
                                         npc.type == NPCID.DevourerHead;
                    bool prestaCrimson = esGuardian && EsJefeDeOleada && npc.type == NPCID.BrainofCthulhu;
                    bool prestaJungla = esGuardian && EsJefeDeOleada && npc.type == NPCID.QueenBee;
                    bool prestaNieve = esGuardian && EsJefeDeOleada && npc.type == NPCID.Deerclops;
                    if (prestaCorrupt || prestaCrimson || prestaJungla || prestaNieve)
                    {
                        for (int i = 0; i < Main.maxPlayers; i++)
                        {
                            Player pl = Main.player[i];
                            if (pl == null || !pl.active || pl.dead) continue;
                            _presasDeZonas.Add(pl);
                            _zoCrimson.Add(pl.ZoneCrimson);
                            _zoCorrupt.Add(pl.ZoneCorrupt);
                            _zoJungla.Add(pl.ZoneJungle);
                            _zoNieve.Add(pl.ZoneSnow);
                            if (prestaCrimson) pl.ZoneCrimson = true;
                            if (prestaCorrupt) pl.ZoneCorrupt = true;
                            if (prestaJungla) pl.ZoneJungle = true;
                            if (prestaNieve) pl.ZoneSnow = true;
                        }
                        _zonaPrestada = _presasDeZonas.Count > 0;
                        if (_zonaPrestada) algoPrestado = true;
                    }

                    if (esGuardian && EsJefeDeOleada)
                    {
                        // v6.153 — EL BOLETO SE RENUEVA CADA TICK (la
                        // letra: los jefes NO se van): jamás caducan por
                        // timeLeft — viven hasta caer o hasta que el
                        // festín muera (el resto del motor, intacto).
                        npc.timeLeft = int.MaxValue / 2;

                        bool algoDelGuardian = false;

                        // === LA NOCHE PERPETUA (solo los que leen el
                        // día: el Ojo que huye y el guardián que gira)
                        if ((npc.type == NPCID.EyeofCthulhu || npc.type == NPCID.SkeletronHead) &&
                            Main.dayTime)
                        {
                            _diaOriginal = Main.dayTime;
                            Main.dayTime = false;
                            _prestaDia = true;
                            algoDelGuardian = true;
                        }

                        // === LA COLMENA FLOTANTE (la Reina jamás
                        // «sobre la superficie») ===
                        if (npc.type == NPCID.QueenBee && Main.worldSurface > 0.0)
                        {
                            _superficieOriginal = Main.worldSurface;
                            Main.worldSurface = 0.0; // su Y/16 jamás será «sobre» 0
                            _prestaSuperficie = true;
                            algoDelGuardian = true;
                        }

                        // === LA IA DEL MODO MAESTRO (los overrides) ===
                        if (!_prestaModo)
                        {
                            PrepararReflexion();
                            if (_campoExperto != null && _campoMaestro != null)
                            {
                                _expertoOriginal = (bool?)_campoExperto.GetValue(null);
                                _maestroOriginal = (bool?)_campoMaestro.GetValue(null);
                                _campoExperto.SetValue(null, (bool?)true);
                                _campoMaestro.SetValue(null, (bool?)true);
                                _prestaModo = true;
                                algoDelGuardian = true;
                            }
                        }

                        if (algoDelGuardian)
                            algoPrestado = true;
                    }

                    if (algoPrestado)
                    {
                        _prestamoAbierto = this;
                        // v6.151 — LA NOCHE PRESTADA, ANUNCIADA (para el
                        // clamp del mediodía del mundo interior: mientras
                        // un Skeletron/Ojo de oleada peleaba con SU noche,
                        // el decorado NO la pisa — el guardián pelea
                        // NORMAL, jamás en modo mazmorra).
                        if (_prestaDia) NochePrestadaActiva = true;
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }


            if (EsDeOleada && !npc.boss)
            {
                _tickAggro++;
                // v6.50.59 — MÁS AGRESIVA (la letra: «todos deben ser mas
                // agresivos»): la chusma re-objetiva cada 20 t (antes 30 —
                // se distraían con cualquier cosa).
                if (_tickAggro >= 20)
                {
                    _tickAggro = 0;
                    npc.TargetClosest(false);
                }
            }
            return true;
        }

        /// <summary>
        /// PostAI (después de la AI de vanilla): LA AGRESIÓN v6.48 —
        ///
        /// · La CHUSMA: empuje hacia la presa más fuerte con cada oleada
        ///   (0.16+0.02k, techo 10+0.5k). Gusanos (aiStyle 6) exentos
        ///   (la física de segmentos se rompe).
        /// · Los JEFES (ya no sagrados): re-objetivo cada 20 ticks; los
        ///   que surcan tiles HOMING suave (la furia los pega a la
        ///   presa) + EL EMBITE (lunge periódico que crece con la
        ///   oleada); y TODOS escupen SUS DIENTES — los ataques nuevos
        ///   de librería (AtaqueOleadaProyectil) con cadencia
        ///   300−18k (tope 60; especial 50).
        ///
        /// Las PARTÍCULAS del aura corren aquí para todos (chusma Y
        /// jefes — en AI, no en render).
        /// </summary>
        public override void PostAI(NPC npc)
        {
            try
            {
                // v6.50.73 — LA DEVOLUCIÓN DEL AMBIENTE (lo primero de
                // todo: la IA de este jefe ya corrió vestida de MODO
                // MAESTRO y de SU ambiente — la noche prestada del
                // Ojo/Skeletron, la superficie prestada de la Reina, las
                // zonas del guardián y los overrides del modo). El mundo
                // recupera SU día, SU línea y SU modo real: el préstamo
                // dura exactamente UN AI. (La red del préstamo atascado
                // está en VigilarPrestamo — esto es el camino limpio.)
                if (_prestamoAbierto == this || _zonaPrestada ||
                    _prestaDia || _prestaSuperficie || _prestaModo)
                {
                    if (_prestamoAbierto == this) DevolverAmbiente();
                    else
                    {
                        // (red defensiva: un préstamo huérfano sin slot —
                        // imposible por construcción — se devuelve a mano)
                        _prestamoAbierto = this;
                        DevolverAmbiente();
                    }
                }

                // v6.50.48 - EL DIA YA NO ENCOLERA A SKELETRON (el fix de
                // «esqueletron tiene una defensa muy alta aunque eso solo
                // pasa a veces, solo le hago 1 de daño»). LA CAUSA
                // (decompile de su aiStyle 11): cuando Main.IsItDay(), su
                // IA lo viste de damage 1000 / defense 9999 (el modo
                // guardian). v6.50.73 — LA NOCHE PERPETUA (PreAI) ya le
                // presta la noche: el guardián NUNCA despierta. Este bloque
                // queda como RED DEFENSIVA (si la reflexión del préstamo
                // no existiera, la talla del sello sigue mandando):
                // después de su AI, la oleada lo devuelve a SU talla (las
                // bases de su sello) — el giro visual queda (le queda
                // bien), los números no.
                if (EsDeOleada && EsJefeDeOleada && npc.type == NPCID.SkeletronHead && Main.dayTime)
                {
                    npc.defense = _defensaBase + DefensaExtra(true);
                    if (_danoBase > 0)
                        npc.damage = (int)(_danoBase * MultiplicadorStats);
                }

                // v6.50.73 — LA TALLA DEL SELLO TRAS LA IA DEL OJO: su
                // fase 2 escribe el daño con LITERALES vanilla cada tick
                // (damage = lerp(23, 18/20) — no lee defDamage como
                // Skeletron o la Reina), y esos literales no conocen la
                // oleada. La oleada lo devuelve a LA TALLA DEL SELLO
                // (×(k+1)·nivel — las mejoras actuales); la defensa 0 de
                // la fase 2 queda (es su diseño: el ojo abierto es el ojo
                // vulnerable, y en la ia maestra la furia final le BAJA la
                // defensa a −15/−30 — eso también queda).
                if (EsDeOleada && EsJefeDeOleada && npc.type == NPCID.EyeofCthulhu &&
                    npc.ai[0] >= 3f && _danoBase > 0)
                {
                    npc.damage = (int)(_danoBase * MultiplicadorStats);
                }

                // v6.50.48 - EL RITMO DEL REY (la coreografia del salto):
                // el Rey Gelatina de la oleada escupe BOLAS DE GEL al
                // despegar y AL ATERRIZAR (la fisica leida de la velocidad,
                // no de su ai[]): la caida veloz que se frena de golpe es
                // el instante del impacto.
                // v6.50.56 — CON CADA SALTO, DE VERDAD (la letra: «no esta
                // usando el item Gel como proyectil tipo salpicadura con
                // cada salto»): (a) las bolas YA ERAN INVISIBLES (el crash
                // del dibujado del gel — AtaqueOleadaProyectil, curado
                // esta versión: dibujaban SIN lote abierto); (b) EL
                // TELETRANSPORTE TAMBIÉN SALPICA (ai[1] 5→6→0 — el "salto"
                // más firma del Rey); (c) solo la AUTORIDAD dispara (SP y
                // server — antes un cliente MP disparaba bolas fantasma).
                if (EsDeOleada && EsJefeDeOleada && npc.type == NPCID.KingSlime)
                {
                    // LA POLARIDAD DE TERRARIA: caer es velocity.Y POSITIVA
                    // (abajo = +Y). EL ATERRIZAJE: venía cayendo fuerte y la
                    // velocidad COLAPSÓ (el suelo la frenó). EL DESPEGUE: del
                    // reposo al salto violento hacia arriba (-Y).
                    bool veniaCayendo = _prevVelY >= 7f;
                    bool aterrizo = veniaCayendo && npc.velocity.Y < _prevVelY * 0.3f;
                    bool despego = npc.velocity.Y < -5f && _prevVelY > -5f;
                    // EL TELETRANSPORTE: entra en el estado 6 (materializa
                    // en el NUEVO sitio) — el salpicón de la llegada.
                    bool aparece = npc.ai[1] == 6f && _prevAi1Rey != 6f;
                    // …y el 5 (desvanece) se despide del viejo con 4 bolas.
                    bool seVa = npc.ai[1] == 5f && _prevAi1Rey != 5f;
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        if (aterrizo && !_prevEnSuelo) ReyAterriza(npc);
                        if (despego) ReyDespega(npc);
                        if (aparece) ReyAparece(npc);
                        if (seVa) ReyDespega(npc);
                    }
                    _prevVelY = npc.velocity.Y;
                    _prevEnSuelo = aterrizo;
                    _prevAi1Rey = npc.ai[1];
                }

                // las partículas del aura: SIEMPRE (también los jefes de
                // la oleada visten chispas)
                if (Aura != null)
                    LibreriaDeAuras.Actualizar(npc, Aura);

                if (!EsDeOleada) return;

                Player presa = Main.player[npc.target];
                bool presaValida = presa != null && presa.active && !presa.dead;

                // === LA CHUSMA: el empuje creciente ===
                if (!npc.boss)
                {
                    if (npc.aiStyle == 6) return; // gusanos: física sagrada
                    if (!presaValida) return;
                    Vector2 dir = presa.Center - npc.Center;
                    float d = dir.Length();

                    // v6.50.29 — LA RE-CUNA MURIÓ: el motor natural de
                    // vanilla ya nace a la chusma EN el anillo 0.52-0.7×
                    // pantalla (justo fuera del cuadro) — no hay "perdidos
                    // a 2300 px" que re-llamar: nacen CERCA y el empuje de
                    // abajo los trae.
                    // v6.50.26 — LA CARGA DE LA FURIA NO SE APAGA A 1500 PX:
                    // los monstruos nacen FUERA DE PANTALLA (la semidiagonal
                    // real + 200 px ≈ 1300-1550 px) y el viejo radio los
                    // dejaba PARADOS en su cuna — con la IA pasiva de los
                    // limos de día, la oleada entera se quedaba saltando
                    // tras la colina y el festín leía como «no salen
                    // enemigos». El hambre los trae CORRIENDO desde donde
                    // nazcan (el libro los llama: vienen).
                    // v6.50.59 — MÁS AGRESIVA AÚN (la letra: «todos deben
                    // ser mas agresivos»): el empuje base sube (0.20→0.26,
                    // +0.026 por oleada y +0.02 por NIVEL) y el TECHO de
                    // velocidad también (11→13, +0.6k, +0.4(n−1)) — la
                    // chusma de nivel 10 CORRE a 19 px/t: la calle es suya.
                    if (d > 4600f || d < 1f) return;
                    int nCh = Math.Max(1, Nivel);
                    npc.velocity += dir / d * (0.26f + 0.026f * Oleada + 0.02f * (nCh - 1));
                    float techo = 13f + 0.6f * Oleada + 0.4f * (nCh - 1);
                    float vel = npc.velocity.Length();
                    if (vel > techo)
                        npc.velocity = npc.velocity * (techo / vel);
                    return;
                }

                // === LOS JEFES: la furia de verdad ===
                if (!EsJefeDeOleada) return; // solo los convocados por el libro

                // EL RE-OBJETIVO (v6.50.59 — cada 12 t: nunca se distraen,
                // la letra: «haz que la IA de los jefes de oleada en la
                // oleada sea mas agresiva»).
                _tickAggro++;
                if (_tickAggro >= 12)
                {
                    _tickAggro = 0;
                    npc.TargetClosest(false);
                    presa = Main.player[npc.target];
                    presaValida = presa != null && presa.active && !presa.dead;
                }

                // v6.50.73 — EL OJO YA NO SE DESPEGA (la letra: «en el Ojo
                // de Cthulhu ... en niveles altos el ojo se separa mucho
                // del jugador»). LA CAUSA: el homing+embite de la furia
                // INYECTABA velocidad sobre un jefe que ya corre con
                // rumbo FIJO (su IA maestra lo dispara a 6.8-8.8 px/t
                // durante 90-130 t): el embite de la oleada alta (+8.6
                // px/t cada 70 t) lo EMPUJABA MÁS ALLÁ de la presa y su
                // propio freno (×0.97/t) tardaba medio minuto en
                // recuperar — el ojo pasaba media pelea a 600-1000 px.
                // LA CURA: el Ojo corre SOLO con su IA maestra (que ya
                // trae ACELERONES por distancia: +velocidad a 400/600/800
                // px) y la furia le pone EL ANCLA — si se pasa de 900 px,
                // un tirón suave de vuelta y un techo de velocidad (el
                // libro lo trae de la mano).
                if (npc.type == NPCID.EyeofCthulhu)
                {
                    if (presaValida)
                    {
                        Vector2 dirOjo = presa.Center - npc.Center;
                        float dOjo = dirOjo.Length();
                        if (dOjo > 900f)
                        {
                            npc.velocity += dirOjo / dOjo * 0.18f; // EL ANCLA
                            float velOjo = npc.velocity.Length();
                            if (velOjo > 22f)
                                npc.velocity = npc.velocity * (22f / velOjo);
                        }
                    }
                }
                // EL HOMING + EL EMBITE: solo los que surcan tiles (los
                // demás ya persiguen por su cuenta — su AI usa el suelo)
                // — y desde v6.50.73 SIN EL OJO (él tiene SU IA maestra y
                // EL ANCLA: las inyecciones lo despegaban de la presa).
                // v6.50.59 — MÁS HAMBRIENTOS: homing 0.09+0.012k+0.01(n−1)
                // (antes 0.05+0.008k — se dejaban llevar), el EMBITE más
                // frecuente (260−26k−12(n−1), tope 70) y más FUERTE
                // (2.6+0.42k+0.2(n−1)).
                else if (presaValida && npc.noTileCollide)
                {
                    Vector2 dir = presa.Center - npc.Center;
                    float d = dir.Length();
                    int nJ = Math.Max(1, Nivel);
                    if (d > 60f && d < 2200f)
                        npc.velocity += dir / d * (0.09f + 0.012f * Oleada + 0.01f * (nJ - 1));

                    _tickLunge++;
                    int cadenciaLunge = EsEspecial ? 70
                        : Math.Max(70, 260 - 26 * Oleada - 12 * (nJ - 1));
                    if (_tickLunge >= cadenciaLunge)
                    {
                        _tickLunge = 0;
                        Vector2 embite = (presa.Center - npc.Center).SafeNormalize(Vector2.Zero);
                        npc.velocity += embite * (2.6f + 0.42f * Oleada + 0.2f * (nJ - 1));
                    }
                }

                // v6.50.59 — EL DEVORADOR ESCUPE (la letra: «el jefe
                // devorador de mundo en la oleada debe lanzar sus propios
                // proyectiles estos son los mismos mosntruos de su bioma,
                // el jefe los escupira cada vez que este delante del
                // jugador»): cada vez que la CABEZA pasa DELANTE de la
                // presa (cerca y volando hacia ella), escupe 2-3 monstruos
                // de la Corrupción DESDE SU BOCA — proyectiles vivos que
                // salen disparados hacia el jugador. Cadencia corta (80 t
                // + la ración de la coreografía): el gusano-barra
                // AMETRALLA comida.
                if (presaValida && npc.type == NPCID.EaterofWorldsHead)
                {
                    _tickEscupe++;
                    Vector2 rumboPresa = (presa.Center - npc.Center);
                    float dPresa = rumboPresa.Length();
                    Vector2 velNorm = npc.velocity.LengthSquared() > 0.01f
                        ? Vector2.Normalize(npc.velocity) : Vector2.UnitX;
                    bool delante = dPresa < 520f && dPresa > 40f &&
                        Vector2.Dot(velNorm, rumboPresa / dPresa) > 0.35f;
                    if (_tickEscupe >= 80 && delante && Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        _tickEscupe = 0;
                        EscupirDevorador(npc, presa, 2 + (Oleada >= 5 ? 1 : 0));
                    }
                }

                // v6.50.48 - LA COREOGRAFIA DEL GUARDIAN: los ataques
                // de libreria (proyectiles brillantes y tajos) MURIERON
                // («no combinan nada con el jefe»); ahora cada guardián
                // convoca a LOS SUYOS con la misma cadencia de siempre
                // (la 10 y la especial, sin pausa).
                // v6.50.59 — LA CADENCIA SE APRIETA (la letra: «mas
                // agresivos»): 240−24k−10(n−1) con tope 40 (antes
                // 300−18k con tope 60 — casi el DOBLE de frecuente).
                if (presaValida)
                {
                    _tickAtaque++;
                    int nCo = Math.Max(1, Nivel);
                    int cadencia = EsEspecial ? 36
                        : Math.Max(40, 240 - 24 * Oleada - 10 * (nCo - 1));
                    if (_tickAtaque >= cadencia)
                    {
                        _tickAtaque = 0;
                        Coreografia(npc, presa);
                    }
                }

                // ============================================================
                //  v6.175 — EL MOTOR DE COMBATE DE LA ARENA, PRESTADO A LA
                //  OLEADA (la letra: los jefes potenciados son los del
                //  mundo interior Y los de las oleadas de hambre, «con su
                //  aura rodeándolos»): dash con telégrafo · voleas
                //  temáticas · combos por pasos — el MISMO motor del
                //  interior, al nivel del festín. Solo los JEFES de
                //  oleada (la chusma no embiste).
                // ============================================================
                if (EsJefeDeOleada && EsEspecial)
                    JefeInteriorGlobalNPC.MotorDeCombateExterno(npc, Math.Max(3, Nivel));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        /// <summary>
        /// v6.50.60 — LA CUNA LIMPIA (la letra: «en algunos niveles de la
        /// oleada los monstruos siguen apareciendo entre los muros y bajo
        /// tierra»). LA CAUSA: las convocaciones MANUALES (el escupitajo
        /// del Devorador, los limos del Rey, los anillos del Ojo/Cerebro/
        /// Skeletron) nacían en la posición CRUDA — y el Devorador VIVE
        /// DENTRO del terreno: sus escupidos nacían ENTRE MUROS y BAJO
        /// TIERRA (por eso era «en algunos niveles»: solo en las oleadas
        /// cuyo guardián es el gusano). LA CURA: TODO monstruo convocado
        /// por la furia nace en AIRE DE VERDAD — la cuna se valida
        /// (hueco 3×3 sin sólidos) y, si el portador está en la
        /// superficie, SIN MURO y SOBRE su suelo; si la posición cruda no
        /// sirve, se busca la más cercana caminando HACIA la presa (y
        /// luego hacia arriba — la boca del gusano escupe AL AIRE que
        /// respira su comida); la red final es el aire de la propia
        /// presa. En el subsuelo los muros son la casa (se permiten) —
        /// pero el hueco de aire es ley SIEMPRE.
        /// v6.50.61 — INTERNAL: el VIGÍA del festín (GrimorioFuriaSistema)
        /// reutiliza ESTA MISMA cuna para sus nacimientos forzosos — una
        /// sola definición de "posición limpia" en toda la casa (el
        /// parámetro jefe jamás se leyó: el vigía lo pasa null).
        /// </summary>
        internal static Vector2 PosicionLimpia(NPC jefe, Player presa, Vector2 cruda)
        {
            try
            {
                // ¿El portador está AL AIRE LIBRE? (encima de la capa de
                // tierra): los convocados nacen SIN MURO y SOBRE su suelo.
                bool portadorArriba = presa == null ||
                    (!presa.ZoneDirtLayerHeight && !presa.ZoneRockLayerHeight &&
                     !presa.ZoneUnderworldHeight && !presa.ZoneDungeon);
                int sueloPortador = presa != null
                    ? (int)(presa.Bottom.Y + 8f) / 16 : int.MaxValue;

                // EL RUMBO DE LA BÚSQUEDA: hacia la presa (el aire que
                // respira la comida) — y si nada sirve, hacia arriba.
                Vector2 haciaPresa = presa != null
                    ? (presa.Center - cruda).SafeNormalize(Vector2.UnitX)
                    : -Vector2.UnitY;

                // 12 CANDIDATOS: la cruda · acercándose a la presa (6
                // pasos de 28 px) · subiendo desde el rumbo (6 pasos de
                // 32 px — la superficie está arriba).
                for (int i = 0; i < 12; i++)
                {
                    Vector2 cand = i < 6
                        ? cruda + haciaPresa * (28f * i)
                        : cruda + haciaPresa * 140f + new Vector2(0f, -32f * (i - 5));
                    int cx = (int)(cand.X / 16f), cy = (int)(cand.Y / 16f);
                    if (cx < 5 || cx >= Main.maxTilesX - 5 ||
                        cy < 5 || cy >= Main.maxTilesY - 5) continue;

                    // EL HUECO: 3×3 de aire (la criatura NECESITA cuerpo).
                    bool hueco = true;
                    for (int tx = cx - 1; tx <= cx + 1 && hueco; tx++)
                        for (int ty = cy - 1; ty <= cy + 1; ty++)
                        {
                            Tile t = Main.tile[tx, ty];
                            if (t != null && t.HasTile && Main.tileSolid[t.TileType])
                            { hueco = false; break; }
                        }
                    if (!hueco) continue;

                    if (portadorArriba)
                    {
                        Tile tl = Main.tile[cx, cy];
                        if (tl != null && tl.WallType != 0) continue;   // ENTRE MUROS: no
                        if (cy > sueloPortador + 5) continue;            // BAJO TIERRA: no
                    }
                    return cand;   // LIMPIA: aquí nace
                }

                // LA RED: el aire de la propia presa (donde está la comida
                // SIEMPRE hay aire de verdad).
                if (presa != null && presa.active)
                    return presa.Center + new Vector2(Main.rand.NextFloat(-70f, 70f), -50f);
                return cruda;
            }
            catch { return cruda; }
        }

        /// <summary>
        /// v6.50.59 — EL ESCUPITajo DEL DEVORADOR: los monstruos de SU
        /// bioma (la Corrupción) salen DISPARADOS de su boca hacia la
        /// presa — son sus proyectiles vivos (nacen de la boca con
        /// velocidad heredada, como todo escupitajo que se respete).
        /// v6.50.60 — LA BOCA SE LIMPIA: el gusano escupe desde DENTRO de
        /// la tierra — la cuna pasa por PosicionLimpia (el escupitajo
        /// sale AL AIRE, camino de su comida, jamás dentro del muro).
        /// </summary>
        private void EscupirDevorador(NPC npc, Player presa, int cuantos)
        {
            try
            {
                bool subsuelo = npc.Center.Y > Main.worldSurface * 16f + 320f;
                Vector2 rumbo = (presa.Center - npc.Center).SafeNormalize(Vector2.UnitX);
                Vector2 boca = PosicionLimpia(npc, presa, npc.Center + rumbo * 30f);
                for (int i = 0; i < cuantos; i++)
                {
                    int tipo = subsuelo
                        ? (Main.rand.NextBool() ? NPCID.DevourerHead : NPCID.CorruptSlime)
                        : (Main.rand.NextBool() ? NPCID.EaterofSouls : NPCID.CorruptSlime);
                    Vector2 vel = rumbo.RotatedBy(Main.rand.NextFloat(-0.45f, 0.45f)) *
                        Main.rand.NextFloat(7f, 11f);
                    Convocar(npc, tipo, boca + new Vector2(Main.rand.NextFloat(-18f, 18f), 0f), vel.X, vel.Y);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item17, npc.Center); // el escupitajo
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        // ==================================================================
        //  v6.50.48 - LAS COREOGRAFIAS: EL ATAQUE DE CADA GUARDIAN ES
        //  CONVOCAR A LOS SUYOS
        //
        //  La letra del usuario: «todos esas formas de ataques extras
        //  de los jefes, o sea los proyectiles brillantes y los tajos
        //  que tienen no combinan nada con el jefe». Cada guardián
        //  invoca a los MONSTRUOS y PROYECTILES ORIGINALES de su mundo
        //  (la guía de IDs verificada contra el decompile):
        //
        //  · REY GELATINA: invoca MUCHOS limos (BlueSlime) y con cada
        //    salto escupe BOLAS DE GEL (el ítem Gel dibujado como
        //    proyectil, gravedad y rebote) al despegar y AL ATERRIZAR
        //    una lluvia de bolas hacia TODAS las direcciones al azar.
        //  · OJO DE CTHULHU: invoca SIRVIENTES DEL OJO (los monstruos
        //    originales, NPCID 5) en anillo alrededor de la presa -
        //    ellos hacen el resto (su IA vanilla ya embiste).
        //  · ABEJA REINA: el ENJAMBRE (abejas gigantes del arma de
        //    abejas vanilla, proyectil 566) volando alrededor de la
        //    reina + andanadas de abejas (566/181) lanzadas desde un
        //    anillo alrededor de la presa + su AGUIJON original (719).
        //  · CEREBRO: mas CREEPERS (los que vuelan a su alrededor, 267)
        //    + los monstruos de su bioma (Carmesí: cara monstruo /
        //    trepador de sangre / crimera).
        //  · DEVORADOR: los monstruos de su bioma (Corrupción: devorador
        //    de almas / gusano devorador / limo corrupto) y la cadena
        //    3 veces mas larga la arma GrimorioFuriaSistema.
        //  · SKELETRON: invoca ESQUELETOS (el monstruo original, 21) y
        //    lanza HUESOS (el proyectil vanilla del ítem Hueso, 21)
        //    en tres figuras: abanico, anillo convergente y lluvia.
        //  · DEERCLOPS conserva sus látigos de escarcha (le quedan).
        // ==================================================================

        /// <summary>El daño que llevan los proyectiles hostiles de la coreografía (la talla de la oleada).</summary>
        private int DanoRacion => Math.Max(1, (int)(16f * MultiplicadorStats));

        /// <summary>
        /// SIRVE LA RACION del guardián: LOS SUYOS. Solo la autoridad
        /// (server / SP) - la casa MP de siempre.
        /// </summary>
        /// <summary>v6.137 — LA COREOGRAFÍA PRESTADA (la arena del
        /// mundo interior la pide: los jefes interiores de nivel 8+
        /// disparan LOS ATAQUES TEMÁTICOS del festín — cada jefe convoca
        /// a LOS SUYOS). El wrapper público del switch privado: mismo
        /// cuerpo, ninguna copia.</summary>
        public static void CoreografiaPrestada(NPC jefe, Player presa, int nivel)
        {
            try
            {
                if (jefe == null || !jefe.active || presa == null || !presa.active) return;
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                // una instancia EFÍMERA solo para correr el switch de
                // instancia (los Coro* leen campos de instancia: Oleada,
                // EsEspecial — se visten del nivel prestado)
                var efimera = new OleadaNPC();
                efimera.Oleada = Math.Max(1, Math.Min(10, nivel - 2));
                efimera.Nivel = Math.Max(1, Math.Min(10, nivel));
                efimera.EsEspecial = nivel >= 10;
                efimera.Coreografia(jefe, presa);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        private void Coreografia(NPC npc, Player presa)
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                switch (npc.type)
                {
                    case NPCID.KingSlime: CoroRey(npc, presa); break;
                    case NPCID.EyeofCthulhu: CoroOjo(npc, presa); break;
                    case NPCID.QueenBee: CoroAbeja(npc, presa); break;
                    case NPCID.BrainofCthulhu: CoroCerebro(npc, presa); break;
                    case NPCID.EaterofWorldsHead:
                    case NPCID.EaterofWorldsBody:
                    case NPCID.EaterofWorldsTail: CoroDevorador(npc, presa); break;
                    case NPCID.SkeletronHead: CoroSkeletron(npc, presa); break;
                    case NPCID.Deerclops:
                        // El invierno caminante conserva sus latigos: le
                        // quedan (la escarcha SI es su tema).
                        LatigosDeerclops(npc, presa);
                        break;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        /// <summary>
        /// CONVOCAR UN MONSTRUO de la coreografia: nace como hijo del
        /// guardián (hereda el sello y sus stats) pero pasa a cobrar
        /// como CHUSMA (oro y puntos, no platino): son los INVITADOS
        /// del festín, no la cabeza de mesa.
        /// </summary>
        private static NPC Convocar(NPC jefe, int tipo, Vector2 pos, float vx = 0f, float vy = 0f)
        {
            int idx = NPC.NewNPC(jefe.GetSource_FromAI(), (int)pos.X, (int)pos.Y, tipo, 0, vx, vy, 0f, 0f);
            if (idx < 0 || idx >= Main.maxNPCs) return null;
            NPC n = Main.npc[idx];
            if (n == null || !n.active) return null;
            if (n.TryGetGlobalNPC<OleadaNPC>(out var sello) && sello.EsDeOleada)
                sello.EsJefeDeOleada = false; // chusma: oro, no platino
            n.netUpdate = true;
            return n;
        }

        /// <summary>
        /// LANZA UN PROYECTIL VANILLA HOSTIL (la letra: los proyectiles
        /// ORIGINALES de Terraria - abejas, aguijones, huesos). Los de
        /// la casa vienen friendly de fábrica: se voltean aquí.
        /// </summary>
        private static Projectile LanzarHostil(NPC jefe, int tipo, Vector2 pos, Vector2 vel, int danio, float kb = 2f)
        {
            int idx = Projectile.NewProjectile(jefe.GetSource_FromAI(), pos, vel, tipo,
                danio, kb, Main.myPlayer);
            if (idx < 0 || idx >= Main.maxProjectiles) return null;
            Projectile p = Main.projectile[idx];
            if (p == null || !p.active) return null;
            if (p.friendly) { p.friendly = false; p.hostile = true; }
            if (p.timeLeft < 540) p.timeLeft = 540;
            p.netUpdate = true;
            return p;
        }

        // ==================================================================
        //  EL REY GELATINA - MUCHOS LIMOS + LAS BOLAS DE GEL DEL SALTO
        // ==================================================================

        /// <summary>
        /// LA RACION DEL REY: muchos, PERO MUCHOS limos — y v6.50.56 nacen
        /// TODOS DESDE EL CUERPO DEL REY (la letra: «los slime debe
        /// aparecer desde el rey slime», como las bolas SlimeSpawn del Rey
        /// vanilla): escupidos de su masa en abanico hacia la presa, con
        /// su arco al aire — NUNCA MÁS el anillo en el cielo alrededor del
        /// jugador.
        /// </summary>
        private void CoroRey(NPC npc, Player presa)
        {
            int cantidad = 5 + Oleada / 2;                 // 5..10 (especial: 12)
            if (EsEspecial) cantidad = 12;
            float rumbo = (presa.Center - npc.Center).SafeNormalize(Vector2.UnitY).ToRotation();
            float paso = cantidad > 1 ? 1f / (cantidad - 1) : 0.5f;
            for (int i = 0; i < cantidad; i++)
            {
                // EL ABANICO: ±60° alrededor del rumbo a la presa.
                float ang = rumbo + ((i * paso) - 0.5f) * (MathHelper.Pi * 2f / 3f);
                Vector2 vel = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) *
                    Main.rand.NextFloat(4f, 8f);
                vel.Y -= 3f;   // el escupitajo se alza (nace del cuerpo y vuela)
                // v6.50.60 — LA CUNA LIMPIA: el Rey puede saltar sobre un
                // tejado o una colina — el limo nace en AIRE de verdad.
                Convocar(npc, NPCID.BlueSlime,
                    PosicionLimpia(npc, presa, npc.Center + new Vector2(0f, -12f)), vel.X, vel.Y);
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item17, npc.Center);
        }

        /// <summary>EL DESPEGUE DEL REY: cuatro bolas de gel hacia atras y abajo.</summary>
        private void ReyDespega(NPC npc)
        {
            for (int i = 0; i < 4; i++)
            {
                float ang = MathHelper.PiOver2 + Main.rand.NextFloat(-0.9f, 0.9f); // abajo, abierto
                if (npc.direction < 0) ang = MathHelper.Pi - ang;
                Vector2 vel = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * Main.rand.NextFloat(5f, 9f);
                LanzarBolaGel(npc, npc.Center + new Vector2(0f, 20f), vel);
            }
        }

        /// <summary>
        /// EL ATERRIZAJE DEL REY (la letra: «al caer muchas de esas bolas
        /// salpican del jefe hacia todas las direcciones de forma
        /// aleatoria»): DOCE bolas de gel al azar + TRES limos mas de
        /// rebote (naciendo DE su cuerpo, v6.50.56).
        /// </summary>
        private void ReyAterriza(NPC npc)
        {
            // v6.50.60 — LA CUNA LIMPIA también aquí: la presa del Rey
            // valida la cuna de sus limos de rebote.
            Player presa = (npc.target >= 0 && npc.target < Main.maxPlayers)
                ? Main.player[npc.target] : null;
            for (int i = 0; i < 12; i++)
            {
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);       // TODAS las direcciones
                float rap = Main.rand.NextFloat(4f, 10f);                 // al azar
                Vector2 vel = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * rap;
                vel.Y -= 2.5f;                                            // el salpicón se alza
                LanzarBolaGel(npc, npc.Center + new Vector2(0f, 30f), vel);
            }
            for (int i = 0; i < 3; i++)
                Convocar(npc, NPCID.BlueSlime,
                    PosicionLimpia(npc, presa, npc.Center + new Vector2(Main.rand.NextFloat(-120f, 120f), -12f)),
                    Main.rand.NextFloat(-3f, 3f), -4f);
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item17, npc.Center);
        }

        /// <summary>
        /// v6.50.56 — LA LLEGADA DEL TELETRANSPORTE (ai[1] 5→6): el cuerpo
        /// recién materializado SALPICA su gel — el «salto» más firma del
        /// Rey Gelatina también paga en bolas (la letra: gel «con cada
        /// salto»).
        /// </summary>
        private void ReyAparece(NPC npc)
        {
            for (int i = 0; i < 6; i++)
            {
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 vel = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) *
                    Main.rand.NextFloat(3f, 7f);
                vel.Y -= 2f;
                LanzarBolaGel(npc, npc.Center, vel);
            }
        }

        /// <summary>LA BOLA DE GEL (el ítem Gel de Terraria dibujado como proyectil con gravedad y rebote).</summary>
        private void LanzarBolaGel(NPC npc, Vector2 pos, Vector2 vel)
        {
            int idx = Projectile.NewProjectile(npc.GetSource_FromAI(), pos, vel,
                ModContent.ProjectileType<Projectiles.Oleadas.AtaqueOleadaProyectil>(),
                DanoRacion, 2f, Main.myPlayer,
                Projectiles.Oleadas.AtaqueOleadaProyectil.EstiloBolaGel, 0f, Main.rand.Next(9973));
            if (idx < 0 || idx >= Main.maxProjectiles) return;
            Projectile p = Main.projectile[idx];
            if (p == null) return;
            p.tileCollide = true;   // la bola es física: cae, rebota y salpica
            p.netUpdate = true;
        }

        // ==================================================================
        //  EL OJO - LOS SIRVIENTES EN ANILLO (los ojos pequeños que ya
        //  existen como monstruos, la letra del usuario)
        // ==================================================================

        private void CoroOjo(NPC npc, Player presa)
        {
            int cantidad = 4 + Math.Min(4, 1 + Oleada / 3);      // 5..8 (especial 9)
            if (EsEspecial) cantidad = 9;
            for (int i = 0; i < cantidad; i++)
            {
                float ang = i * MathHelper.TwoPi / cantidad;
                Vector2 pos = presa.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 300f;
                pos.Y -= 60f;
                // v6.50.60 — LA CUNA LIMPIA: el anillo vive en el aire de
                // la presa — pero un flanco puede caer en una colina
                // maciza: se valida IGUAL (el sirviente nace en aire).
                Convocar(npc, NPCID.ServantofCthulhu, PosicionLimpia(npc, presa, pos), MathF.Cos(ang) * 4f, -2f);
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Zombie104, npc.Center); // el nido abriendo
        }

        // ==================================================================
        //  LA ABEJA REINA - EL ENJAMBRE + LAS ANDANADAS + EL AGUIJON
        // ==================================================================

        private void CoroAbeja(NPC npc, Player presa)
        {
            // (1) EL ENJAMBRE: abejas gigantes alrededor de la REINA -
            // vuelan a su alrededor (la IA vanilla de las abejas las
            // pegara a su colmena viviente).
            int enjambre = 6 + Math.Min(4, 1 + Oleada / 3);
            if (EsEspecial) enjambre = 12;
            for (int i = 0; i < enjambre; i++)
            {
                float ang = i * MathHelper.TwoPi / enjambre;
                Vector2 pos = npc.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.6f) * 90f;
                // tangencial: nacen girando alrededor de ella
                Vector2 vel = new Vector2(-MathF.Sin(ang), MathF.Cos(ang)) * 6f;
                LanzarHostil(npc, i % 3 == 0 ? ProjectileID.GiantBee : ProjectileID.Bee, pos, vel, DanoRacion);
            }

            // (2) LA ANDANADA: abejas desde un anillo alrededor de la
            // PRESA, rumbo a la reina - la nube barre la posición del
            // jugador de camino a su colmena.
            int andanada = 6 + Math.Min(4, 1 + Oleada / 3);
            if (EsEspecial) andanada = 10;
            Vector2 rumbo = (npc.Center - presa.Center).SafeNormalize(Vector2.UnitY);
            for (int i = 0; i < andanada; i++)
            {
                float ang = i * MathHelper.TwoPi / andanada;
                Vector2 pos = presa.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 240f;
                Vector2 vel = rumbo.RotatedBy((i % 2 == 0 ? 1f : -1f) * 0.35f) * Main.rand.NextFloat(8f, 11f);
                LanzarHostil(npc, i % 2 == 0 ? ProjectileID.GiantBee : ProjectileID.Bee, pos, vel, DanoRacion);
            }

            // (3) EL AGUIJON ORIGINAL: su arma de fábrica, en abanico.
            Vector2 dir = (presa.Center - npc.Center).SafeNormalize(Vector2.UnitY);
            for (int i = -1; i <= 1; i++)
                LanzarHostil(npc, ProjectileID.QueenBeeStinger, npc.Center, dir.RotatedBy(i * 0.14f) * 10f, DanoRacion);

            Terraria.Audio.SoundEngine.PlaySound(SoundID.Zombie104, npc.Center);
        }

        // ==================================================================
        //  EL CEREBRO - MAS CREEPERS + LOS MONSTRUOS DEL CARMESI
        // ==================================================================

        private void CoroCerebro(NPC npc, Player presa)
        {
            // (1) MAS DE ESAS COSAS QUE VUELAN A SU ALREDEDOR: creepers
            // extra alrededor del cerebro (la letra del usuario).
            int extra = 6 + Math.Min(4, 1 + Oleada / 3);
            if (EsEspecial) extra = 12;
            for (int i = 0; i < extra; i++)
            {
                float ang = i * MathHelper.TwoPi / extra;
                Vector2 pos = npc.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.5f) * 130f;
                Convocar(npc, NPCID.Creeper, PosicionLimpia(npc, presa, pos), MathF.Cos(ang) * 3f, -1f);
            }

            // (2) LOS MONSTRUOS DE SU BIOMA: el Carmesí según la depth.
            bool subsuelo = npc.Center.Y > Main.worldSurface * 16f + 320f;
            int cantidad = 2 + Math.Min(3, 1 + Oleada / 4);
            for (int i = 0; i < cantidad; i++)
            {
                int tipo = subsuelo
                    ? (Main.rand.NextBool() ? NPCID.FaceMonster : NPCID.BloodCrawler)
                    : NPCID.Crimera;
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 pos = npc.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 220f;
                pos.Y -= 40f;
                Convocar(npc, tipo, PosicionLimpia(npc, presa, pos), Main.rand.NextFloat(-2f, 2f), -2f);
            }
        }

        // ==================================================================
        //  EL DEVORADOR - LOS MONSTRUOS DE SU BIOMA, ESCUPIDOS DE LA BOCA
        //  (v6.50.59 — la letra: «el jefe devorador de mundo en la oleada
        //  debe lanzar sus propios proyectiles estos son los mismos
        //  mosntruos de su bioma, el jefe los escupira cada vez que este
        //  delante del jugador» — ya no un anillo lejano: la ración sale
        //  DISPARADA de su boca hacia la presa; la cadena 3 veces más
        //  larga la arma GrimorioFuriaSistema)
        // ==================================================================

        private void CoroDevorador(NPC npc, Player presa)
        {
            // LA RACIÓN DE LA BOCA: los monstruos de la Corrupción salen
            // escupidos hacia la presa (sus proyectiles vivos) — el abanico
            // del escupitajo se abre rumbo al jugador.
            // v6.50.60 — LA BOCA SE LIMPIA (el gusano escupe desde dentro
            // de la tierra: la cuna pasa por PosicionLimpia — el abanico
            // sale AL AIRE, jamás entre los muros).
            bool subsuelo = npc.Center.Y > Main.worldSurface * 16f + 320f;
            int cantidad = 3 + Math.Min(3, 1 + Oleada / 4);
            Vector2 rumbo = (presa.Center - npc.Center).SafeNormalize(Vector2.UnitX);
            Vector2 boca = PosicionLimpia(npc, presa, npc.Center + rumbo * 30f);
            for (int i = 0; i < cantidad; i++)
            {
                int tipo = subsuelo
                    ? (Main.rand.NextBool() ? NPCID.DevourerHead : NPCID.CorruptSlime)
                    : (Main.rand.NextBool() ? NPCID.EaterofSouls : NPCID.CorruptSlime);
                Vector2 vel = rumbo.RotatedBy((i - (cantidad - 1) * 0.5f) * 0.16f) *
                    Main.rand.NextFloat(7f, 11f);
                Convocar(npc, tipo, boca + new Vector2(Main.rand.NextFloat(-18f, 18f), 0f), vel.X, vel.Y);
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item17, npc.Center);
        }

        // ==================================================================
        //  SKELETRON - LOS ESQUELETOS + LAS CALAVERAS DEL LIBRO POTENCIADAS
        //  (v6.50.57 — el proyectil del Libro de las Calaveras, gigante,
        //   veloz, brillante y con estela — el hueso simple MURIÓ)
        // ==================================================================

        private void CoroSkeletron(NPC npc, Player presa)
        {
            // (1) LOS ESQUELETOS: los monstruos originales, en anillo.
            int cantidad = 3 + Math.Min(3, 1 + Oleada / 3);
            for (int i = 0; i < cantidad; i++)
            {
                float ang = i * MathHelper.TwoPi / cantidad;
                Vector2 pos = presa.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 280f;
                // v6.50.60 — LA CUNA LIMPIA: el anillo de la presa, validado
                // (un flanco en la colina ya no se traga al esqueleto).
                Convocar(npc, NPCID.Skeleton, PosicionLimpia(npc, presa, pos), MathF.Cos(ang) * 3f, -2f);
            }

            // (2) v6.50.57 — LAS CALAVERAS DEL LIBRO, POTENCIADAS (la
            //     letra: «el jefe esqueleto en la oleada debe lanzar los
            //     proyectiles del libro de las calavera, pero esos
            //     proyectiles deben estar potenciados de alguna forma»):
            //     EL PROYECTIL 837 (BookOfSkullsSkull — EL del LIBRO DE
            //     LAS CALAVERAS, aiStyle 1: frena y VUELVE a acelerar)
            //     GIGANTE (escala ×2.1+), VELOZ (extraUpdates), BRILLANTE
            //     (luz 0.9) y con ESTELA DE FUEGO DORADO-VIOLETA (el
            //     GlobalProjectile EfectoCalaveraPotenciada la pinta) — en
            //     las TRES figuras de siempre que rotan por ración.
            int danoCala = Math.Max(1, (int)(DanoRacion * 1.35f));
            float escalaCala = Math.Min(2.8f, 2.1f + Oleada * 0.06f);
            int figura = (int)((Main.GameUpdateCount / 60u) % 3u);
            if (figura == 0)
            {
                // EL ABANICO: cinco calaveras en arco hacia la presa.
                Vector2 dir = (presa.Center - npc.Center).SafeNormalize(Vector2.UnitY);
                for (int i = -2; i <= 2; i++)
                {
                    Vector2 vel = dir.RotatedBy(i * 0.18f) * Main.rand.NextFloat(8f, 11f);
                    vel.Y -= 3f;                                   // el arco de las calaveras
                    CalaveraPotenciada(npc, npc.Center, vel, danoCala, escalaCala);
                }
            }
            else if (figura == 1)
            {
                // EL ANILLO CONVERGENTE: ocho calaveras naciendo alrededor
                // de la presa y volando hacia ella.
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * MathHelper.TwoPi / 8f;
                    Vector2 pos = presa.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.7f) * 300f;
                    Vector2 vel = (presa.Center - pos).SafeNormalize(Vector2.UnitY) * Main.rand.NextFloat(9f, 12f);
                    vel.Y -= 3.5f;
                    CalaveraPotenciada(npc, pos, vel, danoCala, escalaCala);
                }
            }
            else
            {
                // LA LLUVIA: calaveras del cielo sobre la presa.
                for (int i = 0; i < 6; i++)
                {
                    Vector2 pos = presa.Center + new Vector2(Main.rand.NextFloat(-260f, 260f), -430f);
                    Vector2 vel = new Vector2(Main.rand.NextFloat(-2.5f, 2.5f), Main.rand.NextFloat(7f, 10f));
                    CalaveraPotenciada(npc, pos, vel, danoCala, escalaCala);
                }
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item8, npc.Center);
        }

        /// <summary>
        /// v6.50.57 — LA CALAVERA DEL LIBRO, POTENCIADA (la letra: «esos
        /// proyectiles deben estar potenciados de alguna forma»): el
        /// proyectil vanilla del LIBRO DE LAS CALAVERAS (BookOfSkullsSkull,
        /// 837 — verificado en el decompile: aiStyle 1, 26×26, fade-in de 5
        /// t, 3 frames de animación) GIGANTE (×2.1+ con la oleada, hitbox
        /// honesta de 50×50), VELOZ (extraUpdates 1 — el doble de rápida),
        /// BRILLANTE (luz 0.9) y con estela de fuego DORADO-VIOLETA (la
        /// pinta el GlobalProjectile EfectoCalaveraPotenciada — solo las
        /// hostiles: las del jugador quedan como siempre).
        /// </summary>
        private static void CalaveraPotenciada(NPC jefe, Vector2 pos, Vector2 vel,
            int danio, float escala)
        {
            Projectile p = LanzarHostil(jefe, ProjectileID.BookOfSkullsSkull, pos, vel, danio);
            if (p == null) return;
            p.scale = escala;
            p.extraUpdates = 1;        // vanilla 0 — la potenciada VUELA al doble
            p.light = 0.9f;            // arde
            p.Resize(50, 50);          // la talla honesta del gigante dibujado
            p.netUpdate = true;
        }

        // ==================================================================
        //  DEERCLOPS (invitado de la .30) - SUS LATIGOS DE ESCARCHA
        // ==================================================================

        private void LatigosDeerclops(NPC npc, Player presa)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector2 pos = presa.Center + new Vector2(
                    (i - 1) * 130f + Main.rand.NextFloat(-40f, 40f), -420f);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(npc.GetSource_FromAI(), pos, new Vector2(0f, 4f),
                        ModContent.ProjectileType<Projectiles.Oleadas.AtaqueOleadaProyectil>(),
                        DanoRacion, 2f, Main.myPlayer,
                        Projectiles.Oleadas.AtaqueOleadaProyectil.EstiloDeerclops, 0f,
                        Oleada * 11 + i);
                }
            }
        }
        // ==================================================================
        //  v6.50.116 — EL AISLAMIENTO (los lectores del sello reservado)
        // ==================================================================

        /// <summary>
        /// LA PUERTA DEL AISLAMIENTO (la llama FaucesGlobalNPC.CheckDead
        /// en CADA salida donde la muerte de vanilla PROSIGUE — la cena
        /// y el festín clásico ya decidieron que NO procede y no la
        /// llaman): si ESTE npc es un JEFE DEL FESTÍN (sello de oleada +
        /// npc.boss — las seis unidades jefe: sus segmentos sin
        /// boss=true jamás dispararon nada en DoDeathEvents), se guarda
        /// SU identidad en el sello y el NPC se entrega a vanilla con
        /// type=0/netID=0/boss=false. Idempotente (TipoReservado>0:
        /// la red de seguridad del festín puede volver a llamar
        /// checkDead). SOLO corre en la AUTORIDAD (checkDead jamás corre
        /// en clientes de MP — nada que sincronizar).
        /// </summary>
        public static void AislarJefeDeOleada(NPC npc)
        {
            try
            {
                if (npc == null || !npc.active) return;
                // v6.51.2 — LA LECTURA SEGURA (un aislado re-aislando ya no
                // puede leerse con GetGlobal: KeyNotFoundException).
                if (!npc.TryGetGlobalNPC<OleadaNPC>(out var sello)) return;
                if (sello == null || !sello.EsDeOleada) return;   // no es del festín
                if (sello.TipoReservado > 0) return;               // ya aislado
                if (!npc.boss && !sello.JefeReservado) return;     // la chusma muere normal

                sello.TipoReservado = npc.type;
                sello.JefeReservado = npc.boss;
                npc.type = 0;
                npc.netID = 0;
                npc.boss = false;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        /// <summary>El type VERDADERO de un npc del festín: el del
        /// sello si el jefe fue aislado, el suyo si no (para TODO el
        /// mod que cobra por especie — esencias, crónica, registro).</summary>
        public static int TipoVerdadero(NPC npc)
        {
            if (npc == null) return 0;
            try
            {
                if (npc.TryGetGlobalNPC<OleadaNPC>(out var sello) &&
                    sello.TipoReservado > 0) return sello.TipoReservado;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
            return npc.type;
        }

        /// <summary>¿Era un JEFE de verdad? El flag boss del sello si
        /// fue aislado, el suyo si no (la XP, el hambre del 10%, la
        /// crónica y la voz del libro lo leen — el festín de la oleada
        /// sigue siendo UN JEFE para el grimorio).</summary>
        public static bool JefeVerdadero(NPC npc)
        {
            if (npc == null) return false;
            try
            {
                if (npc.TryGetGlobalNPC<OleadaNPC>(out var sello) &&
                    sello.TipoReservado > 0) return sello.JefeReservado;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
            return npc.boss;
        }

        // ==================================================================
        //  LA MUERTE PAGA — monedas y esencias
        // ==================================================================

        /// <summary>
        /// v6.48 — EL PAGO EN METALES Y ESENCIAS: cada monstruo de la
        /// oleada k suelta k MONEDAS DE ORO; cada JEFE de la oleada k
        /// MONEDAS DE PLATINO + SU ESENCIA (la especial: 15). El festín
        /// del libro paga en los dos metales.
        /// </summary>
        public override void Load()
        {
            // v6.51.0 — EL LOOT PELADO DE LAS OLEADAS (la letra:
            // «recuerda que en las oleadas cada enemigo tiene las
            // probabilidades de soltar sus ítems reducidos al mínimo
            // posible y solo sueltan dinero al morir más las
            // probabilidades de soltar esencia corrupta»): la CHUSMA
            // sellada no corre el drop de items de vanilla — su pago es
            // el ORO del OnKill + el 2 % de esencia corrupta (el jefe ya
            // estaba aislado desde la .116: ni loot ni flags).
            Terraria.On_NPC.NPCLoot_DropItems += PelarElLootDeLaChusma;
        }

        public override void Unload()
        {
            Terraria.On_NPC.NPCLoot_DropItems -= PelarElLootDeLaChusma;
        }

        private static void PelarElLootDeLaChusma(
            Terraria.On_NPC.orig_NPCLoot_DropItems orig, NPC self, Player closestPlayer)
        {
            try
            {
                // v6.51.2 — TryGet: el GetGlobal viejo lanzaba
                // KeyNotFoundException para el JEFE AISLADO (type=0 — el
                // stack del client.log: la excepción era cazada aquí, pero
                // ensuciaba el log Y el aislado corría el loot vanilla).
                if (self != null && self.TryGetGlobalNPC<OleadaNPC>(out var sello) &&
                    sello.EsDeOleada && !sello.EsJefeDeOleada)
                    return;   // SIN items vanilla: solo dinero + esencia
                // el JEFE aislado (sin sello legible) TAMPOCO suelta loot
                // vanilla: su type ya es 0 (ninguna tabla lo conoce) y su
                // pago lo hace el OnKill del sello — nada que pelar.
                if (self != null && (self.type == 0 || self.netID == 0))
                    return;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
            orig(self, closestPlayer);
        }

        public override void OnKill(NPC npc)
        {
            if (!EsDeOleada) return;
            // v6.50.29 — EL PUNTO DE MUERTE (el corazón de la progresión
            // de vanilla): cada chusma sellada que cae suma SU punto — el
            // waveKills de las lunas de calabaza/escamarcha. Al cruzar el
            // umbral de la oleada, el guardián nace (GrimorioFuriaSistema.
            // FaseMonstruos). Las piezas en cascada y los jefes NO pagan
            // puntos: los puntos son de la CHUSMA (el jefe cierra la
            // oleada — su muerte la cierra, no la empuja).
            if (!EsJefeDeOleada && !Content.Systems.SistemaDeNivelDeFragmentos.EsParteDeJefe(npc))
                GrimorioFuriaSistema.PuntoDeMuerte(1);
            // v6.50.10 — FIX: LAS PARTES EN CASCADA NO COBRAN. Los
            // segmentos de gusano heredan el sello por propagación
            // (diseño: "segmentos de gusano, Creepers…") y caían aquí:
            // ~80 cuerpos del EoW soltando k monedas CADA UNO (800 de
            // oro por derrota en la oleada 10) — una derrota, UN cobro
            // (la cabeza es quien paga, como en la XP v6.46).
            if (Content.Systems.SistemaDeNivelDeFragmentos.EsParteDeJefe(npc)) return;
            try
            {
                // v6.50.59 — EL PAGO DEL NIVEL: el festín de nivel N paga
                // k+(N−1) monedas (la furia que crece paga lo que cuesta).
                int monedas = EsEspecial ? 15 : Oleada + Math.Max(0, Nivel - 1);
                var src = npc.GetSource_Loot();

                if (EsJefeDeOleada)
                {
                    // EL PLATINO DEL GUARDIÁN (k monedas — la 10: 10).
                    if (monedas > 0)
                        Item.NewItem(src, npc.Center, ItemID.PlatinumCoin, monedas);

                    // v6.51.0 — LAS 10 ESENCIAS CORRUPTAS DEL GUARDIÁN
                    // (la letra: «cada jefe puede soltar 10 tras ser
                    // vencido» — la esencia de jefe de la vieja era
                    // MUERE, sustituida por la esencia corrupta: el
                    // propio grimorio llama a estas criaturas).
                    int tipoHusos = ModContent.ItemType
                        <global::AethonModPrueba.Content.Items.Altar.ObjetoCorrupto>();
                    Item.NewItem(src, npc.Center, tipoHusos, 10);
                }
                else
                {
                    // EL ORO DE LA CHUSMA (k monedas — la 10: 10).
                    if (monedas > 0)
                        Item.NewItem(src, npc.Center, ItemID.GoldCoin, monedas);

                    // v6.51.6 — EL 1 % DE ESENCIA (la letra: «en las
                    // oleadas los monstruos deben tener una probabilidad
                    // de 1% de soltar escencia corrupta» — la .51.0 la
                    // puso al 2 %; la letra manda: 1 %) — las
                    // probabilidades de los ítems vanilla están PELADAS
                    // al mínimo: solo dinero + esencia, ver el detour de
                    // NPCLoot_DropItems en Load).
                    if (Main.rand.Next(100) < 1)
                        Item.NewItem(src, npc.Center, ModContent.ItemType
                            <global::AethonModPrueba.Content.Items.Altar.ObjetoCorrupto>(), 1);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
        }

        // ==================================================================
        //  EL RENDER DEL AURA (PreDraw → trasera · PostDraw → velo)
        // ==================================================================

        /// <summary>
        /// La CAPA TRASERA del aura: se dibuja ANTES del sprite del NPC —
        /// el cuerpo TAPA el humo (la profundidad del look). LibreriaDeAuras vuelca
        /// su lote aditivo cerrando el activo; se REABRE el lote del sprite
        /// de vanilla SOLO si se cerró de verdad (el bool del contrato).
        /// </summary>
        public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Aura == null) return true;
            try
            {
                if (LibreriaDeAuras.DibujarNPC(npc, Aura, frontal: false))
                    LibreriaDeAuras.ReabrirLoteVanilla();
            }
            catch
            {
                try { LibreriaDeAuras.ReabrirLoteVanilla(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
            }
            return true;
        }

        /// <summary>
        /// El VELO FRONTAL (la transparencia del 94%): la MISMA geometría
        /// pisando al cuerpo DESPUÉS del sprite — la criatura emite desde
        /// dentro. PostDraw es el último paso del dibujado de ESTE NPC: el
        /// lote se reabre para que el siguiente NPC dibuje normal.
        /// </summary>
        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Aura == null) return;
            try
            {
                if (LibreriaDeAuras.DibujarNPC(npc, Aura, frontal: true))
                    LibreriaDeAuras.ReabrirLoteVanilla();
            }
            catch
            {
                try { LibreriaDeAuras.ReabrirLoteVanilla(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OleadaNPC", exRegistro); }
            }
        }
    }
}
