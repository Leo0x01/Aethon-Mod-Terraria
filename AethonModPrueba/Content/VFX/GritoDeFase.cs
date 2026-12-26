using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.VFX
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
    ///
    /// v6.249 — DOS CARTAS MÁS. «Ese destello no es por código, usa texturas
    /// rectangulares alargadas que se ve horrible; una regla de la casa es
    /// no usar texturas cuadradas raras, siempre código»: las ondas ya no
    /// son píxeles estirados; son UNA BANDA de triángulos por frente, con el
    /// degradado pintado vértice a vértice y sin textura (DibujarLaOnda).
    /// Y «el temblor de la pantalla con la pelea del jefe quítalo; el temblor
    /// solo debe estar en cada cambio de fase, y debe ser un temblor rápido
    /// y corto»: este sistema instala en Pantalla el filtro que deja temblar
    /// SOLO al grito (Pantalla.SacudirRapida, 0,22 s), y la onda ya no
    /// sacude la pantalla cuando alcanza al jugador.
    /// </summary>
    public class GritoDeFase : ModSystem
    {
        /// <summary>Píxeles por tick que corre cada frente (12 000 px por segundo).</summary>
        public const float VELOCIDAD = 200f;

        /// <summary>v6.249 — EL ÚNICO TEMBLOR DE LA PELEA: cuánto dura, en
        /// segundos (corto), con cuánta fuerza y con qué rapidez (veces las
        /// frecuencias de la casa: rápido).</summary>
        public const float DuracionDelTemblor = 0.22f, FuerzaDelTemblor = 7.5f, RapidezDelTemblor = 2f;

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

        /// <summary>v6.249 — LA REGLA DEL TEMBLOR DE LA PELEA: mientras el
        /// dios está en el mundo, la pantalla solo tiembla con el grito.</summary>
        public override void OnModLoad()
        {
            Pantalla.FiltroDeSacudida = global::AethonModPrueba.Content.NPCs.AethonSellado.DejaTemblar;
        }

        public override void OnModUnload()
        {
            Pantalla.FiltroDeSacudida = null;
            _efectoDeLaOnda?.Dispose();
            _efectoDeLaOnda = null;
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
                // v6.249 — EL ÚNICO TEMBLOR DE LA PELEA: rápido (el doble de
                // frecuencia) y corto (0,22 s), y solo aquí, en el cambio de fase.
                Pantalla.SacudirRapida(FuerzaDelTemblor, DuracionDelTemblor, RapidezDelTemblor,
                    global::AethonModPrueba.Content.NPCs.AethonSellado.TemblorDeFase);
                Pantalla.Vineta(0.5f + 0.15f * fase, 1.6f + 0.3f * fase);
                Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle("AethonModPrueba/Content/Sounds/Sellado_Rugido")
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
                        // (v6.249: destello y viñeta, pero NINGÚN temblor — el
                        // único de la pelea es el del cambio de fase)
                        Pantalla.Flash(Tintes[f.Fase], 0.22f, 0.25f + 0.25f * f.Escala);
                        Pantalla.Vineta(0.3f + 0.2f * f.Escala, 0.9f);
                        // Solo el frente principal trae el rugido a todo volumen
                        if (f.Escala >= 1f)
                            Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle("AethonModPrueba/Content/Sounds/Sellado_Rugido")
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

                batch.End();

                // LAS ONDAS: una banda de luz por frente vivo, pintada por
                // vértices (solo código: ni píxeles estirados ni texturas)
                GraphicsDevice gd = Main.graphics.GraphicsDevice;
                gd.BlendState = BlendState.Additive;
                gd.DepthStencilState = DepthStencilState.None;
                gd.RasterizerState = RasterizerState.CullNone;
                if (_efectoDeLaOnda == null || _efectoDeLaOnda.IsDisposed)
                    _efectoDeLaOnda = new BasicEffect(gd)
                    {
                        LightingEnabled = false,
                        VertexColorEnabled = true,
                        TextureEnabled = false,
                    };
                // La misma matriz con la que el plasma de los haces llega a pantalla
                _efectoDeLaOnda.World = Efectos.Conducto.TransformacionAlPantalla;
                _efectoDeLaOnda.View = Matrix.Identity;
                _efectoDeLaOnda.Projection = Matrix.Identity;
                foreach (EffectPass pase in _efectoDeLaOnda.CurrentTechnique.Passes) pase.Apply();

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
                    DibujarLaOnda(gd, f.Centro, radio, a0, a1, 9f * f.Escala + 3f, tinte, fuerza, pantalla);
                }
                gd.BlendState = BlendState.AlphaBlend;
            }
            catch (Exception ex)
            {
                _roto = true;
                RegistroSistema.Fallo("GritoDeFase.Dibujo", ex);
            }
        }

        // ── v6.249 — LA ONDA DE LUZ, SOLO CÓDIGO ──────────────────────────
        //  Hasta la v6.248 cada tramo del anillo era UN PÍXEL ESTIRADO cuatro
        //  veces (halo, núcleo y dos hilos): cuatro rectángulos duros, con
        //  esquinas. Ahora cada frente es UNA BANDA de triángulos con color
        //  por vértice y SIN textura: trece estaciones de perfil a lo ancho —
        //  dos hilos finos por fuera, un halo ancho y suave y una campana en
        //  el centro — y un fundido a cero en los dos extremos del arco. El
        //  degradado lo interpola la tarjeta entre vértice y vértice.
        private const int EstacionesDeLaOnda = 13;
        private const int TramosDeLaOnda = 420;

        /// <summary>El perfil de la onda, por parejas (desplazamiento radial
        /// en veces el grosor · fuerza): hilo · halo · campana · halo · hilo.</summary>
        private static readonly float[] PerfilDeLaOnda =
        {
            -2.90f, 0f,   -2.60f, 0.35f,   -2.30f, 0f,   -2.10f, 0f,
            -1.05f, 0.14f,   -0.50f, 0.55f,   0f, 1f,   0.50f, 0.55f,   1.05f, 0.14f,
            2.10f, 0f,   2.30f, 0f,   2.60f, 0.35f,   2.90f, 0f,
        };

        /// <summary>Los vértices del frente mayor (420 tramos × 13 estaciones × 2 filas), reservados una vez.</summary>
        private static readonly VertexPositionColor[] _verticesDeLaOnda =
            new VertexPositionColor[TramosDeLaOnda * EstacionesDeLaOnda * 2];

        private static BasicEffect _efectoDeLaOnda;

        /// <summary>Cuántos vértices usa un arco de tantos tramos (para el arnés).</summary>
        public static int VerticesDeLaOnda(int tramos) => TramosEntreSeisYElTope(tramos) * EstacionesDeLaOnda * 2;

        /// <summary>Cuántos triángulos dibuja un arco de tantos tramos (para el arnés).</summary>
        public static int TriangulosDeLaOnda(int tramos) => TramosEntreSeisYElTope(tramos) * EstacionesDeLaOnda * 2 - 2;

        /// <summary>De cuántos tramos se compone un arco de tanto radianes a ese radio
        /// (uno cada 36 px de cuerda, entre 6 y 420), para el arnés.</summary>
        public static int TramosDelArco(double radianes, float radio)
            => TramosEntreSeisYElTope((int)(radianes * radio / 36.0));

        private static int TramosEntreSeisYElTope(int tramos)
            => tramos < 6 ? 6 : tramos > TramosDeLaOnda ? TramosDeLaOnda : tramos;

        /// <summary>La fuerza del perfil en una estación (0 a 12), para el arnés.</summary>
        public static float FuerzaDelPerfil(int estacion) => PerfilDeLaOnda[estacion * 2 + 1];

        /// <summary>El desplazamiento radial de una estación (0 a 12), en veces el grosor, para el arnés.</summary>
        public static float DesplazamientoDelPerfil(int estacion) => PerfilDeLaOnda[estacion * 2];

        /// <summary>El color de un vértice: el tinte por su fuerza, con el alfa entero
        /// (el alfa escala dos veces en la mezcla aditiva: el degradado va en el color).</summary>
        public static Color ColorDeLaOnda(Color tinte, float fuerza)
        {
            float f = MathHelper.Clamp(fuerza, 0f, 1f);
            return new Color((int)(tinte.R * f), (int)(tinte.G * f), (int)(tinte.B * f), 255);
        }

        /// <summary>
        /// UN FRENTE: la banda de triángulos del arco [a0, a1] a distancia
        /// <paramref name="radio"/> del centro. Cada tramo aporta sus dos filas
        /// (la de su ángulo y la del siguiente) ENTRELAZADAS estación a
        /// estación, y el sentido de recorrido se alterna de tramo en tramo
        /// (de fuera a dentro y de dentro a fuera) para que la tira sea
        /// continua sin cortes. En los dos extremos del arco el color se funde
        /// a cero en dos tramos, para que un arco recortado no termine en un
        /// corte; el anillo entero no se funde y cierra sobre sí mismo.
        /// </summary>
        private static void DibujarLaOnda(GraphicsDevice gd, Vector2 centro, float radio, double a0, double a1,
            float grosor, Color tinte, float fuerza, Vector2 pantalla)
        {
            bool entera = a1 - a0 >= Math.PI * 2.0 - 0.0001;
            int tramos = entera ? TramosDeLaOnda : TramosDelArco(a1 - a0, radio);
            double paso = (a1 - a0) / tramos;
            int v = 0;
            for (int i = 0; i < tramos; i++)
            {
                // El fundido de los extremos: dos tramos a cada lado del arco recortado.
                float puntaA = entera ? 1f : MathHelper.Clamp(Math.Min(i, tramos - i) / 2f, 0f, 1f);
                float puntaB = entera ? 1f : MathHelper.Clamp(Math.Min(i + 1, tramos - i - 1) / 2f, 0f, 1f);
                Vector2 dirA = DirDelArco(a0 + paso * i);
                Vector2 dirB = DirDelArco(a0 + paso * (i + 1));
                bool alReves = (i & 1) == 1;
                for (int c = 0; c < EstacionesDeLaOnda; c++)
                {
                    int k = alReves ? EstacionesDeLaOnda - 1 - c : c;
                    _verticesDeLaOnda[v++] = VerticeDeLaOnda(centro, dirA, radio, k, puntaA, grosor, tinte, fuerza, pantalla);
                    _verticesDeLaOnda[v++] = VerticeDeLaOnda(centro, dirB, radio, k, puntaB, grosor, tinte, fuerza, pantalla);
                }
            }
            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, _verticesDeLaOnda, 0, v - 2);
        }

        private static Vector2 DirDelArco(double angulo)
            => new Vector2((float)Math.Cos(angulo), (float)Math.Sin(angulo));

        private static VertexPositionColor VerticeDeLaOnda(Vector2 centro, Vector2 dir, float radio, int estacion,
            float punta, float grosor, Color tinte, float fuerza, Vector2 pantalla)
        {
            Vector2 pos = centro + dir * (radio + PerfilDeLaOnda[estacion * 2] * grosor) - pantalla;
            return new VertexPositionColor(new Vector3(pos, 0f), ColorDeLaOnda(tinte, PerfilDeLaOnda[estacion * 2 + 1] * fuerza * punta));
        }
    }
}
