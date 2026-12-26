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
    /// TexturasDelCuboSolar — v6.224 — las texturas que pinta el cubo del
    /// Cubo Solar. Las pide el proyectil una sola vez (CargarTexturas) y
    /// desde entonces vive aquí: pedir un recurso a cada fotograma es lo que
    /// encarece un dibujo.
    /// </summary>
    public struct TexturasDelCuboSolar
    {
        /// <summary>La nebulosa que se ve por las ventanas de las caras (el fondo, con paralaje lento).</summary>
        public Texture2D Espacio;

        /// <summary>El campo de estrellas (paralaje al doble de velocidad que la nebulosa).</summary>
        public Texture2D Estrellas;

        /// <summary>El filete que encuadra cada cara.</summary>
        public Texture2D Marco;

        /// <summary>
        /// La textura número «indice» de la lista de GeometriaDelCuboSolar
        /// (0 espacio, 1 estrellas, 2 marco): es el número que trae cada
        /// orden de pintado. El sol rúnico y sus dos anillos NO van por la
        /// malla: los pinta el mod, con su propio cuerpo de plasma.
        /// </summary>
        public Texture2D Texture(int indice)
        {
            return indice switch
            {
                0 => Espacio,
                1 => Estrellas,
                _ => Marco,
            };
        }

        /// <summary>
        /// ¿Están cargadas y vivas las tres texturas de la malla 3D? Si no se
        /// cumplen, la malla no arranca (DibujarMalla lo exige) y no hay
        /// dibujos a medias con un hueco.
        /// </summary>
        public bool Completas()
        {
            return Espacio != null && Estrellas != null && Marco != null
                && !Espacio.IsDisposed && !Estrellas.IsDisposed && !Marco.IsDisposed;
        }
    }

    /// <summary>
    /// PintorDelCuboSolar — v6.224 — LA PINTURA del cubo del Cubo Solar
    /// Tardío. La escena la calcula GeometriaDelCuboSolar (las seis caras, la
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
    public static class PintorDelCuboSolar
    {
        private static BasicEffect _efecto;

        private static VertexPositionColorTexture[] _vertices;

        private static OrdenDePintado[] _orden;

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
        /// alterna SondaDelCuboSolar.AlternarConLaTecla; no cuenta como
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
        /// SondaDelCuboSolar.Correr al terminar de medir).</summary>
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
            int capacidadDeVertices = GeometriaDelCuboSolar.CapacidadDeVertices;
            if (_vertices == null || _vertices.Length < capacidadDeVertices || _orden == null)
            {
                _vertices = new VertexPositionColorTexture[capacidadDeVertices];
                _orden = new OrdenDePintado[GeometriaDelCuboSolar.CapacidadDeOrdenes];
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
        public static bool FueraDePantalla(EscenaDelCuboSolar escena, Matrix matrizDelJuego, int ancho, int alto)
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
        public static void Dibujar(in PosturaDelCuboSolar postura, EscenaDelCuboSolar escena,
            in TexturasDelCuboSolar texturas, Vector2 centro, bool fueraDePantalla, int semilla)
        {
            UsoLaMalla = false;
            if (fueraDePantalla) return;
            AsegurarBuffer();
            // v6.227 — LA VÍA SE ELIGUE: la malla solo se intenta si no está
            // rota, si el jugador no la forzó (F9 o la configuración) y si la
            // sonda no la dio por ciega en este equipo.
            bool forzado = ForzarVia2D || ConfiguracionDeAethon.CuboSolarVaPorLaVia2D();
            string razon = _mallaRota ? " tras un fallo de la malla"
                : forzado ? " (forzada por el jugador)"
                : MallaCiega ? " (la sonda midió que la malla no pinta en este equipo)" : "";
            if (!_mallaRota && !forzado && !MallaCiega)
            {
                try
                {
                    DibujarMalla(in postura, escena, in texturas, centro, semilla);
                    UsoLaMalla = true;
                    return;
                }
                catch (Exception ex)
                {
                    RegistroSistema.Fallo("PintorDelCuboSolar (malla 3D): se sigue por la vía 2D", ex);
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
                RegistroSistema.Aviso("PintorDelCuboSolar: la malla 3D no se dibujó en esta sesión",
                    "el cubo del Cubo Solar se pinta por la vía 2D (SpriteBatch)" + razon);
            }
            DibujarPlano(in postura, escena, in texturas, centro, semilla);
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
        private static void Telemetria(EscenaDelCuboSolar escena, in TexturasDelCuboSolar texturas, Vector2 centro, int ordenes)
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
                .Append(" sol=runico")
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
            RegistroSistema.Telemetria("CuboSolar/telemetria", linea.ToString());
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
        /// LA MALLA, EN DOS TANDAS — v6.231, LA CARTA: «debes usar un sol
        /// rúnico de los que tiene el mod […] el anillo rúnico del sol debe
        /// ir fuera de la geometría, teniendo ambos 2 anillos rúnicos
        /// solares». GeometriaDelCuboSolar.Ordenar llena _vertices con las
        /// caras y dice en escena.LimiteDeLejos dónde acaban las LEJANAS;
        /// aquí se pinta la tanda de las lejanas, DESPUÉS el sol rúnico del
        /// mod (2D, su cuerpo de plasma con la paleta de la casa) y al final
        /// la tanda de las cercanas — el sol sigue viviendo DENTRO del cubo,
        /// detrás de las caras que miran al jugador. Los DOS ANILLOS RÚNICOS
        /// arden POR FUERA, al final de todo. Sin prueba de profundidad: el
        /// orden de atrás hacia delante ya la suple.
        /// </summary>
        private static void DibujarMalla(in PosturaDelCuboSolar postura, EscenaDelCuboSolar escena,
            in TexturasDelCuboSolar texturas, Vector2 centro, int semilla)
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

            int ordenes = GeometriaDelCuboSolar.Ordenar(in postura, escena, centro, _vertices, _orden);
            int limite = escena.LimiteDeLejos;

            // v6.227 — El pintado vive en PintarOrdenes (la sonda lo reutiliza
            // para medir la malla en un lienzo aparte).
            PintarOrdenes(gd, _efecto, _vertices, _orden, 0, limite, in texturas, _indicesSeguidos, CarasIndexadas, null);

            // EL SOL RÚNICO DEL MOD — entre las dos tandas, DENTRO del cubo.
            // v6.233 — la ESPALDA de los anillos, DETRÁS de la figura.
            DibujarAnillosRunicos(in postura, semilla, false);
            DibujarSolRunico(in postura, centro);

            PintarOrdenes(gd, _efecto, _vertices, _orden, limite, ordenes, in texturas, _indicesSeguidos, CarasIndexadas, null);

            // LOS DOS ANILLOS RÚNICOS SOLARES — POR FUERA de la geometría.
            DibujarAnillosRunicos(in postura, semilla, true);   // v6.233 — el FRENTE, delante de todo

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
                    RegistroSistema.Telemetria("CuboSolar/telemetria", "NO CONCLUYENTE: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        /// <summary>
        /// v6.227 → v6.231 — LAS ÓRDENES DE PINTADO, sueltas de la malla:
        /// pinta las órdenes del rango [desde, hasta) con su textura y su
        /// mezcla (aditiva para el fuego de las caras, alfa normal para las
        /// ventanas). Las caras van por triángulos sueltos o —si
        /// «carasIndexadas»— por el índice seguido (0, 1, 2, 3…): los dos
        /// caminos que la sonda pone a prueba. «filtro» deja pintar solo
        /// algunas órdenes (la sonda mide la ventana y el marco por
        /// separado); en la malla de verdad vale null. Sin prueba de
        /// profundidad: el orden de atrás hacia delante ya la suple.
        /// </summary>
        internal static void PintarOrdenes(GraphicsDevice gd, BasicEffect efecto, VertexPositionColorTexture[] vertices,
            OrdenDePintado[] orden, int desde, int hasta, in TexturasDelCuboSolar texturas,
            short[] indicesSeguidos, bool carasIndexadas, Func<OrdenDePintado, bool> filtro)
        {
            gd.DepthStencilState = DepthStencilState.None;
            gd.RasterizerState = RasterizerState.CullNone;
            gd.SamplerStates[0] = SamplerState.LinearWrap;
            for (int i = desde; i < hasta; i++)
            {
                OrdenDePintado o = orden[i];
                if (filtro != null && !filtro(o)) continue;
                gd.BlendState = o.Aditivo ? BlendState.Additive : BlendState.NonPremultiplied;
                efecto.Texture = texturas.Texture(o.Textura);
                foreach (EffectPass pass in efecto.CurrentTechnique.Passes)
                {
                    pass.Apply();
                    if (carasIndexadas)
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
        /// v6.229 — EL SOL DENTRO DEL CUBO: primero se pintan las caras
        /// LEJANAS, después el sol y al final las CERCANAS.
        /// v6.231 — el sol es EL RÚNICO DEL MOD (la carta) y sus DOS ANILLOS
        /// RÚNICOS arden al final, POR FUERA de la geometría.
        /// </summary>
        private static void DibujarPlano(in PosturaDelCuboSolar postura, EscenaDelCuboSolar escena,
            in TexturasDelCuboSolar texturas, Vector2 centro, int semilla)
        {
            SpriteBatch sb = Main.spriteBatch;
            Matrix matriz = Main.GameViewMatrix.TransformationMatrix;
            float encendido = MathHelper.Clamp(postura.Brillo, 0f, 1f);

            // LA FRONTERA DEL SOL: la misma regla que la malla (una cara está
            // detrás del sol si su centro se aleja de la cámara más que él).
            int lejanas = 0;
            while (lejanas < GeometriaDelCuboSolar.Caras
                   && escena.Caras[escena.Orden[lejanas]].Profundidad > escena.ProfundidadDelSol)
                lejanas++;

            for (int i = 0; i < lejanas; i++)
                PintarCaraPlana(sb, escena.Caras[escena.Orden[i]], matriz, in postura, in texturas, centro, encendido);
            // v6.233 — la ESPALDA de los anillos, DETRÁS de la figura.
            DibujarAnillosRunicos(in postura, semilla, false);
            DibujarSolRunico(in postura, centro);
            for (int i = lejanas; i < GeometriaDelCuboSolar.Caras; i++)
                PintarCaraPlana(sb, escena.Caras[escena.Orden[i]], matriz, in postura, in texturas, centro, encendido);
            DibujarAnillosRunicos(in postura, semilla, true);   // v6.233 — el FRENTE, delante de todo
        }

        /// <summary>Una cara de la vía 2D: sus celdas de ventana (espacio y
        /// estrellas con paralaje) y su marco encima.</summary>
        private static void PintarCaraPlana(SpriteBatch sb, in CaraProyectada cara, Matrix matriz,
            in PosturaDelCuboSolar postura, in TexturasDelCuboSolar texturas, Vector2 centro, float encendido)
        {
            Color colorDeVentana = GeometriaDelCuboSolar.ColorDeVentana(in cara, GeometriaDelCuboSolar.EncendidoDe(in cara, in postura, encendido));
            Color colorDeEstrellas = GeometriaDelCuboSolar.ColorDeEstrellas(in cara);
            Color colorDeMarco = GeometriaDelCuboSolar.ColorDeMarco(in cara, GeometriaDelCuboSolar.EncendidoDe(in cara, in postura, encendido));

            for (int fila = 0; fila < Divisiones; fila++)
            {
                for (int columna = 0; columna < Divisiones; columna++)
                {
                    float s = (float)fila / Divisiones;
                    float s2 = (float)(fila + 1) / Divisiones;
                    float t = (float)columna / Divisiones;
                    float t2 = (float)(columna + 1) / Divisiones;
                    Vector2 v0 = GeometriaDelCuboSolar.PuntoDeCelda(in cara, s, t);
                    Vector2 v1 = GeometriaDelCuboSolar.PuntoDeCelda(in cara, s2, t);
                    Vector2 v3 = GeometriaDelCuboSolar.PuntoDeCelda(in cara, s, t2);
                    Vector2 a = Vector2.Transform(v0, matriz);
                    Vector2 b = Vector2.Transform(v1, matriz);
                    Vector2 d = Vector2.Transform(v3, matriz);

                    Vector2 ua = GeometriaDelCuboSolar.UvDeVentana(v0, centro, postura.Deriva, GeometriaDelCuboSolar.LadoDelEspacio);
                    Vector2 ub = GeometriaDelCuboSolar.UvDeVentana(v1, centro, postura.Deriva, GeometriaDelCuboSolar.LadoDelEspacio);
                    Vector2 ud = GeometriaDelCuboSolar.UvDeVentana(v3, centro, postura.Deriva, GeometriaDelCuboSolar.LadoDelEspacio);
                    if (texturas.Espacio != null)
                        DibujarCelda(sb, texturas.Espacio, a, b, d, ua, ub, ud, colorDeVentana);

                    // El paralaje: las estrellas viajan al doble que la nebulosa.
                    ua = GeometriaDelCuboSolar.UvDeVentana(v0, centro, postura.Deriva * 1.8f, GeometriaDelCuboSolar.LadoDeLasEstrellas);
                    ub = GeometriaDelCuboSolar.UvDeVentana(v1, centro, postura.Deriva * 1.8f, GeometriaDelCuboSolar.LadoDeLasEstrellas);
                    ud = GeometriaDelCuboSolar.UvDeVentana(v3, centro, postura.Deriva * 1.8f, GeometriaDelCuboSolar.LadoDeLasEstrellas);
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

        /// <summary>
        /// EL SOL RÚNICO DEL MOD (v6.231, la carta: «en ambos casos usas una
        /// esfera en 3d para representar el sol, eso está mal, debes usar un
        /// sol rúnico de los que tiene el mod»): el cuerpo de plasma de la
        /// familia de los soles rúnicos — su disco dendrítico girando y su
        /// resplandor profundo — vestido con LA PALETA DE LA CASA (blanco al
        /// centro, azul en el medio, morado en el limbo, la de siempre). Sin
        /// el aura ancha del sol grande: aquí nada debe sobresalir de las
        /// caras; el resplandor íntimo (menos de dos radios) se queda dentro.
        /// La pintan por igual la vía de la malla (entre las dos tandas) y la
        /// vía 2D.
        /// </summary>
        private static void DibujarSolRunico(in PosturaDelCuboSolar postura, Vector2 centro)
        {
            if (postura.Radio < 1f) return;
            try
            {
                RenderizadorDeSolRunico.DrawSunBody(centro, postura.Radio, postura.GiroDelSol,
                    Main.GlobalTimeWrappedHourly,
                    GeometriaDelCuboSolar.SolBlanco, GeometriaDelCuboSolar.SolAzul, GeometriaDelCuboSolar.SolMorado,
                    new Color(190, 215, 255), new Color(150, 100, 235), new Color(200, 220, 255),
                    spinMul: 0.9f, alphaMul: 1f, conAura: false, conBackglow: true);
            }
            catch (Exception ex)
            {
                RegistroSistema.Fallo("PintorDelCuboSolar: el sol rúnico no se pintó", ex);
            }
        }

        /// <summary>
        /// LOS DOS ANILLOS RÚNICOS SOLARES (v6.231, la carta: «el anillo
        /// rúnico del sol debe ir fuera de la geometría del cubo y del
        /// dodecaedro, teniendo ambos 2 anillos rúnicos solares»): el sistema
        /// de anillos del mod — DOS anillos de glifos, cada uno en su propio
        /// plano orbital y con GIRO ALTERNO — abrazando la figura POR FUERA:
        /// el primero calza con el alcance de las caras y el segundo queda
        /// aún más afuera. Siguen al cubo también cuando se cierra (se ciñen
        /// con él) y en el estallido respiran con la apertura.
        /// </summary>
        // v6.233 — LOS ANILLOS A MITADES: «frente» = false pinta la ESPALDA de
        // cada órbita (antes de la tanda lejana) y «frente» = true el FRENTE
        // (después de la cercana): una parte del anillo queda encima de la
        // figura y la otra detrás — se ve en 3D.
        private static void DibujarAnillosRunicos(in PosturaDelCuboSolar postura, int semilla, bool frente)
        {
            // el alcance de las caras: la distancia del centro al borde de un
            // panel; los anillos se calzan con él (RingA(0) = 1,62·base)
            float alcance = postura.Despegue + postura.Lado * 0.5f;
            float baseDeAnillos = alcance / LibreriaDeSigilos.RingA(0);
            Vector2 centroMundo = postura.Deriva * GeometriaDelCuboSolar.RecorridoDeLaDeriva;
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
                RegistroSistema.Fallo("PintorDelCuboSolar: los anillos rúnicos no se pintaron", ex);
            }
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
