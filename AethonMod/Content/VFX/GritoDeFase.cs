using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using AethonMod.Content.Systems;

namespace AethonMod.Content.VFX
{
    /// <summary>
    /// GritoDeFase — v6.247 — EL GRITO QUE OCUPA TODO EL MAPA.
    ///
    /// La carta: «lo que el jefe necesita para identificar que cambia de fase
    /// es un grito del jefe con ondas expansivas que ocupen todo el mapa, y
    /// efectos visuales que salgan del jefe, en cada fase más poderoso y así
    /// en sus 3 fases».
    ///
    /// La onda de PantallaLib (OndaExpansiva) vive en la interfaz y no pasa de
    /// 3000 px: no puede cruzar un mundo de 134 400 px de ancho. Este sistema
    /// dibuja las ondas EN EL MUNDO (PostDrawTiles, por debajo de jefes y
    /// jugadores): anillos que nacen en el dios y corren a VELOCIDAD px por
    /// tick hasta cubrir la diagonal entera del mapa (unos 9–12 s según el
    /// tamaño del mundo). Cada fase suma frentes y grosor: la 1 lanza dos
    /// anillos dorados, la 2 tres violetas y la 3 cuatro carmesí.
    ///
    /// CUÁNDO LLEGA: cuando el frente alcanza al jugador local, la pantalla
    /// tiembla, destella y el rugido suena a todo volumen SIN posición: el
    /// jugador que esté al otro lado del mundo lo oye cuando la onda lo
    /// alcanza, no antes.
    ///
    /// EL ANFITRIÓN: el servidor dedicado solo cuenta (Veces[fase]); el
    /// anfitrión de una partida multijugador (que sí tiene pantalla) ve sus
    /// propias ondas. Los demás clientes no reciben el grito por red: lo
    /// deducen del cambio de fase que ya viaja en ReceiveExtraAI del dios
    /// (AethonSelladoMotorDivino).
    ///
    /// Todo el dibujo va en su propio lote aditivo, con try/catch y el sello
    /// _roto de la casa (SistemaDeEstelas): un fallo de dibujo se apaga a sí
    /// mismo y nunca arrastra el frame.
    /// </summary>
    public class GritoDeFase : ModSystem
    {
        /// <summary>Píxeles por tick que corre cada frente (12 000 px por segundo).</summary>
        public const float VELOCIDAD = 200f;

        private struct Frente
        {
            public Vector2 Centro;
            public int Fase;
            public int Tick;       // desde que nació este frente (negativo: aún en la espera)
            public float Escala;
            public bool Pasada;    // ya alcanzó al jugador local
        }

        // Retardo (ticks) y escala de cada frente, por fase: la 3 es la más ancha y la más repetida
        private static readonly float[][] Retardos =
        {
            new float[0], new float[] { 0f, 14f }, new float[] { 0f, 12f, 26f }, new float[] { 0f, 10f, 22f, 38f },
        };
        private static readonly float[][] Escalas =
        {
            new float[0], new float[] { 1f, 0.45f }, new float[] { 1f, 0.8f, 0.45f }, new float[] { 1.15f, 1f, 0.8f, 0.5f },
        };
        private static readonly Color[] Tintes =
        {
            Color.White,
            new Color(255, 186, 84),     // fase 1: oro
            new Color(196, 150, 255),    // fase 2: violeta
            new Color(255, 92, 92),      // fase 3: carmesí
        };

        private static readonly List<Frente> _vivos = new List<Frente>();
        private static Vector2 _epicentro;
        private static int _rayosTick = -1;   // ticks desde el último grito (los rayos viven 24; -1: ninguno)
        private static int _rayosFase;
        private static bool _roto;

        // LA AUDITORÍA (el arnés las lee; el servidor dedicado no dibuja)
        /// <summary>Gritos que han sonado por fase (índice 1..3).</summary>
        public static readonly int[] Veces = new int[4];
        public static int UltimaFase;

        /// <summary>La diagonal del mapa en píxeles, con margen: la onda termina fuera de las cuatro esquinas.</summary>
        public static float RadioMaximo()
        {
            double ancho = (double)Main.maxTilesX * 16.0, alto = (double)Main.maxTilesY * 16.0;
            return (float)(Math.Sqrt(ancho * ancho + alto * alto) + 2000.0);
        }

        /// <summary>Hasta dónde ha llegado un frente al cabo de tantos ticks.</summary>
        public static float RadioDe(int tick) { return Math.Max(0, tick) * VELOCIDAD; }

        /// <summary>Cuántos frentes lanza cada fase (1..3).</summary>
        public static int FrentesDe(int fase) { return fase < 1 || fase > 3 ? 0 : Retardos[fase].Length; }

        public override void ClearWorld()
        {
            _vivos.Clear();
            _rayosTick = -1;
            _rayosFase = 0;
            Array.Clear(Veces, 0, Veces.Length);
            UltimaFase = 0;
        }

        /// <summary>
        /// EL GRITO. Lo llama el dios una sola vez por fase (DetonarElGrito, en
        /// el motor del dios, es quien decide; esto solo obedece).
        /// </summary>
        public static void Detonar(Vector2 centro, int fase)
        {
            try
            {
                if (fase < 1) return;
                if (fase > 3) fase = 3;
                Veces[fase]++;
                UltimaFase = fase;
                _epicentro = centro;
                // El servidor dedicado no tiene pantalla: solo cuenta.
                if (Main.dedServ || Main.gameMenu) return;

                for (int i = 0; i < Retardos[fase].Length; i++)
                    _vivos.Add(new Frente
                    {
                        Centro = centro, Fase = fase, Tick = -(int)Retardos[fase][i],
                        Escala = Escalas[fase][i], Pasada = false,
                    });
                _rayosTick = 0;
                _rayosFase = fase;

                // LO QUE SALE DEL DIOS: la bocanada de polvo dorado
                int polvos = 30 + 20 * fase;
                for (int i = 0; i < polvos; i++)
                {
                    Vector2 vel = Vector2.UnitY.RotatedByRandom(Math.PI * 2.0) * (2f + (float)Main.rand.NextDouble() * 6f * fase);
                    Dust d = Dust.NewDustPerfect(centro + new Vector2(Main.rand.Next(-40, 40), Main.rand.Next(-40, 40)),
                        DustID.GoldFlame, vel, 0, Tintes[fase], 1.2f + 0.3f * fase);
                    d.noGravity = true;
                    d.noLight = true;
                }
                Pantalla.Flash(Tintes[fase], 0.35f + 0.1f * fase, 0.5f + 0.12f * fase);
                Pantalla.Sacudir(6f + 2f * fase, 0.6f + 0.15f * fase, "Sellado-grito-" + fase);
                Pantalla.Vineta(0.5f + 0.15f * fase, 1.6f + 0.3f * fase);
                Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle("AethonMod/Content/Sounds/Sellado_Rugido")
                {
                    Volume = 1f, MaxInstances = 1, Pitch = 0.25f - 0.15f * (fase - 1),
                }, centro);
            }
            catch (Exception ex) { RegistroSistema.Fallo("GritoDeFase.Detonar", ex); }
        }

        /// <summary>El avance de los frentes y su llegada al jugador local (todos los lados con pantalla).</summary>
        public override void PostUpdateEverything()
        {
            if (Main.dedServ || Main.gameMenu) return;
            try
            {
                if (_rayosTick >= 0)
                {
                    _rayosTick++;
                    if (_rayosTick > 24) _rayosTick = -1;
                }
                if (_vivos.Count == 0) return;
                Player local = Main.player[Main.myPlayer];
                if (local == null || !local.active) return;
                Vector2 aqui = local.Center;
                float maximo = RadioMaximo();
                for (int i = _vivos.Count - 1; i >= 0; i--)
                {
                    Frente f = _vivos[i];
                    f.Tick++;
                    float radio = RadioDe(f.Tick);
                    if (radio >= maximo) { _vivos.RemoveAt(i); continue; }
                    if (!f.Pasada && f.Tick >= 0 && radio >= Vector2.Distance(aqui, f.Centro))
                    {
                        f.Pasada = true;
                        // EL IMPACTO: la onda alcanza a este jugador donde esté
                        Pantalla.Sacudir(5f + 3f * f.Escala, 0.55f, "Sellado-grito-llega-" + f.Fase);
                        Pantalla.Flash(Tintes[f.Fase], 0.22f, 0.25f + 0.25f * f.Escala);
                        Pantalla.Vineta(0.3f + 0.2f * f.Escala, 0.9f);
                        // Solo el frente principal trae el rugido a todo volumen
                        if (f.Escala >= 1f)
                            Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle("AethonMod/Content/Sounds/Sellado_Rugido")
                            {
                                Volume = 1f, MaxInstances = 1, Pitch = 0.25f - 0.15f * (f.Fase - 1),
                            });
                    }
                    _vivos[i] = f;
                }
            }
            catch (Exception ex) { RegistroSistema.Fallo("GritoDeFase.Llegada", ex); }
        }

        public override void PostDrawTiles()
        {
            if (Main.netMode == NetmodeID.Server || Main.dedServ || Main.gameMenu || _roto) return;
            if (_vivos.Count == 0 && _rayosTick < 0) return;
            try
            {
                SpriteBatch batch = Main.spriteBatch;
                batch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None,
                    Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
                Vector2 pantalla = Main.screenPosition;
                Texture2D pixel = Terraria.GameContent.TextureAssets.MagicPixel.Value;

                // LOS RAYOS que salen del dios en el primer medio segundo
                if (_rayosTick >= 0 && _rayosTick <= 24)
                {
                    int n = 4 + 3 * _rayosFase;
                    for (int i = 0; i < n; i++)
                    {
                        var dado = new UnifiedRandom(_rayosTick / 3 * 7919 + i * 131 + _rayosFase * 17);
                        double angulo = dado.NextDouble() * Math.PI * 2.0;
                        float distancia = 320f + (float)dado.NextDouble() * 440f;
                        Vector2 fin = _epicentro + Vector2.UnitX.RotatedBy(angulo) * distancia;
                        LibreriaDeTormentas.Bolt(batch, _epicentro - pantalla, fin - pantalla, i * 131 + _rayosFase,
                            _rayosTick / 2, 5f + 2f * _rayosFase, Tintes[_rayosFase], Color.White, 0.8f, 6, 30f);
                    }
                }

                // LAS ONDAS: anillos en el mundo, uno por frente vivo
                Vector2 centroPantalla = new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
                float mediaDiagonal = (float)Math.Sqrt(centroPantalla.X * centroPantalla.X + centroPantalla.Y * centroPantalla.Y) + 80f;
                float maximo = RadioMaximo();
                for (int k = 0; k < _vivos.Count; k++)
                {
                    Frente f = _vivos[k];
                    if (f.Tick < 0) continue;
                    float radio = RadioDe(f.Tick);
                    if (radio < 8f) continue;
                    Color tinte = Tintes[f.Fase];
                    float fuerza = f.Escala * MathHelper.Clamp(1f - radio / maximo, 0.06f, 1f);
                    // El frente completo mientras cabe en pantalla; después, solo el arco que se ve
                    // (la pantalla es un círculo de radio «mediaDiagonal» alrededor de su centro)
                    Vector2 relativo = f.Centro - pantalla - centroPantalla;
                    double distancia = relativo.Length();
                    double a0, a1;
                    if (distancia < 1.0 || distancia + radio <= mediaDiagonal)
                    {
                        a0 = 0.0; a1 = Math.PI * 2.0;   // el anillo entero cabe a la vista
                    }
                    else
                    {
                        double rumbo = Math.Atan2(relativo.Y, relativo.X);
                        double coseno = (distancia * distancia + (double)radio * radio - (double)mediaDiagonal * mediaDiagonal)
                            / (2.0 * distancia * radio);
                        double medio = Math.Acos(MathHelper.Clamp((float)coseno, -1f, 1f));
                        if (medio < 0.02) continue;   // la pantalla quedó dentro del anillo: ya no se ve
                        a0 = rumbo - medio - 0.05; a1 = rumbo + medio + 0.05;
                    }
                    int tramos = (int)MathHelper.Clamp((float)((a1 - a0) * radio / 36.0), 6f, 420f);
                    float grosor = 9f * f.Escala + 3f;
                    for (int i = 0; i < tramos; i++)
                    {
                        double t0 = a0 + (a1 - a0) * i / tramos, t1 = a0 + (a1 - a0) * (i + 1) / tramos;
                        Vector2 p0 = f.Centro + radio * new Vector2((float)Math.Cos(t0), (float)Math.Sin(t0)) - pantalla;
                        Vector2 p1 = f.Centro + radio * new Vector2((float)Math.Cos(t1), (float)Math.Sin(t1)) - pantalla;
                        Vector2 mitad = (p0 + p1) * 0.5f;
                        Vector2 eje = p1 - p0;
                        float largo = eje.Length();
                        if (largo < 0.5f) continue;
                        float giro = (float)Math.Atan2(eje.Y, eje.X);
                        Color nucleo = tinte * fuerza;
                        Color halo = tinte * (fuerza * 0.28f);
                        batch.Draw(pixel, mitad, null, halo, giro, new Vector2(0.5f, 0.5f), new Vector2(largo * 1.08f, grosor * 4.2f), SpriteEffects.None, 0f);
                        batch.Draw(pixel, mitad, null, nucleo, giro, new Vector2(0.5f, 0.5f), new Vector2(largo * 1.08f, grosor), SpriteEffects.None, 0f);
                        // EL RASTRO: dos hilos finos por detrás del frente
                        batch.Draw(pixel, mitad + new Vector2(-(float)Math.Sin(giro), (float)Math.Cos(giro)) * grosor * 2.6f, null,
                            tinte * (fuerza * 0.35f), giro, new Vector2(0.5f, 0.5f), new Vector2(largo * 1.08f, 1.6f), SpriteEffects.None, 0f);
                        batch.Draw(pixel, mitad - new Vector2(-(float)Math.Sin(giro), (float)Math.Cos(giro)) * grosor * 2.6f, null,
                            tinte * (fuerza * 0.35f), giro, new Vector2(0.5f, 0.5f), new Vector2(largo * 1.08f, 1.6f), SpriteEffects.None, 0f);
                    }
                }
                batch.End();
            }
            catch (Exception ex)
            {
                _roto = true;
                RegistroSistema.Fallo("GritoDeFase.Dibujo", ex);
            }
        }
    }
}
