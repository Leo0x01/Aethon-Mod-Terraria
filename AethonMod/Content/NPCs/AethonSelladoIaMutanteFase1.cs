using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using AethonMod.Content.Projectiles.Jefes;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  T12 (v6.195) — EL MOTOR DEL MUTANTE, FASE 1 (estados 0–9).
    //
    //  La numeración y los números internos son LITERALES de
    //  MutantBoss.cs (Fargo's Souls) con Maso Real + GFB + Eternity. Lo
    //  que cambia: los proyectiles son la familia de la casa (ProyectilMutanteProjectile),
    //  el daño pasa por DañoMutante() y las frases/dusts de Fargo se
    //  sustituyen por los efectos de la casa donde existan.
    // ======================================================================
    public partial class AethonSellado
    {
        private const int ESPACIO_ESPADA = 80;
        private const int ESPADAS_MAX = 12;

        // ── ESTADO 0: la lluvia de lanzas directa ──
        private void Estado0LanzaDirectaP1(Player presa)
        {
            if (!Vivo(presa)) return;
            if (CruceDeFase2()) return;
            _mL2 = 0f;
            Vector2 destino = presa.Center;
            destino.X += 500f * (NPC.Center.X < destino.X ? -1f : 1f);
            if (NPC.Distance(destino) > 50f)
                Movimiento(destino, NPC.localAI[3] > 0f ? 0.5f : 2f, true, NPC.localAI[3] > 0f);

            if (_mA3 == 0f)
            {
                _mA3 = ModoReal ? Main.rand.Next(2, 8) : 5f;
                NPC.netUpdate = true;
            }

            if (NPC.localAI[3] > 0f) _mA1++;

            if (_mA1 < 145f)
                _mL0 = (presa.Center + presa.velocity * 30f - NPC.Center).SafeNormalize(Vector2.UnitX).ToRotation();

            if (_mA1 > 150f)
            {
                NPC.netUpdate = true;
                _mA1 = 60f;
                if (++_mA2 > _mA3)
                {
                    SiguienteDeP1(_mAtaque);
                    NPC.velocity = (presa.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 2f;
                }
                else if (EsHost)
                {
                    Vector2 vel = _mL0.ToRotationVector2() * 25f;
                    Engendrar(NPC.Center, vel, ProyectilMutanteProjectile.Lanza, DañoMutante(1f));
                    // ModoReal: los dos rayos que acompañan cada lanza
                    Engendrar(NPC.Center, Vector2.Normalize(vel), ProyectilMutanteProjectile.Rayo, DañoMutante(1f));
                    Engendrar(NPC.Center, -Vector2.Normalize(vel), ProyectilMutanteProjectile.Rayo, DañoMutante(1f));
                }
                _mL0 = 0f;
            }
            else if (_mA1 == 61f && _mA2 < _mA3 && EsHost)
            {
                if (ModoReal && _mA2 == 0f)
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.NPCDeath13, NPC.Center);
                    // los OCHO GUSANOS del primer lanzamiento
                    for (int j = 0; j < 8; j++)
                    {
                        Vector2 vel = NPC.DirectionFrom(presa.Center).RotatedByRandom(MathHelper.ToRadians(120f)) * 10f;
                        float ai1 = 0.8f + 0.4f * j / 5f;
                        int cabeza = Engendrar(NPC.Center, vel, ProyectilMutanteProjectile.Gusano, DañoMutante(1f), ai1);
                        if (cabeza >= 0)
                            Main.projectile[cabeza].timeLeft = 90 * ((int)_mA3 + 1) + 30 + j * 6;
                        // el cuerpo del gusano: la casa lo dibuja estirado, no encadena NPCs
                        if (cabeza >= 0)
                        {
                            int max = Main.rand.Next(8, 19);
                            for (int i = 0; i < max; i++)
                                Engendrar(NPC.Center, vel, ProyectilMutanteProjectile.Gusano, DañoMutante(1f), ai1, i + 1);
                        }
                    }
                }
                // MutantDeathrayAim muere al instante en Modo Real: se omite (declarado)
                Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Punta, DañoMutante(1f), 3f);
            }
        }

        // ── ESTADO 1: los anillos de esferas de Okuu ──
        private void Estado1EsferasP1(Player presa)
        {
            if (CruceDeFase2()) return;
            if (ModoReal) NPC.velocity = Vector2.Zero;
            if (--_mA1 < 0f)
            {
                NPC.netUpdate = true;
                float modificador = ModoReal ? 3f : 1f;
                _mA1 = 90f / modificador;
                if (++_mA2 > 4f * modificador)
                {
                    if (!ModoReal || _mA2 > 6f * modificador)
                        SiguienteDeP1(_mAtaque);
                }
                else
                {
                    int max = ModoReal ? 9 : 6;
                    float rapidez = ModoReal ? 10f : 9f;
                    int signo = ModoReal ? (_mA2 % 2f == 0f ? 1 : -1) : 1;
                    AnilloDeEsferas(max, rapidez, 0.8f, 1f * signo);
                    AnilloDeEsferas(max, rapidez, 0.8f, -0.5f * signo);
                }
            }
        }

        // ── ESTADO 2: prepara la zambullida de ojos ──
        private void Estado2PrepararZambullidaP1(Player presa)
        {
            if (!Vivo(presa)) return;
            if (CruceDeFase2()) return;
            Vector2 destino = presa.Center;
            destino.X += 700f * (NPC.Center.X < destino.X ? -1f : 1f);
            destino.Y -= 400f;
            Movimiento(destino, 0.6f);
            if (NPC.Distance(destino) < 50f || ++_mA1 > 180f)
            {
                NPC.velocity.X = 35f * (NPC.position.X < presa.position.X ? 1f : -1f);
                if (NPC.velocity.Y < 0f) NPC.velocity.Y *= -1f;
                NPC.velocity.Y *= 0.3f;
                _mAtaque++;
                _mA1 = 0f;
                NPC.netUpdate = true;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            }
        }

        // ── ESTADO 3: la zambullida con los tres tamaños de ojo ──
        private void Estado3ZambullidaOjos(Player presa)
        {
            if (_mA3 == 0f) _mA3 = System.Math.Sign(NPC.Center.X - presa.Center.X);

            if (_mA2 > 3f)
            {
                Vector2 destino = presa.Center;
                destino.X += NPC.Center.X < presa.Center.X ? -500f : 500f;
                if (NPC.Distance(destino) > 50f)
                    Movimiento(destino, 0.3f);
            }
            else NPC.velocity *= 0.99f;

            if (--_mA1 < 0f)
            {
                _mA1 = 15f;
                int umbralOjos = ModoReal ? 6 : 3;
                int colaFinal = ModoReal ? 3 : 5;
                if (++_mA2 > umbralOjos + colaFinal)
                {
                    if (_mAtaque == 3)
                        SiguienteDeP1(2);
                    else
                        ElegirSiguiente(13, 19, 21, 24, 33, 33, 33, 39, 41, 44);
                }
                else if (_mA2 <= umbralOjos)
                {
                    if (EsHost)
                    {
                        float ratio = _mA2 / umbralOjos * 3f;
                        float familia = ratio <= 1f ? ProyectilMutanteProjectile.OjoVerdadero : ratio <= 2f
                            ? ProyectilMutanteProjectile.OjoVerdadero : ProyectilMutanteProjectile.OjoVerdadero;
                        int p = Engendrar(NPC.Center, Vector2.Zero, familia, DañoMutante(0.8f));
                        if (p >= 0 && p != Main.maxProjectiles)
                        {
                            Main.projectile[p].localAI[1] = _mA3;   // el lado (se sincroniza igual que el original)
                            Main.projectile[p].netUpdate = true;
                        }
                    }
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item92, NPC.Center);
                }
            }
        }

        // ── ESTADO 4: prepara la estocada directa (arma girando) ──
        private void Estado4PrepararEstocadaDirectaP1(Player presa)
        {
            if (CruceDeFase2()) return;
            if (_mA3 == 0f)
            {
                if (!Vivo(presa)) return;
                _mA3 = 1f;
                if (EsHost)
                    Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Arma, DañoMutante(1f), 240f);
            }
            if (++_mA1 > 240f)
            {
                if (!Vivo(presa)) return;
                _mAtaque++;
                _mA3 = 0f;
                NPC.netUpdate = true;
            }
            Vector2 destino = presa.Center;
            if (NPC.Top.Y < presa.Bottom.Y)
                destino.X += 600f * System.Math.Sign(NPC.Center.X - presa.Center.X);
            destino.Y += 400f;
            Movimiento(destino, 0.7f, false);
        }

        // ── ESTADO 5: la estocada directa (6 embestidas) ──
        private void Estado5EstocadaDirectaP1(Player presa)
        {
            if (CruceDeFase2()) return;
            NPC.velocity *= 0.9f;
            if (_mA3 == 0f) _mA3 = ModoReal ? Main.rand.Next(3, 15) : 10f;
            if (++_mA1 > _mA3)
            {
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                if (++_mA2 > 5f)
                {
                    SiguienteDeP1(4);
                }
                else
                {
                    float rapidez = ModoReal ? 45f : 30f;
                    NPC.velocity = rapidez * (presa.Center + presa.velocity - NPC.Center).SafeNormalize(Vector2.UnitX);
                    if (EsHost)
                    {
                        Engendrar(NPC.Center, Vector2.Zero, ProyectilMutanteProjectile.Estocada, DañoMutante(1f));
                        Engendrar(NPC.Center, Vector2.Normalize(NPC.velocity), ProyectilMutanteProjectile.Rayo, DañoMutante(1f));
                        Engendrar(NPC.Center, -Vector2.Normalize(NPC.velocity), ProyectilMutanteProjectile.Rayo, DañoMutante(1f));
                    }
                }
            }
        }

        // ── ESTADO 6: mientras embiste ──
        private void Estado6Embestiendo()
        {
            NPC.direction = NPC.spriteDirection = System.Math.Sign(NPC.velocity.X);
            if (++_mA1 > 30f)
            {
                NPC.netUpdate = true;
                _mAtaque--;
                _mA1 = 0f;
            }
        }

        // ── ESTADO 7: acercarse para el siguiente ataque ──
        private void Estado7AcercarseP1(Player presa)
        {
            if (!Vivo(presa)) return;
            if (CruceDeFase2()) return;
            Vector2 destino = presa.Center + (NPC.Center - presa.Center).SafeNormalize(Vector2.UnitX) * 250f;
            if (NPC.Distance(destino) > 50f && ++_mA2 < 180f)
            {
                Movimiento(destino, 0.5f);
            }
            else
            {
                NPC.netUpdate = true;
                _mAtaque++;
                _mA1 = 0f;
                _mA2 = (NPC.Center - presa.Center).SafeNormalize(Vector2.UnitX).ToRotation();
                _mA3 = MathHelper.Pi / 10f;
                if (presa.Center.X < NPC.Center.X) _mA3 *= -1f;
            }
        }

        // ── ESTADO 8: los rayos del vacío (dos abanicos) ──
        private void Estado8RayosVaciosP1(Player presa)
        {
            if (CruceDeFase2()) return;
            NPC.velocity = Vector2.Zero;
            if (--_mA1 < 0f)
            {
                if (EsHost)
                    Engendrar(NPC.Center, new Vector2(2f, 0f).RotatedBy(_mA2), ProyectilMutanteProjectile.Marca, DañoMutante(1f));
                _mA1 = ModoReal ? 3f : 5f;
                _mA2 += _mA3;
                if (_mL0++ == 20f || _mL0 == 40f)
                {
                    NPC.netUpdate = true;
                    _mA2 -= _mA3 / (ModoReal ? 3f : 2f);
                }
                else if (_mL0 >= (ModoReal ? 60f : 40f))
                {
                    SiguienteDeP1(7);
                }
            }
        }

        // ── ESTADO 9: la frontera + la espada del Mutante ──
        private void Estado9FronteraYEspadaP1(Player presa)
        {
            switch ((int)_mL2)
            {
                case 0:
                    if (_mA3 == 0f)
                    {
                        if (Vivo(presa))
                        {
                            _mA3 = 1f;
                            _mL0 = System.Math.Sign(NPC.Center.X - presa.Center.X);
                        }
                        else break;
                    }
                    if (CruceDeFase2()) return;
                    NPC.velocity = Vector2.Zero;
                    if (++_mA1 > 2f)
                    {
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item12, NPC.Center);
                        _mA1 = 0f;
                        // la frontera verdadera de Modo Real
                        _mA2 += MathHelper.Pi / 8f / 480f * (_mA3 - 300f) * _mL0;
                        if (EsHost)
                        {
                            int max = ModoReal ? 5 : 4;
                            for (int i = 0; i < max; i++)
                                Engendrar(NPC.Center, new Vector2(0f, -7f).RotatedBy(_mA2 + MathHelper.TwoPi / max * i),
                                    ProyectilMutanteProjectile.Ojo, DañoMutante(1f));
                        }
                    }
                    if (++_mA3 > (ModoReal ? 360f : 240f))
                        SiguienteDeP1(_mAtaque);
                    break;

                case 1:
                    PrepararEspadaMutante(presa);
                    break;

                case 2:
                    EspadaMutante(presa);
                    break;
            }
        }

        // ── LA ESPADA DEL MUTANTE: la preparación (el arco de 12) ──
        private void PrepararEspadaMutante(Player presa)
        {
            int signo = _mAtaque != 9 && _mL2 % 2f == 1f ? -1 : 1;

            if (_mA2 == 0f)
            {
                if (!Vivo(presa)) return;
                Vector2 destino = presa.Center;
                destino.X += 420f * System.Math.Sign(NPC.Center.X - presa.Center.X);
                destino.Y -= 210f * signo;
                Movimiento(destino, 1.2f);

                if ((++_mL0 > 30f || ModoReal) && NPC.Distance(destino) < 64f)
                {
                    NPC.velocity = Vector2.Zero;
                    NPC.netUpdate = true;
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);

                    _mL1 = System.Math.Sign(presa.Center.X - NPC.Center.X);
                    float anguloInicial = MathHelper.PiOver4 * -_mL1;
                    _mA2 = anguloInicial * -4f / 20f * signo;
                    if (signo < 0)
                        anguloInicial += MathHelper.PiOver2 * -_mL1;

                    if (EsHost)
                    {
                        _ruedaPedida = true;   // el anillo solar de la casa ARDE con la espada
                        Vector2 offset = Vector2.UnitY.RotatedBy(anguloInicial) * -ESPACIO_ESPADA;
                        for (int i = 0; i < ESPADAS_MAX; i++)
                            Engendrar(NPC.Center + offset * i, Vector2.Zero, ProyectilMutanteProjectile.Espada,
                                DañoMutante(4f / 3f), ESPACIO_ESPADA * i);
                        for (int i = -1; i <= 1; i += 2)
                        {
                            Engendrar(NPC.Center + offset.RotatedBy(MathHelper.ToRadians(26.5f * i)), Vector2.Zero,
                                ProyectilMutanteProjectile.Espada, DañoMutante(4f / 3f), 60f * 3f);
                            Engendrar(NPC.Center + offset.RotatedBy(MathHelper.ToRadians(40f * i)), Vector2.Zero,
                                ProyectilMutanteProjectile.Espada, DañoMutante(4f / 3f), 60f * 4f);
                        }
                    }
                }
            }
            else
            {
                NPC.velocity = Vector2.Zero;
                int final = 90;
                if (++_mA1 > final)
                {
                    if (_mAtaque != 9) _mAtaque++;
                    _mL2++;   // en P1 avanza el subestado; en P2 cuenta los golpes
                    Vector2 destino = presa.Center;
                    destino.X -= 300f * _mA2;
                    NPC.velocity = (destino - NPC.Center) / 20f;
                    _mA1 = 0f;
                    NPC.netUpdate = true;
                }
                NPC.direction = NPC.spriteDirection = System.Math.Sign(_mL1);
            }
        }

        // ── LA ESPADA DEL MUTANTE: el barrido con los estallidos lunares ──
        private void EspadaMutante(Player presa)
        {
            _mA3 += _mA2;
            NPC.direction = NPC.spriteDirection = System.Math.Sign(_mL1);

            if (_mA1 == 20f)
            {
                global::AethonMod.Content.VFX.Pantalla.Sacudir(10f, 0.33f, "Sellado-espada-mutante");
                int explosiones = ModoReal ? 8 : 5;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Thunder with { Pitch = -0.5f }, NPC.Center);
                float mirada = System.Math.Sign(_mL1);
                float signoArco = System.Math.Sign(_mA2);
                Vector2 offset = mirada * Vector2.UnitX.RotatedBy(MathHelper.PiOver4 * signoArco);
                float largo = ESPACIO_ESPADA * ESPADAS_MAX / 2f;
                Vector2 pos = NPC.Center + largo * offset;
                Vector2 dirBase = presa.DirectionFrom(pos);
                for (int i = 0; i < explosiones; i++)
                {
                    Vector2 angulo = dirBase.RotatedBy(MathHelper.TwoPi / explosiones * i);
                    float ai1 = i <= 2 || i == explosiones - 2 ? 48f : 24f;
                    if (EsHost)
                        Engendrar(pos + Main.rand.NextVector2Circular(NPC.width / 2f, NPC.height / 2f), Vector2.Zero,
                            ProyectilMutanteProjectile.Estallido, DañoMutante(4f / 3f), MathHelper.WrapAngle(angulo.ToRotation()), ai1);
                }
            }

            if (++_mA1 > 25f)
            {
                if (_mAtaque == 9)
                {
                    SiguienteDeP1(_mAtaque);
                }
                else if (ModoReal && _mL2 < 3f * (_mVarianza + 0.5f))
                {
                    _mAtaque--;
                    _mA1 = 0f;
                    _mA2 = 0f;
                    _mA3 = 0f;
                    _mL1 = 0f;
                    NPC.netUpdate = true;
                }
                else
                {
                    ElegirSiguiente(13, 21, 24, 29, 31, 33, 37, 41, 42, 44);
                }
            }
        }
    }
}
