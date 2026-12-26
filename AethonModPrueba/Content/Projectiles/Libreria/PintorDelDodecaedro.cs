using System;
using System.Globalization;
using System.Text;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.VFX;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace AethonModPrueba.Content.Projectiles.Libreria
{
    /// <summary>
    /// TexturasDelDodecaedro — las texturas que pinta el Dodecaedro Solar. Las
    /// pide el proyectil una sola vez y desde entonces viven aquí: pedir un
    /// recurso a cada fotograma es lo que encarece un dibujo.
    /// </summary>
    public struct TexturasDelDodecaedro
    {
        /// <summary>La nebulosa cálida que se ve por las ventanas (el fondo, con paralaje lento).</summary>
        public Texture2D Espacio;

        /// <summary>El campo de estrellas (paralaje al doble que la nebulosa).</summary>
        public Texture2D Estrellas;

        /// <summary>El filete pentagonal que encuadra cada ventana.</summary>
        public Texture2D Arista;

        /// <summary>El píxel plano de la casa para las líneas de 1 px de la vía 2D.</summary>
        public Texture2D Pixel;

        /// <summary>
        /// La textura número «indice» de la lista de órdenes (0 espacio,
        /// 1 estrellas, 2 arista). El sol rúnico del mod y sus dos anillos
        /// no van por la malla: los pinta el mod.
        /// </summary>
        public Texture2D Texture(int indice)
        {
            return indice switch
            {
                0 => Espacio,
                1 => Estrellas,
                _ => Arista,
            };
        }

        /// <summary>¿Están cargadas y vivas las texturas de la malla y su píxel?</summary>
        public bool Completas()
        {
            return Espacio != null && Estrellas != null && Arista != null
                && !Espacio.IsDisposed && !Estrellas.IsDisposed && !Arista.IsDisposed;
        }
    }

    /// <summary>
    /// PintorDelDodecaedro — LA PINTURA del Dodecaedro Solar. La escena la
    /// calcula GeometriaDelDodecaedro (las doce ventanas, la esfera del sol y
    /// el orden de atrás hacia delante); aquí solo se lleva al dispositivo
    /// gráfico.
    ///
    /// DOS VÍAS, LA MISMA ESCENA:
    /// · LA MALLA (la de casa): vértices con posición, color y textura
    ///   pintados con un BasicEffect de FNA — la cámara es la Vista y la
    ///   Proyección de la escena — con las ventanas como triángulos sueltos y
    ///   la esfera como una malla indexada.
    /// · EL PLANO (el repuesto): si el equipo no aguanta la malla (una
    ///   excepción la primera vez), se marca y TODA la sesión sigue por
    ///   SpriteBatch: cada ventana se pinta en celdas sesgadas de la misma
    ///   textura y sus cinco aristas van como líneas de 1 píxel.
    /// </summary>
    public static class PintorDelDodecaedro
    {
        private static BasicEffect _efecto;
        private static VertexPositionColorTexture[] _vertices;
        private static OrdenDodecaedro[] _orden;
        private static bool _mallaRota;
        private static bool _anunciadoElPlano;
        private static bool _telemetriaDada;

        /// <summary>¿El último dibujo salió por la malla 3D? Lo consulta el
        /// proyectil: por la malla el sol ya lleva sus halos; por el plano hay
        /// que añadir el resplandor a mano.</summary>
        public static bool UsoLaMalla { get; private set; }

        /// <summary>Suelta el efecto y los búferes (al descargarse el mod).</summary>
        public static void Descargar()
        {
            if (_efecto != null) _efecto.Dispose();
            _efecto = null;
            _vertices = null;
            _orden = null;
            _mallaRota = false;
            _anunciadoElPlano = false;
            _telemetriaDada = false;
        }

        private static void AsegurarBuffer()
        {
            int capacidadDeVertices = GeometriaDelDodecaedro.CapacidadDeVertices;
            if (_vertices == null || _vertices.Length < capacidadDeVertices || _orden == null)
            {
                _vertices = new VertexPositionColorTexture[capacidadDeVertices];
                _orden = new OrdenDodecaedro[GeometriaDelDodecaedro.CapacidadDeOrdenes];
            }
        }

        /// <summary>¿El dodecaedro entero quedó fuera de la pantalla (o casi)?
        /// El rectángulo de la escena se pasa por la matriz del juego con un
        /// margen de 8 px por los filetes.</summary>
        public static bool FueraDePantalla(EscenaDelDodecaedro escena, Matrix matrizDelJuego, int ancho, int alto)
        {
            Vector2 a = Vector2.Transform(escena.Minimo, matrizDelJuego);
            Vector2 b = Vector2.Transform(escena.Maximo, matrizDelJuego);
            float minX = MathF.Min(a.X, b.X);
            float maxX = MathF.Max(a.X, b.X);
            float minY = MathF.Min(a.Y, b.Y);
            float maxY = MathF.Max(a.Y, b.Y);
            if (!(maxX < -8f) && !(maxY < -8f) && !(minX > ancho + 8f)) return minY > alto + 8f;
            return true;
        }

        /// <summary>
        /// Pinta el dodecaedro de UNA vez. UsoLaMalla dice por dónde salió;
        /// si sale por el plano, es que la malla ya está descartada o falló
        /// ahora mismo. Una excepción de la malla no tumba el fotograma: se
        /// registra y se sigue por el plano.
        /// </summary>
        public static void Dibujar(in PosturaDelDodecaedro postura, EscenaDelDodecaedro escena,
            in TexturasDelDodecaedro texturas, Vector2 centro, bool fueraDePantalla, int semilla)
        {
            UsoLaMalla = false;
            if (fueraDePantalla) return;
            AsegurarBuffer();
            if (!_mallaRota)
            {
                try
                {
                    DibujarMalla(in postura, escena, in texturas, centro, semilla);
                    UsoLaMalla = true;
                    return;
                }
                catch (Exception ex)
                {
                    RegistroSistema.Fallo("PintorDelDodecaedro (malla 3D): se sigue por la vía 2D", ex);
                    _mallaRota = true;
                }
            }
            if (!_anunciadoElPlano)
            {
                _anunciadoElPlano = true;
                RegistroSistema.Aviso("PintorDelDodecaedro: la malla 3D no se dibujó en esta sesión",
                    "el Dodecaedro Solar se pinta por la vía 2D (SpriteBatch)");
            }
            DibujarPlano(in postura, escena, in texturas, centro, semilla);
        }

        /// <summary>
        /// LA MALLA. GeometriaDelDodecaedro.Ordenar deja en _vertices todas las
        /// capas con sus colores ya resueltos y devuelve cuántas órdenes hay;
        /// aquí solo se pinta cada una con su textura y su mezcla (aditiva
        /// para el sol y sus halos, alfa normal para las ventanas). Sin prueba
        /// de profundidad: el orden de atrás hacia delante ya la suple.
        /// </summary>
        private static void DibujarMalla(in PosturaDelDodecaedro postura, EscenaDelDodecaedro escena,
            in TexturasDelDodecaedro texturas, Vector2 centro, int semilla)
        {
            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            if (gd == null || gd.IsDisposed) return;
            if (!texturas.Completas())
                throw new InvalidOperationException("Falta una textura del dodecaedro 3D.");

            if (_efecto == null || _efecto.IsDisposed)
            {
                // Sin iluminación (el color va en cada vértice), con textura y opaco.
                _efecto = new BasicEffect(gd)
                {
                    LightingEnabled = false,
                    VertexColorEnabled = true,
                    TextureEnabled = true,
                    Alpha = 1f,
                };
            }
            _efecto.World = Matrix.Identity;
            _efecto.View = escena.Vista;
            _efecto.Projection = escena.Proyeccion;

            int ordenes = GeometriaDelDodecaedro.Ordenar(in postura, escena, centro, _vertices, _orden);
            int limite = escena.LimiteDeLejos;

            // v6.231 — LA MALLA EN DOS TANDAS (la carta: «debes usar un sol
            // rúnico de los que tiene el mod […] el anillo rúnico del sol debe
            // ir fuera de la geometría […] teniendo ambos 2 anillos rúnicos
            // solares»): primero las ventanas LEJANAS, DESPUÉS el sol rúnico
            // del mod (2D, entre las dos tandas — vive DENTRO) y al final las
            // CERCANAS. Los DOS ANILLOS RÚNICOS arden POR FUERA, al final.
            DibujarTanda(gd, 0, limite, in texturas);
            // v6.233 — la ESPALDA de los anillos, DETRÁS de la figura.
            DibujarAnillosRunicos(in postura, semilla, false);
            DibujarSolRunico(in postura, centro);
            DibujarTanda(gd, limite, ordenes, in texturas);
            DibujarAnillosRunicos(in postura, semilla, true);   // v6.233 — el FRENTE, delante de todo

            // LA TELEMETRÍA: una sola vez por sesión, después de mandar las
            // órdenes (si ella misma falla, se deja dicho).
            if (!_telemetriaDada)
            {
                _telemetriaDada = true;
                try
                {
                    Telemetria(escena, in texturas, centro, ordenes);
                }
                catch (Exception ex)
                {
                    RegistroSistema.Telemetria("DodecaedroSolar/telemetria", "NO CONCLUYENTE: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        /// <summary>
        /// LA TELEMETRÍA DE LA MALLA (una línea, una vez por sesión): qué se
        /// mandó pintar y dónde quedó en pantalla. Si al jugador no se le ve
        /// algo, aquí se lee si la orden salió y con qué tarjeta. Los números
        /// van con coma decimal fija: el log se lee en cualquier idioma.
        /// </summary>
        private static void Telemetria(EscenaDelDodecaedro escena, in TexturasDelDodecaedro texturas, Vector2 centro, int ordenes)
        {
            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            Viewport vp = gd.Viewport;
            Matrix vistaProyeccion = escena.Vista * escena.Proyeccion;
            CaraPentagonal cara = escena.Caras[0];
            StringBuilder linea = new StringBuilder(640);
            linea.Append("ordenes=").Append(ordenes).Append(" texturas=")
                .Append(Dimension(texturas.Espacio))
                .Append('/').Append(Dimension(texturas.Estrellas))
                .Append('/').Append(Dimension(texturas.Arista))
                .Append(" sol=runico")
                .Append(" viewport=").Append(vp.Width).Append('x').Append(vp.Height)
                .Append(" zoom=").Append(Main.GameViewMatrix.Zoom.X.ToString("0.00", CultureInfo.InvariantCulture))
                .Append(" centro=").Append(Numero(centro.X)).Append(',').Append(Numero(centro.Y))
                .Append(" cara0=");
            Esquina(linea, cara.Esquina0, vistaProyeccion, vp);
            Esquina(linea, cara.Esquina2, vistaProyeccion, vp);
            Esquina(linea, cara.Esquina4, vistaProyeccion, vp);
            Matrix matriz = Main.GameViewMatrix.TransformationMatrix;
            Vector2 minimo = Vector2.Transform(escena.Minimo, matriz);
            Vector2 maximo = Vector2.Transform(escena.Maximo, matriz);
            linea.Append(" caja=").Append(Numero(minimo.X)).Append(',').Append(Numero(minimo.Y))
                .Append("..").Append(Numero(maximo.X)).Append(',').Append(Numero(maximo.Y));
            try
            {
                linea.Append(" tarjeta=").Append(gd.Adapter == null ? "?" : gd.Adapter.Description);
            }
            catch (Exception ex)
            {
                linea.Append(" tarjeta=? (").Append(ex.GetType().Name).Append(')');
            }
            RegistroSistema.Telemetria("DodecaedroSolar/telemetria", linea.ToString());
        }

        private static string Dimension(Texture2D textura) => textura != null ? textura.Width + "x" + textura.Height : "?";

        private static string Numero(float f) => f.ToString("0.0", CultureInfo.InvariantCulture);

        /// <summary>Una esquina de la ventana en la telemetría: (x, y, w).</summary>
        private static void Esquina(StringBuilder linea, Vector3 esquina, Matrix vistaProyeccion, Viewport vp)
        {
            Vector4 clip = Vector4.Transform(new Vector4(esquina, 1f), vistaProyeccion);
            float w = clip.W == 0f ? 1f : clip.W;
            float x = (clip.X / w + 1f) * 0.5f * vp.Width;
            float y = (1f - clip.Y / w) * 0.5f * vp.Height;
            linea.Append('(').Append(Numero(x)).Append(',').Append(Numero(y))
                .Append(",w=").Append(Numero(clip.W)).Append(") ");
        }

        // ── LA VÍA 2D ───────────────────────────────────────────────────────

        /// <summary>El reparto interior/exterior de las celdas de la vía 2D.</summary>
        private const float AnilloInterior = 0.55f;

        /// <summary>
        /// EL PLANO (la vía 2D de repuesto). Cada ventana se pinta en celdas
        /// sesgadas de la misma textura (dos anillos: del centro a media
        /// diagonal y de ahí a la esquina) y sus cinco aristas van como líneas
        /// de 1 píxel. EL SOL DENTRO: primero las ventanas LEJANAS, después
        /// el disco del sol y al final las CERCANAS.
        /// </summary>
        private static void DibujarPlano(in PosturaDelDodecaedro postura, EscenaDelDodecaedro escena,
            in TexturasDelDodecaedro texturas, Vector2 centro, int semilla)
        {
            SpriteBatch sb = Main.spriteBatch;
            Matrix matriz = Main.GameViewMatrix.TransformationMatrix;

            int lejanas = 0;
            while (lejanas < GeometriaDelDodecaedro.Caras
                   && escena.Caras[escena.Orden[lejanas]].Profundidad > escena.ProfundidadDelSol)
                lejanas++;

            for (int i = 0; i < lejanas; i++)
                PintarVentanaPlana(sb, escena.Caras[escena.Orden[i]], matriz, in postura, in texturas, centro);
            // v6.233 — la ESPALDA de los anillos, DETRÁS de la figura.
            DibujarAnillosRunicos(in postura, semilla, false);
            DibujarSolRunico(in postura, centro);
            for (int i = lejanas; i < GeometriaDelDodecaedro.Caras; i++)
                PintarVentanaPlana(sb, escena.Caras[escena.Orden[i]], matriz, in postura, in texturas, centro);
            DibujarAnillosRunicos(in postura, semilla, true);   // v6.233 — el FRENTE, delante de todo
        }

        /// <summary>Una ventana de la vía 2D: sus celdas de espacio y
        /// estrellas (con paralaje) y sus cinco aristas de 1 píxel encima.</summary>
        private static void PintarVentanaPlana(SpriteBatch sb, in CaraPentagonal cara, Matrix matriz,
            in PosturaDelDodecaedro postura, in TexturasDelDodecaedro texturas, Vector2 centro)
        {
            float encendido = MathHelper.Clamp(postura.Brillo, 0f, 1f);
            Color colorDeVentana = GeometriaDelDodecaedro.ColorDeVentana(in cara, GeometriaDelDodecaedro.EncendidoDe(in cara, in postura, encendido));
            Color colorDeEstrellas = GeometriaDelDodecaedro.ColorDeEstrellas(in cara);
            Color colorDeArista = GeometriaDelDodecaedro.ColorDeArista(in cara, GeometriaDelDodecaedro.EncendidoDe(in cara, in postura, encendido));
            float resplandor = GeometriaDelDodecaedro.EncendidoDeArista(in postura);

            Vector2[] p = {
                Vector2.Transform(cara.Pantalla0, matriz), Vector2.Transform(cara.Pantalla1, matriz),
                Vector2.Transform(cara.Pantalla2, matriz), Vector2.Transform(cara.Pantalla3, matriz),
                Vector2.Transform(cara.Pantalla4, matriz),
            };
            Vector2 c2 = (p[0] + p[1] + p[2] + p[3] + p[4]) / 5f;

            void UnaCapa(Texture2D textura, Color color, Vector2 deriva, float lado)
            {
                if (textura == null) return;
                for (int k = 0; k < GeometriaDelDodecaedro.EsquinasDeLaCara; k++)
                {
                    int siguiente = (k + 1) % GeometriaDelDodecaedro.EsquinasDeLaCara;
                    Vector2 b = c2 + (p[k] - c2) * AnilloInterior;
                    Vector2 d = c2 + (p[siguiente] - c2) * AnilloInterior;
                    Celda(sb, textura, c2, b, d, centro, deriva, lado, color);
                    Celda(sb, textura, b, p[k], d, centro, deriva, lado, color);
                }
            }

            UnaCapa(texturas.Espacio, colorDeVentana, postura.Deriva, GeometriaDelDodecaedro.LadoDelEspacio);
            // El paralaje: las estrellas viajan al doble que la nebulosa.
            UnaCapa(texturas.Estrellas, colorDeEstrellas, postura.Deriva * 1.8f, GeometriaDelDodecaedro.LadoDeLasEstrellas);

            // LAS ARISTAS: cinco líneas de 1 píxel, y su brasa si toca.
            if (texturas.Pixel != null)
            {
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                for (int k = 0; k < GeometriaDelDodecaedro.EsquinasDeLaCara; k++)
                    Linea(sb, texturas.Pixel, p[k], p[(k + 1) % GeometriaDelDodecaedro.EsquinasDeLaCara], colorDeArista);
                sb.End();
                if (resplandor > 0.01f)
                {
                    Color brasa = GeometriaDelDodecaedro.ColorDeBrasa(in cara, GeometriaDelDodecaedro.EncendidoDe(in cara, in postura, encendido), GeometriaDelDodecaedro.ResplandorDe(in cara, in postura, resplandor));
                    sb.Begin(SpriteSortMode.Deferred, BlendState.Additive);
                    for (int k = 0; k < GeometriaDelDodecaedro.EsquinasDeLaCara; k++)
                        Linea(sb, texturas.Pixel, p[k], p[(k + 1) % GeometriaDelDodecaedro.EsquinasDeLaCara], brasa);
                    sb.End();
                }
            }
        }

        /// <summary>Una línea de 1 píxel entre dos puntos de pantalla (para
        /// las aristas de la vía 2D): el píxel plano estirado y girado.</summary>
        private static void Linea(SpriteBatch sb, Texture2D pixel, Vector2 a, Vector2 b, Color color)
        {
            Vector2 delta = b - a;
            float largo = delta.Length();
            if (largo < 0.01f) return;
            sb.Draw(pixel, a, null, color, delta.ToRotation(), Vector2.Zero,
                new Vector2(largo / pixel.Width, 1f / pixel.Height), SpriteEffects.None, 0f);
        }

        /// <summary>
        /// Una celda sesgada de la vía 2D: el trozo de textura que va de «a»
        /// a «b» (en u) y de «a» a «d» (en v), pintado con su propia matriz.
        /// </summary>
        private static void Celda(SpriteBatch sb, Texture2D textura, Vector2 a, Vector2 b, Vector2 d,
            Vector2 centro, Vector2 deriva, float lado, Color color)
        {
            Vector2 ua = GeometriaDelDodecaedro.UvDeVentana(a, centro, deriva, lado);
            Vector2 ub = GeometriaDelDodecaedro.UvDeVentana(b, centro, deriva, lado);
            Vector2 ud = GeometriaDelDodecaedro.UvDeVentana(d, centro, deriva, lado);
            float du = ub.X - ua.X;
            float dv = ud.Y - ua.Y;
            if (MathF.Abs(du) < 0.0001f || MathF.Abs(dv) < 0.0001f) return;

            // EL ENVOLTORIO: la base común (ua plegada a 0..1) y el trozo
            // (ub−ua) intacto; el rect de origen vive dentro de la textura.
            Vector2 pliegue = new Vector2(ua.X - MathF.Floor(ua.X), ua.Y - MathF.Floor(ua.Y));
            int x = (int)MathF.Floor(pliegue.X * textura.Width);
            int y = (int)MathF.Floor(pliegue.Y * textura.Height);
            int ancho = Math.Max(1, (int)MathF.Floor((pliegue.X + du) * textura.Width) - x);
            int alto = Math.Max(1, (int)MathF.Floor((pliegue.Y + dv) * textura.Height) - y);
            if (x < 0) { ancho += x; x = 0; }
            if (y < 0) { alto += y; y = 0; }
            if (x + ancho > textura.Width) ancho = textura.Width - x;
            if (y + alto > textura.Height) alto = textura.Height - y;
            if (ancho <= 0 || alto <= 0) return;

            // dónde cae en pantalla la esquina del rectángulo de origen
            Vector2 esquina = a + (b - a) * ((x / (float)textura.Width - pliegue.X) / du)
                                + (d - a) * ((y / (float)textura.Height - pliegue.Y) / dv);
            Matrix m = Matrix.Identity;
            m.M11 = (b.X - a.X) / (du * textura.Width);
            m.M12 = (b.Y - a.Y) / (du * textura.Width);
            m.M21 = (d.X - a.X) / (dv * textura.Height);
            m.M22 = (d.Y - a.Y) / (dv * textura.Height);
            m.M41 = esquina.X;
            m.M42 = esquina.Y;

            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearWrap,
                DepthStencilState.None, RasterizerState.CullNone, null, m);
            sb.Draw(textura, Vector2.Zero, new Rectangle(x, y, ancho, alto), color, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
            sb.End();
        }

        /// <summary>Una tanda de órdenes de la malla (las lejanas o las
        /// cercanas): cada orden con su textura y su mezcla (aditiva para la
        /// brasa, alfa normal para las ventanas), en triángulos sueltos.</summary>
        private static void DibujarTanda(GraphicsDevice gd, int desde, int hasta, in TexturasDelDodecaedro texturas)
        {
            gd.DepthStencilState = DepthStencilState.None;
            gd.RasterizerState = RasterizerState.CullNone;
            gd.SamplerStates[0] = SamplerState.LinearWrap;
            for (int i = desde; i < hasta; i++)
            {
                OrdenDodecaedro o = _orden[i];
                gd.BlendState = o.Aditivo ? BlendState.Additive : BlendState.NonPremultiplied;
                _efecto.Texture = texturas.Texture(o.Textura);
                foreach (EffectPass pass in _efecto.CurrentTechnique.Passes)
                {
                    pass.Apply();
                    gd.DrawUserPrimitives(PrimitiveType.TriangleList, _vertices, o.Desde, o.Vertices / 3);
                }
            }
        }

        /// <summary>
        /// EL SOL RÚNICO DEL MOD (v6.231, la carta: «en ambos casos usas una
        /// esfera en 3d para representar el sol, eso está mal, debes usar un
        /// sol rúnico de los que tiene el mod»): el cuerpo de plasma de la
        /// familia de los soles rúnicos — su disco dendrítico girando y su
        /// resplandor íntimo — vestido con LA PALETA DE LA CASA (blanco al
        /// centro, azul en el medio, morado en el limbo, la del cubo y su
        /// familia). Sin el aura ancha: nada debe sobresalir de las ventanas.
        /// Lo pintan por igual la vía de la malla (entre las dos tandas) y la
        /// vía 2D.
        /// </summary>
        private static void DibujarSolRunico(in PosturaDelDodecaedro postura, Vector2 centro)
        {
            if (postura.Radio < 1f) return;
            try
            {
                RenderizadorDeSolRunico.DrawSunBody(centro, postura.Radio, postura.GiroDelSol,
                    Main.GlobalTimeWrappedHourly,
                    GeometriaDelDodecaedro.SolBlanco, GeometriaDelDodecaedro.SolAzul, GeometriaDelDodecaedro.SolMorado,
                    new Color(190, 215, 255), new Color(150, 100, 235), new Color(200, 220, 255),
                    spinMul: 0.9f, alphaMul: 1f, conAura: false, conBackglow: true);
            }
            catch (Exception ex)
            {
                RegistroSistema.Fallo("PintorDelDodecaedro: el sol rúnico no se pintó", ex);
            }
        }

        /// <summary>
        /// LOS DOS ANILLOS RÚNICOS SOLARES (v6.231, la carta: «el anillo
        /// rúnico del sol debe ir fuera de la geometría del cubo y del
        /// dodecaedro, teniendo ambos 2 anillos rúnicos solares»): el sistema
        /// de anillos del mod — DOS anillos de glifos, cada uno en su propio
        /// plano orbital y con GIRO ALTERNO — abrazando la figura POR FUERA:
        /// el primero calza con el alcance de las ventanas y el segundo queda
        /// aún más afuera. Siguen al conjunto cuando se cierra y respiran con
        /// la apertura del estallido.
        /// </summary>
        // v6.233 — LOS ANILLOS A MITADES: «frente» = false pinta la ESPALDA de
        // cada órbita (antes de la tanda lejana) y «frente» = true el FRENTE
        // (después de la cercana): una parte del anillo queda encima de la
        // figura y la otra detrás — se ve en 3D.
        private static void DibujarAnillosRunicos(in PosturaDelDodecaedro postura, int semilla, bool frente)
        {
            float alcance = postura.Despegue + postura.RadioPentagono;
            float baseDeAnillos = alcance / LibreriaDeSigilos.RingA(0);
            Vector2 centroMundo = postura.Deriva * GeometriaDelDodecaedro.RecorridoDeLaDeriva;
            try
            {
                VFXCore.Begin();
                RenderizadorDeSolRunico.EmitRingSystemHalf(centroMundo, baseDeAnillos,
                    Main.GlobalTimeWrappedHourly, semilla, 2, 0f, 0f, 1f, frente);
                VFXCore.FlushAdditive(null, false);
            }
            catch (Exception ex)
            {
                VFXCore.CerrarLoteSiAbierto();
                RegistroSistema.Fallo("PintorDelDodecaedro: los anillos rúnicos no se pintaron", ex);
            }
        }
    }
}
