// ============================================================================
//  AethonSelladoMotorDivino — v6.201 — EL MOTOR DE LAS TRES REFERENCIAS,
//  VESTIDO CON LA FAMILIA ORGÁNICA DEL SELLO.
//
//  LA CARTA (parafraseada): la IA de ataque debe ser la COMBINACIÓN de
//  la IA y coreografía de LAS TRES REFERENCIAS investigadas (el detalle
//  con fuentes vive en tools/investigacion_referencias_v6200.md, FUERA
//  del mod) y, desde la v6.201: «optimiza la coreografia y ataques de
//  Aethon sellado y sobre sus proyectiles, recuerda nada de proyectiles
//  que san geometria plana».
//
//  QUÉ CAMBIA EN LA v6.201 (y qué NO):
//   · LAS BALAS: ya no salen del Arsenal geométrico (discos, elipses y
//     anillos planos). TODO lo que el dios dispara es la FAMILIA DEL
//     SELLO (ProyectilesDelSello.cs): coágulos de tinta, lanzas de bruma,
//     colmillos que llueven y estallan, zarpazos de tres garras y haces
//     CONCENTRADOS de filamento. Todo negro y morado, todo con volumen.
//   · LOS ATAQUES: el mismo esqueleto de las tres referencias (fase 1
//     con CICLO FIJO, fase 2 con POOL ALEATORIO, fase 3 la desesperación),
//     con cada ataque reescrito sobre la familia y dos nuevos ajustes:
//     la jaula de tinta se cierra alrededor de la presa mientras el haz
//     barre, y el ZARPAZO TRIPLE (fase 2+) rasga tres líneas a la vez.
//   · LAS REGLAS DE LA CASA: si ataca con un ojo es un MINION (el ataque
//     de los ojos son los OjoSelladoMinion de la casa, no proyectiles);
//     si ataca con un rayo es un rayo CONCENTRADO (HazDelSello: el
//     filamento de vértices con sus tres fundas); nada de círculos planos.
//   · LA LEY DE LA VISTA: en servidor dedicado (sin pantalla) la vista es
//     el marco de 2080×1240 px alrededor de la presa — antes el jefe se
//     quedaba fuera de cámara en multijugador.
//   · EL DAÑO: UNA sola fórmula (DañoDivino) para todo el dios.
//   · EL TELÓN de las transiciones cuenta hacia atrás en Pelear (desde la
//     v6.195 se quedaba clavado en 90 y el anillo carmín no moría nunca).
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
//  LA MEZCLA (los 15 ataques de la numeración):
//   0  LANZAS PREDICTIVAS   la señal de tinta que crece hacia el FUTURO y el asta que lo cruza
//   1  VÓMITO CAZADOR       4 ráfagas de 5 coágulos curvos + 2 cazadores lentos por ráfaga
//   2  ESPIRAL DE TINTA     3 (4 en f3) brazos que giran — el hueco entre brazos es el punto seguro
//   3  OJOS DEL SELLO       2/3/4 ojos MINION que orbitan y se zambullen (máx. 4 vivos)
//   4  ALIENTO Y COLMILLOS  lluvia lenta de coágulos + colmillos que caen sobre el FUTURO y estallan
//   5  CINCO EMBESTIDAS     5 (7 en f3) embestidas anunciadas, con rastro de tinta
//   6  JAULA Y HAZ          14/16 coágulos cierran el anillo; dos haces opuestos barren desde el dios
//   7  BULLET ESTRELLA      teleport + INVULNERABLE + la estrella que se abre
//   8  TENTÁCULOS CIERRAN   la corona de tentáculos azota en hélice + la lluvia que acompaña
//   9  ESTRELLA OCHO        8 puntas convergen al centro y luego salen
//  10  ANILLOS MASIVOS      3 anillos con homing tardío
//  11  TELEPORT + DASH      desaparece y embiste, con rastro de tinta
//  12  RAYO GIGANTE (f3)    dos haces de 2200 px que giran contra la órbita del dios
//  13  REPOSO               la pausa elegante que anuncia
//  14  ZARPAZO TRIPLE (f2+) tres garras de tinta rasgan tres líneas sobre el FUTURO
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
using Sello = AethonMod.Content.Projectiles.Jefes;

namespace AethonMod.Content.NPCs
{
    public partial class AethonSellado
    {
        // ════════════════════════════════════════════════════════════
        //  LOS ATAQUES DE LA MEZCLA (la numeración del pool — viaja en red)
        // ════════════════════════════════════════════════════════════
        private const byte A_LANZAS_PREDICTIVAS = 0;
        private const byte A_VOMITO_CAZADOR = 1;
        private const byte A_ESPIRAL_DE_TINTA = 2;
        private const byte A_OJOS_DEL_SELLO = 3;
        private const byte A_ALIENTO_Y_COLMILLOS = 4;
        private const byte A_CINCO_EMBESTIDAS = 5;
        private const byte A_JAULA_Y_HAZ = 6;
        private const byte A_BULLET_ESTRELLA = 7;
        private const byte A_TENTACULOS_CIERRAN = 8;
        private const byte A_ESTRELLA_OCHO = 9;
        private const byte A_ANILLOS_MASIVOS = 10;
        private const byte A_TELEPORT_DASH = 11;
        private const byte A_RAYO_GIGANTE = 12;
        private const byte A_REPOSO = 13;
        private const byte A_ZARPAZO_TRIPLE = 14;

        // ── EL ESTADO ──
        private byte _mAtaque = A_REPOSO;
        private int _mPaso;
        private int _mFaseVida = 1;        // 1 · 2 · 3
        private int _mRugido;
        private int _mTentaculos;
        private int _mGolpeActual;         // el contador de las 5 embestidas
        private Vector2 _mPuntoFuturo;
        private float _mAnguloEspiral;
        // EL ZARPAZO TRIPLE: el dios recuerda las tres líneas que anunció
        // (solo las lee el lado que lleva la lógica: no viaja por la red)
        private readonly Vector2[] _mZarpaOrigen = new Vector2[3];
        private readonly Vector2[] _mZarpaDir = new Vector2[3];
        private float _mZarpaLargo = 320f;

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

        // ── LA VIDA (la tabla de la casa — la carta v6.202: «a ese cálculo
        //    sumale 10000000 de vida y el resultado final lo multiplicas
        //    por 2,66» — verificado con código en scripts/vida_jefe_v6202.py:
        //    normal (9.600.000+10.000.000)×2,66 = 52.136.000 · experto
        //    (11.000.000+10.000.000)×2,66 = 55.860.000 · zenit
        //    (100.000.000+10.000.000)×2,66 = 292.600.000) ──
        private int VidaTotalDeidad()
        {
            if (SemillaSecreta && Main.zenithWorld) return 292_600_000;
            if (Main.expertMode) return 55_860_000;   // maestro también es experto
            return 52_136_000;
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
            NPC.lifeMax = (int)System.Math.Round(NPC.lifeMax * bossAdjustment / (Main.masterMode ? 3f : 2f));
            NPC.lifeMax += IncrementoDeVida(Main.player[NPC.target]);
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

            // (1) LOS UMBRALES DE LA CARTA: 66% y 33% — cada cine UNA vez
            float frac = NPC.lifeMax > 0 ? (float)NPC.life / NPC.lifeMax : 1f;
            if (_mFaseVida == 1 && frac <= 0.66f) { _mFaseVida = 2; EntrarCineFase(presa, 2); return; }
            if (_mFaseVida == 2 && frac <= 0.33f) { _mFaseVida = 3; EntrarCineFase(presa, 3); return; }

            // (2) EL RUGIDO DEL 33% (la carta: 3 segundos exactos)
            if (_mRugido > 0) { PasoRugido(presa); return; }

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
            switch (_mAtaque)
            {
                case A_LANZAS_PREDICTIVAS: PasoLanzasPredictivas(presa); break;
                case A_VOMITO_CAZADOR: PasoVomitoCazador(presa); break;
                case A_ESPIRAL_DE_TINTA: PasoEspiralDeTinta(presa); break;
                case A_OJOS_DEL_SELLO: PasoOjosDelSello(presa); break;
                case A_ALIENTO_Y_COLMILLOS: PasoAlientoYColmillos(presa); break;
                case A_CINCO_EMBESTIDAS: PasoCincoEmbestidas(presa); break;
                case A_JAULA_Y_HAZ: PasoJaulaYHaz(presa); break;
                case A_BULLET_ESTRELLA: PasoBulletEstrella(presa); break;
                case A_TENTACULOS_CIERRAN: PasoTentaculosCierran(presa); break;
                case A_ESTRELLA_OCHO: PasoEstrellaOcho(presa); break;
                case A_ANILLOS_MASIVOS: PasoAnillosMasivos(presa); break;
                case A_TELEPORT_DASH: PasoTeleportDash(presa); break;
                case A_RAYO_GIGANTE: PasoRayoGigante(presa); break;
                case A_ZARPAZO_TRIPLE: PasoZarpazoTriple(presa); break;
                case A_REPOSO: PasoReposo(presa); break;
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
            byte eleccion;
            if (_mFaseVida == 1)
            {
                // EL CICLO FIJO (la referencia 1 en fase 1): la lección que
                // el jugador aprende — aviso, ráfaga, espiral, ojos, aliento,
                // embestidas, jaula y de nuevo
                eleccion = _mAtaque switch
                {
                    A_REPOSO => A_LANZAS_PREDICTIVAS,
                    A_LANZAS_PREDICTIVAS => A_VOMITO_CAZADOR,
                    A_VOMITO_CAZADOR => A_ESPIRAL_DE_TINTA,
                    A_ESPIRAL_DE_TINTA => A_OJOS_DEL_SELLO,
                    A_OJOS_DEL_SELLO => A_ALIENTO_Y_COLMILLOS,
                    A_ALIENTO_Y_COLMILLOS => A_CINCO_EMBESTIDAS,
                    A_CINCO_EMBESTIDAS => A_JAULA_Y_HAZ,
                    _ => A_REPOSO,
                };
            }
            else if (_mFaseVida == 2)
            {
                // EL POOL ALEATORIO (la referencia 1 en fase 2 + el dragón +
                // la carta): todo el arsenal, sin repetir el que acaba de salir
                byte[] pool = _mTentaculos > 0
                    ? new byte[] { A_LANZAS_PREDICTIVAS, A_VOMITO_CAZADOR, A_ESPIRAL_DE_TINTA, A_OJOS_DEL_SELLO,
                        A_ALIENTO_Y_COLMILLOS, A_CINCO_EMBESTIDAS, A_JAULA_Y_HAZ, A_BULLET_ESTRELLA,
                        A_TENTACULOS_CIERRAN, A_ESTRELLA_OCHO, A_ANILLOS_MASIVOS, A_TELEPORT_DASH, A_ZARPAZO_TRIPLE }
                    : new byte[] { A_LANZAS_PREDICTIVAS, A_VOMITO_CAZADOR, A_ESPIRAL_DE_TINTA, A_OJOS_DEL_SELLO,
                        A_ALIENTO_Y_COLMILLOS, A_CINCO_EMBESTIDAS, A_JAULA_Y_HAZ, A_BULLET_ESTRELLA,
                        A_ESTRELLA_OCHO, A_ANILLOS_MASIVOS, A_TELEPORT_DASH, A_ZARPAZO_TRIPLE };
                do { eleccion = pool[Main.rand.Next(pool.Length)]; }
                while (eleccion == _mAtaque && pool.Length > 1);
            }
            else
            {
                // LA DESESPERACIÓN: solo lo letal, todo más rápido (errático —
                // la carta): embestidas, estrella, anillos, teleport, el rayo
                // gigante, el zarpazo y (si la corona vive) los tentáculos
                byte[] pool = _mTentaculos > 0
                    ? new byte[] { A_CINCO_EMBESTIDAS, A_BULLET_ESTRELLA, A_ANILLOS_MASIVOS,
                        A_TELEPORT_DASH, A_RAYO_GIGANTE, A_ZARPAZO_TRIPLE, A_TENTACULOS_CIERRAN }
                    : new byte[] { A_CINCO_EMBESTIDAS, A_BULLET_ESTRELLA, A_ANILLOS_MASIVOS,
                        A_TELEPORT_DASH, A_RAYO_GIGANTE, A_ZARPAZO_TRIPLE };
                do { eleccion = pool[Main.rand.Next(pool.Length)]; }
                while (eleccion == _mAtaque && pool.Length > 1);
            }
            _mAtaque = eleccion;
            NPC.netUpdate = true;
        }

        // ════════════════════════════════════════════════════════════
        //  LOS CINES DE FASE (la carta) — cámara, bruma, tentáculos, rugido
        // ════════════════════════════════════════════════════════════
        private void EntrarCineFase(Player presa, int fase)
        {
            _mAtaque = A_REPOSO; _mPaso = 0;
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
            AnunciarFaseDivina(fase);
            if (!Main.dedServ)
            {
                global::AethonMod.Content.Coreografia.CamaraCine.Enfocar(NPC.Center, fase == 2 ? 2.2f : 3.4f);
                // v6.201: la bruma se dibuja en DibujarLaBruma (PreDraw), no desde la lógica.
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.5f), NPC.Center);
            // v6.201 — el cruce limpia TODO lo que el dios tenía en el aire
            // (la familia nueva también: antes solo moría el Arsenal viejo)
            LimpiarLaFamiliaDelSello();

            if (fase == 2)
            {
                // EL 66%: LOS 5 TENTÁCULOS (la carta) — nacen del CENTRO del jefe
                _mTentaculos = 5;
                NacerTentaculos(presa, 5);
            }
            else
            {
                // EL 33%: EL RUGIDO (3 s) — al terminar nacen TODOS
                _mRugido = 180;
            }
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
                int nivel = Systems.DespertarGrimorio.NivelDe(presa);
                int extra = System.Math.Max(0, System.Math.Min(nivel - 5, 10));
                _mTentaculos = 5 + extra;
                NacerTentaculos(presa, _mTentaculos);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                NPC.netUpdate = true;
            }
        }

        // ── LAS SOMBRAS DE LA PÁGINA DEL JEFE (SombraDeLaPaginaJefeProjectile
        //    — la copia del arma, v6.202 — la
        //    cura del bug de la v6.199: NACEN DEL JEFE, PERSIGUEN AL
        //    JUGADOR — el proyectil del arma prestado NO se usa más) ──
        private void NacerTentaculos(Player presa, int cuantos)
        {
            if (!EsHost) return;
            // v6.202 — LA SOMBRA DE LA PÁGINA DEL JEFE (la carta): los tentáculos
            // del dios son LA COPIA del proyectil del arma (misma piel: la masa
            // lisa y la bruma de la página) adaptada al jefe — sin tocar al arma.
            int tipo = ModContent.ProjectileType<Sello.SombraDeLaPaginaJefeProjectile>();
            int semilla = Main.rand.Next(1, 999999);
            for (int i = 0; i < cuantos; i++)
            {
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    NPC.Center, Vector2.Zero, tipo, DañoDivino(0.45f), 0f, Main.myPlayer);
                if (idx >= 0 && idx < Main.maxProjectiles &&
                    Main.projectile[idx].ModProjectile is Sello.SombraDeLaPaginaJefeProjectile sombra)
                {
                    sombra.Indice = i;
                    sombra.Total = cuantos;
                    sombra.DueñoJefe = NPC.whoAmI;
                    sombra.Semilla = semilla;
                    Main.projectile[idx].netUpdate = true;
                }
            }
        }

        private void DirigirTentaculos(Player presa)
        {
            if (_mTentaculos <= 0) return;
            // la corona la lleva cada sombra (su IA orbital propia);
            // aquí solo el RENACIMIENTO si la corona murió sola
            int tipo = ModContent.ProjectileType<Sello.SombraDeLaPaginaJefeProjectile>();
            int vivos = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.type == tipo && p.hostile) vivos++;
            }
            if (vivos == 0 && _mRugido == 0 && NPC.life > NPC.lifeMax * 0.10f && EsHost)
                NacerTentaculos(presa, _mTentaculos);
        }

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

        /// <summary>EL COÁGULO: la bala de la familia. `giro` > 0 curva fija;
        /// < 0 caza a la presa tras 30 t; 0 vuela recta.</summary>
        private void Coagulo(Vector2 pos, Vector2 vel, float modificador, float giro = 0f)
            => Parir<Sello.CoguloDeTintaProjectile>(pos, vel, DañoDivino(modificador), 0f, vel.Length(), giro);

        /// <summary>EL FUTURO de la presa: dónde estará en `ticks` si no
        /// cambia de rumbo (la velocidad se acota: la predicción jamás se
        /// va de la vista).</summary>
        private static Vector2 Prediccion(Player presa, float ticks)
        {
            Vector2 v = presa.velocity;
            if (v.LengthSquared() > 22f * 22f) v = v * (22f / v.Length());
            return presa.Center + v * ticks;
        }

        /// <summary>EL COLMILLO: el tiro parabólico EXACTO que pasa por
        /// `futuro` en `vuelo` ticks y allí estalla.</summary>
        private void LanzarColmillo(Vector2 futuro, float vuelo)
        {
            const float gravedad = 0.26f;
            Vector2 delta = futuro - NPC.Center;
            Vector2 vel = new Vector2(delta.X / vuelo, delta.Y / vuelo - 0.5f * gravedad * vuelo);
            Parir<Sello.ColmilloSelladoProjectile>(NPC.Center, vel, DañoDivino(0.7f), 0f, gravedad, vuelo);
        }

        /// <summary>EL HAZ CONCENTRADO del dios: nace en su centro y barre.</summary>
        private void LanzarHaz(float rumbo, float giro, float largo, float vida, float modificador)
        {
            int idx = Parir<Sello.HazDelSelloProjectile>(NPC.Center, Vector2.Zero, DañoDivino(modificador),
                0f, giro, largo, h => { h.Angulo0 = rumbo; });
            if (idx >= 0 && idx < Main.maxProjectiles) Main.projectile[idx].timeLeft = (int)vida;
        }

        // ════════════════════════════════════════════════════════════
        //  LOS ATAQUES (la mezcla — cada uno con su referencia)
        // ════════════════════════════════════════════════════════════

        // ── EL REPOSO ELEGANTE (la referencia 3): flota, respira, anuncia ──
        private void PasoReposo(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(
                System.MathF.Sin(Main.GlobalTimeWrappedHourly * 0.6f) * 180f, -280f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.06f, 0.15f);
            if (_mPaso >= (_mFaseVida >= 3 ? 32 : 48)) SiguienteAtaque(presa);
        }

        // ── LAS LANZAS PREDICTIVAS (ref. 1): tres señales de tinta crecen
        //    hacia el FUTURO de la presa (y lo re-prueban mientras crecen);
        //    luego tres astas cruzan esos puntos, una cada 14 t ──
        private void PasoLanzasPredictivas(Player presa)
        {
            const int cuantas = 3;
            const int senal = 36;
            const int entre = 14;
            if (_mPaso == 0)
            {
                NPC.velocity *= 0.4f;
                for (int i = 0; i < cuantas; i++)
                {
                    float adelanto = 10f + i * entre;
                    Parir<Sello.LanzaDeBrumaProjectile>(NPC.Center, Vector2.Zero, 0, 0f,
                        senal + i * entre, _mFaseVida >= 3 ? 19f : 16f,
                        l => { l.Objetivo = Prediccion(presa, adelanto); l.DañoDeVuelo = DañoDivino(1.0f); });
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.2f), NPC.Center);
            }
            // LA SEÑAL VIVA: mientras crece, cada lanza vuelve a mirar el futuro
            if (_mPaso > 0 && _mPaso % 6 == 0 && _mPaso < senal + (cuantas - 1) * entre && EsHost)
                RepuntarLanzas(presa);
            // el dios se aparta a un flanco mientras las astas vuelan
            if (_mPaso > 8)
            {
                Vector2 puesto = presa.Center + new Vector2(NPC.Center.X < presa.Center.X ? -400f : 400f, -200f);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.07f, 0.10f);
            }
            if (_mPaso >= 150) SiguienteAtaque(presa);
        }

        private void RepuntarLanzas(Player presa)
        {
            int tipo = ModContent.ProjectileType<Sello.LanzaDeBrumaProjectile>();
            int n = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo) continue;
                if (p.ModProjectile is Sello.LanzaDeBrumaProjectile lanza && lanza.Jefe == NPC.whoAmI)
                    lanza.Repuntar(Prediccion(presa, 10f + (n++) * 14f));
            }
        }

        // ── EL VÓMITO CAZADOR (dragón): 4 ráfagas de 5 coágulos en abanico
        //    con curva alternada + 2 cazadores lentos por ráfaga ──
        private void PasoVomitoCazador(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(
                NPC.Center.X < presa.Center.X ? -440f : 440f, -150f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.07f, 0.12f);
            int cada = _mFaseVida >= 3 ? 28 : 36;
            const int rafagas = 4;
            if (_mPaso > 20 && _mPaso < 20 + cada * rafagas && (_mPaso - 20) % cada == 0)
            {
                float baseAng = (presa.Center - NPC.Center).ToRotation();
                for (int k = -2; k <= 2; k++)
                    Coagulo(NPC.Center, (baseAng + k * 0.13f).ToRotationVector2() * 9f, 0.6f,
                        0.022f * ((k % 2 == 0) ? 1f : -1f));
                // LOS CAZADORES: lentos, se vuelven hacia la presa a los 30 t
                for (int k = 0; k < 2; k++)
                    Coagulo(NPC.Center, (baseAng + (k == 0 ? -0.5f : 0.5f)).ToRotationVector2() * 5.5f, 0.6f, -0.028f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.1f).WithVolumeScale(0.6f), NPC.Center);
            }
            if (_mPaso >= 20 + cada * rafagas + 30) SiguienteAtaque(presa);
        }

        // ── LA ESPIRAL DE TINTA (ref. 1): 3 brazos (4 en f3) que giran —
        //    el hueco entre brazos es el punto seguro que rota ──
        private void PasoEspiralDeTinta(Player presa)
        {
            NPC.velocity *= 0.94f;
            int brazos = _mFaseVida >= 3 ? 4 : 3;
            int cada = _mFaseVida >= 3 ? 7 : 9;
            _mAnguloEspiral += _mFaseVida >= 3 ? 0.060f : 0.050f;
            if (_mPaso > 16 && _mPaso < 16 + cada * 15 && (_mPaso - 16) % cada == 0)
            {
                for (int b = 0; b < brazos; b++)
                {
                    float ang = _mAnguloEspiral + b * MathHelper.TwoPi / brazos;
                    Coagulo(NPC.Center, ang.ToRotationVector2() * 8.2f, 0.5f, 0.010f * ((b % 2 == 0) ? 1f : -1f));
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.1f).WithVolumeScale(0.35f), NPC.Center);
            }
            if (_mPaso >= 16 + cada * 15 + 24) SiguienteAtaque(presa);
        }

        // ── LOS OJOS DEL SELLO (ref. 1): 2/3/4 ojos-esbirro que cazan por
        //    su cuenta. LA REGLA DE LA CASA: el ojo SIEMPRE es un minion
        //    (OjoSelladoMinion), nunca un proyectil-ojo ──
        private void PasoOjosDelSello(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(0f, -340f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.08f, 0.12f);
            if (_mPaso == 14 && EsHost)
            {
                int cuantos = _mFaseVida >= 3 ? 4 : _mFaseVida == 2 ? 3 : 2;
                cuantos = System.Math.Min(cuantos, 4 - ContarOjosDelSello());   // máx. 4 vivos por dios
                float ang0 = (presa.Center - NPC.Center).ToRotation();
                for (int o = 0; o < cuantos; o++)
                {
                    float ang = ang0 + (o - (cuantos - 1) * 0.5f) * 0.9f;
                    int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                        ModContent.NPCType<OjoSelladoMinion>(), 0, NPC.whoAmI, 0f, 0f, NPC.target);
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
            int tipo = ModContent.NPCType<OjoSelladoMinion>();
            int vivos = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI) vivos++;
            }
            return vivos;
        }

        // ── EL ALIENTO Y LOS COLMILLOS (dragón): la lluvia lenta de
        //    coágulos + los colmillos que suben, caen sobre el FUTURO de la
        //    presa y ESTALLAN allí en coágulos ──
        private void PasoAlientoYColmillos(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(-230f * NPC.direction, -240f);
            if (_mPaso < 34) NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.09f, 0.15f);
            else NPC.velocity *= 0.96f;
            int cada = _mFaseVida >= 3 ? 4 : 6;
            if (_mPaso > 34 && _mPaso < 118 && (_mPaso - 34) % cada == 0)
            {
                float baseAng = (presa.Center - NPC.Center).ToRotation();
                for (int c = -2; c <= 2; c++)
                    Coagulo(NPC.Center, (baseAng + c * 0.15f).ToRotationVector2() * 6.4f, 0.5f);
            }
            int cadaColmillo = _mFaseVida >= 3 ? 20 : 30;
            if (_mPaso > 40 && _mPaso < 118 && (_mPaso - 40) % cadaColmillo == 0)
            {
                // TRES TANDAS de dos colmillos: cada una más lejos en el futuro
                float volada = (_mPaso - 40) / cadaColmillo;     // 0 · 1 · 2
                float vuelo = _mFaseVida >= 3 ? 46f : 62f;
                for (int k = 0; k < 2; k++)
                    LanzarColmillo(Prediccion(presa, vuelo + volada * 16f)
                        + new Vector2((k == 0 ? -70f : 70f), 0f), vuelo);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.45f), NPC.Center);
            }
            if (_mPaso >= 170) SiguienteAtaque(presa);
        }

        // ── LAS CINCO EMBESTIDAS (refs. 1+2): cada una anunciada por el
        //    rugido, dejando coágulos de tinta a su paso ──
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
                Vector2 atras = _mPuntoFuturo + (_mPuntoFuturo - NPC.Center)
                    .SafeNormalize(-Vector2.UnitY) * -120f;
                NPC.velocity = Vector2.Lerp(NPC.velocity, (atras - NPC.Center) * 0.05f, 0.2f);
            }
            else if (t == telegrafo)
            {
                Vector2 rumbo = (_mPuntoFuturo - NPC.Center).SafeNormalize(Vector2.UnitX);
                NPC.velocity = rumbo * (_mFaseVida >= 3 ? 32f : 25f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.ForceRoarPitched.WithPitchOffset(-0.3f), NPC.Center);
            }
            else if (t < duracion)
            {
                NPC.velocity *= 0.978f;
                // DEJA coágulos de tinta a su paso (el rastro de la referencia 1)
                if (t % 12 == 0 && EsHost)
                    Coagulo(NPC.Center, NPC.velocity.SafeNormalize(Vector2.UnitX) * 2.2f, 0.45f, 0.02f);
                if (t == duracion - 1)
                {
                    _mGolpeActual++;
                    if (_mGolpeActual >= (_mFaseVida >= 3 ? 7 : 5)) SiguienteAtaque(presa);
                }
            }
        }

        // ── LA JAULA Y EL HAZ (ref. 1): el anillo de coágulos alrededor de
        //    la presa que se cierra despacio, y el HAZ CONCENTRADO que barre
        //    desde el dios: hay que salir del anillo y bailar el rayo ──
        private void PasoJaulaYHaz(Player presa)
        {
            int cuantos = _mFaseVida >= 3 ? 16 : 14;
            if (_mPaso == 16 && EsHost)
            {
                float giro0 = (presa.Center - NPC.Center).ToRotation() + 0.11f;
                for (int a = 0; a < cuantos; a++)
                {
                    float ang = giro0 + a * MathHelper.TwoPi / cuantos;
                    Coagulo(presa.Center + ang.ToRotationVector2() * 400f, -ang.ToRotationVector2() * 2.0f, 0.5f);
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
        //    INVULNERABLE, la estrella de tinta que se abre ──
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
            // ENCIMA del jugador): la lluvia sigue siendo intensa pero
            // la pantalla respira.
            bool solape = Vector2.DistanceSquared(NPC.Center, presa.Center) < 260f * 260f;
            int cadencia = _mFaseVida >= 3 ? 22 : 18;
            if (solape) cadencia += 8;   // piedad: encima del jugador, escupe menos
            if (_mPaso > 20 && _mPaso < 96 && (_mPaso - 20) % cadencia == 0)
            {
                int puntas = _mFaseVida >= 3 ? 8 : 6;
                if (solape) puntas -= 2;  // piedad: dos puntas menos
                float giro = _mPaso * 0.045f;
                for (int s = 0; s < puntas; s++)
                {
                    float ang = s * MathHelper.TwoPi / puntas + giro;
                    float rapidez = 7f + (s % 2) * 4f;
                    Coagulo(NPC.Center, ang.ToRotationVector2() * rapidez, 0.55f, 0.015f * ((s % 2 == 0) ? 1f : -1f));
                }
            }
            if (_mPaso >= 170) SiguienteAtaque(presa);
        }

        // ── LOS TENTÁCULOS CIERRAN (la carta): la corona se lanza en
        //    hélice sobre la presa, con la lluvia de tinta que acompaña ──
        private void PasoTentaculosCierran(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(0f, -300f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.08f, 0.15f);
            if (_mPaso == 30 && EsHost)
            {
                // EL LATIGAZO EN HÉLICE: todas las sombras de la página a la vez
                int tipo = ModContent.ProjectileType<Sello.SombraDeLaPaginaJefeProjectile>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active || p.type != tipo) continue;
                    if (p.ModProjectile is Sello.SombraDeLaPaginaJefeProjectile sombra)
                        sombra.LanzarLatigazo();
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.35f), NPC.Center);
                // y la lluvia morada que acompaña
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * MathHelper.TwoPi / 8;
                    Coagulo(NPC.Center, ang.ToRotationVector2() * 7f, 0.5f, 0.02f);
                }
            }
            if (_mPaso >= 120) SiguienteAtaque(presa);
        }

        // ── LA ESTRELLA DE OCHO PUNTAS (ref. 1): las puntas convergen al
        //    centro y luego salen (el centro es el punto seguro) ──
        private void PasoEstrellaOcho(Player presa)
        {
            NPC.velocity *= 0.93f;
            if (_mPaso == 20 && EsHost)
            {
                for (int s = 0; s < 8; s++)
                {
                    float ang = s * MathHelper.TwoPi / 8;
                    Coagulo(presa.Center + ang.ToRotationVector2() * 640f, -ang.ToRotationVector2() * 9f, 0.5f);
                }
            }
            if (_mPaso == 80 && EsHost)
            {
                // LA SALIDA: el anillo que se abre desde el jefe
                for (int s = 0; s < 12; s++)
                {
                    float ang = s * MathHelper.TwoPi / 12 + 0.26f;
                    Coagulo(NPC.Center, ang.ToRotationVector2() * 8f, 0.5f);
                }
            }
            if (_mPaso >= 140) SiguienteAtaque(presa);
        }

        // ── LOS ANILLOS MASIVOS (dragón): 3 anillos enormes con homing
        //    que llega tarde (el delay del dragón) ──
        private void PasoAnillosMasivos(Player presa)
        {
            NPC.velocity *= 0.94f;
            if (_mPaso == 20 || _mPaso == 50 || _mPaso == 80)
            {
                int anillo = (_mPaso - 20) / 30;
                int cuenta = (_mFaseVida >= 3 ? 14 : 12) + anillo * 2;
                float rapidez = 4f + anillo;
                for (int a = 0; a < cuenta; a++)
                {
                    float ang = a * MathHelper.TwoPi / cuenta + anillo * 0.3f;
                    Coagulo(NPC.Center, ang.ToRotationVector2() * rapidez, 0.55f, -0.016f);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.5f).WithVolumeScale(0.5f), NPC.Center);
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
            }
            else if (_mPaso < telegrafo)
            {
                NPC.velocity *= 0.8f;   // el aire quieto antes del golpe
            }
            else if (_mPaso == telegrafo)
            {
                Vector2 rumbo = (_mPuntoFuturo - NPC.Center).SafeNormalize(Vector2.UnitX);
                NPC.velocity = rumbo * 34f;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.ForceRoarPitched.WithPitchOffset(-0.45f), NPC.Center);
            }
            else
            {
                NPC.velocity *= 0.972f;
                if (_mPaso % 10 == 0 && EsHost)
                    Coagulo(NPC.Center, NPC.velocity.SafeNormalize(Vector2.UnitX) * 2.2f, 0.4f, 0.025f);
                if (_mPaso >= telegrafo + 60) SiguienteAtaque(presa);
            }
        }

        // ── EL RAYO GIGANTE (ref. 1, f3): dos haces de 2200 px que giran
        //    CONTRARIO a la órbita del dios — barren la arena en vez de
        //    perseguir — con colmillos que caen al compás ──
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
                _mAnguloEspiral += 0.012f;
                Vector2 anillo = presa.Center + new Vector2(
                    System.MathF.Cos(_mAnguloEspiral), System.MathF.Sin(_mAnguloEspiral)) * 340f;
                NPC.velocity = (anillo - NPC.Center) * 0.08f;
                // LOS COLMILLOS que acompañan el trazado (cada 60 t)
                if (EsHost && (_mPaso - 30) % 60 == 0)
                    for (int k = 0; k < 2; k++)
                        LanzarColmillo(Prediccion(presa, 50f) + new Vector2((k == 0 ? -90f : 90f), 0f), 50f);
            }
            else if (_mPaso >= 30)
            {
                NPC.velocity *= 0.95f;
            }
            if (_mPaso >= 460) SiguienteAtaque(presa);
        }

        // ── EL ZARPAZO TRIPLE (fase 2+): tres garras de tinta rasgan tres
        //    líneas sobre el FUTURO de la presa (pasado · presente · futuro).
        //    Primero las tres SEÑALES (30 · 39 · 48 t), y cada garra nace
        //    ARMADA cuando su señal se apaga ──
        private void PasoZarpazoTriple(Player presa)
        {
            float largo = _mZarpaLargo;
            if (_mPaso == 0 && EsHost)
            {
                largo = _mZarpaLargo = _mFaseVida >= 3 ? 360f : 320f;
                for (int k = 0; k < 3; k++)
                {
                    bool horizontal = k != 1;   // garra · zarpazo vertical · garra
                    float signo = horizontal
                        ? (presa.Center.X < NPC.Center.X ? -1f : 1f)      // barre alejándose del dios
                        : (presa.Center.Y < NPC.Center.Y ? -1f : 1f);
                    Vector2 dir = horizontal ? new Vector2(signo, 0f) : new Vector2(0f, signo);
                    Vector2 punto = Prediccion(presa, 16f * k);
                    _mZarpaOrigen[k] = punto - dir * (largo * 0.5f);
                    _mZarpaDir[k] = dir;
                    Parir<Sello.ZarpazoSelladoAvisoProjectile>(_mZarpaOrigen[k], dir, 0, 0f, 30f + k * 9f, 0f,
                        a => a.Largo = largo);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.6f), NPC.Center);
            }
            for (int k = 0; k < 3; k++)
            {
                if (_mPaso != 30 + k * 9 || !EsHost) continue;
                Vector2 dir = _mZarpaDir[k];
                bool horizontal = System.Math.Abs(dir.X) > 0.5f;
                const int tramos = 4;
                float tramo = largo / tramos;
                for (int s = 0; s < tramos; s++)
                {
                    Vector2 centro = _mZarpaOrigen[k] + dir * (tramo * (s + 0.5f));
                    Parir<Sello.ZarpazoSelladoProjectile>(centro, dir, DañoDivino(0.9f), 0f, 30f, 0f,
                        z =>
                        {
                            z.Tramo = s;
                            z.Largo = largo;
                            // la caja fija desde el nacimiento: larga en el rumbo del zarpazo
                            z.Projectile.Resize(horizontal ? 56 : 44, horizontal ? 44 : 56);
                        });
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.ForceRoarPitched.WithPitchOffset(0.2f).WithVolumeScale(0.5f), NPC.Center);
            }
            Vector2 puesto = presa.Center + new Vector2(NPC.Center.X < presa.Center.X ? -380f : 380f, -260f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.08f, 0.12f);
            if (_mPaso >= 130) SiguienteAtaque(presa);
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
                    float h1 = global::AethonMod.Content.VFX.VFXCore.Hash01(semilla, k, 41);
                    float h2 = global::AethonMod.Content.VFX.VFXCore.Hash01(semilla, k, 43);
                    Vector2 p = c + new Vector2((h1 - 0.5f) * 220f * f, (h2 - 0.5f) * 180f * f);
                    global::AethonMod.Content.VFX.SombrasLib.Bruma(p, 34f + 26f * h1,
                        0.6f * (1f - f), tiempo, semilla + 100 + k);
                }
            }

            // 3) EL RUGIDO (180 t): la ola que crece con él
            if (_mRugido > 0)
            {
                float avance = 1f - _mRugido / 180f;
                int generacion = 9 - _mRugido / 20;
                global::AethonMod.Content.VFX.SombrasLib.Bruma(c, 70f + generacion * 46f,
                    0.8f * (1f - avance * 0.5f), tiempo, 700 + generacion);
                for (int k = 0; k < 6; k++)
                {
                    float h1 = global::AethonMod.Content.VFX.VFXCore.Hash01(semilla, k, 51);
                    float h2 = global::AethonMod.Content.VFX.VFXCore.Hash01(semilla, k, 53);
                    Vector2 p = c + new Vector2((h1 - 0.5f) * 260f, (h2 - 0.5f) * 220f);
                    global::AethonMod.Content.VFX.SombrasLib.Bruma(p, 44f + 30f * h1,
                        0.6f * (1f - avance * 0.6f), tiempo, semilla + 200 + k);
                }
            }

            // 4) LA MUERTE: se deshace en tinta
            if (Estado == EST_MUERTE)
            {
                float alfa = MathHelper.Clamp(0.9f - T / 90f, 0f, 1f);
                for (int k = 0; k < 6; k++)
                {
                    float h1 = global::AethonMod.Content.VFX.VFXCore.Hash01(semilla, k, 61);
                    float h2 = global::AethonMod.Content.VFX.VFXCore.Hash01(semilla, k, 67);
                    Vector2 p = c + new Vector2((h1 - 0.5f) * 110f, (h2 - 0.5f) * 110f);
                    global::AethonMod.Content.VFX.SombrasLib.Bruma(p, 34f, alfa, tiempo, semilla + 300 + k);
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
            float velocidad = System.MathF.Min(presa.velocity.Length() * 2f + 6f, 60f);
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
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AethonSellado.LimpiarFamilia", exRegistro); }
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
            // v6.201 — el telón del cruce de fase viaja (antes en los
            // clientes jamás se encendía: el campo vive solo en el servidor)
            writer.Write((byte)System.Math.Clamp(_transicionT, 0, 255));
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _mAtaque = reader.ReadByte();
            _mPaso = reader.ReadInt32();
            _mFaseVida = reader.ReadInt32();
            _mTentaculos = reader.ReadInt32();
            _mRugido = reader.ReadInt32();
            _mGolpeActual = reader.ReadInt32();
            _mAnguloEspiral = reader.ReadSingle();
            _transicionT = reader.ReadByte();
        }
    }
}
