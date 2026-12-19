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
    //  LA COREOGRAFÍA (once fases, 1830 ticks = 30,5 s):
    //  10 · ATRACCIÓN   (150 t) — v6.235, la carta: «justo antes de iniciar
    //                            el ataque cinematográfico el jefe debe usar
    //                            sus sombras de la página para atraer al
    //                            jugador justo debajo de él». Las sombras
    //                            asoman, abrazan y ARRASTRAN al jugador hasta
    //                            debajo del dios.
    //   0 · PREPARACIÓN  (90 t) — el dios se coloca en el centro; la cámara
    //                            se fija en él.
    //   1 · CERCO        (60 t) — en los bordes de la pantalla nacen cuatro
    //                            haces que impiden que el jugador escape.
    //   2 · OJOS        (150 t) — los once ojos miran hacia abajo, lanzan
    //                            sus rayos y crean el cubo con una animación.
    //   3 · CUBO        (370 t) — el cubo rota en el centro; el dios, oculto
    //                            detrás, lanza runas en órbita horaria. El
    //                            cubo brilla y barre 360° con el haz del
    //                            universo (horario) y luego 90° al revés.
    //   4 · DODECAEDRO  (190 t) — el cubo implosiona y nace el dodecaedro:
    //                            brilla, hace SOLO el barrido corto al revés
    //                            y implosiona.
    //   5 · ICOSAEDRO   (295 t) — nace el icosaedro: brilla, barre 360° en
    //                            sentido horario y implosiona con violencia.
    //   6 · EXPLOSIÓN   (150 t) — el icosaedro implosiona; nacen cuatro haces
    //                            del universo; se contrae, se agita y estalla.
    //   7 · CÁMARA       (45 t) — la cámara vuelve a la normalidad.
    //   8 · GRIMORIO    (210 t) — el grimorio persigue al jugador, lo
    //                            aprisiona con las sombras de la página y le
    //                            lanza una Ira que lo deja en 1 de vida.
    //   9 · ATURDIDO    (120 t) — los 2 segundos de la carta; luego la
    //                            coreografía normal sigue.
    //
    //  «NO DEBE SER LANZADO TAN SEGUIDO»: la Ira suelta del umbral y las
    //  dos Iras del rebaño MURIERON; y v6.235, la carta: «toda la animación
    //  y coreografía del nuevo ataque cinematográfico debe ser con el jefe
    //  Aethon sellado en fase 3» — solo sale al cruzar el 33 % de vida,
    //  como máximo UNO por pelea (el enfriamiento de 1500 ticks queda de
    //  válvula por si algo raro llegara a nacer antes).
    //
    //  El dibujo vive en AethonSelladoDefinitivoDibujo.cs; el haz nuevo, en
    //  VFX/Libreria/ConductasDelUniverso.cs.
    // ======================================================================
    public partial class AethonSellado
    {
        // ── LAS FASES (viajan en red: SendExtraAI) ──
        internal const byte D_PREPARACION = 0;
        internal const byte D_CERCO = 1;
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

        /// <summary>Las once fases, en orden (el arnés las recorre).</summary>
        internal static readonly byte[] FasesDelDefinitivo =
        {
            D_ATRACCION, D_PREPARACION, D_CERCO, D_OJOS, D_CUBO, D_DODECAEDRO, D_ICOSAEDRO,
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

        internal const int DURACION_PREPARACION = 90;
        internal const int DURACION_CERCO = 60;
        internal const int DURACION_OJOS = 150;
        internal const int DURACION_DEL_CUBO = 370;        // nace, brilla, la vuelta larga horaria y la corta al revés, implosión
        internal const int DURACION_DEL_DODECAEDRO = 190;  // nace, brilla, SOLO el barrido corto al revés, implosión
        internal const int DURACION_DEL_ICOSAEDRO = 295;   // nace, brilla, la vuelta larga horaria, implosión violenta
        internal const int DURACION_DE_LAS_FIGURAS = DURACION_DEL_CUBO + DURACION_DEL_DODECAEDRO + DURACION_DEL_ICOSAEDRO;   // 855
        internal const int DURACION_EXPLOSION = 150;
        internal const int DURACION_CAMARA = 45;
        internal const int DURACION_GRIMORIO = 210;
        internal const int DURACION_ATURDIDO = 120;   // los 2 segundos de la carta

        /// <summary>La suma de las once fases (1830 ticks = 30,5 s).</summary>
        internal const int DURACION_DEL_DEFINITIVO = DURACION_ATRACCION + DURACION_PREPARACION + DURACION_CERCO + DURACION_OJOS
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

        // ── LA LÍNEA DE CADA FIGURA (el cubo, el dodecaedro y el icosaedro) ──
        internal const int FIG_NACE = 40;             // la figura crece hasta su tamaño
        internal const int FIG_BRILLA = 30;           // el cubo brilla en el centro
        internal const int FIG_BARRIDO_LARGO_EN = FIG_NACE + FIG_BRILLA;   // 70
        internal const int FIG_PAUSA = 30;
        internal const int FIG_BARRIDO_CORTO = 45;
        internal const int FIG_IMPLOSIONA = 45;
        internal const int BARRIDO_LARGO = 150;       // una vuelta entera en 2,5 s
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
                : FIG_BARRIDO_LARGO_EN + BARRIDO_LARGO + FIG_PAUSA;   // 70 · 250

        /// <summary>El tick de la fase en que la figura implosiona (las últimas
        /// FIG_IMPLOSIONA ticks de su vida).</summary>
        internal static int EntraLaImplosion(byte fase)
            => DuracionDeLaFigura(fase) - FIG_IMPLOSIONA;   // 325 · 145 · 250

        internal static int DuracionDeLaFaseDelDefinitivo(byte fase) => fase switch
        {
            D_ATRACCION => DURACION_ATRACCION,
            D_PREPARACION => DURACION_PREPARACION,
            D_CERCO => DURACION_CERCO,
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
        private byte _mDefFase = D_PREPARACION;
        private int _mDefReloj = -1;
        private int _mDefUsos;
        private int _mDefFinReloj;          // el reloj del dios cuando acabó el último
        private bool _mDefHubo;             // ¿ya hubo uno?
        private int _mDefDanio;             // el daño de contacto que se guarda
        private Vector2 _mDefAncla;         // el centro de la coreografía (mundo)
        private Vector2 _mDefCerco;         // los semilados del cerco (mundo)
        private int _mDefPendiente;         // el umbral que espera su enfriamiento (0: nadie)
        private int _mDefLluvia;            // el brazo de la lluvia (determinista en la red)
        private bool _mDefVistoEnRed;       // (los clientes) el definitivo ya llegó por la red

        // ── LAS CONSULTAS (el dibujo, el jugador preso y el arnés) ──
        internal bool DefinitivoActivo => _mAtaque == A_DEFINITIVO;
        internal byte DefinitivoFase => _mDefFase;
        internal int DefinitivoReloj => _mDefReloj;
        internal int DefinitivoUsos => _mDefUsos;
        internal Vector2 DefinitivoAncla => _mDefAncla;
        internal Vector2 DefinitivoCerco => _mDefCerco;

        /// <summary>Las fases en que los cuatro haces del borde encierran al
        /// jugador: desde que nacen (el primer tick del cerco) hasta que estalla
        /// el icosaedro. El reloj es el de CADA fase: por eso solo se mira en
        /// la explosión (antes se miraba en todas y el muro se apagaba a los
        /// 90 ticks de cada fase — lo destapó el banco del arnés). El −1 es el
        /// reloj del tick en que una fase acaba: ahí el cerco ya no existe.</summary>
        internal bool DefinitivoEncierra
            => DefinitivoActivo && ((_mDefFase > D_CERCO && _mDefFase < D_EXPLOSION) || _mDefFase == D_CERCO
                || (_mDefFase == D_EXPLOSION && _mDefReloj >= 0 && _mDefReloj < DEF_ESTALLA_EN));

        /// <summary>La ventana en que las sombras de la página APRISIONAN al jugador.</summary>
        internal bool DefinitivoAprisiona
            => DefinitivoActivo && _mDefFase == D_GRIMORIO && _mDefReloj >= GRIM_ENREDA && _mDefReloj < GRIM_SUELTA;

        /// <summary>v6.235 — LA ATRACCIÓN: la ventana en que las sombras de la
        /// página ARRASTRAN al jugador hasta debajo del dios.</summary>
        internal bool DefinitivoAtrae
            => DefinitivoActivo && _mDefFase == D_ATRACCION && _mDefReloj >= ATRACCION_ENREDA;

        /// <summary>El punto justo debajo del dios adonde las sombras
        /// arrastran al jugador: donde luego convergen los rayos de los ojos
        /// y nace el cubo.</summary>
        internal Vector2 MetaDeLaAtraccion => _mDefAncla + new Vector2(0f, DEF_NACIMIENTO_Y);

        /// <summary>Los once ojos miran hacia abajo y disparan sus rayos.</summary>
        internal bool DefinitivoMiradaAbajo => DefinitivoActivo && _mDefFase == D_OJOS;

        /// <summary>La ventana en que los rayos hieren donde convergen.</summary>
        internal bool DefinitivoRayosArden
            => DefinitivoMiradaAbajo && _mDefReloj >= DEF_RAYOS_NACEN && _mDefReloj < DEF_RAYOS_MUEREN;

        /// <summary>El dios se oculta detrás de la figura.</summary>
        internal bool DefinitivoOcultaAlDios
            => DefinitivoActivo && _mDefFase >= D_CUBO && _mDefFase <= D_EXPLOSION;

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

        /// <summary>El cerco como rectángulo del mundo (lo lee el jugador preso).</summary>
        internal static bool CercoDelDefinitivo(NPC dios, out Vector2 ancla, out Vector2 mitad)
        {
            ancla = Vector2.Zero;
            mitad = Vector2.Zero;
            if (dios == null || !dios.active || dios.ModNPC is not AethonSellado sellado || !sellado.DefinitivoEncierra)
                return false;
            ancla = sellado._mDefAncla;
            mitad = sellado._mDefCerco;
            return mitad.X > 1f && mitad.Y > 1f;
        }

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

            // «Aethon Sellado se prepara colocándose en el centro»: el centro
            // es el dios, acercado hasta 420 px del jugador si este estaba
            // lejos (la cámara nunca abandona al jugador).
            Vector2 ancla = NPC.Center;
            Vector2 aLaPresa = presa.Center - ancla;
            float lejos = aLaPresa.Length();
            const float margen = 420f;
            if (lejos > margen) ancla = presa.Center - aLaPresa * (margen / lejos);
            _mDefAncla = ancla;
            _mDefCerco = MedidasDelCerco();
            NPC.velocity = Vector2.Zero;

            LimpiarLaFamiliaDelSello();
            DefApagarLosHaces();

            if (!Main.dedServ)
            {
                CamaraCine.Cancelar();
                CamaraCine.Fijar(_mDefAncla, DURACION_DEL_DEFINITIVO + 120);
                Pantalla.Sacudir(4f, 0.5f, "Sellado-definitivo");
                Pantalla.Vineta(0.5f, 2f);
            }
            SonarJefe("Sellado_Presagio", 1.0f);
            NPC.netUpdate = true;
        }

        /// <summary>v6.236 — LA FRACCIÓN DE LA PANTALLA QUE OCUPA LA SALA
        /// (del semiancho y del semialto visibles, con el zoom del juego).</summary>
        internal const float FRACCION_DE_LA_SALA = 0.84f;

        /// <summary>v6.236 — LOS SEMILADOS DE LA SALA. Hasta la v6.235 el
        /// cerco era la MITAD EXACTA de la pantalla (acotada a 820–1180 por
        /// 460–660): los muros vivían en el borde mismo de la pantalla, se
        /// cortaban y apenas se veían. Ahora la sala ocupa el 84 % de la
        /// mitad de la pantalla, con un suelo de 820 × 460 — el sitio para el
        /// que se midieron las figuras — y un techo de 1000 × 560, para que
        /// en un monitor grande siga siendo una sala y no un país. En el
        /// servidor dedicado no hay pantalla —y en la red manda el
        /// servidor—: la sala mide 820 × 460, como en una pantalla de 1080p.</summary>
        private static Vector2 MedidasDelCerco()
        {
            if (Main.dedServ) return new Vector2(820f, 460f);
            float zoom = MathF.Max(0.5f, Main.GameViewMatrix.Zoom.X);
            Vector2 mitad = new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f / zoom * FRACCION_DE_LA_SALA;
            return new Vector2(
                MathHelper.Clamp(mitad.X, 820f, 1000f),
                MathHelper.Clamp(mitad.Y, 460f, 560f));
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
                case D_PREPARACION: DefPreparacion(presa); break;
                case D_CERCO: DefCerco(presa); break;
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
        }

        /// <summary>v6.235 — LA ATRACCIÓN de las sombras de la página (la
        /// carta: «justo antes de iniciar el ataque cinematográfico el jefe
        /// debe usar sus sombras de la página para atraer al jugador justo
        /// debajo de él»): asoman en espiral hacia la presa, la ABRAZAN y la
        /// ARRASTRAN (JugadorPresoDelDefinitivo tira de ella) hasta debajo
        /// del dios — donde luego convergen los rayos de los ojos y nace el
        /// cubo. Ahí se pliegan y empieza el definitivo de siempre.</summary>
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
            if (r >= DURACION_ATRACCION - 1)
            {
                Sello.SombraDeLaPaginaJefeProyectil.OrdenarPlegarse(NPC);
                DefIrA(D_PREPARACION);
            }
        }

        private void DefPreparacion(Player presa)
        {
            FlotarHacia(_mDefAncla, 0.10f, 0.22f);
            if (SeAcabo(DURACION_PREPARACION)) DefIrA(D_CERCO);
        }

        /// <summary>Los ticks que le quedan al cerco desde su nacimiento hasta
        /// el estallido de la explosión.</summary>
        internal const int DURACION_DEL_CERCO = DURACION_CERCO + DURACION_OJOS + DURACION_DE_LAS_FIGURAS
            + DEF_ESTALLA_EN;

        private void DefCerco(Player presa)
        {
            NPC.velocity *= 0.80f;
            if (_mDefReloj == 0) DefNacerElCerco();
            if (SeAcabo(DURACION_CERCO)) DefIrA(D_OJOS);
        }

        /// <summary>«En los bordes de la pantalla sale un haz que impide que
        /// el jugador escape»: cuatro muros tendidos sobre los lados del
        /// rectángulo del cerco.
        ///
        /// v6.236 — CADA MURO NACE EN UNA ESQUINA y corre entero hasta la
        /// opuesta (allí queda su corona rúnica: el sello de la esquina; el
        /// largo lo rehace cada tick la conducta con los semilados del
        /// dios). Hasta la v6.235 cada muro nacía 1200 px ANTES de su
        /// esquina y corría 4800 px: se pasaba del rectángulo, se cruzaba
        /// con su vecino en las esquinas y, con 350 px de grosor, era una
        /// banda plana en el borde de la pantalla.</summary>
        private void DefNacerElCerco()
        {
            Vector2 a = _mDefAncla, m = _mDefCerco;
            int daño = DañoDivino(0.6f);
            DefLanzarElCerco(a - m, 0f, daño);                                         // arriba: de la esquina izquierda a la derecha
            DefLanzarElCerco(a + new Vector2(m.X, -m.Y), MathHelper.PiOver2, daño);    // derecha: de arriba hacia abajo
            DefLanzarElCerco(a + m, MathHelper.Pi, daño);                              // abajo: de la derecha a la izquierda
            DefLanzarElCerco(a + new Vector2(-m.X, m.Y), -MathHelper.PiOver2, daño);   // izquierda: de abajo hacia arriba
        }

        private void DefLanzarElCerco(Vector2 boca, float rumbo, int daño)
            => Libreria.HazDeLaLibreria.Nacer<Libreria.HazHostilDeEfectosProyectil>(NPC.GetSource_FromThis(),
                boca, rumbo, daño, 0f, NPC.target, new ConductaCercoDelUniverso(), NPC.whoAmI);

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
            // ancla mientras la figura vive.
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;

            if (r == 0 && fase != D_CUBO) SonarJefe("Sellado_EstrellaSol", 0.9f);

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
            int naceElLargo = EntraElBarridoLargo(fase) - ((int)ConductaDelUniverso.CargaDelBarrido - 20);
            if (naceElLargo >= 0 && r == naceElLargo)
                DefLanzarElBarrido(presa, 1f, MathHelper.TwoPi, BARRIDO_LARGO, 1.0f);
            if (r == EntraElBarridoLargo(fase))
                SonarJefe("Sellado_Rayo", 1.0f);
            int naceElCorto = EntraElBarridoCorto(fase) - ((int)ConductaDelUniverso.CargaDelBarrido - 20);
            if (naceElCorto >= 0 && r == naceElCorto)
                DefLanzarElBarrido(presa, -1f, MathHelper.PiOver2, FIG_BARRIDO_CORTO, 0.9f);
            if (naceElCorto >= 0 && r == EntraElBarridoCorto(fase))
                SonarJefe("Sellado_Rayo", 0.95f);

            if (r >= DuracionDeLaFigura(fase) - 1) DefIrA((byte)(fase + 1));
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

        /// <summary>Un barrido del universo: <paramref name="sentido"/> +1 es
        /// horario, −1 el contrario; <paramref name="arco"/> es lo que recorre
        /// en <paramref name="duracion"/> ticks. Nace apuntando medio arco
        /// antes del jugador: el barrido le pasa por encima a mitad de camino.
        /// (La duración no viaja por red: por eso hay DOS conductas, la de la
        /// vuelta larga y la de la corta, cada una con su láser.)</summary>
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
                    Pantalla.Sacudir(13f, 0.9f, "Sellado-definitivo");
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
        private void DefApagarLosHaces()
        {
            if (!EsHost) return;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.ModProjectile is Libreria.HazDeLaLibreria && (int)p.ai[2] == NPC.whoAmI)
                    p.Kill();
            }
        }

        private void DefCamara(Player presa)
        {
            // «La cámara vuelve a la normalidad» (también la sueltan los
            // clientes en PreDraw, que no corren esta IA)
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
                    Pantalla.Sacudir(10f, 0.8f, "Sellado-definitivo-ira");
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
