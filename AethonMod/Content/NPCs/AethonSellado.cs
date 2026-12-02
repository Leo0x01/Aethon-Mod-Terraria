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
using AethonMod.Content.VFX;

namespace AethonMod.Content.NPCs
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

    public class AethonSellado : ModNPC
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
        // estelar) — el atuendo EXACTO de OjoEternoMinion.DrawElSello
        // con MejorasMax (la fuente de la verdad).
        private const float ESCALA_MINION = 0.375f;   // == OjoEternoMinion.ESCALA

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
        //     (AtaqueJefeProjectile — la lógica de OTRO jefe, con su
        //     estallido de textura extraña): el ataque del ojo es EL
        //     OJO MINION (OjoSelladoMinion — un minion NPC propio con
        //     su parpadeo completo y su iris) y la explosión de luz es
        //     LA CANÓNICA de la mascota (EstallidoSelladoProjectile —
        //     EstallidoLuzLib). TODO lo que el dios dispara es SUYO ═══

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
        private Vector2 _rumboElegido;        // el flanco vivo del vuelo
        private float _rumboTiempo;
        private AtaqueSellado _ataqueActual = AtaqueSellado.Ninguno;
        private FaseAtaque _faseAtaque = FaseAtaque.Recuperacion;
        private int _ataqueTimer;             // el reloj del tiempo actual
        private AtaqueSellado _ultimoAtaque = AtaqueSellado.Ninguno;
        private int _telegrafoTicks;          // el aviso que corre ahora
        private int _chispasLanzadas;         // la lluvia de 22, contada
        private int _ojoArde;                 // la cuenta atrás del ojo ardiendo
        private int _transicionT;             // los 90 t del cruce de fase
        private int _faseCoreoVista = 1;      // la fase coreográfica vista
        private int _ojoHablante;             // el ojo que dispara ahora
        private int _sombrasVivas;            // el rebaño de la página
        private int _tickRebaño;
        private bool _iraUno;                  // ¿ya lanzó la primera Ira?
        private bool _iraDos;                 // ¿y la segunda?
        private int _cadenas;                 // v6.191: los combos SEGUIDOS (la cadena doble)
        private int _ojoParpadeo;             // el compás del propio ojo
        private int _estallidoCuenta;          // v6.184 — el compás de la explosión canónica

        // ═══ v6.183 — LOS ANILLOS SOLARES DE LA FASE (la letra: «que
        //     por cada fase obtenga un anillo runico solar y que ataque
        //     con este anillo»): UN anillo por FASE — 1: LA RUEDA DE
        //     RAYOS · 2: LA ENERGÍA CONCENTRADA · 3: la concentrada +
        //     EL DIOS PERSIGUE a la presa unos segundos ═══
        private byte _anilloEstado;              // 0 quieto · 1 EL ARRANQUE (girando) · 2 la servida
        private int _anilloT;                    // el reloj del ataque
        private float _anilloGiro;               // el ángulo compartido — se ACelera girando
        private int _anilloPersecucion;          // F3: los ticks de la cacería

        // ═══ v6.189 — LOS PESOS DE LA COREOGRAFÍA (la letra: «se
        //     creativo con el proceso»): quince filas (UNA POR ATAQUE,
        //     el ORDEN del enum menos Ninguno) × las tres fases
        //     coreográficas. Fase 1 = el catecismo (los sellos mayores
        //     duermen: peso 0); fase 3 = el frenesí (las páginas
        //     arrancadas mandan). EL ESPEJO — tools/
        //     sim_coreografia_sellado_v6189.py — LEE esta tabla por
        //     regex y grita si alguien la toca ═══
        private static readonly float[,] PESOS = new float[,]
        {
            // 0  GiganteEsclava  — la esclava colosal que implota
            { 16f, 12f, 10f },
            // 1  EstrellaHija    — las hijas-estrella de la corona
            { 16f, 12f, 10f },
            // 2  TormentaSolar   — la tormenta que llueve del cielo
            { 14f, 12f, 10f },
            // 3  AnilloPruebas   — el cerco de diez sellos
            { 14f, 8f, 6f },
            // 4  Mirada          — el rayo del ojo del dios
            { 14f, 10f, 10f },
            // 5  LluviaChispas   — la lluvia de 22 dirigida por el dios
            { 12f, 10f, 8f },
            // 6  DimensionNegra  — la dimensión que se abre (F2+)
            { 0f, 10f, 10f },
            // 7  CometaEclipse   — los cometas del eclipse (F2+)
            { 0f, 12f, 12f },
            // 8  OchoSellado     — el ocho de los rayos (F2+)
            { 0f, 12f, 12f },
            // 9  SelloInvertido  — el sello que se invierte (F2+)
            { 0f, 10f, 12f },
            // 10 PaginaArrancada — las páginas que se re-anclan (F2+)
            { 0f, 12f, 14f },
            // 11 CoroDeLosOnce  — el coro de la corona (F2+)
            { 0f, 10f, 10f },
            // 12 RuedaSolar     — el anillo solar de la fase
            { 10f, 8f, 8f },
            // 13 LaPareja       — la pareja dorada/violeta
            { 12f, 8f, 6f },
            // 14 Teletransporte — la bruma del interior
            { 6f, 5f, 4f },
        };

        /// <summary>v6.189 — la probabilidad de ENCADENAR en la fase 3:
        /// tras la recuperación, PROB_COMBO engancha otro ataque con
        /// telegrafo corto (18 t) — el frenesí del grimorio.
        /// v6.191 (N10, la letra: «mas combos»): el combo YA NO es solo
        /// de la fase 3 — la fase 2 también encadena (0,45) y la fase 3
        /// sube a 0,75 con la CADENA DOBLE (dos combos seguidos, el
        /// tercero encadena a la mitad del telegrafo: el estilo Deidad
        /// sin nombre — ciclos fijos que NO dejan respirar).</summary>
        private const float PROB_COMBO = 0.75f;
        private const float PROB_COMBO_F2 = 0.45f;

        // ═══ v6.189 — LA ELECCIÓN (FUNCIÓN PURA — la MISMA lógica porta
        //     el espejo tools/sim_coreografia_sellado_v6189.py): pesos
        //     por fase, EXCLUYE el último ataque (nunca se repite),
        //     normaliza y tira el dado ═══
        public static AtaqueSellado ElegirAtaque(int fase, AtaqueSellado ultimo, float dado)
        {
            // Math.Clamp de enteros (MathHelper.Clamp de FNA solo tiene float → CS0266)
            int col = Math.Clamp(fase, 1, 3) - 1;   // fase 1/2/3 → col 0/1/2
            int filas = PESOS.GetLength(0);
            // EL DADO vive en [0,1): la tirada cae dentro de la mesa
            float tirada = MathHelper.Clamp(dado, 0f, 0.999999f);
            float total = 0f;
            for (int i = 1; i <= filas; i++)
                if ((AtaqueSellado)i != ultimo) total += PESOS[i - 1, col];
            // LA CERRADURA DE EMERGENCIA (mesa vacía — con la tabla de la
            // casa no ocurre, pero la función es PURA y debe ser total)
            if (total <= 0f)
            {
                for (int i = 1; i <= filas; i++)
                    if ((AtaqueSellado)i != ultimo && PESOS[i - 1, col] > 0f)
                        return (AtaqueSellado)i;
                return AtaqueSellado.GiganteEsclava;
            }
            tirada *= total;
            float acumulado = 0f;
            for (int i = 1; i <= filas; i++)
            {
                if ((AtaqueSellado)i == ultimo) continue;
                acumulado += PESOS[i - 1, col];
                if (tirada < acumulado) return (AtaqueSellado)i;
            }
            return AtaqueSellado.GiganteEsclava;   // la deriva del float
        }

        /// <summary>El aviso por fase coreográfica — v6.191 (N5): CUANTIZADO
        /// AL PULSO (1 pulso = 36 t = 0,6 s · PartituraSellado.TickPorPulso):
        /// 45/36/30 t → 36/36/18 t (1/1/½ pulso). El telegrafo honesto
        /// vive (≥ 0,3 s), y ahora el AVISO y el GOLPE de la percusión
        /// respiran juntos.</summary>
        private static int TelegrafoPorFase(int fase)
            => fase >= 3 ? 18 : 36;

        /// <summary>El aliento por fase — v6.191 (N5): al pulso (48/36/24 →
        /// 72/36/36 t = 2/1/1 pulsos: la fase 1 respira DOS pulsos porque
        /// la sección «El Sello Despierta» es quieta, brío 0,15).</summary>
        private static int RecuperacionPorFase(int fase)
            => fase >= 3 ? 36 : fase == 2 ? 36 : 72;

        /// <summary>La duración de la EJECUCIÓN por ataque (documentada
        /// en la tabla documental de la cabecera).</summary>
        private static int DuracionDelAtaque(AtaqueSellado a)
        {
            switch (a)
            {
                case AtaqueSellado.GiganteEsclava: return 75;
                case AtaqueSellado.EstrellaHija: return 75;
                case AtaqueSellado.TormentaSolar: return 100;
                case AtaqueSellado.AnilloPruebas: return 70;
                // v6.191 (N10): la Mirada ahora es EL RC2 — carga encuadrada
                // al golpe (180±72 t) + 360 t de láser + el cierre: el
                // ataque VIVE lo que vive la sentencia (755 t ≈ 12,6 s)
                case AtaqueSellado.Mirada: return 755;
                case AtaqueSellado.LluviaChispas: return 75;
                case AtaqueSellado.DimensionNegra: return 90;
                case AtaqueSellado.CometaEclipse: return 100;
                case AtaqueSellado.OchoSellado: return 85;
                case AtaqueSellado.SelloInvertido: return 70;
                case AtaqueSellado.PaginaArrancada: return 90;
                case AtaqueSellado.CoroDeLosOnce: return 140;
                case AtaqueSellado.RuedaSolar: return 105;   // arranque 60 + servida 42 + margen
                case AtaqueSellado.LaPareja: return 80;
                case AtaqueSellado.Teletransporte: return 30;
                default: return 30;
            }
        }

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
            NPC.lifeMax = 150_000;
            NPC.damage = 95;
            NPC.defense = 42;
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
            // sellado tiene SU música (AethonMod/Music/AethonSellado.ogg
            // — la convención de SubmundoGrimorio.cs y
            // OleadaHambreMusica.cs).
            Music = MusicLoader.GetMusicSlot(Mod, "Music/AethonSellado");
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry)
        {
            entry.Info.AddRange(new IBestiaryInfoElement[] {
                // v6.183 — EL GUARDIÁN DE LAS LLAVES (la letra: «hay
                // texto en crudo»): la clave pedida era «Bestario» y la
                // viva es «Bestiario» — un TIPÓGRAFO falló y el
                // bestiario pintaba la clave entera. La casa ya lo
                // vigila: tools/audit_claves_codigo_v6183.py.
                new FlavorTextBestiaryInfoElement("Mods.AethonMod.NPCs.AethonSellado.Bestiario"),
            });
        }

        public override bool? CanBeHitByProjectile(Projectile projectile)
            => Estado == EST_MUERTE ? false : base.CanBeHitByProjectile(projectile);
        public override bool? CanBeHitByItem(Player player, Item item)
            => Estado == EST_MUERTE ? false : base.CanBeHitByItem(player, item);

        // ════════════════════════════════════════════════════════════
        //  LA INVOCACIÓN (el pilar la llama — solo el interior)
        // ════════════════════════════════════════════════════════════
        public static bool Invocar(Player player)
        {
            // SOLO EL INTERIOR (la letra: «solo aparece en el mundo
            // interior a travez del pilar»)
            if (!Systems.SubmundoGrimorio.Activo) return false;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == ModContent.NPCType<AethonSellado>())
                {
                    Main.NewText(Language.GetTextValue("Mods.AethonMod.PilarInterior.YaDespierto"),
                        new Color(185, 110, 250));
                    return false;
                }
            }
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
                Player presa = Main.player[NPC.target];
                if (presa == null || !presa.active || presa.dead)
                {
                    // sin presa: el sello se cierra y el libro se disuelve
                    NPC.ai[0] = EST_MUERTE; NPC.ai[1] = 0;
                    return;
                }

                if (Estado == EST_NACER) { Nacer(presa); return; }

                // ════════════════════════════════════════════════════
                //  EST_PELEA — LA BATALLA DE LAS SOMBRAS
                // ═══════════════════════════════════════════════════
                Pelear(presa);
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // ── EL NACIMIENTO: la bruma exhala al libro y la PRIMERA sombra ──
        private void Nacer(Player presa)
        {
            NPC.velocity *= 0.90f;
            NPC.dontTakeDamage = T < 40f;
            if (T == 1f && !Main.dedServ)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.55f), NPC.Center);
                for (int k = 0; k < 26; k++)
                    SombrasLib.Bruma(NPC.Center + new Vector2(
                        Main.rand.NextFloat(-60f, 60f), Main.rand.NextFloat(-70f, 40f)),
                        42f, 0.75f, Main.GlobalTimeWrappedHourly, k);
            }
            if (T == 70f)
            {
                // LA PRIMERA SOMBRA (la letra: «que saque 1 sombra de la
                // pagina para iniciar la batalla»)
                SoltarSombra(presa);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.30f), NPC.Center);
                    NPC.netUpdate = true;
                }
                NPC.ai[0] = EST_PELEA; NPC.ai[1] = 0;
                NPC.dontTakeDamage = false;
            }
        }

        // ═══ v6.191 (N5) — EL RELOJ MUSICAL: la coreografía respira con la
        //     banda. El IL de Main.UpdateAudio (2026.09.3.1,
        //     scripts/reloj_musical_v6191.py) lo verificó: curMusic =
        //     newMusic y AudioTracks[i].Play() ocurren EN EL MISMO TICK —
        //     el primer tick en que Main.curMusic == NUESTRO slot ES el
        //     tick 0 de la pista. En servidor dedicado UpdateAudio no
        //     corre (return dedServ): el reloj nace con el dios ═══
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

        // ── LA PELEA: los tres actos + el rebaño + las fases ──
        private void Pelear(Player presa)
        {
            // v6.191 (N10, la letra: «en cada fase una IA mejor») — LA
            // RAPIDEZ VIVE CON LA MÚSICA: el brío de la sección
            // (PartituraSellado: 0,15 el despertar · 1,00 el clímax)
            // empuja el vuelo del dios — en el clímax musical el libro
            // vuela AL MÁXIMO, aunque la vida todavía no haya quebrado.
            float brio = PartituraSellado.BrioEn(RelojCoreo);
            float rapidez = (7.4f + Fase * 1.4f) * (0.82f + 0.35f * brio);

            // ── EL REBAÑO DE SOMBRAS (la furia manda) ──
            if (++_tickRebaño >= 60)
            {
                _tickRebaño = 0;
                ContarRebaño();
                if (_sombrasVivas < SombrasMeta && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    SoltarSombra(presa);
                    ContarRebaño();
                }
            }

            // ── LAS FASES (5 sombras → la Ira · 10 → la segunda) ──
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                if (!_iraUno && SombrasMeta >= 5)
                {
                    _iraUno = true;
                    LanzarLaIra(presa, 0);
                }
                if (!_iraDos && SombrasMeta >= 10)
                {
                    _iraDos = true;
                    LanzarLaIra(presa, 1);
                }
            }

            // ── v6.183 — EL ATAQUE DE LOS ANILLOS SOLARES (la letra):
            //     el compás cuenta, el anillo SE ARRANCA girando y sirve
            //     SU animación según la fase — pisa los actos cuando vive
            //     (la cacería de los TRES anillos persigue de verdad) ──
            MoverElAnillo(presa);

            // ── v6.189 — EL FSM DE LA COREOGRAFÍA (la letra: «regenera
            //     la coreografia… usando ahora todo el arcenal que tiene
            //     el grimorio…»): los TRES actos giratorios MURIERON —
            //     ahora cada ataque se ELIGE (PESOS por fase), se AVISA
            //     (telegrafo), se EJECUTA y se RECUPERA. La fase
            //     coreográfica mide la VIDA, no las sombras: el ciclo de
            //     vida (iras, rebaño, muerte) queda INTACTO ──
            if (_ojoArde > 0) _ojoArde--;   // el arder decae (la transición lo reescribe)

            int faseCoreo = NPC.life * 100 > 66 * NPC.lifeMax ? 1
                : NPC.life * 100 > 33 * NPC.lifeMax ? 2 : 3;

            if (_transicionT > 0)
            {
                // ══ LA TRANSICIÓN DE FASE (el cruce del 66 %/33 % de la
                //     vida): 90 t de inviolabilidad + EL TELEGRAFO
                //     GIGANTE (el anillo carmín grande + la onda de
                //     PreDraw) + el rugido Sellado_Fase. NADA de chat: el
                //     cine del dios habla solo (la casa lo manda así) ══
                _transicionT--;
                _ojoArde = _transicionT;      // la cuenta atrás del dibujo
                NPC.dontTakeDamage = true;
                NPC.velocity *= 0.90f;        // el dios SE PLANTA
                if (_transicionT == 0)
                {
                    _faseCoreoVista = faseCoreo;
                    NPC.dontTakeDamage = false;
                    NPC.netUpdate = true;
                    // el telón cae: un compás de silencio (12 t) y el FSM
                    // renace ENFURECIDO con el arsenal de la fase nueva
                    _faseAtaque = FaseAtaque.Recuperacion;
                    _ataqueTimer = RecuperacionPorFase(faseCoreo) - 12;
                }
            }
            else if (faseCoreo > _faseCoreoVista)
            {
                // EL CRUCE: la vida quebró el 66 %/33 % — se arranca el cine
                _transicionT = 90;
                _ojoArde = 90;
                _ataqueActual = AtaqueSellado.Ninguno;   // el telón traga el ataque en curso
                _faseAtaque = FaseAtaque.Recuperacion;
                _ataqueTimer = 0;
                if (!Main.dedServ)
                    Terraria.Audio.SoundEngine.PlaySound(
                        new Terraria.Audio.SoundStyle(
                            "AethonMod/Content/Sounds/Sellado_Fase")
                        { Volume = 0.9f, MaxInstances = 1 }, NPC.Center);
            }
            else
            {
                switch (_faseAtaque)
                {
                    // ══ EL AVISO — el libro SE PLANTA y anuncia: el
                    //    telegrafo honesto (≥ 0,5 s) con SU cuerno ══
                    case FaseAtaque.Telegrafiado:
                    {
                        NPC.velocity *= 0.90f;
                        if (++_ataqueTimer >= _telegrafoTicks)
                        {
                            _faseAtaque = FaseAtaque.Ejecucion;
                            _ataqueTimer = 0;
                            _chispasLanzadas = 0;
                        }
                        break;
                    }

                    // ══ EL ATAQUE VIVE — el dios flanquea a media marcha
                    //    mientras el arsenal del grimorio trabaja ══
                    case FaseAtaque.Ejecucion:
                    {
                        MoverElFlanco(presa, rapidez, 0.62f);
                        EjecutarElAtaque(presa, faseCoreo);
                        if (++_ataqueTimer >= DuracionDelAtaque(_ataqueActual))
                        {
                            _faseAtaque = FaseAtaque.Recuperacion;
                            _ataqueTimer = 0;
                        }
                        break;
                    }

                    // ══ EL ALIENTO — el dios recobra el compás, ELIGE y
                    //    encadena si la fase 3 lo pide ══
                    default:
                    {
                        MoverElFlanco(presa, rapidez, 0.45f);
                        if (++_ataqueTimer >= RecuperacionPorFase(faseCoreo))
                        {
                            // v6.191 (N10) — EL COMBO POR FASES (la letra:
                            // «mas combos»): F2 también encadena (0,45) y
                            // F3 encadena MÁS (0,75) y con CADENA DOBLE (el
                            // segundo combo seguido entra a ½ telegrafo —
                            // el estilo Deidad sin nombre: ciclos que no
                            // dejan respirar).
                            bool combo = (faseCoreo >= 3 && Main.rand.NextFloat() < PROB_COMBO)
                                      || (faseCoreo == 2 && Main.rand.NextFloat() < PROB_COMBO_F2);
                            if (faseCoreo >= 3 && _cadenas >= 2)
                            {
                                combo = false;      // la cadena doble MUERE a los dos
                                _cadenas = 0;
                            }
                            else if (combo) _cadenas++;
                            else _cadenas = 0;
                            if (_ataqueActual != AtaqueSellado.Ninguno)
                                _ultimoAtaque = _ataqueActual;   // NUNCA repite el último
                            _ataqueActual = ElegirAtaque(faseCoreo, _ultimoAtaque,
                                Main.rand.NextFloat());
                            _faseAtaque = FaseAtaque.Telegrafiado;
                            _ataqueTimer = 0;
                            _telegrafoTicks = combo ? (faseCoreo >= 3 && _cadenas >= 2 ? 9 : 18)
                                : TelegrafoPorFase(faseCoreo);
                            // v6.191 (N5) — EL IMPACTO EN LA MÚSICA: el fin
                            // del telegrafo se ENCUADRA al golpe de percusión
                            // más cercano si cae a ≤ ½ pulso; si el próximo
                            // golpe está lejos (el silencio entre frases), se
                            // encuadra al PULSO — el impacto SIEMPRE cae en
                            // la rejilla de la música, nunca entre dos.
                            int reloj = RelojCoreo + _telegrafoTicks;
                            if (PartituraSellado.BrioEn(RelojCoreo) > 0f)
                            {
                                int golpe = PartituraSellado.ProximoGolpe(reloj);
                                int d = golpe - reloj;
                                int alPulso = (PartituraSellado.TickPorPulso - reloj % PartituraSellado.TickPorPulso) % PartituraSellado.TickPorPulso;
                                _telegrafoTicks += 0 <= d && d <= 18 ? d : alPulso;
                            }
                            LanzarElAviso(_telegrafoTicks);
                        }
                        break;
                    }
                }
            }

            // EL CABECEO Y LA MIRA (la esencia del grimorio): el libro
            // se inclina hacia donde va y su ojo SIGUE a la presa.
            NPC.rotation = NPC.velocity.X * 0.010f;
            NPC.netUpdate = _ataqueTimer % 30 == 0;
        }

        // ── v6.191 (N10) — EL RAYO DEL OJO: parte UN OJO-MINION de la
        //    corona (ES un minion: OjoSelladoMinion con su parpadeo y su
        //    iris — la letra: «usa a un ojo en vez de un minion» ya no:
        //    el ojo ES el minion) y ese ojo dispara EL RAYO CONCENTRADO
        //    2 REAL (RayoConcentradoDelDiosProjectile: el shader, la
        //    corona, los soles, el cono — no una línea) ──
        private void LanzarElRayoDelOjo(Player presa)
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;

                _ojoHablante = (_ojoHablante + 1) % OJOS;
                Vector2 cuna = PosicionDelOjo(_ojoHablante, Main.GlobalTimeWrappedHourly);

                // EL OJO NACE (un minion de verdad — el soldado de la mirada)
                int tipoMinion = ModContent.NPCType<OjoSelladoMinion>();
                NPC ojo = null;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n != null && n.active && n.type == tipoMinion) { ojo = n; break; }
                }
                if (ojo == null)
                {
                    int idx = NPC.NewNPC(NPC.GetSource_FromAI(),
                        (int)cuna.X, (int)cuna.Y, tipoMinion,
                        0, NPC.whoAmI, 0f, 0f, NPC.target);
                    if (idx >= 0 && idx < Main.maxNPCs)
                    {
                        ojo = Main.npc[idx];
                        ojo.target = NPC.target;
                        ojo.netUpdate = true;
                    }
                }
                if (ojo == null) return;   // el mundo está lleno: no hay rayo

                // EL RAYO CONCENTRADO DEL DIOS — el RC2 real, hostil, y su
                // encendido ENCUADRADO AL GOLPE de la percusión
                Projectiles.Jefes.RayoConcentradoDelDiosProjectile.Spawn(
                    NPC, ojo, ojo.Center, (int)(NPC.damage * 1.30f), RelojCoreo);

                _ojoArde = Math.Max(_ojoArde, 180);   // el ojo ARDE mientras vive la sentencia
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // ── LA PAREJA DORADA/VIOLETA ×3 — PROPIA DEL DIOS (la letra:
        //    «son logicas separadas, si no separas sus logicas entonces
        //    sus ataques lo golpean a el mismo»: la pareja vieja era el
        //    proyectil VANILLA 931 con EL JUGADOR de dueño — un ataque
        //    "amigo" nacido del jefe se volvía contra el dios mismo.
        //    AHORA: ParejaSelladoProjectile — HOSTIL, de la casa) ──
        private void DispararLaPareja(Player presa)
        {
            try
            {
                Vector2 rumbo = (presa.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                int dano = (int)(NPC.damage * 0.40f);
                int tipo = ModContent.ProjectileType
                    <Projectiles.Jefes.ParejaSelladoProjectile>();
                for (int k = -1; k <= 1; k++)
                {
                    Vector2 vel = rumbo.RotatedBy(0.26f * k) * 12.5f;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center,
                        vel.RotatedBy(-0.26f), tipo, dano, 2f, NPC.target, 0f);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center,
                        vel.RotatedBy(0.26f), tipo, dano, 2f, NPC.target, 1f);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.12f), NPC.Center);
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // ── EL CORO: un ojo de la corona NACE MINION DE VERDAD (la
        //    letra: «cuando haga un ataque en donde use un ojo, este ojo
        //    debe ser un minion con su animacion completa de parpadeo
        //    y el iris») — el ojo saltarín de la corona se desprende y
        //    CAZA por su cuenta (máximo CUATRO vivos) ──
        private void DispararUnOjo(Player presa)
        {
            try
            {
                _ojoHablante = (_ojoHablante + 1) % OJOS;

                // EL TECHO DEL REBAÑO: máximo CUATRO ojos-minion vivos
                int tipoMinion = ModContent.NPCType<OjoSelladoMinion>();
                int vivos = 0;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n != null && n.active && n.type == tipoMinion) vivos++;
                }
                if (vivos >= 4) return;

                Vector2 cuna = PosicionDelOjo(_ojoHablante, Main.GlobalTimeWrappedHourly);
                int idx = NPC.NewNPC(NPC.GetSource_FromAI(),
                    (int)cuna.X, (int)cuna.Y, tipoMinion,
                    0, NPC.whoAmI, 0f, 0f, NPC.target);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    // LA HERENCIA DEL DIOS: la presa actual es SU presa
                    Main.npc[idx].target = NPC.target;
                    Main.npc[idx].netUpdate = true;
                }
                Terraria.Audio.SoundEngine.PlaySound(
                    SoundID.Item122.WithPitchOffset(0.30f), cuna);
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // ── v6.184 — LA EXPLOSIÓN DE LUZ CANÓNICA (la letra: «la
        //    explosion de luz real que debes usar es la explosion de
        //    luz de la mascota de luz Pequeño Recuerdo de Aethon… solo
        //    debes escalar su tamaño»): el ojo hablante DETONA sobre la
        //    presa el estallido DE LA MASCOTA a escala de dios — la
        //    recogida de 6 agujas es el AVISO, el espectáculo es la
        //    receta exacta de la casa (EstallidoLuzLib) ──
        private void LanzarElEstallido(Player presa)
        {
            try
            {
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    presa.Center, Vector2.Zero,
                    ModContent.ProjectileType
                        <Projectiles.Jefes.EstallidoSelladoProjectile>(),
                    (int)(NPC.damage * 0.60f), 0f, NPC.target);
                if (idx >= 0) Main.projectile[idx].timeLeft = 165;   // R23
                Terraria.Audio.SoundEngine.PlaySound(
                    SoundID.Item122.WithPitchOffset(-0.15f), NPC.Center);
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // ── EL TELETRANSPORTE EN BRUMA (la llegada del interior) ──
        private void TeletransporteEnBruma(Player presa)
        {
            try
            {
                if (!Main.dedServ)
                {
                    // el libro SE EXHALA donde estaba…
                    for (int k = 0; k < 18; k++)
                        SombrasLib.Bruma(NPC.Center + new Vector2(
                            Main.rand.NextFloat(-30f, 30f), Main.rand.NextFloat(-40f, 30f)),
                            36f, 0.8f, Main.GlobalTimeWrappedHourly, k * 3);
                }
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 destino = presa.Center + ang.ToRotationVector2() * Main.rand.NextFloat(320f, 480f);
                destino.X = MathHelper.Clamp(destino.X, 160f, (Main.maxTilesX - 10) * 16f);
                destino.Y = MathHelper.Clamp(destino.Y, 160f, (Main.maxTilesY - 10) * 16f);
                NPC.Center = destino;
                NPC.velocity = Vector2.Zero;
                NPC.netUpdate = true;
                if (!Main.dedServ)
                {
                    // …y REAPARECE envuelto en otra nube
                    for (int k = 0; k < 18; k++)
                        SombrasLib.Bruma(NPC.Center + new Vector2(
                            Main.rand.NextFloat(-30f, 30f), Main.rand.NextFloat(-40f, 30f)),
                            36f, 0.8f, Main.GlobalTimeWrappedHourly + 0.5f, k * 5);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.42f), NPC.Center);
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // ════════════════════════════════════════════════════════════
        //  v6.189 — EL FSM DEL ARSENAL (la letra: «usando ahora todo el
        //  arcenal que tiene el grimorio»): cada ataque llama al Spawn
        //  del CONTRATO del arsenal (SelladoArsenalProjectiles — la
        //  fracción × npc.damage que firma la tabla documental) y los
        //  sonidos puntuales suenan AQUÍ, al lanzar (la casa: nunca
        //  desde Draw).
        // ════════════════════════════════════════════════════════════

        // ── EL FLANCO VIVO (el vuelo de dos tiempos del acto viejo, al
        //    servicio del FSM): el libro MIRA a dónde va y LUEGO va ──
        private void MoverElFlanco(Player presa, float rapidez, float marcha)
        {
            _rumboTiempo--;
            if (_rumboTiempo <= 0)
            {
                // PRIMERO MIRA: elige un flanco nuevo de la presa
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                _rumboElegido = presa.Center + ang.ToRotationVector2() * Main.rand.NextFloat(210f, 330f);
                _rumboTiempo = 50 + Main.rand.Next(30);
            }
            // DESPUÉS VA (con el vaivén del flotante)
            Vector2 dir = _rumboElegido - NPC.Center;
            if (dir.LengthSquared() > 40f * 40f)
                NPC.velocity = Vector2.Lerp(NPC.velocity,
                    dir.SafeNormalize(Vector2.UnitX) * (rapidez * marcha), 0.08f);
            else NPC.velocity *= 0.92f;
        }

        // ── EL AVISO (el telegrafo honesto): suena el cuerno del sello
        //    y nace el TelegrafoSelladoProjectile del arsenal (el
        //    estilo por ataque le dice al jugador QUÉ viene) ──
        private void LanzarElAviso(int ticks)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            try
            {
                if (!Main.dedServ)
                    Terraria.Audio.SoundEngine.PlaySound(
                        new Terraria.Audio.SoundStyle(
                            "AethonMod/Content/Sounds/Sellado_Telegrafo")
                        { Volume = 0.8f, MaxInstances = 2 }, NPC.Center);
                Projectiles.Jefes.TelegrafoSelladoProjectile.Spawn(
                    NPC, NPC.Center, ticks, EstiloDelAviso(_ataqueActual));
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.Aviso", exRegistro); }
        }

        /// <summary>La familia del aviso (estilo por ataque: el
        /// telegrafo pinta el LINAJE del ataque que viene).</summary>
        private static int EstiloDelAviso(AtaqueSellado a) => a switch
        {
            AtaqueSellado.Mirada or AtaqueSellado.OchoSellado => 1,        // rayo
            AtaqueSellado.TormentaSolar or AtaqueSellado.CometaEclipse
                or AtaqueSellado.LluviaChispas => 2,                       // lluvia del cielo
            AtaqueSellado.DimensionNegra or AtaqueSellado.SelloInvertido
                or AtaqueSellado.AnilloPruebas => 3,                       // sello y zona
            AtaqueSellado.RuedaSolar or AtaqueSellado.CoroDeLosOnce => 4,  // la corona gira
            _ => 0,                                                        // estocada directa
        };

        // ── LA EJECUCIÓN POR ATAQUE (t = los ticks vivos de la
        //    ejecución; la duración de cada uno está en la tabla de la
        //    cabecera — documentada por ataque, como manda la casa) ──
        private void EjecutarElAtaque(Player presa, int faseCoreo)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            try
            {
                int t = _ataqueTimer;
                switch (_ataqueActual)
                {
                    // ══ LA GIGANTE ESCLAVA (0,55): implota al nacer (el
                    //    sonido suena al lanzar); F3 desata la segunda
                    //    por el flanco opuesto ══
                    case AtaqueSellado.GiganteEsclava:
                    {
                        if (t == 0) LanzarLaGigante(presa, 0);
                        if (faseCoreo >= 3 && t == 36) LanzarLaGigante(presa, 1);
                        break;
                    }

                    // ══ LAS HIJAS-ESTRELLA (0,45): nacen de la CORONA —
                    //    cada una de un ojo distinto (el pesebre del
                    //    arsenal), una cada 12 t ══
                    case AtaqueSellado.EstrellaHija:
                    {
                        if (t % 12 == 0)
                        {
                            int n = t / 12;
                            int total = faseCoreo >= 3 ? 5 : faseCoreo == 2 ? 4 : 3;
                            if (n < total)
                            {
                                Vector2 cuna = PosicionDelOjo(
                                    (_ojoHablante + n) % OJOS, Main.GlobalTimeWrappedHourly);
                                Projectiles.Jefes.EstrellaHijaSelladaProjectile.Spawn(
                                    NPC, cuna, NPC.damage * 0.45f);
                            }
                        }
                        break;
                    }

                    // ══ LA TORMENTA SOLAR (0,42): llueve del CIELO sobre
                    //    la presa — una estocada cada 6 t, esquivable por
                    //    el aviso ══
                    case AtaqueSellado.TormentaSolar:
                    {
                        if (t % 6 == 0)
                        {
                            int n = t / 6;
                            if (n < (faseCoreo >= 3 ? 14 : 10))
                            {
                                Vector2 origen = presa.Center + new Vector2(
                                    Main.rand.NextFloat(-430f, 430f), -370f);
                                Projectiles.Jefes.TormentaSolarSelladoProjectile.Spawn(
                                    NPC, origen, NPC.damage * 0.42f);
                            }
                        }
                        break;
                    }

                    // ══ EL ANILLO DE PRUEBAS (0,40): diez sellos CIERRAN
                    //    el cerco alrededor de la presa, cada 2 t ══
                    case AtaqueSellado.AnilloPruebas:
                    {
                        if (t % 2 == 0 && t / 2 < 10)
                        {
                            float ang = (t / 2) * (MathHelper.TwoPi / 10f)
                                + _anilloGiro * 0.10f;
                            Vector2 origen = presa.Center + ang.ToRotationVector2() * 200f;
                            Projectiles.Jefes.AnilloPruebasSelladoProjectile.Spawn(
                                NPC, origen, NPC.damage * 0.40f);
                        }
                        break;
                    }

                    // ══ v6.191 (N10) — LA MIRADA ES EL RAYO CONCENTRADO 2
                    //    DE VERDAD (la letra: «usa a un ojo en vez de un
                    //    minion y e intenta lanzar un rayo pero solo lanza
                    //    una linea, en esa animacion de ataque lo que debe
                    //    lanzar es el rayo concentrado 2»): el ataque
                    //    PARTE UN OJO-MINION de la corona (OjoSelladoMinion
                    //    — ES un minion, con su parpadeo y su iris) y ESE
                    //    ojo dispara RayoConcentradoDelDiosProjectile — el
                    //    RC2 real: su shader de plasma, su corona rúnica que
                    //    encoge con la carga, sus soles rúnicos
                    //    implosionando, su cono de colisión y su temblor.
                    //    La línea de 26 px MUERE. La carga se encuadra al
                    //    GOLPE de la percusión (el dios dispara con la
                    //    música — Spawn lo cuantiza). F2: el segundo ojo a
                    //    los 72 t (2 pulsos). F3: TRES ojos (72/144 t) ══
                    case AtaqueSellado.Mirada:
                    {
                        if (t == 0) LanzarElRayoDelOjo(presa);
                        if (faseCoreo >= 2 && t == 72) LanzarElRayoDelOjo(presa);
                        if (faseCoreo >= 3 && t == 144) LanzarElRayoDelOjo(presa);
                        break;
                    }

                    // ══ LA LLUVIA DE CHISPAS (0,32 — NUEVO): el dios
                    //    DIRIGE la lluvia — 22 chispas escalonadas (una
                    //    cada 3 t) desde el cielo de la arena ══
                    case AtaqueSellado.LluviaChispas:
                    {
                        if (t % 3 == 0 && _chispasLanzadas < 22)
                        {
                            Vector2 origen = presa.Center + new Vector2(
                                Main.rand.NextFloat(-460f, 460f), -390f);
                            Projectiles.Jefes.ChispaSelladaProjectile.Spawn(
                                NPC, origen, NPC.damage * 0.32f);
                            _chispasLanzadas++;
                        }
                        break;
                    }

                    // ══ LA DIMENSIÓN NEGRA (0,50): se ABRE bajo la presa
                    //    (F3: la segunda a los 40 t — el mundo interior
                    //    asoma) ══
                    case AtaqueSellado.DimensionNegra:
                    {
                        if (t == 0)
                            Projectiles.Jefes.DimensionNegraSelladaProjectile.Spawn(
                                NPC, presa.Center, NPC.damage * 0.50f);
                        if (faseCoreo >= 3 && t == 40)
                            Projectiles.Jefes.DimensionNegraSelladaProjectile.Spawn(
                                NPC, presa.Center + new Vector2(260f, 0f),
                                NPC.damage * 0.50f);
                        break;
                    }

                    // ══ LOS COMETAS DEL ECLIPSE (0,55): caen en diagonal
                    //    desde lo alto, uno cada 12 t ══
                    case AtaqueSellado.CometaEclipse:
                    {
                        if (t % 12 == 0)
                        {
                            int n = t / 12;
                            if (n < (faseCoreo >= 3 ? 7 : 5))
                            {
                                Vector2 origen = presa.Center + new Vector2(
                                    Main.rand.NextFloat(-560f, 560f), -470f);
                                Projectiles.Jefes.CometaEclipseSelladoProjectile.Spawn(
                                    NPC, origen, NPC.damage * 0.55f);
                            }
                        }
                        break;
                    }

                    // ══ EL OCHO SELLADO (0,42): ocho sellos en ROSA
                    //    alrededor del dios (el ocho de la infinidad),
                    //    cada 4 t — la andanada arranca con su rayo ══
                    case AtaqueSellado.OchoSellado:
                    {
                        if (t % 4 == 0)
                        {
                            int n = t / 4;
                            if (n < 8)
                            {
                                float ang = n * (MathHelper.TwoPi / 8f) + _anilloGiro;
                                Vector2 origen = NPC.Center + ang.ToRotationVector2() * 130f;
                                Projectiles.Jefes.OchoSelladoProjectile.Spawn(
                                    NPC, origen, NPC.damage * 0.42f);
                            }
                            if (n == 0)
                            {
                                _ojoArde = Math.Max(_ojoArde, 30);
                                if (!Main.dedServ)
                                    Terraria.Audio.SoundEngine.PlaySound(
                                        new Terraria.Audio.SoundStyle(
                                            "AethonMod/Content/Sounds/Sellado_Rayo")
                                        { Volume = 0.85f, MaxInstances = 2 }, NPC.Center);
                            }
                        }
                        break;
                    }

                    // ══ EL SELLO INVERTIDO (0,45): se dibuja BAJO la
                    //    presa y se invierte (el castigo tardío —
                    //    esquivable por el aviso); F3: el segundo ══
                    case AtaqueSellado.SelloInvertido:
                    {
                        if (t == 0)
                            Projectiles.Jefes.SelloInvertidoSelladoProjectile.Spawn(
                                NPC, presa.Center, NPC.damage * 0.45f);
                        if (faseCoreo >= 3 && t == 36)
                            Projectiles.Jefes.SelloInvertidoSelladoProjectile.Spawn(
                                NPC, presa.Center + new Vector2(-260f, 0f),
                                NPC.damage * 0.45f);
                        break;
                    }

                    // ══ LAS PÁGINAS ARRANCADAS (0,50): salen del libro y
                    //    SE RE-ANCLAN — el latigazo suena al lanzar
                    //    (desde el NPC, nunca desde Draw), cada 24 t ══
                    case AtaqueSellado.PaginaArrancada:
                    {
                        if (t % 24 == 0)
                        {
                            int n = t / 24;
                            if (n < (faseCoreo >= 3 ? 3 : 2))
                            {
                                Projectiles.Jefes.PaginaArrancadaSelladaProjectile.Spawn(
                                    NPC, NPC.Center, NPC.damage * 0.50f);
                                if (!Main.dedServ)
                                    Terraria.Audio.SoundEngine.PlaySound(
                                        new Terraria.Audio.SoundStyle(
                                            "AethonMod/Content/Sounds/Sellado_Latigazo")
                                        { Volume = 0.8f, MaxInstances = 2 }, NPC.Center);
                            }
                        }
                        break;
                    }

                    // ══ EL CORO DE LOS ONCE (existente v6.180/v6.184): el
                    //    libro canta — los ojos se hinchan (DispararUnOjo)
                    //    y a la TERCERA andanada el ojo hablante DETONA la
                    //    luz canónica (LanzarElEstallido) ══
                    case AtaqueSellado.CoroDeLosOnce:
                    {
                        if (t % 45 == 0)
                        {
                            // el coro canta a DOS voces (F3: TRES)
                            int voces = faseCoreo >= 3 ? 3 : 2;
                            for (int v = 0; v < voces; v++)
                                DispararUnOjo(presa);
                            _ojoArde = Math.Max(_ojoArde, 50);   // el hablante ARDE
                            if (++_estallidoCuenta >= 3)
                            {
                                _estallidoCuenta = 0;
                                LanzarElEstallido(presa);
                            }
                        }
                        break;
                    }

                    // ══ LA RUEDA SOLAR (existente v6.183): no se lanza
                    //    aquí — MoverElAnillo VEE el FSM (RuedaSolar en
                    //    Ejecución) y arranca EL GIRO; la ejecución dura
                    //    105 t = arranque 60 + servida 42 + margen ══
                    case AtaqueSellado.RuedaSolar:
                        break;

                    // ══ LA PAREJA DORADA/VIOLETA (existente): tres
                    //    andanadas del ESCUPIR del libro (el método toca
                    //    SU sonido de siempre) ══
                    case AtaqueSellado.LaPareja:
                    {
                        if (t == 0 || t == 25 || t == 50)
                            DispararLaPareja(presa);
                        break;
                    }

                    // ══ EL TELETRANSPORTE EN BRUMA (existente): el libro
                    //    se exhala y reaparece en otro flanco ══
                    case AtaqueSellado.Teletransporte:
                    {
                        if (t == 0)
                            TeletransporteEnBruma(presa);
                        break;
                    }
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.Coreografia", exRegistro); }
        }

        // ── LA GIGANTE ESCLAVA (0,55): implota al nacer — el sonido de
        //    la implosión suena desde el NPC al lanzar el Spawn ──
        private void LanzarLaGigante(Player presa, int flanco)
        {
            Vector2 rumbo = (presa.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
            Vector2 origen = NPC.Center
                + rumbo.RotatedBy(flanco == 0 ? 0.35f : -0.35f) * 120f;
            Projectiles.Jefes.GiganteEsclavaSelladaProjectile.Spawn(
                NPC, origen, NPC.damage * 0.55f);
            if (!Main.dedServ)
                Terraria.Audio.SoundEngine.PlaySound(
                    new Terraria.Audio.SoundStyle(
                        "AethonMod/Content/Sounds/Sellado_Implosion")
                    { Volume = 0.85f, MaxInstances = 2 }, NPC.Center);
        }

        // ── LAS SOMBRAS DE LA PÁGINA (el rebaño hostil) ──
        private void SoltarSombra(Player presa)
        {
            try
            {
                int idxS = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    NPC.Center, Vector2.Zero,
                    ModContent.ProjectileType
                        <global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile>(),
                    (int)(NPC.damage * 0.55f), 3f, NPC.target, presa.whoAmI + 1);
                if (idxS >= 0)
                {
                    // el dios manda: la sombra persigue a SU presa
                    Main.projectile[idxS].friendly = false;
                    Main.projectile[idxS].hostile = true;
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        private void ContarRebaño()
        {
            try
            {
                int tipo = ModContent.ProjectileType
                    <global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile>();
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
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // ── LAS IRAS DE UN SER EXTERIOR (las fases 2 y 3) ──
        private void LanzarLaIra(Player presa, int numero)
        {
            try
            {
                // v6.191 (N10) — LA IRA TAMBIÉN ES EL RAYO DE VERDAD: el ojo
                // colosal que ceremoniaba y perseguía (IraSelladoProjectile)
                // sigue VIVO (la ceremonia es el CINE de la fase), pero su
                // sentencia ahora la firma EL RAYO CONCENTRADO DEL DIOS —
                // el RC2 real disparado por un ojo-minion, encuadrado al
                // golpe de la percusión. La letra: «lo que debe lanzar es
                // el rayo concentrado 2».
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    NPC.Center, Vector2.Zero,
                    ModContent.ProjectileType<IraSelladoProjectile>(),
                    (int)(NPC.damage * 0.85f), 0f, presa.whoAmI,
                    NPC.whoAmI, numero);
                if (idx >= 0) Main.projectile[idx].timeLeft = 900;
                LanzarElRayoDelOjo(presa);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.7f), NPC.Center);
                Main.NewText(Language.GetTextValue(
                    "Mods.AethonMod.PilarInterior.IraSellado" + (numero + 1)),
                    new Color(226, 96, 88));
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
        }

        // ── v6.183 — EL ATAQUE DE LOS ANILLOS SOLARES: el compás, EL
        //    ARRANQUE (el anillo comieza a girar y se acelera — la
        //    letra) y la servida por fase ──
        private void MoverElAnillo(Player presa)
        {
            try
            {
                // LA CACERÍA DE LOS TRES ANILLOS (la letra: «al mismo
                // tiempo perseguira al jugador unos segundos»): mientras
                // vive, el dios CAZA — pisa los actos, los haces encima.
                if (_anilloPersecucion > 0)
                {
                    _anilloPersecucion--;
                    Vector2 caza = presa.Center - NPC.Center;
                    if (caza.LengthSquared() > 70f * 70f)
                        NPC.velocity = Vector2.Lerp(NPC.velocity,
                            caza.SafeNormalize(Vector2.UnitX) * 5.6f, 0.10f);
                    else NPC.velocity *= 0.93f;
                    if (!Main.dedServ && _anilloPersecucion % 9 == 0)
                    {
                        var d = Dust.NewDustPerfect(NPC.Center + new Vector2(
                            Main.rand.NextFloat(-26f, 26f), Main.rand.NextFloat(-30f, 26f)),
                            DustID.GoldFlame, new Vector2(0f, -0.4f), 150,
                            new Color(255, 196, 90), 0.9f);
                        d.noGravity = true;
                    }
                }
                switch (_anilloEstado)
                {
                    case 0:   // v6.189 — EL COMPÁS MANDA EL FSM (la tarea:
                              // «en MoverElAnillo engancha la RuedaSolar
                              // al FSM»): el anillo SOLO arranca cuando la
                              // coreografía lo ELIGE — RuedaSolar en
                              // Ejecución y en su PRIMER tick (para no
                              // relanzarlo al final de la servida). El
                              // cooldown propio MURIÓ: el FSM ya nunca
                              // repite el ataque
                        if (_ataqueActual != AtaqueSellado.RuedaSolar
                            || _faseAtaque != FaseAtaque.Ejecucion
                            || _ataqueTimer > 1) return;
                        _anilloEstado = 1; _anilloT = 0;
                        if (!Main.dedServ)
                            Terraria.Audio.SoundEngine.PlaySound(
                                SoundID.Item122.WithPitchOffset(-0.40f), NPC.Center);
                        return;

                    case 1:   // EL ARRANQUE: el anillo comieza a girar —
                              // y SE ACelera (la animación de la letra)
                        _anilloT++;
                        _anilloGiro += 0.030f + _anilloT * _anilloT * 0.000042f;
                        NPC.velocity *= 0.92f;
                        if (_anilloT == 60)
                        {
                            ServirElAnillo(presa);
                            _anilloEstado = 2; _anilloT = 0;
                        }
                        return;

                    default:  // LA SERVIDA: los anillos siguen ardiendo
                        _anilloT++;
                        _anilloGiro += 0.085f;
                        if (_anilloT > 42)
                        {
                            _anilloEstado = 0;
                            // v6.189 — el cooldown propio MURIÓ: el FSM
                            // (que nunca repite) es el nuevo compás
                        }
                        return;
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.Anillo", exRegistro); }
        }

        /// <summary>v6.183 — LA SERVIDA DEL ANILLO por fase: F1 LA RUEDA
        /// DE RAYOS · F2/F3 LA ENERGÍA CONCENTRADA (un haz POR anillo) ·
        /// F3 además LA CACERÍA del dios.</summary>
        private void ServirElAnillo(Player presa)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            try
            {
                if (Fase >= 2)
                {
                    // LA ENERGÍA CONCENTRADA — un haz POR anillo (la
                    // letra: «cuando son 2 anillos lanzaran energia
                    // concentrada»): las TRES FUNDAS en ORO solar,
                    // ancladas al punto vivo de cada anillo.
                    for (int a = 0; a < Fase; a++)
                    {
                        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                            NPC.Center, Vector2.Zero,
                            ModContent.ProjectileType<HazSolarSelladoProjectile>(),
                            (int)(NPC.damage * 0.55f), 0f, NPC.target, NPC.whoAmI, a);
                        if (idx >= 0) Main.projectile[idx].timeLeft = 200;   // R23: la vida contada
                    }
                    if (Fase >= 3)
                    {
                        // LA CACERÍA: el dios PERSIGUE unos segundos (la
                        // letra: «al mismo tiempo perseguira al jugador»)
                        _anilloPersecucion = 240;
                        Terraria.Audio.SoundEngine.PlaySound(
                            SoundID.Roar.WithPitchOffset(-0.18f), NPC.Center);
                    }
                    else
                        Terraria.Audio.SoundEngine.PlaySound(
                            SoundID.Item122.WithPitchOffset(-0.55f), NPC.Center);
                }
                else
                {
                    // LA RUEDA DE RAYOS: el anillo gira y lanza RAYOS DE
                    // ENERGÍA (la letra) — diez filamentos radiales que
                    // cabalgan el giro vivo del anillo.
                    int rayos = 10;
                    for (int r = 0; r < rayos; r++)
                    {
                        float ang = _anilloGiro * 3f + r * (MathHelper.TwoPi / rayos);
                        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                            NPC.Center, ang.ToRotationVector2() * 11.5f,
                            ModContent.ProjectileType<RayoSolarSelladoProjectile>(),
                            (int)(NPC.damage * 0.42f), 2f, NPC.target, ang);
                        if (idx >= 0) Main.projectile[idx].timeLeft = 170;   // R23
                    }
                    Terraria.Audio.SoundEngine.PlaySound(
                        SoundID.Item122.WithPitchOffset(0.25f), NPC.Center);
                }
                NPC.netUpdate = true;
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.Anillo", exRegistro); }
        }

        // ── LA MUERTE (la última página: los ojos se cierran y el
        //    libro se disuelve en bruma) ──
        private void Muerte()
        {
            NPC.velocity *= 0.90f;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            if (!Main.dedServ && T % 6f == 0f)
                SombrasLib.Bruma(NPC.Center + new Vector2(
                    Main.rand.NextFloat(-40f, 40f), Main.rand.NextFloat(-50f, 30f)),
                    34f, 0.9f - T / 90f, Main.GlobalTimeWrappedHourly, (int)T);
            if (T == 8f && !Main.dedServ)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.8f), NPC.Center);
            if (T >= 74f)
            {
                // LA IRA SE APAGA CON SU DIOS (nada queda persiguiendo)
                int tipoIra = ModContent.ProjectileType<IraSelladoProjectile>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p != null && p.active && p.type == tipoIra) p.Kill();
                }
                NPC.life = 0;
                NPC.checkDead();
            }
        }

        public override bool CheckDead()
        {
            // el EST_MUERTE es el CINE: la vida cae a 0 solo al final
            if (Estado != EST_MUERTE && NPC.life <= 0)
            {
                NPC.life = 1;
                NPC.ai[0] = EST_MUERTE;
                NPC.ai[1] = 0;
                NPC.netUpdate = true;
                return false;   // SU muerte original NUNCA arranca: primero el cine
            }
            if (Estado == EST_MUERTE) return base.CheckDead();
            return base.CheckDead();
        }

        public override bool CheckActive() => false;   // el sello lo sostiene

        // ════════════════════════════════════════════════════════════
        //  LA GEOMETRÍA DE LA CORONA (los once ojos alrededor)
        // ════════════════════════════════════════════════════════════
        /// <summary>La posición del ojo `i` de la corona (órbita viva:
        /// el anillo gira, respira y cada ojo tiene su vaivén).</summary>
        private Vector2 PosicionDelOjo(int i, float t)
        {
            float ang = t * 0.85f + i * (MathHelper.TwoPi / OJOS);
            float radio = 92f + 7f * MathF.Sin(t * 1.6f + i * 1.3f);
            return NPC.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.78f) * radio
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
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                Player presa = Main.player[NPC.target];

                // ══ EL ANILLO RÚNICO SOLAR DEL DIOS (la letra: «y darle
                //    también un anillo rúnico solar al grimorio jefe»):
                //    la elipse inclinada de los soles (SigiloLib — el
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
                        SigiloLib.AnilloRunico(NPC.Center, rx * latido, rx * 0.36f * latido,
                            -0.55f + i * 0.22f,
                            t * (0.24f + i * 0.06f)
                                + _anilloGiro * (i % 2 == 0 ? 1f : -0.72f),
                            8 - i, Math.Max(rx / 52f, 0.25f) * 1.55f, t, i * 3,
                            azul ? SigiloLib.CuerpoAzul : SigiloLib.CuerpoOro,
                            azul ? SigiloLib.PuntaAzul : SigiloLib.PuntaOro,
                            (arde ? 1f : 0.92f) * NPC.Opacity);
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
                        SigiloLib.AnilloRunico(NPC.Center,
                            radio * latido, radio * 0.38f * latido,
                            -0.55f, t * 0.55f, 10,
                            Math.Max(radio / 52f, 0.25f) * 1.6f, t, semilla,
                            SigiloLib.CarminGigante, SigiloLib.PuntaOro,
                            0.96f * NPC.Opacity);
                    }
                    VFXCore.FlushAdditive();
                }
                catch (System.Exception exAnillo)
                { VFXCore.CerrarLoteSiAbierto(); global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.Anillo", exAnillo); }

                // v6.189 — …y LA ONDA que traga la arena (OndaLib.Shock —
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
                        OndaLib.Shock(Main.spriteBatch, NPC.Center - screenPos,
                            progOnda, 430f, SigiloLib.CarminGigante, 0.95f,
                            NPC.whoAmI * 31 + 5, 12f);
                    }
                    finally { Main.spriteBatch.End(); }
                }

                DibujarLaCorona(sb, t, presa, screenPos);
                DibujarElCuerpo(sb, t, presa, screenPos);
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado", exRegistro); }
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
                    Vector2 po = PosicionDelOjo(i, t) - screenPos;
                    float arde = habla ? 1f + 0.25f * MathF.Sin(t * 9f) : 0f;   // el hablante ARDE
                    float escOjo = EscalaDelOjo(i, t) * (habla ? 1.35f : 1f);
                    int seed = NPC.whoAmI * 13 + i * 7 + 3;
                    float r = ESCALA_MINION * 16f * (habla ? 1.25f : 1f);
                    float glyph = Math.Max(r / 52f, 0.25f) * 1.75f;
                    OrbitaLib.SigiloErosionado(po, r, t, seed,
                        2.55f, 8, 0.06f, glyph, SelloOro, SelloPunta,
                        offset: 0, hashOff: 0, spikeAngle: -0.55f, spikeWindow: 0.45f);
                    float g1 = Math.Max(15f / 52f, 0.25f) * 1.15f;
                    OrbitaLib.CirculoRunico(po, 15f * (1f + arde * 0.2f), t, 1f, 8, 0.10f,
                        OrbitaLib.RunaDorada, OrbitaLib.RunaDoradaTip, g1,
                        null, 0, 1, 0.95f, 0.30f);
                    float g2 = Math.Max(20f / 52f, 0.25f) * 1.15f;
                    OrbitaLib.CirculoRunico(po, 20f * (1f + arde * 0.2f), t, 1f, 6, -0.075f,
                        OrbitaLib.RunaVioleta, OrbitaLib.RunaVioletaTip, g2,
                        null, 3, 1, 0.95f, 0.26f);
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
                    Vector2 c = PosicionDelOjo(i, t);
                    float mult = habla ? 1.2f : 1f;
                    SigiloLib.AnilloRunico(c, 25f * mult, 25f * 0.34f * mult, -0.55f,
                        t * 0.26f, 8, Math.Max(25f / 52f, 0.25f) * 1.45f,
                        t, 0, SigiloLib.CuerpoOro, SigiloLib.PuntaOro, 0.95f);
                    SigiloLib.AnilloRunico(c, 30f * mult, 30f * 0.41f * mult, 0.35f,
                        -t * 0.31f, 6, Math.Max(30f / 52f, 0.25f) * 1.45f,
                        t, 2, SigiloLib.CuerpoAzul, SigiloLib.PuntaAzul, 0.95f);
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exAnilloSol)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.AnilloSol", exAnilloSol); }

            // ── LOS OJOS (el lote vanilla — reabierto): el sprite a la
            //    ESCALA DEL MINION, su parpadeo propio y SU IRIS clavado
            //    en la presa (la firma del escuadrón) ──
            VFXCore.ReabrirLoteVanilla();
            Texture2D ojoA = ModContent.Request<Texture2D>(
                "AethonMod/Content/Projectiles/OjoEterno_Abierto").Value;
            Texture2D ojoM = ModContent.Request<Texture2D>(
                "AethonMod/Content/Projectiles/OjoEterno_Medio").Value;
            Texture2D ojoC = ModContent.Request<Texture2D>(
                "AethonMod/Content/Projectiles/OjoEterno_Cerrado").Value;
            Texture2D iris = ModContent.Request<Texture2D>(
                "AethonMod/Content/Weapons/GrimorioHambriento_Iris").Value;
            for (int i = 0; i < OJOS; i++)
            {
                Vector2 po = PosicionDelOjo(i, t) - screenPos;
                bool habla = Estado == EST_PELEA && i == _ojoHablante && _ojoArde > 0;
                float escOjo = EscalaDelOjo(i, t) * (habla ? 1.35f : 1f);

                // SU PARPADEO (cada ojo a su compás — la corona respira)
                int fase = ((int)(t * 60f) + i * 37) % 170;
                Texture2D texOjo = ojoA;
                if (fase > 156) texOjo = ojoC;
                else if (fase > 146) texOjo = ojoM;

                sb.Draw(texOjo, po, null,
                    Color.White * NPC.Opacity, 0f,
                    texOjo.Size() * 0.5f, escOjo, SpriteEffects.None, 0f);

                // EL IRIS DEL ESCUADRÓN: clavado en la presa — el viaje
                // por la almendra (±7,5 · ±2,5) a la ESCALA del minion
                if (texOjo == ojoA && presa != null && presa.active)
                {
                    float ang = (presa.Center - screenPos - po).ToRotation();
                    Vector2 mirada = new(MathF.Cos(ang) * 7.5f, MathF.Sin(ang) * 2.5f);
                    Vector2 posIris = po + (new Vector2(0.7f, 2.3f) + mirada) * escOjo;
                    sb.Draw(iris, posIris, null,
                        Color.White * NPC.Opacity, 0f,
                        iris.Size() * 0.5f, 0.41f * escOjo, SpriteEffects.None, 0f);
                }
            }
        }

        /// <summary>La escala viva del ojo `i`: la del MINION (0,375)
        /// con su micro-respiración — la hinchazón de la v6.180 murió.</summary>
        private float EscalaDelOjo(int i, float t)
            => ESCALA_MINION * (1f + 0.06f * MathF.Sin(t * 3.1f + i * 2.2f));

        // ── EL CUERPO: el grimorio normal + su ojo a la ESCALA DEL ARMA ──
        private void DibujarElCuerpo(SpriteBatch sb, float t, Player presa, Vector2 screenPos)
        {
            Vector2 pos = NPC.Center - screenPos;

            // el vaivén del flotante (la firma del grimorio) + el
            // cabeceo hacia donde va
            float bob = MathF.Sin(t * 1.35f + NPC.whoAmI * 0.4f) * 5.5f;
            float tilt = NPC.rotation * 0.6f + 0.05f * MathF.Sin(t * 0.9f);
            Texture2D cuerpo = ModContent.Request<Texture2D>(
                "AethonMod/Content/Weapons/GrimorioHambriento").Value;
            Vector2 destino = pos + new Vector2(0f, bob);

            // LA RESPIRACIÓN (el libro vivo — la esencia del Menor)
            float escVivo = ESCALA * (1f + 0.035f * MathF.Sin(t * 2.1f));
            sb.Draw(cuerpo, destino, null,
                Color.White * NPC.Opacity, tilt,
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

            Texture2D iris = ModContent.Request<Texture2D>(
                "AethonMod/Content/Weapons/GrimorioHambriento_Iris").Value;
            float escIris = escVivo * Weapons.GrimorioHambriento.IRIS_ESC;
            sb.Draw(iris, casaOjo + mira, null,
                Color.White * (0.92f * alpha * NPC.Opacity), 0f,
                iris.Size() * 0.5f, escIris, SpriteEffects.None, 0f);
            // EL IRIS ROJO (la furia lo enciende — la marca del dios)
            if (Furia > 0.35f)
                sb.Draw(ModContent.Request<Texture2D>(
                    "AethonMod/Content/Weapons/GrimorioHambriento_IrisRojo").Value,
                    casaOjo + mira, null,
                    Color.White * (MathHelper.Clamp((Furia - 0.35f) * 1.4f, 0f, 0.85f) * alpha * NPC.Opacity),
                    0f, iris.Size() * 0.5f, escIris, SpriteEffects.None, 0f);
            // EL PÁRPADO (medio/cerrado en el parpadeo — la casa)
            if (alpha < 0.99f)
            {
                Texture2D tapa = ModContent.Request<Texture2D>(
                    alpha < 0.45f ? "AethonMod/Content/Weapons/GrimorioHambriento_Cerrado"
                                  : "AethonMod/Content/Weapons/GrimorioHambriento_Medio").Value;
                sb.Draw(tapa, destino, null,
                    Color.White * NPC.Opacity, tilt,
                    tapa.Size() * 0.5f, escVivo, SpriteEffects.None, 0f);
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
    //  gira hacia el jugador con una lentitud de sentencia. (3) LA
    //  DISOLUCIÓN: el ser se cansa del mundo y se va.
    //
    //  ai[0] = whoAmI del dios que la lanzó · ai[1] = número (0/1) ·
    //  ai[2] = edad · localAI[0] = el ángulo del haz.
    // ======================================================================
    public class IraSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

        private const int T_CEREMONIA = 150;
        private const int T_PERSECUCION = 600;

        /// <summary>El ojo del ser exterior (radio en px).</summary>
        private const float RADIO = 54f;
        /// <summary>La velocidad de la persecución LENTA (la letra).</summary>
        private const float LENTITUD = 2.3f;
        /// <summary>El largo del haz.</summary>
        private const float LARGO_HAZ = 860f;

        private NPC Dios => Projectile.ai[0] >= 0 && Projectile.ai[0] < Main.npc.Length
            ? Main.npc[(int)Projectile.ai[0]] : null;

        private float Edad => Projectile.ai[2];

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = (int)(RADIO * 2f);
            Projectile.height = (int)(RADIO * 2f);
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = T_CEREMONIA + T_PERSECUCION + 40;
            Projectile.netImportant = true;
            Projectile.Opacity = 0f;
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[2]++;
                float t = Edad;
                Player presa = Main.player[Projectile.owner < Main.maxPlayers
                    ? Projectile.owner : 0];
                if (presa == null || !presa.active || presa.dead) { Projectile.Kill(); return; }

                // ══ LA CEREMONIA: nace sobre el dios y SE HINCHA ══
                if (t < T_CEREMONIA)
                {
                    NPC dios = Dios;
                    if (dios != null && dios.active)
                        Projectile.Center = Vector2.Lerp(Projectile.Center,
                            dios.Center + new Vector2(0f, -90f), 0.22f);
                    else Projectile.velocity *= 0.9f;
                    Projectile.Opacity = Math.Min(1f, t / 50f);
                    if (t % 30f == 0f && !Main.dedServ)
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.6f), Projectile.Center);
                    return;
                }

                // ══ LA PERSECUCIÓN LENTA ══
                Projectile.Opacity = 1f;
                if (t == T_CEREMONIA && !Main.dedServ)
                    Terraria.Audio.SoundEngine.PlaySound(
                        SoundID.Item122.WithPitchOffset(-0.9f).WithVolumeScale(0.9f), Projectile.Center);

                // EL OJO PERSIGUE DESPACIO (se esquiva, no se abandona)
                Vector2 hacia = presa.Center - Projectile.Center;
                float dist = hacia.Length();
                if (dist > 26f)
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                        hacia.SafeNormalize(Vector2.UnitY) * LENTITUD, 0.018f);
                else Projectile.velocity *= 0.94f;

                // EL HAZ gira hacia la presa CON LENTITUD DE SENTENCIA
                float angActual = Projectile.localAI[0] == 0f
                    ? (presa.Center - Projectile.Center).ToRotation() : Projectile.localAI[0];
                float angMeta = (presa.Center - Projectile.Center).ToRotation();
                float delta = MathHelper.WrapAngle(angMeta - angActual);
                float giroMax = 0.016f;   // radianes por tick — LENTO
                angActual += MathHelper.Clamp(delta, -giroMax, giroMax);
                Projectile.localAI[0] = angActual;

                // EL DAÑO DEL HAZ (la línea bajo la pupila)
                if (Main.netMode != NetmodeID.MultiplayerClient && t > T_CEREMONIA + 30f)
                {
                    Vector2 dir = angActual.ToRotationVector2();
                    Vector2 rel = presa.Center - Projectile.Center;
                    float proyeccion = Vector2.Dot(rel, dir);
                    if (proyeccion > RADIO * 0.6f && proyeccion < LARGO_HAZ)
                    {
                        Vector2 punto = Projectile.Center + dir * proyeccion;
                        if (presa.Center.DistanceSQ(punto) < 30f * 30f)
                            presa.Hurt(Terraria.DataStructures.PlayerDeathReason.ByProjectile(
                                presa.whoAmI, Projectile.whoAmI),
                                (int)(Projectile.damage * 0.35f), 0, false, false, -1, false);
                    }
                }

                // LAS CHISPAS DEL HAZ (la firma de la casa — deterministas)
                if (!Main.dedServ && Main.rand.NextBool(3))
                {
                    Vector2 dir = angActual.ToRotationVector2();
                    Vector2 chispa = Projectile.Center + dir * Main.rand.NextFloat(80f, LARGO_HAZ);
                    var d = Dust.NewDustPerfect(chispa, DustID.Shadowflame,
                        new Vector2(0f, -0.8f), 130, new Color(150, 60, 210), 0.9f);
                    d.noGravity = true;
                }

                // ══ LA DISOLUCIÓN (el ser se cansa del mundo) ══
                if (t > T_CEREMONIA + T_PERSECUCION) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("IraSellado", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Edad;
                Vector2 pos = Projectile.Center - Main.screenPosition;
                float nacer = Math.Min(1f, t / 50f);
                float hinchazon = t < T_CEREMONIA
                    ? MathHelper.Lerp(0.35f, 1f, t / T_CEREMONIA)
                    : 1f;

                Texture2D ojoA = ModContent.Request<Texture2D>(
                    "AethonMod/Content/Projectiles/OjoEterno_Abierto").Value;
                Texture2D ojoM = ModContent.Request<Texture2D>(
                    "AethonMod/Content/Projectiles/OjoEterno_Medio").Value;
                var glow = VFXCore.SoftGlow;

                // ══ v6.182 — LA CORONA DE CONJURO DEL SER (el halo plano
                //    MURIÓ — la regla de la casa: nada de círculos planos;
                //    era un SoftGlow redondo estirado a 3,6×): la TRIPLE
                //    CORONA de los agujeros negros de la casa (OrbitaLib.
                //    CoronaConjuro — el círculo dorado de 8 + el violeta
                //    de 6 + el blanco íntimo de 6, las runas DE PIE con
                //    sus perlas) girando alrededor del ojo colosal ══
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                try
                {
                    OrbitaLib.CoronaConjuro(pos, RADIO * 1.5f * hinchazon, t,
                        0.95f * nacer * Projectile.Opacity, 1.30f);
                }
                finally { Main.spriteBatch.End(); }

                // ══ EL HAZ (después de la ceremonia) ══
                VFXCore.ReabrirLoteVanilla();
                if (t >= T_CEREMONIA)
                {
                    float vivo = Math.Min(1f, (t - T_CEREMONIA) / 30f);
                    float morir = Math.Min(1f, (T_CEREMONIA + T_PERSECUCION - t) / 40f);
                    float alfaH = vivo * morir * Projectile.Opacity;
                    Vector2 dir = Projectile.localAI[0].ToRotationVector2();
                    float largo = LARGO_HAZ;
                    // EL CUERPO DEL HAZ: tres fundas (la ancha, la media y el núcleo)
                    for (int capa = 0; capa < 3; capa++)
                    {
                        float ancho = capa == 0 ? 46f : capa == 1 ? 26f : 12f;
                        Color c = capa == 0 ? new Color(120, 46, 190)
                            : capa == 1 ? new Color(190, 96, 235)
                            : new Color(255, 240, 250);
                        if (glow != null)
                        {
                            // EL CONDUCTO: el glow estirado a lo largo del haz
                            Vector2 a = pos + dir * (RADIO * 0.6f);
                            Vector2 b = pos + dir * largo;
                            float ang = Projectile.localAI[0];
                            Vector2 centro = (a + b) * 0.5f;
                            float largoPx = Vector2.Distance(a, b);
                            Main.spriteBatch.Draw(glow, centro, null, c * (0.30f * alfaH),
                                ang, glow.Size() * 0.5f,
                                new Vector2(largoPx / glow.Width, ancho / glow.Height),
                                SpriteEffects.None, 0f);
                        }
                    }
                    // LA BOCA DEL HAZ (la estrella que muerde el aire)
                    VFXCore.CerrarLoteSiAbierto();
                    Vector2 boca = pos + dir * (RADIO * 0.6f + 26f);
                    VFXCore.Quad(boca, new Color(255, 240, 250) * (0.75f * alfaH),
                        new Vector2(34f, 34f), Projectile.localAI[0] + Main.GlobalTimeWrappedHourly);
                    VFXCore.FlushAdditive();
                    VFXCore.ReabrirLoteVanilla();
                }

                // ══ EL OJO COLOSAL ══
                float escOjo = (RADIO * 2f * hinchazon) / ojoA.Width;
                // EL PARPADEO LENTO DEL SER (casi humano — más aterrador)
                int fase = (int)t % 240;
                Texture2D texOjo = fase > 228 ? ojoM : ojoA;
                Main.spriteBatch.Draw(texOjo, pos, null,
                    Color.White * (nacer * Projectile.Opacity), 0f,
                    texOjo.Size() * 0.5f, escOjo, SpriteEffects.None, 0f);

                // ══ LOS ONCE OJOS CONVERGENTES (la ceremonia: la corona
                //    del dios se reza hacia el coloso) ══
                if (t < T_CEREMONIA + 40f)
                {
                    float converge = MathHelper.Clamp(t / T_CEREMONIA, 0f, 1f);
                    float radio = MathHelper.Lerp(230f, 78f, converge);
                    for (int i = 0; i < 11; i++)
                    {
                        float ang = Main.GlobalTimeWrappedHourly * 1.4f + i * (MathHelper.TwoPi / 11f);
                        Vector2 pc = pos + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.8f) * radio;
                        Main.spriteBatch.Draw(ojoA, pc, null,
                            Color.White * (0.65f * nacer * (1f - converge * 0.35f)), 0f,
                            ojoA.Size() * 0.5f, 0.55f, SpriteEffects.None, 0f);
                    }
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("IraSellado", exRegistro); }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  v6.183 — RAYO SOLAR DEL SELLO (la letra: «el hara que el anillo
    //  comience a girar y lanzara rayos de energia»): el filamento de
    //  vértices de la casa (R1: CERO sprites de rayo) — una estocada
    //  radial de la rueda de la FASE 1, cola de filamento oro y núcleo
    //  blanco, chispa de GoldFlame a la cabeza.
    // ======================================================================
    public class RayoSolarSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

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
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("RayoSolarSellado", exRegistro); }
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
                RayoStrip.Filamento(pts, 5.5f, Halo, Nucleo,
                    0.95f, StormTaper.Center, seed, flick,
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
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("RayoSolarSellado.Draw", exRegistro); }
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
    // ======================================================================
    public class HazSolarSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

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
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("HazSolarSellado", exRegistro); }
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
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("HazSolarSellado.Draw", exRegistro); }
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
            return n != null && n.active && n.type == ModContent.NPCType<AethonSellado>()
                ? (bool?)null : false;
        }
    }
}
