using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using ReLogic.Content;
using Figuras = AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// AroDelUniverso — v6.237 — EL LÍMITE CIRCULAR DEL ATAQUE DEFINITIVO
    /// de Aethon Sellado y el velo que oscurece el mundo por fuera.
    ///
    /// LA LETRA: «mejor usar el mismo sistema que usa El Muro de Carne en
    /// [el mod estudiado], pero con el shader de universo que tenemos» y
    /// «es esta onda de bruma densa la que creara los limites circulares».
    /// Hasta la v6.236 el límite era un rectángulo de cuatro muros que
    /// ocupaba el 84 % de la mitad de la pantalla: el jugador lo tenía
    /// siempre encima y se leía pequeño. La técnica rehecha desde cero
    /// (nada del código ajeno: solo la idea): UN anillo en el espacio de la
    /// pantalla, centrado en el ancla del definitivo, de radio
    /// AethonSellado.RADIO_DEL_ARO (2000 px) y de banda fina (±64 px). La
    /// pantalla entera cabe en su agujero: solo quien se aleja del jefe
    /// llega a verlo, y entonces lo tiene delante de las narices.
    ///
    /// CUATRO PASADAS con la misma geometría (triángulos sueltos dibujados
    /// directo en la tarjeta — la técnica de las caras de las figuras):
    ///   1. LA NOCHE (mezcla multiplicativa): la banda baja el mundo a su
    ///      tinte violeta oscuro, fundida en sus dos bordes;
    ///   2. LA LUZ DEL ESPACIO (aditivo): la misma textura de espacio de las
    ///      caras del cubo, quieta en el mundo (la deriva de siempre), para
    ///      que las estrellas del límite no «naden» al moverse la cámara;
    ///   3. LAS ESTRELLAS (aditivo), derivando 1,8 veces más rápido;
    ///   4. LOS BORDES DORADOS (aditivo, sin textura): dos filas de luz en
    ///      los hombros de la banda — arden más mientras alguien anda fuera.
    ///
    /// POR QUÉ TODO VA POR EL COLOR DE LOS VÉRTICES Y NADA POR SU ALFA: el
    /// efecto básico de la tarjeta no entrega a fiable el alfa de cada
    /// vértice (esta versión de la biblioteca gráfica no tiene el
    /// interruptor que lo enciende). Los fundidos viven donde funcionan
    /// siempre: en el BRILLO del color de cada vértice (las pasadas
    /// aditivas) y en una MEZCLA MULTIPLICATIVA (la noche y el velo: el
    /// mundo de debajo queda a la sombra, no tapado).
    ///
    /// EL VELO (DibujarElVelo, sobre las baldosas y debajo de las
    /// entidades): fuera del círculo el mundo baja a la tinta oscura de la
    /// casa, con un degradado que nace en el eje del aro y llega a su tinte
    /// pleno 240 px más allá.
    ///
    /// LA LEY que sujeta al jugador NO vive aquí: es
    /// JugadorPresoDelDefinitivo (ModPlayer). Este pintor solo muestra.
    ///
    /// CONTRATO DE LOTE: cada entrada cierra el lote que encuentre abierto
    /// y sale con el lote CERRADO — el llamador reabre el suyo.
    /// </summary>
    public static class AroDelUniverso
    {
        /// <summary>Los lados del anillo (160: un segmento mide 78 px de
        /// cuerda en el radio pleno — el ojo no ve los quiebres).</summary>
        internal const int SegmentosDelAro = 160;

        /// <summary>El semiancho de la banda del aro (de R − 64 a R + 64):
        /// unos 26 px plenos y unos 50 px de fundido a cada lado.</summary>
        internal const float SemianchoDelAro = 64f;

        /// <summary>El resuello del aro: su radio late ±3 px.</summary>
        internal const float ResuelloDelAro = 3f;

        /// <summary>Las ocho estaciones de la banda, como fracción de su
        /// ancho (0 = borde de adentro, 1 = borde de afuera) y el perfil de
        /// su luz en cada una (pleno en el eje, nada en los bordes).</summary>
        private static readonly float[] Estaciones = { 0f, 0.15f, 0.30f, 0.40f, 0.60f, 0.70f, 0.85f, 1f };
        private static readonly float[] Perfil = { 0f, 0.15f, 0.75f, 1f, 1f, 0.75f, 0.15f, 0f };

        /// <summary>Las estaciones de los dos bordes dorados (los hombros de
        /// la banda, al 30 % y al 70 % de su ancho).</summary>
        private const int HombroDeAdentro = 2, HombroDeAfuera = 5;

        /// <summary>LA NOCHE de la banda: a cuánto baja el mundo en su eje
        /// (una mezcla multiplicativa: violeta muy oscuro, con más azul).</summary>
        internal static readonly Color NocheDelAro = new Color(0.30f, 0.22f, 0.46f, 1f);

        /// <summary>El tinte del velo lejos del aro (mezcla multiplicativa)
        /// y el ancho del degradado que nace en el eje del aro.</summary>
        internal static readonly Color TintaDelVelo = new Color(0.36f, 0.28f, 0.50f, 1f);
        internal const float GradienteDelVelo = 240f;

        /// <summary>La luz de las estrellas (su textura es clara: sin este
        /// freno taparía al jefe) y la de los bordes dorados.</summary>
        private const float LuzDeLasEstrellas = 0.55f;
        private const float LuzDelEspacio = 0.9f;
        private static readonly Color OroDelAro = new Color(255, 226, 150);

        private const int SegmentosDelVelo = 128;

        private const string TexturaDelEspacio = "AethonModPrueba/Content/Projectiles/Libreria/EspacioDeLasFiguras";
        private const string TexturaDeLasEstrellas = "AethonModPrueba/Content/Projectiles/Libreria/EstrellasDeLasFiguras";

        /// <summary>LA MEZCLA MULTIPLICATIVA: lo dibujado multiplica lo que
        /// ya estaba (blanco no cambia nada; un tinte oscuro lo apaga).</summary>
        private static readonly BlendState Multiplicar = new BlendState
        {
            ColorSourceBlend = Blend.DestinationColor,
            ColorDestinationBlend = Blend.Zero,
            AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.One,
        };

        private static BasicEffect _efecto;
        private static Texture2D _espacio, _estrellas;
        private static int _intentos;

        private static VertexPositionColorTexture[] _verticesDelAro;
        private static short[] _indicesDelAro;
        private static VertexPositionColorTexture[] _verticesDelVelo;
        private static short[] _indicesDelVelo;

        /// <summary>La fuerza de la banda (0..1) en la fracción
        /// <paramref name="u"/> de su ancho: interpolación lineal entre las
        /// estaciones (la curva que dibujan los vértices).</summary>
        internal static float PerfilDeLaBanda(float u)
        {
            for (int k = 0; k < Estaciones.Length - 1; k++)
            {
                if (u <= Estaciones[k + 1])
                    return MathHelper.Lerp(Perfil[k], Perfil[k + 1],
                        Utils.GetLerpValue(Estaciones[k], Estaciones[k + 1], u, true));
            }
            return Perfil[Perfil.Length - 1];
        }

        /// <summary>El tinte multiplicativo de una fuerza dada (0: blanco,
        /// 1: el tinte pleno).</summary>
        private static Color TinteDe(Color tinte, float fuerza)
        {
            float f = MathHelper.Clamp(fuerza, 0f, 1f);
            return new Color(
                (byte)(255f * MathHelper.Lerp(1f, tinte.R / 255f, f)),
                (byte)(255f * MathHelper.Lerp(1f, tinte.G / 255f, f)),
                (byte)(255f * MathHelper.Lerp(1f, tinte.B / 255f, f)), 255);
        }

        /// <summary>Suelta el shader compilado y las texturas (al descargar el
        /// mod: un BasicEffect guarda un shader de la tarjeta).</summary>
        public static void Unload()
        {
            try { _efecto?.Dispose(); }
            catch (Exception ex) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AroDelUniverso.Unload", ex); }
            _efecto = null;
            _espacio = null;
            _estrellas = null;
            _intentos = 0;
            _verticesDelAro = null;
            _indicesDelAro = null;
            _verticesDelVelo = null;
            _indicesDelVelo = null;
        }

        private static bool Cargar(GraphicsDevice gd)
        {
            if (_efecto == null || _efecto.IsDisposed)
                _efecto = new BasicEffect(gd)
                {
                    LightingEnabled = false,
                    VertexColorEnabled = true,
                    TextureEnabled = true,
                };
            bool vivas = _espacio != null && _estrellas != null
                && !_espacio.IsDisposed && !_estrellas.IsDisposed;
            if (vivas || _intentos >= 3) return vivas;
            _intentos++;
            try
            {
                _espacio = ModContent.Request<Texture2D>(TexturaDelEspacio, AssetRequestMode.ImmediateLoad).Value;
                _estrellas = ModContent.Request<Texture2D>(TexturaDeLasEstrellas, AssetRequestMode.ImmediateLoad).Value;
            }
            catch (Exception ex)
            {
                _espacio = null;
                _estrellas = null;
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AroDelUniverso.Texturas", ex);
            }
            return _espacio != null && _estrellas != null;
        }

        /// <summary>La mitad de lo que la ventana enseña del mundo, con el
        /// zoom (con zoom de 0,75 la pantalla muestra 1,33 veces más mundo).</summary>
        private static Vector2 MitadVisible()
        {
            float zoom = MathF.Max(0.5f, Main.GameViewMatrix.Zoom.X);
            return new Vector2(Main.screenWidth, Main.screenHeight) / (2f * zoom);
        }

        /// <summary>La distancia del punto a la ventana visible (0 si está
        /// dentro) y la distancia hasta su esquina más lejana.</summary>
        private static void DistanciasALaVentana(Vector2 punto, out float cerca, out float lejos)
        {
            Vector2 mitad = MitadVisible();
            Vector2 centro = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
            float dx = MathF.Abs(punto.X - centro.X), dy = MathF.Abs(punto.Y - centro.Y);
            cerca = new Vector2(MathF.Max(0f, dx - mitad.X), MathF.Max(0f, dy - mitad.Y)).Length();
            lejos = new Vector2(dx + mitad.X, dy + mitad.Y).Length();
        }

        /// <summary>Viste el efecto con la vista de este frame y la textura
        /// dada (null = solo el color de los vértices).</summary>
        private static void VestirElEfecto(GraphicsDevice gd, Texture2D textura)
        {
            _efecto.TextureEnabled = textura != null;
            _efecto.Texture = textura;
            _efecto.World = Main.GameViewMatrix.TransformationMatrix;
            _efecto.View = Matrix.Identity;
            _efecto.Projection = Matrix.CreateOrthographicOffCenter(
                0f, Main.screenWidth, Main.screenHeight, 0f, 0f, -1f);
            if (textura != null) gd.Textures[0] = textura;
        }

        /// <summary>Una pasada: la mezcla dada, el efecto aplicado y los
        /// triángulos del aro (o del velo).</summary>
        private static void Pintar(GraphicsDevice gd, BlendState mezcla,
            VertexPositionColorTexture[] vertices, short[] indices)
        {
            gd.BlendState = mezcla;
            foreach (EffectPass pase in _efecto.CurrentTechnique.Passes) pase.Apply();
            gd.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, 0,
                vertices.Length, indices, 0, indices.Length / 3);
        }

        /// <summary>
        /// DIBUJA EL ARO. <paramref name="anclaMundo"/> es el centro (el
        /// ancla del definitivo), <paramref name="alfa"/> su presencia
        /// (nace fundido y muere fundido), <paramref name="tiempo"/> el reloj
        /// del resuello y <paramref name="ardor"/> cuánto arden sus bordes
        /// (0: el aro está en calma; 1: alguien anda fuera y lo toca).
        /// </summary>
        public static void DibujarElAro(Vector2 anclaMundo, float radio, float alfa, float tiempo, float ardor)
        {
            if (Main.dedServ || alfa <= 0.004f) return;
            GraphicsDevice gd = Main.graphics?.GraphicsDevice;
            if (gd == null) return;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                if (!Cargar(gd)) return;
                DistanciasALaVentana(anclaMundo, out float cerca, out _);
                if (cerca > radio + SemianchoDelAro + ResuelloDelAro + 8f) return;

                PrepararElAro();
                float r = radio + MathF.Sin(tiempo * 1.3f) * ResuelloDelAro;
                float ancho = SemianchoDelAro * 2f;
                Vector2 centro = anclaMundo - Main.screenPosition;
                Vector2 deriva = anclaMundo / Figuras.GeometriaDelCuboSolar.RecorridoDeLaDeriva;

                // LA GEOMETRÍA DEL FRAME: cada segmento, ocho estaciones a lo
                // ancho de la banda
                for (int s = 0; s <= SegmentosDelAro; s++)
                {
                    float ang = s * MathF.Tau / SegmentosDelAro;
                    Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                    for (int k = 0; k < Estaciones.Length; k++)
                        _verticesDelAro[s * Estaciones.Length + k].Position =
                            new Vector3(centro + dir * (r + (Estaciones[k] - 0.5f) * ancho), 0f);
                }

                gd.DepthStencilState = DepthStencilState.None;
                gd.RasterizerState = RasterizerState.CullNone;
                gd.SamplerStates[0] = SamplerState.LinearWrap;

                // 1. LA NOCHE: la banda baja el mundo a su tinte violeta,
                //    fundida en sus bordes (mezcla multiplicativa)
                VestirElEfecto(gd, null);
                for (int v = 0; v < _verticesDelAro.Length; v++)
                    _verticesDelAro[v] = new VertexPositionColorTexture(_verticesDelAro[v].Position,
                        TinteDe(NocheDelAro, Perfil[v % Estaciones.Length] * alfa), Vector2.Zero);
                Pintar(gd, Multiplicar, _verticesDelAro, _indicesDelAro);

                // 2. LA LUZ DEL ESPACIO: quieta en el mundo (la misma ventana
                //    de las caras del cubo), despierta hacia el eje
                VestirLosVertices(gd, _espacio, centro, deriva, Figuras.GeometriaDelCuboSolar.LadoDelEspacio,
                    Color.White, k => alfa * LuzDelEspacio * Perfil[k]);
                Pintar(gd, BlendState.Additive, _verticesDelAro, _indicesDelAro);

                // 3. LAS ESTRELLAS: derivando más rápido
                VestirLosVertices(gd, _estrellas, centro, deriva * 1.8f, Figuras.GeometriaDelCuboSolar.LadoDeLasEstrellas,
                    Color.White, k => alfa * LuzDeLasEstrellas * Perfil[k]);
                Pintar(gd, BlendState.Additive, _verticesDelAro, _indicesDelAro);

                // 4. LOS BORDES DORADOS: dos filas de luz en los hombros de la
                //    banda — arden mientras alguien anda fuera
                float brasa = alfa * (0.55f + 0.35f * MathHelper.Clamp(ardor, 0f, 1f));
                VestirLosVertices(gd, null, centro, deriva, 1f, OroDelAro,
                    k => k == HombroDeAdentro || k == HombroDeAfuera ? brasa : 0f);
                Pintar(gd, BlendState.Additive, _verticesDelAro, _indicesDelAro);
            }
            catch (Exception ex)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AroDelUniverso.Aro", ex);
            }
            finally
            {
                // nunca se dejan cambiados los estados de la tarjeta
                gd.SamplerStates[0] = SamplerState.LinearClamp;
                gd.BlendState = BlendState.AlphaBlend;
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        /// <summary>
        /// DIBUJA EL VELO: el mundo de FUERA del círculo baja a la tinta
        /// oscura de la casa (degradado que nace en el eje del aro y llega a
        /// su tinte pleno 240 px más allá). <paramref name="presencia"/> es
        /// la fuerza del velo (0: nada; 1: entero).
        /// </summary>
        public static void DibujarElVelo(Vector2 anclaMundo, float radio, float presencia)
        {
            if (Main.dedServ || presencia <= 0.004f) return;
            GraphicsDevice gd = Main.graphics?.GraphicsDevice;
            if (gd == null) return;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                if (!Cargar(gd)) return;
                DistanciasALaVentana(anclaMundo, out _, out float lejos);
                if (lejos < radio - 2f) return; // la pantalla entera cabe en el agujero

                PrepararElVelo();
                Vector2 centro = anclaMundo - Main.screenPosition;
                float pleno = radio + GradienteDelVelo;
                Color plenoDelVelo = TinteDe(TintaDelVelo, presencia);
                for (int s = 0; s <= SegmentosDelVelo; s++)
                {
                    float ang = s * MathF.Tau / SegmentosDelVelo;
                    Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                    int v = s * 3;
                    _verticesDelVelo[v] = new VertexPositionColorTexture(new Vector3(centro + dir * radio, 0f), Color.White, Vector2.Zero);
                    _verticesDelVelo[v + 1] = new VertexPositionColorTexture(new Vector3(centro + dir * pleno, 0f), plenoDelVelo, Vector2.Zero);
                    _verticesDelVelo[v + 2] = new VertexPositionColorTexture(new Vector3(centro + dir * (pleno + 20000f), 0f), plenoDelVelo, Vector2.Zero);
                }

                gd.DepthStencilState = DepthStencilState.None;
                gd.RasterizerState = RasterizerState.CullNone;
                VestirElEfecto(gd, null);
                Pintar(gd, Multiplicar, _verticesDelVelo, _indicesDelVelo);
            }
            catch (Exception ex)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AroDelUniverso.Velo", ex);
            }
            finally
            {
                gd.BlendState = BlendState.AlphaBlend;
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        /// <summary>La ropa de una pasada: el efecto vestido con la textura (o
        /// sin ella) y, en cada vértice, el color (el brillo de su estación,
        /// ya sin alfa: aditivo) y la UV de la ventana quieta en el mundo.</summary>
        private static void VestirLosVertices(GraphicsDevice gd, Texture2D textura, Vector2 centro, Vector2 deriva,
            float lado, Color tinte, Func<int, float> luz)
        {
            VestirElEfecto(gd, textura);
            for (int v = 0; v < _verticesDelAro.Length; v++)
            {
                float l = MathHelper.Clamp(luz(v % Estaciones.Length), 0f, 1f);
                Color color = new Color((byte)(tinte.R * l), (byte)(tinte.G * l), (byte)(tinte.B * l), 255);
                Vector2 pantalla = new Vector2(_verticesDelAro[v].Position.X, _verticesDelAro[v].Position.Y);
                Vector2 uv = textura == null ? Vector2.Zero
                    : Figuras.GeometriaDelCuboSolar.UvDeVentana(pantalla, centro, deriva, lado);
                _verticesDelAro[v] = new VertexPositionColorTexture(_verticesDelAro[v].Position, color, uv);
            }
        }

        private static void PrepararElAro()
        {
            int estaciones = Estaciones.Length;
            int lados = SegmentosDelAro + 1;
            if (_verticesDelAro != null && _verticesDelAro.Length == lados * estaciones) return;
            _verticesDelAro = new VertexPositionColorTexture[lados * estaciones];
            _indicesDelAro = new short[SegmentosDelAro * (estaciones - 1) * 6];
            IndicesDelAnillo(_indicesDelAro, SegmentosDelAro, estaciones);
        }

        private static void PrepararElVelo()
        {
            int lados = SegmentosDelVelo + 1;
            if (_verticesDelVelo != null && _verticesDelVelo.Length == lados * 3) return;
            _verticesDelVelo = new VertexPositionColorTexture[lados * 3];
            _indicesDelVelo = new short[SegmentosDelVelo * 2 * 6];
            IndicesDelAnillo(_indicesDelVelo, SegmentosDelVelo, 3);
        }

        /// <summary>Los triángulos de un anillo cerrado de <paramref name="lados"/>
        /// segmentos y <paramref name="estaciones"/> estaciones radiales: por
        /// cada segmento y cada franja, dos triángulos (v·v+1·w y v+1·w+1·w).</summary>
        private static void IndicesDelAnillo(short[] indices, int lados, int estaciones)
        {
            for (int s = 0; s < lados; s++)
                for (int k = 0; k < estaciones - 1; k++)
                {
                    int o = (s * (estaciones - 1) + k) * 6, v = s * estaciones + k, w = v + estaciones;
                    indices[o] = (short)v;
                    indices[o + 1] = (short)(v + 1);
                    indices[o + 2] = (short)w;
                    indices[o + 3] = (short)(v + 1);
                    indices[o + 4] = (short)(w + 1);
                    indices[o + 5] = (short)w;
                }
        }
    }
}
