using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics;
using Terraria.ModLoader;
using AethonModPrueba.Content.Effects.Bruma;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Definitivas
{
    /// <summary>
    /// EL DIBUJO DEL HAZ DE LA IRA DE UN SER EXTERIOR (v6.232) — la otra mitad
    /// de <see cref="HazDeLaIraDeUnSerExteriorProyectil"/>: la boca (la bruma
    /// que cae al nacimiento, la esfera y el punto de luz, la corona rúnica y
    /// sus dos aros) y LA PILA DE SIETE CAPAS del conducto, portadas de la
    /// v6.188 con su misma matemática. Lo llama
    /// <see cref="HazSobreElMundoSistema"/> encima de todo el mundo.
    /// </summary>
    public partial class HazDeLaIraDeUnSerExteriorProyectil
    {
        // LOS POZOS DE LA v6.188 (cero-GC): la MISMA polilínea de 1500 puntos
        // alimenta TODAS las capas de la pila.
        private static readonly Vector2[] _cachePuntos = new Vector2[1500];
        private static readonly float[] _cacheRotas = new float[1500];
        private static readonly VertexStrip _strip = new VertexStrip();

        // EL ESTADO DE FRAME que leen los delegados de cada capa.
        private float _laserActivo;
        private float _kCapa;

        private static bool _shaderFallo;
        private static Effect _shaderCache;

        private static Effect ObtenerShader()
        {
            if (_shaderFallo) return null;
            if (_shaderCache != null && !_shaderCache.IsDisposed) return _shaderCache;
            try
            {
                _shaderCache = ModContent.Request<Effect>(
                    "AethonModPrueba/Content/Effects/Shaders/HazConcentradoShader",
                    ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
                return _shaderCache;
            }
            catch
            {
                _shaderFallo = true;
                return null;
            }
        }

        /// <summary>EL DIBUJO COMPLETO DEL ATAQUE (la boca + la pila de capas).
        /// Contrato de lote: entra con un lote de mundo ABIERTO y sale dejando
        /// el lote en estado vanilla válido.</summary>
        internal void DibujarAtaque()
        {
            if (Main.dedServ) return;
            Texture2D texture = Efectos.Recursos.TexRuido;
            Texture2D textureBits = Efectos.Recursos.TexBits;
            Texture2D textureGlow = Efectos.Recursos.TexRampa;
            Texture2D textureSecond = Efectos.Recursos.TexRemolino;
            Texture2D ring = VFXCore.Ring;

            if (textureGlow == null || ring == null) return;

            Vector2 posPantalla = Projectile.Center - Main.screenPosition;
            float fin = ChargeTime + LaserDuration;

            // ══════════════════════════════════════════════════════════════
            //  LA BRUMA DEL DISPARO: LA CINTA QUE NO TERMINA · LA CUNA QUE
            //  VISTE LOS CÍRCULOS · EL VELO DEL LANZAMIENTO (la v6.188).
            //  La bruma vive DENTRO del círculo que forma el escuadrón: nace
            //  en el anillo y cae a la boca; el alfa se entrega EN LA LLEGADA.
            // ══════════════════════════════════════════════════════════════
            if (Time >= ChargeTime && Time < fin)
            {
                // EL CÍRCULO DE LOS MINIONS (la ley: la bruma vive DENTRO).
                CeremoniaDeLaIraDelSerExteriorProyectil.CirculoDelEscuadron(
                    Projectile.owner, out Vector2 centroMin, out float radioMin, out int nMin);
                // LA CUNA LLENA EL ANILLO: el techo lo pone el anillo íntimo
                // de la corona de la boca — y si el escuadrón apretara más,
                // su círculo manda (nada asoma).
                float rCoronaIra = 26f * (1f + 0.04f * MathF.Sin(Main.GlobalTimeWrappedHourly * 5.1f));
                float techoIra = 0.94f * 2.02f * rCoronaIra;
                if (nMin > 0) techoIra = Math.Min(techoIra, Math.Max(40f, radioMin) * 0.94f);
                float anillo = techoIra;
                Vector2 boca = posPantalla;
                Vector2 centroMinScr = nMin > 0 ? centroMin - Main.screenPosition : boca;

                // LA RESPIRACIÓN GLOBAL: nace con el disparo, se apaga SUAVE
                // en los últimos 90 ticks (nada de corte en seco).
                float aliento = Utils.GetLerpValue(ChargeTime, ChargeTime + 20f, Time, true)
                    * Utils.GetLerpValue(fin, fin - 90f, Time, true);

                float tCol = Utils.GetLerpValue(ChargeTime, ChargeTime + 48f, Time, true);
                bool naciendo = Time < ChargeTime + 48f;
                // EL RELOJ DEL VELO: la ventana del lanzamiento (55 ticks).
                float tVelo = Utils.GetLerpValue(ChargeTime, ChargeTime + 55f, Time, true);

                try
                {
                    VFXCore.CerrarLoteSiAbierto();
                    EfectoDeBruma.BeginMass();

                    // LA CUNA QUE VISTE LOS CÍRCULOS (×0,92 del anillo, 7
                    // bocanadas, alfa 0,30 todo el disparo).
                    EfectoDeBruma.Cloud(boca, anillo * 0.92f, new Color(214, 205, 244),
                        77, Main.GlobalTimeWrappedHourly * 0.8f, puffs: 7, alpha: 0.30f * aliento);
                    // EL CORAZÓN DE LA CUNA: la capa interior más blanca.
                    EfectoDeBruma.Cloud(boca, anillo * 0.55f, new Color(228, 220, 250),
                        83, Main.GlobalTimeWrappedHourly * 1.1f, puffs: 4, alpha: 0.24f * aliento);

                    // EL VELO DEL LANZAMIENTO: los primeros 55 ticks el punto
                    // donde el haz nace queda CUBIERTO y se disuelve en la cuna.
                    if (tVelo < 1f)
                    {
                        float retirada = 1f - tVelo;
                        EfectoDeBruma.Cloud(boca,
                            MathHelper.Lerp(anillo * 0.75f, anillo * 0.55f, tVelo),
                            new Color(218, 208, 246), 91, Main.GlobalTimeWrappedHourly * 1.4f,
                            puffs: 9, alpha: 0.50f * retirada * (1f - 0.35f * tVelo) * aliento);
                        EfectoDeBruma.Cloud(boca,
                            MathHelper.Lerp(anillo * 0.40f, anillo * 0.28f, tVelo),
                            new Color(232, 226, 252), 97, Main.GlobalTimeWrappedHourly * 1.7f,
                            puffs: 5, alpha: 0.55f * retirada * retirada * aliento);
                    }

                    // LA CINTA CONTINUA: diez bocanadas en bucle (ciclo de 72
                    // ticks) — cada una nace dentro del anillo y CAE a la boca.
                    const int ciclo = 72;
                    for (int i = 0; i < 10; i++)
                    {
                        int h = i * 37 + 11;
                        float desfase = VFXCore.Hash01(h, 5, 3) * ciclo;
                        float t = ((Main.GameUpdateCount % (ulong)ciclo) + desfase) % ciclo / (float)ciclo;
                        float ang = VFXCore.Hash01(h, 7, 11) * MathHelper.TwoPi;
                        float r0 = anillo * (0.55f + 0.30f * VFXCore.Hash01(h, 13, 17));
                        Vector2 naceEn = centroMinScr + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r0;
                        Vector2 pos = Vector2.Lerp(naceEn, boca, t * t);
                        float radio = (13f + 9f * VFXCore.Hash01(h, 19, 23)) * (1f - 0.62f * t);
                        float nace = Utils.GetLerpValue(0f, 0.12f, t, true);
                        EfectoDeBruma.Cloud(pos, Math.Max(5f, radio),
                            i % 2 == 0 ? new Color(212, 202, 244) : new Color(138, 86, 214),
                            h, Main.GlobalTimeWrappedHourly, puffs: 2,
                            alpha: 0.42f * nace * (1f - t * t * t) * aliento);
                    }

                    if (naciendo)
                    {
                        // LA MITAD QUE COLAPSA (el trago): ocho bocanadas nacen
                        // en el anillo y caen a la boca.
                        for (int i = 0; i < 8; i++)
                        {
                            int h = i * 41 + 211;
                            float ang = VFXCore.Hash01(h, 5, 3) * MathHelper.TwoPi;
                            float r0 = anillo * (0.55f + 0.35f * VFXCore.Hash01(h, 7, 11));
                            Vector2 naceEn = centroMinScr + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r0;
                            Vector2 pos = Vector2.Lerp(naceEn, boca, tCol * tCol);
                            float radio = (18f + 12f * VFXCore.Hash01(h, 13, 17)) * (1f - 0.68f * tCol);
                            EfectoDeBruma.Cloud(pos, Math.Max(6f, radio),
                                i % 2 == 0 ? new Color(212, 202, 244) : new Color(138, 86, 214),
                                h, Main.GlobalTimeWrappedHourly, puffs: 2 + (i & 1),
                                alpha: 0.50f * (1f - tCol * tCol * tCol));
                        }
                        // LA MITAD QUE SE DISIPA: siete bocanadas se disuelven
                        // en su sitio (adentro del anillo: nada sale volando).
                        for (int i = 0; i < 7; i++)
                        {
                            int h = 900 + i * 43 + 29;
                            float ang = VFXCore.Hash01(h, 5, 3) * MathHelper.TwoPi;
                            float r0 = anillo * (0.50f + 0.30f * VFXCore.Hash01(h, 7, 11));
                            Vector2 pos = centroMinScr
                                + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r0 * (1f - 0.18f * tCol);
                            float radio = (16f + 11f * VFXCore.Hash01(h, 13, 17)) * (1f + 0.35f * tCol);
                            EfectoDeBruma.Cloud(pos, radio,
                                i % 2 == 0 ? new Color(196, 186, 232) : new Color(120, 72, 196),
                                h, Main.GlobalTimeWrappedHourly * 0.9f, puffs: 2,
                                alpha: 0.34f * (1f - tCol) * (1f - tCol));
                        }
                    }

                    // LA FUENTE DEL LANZAMIENTO: nueve bocanadas nacen en la
                    // boca, suben desacelerando y caen de vuelta al punto
                    // exacto donde el haz nace (el arco sin(t·π)).
                    float tFt = Utils.GetLerpValue(ChargeTime, ChargeTime + 70f, Time, true);
                    if (tFt > 0f && tFt < 1f)
                    {
                        for (int i = 0; i < 9; i++)
                        {
                            int h = 1700 + i * 53;
                            float arranca = VFXCore.Hash01(h, 5, 3) * 0.55f;
                            float t = MathHelper.Clamp((tFt - arranca) / (1f - arranca), 0f, 1f);
                            if (t <= 0f) continue;
                            float ang = -MathHelper.PiOver2 + (VFXCore.Hash01(h, 7, 11) - 0.5f) * 1.5f;
                            float alto = 70f + 25f * VFXCore.Hash01(h, 13, 17);
                            float arco = MathF.Sin(t * MathHelper.Pi);
                            Vector2 pos = boca + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (alto * arco);
                            float radio = (9f + 6f * VFXCore.Hash01(h, 19, 23)) * (0.6f + 0.4f * arco);
                            EfectoDeBruma.Cloud(pos, radio,
                                i % 2 == 0 ? new Color(222, 214, 250) : new Color(140, 92, 220),
                                h, Main.GlobalTimeWrappedHourly, puffs: 2,
                                alpha: (0.22f + 0.28f * arco + 0.25f * t * t * t) * aliento);
                        }
                    }
                }
                catch (Exception exRegistro)
                {
                    global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("HazDeLaIra", exRegistro);
                }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (Exception exRegistro)
                    {
                        global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("HazDeLaIra", exRegistro);
                    }
                    VFXCore.CerrarLoteSiAbierto();
                }
            }

            // ══════════════════════════════════════════════════════════════
            //  LA ESFERA DEL NACIMIENTO y EL PUNTO DE LUZ (el lote aditivo).
            // ══════════════════════════════════════════════════════════════
            VFXCore.CerrarLoteSiAbierto();
            VFXCore.Begin();
            try
            {
                if (Time >= ChargeTime && Time < fin)
                {
                    float lateE = 0.74f + 0.26f * MathF.Sin(Main.GlobalTimeWrappedHourly * 6.2f);
                    float alientoE = Utils.GetLerpValue(ChargeTime, ChargeTime + 12f, Time, true)
                        * Utils.GetLerpValue(fin, fin - 60f, Time, true);
                    const float rE = 13f;
                    // La esfera viaja en el pipeline de quads de la casa
                    // (coordenadas de mundo, px finales).
                    VFXCore.Quad(Projectile.Center, new Color(216, 198, 255) * (0.30f * lateE * alientoE),
                        new Vector2(rE * 3.1f, rE * 3.1f));
                    VFXCore.Quad(Projectile.Center, new Color(246, 238, 255) * (0.55f * lateE * alientoE),
                        new Vector2(rE * 1.8f, rE * 1.8f));
                    VFXCore.Quad(Projectile.Center, new Color(255, 252, 255) * (0.85f * lateE * alientoE),
                        new Vector2(rE, rE));
                    // EL PUNTO DE LUZ: la chispa exacta del nacimiento, con su
                    // micro-destello en cruz.
                    float lateP = 0.78f + 0.22f * MathF.Sin(Main.GlobalTimeWrappedHourly * 8.6f);
                    float rP = 2.2f;
                    VFXCore.Quad(Projectile.Center, new Color(236, 228, 255) * (0.60f * lateP * alientoE),
                        new Vector2(rP * 8.0f, rP * 1.15f));
                    VFXCore.Quad(Projectile.Center, new Color(236, 228, 255) * (0.60f * lateP * alientoE),
                        new Vector2(rP * 1.15f, rP * 8.0f));
                    VFXCore.Quad(Projectile.Center, new Color(255, 253, 255) * (0.95f * lateP * alientoE),
                        new Vector2(rP, rP));
                }
            }
            catch { VFXCore.CerrarLoteSiAbierto(); }
            VFXCore.FlushAdditive();
            VFXCore.ReabrirLoteVanilla();

            // ══════════════════════════════════════════════════════════════
            //  LOS CÍRCULOS RÚNICOS DE LA BOCA. El haz nace YA disparando, así
            //  que su corona nace CERRADA (26 px) y así PERMANECE hasta el
            //  final: la despedida apaga la alfa, no reabre el círculo (la
            //  regla de la v6.231).
            // ══════════════════════════════════════════════════════════════
            {
                float aliento = Utils.GetLerpValue(fin + 50f, fin + 20f, Time, true);
                float respira = 1f + 0.04f * MathF.Sin(Main.GlobalTimeWrappedHourly * 5.1f);
                float rCorona = 26f * respira;
                try
                {
                    // La corona viste el color del haz: cada aro en su fase del
                    // ciclo; la íntima, más blanca.
                    LibreriaDeOrbitas.AbrirAdditive();
                    LibreriaDeOrbitas.CoronaConjuro(posPantalla, rCorona, Main.GlobalTimeWrappedHourly,
                        alphaMul: (0.55f + 0.45f) * aliento, glyphMul: 1.8f,
                        blanco: Color.Lerp(PaletaDeLaIra.En(Reloj + 6f), new Color(255, 246, 255), 0.58f),
                        dorado: PaletaDeLaIra.En(Reloj + 18f),
                        violeta: PaletaDeLaIra.En(Reloj + 30f));
                    LibreriaDeOrbitas.CerrarBatch();
                }
                catch
                {
                    VFXCore.CerrarLoteSiAbierto();
                }
                VFXCore.ReabrirLoteVanilla();

                Vector2 tamAnillo = VFXCore.RingQuadSize(rCorona);
                Main.EntitySpriteDraw(ring, posPantalla, null,
                    Efectos.Alfa(PaletaDeLaIra.En(Reloj + 6f), 0.80f * aliento),
                    Main.GlobalTimeWrappedHourly * 0.7f, ring.Size() * 0.5f, tamAnillo, SpriteEffects.None, 0f);
                Vector2 tamAnillo2 = VFXCore.RingQuadSize(rCorona * 1.38f);
                Main.EntitySpriteDraw(ring, posPantalla, null,
                    Efectos.Alfa(PaletaDeLaIra.En(Reloj + 18f), 0.50f * aliento),
                    -Main.GlobalTimeWrappedHourly * 0.5f + 2.1f, ring.Size() * 0.5f, tamAnillo2, SpriteEffects.None, 0f);
            }

            // ══════════════════════════════════════════════════════════════
            //  LA PILA DE CAPAS DEL CONDUCTO: la MISMA polilínea de 1500
            //  puntos, SIETE pasadas — bruma → resplandor → segundo
            //  resplandor → CUERPO (el shader del plasma, o su respaldo) →
            //  alma → núcleo → velo de perlin.
            // ══════════════════════════════════════════════════════════════
            if (Time >= ChargeTime - 20)
            {
                // v6.234 — LA MISMA CURVA CON LA QUE HIERE (ActividadDelLaser):
                //     el largo dibujado y el largo que daña son uno solo.
                _laserActivo = ActividadDelLaser(Time);

                Vector2[] positions = _cachePuntos;
                float[] rotations = _cacheRotas;
                for (int i = 0; i < 1500; i++)
                {
                    positions[i] = Projectile.Center
                        + new Vector2(LargoCono * (i / 1500f) * (0.5f + _laserActivo * 0.5f), 0f).RotatedBy(Projectile.rotation);
                    rotations[i] = Projectile.rotation;
                }

                VFXCore.CerrarLoteSiAbierto();
                GraphicsDevice gd = Main.graphics.GraphicsDevice;
                gd.BlendState = BlendState.Additive;
                try
                {
                    // (1) LA BRUMA — el resplandor ambiental, la banda más ancha.
                    CapaRampa(gd, textureGlow, KBruma, ColorBruma, positions, rotations);
                    // (2) EL RESPLANDOR — la paleta del conjuro viajando.
                    CapaRampa(gd, textureGlow, KGlow, ColorGlow, positions, rotations);
                    // (3) EL SEGUNDO RESPLANDOR — más caliente y más suave.
                    CapaRampa(gd, textureGlow, KGlow2, ColorGlow2, positions, rotations);

                    // (4) EL CUERPO — el shader del plasma; si el .fxc no
                    // cargara, cae a una tira de carne de plasma.
                    Effect shader = (texture != null && textureBits != null && textureSecond != null)
                        ? ObtenerShader() : null;
                    if (shader != null)
                    {
                        shader.Parameters["uTransformMatrix"].SetValue(Main.GameViewMatrix.NormalizedTransformationmatrix);
                        shader.Parameters["uTexturaCarne"].SetValue(texture);
                        shader.Parameters["uTexturaSegunda"].SetValue(textureSecond);
                        shader.Parameters["uTexturaRampa"].SetValue(textureGlow);
                        shader.Parameters["uTexturaBits"].SetValue(textureBits);
                        shader.Parameters["uTime"].SetValue(-Projectile.localAI[0] * 0.025f);
                        shader.Parameters["uEscalaV"].SetValue(MathHelper.Clamp(_tamañoReal, 0.18f, 1f));
                        shader.CurrentTechnique.Passes[0].Apply();
                        _strip.PrepareStripWithProceduralPadding(positions, rotations, ColorDelCuerpo, AnchoDelConducto,
                            -Main.screenPosition, true);
                        _strip.DrawTrail();
                        Main.pixelShader.CurrentTechnique.Passes[0].Apply();
                    }
                    else
                    {
                        CapaRampa(gd, texture ?? textureGlow, 1.0f, ColorCuerpo, positions, rotations);
                    }

                    // (5) EL ALMA — la tela blanca a todo el ancho del cuerpo.
                    CapaRampa(gd, textureGlow, KAlma, ColorAlma, positions, rotations);
                    // (6) EL NÚCLEO — la vena ardiente, la banda más estrecha.
                    CapaRampa(gd, textureGlow, KNucleo, ColorNucleo, positions, rotations);
                    // (7) EL VELO DE PERLIN — al mismo ancho que el cuerpo.
                    CapaRampa(gd, Efectos.Conducto.VeloDePerlin, KPerlin, ColorPerlin, positions, rotations);
                }
                finally
                {
                    gd.BlendState = BlendState.AlphaBlend;
                    VFXCore.RestaurarLoteVanilla();
                }
            }

            VFXCore.RestaurarLoteVanilla();
        }

        /// <summary>UNA CAPA DE LA PILA: el shader de sprites de vanilla (el
        /// mismo que dibuja todo Terraria) + la rampa gaussiana → el borde de
        /// la capa se funde en curva por píxel.</summary>
        private void CapaRampa(GraphicsDevice gd, Texture2D rampa, float k,
            VertexStrip.StripColorFunction colorFn, Vector2[] positions, float[] rotations)
        {
            if (rampa == null) return;
            _kCapa = k;
            gd.Textures[0] = rampa;
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
            _strip.PrepareStripWithProceduralPadding(positions, rotations, colorFn, AnchoDeLaCapa,
                -Main.screenPosition, true);
            _strip.DrawTrail();
        }

        // ── LOS COLORES DE CADA CAPA (rgb premultiplicado por el alfa) ─────

        private Color ColorBruma(float p)
        {
            Color c = PaletaDeLaIra.En(Reloj - p * CicloConjuro);
            // OSCURECIDA — el «negro» del conjuro: la sombra luminosa.
            Color sombra = new Color((byte)(c.R * 0.42f), (byte)(c.G * 0.34f), (byte)(c.B * 0.52f));
            return sombra * (AlfaBruma * _laserActivo) * ColaSuave(p);
        }

        private Color ColorGlow(float p)
            => PaletaDeLaIra.En(Reloj - p * CicloConjuro) * (AlfaGlow * _laserActivo) * ColaSuave(p);

        private Color ColorGlow2(float p)
        {
            Color c = PaletaDeLaIra.En(Reloj - p * CicloConjuro);
            Color caliente = Color.Lerp(c, new Color(255, 246, 255), 0.28f);
            return caliente * (AlfaGlow2 * _laserActivo) * ColaSuave(p);
        }

        private Color ColorCuerpo(float p)
            => PaletaDeLaIra.En(Reloj - p * CicloConjuro) * (0.62f * _laserActivo) * ColaSuave(p);

        private Color ColorAlma(float p)
        {
            Color alma = Color.Lerp(new Color(255, 250, 255), new Color(222, 196, 255), 0.42f);
            return alma * (AlfaAlma * _laserActivo) * ColaSuave(p);
        }

        private Color ColorNucleo(float p)
        {
            Color nucleo = Color.Lerp(new Color(255, 246, 255), new Color(214, 170, 255), 0.35f);
            return nucleo * (AlfaNucleo * _laserActivo) * ColaSuave(p);
        }

        /// <summary>El color del velo de perlin: la paleta lavada a
        /// blanco-violeta (el ruido se lee como luz que corre) — semitransparente.</summary>
        private Color ColorPerlin(float p)
        {
            Color c = PaletaDeLaIra.En(Reloj - p * CicloConjuro);
            Color velo = Color.Lerp(c, new Color(235, 228, 255), 0.55f);
            return velo * (AlfaPerlin * _laserActivo) * ColaSuave(p);
        }

        /// <summary>El ancho de la capa activa (el perfil por el factor de la
        /// capa: TODAS las capas respiran juntas).</summary>
        private float AnchoDeLaCapa(float p) => AnchoDelConducto(p) * _kCapa;

        /// <summary>EL COLOR DEL CUERPO (el strip del shader): la paleta
        /// viajando, con la cola que se disuelve.</summary>
        private Color ColorDelCuerpo(float progreso)
        {
            Color color = PaletaDeLaIra.En(Reloj - progreso * CicloConjuro);
            color.A = 0;
            return color * _tamañoReal * ColaSuave(progreso);
        }

        /// <summary>v6.234 — EL BORDE DEL HAZ, como fracción del semiancho del
        /// conducto: EL CUERPO ENTERO que se dibuja (1). Es la regla que pidió
        /// la carta de la v6.229 («su rango de ataque está dentro del haz,
        /// pero no ocupa todo el haz, solo el centro») y que la v6.233 rompió
        /// al recortarla a 0,60 — de ahí la carta de hoy: «todavía no se
        /// ajusta correctamente a los bordes del haz». Medido sobre la rampa
        /// real: a 0,60 · W el cuerpo todavía entrega la mitad de su luz y no
        /// se apaga hasta ~0,9 · W; a 1,0 · W solo queda el halo de la bruma
        /// (que no hiere). Lo que ya NO se suma es holgura alguna: el daño
        /// hiere a la caja del enemigo que toca este cuerpo, y ni un píxel
        /// más allá.
        /// <see cref="HazDeLaIraDeUnSerExteriorProyectil.LaCajaEstaEnElHaz"/>
        /// mide con la misma función.</summary>
        internal const float KBordeDelHaz = 1.0f;

        /// <summary>LA COLA MÍNIMA: más afilada que esto la cola del conducto ya
        /// no se ve (un punto ahí no recibe daño).</summary>
        private const float ColaMinima = 0.05f;

        /// <summary>LA COLA QUE SE DISUELVE: el último 22 % del conducto se
        /// difumina hasta perderse (pleno hasta el 78 %, nada en la punta).</summary>
        private static float ColaSuave(float p)
        {
            if (p <= 0.78f) return 1f;
            float t = Utils.GetLerpValue(0.78f, 1f, p, true);
            return 1f - (float)Math.Pow(t, 1.7);
        }

        /// <summary>EL ANCHO DEL CONDUCTO — el perfil de la v6.188: p^0,8 ·
        /// cbrt · AGUJA · CIERRE · tamaño · 3500 · (1,1 + cos·(0,08 − p·0,06)).
        /// Es LA MISMA función que mide la colisión: si lo ves, te pega.</summary>
        private float AnchoDelConducto(float progreso)
        {
            float arranque = (float)Math.Pow(progreso, 0.8f);
            float tope = (float)Math.Cbrt(Utils.GetLerpValue(1.01f, 0.7f, progreso, true));

            // LA AGUJA DE LA PUNTA: el último 16 % se afila hasta ×0,06.
            float aguja = MathHelper.Lerp(1f, 0.06f,
                (float)Math.Pow(Utils.GetLerpValue(0.84f, 1f, progreso, true), 1.35f));

            // LA ESTRANGULACIÓN FINAL: en los últimos ~45 ticks TODO el
            // conducto colapsa a una aguja antes de apagarse.
            float cierre01 = Utils.GetLerpValue(ChargeTime + LaserDuration,
                ChargeTime + LaserDuration + 45f, Time, true);
            float cierre = MathHelper.Lerp(1f, 0.07f, cierre01 * cierre01);

            return arranque * tope * aguja * cierre * _tamañoReal * 3500f
                * (1.1f + (float)Math.Cos(Time) * (0.08f - progreso * 0.06f));
        }
    }
}
