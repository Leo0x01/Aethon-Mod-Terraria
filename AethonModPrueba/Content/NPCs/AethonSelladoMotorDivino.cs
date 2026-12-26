// ============================================================================
//  AethonSelladoMotorDivino — v6.203 — EL MOTOR DE LAS TRES REFERENCIAS,
//  VESTIDO CON LA FAMILIA DE RUNAS DEL SELLO.
//
//  LA CARTA (parafraseada): la IA de ataque debe ser la COMBINACIÓN de
//  la IA y coreografía de LAS TRES REFERENCIAS investigadas (el detalle
//  con fuentes vive en tools/investigacion_referencias_v6200.md, FUERA
//  del mod); desde la v6.201: «optimiza la coreografia y ataques de
//  Aethon sellado»; desde la v6.203: «los proyectiles que usa Aethon
//  sellado debes cambiarlos, todos sus proyectiles deben ser las runas que
//  usa para los circulos y anillos runicos … los tentaculos sombra de la
//  pagina de Aethon estan muy juntos a el, debes estirarlos mas … en un
//  ataque los extire hasta cubrir la pantalla y los haga girar
//  lentemante mientras dispara un muchos proyectiles con formas de runas,
//  y estos proyectiles tomaran una forma geometrica siguiendo el
//  movimiento de esa geomtria, algunos formaran circulos mientras se
//  expande y otros en forma de espirarl y espiral invertidad».
//
//  QUÉ CAMBIA EN LA v6.203 (y qué NO):
//   · LAS BALAS SON RUNAS: todo lo que el dios dispara es la FAMILIA DE
//     RUNAS (ProyectilesDelSello.cs): letras brillantes de SUS alfabetos
//     (el runario de sus círculos y anillos rúnicos), lanzas de runas,
//     runas pesadas que estallan, palabras cortadas del Grimorio, la
//     runa de la figura (círculo · espiral · espiral invertida · rosa),
//     la estrella de runas, el portal y el sello que estalla. La vieja
//     familia de tinta (coágulo, lanza de bruma, colmillo, zarpazo)
//     queda BORRADA.
//   · LA CORONA ESTIRADA: las sombras de la página orbitan a 330 ± 110 px
//     (antes 150 ± 55) y tienen la PÁGINA GIGANTE (estirarse hasta cubrir
//     la pantalla girando despacio mientras las puntas escupen runas).
//   · TRES ATAQUES NUEVOS (15 · 16 · 17): LA PÁGINA GIRATORIA, EL PORTAL
//     TRÍO y LAS HIJAS DE LA CORONA — y dos reescritos como figuras: LA
//     ESPIRAL INVERTIDA (9) y LOS ANILLOS RÚNICOS (10).
//   · LOS ATAQUES: el mismo esqueleto de las tres referencias (fase 1
//     con CICLO FIJO, fase 2 con POOL ALEATORIO, fase 3 la desesperación).
//   · LAS REGLAS DE LA CASA: si ataca con un ojo es un MINION (el ataque
//     de los ojos son los SirvienteDeOjoSellado de la casa, no proyectiles);
//     si ataca con un rayo es un rayo CONCENTRADO (HazDelSello: el
//     filamento de vértices con sus tres fundas); nada de círculos planos
//     (la runa es TRAZO).
//   · LA LEY DE LA VISTA: en servidor dedicado (sin pantalla) la vista es
//     el marco de 2080×1240 px alrededor de la presa.
//   · EL DAÑO: UNA sola fórmula (DañoDivino) para todo el dios.
//   · LA MUERTE (v6.203, «se queda con 1 de vida y no muere»): se ordena
//     en AethonSellado.cs (CheckDead → EST_MUERTE → la cinemática de las
//     brumas); aquí solo cambia SU bruma (DibujarLaBruma, caso 4).
//
//  LA INVESTIGACIÓN (las tres fuentes, el detalle completo vive en
//  tools/investigacion_referencias_v6200.md):
//   · LA REFERENCIA 1 — EL CAMALEÓN SUPREMO: fase 1 con CICLO FIJO (la lanza
//     predictiva con línea telegráfica → la espiral con puntos seguros →
//     los 3 ojos-esbirro → las 5 embestidas → el anillo que barre un
//     rayo); al 66,6% la TRANSICIÓN; fase 2 con POOL ALEATORIO.
//   · LA REFERENCIA 2 — EL DRAGÓN DE FUEGO: embestidas telegrafiadas por
//     RUGIDO, ráfagas con homing débil, el aliento con bengalas que
//     predicen el FUTURO, los bullet hell en estrella con el jefe
//     INVULNERABLE, los 3 anillos masivos con homing tardío, teleport+dash.
//   · LA REFERENCIA 3 — EL JEFE DE LA ESTRELLA: la PRESENTACIÓN (cada
//     ataque se ANUNCIA con elegancia) y el RITMO (sin respiro, todo
//     telegrafiado pero veloz).
//
//  LA MEZCLA (los 19 ataques de la numeración). v6.221 — LA DENSIDAD DEL
//  DIOS (la carta: «el jefe Aethon Sellado necesita lanzar un numero mayor
//  de proyectiles»): las TANDAS de cada ataque crecen por fase (×1,5 · ×1,75
//  · ×2, y nunca menos de una letra más; Densos, abajo) con las cadencias
//  de siempre; el rayo concentrado llega a 6000 px de conducto (antes 2600).
//  Los números de cada línea son los de la fase 1 → la fase 3.
//   0  LANZAS PREDICTIVAS   la línea de runas que se escribe hacia el FUTURO y el asta que lo cruza
//                           (5 · 5 · 6 lanzas por oleada, antes 3)
//   1  LETRAS CAZADORAS     4 ráfagas de letras curvas + cazadoras lentas por ráfaga
//                           (8 · 9 · 10 letras y 3 · 4 · 4 cazadoras; antes 5 y 2)
//   2  ESPIRAL DE LETRAS    3 (4 en f3) brazos que giran — el hueco entre brazos es el punto seguro
//                           (2 · 3 · 4 letras por brazo; antes 1)
//   3  OJOS DEL SELLO       2/3/4 ojos MINION que orbitan y se zambullen (máx. 4 vivos)
//   4  LLUVIA DE RUNAS      lluvia lenta de letras + runas pesadas que caen sobre el FUTURO y estallan
//                           (8 · 9 · 10 letras por gota y 3 · 4 · 4 runas pesadas por tanda; antes 5 y 2)
//   5  CINCO EMBESTIDAS     5 (7 en f3) embestidas anunciadas, con rastro de letras
//                           (8 · 9 · 10 letras en la corona del arranque; antes 5)
//   6  JAULA Y HAZ          21 · 25 · 32 letras cierran el anillo (antes 14/16); dos haces opuestos barren
//                           desde el dios
//   7  BULLET ESTRELLA      teleport + INVULNERABLE + la lluvia de runas y dos estrellas que estallan
//                           (9 · 11 · 16 puntas por oleada; antes 6/8)
//   8  TRAMPA ESPIRAL       v6.210: las sombras ASOMAN en espiral sobre la presa, CIERRAN sin piedad y
//                           DRENAN el 2 % de SU VIDA MÁXIMA por tentáculo durante 5 s (inevitable);
//                           mientras absorben, el dios SE ALEJA (la carta)
//   9  ESPIRAL INVERTIDA    dos espirales que CONVERGEN girando sobre el FUTURO de la presa
//                           (30 · 35 · 40 runas por espiral y 18 · 21 · 24 en el anillo de salida)
//  10  ANILLOS RÚNICOS      3 círculos de runas que se expanden girando + las cazadoras
//                           (18 · 21 · 28 runas el primer anillo y 6 · 7 · 8 cazadoras)
//  11  TELEPORT + DASH      desaparece y embiste, con rastro de letras
//  12  RAYO GIGANTE (f3)    dos haces de 2200 px que giran contra la órbita del dios
//                           (3 · 4 · 4 runas pesadas por tanda; antes 2)
//  13  REPOSO               la pausa elegante que anuncia
//  14  PALABRAS CORTADAS    tres palabras se escriben y un tajo recorre cada una (f2+)
//  15  (LIBRE — la página giratoria MURIÓ en la v6.210: la corona ya no se muestra)
//  16  PORTAL TRÍO          tres portales de runas alrededor de la presa escupen letras cazadoras
//                           (5 · 5 · 6 letras por portal; antes 3)
//  17  HIJAS DE LA CORONA   3/4/6 estrellas de runas nacen de los ojos del dios, buscan y estallan
//                           (18 · 21 · 24 letras por estrella; antes 12)
//  18  JUICIO SOLAR         los soles del grimorio llueven sobre el FUTURO (v6.205)
//                           (14 · 16 · 18 letras en el rocío del sol; antes 9)
//  19  FILO QUE PERSIGUE    v6.210: la pausa que antes SE MOVÍA hacia el jugador ahora NO se mueve
//                           (la carta): el dios queda CLAVADO y lanza LA RUNA FILO que persigue a la
//                           presa durante 3 s (Sellado_Rayo — la runa canta Sellado_RayoGuia)
//  20  SENTENCIA RC2        v6.210 — EL ATAQUE DEVASTADOR (la carta): «dale a Aethon sellado el rayo
//                           concentrado que usa el grimorio del eterno» — el RC2 DE VERDAD disparado
//                           por el propio dios, aleatorio desde la fase 2, con el dios DETENIDO
//                           mientras lo lanza (el presagio lo anuncia; se esquiva por POSICIÓN)
//
//  LA CARTA DE LA v6.210 (lo que cambió de verdad):
//   · LAS SOMBRAS DE LA PÁGINA YA NO SE MUESTRAN: la corona nace PLEGADA y solo
//     existe para EL ATAQUE DE LA TRAMPA (8) — murió la página giratoria (15) y
//     el látigo coreografiado; su lugar lo ocupa la trampa espiral inevitable.
//   · MÁS AGRESIVO: los reposos se acortan, los ataques terminan antes y el
//     ciclo de la fase 1 ya no respira entre platos (la carta: «demasiado
//     fácil y poco agresivo»).
//   · LAS RUNAS BRILLAN MÁS QUE EL ENTORNO (la carta: «pueden confundirse un
//     poco con el entorno»): más alfa en el trazo, BLOOM y LUZ de verdad.
//
//  LAS REGLAS QUE CUMPLE CADA ATAQUE:
//   · Amenaza a la presa QUIETA y a la que se mueve (si no, no es un ataque).
//   · Telegraph de 20–38 t antes de lo letal: nada nace encima del jugador.
//   · Sin tiempo muerto: entre el aviso y el golpe el dios ya se mueve.
//   · Jamás el lote del juego se toca desde aquí (la lógica no dibuja).
// ============================================================================

using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using Sello = AethonModPrueba.Content.Projectiles.Jefes;

namespace AethonModPrueba.Content.NPCs
{
    public partial class AethonSellado
    {
        // ════════════════════════════════════════════════════════════
        //  LOS ATAQUES DE LA MEZCLA (la numeración del pool — viaja en red)
        // ════════════════════════════════════════════════════════════
        private const byte A_LANZAS_PREDICTIVAS = 0;
        private const byte A_LETRAS_CAZADORAS = 1;
        private const byte A_ESPIRAL_DE_LETRAS = 2;
        private const byte A_OJOS_DEL_SELLO = 3;
        private const byte A_LLUVIA_DE_RUNAS = 4;
        private const byte A_CINCO_EMBESTIDAS = 5;
        private const byte A_JAULA_Y_HAZ = 6;
        private const byte A_BULLET_ESTRELLA = 7;
        private const byte A_TENTACULOS_CIERRAN = 8;
        private const byte A_ESPIRAL_INVERTIDA = 9;
        private const byte A_ANILLOS_RUNICOS = 10;
        private const byte A_TELEPORT_DASH = 11;
        private const byte A_RAYO_GIGANTE = 12;
        private const byte A_REPOSO = 13;
        private const byte A_PALABRAS_CORTADAS = 14;
        private const byte A_PAGINA_GIRATORIA = 15;    // v6.203 · GUARDADO SIN USO (A11, v6.245): el número está reservado pero ningún pool lo reparte y no hay «case» que lo ejecute — un hueco de ataque que nunca llegó a escribirse (la «página giratoria»). Se conserva para no renumerar los ataques siguientes: los números viajan por red y en los guardados.
        private const byte A_PORTAL_TRIO = 16;         // v6.203
        private const byte A_HIJAS_DE_LA_CORONA = 17;  // v6.203
        private const byte A_JUICIO_SOLAR = 18;        // v6.205: los soles del grimorio llueven
        private const byte A_FILO_QUE_PERSIGUE = 19;   // v6.210: quieto + la runa filo que caza 3 s
        private const byte A_SENTENCIA_RC2 = 20;       // v6.210: el RC2 del grimorio (MURIÓ en la v6.234: su estado ya no sale de ningún pool; la sentencia del umbral es EL DEFINITIVO)
        private const byte A_DEFINITIVO = 21;         // v6.234: EL ATAQUE DEFINITIVO (la Ira de un Ser Exterior con las tres figuras)
        private const byte A_RUEDA_SOLAR = 22;        // v6.246: LA RUEDA SOLAR — el ataque de firma de la fase 1 (una vez por pelea, pedida al 83 % de vida)
        private const byte A_RECUERDO_CONVOCADO = 24; // v6.246: EL RECUERDO CONVOCADO — MURIÓ en la v6.249 (la fase 2 ya no convoca al Recuerdo: el dios lo saca dentro de su definitivo, en la cinemática de las geometrías). El número queda reservado para que los relojes guardados no cambien de sitio.

        // ── EL RUNARIO (los tintes y los alfabetos de la familia de runas) ──
        private const byte RUNA_ORO = Sello.RunarioDelSello.TINTE_ORO;
        private const byte RUNA_VIOLETA = Sello.RunarioDelSello.TINTE_VIOLETA;
        private const byte RUNA_AZUL = Sello.RunarioDelSello.TINTE_AZUL;
        private const byte RUNA_CARMIN = Sello.RunarioDelSello.TINTE_CARMIN;
        private const byte GLIFO_VACIO = Sello.RunarioDelSello.ALF_VACIO;
        private const byte GLIFO_ABISMO = Sello.RunarioDelSello.ALF_ABISMO;
        private const byte GLIFO_SOLAR = Sello.RunarioDelSello.ALF_SOLAR;

        // ── EL ESTADO ──
        private byte _mAtaque = A_REPOSO;
        private int _mPaso;
        private int _mFaseVida = 1;        // 1 · 2 · 3
        private int _mRugido;
        private int _mGritoFase;                      // v6.247 — la última fase cuyo grito ya sonó (0: ninguna)
        private bool _mRedVisto;                      // v6.247 — este cliente ya recibió al dios por red (el grito suena solo en los cambios)
        private int _mTentaculos;
        private int _mGolpeActual;         // el contador de las 5 embestidas
        private Vector2 _mPuntoFuturo;
        private float _mAnguloEspiral;
        // v6.221 — LA DENSIDAD DE LA RONDA DE LANZAS (cuántas nacieron y con qué
        // hueco: las repuntadas miran el futuro de CADA lanza — solo las lee el lado que lleva la lógica)
        private int _mLanzas = 3;
        private int _mEntreLanzas = 14;
        // LAS PALABRAS CORTADAS: el dios recuerda las tres palabras que escribió
        // (solo las lee el lado que lleva la lógica: no viaja por la red)
        private readonly Vector2[] _mPalabraOrigen = new Vector2[3];
        private float _mPalabraLargo = 320f;
        /// <summary>True cuando el PRÓXIMO ataque debe ser LA PÁGINA GIRATORIA (tras nacer la corona: la presentación de las sombras estiradas).</summary>
        // (v6.210 — el campo MURIÓ con la página giratoria: la corona ya no
        //  se presenta estirada; la carta mandó quitarla de la vista.)
        // v6.210 — LA TRAMPA ESPIRAL: el reloj de las 5 s de drenaje (0: la
        // trampa no está chupando) y el ataque que vivía cuando se disparó
        // (solo los lee el lado que lleva la lógica).
        private int _mTrampaT;
        private const int TRAMPA_DURACION = 300;       // 5 s exactos de absorción
        private const int TRAMPA_MORDIDA = 30;         // un bocado de vida por tentáculo cada 30 t
        // v6.211 — LA SENTENCIA DEL UMBRAL: el RC2 garantizado que abre cada
        // fase (0: no hay; 2/3: la fase que la pide — la firma la dispara).
        private int _mSentenciaPendiente;
        /// <summary>True cuando el RC2 que corre YA lo disparó el umbral (la
        /// sentencia de fase no dispara otro en su paso 20). v6.217: vale
        /// durante TODO el estado (se consume cuando el paso 20 ya pasó y
        /// al cambiar de ataque — antes solo se miraba en el paso 0 y la
        /// sentencia del umbral disparaba DOS rayos seguidos).</summary>
        private bool _mSentenciaYaFirmada;
        // v6.246 — LAS TRES COREOGRAFÍAS: la rueda solar (se pide una vez por pelea
        // y nace cuando termina el ataque en curso), el recuerdo convocado (el minion
        // del dios) y el duelo que abre su muerte. Todo viaja por red: el cliente ve
        // lo mismo que el servidor.
        private bool _mRuedaPendiente;                 // true: la rueda espera su frontera de ataque
        private bool _mRuedaDada;                      // true: la rueda ya salió (una vez por pelea)
        private byte _mAtaqueInterrumpido = A_REPOSO;  // el ataque que la rueda cortó (vuelve a él al terminar)
        private int _mDuelo;                           // los t que quedan de duelo (0: no hay duelo)
        private int _mRecuerdoWho = -1;                // el hueco del Recuerdo de LUZ del dios (-1: no vive)
        private int _mRecuerdoOscuroWho = -1;          // v6.250 — el hueco del Recuerdo OSCURO (-1: no vive)
        private const int DUELO_DURACION = 180;        // tres segundos de duelo
        // v6.217 — LA LEY DEL RAYO CONCENTRADO: UN disparo por ciclo. Aquí
        // queda el tick en que nació el último RC2 del dios —el del umbral,
        // el de la piscina o el del ojo del sello—. Si otro nació hace menos
        // de VENTANA_RC2, el que iba a salir ya está cumplido y no nace.
        // Era lo que pasaba al entrar en la fase 3: el ojo de la Ira firmaba
        // SU rayo 2 t antes de que acabara el rugido y la sentencia del
        // umbral firmaba otro pegado a él (dos rayos seguidos).
        private uint _mUltimoRC2Tick;
        private bool _mHayRC2;
        private const uint VENTANA_RC2 = 90u;   // 1,5 s
        /// <summary>Cuántos disparos no nacieron porque otro del dios acababa
        /// de salir (la prueba de que la ley trabaja; la lee el arnés).</summary>
        internal int RC2Cumplidos;
        /// <summary>True si un RC2 de este dios nació hace menos de VENTANA_RC2.</summary>
        internal bool RC2RecienNacido
            => _mHayRC2 && Main.GameUpdateCount - _mUltimoRC2Tick < VENTANA_RC2;
        /// <summary>Lo llama todo punto que hace nacer un RC2 de este dios.</summary>
        internal void AnotarRC2() { _mUltimoRC2Tick = Main.GameUpdateCount; _mHayRC2 = true; }
        /// <summary>Lo llama el que no dispara porque el rayo del ciclo ya nació.</summary>
        internal void AnotarRC2Cumplido() { RC2Cumplidos++; }

        // ── EL CONTRATO PÚBLICO CON EL ARSENAL (su dibujo lo lee) ──
        public const bool SemillaSecreta = true;
        public const int HyperMax = 5;
        public static Vector2 ArenaDivina = Vector2.Zero;
        public static float GiroDeEspadas = 0f;
        public static bool EspadasValidas = false;
        public static bool ArmaGirando = false;
        public static int EstadoDivino = 0;

        /// <summary>La señal de distorsión del rugido (0..0.05 — la pantalla ondula).</summary>
        public static float RugidoSelladoDistorsion;
        /// <summary>El reloj del rugido vivo (la válvula de seguridad lo lee).</summary>
        public static int RugidoSelladoActivo;

        private static bool EsHost => Main.netMode != NetmodeID.MultiplayerClient;

        /// <summary>v6.205 — EL SONIDO DEL DIOS: los SFX nuevos de la casa
        /// (Sellado_Rugido · Sellado_PaginaGira · Sellado_EstrellaSol ·
        /// Sellado_Teletransporte · Sellado_LatigazoDoble ·
        /// Sellado_SombrasNacen — tools/sonidos_jefe_v6205.py) con la
        /// etiqueta de la casa (MaxInstances 1: nunca se apilan). `pitch`
        /// opcional para variar el gesto sin clonar el archivo.</summary>
        private void SonarJefe(string nombre, float volumen = 0.85f, float pitch = 0f)
        {
            if (Main.dedServ) return;
            Terraria.Audio.SoundEngine.PlaySound(
                new Terraria.Audio.SoundStyle("AethonModPrueba/Content/Sounds/" + nombre)
                { Volume = volumen, MaxInstances = 1, Pitch = pitch }, NPC.Center);
        }

        // ── v6.205 — LA LEY DE LA DISTANCIA (la carta: «aethon sellado
        //    tambien debe moverse un poco mas lento que el jugador para
        //    que el jugador pueda esquivar sus tentaculos si es que se
        //    acerca mucho a él»): TODAS las persecuciones del dios están
        //    acotadas por EL PASO DEL HOMBRE — nunca persigue a más de
        //    VELOCIDAD_MAX (px/t): un jugador con botas corriendo lo
        //    deja atrás SIEMPRE. La aceleración también se suavizó: el
        //    dios es una torre que flota, no un dardo. ──
        private const float VELOCIDAD_MAX = 17.5f;   // el jugador con botas ~21-24 px/t: SIEMPRE más rápido
        private const float ACELERACION_MAX = 0.55f;

        /// <summary>v6.205 — EL PASO ACOTADO: mueve al dios hacia su puesto
        /// con la aceleración suave y el tope de la casa. Sustituye a los
        /// Lerp((puesto - Center) * k) directos: mismo gesto, PERO el dios
        /// nunca supera al corredor.</summary>
        private void FlotarHacia(Vector2 puesto, float tirón = 0.06f, float mezcla = 0.12f)
        {
            Vector2 deseo = (puesto - NPC.Center) * tirón;
            NPC.velocity = Vector2.Lerp(NPC.velocity, deseo, mezcla);
            // LA LEY: el tope de velocidad del dios (esquivable SIEMPRE)
            if (NPC.velocity.LengthSquared() > VELOCIDAD_MAX * VELOCIDAD_MAX)
                NPC.velocity = Vector2.Normalize(NPC.velocity) * VELOCIDAD_MAX;
        }

        // ── LA VIDA (la tabla de la casa — la carta v6.202: «a ese cálculo
        //    sumale 10000000 de vida y el resultado final lo multiplicas
        //    por 2,66» — verificado con código en scripts/vida_jefe_v6202.py:
        //    normal (9.600.000+10.000.000)×2,66 = 52.136.000 · experto
        //    (11.000.000+10.000.000)×2,66 = 55.860.000 · zenit
        //    (100.000.000+10.000.000)×2,66 = 292.600.000) ──
        private int VidaTotalDeidad()
        {
            // v6.219 — LA TABLA + EL INCREMENTO DEL GRIMORIO. Antes el incremento
            //     vivía SOLO en el gancho ApplyDifficultyAndPlayerScaling, y ese
            //     gancho NUNCA corría: vanilla lo llama desde NPC.ScaleStats, que se
            //     retira al primer vistazo para un NPC de mod que no es townNPC ni
            //     lleva el flag del set de vanilla (verificado en el IL del motor y
            //     con el banco vidadios del arnés: la vida nacía SIEMPRE en la tabla
            //     desnuda). SetDefaults — que SÍ corre al nacer — es quien fija la
            //     vida, así que el incremento se suma AQUÍ, sobre la tabla.
            int tabla = SemillaSecreta && Main.zenithWorld ? 292_600_000
                : Main.expertMode ? 55_860_000      // maestro también es experto
                : 52_136_000;
            return tabla + IncrementoDeVida(PortadorConMayorDespertar());
        }

        private static int IncrementoDeVida(Player presa)
        {
            if (presa == null || !presa.active) return 0;
            int nivel = System.Math.Max(1, Systems.DespertarGrimorio.NivelDe(presa));
            long inc = ((long)presa.statLifeMax2 + presa.statManaMax2) * presa.statDefense / nivel;
            return (int)System.Math.Min(int.MaxValue, inc);
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            // v6.219 — EL GANCHO QUE VANILLA NO LLAMA: el motor solo invoca este
            //     gancho desde NPC.ScaleStats, y esa función se retira para un NPC
            //     de mod que no es townNPC ni lleva el flag del set de vanilla
            //     (verificado en el IL y con el banco vidadios: la vida del dios
            //     nacía SIEMPRE en la tabla, con incremento o sin él). La vida de
            //     verdad — tabla + incremento del grimorio — la fija
            //     VidaTotalDeidad, que SetDefaults ejecuta al nacer. Este gancho
            //     conserva el ajuste de dificultad de la casa y NADA MÁS: si
            //     sumara el incremento aquí también, se contaría dos veces.
            NPC.lifeMax = (int)System.Math.Round(NPC.lifeMax * bossAdjustment / (Main.masterMode ? 3f : 2f));
        }

        /// <summary>v6.219 — EL PORTADOR CON MÁS DESPERTAR CONECTADO (la
        /// presa más nutrida de la sala). El dios aún no tiene objetivo:
        /// coge al portador de mayor nivel de despertar entre los
        /// jugadores activos; si nadie lleva el grimorio, devuelve null y
        /// el incremento es 0 (la tabla desnuda, como vanilla).</summary>
        private static Player PortadorConMayorDespertar()
        {
            Player mejor = null;
            int nivelMejor = 0;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player q = Main.player[i];
                if (q == null || !q.active || q.dead) continue;
                int nivel = Systems.DespertarGrimorio.NivelDe(q);
                if (nivel > nivelMejor)
                {
                    nivelMejor = nivel;
                    mejor = q;
                }
            }
            return mejor;
        }

        // ════════════════════════════════════════════════════════════
        //  EL PASO — el corazón
        // ════════════════════════════════════════════════════════════
        private void PasoDelDivino(Player presa)
        {
            // el contrato con el Arsenal (su dibujo)
            EstadoDivino = _mAtaque;
            ArenaDivina = NPC.Center;
            GiroDeEspadas += 0.06f;
            EspadasValidas = _mTentaculos > 0;
            ArmaGirando = _mAtaque == A_CINCO_EMBESTIDAS || _mAtaque == A_TELEPORT_DASH;
            RugidoSelladoActivo = _mRugido;

            // v6.234 — EL ATAQUE DEFINITIVO (la carta: «el ataque de Aethon
            // sellado ira de un ser exterior debe ser un ataque definitivo
            // […] no debe ser lanzado tan seguido, además que también tenga
            // las geometrías como ataque definitivo, en este caso tendría una
            // animación»). Mientras vive, el dios es SUYO: ni los umbrales ni
            // el rugido lo interrumpen.
            if (_mAtaque == A_DEFINITIVO) { PasoDelDefinitivo(presa); return; }

            // (1) LOS UMBRALES DE LA CARTA: 66% y 33% — cada cine UNA vez
            float frac = NPC.lifeMax > 0 ? (float)NPC.life / NPC.lifeMax : 1f;
            if (_mFaseVida == 1 && frac <= 0.66f) { _mFaseVida = 2; EntrarCineFase(presa, 2); return; }
            if (_mFaseVida == 2 && frac <= 0.33f) { _mFaseVida = 3; EntrarCineFase(presa, 3); return; }

            // v6.234 — LA SENTENCIA QUE ESPERÓ: el definitivo que no pudo
            // nacer en su umbral (el enfriamiento no se había cumplido) nace
            // en cuanto se cumple. (v6.251 — el TOPE de un uso por pelea
            // murió con MAXIMO_DE_DEFINITIVOS: la carta manda una ira cada
            // 60 s en la fase 2 y el cruce del 33 % sigue disparando la suya.)
            if (_mDefPendiente > 0 && EnfriamientoDelDefinitivoCumplido)
            {
                IniciarElDefinitivo(presa, _mDefPendiente);
                PasoDelDefinitivo(presa);
                return;
            }

            // v6.252 — LA IRA DE UN SER EXTERIOR, UNA SOLA VEZ (la carta de
            // hoy: «hace la cinematica de ataque 2 veces, esta solo la debe
            // hacer una vez y 10 segundos despues de llegar a la fase 3»).
            // La cadencia de la v6.251 (una ira cada 60 s durante TODA la
            // fase 2, la primera a los 5 s) MUERE: el definitivo ya no sale
            // en la fase 2. Al cruzar el 33 % (EntrarCineFase(3)) arranca
            // el reloj de LA ÚNICA: IRA_FASE3_DESPUES ticks (10 s) después
            // de llegar a la fase 3 — con su rugido de 3 s dentro de los
            // primeros 180 t — y nunca más en toda la pelea.
            if (_mFaseVida == 3 && !_mIraFase3Dada && _mIraFase3Arranque >= 0 && EsHost
                && presa != null && presa.active && !presa.dead)
            {
                if ((int)NPC.ai[1] - _mIraFase3Arranque >= IRA_FASE3_DESPUES)
                {
                    _mIraFase3Dada = true;
                    IniciarElDefinitivo(presa, 3);
                    PasoDelDefinitivo(presa);
                    return;
                }
            }

            // (2) EL RUGIDO DEL 33% (la carta: 3 segundos exactos)
            if (_mRugido > 0) { PasoRugido(presa); return; }

            // v6.246 — EL DUELO: el dios siente la muerte de su recuerdo y se
            // detiene tres segundos. Espera al definitivo y al rugido: jamás rompe
            // una coreografía que ya corría.
            if (_mDuelo > 0) { PasoDuelo(presa); return; }

            // v6.246 — LA RUEDA SOLAR SE PIDE: en fase 1, una sola vez por pelea,
            // cuando la vida baja al 83 % (nace en la siguiente frontera de ataque).
            if (_mFaseVida == 1 && !_mRuedaDada && !_mRuedaPendiente && frac <= 0.83f)
            {
                _mRuedaPendiente = true;
                NPC.netUpdate = true;
            }

            // (3) EL CUERPO
            NPC.dontTakeDamage = false;
            NPC.direction = NPC.spriteDirection = NPC.Center.X < presa.Center.X ? 1 : -1;
            // v6.201 — EL PASO CERO EXISTE: SiguienteAtaque deja el contador en −1
            // y el ++ del final lo deja en 0 justo para el PRIMER tick del ataque
            // nuevo. (Antes valía 0 ahí y el ++ lo subía a 1 antes de que el
            // ataque corriera: «_mPaso == 0» jamás era cierto — las lanzas y el
            // zarpazo no nacían, los teleports no ocurrían y la primera embestida
            // perseguía el punto (0,0) del mundo. Lo destapó el arnés: 8149 px.)
            if (_mPaso < 0) _mPaso = 0;
            // v6.210 — LA MORDIDA DE LA TRAMPA ESPIRAL corre SIEMPRE que la
            // orden del drenaje esté viva (el ataque puede acabar y el dios
            // pasar a otro: los 5 s de absorción se cumplen igual — la carta).
            MorderLaTrampa(presa);

            switch (_mAtaque)
            {
                case A_LANZAS_PREDICTIVAS: PasoLanzasPredictivas(presa); break;
                case A_LETRAS_CAZADORAS: PasoLetrasCazadoras(presa); break;
                case A_ESPIRAL_DE_LETRAS: PasoEspiralDeLetras(presa); break;
                case A_OJOS_DEL_SELLO: PasoOjosDelSello(presa); break;
                case A_LLUVIA_DE_RUNAS: PasoLluviaDeRunas(presa); break;
                case A_CINCO_EMBESTIDAS: PasoCincoEmbestidas(presa); break;
                case A_JAULA_Y_HAZ: PasoJaulaYHaz(presa); break;
                case A_BULLET_ESTRELLA: PasoBulletEstrella(presa); break;
                case A_TENTACULOS_CIERRAN: PasoTrampaEspiral(presa); break;
                case A_ESPIRAL_INVERTIDA: PasoEspiralInvertida(presa); break;
                case A_ANILLOS_RUNICOS: PasoAnillosRunicos(presa); break;
                case A_TELEPORT_DASH: PasoTeleportDash(presa); break;
                case A_RAYO_GIGANTE: PasoRayoGigante(presa); break;
                case A_PALABRAS_CORTADAS: PasoPalabrasCortadas(presa); break;
                case A_PORTAL_TRIO: PasoPortalTrio(presa); break;
                case A_HIJAS_DE_LA_CORONA: PasoHijasDeLaCorona(presa); break;
                case A_JUICIO_SOLAR: PasoJuicioSolar(presa); break;    // v6.205: los soles del arsenal
                case A_FILO_QUE_PERSIGUE: PasoFiloQuePersigue(presa); break;   // v6.210: quieto + la runa que caza
                case A_SENTENCIA_RC2: PasoSentenciaRC2(presa); break;          // v6.210: EL DEVASTADOR
                case A_REPOSO: PasoReposo(presa); break;
                case A_RUEDA_SOLAR: PasoRuedaSolar(presa); break;                // v6.246: la rueda solar (fase 1)
            }
            _mPaso++;

            // (4) LA LEY DE LA VISTA (la carta: jamás fuera de pantalla)
            MantenerseVisible(presa);

            // (5) LA CORONA VIVE (los tentáculos propios — renace si cayó)
            DirigirTentaculos(presa);
        }

        // ════════════════════════════════════════════════════════════
        //  EL ENCADENADO — el orden de las tres referencias
        // ════════════════════════════════════════════════════════════
        private void SiguienteAtaque(Player presa)
        {
            _mPaso = -1;    // el ++ del final de PasoDelDivino lo deja en 0 para el primer tick
            _mGolpeActual = 0;
            // v6.217 — la bandera de la sentencia muere con su ataque: un
            // estado nuevo es una ACTIVACIÓN nueva (nunca hereda el disparo
            // del que acabó, aunque un cine lo interrumpiera antes del paso 20)
            _mSentenciaYaFirmada = false;
            DespedirLasFiguras();   // v6.203: las figuras del ataque que acaba se disuelven en 24 t
            byte eleccion;
            if (_mFaseVida == 1)
            {
                // v6.210 — EL CATECISMO DURO (la carta: «demasiado fácil y
                // poco agresivo»): el ciclo fijo de la referencia 1 SIN
                // respiros entre platos (el REPOSO ya no está en la ronda:
                // solo abre la pelea) y con el FILO que persigue cerrando
                // cada vuelta — la lección que el jugador aprende YA muerde.
                eleccion = _mAtaque switch
                {
                    A_REPOSO => A_LANZAS_PREDICTIVAS,
                    A_LANZAS_PREDICTIVAS => A_ESPIRAL_DE_LETRAS,
                    A_ESPIRAL_DE_LETRAS => A_OJOS_DEL_SELLO,
                    A_OJOS_DEL_SELLO => A_LETRAS_CAZADORAS,
                    A_LETRAS_CAZADORAS => A_LLUVIA_DE_RUNAS,
                    A_LLUVIA_DE_RUNAS => A_CINCO_EMBESTIDAS,
                    A_CINCO_EMBESTIDAS => A_JAULA_Y_HAZ,
                    A_JAULA_Y_HAZ => A_FILO_QUE_PERSIGUE,
                    _ => A_CINCO_EMBESTIDAS,
                };
                // v6.246 — LA RUEDA SOLAR TOMA ESTE TURNO: estaba pedida y el
                // ataque anterior ya terminó. Guarda cuál era para volver a él.
                if (_mRuedaPendiente && _mAtaque != A_RUEDA_SOLAR)
                {
                    _mRuedaPendiente = false;
                    _mRuedaDada = true;
                    _mAtaqueInterrumpido = _mAtaque;
                    eleccion = A_RUEDA_SOLAR;
                }
            }
            else
            {
                // EL POOL ALEATORIO (la referencia 1 en fase 2 + el dragón +
                // la carta): todo el arsenal, sin repetir el que acaba de salir.
                // v6.210 — LA SENTENCIA RC2 entra al POOL desde la fase 2
                // (aleatoria, como pide la carta) y LA TRAMPA ESPIRAL toma el
                // sitio del látigo; la página giratoria ya no existe.
                byte[] pool;
                if (_mFaseVida == 2)
                {
                    pool = _mTentaculos > 0
                        ? new byte[] { A_LANZAS_PREDICTIVAS, A_LETRAS_CAZADORAS, A_ESPIRAL_DE_LETRAS, A_OJOS_DEL_SELLO,
                            A_LLUVIA_DE_RUNAS, A_CINCO_EMBESTIDAS, A_JAULA_Y_HAZ, A_BULLET_ESTRELLA,
                            A_TENTACULOS_CIERRAN, A_ESPIRAL_INVERTIDA, A_ANILLOS_RUNICOS, A_TELEPORT_DASH,
                            A_PALABRAS_CORTADAS, A_PORTAL_TRIO, A_HIJAS_DE_LA_CORONA,
                            A_JUICIO_SOLAR, A_FILO_QUE_PERSIGUE }
                        : new byte[] { A_LANZAS_PREDICTIVAS, A_LETRAS_CAZADORAS, A_ESPIRAL_DE_LETRAS, A_OJOS_DEL_SELLO,
                            A_LLUVIA_DE_RUNAS, A_CINCO_EMBESTIDAS, A_JAULA_Y_HAZ, A_BULLET_ESTRELLA,
                            A_ESPIRAL_INVERTIDA, A_ANILLOS_RUNICOS, A_TELEPORT_DASH,
                            A_PALABRAS_CORTADAS, A_PORTAL_TRIO, A_HIJAS_DE_LA_CORONA,
                            A_JUICIO_SOLAR, A_FILO_QUE_PERSIGUE };
                }
                else
                {
                    // LA DESESPERACIÓN: solo lo letal, todo más rápido (errático —
                    // la carta): embestidas, estrella, anillos, teleport, el rayo
                    // gigante, las palabras, la espiral invertida y (si la corona
                    // vive) la trampa espiral — la sentencia RC2 y el filo también.
                    pool = _mTentaculos > 0
                        ? new byte[] { A_CINCO_EMBESTIDAS, A_BULLET_ESTRELLA, A_ANILLOS_RUNICOS,
                            A_TELEPORT_DASH, A_RAYO_GIGANTE, A_PALABRAS_CORTADAS, A_ESPIRAL_INVERTIDA,
                            A_TENTACULOS_CIERRAN, A_FILO_QUE_PERSIGUE, A_PORTAL_TRIO,
                            A_HIJAS_DE_LA_CORONA, A_JUICIO_SOLAR }
                        : new byte[] { A_CINCO_EMBESTIDAS, A_BULLET_ESTRELLA, A_ANILLOS_RUNICOS,
                            A_TELEPORT_DASH, A_RAYO_GIGANTE, A_PALABRAS_CORTADAS, A_ESPIRAL_INVERTIDA,
                            A_FILO_QUE_PERSIGUE, A_PORTAL_TRIO, A_JUICIO_SOLAR };
                }
                // v6.203 — LA PRESENTACIÓN DE LA CORONA … murió con la página
                // giratoria (v6.210: la corona ya no se muestra; su
                // presentación ES el primer ataque de trampa).
                do { eleccion = pool[Main.rand.Next(pool.Length)]; }
                while (eleccion == _mAtaque && pool.Length > 1);
            }
            _mAtaque = eleccion;
            NPC.netUpdate = true;
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// v6.247 — EL GRITO DEL CAMBIO DE FASE. Cada fase tiene UN grito (el de la
        /// fase 1 suena con la mirada del nacimiento, en Nacer); pedir el de una fase ya
        /// gritada no hace nada. Las ondas que ocupan todo el mapa viven en GritoDeFase.
        /// </summary>
        private void DetonarElGrito(int fase)
        {
            if (fase <= _mGritoFase) return;
            _mGritoFase = fase;
            global::AethonModPrueba.Content.VFX.GritoDeFase.Detonar(NPC.Center, fase);
        }

        //  LOS CINES DE FASE (la carta) — cámara, bruma, tentáculos, rugido
        // ════════════════════════════════════════════════════════════
        private void EntrarCineFase(Player presa, int fase)
        {
            _mAtaque = A_REPOSO; _mPaso = 0;
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
            AnunciarFaseDivina(presa, fase);
            DetonarElGrito(fase);   // v6.247 — EL GRITO DEL CAMBIO DE FASE (las ondas que ocupan todo el mapa)
            if (!Main.dedServ)
            {
                global::AethonModPrueba.Content.Coreografia.CamaraCine.Enfocar(NPC.Center, fase == 2 ? 2.2f : 3.4f);
                // v6.201: la bruma se dibuja en DibujarLaBruma (PreDraw), no desde la lógica.
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.5f), NPC.Center);
            // v6.201 — el cruce limpia TODO lo que el dios tenía en el aire
            // (la familia nueva también: antes solo moría el Arsenal viejo)
            LimpiarLaFamiliaDelSello();

            if (fase == 2)
            {
                // EL 66%: LOS 5 TENTÁCULOS (la carta) — nacen del CENTRO del jefe
                // (v6.210: ya PLEGADOS — la corona no se muestra; su
                // presentación es el primer ataque de LA TRAMPA ESPIRAL)
                _mTentaculos = 5;
                NacerTentaculos(presa, 5);
                // v6.249 — LA FASE 2 YA NO CONVOCA AL RECUERDO (la carta: «al
                // usar a Aethon Recuerdo debe usarse en la cinemática de
                // ataque de las geometrías»): el dios los saca al arrancar su
                // definitivo (AethonSelladoDefinitivo.DefConvocarALosRecuerdos;
                // desde la v6.250 son dos: el de luz y el oscuro).
                // v6.252 — LA IRA DE LA FASE 2 MURIÓ (la carta de hoy: el cine
                // de ataque se hace UNA sola vez y 10 s después de llegar a la
                // FASE 3): aquí ya no arranca ningún reloj de iras.
            }
            else
            {
                // EL 33%: EL RUGIDO (3 s) — al terminar nacen TODOS
                _mRugido = 180;
                SonarJefe("Sellado_Rugido", 1.0f);   // v6.205: el rugido del sello con SU SFX
                // v6.252 — LA ÚNICA IRA ARRANCA AQUÍ (la carta de hoy: 10 s
                // después de llegar a la fase 3). El reloj nace con la fase:
                // el rugido de 3 s vive DENTRO de la espera y, al cumplirse
                // IRA_FASE3_DESPUES ticks del cruce, EL DEFINITIVO (una sola
                // vez por pelea). La sentencia inmediata del umbral (la que
                // disparaba el definitivo al acabar el rugido) MURIÓ con ella.
                _mIraFase3Arranque = (int)NPC.ai[1];
                _mIraFase3Dada = false;
            }
        }

        /// <summary>v6.234 — LA SENTENCIA DEL UMBRAL ES EL ATAQUE DEFINITIVO
        /// (la carta: «el ataque de Aethon sellado ira de un ser exterior debe
        /// ser un ataque definitivo […] no debe ser lanzado tan seguido, además
        /// que también tenga las geometrías como ataque definitivo»). El umbral
        /// de vida se firma como siempre (la bandera viaja, y el temblor y la
        /// viñeta del cambio de fase siguen), pero lo que nace ya no es un rayo
        /// suelto: es EL DEFINITIVO (AethonSelladoDefinitivo.cs). Devuelve true
        /// si acaba de nacer; false si espera al enfriamiento (el ataque que
        /// siga en el pool hace compañía mientras).</summary>
        private bool FirmarLaSentenciaDelUmbral(Player presa)
        {
            if (_mSentenciaPendiente <= 0) return false;
            int umbral = _mSentenciaPendiente;
            _mSentenciaPendiente = 0;
            if (presa == null || !presa.active || presa.dead) return false;
            // v6.241 — la segunda mitad repetía la primera: EsHost ya es
            // «no soy un cliente de multijugador».
            if (!EsHost) return false;
            // v6.217 — la bandera dice la verdad: la sentencia del umbral YA
            // se firmó (se firma al arrancar, no antes).
            _mSentenciaYaFirmada = true;
            if (!Main.dedServ)
            {
                Pantalla.Vineta(0.32f, 2.0f);
            }
            // «No debe ser lanzado tan seguido»: nunca antes de
            // ENFRIAMIENTO_DEL_DEFINITIVO ticks del anterior. (v6.251 — el
            // TOPE de un uso por pelea murió con MAXIMO_DE_DEFINITIVOS: la
            // carta manda una ira cada 60 s en la fase 2; este es el otro
            // disparador, el cruce del 33 % de siempre.)
            if (EnfriamientoDelDefinitivoCumplido)
            {
                // v6.234 — igual que la sentencia pendiente: la primera fase corre
                // en este mismo tick (el reloj nace en 0, no en −1)
                IniciarElDefinitivo(presa, umbral);
                PasoDelDefinitivo(presa);
                return true;
            }
            _mDefPendiente = umbral;   // espera su hueco
            NPC.netUpdate = true;
            return false;
        }

        private void PasoRugido(Player presa)
        {
            NPC.velocity *= 0.90f;
            NPC.Center = Vector2.Lerp(NPC.Center, presa.Center + new Vector2(0f, -260f), 0.03f);
            if (!Main.dedServ)
            {
                // v6.201: el temblor del rugido ya NO mueve Main.screenPosition a mano
                // (es la cámara de la casa: Pantalla.Sacudir) y la bruma se dibuja en el PreDraw.
                // LA CAMPANA (sube a 5% y baja a 0 — la cura del bug de la v6.199)
                float avance = 1f - _mRugido / 180f;
                RugidoSelladoDistorsion = 0.05f * (avance < 0.5f ? avance * 2f : (1f - avance) * 2f);
            }
            _mRugido--;
            if (_mRugido == 0)
            {
                // AL TERMINAR: todos los tentáculos desbloqueados (la carta)
                // v6.205 — EL TOPE DE 10 (la carta: «limita el numero maximo
                // a 10»): el despertar sigue sumando, pero la corona NUNCA
                // pasa de 10 sombras (NacerTentaculos también lo acota).
                int nivel = Systems.DespertarGrimorio.NivelDe(presa);
                int extra = System.Math.Max(0, System.Math.Min(nivel - 5, 10));
                _mTentaculos = System.Math.Min(5 + extra, 10);
                // v6.206 — LA CORONA VIEJA MUERE PRIMERO (la caza del arnés:
                // el rugido de la fase 3 renacía la corona SIN matar las 7
                // sombras que ya vivían → 12 vivas, pasado el tope de 10).
                // La corona COMPLETA nace del rugido: las viejas se pliegan.
                RecogerLaCoronaViva();
                NacerTentaculos(presa, _mTentaculos);
                // (v6.249 — el rugido ya no desata al Recuerdo: vive solo en
                //  la cinemática de las geometrías del definitivo)
                // (v6.210 — la presentación estirada murió: la corona nueva
                //  nace PLEGADA, escondida en el dios)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                // v6.252 — LA SENTENCIA INMEDIATA MURIÓ (la carta de hoy: la
                // cinematográfica de ataque se hace UNA sola vez y 10 s
                // después de LLEGAR a la fase 3 — no al acabar el rugido).
                // El rugido acaba y la coreografía sigue; el reloj de la
                // única ira (armado en EntrarCineFase(3)) la dispara. La
                // firma queda de válvula: si algo raro llegara a pedir una
                // sentencia, se comporta como siempre.
                if (FirmarLaSentenciaDelUmbral(presa)) _mAtaque = A_DEFINITIVO;
                else SiguienteAtaque(presa);
                _mPaso = -1;
                NPC.netUpdate = true;
            }
        }

        /// <summary>v6.206 — EL PLEGADO DE LA CORONA VIVA: todas las
        /// sombras del dios se recogen y mueren (el renacimiento del
        /// rugido parte de CERO — el tope de 10 se respeta SIEMPRE).</summary>
        private void RecogerLaCoronaViva()
        {
            if (!EsHost) return;
            int tipo = ModContent.ProjectileType<Sello.SombraDeLaPaginaJefeProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo) continue;
                if (p.ModProjectile is Sello.SombraDeLaPaginaJefeProyectil sombra && sombra.DueñoJefe == NPC.whoAmI)
                    p.Kill();
            }
        }

        // ── LAS SOMBRAS DE LA PÁGINA DEL JEFE (SombraDeLaPaginaJefeProyectil
        //    — la copia del arma, v6.202 — la
        //    cura del bug de la v6.199: NACEN DEL JEFE, PERSIGUEN AL
        //    JUGADOR — el proyectil del arma prestado NO se usa más) ──
        private void NacerTentaculos(Player presa, int cuantos)
        {
            if (!EsHost) return;
            // v6.205 — EL TOPE DE LA CORONA (la carta: «limita el numero
            // maximo a 10»): la corona del dios JAMÁS pasa de 10 sombras.
            cuantos = System.Math.Min(cuantos, 10);
            // v6.202 — LA SOMBRA DE LA PÁGINA DEL JEFE (la carta): los tentáculos
            // del dios son LA COPIA del proyectil del arma (misma piel: la masa
            // lisa y la bruma de la página) adaptada al jefe — sin tocar al arma.
            int tipo = ModContent.ProjectileType<Sello.SombraDeLaPaginaJefeProyectil>();
            int semilla = Main.rand.Next(1, 999999);
            for (int i = 0; i < cuantos; i++)
            {
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    NPC.Center, Vector2.Zero, tipo, DañoDivino(0.45f), 0f, Main.myPlayer);
                if (idx >= 0 && idx < Main.maxProjectiles &&
                    Main.projectile[idx].ModProjectile is Sello.SombraDeLaPaginaJefeProyectil sombra)
                {
                    sombra.Indice = i;
                    sombra.Total = cuantos;
                    sombra.DueñoJefe = NPC.whoAmI;
                    sombra.Semilla = semilla;
                    // v6.210 — LA CORONA NACE PLEGADA (la carta: «quitalas no
                    // necesitan mostrarse»): las sombras viven ESCONDIDAS en el
                    // cuerpo del dios (modo 4) y solo ASOMAN cuando el ataque de
                    // LA TRAMPA ESPIRAL las llama.
                    sombra.ModoSombra = Sello.SombraDeLaPaginaJefeProyectil.MODO_PLEGADA;
                    Main.projectile[idx].netUpdate = true;
                }
            }
            if (cuantos > 0)
                SonarJefe("Sellado_SombrasNacen", 0.85f);   // v6.205: la corona despierta con su SFX
        }

        private void DirigirTentaculos(Player presa)
        {
            if (_mTentaculos <= 0) return;
            // v6.210 — LA CORONA YA NO SE MUESTRA NI SE RENACE EN VIVO: las
            // sombras viven plegadas dentro del dios (invisibles) y solo
            // existen para el ataque de LA TRAMPA.
            // v6.241 — el comentario seguía diciendo que el jugador podía
            // MATAR las sombras en una trampa y que el dios volvía a parir la
            // corona por eso. No puede: la sombra es un proyectil hostil (no
            // amistoso) y nada del mod deja al jugador destruir uno; solo se
            // apagan por orden del dios o cuando él desaparece. El renacimiento
            // de abajo se queda como red de seguridad.
            int tipo = ModContent.ProjectileType<Sello.SombraDeLaPaginaJefeProyectil>();
            // v6.241 — LA CORONA YA NO SE CUENTA ENTERA EN CADA TICK: el
            // recuento solo se comparaba con cero, así que basta con
            // encontrar la primera sombra viva y romper el bucle.
            bool haySombraViva = false;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.type == tipo && p.hostile) { haySombraViva = true; break; }
            }
            if (!haySombraViva && _mRugido == 0 && NPC.life > NPC.lifeMax * 0.10f && EsHost
                && _mAtaque != A_TENTACULOS_CIERRAN)
                NacerTentaculos(presa, _mTentaculos);
        }

        // (v6.210 — LAS ÓRDENES DE LA CORONA MURIERON con la página giratoria
        //  y el látigo coreografiado: OrdenarLatigazo, EstirarLasSombras,
        //  SoltarLasSombras y LasPuntas ya nadie las llama — la corona vive
        //  PLEGADA y solo obedece a las órdenes de LA TRAMPA ESPIRAL, que
        //  viven en SombraDeLaPaginaJefeProyectil.OrdenarAsomar/Enredar/Plegarse.)

        // ════════════════════════════════════════════════════════════
        //  LOS PARIDORES — la ÚNICA puerta de los proyectiles del dios
        // ════════════════════════════════════════════════════════════

        /// <summary>
        /// Para un proyectil de la familia del sello: nace DEL DIOS (Jefe =
        /// su whoAmI), hostil de nacimiento, con el reloj en 0. Solo el lado
        /// que lleva la lógica (SP o servidor) paria.
        /// </summary>
        private int Parir<T>(Vector2 pos, Vector2 vel, int daño, float a0 = 0f, float a1 = 0f, float a2 = 0f,
            Action<T> vestir = null) where T : Sello.ProyectilDelSello
        {
            if (!EsHost) return -1;
            int idx = Projectile.NewProjectile(NPC.GetSource_FromThis(), pos, vel,
                ModContent.ProjectileType<T>(), daño, 0f, Main.myPlayer, a0, a1, a2);
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                if (Main.projectile[idx].ModProjectile is T hijo)
                {
                    hijo.Jefe = NPC.whoAmI;
                    vestir?.Invoke(hijo);
                }
                Main.projectile[idx].netUpdate = true;
            }
            return idx;
        }

        /// <summary>LA LETRA: la bala de la familia (una runa brillante).
        /// `giro` > 0 curva fija; &lt; 0 caza a la presa tras 30 t; 0 vuela recta.</summary>
        private void Letra(Vector2 pos, Vector2 vel, float modificador, byte tinte = RUNA_ORO, float escala = 1f,
            float giro = 0f, byte alfabeto = GLIFO_VACIO)
            => Parir<Sello.RunaDelSelloProyectil>(pos, vel, DañoDivino(modificador), 0f, vel.Length(), giro,
                r => { r.Tinte = tinte; r.Escala = escala; r.Alfabeto = alfabeto; });

        /// <summary>EL FUTURO de la presa: dónde estará en `ticks` si no
        /// cambia de rumbo (la velocidad se acota: la predicción jamás se
        /// va de la vista).</summary>
        private static Vector2 Prediccion(Player presa, float ticks)
        {
            Vector2 v = presa.velocity;
            if (v.LengthSquared() > 22f * 22f) v = v * (22f / v.Length());
            return presa.Center + v * ticks;
        }

        /// <summary>LA RUNA PESADA: el tiro parabólico EXACTO que pasa por
        /// `futuro` en `vuelo` ticks y allí estalla en letras.</summary>
        private void LanzarRunaPesada(Vector2 futuro, float vuelo)
        {
            const float gravedad = 0.26f;
            Vector2 delta = futuro - NPC.Center;
            Vector2 vel = new Vector2(delta.X / vuelo, delta.Y / vuelo - 0.5f * gravedad * vuelo);
            Parir<Sello.RunaPesadaProyectil>(NPC.Center, vel, DañoDivino(0.7f), 0f, gravedad, vuelo, r => r.Objetivo = futuro);
        }

        /// <summary>EL HAZ CONCENTRADO del dios: nace en su centro y barre.</summary>
        private void LanzarHaz(float rumbo, float giro, float largo, float vida, float modificador)
        {
            int idx = Parir<Sello.HazDelSelloProyectil>(NPC.Center, Vector2.Zero, DañoDivino(modificador),
                0f, giro, largo, h => { h.Angulo0 = rumbo; });
            if (idx >= 0 && idx < Main.maxProjectiles) Main.projectile[idx].timeLeft = (int)vida;
        }

        /// <summary>
        /// LA FIGURA (v6.203 — la carta: «tomaran una forma geometrica siguiendo
        /// el movimiento de esa geometria»): `cuenta` runas que ocupan su sitio
        /// en la geometría analítica — círculo que se expande · espiral ·
        /// espiral invertida · rosa. En las espirales `brazos` es el número de
        /// brazos (el asiento reparte ranura y brazo); en la rosa, los pétalos.
        /// </summary>
        private void LanzarFigura(byte figura, Vector2 ancla, int cuenta, int brazos, float sentido,
            byte tinte, byte alfabeto, float escala = 1.15f, Vector2[] puntas = null, int vuelo = 0)
        {
            if (!EsHost || cuenta <= 0) return;
            // v6.210 — SIN PUNTAS: la página giratoria murió y con ella las
            // puntas de la corona; las figuras nacen del propio ANCLA.
            puntas = null;
            float giro0 = Main.rand.NextFloat(MathHelper.TwoPi);
            int porBrazo = brazos > 0 ? (cuenta + brazos - 1) / brazos : cuenta;
            for (int k = 0; k < cuenta; k++)
            {
                int brazo = brazos > 0 ? k % brazos : 0;
                int slot = brazos > 0 ? k / brazos : 0;
                int slots = brazos > 0 ? porBrazo : cuenta;
                float ang0 = giro0;
                int totalBrazos = System.Math.Max(1, brazos);
                // nacen ya REPARTIDAS en círculo (jamás apiladas sobre el ancla; el
                // radio crece con la cuenta: 24 runas a 60 px nacían encimadas)
                Vector2 cuna = ancla + (giro0 + k * MathHelper.TwoPi / cuenta).ToRotationVector2()
                    * System.Math.Max(60f, cuenta * 3.4f);
                int miVuelo = vuelo;
                Parir<Sello.RunaFiguradaProyectil>(cuna, Vector2.Zero, DañoDivino(0.55f), 0f, 0f, 0f, f =>
                {
                    f.Figura = figura;
                    f.Ancla = ancla;
                    f.Origen = cuna;
                    f.Vuelo = miVuelo;
                    f.Slot = slot;
                    f.Slots = System.Math.Max(1, slots);
                    f.Brazo = brazo;
                    f.Brazos = totalBrazos;
                    f.Sentido = sentido;
                    f.Angulo0 = ang0;
                    f.Tinte = tinte;
                    f.Alfabeto = alfabeto;
                    f.Escala = escala;
                });
            }
        }

        // ════════════════════════════════════════════════════════════
        //  v6.221 — LA DENSIDAD DEL DIOS. LA LETRA: «el jefe Aethon
        //  Sellado necesita lanzar un numero mayor de proyectiles».
        //
        //  Cada ráfaga, anillo y figura lleva MÁS letras según la fase de
        //  vida: ×1,5 con la vida entera, ×1,75 por debajo del 66 % y ×2
        //  por debajo del 33 % (y nunca menos de una letra más que antes).
        //  Se multiplican LOS TAMAÑOS de cada tanda; las cadencias, los
        //  avisos y la duración de los ataques NO cambian: el dios lanza
        //  más de golpe, no más deprisa. Los abanicos conservan SU ÁNGULO
        //  TOTAL (las letras salen más juntas), los anillos reparten las
        //  letras por todo el círculo y las figuras conservan SU GEOMETRÍA
        //  (más runas por brazo). El dibujo lo aguanta la familia: desde
        //  esta versión se pinta entera en UN lote por fotograma
        //  (ProyectilDelSello — el líder pinta a todos).
        //
        //  LA VÁLVULA: si ya viven 600 letras de la familia (el juego
        //  solo tiene 1000 asientos de proyectil y en él caben más cosas),
        //  las tandas vuelven a su tamaño de siempre hasta que baje la
        //  marea — el dios nunca llena la casa.
        // ════════════════════════════════════════════════════════════
        /// <summary>El multiplicador de letras de la fase del dios (1,5 · 1,75 · 2).</summary>
        internal static float DensidadDe(NPC dios)
        {
            if (dios == null || dios.lifeMax <= 0) return 1.5f;
            float frac = (float)dios.life / dios.lifeMax;
            return frac <= 0.33f ? 2f : frac <= 0.66f ? 1.75f : 1.5f;
        }

        /// <summary>`cantidad` letras con la densidad `densidad` (nunca menos de una más).</summary>
        internal static int Densos(float densidad, int cantidad)
            => System.Math.Max(cantidad + 1, (int)(cantidad * densidad + 0.5f));

        private const int TOPE_DENSIDAD = 600;
        private uint _mDensidadTick = uint.MaxValue;
        private int _mFamiliaVivos;

        /// <summary>Cuántos miembros de la familia del sello viven (contados una vez por tick).</summary>
        private int FamiliaViva()
        {
            if (_mDensidadTick != Main.GameUpdateCount)
            {
                _mDensidadTick = Main.GameUpdateCount;
                int vivos = 0;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p != null && p.active && p.ModProjectile is Sello.ProyectilDelSello) vivos++;
                }
                _mFamiliaVivos = vivos;
            }
            return _mFamiliaVivos;
        }

        /// <summary>El tamaño de la tanda de este dios ahora (con la válvula de la casa).</summary>
        private int Densos(int cantidad)
        {
            if (FamiliaViva() >= TOPE_DENSIDAD) return cantidad;
            return Densos(DensidadDe(NPC), cantidad);
        }

        /// <summary>El paso angular de un abanico de `puntas` letras que conserva un ángulo total de `total` rad.</summary>
        private static float PasoDelAbanico(int puntas, float total)
            => puntas > 1 ? total / (puntas - 1) : 0f;

        /// <summary>v6.221 — EL ABANICO de letras: `puntas` letras de `tinte` repartidas
        /// entre `desde` y `desde + total` rad. Con `alterna` la curva va alternada
        /// (derecha · izquierda), como los abanicos viejos de la casa.</summary>
        private void Abanico(float desde, float total, int puntas, float rapidez, float modificador,
            byte tinte, float escala, float curva, byte alfabeto, bool alterna = true)
        {
            if (puntas <= 0) return;
            float paso = PasoDelAbanico(puntas, total);
            for (int k = 0; k < puntas; k++)
            {
                bool par = k % 2 == 0;
                Letra(NPC.Center, (desde + k * paso).ToRotationVector2() * rapidez, modificador,
                    tinte, escala, curva * (alterna ? (par ? 1f : -1f) : 1f), alfabeto);
            }
        }

        /// <summary>v6.221 — LA CORONA (anillo) de `puntas` letras alrededor del dios,
        /// repartidas por todo el círculo, alternando oro (a `rapidez`) y violeta
        /// (a `rapidez + salto`).</summary>
        private void Corona(int puntas, float rapidez, float salto, float giro, float modificador, float curva)
        {
            if (puntas <= 0) return;
            for (int s = 0; s < puntas; s++)
            {
                float ang = s * MathHelper.TwoPi / puntas + giro;
                bool oro = s % 2 == 0;
                Letra(NPC.Center, ang.ToRotationVector2() * (rapidez + (oro ? 0f : salto)), modificador,
                    oro ? RUNA_ORO : RUNA_VIOLETA, 1.0f, curva * (oro ? 1f : -1f),
                    oro ? GLIFO_VACIO : GLIFO_ABISMO);
            }
        }

        // ════════════════════════════════════════════════════════════
        //  LOS ATAQUES (la mezcla — cada uno con su referencia)
        // ════════════════════════════════════════════════════════════

        // ════════════════════════════════════════════════════════════
        //  v6.246 — LAS TRES COREOGRAFÍAS DE FASE
        // ════════════════════════════════════════════════════════════
        // LA RUEDA SOLAR (fase 1): el dios se planta, carga media (45 t) y
        // desde entonces cada 12 t lanza un abanico de cinco rayos; cada
        // abanico gira 0,13 radianes y vuela un poco más rápido que el anterior
        // (ocho abanicos = cuarenta rayos). Al tick 75 enciende los dos haces
        // anclados a sus anillos; al 200 devuelve el turno al ciclo fijo.
        private const int RUEDA_CARGA = 45;
        private const int RUEDA_CADA = 12;
        private const int RUEDA_ANDANADAS = 8;
        private const int RUEDA_HACES = 75;
        private const int RUEDA_FIN = 200;

        private void PasoRuedaSolar(Player presa)
        {
            NPC.velocity = Vector2.Zero;
            if (_mPaso == 0)
            {
                SonarJefe("Sellado_SombrasNacen", 1.0f);
                if (!Main.dedServ)
                {
                    Pantalla.Flash(new Color(255, 186, 84), 0.5f, 0.45f);
                }
            }
            if (_mPaso < RUEDA_CARGA && !Main.dedServ && Main.rand.NextBool(2))
            {
                // LA CARGA: polvo dorado que cae hacia el centro del dios
                Vector2 borde = NPC.Center + Main.rand.NextVector2CircularEdge(130f, 130f);
                Dust d = Dust.NewDustPerfect(borde, DustID.GoldFlame, (NPC.Center - borde) * 0.02f, 120, new Color(255, 200, 100), 0.8f);
                d.noGravity = true;
            }
            int abanico = _mPaso - RUEDA_CARGA;
            if (abanico >= 0 && abanico % RUEDA_CADA == 0 && abanico / RUEDA_CADA < RUEDA_ANDANADAS)
            {
                int n = abanico / RUEDA_CADA;
                float angulo = (presa.Center - NPC.Center).ToRotation() + n * 0.13f;
                for (int i = 0; i < 5; i++)
                {
                    LanzarRayoSolar(NPC.Center + angulo.ToRotationVector2() * 40f, angulo + (i - 2) * 0.17f, 9.5f + n * 0.35f);
                }
                SonarJefe("Sellado_TentaculoNace", 0.5f, 0.4f);
            }
            if (_mPaso == RUEDA_HACES)
            {
                LanzarHazSolar(presa, 0);
                LanzarHazSolar(presa, 1);
            }
            if (_mPaso >= RUEDA_FIN)
            {
                _mAtaque = _mAtaqueInterrumpido;   // vuelve al ataque que cortó…
                SiguienteAtaque(presa);            // …y el ciclo sigue con el que venía después
            }
        }

        /// <summary>Un rayo solar recto (la munición guardada de la v6.183): nace solo en el lado que lleva la lógica.</summary>
        private int LanzarRayoSolar(Vector2 desde, float angulo, float velocidad)
        {
            if (!EsHost) return -1;
            return Projectile.NewProjectile(NPC.GetSource_FromThis(), desde, angulo.ToRotationVector2() * velocidad,
                ModContent.ProjectileType<RayoSolarSelladoProyectil>(), DañoDivino(0.6f), 0f, Main.myPlayer);
        }

        /// <summary>Un haz solar anclado a un anillo del dios (el dueño es la presa: el haz la sigue despacio).</summary>
        private int LanzarHazSolar(Player presa, int indice)
        {
            if (!EsHost) return -1;
            return Projectile.NewProjectile(NPC.GetSource_FromThis(), NPC.Center, Vector2.Zero,
                ModContent.ProjectileType<HazSolarSelladoProyectil>(), DañoDivino(0.8f), 0f, presa.whoAmI, NPC.whoAmI, indice, 0f);
        }

        // (v6.249 — LA CONVOCATORIA DE LA FASE 2 MURIÓ: PasoRecuerdoConvocado,
        //  NacerElRecuerdo y DesatarAlRecuerdo vivían aquí. Los Recuerdos del
        //  dios nacen ahora al arrancar su definitivo y se meten en el dios
        //  justo antes del final: AethonSelladoDefinitivo.DefConvocarALosRecuerdos.)

        /// <summary>El duelo: el dios se detiene DUELO_DURACION t y puede ser herido mientras tanto.</summary>
        private void PasoDuelo(Player presa)
        {
            NPC.velocity = Vector2.Zero;
            NPC.dontTakeDamage = false;
            if (_mDuelo == DUELO_DURACION)
            {
                SonarJefe("Sellado_Rugido", 0.6f, 0.5f);
                if (!Main.dedServ)
                {
                    Pantalla.Vineta(0.3f, 1.5f);
                }
            }
            _mDuelo--;
            if (_mDuelo <= 0) { _mDuelo = 0; NPC.netUpdate = true; }
        }

        /// <summary>Lo llama un Recuerdo del dios al caer: el dios lo siente (el definitivo no se interrumpe).
        /// <paramref name="quien"/> es el hueco del recuerdo que murió (v6.250: hay dos).</summary>
        internal void PerdioElRecuerdo(int quien)
        {
            if (quien == _mRecuerdoWho) _mRecuerdoWho = -1;
            else if (quien == _mRecuerdoOscuroWho) _mRecuerdoOscuroWho = -1;
            if (_mAtaque != A_DEFINITIVO) { _mAtaque = A_REPOSO; _mPaso = 0; }
            _mDuelo = DUELO_DURACION;
            NPC.netUpdate = true;
        }

        internal static void AvisarPerdidaDelRecuerdo(int quien, int recuerdo)
        {
            if (quien < 0 || quien >= Main.maxNPCs) return;
            if (Main.npc[quien].ModNPC is AethonSellado motor) motor.PerdioElRecuerdo(recuerdo);
        }

        // ── EL REPOSO ELEGANTE (la referencia 3): flota, respira, anuncia ──
        private void PasoReposo(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(
                System.MathF.Sin(Main.GlobalTimeWrappedHourly * 0.6f) * 180f, -280f);
            FlotarHacia(puesto, 0.06f, 0.15f);   // v6.205: el paso acotado (esquivable)
            // v6.252 — LA SENTENCIA DEL UMBRAL YA NO SE PIDE (la carta de hoy:
            // el definitivo sale UNA vez, 10 s después de llegar a la fase 3,
            // por el reloj de EntrarCineFase(3)). El bloque queda de válvula:
            // si algo raro volviera a pedir una sentencia, se firmaría igual.
            if (_mPaso == (_mFaseVida >= 3 ? 20 : 30) && _mSentenciaPendiente > 0)
            {
                // v6.234 — la sentencia del umbral es EL DEFINITIVO; si espera
                // al enfriamiento, el ataque que siga hace compañía
                if (FirmarLaSentenciaDelUmbral(presa)) _mAtaque = A_DEFINITIVO;
                else SiguienteAtaque(presa);
                _mPaso = -1;
                return;
            }
            if (_mPaso >= (_mFaseVida >= 3 ? 20 : 30)) SiguienteAtaque(presa);   // v6.210: el respiro muere (era 48/32)
        }

        // ── LAS LANZAS PREDICTIVAS (ref. 1): tres líneas de runas se
        //    escriben hacia el FUTURO de la presa (y lo re-prueban mientras
        //    se escriben); luego tres astas de runa cruzan esos puntos ──
        private void PasoLanzasPredictivas(Player presa)
        {
            const int cuantasViejas = 3;
            const int senal = 36;
            const int entreViejo = 14;
            if (_mPaso == 0)
            {
                NPC.velocity *= 0.4f;
                // v6.221 — MÁS LANZAS (5 · 5 · 6): nacen en la MISMA ventana de aviso
                // de siempre (el hueco entre lanzas se reparte: la última avisa a los
                // 60–64 t, como antes) y cada una sigue escribiéndose hacia SU futuro.
                _mLanzas = EsHost ? Densos(cuantasViejas) : cuantasViejas;
                _mEntreLanzas = System.Math.Max(4, (cuantasViejas - 1) * entreViejo / System.Math.Max(1, _mLanzas - 1));
                for (int i = 0; i < _mLanzas; i++)
                {
                    float adelanto = 10f + i * _mEntreLanzas;
                    Parir<Sello.LanzaRunicaProyectil>(NPC.Center, Vector2.Zero, 0, 0f,
                        senal + i * _mEntreLanzas, _mFaseVida >= 3 ? 19f : 16f,
                        l => { l.Objetivo = Prediccion(presa, adelanto); l.DañoDeVuelo = DañoDivino(1.0f); });
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.2f), NPC.Center);
            }
            // LA SEÑAL VIVA: mientras se escribe, cada lanza vuelve a mirar el futuro
            if (_mPaso > 0 && _mPaso % 6 == 0 && _mPaso < senal + (_mLanzas - 1) * _mEntreLanzas && EsHost)
                RepuntarLanzas(presa);
            // el dios se aparta a un flanco mientras las astas vuelan
            if (_mPaso > 8)
            {
                Vector2 puesto = presa.Center + new Vector2(NPC.Center.X < presa.Center.X ? -400f : 400f, -200f);
                FlotarHacia(puesto, 0.07f, 0.10f);   // v6.205: el paso acotado (esquivable)
            }
            if (_mPaso >= 150) SiguienteAtaque(presa);
        }

        private void RepuntarLanzas(Player presa)
        {
            int tipo = ModContent.ProjectileType<Sello.LanzaRunicaProyectil>();
            int n = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo) continue;
                if (p.ModProjectile is Sello.LanzaRunicaProyectil lanza && lanza.Jefe == NPC.whoAmI)
                    lanza.Repuntar(Prediccion(presa, 10f + (n++) * _mEntreLanzas));
            }
        }

        // ── LAS LETRAS CAZADORAS (dragón): 4 ráfagas de letras doradas en
        //    abanico con curva alternada + las cazadoras violetas lentas por ráfaga ──
        private void PasoLetrasCazadoras(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(
                NPC.Center.X < presa.Center.X ? -440f : 440f, -150f);
            FlotarHacia(puesto, 0.07f, 0.12f);   // v6.205: el paso acotado (esquivable)
            int cada = _mFaseVida >= 3 ? 28 : 36;
            const int rafagas = 4;
            if (_mPaso > 20 && _mPaso < 20 + cada * rafagas && (_mPaso - 20) % cada == 0)
            {
                float baseAng = (presa.Center - NPC.Center).ToRotation();
                // v6.221 — el abanico dorado conserva SU ÁNGULO (0,52 rad) y lleva
                // 8 · 9 · 10 letras (antes 5)
                Abanico(baseAng - 0.26f, 0.52f, Densos(5), 9f, 0.6f, RUNA_ORO, 1.0f, 0.022f, GLIFO_SOLAR);
                // LAS CAZADORAS: lentas, se vuelven hacia la presa a los 30 t
                // (3 · 4 · 4 en el mismo arco de siempre: ±0,5 rad)
                Abanico(baseAng - 0.5f, 1.0f, Densos(2), 5.5f, 0.6f, RUNA_VIOLETA, 1.25f, -0.028f, GLIFO_ABISMO);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.1f).WithVolumeScale(0.6f), NPC.Center);
            }
            if (_mPaso >= 20 + cada * rafagas + 30) SiguienteAtaque(presa);
        }

        // ── LA ESPIRAL DE LETRAS (ref. 1): 3 brazos (4 en f3) que giran —
        //    el hueco entre brazos es el punto seguro que rota ──
        private void PasoEspiralDeLetras(Player presa)
        {
            NPC.velocity *= 0.94f;
            int brazos = _mFaseVida >= 3 ? 4 : 3;
            int cada = _mFaseVida >= 3 ? 7 : 9;
            _mAnguloEspiral += _mFaseVida >= 3 ? 0.060f : 0.050f;
            if (_mPaso > 16 && _mPaso < 16 + cada * 15 && (_mPaso - 16) % cada == 0)
            {
                // v6.221 — CADA BRAZO ESCUPE UN TÁNDEM: 2 · 3 · 4 letras por brazo
                // según la fase (antes una). Salen por el MISMO rumbo a distinta
                // velocidad: el brazo se alarga y se hace un haz tupido, y el
                // HUECO entre brazos (el punto seguro que rota) conserva su tamaño.
                int tandem = _mFaseVida + 1;
                for (int b = 0; b < brazos; b++)
                {
                    float ang = _mAnguloEspiral + b * MathHelper.TwoPi / brazos;
                    // los brazos alternan violeta (curva a un lado) y oro (al otro)
                    bool violeta = b % 2 == 0;
                    for (int j = 0; j < tandem; j++)
                        Letra(NPC.Center, ang.ToRotationVector2() * (8.2f - j * 1.5f), 0.5f,
                            violeta ? RUNA_VIOLETA : RUNA_ORO, 1.1f, 0.010f * (violeta ? 1f : -1f),
                            violeta ? GLIFO_ABISMO : GLIFO_VACIO);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.1f).WithVolumeScale(0.35f), NPC.Center);
            }
            if (_mPaso >= 16 + cada * 15 + 24) SiguienteAtaque(presa);
        }

        // ── LOS OJOS DEL SELLO (ref. 1): 2/3/4 ojos-esbirro que cazan por
        //    su cuenta. LA REGLA DE LA CASA: el ojo SIEMPRE es un minion
        //    (SirvienteDeOjoSellado), nunca un proyectil-ojo ──
        private void PasoOjosDelSello(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(0f, -340f);
            FlotarHacia(puesto, 0.08f, 0.12f);   // v6.205: el paso acotado (esquivable)
            if (_mPaso == 14 && EsHost)
            {
                int cuantos = _mFaseVida >= 3 ? 4 : _mFaseVida == 2 ? 3 : 2;
                cuantos = System.Math.Min(cuantos, 4 - ContarOjosDelSello());   // máx. 4 vivos por dios
                float ang0 = (presa.Center - NPC.Center).ToRotation();
                for (int o = 0; o < cuantos; o++)
                {
                    float ang = ang0 + (o - (cuantos - 1) * 0.5f) * 0.9f;
                    int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                        ModContent.NPCType<SirvienteDeOjoSellado>(), 0, NPC.whoAmI, 0f, 0f, NPC.target);
                    if (idx >= 0 && idx < Main.maxNPCs)
                    {
                        Main.npc[idx].velocity = ang.ToRotationVector2() * 7f;
                        Main.npc[idx].damage = DañoDivino(0.5f);
                        Main.npc[idx].netUpdate = true;
                    }
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.45f), NPC.Center);
            }
            if (_mPaso >= 110) SiguienteAtaque(presa);
        }

        private int ContarOjosDelSello()
        {
            int tipo = ModContent.NPCType<SirvienteDeOjoSellado>();
            int vivos = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI) vivos++;
            }
            return vivos;
        }

        // ── LA LLUVIA DE RUNAS (dragón): la lluvia lenta de letras solares
        //    + las RUNAS PESADAS que suben, caen sobre el FUTURO de la presa
        //    y ESTALLAN allí en letras doradas ──
        private void PasoLluviaDeRunas(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(-230f * NPC.direction, -240f);
            if (_mPaso < 34) FlotarHacia(puesto, 0.09f, 0.15f);   // v6.205: el paso acotado (esquivable)
            else NPC.velocity *= 0.96f;
            int cada = _mFaseVida >= 3 ? 4 : 6;
            if (_mPaso > 34 && _mPaso < 118 && (_mPaso - 34) % cada == 0)
            {
                float baseAng = (presa.Center - NPC.Center).ToRotation();
                // v6.221 — el abanico conserva SU ÁNGULO (0,6 rad) y lleva 8 · 9 · 10 letras (antes 5)
                Abanico(baseAng - 0.30f, 0.60f, Densos(5), 6.4f, 0.5f, RUNA_ORO, 1.0f, 0f, GLIFO_SOLAR);
            }
            int cadaPesada = _mFaseVida >= 3 ? 20 : 30;
            if (_mPaso > 40 && _mPaso < 118 && (_mPaso - 40) % cadaPesada == 0)
            {
                // TRES TANDAS de runas pesadas: cada una más lejos en el futuro
                // (v6.221: 3 · 4 · 4 por tanda en vez de dos, repartidas por el mismo ancho de ±70 px)
                float volada = (_mPaso - 40) / cadaPesada;     // 0 · 1 · 2
                float vuelo = _mFaseVida >= 3 ? 46f : 62f;
                int pesadas = Densos(2);
                for (int k = 0; k < pesadas; k++)
                {
                    float lado = (k - (pesadas - 1) * 0.5f) * (140f / (pesadas - 1));
                    LanzarRunaPesada(Prediccion(presa, vuelo + volada * 16f) + new Vector2(lado, 0f), vuelo);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.45f), NPC.Center);
            }
            if (_mPaso >= 170) SiguienteAtaque(presa);
        }

        // ── LAS CINCO EMBESTIDAS (refs. 1+2): cada una anunciada por el
        //    rugido, dejando letras a su paso ──
        private void PasoCincoEmbestidas(Player presa)
        {
            int telegrafo = 26;
            int duracion = telegrafo + 34;
            int t = _mPaso - _mGolpeActual * duracion;
            if (t < 0) { SiguienteAtaque(presa); return; }
            if (t == 0 || _mPuntoFuturo == Vector2.Zero)   // el «o» es la red: jamás un rumbo a (0,0)
            {
                _mPuntoFuturo = Prediccion(presa, 20f);
                NPC.velocity *= 0.3f;
            }
            else if (t < telegrafo)
            {
                // EL RUGIDO que anuncia (la referencia 2): frena mirando el punto
                // v6.210 — LA LEY TAMBIÉN EN EL RUGIDO (la caza del arnés: este
                // Lerp directo corría a 24 px/t cuando el dios venía de lejos
                // — el RC2 y la retirada de la trampa lo dejan a 600+ px y el
                // 5 % de esa distancia pisaba el tope del corredor). El deseo
                // se ACOTA a VELOCIDAD_MAX antes del Lerp: el dios frena
                // mirando, pero jamás corre más que el jugador.
                Vector2 atras = _mPuntoFuturo + (_mPuntoFuturo - NPC.Center)
                    .SafeNormalize(-Vector2.UnitY) * -120f;
                Vector2 deseo = (atras - NPC.Center) * 0.05f;
                if (deseo.LengthSquared() > VELOCIDAD_MAX * VELOCIDAD_MAX)
                    deseo = Vector2.Normalize(deseo) * VELOCIDAD_MAX;
                NPC.velocity = Vector2.Lerp(NPC.velocity, deseo, 0.2f);
            }
            else if (t == telegrafo)
            {
                Vector2 rumbo = (_mPuntoFuturo - NPC.Center).SafeNormalize(Vector2.UnitX);
                // v6.205 — LA EMBESTIDA TAMBIÉN RESPETA LA LEY: 32/25 px/t
                // pasaba al corredor con botas; 16/13 lo mantiene letal de
                // cerca pero ESQUIVABLE de lejos (la carta de la distancia).
                NPC.velocity = rumbo * (_mFaseVida >= 3 ? 16f : 13f);
                SonarJefe("Sellado_LatigazoDoble", 0.55f, pitch: 0.3f);
                // v6.221 — EL EMPUJÓN DEL ARRANQUE: una corona lenta de letras
                // (8 · 9 · 10) nace del dios al partir — se lee como el estallido
                // de la embestida y se esquiva quedándose entre sus radios
                if (EsHost) Corona(Densos(5), 4.2f, 3.5f, rumbo.ToRotation(), 0.4f, 0.012f);
            }
            else if (t < duracion)
            {
                NPC.velocity *= 0.978f;
                // DEJA letras a su paso (el rastro de la referencia 1)
                // v6.221 — un PAR de letras por gota (las dos orillas del rastro)
                if (t % 12 == 0 && EsHost)
                {
                    Vector2 rumbo = NPC.velocity.SafeNormalize(Vector2.UnitX);
                    Vector2 orilla = new Vector2(-rumbo.Y, rumbo.X) * 16f;
                    Letra(NPC.Center - orilla, rumbo * 2.2f, 0.45f, RUNA_ORO, 0.9f, 0.02f, GLIFO_SOLAR);
                    Letra(NPC.Center + orilla, rumbo * 2.2f, 0.45f, RUNA_ORO, 0.9f, 0.02f, GLIFO_SOLAR);
                }
                if (t == duracion - 1)
                {
                    _mGolpeActual++;
                    if (_mGolpeActual >= (_mFaseVida >= 3 ? 7 : 5)) SiguienteAtaque(presa);
                }
            }
        }

        // ── LA JAULA Y EL HAZ (ref. 1): el anillo de letras violetas
        //    alrededor de la presa que se cierra despacio, y el HAZ
        //    CONCENTRADO que barre desde el dios ──
        private void PasoJaulaYHaz(Player presa)
        {
            if (_mPaso == 16 && EsHost)
            {
                // v6.221 — la jaula lleva 21 · 25 · 32 letras (antes 14/16): el
                // anillo alrededor de la presa se cierra más tupido
                int cuantos = Densos(_mFaseVida >= 3 ? 16 : 14);
                float giro0 = (presa.Center - NPC.Center).ToRotation() + 0.11f;
                for (int a = 0; a < cuantos; a++)
                {
                    float ang = giro0 + a * MathHelper.TwoPi / cuantos;
                    Letra(presa.Center + ang.ToRotationVector2() * 400f, -ang.ToRotationVector2() * 2.0f, 0.5f,
                        RUNA_VIOLETA, 1.1f, 0f, GLIFO_ABISMO);
                }
            }
            if (_mPaso == 50 && EsHost)
            {
                // EL HAZ: dos rayos opuestos que giran (la regla de la casa:
                // si es un rayo, es un rayo CONCENTRADO)
                float rumbo = (presa.Center - NPC.Center).ToRotation();
                float giro = (Main.rand.NextBool() ? 1f : -1f) * (_mFaseVida >= 3 ? 0.024f : 0.020f);
                LanzarHaz(rumbo, giro, 1800f, 176f, 1.1f);
                LanzarHaz(rumbo + MathHelper.Pi, giro, 1800f, 176f, 1.1f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.NPCDeath13, NPC.Center);
            }
            // el dios aguanta el puesto mientras el haz barre
            NPC.velocity *= _mPaso < 16 ? 0.90f : 0.96f;
            if (_mPaso >= 232) SiguienteAtaque(presa);
        }

        // ── EL BULLET HELL DE ESTRELLA (dragón): teleport sobre la presa,
        //    INVULNERABLE, la lluvia de runas que se abre ──
        private void PasoBulletEstrella(Player presa)
        {
            if (_mPaso == 0)
            {
                // EL TELEPORT: desaparece en bruma y reaparece ENCIMA
                // v6.201: la bruma se dibuja en DibujarLaBruma (PreDraw), no desde la lógica.
                NPC.Center = presa.Center + new Vector2(0f, -320f);
                NPC.velocity = Vector2.Zero;
                NPC.netUpdate = true;
            }
            NPC.dontTakeDamage = _mPaso < 130;   // INVULNERABLE mientras llueve (la referencia 2)
            NPC.velocity *= 0.90f;
            // v6.202 — LA LLUVIA QUE YA NO CIEGA (la carta: «un ataque
            // provoca que toda la pantalla se congele al parecer lanza
            // muchos proyectiles»): ESTE era el ataque — 8-10 coágulos
            // cada 14 t durante 104 t sostenidos (picos de 130 vivos).
            // La cura: MENOS puntas (6/8), cadencia más lenta (22 t en
            // vez de 14), el torrente termina antes (t<96) y la PIEDAD
            // POR SOLAPE de la referencia (Meowzers suelta menos si está
            // ENCIMA del jugador).
            bool solape = Vector2.DistanceSquared(NPC.Center, presa.Center) < 260f * 260f;
            int cadencia = _mFaseVida >= 3 ? 22 : 18;
            if (solape) cadencia += 8;   // piedad: encima del jugador, escupe menos
            if (_mPaso > 20 && _mPaso < 96 && (_mPaso - 20) % cadencia == 0)
            {
                // v6.221 — 9 · 11 · 16 puntas por oleada (antes 6/8), repartidas
                // por todo el círculo con su giro de siempre; la piedad por
                // solape quita TRES puntas (antes dos)
                int puntas = Densos(_mFaseVida >= 3 ? 8 : 6);
                if (solape) puntas = System.Math.Max(4, puntas - 3);
                Corona(puntas, 7f, 4f, _mPaso * 0.045f, 0.55f, 0.015f);
            }
            // v6.203 — LAS ESTRELLAS DE RUNAS (el arsenal del Grimorio): dos
            // estrellas nacen del dios, BUSCAN a la presa y estallan en corona
            if ((_mPaso == 34 || _mPaso == 68) && EsHost)
            {
                Vector2 rumbo = (presa.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                Parir<Sello.EstrellaDeRunasProyectil>(NPC.Center + rumbo * 40f, rumbo * 5f, DañoDivino(0.9f));
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.6f), NPC.Center);
            }
            if (_mPaso >= 170) SiguienteAtaque(presa);
        }

        // ── LA TRAMPA ESPIRAL (v6.210 — LA CARTA): «sobre los tentaculos o
        //    sombras de la pagina del aethon sellado, quitalas no necesitan
        //    mostrarse, pero si convertirlas en un ataque atrapa al jugador
        //    y le quita siempre el 2% de vida maxima por tentaculo durante
        //    5 segundos, es un ataque que no se puede esquivar y el ataque
        //    de tentaculos es en espiral, mientras los tentaculos estan
        //    absorbiendo la vida del jugador Aethon sellado se aleja un
        //    poco». LOS TIEMPOS (380 t):
        //      0–59   LA ESPIRAL: las sombras ASOMAN del dios y descienden
        //             en espiral hasta la presa (el telegrafo honesto: se
        //             las VE venir — el único aviso posible de lo inevitable).
        //      60     LA TRAMPA CIERRA: las sombras ENREDAN a la presa
        //             (Sellado_TentaculoAtrapa) — YA NO SE ESQUIVA.
        //      60–359 EL DRENAJE: 5 s exactos; cada 30 t la corona da UNA
        //             mordida del 2 % de la VIDA MÁXIMA total por tentáculo
        //             repartido en las 10 mordidas (Sellado_Drena) — sin
        //             defensa, sin esquiva, sin piedad. Mientras chupan,
        //             el dios SE ALEJA (la carta): la presa queda sola con
        //             la página, y el dios respira a 620 px.
        //      360    LAS SOMBRAS SE SUELTAN y vuelven al bolsillo del dios.
        //    (La corona ya NO se muestra fuera de este ataque: la carta
        //    mandó quitarla de la vista — vive PLEGADA hasta la próxima
        //    trampa; véase NacerTentaculos y AethonSellado.cs.) ──
        private void PasoTrampaEspiral(Player presa)
        {
            if (_mPaso == 0)
            {
                NPC.velocity *= 0.4f;
                if (EsHost)
                {
                    // LA CORONA ASOMA: las sombras escondidas descienden en espiral
                    Sello.SombraDeLaPaginaJefeProyectil.OrdenarAsomar(NPC, presa);
                    SonarJefe("Sellado_TentaculoNace", 0.95f);
                    NPC.netUpdate = true;
                }
            }
            if (_mPaso < 60)
            {
                // LA BAJADA EN ESPIRAL: el dios flota alto y VE cómo baja su corona
                Vector2 alto = presa.Center + new Vector2(0f, -360f);
                FlotarHacia(alto, 0.07f, 0.13f);
            }
            else if (_mPaso == 60 && EsHost)
            {
                // ══ LA TRAMPA CIERRA: inevitable ══
                Sello.SombraDeLaPaginaJefeProyectil.OrdenarEnredar(NPC, presa);
                _mTrampaT = TRAMPA_DURACION;
                SonarJefe("Sellado_TentaculoAtrapa", 1.0f);
                if (!Main.dedServ)
                {
                    Pantalla.Flash(new Color(120, 40, 160), 0.30f, 0.20f);
                }
                NPC.netUpdate = true;
            }
            if (_mPaso >= 60 && _mPaso < 60 + TRAMPA_DURACION)
            {
                // EL DIOS SE ALEJA (la carta): mientras la corona absorbe, él
                // respira lejos — la presa queda a solas con la página.
                Vector2 lejos = presa.Center + new Vector2(
                    NPC.Center.X < presa.Center.X ? -620f : 620f, -340f);
                FlotarHacia(lejos, 0.05f, 0.10f);
                // EL ROCÍO que acompaña el drenaje: letras carmín desde el dios
                if (EsHost && (_mPaso - 60) % 45 == 0)
                {
                    float ang = (presa.Center - NPC.Center).ToRotation();
                    // v6.221 — el rocío lleva 5 · 5 · 6 letras carmín en su mismo arco (0,48 rad)
                    Abanico(ang - 0.24f, 0.48f, Densos(3), 6.5f, 0.4f, RUNA_CARMIN, 1.05f, -0.018f, GLIFO_ABISMO, alterna: false);
                }
            }
            if (_mPaso == 60 + TRAMPA_DURACION && EsHost)
            {
                // LAS SOMBRAS SE SUELTAN: la corona vuelve al bolsillo del dios
                Sello.SombraDeLaPaginaJefeProyectil.OrdenarPlegarse(NPC);
            }
            if (_mPaso >= 60 + TRAMPA_DURACION + 20) SiguienteAtaque(presa);
        }

        /// <summary>v6.210 — LA MORDIDA DE LA TRAMPA: cada 30 t, mientras la
        /// corona ENREDA a la presa, le arranca el 2 % de SU VIDA MÁXIMA por
        /// tentáculo repartido en las 10 mordidas (el bocado total por
        /// tentáculo en los 5 s es el 2 % — la carta). SIN defensa, SIN
        /// esquiva: el drenaje se firma con Hurt directo. Lo llama
        /// PasoDelDivino mientras viva la orden del drenaje.</summary>
        private void MorderLaTrampa(Player presa)
        {
            if (_mTrampaT <= 0) { return; }
            _mTrampaT--;
            if (_mTrampaT % TRAMPA_MORDIDA != 0) return;
            // v6.241 — ¿cuántas sombras siguen ENREDANDO? El comentario antiguo
            // decía que el jugador podía MATARLAS a golpes y ahorrarse así el
            // 2 % de cada una. No puede: la sombra es un proyectil hostil (no
            // amistoso) y nada del mod deja al jugador destruir uno. Aquí el
            // recuento sí hace falta: ordena cuántas muerden en este bocado.
            int vivos = 0;
            int tipo = ModContent.ProjectileType<Sello.SombraDeLaPaginaJefeProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo) continue;
                if (p.ModProjectile is Sello.SombraDeLaPaginaJefeProyectil s &&
                    s.DueñoJefe == NPC.whoAmI && s.EstaEnredando()) vivos++;
            }
            if (vivos <= 0 || presa == null || !presa.active || presa.dead) return;
            const int mordidas = TRAMPA_DURACION / TRAMPA_MORDIDA;   // 10 bocados
            int mordida = (int)System.Math.Max(1,
                presa.statLifeMax2 * 0.02f / mordidas) * vivos;
            // v6.243 — EL PLAZO DEL JEFE (hallazgo A9): el -1 usaba el
            // plazo general de inmunidad (40 ticks) y el bocado de la
            // trampa se peleaba con cualquier golpe del jefe; el plazo
            // de los jefes es el suyo y la trampa muerde a su reloj.
            presa.Hurt(Terraria.DataStructures.PlayerDeathReason.ByNPC(NPC.whoAmI),
                mordida, presa.Center.X < NPC.Center.X ? -1 : 1,
                false, false, Terraria.ID.ImmunityCooldownID.Bosses, false);   // el patrón de la casa: ni esquiva, ni empujón
            if (!Main.dedServ)
                Terraria.Audio.SoundEngine.PlaySound(
                    new Terraria.Audio.SoundStyle("AethonModPrueba/Content/Sounds/Sellado_Drena")
                    { Volume = 0.9f, MaxInstances = 1, Pitch = -0.10f }, presa.Center);
        }

        // ── EL JUICIO SOLAR (v6.205 — la carta: «intentar mejorar aun mas
        //    la coreografia añadiendo tambien parte del arsenal del
        //    grimorio del eterno como son los soles»): el dios roba EL SOL
        //    DEL ARSENAL (el del arma sellada: el disco de oro con su
        //    corona de lazos) y lo hace llover: 3/4/5 soles nacen en lo
        //    alto sobre el FUTURO de la presa (la predicción de la casa),
        //    cuelgan TELEGRafiando 36 t (el aviso honesto: el disco crece
        //    y la corona se dibuja) y ESTALLAN al clavarse en el suelo —
        //    la onda de choque dorada + el destello + el SFX propio
        //    (Sellado_EstrellaSol). La lluvia de runas solares acompaña
        //    entre sol y sol (el rocío del juicio). ──
        private void PasoJuicioSolar(Player presa)
        {
            // v6.221 — UN SOL MÁS por fase (4 · 5 · 6): siguen cayendo uno cada 26 t
            int cuantos = _mFaseVida >= 3 ? 6 : _mFaseVida == 2 ? 5 : 4;
            // el dios se echa atrás y alza la mirada: los soles caen del cielo
            Vector2 puesto = presa.Center + new Vector2(
                NPC.Center.X < presa.Center.X ? -380f : 380f, -320f);
            FlotarHacia(puesto, 0.06f, 0.12f);   // v6.205: el paso acotado (esquivable)
            if (_mPaso == 12)
                SonarJefe("Sellado_Rugido", 0.7f, pitch: 0.35f);   // la orden del dios
            // UN SOL cada 26 t, el primero a los 20
            if (_mPaso >= 20 && _mPaso < 20 + cuantos * 26 && (_mPaso - 20) % 26 == 0 && EsHost)
            {
                int cual = (_mPaso - 20) / 26;
                // nace SOBRE el futuro de la presa (la predicción a 40 t:
                // hay que MOVERSE para no recibir el estrellamiento)
                Vector2 cuna = Prediccion(presa, 40f + cual * 8f) + new Vector2(
                    (cual % 2 == 0 ? -1f : 1f) * 60f * cual, -520f);
                Parir<Sello.SolDelJuicioProyectil>(cuna, Vector2.UnitY * 13f, DañoDivino(0.85f));
            }
            // EL ROCÍO: runas solares entre sol y sol (v6.221: 5 · 5 · 6 letras en su mismo arco de ±0,22 rad)
            if (_mPaso >= 34 && _mPaso < 20 + cuantos * 26 && (_mPaso - 34) % 26 == 0 && EsHost)
            {
                float ang = (presa.Center - NPC.Center).ToRotation();
                Abanico(ang - 0.22f, 0.44f, Densos(3), 7.5f, 0.4f, RUNA_ORO, 1.0f, 0.018f, GLIFO_SOLAR);
            }
            if (_mPaso >= 190) SiguienteAtaque(presa);
        }

        // ── LA ESPIRAL INVERTIDA (v6.203 — la carta: «otros en forma de
        //    espiral invertida»): dos espirales de 4 brazos nacen ANCHAS
        //    (a 760 px) alrededor del FUTURO de la presa y CONVERGEN girando
        //    la una al revés de la otra — el centro se vacía ──
        private void PasoEspiralInvertida(Player presa)
        {
            NPC.velocity *= 0.93f;
            if (_mPaso == 20 && EsHost)
            {
                Vector2 ancla = Prediccion(presa, 40f);
                // v6.221 — cada espiral lleva 30 · 35 · 40 runas (antes 20): más runas por brazo
                int cuenta = Densos(20);
                LanzarFigura(Sello.RunaFiguradaProyectil.FIG_INVERTIDA, ancla, cuenta, 4, 1f, RUNA_CARMIN, GLIFO_VACIO, 1.15f);
                LanzarFigura(Sello.RunaFiguradaProyectil.FIG_INVERTIDA, ancla, cuenta, 4, -1f, RUNA_VIOLETA, GLIFO_ABISMO, 1.15f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.6f).WithVolumeScale(0.6f), NPC.Center);
            }
            if (_mPaso == 90 && EsHost)
            {
                // LA SALIDA: el anillo de letras que se abre desde el dios (v6.221: 18 · 21 · 24)
                Corona(Densos(12), 8f, 0f, 0.26f, 0.5f, 0f);
            }
            if (_mPaso >= 150) SiguienteAtaque(presa);
        }

        // ── LOS ANILLOS RÚNICOS (dragón): 3 círculos de runas que se
        //    EXPANDEN girando (cada uno al revés que el anterior) con las
        //    cazadoras de homing tardío entre anillo y anillo ──
        private void PasoAnillosRunicos(Player presa)
        {
            NPC.velocity *= 0.94f;
            if (_mPaso == 20 || _mPaso == 50 || _mPaso == 80)
            {
                int anillo = (_mPaso - 20) / 30;
                // v6.221 — el anillo lleva 18 · 21 · 28 runas el primero (antes 12/14), dos más por anillo
                int cuenta = Densos((_mFaseVida >= 3 ? 14 : 12) + anillo * 2);
                LanzarFigura(Sello.RunaFiguradaProyectil.FIG_CIRCULO, NPC.Center, cuenta, 0,
                    (anillo % 2 == 0) ? 1f : -1f,
                    anillo == 0 ? RUNA_ORO : anillo == 1 ? RUNA_AZUL : RUNA_CARMIN,
                    anillo == 0 ? GLIFO_VACIO : anillo == 1 ? GLIFO_SOLAR : GLIFO_ABISMO, 1.1f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.5f).WithVolumeScale(0.5f), NPC.Center);
            }
            if ((_mPaso == 35 || _mPaso == 65 || _mPaso == 95) && EsHost)
            {
                // v6.221 — 6 · 7 · 8 cazadoras entre anillo y anillo (antes 4), repartidas por el círculo
                int cazadoras = Densos(4);
                for (int k = 0; k < cazadoras; k++)
                {
                    float ang = k * MathHelper.TwoPi / cazadoras + _mPaso * 0.02f;
                    Letra(NPC.Center, ang.ToRotationVector2() * 5.5f, 0.55f, RUNA_VIOLETA, 1.2f, -0.016f, GLIFO_ABISMO);
                }
            }
            if (_mPaso >= 170) SiguienteAtaque(presa);
        }

        // ── EL TELEPORT + DASH (dragón): desaparece y embiste, con rastro ──
        private void PasoTeleportDash(Player presa)
        {
            int telegrafo = 20;
            if (_mPaso == 0)
            {
                // v6.201: la bruma se dibuja en DibujarLaBruma (PreDraw), no desde la lógica.
                // teleport a una diagonal al azar alrededor de la presa
                float ang = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                NPC.Center = presa.Center + ang.ToRotationVector2() * 560f;
                _mPuntoFuturo = Prediccion(presa, 18f);
                NPC.velocity = Vector2.Zero;
                NPC.netUpdate = true;
                SonarJefe("Sellado_Teletransporte", 0.9f);   // v6.205: dissolve → vacío → restallo
                // v6.221 — EL RESTALLO DE LA LLEGADA: una corona lenta de letras
                // (8 · 9 · 10) nace donde reaparece el dios
                if (EsHost) Corona(Densos(5), 4.6f, 3.5f, ang, 0.4f, 0.012f);
            }
            else if (_mPaso < telegrafo)
            {
                NPC.velocity *= 0.8f;   // el aire quieto antes del golpe
            }
            else if (_mPaso == telegrafo)
            {
                Vector2 rumbo = (_mPuntoFuturo - NPC.Center).SafeNormalize(Vector2.UnitX);
                // v6.205 — la embestida del teleport también acotada (la ley)
                NPC.velocity = rumbo * 17.5f;
                SonarJefe("Sellado_LatigazoDoble", 0.6f, pitch: 0.35f);
            }
            else
            {
                NPC.velocity *= 0.972f;
                // v6.221 — un PAR de letras por gota del rastro (las dos orillas)
                if (_mPaso % 10 == 0 && EsHost)
                {
                    Vector2 rumbo = NPC.velocity.SafeNormalize(Vector2.UnitX);
                    Vector2 orilla = new Vector2(-rumbo.Y, rumbo.X) * 16f;
                    Letra(NPC.Center - orilla, rumbo * 2.2f, 0.4f, RUNA_ORO, 0.9f, 0.025f, GLIFO_SOLAR);
                    Letra(NPC.Center + orilla, rumbo * 2.2f, 0.4f, RUNA_ORO, 0.9f, 0.025f, GLIFO_SOLAR);
                }
                if (_mPaso >= telegrafo + 60) SiguienteAtaque(presa);
            }
        }

        // ── EL RAYO GIGANTE (ref. 1, f3): dos haces de 2200 px que giran
        //    CONTRARIO a la órbita del dios — barren la arena en vez de
        //    perseguir — con runas pesadas que caen al compás ──
        private void PasoRayoGigante(Player presa)
        {
            if (_mPaso == 30 && EsHost)
            {
                float rumbo = (presa.Center - NPC.Center).ToRotation();
                float giro = -(_mFaseVida >= 3 ? 0.016f : 0.013f);
                LanzarHaz(rumbo, giro, 2200f, 400f, 1.2f);
                LanzarHaz(rumbo + MathHelper.Pi, giro, 2200f, 400f, 1.2f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.NPCDeath13.WithPitchOffset(-0.4f), NPC.Center);
            }
            if (_mPaso > 30 && _mPaso < 430)
            {
                // el dios orbita a la presa mientras el haz barre
                // v6.206 — LA ÓRBITA RESPETA LA LEY (la caza del arnés: corría
                // a 55 px/t — FlotarHacia la acota a 17,5: el jugador puede
                // CAMINAR más rápido que la órbita del dios y salir del haz)
                _mAnguloEspiral += 0.012f;
                Vector2 anillo = presa.Center + new Vector2(
                    System.MathF.Cos(_mAnguloEspiral), System.MathF.Sin(_mAnguloEspiral)) * 340f;
                FlotarHacia(anillo, 0.08f, 0.12f);
                // LAS RUNAS PESADAS que acompañan el trazado (cada 60 t)
                // v6.221 — 3 · 4 · 4 por tanda (antes dos), repartidas por el mismo ancho de ±90 px
                if (EsHost && (_mPaso - 30) % 60 == 0)
                {
                    int pesadas = Densos(2);
                    for (int k = 0; k < pesadas; k++)
                    {
                        float lado = (k - (pesadas - 1) * 0.5f) * (180f / (pesadas - 1));
                        LanzarRunaPesada(Prediccion(presa, 50f) + new Vector2(lado, 0f), 50f);
                    }
                }
            }
            else if (_mPaso >= 30)
            {
                NPC.velocity *= 0.95f;
            }
            if (_mPaso >= 460) SiguienteAtaque(presa);
        }

        // ── LAS PALABRAS CORTADAS (fase 2+): tres palabras del grimorio se
        //    ESCRIBEN en el aire (pasado · presente · futuro de la presa) y
        //    un tajo recorre cada una cuando su escritura termina (30 · 39 · 48 t) ──
        private void PasoPalabrasCortadas(Player presa)
        {
            float largo = _mPalabraLargo;
            if (_mPaso == 0 && EsHost)
            {
                largo = _mPalabraLargo = _mFaseVida >= 3 ? 360f : 320f;
                for (int k = 0; k < 3; k++)
                {
                    bool horizontal = k != 1;   // palabra · tajo vertical · palabra
                    float signo = horizontal
                        ? (presa.Center.X < NPC.Center.X ? -1f : 1f)      // barre alejándose del dios
                        : (presa.Center.Y < NPC.Center.Y ? -1f : 1f);
                    Vector2 dir = horizontal ? new Vector2(signo, 0f) : new Vector2(0f, signo);
                    Vector2 punto = Prediccion(presa, 16f * k);
                    _mPalabraOrigen[k] = punto - dir * (largo * 0.5f);
                    Parir<Sello.PalabraCortadaDelSelloProyectil>(_mPalabraOrigen[k], Vector2.Zero, DañoDivino(0.9f),
                        0f, 30f + k * 9f, 0f, a => { a.Largo = largo; a.Direccion = dir; });
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.6f), NPC.Center);
            }
            Vector2 puesto = presa.Center + new Vector2(NPC.Center.X < presa.Center.X ? -380f : 380f, -260f);
            FlotarHacia(puesto, 0.08f, 0.12f);   // v6.205: el paso acotado (esquivable)
            if (_mPaso >= 130) SiguienteAtaque(presa);
        }

        // ── (v6.210 — LA PÁGINA GIRATORIA MURIÓ: la carta mandó QUITAR las
        //    sombras de la vista — «no necesitan mostrarse» — y convertirlas
        //    en el ataque de la TRAMPA ESPIRAL (8). Este hueco de la
        //    numeración queda libre; su historia vive en el git.) ──

        // ── EL PORTAL TRÍO (v6.203 — el Portal Trío del Grimorio): tres
        //    portales de runas nacen alrededor de la presa (a 300 px) y cada
        //    uno escupe tres tríos de letras cazadoras ──
        private void PasoPortalTrio(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(NPC.Center.X < presa.Center.X ? -420f : 420f, -220f);
            FlotarHacia(puesto, 0.07f, 0.12f);   // v6.205: el paso acotado (esquivable)
            if (_mPaso == 20 && EsHost)
            {
                float giro0 = Main.rand.NextFloat(MathHelper.TwoPi);
                for (int k = 0; k < 3; k++)
                {
                    float ang = giro0 + k * MathHelper.TwoPi / 3f;
                    Vector2 pos = presa.Center + ang.ToRotationVector2() * 300f;
                    Parir<Sello.PortalRunicoProyectil>(pos, Vector2.Zero, DañoDivino(0.6f), 0f, 0f, 0f);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.7f), NPC.Center);
            }
            if (_mPaso >= 190) SiguienteAtaque(presa);
        }

        // ── LAS HIJAS DE LA CORONA (v6.203): 3/4/6 estrellas de runas nacen
        //    de OTROS tantos ojos del dios, buscan a la presa y estallan ──
        private void PasoHijasDeLaCorona(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(0f, -340f);
            FlotarHacia(puesto, 0.08f, 0.12f);   // v6.205: el paso acotado (esquivable)
            // v6.221 — UNA ESTRELLA MÁS por fase: 3 · 4 · 6 (antes 2/3/5)
            int cuantas = _mFaseVida >= 3 ? 6 : _mFaseVida == 2 ? 4 : 3;
            if (_mPaso >= 20 && _mPaso < 20 + cuantas * 12 && (_mPaso - 20) % 12 == 0 && EsHost)
            {
                int cual = (_mPaso - 20) / 12;
                Vector2 cuna = PosicionDelOjo(cual * (OJOS / cuantas), Main.GlobalTimeWrappedHourly);
                Vector2 rumbo = (presa.Center - cuna).SafeNormalize(Vector2.UnitY);
                Parir<Sello.EstrellaDeRunasProyectil>(cuna, rumbo * 5f, DañoDivino(0.9f));
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.5f).WithVolumeScale(0.7f), NPC.Center);
            }
            if (_mPaso >= 150) SiguienteAtaque(presa);
        }

        // ── EL FILO QUE PERSIGUE (v6.210 — LA CARTA): «hay un ataque donde
        //    parece que se mueve un poquito hacia el jugador, de eso quita el
        //    movimiento y solo hacer que en ese momento lance algun proyectil
        //    al jugador que persiga al jugador por 3 segundos, creo que en
        //    ese ataque usa Sellado_Rayo.wav». El dios queda CLAVADO (ni un
        //    paso hacia la presa) y del iris sale LA RUNA FILO — una runa
        //    grande que CAZA durante 3 s (180 t) con el giro tardío de la
        //    familia: se esquiva CRUZANDO, no corriendo. El arma de la casa
        //    (Sellado_Rayo) canta al nacer, y la guía (Sellado_RayoGuia)
        //    crepita mientras vuela. Dos filos en fase 3. ──
        private void PasoFiloQuePersigue(Player presa)
        {
            // QUIETO DEL TODO (la carta: sin el pasito hacia el jugador)
            NPC.velocity *= 0.86f;
            // v6.221 — UN FILO MÁS por fase: 2 · 2 · 3 (antes 1/1/2), repartidos
            // por la misma pausa (el último sale a los 104 t, antes a los 90)
            int cuantos = _mFaseVida >= 3 ? 3 : 2;
            int cada = 120 / cuantos;
            for (int c = 0; c < cuantos; c++)
            {
                int t0 = 24 + c * cada;
                if (_mPaso == t0 && EsHost)
                {
                    SonarJefe("Sellado_Rayo", 0.9f);
                    Vector2 rumbo = (presa.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                    Letra(NPC.Center, rumbo * 7.5f, 0.75f, RUNA_AZUL, 1.9f, -0.050f, GLIFO_SOLAR);
                }
                if (_mPaso == t0 + 8 && EsHost)
                    SonarJefe("Sellado_RayoGuia", 0.55f, pitch: 0.25f);
            }
            if (_mPaso >= 150) SiguienteAtaque(presa);
        }

        // ── LA SENTENCIA RC2 (v6.210 — LA CARTA, EL ATAQUE DEVASTADOR):
        //    «dale a Aethon sellado el rayo concentrado que usa el grimorio
        //    del eterno, que a partir de la fase 2 lanze de forma aleatorio
        //    un rayo concentrado el jefe se quedaria detenido lanzando el
        //    rayo y eso le daria oportunidad al jugador de esquivar».
        //    EL RAYO DE VERDAD: IraDelJefe.Disparar — la Ira de un Ser
        //    Exterior del Grimorio del Eterno (mismo shader, misma corona
        //    rúnica, mismos soles) disparado por EL PROPIO DIOS: la boca
        //    viaja con su cuerpo y la mira es la presa. El dios queda
        //    DETENIDO los ~9 s de la sentencia (carga encuadrada al golpe
        //    de la percusión + láser que se pasea): la ÚNICA forma de no
        //    morir es MOVERSE. El presagio (3 pulsos graves, 1,8 s) es el
        //    aviso honesto.
        //    GUARDADO SIN USO (A11, v6.245 — la letra del dueño: «consérvalo
        //    en caso de que sea necesario y además documéntalo»): desde la
        //    v6.234 ningún pool reparte A_SENTENCIA_RC2, así que este paso
        //    NUNCA corre (la sentencia del umbral la firmó EL DEFINITIVO,
        //    A_DEFINITIVO). El código está intacto y el «case» sigue en el
        //    reparto del motor. PARA QUÉ SIRVE: es un ataque de fase alta ya
        //    escrito — el dios se detiene, avisa con tres pulsos graves y
        //    dispara por sí mismo el rayo concentrado del Grimorio del Eterno
        //    (IraDelJefe.Disparar) durante unos 9 segundos mientras apunta a
        //    la presa: el jugador ve el aviso, se aparta del rayo y golpea
        //    al dios quieto. Para reactivarlo basta con devolver el número
        //    20 a un pool de una fase. ──
        private void PasoSentenciaRC2(Player presa)
        {
            // EL DIOS DETENIDO (la carta): la carga lo ancla al suelo del aire
            NPC.velocity *= 0.82f;
            if (_mPaso == 10 && EsHost)
            {
                SonarJefe("Sellado_Presagio", 1.0f);
                if (!Main.dedServ)
                {
                    Pantalla.Vineta(0.30f, 1.8f);
                }
            }
            // v6.211 — LA SENTENCIA DEL UMBRAL YA FIRMADA: si el RC2 viene de
            // un cambio de fase (FirmarLaSentenciaDelUmbral ya lo disparó),
            // aquí NO se lanza otro — el paso solo sostiene al dios quieto y
            // espera a que la sentencia viva (carga 180 t + láser 360 t).
            // v6.217 — UNA SOLA VEZ POR ACTIVACIÓN (la carta: «ejecuta "Rayo
            //     Concentrado" dos veces seguidas (incorrecto)»). LA CAUSA:
            //     la bandera se miraba SOLO en el paso 0 y allí mismo se
            //     consumía; veinte ticks después el paso 20 ya no la veía y
            //     disparaba EL SEGUNDO rayo. La ley del ojo de la Ira de un
            //     Ser Exterior (SirvienteDeOjoDelSello: una ceremonia → UN
            //     disparo): la bandera vale durante TODO el estado y solo se
            //     consume cuando el paso 20 ya pasó.
            bool esDelUmbral = _mSentenciaYaFirmada;
            // v6.217 — y tampoco nace pegado a otro del mismo dios (la ley del
            // RC2: un disparo por ciclo — véase VENTANA_RC2).
            if (_mPaso == 20 && EsHost && Main.netMode != NetmodeID.MultiplayerClient && !esDelUmbral)
            {
                if (RC2RecienNacido) AnotarRC2Cumplido();   // la ley: el rayo de este ciclo ya nació
                else
                {
                    // ══ EL RC2 DEL GRIMORIO, DISPARADO POR EL DIOS ══
                    VFX.IraDelJefe.Disparar(NPC, NPC, NPC.Center,
                        DañoDivino(1.35f), (int)NPC.ai[1]);
                    AnotarRC2();
                    SonarJefe("Sellado_Rugido", 0.8f, pitch: -0.2f);
                    NPC.netUpdate = true;
                }
            }
            if (esDelUmbral && _mPaso >= 20)
                _mSentenciaYaFirmada = false;   // consumida: el paso 20 pasó sin su disparo propio
            if (_mPaso >= 20 + 180 + 360 + 30) SiguienteAtaque(presa);
        }

        // ════════════════════════════════════════════════════════════
        //  LA BRUMA DEL DIOS — solo dibujo, determinista (la lógica no
        //  dibuja: las llamadas desde la lógica dejaban lotes abiertos en
        //  mitad de la actualización — el bloqueo de la v6.200)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// v6.201 — LA BRUMA SE DIBUJA, NO SE EJECUTA. La bruma de la casa abre y
        /// cierra lotes del spriteBatch: llamada desde la lógica dejaba un lote
        /// de vanilla ABIERTO en mitad de la actualización, y el rugido movía
        /// Main.screenPosition a mano (la pantalla congelada). Ahora la lógica
        /// solo actualiza su estado y ESTE método (solo dibujo, determinista)
        /// lo lee: la presentación, el cambio de fase, el rugido y la muerte.
        /// </summary>
        private void DibujarLaBruma()
        {
            if (Main.netMode == NetmodeID.Server) return;
            float tiempo = Main.GlobalTimeWrappedHourly;
            int semilla = NPC.whoAmI * 31 + 7;
            Vector2 c = NPC.Center;

            // 1) LA PRESENTACIÓN: el cúmulo que lo trae (un lote de masa para todo)
            if (Estado == EST_NACER) DibujarElCumulo();

            // 2) EL CAMBIO DE FASE: el estallido de tinta (90 t)
            if (_transicionT > 0)
            {
                float f = 1f - _transicionT / 90f;
                for (int k = 0; k < 10; k++)
                {
                    float h1 = global::AethonModPrueba.Content.VFX.VFXCore.Hash01(semilla, k, 41);
                    float h2 = global::AethonModPrueba.Content.VFX.VFXCore.Hash01(semilla, k, 43);
                    Vector2 p = c + new Vector2((h1 - 0.5f) * 220f * f, (h2 - 0.5f) * 180f * f);
                    global::AethonModPrueba.Content.VFX.LibreriaDeSombras.Bruma(p, 34f + 26f * h1,
                        0.6f * (1f - f), tiempo, semilla + 100 + k);
                }
            }

            // 3) EL RUGIDO (180 t): la ola que crece con él
            if (_mRugido > 0)
            {
                float avance = 1f - _mRugido / 180f;
                int generacion = 9 - _mRugido / 20;
                global::AethonModPrueba.Content.VFX.LibreriaDeSombras.Bruma(c, 70f + generacion * 46f,
                    0.8f * (1f - avance * 0.5f), tiempo, 700 + generacion);
                for (int k = 0; k < 6; k++)
                {
                    float h1 = global::AethonModPrueba.Content.VFX.VFXCore.Hash01(semilla, k, 51);
                    float h2 = global::AethonModPrueba.Content.VFX.VFXCore.Hash01(semilla, k, 53);
                    Vector2 p = c + new Vector2((h1 - 0.5f) * 260f, (h2 - 0.5f) * 220f);
                    global::AethonModPrueba.Content.VFX.LibreriaDeSombras.Bruma(p, 44f + 30f * h1,
                        0.6f * (1f - avance * 0.6f), tiempo, semilla + 200 + k);
                }
            }

            // 4) LA MUERTE (v6.203 — LA ÚLTIMA PÁGINA): el CORAZÓN violáceo de
            //    la nube, que crece del centro a la corona por debajo de las
            //    80 brumas del cine (BrumaDeLaMuerteProyectil hacen el
            //    llenado; esto es el aliento que las une y los jirones que
            //    corren de ojo en ojo — elipse que respira, jamás un disco)
            if (Estado == EST_MUERTE)
            {
                float frente = Suave01(T / 62f);
                float estalla = MathHelper.Clamp((T - 78f) / 12f, 0f, 1f);
                global::AethonModPrueba.Content.VFX.VFXCore.Begin();
                try
                {
                    Vector2 deriva = new Vector2((float)System.Math.Sin(tiempo * 2.2f) * 12f,
                        (float)System.Math.Cos(tiempo * 1.7f) * 8f);
                    global::AethonModPrueba.Content.VFX.VFXCore.Quad(c + deriva,
                        global::AethonModPrueba.Content.VFX.LibreriaDeSombras.Violeta * (0.26f * frente),
                        new Vector2(90f + 150f * estalla, 120f + 160f * estalla),
                        (float)System.Math.Sin(tiempo * 0.9f) * 0.25f);
                    global::AethonModPrueba.Content.VFX.VFXCore.FlushAdditive();
                }
                catch (System.Exception exRegistro)
                {
                    global::AethonModPrueba.Content.VFX.VFXCore.CerrarLoteSiAbierto();
                    global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.BrumaDeMuerte", exRegistro);
                }
                for (int i = 0; i < OJOS; i++)
                {
                    float h1 = global::AethonModPrueba.Content.VFX.VFXCore.Hash01(semilla, i, 61);
                    Vector2 ojo = PosicionDelOjo(i, tiempo);
                    Vector2 p = Vector2.Lerp(c, ojo, frente);
                    global::AethonModPrueba.Content.VFX.LibreriaDeSombras.Bruma(p, 26f + 16f * h1, 0.66f * frente, tiempo, semilla + 300 + i);
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        //  LA LEY DE LA VISTA (la carta: jamás fuera de la pantalla)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// LA VISTA de este lado: en un jugador solo es la pantalla de
        /// verdad; en servidor dedicado (que no tiene pantalla) es el marco
        /// de 2080×1240 px alrededor de la presa — la vista que cualquier
        /// cliente razonable tiene de su propio personaje. Antes (v6.200)
        /// el servidor leía un Main.screenPosition basura y el jefe saltaba
        /// al origen del mundo; en la v6.201 primera la ley no se aplicaba
        /// en servidor y el jefe se perdía de vista en multijugador.
        /// </summary>
        private void MantenerseVisible(Player presa)
        {
            if (!EsHost) return;
            if (presa == null || !presa.active) return;
            Vector2 sup, inf;
            if (Main.dedServ || Main.screenWidth <= 0 || Main.screenHeight <= 0)
            {
                sup = presa.Center - new Vector2(1040f, 620f);
                inf = presa.Center + new Vector2(1040f, 620f);
            }
            else
            {
                sup = Main.screenPosition;
                inf = sup + new Vector2(Main.screenWidth, Main.screenHeight);
            }
            Vector2 margen = new Vector2(60f, 60f);
            bool fuera = NPC.Center.X < sup.X - margen.X || NPC.Center.X > inf.X + margen.X ||
                         NPC.Center.Y < sup.Y - margen.Y || NPC.Center.Y > inf.Y + margen.Y;
            if (!fuera) return;
            Vector2 clavado = new Vector2(
                MathHelper.Clamp(NPC.Center.X, sup.X + margen.X, inf.X - margen.X),
                MathHelper.Clamp(NPC.Center.Y, sup.Y + margen.Y, inf.Y - margen.Y));
            // v6.201 — LOS DOS TOPES DEL RETORNO: la velocidad nace de la de la
            // presa (un pico de UN tick en esa velocidad disparaba al dios a
            // miles de píxeles y cruzaba la pantalla de largo), y el tirón del
            // 18 % era un salto brusco si el dios venía de lejos. Nadie necesita
            // volver a más de 120 px por tick.
            // v6.206 — LA LEY TAMBIÉN EN EL RETORNO (la caza del arnés: el
            // empujón de la visibilidad corría a 18,7 px/t — apenas encima
            // del tope, pero el tope es el tope): el dios vuelve a la vista
            // a lo sumo a VELOCIDAD_MAX (17,5) — vuelve, no teletransporta.
            float velocidad = System.MathF.Min(
                System.MathF.Min(presa.velocity.Length() * 2f + 6f, 60f), VELOCIDAD_MAX);
            Vector2 tiron = clavado - NPC.Center;
            float lejos = tiron.Length();
            // cerca: el 18 % del tirón (llega suave) · lejos: nunca más de 120 px
            NPC.Center += tiron * (lejos > 120f / 0.18f ? 120f / lejos : 0.18f);
            if (NPC.velocity.Length() < velocidad)
                NPC.velocity = (clavado - NPC.Center).SafeNormalize(Vector2.Zero) * velocidad;
            NPC.netUpdate = true;
        }

        // ════════════════════════════════════════════════════════════
        //  LA FAMILIA — el daño único y la limpieza
        // ════════════════════════════════════════════════════════════

        /// <summary>v6.203 — PIEDAD POR SOLAPE: al cambiar de ataque, lo que quedó del
        /// anterior se retira — las FIGURAS se disuelven en 24 t, las LETRAS sueltas
        /// (las que escupieron estrellas, portales y círculos) se apagan en 90 t como
        /// máximo y las ESTRELLAS que aún vuelan se apagan SIN estallar (cada una era
        /// una corona de 12 letras en pleno ataque nuevo). Sin esto el arnés midió 132
        /// hostiles a la vez: los tres anillos + la herencia de las hijas de la corona.</summary>
        private void DespedirLasFiguras()
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active) continue;
                if (!(p.ModProjectile is Sello.ProyectilDelSello hijo) || hijo.Jefe != NPC.whoAmI) continue;
                if (hijo is Sello.RunaFiguradaProyectil) { if (p.timeLeft > 24) p.timeLeft = 24; }
                else if (hijo is Sello.RunaDelSelloProyectil) { if (p.timeLeft > 90) p.timeLeft = 90; }
                else if (hijo is Sello.EstrellaDeRunasProyectil estrella && p.hostile)
                {
                    // la estrella que aún vuela: ya no estalla — se apaga en 30 t
                    estrella.Vuelo = float.MaxValue;
                    if (p.timeLeft > 30) p.timeLeft = 30;
                    p.netUpdate = true;
                }
            }
        }

        /// <summary>v6.201 — LA FAMILIA SE APAGA CON SU DIOS: mata todo
        /// proyectil del sello parido por este dios (y los huérfanos, que ya
        /// no tienen quién los ancle).</summary>
        private void LimpiarLaFamiliaDelSello()
        {
            try
            {
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active) continue;
                    if (!(p.ModProjectile is Sello.ProyectilDelSello hijo)) continue;
                    if (hijo.Jefe == NPC.whoAmI || hijo.Jefe < 0) p.Kill();
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.LimpiarFamilia", exRegistro); }
        }

        // LA FÓRMULA LITERAL de la casa (como TODAS las llamadas del FSM viejo):
        // defDamage ÷ 2 ÷ máx(2, el multiplicador del mundo)
        private int DañoDivino(float modificador)
        {
            float mundo = Main.GameModeInfo.EnemyDamageMultiplier;
            return (int)(modificador * NPC.defDamage / 2f / System.Math.Max(2f, mundo));
        }

        // ════════════════════════════════════════════════════════════
        //  LA RED — el estado del motor viaja entero
        // ════════════════════════════════════════════════════════════
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_mAtaque);
            writer.Write(_mPaso);
            writer.Write(_mFaseVida);
            writer.Write(_mTentaculos);
            writer.Write(_mRugido);
            writer.Write(_mGolpeActual);
            writer.Write(_mAnguloEspiral);
            // v6.210 — EL DRENAJE DE LA TRAMPA viaja (los clientes también
            // muerden: la mordida es del dios, no del proyectil).
            writer.Write(_mTrampaT);
            // v6.211 — LA SENTENCIA DEL UMBRAL viaja (el cliente adopta el
            // estado quieto de la sentencia cuando el servidor la firma).
            writer.Write(_mSentenciaPendiente);
            // v6.201 — el telón del cruce de fase viaja (antes en los
            // clientes jamás se encendía: el campo vive solo en el servidor)
            writer.Write((byte)System.Math.Clamp(_transicionT, 0, 255));
            // v6.234 — EL ATAQUE DEFINITIVO viaja entero: la fase y el reloj
            // (el cliente lo adelanta en el dibujo y solo lo adopta del
            // servidor al cambiar de fase), los usos, el ancla (v6.237: el
            // aro es un círculo de radio fijo alrededor de ella — el cerco
            // rectangular se fue con los muros) y el umbral que espera su
            // enfriamiento.
            writer.Write(_mDefFase);
            writer.Write(_mDefReloj);
            writer.Write(_mDefUsos);
            writer.Write(_mDefAncla.X);
            writer.Write(_mDefAncla.Y);
            writer.Write(_mDefPendiente);
            // v6.246 — las tres coreografías viajan: la rueda, el ataque que cortó,
            // el duelo y el hueco del recuerdo
            writer.Write((byte)(_mRuedaPendiente ? 1 : 0));
            writer.Write((byte)(_mRuedaDada ? 1 : 0));
            writer.Write(_mAtaqueInterrumpido);
            writer.Write(_mDuelo);
            writer.Write(_mRecuerdoWho);
            writer.Write(_mRecuerdoOscuroWho);   // v6.250 — el segundo recuerdo (al final: los campos viejos no se mueven)
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _mAtaque = reader.ReadByte();
            _mPaso = reader.ReadInt32();
            int faseAntes = _mFaseVida;   // v6.247 — para oír el grito del cambio de fase que llega por red
            _mFaseVida = reader.ReadInt32();
            _mTentaculos = reader.ReadInt32();
            _mRugido = reader.ReadInt32();
            _mGolpeActual = reader.ReadInt32();
            _mAnguloEspiral = reader.ReadSingle();
            _mTrampaT = reader.ReadInt32();
            _mSentenciaPendiente = reader.ReadInt32();
            _transicionT = reader.ReadByte();
            // v6.234 — el definitivo, en el mismo orden
            byte defFase = reader.ReadByte();
            int defReloj = reader.ReadInt32();
            _mDefUsos = reader.ReadInt32();
            _mDefAncla.X = reader.ReadSingle();
            _mDefAncla.Y = reader.ReadSingle();
            _mDefPendiente = reader.ReadInt32();
            _mRuedaPendiente = reader.ReadByte() == 1;
            _mRuedaDada = reader.ReadByte() == 1;
            _mAtaqueInterrumpido = reader.ReadByte();
            _mDuelo = reader.ReadInt32();
            _mRecuerdoWho = reader.ReadInt32();
            _mRecuerdoOscuroWho = reader.ReadInt32();
            // El reloj del definitivo corre en el dibujo del cliente: solo se
            // adopta el del servidor al cambiar de fase o si se desvió mucho
            if (defFase != _mDefFase || System.Math.Abs(defReloj - _mDefReloj) > 12)
            {
                _mDefFase = defFase;
                _mDefReloj = defReloj;
            }
            AdoptarElDefinitivoDeLaRed();   // el hierro y el daño de contacto siguen a la fase aquí también
            // v6.247 — EL GRITO EN RED: el cliente no recibe «el grito», lo deduce del
            // cambio de fase. Solo si ya conocía a este dios: quien llega tarde a la pelea
            // no oye un grito del pasado.
            if (_mRedVisto && _mFaseVida > faseAntes) DetonarElGrito(_mFaseVida);
            _mRedVisto = true;
        }
    }
}
