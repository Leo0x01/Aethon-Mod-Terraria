// ============================================================================
//  AethonSelladoMotorDivino — v6.199 — EL MOTOR NUEVO: LA COREOGRAFÍA
//  GEOMÉTRICA DE LAS SOMBRAS DE LA PÁGINA.
//
//  LA LETRA (la carta de la v6.199, textual en lo esencial):
//  «borra la coreografia actual ya que se ve horrible y tiene muchos
//   errores en sus proyectiles, entonces hagamos algo nuevo, deberia
//   tener varias fases, estas se activaran cuando su vida llega al 66%
//   de su vida maxima y al 33%»
//  «en cada fase debe tener una animacion donde la camara se centra en
//   el jefe y de su centro salen varias sombras de la pagina»
//  «al llegar al 66% salen 5 sombras de la pagina, con su centro en el
//   propio jefe y sus puntas moviendose como tentaculos, las usara para
//   atacar al jugador formando espirales para atacarlo, lanzando sus
//   sombras de la pagina y con una coreografia que sea geometrica»
//  «al llegar al 33% de vida Aethon sellado tendra otra cinematica y
//   animacion donde la camra se centra en el, ruge con ondas espansivas
//   color morado y distorsionando con ondas de distorcion de un 5% el
//   ambiente hasta terminar el rugido que dura 3 segundos y de su
//   cuerpo salen todos los tentaculos sombra de la pagina que el
//   jugador haya desbloqueado sumandose asi a los primeros 5 de la fase
//   anterior, sus ataques seran mas agresivos y erraticos»
//  «el jefe Aethon Sellado al aparecer debe hacerlo en un cumulo de
//   bruma con los colores de la casa, morado y negro en diferentes
//   tonos»
//  «la IA que debe usar para ataque sera una combinacion de la IA y
//   coreografia de [los tres jefes de referencia] […] une y mezcla las
//   3 coreografias y las IAs con sus ataques combinados» (los PATRONES
//   de la casa: la rueda geométrica que gira, el barrido de rayos
//   telegráficos y la estocada predicciva — SIN nombres ajenos)
//  «el jefe nunca puede alejarse mucho del jugador […] siempre se
//   movera lo suficientemente rapido como para siempre estar como
//   minimo al borde de la pantalla, el jefe nunca debe salir de la
//   vista del jugador»
//
//  QUÉ MUERE (la coreografía vieja, BORRADA por la carta): los 59
//  estados del motor de la v6.195 (Estado0..Estado58), su FSM de tres
//  archivos parciales, el drenaje de P3 y el hyper de la semilla.
//
//  QUÉ VIVE: la vida de la tabla (VidaTotalDeidad + el incremento del
//  grimorio), el rebaño de sombras y las iras de la casa (en
//  AethonSellado.cs), el Arsenal Divino (los proyectiles del dios —
//  AHORA al servicio de la coreografía geométrica) y el dibujo entero
//  del cuerpo (el libro con su anillo solar, en AethonSellado.cs).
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
        /// <summary>¿ESTE extremo manda la lógica? (host o SP — la casa)</summary>
        private static bool EsHost => Main.netMode != NetmodeID.MultiplayerClient;

        // ── EL CONTRATO PÚBLICO CON EL ARSENAL (el dibujo de los
        //    proyectiles del dios los lee — la coreografía nueva los
        //    mantiene vivos con SU semántica) ──
        /// <summary>La semilla suprema: SIEMPRE (la casa juega a tope).</summary>
        public const bool SemillaSecreta = true;
        /// <summary>El tope del hyper (la aceleración de la fase 3).</summary>
        public const int HyperMax = 5;
        /// <summary>El centro de la arena (el jefe mismo — la rueda).</summary>
        public static Vector2 ArenaDivina = Vector2.Zero;
        /// <summary>El giro de las espadas del anillo (el dibujo del Arsenal).</summary>
        public static float GiroDeEspadas = 0f;
        /// <summary>¿Hay anillo de espadas vivo? (el dibujo).</summary>
        public static bool EspadasValidas = false;
        /// <summary>¿El arma del anillo está girando? (el dibujo).</summary>
        public static bool ArmaGirando = false;
        /// <summary>El estado actual del motor (el modo nuevo: 0 rueda ·
        /// 1 telégrafo · 2 estocada · 3 espiral · 4 reposo — el Arsenal
        /// lo lee para SUS ceremonias).</summary>
        public static int EstadoDivino = 0;

        // ════════════════════════════════════════════════════════════
        //  LOS PATRONES DE LOS TRES JEFES DE REFERENCIA (mezclados)
        //  — sin nombres ajenos: son los TRES MODOS que la nueva IA
        //  combina y encadena (la letra: «une y mezcla las 3
        //  coreografias y las IAs usadas en esos 3 jefes»):
        //   · RUEDA:  el jefe orbita a la presa en un círculo perfecto
        //     disparando su arsenal por las ranuras de la rueda (la
        //     geometría pura — ataques en abanico a cada 30°).
        //   · TELÉGRAFO: líneas finas de aviso que se engrosan en
        //     muros de rayos (el barrido sectorial del haz).
        //   · ESTOCADA: el jefe marca el PUNTO FUTURO de la presa
        //     (posición + velocidad × anticipación) y se lanza en
        //     línea recta atravesándolo (la predicción).
        //  El encadenado es GEOMÉTRICO: rueda → telégrafo → estocada →
        //  (fase 2+) espiral de sombras → rueda… con pausas de
        //  reposicionamiento SIEMPRE a la vista de la presa.
        // ════════════════════════════════════════════════════════════
        private const byte MODO_RUEDA = 0;
        private const byte MODO_TELEGRAFO = 1;
        private const byte MODO_ESTOCADA = 2;
        private const byte MODO_ESPIRAL = 3;      // (fase 2+): lanza SUS sombras de la página
        private const byte MODO_REPOSICIONAR = 4; // el reposo geométrico: SIEMPRE visible

        // ── EL ESTADO DEL MOTOR NUEVO (todo por el campo _mDato y ai[1]) ──
        private byte _mModo = MODO_RUEDA;
        private int _mPaso;                // el reloj del modo actual
        private int _mFaseVida = 1;        // 1 (100-66%) · 2 (66-33%) · 3 (33-0%)
        private int _mRugido;              // el reloj del rugido del 33%
        private Vector2 _mPuntoEstocada;
        private float _mAnguloRueda;
        private int _mTentaculos = 0;      // los tentáculos del jefe (5 en f2 · +los del jugador en f3)

        // ── LA VIDA (la tabla de la casa — sin tocar) ──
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
        //  EL PASO NUEVO — el corazón que reemplaza a PasoDelDivino
        // ════════════════════════════════════════════════════════════
        private void PasoDelDivino(Player presa)
        {
            if (!EsHost) { PasoCliente(presa); return; }

            // (1) LA FASE POR VIDA (la letra: 66% y 33%)
            float frac = NPC.lifeMax > 0 ? (float)NPC.life / NPC.lifeMax : 1f;
            if (_mFaseVida == 1 && frac <= 0.66f) { _mFaseVida = 2; EntrarCineFase(presa, 2); return; }
            if (_mFaseVida == 2 && frac <= 0.33f) { _mFaseVida = 3; EntrarCineFase(presa, 3); return; }

            // (2) EL RUGIDO DEL 33% (la letra: dura 3 segundos, ondas
            //     moradas + distorsión 5% — el jefe NO ataca mientras ruge)
            RugidoSelladoActivo = _mRugido;
            if (_mRugido > 0)
            {
                _mRugido--;
                PasoRugido(presa);
                return;
            }

            // (3) EL MODO ACTUAL
            NPC.dontTakeDamage = false;
            NPC.direction = NPC.spriteDirection = NPC.Center.X < presa.Center.X ? 1 : -1;
            // el contrato con el Arsenal: el estado vivo (el dibujo lee)
            EstadoDivino = _mModo;
            ArenaDivina = NPC.Center;
            GiroDeEspadas += 0.06f;      // el anillo gira SIEMPRE (su dibujo)
            EspadasValidas = _mTentaculos > 0;
            ArmaGirando = _mModo == MODO_RUEDA;
            switch (_mModo)
            {
                case MODO_RUEDA: PasoRueda(presa); break;
                case MODO_TELEGRAFO: PasoTelegrafo(presa); break;
                case MODO_ESTOCADA: PasoEstocada(presa); break;
                case MODO_ESPIRAL: PasoEspiralSombras(presa); break;
                case MODO_REPOSICIONAR: PasoReposicionar(presa); break;
            }
            _mPaso++;

            // (4) LA LEY DE LA VISTA (la letra: el jefe JAMÁS sale de la
            //     pantalla de la presa): tras el paso del modo, si quedó
            //     más allá del borde, se CALZA al borde con velocidad
            //     suficiente — siempre visible, siempre alcanzable.
            MantenerseVisible(presa);

            // (5) LOS TENTÁCULOS VIVEN (los de la cinemática: les marcan
            //     el ritmo y el rumbo a la presa)
            DirigirTentaculos(presa);
        }

        // ── EL CLIENTE (solo sigue: el host manda) ──
        private void PasoCliente(Player presa)
        {
            // el cliente no corre la lógica: dibuja lo que la red dicta
            DirigirTentaculos(presa);
            MantenerseVisible(presa);
        }

        // ════════════════════════════════════════════════════════════
        //  LA CINEMÁTICA DE FASE (la letra: la cámara se centra en el
        //  jefe y de su centro salen las sombras de la página)
        // ════════════════════════════════════════════════════════════
        private void EntrarCineFase(Player presa, int fase)
        {
            _mModo = MODO_REPOSICIONAR; _mPaso = 0;
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
            AnunciarFaseDivina(fase);   // el anuncio de la casa (texto + rugido + telón)
            if (!Main.dedServ)
            {
                // LA CÁMARA EN EL JEFE (la casa: CamaraCine.Enfocar)
                global::AethonMod.Content.Coreografia.CamaraCine.Enfocar(NPC.Center, fase == 2 ? 2.2f : 3.4f);
                // LA BRUMA DE LA CASA (morado y negro en distintos tonos)
                for (int k = 0; k < (fase == 2 ? 30 : 46); k++)
                    global::AethonMod.Content.VFX.SombrasLib.Bruma(NPC.Center + new Vector2(
                        Main.rand.NextFloat(-90f, 90f), Main.rand.NextFloat(-110f, 60f)),
                        55f, 0.85f, Main.GlobalTimeWrappedHourly, k);
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.5f), NPC.Center);

            if (fase == 2)
            {
                // EL 66%: CINCO SOMBRAS DE LA PÁGINA del centro del jefe
                // (la letra) — nacen como brazos del CUERPO del dios
                _mTentaculos = 5;
                NacerTentaculos(presa, 5);
            }
            else
            {
                // EL 33%: EL RUGIDO (3 s) — al terminar salen TODOS los
                // tentáculos de la página que el jugador haya
                // desbloqueado (los 5 de la fase 2 se conservan)
                _mRugido = 180;   // 3 segundos
            }
        }

        // ── EL RUGIDO: ondas expansivas moradas + distorsión 5% ──
        private void PasoRugido(Player presa)
        {
            NPC.velocity *= 0.90f;
            NPC.Center = Vector2.Lerp(NPC.Center,
                presa.Center + new Vector2(0f, -260f), 0.03f);
            if (!Main.dedServ)
            {
                // LAS ONDAS EXPANSIVAS MORADAS (una cada 20 t, creciendo)
                if (_mRugido % 20 == 0)
                {
                    int generacion = 9 - _mRugido / 20;
                    global::AethonMod.Content.VFX.SombrasLib.Bruma(NPC.Center, 70f + generacion * 46f, 0.8f,
                        Main.GlobalTimeWrappedHourly, 700 + generacion);
                    // LA SACUDIDA crece con el rugido
                    Main.screenPosition += new Vector2(
                        Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-6f, 6f))
                        * (1f - _mRugido / 180f);
                }
                // LA DISTORSIÓN DEL 5%: el tinte violáceo del ambiente
                // (el PostProcessStack del agujero ya tiñe; aquí la señal
                // de rugido la profundiza — la casa reusa su motor)
                // crece CON el rugido (0 → 5% en la mitad) y decae al final
                float avance = 1f - _mRugido / 180f;   // 0 → 1
                RugidoSelladoDistorsion = 0.05f * (avance < 0.5f
                    ? avance * 2f                      // la subida
                    : (1f - avance) * 2f);             // la bajada (a 0 al terminar)
            }
            if (_mRugido == 1)
            {
                // AL TERMINAR EL RUGIDO: todos los tentáculos que el
                // jugador haya desbloqueado (la letra)
                int nivel = Systems.DespertarGrimorio.NivelDe(presa);
                int extra = System.Math.Max(0, System.Math.Min(nivel - 5, 10));  // hasta 10 más
                _mTentaculos = 5 + extra;
                NacerTentaculos(presa, _mTentaculos);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                // y la pelea se vuelve AGRESIVA y ERRÁTICA (fase 3):
                // el encadenado elige modo AL AZAR con pausas cortas
                NPC.netUpdate = true;
            }
        }

        /// <summary>La señal de distorsión del rugido (la lee el dibujo:
        /// el tinte violáceo del ambiente — 5% al pico, 0 al terminar).
        /// El OndaSystem la decae sola si el jefe se apaga.</summary>
        public static float RugidoSelladoDistorsion;

        /// <summary>¿El rugido está sonando ahora? (el reloj vivo — la
        /// válvula del OndaSystem lo lee para apagar la distorsión si el
        /// dios desaparece a mitad del rugido).</summary>
        public static int RugidoSelladoActivo;

        // ── EL NACIMIENTO DE LOS TENTÁCULOS (sombras de la página del
        //    CENTRO del jefe — la letra: «con su centro en el propio
        //    jefe y sus puntas moviendose como tentaculos») ──
        private void NacerTentaculos(Player presa, int cuantos)
        {
            if (!EsHost) return;
            int tipo = ModContent.ProjectileType
                <global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile>();
            int semilla = Main.rand.Next(1, 999999);
            for (int i = 0; i < cuantos; i++)
            {
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    NPC.Center, Vector2.Zero, tipo,
                    (int)(NPC.damage * 0.45f), 3f, NPC.target, 0f, 0f, 0f);
                if (idx >= 0 && idx < Main.maxProjectiles &&
                    Main.projectile[idx].ModProjectile is
                        global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile sombra)
                {
                    Main.projectile[idx].hostile = true;
                    Main.projectile[idx].friendly = false;
                    sombra.DanoHeredado = 0;         // la mordida del dios (su daño propio)
                    sombra.DeDespertar = false;
                    sombra.AnclaSombra = NPC.Center;  // la raíz: el CENTRO del jefe
                    sombra.IndiceBrazo = i;
                    sombra.TotalBrazos = cuantos;
                    sombra.SemillaBrazos = semilla;
                    Main.projectile[idx].timeLeft = 60 * 60 * 20;   // viven con la fase
                    Main.projectile[idx].netUpdate = true;
                }
            }
        }

        // ── EL MANDO DE LOS TENTÁCULOS: sus puntas se mueven como
        //    tentáculos (hélice alrededor del jefe) y ATRAPAN a la
        //    presa (la letra: formando espirales para atacarlo) ──
        private void DirigirTentaculos(Player presa)
        {
            if (_mTentaculos <= 0) return;
            int tipo = ModContent.ProjectileType
                <global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile>();
            int N = _mTentaculos;
            float agresivo = _mFaseVida >= 3 ? 1.35f : 1f;   // f3: erráticos y agresivos
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo || !p.hostile) continue;
                if (p.ModProjectile is not
                    global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile sombra) continue;
                if (sombra.TotalBrazos != N) continue;   // no son los del jefe
                // LA PUNTA: órbita helicoidal alrededor del jefe que
                // RESPIRA hacia la presa (geometría: ángulo i·2π/N girando)
                float k = System.Math.Clamp(sombra.IndiceBrazo, 0, N - 1);
                float ang = k * 6.2831853f / N + Main.GlobalTimeWrappedHourly * 0.9f * agresivo;
                float radio = (150f + 60f * System.MathF.Sin(Main.GlobalTimeWrappedHourly * 0.7f + k))
                    * agresivo;
                Vector2 punta = NPC.Center + new Vector2(System.MathF.Cos(ang), System.MathF.Sin(ang)) * radio;
                // la presa ATRAE la punta (el tentáculo cae sobre ella)
                Vector2 hacia = presa.Center - punta;
                punta += hacia * (_mFaseVida >= 3 ? 0.35f : 0.22f);
                // pisa SUAVEMENTE (el proyectil dibuja su cadena de tinta
                // del ancla a la punta — su propio motor)
                p.Center = Vector2.Lerp(p.Center, punta, 0.12f);
                p.rotation = (presa.Center - p.Center).ToRotation();
                sombra.AnclaSombra = NPC.Center;   // la raíz sigue al jefe
            }
        }

        // ════════════════════════════════════════════════════════════
        //  LOS MODOS (los patrones de los tres jefes, mezclados)
        // ════════════════════════════════════════════════════════════

        // ── LA RUEDA: orbita a la presa y dispara el arsenal en abanico ──
        private void PasoRueda(Player presa)
        {
            float duracion = _mFaseVida >= 3 ? 240 : 300;
            float radio = 420f;
            _mAnguloRueda += (_mFaseVida >= 3 ? 0.030f : 0.022f);
            Vector2 anillo = presa.Center + new Vector2(
                System.MathF.Cos(_mAnguloRueda), System.MathF.Sin(_mAnguloRueda) * 0.62f) * radio;
            NPC.velocity = (anillo - NPC.Center) * 0.10f;
            // EL ABANICO: cada 60 t, 12 proyectiles en círculo (geometría)
            if (_mPaso > 40 && _mPaso % 60 == 0 && EsHost)
            {
                Engendrar(NPC.Center, Vector2.Zero,
                    global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Esfera, DañoDivino(0.8f), 0f, 0f);
                int rayos = _mFaseVida >= 3 ? 16 : 12;
                for (int a = 0; a < rayos; a++)
                {
                    float ang = a * 6.2831853f / rayos + _mPaso * 0.02f;
                    Vector2 vel = ang.ToRotationVector2() * 11f;
                    Engendrar(NPC.Center, vel, global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.EsferaChica,
                        DañoDivino(0.6f), 0f, 0f);
                }
            }
            if (_mPaso >= duracion) SiguienteModo(presa);
        }

        // ── EL TELÉGRAFO: líneas de aviso que se vuelven muros de rayos ──
        private void PasoTelegrafo(Player presa)
        {
            // (a) el aviso: QUIETO, lejos, marcando 3 rumbos
            if (_mPaso < 60)
            {
                Vector2 puesto = presa.Center + new Vector2(
                    NPC.Center.X < presa.Center.X ? -520f : 520f, -160f);
                NPC.velocity = (puesto - NPC.Center) * 0.08f;
                if (_mPaso == 30 && EsHost)
                    Engendrar(NPC.Center, Vector2.Zero, global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Rayo,
                        DañoDivino(1f), 0f, 0f);   // el rayo telegráfico (su motor dibuja el aviso)
            }
            // (b) EL BARRIDO: 3 muros de esferas en sectores de 30°
            else if (_mPaso < 150 && _mPaso % 15 == 0 && EsHost)
            {
                int sector = (_mPaso - 60) / 15;
                for (int s = 0; s < 5; s++)
                {
                    float ang = (sector * 0.16f) + s * 6.2831853f / 12;
                    Vector2 vel = ang.ToRotationVector2() * (13f + _mFaseVida * 2f);
                    Engendrar(NPC.Center, vel, global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.EsferaChica,
                        DañoDivino(0.55f), 0f, 0f);
                }
            }
            else if (_mPaso >= 150) SiguienteModo(presa);
        }

        // ── LA ESTOCADA: marca el punto FUTURO de la presa y la atraviesa ──
        private void PasoEstocada(Player presa)
        {
            if (_mPaso == 0)
            {
                // LA PREDICCIÓN: posición + velocidad × anticipación
                _mPuntoEstocada = presa.Center + presa.velocity * 26f;
                NPC.velocity *= 0.5f;
            }
            else if (_mPaso < 36)
            {
                // la carga: retrocede mirando el punto
                Vector2 atras = _mPuntoEstocada + (_mPuntoEstocada - NPC.Center).SafeNormalize(-Vector2.UnitY) * -140f;
                NPC.velocity = Vector2.Lerp(NPC.velocity, (atras - NPC.Center) * 0.05f, 0.2f);
            }
            else if (_mPaso == 36)
            {
                Vector2 rumbo = (_mPuntoEstocada - NPC.Center).SafeNormalize(Vector2.UnitX);
                NPC.velocity = rumbo * (_mFaseVida >= 3 ? 34f : 26f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.ForceRoarPitched.WithPitchOffset(-0.3f), NPC.Center);
                if (EsHost)
                    for (int s = 0; s < 4; s++)
                    {
                        Vector2 vel = NPC.velocity.RotatedBy((s - 1.5f) * 0.14f) * 0.85f;
                        Engendrar(NPC.Center, vel, global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile.Lanza,
                            DañoDivino(0.9f), 0f, 0f);
                    }
            }
            else if (_mPaso > 36)
            {
                NPC.velocity *= 0.985f;
                if (_mPaso >= 100) SiguienteModo(presa);
            }
        }

        // ── LA ESPIRAL DE SOMBRAS (fase 2+): LANZA sus tentáculos como
        //    látigos en espiral contra la presa (la letra: «formando
        //    espirales para atacarlo, lanzando sus sombras de la pagina») ──
        private void PasoEspiralSombras(Player presa)
        {
            if (_mPaso == 20 && EsHost)
            {
                // LOS TENTÁCULOS SE LANZAN: cada uno con su ángulo, en
                // hélice hacia la presa (la geometría de la espiral)
                int tipo = ModContent.ProjectileType
                    <global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile>();
                int N = System.Math.Max(1, _mTentaculos);
                int lanzados = 0;
                for (int i = 0; i < Main.maxProjectiles && lanzados < N; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active || p.type != tipo || !p.hostile) continue;
                    if (p.ModProjectile is not
                        global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile sombra) continue;
                    if (sombra.TotalBrazos != _mTentaculos) continue;
                    // el látigo: la punta se suelta hacia la presa en espiral
                    float ang = lanzados * 6.2831853f / N;
                    Vector2 destino = presa.Center + ang.ToRotationVector2() * 130f;
                    p.velocity = (destino - p.Center).SafeNormalize(Vector2.UnitX)
                        * (16f + 6f * _mFaseVida);
                    // tras el látigo, DirigirTentaculos los re-ordena
                    lanzados++;
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.2f), NPC.Center);
            }
            if (_mPaso >= 90) SiguienteModo(presa);
        }

        // ── EL REPOSO GEOMÉTRICO: flota sobre la presa, SIEMPRE a la vista ──
        private void PasoReposicionar(Player presa)
        {
            Vector2 puesto = presa.Center + new Vector2(
                System.MathF.Sin(Main.GlobalTimeWrappedHourly * 0.6f) * 180f, -280f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (puesto - NPC.Center) * 0.06f, 0.15f);
            if (_mPaso >= (_mFaseVida >= 3 ? 45 : 70)) SiguienteModo(presa);
        }

        // ── EL ENCADENADO: geométrico y determinista en f1/f2, ERRÁTICO
        //    (al azar) en f3 (la letra: «mas agresivos y erraticos») ──
        private void SiguienteModo(Player presa)
        {
            _mPaso = 0;
            if (_mFaseVida >= 3)
            {
                // f3: el azar manda (errático) — pero JAMÁS dos modos iguales seguidos
                byte[] opciones = _mTentaculos > 0
                    ? new byte[] { MODO_RUEDA, MODO_TELEGRAFO, MODO_ESTOCADA, MODO_ESPIRAL }
                    : new byte[] { MODO_RUEDA, MODO_TELEGRAFO, MODO_ESTOCADA };
                byte eleccion;
                do { eleccion = opciones[Main.rand.Next(opciones.Length)]; }
                while (eleccion == _mModo && opciones.Length > 1);
                _mModo = eleccion;
            }
            else
            {
                // f1/f2: el ciclo geométrico (rueda → telégrafo → estocada
                // → [espiral si hay tentáculos] → reposo → …)
                _mModo = _mModo switch
                {
                    MODO_RUEDA => MODO_TELEGRAFO,
                    MODO_TELEGRAFO => MODO_ESTOCADA,
                    MODO_ESTOCADA => (_mTentaculos > 0 ? MODO_ESPIRAL : MODO_REPOSICIONAR),
                    MODO_ESPIRAL => MODO_REPOSICIONAR,
                    _ => MODO_RUEDA,
                };
            }
            NPC.netUpdate = true;
        }

        // ════════════════════════════════════════════════════════════
        //  LA LEY DE LA VISTA (la letra: «el jefe nunca puede alejarse
        //  mucho del jugador […] siempre estar como minimo al borde de
        //  la pantalla, el jefe nunca debe salir de la vista del
        //  jugador») — el jefe que corre más que la presa.
        // ════════════════════════════════════════════════════════════
        private void MantenerseVisible(Player presa)
        {
            if (presa == null || !presa.active) return;
            // el rectángulo de la pantalla de la presa (con margen de 60 px
            // para que el borde JAMÁS lo corte del todo)
            Vector2 sup = Main.screenPosition;
            Vector2 inf = sup + new Vector2(Main.screenWidth, Main.screenHeight);
            Vector2 margen = new Vector2(60f, 60f);
            bool fuera = NPC.Center.X < sup.X - margen.X || NPC.Center.X > inf.X + margen.X ||
                         NPC.Center.Y < sup.Y - margen.Y || NPC.Center.Y > inf.Y + margen.Y;
            if (!fuera) return;
            // EL CALCE: el punto más cercano DEL BORDE — y una velocidad
            // que SIEMPRE alcanza (la de la presa × 2 + 6: corre más)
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
        //  EL ARSENAL AL SERVICIO DE LA GEOMETRÍA (los proyectiles del
        //  dios — el Arsenal Divino de la casa, SIN errores nuevos: el
        //  Engendrar de siempre con su daño escalado)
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

        // LA FÓRMULA DE LA CASA (el daño del dios escalado por modo):
        // el contacto del jefe al 100%, los proyectiles su fracción.
        private float DañoDivino(float fraccion) =>
            NPC.damage * fraccion;

        // ════════════════════════════════════════════════════════════
        //  LA RED — el estado del motor nuevo viaja por ExtraAI (el
        //  patrón Dato de la casa: los clientes ven el mismo baile).
        // ════════════════════════════════════════════════════════════
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_mModo);
            writer.Write(_mPaso);
            writer.Write(_mFaseVida);
            writer.Write(_mTentaculos);
            writer.Write(_mAnguloRueda);
            writer.Write(_mRugido);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _mModo = reader.ReadByte();
            _mPaso = reader.ReadInt32();
            _mFaseVida = reader.ReadInt32();
            _mTentaculos = reader.ReadInt32();
            _mAnguloRueda = reader.ReadSingle();
            _mRugido = reader.ReadInt32();
        }
    }
}
