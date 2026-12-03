// ============================================================================
//  AethonSelladoMotorDivino — v6.200 — EL MOTOR DE LAS TRES REFERENCIAS.
//
//  LA CARTA (parafraseada): la IA de ataque debe ser la COMBINACIÓN de
//  la IA y coreografía de LAS TRES REFERENCIAS investigadas (la wiki de
//  cada una — el detalle con fuentes vive en
//  tools/investigacion_referencias_v6200.md, FUERA del mod): unir y
//  mezclar las tres coreografías con sus ataques combinados, borrar la
//  IA actual, regenerar los proyectiles con las herramientas de la
//  casa y vestirlo todo de NEGRO y MORADO (los colores de la casa).
//
//  LA INVESTIGACIÓN (las tres fuentes, el detalle completo vive en
//  tools/investigacion_referencias_v6200.md):
//   · LA REFERENCIA 1 — EL CAMALEÓN SUPREMO: fase 1 con CICLO FIJO (la lanza
//     predictiva con línea telegráfica → la espiral con puntos
//     seguros → los 3 ojos-esbirro → las 5 embestidas → el anillo que
//     barre un rayo → la espada); al 66,6% la TRANSICIÓN (limpia
//     proyectiles, el sello, el aura); fase 2 con POOL ALEATORIO de 17
//     ataques; a 1 HP la desesperación (solo rayos giratorios).
//   · LA REFERENCIA 2 — EL DRAGÓN DE FUEGO: embestidas lentas/rápidas
//     telegrafiadas por RUGIDO, ráfagas de bolas con homing débil, el
//     cono de aliento + bengalas con gravedad que predicen el FUTURO,
//     los bullet hell en patrones de estrella con el jefe
//     INVULNERABLE teletransportado sobre la presa, los 3 anillos
//     masivos con homing tras delay, teleport+dash; al 15% solo
//     dashes+bullet hell para siempre.
//   · LA REFERENCIA 3 — EL JEFE DE LA ESTRELLA: lo público es mínimo (un jefe
//     único post-Luna EXTREMADAMENTE difícil, un arma multimodo, del
//     autor de los jefes divinos cinematográficos) — de ahí toma la
//     PRESENTACIÓN (cada ataque se ANUNCIA con elegancia) y el RITMO
//     (sin respiro, todo telegrafiado pero veloz).
//
//  LA MEZCLA (la IA ÚNICA que une las tres):
//   · FASE 1 (100→66%): el CICLO FIJO de la referencia 1 con los ataques del
//     dragón — lanza predictiva telegráfica, la ráfaga homing, la
//     espiral con puntos seguros, los 3 ojos, el aliento con bengalas.
//   · FASE 2 (66→33%): la transición cinematográfica (los tentáculos
//     del 66% de la carta) y el POOL ALEATORIO de la referencia 1 con los
//     ataques mezclados: las 5 embestidas, el anillo con el rayo, el
//     bullet hell de estrella (invulnerable, teleport), los
//     tentáculos que cierran, la estrella de 8 puntas.
//   · FASE 3 (33→0%): la desesperación combinada — el rugido de la
//     carta (3 s, ondas moradas, distorsión 5%), TODOS los tentáculos
//     que el jugador haya desbloqueado, y el final de las referencias 1+2:
//     teleport+dash, el bullet hell de estrella, los anillos masivos,
//     el rayo giratorio — TODO más rápido y errático, hasta el final.
//  Todo NEGRO y MORADO (los colores de la casa): los proyectiles del
//  Arsenal con SU tinte ya morado + los tentáculos propios
//  (TentaculoSelladoProjectile — la cura del bug: nacen DEL JEFE,
//  persiguen AL JUGADOR, jamás al revés).
// ============================================================================

using Microsoft.Xna.Framework;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonMod.Content.NPCs
{
    public partial class AethonSellado
    {
        // ════════════════════════════════════════════════════════════
        //  LOS ATAQUES DE LA MEZCLA (la numeración del pool)
        // ════════════════════════════════════════════════════════════
        private const byte A_LANZA_PREDICTIVA = 0;   // ref. 1: la lanza al punto FUTURO con línea telegráfica
        private const byte A_RAFAGA_HOMING = 1;      // dragón: la ráfaga de esferas con homing débil
        private const byte A_ESPIRAL_SEGURA = 2;     // ref. 1: la espiral con los puntos seguros
        private const byte A_TRES_OJOS = 3;          // ref. 1: 3/6 ojos-esbirro que persiguen
        private const byte A_ALIENTO_BENGALAS = 4;   // dragón: el cono + las bengalas con gravedad que predicen
        private const byte A_CINCO_EMBESTIDAS = 5;   // refs. 1+2: 5 (7 en f3) embestidas anunciadas
        private const byte A_ANILLO_RAYO = 6;        // ref. 1: el anillo de esferas que barre el rayo
        private const byte A_BULLET_ESTRELLA = 7;    // dragón: teleport + invulnerable + estrella que se abre
        private const byte A_TENTACULOS_CIERRAN = 8; // la carta: los tentáculos se lanzan en hélice sobre la presa
        private const byte A_ESTRELLA_OCHO = 9;      // ref. 1: la estrella de 8 puntas que converge
        private const byte A_ANILLOS_MASIVOS = 10;   // dragón: 3 anillos masivos con homing tras delay
        private const byte A_TELEPORT_DASH = 11;     // dragón: teleport + la embestida rápida
        private const byte A_RAYO_GIGANTE = 12;      // ref. 1 (f3): el rayo que persigue girando
        private const byte A_REPOSO = 13;            // la pausa elegante (la referencia 3) que anuncia

        // ── EL ESTADO ──
        private byte _mAtaque = A_REPOSO;
        private int _mPaso;
        private int _mFaseVida = 1;        // 1 · 2 · 3
        private int _mRugido;
        private int _mTentaculos;
        private int _mGolpeActual;         // el contador de las 5 embestidas
        private Vector2 _mPuntoFuturo;
        private float _mAnguloEspiral;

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

        // ── LA VIDA (la tabla de la casa — intacta) ──
        private int VidaTotalDeidad()
        {
            if (SemillaSecreta && Main.zenithWorld) return 100_000_000;
            if (Main.expertMode) return 11_000_000;   // maestro también es experto
            return 9_600_000;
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
        //  EL PASO — el corazón (reemplaza TODO el motor de la v6.199)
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
            switch (_mAtaque)
            {
                case A_LANZA_PREDICTIVA: PasoLanzaPredictiva(presa); break;
                case A_RAFAGA_HOMING: PasoRafagaHoming(presa); break;
                case A_ESPIRAL_SEGURA: PasoEspiralSegura(presa); break;
                case A_TRES_OJOS: PasoTresOjos(presa); break;
                case A_ALIENTO_BENGALAS: PasoAlientoBengalas(presa); break;
                case A_CINCO_EMBESTIDAS: PasoCincoEmbestidas(presa); break;
                case A_ANILLO_RAYO: PasoAnilloRayo(presa); break;
                case A_BULLET_ESTRELLA: PasoBulletEstrella(presa); break;
                case A_TENTACULOS_CIERRAN: PasoTentaculosCierran(presa); break;
                case A_ESTRELLA_OCHO: PasoEstrellaOcho(presa); break;
                case A_ANILLOS_MASIVOS: PasoAnillosMasivos(presa); break;
                case A_TELEPORT_DASH: PasoTeleportDash(presa); break;
                case A_RAYO_GIGANTE: PasoRayoGigante(presa); break;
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
            _mPaso = 0;
            _mGolpeActual = 0;
            byte eleccion;
            if (_mFaseVida == 1)
            {
                // EL CICLO FIJO (la referencia 1 en fase 1, con los ataques del dragón)
                eleccion = _mAtaque switch
                {
                    A_REPOSO => A_LANZA_PREDICTIVA,
                    A_LANZA_PREDICTIVA => A_RAFAGA_HOMING,
                    A_RAFAGA_HOMING => A_ESPIRAL_SEGURA,
                    A_ESPIRAL_SEGURA => A_TRES_OJOS,
                    A_TRES_OJOS => A_ALIENTO_BENGALAS,
                    A_ALIENTO_BENGALAS => A_CINCO_EMBESTIDAS,
                    A_CINCO_EMBESTIDAS => A_ANILLO_RAYO,
                    _ => A_REPOSO,
                };
            }
            else if (_mFaseVida == 2)
            {
                // EL POOL ALEATORIO (la referencia 1 en fase 2 + el dragón)
                byte[] pool = _mTentaculos > 0
                    ? new byte[] { A_LANZA_PREDICTIVA, A_RAFAGA_HOMING, A_ESPIRAL_SEGURA, A_TRES_OJOS,
                        A_ALIENTO_BENGALAS, A_CINCO_EMBESTIDAS, A_ANILLO_RAYO, A_BULLET_ESTRELLA,
                        A_TENTACULOS_CIERRAN, A_ESTRELLA_OCHO, A_ANILLOS_MASIVOS, A_TELEPORT_DASH }
                    : new byte[] { A_LANZA_PREDICTIVA, A_RAFAGA_HOMING, A_ESPIRAL_SEGURA, A_TRES_OJOS,
                        A_ALIENTO_BENGALAS, A_CINCO_EMBESTIDAS, A_ANILLO_RAYO, A_BULLET_ESTRELLA,
                        A_ESTRELLA_OCHO, A_ANILLOS_MASIVOS, A_TELEPORT_DASH };
                do { eleccion = pool[Main.rand.Next(pool.Length)]; }
                while (eleccion == _mAtaque && pool.Length > 1);
            }
            else
            {
                // LA DESESPERACIÓN (la referencia 2 al 15% + la referencia 1 a 1 HP):
                // solo lo letal, todo más rápido (errático — la carta)
                byte[] pool = _mTentaculos > 0
                    ? new byte[] { A_TELEPORT_DASH, A_BULLET_ESTRELLA, A_ANILLOS_MASIVOS,
                        A_RAYO_GIGANTE, A_TENTACULOS_CIERRAN, A_CINCO_EMBESTIDAS }
                    : new byte[] { A_TELEPORT_DASH, A_BULLET_ESTRELLA, A_ANILLOS_MASIVOS,
                        A_RAYO_GIGANTE, A_CINCO_EMBESTIDAS };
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
                for (int k = 0; k < (fase == 2 ? 30 : 46); k++)
                    global::AethonMod.Content.VFX.SombrasLib.Bruma(NPC.Center + new Vector2(
                        Main.rand.NextFloat(-90f, 90f), Main.rand.NextFloat(-110f, 60f)),
                        55f, 0.85f, Main.GlobalTimeWrappedHourly, k);
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.5f), NPC.Center);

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
                if (_mRugido % 20 == 0)
                {
                    int generacion = 9 - _mRugido / 20;
                    global::AethonMod.Content.VFX.SombrasLib.Bruma(NPC.Center,
                        70f + generacion * 46f, 0.8f, Main.GlobalTimeWrappedHourly, 700 + generacion);
                    Main.screenPosition += new Vector2(
                        Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-6f, 6f))
                        * (1f - _mRugido / 180f);
                }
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

        // ── LOS TENTÁCULOS PROPIOS (TentaculoSelladoProjectile — la
        //    cura del bug de la v6.199: NACEN DEL JEFE, PERSIGUEN AL
        //    JUGADOR — el proyectil del arma prestado NO se usa más) ──
        private void NacerTentaculos(Player presa, int cuantos)
        {
            if (!EsHost) return;
            int tipo = ModContent.ProjectileType
                <global::AethonMod.Content.Projectiles.Jefes.TentaculoSelladoProjectile>();
            int semilla = Main.rand.Next(1, 999999);
            for (int i = 0; i < cuantos; i++)
            {
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    NPC.Center, Vector2.Zero, tipo, DañoDivino(0.45f), 0f, Main.myPlayer);
                if (idx >= 0 && idx < Main.maxProjectiles &&
                    Main.projectile[idx].ModProjectile is
                        global::AethonMod.Content.Projectiles.Jefes.TentaculoSelladoProjectile tent)
                {
                    tent.Indice = i;
                    tent.Total = cuantos;
                    tent.DueñoJefe = NPC.whoAmI;
                    tent.Semilla = semilla;
                    Main.projectile[idx].netUpdate = true;
                }
            }
        }

        private void DirigirTentaculos(Player presa)
        {
            if (_mTentaculos <= 0) return;
            // la corona la lleva cada tentáculo (su IA orbital propia);
            // aquí solo el RENACIMIENTO si la corona murió sola
            int tipo = ModContent.ProjectileType
                <global::AethonMod.Content.Projectiles.Jefes.TentaculoSelladoProjectile>();
            int vivos = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.type == tipo) vivos++;
            }
            if (vivos == 0 && _mRugido == 0 && NPC.life > NPC.lifeMax * 0.10f && EsHost)
                NacerTentaculos(presa, _mTentaculos);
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
            if (_mPaso >= (_mFaseVida >= 3 ? 40 : 66)) SiguienteAtaque(presa);
        }

        // ── LA LANZA PREDICTIVA (ref. 1): la línea fina que anuncia,
        //    luego 2-4 lanzas al punto FUTURO de la presa ──
        private void PasoLanzaPredictiva(Player presa)
        {
            if (_mPaso == 0)
            {
                _mPuntoFuturo = presa.Center + presa.velocity * 26f;
                NPC.velocity *= 0.4f;
                // EL TELEGRAPH: la línea fina (nuestra Marca del Arsenal)
                Engendrar(NPC.Center, (_mPuntoFuturo - NPC.Center).SafeNormalize(Vector2.UnitX),
                    global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Marca, DañoDivino(0.5f), 90f);
            }
            else if (_mPaso > 30 && _mPaso % 22 == 0 && _mPaso < 30 + 22 * 4)
            {
                _mPuntoFuturo = presa.Center + presa.velocity * 26f;   // re-predice
                Vector2 vel = (_mPuntoFuturo - NPC.Center).SafeNormalize(Vector2.UnitX) * 15f;
                Engendrar(NPC.Center, vel, global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Lanza, DañoDivino(1f), 0f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.2f), NPC.Center);
            }
            else if (_mPaso >= 130) SiguienteAtaque(presa);
        }

        // ── LA RÁFAGA HOMING (dragón): ráfagas de esferas con giro que
        //    se apaga (el homing débil del Arsenal) ──
        private void PasoRafagaHoming(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(
                NPC.Center.X < presa.Center.X ? -460f : 460f, -140f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.07f, 0.12f);
            if (_mPaso > 20 && _mPaso % 40 == 0 && _mPaso < 160)
            {
                for (int k = 0; k < 7; k++)
                {
                    float ang = (presa.Center - NPC.Center).ToRotation() + (k - 3) * 0.14f;
                    // la Esfera del Arsenal: rapidez + modificador de giro con signo
                    Engendrar(NPC.Center, ang.ToRotationVector2() * 9f,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Esfera, DañoDivino(0.6f), 9f, 0.030f * ((k % 2 == 0) ? 1f : -1f));
                }
            }
            if (_mPaso >= 200) SiguienteAtaque(presa);
        }

        // ── LA ESPIRAL SEGURA (ref. 1): espirales de esferas con los
        //    PUNTOS SEGUROS que rotan ──
        private void PasoEspiralSegura(Player presa)
        {
            NPC.velocity *= 0.94f;
            _mAnguloEspiral += 0.055f;
            if (_mPaso > 15 && _mPaso % 9 == 0 && _mPaso < 150)
            {
                int brazos = 4;
                for (int b = 0; b < brazos; b++)
                {
                    float ang = _mAnguloEspiral + b * 6.2831853f / brazos;
                    // el hueco entre brazos = el punto seguro (la geometría de la referencia 1)
                    Engendrar(NPC.Center, ang.ToRotationVector2() * 8.5f,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.EsferaChica, DañoDivino(0.5f), 8.5f, 0.02f);
                }
            }
            if (_mPaso >= 180) SiguienteAtaque(presa);
        }

        // ── LOS TRES OJOS (ref. 1): 3 (f1) / 6 (f2+) ojos-esbirro ──
        private void PasoTresOjos(Player presa)
        {
            NPC.velocity *= 0.92f;
            int cuantos = _mFaseVida >= 2 ? 6 : 3;
            if (_mPaso == 10)
            {
                for (int o = 0; o < cuantos; o++)
                {
                    float ang = o * 6.2831853f / cuantos;
                    // el Ojo cazador del Arsenal (ai[1]=1: persigue)
                    Engendrar(NPC.Center + ang.ToRotationVector2() * 60f,
                        ang.ToRotationVector2() * 6f, global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Ojo, DañoDivino(0.55f), 1f);
                }
            }
            if (_mPaso >= 120) SiguienteAtaque(presa);
        }

        // ── EL ALIENTO CON BENGALAS (dragón): el cono + las bengalas
        //    con gravedad que predicen la posición FUTURA ──
        private void PasoAlientoBengalas(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(-220f * NPC.direction, -240f);
            if (_mPaso < 30)
                NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.09f, 0.15f);
            else
                NPC.velocity *= 0.96f;
            if (_mPaso > 30 && _mPaso % 5 == 0 && _mPaso < 110)
            {
                // EL CONO (las esferas chicas en abanico)
                float baseAng = (presa.Center - NPC.Center).ToRotation();
                for (int c = -2; c <= 2; c++)
                    Engendrar(NPC.Center, (baseAng + c * 0.16f).ToRotationVector2() * 11f,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.EsferaChica, DañoDivino(0.5f), 11f);
                // LA BENGALA (cada 15 t): sube y cae hacia el FUTURO
                if (_mPaso % 15 == 0)
                {
                    Vector2 futuro = presa.Center + presa.velocity * 40f;
                    Vector2 vel = (futuro - NPC.Center) * 0.020f;
                    vel.Y -= 6.5f;   // el arco: sube y cae
                    Engendrar(NPC.Center, vel, global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Bomba, DañoDivino(0.7f), 0.8f);
                }
            }
            if (_mPaso >= 150) SiguienteAtaque(presa);
        }

        // ── LAS CINCO EMBESTIDAS (refs. 1+2): cada una anunciada
        //    por el rugido, dejando esferas homing a su paso ──
        private void PasoCincoEmbestidas(Player presa)
        {
            int telegrafo = 26;
            int duracion = telegrafo + 34;
            int t = _mPaso - _mGolpeActual * duracion;
            if (t < 0) { SiguienteAtaque(presa); return; }
            if (t == 0)
            {
                _mPuntoFuturo = presa.Center + presa.velocity * 20f;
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
                // DEJA esferas homing a su paso (el rastro de la referencia 1) —
                // con velocidad mínima (la Esfera con Dato=0 y velocity
                // cero se queda MUERTA en el sitio: el bug del rastro)
                if (t % 12 == 0 && EsHost)
                    Engendrar(NPC.Center, NPC.velocity.SafeNormalize(Vector2.UnitX) * 2f,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Esfera,
                        DañoDivino(0.45f), 2f, 0.02f);
                if (t == duracion - 1)
                {
                    _mGolpeActual++;
                    if (_mGolpeActual >= (_mFaseVida >= 3 ? 7 : 5)) SiguienteAtaque(presa);
                }
            }
        }

        // ── EL ANILLO CON EL RAYO (ref. 1): el anillo de esferas
        //    alrededor de la presa y el rayo que las barre ──
        private void PasoAnilloRayo(Player presa)
        {
            NPC.velocity *= 0.93f;
            if (_mPaso == 20)
            {
                // EL ANILLO: 14 esferas alrededor de la presa (la jaula)
                for (int a = 0; a < 14; a++)
                {
                    float ang = a * 6.2831853f / 14;
                    Vector2 pos = presa.Center + ang.ToRotationVector2() * 380f;
                    Engendrar(pos, -ang.ToRotationVector2() * 1.6f,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.EsferaChica, DañoDivino(0.5f), 1.6f);
                }
            }
            if (_mPaso == 60)
            {
                // EL RAYO que barre: dos rayos opuestos girando — la receta
                // BUENA del Arsenal (ai[1] = vida · ai[2] = giro por t ·
                // a3 = 1 el modo abanico) — LA CURA DEL CONGELAMIENTO
                float rumbo = (presa.Center - NPC.Center).ToRotation();
                Engendrar(NPC.Center, rumbo.ToRotationVector2(),
                    global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Rayo, DañoDivino(0.9f), 240f, 0.020f, 1f);
                Engendrar(NPC.Center, (rumbo + System.MathF.PI).ToRotationVector2(),
                    global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Rayo, DañoDivino(0.9f), 240f, 0.020f, 1f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.NPCDeath13, NPC.Center);
            }
            if (_mPaso >= 240) SiguienteAtaque(presa);
        }

        // ── EL BULLET HELL DE ESTRELLA (dragón): teleport sobre la
        //    presa, INVULNERABLE, la estrella que se abre ──
        private void PasoBulletEstrella(Player presa)
        {
            if (_mPaso == 0)
            {
                // EL TELEPORT: desaparece en bruma y reaparece ENCIMA
                if (!Main.dedServ)
                    for (int k = 0; k < 16; k++)
                        global::AethonMod.Content.VFX.SombrasLib.Bruma(NPC.Center + new Vector2(
                            Main.rand.NextFloat(-50f, 50f), Main.rand.NextFloat(-50f, 50f)),
                            40f, 0.7f, Main.GlobalTimeWrappedHourly, k);
                NPC.Center = presa.Center + new Vector2(0f, -320f);
                NPC.velocity = Vector2.Zero;
                NPC.netUpdate = true;
            }
            NPC.dontTakeDamage = _mPaso < 130;   // INVULNERABLE mientras llueve (la referencia 2)
            NPC.velocity *= 0.90f;
            if (_mPaso > 20 && _mPaso % 14 == 0 && _mPaso < 130)
            {
                // LA ESTRELLA: puntas alternadas que se abren desde el centro
                int puntas = _mFaseVida >= 3 ? 10 : 8;
                float giro = _mPaso * 0.045f;
                for (int s = 0; s < puntas; s++)
                {
                    float ang = s * 6.2831853f / puntas + giro;
                    float rapidez = 7f + (s % 2) * 4f;
                    Engendrar(NPC.Center, ang.ToRotationVector2() * rapidez,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.EsferaChica, DañoDivino(0.55f), rapidez, 0.015f);
                }
            }
            if (_mPaso >= 170) SiguienteAtaque(presa);
        }

        // ── LOS TENTÁCULOS CIERRAN (la carta): la corona se lanza en
        //    hélice sobre la presa ──
        private void PasoTentaculosCierran(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(0f, -300f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.08f, 0.15f);
            if (_mPaso == 30 && EsHost)
            {
                // EL LATIGAZO EN HÉLICE: todos los tentáculos a la vez
                int tipo = ModContent.ProjectileType
                    <global::AethonMod.Content.Projectiles.Jefes.TentaculoSelladoProjectile>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active || p.type != tipo) continue;
                    if (p.ModProjectile is
                        global::AethonMod.Content.Projectiles.Jefes.TentaculoSelladoProjectile tent)
                        tent.LanzarLatigazo();
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.35f), NPC.Center);
                // y la lluvia morada que acompaña
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * 6.2831853f / 8;
                    Engendrar(NPC.Center, ang.ToRotationVector2() * 7f,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.EsferaChica, DañoDivino(0.5f), 7f, 0.02f);
                }
            }
            if (_mPaso >= 120) SiguienteAtaque(presa);
        }

        // ── LA ESTRELLA DE OCHO PUNTAS (ref. 1): las puntas convergen
        //    al centro y luego salen (el centro es el punto seguro) ──
        private void PasoEstrellaOcho(Player presa)
        {
            NPC.velocity *= 0.93f;
            if (_mPaso == 20)
            {
                // LAS PUNTAS: nacen lejos y CONVERGEN al centro de la presa
                for (int s = 0; s < 8; s++)
                {
                    float ang = s * 6.2831853f / 8;
                    Vector2 pos = presa.Center + ang.ToRotationVector2() * 640f;
                    Engendrar(pos, -ang.ToRotationVector2() * 9f,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.EsferaChica, DañoDivino(0.5f), 9f);
                }
            }
            if (_mPaso == 80)
            {
                // LA SALIDA: el anillo que se abre desde el jefe
                for (int s = 0; s < 12; s++)
                {
                    float ang = s * 6.2831853f / 12 + 0.26f;
                    Engendrar(NPC.Center, ang.ToRotationVector2() * 8f,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.EsferaChica, DañoDivino(0.5f), 8f);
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
                int anillo = _mPaso / 30;
                int cuenta = 20 + anillo * 6;
                for (int a = 0; a < cuenta; a++)
                {
                    float ang = a * 6.2831853f / cuenta + anillo * 0.3f;
                    Engendrar(NPC.Center, ang.ToRotationVector2() * (3f + anillo),
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Esfera, DañoDivino(0.55f), 3f + anillo, 0.012f);
                }
            }
            if (_mPaso >= 170) SiguienteAtaque(presa);
        }

        // ── EL TELEPORT + DASH (dragón): desaparece y embiste ──
        private void PasoTeleportDash(Player presa)
        {
            int telegrafo = 20;
            if (_mPaso == 0)
            {
                if (!Main.dedServ)
                    for (int k = 0; k < 14; k++)
                        global::AethonMod.Content.VFX.SombrasLib.Bruma(NPC.Center + new Vector2(
                            Main.rand.NextFloat(-40f, 40f), Main.rand.NextFloat(-40f, 40f)),
                            36f, 0.7f, Main.GlobalTimeWrappedHourly, k + 300);
                // teleport a una diagonal al azar alrededor de la presa
                float ang = Main.rand.NextFloat(0f, 6.2831853f);
                NPC.Center = presa.Center + ang.ToRotationVector2() * 560f;
                _mPuntoFuturo = presa.Center + presa.velocity * 18f;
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
                    Engendrar(NPC.Center, NPC.velocity.SafeNormalize(Vector2.UnitX) * 2f,
                        global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Esfera,
                        DañoDivino(0.4f), 2f, 0.025f);
                if (_mPaso >= telegrafo + 60) SiguienteAtaque(presa);
            }
        }

        // ── EL RAYO GIGANTE (ref. 1, f3): el rayo que persigue girando ──
        private void PasoRayoGigante(Player presa)
        {
            if (_mPaso == 30)
            {
                NPC.velocity *= 0.95f;
                // EL RAYO GIGANTE del Arsenal (sigue al jefe): la receta
                // buena — vida 780 (ai[1])
                float rumbo = (presa.Center - NPC.Center).ToRotation();
                Engendrar(NPC.Center, rumbo.ToRotationVector2(),
                    global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.RayoGigante, DañoDivino(1f), 780f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.NPCDeath13.WithPitchOffset(-0.4f), NPC.Center);
            }
            // mientras vive, el jefe gira alrededor de la presa (el rayo barre)
            if (_mPaso > 30 && _mPaso < 420)
            {
                _mAnguloEspiral += 0.012f;
                Vector2 anillo = presa.Center + new Vector2(
                    System.MathF.Cos(_mAnguloEspiral), System.MathF.Sin(_mAnguloEspiral)) * 340f;
                NPC.velocity = (anillo - NPC.Center) * 0.08f;
            }
            else if (_mPaso >= 30)
                NPC.velocity *= 0.95f;
            if (_mPaso >= 460) SiguienteAtaque(presa);
        }

        // ════════════════════════════════════════════════════════════
        //  LA LEY DE LA VISTA (la carta: jamás fuera de la pantalla)
        // ════════════════════════════════════════════════════════════
        private void MantenerseVisible(Player presa)
        {
            if (presa == null || !presa.active) return;
            Vector2 sup = Main.screenPosition;
            Vector2 inf = sup + new Vector2(Main.screenWidth, Main.screenHeight);
            Vector2 margen = new Vector2(60f, 60f);
            bool fuera = NPC.Center.X < sup.X - margen.X || NPC.Center.X > inf.X + margen.X ||
                         NPC.Center.Y < sup.Y - margen.Y || NPC.Center.Y > inf.Y + margen.Y;
            if (!fuera) return;
            Vector2 clavado = new Vector2(
                MathHelper.Clamp(NPC.Center.X, sup.X + margen.X, inf.X - margen.X),
                MathHelper.Clamp(NPC.Center.Y, sup.Y + margen.Y, inf.Y - margen.Y));
            float velocidad = presa.velocity.Length() * 2f + 6f;
            NPC.Center = Vector2.Lerp(NPC.Center, clavado, 0.18f);
            if (NPC.velocity.Length() < velocidad)
                NPC.velocity = (clavado - NPC.Center).SafeNormalize(Vector2.Zero) * velocidad;
            NPC.netUpdate = true;
        }

        // ════════════════════════════════════════════════════════════
        //  EL ARSENAL — la receta BUENA del FSM viejo (la cura del
        //  congelamiento de la v6.199: los ai correctos por familia +
        //  FijarDato para el cuarto dato + la fórmula LITERAL del daño)
        // ════════════════════════════════════════════════════════════
        private int Engendrar(Vector2 origen, Vector2 velocidad, float familia, float daño,
            float a1 = 0f, float a2 = 0f, float a3 = 0f)
        {
            if (!EsHost) return -1;
            int idx = Projectile.NewProjectile(NPC.GetSource_FromThis(), origen, velocidad,
                ModContent.ProjectileType
                    <global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile>(),
                (int)daño, 0f, Main.myPlayer, familia, a1, a2);
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile
                    .FijarDato(Main.projectile[idx].whoAmI, a3);
                Main.projectile[idx].netUpdate = true;
            }
            return idx;
        }

        // LA FÓRMULA LITERAL (como TODAS las llamadas del FSM viejo):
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
        }
    }
}
