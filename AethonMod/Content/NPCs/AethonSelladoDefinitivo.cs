using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Coreografia;
using AethonMod.Content.VFX;
using Libreria = AethonMod.Content.Projectiles.Libreria;
using Sello = AethonMod.Content.Projectiles.Jefes;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  v6.234 — EL ATAQUE DEFINITIVO DE AETHON SELLADO (la carta)
    //
    //  «el ataque de Aethon sellado ira de un ser exterior debe ser un
    //   ataque definitivo así que debes tratarlo como tal y no debe ser
    //   lanzado tan seguido, además que también tenga las geometrías como
    //   ataque definitivo, en este caso tendría una animación».
    //
    //  LA COREOGRAFÍA (diez fases, 2220 ticks = 37 s):
    //  10 · ATRACCIÓN   (150 t) — v6.235, la carta: «justo antes de iniciar
    //                            el ataque cinematográfico el jefe debe usar
    //                            sus sombras de la página para atraer al
    //                            jugador justo debajo de él». Las sombras
    //                            asoman, abrazan y ARRASTRAN al jugador hasta
    //                            debajo del dios.
    //   0 · GRITO       (150 t) — v6.237, LA CREACIÓN DEL ARO. El dios,
    //                            clavado en su ancla, GRITA: de él salen
    //                            tres ondas expansivas (11 de daño cada una,
    //                            que NUNCA matan), una onda densa de bruma
    //                            se expande más allá de los bordes de la
    //                            pantalla y, al pasar el frente por el radio
    //                            del aro, NACE EL ARO DE UNIVERSO — el límite
    //                            circular de la pelea. Durante todo el
    //                            proceso la cámara está sujeta al dios y las
    //                            sombras aprisionan al jugador; al tick 120
    //                            el dios lo suelta y devuelve la cámara.
    //   2 · OJOS        (150 t) — el dios se funde en bruma; los once ojos
    //                            miran hacia abajo, lanzan sus rayos y crean
    //                            el cubo; la bruma se va y solo queda la
    //                            geometría rodeada por los ojos.
    //   3 · CUBO        (565 t) — el cubo rota en el centro; el dios, oculto
    //                            en la bruma, lanza runas en órbita horaria.
    //                            Los ojos cargan y el cubo barre 360° con la
    //                            Ira de universo (horaria) y luego 90° al revés.
    //   4 · DODECAEDRO  (235 t) — el cubo implosiona y nace el dodecaedro
    //                            entre brumas: brilla, hace SOLO el barrido
    //                            corto al revés y implosiona.
    //   5 · ICOSAEDRO   (445 t) — nace el icosaedro entre brumas: brilla,
    //                            barre 360° en sentido horario e implosiona.
    //   6 · EXPLOSIÓN   (150 t) — el icosaedro implosiona; nacen cuatro
    //                            Iras de universo; estalla en bruma y el aro
    //                            se apaga.
    //   7 · CÁMARA       (45 t) — el dios vuelve: la bruma lo entrega en su
    //                            ancla y los ojos regresan a su órbita.
    //   8 · GRIMORIO    (210 t) — el grimorio persigue al jugador, lo
    //                            aprisiona con las sombras de la página y le
    //                            lanza una Ira que lo deja en 1 de vida.
    //   9 · ATURDIDO    (120 t) — los 2 segundos de la carta; luego la
    //                            coreografía normal sigue.
    //
    //  v6.238 — EL GIRO DE LA IRA, A LA MITAD. La carta: «el ataque de ira
    //  hace un giro muy rápido, debe ser más lento, así le da tiempo al
    //  jugador de esquivar». La vuelta larga pasa de 150 a 300 t (360° en
    //  5 s) y el barrido corto de 45 a 90 t: las tres figuras viven más y
    //  la coreografía mide 2220 t (37 s). Además, mientras el jugador vive
    //  dentro del aro ningún golpe le quita más del 7 % de su vida máxima
    //  — salvo la Ira con shader de universo, que hiere como siempre — y
    //  cualquier ataque lo mata si le quedan menos de 10 puntos: la ley
    //  vive en JugadorPresoDelDefinitivo.
    //
    //  v6.237 — EL LÍMITE ES UN ARO, NO UNA SALA. La carta: «los muros son
    //  bastante pequeños, mejor usar el mismo sistema que usa El Muro de
    //  Carne en [el mod estudiado], pero con el shader de universo … los
    //  limites que se crean se creen con un grito del jefe». Hasta la v6.236
    //  había cuatro muros sobre los lados de un rectángulo (las fases
    //  PREPARACIÓN y CERCO, 150 t entre las dos). Ahora esas 150 ticks son
    //  EL GRITO, y el límite es UN aro de 2000 px de radio (RADIO_DEL_ARO)
    //  pintado en el espacio de la pantalla, centrado en el ancla
    //  (AroDelUniverso): la pantalla entera cabe en su agujero y solo quien
    //  se aleja del jefe lo ve. La técnica es de la casa, rehecha desde
    //  cero; el estudio vive en los documentos.
    //
    //  «NO DEBE SER LANZADO TAN SEGUIDO»: la Ira suelta del umbral y las
    //  dos Iras del rebaño MURIERON; y v6.235, la carta: «toda la animación
    //  y coreografía del nuevo ataque cinematográfico debe ser con el jefe
    //  Aethon sellado en fase 3» — solo sale al cruzar el 33 % de vida,
    //  como máximo UNO por pelea (el enfriamiento de 1500 ticks queda de
    //  válvula por si algo raro llegara a nacer antes).
    //
    //  v6.249 — EL DIOS USA A AETHON RECUERDO EN LAS GEOMETRÍAS (la carta:
    //  «al usar a Aethon Recuerdo debe usarse en la cinemática de ataque de
    //  las geometrías, y deben usarse las versiones creadas de luz sin
    //  texturas, solo código; además, una vez termine la cinemática de
    //  geometrías, Aethon Recuerdo desaparece dentro del jefe»). En cuanto
    //  el cubo ocupa el centro nace EL RECUERDO DEL DIOS (RecuerdoDelDios):
    //  sale del cuerpo del dios y se pone sobre la figura, con el sol de
    //  código de las tres versiones — la LUZ con el cubo, la OSCURIDAD con
    //  el dodecaedro y el RECUERDO COMPLETO con el icosaedro — y llueve
    //  pernos sobre la presa. Cuando el icosaedro estalla, el Recuerdo se
    //  hunde en el dios y desaparece dentro (DefConvocarAlRecuerdo lo
    //  saca; el Recuerdo lee el reloj de esta coreografía para vivir y
    //  morir con ella).
    //
    //  El dibujo vive en AethonSelladoDefinitivoDibujo.cs; la Ira con shader
    //  de universo, en VFX/Libreria/ConductasDelUniverso.cs; la ley que
    //  sujeta al jugador, en Players/JugadorPresoDelDefinitivo.cs.
    // ======================================================================
    public partial class AethonSellado
    {
        // ── LAS FASES (viajan en red: SendExtraAI) ──
        /// <summary>v6.237 — EL GRITO ocupa el número de la vieja preparación;
        /// el cerco (el 1) se fue con los muros. Los demás números no se
        /// mueven: viajan por red.</summary>
        internal const byte D_GRITO = 0;
        internal const byte D_OJOS = 2;
        internal const byte D_CUBO = 3;
        internal const byte D_DODECAEDRO = 4;
        internal const byte D_ICOSAEDRO = 5;
        internal const byte D_EXPLOSION = 6;
        internal const byte D_CAMARA = 7;
        internal const byte D_GRIMORIO = 8;
        internal const byte D_ATURDIDO = 9;
        // v6.235 — LA FASE NUEVA QUE ABRE EL DEFINITIVO (la carta: las sombras
        // de la página atraen al jugador justo debajo del dios). Va al final
        // de la numeración para no mover las fases viejas: el orden real lo
        // manda FasesDelDefinitivo, que la pone la primera.
        internal const byte D_ATRACCION = 10;

        /// <summary>Las diez fases, en orden (el arnés las recorre).</summary>
        internal static readonly byte[] FasesDelDefinitivo =
        {
            D_ATRACCION, D_GRITO, D_OJOS, D_CUBO, D_DODECAEDRO, D_ICOSAEDRO,
            D_EXPLOSION, D_CAMARA, D_GRIMORIO, D_ATURDIDO,
        };

        /// <summary>v6.235 — LA ATRACCIÓN: lo que tardan las sombras en
        /// asomar (60 t), abrazar y arrastrar al jugador hasta debajo del
        /// dios.</summary>
        internal const int DURACION_ATRACCION = 150;

        /// <summary>El tick de la atracción en que las sombras ABRAZAN a la
        /// presa y empieza el arrastre (el mismo aviso de 60 t de la trampa
        /// espiral).</summary>
        internal const int ATRACCION_ENREDA = 60;

        /// <summary>v6.237 — EL GRITO: lo mismo que duraban la preparación y
        /// el cerco (90 + 60); con ello la coreografía seguía midiendo 1830 t
        /// (hasta la v6.238, que estiró los barridos).</summary>
        internal const int DURACION_DEL_GRITO = 150;
        internal const int DURACION_OJOS = 150;
        // v6.238 — con el giro de la Ira a la mitad (300 t la vuelta larga y
        // 90 t la corta) cada figura suma lo que sus barridos crecieron:
        //   cubo        70 + 300 + 30 + 90 + 30 + 45 = 565
        //   dodecaedro  70 + 90 + 30 + 45           = 235
        //   icosaedro   70 + 300 + 30 + 45          = 445
        internal const int DURACION_DEL_CUBO = 565;        // nace, brilla, la vuelta larga horaria y la corta al revés, implosión
        internal const int DURACION_DEL_DODECAEDRO = 235;  // nace, brilla, SOLO el barrido corto al revés, implosión
        internal const int DURACION_DEL_ICOSAEDRO = 445;   // nace, brilla, la vuelta larga horaria, implosión violenta
        internal const int DURACION_DE_LAS_FIGURAS = DURACION_DEL_CUBO + DURACION_DEL_DODECAEDRO + DURACION_DEL_ICOSAEDRO;   // 1245
        internal const int DURACION_EXPLOSION = 150;
        internal const int DURACION_CAMARA = 45;
        internal const int DURACION_GRIMORIO = 210;
        internal const int DURACION_ATURDIDO = 120;   // los 2 segundos de la carta

        /// <summary>La suma de las diez fases (2220 ticks = 37 s).</summary>
        internal const int DURACION_DEL_DEFINITIVO = DURACION_ATRACCION + DURACION_DEL_GRITO + DURACION_OJOS
            + DURACION_DE_LAS_FIGURAS + DURACION_EXPLOSION
            + DURACION_CAMARA + DURACION_GRIMORIO + DURACION_ATURDIDO;

        /// <summary>«No debe ser lanzado tan seguido»: ticks de pelea (el reloj
        /// ai[1] del dios) que pasan entre el final de un definitivo y el
        /// siguiente.</summary>
        internal const int ENFRIAMIENTO_DEL_DEFINITIVO = 1500;

        /// <summary>v6.235 — como máximo UNO por pelea: la carta pide que toda
        /// la animación y coreografía del definitivo sea con el dios en fase 3,
        /// así que solo sale la del cruce del 33 %.</summary>
        internal const int MAXIMO_DE_DEFINITIVOS = 1;

        // ── v6.237 · EL ARO Y EL GRITO ────────────────────────────────────
        /// <summary>EL RADIO DEL ARO: 2000 px alrededor del ancla. La pantalla
        /// entera (1920 × 1080 con el zoom normal) cabe en su agujero: solo
        /// quien se aleja del jefe llega al límite. El número es el del
        /// estudio (el jefe que encierra a 2000 px), rehecho desde cero.</summary>
        internal const float RADIO_DEL_ARO = 2000f;

        /// <summary>Las ondas expansivas del grito: la primera nace en el tick
        /// 10 y luego una cada 30 (tres en total); cada frente avanza 60 px por
        /// tick (cruza el aro en 33 ticks) y muere a 2600 px — más allá del aro.</summary>
        internal const int GRITO_ONDA_PRIMERA = 10;
        internal const int GRITO_ONDA_CADA = 30;
        internal const int GRITO_ONDAS = 3;
        internal const float GRITO_ONDA_POR_TICK = 60f;
        internal const float GRITO_ONDA_ALCANCE = 2600f;

        /// <summary>«hacen 11 de daño al jugador por onda pero nunca matan al
        /// jugador si el jugador llega a tener menos de 12 de vida las ondas
        /// no le haran daño solo haran 0».</summary>
        internal const int GRITO_DAÑO_DE_LA_ONDA = 11;
        internal const int GRITO_VIDA_QUE_LA_ONDA_NO_TOCA = 12;

        /// <summary>La bruma densa del grito: su frente nace en el centro del
        /// dios, crece linealmente y llega a 2600 px — más allá de los bordes
        /// de la pantalla — en el tick 110; después se disipa en 40 t.</summary>
        internal const int GRITO_BRUMA_TERMINA = 110;
        internal const float GRITO_BRUMA_ALCANCE = 2600f;
        internal const int GRITO_BRUMA_SE_VA = 40;

        /// <summary>El frente de bruma alcanza el radio del aro en el tick 85
        /// (2000 / 2600 · 110): allí NACE el aro y queda entero en el 115.</summary>
        internal const int GRITO_ARO_NACE = 85;
        internal const int GRITO_ARO_ENTERO = 115;

        /// <summary>«una vez todo el proceso de la creacion de los limites
        /// termine entonces el jefe suelta al jugador y devuelve el control
        /// de la camara»: el aro ya está entero y las ondas han pasado.</summary>
        internal const int GRITO_SUELTA = 120;

        /// <summary>Tras el estallido de la explosión el aro se funde en
        /// tantos ticks.</summary>
        internal const int ARO_SE_APAGA_EN = 30;

        // ── LA LÍNEA DE CADA FIGURA (el cubo, el dodecaedro y el icosaedro) ──
        internal const int FIG_NACE = 40;             // la figura crece hasta su tamaño
        internal const int FIG_BRILLA = 30;           // el cubo brilla en el centro
        internal const int FIG_BARRIDO_LARGO_EN = FIG_NACE + FIG_BRILLA;   // 70
        internal const int FIG_PAUSA = 30;
        internal const int FIG_BARRIDO_CORTO = 90;        // v6.238 — el giro a la mitad (antes 45)
        internal const int FIG_IMPLOSIONA = 45;
        internal const int BARRIDO_LARGO = 300;       // una vuelta entera en 5 s (v6.238: el giro a la mitad)
        internal const int DEF_ESTALLA_EN = 90;       // dentro de la fase EXPLOSIÓN

        /// <summary>Cuánto vive cada figura (el cubo, el dodecaedro y el icosaedro).</summary>
        internal static int DuracionDeLaFigura(byte fase)
            => fase == D_CUBO ? DURACION_DEL_CUBO : fase == D_DODECAEDRO ? DURACION_DEL_DODECAEDRO : DURACION_DEL_ICOSAEDRO;

        /// <summary>El tick de la fase en que nace la vuelta larga (360° horarios);
        /// −1 si la figura no la hace (el dodecaedro solo hace el barrido corto).</summary>
        internal static int EntraElBarridoLargo(byte fase)
            => fase == D_DODECAEDRO ? -1 : FIG_BARRIDO_LARGO_EN;   // 70

        /// <summary>El tick de la fase en que nace el barrido corto (90° al revés);
        /// −1 si la figura no lo hace (el icosaedro implosiona tras su vuelta larga).</summary>
        internal static int EntraElBarridoCorto(byte fase)
            => fase == D_ICOSAEDRO ? -1 : fase == D_DODECAEDRO ? FIG_BARRIDO_LARGO_EN
                : FIG_BARRIDO_LARGO_EN + BARRIDO_LARGO + FIG_PAUSA;   // 70 · 400

        /// <summary>El tick de la fase en que la figura implosiona (las últimas
        /// FIG_IMPLOSIONA ticks de su vida).</summary>
        internal static int EntraLaImplosion(byte fase)
            => DuracionDeLaFigura(fase) - FIG_IMPLOSIONA;   // 520 · 190 · 400

        internal static int DuracionDeLaFaseDelDefinitivo(byte fase) => fase switch
        {
            D_ATRACCION => DURACION_ATRACCION,
            D_GRITO => DURACION_DEL_GRITO,
            D_OJOS => DURACION_OJOS,
            D_CUBO => DURACION_DEL_CUBO,
            D_DODECAEDRO => DURACION_DEL_DODECAEDRO,
            D_ICOSAEDRO => DURACION_DEL_ICOSAEDRO,
            D_EXPLOSION => DURACION_EXPLOSION,
            D_CAMARA => DURACION_CAMARA,
            D_GRIMORIO => DURACION_GRIMORIO,
            D_ATURDIDO => DURACION_ATURDIDO,
            _ => 0,
        };

        // ── LOS OJOS Y EL NACIMIENTO DEL CUBO ──
        internal const int DEF_RAYOS_NACEN = 30;      // los once rayos salen
        internal const int DEF_RAYOS_MUEREN = 110;
        internal const int DEF_CUBO_NACE = 60;        // el cubo empieza a crecer bajo el dios
        internal const int DEF_CUBO_SUBE = 110;       // y sube al centro del dios
        internal const float DEF_NACIMIENTO_Y = 210f; // el cubo nace bajo el dios

        /// <summary>v6.237 — LAS DOS ÓRBITAS DE LOS OJOS: los once ojos giran
        /// a 92 px del dios cuando este se deja ver, y a 180 px del ancla
        /// mientras vive la geometría — fuera de su circunradio (122 px), la
        /// rodean sin tocarla. Cambian de órbita fundidos (ver OrbitaDeLosOjos).</summary>
        internal const float ORBITA_DE_LOS_OJOS = 92f;
        internal const float ORBITA_DE_LA_GEOMETRIA = 180f;

        // ── LA LLUVIA (la carta: «lanza proyectiles en grandes cantidades;
        //    giran en sentido de las agujas del reloj») ──
        internal const int LLUVIA_CADA = 6;               // una tanda cada 6 t
        internal const int LLUVIA_RUNAS = 3;              // tres brazos
        internal const float LLUVIA_VUELTAS = 0.022f;     // radianes por tick (horario)
        internal const float LLUVIA_RADIO0 = 130f;        // nacen junto a la figura
        internal const float LLUVIA_RADIO1 = 760f;        // y salen hasta el borde
        internal const int LLUVIA_VIDA = 150;

        // ── EL GRIMORIO FINAL ──
        internal const int GRIM_ENREDA = 60;        // las sombras abrazan a la presa
        internal const int GRIM_IRA_NACE = 75;
        internal const float GRIM_IRA_CARGA = 45f;
        internal const float GRIM_IRA_LASER = 75f;
        internal const int GRIM_IRA_ENCIENDE = GRIM_IRA_NACE + (int)GRIM_IRA_CARGA;   // 120
        internal const int GRIM_SUELTA = 170;
        internal const int GRIM_PLEGA = 180;

        // ── EL ESTADO ──
        private byte _mDefFase = D_GRITO;
        private int _mDefReloj = -1;
        private int _mDefUsos;
        private int _mDefFinReloj;          // el reloj del dios cuando acabó el último
        private bool _mDefHubo;             // ¿ya hubo uno?
        private int _mDefDanio;             // el daño de contacto que se guarda
        private Vector2 _mDefAncla;         // el centro de la coreografía (mundo)
        private int _mDefPendiente;         // el umbral que espera su enfriamiento (0: nadie)
        private int _mDefLluvia;            // el brazo de la lluvia (determinista en la red)
        private bool _mDefVistoEnRed;       // (los clientes) el definitivo ya llegó por la red

        // ── LAS CONSULTAS (el dibujo, el jugador preso y el arnés) ──
        internal bool DefinitivoActivo => _mAtaque == A_DEFINITIVO;
        internal byte DefinitivoFase => _mDefFase;
        internal int DefinitivoReloj => _mDefReloj;
        internal int DefinitivoUsos => _mDefUsos;
        internal Vector2 DefinitivoAncla => _mDefAncla;

        // ── v6.237 · EL ARO ──────────────────────────────────────────────
        /// <summary>LA PRESENCIA DEL ARO (0..1) según la fase y su reloj: nace
        /// fundido cuando el frente de bruma del grito pasa por su radio
        /// (del tick 85 al 115), vive entero desde los ojos hasta el
        /// icosaedro, y muere fundido en los 30 ticks que siguen al estallido
        /// de la explosión. El reloj es el de CADA fase: el −1 es el tick en
        /// que ARRANCA la fase (acaba de morir la anterior), y ahí el aro
        /// conserva la presencia con la que terminó esa fase — no parpadea
        /// ni un solo tick entre el grito y el estallido.</summary>
        internal static float AlfaDelAroEn(byte fase, int reloj)
        {
            if (reloj < 0) return fase >= D_OJOS && fase <= D_EXPLOSION ? 1f : 0f;
            if (fase == D_GRITO)
                return Suave01(MathHelper.Clamp((reloj - GRITO_ARO_NACE) / (float)(GRITO_ARO_ENTERO - GRITO_ARO_NACE), 0f, 1f));
            if (fase >= D_OJOS && fase <= D_ICOSAEDRO) return 1f;
            if (fase == D_EXPLOSION)
                return reloj < DEF_ESTALLA_EN ? 1f
                    : 1f - Suave01(MathHelper.Clamp((reloj - DEF_ESTALLA_EN) / (float)ARO_SE_APAGA_EN, 0f, 1f));
            return 0f;
        }

        internal float AlfaDelAro => DefinitivoActivo ? AlfaDelAroEn(_mDefFase, _mDefReloj) : 0f;

        /// <summary>El ARO está vivo: la ley del jugador preso lo hace valer.</summary>
        internal bool DefinitivoEncierra => AlfaDelAro > 0.01f;

        /// <summary>El aro del definitivo de este dios (lo lee el jugador preso
        /// y el velo): su centro, su radio y su presencia.</summary>
        internal static bool AroDelDefinitivo(NPC dios, out Vector2 centro, out float radio, out float alfa)
        {
            centro = Vector2.Zero;
            radio = RADIO_DEL_ARO;
            alfa = 0f;
            if (dios == null || !dios.active || dios.ModNPC is not AethonSellado sellado) return false;
            alfa = sellado.AlfaDelAro;
            centro = sellado._mDefAncla;
            return alfa > 0.01f;
        }

        /// <summary>LA CÁMARA SUJETA AL DIOS: desde que arranca la
        /// cinematográfica hasta que el grito ha creado el aro (la carta:
        /// «durante todo este proceso la camara estara sujeta al jefe» y «la
        /// camara solo debe centrarse al momento de iniciar la cinematica de
        /// ataque, cuando los muros son creados la camara vuelve a ser del
        /// jugador»). Con las figuras la cámara ya es del jugador.</summary>
        internal bool DefinitivoSujetaLaCamara
            => DefinitivoActivo && (_mDefFase == D_ATRACCION
                || (_mDefFase == D_GRITO && _mDefReloj < GRITO_SUELTA));

        /// <summary>La ventana en que las sombras de la página APRISIONAN al
        /// jugador: durante la creación del aro (hasta que el dios lo suelta)
        /// y en el grimorio final.</summary>
        internal bool DefinitivoAprisiona
            => DefinitivoActivo && ((_mDefFase == D_GRITO && _mDefReloj < GRITO_SUELTA)
                || (_mDefFase == D_GRIMORIO && _mDefReloj >= GRIM_ENREDA && _mDefReloj < GRIM_SUELTA));

        /// <summary>v6.235 — LA ATRACCIÓN: la ventana en que las sombras de la
        /// página ARRASTRAN al jugador hasta debajo del dios. v6.237: el
        /// arrastre sigue durante el grito — las sombras tienen al jugador
        /// aprisionado en el punto de encuentro mientras nace el aro.</summary>
        internal bool DefinitivoAtrae
            => DefinitivoActivo && ((_mDefFase == D_ATRACCION && _mDefReloj >= ATRACCION_ENREDA)
                || (_mDefFase == D_GRITO && _mDefReloj < GRITO_SUELTA));

        /// <summary>El punto justo debajo del dios adonde las sombras
        /// arrastran al jugador: donde luego convergen los rayos de los ojos
        /// y nace el cubo.</summary>
        internal Vector2 MetaDeLaAtraccion => _mDefAncla + new Vector2(0f, DEF_NACIMIENTO_Y);

        /// <summary>Los once ojos miran hacia abajo y disparan sus rayos.</summary>
        internal bool DefinitivoMiradaAbajo => DefinitivoActivo && _mDefFase == D_OJOS;

        /// <summary>La ventana en que los rayos hieren donde convergen.</summary>
        internal bool DefinitivoRayosArden
            => DefinitivoMiradaAbajo && _mDefReloj >= DEF_RAYOS_NACEN && _mDefReloj < DEF_RAYOS_MUEREN;

        // ── v6.237 · EL DIOS SE OCULTA EN BRUMA Y LOS OJOS QUEDAN ─────────
        /// <summary>CUÁNTO CUBRE LA BRUMA AL DIOS (0: se ve; 1: no está): se
        /// funde cuando los ojos crean el cubo (del tick 30 al 60 de OJOS),
        /// permanece hundido mientras vive la geometría y la bruma lo
        /// entrega de nuevo en la fase CÁMARA. La bruma que lo tapa la
        /// dibuja DibujarLaBrumaDelDefinitivo.</summary>
        internal float DefinitivoCubreAlDios
        {
            get
            {
                if (!DefinitivoActivo) return 0f;
                if (_mDefFase == D_OJOS)
                    return Suave01(MathHelper.Clamp((_mDefReloj - DEF_RAYOS_NACEN) / 30f, 0f, 1f));
                if (_mDefFase >= D_CUBO && _mDefFase <= D_EXPLOSION) return 1f;
                if (_mDefFase == D_CAMARA)
                    return 1f - Suave01(MathHelper.Clamp((_mDefReloj - 20) / 20f, 0f, 1f));
                return 0f;
            }
        }

        /// <summary>El radio al que giran los ojos en este tick: la órbita
        /// del dios (92 px) o la de la geometría (180 px), con el paso
        /// fundido en los dos extremos de las figuras.</summary>
        internal float OrbitaDeLosOjos
        {
            get
            {
                if (!DefinitivoActivo) return ORBITA_DE_LOS_OJOS;
                if (_mDefFase == D_OJOS)
                    return MathHelper.Lerp(ORBITA_DE_LOS_OJOS, ORBITA_DE_LA_GEOMETRIA,
                        Suave01(MathHelper.Clamp((_mDefReloj - DEF_CUBO_NACE) / (float)(DEF_RAYOS_MUEREN - DEF_CUBO_NACE), 0f, 1f)));
                if (_mDefFase >= D_CUBO && _mDefFase <= D_EXPLOSION) return ORBITA_DE_LA_GEOMETRIA;
                if (_mDefFase == D_CAMARA)
                    return MathHelper.Lerp(ORBITA_DE_LA_GEOMETRIA, ORBITA_DE_LOS_OJOS,
                        Suave01(MathHelper.Clamp(_mDefReloj / 30f, 0f, 1f)));
                return ORBITA_DE_LOS_OJOS;
            }
        }

        /// <summary>LA CARGA DE LOS OJOS (0..1) para el ataque de la fase en
        /// el tick <paramref name="reloj"/>: «los ojos del jefe Aethon sellado
        /// se quedan rodeando la geometria y son estos los que provocan que
        /// de la geometria salga el ataque de ira con shader de universo».
        /// Valora los 40 ticks de carga de cada barrido (el haz nace, sigue a
        /// su presa y ENCIENDE donde siempre) y todo el rato que el haz arde;
        /// −1 si en este tick no carga ni arde ningún ataque.</summary>
        internal static float CargaDeLosOjos(byte fase, int reloj)
        {
            if (reloj < 0) return -1f;
            if (fase == D_EXPLOSION) return reloj < DEF_ESTALLA_EN ? 1f : -1f;
            if (fase < D_CUBO || fase > D_ICOSAEDRO) return -1f;
            float larga = VentanaDeLaCarga(reloj, EntraElBarridoLargo(fase), BARRIDO_LARGO);
            float corta = VentanaDeLaCarga(reloj, EntraElBarridoCorto(fase), FIG_BARRIDO_CORTO);
            return MathF.Max(larga, corta);
        }

        /// <summary>La carga de un barrido (−1 si la figura no lo hace o el
        /// tick está fuera de su ventana): 0 → 1 durante la carga, 1 mientras
        /// el haz arde.</summary>
        private static float VentanaDeLaCarga(int reloj, int enciende, int laser)
        {
            if (enciende < 0) return -1f;
            int nace = NaceElBarrido(enciende);
            int arde = nace + (int)ConductaDelUniverso.CargaDelBarrido;
            if (reloj < nace || reloj >= arde + laser) return -1f;
            return reloj < arde ? (reloj - nace) / (float)(arde - nace) : 1f;
        }

        /// <summary>El tick de la figura en que NACE el haz de un barrido que
        /// enciende en <paramref name="enciende"/>: los 40 ticks de la carga
        /// nueva que se suman a los 20 de la vieja (v6.235).</summary>
        private static int NaceElBarrido(int enciende)
            => enciende - ((int)ConductaDelUniverso.CargaDelBarrido - 20);

        /// <summary>Los ojos cargan un ataque de la geometría: miran al centro
        /// de la figura y sus rayos corren hasta ella.</summary>
        internal bool DefinitivoOjosCargan
            => DefinitivoActivo && (DefinitivoRayosArden || CargaDeLosOjos(_mDefFase, _mDefReloj) >= 0f);

        /// <summary>Los 2 segundos de aturdimiento (solo en la pelea: si el dios
        /// muere aturdido, su muerte manda).</summary>
        internal bool DefinitivoAturdido
            => DefinitivoActivo && Estado == EST_PELEA && _mDefFase == D_ATURDIDO;

        /// <summary>Lo que el cliente adopta al recibir el estado (lo llama
        /// ReceiveExtraAI): el hierro y el daño de contacto siguen a la fase
        /// también en su máquina, que no corre esta IA. El daño de contacto
        /// NO viaja en la red de Terraria: por eso se guarda al primer aviso
        /// y se devuelve entero cuando el definitivo acaba.</summary>
        private void AdoptarElDefinitivoDeLaRed()
        {
            if (DefinitivoActivo)
            {
                if (!_mDefVistoEnRed)
                {
                    _mDefVistoEnRed = true;
                    _mDefDanio = NPC.damage;
                }
                NPC.dontTakeDamage = _mDefFase != D_ATURDIDO;
                NPC.damage = _mDefFase == D_ATURDIDO ? _mDefDanio : 0;
            }
            else if (_mDefVistoEnRed)
            {
                _mDefVistoEnRed = false;
                NPC.dontTakeDamage = false;
                NPC.damage = _mDefDanio;
            }
        }

        // ── v6.237 · LAS ONDAS DEL GRITO (cuentas puras: las lee el arnés) ──
        /// <summary>El radio del frente de la onda <paramref name="onda"/> en el
        /// tick <paramref name="reloj"/> del grito (−1 si aún no ha nacido).</summary>
        internal static float RadioDeLaOnda(int reloj, int onda)
        {
            int desde = reloj - (GRITO_ONDA_PRIMERA + onda * GRITO_ONDA_CADA);
            return desde < 0 ? -1f : desde * GRITO_ONDA_POR_TICK;
        }

        /// <summary>El daño de una onda según la vida del jugador: 11 con 12 o
        /// más de vida (nunca lo deja por debajo de 1); 0 con menos de 12.</summary>
        internal static int DañoDeLaOnda(int vida)
            => vida >= GRITO_VIDA_QUE_LA_ONDA_NO_TOCA ? GRITO_DAÑO_DE_LA_ONDA : 0;

        /// <summary>El radio del frente de la bruma densa del grito: crece
        /// linealmente hasta 2600 px en el tick 110 y ya no retrocede.</summary>
        internal static float RadioDelFrenteDeBruma(int reloj)
            => MathHelper.Clamp(reloj / (float)GRITO_BRUMA_TERMINA, 0f, 1f) * GRITO_BRUMA_ALCANCE;

        private bool EnfriamientoDelDefinitivoCumplido
            => !_mDefHubo || (int)NPC.ai[1] - _mDefFinReloj >= ENFRIAMIENTO_DEL_DEFINITIVO;

        // ── EL ARRANQUE ──
        private void IniciarElDefinitivo(Player presa, int umbral)
        {
            _mSentenciaPendiente = 0;
            _mDefPendiente = 0;
            _mAtaque = A_DEFINITIVO;
            _mPaso = -1;
            _mDefFase = D_ATRACCION;   // v6.235 — primero las sombras atraen
            _mDefReloj = -1;
            _mDefUsos++;
            _mDefHubo = true;
            _mDefDanio = NPC.damage;
            _mDefLluvia = umbral;   // el brazo de la lluvia empieza distinto en cada umbral
            NPC.dontTakeDamage = true;
            NPC.damage = 0;         // el hierro y el daño de contacto se ponen en el MISMO tick

            // «Aethon Sellado se prepara colocándose en el centro»: el centro
            // es el dios, acercado hasta 420 px del jugador si este estaba
            // lejos (la cámara nunca abandona al jugador).
            Vector2 ancla = NPC.Center;
            Vector2 aLaPresa = presa.Center - ancla;
            float lejos = aLaPresa.Length();
            const float margen = 420f;
            if (lejos > margen) ancla = presa.Center - aLaPresa * (margen / lejos);
            _mDefAncla = ancla;
            NPC.velocity = Vector2.Zero;

            // v6.237 — LA COREOGRAFÍA EMPIEZA LIMPIA: ningún ojo colossal
            // del sello queda vivo (medida defensiva: desde la v6.234 el
            // dios ya no los invoca) y toda la familia del sello se apaga.
            DefDespedirALosOjosColosales();
            LimpiarLaFamiliaDelSello();
            DefApagarLosHaces();

            if (!Main.dedServ)
            {
                CamaraCine.Cancelar();
                CamaraCine.Fijar(_mDefAncla, DURACION_DEL_DEFINITIVO + 120);
                Pantalla.Vineta(0.5f, 2f);
            }
            SonarJefe("Sellado_Presagio", 1.0f);
            NPC.netUpdate = true;
        }

        /// <summary>v6.237 — LOS OJOS COLOSALES SE RETIRAN (defensivo). Desde
        /// la v6.234 el dios ya no invoca a sus sirvientes «Ira del Sello»;
        /// si alguno quedara vivo, aquí expira como cuando cumple su vida y
        /// la Ira que tuviera encendida muere con él: la coreografía empieza
        /// sin ningún haz que no haya nacido del ancla.</summary>
        private void DefDespedirALosOjosColosales()
        {
            if (!EsHost) return;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || n.whoAmI == NPC.whoAmI) continue;
                if (n.ModNPC is SirvienteDeOjoDelSello && (int)n.ai[0] == NPC.whoAmI)
                {
                    DefApagarLosHacesDe(n.whoAmI);
                    n.life = 0;
                    n.checkDead();
                }
            }
        }

        // ── EL PASO ──
        private void PasoDelDefinitivo(Player presa)
        {
            if (presa == null || !presa.active || presa.dead)
            {
                // LA VÁLVULA: sin presa viva el definitivo se apaga entero
                DefApagarLosHaces();
                LimpiarLaFamiliaDelSello();
                CamaraCine.Soltar();
                _mDefFase = D_ATURDIDO;
                _mDefReloj = DURACION_ATURDIDO;
            }

            _mDefReloj++;

            // EL DIOS ES DE HIERRO mientras dura SU golpe; solo aturdido,
            // al final, vuelve a sangrar (la recompensa de la carta).
            NPC.dontTakeDamage = _mDefFase != D_ATURDIDO;
            NPC.damage = _mDefFase == D_ATURDIDO ? _mDefDanio : 0;
            EstadoDivino = A_DEFINITIVO;
            ArenaDivina = _mDefAncla;

            switch (_mDefFase)
            {
                case D_ATRACCION: DefAtraccion(presa); break;
                case D_GRITO: DefGrito(presa); break;
                case D_OJOS: DefOjos(presa); break;
                case D_CUBO:
                case D_DODECAEDRO:
                case D_ICOSAEDRO: DefFigura(presa); break;
                case D_EXPLOSION: DefExplosion(presa); break;
                case D_CAMARA: DefCamara(presa); break;
                case D_GRIMORIO: DefGrimorio(presa); break;
                case D_ATURDIDO: DefAturdido(presa); break;
                default: DefAcabarElDefinitivo(presa); break;
            }

            // el reloj viaja cada 10 ticks (los clientes lo adelantan entre
            // mensaje y mensaje: véase PreDraw)
            if (_mDefReloj % 10 == 0) NPC.netUpdate = true;
        }

        /// <summary>El cierre de una fase: corre con el reloj en DURACIÓN − 1
        /// (el reloj de cada fase va de 0 a DURACIÓN − 1: cada fase dura
        /// EXACTAMENTE su constante — los 2 segundos del aturdido son 120 t).</summary>
        private bool SeAcabo(int duracion) => _mDefReloj >= duracion - 1;

        private void DefIrA(byte fase)
        {
            _mDefFase = fase;
            _mDefReloj = -1;
            NPC.netUpdate = true;
            // el hierro y el daño de contacto cambian en el MISMO tick en que
            // arranca la fase: el aturdido nace sangrando, sin un tick de hierro
            NPC.dontTakeDamage = fase != D_ATURDIDO;
            NPC.damage = fase == D_ATURDIDO ? _mDefDanio : 0;
        }

        /// <summary>v6.235 — LA ATRACCIÓN de las sombras de la página (la
        /// carta: «justo antes de iniciar el ataque cinematográfico el jefe
        /// debe usar sus sombras de la página para atraer al jugador justo
        /// debajo de él»): asoman en espiral hacia la presa, la ABRAZAN y la
        /// ARRASTRAN (JugadorPresoDelDefinitivo tira de ella) hasta debajo
        /// del dios — donde luego convergen los rayos de los ojos y nace el
        /// cubo. v6.237: las sombras NO se pliegan aquí — se quedan
        /// aprisionando al jugador durante el grito y se pliegan cuando el
        /// dios lo suelta.</summary>
        private void DefAtraccion(Player presa)
        {
            FlotarHacia(_mDefAncla, 0.10f, 0.22f);
            int r = _mDefReloj;
            if (r == 0)
            {
                DefAsomarLasSombras(presa);
                SonarJefe("Sellado_LatigazoDoble", 0.8f);
            }
            if (r == ATRACCION_ENREDA)
            {
                Sello.SombraDeLaPaginaJefeProyectil.OrdenarEnredar(NPC, presa);
                SonarJefe("Sellado_LatigazoDoble", 0.9f);
                NPC.netUpdate = true;
            }
            if (r >= DURACION_ATRACCION - 1) DefIrA(D_GRITO);
        }

        /// <summary>v6.237 — EL GRITO QUE CREA EL ARO (la carta: «quiero que
        /// los limites que se crean se creen con un grito del jefe Aethon
        /// Sellado, el jefe grita y de el salen ondas expansivas que hacen 11
        /// de daño al jugador por onda pero nunca matan … este grito y ondas
        /// expansivas hacen que del centro del jefe una onda densa de bruma
        /// se expanda hasta mas alla de los bordes de la pantalla y es esta
        /// onda de bruma densa la que creara los limites circulares»).
        ///
        /// El dios, clavado en su ancla, grita; salen tres ondas (una cada 30
        /// ticks) que hieren UNA vez a cada jugador al pasarle por encima
        /// (GolpearConLasOndas); el frente de bruma crece hasta más allá de
        /// la pantalla (lo dibuja DibujarLaBrumaDelDefinitivo) y, al pasar
        /// por los 2000 px, nace el aro (AlfaDelAro). Las sombras de la
        /// página tienen al jugador aprisionado (DefinitivoAprisiona) y la
        /// cámara está sujeta al dios (DefinitivoSujetaLaCamara) hasta el
        /// tick GRITO_SUELTA: allí el dios lo suelta y devuelve la cámara.</summary>
        private void DefGrito(Player presa)
        {
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;
            int r = _mDefReloj;
            if (r == 0)
            {
                SonarJefe("Sellado_Rugido", 1.0f);
                if (!Main.dedServ)
                {
                    Pantalla.Flash(new Color(255, 226, 150), 0.35f, 0.4f);
                    Pantalla.Vineta(0.5f, 2.5f);
                }
            }
            // CADA ONDA, AL NACER: el rugido y su frente visible — el mismo
            // frente que hierve (60 px por tick hasta 2600 px)
            for (int onda = 0; onda < GRITO_ONDAS; onda++)
            {
                if (r != GRITO_ONDA_PRIMERA + onda * GRITO_ONDA_CADA) continue;
                SonarJefe("Sellado_Rugido", 0.75f, 0.22f * onda);
                if (!Main.dedServ)
                    Pantalla.OndaExpansiva(_mDefAncla, GRITO_ONDA_ALCANCE,
                        GRITO_ONDA_ALCANCE / GRITO_ONDA_POR_TICK / 60f, new Color(255, 226, 150), 26f);
            }
            if (EsHost) GolpearConLasOndas();
            if (r == GRITO_SUELTA)
            {
                // «una vez todo el proceso de la creacion de los limites
                // termine entonces el jefe suelta al jugador y devuelve el
                // control de la camara»
                Sello.SombraDeLaPaginaJefeProyectil.OrdenarPlegarse(NPC);
                CamaraCine.Soltar();
                NPC.netUpdate = true;
            }
            if (r >= DURACION_DEL_GRITO - 1) DefIrA(D_OJOS);
        }

        /// <summary>Las ondas del grito hieren: cada frente pasa UNA vez por
        /// cada jugador — el que está entre dónde estuvo el frente en el tick
        /// anterior y dónde está ahora (solo en la máquina que manda).</summary>
        private void GolpearConLasOndas()
        {
            for (int onda = 0; onda < GRITO_ONDAS; onda++)
            {
                float radio = RadioDeLaOnda(_mDefReloj, onda);
                if (radio < 0f || radio > GRITO_ONDA_ALCANCE + GRITO_ONDA_POR_TICK) continue;
                for (int j = 0; j < Main.maxPlayers; j++)
                {
                    Player jugador = Main.player[j];
                    if (jugador == null || !jugador.active || jugador.dead) continue;
                    float lejos = Vector2.Distance(jugador.Center, _mDefAncla);
                    if (lejos > radio || lejos <= radio - GRITO_ONDA_POR_TICK || lejos > GRITO_ONDA_ALCANCE) continue;
                    HerirConLaOnda(jugador);
                }
            }
        }

        /// <summary>El golpe de una onda: NUNCA mata. Con 12 o más de vida
        /// quita 11 (y queda en 1 o más); con menos de 12 hace 0. Va directo
        /// a la vida — como el «dejar en 1» del grimorio final — para que
        /// ningún daño pueda llevar al jugador a la muerte.</summary>
        private void HerirConLaOnda(Player jugador)
        {
            int daño = DañoDeLaOnda(jugador.statLife);
            if (daño > 0)
            {
                jugador.statLife -= daño;
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendData(MessageID.SyncPlayer, -1, -1, null, jugador.whoAmI);
            }
            if (Main.dedServ) return;
            CombatText.NewText(jugador.Hitbox, daño > 0 ? new Color(235, 70, 55) : new Color(170, 170, 180), daño);
        }

        private void DefOjos(Player presa)
        {
            NPC.velocity *= 0.80f;
            int r = _mDefReloj;
            if (r == 0) SonarJefe("Sellado_Rayo", 0.7f, 0.35f);
            if (r == DEF_RAYOS_NACEN) SonarJefe("Sellado_Rayo", 0.95f);
            // LOS RAYOS HIEREN donde convergen (bajo el dios nace el cubo)
            if (DefinitivoRayosArden && r % 15 == 0)
                DefHerirEn(presa, _mDefAncla + new Vector2(0f, DEF_NACIMIENTO_Y), 74f, DañoDivino(0.8f));
            if (r >= DURACION_OJOS - 1) DefIrA(D_CUBO);
        }

        /// <summary>El golpe directo del dios en un punto del mundo (solo en la
        /// máquina que manda; respeta los cuadros de invulnerabilidad).</summary>
        private void DefHerirEn(Player presa, Vector2 punto, float radio, int daño)
        {
            if (!EsHost || daño <= 0 || presa == null || !presa.active || presa.dead || presa.immune) return;
            if (Vector2.Distance(presa.Center, punto) > radio) return;
            try
            {
                presa.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), daño, presa.Center.X < punto.X ? -1 : 1);
            }
            catch (Exception ex)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.Definitivo", ex); }
        }

        /// <summary>Las tres figuras comparten la línea: nace · brilla · barrido
        /// largo · pausa · barrido corto · pausa · implosión.</summary>
        private void DefFigura(Player presa)
        {
            byte fase = _mDefFase;
            int r = _mDefReloj;

            // «Aethon se oculta detrás del cubo»: el dios queda clavado en su
            // ancla mientras la figura vive (la bruma lo tapa: DefinitivoCubreAlDios).
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;

            if (r == 0 && fase != D_CUBO) SonarJefe("Sellado_EstrellaSol", 0.9f);

            // v6.249 — EL CUBO OCUPA EL CENTRO: EL DIOS SACA A SU RECUERDO
            // (la cinemática de las geometrías es su sitio). Solo en la
            // máquina que lleva la lógica; las demás lo reciben por red.
            if (r == 0 && fase == D_CUBO)
            {
                SonarJefe("Sellado_SombrasNacen", 0.9f, -0.3f);
                DefConvocarAlRecuerdo();
            }

            // LA LLUVIA: «lanza proyectiles en grandes cantidades; giran en
            // sentido de las agujas del reloj durante toda la animación»
            if (r >= 20 && r % LLUVIA_CADA == 0) DefSembrarLaLluvia();

            // LOS BARRIDOS (la especificación de la v6.234): el cubo barre una
            // vuelta entera en sentido horario y otra corta al revés; el
            // dodecaedro SOLO el barrido corto al revés; el icosaedro la vuelta
            // larga horaria y luego implosiona con violencia.
            // v6.235 — «la estela debe ser lanzada con una animación igual al
            // ataque Ira de un Ser Exterior»: la estela NACE ANTES, con su
            // carga de 60 t (la línea del radar, el temblor creciente y la
            // campanilla cada 36 t — la misma carga de la Ira del jefe) y
            // ENCIENDE justo donde encendía siempre (Entra… más los 20 t de
            // la carga vieja). El rayo de sonido va con el encendido.
            // v6.237 — el haz es LA IRA CON SHADER DE UNIVERSO y nace del
            // ancla: los ojos que rodean la figura lo cargan (CargaDeLosOjos).
            int naceElLargo = NaceElBarrido(EntraElBarridoLargo(fase));
            if (naceElLargo >= 0 && r == naceElLargo)
                DefLanzarElBarrido(presa, 1f, MathHelper.TwoPi, BARRIDO_LARGO, 1.0f);
            if (r == EntraElBarridoLargo(fase))
                SonarJefe("Sellado_Rayo", 1.0f);
            int naceElCorto = NaceElBarrido(EntraElBarridoCorto(fase));
            if (naceElCorto >= 0 && r == naceElCorto)
                DefLanzarElBarrido(presa, -1f, MathHelper.PiOver2, FIG_BARRIDO_CORTO, 0.9f);
            if (naceElCorto >= 0 && r == EntraElBarridoCorto(fase))
                SonarJefe("Sellado_Rayo", 0.95f);

            if (r >= DuracionDeLaFigura(fase) - 1) DefIrA((byte)(fase + 1));
        }

        /// <summary>v6.249 — HACE NACER AL RECUERDO DEL DIOS sobre el ancla
        /// (su AI lo sube del cuerpo del dios a su puesto y lo devuelve
        /// dentro cuando la cinemática acaba). Solo el lado que lleva la
        /// lógica. La vida del recuerdo no viaja entera por la red: las demás
        /// máquinas la deducen de la del dios en su primer tick.</summary>
        private void DefConvocarAlRecuerdo()
        {
            if (!EsHost) return;
            int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)_mDefAncla.X, (int)_mDefAncla.Y,
                ModContent.NPCType<RecuerdoDelDios>(), 0, NPC.whoAmI, 0f, 0f);
            if (idx < 0 || idx >= Main.maxNPCs) return;
            NPC hijo = Main.npc[idx];
            hijo.lifeMax = System.Math.Max(1, (int)(NPC.lifeMax * RecuerdoDelDios.FraccionDeVida));
            hijo.life = hijo.lifeMax;
            hijo.damage = DañoDivino(0.5f);
            hijo.defDamage = hijo.damage;
            _mRecuerdoWho = idx;
            NPC.netUpdate = true;
        }

        private void DefSembrarLaLluvia()
        {
            float brazo = _mDefLluvia * 0.62f;
            _mDefLluvia++;
            int daño = DañoDivino(0.45f);
            for (int k = 0; k < LLUVIA_RUNAS; k++)
            {
                float ang = brazo + k * MathHelper.TwoPi / LLUVIA_RUNAS;
                Vector2 pos = _mDefAncla + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.8f) * LLUVIA_RADIO0;
                float a = ang;
                Parir<Sello.RunaOrbitanteDelSelloProyectil>(pos, Vector2.Zero, daño, 0f, 0f, 0f, runa =>
                {
                    runa.Angulo0 = a;
                    runa.Vueltas = LLUVIA_VUELTAS;
                    runa.Radio0 = LLUVIA_RADIO0;
                    runa.Radio1 = LLUVIA_RADIO1;
                    runa.Vida = LLUVIA_VIDA;
                });
            }
        }

        /// <summary>Un barrido de la Ira con shader de universo: <paramref name="sentido"/>
        /// +1 es horario, −1 el contrario; <paramref name="arco"/> es lo que
        /// recorre en <paramref name="duracion"/> ticks. Nace en EL ANCLA — el
        /// centro de la geometría, de donde salen los rayos de los ojos —
        /// apuntando medio arco antes del jugador: el barrido le pasa por
        /// encima a mitad de camino. (La duración no viaja por red: por eso
        /// hay DOS conductas, la de la vuelta larga y la de la corta, cada una
        /// con su láser.)</summary>
        private void DefLanzarElBarrido(Player presa, float sentido, float arco, int duracion, float modificador)
        {
            float velocidad = arco / MathF.Max(1, duracion);
            float rumbo0 = _mDefAncla.AngleTo(presa.Center) - sentido * velocidad * duracion * 0.5f;
            int daño = DañoDivino(modificador);
            if (duracion == FIG_BARRIDO_CORTO)
            {
                Libreria.HazDeLaLibreria.Nacer<Libreria.HazHostilDeEfectosProyectil>(NPC.GetSource_FromThis(),
                    _mDefAncla, rumbo0, daño, 0f, NPC.target, new ConductaVueltaCortaDelUniverso
                    {
                        Sentido = sentido, Velocidad = velocidad,
                    }, NPC.whoAmI);
                return;
            }
            Libreria.HazDeLaLibreria.Nacer<Libreria.HazHostilDeEfectosProyectil>(NPC.GetSource_FromThis(),
                _mDefAncla, rumbo0, daño, 0f, NPC.target, new ConductaBarridoDelUniverso
                {
                    Sentido = sentido, Velocidad = velocidad,
                }, NPC.whoAmI);
        }

        private void DefExplosion(Player presa)
        {
            int r = _mDefReloj;
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;
            if (r == 0)
            {
                // «La implosión del icosaedro causa una explosión de 4 haces
                // especiales que salen mientras este implosiona»
                DefNacerLosCuatroHaces();
                SonarJefe("Sellado_Rayo", 1.0f);
            }
            if (r == DEF_ESTALLA_EN)
            {
                // «al explotar del todo las estelas y haces desaparecen»
                DefApagarLosHaces();
                LimpiarLaFamiliaDelSello();
                SonarJefe("Sellado_Rugido", 1.0f);
                if (!Main.dedServ)
                {
                    Pantalla.Flash(new Color(255, 214, 130), 0.6f, 0.5f);
                    Pantalla.Vineta(0.45f, 1.5f);
                    // «una onda expansiva»: dos frentes de la casa (el dorado
                    // delante, el violeta detrás)
                    Pantalla.OndaExpansiva(_mDefAncla, 1150f, 0.85f, new Color(255, 226, 150), 70f);
                    Pantalla.OndaExpansiva(_mDefAncla, 760f, 0.55f, new Color(196, 150, 255), 36f);
                }
            }
            if (r >= DURACION_EXPLOSION - 1) DefIrA(D_CAMARA);
        }

        private void DefNacerLosCuatroHaces()
        {
            int daño = DañoDivino(1.2f);
            for (int k = 0; k < 4; k++)
            {
                float rumbo = k * MathHelper.PiOver2 + 0.35f;
                Libreria.HazDeLaLibreria.Nacer<Libreria.HazHostilDeEfectosProyectil>(NPC.GetSource_FromThis(),
                    _mDefAncla, rumbo, daño, 0f, NPC.target, new ConductaEstallidoDelUniverso
                    {
                        Sentido = k % 2 == 0 ? 1f : -1f, Velocidad = 0.0035f,
                    }, NPC.whoAmI);
            }
        }

        /// <summary>Apaga todos los haces de la librería anclados a este dios.</summary>
        private void DefApagarLosHaces() => DefApagarLosHacesDe(NPC.whoAmI);

        /// <summary>Apaga los haces de la librería anclados al NPC dado (el
        /// dios, o uno de sus sirvientes: su Ira muere con él).</summary>
        private void DefApagarLosHacesDe(int ancla)
        {
            if (!EsHost) return;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.ModProjectile is Libreria.HazDeLaLibreria && (int)p.ai[2] == ancla)
                    p.Kill();
            }
        }

        private void DefCamara(Player presa)
        {
            // «La cámara vuelve a la normalidad» (ya la soltó el grito al
            // crear el aro; también la sueltan los clientes en PreDraw, que no
            // corren esta IA)
            if (_mDefReloj == 0) CamaraCine.Soltar();
            if (SeAcabo(DURACION_CAMARA)) DefIrA(D_GRIMORIO);
        }

        private void DefGrimorio(Player presa)
        {
            int r = _mDefReloj;
            // «El grimorio persigue al jugador»
            FlotarHacia(presa.Center + new Vector2(0f, -110f), 0.09f, 0.20f);
            if (r == 0) DefAsomarLasSombras(presa);
            if (r == GRIM_ENREDA)
            {
                Sello.SombraDeLaPaginaJefeProyectil.OrdenarEnredar(NPC, presa);
                SonarJefe("Sellado_LatigazoDoble", 0.9f);
            }
            if (r == GRIM_IRA_NACE) DefLanzarLaIraFinal(presa);
            if (r == GRIM_IRA_ENCIENDE)
            {
                // «dejando al jugador en 1 de vida»: NUNCA lo mata.
                DefDejarEnUnoDeVida(presa);
                SonarJefe("Sellado_Rugido", 0.8f);
                if (!Main.dedServ)
                {
                    Pantalla.Flash(new Color(255, 236, 170), 0.55f, 0.45f);
                }
            }
            if (r == GRIM_PLEGA) Sello.SombraDeLaPaginaJefeProyectil.OrdenarPlegarse(NPC);
            if (r >= DURACION_GRIMORIO - 1) DefIrA(D_ATURDIDO);
        }

        /// <summary>La corona del rebaño, viva otra vez si el jugador la mató
        /// durante el definitivo, y la orden de asomar.</summary>
        private void DefAsomarLasSombras(Player presa)
        {
            int vivas = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.ModProjectile is Sello.SombraDeLaPaginaJefeProyectil sombra
                    && sombra.DueñoJefe == NPC.whoAmI)
                    vivas++;
            }
            if (vivas == 0 && _mTentaculos > 0) NacerTentaculos(presa, _mTentaculos);
            Sello.SombraDeLaPaginaJefeProyectil.OrdenarAsomar(NPC, presa);
        }

        /// <summary>«Le lanza una Ira del ser exterior mientras lo aprisiona».
        /// El haz es el de siempre (ConductaIraDelJefe) pero SIN daño: al
        /// jugador ya lo dejó en 1 de vida el encendido (DefDejarEnUnoDeVida)
        /// y un golpe más lo mataría.</summary>
        private void DefLanzarLaIraFinal(Player presa)
        {
            float rumbo = NPC.Center.AngleTo(presa.Center);
            Libreria.HazDeLaLibreria.Nacer<Libreria.HazDeLaSentenciaFinalProyectil>(NPC.GetSource_FromThis(),
                NPC.Center, rumbo, 0, 0f, NPC.target,
                new ConductaIraDelJefe { Carga = GRIM_IRA_CARGA, Laser = GRIM_IRA_LASER }, NPC.whoAmI);
            AnotarRC2();
        }

        private void DefDejarEnUnoDeVida(Player presa)
        {
            if (!EsHost || presa == null || !presa.active || presa.dead || presa.statLife <= 1) return;
            presa.statLife = 1;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncPlayer, -1, -1, null, presa.whoAmI);
        }

        private void DefAturdido(Player presa)
        {
            // «Aethon Sellado queda aturdido 2 segundos»: ni se mueve ni
            // ataca; el vaivén del cuerpo lo dibuja DibujarElCuerpo.
            NPC.velocity *= 0.85f;
            if (SeAcabo(DURACION_ATURDIDO)) DefAcabarElDefinitivo(presa);
        }

        /// <summary>El final: el dios vuelve a sangrar y a empujar, y la
        /// coreografía normal sigue desde el ataque que siga en el pool.</summary>
        private void DefAcabarElDefinitivo(Player presa)
        {
            NPC.damage = _mDefDanio;
            NPC.dontTakeDamage = false;
            _mDefFinReloj = (int)NPC.ai[1];
            DefApagarLosHaces();
            if (presa != null && presa.active && !presa.dead) SiguienteAtaque(presa);
            else
            {
                _mAtaque = A_REPOSO;
                _mPaso = -1;
            }
            NPC.netUpdate = true;
        }
    }
}
