using System;
using System.Globalization;
using System.Text;
using AethonMod.Content.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// TexturasDelCuboTardio — v6.224 — las texturas que pinta el cubo del
    /// Metrónomo Tardío. Las pide el proyectil una sola vez (CargarTexturas) y
    /// desde entonces vive aquí: pedir un recurso a cada fotograma es lo que
    /// encarece un dibujo.
    /// </summary>
    public struct TexturasDelCuboTardio
    {
        /// <summary>La nebulosa que se ve por las ventanas de las caras (el fondo, con paralaje lento).</summary>
        public Texture2D Espacio;

        /// <summary>El campo de estrellas (paralaje al doble de velocidad que la nebulosa).</summary>
        public Texture2D Estrellas;

        /// <summary>El filete que encuadra cada cara.</summary>
        public Texture2D Marco;

        /// <summary>La superficie solar propia, mapeada sobre la esfera 3D.</summary>
        public Texture2D Sol;

        /// <summary>El sol de la vía 2D: el PNG del propio proyectil.</summary>
        public Texture2D Disco;

        /// <summary>El resplandor blando de la casa (VFXCore.SoftGlow).</summary>
        public Texture2D Brillo;

        /// <summary>
        /// La textura número «indice» de la lista de GeometriaDelCuboTardio
        /// (0 espacio, 1 estrellas, 2 marco, 3 sol, 4 brillo): es el número que
        /// trae cada orden de pintado.
        /// </summary>
        public Texture2D Texture(int indice)
        {
            return indice switch
            {
                0 => Espacio,
                1 => Estrellas,
                2 => Marco,
                3 => Sol,
                _ => Brillo,
            };
        }

        /// <summary>
        /// ¿Están cargadas y vivas las cinco texturas que la malla 3D necesita?
        /// El disco no entra aquí: la vía 2D lo pinta solo si lo hay. Si no se
        /// cumplen, la malla no arranca (DibujarMalla lo exige) y no hay
        /// dibujos a medias con un hueco.
        /// </summary>
        public bool Completas()
        {
            return Espacio != null && Estrellas != null && Marco != null && Sol != null && Brillo != null
                && !Espacio.IsDisposed && !Estrellas.IsDisposed && !Marco.IsDisposed && !Sol.IsDisposed
                && !Brillo.IsDisposed;
        }
    }

    /// <summary>
    /// RenderizadorDelCuboTardio — v6.224 — LA PINTURA del cubo del Metrónomo
    /// Tardío. La escena la calcula GeometriaDelCuboTardio (las seis caras, la
    /// esfera solar y el orden de atrás hacia delante); aquí solo se lleva al
    /// dispositivo gráfico.
    ///
    /// DOS VÍAS, LA MISMA ESCENA:
    /// · LA MALLA (la de casa): vértices con posición, color y textura
    ///   (VertexPositionColorTexture) pintados con un BasicEffect de FNA —la
    ///   cámara es la Vista y la Proyección de la escena— con las caras como
    ///   triángulos sueltos y la esfera como una malla indexada. Es un cubo de
    ///   verdad: los paneles tienen profundidad, se hacen grandes al acercarse
    ///   y el sol se ve girar dentro.
    /// · EL PLANO (el repuesto): si el equipo no aguanta la malla (una
    ///   excepción la primera vez), se marca MallaRota, se deja constancia en el
    ///   registro de la casa y TODA la sesión sigue por SpriteBatch: cada cara
    ///   se parte en 2×2 celdas y cada celda es un cuadrilátero sesgado de la
    ///   misma textura (DibujarCelda). La lectura a simple vista es la misma;
    ///   solo se pierde el movimiento de profundidad.
    /// </summary>
    public static class RenderizadorDelCuboTardio
    {
        private static BasicEffect _efecto;

        private static VertexPositionColorTexture[] _vertices;

        private static OrdenDePintado[] _orden;

        private static short[] _indices;

        /// <summary>v6.227 — 0, 1, 2, 3…: el índice seguido con el que las
        /// caras se pintan como triángulos INDEXADOS (el segundo camino que
        /// prueba la sonda cuando los triángulos sueltos no dejan píxeles).</summary>
        private static short[] _indicesSeguidos;

        private static bool _mallaRota;

        /// <summary>¿Ya se avisó (una vez por sesión) que el cubo va por la vía 2D? (v6.226)</summary>
        private static bool _anunciadoPlano;

        /// <summary>En cuántas celdas se parte cada lado de una cara en la vía 2D (2×2 por cara).</summary>
        private const int Divisiones = 2;

        /// <summary>v6.227 — ¿Ya se escribió la línea de telemetría de la malla? Una sola vez por sesión.</summary>
        private static bool _telemetriaDada;

        /// <summary>
        /// ¿El último dibujo salió por la malla 3D? Lo consulta el proyectil:
        /// por la malla el sol ya lleva sus halos; por el plano hay que añadir
        /// el resplandor 2D a mano.
        /// </summary>
        public static bool UsoLaMalla { get; private set; }

        /// <summary>¿Ya se abandonó la malla 3D en esta sesión?</summary>
        public static bool MallaRota => _mallaRota;

        /// <summary>v6.227 — ¿El jugador FORZÓ la vía 2D con la tecla F9? Lo
        /// alterna SondaDelCuboTardio.AlternarConLaTecla; no cuenta como
        /// fallo de la malla (soltar la tecla la devuelve).</summary>
        public static bool ForzarVia2D { get; set; }

        /// <summary>v6.227 — ¿La sonda midió que la malla no pinta NADA en
        /// este equipo (ni con triángulos sueltos ni indexados)? Entonces la
        /// malla no se intenta: el cubo nace ya por la vía 2D, sin esperas.</summary>
        public static bool MallaCiega { get; private set; }

        /// <summary>v6.227 — ¿La sonda midió que solo pintan los triángulos
        /// INDEXADOS? La malla toma ese camino para las caras.</summary>
        public static bool CarasIndexadas { get; private set; }

        /// <summary>v6.227 — El veredicto de la sonda del cubo (lo llama
        /// SondaDelCuboTardio.Correr al terminar de medir).</summary>
        public static void VeredictoDeLaSonda(bool mallaCiega, bool carasIndexadas)
        {
            MallaCiega = mallaCiega;
            CarasIndexadas = carasIndexadas;
        }

        /// <summary>
        /// Los búferes se piden una vez y se reutilizan fotograma a fotograma
        /// (no se crea basura al dibujar). Si la geometría alguna vez pide más
        /// sitio del reservado, se vuelven a pedir del tamaño nuevo.
        /// </summary>
        private static void AsegurarBuffer()
        {
            int capacidadDeVertices = GeometriaDelCuboTardio.CapacidadDeVertices;
            if (_vertices == null || _vertices.Length < capacidadDeVertices || _orden == null || _indices == null)
            {
                _vertices = new VertexPositionColorTexture[capacidadDeVertices];
                _orden = new OrdenDePintado[GeometriaDelCuboTardio.CapacidadDeOrdenes];
                _indices = new short[GeometriaDelCuboTardio.MallaDelSol.Indices.Length];
                _indicesSeguidos = new short[capacidadDeVertices];
                for (int i = 0; i < capacidadDeVertices; i++)
                {
                    _indicesSeguidos[i] = (short)i;
                }
            }
        }

        /// <summary>
        /// Suelta el efecto y los búferes. Lo llama SistemaDeEstelas al
        /// descargarse el mod: un BasicEffect guarda un shader compilado del
        /// dispositivo gráfico y hay que devolverlo antes de que el juego se
        /// cierre o recargue mods. Al volver a cargar, la malla se intenta otra
        /// vez (igual el equipo falló por algo puntual).
        /// </summary>
        public static void Descargar()
        {
            BasicEffect efecto = _efecto;
            if (efecto != null) efecto.Dispose();
            _efecto = null;
            _vertices = null;
            _orden = null;
            _indices = null;
            _indicesSeguidos = null;
            _mallaRota = false;
            _anunciadoPlano = false;
            ForzarVia2D = false;
            MallaCiega = false;
            CarasIndexadas = false;
            _telemetriaDada = false;
        }

        /// <summary>
        /// ¿El cubo entero quedó fuera de la pantalla (o casi)? Se sale antes de
        /// armar nada: el rectángulo de la escena (Minimo..Maximo en píxeles de
        /// mundo) se pasa por la matriz del juego y se le da un margen de 8 px
        /// por los filetes.
        /// </summary>
        public static bool FueraDePantalla(EscenaDelCuboTardio escena, Matrix matrizDelJuego, int ancho, int alto)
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
        /// Pinta el cubo de UNA vez. UsoLaMalla dice por dónde salió; si sale
        /// por el plano, es que la malla ya está descartada o falló ahora mismo.
        /// Una excepción de la malla no tumba el fotograma: se registra y se
        /// sigue por el plano sin que el jugador note más que un parpadeo.
        /// </summary>
        public static void Dibujar(in PosturaDelCuboTardio postura, EscenaDelCuboTardio escena,
            in TexturasDelCuboTardio texturas, Vector2 centro, bool fueraDePantalla)
        {
            UsoLaMalla = false;
            if (fueraDePantalla) return;
            AsegurarBuffer();
            // v6.227 — LA VÍA SE ELIGUE: la malla solo se intenta si no está
            // rota, si el jugador no la forzó (F9 o la configuración) y si la
            // sonda no la dio por ciega en este equipo.
            bool forzado = ForzarVia2D || ConfiguracionDeAethon.CuboTardioVaPorLaVia2D();
            string razon = _mallaRota ? " tras un fallo de la malla"
                : forzado ? " (forzada por el jugador)"
                : MallaCiega ? " (la sonda midió que la malla no pinta en este equipo)" : "";
            if (!_mallaRota && !forzado && !MallaCiega)
            {
                try
                {
                    DibujarMalla(in postura, escena, in texturas, centro);
                    UsoLaMalla = true;
                    return;
                }
                catch (Exception ex)
                {
                    RegistroSistema.Fallo("RenderizadorDelCuboTardio (malla 3D): se sigue por la vía 2D", ex);
                    _mallaRota = true;
                    razon = " tras un fallo de la malla";
                }
            }
            // v6.226 — EL AVISO DE LA VÍA: si la malla no se usó y no se
            // había anunciado esta sesión, el registro lo deja por escrito
            // (una sola línea: la malla del cubo se descartó y el plano 2D
            // sostiene el dibujo). Antes este detalle solo vivía en la
            // memoria del proceso y nadie podía leerlo en el client.log.
            if (!_anunciadoPlano)
            {
                _anunciadoPlano = true;
                RegistroSistema.Aviso("RenderizadorDelCuboTardio: la malla 3D no se dibujó en esta sesión",
                    "el cubo del Metrónomo Tardío se pinta por la vía 2D (SpriteBatch)" + razon);
            }
            DibujarPlano(in postura, escena, in texturas, centro);
        }

        /// <summary>
        /// v6.227 — LA TELEMETRÍA DE LA MALLA (una línea, una vez por sesión):
        /// qué se mandó pintar y dónde quedó en pantalla. Si el jugador ve
        /// solo una bolita, aquí se lee si la orden salió (órdenes y
        /// texturas), si el cubo caía dentro del encuadre (las cuatro
        /// esquinas de la primera cara y la caja en pantalla) y con qué
        /// tarjeta. Los números van con coma decimal fija: el log se lee en
        /// cualquier idioma del juego.
        /// </summary>
        private static void Telemetria(EscenaDelCuboTardio escena, in TexturasDelCuboTardio texturas, Vector2 centro, int ordenes)
        {
            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            Viewport vp = gd.Viewport;
            Matrix vistaProyeccion = escena.Vista * escena.Proyeccion;
            CaraProyectada cara = escena.Caras[0];
            StringBuilder linea = new StringBuilder(640);
            linea.Append("ordenes=").Append(ordenes).Append(" texturas=")
                .Append(Dimension(texturas.Espacio))
                .Append('/').Append(Dimension(texturas.Estrellas))
                .Append('/').Append(Dimension(texturas.Marco))
                .Append('/').Append(Dimension(texturas.Sol))
                .Append('/').Append(Dimension(texturas.Brillo))
                .Append(" viewport=").Append(vp.Width).Append('x').Append(vp.Height)
                .Append(" buffer=")
                .Append(gd.PresentationParameters.BackBufferWidth)
                .Append('x')
                .Append(gd.PresentationParameters.BackBufferHeight)
                .Append(" uso=").Append(gd.PresentationParameters.RenderTargetUsage)
                .Append(" targets=").Append(gd.GetRenderTargets().Length)
                .Append(" zoom=").Append(Main.GameViewMatrix.Zoom.X.ToString("0.00", CultureInfo.InvariantCulture))
                .Append(" centro=").Append(Numero(centro.X)).Append(',').Append(Numero(centro.Y))
                .Append(" cara0=");
            Esquina(linea, cara.Esquina0, vistaProyeccion, vp);
            Esquina(linea, cara.Esquina1, vistaProyeccion, vp);
            Esquina(linea, cara.Esquina2, vistaProyeccion, vp);
            Esquina(linea, cara.Esquina3, vistaProyeccion, vp);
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
            RegistroSistema.Telemetria("CuboTardio/telemetria", linea.ToString());
        }

        /// <summary>El tamaño de una textura para la telemetría («?» si no está cargada).</summary>
        private static string Dimension(Texture2D textura)
        {
            if (textura != null)
            {
                return textura.Width + "x" + textura.Height;
            }
            return "?";
        }

        /// <summary>Un número para la telemetría: un decimal, siempre con punto.</summary>
        private static string Numero(float f)
        {
            return f.ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>Una esquina de la cara en la telemetría: (x, y, w) — su
        /// lugar en pantalla tras la cámara y la w del recorte (si w no es
        /// positiva, el vértice cae detrás de la cámara y no se pinta).</summary>
        private static void Esquina(StringBuilder linea, Vector3 esquina, Matrix vistaProyeccion, Viewport vp)
        {
            Vector4 clip = Vector4.Transform(new Vector4(esquina, 1f), vistaProyeccion);
            float w = clip.W == 0f ? 1f : clip.W;
            float x = (clip.X / w + 1f) * 0.5f * vp.Width;
            float y = (1f - clip.Y / w) * 0.5f * vp.Height;
            linea.Append('(').Append(Numero(x)).Append(',').Append(Numero(y))
                .Append(",w=").Append(Numero(clip.W)).Append(") ");
        }


        /// <summary>
        /// LA MALLA. GeometriaDelCuboTardio.Ordenar deja en _vertices todas las
        /// capas (las caras de atrás, el sol y sus halos, las caras de delante)
        /// con sus colores ya resueltos y devuelve cuántas órdenes hay; aquí solo
        /// se pinta cada una con su textura y su mezcla (aditiva para el sol y
        /// sus halos, alfa normal para las caras). Sin prueba de profundidad:
        /// el orden de atrás hacia delante ya la suple y evita el recorte de
        /// caras que se cruzan.
        /// </summary>
        private static void DibujarMalla(in PosturaDelCuboTardio postura, EscenaDelCuboTardio escena,
            in TexturasDelCuboTardio texturas, Vector2 centro)
        {
            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            if (gd == null || gd.IsDisposed) return;
            if (!texturas.Completas())
                throw new InvalidOperationException("Falta una textura del cubo 3D.");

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
            // La cámara es la de la escena; los vértices ya vienen en unidades del mundo.
            _efecto.World = Matrix.Identity;
            _efecto.View = escena.Vista;
            _efecto.Projection = escena.Proyeccion;

            MallaDelSol malla = GeometriaDelCuboTardio.MallaDelSol;
            int ordenes = GeometriaDelCuboTardio.Ordenar(in postura, escena, centro, _vertices, _orden);
            Buffer.BlockCopy(malla.Indices, 0, _indices, 0, malla.Indices.Length * 2);

            // v6.227 — El pintado vive en PintarOrdenes (la sonda lo reutiliza
            // para medir la malla en un lienzo aparte).
            PintarOrdenes(gd, _efecto, _vertices, _orden, ordenes, in texturas, _indices, _indicesSeguidos,
                CarasIndexadas, null);

            // v6.227 — LA TELEMETRÍA: una sola vez por sesión, después de
            // mandar las órdenes (si ella misma falla, se deja dicho).
            if (!_telemetriaDada)
            {
                _telemetriaDada = true;
                try
                {
                    Telemetria(escena, in texturas, centro, ordenes);
                }
                catch (Exception ex)
                {
                    RegistroSistema.Telemetria("CuboTardio/telemetria", "NO CONCLUYENTE: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        /// <summary>
        /// v6.227 — LAS ÓRDENES DE PINTADO, sueltas de la malla: recorre la
        /// lista y pinta cada orden con su textura y su mezcla (aditiva para
        /// el sol y sus halos, alfa normal para las caras). El sol siempre va
        /// por índices; las caras, por triángulos sueltos o —si «carasIndexadas»—
        /// por el índice seguido (0, 1, 2, 3…): los dos caminos que la sonda
        /// pone a prueba. «filtro» deja pintar solo algunas órdenes (la sonda
        /// mide la ventana, el marco, las caras, el sol y los halos por
        /// separado); en la malla de verdad vale null.
        /// Sin prueba de profundidad: el orden de atrás hacia delante ya la
        /// suple y evita el recorte de caras que se cruzan.
        /// </summary>
        internal static void PintarOrdenes(GraphicsDevice gd, BasicEffect efecto, VertexPositionColorTexture[] vertices,
            OrdenDePintado[] orden, int ordenes, in TexturasDelCuboTardio texturas, short[] indicesDelSol,
            short[] indicesSeguidos, bool carasIndexadas, Func<OrdenDePintado, bool> filtro)
        {
            gd.DepthStencilState = DepthStencilState.None;
            gd.RasterizerState = RasterizerState.CullNone;
            gd.SamplerStates[0] = SamplerState.LinearWrap;
            int triangulosDelSol = indicesDelSol.Length / 3;
            for (int i = 0; i < ordenes; i++)
            {
                OrdenDePintado o = orden[i];
                if (filtro != null && !filtro(o)) continue;
                gd.BlendState = o.Aditivo ? BlendState.Additive : BlendState.NonPremultiplied;
                efecto.Texture = texturas.Texture(o.Textura);
                foreach (EffectPass pass in efecto.CurrentTechnique.Passes)
                {
                    pass.Apply();
                    if (o.Esfera)
                        gd.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, o.Desde, o.Vertices,
                            indicesDelSol, 0, triangulosDelSol);
                    else if (carasIndexadas)
                        gd.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, o.Desde, o.Vertices,
                            indicesSeguidos, 0, o.Vertices / 3);
                    else
                        gd.DrawUserPrimitives(PrimitiveType.TriangleList, vertices, o.Desde, o.Vertices / 3);
                }
            }
        }

        /// <summary>
        /// EL PLANO (la vía 2D de repuesto). Cada cara, en el orden de atrás
        /// hacia delante, se parte en Divisiones×Divisiones celdas: cada celda es
        /// un cuadrilátero de la misma ventana (espacio y luego estrellas, con
        /// sus coordenadas de paralaje) y encima va el marco de la cara entera.
        /// v6.229 — EL SOL DENTRO DEL CUBO (la carta: «el sol debe estar
        /// dentro del cubo, detrás de las caras que están frente al jugador y
        /// delante de las que están detrás del sol»): primero se pintan las
        /// caras LEJANAS (las que quedan más atrás que el sol), después el
        /// disco del sol y al final las CERCANAS — hasta la v6.228 el disco
        /// iba al final, por encima del cubo entero.
        /// </summary>
        private static void DibujarPlano(in PosturaDelCuboTardio postura, EscenaDelCuboTardio escena,
            in TexturasDelCuboTardio texturas, Vector2 centro)
        {
            SpriteBatch sb = Main.spriteBatch;
            Matrix matriz = Main.GameViewMatrix.TransformationMatrix;
            float encendido = MathHelper.Clamp(postura.Brillo, 0f, 1f);

            // LA FRONTERA DEL SOL: la misma regla que la malla (una cara está
            // detrás del sol si su centro se aleja de la cámara más que él).
            int lejanas = 0;
            while (lejanas < GeometriaDelCuboTardio.Caras
                   && escena.Caras[escena.Orden[lejanas]].Profundidad > escena.ProfundidadDelSol)
                lejanas++;

            for (int i = 0; i < lejanas; i++)
                PintarCaraPlana(sb, escena.Caras[escena.Orden[i]], matriz, in postura, in texturas, centro, encendido);
            DibujarDisco(in postura, in texturas, centro, matriz);
            for (int i = lejanas; i < GeometriaDelCuboTardio.Caras; i++)
                PintarCaraPlana(sb, escena.Caras[escena.Orden[i]], matriz, in postura, in texturas, centro, encendido);
        }

        /// <summary>Una cara de la vía 2D: sus celdas de ventana (espacio y
        /// estrellas con paralaje) y su marco encima.</summary>
        private static void PintarCaraPlana(SpriteBatch sb, in CaraProyectada cara, Matrix matriz,
            in PosturaDelCuboTardio postura, in TexturasDelCuboTardio texturas, Vector2 centro, float encendido)
        {
            Color colorDeVentana = GeometriaDelCuboTardio.ColorDeVentana(in cara, encendido);
            Color colorDeEstrellas = GeometriaDelCuboTardio.ColorDeEstrellas(in cara);
            Color colorDeMarco = GeometriaDelCuboTardio.ColorDeMarco(in cara, encendido);

            for (int fila = 0; fila < Divisiones; fila++)
            {
                for (int columna = 0; columna < Divisiones; columna++)
                {
                    float s = (float)fila / Divisiones;
                    float s2 = (float)(fila + 1) / Divisiones;
                    float t = (float)columna / Divisiones;
                    float t2 = (float)(columna + 1) / Divisiones;
                    Vector2 v0 = GeometriaDelCuboTardio.PuntoDeCelda(in cara, s, t);
                    Vector2 v1 = GeometriaDelCuboTardio.PuntoDeCelda(in cara, s2, t);
                    Vector2 v3 = GeometriaDelCuboTardio.PuntoDeCelda(in cara, s, t2);
                    Vector2 a = Vector2.Transform(v0, matriz);
                    Vector2 b = Vector2.Transform(v1, matriz);
                    Vector2 d = Vector2.Transform(v3, matriz);

                    Vector2 ua = GeometriaDelCuboTardio.UvDeVentana(v0, centro, postura.Deriva, GeometriaDelCuboTardio.LadoDelEspacio);
                    Vector2 ub = GeometriaDelCuboTardio.UvDeVentana(v1, centro, postura.Deriva, GeometriaDelCuboTardio.LadoDelEspacio);
                    Vector2 ud = GeometriaDelCuboTardio.UvDeVentana(v3, centro, postura.Deriva, GeometriaDelCuboTardio.LadoDelEspacio);
                    if (texturas.Espacio != null)
                        DibujarCelda(sb, texturas.Espacio, a, b, d, ua, ub, ud, colorDeVentana);

                    // El paralaje: las estrellas viajan al doble que la nebulosa.
                    ua = GeometriaDelCuboTardio.UvDeVentana(v0, centro, postura.Deriva * 1.8f, GeometriaDelCuboTardio.LadoDeLasEstrellas);
                    ub = GeometriaDelCuboTardio.UvDeVentana(v1, centro, postura.Deriva * 1.8f, GeometriaDelCuboTardio.LadoDeLasEstrellas);
                    ud = GeometriaDelCuboTardio.UvDeVentana(v3, centro, postura.Deriva * 1.8f, GeometriaDelCuboTardio.LadoDeLasEstrellas);
                    if (texturas.Estrellas != null)
                        DibujarCelda(sb, texturas.Estrellas, a, b, d, ua, ub, ud, colorDeEstrellas);
                }
            }

            if (texturas.Marco != null)
            {
                Vector2 a = Vector2.Transform(cara.Pantalla0, matriz);
                Vector2 b = Vector2.Transform(cara.Pantalla1, matriz);
                Vector2 d = Vector2.Transform(cara.Pantalla3, matriz);
                DibujarCelda(sb, texturas.Marco, a, b, d, Vector2.Zero, Vector2.UnitX, Vector2.UnitY, colorDeMarco);
            }
        }

        /// <summary>El sol de la vía 2D: el disco del proyectil girado al
        /// compás (v6.229 — el PNG nuevo, blanco-azul-morado).</summary>
        private static void DibujarDisco(in PosturaDelCuboTardio postura, in TexturasDelCuboTardio texturas,
            Vector2 centro, Matrix matriz)
        {
            if (texturas.Disco == null || texturas.Disco.IsDisposed) return;
            Vector2 sitio = Vector2.Transform(centro, matriz);
            float escala = postura.Radio * 2f / texturas.Disco.Width;
            SpriteBatch sb = Main.spriteBatch;
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone);
            sb.Draw(texturas.Disco, sitio, null, Color.White, postura.GiroDelSol,
                new Vector2(texturas.Disco.Width, texturas.Disco.Height) * 0.5f,
                escala * (1f + postura.Brillo * 0.3f), SpriteEffects.None, 0f);
            sb.End();
        }

        /// <summary>
        /// Una CELDA de la vía 2D: el trozo de textura que va de ua a ub en X
        /// y de ua a ud en Y, estirado sobre el cuadrilátero de esquinas a
        /// (arriba-izquierda), b (arriba-derecha) y d (abajo-izquierda), con
        /// el tinte «color». Se hace con un lote inmediato y una matriz: el
        /// SpriteBatch dibuja el rectángulo de origen y la matriz lo sesga
        /// hasta las cuatro esquinas en pantalla.
        ///
        /// v6.226 — LA UV SE ENVUELVE ANTES DE USARLA: la deriva del paralaje
        /// es ABSOLUTA (centroMundo / 384: en un mundo grande llega a 40+), y
        /// un sourceRectangle de (u·ancho) px con u = 43 caía fuera de la
        /// textura: LA CELDA NO SE PINTABA y el cubo quedaba reducido a su
        /// sol (la carta: «no se ve 3d, solo una bolita»). El envoltorio
        /// (mod 1) es el que la malla hace de verdad con LinearWrap: la
        /// ventana muestra la MISMA porción de nebulosa en cualquier esquina
        /// del mundo.
        /// </summary>
        private static void DibujarCelda(SpriteBatch sb, Texture2D textura, Vector2 a, Vector2 b, Vector2 d,
            Vector2 ua, Vector2 ub, Vector2 ud, Color color)
        {
            float du = ub.X - ua.X;
            float dv = ud.Y - ua.Y;
            if (MathF.Abs(du) < 0.0001f || MathF.Abs(dv) < 0.0001f) return;

            // EL ENVOLTORIO: la base común (ua plegada a 0..1) y el trozo
            // (ub−ua) intacto; esquina y matriz se calculan sobre el papel
            // plegado, así el rect de origen siempre vive dentro de la textura.
            Vector2 uaPliegue = new Vector2(ua.X - MathF.Floor(ua.X), ua.Y - MathF.Floor(ua.Y));

            // El rectángulo de origen, en píxeles de textura (1 como mínimo para no dibujar nada vacío).
            int x = (int)MathF.Floor(uaPliegue.X * textura.Width);
            int y = (int)MathF.Floor(uaPliegue.Y * textura.Height);
            int ancho = Math.Max(1, (int)MathF.Floor((uaPliegue.X + du) * textura.Width) - x);
            int alto = Math.Max(1, (int)MathF.Floor((uaPliegue.Y + dv) * textura.Height) - y);
            if (x < 0) { ancho += x; x = 0; }
            if (y < 0) { alto += y; y = 0; }
            if (x + ancho > textura.Width) ancho = textura.Width - x;
            if (y + alto > textura.Height) alto = textura.Height - y;
            if (ancho <= 0 || alto <= 0) return;
            Rectangle origen = new Rectangle(x, y, ancho, alto);

            // Dónde cae en pantalla la esquina del rectángulo de origen (ua no suele ser un píxel exacto).
            Vector2 esquina = a + (b - a) * ((x / (float)textura.Width - uaPliegue.X) / du)
                                + (d - a) * ((y / (float)textura.Height - uaPliegue.Y) / dv);

            Matrix matriz = Matrix.Identity;
            matriz.M11 = (b.X - a.X) / (du * textura.Width);
            matriz.M12 = (b.Y - a.Y) / (du * textura.Width);
            matriz.M21 = (d.X - a.X) / (dv * textura.Height);
            matriz.M22 = (d.Y - a.Y) / (dv * textura.Height);
            matriz.M41 = esquina.X;
            matriz.M42 = esquina.Y;

            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearWrap,
                DepthStencilState.None, RasterizerState.CullNone, null, matriz);
            sb.Draw(textura, Vector2.Zero, origen, color, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
            sb.End();
        }
    }
}
