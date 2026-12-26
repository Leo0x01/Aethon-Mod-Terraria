using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AethonModPrueba.Content.Projectiles.Libreria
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

        /// <summary>v6.231 — cuántas órdenes de la lista pintan las caras
        /// LEJANAS: el sol rúnico (2D) se pinta justo después de ellas y
        /// antes de las cercanas — el límite lo escribe «Ordenar».</summary>
        public int LimiteDeLejos;
        public Vector2 Minimo;
        public Vector2 Maximo;
    }

    /// <summary>
    /// OrdenDePintado — una orden de dibujo tal y como la recibe la GPU:
    /// qué textura, con qué mezcla, desde qué vértice y cuántos (triángulos
    /// sueltos). El sol rúnico ya no es una orden: se pinta entre las dos
    /// tandas de caras, por el SpriteBatch del sol del mod.
    /// </summary>
    public struct OrdenDePintado
    {
        public int Textura;
        public bool Aditivo;
        public int Desde;
        public int Vertices;

        public OrdenDePintado(int textura, bool aditivo, int desde, int vertices)
        {
            Textura = textura;
            Aditivo = aditivo;
            Desde = desde;
            Vertices = vertices;
        }
    }

    /// <summary>
    /// GeometriaDelCuboSolar — v6.224 — LA GEOMETRÍA del cubo del Cubo Solar:
    /// números, matrices y la lista de vértices; NADA de GPU ni de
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
        /// fórmula en el juego y en el espejo). v6.231, LA CARTA NUEVA: al
        /// CERRARSE el cubo «el sol del centro debe hacerse más pequeño»
        /// (antes se hinchaba); las caras comienzan a brillar; y en el
        /// ESTALLIDO «se abren de repente explotando junto con el sol central
        /// creciendo aun más pero nunca sobrepasando las caras» — el cubo se
        /// ABRE de golpe (6 ticks) y el sol crece hasta ROZARLAS POR DENTRO.
        /// «fase»: 0 deriva, 1 cierre, 2 brillo, 3 estallido; «reloj» los
        /// ticks de la fase; «edad» los ticks totales; «cierreDeAi» el avance
        /// del cierre (ai[2]).
        /// </summary>
        public static PosturaDelCuboSolar Postura(float fase, float reloj, float edad, float cierreDeAi, Vector2 centroMundo)
        {
            float cierre = fase == 1f ? MathHelper.Clamp(cierreDeAi, 0f, 1f) : (fase >= 2f ? 1f : 0f);
            float brillo = fase == 2f ? MathHelper.Clamp(reloj / DuracionDelBrillo, 0f, 1f) : (fase >= 3f ? 1f : 0f);
            // LA APERTURA DEL ESTALLIDO: de golpe (6 ticks) y de par en par.
            float apertura = fase == 3f ? MathHelper.Clamp(reloj / 6f, 0f, 1f) : 0f;
            float latido = 1f + MathF.Sin(edad * 0.22f) * 0.05f;
            PosturaDelCuboSolar p = default;
            p.Giro = GiroDeEsquina + MathF.Sin(edad * RitmoDelPendulo) * VaivenDelPendulo * (1f - cierre);
            p.Cabeceo = MathF.Sin(edad * 0.021f) * 0.09f;
            p.Alabeo = MathF.Sin(edad * 0.017f + 1.3f) * 0.06f;
            p.Despegue = apertura > 0f
                ? MathHelper.Lerp(DespegueCerrado, DespegueAbierto, apertura)
                : MathHelper.Lerp(DespegueAbierto, DespegueCerrado, cierre);
            p.Lado = apertura > 0f
                ? MathHelper.Lerp(LadoDeCara * EscalaAlCerrar, LadoDeCara, apertura)
                : MathHelper.Lerp(LadoDeCara, LadoDeCara * EscalaAlCerrar, cierre);
            // EL SOL: late en la deriva, SE ENCOGE al cerrarse (la carta) y en
            // el estallido CRECE hasta rozar las caras por dentro — jamás las
            // sobrepasa (el radio toca el 96 % del despegue y ahí se para).
            float solEncogido = RadioDelSol * 0.45f * latido;
            float solDelEstallido = MathF.Min(p.Despegue * 0.96f, RadioDelSol * 1.9f);
            p.Radio = apertura > 0f
                ? MathHelper.Lerp(solEncogido, solDelEstallido, apertura)
                : RadioDelSol * latido * (1f - 0.55f * cierre);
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

        /// <summary>Los halos aditivos del sol (6 vértices cada uno).</summary>

        /// <summary>Textura 0: la nebulosa del espacio.</summary>
        public const int TexturaEspacio = 0;

        /// <summary>Textura 1: las estrellas.</summary>
        public const int TexturaEstrellas = 1;

        /// <summary>Textura 2: el marco de los paneles.</summary>
        public const int TexturaMarco = 2;

        /// <summary>Cuántas texturas maneja la lista de órdenes (el sol
        /// rúnico del mod no va por la malla: viaja por su propio pintor).</summary>
        public const int Texturas = 3;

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

        /// <summary>El color con sus canales rebajados a «f» y la alfa intacta
        /// (oscurecer sin volver translúcido: los paneles son opacos).</summary>
        public static Color Disminuir(Color c, float f)
            => new Color((byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f), c.A);

        /// <summary>El color con otra alfa.</summary>
        public static Color ConAlfa(Color c, float alfa)
            => new Color(c.R, c.G, c.B, (byte)(MathHelper.Clamp(alfa, 0f, 1f) * 255f + 0.5f));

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

        /// <summary>v6.233 — EL EJE DE LA OLA: las caras se encienden en el
        /// orden en que sus normales se alinean con este eje fijo (la primera
        /// es la que mira al lado opuesto). Un eje fijo da a cada cara un
        /// turno estable mientras la figura gira.</summary>
        private static readonly Vector3 EjeDeLaOla = new Vector3(0.55f, 0.5f, 0.67f);

        /// <summary>
        /// v6.233 — EL ENCENDIDO PROPIO DE CADA CARA (0 … 1). La carta: «cada
        /// cara de las 3 geometrías deben brillar». Es una OLA:
        /// · mientras la figura SE CIERRA, las caras empiezan a arder tibias,
        ///   una tras otra;
        /// · en la fase del BRILLO, la ola vuelve a recorrerlas con fuerza:
        ///   cada cara destella al llegarle su turno y se queda encendida;
        /// · al final de la fase TODAS saltan a blanco (el aviso del estallido).
        /// Con el brillo a 1 (el instante del estallido) todas valen 1.
        /// </summary>
        public static float EncendidoDeCara(Vector3 normal, in PosturaDelCuboSolar p)
        {
            if (p.Brillo <= 0f && p.Cierre <= 0f) return 0f;
            float turno = (Vector3.Dot(normal, EjeDeLaOla) + 1f) * 0.5f;      // 0 … 1
            // la primera pasada, tibia, mientras se cierra
            float tibia = 0f;
            if (p.Cierre > 0f && p.Brillo < 1f)
            {
                float paso = MathHelper.Clamp(p.Cierre * 1.3f - turno, 0f, 1f);
                tibia = 0.42f * paso * paso;
            }
            if (p.Brillo <= 0f) return tibia;
            float desde = p.Brillo - turno * 0.66f;                           // su turno llega al 66 % de la fase
            float fija = MathHelper.Clamp(desde / 0.14f, 0f, 1f) * 0.72f;     // se queda encendida
            float destello = MathF.Exp(-desde * desde / 0.0072f) * 0.6f;      // el fogonazo de su turno
            float blanco = MathHelper.Clamp((p.Brillo - 0.72f) / 0.28f, 0f, 1f);
            return MathHelper.Clamp(Math.Max(Math.Max(tibia, fija + destello), blanco), 0f, 1f);
        }

        /// <summary>El encendido con que se pinta una cara: el común de la
        /// postura o el suyo propio, el mayor.</summary>
        public static float EncendidoDe(in CaraProyectada cara, in PosturaDelCuboSolar p, float comun)
            => Math.Max(comun, EncendidoDeCara(cara.Normal, in p));

        /// <summary>El resplandor de la brasa de una cara: el común más lo que
        /// la ola añade a esa cara.</summary>
        public static float ResplandorDe(in CaraProyectada cara, in PosturaDelCuboSolar p, float comun)
        {
            float propio = EncendidoDeCara(cara.Normal, in p) - MathHelper.Clamp(p.Brillo, 0f, 1f);
            return propio <= 0f ? comun : MathHelper.Clamp(comun + propio * 0.55f, 0f, 1f);
        }

        /// <summary>El resplandor de los marcos al cerrar y al brillar (0 … 1).</summary>
        public static float EncendidoDeMarco(in PosturaDelCuboSolar p)
            => MathHelper.Clamp(p.Cierre * 0.4f + p.Brillo * (0.45f + 0.35f * MathF.Sin(p.GiroDelSol * 9f)), 0f, 1f);

        /// <summary>El marco encendido: el tinte del panel hacia blanco, con
        /// la alfa del resplandor (se pinta aditivo).</summary>
        public static Color ColorDeFuego(in CaraProyectada cara, float encendido, float resplandor)
            => ConAlfa(Color.Lerp(cara.Tinte, Color.White, encendido), resplandor);

        // ------------------------------------------------------------------
        //  LA LISTA DE VÉRTICES Y EL ORDEN DE PINTADO
        // ------------------------------------------------------------------

        /// <summary>Vértices que necesita la lista: solo las caras y sus capas.</summary>
        public const int CapacidadDeVertices = Caras * VerticesPorCara;

        /// <summary>Órdenes de pintado que puede devolver «Ordenar»: caras ×
        /// capas y el fuego de cada cara (el sol rúnico y sus dos anillos
        /// van por el pintor, fuera de esta lista).</summary>
        public const int CapacidadDeOrdenes = Caras * CapasPorCara + Caras;

        /// <summary>
        /// LLENA el buffer de vértices y devuelve, en «orden», las órdenes de
        /// pintado — exactamente las que ejecuta el juego:
        /// 1) las caras LEJANAS de lejos a cerca (las que están más atrás que
        ///    el sol), cada una con su ventana al espacio, sus estrellas y su
        ///    marco (mezcla alfa);
        /// 2) si el cierre o el brillo encienden los marcos, la pasada de fuego
        ///    aditiva de esas caras lejanas;
        /// 3) EL SOL RÚNICO DEL MOD va FUERA de esta lista: el pintor lo
        ///    dibuja (2D, con su propio cuerpo de plasma) justo después de
        ///    las lejanas y antes de las cercanas — sigue viviendo DENTRO
        ///    del cubo (v6.229), y sus DOS ANILLOS RÚNICOS arden por fuera
        ///    de la geometría al final (v6.231, la carta);
        /// 4) las caras CERCANAS de lejos a cerca, con su fuego si toca.
        /// «escena.LimiteDeLejos» queda dicho para el pintor. Devuelve
        /// cuántas órdenes escribió.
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
                EscribirCapaDeCara(in cara, centro, deriva, LadoDelEspacio, ColorDeVentana(in cara, EncendidoDe(in cara, in p, encendido)), false, vertices, desde);
                EscribirCapaDeCara(in cara, centro, deriva * 1.8f, LadoDeLasEstrellas, ColorDeEstrellas(in cara), false, vertices, desde + 6);
                EscribirCapaDeCara(in cara, centro, deriva, 0f, ColorDeMarco(in cara, EncendidoDe(in cara, in p, encendido)), true, vertices, desde + 12);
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
                    EscribirCapaDeCara(in cara, centro, deriva, 0f, ColorDeFuego(in cara, EncendidoDe(in cara, in p, encendido), ResplandorDe(in cara, in p, resplandor)), true, vertices, desde);
                    orden[ordenes++] = new OrdenDePintado(TexturaMarco, true, desde, 6);
                }
            }

            // EL SOL SE PINTA AQUÍ (entre las dos tandas): el límite queda
            // dicho al pintor, que intercala el sol rúnico del mod.
            escena.LimiteDeLejos = ordenes;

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
                    EscribirCapaDeCara(in cara, centro, deriva, 0f, ColorDeFuego(in cara, EncendidoDe(in cara, in p, encendido), ResplandorDe(in cara, in p, resplandor)), true, vertices, desde);
                    orden[ordenes++] = new OrdenDePintado(TexturaMarco, true, desde, 6);
                }
            }
            return ordenes;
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
