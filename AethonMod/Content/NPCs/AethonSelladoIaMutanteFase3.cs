using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using AethonMod.Content.Projectiles.Jefes;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  T12 (v6.195) — EL MOTOR DEL MUTANTE, FASE 3 (estados −1…−7) y EL
    //  CUERPO (el switch que reparte los 59 estados).
    //
    //  La fase 3 es la desesperación del original: el jefe es INVULNERABLE
    //  (dontTakeDamage), su vida DRENA sola (lifeMax ÷ 5000 por tick) y el
    //  jugador solo tiene que SOBREVIVIR hasta que la vida toque 1. La
    //  muerte real (−6/−7) llega cuando la vida llega a 1 y el ataque en
    //  curso termina.
    // ======================================================================
    public partial class AethonSellado
    {
        // El switch del original. Devuelve si el drenaje de P3 corre este
        // tick (la transición −1 lo corta mientras dura).
        private bool Cuerpo(Player presa)
        {
            switch (_mAtaque)
            {
                case 0: Estado0LanzaDirectaP1(presa); break;
                case 1: Estado1EsferasP1(presa); break;
                case 2: Estado2PrepararZambullidaP1(presa); break;
                case 3: Estado3ZambullidaOjos(presa); break;
                case 4: Estado4PrepararEstocadaDirectaP1(presa); break;
                case 5: Estado5EstocadaDirectaP1(presa); break;
                case 6: Estado6Embestiendo(); break;
                case 7: Estado7AcercarseP1(presa); break;
                case 8: Estado8RayosVaciosP1(presa); break;
                case 9: Estado9FronteraYEspadaP1(presa); break;

                case 10: Estado10TransicionFase2(presa); break;
                case 11: Estado11AcercarseP2(presa); break;
                case 12: Estado12RayosVaciosP2(presa); break;
                case 13: Estado13PrepararEstocadaPredictiva(presa); break;
                case 14: Estado14EstocadaPredictiva(presa); break;
                case 15: Estado15EmbestiendoP2(presa); break;
                case 16: goto case 11;
                case 17: Estado17FronteraP2(presa); break;
                case 18: _mAtaque++; break;
                case 19: Estado19CuelguePilares(presa); break;
                case 20: Estado20CuchillasEstrella(presa); break;
                case 21: Estado21PrepararEstocadaDirectaP2(presa); break;
                case 22: Estado22EstocadaDirectaP2(presa); break;
                case 23: Estado23EmbestiendoRapido(); break;
                case 24: Estado24GusanosParaLanza(presa); break;
                case 25: Estado25LanzaPredictivaP2(presa); break;
                case 26: Estado26PrepararAbanicoMecanico(presa); break;
                case 27: Estado27AbanicoMecanico(presa); break;
                case 28: _mAtaque++; break;
                case 29: Estado29PrepararPez1(presa); break;
                case 30: Estado30Peces(presa); break;
                case 31: Estado31PrepararZambullidaP2(presa); break;
                case 32: goto case 3;
                case 33: Estado33PrepararNuke(presa); break;
                case 34: Estado34Nuke(presa); break;
                case 35: Estado35PrepararLluviaSlimes(presa); break;
                case 36: Estado36LluviaSlimes(presa); break;
                case 37: Estado37PrepararPez2(presa); break;
                case 38: goto case 30;
                case 39: Estado39PrepararEsferasP2(presa); break;
                case 40: Estado40EsferasP2(presa); break;
                case 41: Estado41LanzaDirectaP2(presa); break;
                case 42: Estado42PrepararBumeranes(presa); break;
                case 43: Estado43BumeranesYCristales(presa); break;
                case 44: Estado44OlaDeEspadas(presa); break;
                case 45: PrepararEspadaMutante(presa); break;
                case 46: EspadaMutante(presa); break;
                case 52: Estado52PausaP2(presa); break;

                case -1: return EstadoM1TransicionFase3(presa);
                case -2: EstadoM2RayosP3(presa); break;
                case -3: EstadoM3EsferasP3(presa); break;
                case -4: EstadoM4FronteraP3(presa); break;
                case -5: EstadoM5ChispaFinal(presa); break;
                case -6: EstadoM6PausaDramatica(presa); break;
                case -7: EstadoM7Muerte(presa); break;

                default:
                    _mAtaque = 11;
                    goto case 11;
            }
            return true;
        }

        // ── ESTADO −1: LA TRANSICIÓN DE FASE 3 (la desesperación) ──
        private bool EstadoM1TransicionFase3(Player presa)
        {
            bool retval = true;
            NPC.localAI[3] = 3f;

            if (_mA1 == 0f)
            {
                NPC.life = NPC.lifeMax;   // la desesperación abre LLENA (literal)
                AnunciarFaseMutante(3);   // el anuncio de la casa
            }

            if (_mA1 < 60f && !Main.dedServ)
                global::AethonMod.Content.VFX.Pantalla.Sacudir(6f, 0.2f, "Sellado-transicion-f3");

            if (_mA1 == 360f)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);

            if (++_mA1 > 480f)
            {
                retval = false;   // sin drenaje mientras se coloca
                if (!Vivo(presa)) return retval;
                Vector2 destino = presa.Center;
                destino.Y -= 300f;
                Movimiento(destino, 1f, true, false);
                if (NPC.Distance(destino) < 50f || _mA1 > 720f)
                {
                    NPC.netUpdate = true;
                    NPC.velocity = Vector2.Zero;
                    _mL0 = 0f;
                    _mAtaque--;
                    _mA1 = 0f;
                    _mA2 = NPC.DirectionFrom(presa.Center).ToRotation();
                    _mA3 = MathHelper.Pi / 20f;
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                    if (presa.Center.X < NPC.Center.X) _mA3 *= -1f;
                }
            }
            else
            {
                NPC.velocity *= 0.9f;
                if (--_mL0 < 0f)
                {
                    _mL0 = Main.rand.Next(15);
                    if (EsHost)
                    {
                        Vector2 pos = NPC.position + new Vector2(Main.rand.Next(NPC.width), Main.rand.Next(NPC.height));
                        Engendrar(pos, Vector2.Zero, ProyectilMutanteProjectile.Bomba, 0f, 0.6875f);
                    }
                }
            }
            return retval;
        }

        // ── ESTADO −2: los rayos del vacío P3 ──
        private void EstadoM2RayosP3(Player presa)
        {
            if (--_mA1 < 0f)
            {
                if (EsHost)
                {
                    float rapidez = ModoReal && _mL0 <= 40f ? 4f : 2f;
                    Engendrar(NPC.Center, rapidez * Vector2.UnitX.RotatedBy(_mA2), ProyectilMutanteProjectile.Marca, DañoMutante(1f));
                }
                _mA1 = 1f;
                _mA2 += _mA3;
                if (_mL0++ == 40f || _mL0 == 80f || _mL0 == 120f)
                {
                    NPC.netUpdate = true;
                    _mA2 -= _mA3 / (ModoReal ? 3f : 2f);
                }
                else if (_mL0 >= (ModoReal ? 160f : 120f))
                {
                    NPC.netUpdate = true;
                    _mAtaque--;
                    _mA1 = 0f;
                    _mA2 = 0f;
                    _mA3 = 0f;
                    _mL0 = 0f;
                }
            }
            NPC.velocity = Vector2.Zero;
        }

        // ── ESTADO −3: las esferas P3 ──
        private void EstadoM3EsferasP3(Player presa)
        {
            if (_mA2 == 0f)
            {
                if (!Vivo(presa)) return;
                _mA2 = Main.rand.NextBool() ? -1f : 1f;
                _mA3 = Main.rand.NextFloat((float)System.Math.PI * 2f);
            }
            int final = 360 + 120 + 360;
            if (++_mA1 > 10f && _mA3 > 60f && _mA3 < final - 120f)
            {
                _mA1 = 0f;
                float rotacion = MathHelper.ToRadians(45f) * (_mA3 - 60f) / 240f * _mA2;
                AnilloDeEsferas(ModoReal ? 11 : 10, ModoReal ? 11f : 10f, 1f, -0.75f, rotacion);
                AnilloDeEsferas(ModoReal ? 11 : 10, ModoReal ? 11f : 10f, 1f, 0.75f, rotacion);
            }
            if (++_mA3 > final)
            {
                NPC.netUpdate = true;
                _mAtaque--;
                _mA1 = 0f;
                _mA2 = 0f;
                _mA3 = 0f;
            }
            NPC.velocity = Vector2.Zero;
        }

        // ── ESTADO −4: la frontera P3 ──
        private void EstadoM4FronteraP3(Player presa)
        {
            if (_mL0 == 0f)
            {
                if (!Vivo(presa)) return;
                _mL0 = System.Math.Sign(NPC.Center.X - presa.Center.X);
            }
            if (++_mA1 > 3f)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item12, NPC.Center);
                _mA1 = 0f;
                _mA2 += MathHelper.Pi / 5f / 420f * _mA3 * _mL0 * (ModoReal ? 2f : 1f);
                if (_mA2 > MathHelper.Pi) _mA2 -= MathHelper.Pi * 2f;
                if (EsHost)
                {
                    int max = ModoReal ? 10 : 8;
                    for (int i = 0; i < max; i++)
                        Engendrar(NPC.Center, new Vector2(0f, -6f).RotatedBy(_mA2 + MathHelper.TwoPi / max * i),
                            ProyectilMutanteProjectile.Ojo, DañoMutante(1f));
                }
            }
            int final = 360 + 360;
            if (++_mA3 > final)
            {
                _mAtaque--;
                _mA1 = 0f;
                _mA2 = 0f;
                _mA3 = 0f;
                _mL0 = 0f;
                NPC.netUpdate = true;
            }
            NPC.velocity = Vector2.Zero;
        }

        // ── ESTADO −5: LA CHISPA FINAL (el rayo gigante que gira) ──
        private void EstadoM5ChispaFinal(Player presa)
        {
            if (!Vivo(presa)) return;

            if (--_mL0 < 0f)
            {
                _mL0 = Main.rand.Next(30);
                if (EsHost)
                {
                    Vector2 pos = NPC.position + new Vector2(Main.rand.Next(NPC.width), Main.rand.Next(NPC.height));
                    Engendrar(pos, Vector2.Zero, ProyectilMutanteProjectile.Bomba, 0f, 0.6875f);
                }
            }

            bool anillosDuros = ModoReal && _mA2 >= 420f - 90f;
            int tiempoAnillo = anillosDuros ? 100 : 120;
            if (++_mA1 > tiempoAnillo)
            {
                _mA1 = 0f;
                if (EsHost)
                {
                    AnilloDeEsferas(10, 6f, 1f, 0.5f);
                    AnilloDeEsferas(10, 6f, 1f, -0.5f);
                }
            }

            if (_mA2 == 420f - 90f)
            {
                if (_mL1 == 0f)
                {
                    // la chispa ordinaria de Modo Real: retrocede 780 t y dispara su rayo
                    _mL1 = 1f;
                    _mA2 -= 600f + 180f;
                    _mA3 -= MathHelper.ToRadians(20f);
                    if (EsHost)
                        Engendrar(NPC.Center, Vector2.UnitX.RotatedBy(_mA3), ProyectilMutanteProjectile.RayoGigante, DañoMutante(0.5f));
                    NPC.netUpdate = true;
                }
                else
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                    if (EsHost)
                    {
                        // los 8 telegrafos radiales (GlowLine → Reticula de la casa)
                        for (int i = 0; i < 8; i++)
                        {
                            float offset = i - 0.5f;
                            Engendrar(NPC.Center, (_mA3 + MathHelper.TwoPi / 8f * offset).ToRotationVector2(),
                                ProyectilMutanteProjectile.Reticula, 0f);
                        }
                    }
                }
            }

            if (_mA2 < 420f)
            {
                if (_mL1 == 0f || _mA2 > 420f - 90f)
                    _mA3 = NPC.DirectionFrom(presa.Center).ToRotation();
            }
            else
            {
                if (_mA1 % 3f == 0f && EsHost)
                    Engendrar(NPC.Center, 24f * Vector2.UnitX.RotatedBy(_mA3), ProyectilMutanteProjectile.OjoOnda, 0f,
                        Main.rand.NextFloat(0.5f, 1.25f) * (Main.rand.NextBool() ? -1f : 1f), Main.rand.Next(10, 60));
            }

            int final = 1020 + 180;
            if (++_mA2 > final && NPC.life <= 1)
            {
                NPC.netUpdate = true;
                _mAtaque--;
                _mA1 = 0f;
                _mA2 = 0f;
                LimpiarLosProyectilesDelMutante();
            }
            else if (_mA2 == 420f)
            {
                NPC.netUpdate = true;
                _mA3 += MathHelper.ToRadians(20f) * (ModoReal ? 1f : -1f);
                if (EsHost)
                    Engendrar(NPC.Center, Vector2.UnitX.RotatedBy(_mA3), ProyectilMutanteProjectile.RayoGigante, DañoMutante(0.5f));
            }

            GirarLaser(ModoReal && _mA2 >= 420f);
            NPC.velocity = Vector2.Zero;
        }

        // EL GIRO DEL LÁSER (SpinLaser del original): el rayo persigue a la
        // presa a velocidad acotada; en Modo Real el ángulo también se
        // funde hacia ella y gana un 10 % extra.
        private void GirarLaser(bool velocidadMaso)
        {
            float nuevaRot = (Main.player[NPC.target].Center - NPC.Center).SafeNormalize(Vector2.UnitX).ToRotation();
            float diferencia = MathHelper.WrapAngle(nuevaRot - _mA3);
            float direccionRot = 2f * (float)System.Math.PI * 1f / 6f / 60f;
            direccionRot *= velocidadMaso ? 1.1f : 1f;
            float cambio = System.Math.Min(direccionRot, System.Math.Abs(diferencia)) * System.Math.Sign(diferencia);
            if (velocidadMaso)
            {
                cambio *= 1.1f;
                float fusionAngular = _mA3.AngleLerp(nuevaRot, 0.015f) - _mA3;
                if (System.Math.Abs(MathHelper.WrapAngle(fusionAngular)) > System.Math.Abs(MathHelper.WrapAngle(cambio)))
                    cambio = fusionAngular;
            }
            _mA3 += cambio;
        }

        // ── ESTADO −6: LA PAUSA DRAMÁTICA (el rayo de la muerte hacia arriba) ──
        private void EstadoM6PausaDramatica(Player presa)
        {
            if (!Vivo(presa)) return;
            _mA3 -= MathHelper.Pi / 6f / 60f;
            NPC.velocity = Vector2.Zero;

            if (++_mA1 > 120f)
            {
                NPC.netUpdate = true;
                _mAtaque--;
                _mA1 = 0f;
                _mA2 = 0f;
                _mA3 = -MathHelper.PiOver2;
                NPC.netUpdate = true;
                if (EsHost)
                {
                    // el rayo de la animación de muerte: FIJO hacia arriba
                    Engendrar(NPC.Center, -Vector2.UnitY, ProyectilMutanteProjectile.RayoGigante, DañoMutante(0.5f), 1f);
                }
            }
            if (--_mL0 < 0f)
            {
                _mL0 = Main.rand.Next(15);
                if (EsHost)
                {
                    Vector2 pos = NPC.position + new Vector2(Main.rand.Next(NPC.width), Main.rand.Next(NPC.height));
                    Engendrar(pos, Vector2.Zero, ProyectilMutanteProjectile.Bomba, 0f);
                }
            }
        }

        // ── ESTADO −7: LA MUERTE (las bombas y las ondas de ojos) ──
        private void EstadoM7Muerte(Player presa)
        {
            NPC.velocity = Vector2.Zero;
            if (--_mL0 < 0f)
            {
                _mL0 = Main.rand.Next(5);
                if (EsHost)
                {
                    Vector2 pos = NPC.Center + Main.rand.NextVector2Circular(240f, 240f);
                    Engendrar(pos, Vector2.Zero, ProyectilMutanteProjectile.Bomba, 0f);
                }
            }
            if (++_mA1 % 3f == 0f && EsHost)
            {
                Engendrar(NPC.Center, 24f * Vector2.UnitX.RotatedBy(_mA3), ProyectilMutanteProjectile.OjoOnda, 0f,
                    Main.rand.NextFloat(0.75f, 1.5f) * (Main.rand.NextBool() ? -1f : 1f), Main.rand.Next(10, 90));
            }
            if (++NPC.alpha > 255)
            {
                NPC.alpha = 255;
                // la casa: la muerte pasa por SU estado EST_MUERTE (la
                // ceremonia de las sombras) y allí muere de verdad
                NPC.ai[0] = 2;   // EST_MUERTE
                NPC.ai[1] = 0f;
                NPC.dontTakeDamage = false;
                NPC.netUpdate = true;
            }
        }
    }
}
