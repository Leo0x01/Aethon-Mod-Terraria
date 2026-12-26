using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.UI.BigProgressBar;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonModPrueba.Content.Coreografia;
using AethonModPrueba.Content.Effects.Bruma;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  AETHONSELLADO — v6.180 — EL DIOS SELLADO PEQUEÑO (la letra, sesión 33:
    //  «en el mundo interior en la invocacion de Aethon (Sellado) este es
    //  muy grande y lento asi que borralo completo, y crea uno nuevo que
    //  sea mas pequeño que sea del tamaño del grimorio normal, asegurate
    //  de animar correctamente su ojo y sus once ojos […] no toques nada
    //  de los sprite creado, solo anima a este jefe con la misma esencia
    //  que esta animado el grimorio del eterno y el grimorio menor
    //  ademas que sus once ojos esten rodeandolos bien animados con su
    //  parpadeo iris y demas y que esten a nivel maximo, y que saque 1
    //  sombra de la pagina para iniciar la batalla, a medida que
    //  trasncurre la pelea y pierda vida el grimorio en su modo jefe
    //  sacara mas sombra de la pagina hasta 10, al llegar a 5 sombra de
    //  la pagina entra en fase 2 y hace el ataque de Ira de un ser
    //  exterior persiguiendo lentamente al jugador, al llegar a fase 3
    //  con 10 sombras de la pagina, lanzara un segundo ira del ser
    //  exterior persiguiendo al jugador, ademas debes preparar una
    //  coreografia para rellenar el resto de la pelea»).
    //
    //  EL CUERPO: el sprite del GRIMORIO NORMAL (GrimorioHambriento —
    //  el del arma, 36×49) a escala del arma: el dios es un LIBRO de
    //  biblioteca — pequeño, rápido y vivo. Su ojo ES el del arma: el
    //  iris que MIRA y el iris rojo de la furia, con el párpado que
    //  parpadea (la esencia del Grimorio del Eterno y del Menor: el
    //  compás de siempre, el vaivén, el cabeceo).
    //
    //  LA CORONA DE LOS ONCE OJOS: once ojos LO RODEAN (una órbita
    //  viva, cada uno con SU fase de parpadeo, su iris clavado en el
    //  jugador y su giro) — los sprites del escuadrón (OjoEterno), a
    //  NIVEL MÁXIMO: la corona gira, respira y ACECHA.
    //
    //  LA BATALLA (las sombras mandan):
    //   · NACE → suelta LA PRIMERA SOMBRA DE LA PÁGINA (la letra: «que
    //     saque 1 sombra de la pagina para iniciar la batalla»).
    //   · Cada 5 % de vida perdida +1 sombra, HASTA 10 (1+⌊furia×10⌋).
    //   · 5 SOMBRAS (furia 40 %) → FASE 2: LA IRA DE UN SER EXTERIOR —
    //     un ojo colosal que la persigue LENTAMENTE al jugador.
    //   · 10 SOMBRAS (furia 90 %) → FASE 3: LA SEGUNDA IRA.
        //   · LA COREOGRAFÍA (el resto de la pelea): v6.189 la REGENERA
        //     por completo — ver LA TABLA DOCUMENTAL de abajo.
        //
        //  ═══ v6.189 — LA COREOGRAFÍA REGENERADA (la letra, sesión
        //  actual: «regenera la coreografia para el jefe de Aethon
        //  Sellado usando ahora todo el arcenal que tiene el grimorio
        //  asi como nuevos ataques que puedas crear usando nuestras
        //  librerias y herramientas, y ataques usandos las armas que
        //  existen en el mod que no seran activadas para el jugador, se
        //  creativo con el proceso») ═══
        //
        //  EL FSM: cada ataque vive en TRES tiempos — TELEGRAFIADO (el
        //  aviso honesto: 45/36/30 t según la fase coreográfica; el
        //  combo de la fase 3 lo abrevia a 18 t), EJECUCIÓN (la
        //  duración de la tabla) y RECUPERACIÓN (48/36/24 t). La fase
        //  coreográfica mide la VIDA (life·100 > 66·lifeMax → 1 · > 33
        //  → 2 · si no 3) y NO toca las fases de las sombras ni el
        //  ciclo de vida (invocación, iras, rebaño, muerte: INTACTOS).
        //  NUNCA se repite el último ataque (ElegirAtaque lo excluye —
        //  el espejo del sim lo verifica). En la fase 3, tras la
        //  recuperación, PROB_COMBO = 0,65 encadena otro ataque con
        //  telegrafo corto. El cruce del 66 %/33 % detona LA
        //  TRANSICIÓN: 90 t invulnerable + telegrafo gigante (anillo
        //  carmín + onda en PreDraw) + Sellado_Fase — sin chat.
        //
        //  LA TABLA DOCUMENTAL (ataque · fases · telegrafo t · daño
        //  × npc.damage · fuente · ejecución t):
        //  · GiganteEsclava · 1/2/3 · 45/36/30 · 0,55 · arsenal del
        //    grimorio (arma sellada — NO se activa para el jugador) ·
        //    75 — implota al nacer; F3: la segunda por el otro flanco.
        //  · EstrellaHija · 1/2/3 · 45/36/30 · 0,45 · arsenal del
        //    grimorio (arma sellada) · 75 — 3/4/5 hijas nacen de la
        //    corona, una cada 12 t, cada una de un ojo distinto.
        //  · TormentaSolar · 1/2/3 · 45/36/30 · 0,42 · arsenal del
        //    grimorio (arma sellada) · 100 — 10/14 estocadas llueven
        //    del cielo sobre la presa, cada 6 t.
        //  · AnilloPruebas · 1/2/3 · 45/36/30 · 0,40 · arsenal del
        //    grimorio (arma sellada) · 70 — 10 sellos CIERRAN el cerco
        //    alrededor de la presa, cada 2 t.
        //  · Mirada · 1/2/3 · 45/36/30 · 0,48 · arsenal del grimorio
        //    (arma sellada) · 85 — el rayo del ojo del dios; F3: la
        //    segunda mirada a los 48 t (Sellado_Rayo al disparar).
        //  · LluviaChispas · 1/2/3 · 45/36/30 · 0,32 · NUEVO (el dios
        //    dirige la lluvia: 22 chispas escalonadas, 1 cada 3 t) · 75.
        //  · DimensionNegra · 2/3 · 36/30 · 0,50 · arsenal del grimorio
        //    (arma sellada) · 90 — se abre BAJO la presa; F3: la
        //    segunda a los 40 t.
        //  · CometaEclipse · 2/3 · 36/30 · 0,55 · arsenal del grimorio
        //    (arma sellada) · 100 — 5/7 cometas en diagonal desde lo
        //    alto, cada 12 t.
        //  · OchoSellado · 2/3 · 36/30 · 0,42 · arsenal del grimorio
        //    (arma sellada) · 85 — 8 sellos en rosa alrededor del dios
        //    (el ocho de la infinidad), cada 4 t (Sellado_Rayo).
        //  · SelloInvertido · 2/3 · 36/30 · 0,45 · arsenal del grimorio
        //    (arma sellada) · 70 — se dibuja bajo la presa y se invierte;
        //    F3: el segundo a los 36 t.
        //  · PaginaArrancada · 2/3 · 36/30 · 0,50 · arsenal del grimorio
        //    (arma sellada) · 90 — 2/3 páginas del libro que se
        //    re-anclan (Sellado_Latigazo al lanzar), cada 24 t.
        //  · CoroDeLosOnce · 2/3 · 36/30 · propio (ojo-minion + 0,60 el
        //    estallido canónico) · EXISTENTE (el coro v6.180/v6.184) ·
        //    140 — andanadas cada 45 t; a la tercera, la luz canónica.
        //  · RuedaSolar · 1/2/3 · 45/36/30 · propio (0,55 el haz · 0,42
        //    los rayos) · EXISTENTE (el anillo v6.183) · 105 — el FSM
        //    engancha el arranque (60 t) + la servida (42 t).
        //  · LaPareja · 1/2/3 · 45/36/30 · 0,40 · EXISTENTE
        //    (DispararLaPareja) · 80 — tres andanadas (0/25/50 t).
        //  · Teletransporte · 1/2/3 · 45/36/30 · — (reposiciona) ·
        //    EXISTENTE (la bruma) · 30.
        //  Los sonidos puntuales (Sellado_Implosion · Sellado_Rayo ·
        //  Sellado_Latigazo) suenan SIEMPRE desde el NPC, al lanzar el
        //  Spawn correspondiente — nunca desde Draw (la casa).
    // ======================================================================
    //  v6.189 — EL REPARTO DE LA COREOGRAFÍA (la letra: «regenera la
    //  coreografia para el jefe de Aethon Sellado usando ahora todo el
    //  arcenal que tiene el grimorio asi como nuevos ataques que puedas
    //  crear usando nuestras librerias y herramientas, y ataques
    //  usandos las armas que existen en el mod que no seran activadas
    //  para el jugador, se creativo con el proceso»): los QUINCE
    //  papeles del FSM — el orden de las filas de PESOS es ESTE orden
    //  menos Ninguno (el espejo del sim lo verifica por regex).
    // ======================================================================

    /// <summary>Los ataques del FSM de la coreografía del dios sellado.</summary>
    public enum AtaqueSellado : byte
    {
        Ninguno = 0,          // el vacío entre ataques
        GiganteEsclava,       // arsenal: la esclava colosal que implota
        EstrellaHija,         // arsenal: las hijas-estrella de la corona
        TormentaSolar,        // arsenal: la tormenta que llueve del cielo
        AnilloPruebas,        // arsenal: el cerco de diez sellos
        Mirada,               // arsenal: el rayo del ojo del dios
        LluviaChispas,        // nuevo: la lluvia de 22 que dirige el dios
        DimensionNegra,       // arsenal: la dimensión que se abre (F2+)
        CometaEclipse,        // arsenal: los cometas del eclipse (F2+)
        OchoSellado,          // arsenal: el ocho de los rayos (F2+)
        SelloInvertido,       // arsenal: el sello que se invierte (F2+)
        PaginaArrancada,      // arsenal: las páginas que se re-anclan (F2+)
        CoroDeLosOnce,        // existente: el coro + la luz canónica (v6.180)
        RuedaSolar,           // existente: el anillo solar de la fase (v6.183)
        LaPareja,             // existente: la pareja dorada/violeta
        Teletransporte        // existente: el teletransporte en bruma
    }

    /// <summary>Los tres tiempos de cada ataque del FSM: se AVISA, se
    /// EJECUTA y se RECUPERA.</summary>
    public enum FaseAtaque : byte
    {
        Telegrafiado,   // el aviso honesto (45/36/30 t por fase)
        Ejecucion,      // el ataque vive (la duración de la tabla)
        Recuperacion    // el dios recobra el aliento (48/36/24 t)
    }

    public partial class AethonSellado : ModNPC
    {
        // ═══ LOS ESTADOS ═══
        private const byte EST_NACER = 0;    // la materialización en bruma
        private const byte EST_PELEA = 1;   // la batalla de las sombras
        private const byte EST_MUERTE = 2;  // la última página

        // ═══ LA CORONA ═══
        private const int OJOS = 11;        // los once ojos (la letra)
        // v6.182 — EXACTAMENTE LOS MINIONS A NIVEL MÁXIMO (la letra:
        // «solo debes usar exactamente los minions a nivel maximo que
        // tiene el jugador con sus anillos runicos de soles y agujeros
        // negros»): la hinchazón «nivel 4» de la v6.180 MUERE — cada ojo
        // de la corona es UN MINION DEL ESCUADRÓN tal como lo ve el
        // portador: la MISMA ESCALA del Ojo Eterno (0,375 → 21×20 px) con
        // SU SELLO COMPLETO de las 4 mejoras — el círculo mágico de los
        // agujeros negros + los 2 anillos rúnicos de agujero negro
        // (dorado + violeta) + los 2 anillos rúnicos de sol (oro + azul
        // estelar) — el atuendo EXACTO de SirvienteDeOjoEterno.DrawElSello
        // con MejorasMax (la fuente de la verdad).
        private const float ESCALA_MINION = 0.375f;   // == SirvienteDeOjoEterno.ESCALA

        // ── LA PALETA DEL SELLO (medida del Umbral — la misma del minion) ──
        private static readonly Color SelloOro = new(240, 124, 65);
        private static readonly Color SelloPunta = new(255, 205, 140);

        // ═══ LA ESCALA DEL CUERPO (el tamaño del grimorio NORMAL) ═══
        private const float ESCALA = 1.30f;   // 36×49 → ~47×64 px

        // ═══ v6.184 — EL ARSENAL PRESTADO MUERE (la letra: «Aethon
        //     sellado tienes que programarlo y separar toda su logica
        //     del grimorio eterno… son logicas separadas, si no separas
        //     sus logicas entonces sus ataques lo golpean a el mismo»):
        //     el coro YA NO dispara el arsenal del jefe Recuerdo
        //     (AtaqueDelJefeProyectil — la lógica de OTRO jefe, con su
        //     estallido de textura extraña): el ataque del ojo es EL
        //     OJO MINION (SirvienteDeOjoSellado — un minion NPC propio con
        //     su parpadeo completo y su iris) y la explosión de luz es
        //     LA CANÓNICA de la mascota (EstallidoSelladoProyectil —
        //     LibreriaDeEstallidoLuz). TODO lo que el dios dispara es SUYO ═══

        // ═══ EL ESTADO (ai) ═══
        private byte Estado => (byte)(NPC.ai[0] % 3);
        private float T => NPC.ai[1];
        private float Furia => NPC.lifeMax <= 0 ? 0f
            : MathHelper.Clamp(1f - (float)NPC.life / NPC.lifeMax, 0f, 1f);
        private int Fase => SombrasMeta >= 10 ? 3 : SombrasMeta >= 5 ? 2 : 1;

        /// <summary>Las sombras que la furia EXIGE (1 al nacer → 10 al
        /// 90 % de furia — la letra: «hasta 10»).</summary>
        private int SombrasMeta => Math.Min(10, 1 + (int)(Furia * 10f));

        // ═══ LA COREOGRAFÍA (campos vivos — viajan en la instancia) ═══
        // v6.189 — EL FSM DE TRES TIEMPOS (la letra: «regenera la
        //     coreografia…»): los compases de los actos (los cooldowns
        //     de la pareja/coro/bruma y el _acto giratorio) MUEREN —
        //     ahora cada ataque se ELIGE por peso, se AVISA, se EJECUTA
        //     y se RECUPERA. Los campos NO se serializan: el cable de
        //     red que ya existe (ai[0] = Estado · ai[1] = T) queda
        //     INTACTO y el FSM corre server-side, igual que corría el
        //     _acto viejo.
        // v6.195 (T12) — EL FSM DE LA COREOGRAFÍA MURIÓ: el motor es el del
        // DIVINO (AethonSelladoMotorDivino*.cs). Del FSM viejo solo quedan
        // los campos que EL DIBUJO lee: el arder del ojo, el telón de las
        // transiciones, el ojo hablante y el compás del parpadeo.
        private int _ojoArde;                 // la cuenta atrás del ojo ardiendo
        private int _transicionT;             // el telón del cruce de fase
        private int _ojoHablante;             // el ojo que dispara ahora (gira cada tick de pelea)
        private int _sombrasVivas;            // el rebaño de la página
        private int _tickRebaño;
        private bool _ruedaPedida;             // el anillo visual de la casa (v6.199: el campo vive aquí)
        private int _ojoParpadeo;             // el compás del propio ojo
        // v6.241 — LA PRESA CAYÓ: true solo cuando el dios entró en EST_MUERTE
        //  por la rama «sin presa» de AI (presa muerta, inactiva o fuera de
        //  rango). Lo lee Muerte(): con la bandera puesta no hay cinemática
        //  ni montura — el dios se disuelve (DisolverseSinVictoria).
        private bool _cayoLaPresa;
        // (v6.234 — los campos _iraUno y _iraDos MURIERON con las Iras del
        //  rebaño: la Ira de un Ser Exterior del dios es AHORA su ataque
        //  definitivo — AethonSelladoDefinitivo.cs)

        // ═══ v6.183 — LOS ANILLOS SOLARES DE LA FASE (la letra: «que
        //     por cada fase obtenga un anillo runico solar y que ataque
        //     con este anillo»): UN anillo por FASE — 1: LA RUEDA DE
        //     RAYOS · 2: LA ENERGÍA CONCENTRADA · 3: la concentrada +
        //     EL DIOS PERSIGUE a la presa unos segundos ═══
        // v6.195 (T12) — EL ANILLO ES SOLO VISUAL: el ataque del anillo
        // (la rueda de rayos, los haces y la cacería de 240 t) PISA el
        // movimiento del Divino y esta copia exige el movimiento EXACTO —
        // el anillo ARDE cuando nace el arco de espadas (_ruedaPedida) y
        // su giro vive para el dibujo.
        private byte _anilloEstado;              // 0 quieto · 1 EL ARRANQUE (girando) · 2 la servida
        private int _anilloT;                    // el reloj del ataque
        private float _anilloGiro;               // el ángulo compartido — se ACelera girando
        private int _anilloPersecucion = 0;      // (retirado: la cacería moría con el ataque — 0 fijo, el dibujo lo lee)

        // ═══ v6.189 — LOS PESOS DE LA COREOGRAFÍA (la letra: «se
        //     creativo con el proceso»): quince filas (UNA POR ATAQUE,
        //     el ORDEN del enum menos Ninguno) × las tres fases
        //     coreográficas. Fase 1 = el catecismo (los sellos mayores
        //     duermen: peso 0); fase 3 = el frenesí (las páginas
        //     arrancadas mandan). EL ESPEJO — tools/
        //     sim_coreografia_sellado_v6189.py — LEE esta tabla por
        //     regex y grita si alguien la toca ═══
        // ═══ v6.193 (T9) — LOS CICLOS FIJOS (la letra: «mejora la
        //     coreografia de Aethon sellado teniendo en cuenta y como
        //     referencia de la v6.195»): LA FIRMA del motor viejo
        //     del motor NO es el azar — cada fase tiene UN CICLO
        //     DE ATAQUES CON ORDEN PREESTABLECIDO que se repite al
        //     terminar (la wiki: «cada fase tiene un ciclo de ataques
        //     con orden preestablecido»). El jugador APRENDE la
        //     coreografía, la anticipa y la baila — el azar de los
        //     pesos de la v6.189 muere en la ELECCIÓN (la tabla PESOS
        //     queda como documento del arsenal; ElegirAtaque ya no la
        //     consulta). Diseño de los ciclos:
        //       F1 — EL CATECISMO (7 tiempos): el aviso del ojo abre y
        //            cierra (Mirada en 1 y 5), la tormenta y las hijas
        //            alternan, el anillo marca el centro, la pareja
        //            golpea y la bruma lo mueve — la lección que se
        //            aprende.
        //       F2 — EL JUICIO (8 tiempos): la dimensión y el eclipse
        //            entran YA, el ocho y las páginas escalonan, el coro
        //            de los once responde a la gigante — el test.
        //       F3 — EL ARIA (9 tiempos): el frenesí ORDENADO — la
        //            rueda solar abre, la mirada TRIPLICA, el sello
        //            invertido y las páginas cierran — la prueba final
        //            que la wiki llama «Moment of Creation»: el clímax
        //            musical (brío 1,0) con TODO el arsenal encima.
        // ═══
        // (v6.195, T12 — la tabla de CICLOS, el cursor _puestoCiclo, la tabla
        //  de PESOS, PROB_COMBO y los métodos del FSM viejo MURIERON con el
        //  motor del Divino; sus historiales quedan en el informe de T12.)

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;
        }

        public override void SetDefaults()
        {
            // EL DIOS PEQUEÑO: el cuerpo del grimorio normal — un libro.
            NPC.width = 44;
            NPC.height = 58;
            // v6.191 (N10) — MÁS VIDA (la letra: «ademas ponle mas vida,
            //     tiene muy poca vida»): 70 000 → 150 000. El dios sellado
            //     es el FINAL del mundo interior: con 70 000 un portador
            //     con el grimorio a tope lo derretía en ~40 s — antes de
            //     ver el clímax de SU propia banda (la sección 4 del
            //     PartituraSellado arranca en el tick 2880 = 48 s). Con
            //     150 000 la pelea vive lo que vive la pista: DESPIERTA →
            //     TEMA → VACÍO → CLÍMAX, y la tercera fase (el 33 % de
            //     vida) cae EN el clímax musical. El sim de la
            //     coreografía (tools/sim_coreografia_sellado_v6191.py)
            //     comprueba la cuenta.
            // v6.195 (T12) — LA VIDA DEL DIOS (la tabla de la casa): la tabla
            //     TotalHP (Normal 9,6 M · Experto 11 M · Venganza 12 M ·
            //     Muerte 13 767 256 · semilla la semilla secreta 100 M) + EL INCREMENTO DEL
            //     GRIMORIO (vida+maná) × defensa ÷ nivel — VidaTotalDeidad()
            //     y el gancho ApplyDifficultyAndPlayerScaling viven en
            //     AethonSelladoMotorDivino.cs. El daño y la defensa son LOS DEL
            //     DIVINO (444+44 → 244 con su gancho · 255): con los 95
            //     viejos los proyectiles salían a 23 y no mordían a un
            //     portador del grimorio a tope.
            NPC.lifeMax = VidaTotalDeidad();
            NPC.damage = 444 + 44;
            NPC.defense = 255;
            NPC.knockBackResist = 0f;
            NPC.boss = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.aiStyle = -1;
            NPC.npcSlots = 12f;
            NPC.value = Item.buyPrice(platinum: 1);
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            if (!Main.dedServ)
                NPC.BossBar = ModContent.GetInstance<BarraAethonSellado>();
            // v6.189 — LA PISTA PROPIA: la Luna vanilla muere — el dios
            // sellado tiene SU música (AethonModPrueba/Music/AethonSellado.ogg
            // — la convención de SubmundoGrimorio.cs y
            // OleadaHambreMusica.cs).
            Music = MusicLoader.GetMusicSlot(Mod, "Music/AethonSellado");
            // v6.217 — INMUNE A LA QUEMADURA DEL VACÍO (la carta: «La forma
            //     eterna y el aura del vacío no deben afectar ni a Aethon
            //     Sellado ni a Aethon Recuerdo, ellos deben ser inmunes a
            //     quemadura del vacío»). El aura lo marcaba como a
            //     cualquier enemigo: dentro del radio cobraba el daño por
            //     cercanía y, al salir, sus 5 s de fuego solos cobraban el
            //     1 % de la vida MÁXIMA por medio segundo — 521 360 por
            //     golpe con los 52 136 000 de la tabla (un 10 % de vida
            //     por cada pase). La inmunidad es LA de vanilla
            //     (NPC.buffImmune — NPC.AddBuff la respetó desde siempre) y
            //     nace aquí, después de que vanilla pobló su tabla (el IL
            //     de NPC.SetDefaults: la tabla se escribe y DESPUÉS corre
            //     NPCLoader.SetDefaults). Sus ojos y sus iras NO cambian:
            //     siguen ardiendo como cualquier enemigo.
            NPC.buffImmune[ModContent.BuffType<global::AethonModPrueba.Content.Buffs.QuemaduraVacioExterior>()] = true;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry)
        {
            entry.Info.AddRange(new IBestiaryInfoElement[] {
                // v6.183 — EL GUARDIÁN DE LAS LLAVES (la letra: «hay
                // texto en crudo»): la clave pedida era «Bestario» y la
                // viva es «Bestiario» — un TIPÓGRAFO falló y el
                // bestiario pintaba la clave entera. La casa ya lo
                // vigila: tools/audit_claves_codigo_v6183.py.
                new FlavorTextBestiaryInfoElement("Mods.AethonModPrueba.NPCs.AethonSellado.Bestiario"),
            });
            // v6.193 (T8) — CENTRADO DE VERDAD (la letra: «en el bestiario
            //     Aethon Sellado esta descentrado tanto en su casilla como
            //     en el panel de informacion»): le faltaba lo que los demás
            //     jefes del mod YA tienen — SU POSE de bestiario propia
            //     (AethonSellado_PoseBestiario.png, 112×112, centrada por
            //     construcción: gen_pose_bestiario_sellado_v6193.py mide
            //     desviación −0,1 px) y su NPCBestiaryDrawOffset. Antes
            //     vanilla escalaba el sprite del juego (50×66) con sus
            //     offsets por defecto: el retrato caía descentrado en la
            //     casilla Y en el panel.
            NPCID.Sets.NPCBestiaryDrawOffset[Type] =
                new NPCID.Sets.NPCBestiaryDrawModifiers()
                {
                    CustomTexturePath = "AethonModPrueba/Content/NPCs/AethonSellado_PoseBestiario",
                    Scale = 0.42f,
                    PortraitScale = 0.95f,
                    Position = new Microsoft.Xna.Framework.Vector2(0f, 0f),
                };
            // y EL FONDO DEL MUNDO INTERIOR (el panel ya no es azul pelado)
            global::AethonModPrueba.Content.Bestiary.FondoBestiarioInterior.PonerEn(entry);
        }

        public override bool? CanBeHitByProjectile(Projectile projectile)
            => Estado == EST_MUERTE || EnVisitaDelJuez ? false : base.CanBeHitByProjectile(projectile);
        public override bool? CanBeHitByItem(Player player, Item item)
            => Estado == EST_MUERTE || EnVisitaDelJuez ? false : base.CanBeHitByItem(player, item);

        // ════════════════════════════════════════════════════════════
        //  LA INVOCACIÓN (el pilar la llama — solo el interior)
        // ════════════════════════════════════════════════════════════

        /// <summary>v6.249 — EL ÚNICO TEMBLOR DE LA PELEA: la identidad con la
        /// que el grito de fase pide su sacudida (rápida y corta).</summary>
        public const string TemblorDeFase = "Sellado-cambio-de-fase";

        /// <summary>v6.249 — ¿ESTÁ EL DIOS EN EL MUNDO? La pregunta que
        /// gobierna el temblor de la pantalla (la carta: «el temblor de la
        /// pantalla con la pelea del jefe quítalo; el temblor solo debe estar
        /// en cada cambio de fase, y solo ahí»).</summary>
        public static bool EnElMundo => NPC.AnyNPCs(ModContent.NPCType<AethonSellado>());

        /// <summary>v6.249 — LA REGLA DEL TEMBLOR (la instala el grito de fase
        /// en <see cref="VFX.Pantalla.FiltroDeSacudida"/>): sin el dios en el
        /// mundo tiembla todo lo que siempre tembló; con él, solo el grito.</summary>
        public static bool DejaTemblar(string id)
            => !EnElMundo || id == TemblorDeFase;

        /// <summary>v6.249 — LA INVOCACIÓN EN LA AUTORIDAD: el servidor recibe el pedido
        /// del cliente y crea al dios junto a SU bolsillo.</summary>
        public static void InvocarEnLaAutoridad(Player player)
        {
            Invocar(player);
        }

        public static bool Invocar(Player player)
        {
            // SOLO EL INTERIOR (la letra: «solo aparece en el mundo
            // interior a travez del pilar»). v6.249: en multijugador el cliente
            // no crea NPC: le pide al servidor.
            if (player == null || !Systems.SubmundoGrimorio.Dentro(player)) return false;
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                Systems.BolsillosInterior.PedirInvocar();
                return false;
            }
            // v6.241 — LA INVOCACIÓN PIDE UN JUGADOR VIVO: el panel del pilar
            // aceptaba la orden de un jugador muerto (su `active` sigue en
            // true en la pantalla de muerte) y el dios nacía solo para
            // encontrar la presa muerta en su primer tick.
            if (player == null || !player.active || player.dead) return false;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == ModContent.NPCType<AethonSellado>())
                {
                    // v6.252 — A LA MENTE, NADA DE CHAT (la carta: «todos los
                    // mensajes que dice el grimorio sellado deben mostrarse
                    // con los mensajes que usa a la mente del jugador»): el
                    // sello ya despierto se lo dice a quien lo llamó, con la
                    // voz del grimorio del eterno (EcoRed → LibreriaDeEcos).
                    Systems.EcoRed.HablarAlPortador(player,
                        "Mods.AethonModPrueba.PilarInterior.YaDespierto", new Color(185, 110, 250));
                    return false;
                }
            }
            return NacerEnElMundo(player);
        }

        /// <summary>El dios nace 300 píxeles sobre el jugador (la única cuna de las dos puertas).</summary>
        private static bool NacerEnElMundo(Player player)
        {
            int idx = NPC.NewNPC(player.GetSource_FromThis(),
                (int)player.Center.X, (int)player.Center.Y - 300,
                ModContent.NPCType<AethonSellado>(), 0, 0f, 0f, 0f, player.whoAmI);
            if (idx >= 0 && idx < Main.maxNPCs)
            {
                Main.npc[idx].netUpdate = true;
                return true;
            }
            return false;
        }

        /// <summary>v6.249 — LA PUERTA EN MULTIJUGADOR: el libro no abre otro mundo (un
        /// servidor de Terraria solo tiene uno); despierta a Aethon Sellado junto al jugador
        /// que abrió la puerta, en el mundo de Terraria, ENTRE NUBES DE BRUMA: la escena la
        /// arma LlegadaDelDiosSistema (el tiempo corre hasta la mañana del día nuevo, el sol
        /// se pone en el centro de la pantalla y el ambiente de las oleadas de hambre viste
        /// el mundo) y este método es el REMATE — el nacimiento en el pico de la bruma.
        /// Los requisitos (las 1000 esencias del altar y el despertar 119) los comprueba la
        /// puerta en el lado del jugador: <see cref="Systems.SubmundoGrimorio.RequisitosDeLlamada"/>.</summary>
        public static bool InvocarDesdeLaPuerta(Player player)
        {
            // v6.241 — LA INVOCACIÓN PIDE UN JUGADOR VIVO.
            if (player == null || !player.active || player.dead) return false;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == ModContent.NPCType<AethonSellado>())
                {
                    // v6.252 — A LA MENTE, NADA DE CHAT: el sello ya
                    // despierto se lo dice a quien abrió el libro.
                    Systems.EcoRed.HablarAlPortador(player,
                        "Mods.AethonModPrueba.PilarInterior.YaDespierto", new Color(185, 110, 250));
                    return false;
                }
            }
            if (!NacerEnElMundo(player)) return false;
            // v6.252 — El aviso de la llamada también a la mente (nombra a
            // quien abrió el libro: viaja con el texto ya resuelto).
            Systems.EcoRed.HablarTextoAlPortador(player,
                Language.GetTextValue("Mods.AethonModPrueba.Submundo.AvisoLlamadaMundo", player.name),
                new Color(200, 160, 255));
            return true;
        }

        // ════════════════════════════════════════════════════════════
        //  LA VIDA DEL DIOS
        // ════════════════════════════════════════════════════════════
        public override void AI()
        {
            try
            {
                NPC.ai[1]++;
                if (Estado == EST_MUERTE) { Muerte(); return; }
                NPC.TargetClosest(true);
                // v6.249 — MIENTRAS QUEDE ALGÚN BOLSILLO ABIERTO el dios persigue a quien esté
                // dentro de uno; sin bolsillos (el multijugador de esta versión: el dios
                // vive en el mundo de Terraria) esta rama no corre y manda TargetClosest.
                if (Main.netMode == NetmodeID.Server && Systems.BolsillosInterior.Vivos > 0)
                {
                    if (!Systems.BolsillosInterior.HayAlguienDentro) { NPC.active = false; return; }
                    Player presaDentro = Systems.BolsillosInterior.PresaDentroMasCercana(NPC);
                    if (presaDentro != null) NPC.target = (byte)presaDentro.whoAmI;
                }
                // v6.241 — EL OBJETIVO QUEDA ACOTADO: NPC.target nace en 255
                // (NPC.SetDefaults) y Main.player solo tiene Main.maxPlayers
                // casillas; fuera de rango la presa es null y el dios entra
                // en «sin presa», como ya hacía con una presa nula.
                Player presa = NPC.target >= 0 && NPC.target < Main.maxPlayers
                    ? Main.player[NPC.target] : null;
                if (presa == null || !presa.active || presa.dead)
                {
                    // sin presa: el sello se cierra y el libro se disuelve
                    // v6.241 — la bandera de la derrota: SOLO esta rama la
                    // pone (ni CheckDead ni la red de seguridad de vida <= 1)
                    _cayoLaPresa = true;
                    NPC.ai[0] = EST_MUERTE; NPC.ai[1] = 0;
                    return;
                }

                if (Estado == EST_NACER) { Nacer(presa); return; }

                // v6.252 — LA VISITA DEL JUEZ (el 1 % de la toma): una
                // APARICIÓN del dios no pelea — flota ENFRENTE del jefe que
                // la trajo mientras su juez lo elimina (AethonSelladoVisitaDelJuez.cs).
                if (Estado == EST_PELEA && EnVisitaDelJuez) { PasoDeLaVisita(presa); return; }

                // v6.203 — LA RED DE SEGURIDAD: si por cualquier camino la vida
                // quedó en 1 (o menos) con la presa viva, el dios ENTRA aquí
                // mismo en la cinemática de muerte (antes se quedaba clavado
                // en 1 de vida para siempre: el CheckDead viejo no lo mandaba)
                if (Estado == EST_PELEA && NPC.life <= 1)
                {
                    NPC.ai[0] = EST_MUERTE; NPC.ai[1] = 0f;
                    NPC.dontTakeDamage = true; NPC.damage = 0;
                    NPC.netUpdate = true;
                    return;
                }

                // ════════════════════════════════════════════════════
                //  EST_PELEA — LA BATALLA DE LAS SOMBRAS
                // ═══════════════════════════════════════════════════
                Pelear(presa);
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // ── v6.201 — EL NACIMIENTO EN CINE (la carta: «el jefe necesita una
        //    cinematica de presentacion, en donde aparece de un cumulo de
        //    bruma, la camara se centra en el cumulo de bruma y de ahi
        //    aparece el jefe»).
        //    El reloj es T (viaja en ai[1]: cada lado monta SU cine con el
        //    mismo reloj; la cámara vive en CineDeBruma y la bruma se DIBUJA
        //    en DibujarElCumulo — desde la lógica jamás se toca un lote).
        //      0 → 130   EL CÚMULO: los jirones se juntan y el montón respira.
        //    130 → 200   LA EMERGENCIA: el libro sale de la bruma y los ojos
        //               de la corona se encienden uno a uno.
        //    200        LA MIRADA: el ojo del libro se abre y la tinta estalla
        //               en anillo; nace LA PRIMERA SOMBRA (la letra: «que
        //               saque 1 sombra de la pagina para iniciar la batalla»).
        //    246 → 300  LA CÁMARA VUELVE al jugador y empieza la pelea ──
        private void Nacer(Player presa)
        {
            NPC.velocity *= 0.90f;
            // INVULNERABLE mientras es bruma: no se puede matar un cine
            NPC.dontTakeDamage = T < CineDeBruma.DURACION - 1f;
            if (!Main.dedServ)
            {
                // el crujido húmedo del cúmulo (cada medio segundo)
                if (T > 1f && T % 30f == 0f && T < 200f)
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.55f), NPC.Center);
                if (T == CineDeBruma.T_EMERGE)
                {
                    // EL LIBRO ROMPE LA BRUMA
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.25f), NPC.Center);
                    Pantalla.Flash(new Color(120, 70, 190), 0.35f, 0.22f);
                }
                if (T == CineDeBruma.T_MIRADA)
                {
                    // LA MIRADA: el ojo se abre
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.30f), NPC.Center);
                    Pantalla.Vineta(0.55f, 1.2f);
                }
            }
            // v6.247 — EL PRIMER GRITO: con la mirada abierta, y hasta que acaba el cine,
            // el dios grita por primera vez y la onda ocupa todo el mapa. La ventana
            // [T_MIRADA, DURACION) deja que un cliente que sincronice el reloj a saltos
            // no se lo pierda; uno que llegue cuando el cine ya acabó no lo oye.
            if (T >= CineDeBruma.T_MIRADA && T < CineDeBruma.DURACION) DetonarElGrito(1);
            if (T == CineDeBruma.T_MIRADA + 12f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                // LA PRIMERA SOMBRA sale con la mirada
                SoltarSombra(presa);
                NPC.netUpdate = true;
            }
            if (T >= CineDeBruma.DURACION)
            {
                // EL CINE TERMINA: la batalla de las sombras empieza
                NPC.ai[0] = EST_PELEA; NPC.ai[1] = 0;
                NPC.dontTakeDamage = false;
                NPC.netUpdate = true;
            }
        }

        /// <summary>True mientras el dios está en su cinemática de nacimiento
        /// (la cámara de CineDeBruma lo busca con esto).</summary>
        public bool EnPresentacion => Estado == EST_NACER && T >= 1f;

        private static float Suave01(float x)
        {
            x = MathHelper.Clamp(x, 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        /// <summary>v6.201 — LA EMERGENCIA: cuánto del dios ha salido de la
        /// bruma (0: todavía es bruma · 1: entero). Fuera del nacimiento, 1
        /// (el retrato del bestiario nace con el reloj en 0).</summary>
        private float Emergio => EnPresentacion
            ? Suave01((T - CineDeBruma.T_EMERGE) / 70f) : 1f;

        /// <summary>v6.201 — LA MIRADA: el ojo del libro abriéndose (0 → 1).</summary>
        private float Mirada => EnPresentacion
            ? MathHelper.Clamp((T - CineDeBruma.T_MIRADA) / 20f, 0f, 1f) : 1f;

        /// <summary>v6.201 — el ojo `i` de la corona encendiéndose en el
        /// nacimiento (0: aún no existe · 1: encendido). Cada ojo arranca
        /// 4 t después del anterior: la corona se ENCIENDE, no aparece.</summary>
        private float NacimientoDelOjo(int i)
            => Emergio >= 1f ? 1f : Suave01((T - CineDeBruma.T_EMERGE - 4f * i) / 40f);

        // ═══ v6.191 (N5) — EL RELOJ MUSICAL: la coreografía respira con la
        //     banda. El IL de Main.UpdateAudio (2026.09.3.1,
        //     scripts/reloj_musical_v6191.py) lo verificó: curMusic =
        //     newMusic y AudioTracks[i].Play() ocurren EN EL MISMO TICK —
        //     el primer tick en que Main.curMusic == NUESTRO slot ES el
        //     tick 0 de la pista. En servidor dedicado UpdateAudio no
        //     corre (return dedServ): el reloj nace con el dios ═══
        //
        //     GUARDADO SIN USO (A11, v6.245 — la letra del dueño: «consérvalo
        //     en caso de que sea necesario y además documéntalo»): desde que
        //     la pelea pasó al Motor Divino (v6.203) nadie lee estos cuatro
        //     miembros. QUÉ HACEN: llevar la coreografía al compás de la
        //     música del jefe — RelojMusical cuenta los ticks desde que la
        //     pista «Music/AethonSellado» empezó a sonar (−1 mientras no
        //     arranca), _musicaT0 apunta el tick de nacimiento del dios en
        //     que sonó el tick 0 de la pista y _slotMusica cachea el número
        //     de pista para no pedirlo cada frame. PARA QUÉ SIRVE: una fase
        //     cinematográfica que quiera que un golpe caiga «en el redoble»
        //     usa RelojCoreo en lugar del reloj del dios: si la música ya
        //     suena, manda la música; si todavía no (el jugador entró con la
        //     pantalla de menú, o es un servidor dedicado, que no oye nada),
        //     manda el nacimiento del dios y la coreografía NUNCA se para.
        private int _musicaT0 = -1;          // el tick 0 de la pista (-1: sin reloj)
        private static int _slotMusica = -1; // el slot de Music/AethonSellado

        /// <summary>El reloj de la música: los ticks desde que la pista
        /// arrancó (mod la vuelta). -1 si todavía no arrancó (usa el
        /// reloj del dios en su lugar — la coreografía NUNCA se para).</summary>
        private int RelojMusical
        {
            get
            {
                if (_musicaT0 < 0)
                {
                    // LA SINCRONÍA: el primer tick en que suena NUESTRA
                    // pista es el tick 0 (verificado en el IL). El slot se
                    // cachea (una sola llamada a GetMusicSlot).
                    if (_slotMusica < 0)
                        _slotMusica = MusicLoader.GetMusicSlot(Mod, "Music/AethonSellado");
                    if (Main.dedServ || Main.curMusic == _slotMusica)
                        _musicaT0 = (int)NPC.ai[1];   // dedServ: nace con el dios
                    else return -1;
                }
                return (int)(NPC.ai[1] - _musicaT0);
            }
        }

        /// <summary>El reloj de la coreografía: la MÚSICA si ya arrancó;
        /// el nacimiento del dios mientras tanto (el FSM nunca se para).</summary>
        private int RelojCoreo => RelojMusical >= 0 ? RelojMusical : (int)NPC.ai[1];

        // ── LA PELEA: el rebaño de sombras + EL MOTOR DEL DIVINO ──
        private void Pelear(Player presa)
        {
            // ── EL REBAÑO DE SOMBRAS (la furia manda — el ciclo de vida de
            //     la casa queda INTACTO: sombras, iras, rebaño, muerte) ──
            if (++_tickRebaño >= 60)
            {
                _tickRebaño = 0;
                ContarRebaño();
                if (_sombrasVivas < SombrasMeta && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    SoltarSombra(presa);
                    ContarRebaño();
                }
                // v6.234 — LAS IRAS DEL REBAÑO MURIERON (la carta: «no debe ser
                //     lanzado tan seguido»): la Ira de un Ser Exterior del dios
                //     es AHORA su ataque definitivo y sale solo en los umbrales
                //     de vida. El rebaño de sombras sigue intacto.
            }

            // v6.195 (T12) — LAS IRAS VIVEN CON SU FASE: en el motor del
            //     Divino las fases son la 2 (el 66 %) y la 3 (la
            //     desesperación); las iras de la casa (5 y 10 sombras)
            //     siguen al REBAÑO, no a la vida — nacen cuando su sombra
            //     llega y ya no se disparan aquí (el rebaño las trae).
            if (_ojoArde > 0) _ojoArde--;
            // v6.201 — EL TELÓN DE LA TRANSICIÓN CUENTA HACIA ATRÁS (el campo
            //     se plantaba en 90 y nada lo bajaba desde la v6.195: tras el
            //     primer cambio de fase el anillo carmín y su onda de choque
            //     quedaban dibujados para siempre, congelados en el primer frame)
            if (_transicionT > 0) _transicionT--;
            _ojoHablante = (_ojoHablante + 1) % OJOS;   // el ojo hablante gira (lo lee el dibujo)

            // ── EL ANILLO VISUAL DE LA CASA (el arranque de la espada) ──
            MoverElAnillo(presa);

            // v6.251 — EL JUEZ DEL EXTERIOR (la carta: la medida de
            //     seguridad): lo que pelee con el dios SIN ser jugador —otro
            //     jefe traído por otro mod, cualquier criatura— recibe al
            //     instante su Ira de un Ser Exterior: el 11 % de su vida por
            //     tick en daño verdadero, y si no se deja aniquilar, sus
            //     sombras de la página se la comen (AethonSelladoJuezExterior.cs).
            //     Jamás interrumpe su propia cinemática del definitivo.
            if (_mAtaque != A_DEFINITIVO) PasoDelJuezExterior();

            // ── EL MOTOR DEL DIVINO (la copia exacta — el resto de la
            //     pelea es SUYA: los 59 estados, las tres fases, el hyper
            //     de la semilla y el drenaje de la desesperación) ──
            PasoDelDivino(presa);

            // EL CABECEO (la esencia del grimorio): el libro se inclina
            // hacia donde va. La MIRA la lleva el motor (GiroDeEspadas).
            NPC.rotation = NPC.velocity.X * 0.010f;
        }

        // ── v6.195 (T12) — EL ANUNCIO DE FASE DEL DIVINO: el número de la
        //    Deidad de la casa (el texto + el rugido Sellado_Fase + el
        //    telón de 90 t que el dibujo lee en _transicionT) ──
        // v6.252 — A LA MENTE, NADA DE CHAT (la carta: «todos los mensajes
        // que dice el grimorio sellado deben mostrarse con los mensajes
        // que usa a la mente del jugador»): la palabra de cada fase se la
        // dice el sello A LA MENTE de su presa con la voz del grimorio.
        private void AnunciarFaseDivina(Player presa, int fase)
        {
            _transicionT = 90;
            _ojoArde = 90;
            if (!Main.dedServ)
            {
                // v6.249 — EL TEMBLOR DEL CAMBIO DE FASE VIVE EN EL GRITO
                // (GritoDeFase.Detonar: rápido y corto, y el único de la pelea).
                Terraria.Audio.SoundEngine.PlaySound(
                    new Terraria.Audio.SoundStyle(
                        "AethonModPrueba/Content/Sounds/Sellado_Fase")
                    { Volume = 0.9f, MaxInstances = 1 }, NPC.Center);
            }
            if (presa != null && presa.active)
                Systems.EcoRed.HablarAlPortador(presa,
                    "Mods.AethonModPrueba.PilarInterior.FaseDivina" + fase,
                    new Color(200, 150, 255), escala: 0.70f, prioridad: true);
            NPC.netUpdate = true;
        }

        // ── v6.195 (T12) — EL ANILLO VISUAL: el arranque de 60 t y la
        //    servida de 42 SIN el ataque (el giro vive para el dibujo) ──
        private void MoverElAnillo(Player presa)
        {
            if (_ruedaPedida)
            {
                _ruedaPedida = false;
                if (_anilloEstado == 0)
                {
                    _anilloEstado = 1;
                    _anilloT = 0;
                    if (!Main.dedServ)
                        Terraria.Audio.SoundEngine.PlaySound(
                            SoundID.Item122.WithPitchOffset(-0.40f), NPC.Center);
                }
            }
            switch (_anilloEstado)
            {
                case 1:   // EL ARRANQUE: el anillo gira y se acelera
                    _anilloT++;
                    _anilloGiro += 0.030f + _anilloT * _anilloT * 0.000042f;
                    if (_anilloT == 60) { _anilloEstado = 2; _anilloT = 0; }
                    return;
                default:  // LA SERVIDA: los anillos siguen ardiendo
                    _anilloT++;
                    _anilloGiro += 0.085f;
                    if (_anilloT > 42) _anilloEstado = 0;
                    return;
            }
        }

        // (v6.195, T12 — LanzarElRayoDelOjo, DispararLaPareja,
        //  DispararUnOjo, LanzarElEstallido, TeletransporteEnBruma,
        //  MoverElFlanco, LanzarElAviso, EstiloDelAviso, EjecutarElAtaque,
        //  LanzarLaGigante y LanzarLaIra MURIERON: el ataque del jefe es el
        //  del MOTOR DEL DIVINO; las iras del rebaño viven con SoltarSombra.)

        private void SoltarSombra(Player presa)
        {
            // v6.200 — LA CURA DEL REBAÑO: la sombra del rebaño era el
            // proyectil del ARMA prestado (SombraPaginaProyectil — el
            // MISMO bug de la inversión: su IA caza NPCs y mordía al
            // propio jefe). AHORA el rebaño son las SOMBRAS DE LA PÁGINA
            // DEL JEFE (SombraDeLaPaginaJefeProyectil, v6.202 — la copia
            // del arma adaptada): nacen del jefe, persiguen al JUGADOR
            // y jamás tocan a un NPC.
            try
            {
                int idxS = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    NPC.Center, Vector2.Zero,
                    ModContent.ProjectileType
                        <global::AethonModPrueba.Content.Projectiles.Jefes.SombraDeLaPaginaJefeProyectil>(),
                    DañoDivino(0.45f), 0f, Main.myPlayer);   // v6.201: UNA sola fórmula de daño en todo el dios
                if (idxS >= 0 && Main.projectile[idxS].ModProjectile is
                    global::AethonModPrueba.Content.Projectiles.Jefes.SombraDeLaPaginaJefeProyectil sombra)
                {
                    // el dios manda: la sombra del rebaño vive PLEGADA en él
                    // (v6.210: la corona ya no se muestra — solo ASOMA en el
                    // ataque de la trampa espiral; véase el motor)
                    sombra.Indice = Main.rand.Next(1000);
                    sombra.Total = 1;
                    sombra.DueñoJefe = NPC.whoAmI;
                    sombra.Semilla = Main.rand.Next(1, 999999);
                    sombra.ModoSombra = global::AethonModPrueba.Content.Projectiles.Jefes
                        .SombraDeLaPaginaJefeProyectil.MODO_PLEGADA;
                    Main.projectile[idxS].netUpdate = true;
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // v6.199 — EL LIMPIADOR (antes en el FSM viejo): apaga los
        // proyectiles del Arsenal del dios (la familia entera).
        // GUARDADO SIN USO (A11, v6.245): la muerte del dios y el fin de cada
        // ataque ya recogen sus proyectiles por otro camino, así que hoy nadie
        // lo llama. QUÉ HACE: recorre los proyectiles del mundo y apaga todos
        // los de la clase ProyectilDivinoProyectil (el Arsenal: soles, runas y
        // filos del dios) sin tocar los de nadie más. PARA QUÉ SIRVE: un cambio
        // de fase — cuando el dios se repliega y el escenario tiene que quedar
        // limpio de golpe — o una derrota con el escenario a medio llenar.
        private void LimpiarLosProyectilesDivinos()
        {
            try
            {
                int tipo = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.Jefes.ProyectilDivinoProyectil>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p != null && p.active && p.type == tipo) p.Kill();
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        private void ContarRebaño()
        {
            try
            {
                int tipo = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.Jefes.SombraDeLaPaginaJefeProyectil>();
                int vivas = 0;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p != null && p.active && p.type == tipo && p.hostile)
                        vivas++;
                }
                _sombrasVivas = vivas;
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // (v6.234 — LAS IRAS DE UN SER EXTERIOR del rebaño MURIERON aquí: sus
        //  dos ojos colosales (SirvienteDeOjoDelSello) nacían con la quinta y
        //  la décima sombra. La carta pidió «no debe ser lanzado tan seguido»:
        //  la Ira del dios es AHORA su ataque definitivo, y sale en los
        //  umbrales de vida — AethonSelladoDefinitivo.cs.)

        // (v6.195, T12 — el MoverElAnillo/ServirElAnillo con ATAQUE murió:
        //  la versión visual vive arriba, junto a Pelear.)

        // ── LA MUERTE (v6.203 — LA ÚLTIMA PÁGINA, la carta: «cuando Aethon
        //    sellado tenga 1 de vida o menos se tiene que hacer una cinematica
        //    de muerte en donde todo Aethon se llene de bruma y explote en
        //    brumas luego todas estas brumas van al jugador y desaparecen al
        //    llegar al centro del jugador»).
        //
        //    EL BUG («se queda con 1 de vida y no muere»): el CheckDead viejo
        //    plantaba la vida en 1, limpiaba la familia y se hacía
        //    invulnerable SIN saltar a EST_MUERTE — y la IA solo entraba en
        //    EST_MUERTE si la presa moría o desaparecía. Con la presa viva el
        //    dios quedaba clavado en 1 de vida para siempre. AHORA CheckDead
        //    (y la red de seguridad de AI) ponen ai[0] = EST_MUERTE y ESTE
        //    método lleva el cine.
        //
        //    LOS TIEMPOS (T = ai[1], viaja en red):
        //      0 →  90  EL LLENADO: 80 brumas (BrumaDeLaMuerteProyectil)
        //                nacen pegadas al dios — 30 en el libro y 50 en la
        //                corona — y crecen hasta sepultarlo; el cuerpo se
        //                apaga bajo la bruma y los ojos se cierran de dentro
        //                hacia fuera. Las sombras de la página se recogen.
        //         90    EL ESTALLIDO: la nube revienta (sacudida y flash
        //                violáceo) y el dios muere de verdad (checkDead).
        //                Las brumas, ya solas, salen despedidas, viran hacia
        //                el jugador, llegan a SU CENTRO exacto y desaparecen.
        //    (desde la lógica jamás se toca un lote: la bruma del dios se
        //    DIBUJA en DibujarLaBruma, en el PreDraw — el bloqueo de la v6.200) ──
        private void Muerte()
        {
            NPC.velocity *= 0.90f;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            NPC.netUpdate = true;   // en los clientes la IA no corre: el reloj T viaja por aquí
            // v6.241 — EL RUGIDO SE APAGA CON LA MUERTE: los dos estáticos solo
            // los escribe el motor en EST_PELEA; si el dios dejaba de pelear con
            // el rugido a medias (180 t, y no es invulnerable durante él) la
            // pantalla seguía ondulando para siempre (SistemaDeOndas). Vale
            // para la victoria y para la derrota.
            RugidoSelladoActivo = 0;
            RugidoSelladoDistorsion = 0f;
            // v6.241 — LA DERROTA NO ES UNA VICTORIA: si el dios llegó aquí
            // porque su presa cayó (y no por daño), se disuelve en el acto —
            // sin el cine de las brumas, sin cámara, sin estallido y sin
            // montura.
            if (_cayoLaPresa) { DisolverseSinVictoria(); return; }
            if (T == 1f)
            {
                // LA ÚLTIMA PÁGINA: la familia se apaga, las sombras se recogen
                // y nace EL ENJAMBRE de brumas de la muerte
                LimpiarLaFamiliaDelSello();
                RecogerLasSombras();
                global::AethonModPrueba.Content.Projectiles.Jefes.BrumaDeLaMuerteProyectil.ReiniciarContadores();
                if (Main.netMode != NetmodeID.MultiplayerClient) ParirLasBrumasDeLaMuerte();
                if (!Main.dedServ)
                {
                    Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle(
                        "AethonModPrueba/Content/Sounds/Sellado_Implosion") { Volume = 0.85f, MaxInstances = 1 }, NPC.Center);
                    Pantalla.Vineta(0.60f, 1.6f);
                    CamaraCine.Enfocar(NPC.Center, 1.5f);
                }
            }
            if (!Main.dedServ && T > 1f && T % 24f == 0f && T < global::AethonModPrueba.Content.Projectiles.Jefes.BrumaDeLaMuerteProyectil.T_LLENADO)
            {
                // el borbotar de la nube mientras se llena
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.65f).WithVolumeScale(0.6f), NPC.Center);
            }
            if (T >= global::AethonModPrueba.Content.Projectiles.Jefes.BrumaDeLaMuerteProyectil.T_LLENADO)
            {
                // ══ EL ESTALLIDO ══ — la nube revienta y el dios muere de verdad
                if (!Main.dedServ)
                {
                    Pantalla.Flash(new Color(150, 95, 230), 0.35f, 0.45f);
                }
                // v6.241 — LA IRA Y LOS OJOS SE APAGAN CON SU DIOS (nada queda persiguiendo)
                ApagarLosOjosDelSello();
                NPC.life = 0;
                NPC.netUpdate = true;
                NPC.checkDead();

                // v6.212 — LA MONTURA DEL DIOS CAÍDO (la carta: «Andar
                // estelar dasela al jugador […] tras derrotar a Aethon
                // sellado»): al morir el sello, la estrella cardinal nace
                // de su ceniza.
                // v6.244 — EL BOTÍN ENTERO DEL DIOS VIVE EN OnKill (A5): este
                // cine solo mata; el reparto (las geometrías, la mascota y
                // la montura) ocurre una sola vez, en la muerte de verdad.
            }
        }

        /// <summary>v6.241 — APAGA LOS OJOS DEL SELLO: la ira colosal
        /// (SirvienteDeOjoDelSello) y los ojos soldado (SirvienteDeOjoSellado)
        /// mueren con su dios. Es el bucle que vivía en el estallido de
        /// Muerte(), ahora en su propio método para reutilizarlo en la
        /// disolución sin victoria; su cuerpo es el mismo.</summary>
        private void ApagarLosOjosDelSello()
        {
            // LA IRA SE APAGA CON SU DIOS (nada queda persiguiendo) —
            // v6.193: la ira es el MINION colosal (la proyectil murió)
            int tipoIra = ModContent.NPCType<SirvienteDeOjoDelSello>();
            int tipoOjo = ModContent.NPCType<SirvienteDeOjoSellado>();   // v6.201: también los ojos soldado
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && (n.type == tipoIra || n.type == tipoOjo))
                { n.life = 0; n.checkDead(); n.active = false; }
            }
        }

        /// <summary>v6.241 — LA DISOLUCIÓN SIN VICTORIA: el dios se apaga en
        /// el acto porque su presa cayó (no lo venció nadie). Suelta la cámara
        /// fija del definitivo, apaga sus haces, la familia del sello y los
        /// ojos, y desactiva al dios SIN checkDead: no hay baja, no hay
        /// estallido y no hay montura.</summary>
        private void DisolverseSinVictoria()
        {
            try
            {
                CamaraCine.Soltar();
                DefApagarLosHaces();
                DefDespedirALosOjosColosales();
                LimpiarLaFamiliaDelSello();
                ApagarLosOjosDelSello();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Disolucion", exRegistro); }
            // v6.241 — el dios se apaga SIEMPRE: si la limpieza fallara, no
            // puede quedarse vivo y clavado en su muerte
            NPC.life = 0;
            NPC.active = false;
            NPC.netUpdate = true;
        }

        // ════════════════════════════════════════════════════════════
        //  v6.203 — EL ENJAMBRE DE LA MUERTE (la carta: «todo Aethon se
        //  llene de bruma y explote en brumas luego todas estas brumas van
        //  al jugador y desaparecen al llegar al centro del jugador»).
        //  80 brumas (BrumaDeLaMuerteProyectil): 30 nacen EN EL LIBRO (elipse
        //  de 30×46 px) y 50 en LA CORONA (elipse de 112×90 px, el anillo de
        //  los once ojos) — todas PEGADAS al dios mientras se llenan (90 t);
        //  a los 90 revientan (primero las de fuera: el Retraso es mayor en
        //  el centro), vuelan despedidas, viran hacia el jugador y
        //  desaparecen al llegar a SU CENTRO exacto. Solo el lado de la
        //  lógica las pare (los proyectiles viajan solos por la red).
        // ════════════════════════════════════════════════════════════
        private const int BRUMAS_DEL_LIBRO = 30;
        private const int BRUMAS_DE_LA_CORONA = 50;

        private void ParirLasBrumasDeLaMuerte()
        {
            int tipo = ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Jefes.BrumaDeLaMuerteProyectil>();
            int total = BRUMAS_DEL_LIBRO + BRUMAS_DE_LA_CORONA;
            for (int k = 0; k < total; k++)
            {
                float h1 = VFXCore.Hash01(NPC.whoAmI, k, 71);
                float h2 = VFXCore.Hash01(NPC.whoAmI, k, 73);
                float h3 = VFXCore.Hash01(NPC.whoAmI, k, 79);
                Vector2 off;
                float radio;
                if (k < BRUMAS_DEL_LIBRO)
                {
                    // EN EL LIBRO: repartidas por el área (raíz cuadrada → uniforme)
                    float ang = h1 * MathHelper.TwoPi;
                    float d = MathF.Sqrt(h2);
                    off = new Vector2(MathF.Cos(ang) * 30f, MathF.Sin(ang) * 46f) * d;
                    radio = 22f + 12f * h3;
                }
                else
                {
                    // EN LA CORONA: el anillo de los ojos (92 ± 7 px) y su halo
                    float ang = h1 * MathHelper.TwoPi;
                    float d = 0.45f + 0.55f * h2;
                    off = new Vector2(MathF.Cos(ang) * 112f, MathF.Sin(ang) * 112f * 0.80f) * d;
                    radio = 26f + 20f * h3;
                }
                float retraso = MathHelper.Clamp(36f * (1f - off.Length() / 112f), 0f, 36f);
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + off, Vector2.Zero,
                    tipo, 0, 0f, Main.myPlayer, 0f, retraso, (float)global::AethonModPrueba.Content.Projectiles.Jefes.BrumaDeLaMuerteProyectil.FASE_LLENANDO);
                if (idx >= 0 && idx < Main.maxProjectiles &&
                    Main.projectile[idx].ModProjectile is global::AethonModPrueba.Content.Projectiles.Jefes.BrumaDeLaMuerteProyectil bruma)
                {
                    bruma.DueñoJefe = NPC.whoAmI;
                    bruma.Presa = NPC.target;
                    bruma.Semilla = Main.rand.Next(1, 999999);
                    bruma.Desface = off;
                    bruma.Radio = radio;
                    Main.projectile[idx].netUpdate = true;
                }
            }
        }

        /// <summary>La muerte recoge las sombras de la página del dios (se
        /// enroscan y se apagan en 40 t). Solo el lado de la lógica da la orden;
        /// los proyectiles viajan solos.</summary>
        private void RecogerLasSombras()
        {
            try
            {
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active) continue;
                    if (p.ModProjectile is global::AethonModPrueba.Content.Projectiles.Jefes.SombraDeLaPaginaJefeProyectil sombra && sombra.DueñoJefe == NPC.whoAmI)
                        sombra.Recogerse();
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.RecogerSombras", exRegistro); }
        }

        /// <summary>v6.203 — LA MUERTE: cuánto del CUERPO ya quedó bajo la bruma
        /// (0: intacto · 1: sepultado). El libro se apaga mientras la nube crece.</summary>
        private float CubiertaDeBruma => Estado == EST_MUERTE ? Suave01((T - 6f) / 40f) : 0f;

        /// <summary>v6.203 — el FRENTE de bruma de la muerte: hasta dónde (px desde
        /// el centro) llegó la ola que apaga la corona (0 → 130, en 62 t).</summary>
        private float FrenteDeBruma => Suave01(T / 62f) * 130f;

        /// <summary>v6.203 — cuánto del ojo `i` ya se apagó bajo la bruma de la
        /// muerte (0: encendido · 1: sepultado): la ola avanza del centro afuera.</summary>
        private float ApagadoDelOjo(int i, float t)
            => Estado != EST_MUERTE ? 0f
                : MathHelper.Clamp((FrenteDeBruma - Vector2.Distance(PosicionDelOjo(i, t), NPC.Center)) / 18f + 0.5f, 0f, 1f);

        public override bool CheckDead()
        {
            // v6.203 — LA MUERTE DE VERDAD (la carta: «se queda con 1 de vida y
            //     no muere»). ANTES: la vida se plantaba en 1, el dios se hacía
            //     invulnerable y se devolvía false — PERO NADIE lo mandaba a
            //     EST_MUERTE (ese estado solo llegaba si la presa moría o
            //     desaparecía): con la presa viva quedaba clavado en 1 de vida
            //     para siempre. AHORA: el primer golpe mortal lo manda AL CINE
            //     (EST_MUERTE, reloj en 0, vida en 1, invulnerable); Muerte()
            //     lleva la cinemática de las brumas y a los 90 t lo mata de
            //     verdad (life = 0 + checkDead) — y EN el cine ya se deja morir.
            if (Estado == EST_MUERTE) return base.CheckDead();
            NPC.life = 1;
            NPC.active = true;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            NPC.ai[0] = EST_MUERTE;
            NPC.ai[1] = 0f;
            NPC.netUpdate = true;
            return false;
        }

        public override bool CheckActive() => false;   // el sello lo sostiene

        /// <summary>
        /// v6.244 — EL BOTÍN DEL DIOS (A5): la cima del despertar (120) se
        /// paga con Aethon Sellado, y su botín son LAS GEOMETRÍAS (Cubo,
        /// Icosaedro y Dodecaedro Solar), la mascota de luz PEQUEÑO
        /// RECUERDO DE AETHON y la montura ANDAR ESTELAR.
        /// Corre UNA vez, en la muerte por daño (OnKill no se llama si el
        /// dios se disolvió porque su presa cayó). Regla (v6.245, la letra
        /// del dueño: «todo el loot del jefe Aethon Sellado va a cada
        /// jugador, cada jugador recibe una copia independiente del loot»):
        /// cada jugador activo recibe SU copia de cada pieza, y solo lo que
        /// le falte (la regla de la casa de las bolsas — quien ya lleva su
        /// Cubo no recibe otro). La montura dejó de ser «una sola para el
        /// objetivo del dios» (regla de la v6.241 a la v6.244): ahora es
        /// una copia por jugador, como las demás.
        /// </summary>
        public override void OnKill()
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                if (_cayoLaPresa) return;   // la derrota no es una victoria
                int cubo = ModContent.ItemType<global::AethonModPrueba.Content.Weapons.Libreria.CuboSolar>();
                int icosaedro = ModContent.ItemType<global::AethonModPrueba.Content.Weapons.Libreria.IcosaedroSolar>();
                int dodecaedro = ModContent.ItemType<global::AethonModPrueba.Content.Weapons.Libreria.DodecaedroSolar>();
                int mascota = ModContent.ItemType<global::AethonModPrueba.Content.Items.Llamados.AethonMenor>();
                int montura = ModContent.ItemType<global::AethonModPrueba.Content.Mounts.AndarEstelar>();
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p == null || !p.active) continue;
                    EntregarSiFalta(p, cubo);
                    EntregarSiFalta(p, icosaedro);
                    EntregarSiFalta(p, dodecaedro);
                    EntregarSiFalta(p, mascota);
                    if (EntregarSiFalta(p, montura))
                        global::AethonModPrueba.Content.Systems.EcoRed.AnunciarAlPortador(p,
                            "Mods.AethonModPrueba.Items.AndarEstelar.Entregado", new Color(170, 110, 230));
                }
            }
            catch (Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.OnKill", exRegistro); }
        }

        /// <summary>Entrega UNA copia de «tipo» si el jugador no la lleva ya
        /// (la regla de la casa: «lo que falte»). Devuelve si la entregó.</summary>
        private bool EntregarSiFalta(Player p, int tipo)
        {
            if (tipo <= 0 || p == null) return false;
            if (global::AethonModPrueba.Content.Items.Bolsas.BolsaCategoria.Tiene(p, tipo)) return false;
            p.QuickSpawnItem(NPC.GetSource_Loot(), tipo, 1);
            return true;
        }

        // ════════════════════════════════════════════════════════════
        //  LA GEOMETRÍA DE LA CORONA (los once ojos alrededor)
        // ════════════════════════════════════════════════════════════
        /// <summary>La posición del ojo `i` de la corona (órbita viva:
        /// el anillo gira, respira y cada ojo tiene su vaivén).</summary>
        private Vector2 PosicionDelOjo(int i, float t)
        {
            float ang = t * 0.85f + i * (MathHelper.TwoPi / OJOS);
            // v6.201 — LA CORONA NACE: cada ojo sale del centro del libro
            // mientras el dios emerge (hasta su órbita completa)
            float nace = 0.20f + 0.80f * NacimientoDelOjo(i);
            // v6.237 — LAS DOS ÓRBITAS: junto al dios (92 px, la elipse de
            // siempre) o RODEANDO LA GEOMETRÍA (180 px, en círculo: fuera de
            // su circunradio de 123 px), con el paso fundido (OrbitaDeLosOjos)
            float orbita = OrbitaDeLosOjos;
            float radio = (orbita + 7f * MathF.Sin(t * 1.6f + i * 1.3f)) * nace;
            float aplasta = MathHelper.Lerp(0.78f, 1f, MathHelper.Clamp(
                (orbita - ORBITA_DE_LOS_OJOS) / (ORBITA_DE_LA_GEOMETRIA - ORBITA_DE_LOS_OJOS), 0f, 1f));
            return NPC.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * aplasta) * radio
                + new Vector2(0f, MathF.Sin(t * 1.2f + i) * 5f);
        }

        // ════════════════════════════════════════════════════════════
        //  EL DIBUJO DEL DIOS — v6.182: LA PROPORCIÓN DEL ARMA Y LOS
        //  ANILLOS RÚNICOS. (1) EL IRIS a LA ESCALA DEL ARMA
        //  (GrimorioHambriento.IRIS_ESC — el disco nacía a escala
        //  completa: 42 px sobre un libro de 47×64; el arma dibuja el
        //  SUYO a 0,2773 — AHORA el dios también). (2) EL HALO PLANO
        //  MUERE (la regla de la casa: nada de círculos planos — era un
        //  SoftGlow redondo estirado a 2,4×ESCALA): su lugar lo ocupa
        //  EL ANILLO RÚNICO SOLAR del propio dios (la letra: «y darle
        //  tambien un anillo runico solar al grimorio jefe»).
        //  (3) LA CORONA son EXACTAMENTE los minions a nivel máximo.
        // ════════════════════════════════════════════════════════════
        public override bool PreDraw(SpriteBatch sb, Vector2 screenPos, Color drawColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            // v6.201 — en los clientes la IA del NPC no corre: el telón que
            // viaja desde el servidor se apaga aquí, en el dibujo
            if (Main.netMode == NetmodeID.MultiplayerClient && _transicionT > 0) _transicionT--;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                // v6.241 — el objetivo queda acotado (NPC.target puede valer
                // 255, fuera de Main.player): fuera de rango el iris no mira a
                // nadie — la corona y el cuerpo ya comprueban presa != null
                Player presa = NPC.target >= 0 && NPC.target < Main.maxPlayers
                    ? Main.player[NPC.target] : null;

                // ══ EL ANILLO RÚNICO SOLAR DEL DIOS (la letra: «y darle
                //    también un anillo rúnico solar al grimorio jefe»):
                //    la elipse inclinada de los soles (LibreriaDeSigilos — el
                //    MISMO emisor del anillo de sol de la mejora 3 del
                //    escuadrón), al tamaño del dios, girando alrededor
                //    del libro — EL REEMPLAZO DEL HALO PLANO ══
                VFXCore.Begin();
                try
                {
                    // v6.183 — LOS ANILLOS SOLARES DE LA FASE (la letra:
                    // «que por cada fase obtenga un anillo runico solar»):
                    // UNO por FASE, cada uno a SU compás (el tercero es el
                    // azul estelar de los soles de la mejora 4) — y el
                    // GIRO VIVO del ataque: en el arranque se aceleran y
                    // ARDEN (la animación de la letra: «el hara que el
                    // anillo comience a girar»).
                    for (int i = 0; i < Fase; i++)
                    {
                        float rx = 58f + i * 16f;
                        bool arde = _anilloEstado > 0 || _anilloPersecucion > 0;
                        float latido = arde ? 1f + 0.22f * MathF.Sin(t * 11f + i * 2f) : 1f;
                        bool azul = i == 2;
                        LibreriaDeSigilos.AnilloRunico(NPC.Center, rx * latido, rx * 0.36f * latido,
                            -0.55f + i * 0.22f,
                            t * (0.24f + i * 0.06f)
                                + _anilloGiro * (i % 2 == 0 ? 1f : -0.72f),
                            8 - i, Math.Max(rx / 52f, 0.25f) * 1.55f, t, i * 3,
                            azul ? LibreriaDeSigilos.CuerpoAzul : LibreriaDeSigilos.CuerpoOro,
                            azul ? LibreriaDeSigilos.PuntaAzul : LibreriaDeSigilos.PuntaOro,
                            (arde ? 1f : 0.92f) * NPC.Opacity * (Estado == EST_MUERTE ? 1f - Suave01(T / 70f) : 1f)
                            * (1f - DefinitivoCubreAlDios));
                    }

                    // v6.189 — EL TELEGRAFO GIGANTE DE LA TRANSICIÓN (los
                    //    90 t del cruce del 66 %/33 %): el ANILLO CARMÍN
                    //    GRANDE que se hincha alrededor del dios mientras
                    //    _ojoArde cuenta atrás — determinista (Hash01 del
                    //    whoAmI, CERO dados en Draw — R5 de la casa)
                    if (_transicionT > 0)
                    {
                        float prog = 1f - _transicionT / 90f;   // 0 → 1 del telón
                        float latido = 1f + 0.30f * MathF.Sin(t * 13f);
                        float radio = MathHelper.Lerp(74f, 215f, prog);
                        int semilla = (int)(VFXCore.Hash01(NPC.whoAmI, 7, 11) * 8f);
                        LibreriaDeSigilos.AnilloRunico(NPC.Center,
                            radio * latido, radio * 0.38f * latido,
                            -0.55f, t * 0.55f, 10,
                            Math.Max(radio / 52f, 0.25f) * 1.6f, t, semilla,
                            LibreriaDeSigilos.CarminGigante, LibreriaDeSigilos.PuntaOro,
                            0.96f * NPC.Opacity);
                    }
                    VFXCore.FlushAdditive();
                }
                catch (System.Exception exAnillo)
                { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Anillo", exAnillo); }

                // v6.189 — …y LA ONDA que traga la arena (LibreriaDeOndas.Shock —
                //    el frente de choque de la casa; lote propio aditivo en
                //    coords de pantalla, como el lote de la corona)
                if (_transicionT > 0)
                {
                    float progOnda = 1f - _transicionT / 90f;
                    Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                        SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                        null, Main.GameViewMatrix.TransformationMatrix);
                    try
                    {
                        LibreriaDeOndas.Shock(Main.spriteBatch, NPC.Center - screenPos,
                            progOnda, 430f, LibreriaDeSigilos.CarminGigante, 0.95f,
                            NPC.whoAmI * 31 + 5, 12f);
                    }
                    finally { Main.spriteBatch.End(); }
                }

                // v6.201 — TODA la bruma del jefe nace aquí, DETRÁS de todo
                //    (el jefe sale de un cúmulo de bruma: la bruma queda a su
                //    espalda) y ANTES de la corona. El orden importa por el
                //    CONTRATO DEL LOTE: la bruma dibuja en lotes propios y
                //    sale con el lote del juego CERRADO; la corona abre su
                //    lote aditivo (necesita el lote cerrado a la entrada) y
                //    termina REABRIENDO el lote de vanilla para sus ojos; el
                //    cuerpo dibuja con sb.Draw sobre ese lote abierto. Si la
                //    bruma se pusiera entre la corona y el cuerpo, el cuerpo
                //    dibujaba con el lote cerrado («Draw was called, but
                //    Begin has not yet been called») y el jefe quedaba sin
                //    cuerpo — lo cazó el arnés de dibujo.
                DibujarLaBruma();
                // v6.201 — la corona abre SU lote aditivo con Begin directo:
                // necesita el lote del juego CERRADO a la entrada (si la
                // bruma lo dejó abierto, el Begin se duplicaba)
                VFXCore.CerrarLoteSiAbierto();
                // v6.234 — EL ATAQUE DEFINITIVO: la cámara, el reloj de los
                //    clientes y la figura. Mientras la figura vive, el dios se
                //    oculta detrás de ella («Aethon se oculta detrás del cubo»):
                //    ni corona ni cuerpo ni velo.
                DibujarElDefinitivo(screenPos);
                // v6.237 — EL DIOS SE FUNDE EN BRUMA Y LOS OJOS QUEDAN: la
                // corona se dibuja SIEMPRE («los ojos del jefe Aethon sellado
                // se quedan rodeando la geometria»); el cuerpo se apaga
                // fundido mientras la bruma lo cubre (DefinitivoCubreAlDios)
                // y la bruma del definitivo, encima, lo esconde.
                float cubierto = DefinitivoCubreAlDios;
                VFXCore.CerrarLoteSiAbierto();   // la corona abre SU lote: necesita el del juego cerrado
                DibujarLaCorona(sb, t, presa, screenPos);
                if (cubierto < 0.995f) DibujarElCuerpo(sb, t, presa, screenPos);
                // v6.201 — EL VELO DELANTERO: la bruma que tapa la falda del
                // libro mientras sale del cúmulo (encima del cuerpo; sale con
                // el lote cerrado y el reabierto de abajo lo devuelve al juego)
                if (cubierto <= 0.01f) DibujarElVeloDelCumulo();
                // v6.237 — LAS BRUMAS DEL DEFINITIVO: la ola del grito, el
                // dios que se funde, las figuras que nacen y mueren entre
                // brumas y el regreso del dios (un solo lote de masa)
                DibujarLaBrumaDelDefinitivo(t);
                // v6.250 — EL FINAL: la bruma que se traga al dios y se
                // contrae en un punto, las motas que traga el agujero y los
                // anillos del estallido (sale con el lote cerrado)
                DibujarElFinalDelDefinitivo(t);
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
            VFXCore.ReabrirLoteVanilla();
            return false;   // el dibujo es TODO nuestro
        }

        // ── LA CORONA DE LOS ONCE OJOS: los minions a nivel máximo ──
        private void DibujarLaCorona(SpriteBatch sb, float t, Player presa, Vector2 screenPos)
        {
            // ── LOS ANILLOS DE AGUJERO NEGRO (el lote aditivo del sello
            //    del minion — SU MISMO dibujado): el círculo mágico
            //    erosionado + el dorado de 8 girando + el violeta de 6
            //    contrarrotando ──
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                null, Main.GameViewMatrix.TransformationMatrix);
            try
            {
                for (int i = 0; i < OJOS; i++)
                {
                    bool habla = Estado == EST_PELEA && i == _ojoHablante && _ojoArde > 0;
                    float nac = NacimientoDelOjo(i) * (1f - ApagadoDelOjo(i, t)) * DefinitivoApagaLosOjos;   // v6.203: bajo la bruma de la muerte se apaga
                    if (nac <= 0.02f) continue;
                    Vector2 po = PosicionDelOjo(i, t) - screenPos;
                    float arde = habla ? 1f + 0.25f * MathF.Sin(t * 9f) : 0f;   // el hablante ARDE
                    float escOjo = EscalaDelOjo(i, t) * (habla ? 1.35f : 1f) * DefCargaDelOjo();
                    int seed = NPC.whoAmI * 13 + i * 7 + 3;
                    float r = ESCALA_MINION * 16f * (habla ? 1.25f : 1f);
                    float glyph = Math.Max(r / 52f, 0.25f) * 1.75f;
                    LibreriaDeOrbitas.SigiloErosionado(po, r, t, seed,
                        2.55f, 8, 0.06f, glyph, SelloOro * nac, SelloPunta * nac,
                        offset: 0, hashOff: 0, spikeAngle: -0.55f, spikeWindow: 0.45f);
                    float g1 = Math.Max(15f / 52f, 0.25f) * 1.15f;
                    LibreriaDeOrbitas.CirculoRunico(po, 15f * (1f + arde * 0.2f), t, 1f, 8, 0.10f,
                        LibreriaDeOrbitas.RunaDorada, LibreriaDeOrbitas.RunaDoradaTip, g1,
                        null, 0, 1, 0.95f * nac, 0.30f * nac);
                    float g2 = Math.Max(20f / 52f, 0.25f) * 1.15f;
                    LibreriaDeOrbitas.CirculoRunico(po, 20f * (1f + arde * 0.2f), t, 1f, 6, -0.075f,
                        LibreriaDeOrbitas.RunaVioleta, LibreriaDeOrbitas.RunaVioletaTip, g2,
                        null, 3, 1, 0.95f * nac, 0.26f * nac);
                }
            }
            finally { Main.spriteBatch.End(); }

            // ── LOS ANILLOS RÚNICOS DE SOL (el lote VFX de coords de
            //    mundo — las elipses inclinadas de la mejora 3 y 4) ──
            VFXCore.Begin();
            try
            {
                for (int i = 0; i < OJOS; i++)
                {
                    bool habla = Estado == EST_PELEA && i == _ojoHablante && _ojoArde > 0;
                    float nac = NacimientoDelOjo(i) * (1f - ApagadoDelOjo(i, t)) * DefinitivoApagaLosOjos;
                    if (nac <= 0.02f) continue;
                    Vector2 c = PosicionDelOjo(i, t);
                    float mult = habla ? 1.2f : 1f;
                    LibreriaDeSigilos.AnilloRunico(c, 25f * mult, 25f * 0.34f * mult, -0.55f,
                        t * 0.26f, 8, Math.Max(25f / 52f, 0.25f) * 1.45f,
                        t, 0, LibreriaDeSigilos.CuerpoOro, LibreriaDeSigilos.PuntaOro, 0.95f * nac);
                    LibreriaDeSigilos.AnilloRunico(c, 30f * mult, 30f * 0.41f * mult, 0.35f,
                        -t * 0.31f, 6, Math.Max(30f / 52f, 0.25f) * 1.45f,
                        t, 2, LibreriaDeSigilos.CuerpoAzul, LibreriaDeSigilos.PuntaAzul, 0.95f * nac);
                    // v6.234 — EL ATAQUE DEFINITIVO: los once rayos que crean el cubo
                    DibujarElRayoDelNacimiento(c);
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exAnilloSol)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.AnilloSol", exAnilloSol); }

            // ── LOS OJOS (el lote vanilla — reabierto): el sprite a la
            //    ESCALA DEL MINION, su parpadeo propio y SU IRIS clavado
            //    en la presa (la firma del escuadrón) ──
            VFXCore.ReabrirLoteVanilla();
            Texture2D ojoA = ModContent.Request<Texture2D>(
                "AethonModPrueba/Content/Projectiles/OjoEterno_Abierto").Value;
            Texture2D ojoM = ModContent.Request<Texture2D>(
                "AethonModPrueba/Content/Projectiles/OjoEterno_Medio").Value;
            Texture2D ojoC = ModContent.Request<Texture2D>(
                "AethonModPrueba/Content/Projectiles/OjoEterno_Cerrado").Value;
            Texture2D iris = ModContent.Request<Texture2D>(
                "AethonModPrueba/Content/Weapons/GrimorioHambriento_Iris").Value;
            for (int i = 0; i < OJOS; i++)
            {
                float nac = NacimientoDelOjo(i) * (1f - ApagadoDelOjo(i, t)) * DefinitivoApagaLosOjos;
                if (nac <= 0.02f) continue;
                Vector2 po = PosicionDelOjo(i, t) - screenPos;
                bool habla = Estado == EST_PELEA && i == _ojoHablante && _ojoArde > 0;
                float escOjo = EscalaDelOjo(i, t) * (habla ? 1.35f : 1f) * DefCargaDelOjo();

                // SU PARPADEO (cada ojo a su compás — la corona respira)
                int fase = ((int)(t * 60f) + i * 37) % 170;
                Texture2D texOjo = ojoA;
                if (DefinitivoAturdido) texOjo = ojoC;   // v6.234: aturdido, los ojos se cierran
                else if (fase > 156) texOjo = ojoC;
                else if (fase > 146) texOjo = ojoM;

                sb.Draw(texOjo, po, null,
                    Color.White * (NPC.Opacity * nac), 0f,
                    texOjo.Size() * 0.5f, escOjo, SpriteEffects.None, 0f);

                // EL IRIS DEL ESCUADRÓN: clavado en la presa — el viaje
                // por la almendra (±7,5 · ±2,5) a la ESCALA del minion
                if (texOjo == ojoA && presa != null && presa.active)
                {
                    // v6.234 — en el ataque definitivo los once ojos miran HACIA ABAJO
                    // v6.237 — mientras cargan un barrido, los ojos miran al
                    // centro de la geometría (de donde nace la Ira)
                    float ang = DefinitivoMiradaAbajo ? MathHelper.PiOver2
                        : DefinitivoOjosCargan ? (_mDefAncla - screenPos - po).ToRotation()
                        : (presa.Center - screenPos - po).ToRotation();
                    Vector2 mirada = new(MathF.Cos(ang) * 7.5f, MathF.Sin(ang) * 2.5f);
                    Vector2 posIris = po + (new Vector2(0.7f, 2.3f) + mirada) * escOjo;
                    sb.Draw(iris, posIris, null,
                        Color.White * (NPC.Opacity * nac), 0f,
                        iris.Size() * 0.5f, 0.41f * escOjo, SpriteEffects.None, 0f);
                }
            }
        }

        /// <summary>La escala viva del ojo `i`: la del MINION (0,375)
        /// con su micro-respiración — la hinchazón de la v6.180 murió.</summary>
        private float EscalaDelOjo(int i, float t)
            => ESCALA_MINION * (1f + 0.06f * MathF.Sin(t * 3.1f + i * 2.2f)) * NacimientoDelOjo(i);

        // ── EL CUERPO: el grimorio normal + su ojo a la ESCALA DEL ARMA ──
        private void DibujarElCuerpo(SpriteBatch sb, float t, Player presa, Vector2 screenPos)
        {
            // v6.201 — LA EMERGENCIA: mientras el dios es bruma, no hay libro
            float emer = Emergio;
            if (emer <= 0.01f) return;
            // v6.201 — el cuerpo dibuja con sb.Draw: NECCESITA el lote de
            //    vanilla abierto. La corona lo deja abierto, pero si uno de
            //    sus bloques interiores cayó al catch, lo deja cerrado; este
            //    guard es idempotente (no pisa un lote ya abierto).
            VFXCore.ReabrirLoteVanilla();
            Vector2 pos = NPC.Center - screenPos;
            // v6.203 — LA MUERTE: el libro se apaga bajo la bruma
            // v6.237 — bajo la bruma del definitivo el libro se apaga fundido
            float vivo = NPC.Opacity * (1f - CubiertaDeBruma) * (1f - DefinitivoCubreAlDios);

            // el vaivén del flotante (la firma del grimorio) + el
            // cabeceo hacia donde va
            float bob = MathF.Sin(t * 1.35f + NPC.whoAmI * 0.4f) * 5.5f;
            float tilt = NPC.rotation * 0.6f + 0.05f * MathF.Sin(t * 0.9f) + DefVaivenDelAturdido(t);
            Texture2D cuerpo = ModContent.Request<Texture2D>(
                "AethonModPrueba/Content/Weapons/GrimorioHambriento").Value;
            Vector2 destino = pos + new Vector2(0f, bob);
            if (emer < 1f)
            {
                // EL LIBRO SUBE del fondo del cúmulo, goteando tinta (tiembla
                // mientras sale: la fuerza se apaga al llegar)
                float fuerza = 1f - emer;
                destino += new Vector2(MathF.Sin(t * 41f) * 1.7f,
                    46f * fuerza + MathF.Cos(t * 37f) * 1.3f) * fuerza;
            }

            // LA RESPIRACIÓN (el libro vivo — la esencia del Menor) — y el
            // tamaño de la emergencia: nace pequeño y crece al salir
            float escVivo = ESCALA * (1f + 0.035f * MathF.Sin(t * 2.1f)) * (0.25f + 0.75f * emer);
            sb.Draw(cuerpo, destino, null,
                Color.White * vivo, tilt,
                cuerpo.Size() * 0.5f, escVivo, SpriteEffects.None, 0f);

            // ══ SU OJO (el del arma: el iris que MIRA + el párpado
            //    que parpadea + el iris rojo de la furia) ══
            // LA CASA DEL OJO en el sprite (OJO = 19.09, 22.45 de 36×49)
            Vector2 casaOjo = destino + new Vector2((19.09f - 18f), (22.45f - 24.5f)) * escVivo;
            // v6.182 — LA PROPORCIÓN DEL ARMA (la letra: «el iris es
            // demasiado grande»): el disco de 32 px nacía a ESCALA
            // COMPLETA (42 px de disco sobre un libro de 47×64); el ARMA
            // dibuja su iris a IRIS_ESC = 0,2773 (la caja de 174 px →
            // 8,87 px de juego en el sprite 36×49). AHORA el dios usa
            // LA MISMA proporción: 32 × 0,2773 × 1,30 ≈ 11,6 px — el
            // ojo del arma en el cuerpo del dios.
            // LA MIRADA: el iris se desliza hacia la presa (el
            // desplazamiento del arma — LA CAJA DEL SOCKET, sin inflar)
            Vector2 mira = Vector2.Zero;
            if (presa != null && presa.active)
            {
                mira = presa.Center - screenPos - casaOjo;
                if (mira.LengthSquared() > 1f) mira = Vector2.Normalize(mira) * 2.6f * escVivo;
            }
            // EL PARPADEO (el compás del Menor: late cada ~2 s)
            float alpha = 1f;
            _ojoParpadeo = (_ojoParpadeo + 1) % 130;
            if (_ojoParpadeo > 118) alpha = Math.Abs(_ojoParpadeo - 124) / 6f;
            // v6.201 — LA MIRADA DEL NACIMIENTO: el ojo del libro está
            //     CERRADO hasta que el dios ha salido del cúmulo
            float mirada = Mirada;

            Texture2D iris = ModContent.Request<Texture2D>(
                "AethonModPrueba/Content/Weapons/GrimorioHambriento_Iris").Value;
            float escIris = escVivo * Weapons.GrimorioHambriento.IRIS_ESC;
            if (mirada > 0.02f)
            {
                sb.Draw(iris, casaOjo + mira, null,
                    Color.White * (0.92f * alpha * mirada * vivo), 0f,
                    iris.Size() * 0.5f, escIris, SpriteEffects.None, 0f);
                // EL IRIS ROJO (la furia lo enciende — la marca del dios)
                if (Furia > 0.35f)
                    sb.Draw(ModContent.Request<Texture2D>(
                        "AethonModPrueba/Content/Weapons/GrimorioHambriento_IrisRojo").Value,
                        casaOjo + mira, null,
                        Color.White * (MathHelper.Clamp((Furia - 0.35f) * 1.4f, 0f, 0.85f) * alpha * mirada * vivo),
                        0f, iris.Size() * 0.5f, escIris, SpriteEffects.None, 0f);
            }
            // EL PÁRPADO (medio/cerrado en el parpadeo — la casa; y cerrado
            // del todo hasta LA MIRADA del nacimiento)
            if (mirada < 0.99f || alpha < 0.99f)
            {
                bool cerrado = mirada <= 0.5f || alpha < 0.45f;
                Texture2D tapa = ModContent.Request<Texture2D>(
                    cerrado ? "AethonModPrueba/Content/Weapons/GrimorioHambriento_Cerrado"
                            : "AethonModPrueba/Content/Weapons/GrimorioHambriento_Medio").Value;
                sb.Draw(tapa, destino, null,
                    Color.White * vivo, tilt,
                    tapa.Size() * 0.5f, escVivo, SpriteEffects.None, 0f);
            }
        }

        // ════════════════════════════════════════════════════════════
        //  v6.201 — EL CÚMULO DE BRUMA DEL NACIMIENTO (la carta: «aparece
        //  de un cumulo de bruma, la camara se centra en el cumulo de
        //  bruma y de ahi aparece el jefe»).
        //
        //  LOS CINCO TIEMPOS (T = el reloj del nacimiento, 0 → 300):
        //   0 → 70    SE JUNTA: 26 jirones caen de 300–540 px al montón.
        //  70 → 130   RESPIRA: el montón late, cerrado y denso.
        //  130 → 200  SE ABRE: los jirones del eje vertical huyen primero
        //              (el libro sale por ahí) y el resto se aparta.
        //  200 → 242  LA MIRADA: un anillo de tinta estalla hacia fuera.
        //  246 → 300  SE DESHACE: los últimos trapos se apagan.
        //
        //  LOS COLORES de la casa: el corazón NEGRO (la tinta), la masa
        //  violeta oscura y el aliento violáceo que garantiza la lectura.
        //
        //  EL CONTRATO DEL LOTE: UN lote de masa para TODO el cúmulo (los 26
        //  jirones + el corazón + el anillo) y UN lote aditivo para el
        //  aliento — dos aperturas por frame en vez de las 26 sueltas de
        //  antes. Sale con el lote del juego CERRADO (la corona abre el
        //  suyo justo después; el PreDraw reabre el de vanilla al final).
        // ════════════════════════════════════════════════════════════
        private const int JIRONES = 26;

        private void DibujarElCumulo()
        {
            if (Main.netMode == NetmodeID.Server) return;
            if (Estado != EST_NACER || T < 1f) return;
            float reloj = T;
            int semilla = NPC.whoAmI * 31 + 7;
            float tiempo = Main.GlobalTimeWrappedHourly;
            Vector2 c = NPC.Center - Main.screenPosition;

            // LAS ENVOLVENTES del montón
            float junta = Suave01(reloj / 70f);                                             // los jirones llegan
            float abre = Suave01((reloj - CineDeBruma.T_EMERGE) / 70f);                   // el cúmulo se abre
            float fin = MathHelper.Clamp((reloj - CineDeBruma.T_VUELTA) / 54f, 0f, 1f);  // el cúmulo muere
            float alfaMonton = MathHelper.Clamp(reloj / 36f, 0f, 1f) * (1f - fin);
            float anillo = MathHelper.Clamp((reloj - CineDeBruma.T_MIRADA) / 42f, 0f, 1f);
            float late = 1f + 0.05f * MathF.Sin(tiempo * 1.9f);

            VFXCore.CerrarLoteSiAbierto();
            try
            {
                EfectoDeBruma.BeginMass();

                // ── LOS JIRONES: cada uno cae al montón, respira y huye por su lado ──
                for (int k = 0; k < JIRONES; k++)
                {
                    float h1 = VFXCore.Hash01(semilla, k, 11);
                    float h2 = VFXCore.Hash01(semilla, k, 23);
                    float h3 = VFXCore.Hash01(semilla, k, 37);
                    float ang = h1 * MathHelper.TwoPi + tiempo * (0.05f + 0.06f * h2);
                    float lejos = 300f + 240f * h3;      // dónde nace el jirón
                    float cerca = 62f + 92f * h2;        // su sitio en el montón
                    // LA APERTURA: los jirones del eje vertical (x ≈ 0) huyen
                    // primero — el libro sale por el eje; los laterales aguantan
                    float eje = MathF.Abs(MathF.Cos(ang));
                    float huye = Suave01((abre - (1f - eje) * 0.45f) / 0.55f);
                    float radio = MathHelper.Lerp(MathHelper.Lerp(lejos, cerca, junta),
                        190f + 150f * h3, huye) * late;
                    Vector2 p = c + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.72f) * radio;
                    float tam = (46f + 34f * h2) * (0.7f + 0.3f * junta) * (1f - 0.35f * huye);
                    float alfa = alfaMonton * (1f - 0.60f * huye);
                    EfectoDeBruma.Cloud(p, tam, k % 3 == 0 ? LibreriaDeSombras.HumoVioleta : LibreriaDeSombras.HumoNegro,
                        semilla + k, tiempo, k % 3 == 0 ? 3 : 2, alpha: 0.62f * alfa);
                }

                // ── EL CORAZÓN: la masa densa que esconde al dios (se apaga al abrirse) ──
                float corazon = alfaMonton * (1f - abre);
                if (corazon > 0.02f)
                {
                    EfectoDeBruma.Cloud(c, (118f + 10f * MathF.Sin(tiempo * 1.6f)) * late, LibreriaDeSombras.HumoNegro,
                        semilla + 900, tiempo, 7, alpha: 0.72f * corazon);
                    EfectoDeBruma.Cloud(c + new Vector2(MathF.Sin(tiempo * 0.7f) * 14f, -12f), 84f, LibreriaDeSombras.HumoVioleta,
                        semilla + 901, tiempo * 0.85f, 5, alpha: 0.40f * corazon);
                }

                // ── EL ANILLO DE LA MIRADA: la tinta estalla hacia fuera ──
                if (anillo > 0f && anillo < 1f)
                {
                    float radioAnillo = MathHelper.Lerp(50f, 340f, Suave01(anillo));
                    for (int k = 0; k < 18; k++)
                    {
                        float ang = k * MathHelper.TwoPi / 18f + 0.17f;
                        float h = VFXCore.Hash01(semilla, k, 91);
                        EfectoDeBruma.Bocanilla(c + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.80f)
                            * radioAnillo * (0.9f + 0.2f * h), 30f + 22f * h,
                            k % 2 == 0 ? LibreriaDeSombras.HumoVioleta : LibreriaDeSombras.HumoNegro,
                            semilla + 600 + k, tiempo, alpha: 0.66f * (1f - anillo));
                    }
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Cumulo", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); }
                catch (System.Exception exRegistro)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Cumulo", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // ── EL ALIENTO VIOLÁCEO (el lote aditivo): la lectura del cúmulo
            //    en la oscuridad del mundo interior — puffs violáceos tenues
            //    que suben por el eje (el mismo truco de la bruma de la casa) ──
            if (alfaMonton <= 0.02f) return;
            VFXCore.Begin();
            try
            {
                Vector2 o = Main.screenPosition;
                for (int k = 0; k < 6; k++)
                {
                    float f0 = VFXCore.Hash01(semilla, k, 131);
                    float late2 = 0.7f + 0.3f * MathF.Sin(tiempo * (1.1f + f0) + k * 2.4f);
                    float radio = 70f + 50f * abre;
                    VFXCore.Quad(c + o + new Vector2(MathF.Sin(tiempo * 0.8f + k * 2.1f) * radio * 0.5f,
                        -radio * 0.35f * f0), LibreriaDeSombras.Violeta * (0.11f * alfaMonton * late2),
                        new Vector2(radio * 1.9f, radio * 1.5f));
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Cumulo", exRegistro); }
            finally { VFXCore.FlushAdditive(); }
        }

        /// <summary>v6.201 — EL VELO DELANTERO: la bruma que todavía tapa la
        /// falda del libro mientras sale (se dibuja ENCIMA del cuerpo: así el
        /// libro EMERGE del cúmulo en vez de aparecerle encima).</summary>
        private void DibujarElVeloDelCumulo()
        {
            if (Main.netMode == NetmodeID.Server) return;
            if (Estado != EST_NACER) return;
            if (T < CineDeBruma.T_EMERGE || T >= CineDeBruma.DURACION) return;
            float alfa = MathHelper.Clamp((T - CineDeBruma.T_EMERGE) / 30f, 0f, 1f)
                * (1f - MathHelper.Clamp((T - CineDeBruma.T_VUELTA) / 54f, 0f, 1f));
            if (alfa <= 0.02f) return;
            int semilla = NPC.whoAmI * 31 + 7;
            float tiempo = Main.GlobalTimeWrappedHourly;
            Vector2 c = NPC.Center - Main.screenPosition;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                EfectoDeBruma.BeginMass();
                for (int k = 0; k < 8; k++)
                {
                    float h1 = VFXCore.Hash01(semilla, k, 71);
                    float h2 = VFXCore.Hash01(semilla, k, 73);
                    float f = k / 7f;
                    Vector2 p = c + new Vector2((f - 0.5f) * 150f + MathF.Sin(tiempo * 0.9f + k) * 7f,
                        26f + 30f * h2 - MathF.Abs(f - 0.5f) * 40f);
                    EfectoDeBruma.Cloud(p, 40f + 22f * h1,
                        k % 3 == 0 ? LibreriaDeSombras.HumoVioleta : LibreriaDeSombras.HumoNegro,
                        semilla + 500 + k, tiempo, 2, alpha: 0.50f * alfa);
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Velo", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); }
                catch (System.Exception exRegistro)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Velo", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }
    }

    // ======================================================================
    //  IRASELLADOPROJECTILE — v6.180 — LA IRA DE UN SER EXTERIOR (la
    //  letra: «al llegar a 5 sombra de la pagina entra en fase 2 y hace
    //  el ataque de Ira de un ser exterior persiguiendo lentamente al
    //  jugador» + el segundo en la fase 3).
    //
    //  EL CINE: (1) LA CEREMONIA (~2,5 s): el ojo COLOSAL nace sobre el
    //  dios — se hincha, los once ojos de su corona convergen hacia él
    //  y el círculo se cierra mientras el cielo tiembla. (2) LA
    //  PERSIGUIÓN LENTA (~10 s): el ojo se suelta y PERSIGUE al jugador
    //  DESPACIO (velocidad de sonámbulo — se esquiva, pero no se
    //  abandona), escupiendo EL HAZ de su pupila: un rayo colosal que
// v6.193 (T6) — LA CLASE IraSelladoProjectile MURIÓ: el ojo colosal es
// AHORA el minion SirvienteDeOjoDelSello (la ceremonia y la persecución) y su
// sentencia es EL RAYO CONCENTRADO DEL DIOS — la letra: «si ataca con un
// ojo siempre debe ser un minion, si ataca con un rayo siempre debe ser
// un rayo concentrado».

    // ======================================================================
    //  v6.183 — RAYO SOLAR DEL SELLO (la letra: «el hara que el anillo
    //  comience a girar y lanzara rayos de energia»): el filamento de
    //  vértices de la casa (R1: CERO sprites de rayo) — una estocada
    //  radial de la rueda de la FASE 1, cola de filamento oro y núcleo
    //  blanco, chispa de GoldFlame a la cabeza.
    //
    //  GUARDADA SIN USO (A11, v6.245): el Motor Divino (v6.203) ya no crea
    //  este proyectil — la rueda de la fase 1 dispara con otras clases — pero
    //  la clase está completa y registrada. QUÉ HACE: un rayo hostil que vuela
    //  recto en la dirección con la que nace (no persigue, no choca con el
    //  terreno), vive 170 ticks (casi 3 segundos) y muere en los bordes del
    //  mundo; su dibujo es un filamento de oro con núcleo blanco y una chispa
    //  dorada en la cabeza. PARA QUÉ SIRVE: es la munición lista para «el
    //  anillo gira y lanza rayos» — una fase nueva solo tiene que crearlo
    //  desde un punto del anillo con la velocidad radial.
    // ======================================================================
    public class RayoSolarSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private static readonly Color Halo = new(255, 186, 84);
        private static readonly Color Nucleo = new(255, 246, 214);

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 170;   // R23 — LA VIDA CONTADA
            Projectile.netImportant = true;
        }

        public override void AI()
        {
            try
            {
                // EL VUELO RECTO de la rueda (la estocada radial) con su
                // chispa de oro (determinista en el draw — R22 en el filo)
                if (!Main.dedServ && Main.rand.NextBool(2))
                {
                    var d = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame,
                        new Vector2(0f, -0.3f), 140, new Color(255, 196, 90), 0.75f);
                    d.noGravity = true;
                }
                // los bordes del mundo se lo tragan
                if (Projectile.Center.X < 80f || Projectile.Center.X > (Main.maxTilesX - 5) * 16f ||
                    Projectile.Center.Y < 80f || Projectile.Center.Y > (Main.maxTilesY - 5) * 16f)
                    Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("RayoSolarSellado", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                // EL FILAMENTO: la cola del rayo (vértices, la casa) —
                // tres tramos rectos con la textura de ruido viajando
                float ang = Projectile.velocity.ToRotation();
                Vector2 screen = Main.screenPosition;
                Vector2 cabeza = Projectile.Center - screen;
                Vector2 cola = cabeza - Projectile.velocity.SafeNormalize(Vector2.UnitX)
                    * MathHelper.Clamp(Projectile.velocity.Length() * 3.2f, 42f, 96f);
                Vector2 medio = (cabeza + cola) * 0.5f
                    + new Vector2(0f, 3f * MathF.Sin(Main.GlobalTimeWrappedHourly * 14f + Projectile.whoAmI));
                Vector2[] pts = { cola, medio, cabeza };
                int seed = Projectile.whoAmI * 31;
                int flick = (int)(Main.GlobalTimeWrappedHourly * 60f) >> 1;
                Efectos.Cintas.Filamento(pts, 5.5f, Halo, Nucleo,
                    0.95f, AfiladoDeTormenta.Center, seed, flick,
                    suavizar: false, crackle: true);
                VFXCore.CerrarLoteSiAbierto();

                // LA CABEZA: la chispa que muerde el aire
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                try
                {
                    var glow = VFXCore.SoftGlow;
                    if (glow != null)
                        Main.spriteBatch.Draw(glow, cabeza, null,
                            new Color(255, 214, 120) * 0.85f, ang,
                            glow.Size() * 0.5f, new Vector2(1.05f, 0.62f),
                            SpriteEffects.None, 0f);
                }
                finally { Main.spriteBatch.End(); }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("RayoSolarSellado.Draw", exRegistro); }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  v6.183 — EL HAZ SOLAR CONCENTRADO (la letra: «cuando son 2
    //  anillos lanzaran energia concentrada… al ser 3 anillos lanzaran
    //  energia concentrada y al mismo tiempo perseguira al jugador»):
    //  UN HAZ POR ANILLO — anclado al PUNTO VIVO de su anillo (gira con
    //  él alrededor del dios), las TRES FUNDAS del Ira en ORO solar y
    //  el rastro lento de sentencia hacia la presa. En la fase 3 el
    //  dios CAZA mientras sus tres haces arden.
    //
    //  GUARDADA SIN USO (A11, v6.245): como el rayo, el Motor Divino ya no la
    //  crea, pero está completa. QUÉ HACE: un haz hostil anclado a un punto
    //  vivo de un anillo (ai[0] lleva al dios y ai[1] el número de anillo):
    //  el punto gira alrededor del dios a su propio compás, el haz apunta a
    //  la presa y la sigue DESPACIO (0,013 radianes por tick — se esquiva
    //  caminando, no corriendo), dura 200 ticks (algo más de 3 segundos), se
    //  enciende en 25 ticks y se apaga en los últimos 20; hace daño de línea
    //  (el 30 % del daño del proyectil) a quien esté a menos de 26 píxeles de
    //  su trayectoria, entre 30 y 780 píxeles del ancla. PARA QUÉ SIRVE: es el
    //  ataque de «dos anillos lanzan energía concentrada; con tres, la lanzan
    //  y además persigue» — la fase que quiera haces que bailen alrededor del
    //  dios solo tiene que crear uno por anillo con ai[1] = 0, 1 y 2.
    // ======================================================================
    public class HazSolarSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const float LARGO_HAZ = 780f;
        private const float ANCHO_LINEA = 26f;

        private NPC Dios => Projectile.ai[0] >= 0 && Projectile.ai[0] < Main.npc.Length
            ? Main.npc[(int)Projectile.ai[0]] : null;

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 200;   // R23 — LA VIDA CONTADA
            Projectile.netImportant = true;
            Projectile.Opacity = 0f;
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[2]++;
                NPC dios = Dios;
                if (dios == null || !dios.active) { Projectile.Kill(); return; }
                Player presa = Main.player[Projectile.owner < Main.maxPlayers
                    ? Projectile.owner : 0];
                if (presa == null || !presa.active || presa.dead) { Projectile.Kill(); return; }

                // EL NACER DEL HAZ (el prendido del anillo)
                Projectile.Opacity = Math.Min(1f, Projectile.ai[2] / 25f);

                // LA ANCLA VIVA: el PUNTO del anillo girando alrededor
                // del dios — cada anillo a SU compás, el haz nace de él
                int indice = (int)Projectile.ai[1] % 3;
                float giro = Main.GlobalTimeWrappedHourly * (0.55f + indice * 0.14f)
                    + indice * 2.1f;
                float radio = 58f + indice * 16f;
                Projectile.Center = dios.Center
                    + new Vector2(MathF.Cos(giro), MathF.Sin(giro) * 0.40f) * radio;

                // EL RASTRO LENTO: el haz sigue a la presa con lentitud
                // de sentencia (0,013 rad/t — la del Ira, la de siempre)
                float angActual = Projectile.localAI[0] == 0f
                    ? (presa.Center - Projectile.Center).ToRotation() : Projectile.localAI[0];
                float delta = MathHelper.WrapAngle(
                    (presa.Center - Projectile.Center).ToRotation() - angActual);
                angActual += MathHelper.Clamp(delta, -0.013f, 0.013f);
                Projectile.localAI[0] = angActual;

                // EL DAÑO DE LA LÍNEA (la línea bajo la pupila — el patrón
                // del Ira): proyección + perpendicular
                if (Main.netMode != NetmodeID.MultiplayerClient && Projectile.ai[2] > 25f)
                {
                    Vector2 dir = angActual.ToRotationVector2();
                    Vector2 rel = presa.Center - Projectile.Center;
                    float proyeccion = Vector2.Dot(rel, dir);
                    if (proyeccion > 30f && proyeccion < LARGO_HAZ)
                    {
                        Vector2 punto = Projectile.Center + dir * proyeccion;
                        if (presa.Center.DistanceSQ(punto) < ANCHO_LINEA * ANCHO_LINEA)
                            presa.Hurt(Terraria.DataStructures.PlayerDeathReason.ByProjectile(
                                presa.whoAmI, Projectile.whoAmI),
                                (int)(Projectile.damage * 0.30f), 0, false, false, -1, false);
                    }
                }

                // LAS CHISPAS DEL CONDUCTO (la firma de la casa)
                if (!Main.dedServ && Main.rand.NextBool(3))
                {
                    Vector2 dir = angActual.ToRotationVector2();
                    Vector2 chispa = Projectile.Center + dir * Main.rand.NextFloat(70f, LARGO_HAZ);
                    var d = Dust.NewDustPerfect(chispa, DustID.GoldFlame,
                        new Vector2(0f, -0.8f), 130, new Color(255, 196, 90), 0.9f);
                    d.noGravity = true;
                }

                // EL MORIR: los últimos 20 ticks se apaga
                if (Projectile.timeLeft < 20)
                    Projectile.Opacity = MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f);
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("HazSolarSellado", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                Vector2 pos = Projectile.Center - Main.screenPosition;
                float alfaH = Projectile.Opacity;
                Vector2 dir = Projectile.localAI[0].ToRotationVector2();
                var glow = VFXCore.SoftGlow;

                // LAS TRES FUNDAS (la técnica del Ira — EN ORO SOLAR):
                // la ancha, la media y el núcleo blanco
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                try
                {
                    for (int capa = 0; capa < 3; capa++)
                    {
                        float ancho = capa == 0 ? 42f : capa == 1 ? 24f : 11f;
                        Color c = capa == 0 ? new Color(214, 116, 36)
                            : capa == 1 ? new Color(255, 178, 78)
                            : new Color(255, 248, 220);
                        if (glow != null)
                        {
                            Vector2 a = pos + dir * 30f;
                            Vector2 b = pos + dir * LARGO_HAZ;
                            Vector2 centro = (a + b) * 0.5f;
                            float largoPx = Vector2.Distance(a, b);
                            Main.spriteBatch.Draw(glow, centro, null, c * (0.30f * alfaH),
                                Projectile.localAI[0], glow.Size() * 0.5f,
                                new Vector2(largoPx / glow.Width, ancho / glow.Height),
                                SpriteEffects.None, 0f);
                        }
                    }
                }
                finally { Main.spriteBatch.End(); }

                // LA BOCA DEL HAZ (la estrella que muerde el aire)
                VFXCore.CerrarLoteSiAbierto();
                Vector2 boca = pos + dir * 54f;
                VFXCore.Quad(boca, new Color(255, 240, 200) * (0.75f * alfaH),
                    new Vector2(32f, 32f), Projectile.localAI[0] + Main.GlobalTimeWrappedHourly);
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("HazSolarSellado.Draw", exRegistro); }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  LA BARRA DEL DIOS SELLADO (la de siempre — el dios cambió de
    //  tamaño, no de barra)
    // ======================================================================
    public class BarraAethonSellado : ModBossBar
    {
        public override bool? ModifyInfo(ref BigProgressBarInfo info,
            ref float life, ref float lifeMax, ref float scale, ref float dps)
        {
            if (info.npcIndexToAimAt < 0 || info.npcIndexToAimAt >= Main.maxNPCs)
                return false;
            NPC n = Main.npc[info.npcIndexToAimAt];
            if (n == null || !n.active || n.type != ModContent.NPCType<AethonSellado>())
                return false;
            // v6.252 — LA VISITA DEL JUEZ NO LLEVA BARRA: una aparición del
            // 1 % no es la pelea del pilar (viene, ajusticia y se disuelve).
            if (n.ModNPC is AethonSellado dios && dios.EnVisitaDelJuez)
                return false;
            return (bool?)null;
        }
    }
}
