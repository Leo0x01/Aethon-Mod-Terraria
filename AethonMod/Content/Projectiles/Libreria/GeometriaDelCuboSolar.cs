using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// PosturaDelCuboSolar — v6.224 — TODO lo que cambia de un fotograma a
    /// otro en el cubo del Cubo Solar (lo llena el proyectil según su
    /// fase). Las unidades son píxeles de mundo y radianes.
    /// </summary>
    public struct PosturaDelCuboSolar
    {
        /// <summary>Giro alrededor del eje vertical: el compás del péndulo.</summary>
        public float Giro;

        /// <summary>Cabeceo: inclinación adelante/atrás del conjunto.</summary>
        public float Cabeceo;

        /// <summary>Alabeo: vuelco lateral del conjunto.</summary>
        public float Alabeo;

        /// <summary>Distancia del centro a cada panel (abierta, o acercándose al sol).</summary>
        public float Despegue;

        /// <summary>Lado del panel.</summary>
        public float Lado;

        /// <summary>Radio del sol (late con el compás).</summary>
        public float Radio;

        /// <summary>Cierre: 0 abierto … 1 cerrado sobre el sol.</summary>
        public float Cierre;

        /// <summary>Brillo: 0 … 1 (la fase previa al estallido: enciende todo).</summary>
        public float Brillo;

        /// <summary>Giros del sol sobre sí mismo (radianes): su superficie da vueltas.</summary>
        public float GiroDelSol;

        /// <summary>Desplazamiento (en texturas completas) del espacio que
        /// enseñan las ventanas: el cubo viaja y el fondo se corre despacio.</summary>
        public Vector2 Deriva;
    }

    /// <summary>
    /// CaraProyectada — una de las seis caras del cubo ya girada y
    /// proyectada: las esquinas en el espacio del modelo (para la GPU), las
    /// esquinas en píxeles lógicos de pantalla (para la vía 2D y los límites)
    /// y su profundidad.
    /// </summary>
    public struct CaraProyectada
    {
        public int Indice;
        public Vector3 Esquina0, Esquina1, Esquina2, Esquina3;
        public Vector2 Pantalla0, Pantalla1, Pantalla2, Pantalla3;
        public Vector3 Normal;
        public Vector3 Centro;
        public float Profundidad;
        public bool Frontal;
        public Color Tinte;
    }

    /// <summary>La escena de un fotograma: matrices, caras ordenadas de lejos a
    /// cerca y los ejes de la cámara (los carteles del sol miran a la cámara).</summary>
    public sealed class EscenaDelCuboSolar
    {
        public readonly CaraProyectada[] Caras = new CaraProyectada[GeometriaDelCuboSolar.Caras];
        public readonly int[] Orden = new int[GeometriaDelCuboSolar.Caras];
        public Matrix Vista;
        public Matrix Proyeccion;
        public Vector3 Ojo;
        public Vector3 Derecha;
        public Vector3 Arriba;
        public float ProfundidadDelSol;
        public Vector2 Minimo;
        public Vector2 Maximo;
    }

    /// <summary>
    /// EsferaDelSolVieja — la esfera de verdad del sol: (anillos+1)·(segmentos+1)
    /// vértices sobre la esfera unidad, con su normal (el mismo punto), sus UV
    /// (repetición horizontal sin costura) y los índices de los triángulos.
    /// </summary>
    public sealed class EsferaDelSolVieja
    {
        public readonly Vector3[] Normales;
        public readonly Vector2[] Uvs;
        public readonly short[] Indices;
        public int Vertices => Normales.Length;
        public int Triangulos => Indices.Length / 3;
        public int Anillos;
        public int Segmentos;

        internal EsferaDelSolVieja(Vector3[] normales, Vector2[] uvs, short[] indices, int anillos, int segmentos)
        {
            Normales = normales;
            Uvs = uvs;
            Indices = indices;
            Anillos = anillos;
            Segmentos = segmentos;
        }
    }

    /// <summary>
    /// OrdenDePintado — una orden de dibujo tal y como la recibe la GPU:
    /// qué textura, con qué mezcla, desde qué vértice y cuántos (triángulos
    /// sueltos; la esfera lleva los índices de su malla).
    /// </summary>
    public struct OrdenDePintado
    {
        public int Textura;
        public bool Aditivo;
        public int Desde;
        public int Vertices;
        public bool Esfera;

        public OrdenDePintado(int textura, bool aditivo, int desde, int vertices, bool esfera = false)
        {
            Textura = textura;
            Aditivo = aditivo;
            Desde = desde;
            Vertices = vertices;
            Esfera = esfera;
        }
    }

    /// <summary>
    /// GeometriaDelCuboSolar — v6.224 — LA GEOMETRÍA del cubo del Cubo Solar
    /// Tardío: números, matrices y la lista de vértices; NADA de GPU ni de
    /// Terraria. Por eso el espejo offline (scripts/dotnet_espejo_cubo3d_v6224)
    /// compila ESTE MISMO archivo contra el FNA.dll real del tModLoader y
    /// rasteriza por software EXACTAMENTE los vértices, colores y órdenes que
    /// pinta el juego (el sandbox no tiene GPU: esta es la prueba).
    ///
    /// EL MODELO (leído en el FNA.dll y en el ReLogic reales, no de memoria):
    /// el tModLoader dibuja los sprites en «píxeles lógicos» (mundo −
    /// screenPosition) y la matriz GameViewMatrix los lleva a píxeles del
    /// dispositivo con el zoom centrado (SpriteViewMatrix.Rebuild:
    /// traslación(0,0039)·giros·T(−t)·Escala(zoom), t = tamaño/2 − tamaño/2/zoom).
    /// Aquí el cubo y el sol se proyectan a esos MISMOS píxeles lógicos (una
    /// unidad de modelo = un píxel en el plano del centro: la cámara está a
    /// 360 px y el divisor es 360) y la matriz del juego entra después, así el
    /// cubo se ve igual a cualquier zoom y en su sitio junto a los sprites.
    ///
    /// EL ESPACIO DEL MODELO: x a la derecha, y hacia abajo (como la pantalla),
    /// z hacia el jugador. La cámara está arriba y delante (32°) mirando al
    /// centro; su matriz de vista se escribe a mano con los ejes derecha /
    /// arriba / hacia atrás para que +x salga a la derecha y la cara de arriba
    /// (−y) salga arriba, sin espejo.
    ///
    /// LA CADENA (convención de vectores renglón, v·M): modelo → vista →
    /// proyección propia → pantalla lógica → matriz del juego → ventana.
    /// La proyección propia es homogénea: x' = x·360 + cx·w (w = −z de
    /// vista); así el zoom y la sacudida del juego entran ANTES de dividir y
    /// el resultado es el de un sprite en la misma posición.
    /// El z' se fija a 0,5·w (dentro del rango de recorte de Direct3D [0,1]
    /// y de Vulkan/OpenGL [−1,1]; no hay prueba de profundidad, así que no
    /// hace falta profundidad: el orden de pintado lo da la CPU).
    /// </summary>
    public static class GeometriaDelCuboSolar
    {
        public const int Caras = 6;

        /// <summary>Lado de cada panel abierto (px de mundo): 105 — v6.229,
        /// la carta pidió el cubo «al menos un 50 % más grande» (era 70 en la
        /// v6.225): el cubo entero ronda los 200 px, CINCO veces el jugador
        /// (42 px).</summary>
        public const float LadoDeCara = 105f;

        /// <summary>Distancia del centro a cada panel abierto: medio lado
        /// (52,5) más 18 de separación — los huecos del cubo «explotado» de
        /// la referencia se ven a este tamaño.</summary>
        public const float DespegueAbierto = 70.5f;

        /// <summary>Distancia del centro a cada panel al cerrar: se pegan al
        /// sol (el sol los tapa con su brillo).</summary>
        public const float DespegueCerrado = 39f;

        /// <summary>Los paneles encogen al cerrar.</summary>
        public const float EscalaAlCerrar = 0.60f;

        /// <summary>Radio del sol (102 px de diámetro): v6.229 — el cubo
        /// entero creció un 50 % y el sol con él (era 34): blanco al centro,
        /// azul en el medio y MORADO en el limbo (la carta: «que sea uno
        /// blanco, azul, morado»), más grande que la ventana de cualquier
        /// panel.</summary>
        public const float RadioDelSol = 51f;

        /// <summary>Distancia de la cámara al centro del cubo (px): creció
        /// con el cubo (era 240) para que la perspectiva se vea igual, solo
        /// que más grande.</summary>
        public const float DistanciaDeLaCamara = 360f;

        /// <summary>Inclinación de la cámara (32°): mira desde arriba y de
        /// frente — el aspecto isométrico de la referencia.</summary>
        public const float InclinacionDeLaCamara = 0.56f;

        /// <summary>Los píxeles lógicos que cubre una textura de espacio.</summary>
        public const float LadoDelEspacio = 230f;

        /// <summary>Los píxeles lógicos que cubre una textura de estrellas.</summary>
        public const float LadoDeLasEstrellas = 148f;

        /// <summary>El ángulo de reposo del cubo: visto por la esquina, como
        /// en la referencia (dos paneles a los lados y el de arriba en rombo).</summary>
        public const float GiroDeEsquina = MathF.PI / 4f;

        /// <summary>Lo que tarda el cubo en cerrarse (ticks) y lo que brilla antes de estallar.</summary>
        public const int DuracionDelCierre = 30;

        public const int DuracionDelBrillo = 18;

        /// <summary>El péndulo del cubo solar: giro del cubo 45° ± 26°.</summary>
        public const float RitmoDelPendulo = 0.035f;

        public const float VaivenDelPendulo = 0.454f;

        /// <summary>El sol gira sobre sí mismo (radianes por tick).</summary>
        public const float GiroDelSolPorTick = 0.05f;

        /// <summary>El espacio de las ventanas se corre una textura completa cada
        /// tantos píxeles de mundo (el paralaje).</summary>
        public const float RecorridoDeLaDeriva = 384f;

        /// <summary>
        /// LA POSTURA de un fotograma según la fase del proyectil (la misma
        /// fórmula en el juego y en el espejo): el péndulo se para al cerrar
        /// (la amplitud del giro baja con el cierre, sin saltos), el sol late
        /// con la edad y crece al cerrar y al brillar. «fase»: 0 deriva,
        /// 1 cierre, 2 brillo; «reloj» los ticks de la fase; «edad» los ticks
        /// totales; «cierreDeAi» el avance del cierre (ai[2]).
        /// </summary>
        public static PosturaDelCuboSolar Postura(float fase, float reloj, float edad, float cierreDeAi, Vector2 centroMundo)
        {
            float cierre = fase == 1f ? MathHelper.Clamp(cierreDeAi, 0f, 1f) : (fase >= 2f ? 1f : 0f);
            float brillo = fase == 2f ? MathHelper.Clamp(reloj / DuracionDelBrillo, 0f, 1f) : (fase >= 3f ? 1f : 0f);
            float latido = 1f + MathF.Sin(edad * 0.22f) * 0.05f;
            PosturaDelCuboSolar p = default;
            p.Giro = GiroDeEsquina + MathF.Sin(edad * RitmoDelPendulo) * VaivenDelPendulo * (1f - cierre);
            p.Cabeceo = MathF.Sin(edad * 0.021f) * 0.09f;
            p.Alabeo = MathF.Sin(edad * 0.017f + 1.3f) * 0.06f;
            p.Despegue = MathHelper.Lerp(DespegueAbierto, DespegueCerrado, cierre);
            p.Lado = MathHelper.Lerp(LadoDeCara, LadoDeCara * EscalaAlCerrar, cierre);
            p.Radio = RadioDelSol * latido * (1f + cierre * 0.25f + brillo * 0.45f);
            p.Cierre = cierre;
            p.Brillo = brillo;
            p.GiroDelSol = edad * GiroDelSolPorTick;
            p.Deriva = centroMundo / RecorridoDeLaDeriva;
            return p;
        }

        /// <summary>Las capas por cara (espacio, estrellas y marco): 6 vértices cada una.</summary>
        public const int CapasPorCara = 3;

        /// <summary>Vértices de las capas de una cara.</summary>
        public const int VerticesPorCara = CapasPorCara * 6;

        /// <summary>El primer vértice de la esfera del sol.</summary>
        public const int DesdeDelSol = Caras * VerticesPorCara;

        /// <summary>Los halos aditivos del sol (6 vértices cada uno).</summary>
        public const int Halos = 3;

        /// <summary>Textura 0: la nebulosa del espacio.</summary>
        public const int TexturaEspacio = 0;

        /// <summary>Textura 1: las estrellas.</summary>
        public const int TexturaEstrellas = 1;

        /// <summary>Textura 2: el marco de los paneles.</summary>
        public const int TexturaMarco = 2;

        /// <summary>Textura 3: la superficie del sol.</summary>
        public const int TexturaSol = 3;

        /// <summary>Textura 4: el brillo radial (los halos).</summary>
        public const int TexturaBrillo = 4;

        /// <summary>Cuántas texturas maneja la lista de órdenes.</summary>
        public const int Texturas = 5;

        /// <summary>Las seis normales de reposo (índices 0..5): arriba (−y),
        /// derecha, abajo, izquierda, frente (+z) y atrás.</summary>
        public static readonly Vector3[] Normales =
        {
            new Vector3(0f, -1f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f),
            new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -1f),
        };

        /// <summary>Las tangentes de reposo (u, v) de cada cara: con la normal
        /// forman un cuadrado de lado LadoDeCara.</summary>
        public static readonly Vector3[] TangentesU =
        {
            new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f),
            new Vector3(0f, 0f, -1f), new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f),
        };

        public static readonly Vector3[] TangentesV =
        {
            new Vector3(0f, 0f, 1f), new Vector3(0f, 1f, 0f), new Vector3(0f, 0f, -1f),
            new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, 0f),
        };

        /// <summary>Los tintes de cada panel (giran con él): v6.225 — los
        /// medidos en la imagen de referencia. El panel de ARRIBA es ámbar
        /// dorado (255,191,142 medido), un lateral es VERDE (150,250,109:
        /// el panel verde de la referencia), el trasero OSCURO (40,30,23:
        /// el hueco oscuro), los laterales ámbar y coral, el frente ámbar
        /// claro — sobre un espacio azul-violáceo.</summary>
        public static readonly Color[] Tintes =
        {
            new Color(255, 214, 128), new Color(150, 236, 150), new Color(64, 48, 38),
            new Color(255, 150, 96), new Color(255, 176, 104), new Color(255, 222, 150),
        };

        /// <summary>Color del sol en el centro (su normal mira a la cámara):
        /// v6.229 — BLANCO puro (la carta: «que sea uno blanco, azul,
        /// morado»).</summary>
        public static readonly Color SolBlanco = new Color(255, 255, 255);

        /// <summary>Color del sol en el anillo intermedio (azul claro).</summary>
        public static readonly Color SolAzul = new Color(150, 190, 255);

        /// <summary>Color del sol en el limbo (morado).</summary>
        public static readonly Color SolMorado = new Color(165, 95, 235);

        private static EsferaDelSolVieja _mallaDelSol;

        /// <summary>La malla del sol (18 segmentos × 10 anillos = 209 vértices;
        /// los 40 triángulos de los polos salen degenerados y no pintan nada).</summary>
        public static EsferaDelSolVieja EsferaDelSolVieja => _mallaDelSol ??= CrearEsferaDelSolVieja(18, 10);

        /// <summary>El color con sus canales rebajados a «f» y la alfa intacta
        /// (oscurecer sin volver translúcido: los paneles son opacos).</summary>
        public static Color Disminuir(Color c, float f)
            => new Color((byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f), c.A);

        /// <summary>El color con otra alfa.</summary>
        public static Color ConAlfa(Color c, float alfa)
            => new Color(c.R, c.G, c.B, (byte)(MathHelper.Clamp(alfa, 0f, 1f) * 255f + 0.5f));

        public static EsferaDelSolVieja CrearEsferaDelSolVieja(int segmentos, int anillos)
        {
            int columnas = segmentos + 1;
            int filas = anillos + 1;
            Vector3[] normales = new Vector3[filas * columnas];
            Vector2[] uvs = new Vector2[filas * columnas];
            for (int r = 0; r < filas; r++)
            {
                float polar = MathF.PI * r / anillos;
                float seno = MathF.Sin(polar);
                for (int s = 0; s < columnas; s++)
                {
                    float azimut = MathHelper.TwoPi * s / segmentos;
                    int i = r * columnas + s;
                    normales[i] = new Vector3(seno * MathF.Cos(azimut), MathF.Cos(polar), seno * MathF.Sin(azimut));
                    // dos repeticiones horizontales: la textura es periódica en u
                    uvs[i] = new Vector2(2f * s / segmentos, (float)r / anillos);
                }
            }

            short[] indices = new short[anillos * segmentos * 6];
            int k = 0;
            for (int r = 0; r < anillos; r++)
            {
                for (int s = 0; s < segmentos; s++)
                {
                    short a = (short)(r * columnas + s);
                    short b = (short)(a + 1);
                    short c = (short)(a + columnas);
                    short d = (short)(c + 1);
                    indices[k++] = a;
                    indices[k++] = c;
                    indices[k++] = b;
                    indices[k++] = b;
                    indices[k++] = c;
                    indices[k++] = d;
                }
            }
            return new EsferaDelSolVieja(normales, uvs, indices, anillos, segmentos);
        }

        /// <summary>Proyecta un punto del modelo a píxeles lógicos y devuelve
        /// su profundidad (distancia a lo largo del eje de la cámara).</summary>
        public static Vector2 Proyectar(Vector3 punto, Matrix vista, float distancia, Vector2 centro, out float profundidad)
        {
            Vector3 v = Vector3.Transform(punto, vista);
            profundidad = -v.Z;
            return centro + new Vector2(distancia * v.X / profundidad, -distancia * v.Y / profundidad);
        }

        /// <summary>El giro del modelo de una postura (alabeo, cabeceo y giro).</summary>
        public static Matrix GiroDe(in PosturaDelCuboSolar p)
            => Matrix.CreateFromYawPitchRoll(p.Giro, p.Cabeceo, p.Alabeo);

        /// <summary>
        /// Arma la escena de un fotograma: las seis caras giradas, proyectadas
        /// y ordenadas de lejos a cerca, el sol, los ejes de la cámara y las
        /// matrices. «centro» es el centro del cubo en píxeles lógicos;
        /// «matrizDelJuego» es Main.GameViewMatrix.TransformationMatrix;
        /// «ancho» y «alto» los del dispositivo (GraphicsDevice.Viewport).
        /// </summary>
        public static void Armar(in PosturaDelCuboSolar p, Vector2 centro, Matrix matrizDelJuego,
            int ancho, int alto, EscenaDelCuboSolar escena)
        {
            float seno = MathF.Sin(InclinacionDeLaCamara);
            float coseno = MathF.Cos(InclinacionDeLaCamara);
            // los ejes de la cámara en el espacio del modelo (y hacia abajo, z hacia el jugador)
            Vector3 derecha = new Vector3(1f, 0f, 0f);
            Vector3 arriba = new Vector3(0f, -coseno, -seno);
            Vector3 atras = new Vector3(0f, -seno, coseno);
            Vector3 ojo = atras * DistanciaDeLaCamara;

            // vista a mano (renglones: derecha, arriba, hacia atrás): un punto
            // delante de la cámara queda con z negativo, como espera la proyección
            Matrix vista = Matrix.Identity;
            vista.M11 = derecha.X;
            vista.M12 = derecha.Y;
            vista.M13 = derecha.Z;
            vista.M21 = arriba.X;
            vista.M22 = arriba.Y;
            vista.M23 = arriba.Z;
            vista.M31 = atras.X;
            vista.M32 = atras.Y;
            vista.M33 = atras.Z;
            vista.M41 = -Vector3.Dot(derecha, ojo);
            vista.M42 = -Vector3.Dot(arriba, ojo);
            vista.M43 = -Vector3.Dot(atras, ojo);

            // proyección propia: w = −z de vista; z' = 0,5·w; x e y en píxeles lógicos
            Matrix perspectiva = Matrix.Identity;
            perspectiva.M33 = -0.5f;
            perspectiva.M34 = -1f;
            // sin la unidad de la cuarta coordenada: w = profundidad exacta (la
            // tarjeta y la proyección por CPU dividen por el mismo número)
            perspectiva.M44 = 0f;
            Matrix pantalla = Matrix.Identity;
            pantalla.M11 = DistanciaDeLaCamara;
            pantalla.M41 = centro.X;
            // el renglón 2 (y de vista) es el que lleva el −D al eje y; el renglón 1
            // ya llevó su +D al eje x (el espejo offline detectó aquí un 12 por un 22)
            pantalla.M22 = -DistanciaDeLaCamara;
            pantalla.M42 = centro.Y;
            Matrix ventana = Matrix.CreateOrthographicOffCenter(0f, ancho, alto, 0f, 0f, -1f);

            escena.Vista = vista;
            escena.Proyeccion = Matrix.Multiply(Matrix.Multiply(Matrix.Multiply(perspectiva, pantalla), matrizDelJuego), ventana);
            escena.Ojo = ojo;
            escena.Derecha = derecha;
            escena.Arriba = arriba;
            escena.ProfundidadDelSol = DistanciaDeLaCamara;

            Matrix giro = GiroDe(in p);
            float medio = p.Lado * 0.5f;
            float minimoX = centro.X - p.Radio;
            float minimoY = centro.Y - p.Radio;
            float maximoX = centro.X + p.Radio;
            float maximoY = centro.Y + p.Radio;
            for (int i = 0; i < Caras; i++)
            {
                Vector3 n = Vector3.TransformNormal(Normales[i], giro);
                Vector3 u = Vector3.TransformNormal(TangentesU[i], giro);
                Vector3 v = Vector3.TransformNormal(TangentesV[i], giro);
                Vector3 c = n * p.Despegue;
                Vector3 uu = u * medio;
                Vector3 vv = v * medio;
                CaraProyectada cara = default;
                cara.Indice = i;
                cara.Normal = n;
                cara.Centro = c;
                cara.Tinte = Tintes[i];
                cara.Esquina0 = c - uu - vv;
                cara.Esquina1 = c + uu - vv;
                cara.Esquina2 = c + uu + vv;
                cara.Esquina3 = c - uu + vv;
                float fondo;
                cara.Pantalla0 = Proyectar(cara.Esquina0, vista, DistanciaDeLaCamara, centro, out fondo);
                cara.Pantalla1 = Proyectar(cara.Esquina1, vista, DistanciaDeLaCamara, centro, out fondo);
                cara.Pantalla2 = Proyectar(cara.Esquina2, vista, DistanciaDeLaCamara, centro, out fondo);
                cara.Pantalla3 = Proyectar(cara.Esquina3, vista, DistanciaDeLaCamara, centro, out fondo);
                cara.Frontal = Vector3.Dot(n, ojo - c) > 0f;
                Vector3 centroVisto = Vector3.Transform(c, vista);
                cara.Profundidad = -centroVisto.Z;
                escena.Caras[i] = cara;

                minimoX = MathF.Min(minimoX, MathF.Min(MathF.Min(cara.Pantalla0.X, cara.Pantalla1.X), MathF.Min(cara.Pantalla2.X, cara.Pantalla3.X)));
                minimoY = MathF.Min(minimoY, MathF.Min(MathF.Min(cara.Pantalla0.Y, cara.Pantalla1.Y), MathF.Min(cara.Pantalla2.Y, cara.Pantalla3.Y)));
                maximoX = MathF.Max(maximoX, MathF.Max(MathF.Max(cara.Pantalla0.X, cara.Pantalla1.X), MathF.Max(cara.Pantalla2.X, cara.Pantalla3.X)));
                maximoY = MathF.Max(maximoY, MathF.Max(MathF.Max(cara.Pantalla0.Y, cara.Pantalla1.Y), MathF.Max(cara.Pantalla2.Y, cara.Pantalla3.Y)));
            }

            escena.Minimo = new Vector2(minimoX, minimoY);
            escena.Maximo = new Vector2(maximoX, maximoY);

            // orden de lejos a cerca (el sol se intercala: las caras más
            // lejanas que él van detrás y las cercanas delante)
            int[] orden = escena.Orden;
            for (int i = 0; i < Caras; i++)
            {
                orden[i] = i;
            }
            for (int i = 1; i < Caras; i++)
            {
                int valor = orden[i];
                float clave = escena.Caras[valor].Profundidad;
                int j = i - 1;
                while (j >= 0 && escena.Caras[orden[j]].Profundidad < clave)
                {
                    orden[j + 1] = orden[j];
                    j--;
                }
                orden[j + 1] = valor;
            }
        }

        /// <summary>La UV de la ventana al espacio de un punto de pantalla: el
        /// espacio se queda quieto en pantalla (con su deriva) y el panel pasa
        /// por delante — de ahí el paralaje.</summary>
        public static Vector2 UvDeVentana(Vector2 pantalla, Vector2 centro, Vector2 deriva, float lado)
            => new Vector2(0.5f + (pantalla.X - centro.X) / lado + deriva.X, 0.5f + (pantalla.Y - centro.Y) / lado + deriva.Y);

        /// <summary>Escribe las dos mitades de un cuadrilátero (seis vértices:
        /// 0-2-1 y 0-3-2) con las UV dadas por esquina.</summary>
        public static void EscribirCuadrilatero(Vector3 e0, Vector3 e1, Vector3 e2, Vector3 e3,
            Vector2 u0, Vector2 u1, Vector2 u2, Vector2 u3, Color color,
            VertexPositionColorTexture[] destino, int desde)
        {
            destino[desde] = new VertexPositionColorTexture(e0, color, u0);
            destino[desde + 1] = new VertexPositionColorTexture(e2, color, u2);
            destino[desde + 2] = new VertexPositionColorTexture(e1, color, u1);
            destino[desde + 3] = new VertexPositionColorTexture(e0, color, u0);
            destino[desde + 4] = new VertexPositionColorTexture(e3, color, u3);
            destino[desde + 5] = new VertexPositionColorTexture(e2, color, u2);
        }

        /// <summary>Una capa de una cara: «uvDeMarco» true pinta el borde con
        /// UV 0..1 en las esquinas; false pinta una ventana (espacio o
        /// estrellas) con UV por posición en pantalla.</summary>
        public static void EscribirCapaDeCara(in CaraProyectada cara, Vector2 centro, Vector2 deriva, float lado,
            Color color, bool uvDeMarco, VertexPositionColorTexture[] destino, int desde)
        {
            Vector2 u0, u1, u2, u3;
            if (uvDeMarco)
            {
                u0 = Vector2.Zero;
                u1 = new Vector2(1f, 0f);
                u2 = Vector2.One;
                u3 = new Vector2(0f, 1f);
            }
            else
            {
                u0 = UvDeVentana(cara.Pantalla0, centro, deriva, lado);
                u1 = UvDeVentana(cara.Pantalla1, centro, deriva, lado);
                u2 = UvDeVentana(cara.Pantalla2, centro, deriva, lado);
                u3 = UvDeVentana(cara.Pantalla3, centro, deriva, lado);
            }
            EscribirCuadrilatero(cara.Esquina0, cara.Esquina1, cara.Esquina2, cara.Esquina3, u0, u1, u2, u3, color, destino, desde);
        }

        // ------------------------------------------------------------------
        //  LOS COLORES DE CADA CAPA (una sola fuente: juego y espejo)
        // ------------------------------------------------------------------

        /// <summary>La ventana al espacio: el tinte del panel sobre la
        /// nebulosa; al brillar todo tiende a blanco.</summary>
        public static Color ColorDeVentana(in CaraProyectada cara, float encendido)
        {
            // v6.225 — el panel OSCURO de la referencia: el trasero no se
            // lava con blanco (0 al no-brillar): su ventana queda casi negra
            // (la sombra del hueco de la imagen), los frontales brillan.
            float lava = EsOscuro(in cara) ? 0.10f : 0.4f + 0.6f * encendido;
            return Color.Lerp(Disminuir(cara.Tinte, EsOscuro(in cara) ? 0.9f : LejosDe(in cara)), Color.White, lava);
        }

        /// <summary>v6.225 — ¿es el panel trasero (el hueco oscuro de la referencia)?</summary>
        public static bool EsOscuro(in CaraProyectada cara) => cara.Tinte.R < 100 && cara.Tinte.G < 90;

        /// <summary>Las estrellas: blancas; las del panel trasero, a la mitad.</summary>
        public static Color ColorDeEstrellas(in CaraProyectada cara)
            => ConAlfa(Color.White, LejosDe(in cara));

        /// <summary>El marco: su aro blanco toma el matiz del panel; oscuro
        /// (con su filete negro) y blanco al brillar.</summary>
        public static Color ColorDeMarco(in CaraProyectada cara, float encendido)
            => Color.Lerp(Disminuir(Color.Lerp(Color.White, cara.Tinte, 0.35f), 0.6f + 0.4f * LejosDe(in cara)),
                Color.White, encendido);

        /// <summary>Cuánta luz le llega a un panel: 1 al que da a la cámara,
        /// 0,5 al que da a la espalda (el panel oscuro de la referencia).</summary>
        public static float LejosDe(in CaraProyectada cara) => cara.Frontal ? 1f : 0.5f;

        /// <summary>El resplandor de los marcos al cerrar y al brillar (0 … 1).</summary>
        public static float EncendidoDeMarco(in PosturaDelCuboSolar p)
            => MathHelper.Clamp(p.Cierre * 0.4f + p.Brillo * (0.45f + 0.35f * MathF.Sin(p.GiroDelSol * 9f)), 0f, 1f);

        /// <summary>El marco encendido: el tinte del panel hacia blanco, con
        /// la alfa del resplandor (se pinta aditivo).</summary>
        public static Color ColorDeFuego(in CaraProyectada cara, float encendido, float resplandor)
            => ConAlfa(Color.Lerp(cara.Tinte, Color.White, encendido), resplandor);

        /// <summary>El color del sol según cuánto mira su normal a la cámara:
        /// morado en el limbo → azul → blanco en el centro.</summary>
        public static Color ColorDelSol(float frente)
        {
            // v6.229 — EL SOL BLANCO-AZUL-MORADO de la carta: con frente^1,5 y
            // el blanco desde 0,35 el disco es blanco puro al centro, azul en
            // el medio y morado SOLO en el limbo.
            float f = MathF.Max(0f, frente);
            f = MathF.Pow(f, 1.5f);
            return f < 0.35f
                ? Mezcla(SolMorado, SolAzul, f / 0.35f)
                : Mezcla(SolAzul, SolBlanco, (f - 0.35f) / 0.65f);
        }

        private static Color Mezcla(Color a, Color b, float t)
            => new Color((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t), (byte)(a.A + (b.A - a.A) * t));

        /// <summary>El factor de los halos: crecen al cerrar y al brillar.</summary>
        public static float ResplandorDelSol(in PosturaDelCuboSolar p)
            => 1f + p.Cierre * 0.5f + p.Brillo * 1.3f;

        // ------------------------------------------------------------------
        //  LA LISTA DE VÉRTICES Y EL ORDEN DE PINTADO
        // ------------------------------------------------------------------

        /// <summary>Vértices que necesita la lista: caras × capas, la esfera y los halos.</summary>
        public static int CapacidadDeVertices
            => DesdeDelSol + EsferaDelSolVieja.Vertices + Halos * 6;

        /// <summary>Órdenes de pintado que puede devolver «Ordenar»: caras ×
        /// capas, el fuego de cada cara, la esfera y los halos.</summary>
        public const int CapacidadDeOrdenes = Caras * CapasPorCara + Caras + 2;

        /// <summary>
        /// LLENA el buffer de vértices y devuelve, en «orden», las órdenes de
        /// pintado — exactamente las que ejecuta el juego:
        /// 1) las caras LEJANAS de lejos a cerca (las que están más atrás que
        ///    el sol), cada una con su ventana al espacio, sus estrellas y su
        ///    marco (mezcla alfa);
        /// 2) si el cierre o el brillo encienden los marcos, la pasada de fuego
        ///    aditiva de esas caras lejanas;
        /// 3) la esfera del sol — v6.229, LA CARTA: «el sol debe estar dentro
        ///    del cubo, detrás de las caras que están frente al jugador y
        ///    delante de las que están detrás del sol» (hasta la v6.228 se
        ///    pintaba al final, SOBRE todas las caras);
        /// 4) las caras CERCANAS de lejos a cerca, con su fuego si toca;
        /// 5) tres halos aditivos que miran a la cámara, AL FINAL: el
        ///    resplandor arde por encima de todo (el cierre «quema» las caras).
        /// Devuelve cuántas órdenes escribió.
        /// </summary>
        public static int Ordenar(in PosturaDelCuboSolar p, EscenaDelCuboSolar escena, Vector2 centro,
            VertexPositionColorTexture[] vertices, OrdenDePintado[] orden)
        {
            Vector2 deriva = p.Deriva;
            float encendido = MathHelper.Clamp(p.Brillo, 0f, 1f);
            int ordenes = 0;
            for (int k = 0; k < Caras; k++)
            {
                int desde = k * VerticesPorCara;
                CaraProyectada cara = escena.Caras[escena.Orden[k]];
                EscribirCapaDeCara(in cara, centro, deriva, LadoDelEspacio, ColorDeVentana(in cara, encendido), false, vertices, desde);
                EscribirCapaDeCara(in cara, centro, deriva * 1.8f, LadoDeLasEstrellas, ColorDeEstrellas(in cara), false, vertices, desde + 6);
                EscribirCapaDeCara(in cara, centro, deriva, 0f, ColorDeMarco(in cara, encendido), true, vertices, desde + 12);
            }

            // LA FRONTERA DEL SOL: las caras más lejanas que el centro del
            // cubo van DETRÁS del sol; las demás, DELANTE (una cara está
            // detrás si su centro se aleja de la cámara más que el sol).
            int lejanas = 0;
            while (lejanas < Caras && escena.Caras[escena.Orden[lejanas]].Profundidad > escena.ProfundidadDelSol)
                lejanas++;

            for (int k = 0; k < lejanas; k++)
            {
                int desde = k * VerticesPorCara;
                orden[ordenes++] = new OrdenDePintado(TexturaEspacio, false, desde, 6);
                orden[ordenes++] = new OrdenDePintado(TexturaEstrellas, false, desde + 6, 6);
                orden[ordenes++] = new OrdenDePintado(TexturaMarco, false, desde + 12, 6);
            }

            float resplandor = EncendidoDeMarco(in p);
            if (resplandor > 0.01f)
            {
                for (int k = 0; k < lejanas; k++)
                {
                    int desde = k * VerticesPorCara + 12;
                    CaraProyectada cara = escena.Caras[escena.Orden[k]];
                    EscribirCapaDeCara(in cara, centro, deriva, 0f, ColorDeFuego(in cara, encendido, resplandor), true, vertices, desde);
                    orden[ordenes++] = new OrdenDePintado(TexturaMarco, true, desde, 6);
                }
            }

            int delSol = EscribirSol(in p, escena.Ojo, EsferaDelSolVieja, vertices, DesdeDelSol);
            orden[ordenes++] = new OrdenDePintado(TexturaSol, false, DesdeDelSol, delSol, true);

            for (int k = lejanas; k < Caras; k++)
            {
                int desde = k * VerticesPorCara;
                orden[ordenes++] = new OrdenDePintado(TexturaEspacio, false, desde, 6);
                orden[ordenes++] = new OrdenDePintado(TexturaEstrellas, false, desde + 6, 6);
                orden[ordenes++] = new OrdenDePintado(TexturaMarco, false, desde + 12, 6);
            }

            if (resplandor > 0.01f)
            {
                for (int k = lejanas; k < Caras; k++)
                {
                    int desde = k * VerticesPorCara + 12;
                    CaraProyectada cara = escena.Caras[escena.Orden[k]];
                    EscribirCapaDeCara(in cara, centro, deriva, 0f, ColorDeFuego(in cara, encendido, resplandor), true, vertices, desde);
                    orden[ordenes++] = new OrdenDePintado(TexturaMarco, true, desde, 6);
                }
            }

            int desdeHalo = DesdeDelSol + delSol;
            EscribirHalos(in p, escena, vertices, desdeHalo);
            orden[ordenes++] = new OrdenDePintado(TexturaBrillo, true, desdeHalo, Halos * 6);
            return ordenes;
        }

        /// <summary>Escribe la esfera del sol (los vértices de su malla, con la
        /// posición = normal·radio y el color por normal). Devuelve cuántos
        /// vértices escribió; los índices son los de la malla.</summary>
        public static int EscribirSol(in PosturaDelCuboSolar p, Vector3 ojo, EsferaDelSolVieja malla,
            VertexPositionColorTexture[] destino, int desde)
        {
            Vector3 alOjo = Vector3.Normalize(ojo);
            float coseno = MathF.Cos(p.GiroDelSol);
            float seno = MathF.Sin(p.GiroDelSol);
            for (int i = 0; i < malla.Normales.Length; i++)
            {
                Vector3 n0 = malla.Normales[i];
                Vector3 n = new Vector3(n0.X * coseno - n0.Z * seno, n0.Y, n0.X * seno + n0.Z * coseno);
                destino[desde + i] = new VertexPositionColorTexture(n * p.Radio, ColorDelSol(Vector3.Dot(n, alOjo)), malla.Uvs[i]);
            }
            return malla.Normales.Length;
        }

        /// <summary>Tres halos aditivos: uno lejano morado, uno medio azul y
        /// uno corto blanco (el núcleo ardiente).</summary>
        public static void EscribirHalos(in PosturaDelCuboSolar p, EscenaDelCuboSolar escena,
            VertexPositionColorTexture[] destino, int desde)
        {
            float radio = p.Radio * ResplandorDelSol(in p);
            EscribirCartel(Vector3.Zero, escena.Derecha, escena.Arriba, radio * 4.6f, ConAlfa(SolMorado, 0.18f), destino, desde);
            EscribirCartel(Vector3.Zero, escena.Derecha, escena.Arriba, radio * 2.3f, ConAlfa(SolAzul, 0.55f), destino, desde + 6);
            EscribirCartel(Vector3.Zero, escena.Derecha, escena.Arriba, radio * 1.15f, ConAlfa(SolBlanco, 0.8f), destino, desde + 12);
        }

        /// <summary>Un cartel que mira a la cámara (para los halos): esquinas
        /// = centro ± derecha·radio ± arriba·radio, UV completas.</summary>
        public static void EscribirCartel(Vector3 centro, Vector3 derecha, Vector3 arriba, float radio, Color color,
            VertexPositionColorTexture[] destino, int desde)
        {
            Vector3 d = derecha * radio;
            Vector3 a = arriba * radio;
            EscribirCuadrilatero(centro - d - a, centro + d - a, centro + d + a, centro - d + a,
                Vector2.Zero, new Vector2(1f, 0f), Vector2.One, new Vector2(0f, 1f), color, destino, desde);
        }

        /// <summary>El punto de una celda de una cara en pantalla (bilineal
        /// entre las cuatro esquinas proyectadas) — para la vía 2D.</summary>
        public static Vector2 PuntoDeCelda(in CaraProyectada cara, float s, float t)
        {
            float fs = 1f - s;
            float ft = 1f - t;
            return cara.Pantalla0 * (fs * ft) + cara.Pantalla1 * (s * ft) + cara.Pantalla2 * (s * t) + cara.Pantalla3 * (fs * t);
        }
    }
}
