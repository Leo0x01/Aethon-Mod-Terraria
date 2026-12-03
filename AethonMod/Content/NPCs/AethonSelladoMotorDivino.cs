using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Jefes;
using AethonMod.Content.Systems;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  T12 (v6.195) — EL MOTOR DEL DIVINO (la copia exacta, parte 1 de 4).
    //
    //  LA FUENTE: «el dios de referencia.cs» de la casa ajena (rama master, commit
    //  público) con sus tres banderas al máximo — el modo supremo REAL,
    //  semilla «la semilla secreta» y la eternidad — porque la carta pide «la versión
    //  la semilla secreta del dios». Todo lo que esta copia cambia respecto
    //  del original está declarado en el documento de T12.
    //
    //  LA DISPOSICIÓN: el jefe AethonSellado es una clase PARCIAL y este
    //  archivo lleva el NÚCLEO — los campos, la vida (la regla de la
    //  Deidad de la casa ajena), el paso de cada tick, las reglas de elección de
    //  ataques, el engendrador de proyectiles y la red. Los estados viven
    //  en los otros tres archivos (fase 1: 0–9 · fase 2: 10–52 · fase 3:
    //  −1…−7).
    // ======================================================================
    public partial class AethonSellado
    {
        // ── LAS TRES BANDERAS DE LA REFERENCIA, SIEMPRE ENCENDIDAS ──
        public const bool ModoReal = true;     // el modo supremo Real
        public const bool SemillaSecreta = true;   // Main.getGoodWorld en el original
        public const int HyperMax = 5;

        // ── LOS CAMPOS DEL MOTOR (los ai[] del original) ──
        private int _mAtaque = 0;              // NPC.ai[0] del original: el estado
        private float _mA1, _mA2, _mA3;        // NPC.ai[1..3]: los relojes del estado
        private float _mL0, _mL1, _mL2;        // NPC.localAI[0..2]: los auxiliares
        private float _mVarianza;              // endTimeVariance del original
        private readonly Queue<float> _mHistorial = new Queue<float>();
        private float _mCuentaAtaques = 0f;
        private int _mHyper = 0;
        private bool _mNacio = false;
        private bool _ruedaPedida = false;
        private bool _mIncrementoHecho = false;

        // ── LOS ESTÁTICOS QUE LOS PROYECTILES LEEN ──
        public static Vector2 ArenaDivina = Vector2.Zero;
        public static float GiroDeEspadas = 0f;
        public static bool EspadasValidas = false;
        public static bool ArmaGirando = false;
        public static int EstadoDivino = 0;

        private static bool EsHost => Main.netMode != NetmodeID.MultiplayerClient;

        // ==================================================================
        //  LA VIDA — LA REGLA DE LA DEIDAD SIN NOMBRE (la casa ajena) + EL INCREMENTO
        //  DEL GRIMORIO (la carta T12: «la misma vida que la deidad sin
        //  nombre de la casa ajena + (vida total + maná total) × defensa total ÷
        //  nivel actual»).
        //
        //  la deidad sin nombre.Initialization.cs:378 «NPC.lifeMax =
        //  GetAIInt("TotalHP")» con la tabla de la tabla de la deidad.json
        //  (Normal 9 600 000 · Experto 11 000 000 · Venganza 12 000 000 ·
        //  Muerte 13 767 256 · la semilla secreta 100 000 000) elegida por DifficultyValue
        //  (zenith → Muerte → Venganza → experto → normal); y su gancho
        //  ApplyDifficultyAndPlayerScaling re-divide por 2 (o 3 en maestro)
        //  para compensar el escalado de tModLoader, que ya multiplicó.
        // ==================================================================
        private int VidaTotalDeidad()
        {
            // La tabla de la Deidad, en su orden de prioridad. SIN
            // referencias a otros mods (la regla de la casa: el proyecto no
            // depende de nada): los peldaños de la casa ajena (Venganza 12 M ·
            // Muerte 13 767 256) quedan documentados aquí como referencia y
            // NO se consultan — el mod no llama a la casa ajena ni a ningún otro.
            if (SemillaSecreta && Main.zenithWorld) return 100_000_000;
            if (Main.expertMode) return 11_000_000;   // maestro también es experto
            return 9_600_000;
        }

        // LA PARTE DEL GRIMORIO: «(vida total + maná total) × defensa total
        // ÷ nivel actual» — el jugador que pelea (statLifeMax2/statManaMax2
        // son los máximos reales con equipamiento) y el nivel de despertar
        // del grimorio (mínimo 1: sin el libro no hay pelea).
        private static int IncrementoDeVida(Player presa)
        {
            if (presa == null || !presa.active) return 0;
            int nivel = System.Math.Max(1, DespertarGrimorio.NivelDe(presa));
            long inc = ((long)presa.statLifeMax2 + presa.statManaMax2) * presa.statDefense / nivel;
            return (int)System.Math.Min(int.MaxValue, inc);
        }

        // El gancho de la Deidad: tModLoader ya multiplicó la vida por el
        // modo (×3 en maestro) y por el ajuste de jefe; la Deidad vuelve a
        // dividir por el mismo número para que la vida de la tabla SEA la
        // vida final, y luego suma el incremento del grimorio.
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = (int)System.Math.Round(NPC.lifeMax * bossAdjustment / (Main.masterMode ? 3f : 2f));
            NPC.lifeMax += IncrementoDeVida(Main.player[NPC.target]);
        }

        // ==================================================================
        //  EL PASO — el orden es literal del original (AI de el dios de referencia):
        //  invulnerabilidad en P3 → dirección → el cuerpo del estado → el
        //  drenaje de P3 → el hyper de la semilla (el paso entero se
        //  repite una vez cuando el contador pasa de HyperMax + 1).
        // ==================================================================
        private void PasoDelDivino(Player presa)
        {
            if (!_mNacio)
            {
                _mNacio = true;
                if (!_mIncrementoHecho)
                {
                    _mIncrementoHecho = true;
                    if (EsHost)
                    {
                        int inc = IncrementoDeVida(presa);
                        if (inc > 0)
                        {
                            NPC.lifeMax += inc;
                            NPC.netUpdate = true;
                        }
                    }
                }
                NPC.life = NPC.lifeMax;
            }

            // El despertar del original: sin pelea hasta que la presa se
            // acerca a menos de 1500 px; el rugido de presentación suena
            // UNA sola vez y NO corta el paso (la versión vieja de la casa
            // hacía «else return» y el jefe se quedaba tieso).
            if (_mL3EsCero())
            {
                NPC.TargetClosest(true);
                if (NPC.timeLeft < 30) NPC.timeLeft = 30;
                if (NPC.Distance(presa.Center) < 1500f)
                {
                    _mA3Local(3f);
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                }
            }

            NPC.dontTakeDamage = _mAtaque < 0;   // invulnerable en P3 (literal)

            // La cuenta atrás del cine de la casa (el telón de fase).
            if (_transicionT > 0)
            {
                _transicionT--;
                _ojoArde = _transicionT;
            }

            NPC.direction = NPC.spriteDirection = NPC.Center.X < presa.Center.X ? 1 : -1;

            bool drenar = Cuerpo(presa);

            // El drenaje de P3 (literal): lifeMax ÷ 5000 por tick.
            if (_mAtaque < 0 && NPC.life > 1 && drenar)
            {
                int drenaje = NPC.lifeMax / 5000;
                NPC.life -= drenaje;
                if (NPC.life < 1) NPC.life = 1;
            }

            // El hyper de la semilla (literal): cada HyperMax + 2 ticks el
            // paso se ejecuta DOS veces.
            if (SemillaSecreta && ModoReal && ++_mHyper > HyperMax + 1)
            {
                _mHyper = 0;
                drenar = Cuerpo(presa);
                if (_mAtaque < 0 && NPC.life > 1 && drenar)
                {
                    int drenaje2 = NPC.lifeMax / 5000;
                    NPC.life -= drenaje2;
                    if (NPC.life < 1) NPC.life = 1;
                }
            }

            RefrescarLosEstaticos();
        }

        // Los estáticos que los proyectiles leen cada tick.
        private void RefrescarLosEstaticos()
        {
            EstadoDivino = _mAtaque;
            GiroDeEspadas = _mA3;
            ArmaGirando = _mAtaque == 4 || _mAtaque == 13 || _mAtaque == 21;
            EspadasValidas = (_mAtaque == 9 && !(_mL2 == 2f && _mA1 > 20f))
                || (_mAtaque == 45 && _mA2 != 0f)
                || (_mAtaque == 46 && _mA1 <= 20f);
        }

        // ── LOS ACCESOS CORTOS a los campos del motor ──
        // v6.198 — LA CURA DE LOS 8047 FALLOS DEL LOG: NPC.localAI es
        // float[maxAI] con maxAI=3 en este tML (la misma lección de la
        // v6.197 con Projectile.ai) — localAI[3] lanzaba IndexOutOfRange
        // en cada tick del motor (8047× en el client.log del usuario).
        // El cuarto dato vive AHORA en _mDato (campo de la casa) y viaja
        // por SendExtraAI/ReceiveExtraAI (el patrón Dato).
        private float _mDato;
        private bool _mL3EsCero() => _mDato == 0f;
        private void _mA3Local(float v) => _mDato = v;

        // ==================================================================
        //  EL CUERPO — el switch de los 59 estados. Vive en la fase 3
        //  (AethonSelladoMotorDivinoFase3.cs) porque es donde se declara la
        //  firma que comparten las cuatro partes.
        // ==================================================================

        // ==================================================================
        //  MOVIMIENTO (literal de «Movement» del original, con Maso:
        //  rapidez ×2 · giro ×2 · tope ×1,5 → 36).
        // ==================================================================
        private void Movimiento(Vector2 objetivo, float rapidez, bool ejeRapidoX = true, bool respetarTope = true)
        {
            rapidez *= 2f;
            float giro = 2f;
            float tope = 24f * 1.5f;

            if (System.Math.Abs(NPC.Center.X - objetivo.X) > 10f)
            {
                if (NPC.Center.X < objetivo.X)
                {
                    NPC.velocity.X += rapidez;
                    if (NPC.velocity.X < 0f) NPC.velocity.X += rapidez * (ejeRapidoX ? 2f : 1f) * giro;
                }
                else
                {
                    NPC.velocity.X -= rapidez;
                    if (NPC.velocity.X > 0f) NPC.velocity.X -= rapidez * (ejeRapidoX ? 2f : 1f) * giro;
                }
            }
            if (NPC.Center.Y < objetivo.Y) NPC.velocity.Y += rapidez;
            if (NPC.velocity.Y < 0f) NPC.velocity.Y += rapidez * 2f * giro;
            else NPC.velocity.Y -= rapidez;
            if (NPC.velocity.Y > 0f) NPC.velocity.Y -= rapidez * 2f * giro;

            if (respetarTope)
            {
                NPC.velocity.X = MathHelper.Clamp(NPC.velocity.X, -tope, tope);
                NPC.velocity.Y = MathHelper.Clamp(NPC.velocity.Y, -tope, tope);
            }
        }

        // ==================================================================
        //  VIVO (AliveCheck del original): la presa se fue o murió →
        //  re-apuntar; si sigue mal, el jefe se entretiene mirando el
        //  techo (timeLeft 30 y flota) hasta que la pelea vuelva.
        // ==================================================================
        private bool Vivo(Player presa)
        {
            bool mal = !presa.active || presa.dead || NPC.Distance(presa.Center) > 3000f;
            if (mal && _mDato > 0f)
            {
                NPC.TargetClosest(true);
                presa = Main.player[NPC.target];
                mal = !presa.active || presa.dead || NPC.Distance(presa.Center) > 3000f;
                if (mal)
                {
                    if (NPC.timeLeft > 30) NPC.timeLeft = 30;
                    NPC.velocity.Y -= 1f;
                    return false;
                }
            }
            if (NPC.timeLeft < 3600) NPC.timeLeft = 3600;
            return true;
        }

        // ==================================================================
        //  EL CRUCE DE FASE 2 (Phase2Check del original). El original exige
        //  Main.expertMode; la casa lo aplica SIEMPRE (el mundo del jefe
        //  vive dentro del grimorio y su dueño juega en clásico) — va
        //  declarado en el documento de T12.
        // ==================================================================
        private bool CruceDeFase2()
        {
            if (NPC.life < NPC.lifeMax * 2f / 3f)
            {
                if (EsHost)
                {
                    _mAtaque = 10;
                    _mA1 = _mA2 = _mA3 = 0f;
                    NPC.netUpdate = true;
                    LimpiarLosProyectilesDivinos();
                }
                return true;
            }
            return false;
        }

        // ==================================================================
        //  ELEGIR SIGUIENTE (ChooseNextAttack del original): el estado 52
        //  hace de pausa, el ataque nuevo va en _mA2 y se sortea de la
        //  lista evitando los 12 últimos (5 intentos; si no hay suerte se
        //  olvida el más viejo). Tras 15 ataques la memoria baja a 3.
        // ==================================================================
        private void ElegirSiguiente(params int[] opciones)
        {
            float previo = _mAtaque;
            _mAtaque = 52;
            _mA1 = 0f;
            _mA2 = previo + 1f;
            _mA3 = 0f;
            _mL0 = _mL1 = _mL2 = 0f;
            NPC.netUpdate = true;

            bool usarAzar = _mDato >= 3f;   // ModoReal: la condición Maso se cumple sola
            if (EsHost)
            {
                Queue<float> recientes = new Queue<float>(_mHistorial);
                if (usarAzar) _mA2 = Main.rand.Next(opciones.Length);
                while (recientes.Count > 0)
                {
                    bool hay = false;
                    for (int i = 0; i < 5; i++)
                    {
                        if (!recientes.Contains(_mA2)) { hay = true; break; }
                        _mA2 = Main.rand.Next(opciones.Length);
                    }
                    if (hay) break;
                    recientes.Dequeue();
                }

                int memoriaMax = 12;
                if (++_mCuentaAtaques > memoriaMax * 1.25f)
                {
                    _mCuentaAtaques = 0f;
                    memoriaMax /= 4;
                }
                _mHistorial.Enqueue(_mA2);
                while (_mHistorial.Count > memoriaMax) _mHistorial.Dequeue();
            }
            _mVarianza = Main.rand.NextFloat(-0.5f, 1f);
        }

        // ==================================================================
        //  EL SIGUIENTE DE FASE 1 (P1NextAttackOrMasoOptions del original):
        //  1 de cada 3 se sortea de {0,1,2,4,7,9,9} sin repetir el actual
        //  (dos combinaciones vetadas van al 4); el resto sigue el orden
        //  natural 0→1→2→4→7→9 (y el 9 se repite una vez con la espada).
        // ==================================================================
        private void SiguienteDeP1(int fuente)
        {
            if (Main.rand.NextBool(3))
            {
                int[] opciones = { 0, 1, 2, 4, 7, 9, 9 };
                _mAtaque = opciones[Main.rand.Next(opciones.Length)];
                if (_mAtaque == fuente) _mAtaque = fuente == 9 ? 0 : 9;
                bool malaComb = (_mAtaque == 9 && (fuente == 1 || fuente == 2 || fuente == 7))
                    || ((_mAtaque == 0 || _mAtaque == 7) && fuente == 2);
                if (malaComb) _mAtaque = 4;
                else if (_mAtaque == 9 && Main.rand.NextBool()) _mL2 = 1f;
                else _mL2 = 0f;
            }
            else
            {
                if (_mAtaque == 9 && _mL2 == 0f) _mL2 = 1f;
                else { _mAtaque++; _mL2 = 0f; }
            }
            if (_mAtaque >= 10) _mAtaque = 0;
            _mA1 = _mA2 = _mA3 = 0f;
            _mL0 = _mL1 = 0f;
            NPC.netUpdate = true;
        }

        // ==================================================================
        //  EL ANILLO DE ESFERAS (SpawnSphereRing del original): «max»
        //  esferas a «rapidez» px/t girando «modificador» vueltas.
        // ==================================================================
        private void AnilloDeEsferas(int max, float rapidez, float daño, float modificador, float desfase = 0f)
        {
            if (!EsHost) return;
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item84, NPC.Center);
            for (int i = 0; i < max; i++)
            {
                Vector2 vel = rapidez * Vector2.UnitY.RotatedBy(MathHelper.TwoPi / max * i + desfase);
                Engendrar(NPC.Center, vel, ProyectilDivinoProjectile.Esfera, DañoDivino(daño), rapidez, modificador * NPC.spriteDirection);
            }
        }

        // ==================================================================
        //  EL ENGENDRADOR (host solo; en cliente devuelve −1). El daño pasa
        //  por LA FÓRMULA EXACTA de la referencia: ScaledProjectileDamage
        //  = modificador × defDamage ÷ 2 ÷ Máximo(2, multiplicador del
        //  mundo) — con los 488 de contacto del Divino esto deja los
        //  proyectiles en 48–81 en clásico.
        // ==================================================================
        private int Engendrar(Vector2 origen, Vector2 velocidad, float familia, float daño,
            float a1 = 0f, float a2 = 0f, float a3 = 0f)
        {
            if (!EsHost) return -1;
            int idx = Projectile.NewProjectile(NPC.GetSource_FromThis(), origen, velocidad,
                ModContent.ProjectileType<ProyectilDivinoProjectile>(), (int)daño, 0f, Main.myPlayer,
                familia, a1, a2);
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                // v6.197 — el cuarto dato viaja por Dato (Projectile.ai es
                // float[3]: ai[3] lanzaba IndexOutOfRange — los 70 fallos
                // del client.log) y se sincroniza con SendExtraAI.
                global::AethonMod.Content.Projectiles.Jefes.ProyectilDivinoProjectile
                    .FijarDato(Main.projectile[idx].whoAmI, a3);
                Main.projectile[idx].netUpdate = true;
            }
            return idx;
        }

        // LA FÓRMULA LITERAL de la fórmula de escala del daño del dios con
        // npcDamageCalculationsOffset = 2 (como en TODAS las llamadas del
        // Divino): el daño base es NPC.defDamage (el contacto SIN escalar
        // del modo), dividido por el multiplicador hostil inherente (2) y
        // por Máximo(2, EnemyDamageMultiplier del mundo).
        private int DañoDivino(float modificador)
        {
            float mundo = Main.GameModeInfo.IsJourneyMode
                ? Main.GameModeInfo.EnemyDamageMultiplier
                : Main.GameModeInfo.EnemyDamageMultiplier;
            return (int)(modificador * NPC.defDamage / 2f / System.Math.Max(2f, mundo));
        }

        // ==================================================================
        //  LA LIMPIEZA (ClearHostileProjectiles del original, sustituida
        //  por «matar toda la familia del Divino», dos pasadas como el
        //  original, que también barre a los hijos de los proyectiles).
        // ==================================================================
        private void LimpiarLosProyectilesDivinos()
        {
            if (!EsHost) return;
            for (int pasada = 0; pasada < 2; pasada++)
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p.active && p.type == ModContent.ProjectileType<ProyectilDivinoProjectile>())
                        p.Kill();
                }
        }

        // ==================================================================
        //  EL CONTACTO (CanHitPlayer del original, con ModoReal SIEMPRE
        //  encendido): solo pega si el jefe está en un estado de ataque
        //  (> −1) y el punto más cercano del hitbox de la presa está a
        //  menos de Player.defaultHeight (42 px) del centro del jefe.
        // ==================================================================
        public override bool CanHitPlayer(Player target, ref int CooldownSlot)
        {
            CooldownSlot = 1;
            // ModoReal es const true: esta copia SIEMPRE corre en Modo Real
            // (la rama «return false» del original queda fuera de la copia).
            Vector2 masCercano = PuntoMasCercano(target.Hitbox, NPC.Center);
            return NPC.Distance(masCercano) < Player.defaultHeight && _mAtaque > -1;
        }

        private static Vector2 PuntoMasCercano(Rectangle caja, Vector2 pos)
        {
            Vector2 offset = pos - caja.Center.ToVector2();
            offset.X = System.Math.Min(System.Math.Abs(offset.X), caja.Width / 2) * System.Math.Sign(offset.X);
            offset.Y = System.Math.Min(System.Math.Abs(offset.Y), caja.Height / 2) * System.Math.Sign(offset.Y);
            return caja.Center.ToVector2() + offset;
        }

        // ==================================================================
        //  LA RED — SendExtraAI/ReceiveExtraAI del original: localAI[0..2]
        //  y la varianza viajan; la cuenta de hyper NO viaja (cada extremo
        //  la cuenta sola, igual que en el original).
        // ==================================================================
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(NPC.localAI[0]);
            writer.Write(NPC.localAI[1]);
            writer.Write(NPC.localAI[2]);
            writer.Write(_mVarianza);
            writer.Write(_mDato);   // v6.198: el cuarto dato del motor (antes localAI[3])
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            NPC.localAI[0] = reader.ReadSingle();
            NPC.localAI[1] = reader.ReadSingle();
            NPC.localAI[2] = reader.ReadSingle();
            _mVarianza = reader.ReadSingle();
            _mDato = reader.ReadSingle();   // v6.198: el cuarto dato del motor
        }
    }
}
