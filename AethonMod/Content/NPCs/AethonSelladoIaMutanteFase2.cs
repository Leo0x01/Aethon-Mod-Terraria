using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using AethonMod.Content.Projectiles.Jefes;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  T12 (v6.195) — EL MOTOR DEL MUTANTE, FASE 2 (estados 10–52).
    //
    //  Literal de MutantBoss.cs (Fargo's Souls) con Maso Real + GFB +
    //  Eternity. Los huecos 16→11, 18→19, 23→15, 28→29, 32→3 y 38→30 son
    //  saltos del original. Las sustituciones de la casa: los clones de
    //  pilar disparan desde la posición espejo (sin NPCs de Fargo), la
    //  lluvia de slimes usa Reticula+Bola y la lanza de la Emperatriz es
    //  la EspadaOla de la familia.
    // ======================================================================
    public partial class AethonSellado
    {
        // ── ESTADO 10: LA TRANSICIÓN DE FASE 2 ──
        private void Estado10TransicionFase2(Player presa)
        {
            NPC.velocity *= 0.9f;
            NPC.dontTakeDamage = true;

            if (_mA2 != 0f) NPC.velocity = Vector2.Zero;

            if (_mA1 < 60f && !Main.dedServ)
                global::AethonMod.Content.VFX.Pantalla.Sacudir(6f, 0.2f, "Sellado-transicion-f2");

            if (_mA1 == 0f)
            {
                if (EsHost)
                {
                    LimpiarLosProyectilesDelMutante();
                    Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Ritual, DañoMutante(1f));
                    ArenaMutante = NPC.Center;
                }
                AnunciarFaseMutante(2);   // el anuncio de la casa
            }
            else if (_mA1 == 150f)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            }
            else if (_mA1 > 150f)
            {
                NPC.localAI[3] = 3f;
            }

            if (++_mA1 > 270f)
            {
                NPC.life = NPC.lifeMax;   // la fase 2 abre con la vida LLENA (literal Eternity)
                _mAtaque = Main.rand.Next(new int[] { 11, 13, 16, 19, 20, 21, 24, 26, 29, 35, 37, 39, 42 });
                _mA1 = 0f;
                _mA2 = 0f;
                NPC.netUpdate = true;
                _mHistorial.Enqueue(_mAtaque);
            }
        }

        // ── ESTADO 11: acercarse (P2) ──
        private void Estado11AcercarseP2(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center + (NPC.Center - presa.Center).SafeNormalize(Vector2.UnitX) * 300f;
            if (NPC.Distance(destino) > 50f && ++_mA2 < 180f)
            {
                Movimiento(destino, 0.8f);
            }
            else
            {
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                _mA2 = (NPC.Center - presa.Center).SafeNormalize(Vector2.UnitX).ToRotation();
                _mA3 = MathHelper.Pi / 10f;
                _mL0 = 0f;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                if (presa.Center.X < NPC.Center.X) _mA3 *= -1f;
            }
        }

        // ── ESTADO 12: los rayos del vacío P2 (con el atajo de la varianza) ──
        private void Estado12RayosVaciosP2(Player presa)
        {
            NPC.velocity = Vector2.Zero;
            if (--_mA1 < 0f)
            {
                if (EsHost)
                    Engendrar(NPC.Center, new Vector2(2f, 0f).RotatedBy(_mA2), ProyectilMutanteProjectile.Marca, DañoMutante(1f));
                _mA1 = 3f;
                _mA2 += _mA3;
                if (_mL0++ == 20f || _mL0 == 40f)
                {
                    NPC.netUpdate = true;
                    _mA2 -= _mA3 / (ModoReal ? 3f : 2f);
                    if ((_mL0 == 21f && _mVarianza > 0.33f) || (_mL0 == 41f && _mVarianza < -0.33f))
                        _mL0 = 60f;   // el atajo: a veces salta directo al final
                }
                else if (_mL0 >= 60f)
                {
                    ElegirSiguiente(13, 19, 21, 24, 31, 39, 41, 42);
                }
            }
        }

        // ── ESTADO 13: prepara la estocada predictiva ──
        private void Estado13PrepararEstocadaPredictiva(Player presa)
        {
            if (_mA3 == 0f)
            {
                if (!Vivo(presa)) return;
                _mA3 = 1f;
                if (EsHost)
                    Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Arma, DañoMutante(1f), 180f);
            }
            if (++_mA1 > 180f)
            {
                if (!Vivo(presa)) return;
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                _mA3 = 0f;
            }
            Vector2 destino = presa.Center;
            destino.Y += 400f * System.Math.Sign(NPC.Center.Y - presa.Center.Y);
            Movimiento(destino, 0.7f, false);
            if (NPC.Distance(presa.Center) < 200f)
                Movimiento(NPC.Center + NPC.DirectionFrom(presa.Center), 1.4f);
        }

        // ── ESTADO 14: la estocada predictiva ──
        private void Estado14EstocadaPredictiva(Player presa)
        {
            if (_mL1 == 0f)
                _mL1 = Main.rand.Next(ModoReal ? 3 : 5, 9);

            if (_mA1 == 0f)
            {
                if (!Vivo(presa)) return;
                if (_mA2 == _mL1 - 1f)
                {
                    if (NPC.Distance(presa.Center) > 450f)
                    {
                        Movimiento(presa.Center, 0.6f);
                        return;
                    }
                    NPC.velocity *= 0.75f;
                }
                // (MutantDeathrayAim se omite: muere al instante en Modo Real)
                if (_mA2 == _mL1 - 1f)
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                    if (EsHost)
                        Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Punta, DañoMutante(1f), 4f);
                }
            }

            NPC.velocity *= 0.9f;
            if (_mA1 < 55f)
                _mL0 = (presa.Center + presa.velocity * 30f - NPC.Center).SafeNormalize(Vector2.UnitX).ToRotation();

            int final = 60;
            if (_mA2 == _mL1 - 1f) final = 80;
            if (ModoReal && (_mA2 == 0f || _mA2 >= _mL1)) final = 0;
            if (++_mA1 > final)
            {
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                _mA3 = 0f;
                if (++_mA2 > _mL1)
                {
                    ElegirSiguiente(16, 19, 20, 26, 29, 31, 33, 39, 42, 44, 45);
                }
                else
                {
                    NPC.velocity = _mL0.ToRotationVector2() * 45f;
                    float espadaAi = _mA2 == _mL1 ? -2f : 0f;
                    if (EsHost)
                    {
                        Engendrar(NPC.Center, Vector2.Normalize(NPC.velocity), ProyectilMutanteProjectile.Rayo, DañoMutante(1f));
                        Engendrar(NPC.Center, -Vector2.Normalize(NPC.velocity), ProyectilMutanteProjectile.Rayo, DañoMutante(1f));
                        Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Estocada, DañoMutante(1f), espadaAi);
                    }
                }
                _mL0 = 0f;
            }
        }

        // ── ESTADO 15: mientras embiste (P2) ──
        private void Estado15EmbestiendoP2(Player presa)
        {
            NPC.direction = NPC.spriteDirection = System.Math.Sign(NPC.velocity.X);
            if (++_mA1 > 30f)
            {
                if (!Vivo(presa)) return;
                NPC.netUpdate = true;
                _mAtaque--;
                _mA1 = 0f;
                // el rebote rápido de la última embestida
                if (_mAtaque == 14 && _mA2 == _mL1 - 1f && NPC.Distance(presa.Center) > 450f)
                    NPC.velocity = (presa.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 16f;
            }
        }

        // ── ESTADO 17: la frontera P2 ──
        private void Estado17FronteraP2(Player presa)
        {
            NPC.velocity = Vector2.Zero;
            if (_mL0 == 0f)
            {
                _mL0 = System.Math.Sign(NPC.Center.X - presa.Center.X);
                if (ModoReal)
                    _mA2 = Main.rand.NextFloat(MathHelper.Pi);
            }
            if (_mA3 > 60f && ++_mA1 > 2f)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item12, NPC.Center);
                _mA1 = 0f;
                _mA2 += MathHelper.Pi / 8f / 480f * _mA3 * _mL0;
                if (_mA2 > MathHelper.Pi) _mA2 -= MathHelper.Pi * 2f;
                if (EsHost)
                {
                    int max = 4 + 1 + 1;   // Eternity +1 · Maso Real +1
                    for (int i = 0; i < max; i++)
                        Engendrar(NPC.Center, new Vector2(0f, -6f).RotatedBy(_mA2 + MathHelper.Pi * 2f / max * i),
                            ProyectilMutanteProjectile.Ojo, DañoMutante(1f));
                }
            }
            int final = 360 + 60 + (int)(300f * _mVarianza);
            if (++_mA3 > final)
            {
                ElegirSiguiente(11, 13, 19, 20, 21, 24, ModoReal ? 31 : 26, 33, 41, 44);
            }
        }

        // ── ESTADO 19: EL CUELLO DE PILARES (con los clones espejo) ──
        private void Estado19CuelguePilares(Player presa)
        {
            if (!Vivo(presa)) return;
            int demora = 60;

            if (_mA2 == 0f && _mA3 == 0f)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                if (EsHost)
                {
                    // LOS CLONES: en la casa son pilares con ai[1] = 1 (clon) que
                    // disparan desde el espejo de la presa con su demora.
                    float[][] clones = new float[][] {
                        new float[] { -1f, 1f, demora * 4f },
                        new float[] { 1f, -1f, demora * 2f },
                        new float[] { 1f, 1f, demora * 3f },
                        new float[] { 1f, 1f, demora * 6f },
                        new float[] { -1f, 1f, demora * 7f },
                        new float[] { 1f, -1f, demora * 8f },
                    };
                    for (int i = 0; i < clones.Length; i++)
                        Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Pilar, DañoMutante(4f / 3f),
                            1f, 0f, clones[i][2]);
                    // los espejos de los clones: sx, sy en ai[3] empaquetado como demora
                    for (int i = 0; i < clones.Length; i++)
                    {
                        int p = Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Pilar, 0f, 1f, 1f, clones[i][2]);
                        if (p >= 0) { /* el espejo vive en la familia Pilar (ai[1] = 1) */ }
                    }
                }
                NPC.netUpdate = true;
                // el centro del ritual manda (como el original)
                _mA2 = NPC.Center.X;
                _mA3 = NPC.Center.Y;
                if (ArenaMutante != Vector2.Zero)
                {
                    _mA2 = ArenaMutante.X;
                    _mA3 = ArenaMutante.Y;
                }
                Vector2 offset = 1000f * Vector2.UnitX.RotatedBy(MathHelper.ToRadians(45f));
                if (Main.rand.NextBool())
                {
                    if (presa.Center.X > _mA2) offset.X *= -1f;
                    if (Main.rand.NextBool()) offset.Y *= -1f;
                }
                else
                {
                    if (Main.rand.NextBool()) offset.X *= -1f;
                    if (presa.Center.Y > _mA3) offset.Y *= -1f;
                }
                _mL1 = _mA2;   // para los clones
                _mL2 = _mA3;
                _mA2 = offset.Length();
                _mA3 = offset.ToRotation();
            }

            Vector2 destino = presa.Center;
            destino.X += NPC.Center.X < presa.Center.X ? -700f : 700f;
            destino.Y += _mA1 < 240f ? 400f : 150f;
            if (NPC.Distance(destino) > 50f)
                Movimiento(destino, 1f);

            int final = 240 + demora * 4 + 60 + demora * 2 + 210;
            _mL0 = final - _mA1;
            _mL0 += 60f + 60f * (1f - _mA1 / final);

            if (++_mA1 > final)
            {
                ElegirSiguiente(11, 13, 20, 21, 26, 33, 41, 44);
            }
            else if (_mA1 == demora)
            {
                if (EsHost)
                    Engendrar(NPC.Center, Vector2.UnitY * -5f, ProyectilMutanteProjectile.Pilar, DañoMutante(4f / 3f), 3f);
            }
            else if (ModoReal && _mA1 == demora * 5f)
            {
                if (EsHost)
                    Engendrar(NPC.Center, Vector2.UnitY * -5f, ProyectilMutanteProjectile.Pilar, DañoMutante(4f / 3f), 1f);
            }
        }

        // ── ESTADO 20: las cuchillas estrella (el ojo de Cthulhu) ──
        private void Estado20CuchillasEstrella(Player presa)
        {
            if (!Vivo(presa)) return;
            if (_mA1 == 0f)
            {
                float ai1 = 0f;
                if (ModoReal)
                {
                    ai1 = 30f;
                    _mA1 = 30f;
                }
                if (EsHost)
                {
                    int p = Engendrar(NPC.Center, -Vector2.UnitY, ProyectilMutanteProjectile.OjoCthulhu, DañoMutante(1f), ai1);
                    if (ModoReal && p >= 0)
                        Main.projectile[p].timeLeft -= 30;
                }
            }
            if (_mA1 < 120f)
            {
                _mA2 = presa.Center.X;
                _mA3 = presa.Center.Y;
            }
            Vector2 destino = new Vector2(_mA2, _mA3);
            destino += NPC.DirectionFrom(destino).RotatedBy(MathHelper.ToRadians(-5f)) * 450f;
            if (NPC.Distance(destino) > 50f)
                Movimiento(destino, 0.25f);
            if (++_mA1 > 450f)
            {
                ElegirSiguiente(11, 13, 16, 21, 26, 29, 31, 33, 35, 37, 41, 44, 45);
            }
        }

        // ── ESTADO 21: prepara la estocada directa P2 ──
        private void Estado21PrepararEstocadaDirectaP2(Player presa)
        {
            if (_mA3 == 0f)
            {
                if (!Vivo(presa)) return;
                _mA3 = 1f;
                if (EsHost)
                    Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Arma, DañoMutante(1f), 180f);
            }
            if (++_mA1 > 180f)
            {
                if (!Vivo(presa)) return;
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                _mA3 = 0f;
            }
            Vector2 destino = presa.Center;
            destino.Y += 450f * System.Math.Sign(NPC.Center.Y - presa.Center.Y);
            Movimiento(destino, 0.7f, false);
            if (NPC.Distance(presa.Center) < 200f)
                Movimiento(NPC.Center + NPC.DirectionFrom(presa.Center), 1.4f);
        }

        // ── ESTADO 22: la estocada directa P2 ──
        private void Estado22EstocadaDirectaP2(Player presa)
        {
            NPC.velocity *= 0.9f;
            if (_mL1 == 0f)
                _mL1 = Main.rand.Next(ModoReal ? 3 : 5, 9);
            if (++_mA1 > 5f)
            {
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                if (++_mA2 > _mL1)
                {
                    ElegirSiguiente(11, 13, 16, 19, 20, 31, 33, 35, 39, 42, 44);
                }
                else
                {
                    NPC.velocity = (presa.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * (ModoReal ? 60f : 45f);
                    if (EsHost)
                    {
                        Engendrar(NPC.Center, Vector2.Normalize(NPC.velocity), ProyectilMutanteProjectile.Rayo, DañoMutante(0.8f));
                        Engendrar(NPC.Center, -Vector2.Normalize(NPC.velocity), ProyectilMutanteProjectile.Rayo, DañoMutante(0.8f));
                        Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Estocada, DañoMutante(1f));
                    }
                }
            }
        }

        // ── ESTADO 23: mientras embiste (más rápido: salta los múltiplos de 3) ──
        private void Estado23EmbestiendoRapido()
        {
            if (_mA1 % 3f == 0f) _mA1++;
            NPC.direction = NPC.spriteDirection = System.Math.Sign(NPC.velocity.X);
            if (++_mA1 > 30f)
            {
                NPC.netUpdate = true;
                _mAtaque--;
                _mA1 = 0f;
            }
        }

        // ── ESTADO 24: los gusanos para la lanza predictiva ──
        private void Estado24GusanosParaLanza(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center + NPC.DirectionFrom(presa.Center) * 500f;
            if (System.Math.Abs(destino.X - presa.Center.X) < 150f)
            {
                destino.X = presa.Center.X + 150f * System.Math.Sign(destino.X - presa.Center.X);
                Movimiento(destino, 0.3f);
            }
            if (NPC.Distance(destino) > 50f)
                Movimiento(destino, 0.9f);

            if (_mL1 == 0f)
            {
                _mL1 = Main.rand.Next(ModoReal ? 3 : 5, 9);
                _mL2 = Main.rand.Next(2);
            }

            if (++_mA1 > 60f)
            {
                NPC.netUpdate = true;
                _mA1 = 30f;
                int tope = 3 + 2 + 2;   // Eternity +2 · Maso Real +2
                if (ModoReal) _mA1 += 15f;
                if (++_mA2 > tope)
                {
                    _mAtaque++;
                    _mA1 = 0f;
                    _mA2 = 0f;
                }
                else
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.NPCDeath13, NPC.Center);
                    if (EsHost)
                    {
                        Vector2 vel = NPC.DirectionFrom(presa.Center).RotatedByRandom(MathHelper.ToRadians(120f)) * 10f;
                        float ai1 = 0.8f + 0.4f * _mA2 / 5f;
                        if (ModoReal) ai1 += 0.4f;
                        int cabeza = Engendrar(NPC.Center, vel, ProyectilMutanteProjectile.Gusano, DañoMutante(1f), ai1, _mL2);
                        if (cabeza >= 0)
                            Main.projectile[cabeza].timeLeft = 30 * (tope - (int)_mA2) + 60 * (int)_mL1 + 30 + (int)_mA2 * 6;
                        int max = Main.rand.Next(8, 19);
                        for (int i = 0; i < max; i++)
                            Engendrar(NPC.Center, vel, ProyectilMutanteProjectile.Gusano, DañoMutante(1f), ai1, _mL2 + (i + 1) * 0.01f);
                    }
                }
            }
        }

        // ── ESTADO 25: la lanza predictiva P2 ──
        private void Estado25LanzaPredictivaP2(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center;
            destino.X += 500f * (NPC.Center.X < destino.X ? -1f : 1f);
            if (NPC.Distance(destino) > 25f)
                Movimiento(destino, 0.8f);

            if (++_mA1 > 60f)
            {
                NPC.netUpdate = true;
                _mA1 = 0f;
                bool atacar = true;
                if (++_mA2 > _mL1)
                {
                    atacar = false;
                    ElegirSiguiente(11, 19, 20, 29, 31, 33, 35, 37, 39, 42, 44, 45);
                }
                if ((atacar || ModoReal) && EsHost)
                {
                    Vector2 vel = (presa.Center + presa.velocity * 30f - NPC.Center).SafeNormalize(Vector2.UnitX) * 30f;
                    Engendrar(NPC.Center, Vector2.Normalize(vel), ProyectilMutanteProjectile.Rayo, DañoMutante(0.8f));
                    Engendrar(NPC.Center, -Vector2.Normalize(vel), ProyectilMutanteProjectile.Rayo, DañoMutante(0.8f));
                    Engendrar(NPC.Center, vel, ProyectilMutanteProjectile.Lanza, DañoMutante(1f), 1f);
                }
            }
            else if (_mA1 == 1f && (_mA2 < _mL1 || ModoReal) && EsHost)
            {
                Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Punta, DañoMutante(1f), 2f);
            }
        }

        // ── ESTADO 26: prepara el abanico de rayos mecánico ──
        private void Estado26PrepararAbanicoMecanico(Player presa)
        {
            if (_mA1 == 0f)
            {
                if (!Vivo(presa)) return;
                if (ModoReal)
                    _mA1 = 31f;   // sin pausa ni telegrafo en Modo Real
            }
            if (_mA1 == 30f)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.ForceRoarPitched, NPC.Center);

            Vector2 destino;
            if (_mA1 < 30f)
            {
                destino = presa.Center + NPC.DirectionFrom(presa.Center).RotatedBy(MathHelper.ToRadians(15f)) * 500f;
                if (NPC.Distance(destino) > 50f)
                    Movimiento(destino, 0.3f);
            }
            else
            {
                destino = presa.Center;
                destino.X += 600f * (NPC.Center.X < destino.X ? -1f : 1f);
                Movimiento(destino, 1.2f, false);
            }

            if (++_mA1 > 150f || (ModoReal && NPC.Distance(destino) < 64f))
            {
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                _mA2 = 0f;
                _mA3 = 0f;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            }
        }

        // ── ESTADO 27: EL ABANICO DE RAYOS MECÁNICO ──
        private void Estado27AbanicoMecanico(Player presa)
        {
            NPC.velocity = Vector2.Zero;
            if (_mA2 == 0f)
                _mA2 = Main.rand.NextBool() ? -1f : 1f;

            if (_mA3 == 0f && EsHost)
            {
                // los 8 avisos brillantes del abanico
                for (int i = 0; i <= 7; i++)
                {
                    Vector2 dir = Vector2.UnitX.RotatedBy(_mA2 * i * MathHelper.Pi / 7f) * 6f;
                    Engendrar(NPC.Center + dir, Vector2.Zero, ProyectilMutanteProjectile.Aviso, 0f, dir.ToRotation());
                }
            }

            int final = 60 + 180 + 150;

            if (_mA3 > 45f && _mA3 < 240f && ++_mA1 > 10f)
            {
                _mA1 = 0f;
                if (EsHost)
                {
                    float rotacion = MathHelper.ToRadians(245f) * _mA2 / 80f;
                    int restante = final - (int)_mA3;
                    void RayoAbanico(Vector2 pos, float anguloGrados, float giro)
                    {
                        int p = Engendrar(pos, MathHelper.ToRadians(anguloGrados).ToRotationVector2(),
                            ProyectilMutanteProjectile.Rayo, DañoMutante(1f), giro, 1f);
                        if (p >= 0 && Main.projectile[p].timeLeft > restante)
                            Main.projectile[p].timeLeft = restante;
                    }
                    RayoAbanico(NPC.Center, 8f * _mA2, rotacion);
                    RayoAbanico(NPC.Center, -8f * _mA2 + 180f, -rotacion);
                    Vector2 posLateral = NPC.Center + _mA2 * -1200f * Vector2.UnitY;
                    RayoAbanico(posLateral, 8f * _mA2 + 180f, rotacion);
                    RayoAbanico(posLateral, -8f * _mA2, -rotacion);
                }
            }

            if (_mA3 < 180f && ++_mL0 > 1f)
            {
                _mL0 = 0f;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item21, NPC.Center);
                if (EsHost)
                {
                    float desfase = (Main.rand.NextBool() ? -1f : 1f) * Main.rand.NextFloat(1400f, 1800f);
                    Vector2 punteria = NPC.Center - Vector2.UnitY * _mA2 * 600f;
                    Vector2 pos = punteria + desfase * Vector2.UnitY.RotatedByRandom(MathHelper.ToRadians(15f));
                    Vector2 vel = 32f * Vector2.Normalize(punteria - pos);
                    Engendrar(pos, vel, ProyectilMutanteProjectile.Guardian, DañoMutante(4f / 3f));
                }
            }

            if (++_mA3 > final)
            {
                ElegirSiguiente(11, 13, 16, 19, 21, 24, 29, 31, 33, 35, 37, 39, 41, 42, 45);
            }
        }

        // ── ESTADO 29: prepara el pez dragón 1 ──
        private void Estado29PrepararPez1(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = new Vector2(presa.Center.X, presa.Center.Y + 600f * System.Math.Sign(NPC.Center.Y - presa.Center.Y));
            Movimiento(destino, 1.4f, false);
            if (_mA1 == 0f)
                _mA2 = System.Math.Sign(NPC.Center.X - presa.Center.X);
            if (++_mA1 > 60f || NPC.Distance(destino) < 64f)
            {
                NPC.velocity.X = 30f * _mA2;
                NPC.velocity.Y = 0f;
                _mAtaque++;
                _mA1 = 0f;
                NPC.netUpdate = true;
            }
        }

        // ── ESTADOS 30/38: los peces dragones / las manos ──
        private void Estado30Peces(Player presa)
        {
            NPC.velocity *= 0.97f;
            if (_mA1 == 0f)
                _mA2 = Main.rand.NextBool() ? 1f : 0f;
            const int demoraPez = 3;
            int juegos = ModoReal ? 3 : 2;
            if (_mA1 % demoraPez == 0f && _mA1 <= demoraPez * juegos)
            {
                if (EsHost)
                {
                    float familia = _mAtaque == 30 ? ProyectilMutanteProjectile.Pez : ProyectilMutanteProjectile.Mano;
                    for (int j = -1; j <= 1; j += 2)
                    {
                        int max = (int)_mA1 / demoraPez;
                        for (int i = -max; i <= max; i++)
                        {
                            if (System.Math.Abs(i) != max) continue;
                            float abanico = MathHelper.Pi / 3f / (juegos + 1);
                            Vector2 offset = _mA2 == 0f
                                ? Vector2.UnitY.RotatedBy(abanico * i) * -450f * j
                                : Vector2.UnitX.RotatedBy(abanico * i) * 475f * j;
                            Engendrar(NPC.Center, Vector2.Zero, familia, DañoMutante(1f), offset.X, offset.Y);
                        }
                    }
                }
            }
            if (++_mA1 > (ModoReal ? 60f : 120f))
            {
                ElegirSiguiente(13, 19, 20, 21, 44, 31, 31, 31, 33, 35, 39, 41, 42, 44);
            }
        }

        // ── ESTADO 31: prepara la zambullida de ojos P2 ──
        private void Estado31PrepararZambullidaP2(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center;
            destino.X += 400f * (NPC.Center.X < destino.X ? -1f : 1f);
            destino.Y += 400f;
            Movimiento(destino, 1.2f);
            if (++_mA1 > 60f)
            {
                NPC.velocity.X = 30f * (NPC.position.X < presa.position.X ? 1f : -1f);
                if (NPC.velocity.Y > 0f) NPC.velocity.Y *= -1f;
                NPC.velocity.Y *= 0.3f;
                _mAtaque++;
                _mA1 = 0f;
                NPC.netUpdate = true;
            }
        }

        // ── ESTADO 33: prepara la nuke ──
        private void Estado33PrepararNuke(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center;
            destino.X += 400f * (NPC.Center.X < destino.X ? -1f : 1f);
            destino.Y -= 400f;
            Movimiento(destino, 1.2f, false);
            if (++_mA1 > 60f)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                if (EsHost)
                {
                    float gravedad = 0.2f;
                    float tiempo = ModoReal ? 120f : 180f;
                    Vector2 distancia = presa.Center - NPC.Center;
                    distancia.X /= tiempo;
                    distancia.Y = distancia.Y / tiempo - 0.5f * gravedad * tiempo;
                    Engendrar(NPC.Center, distancia, ProyectilMutanteProjectile.Nuke, DañoMutante(4f / 3f), gravedad);
                    Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Ritual, DañoMutante(4f / 3f));
                }
                _mAtaque++;
                _mA1 = 0f;
                if (System.Math.Sign(presa.Center.X - NPC.Center.X) == System.Math.Sign(NPC.velocity.X))
                    NPC.velocity.X *= -1f;
                if (NPC.velocity.Y < 0f) NPC.velocity.Y *= -1f;
                NPC.velocity.Normalize();
                NPC.velocity *= 3f;
                NPC.netUpdate = true;
            }
        }

        // ── ESTADO 34: LA NUKE (la lluvia de bombas) ──
        private void Estado34Nuke(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = NPC.Bottom.Y < presa.Top.Y
                ? presa.Center + 300f * Vector2.UnitX * System.Math.Sign(NPC.Center.X - presa.Center.X)
                : NPC.Center + 30f * NPC.DirectionFrom(presa.Center).RotatedBy(MathHelper.ToRadians(60f) * System.Math.Sign(presa.Center.X - NPC.Center.X));
            Movimiento(destino, 0.1f);
            if (NPC.velocity.Length() > 3f)
                NPC.velocity = Vector2.Normalize(NPC.velocity) * 3f;

            if (_mA1 > 120f && EsHost)
            {
                Vector2 zonaSegura = NPC.Center;
                zonaSegura.Y -= 100f;
                const float rango = 150f + 200f;
                for (int i = 0; i < 3; i++)
                {
                    Vector2 pos = NPC.Center + Main.rand.NextVector2Circular(1200f, 1200f);
                    if (Vector2.Distance(zonaSegura, pos) < rango)
                    {
                        Vector2 haciaFuera = pos - zonaSegura;
                        haciaFuera.Normalize();
                        pos = zonaSegura + haciaFuera * Main.rand.NextFloat(rango, 1200f);
                    }
                    Engendrar(pos, Vector2.Zero, ProyectilMutanteProjectile.Bomba, DañoMutante(4f / 3f));
                }
            }

            if (++_mA1 > 360f + 210f * _mVarianza)
            {
                ElegirSiguiente(11, 13, 16, 19, 24, 26, 31, 35, 37, 39, 41, 42);
            }
        }

        // ── ESTADO 35: prepara la lluvia de slimes ──
        private void Estado35PrepararLluviaSlimes(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center;
            destino.X += 700f * (NPC.Center.X < destino.X ? -1f : 1f);
            destino.Y += 200f;
            Movimiento(destino, 2f);
            if (++_mA2 > 30f || (ModoReal && NPC.Distance(destino) < 64f))
            {
                _mAtaque++;
                _mA1 = 0f;
                _mA2 = 0f;
                _mA3 = 0f;
                NPC.netUpdate = true;
            }
        }

        // ── ESTADO 36: LA LLUVIA DE SLIMES (con el punto seguro que se mueve) ──
        private void Estado36LluviaSlimes(Player presa)
        {
            if (_mA3 == 0f)
            {
                _mA3 = 1f;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            }

            if (_mA1 == 0f)
            {
                bool primero = _mL0 == 0f;
                _mL0 = Main.rand.Next(5, 9) * 120;
                if (primero)
                {
                    if (presa.Center.X < NPC.Center.X && _mL0 > 1200f) _mL0 -= 1200;
                    else if (presa.Center.X > NPC.Center.X && _mL0 < 1200f) _mL0 += 1200;
                }
                else
                {
                    if (presa.Center.X < NPC.Center.X && _mL0 < 1200f) _mL0 += 1200;
                    else if (presa.Center.X > NPC.Center.X && _mL0 > 1200f) _mL0 -= 1200;
                }
                _mL0 += 60;

                Vector2 basePos = NPC.Center;
                basePos.X -= 1200f;
                if (EsHost)
                {
                    for (int i = -360; i <= 2760; i += 120)
                    {
                        if (i + 60 == (int)_mL0) continue;
                        Engendrar(new Vector2(basePos.X + i + 60, basePos.Y), Vector2.Zero, ProyectilMutanteProjectile.Reticula, 0f);
                    }
                }
                if (ModoReal)
                {
                    _mA1 += 20f;
                    _mA2 += 20f;
                }
            }

            if (_mA1 > 120f && _mA1 % 5f == 0f)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item34, presa.Center);
                if (EsHost)
                {
                    Vector2 basePos = NPC.Center;
                    basePos.X -= 1200f;
                    float yOffset = -1300f;
                    const float rangoSeguro = 110f;
                    for (int i = -360; i <= 2760; i += 75)
                    {
                        float xOffset = i + Main.rand.Next(75);
                        if (System.Math.Abs(xOffset - _mL0) < rangoSeguro) continue;
                        Vector2 pos = basePos;
                        pos.X += xOffset;
                        Vector2 vel = Vector2.UnitY * Main.rand.NextFloat(15f, 20f);
                        int voltear = ModoReal && _mA2 < 360f && Main.rand.NextBool() ? -1 : 1;
                        Vector2 posFinal = pos + yOffset * Vector2.UnitY * voltear;
                        Engendrar(posFinal, vel * voltear * 2f, ProyectilMutanteProjectile.Bola, DañoMutante(1f),
                            180f, NPC.Distance(ArenaMutante));
                    }
                    Engendrar(new Vector2(basePos.X + _mL0 + rangoSeguro, basePos.Y + yOffset), Vector2.UnitY * 20f,
                        ProyectilMutanteProjectile.Bola, DañoMutante(1f), 180f, NPC.Distance(ArenaMutante));
                    Engendrar(new Vector2(basePos.X + _mL0 - rangoSeguro, basePos.Y + yOffset), Vector2.UnitY * 20f,
                        ProyectilMutanteProjectile.Bola, DañoMutante(1f), 180f, NPC.Distance(ArenaMutante));
                }
            }
            if (++_mA1 > 180f)
            {
                if (!Vivo(presa)) return;
                _mA1 = 0f;
            }

            const int tiempoLluviaMovil = 180 * 3 - 60;
            if (ModoReal && _mA1 == 120f && _mA2 < tiempoLluviaMovil && Main.rand.NextBool(3))
                _mA2 = tiempoLluviaMovil;

            NPC.velocity = Vector2.Zero;

            const int tiempoMover = 240;
            if (ModoReal)
            {
                if (_mA2 == tiempoLluviaMovil && _mL1 == 0f)
                {
                    float seguroX = NPC.Center.X - 1200f + _mL0;
                    _mL1 = System.Math.Sign(NPC.Center.X - seguroX);
                }
                if (_mA2 > tiempoLluviaMovil + 30f)
                {
                    if (_mA1 > 170f) _mA1 -= 30f;
                    NPC.Center += Vector2.UnitX * 1000f / tiempoMover * _mL1;
                }
            }

            int final = 180 * 3 + tiempoMover + (int)(300f * _mVarianza) - 30;
            if (++_mA2 > final)
            {
                ElegirSiguiente(11, 16, 19, 20, 26, 31, 33, 37, 39, 41, 42, 45);
            }
        }

        // ── ESTADO 37: prepara el pez dragón 2 (la mano) ──
        private void Estado37PrepararPez2(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center;
            destino.X += 400f * (NPC.Center.X < destino.X ? -1f : 1f);
            destino.Y -= 400f;
            Movimiento(destino, 0.9f);
            if (++_mA1 > 60f || (ModoReal && NPC.Distance(destino) < 32f))
            {
                NPC.velocity.X = 35f * (NPC.position.X < presa.position.X ? 1f : -1f);
                NPC.velocity.Y = 10f;
                _mAtaque++;
                _mA1 = 0f;
                NPC.netUpdate = true;
            }
        }

        // ── ESTADO 39: prepara las esferas P2 ──
        private void Estado39PrepararEsferasP2(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center + (NPC.Center - presa.Center).SafeNormalize(Vector2.UnitX) * 450f;
            if (++_mA1 < 180f && NPC.Distance(destino) > 50f)
            {
                Movimiento(destino, 0.8f);
            }
            else
            {
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                _mA2 = 0f;
                _mA3 = 0f;
            }
        }

        // ── ESTADO 40: las esferas P2 (los anillos gemelos que rotan) ──
        private void Estado40EsferasP2(Player presa)
        {
            NPC.velocity = Vector2.Zero;
            int final = 420 + (int)(300f * _mVarianza);

            if (++_mA1 > 10f && _mA3 > 60f && _mA3 < final - 60f)
            {
                _mA1 = 0f;
                float rotacion = MathHelper.ToRadians(60f) * (_mA3 - 45f) / 240f * _mA2;
                AnilloDeEsferas(ModoReal ? 10 : 9, ModoReal ? 11f : 10f, 1f, -1f, rotacion);
                AnilloDeEsferas(ModoReal ? 10 : 9, ModoReal ? 11f : 10f, 1f, 1f, rotacion);
            }

            if (_mA2 == 0f)
            {
                _mA2 = Main.rand.NextBool() ? -1f : 1f;
                _mA3 = Main.rand.NextFloat((float)System.Math.PI * 2f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            }

            if (++_mA3 > final)
            {
                ElegirSiguiente(13, 19, 20, 13, 44, 41, 44);
            }
        }

        // ── ESTADO 41: la lanza directa P2 (la órbita) ──
        private void Estado41LanzaDirectaP2(Player presa)
        {
            if (!Vivo(presa)) return;

            if (_mA1 == 0f)
            {
                _mL0 = MathHelper.WrapAngle((NPC.Center - presa.Center).ToRotation());
                _mL1 = Main.rand.Next(ModoReal ? 3 : 5, 9);
                if (ModoReal)
                {
                    _mL1 += Main.rand.Next(6);
                    if (SemillaGFB) _mL1 += 5;
                }
                _mL2 = Main.rand.NextBool() ? -1f : 1f;
                NPC.netUpdate = true;
            }

            Vector2 destino = presa.Center + 500f * Vector2.UnitX.RotatedBy(MathHelper.TwoPi / 300f * _mA3 * _mL2 + _mL0);
            if (NPC.Distance(destino) > 25f)
                Movimiento(destino, 0.6f);

            _mA3++;

            if (++_mA1 > 180f)
            {
                NPC.netUpdate = true;
                _mA1 = 150f;
                bool atacar = true;
                if (++_mA2 > _mL1)
                {
                    // la lista GFB (sin el 35: la lluvia no encadena en FTW)
                    ElegirSiguiente(11, 16, 19, 20, 44, 31, 33, 42, 44, 45);
                    atacar = false;
                }
                if (atacar || ModoReal)
                    AtaqueLanzaDirectaP2(presa);
            }
            else if (ModoReal && _mA1 == 165f)
            {
                AtaqueLanzaDirectaP2(presa);
            }
            else if (_mA1 == 151f)
            {
                if (_mA2 > 0f && (_mA2 < _mL1 || ModoReal) && EsHost)
                    Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Punta, DañoMutante(1f), 1f);
            }
            else if (_mA1 == 1f)
            {
                if (EsHost)
                    Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Punta, DañoMutante(1f), -1f);
            }
        }

        private void AtaqueLanzaDirectaP2(Player presa)
        {
            if (!EsHost) return;
            Vector2 vel = (presa.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 30f;
            Engendrar(NPC.Center, Vector2.Normalize(vel), ProyectilMutanteProjectile.Rayo, DañoMutante(0.8f));
            Engendrar(NPC.Center, -Vector2.Normalize(vel), ProyectilMutanteProjectile.Rayo, DañoMutante(0.8f));
            Engendrar(NPC.Center, vel, ProyectilMutanteProjectile.Lanza, DañoMutante(1f));
        }

        // ── ESTADO 42: prepara los búmeranes y cristales ──
        private void Estado42PrepararBumeranes(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center;
            destino.X += 500f * (NPC.Center.X < destino.X ? -1f : 1f);
            if (NPC.Distance(destino) > 50f)
                Movimiento(destino, 0.8f);
            if (++_mA1 > 45f)
            {
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                _mA2 = 0f;
                _mA3 = 0f;
            }
        }

        // ── ESTADO 43: los búmeranes y cristales ──
        private void Estado43BumeranesYCristales(Player presa)
        {
            NPC.velocity = Vector2.Zero;

            if (_mA3 == 0f)
                _mL0 = NPC.DirectionFrom(presa.Center).ToRotation();

            int demoraAnillo = ModoReal ? 12 : 15;
            int anillosMax = ModoReal ? 5 : 4;
            if (_mA3 % demoraAnillo == 0f && _mA3 < demoraAnillo * anillosMax)
            {
                if (EsHost)
                {
                    float desfaseRot = MathHelper.TwoPi / anillosMax * _mA3 / demoraAnillo + _mL0;
                    int demoraBase = 60;
                    float demoraVuelo = 120f + _mA3 / demoraAnillo * (ModoReal ? 40f : 50f);
                    int p = Engendrar(NPC.Center, 300f / demoraBase * Vector2.UnitX.RotatedBy(desfaseRot),
                        ProyectilMutanteProjectile.Marca2, DañoMutante(1f), demoraBase, demoraBase + demoraVuelo);
                    if (p >= 0 && p != Main.maxProjectiles)
                    {
                        const int max = 5;
                        const float distancia = 125f;
                        float rot = MathHelper.TwoPi / max;
                        for (int i = 0; i < max; i++)
                        {
                            float miRot = rot * i + desfaseRot;
                            Vector2 pos = NPC.Center + new Vector2(distancia, 0f).RotatedBy(miRot);
                            Engendrar(pos, Vector2.Zero, ProyectilMutanteProjectile.Hoja, DañoMutante(1f), miRot, p);
                        }
                    }
                }
            }

            if (_mA3 > 45f && --_mA1 < 0f)
            {
                NPC.netUpdate = true;
                _mA1 = 20f;
                _mA2 = _mA2 > 0f ? -1f : 1f;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item92, NPC.Center);
                if (EsHost && _mA3 < 330f)
                {
                    const float radioReti = 525f;
                    const float radioSpaz = 350f;
                    float velReti = 2f * (float)System.Math.PI * radioReti / 300f;
                    float velSpaz = 2f * (float)System.Math.PI * radioSpaz / 180f;
                    float accReti = velReti * velReti / radioReti * _mA2;
                    float accSpaz = velSpaz * velSpaz / radioSpaz * -_mA2;
                    float desfase = ModoReal ? MathHelper.PiOver4 : 0f;
                    for (int i = 0; i < 4; i++)
                    {
                        Engendrar(NPC.Center, Vector2.UnitX.RotatedBy(MathHelper.Pi / 2f * i + desfase) * velReti,
                            ProyectilMutanteProjectile.Boomerang, DañoMutante(1f), accReti, 300f);
                        Engendrar(NPC.Center, Vector2.UnitX.RotatedBy(MathHelper.Pi / 2f * i + MathHelper.Pi / 4f + desfase) * velSpaz,
                            ProyectilMutanteProjectile.Boomerang, DañoMutante(1f), accSpaz, 180f);
                    }
                }
            }
            if (++_mA3 > 450f)
            {
                ElegirSiguiente(11, 13, 16, 21, 24, 26, 29, 31, 33, 35, 39, 41, 44, 45);
            }
        }

        // ── ESTADO 44: LA OLA DE ESPADAS DE LA EMPERATRIZ ──
        private void Estado44OlaDeEspadas(Player presa)
        {
            if (!Vivo(presa)) return;
            NPC.velocity = Vector2.Zero;

            int umbral = ModoReal ? 48 : 60;
            int ataques = 4 + (int)System.Math.Round(3f * _mVarianza);
            int arranque = 90;

            if (_mA1 == 0f)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                _mA3 = Main.rand.NextFloat(MathHelper.TwoPi);
            }

            void Espada(Vector2 pos, float ai0, float ai1, Vector2 vel)
            {
                if (EsHost)
                    Engendrar(pos - vel * 60f, vel, ProyectilMutanteProjectile.EspadaOla, DañoMutante(1f), ai1, ai0);
            }

            if (_mA1 >= arranque && _mA1 < arranque + umbral * ataques && --_mA2 < 0f)
            {
                _mA2 = umbral;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item163, presa.Center);

                if (System.Math.Abs(MathHelper.WrapAngle(NPC.DirectionFrom(presa.Center).ToRotation() - _mA3)) > MathHelper.PiOver2)
                    _mA3 += MathHelper.Pi;

                const int maxHorizontal = 1600 * 2;
                const int radioArena = 1200;
                int max = ModoReal ? 16 : 12;
                float hueco = maxHorizontal / max;

                float anguloAtaque = _mA3;
                Vector2 desfase = -anguloAtaque.ToRotationVector2();

                Vector2 foco = presa.Center;
                Vector2 hogar = NPC.Center;
                for (float i = 0f; i < radioArena; i += hueco)
                {
                    Vector2 nuevoFoco = foco + hueco * anguloAtaque.ToRotationVector2();
                    if ((hogar - nuevoFoco).Length() > (hogar - foco).Length()) break;
                    foco = nuevoFoco;
                }

                float distancia = 0f;
                while (distancia < radioArena) distancia += hueco;

                float largoEspejo = 2f * (float)System.Math.Sqrt(2f * distancia * distancia);
                int cuenta = 0;
                for (int i = -max; i <= max; i++)
                {
                    Vector2 pos = foco + desfase * distancia + desfase.RotatedBy(MathHelper.PiOver2) * hueco * i;
                    float ai1 = cuenta++ / (max * 2f + 1f);

                    Vector2 azar = Main.rand.NextVector2Unit();
                    if (ModoReal)
                    {
                        if (azar.Length() < 0.5f)
                            azar = 0.5f * azar.SafeNormalize(Vector2.UnitX);
                        azar *= 2f;
                    }

                    Espada(pos, anguloAtaque + MathHelper.PiOver4, ai1, azar);
                    Espada(pos, anguloAtaque - MathHelper.PiOver4, ai1, azar);
                    if (ModoReal)
                    {
                        Espada(pos + largoEspejo * (anguloAtaque + MathHelper.PiOver4).ToRotationVector2(), anguloAtaque + MathHelper.PiOver4 + MathHelper.Pi, ai1, azar);
                        Espada(pos + largoEspejo * (anguloAtaque - MathHelper.PiOver4).ToRotationVector2(), anguloAtaque - MathHelper.PiOver4 + MathHelper.Pi, ai1, azar);
                    }
                }

                _mA3 += MathHelper.PiOver4 * (Main.rand.NextBool() ? -1f : 1f)
                    + Main.rand.NextFloat(MathHelper.PiOver4 / 2f) * (Main.rand.NextBool() ? -1f : 1f);
                NPC.netUpdate = true;
            }

            void EnjambreGigante(Vector2 objetivo)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item164, presa.Center);
                float anguloSeguro = _mA3;
                float rangoSeguro = MathHelper.ToRadians(10f);
                int max = 60;
                for (int i = 0; i < max; i++)
                {
                    float desfaseRot = Main.rand.NextFloat(rangoSeguro, MathHelper.Pi - rangoSeguro);
                    Vector2 offset = Main.rand.NextFloat(600f, 2400f) * (anguloSeguro + desfaseRot).ToRotationVector2();
                    if (Main.rand.NextBool()) offset *= -1f;
                    Vector2 pos = objetivo + offset;
                    Vector2 vel = (objetivo - pos) / 60f;
                    Espada(pos, vel.ToRotation(), (float)i / max, -vel * 0.75f);
                }
            }

            int tiempoEnjambre = arranque + umbral * ataques + 40;
            if (_mA1 == tiempoEnjambre)
            {
                EnjambreGigante(presa.Center);
                _mL0 = presa.Center.X;
                _mL1 = presa.Center.Y;
            }
            if (ModoReal && _mA1 == tiempoEnjambre + 30f)
            {
                for (int i = -1; i <= 1; i += 2)
                    EnjambreGigante(new Vector2(_mL0, _mL1) + 600f * i * _mA3.ToRotationVector2());
            }

            if (++_mA1 > tiempoEnjambre + 60f)
            {
                ElegirSiguiente(11, 13, 16, 21, 26, 29, 31, 35, 37, 39, 41, 45);
            }
        }

        // ── ESTADO 52: LA PAUSA entre ataques de P2 ──
        private void Estado52PausaP2(Player presa)
        {
            if (!Vivo(presa)) return;
            Vector2 destino = presa.Center + NPC.DirectionFrom(presa.Center) * 400f;
            Movimiento(destino, 0.3f);
            if (NPC.Distance(destino) > 200f)
                Movimiento(destino, 0.3f);

            if (++_mA1 > 60f || (NPC.Distance(destino) < 200f && _mA1 > (NPC.localAI[3] >= 3f ? 15f : 30f)))
            {
                NPC.velocity *= ModoReal ? 0.25f : 0.75f;
                _mAtaque = (int)_mA2;
                _mA1 = 0f;
                _mA2 = 0f;
                NPC.netUpdate = true;
            }
        }
    }
}
