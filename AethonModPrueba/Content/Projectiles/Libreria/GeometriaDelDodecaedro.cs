using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AethonModPrueba.Content.Projectiles.Libreria
{
    /// <summary>
    /// PosturaDelDodecaedro — TODO lo que cambia de un fotograma a otro en el
    /// Dodecaedro Solar (lo llena el proyectil según su fase). Las unidades
    /// son píxeles de mundo y radianes.
    /// </summary>
    public struct PosturaDelDodecaedro
    {
        /// <summary>Giro alrededor del eje vertical: el vaivén del conjunto.</summary>
        public float Giro;

        /// <summary>Cabeceo: inclinación adelante/atrás.</summary>
        public float Cabeceo;

        /// <summary>Alabeo: vuelco lateral.</summary>
        public float Alabeo;

        /// <summary>Distancia del centro a cada ventana (abierta, o acercándose al sol).</summary>
        public float Despegue;

        /// <summary>Radio del pentágono de cada ventana.</summary>
        public float RadioPentagono;

        /// <summary>Radio del sol (late con la edad).</summary>
        public float Radio;

        /// <summary>Cierre: 0 abierto … 1 cerrado sobre el sol.</summary>
        public float Cierre;

        /// <summary>Brillo: 0 … 1 (la fase previa al estallido).</summary>
        public float Brillo;

        /// <summary>Giros del sol sobre sí mismo (radianes).</summary>
        public float GiroDelSol;

        /// <summary>Desplazamiento (en texturas completas) del espacio que
        /// enseñan las ventanas: el dodecaedro viaja y el fondo se corre despacio.</summary>
        public Vector2 Deriva;
    }

    /// <summary>
    /// CaraPentagonal — una de las doce ventanas del dodecaedro, ya girada y
    /// proyectada: las cinco esquinas en el espacio del modelo (para la GPU),
    /// las cinco en píxeles lógicos de pantalla (para la vía 2D y los límites)
    /// y su profundidad.
    /// </summary>
    public struct CaraPentagonal
    {
        public int Indice;
        public Vector3 Esquina0, Esquina1, Esquina2, Esquina3, Esquina4;
        public Vector2 Pantalla0, Pantalla1, Pantalla2, Pantalla3, Pantalla4;
        public Vector3 Normal;
        public Vector3 Centro;
        public float Profundidad;
        public bool Frontal;
        public Color Tinte;
    }

    /// <summary>La escena de un fotograma: matrices, ventanas ordenadas de
    /// lejos a cerca y los ejes de la cámara.</summary>
    public sealed class EscenaDelDodecaedro
    {
        public readonly CaraPentagonal[] Caras = new CaraPentagonal[GeometriaDelDodecaedro.Caras];
        public readonly int[] Orden = new int[GeometriaDelDodecaedro.Caras];
        public Matrix Vista;
        public Matrix Proyeccion;
        public Vector3 Ojo;
        public Vector3 Derecha;
        public Vector3 Arriba;
        public float ProfundidadDelSol;

        /// <summary>v6.231 — cuántas órdenes pintan las ventanas LEJANAS:
        /// el sol rúnico (2D) se pinta justo después de ellas y antes de las
        /// cercanas — el límite lo escribe «Ordenar».</summary>
        public int LimiteDeLejos;
        public Vector2 Minimo;
        public Vector2 Maximo;
    }

    /// <summary>
    /// OrdenDodecaedro — una orden de pintado de la malla del dodecaedro:
    /// qué textura, con qué mezcla y qué vértices del buffer. El sol rúnico
    /// y sus dos anillos ya no son órdenes: los pinta el mod, entre las dos
    /// tandas de ventanas y por fuera.
    /// </summary>
    public struct OrdenDodecaedro
    {
        public int Textura;
        public bool Aditivo;
        public int Desde;
        public int Vertices;

        public OrdenDodecaedro(int textura, bool aditivo, int desde, int vertices)
        {
            Textura = textura;
            Aditivo = aditivo;
            Desde = desde;
            Vertices = vertices;
        }
    }

    /// <summary>
    /// GeometriaDelDodecaedro — LA GEOMETRÍA del Dodecaedro Solar: números,
    /// matrices y la lista de vértices; NADA de GPU ni de Terraria.
    ///
    /// EL CUERPO: un dodecaedro regular son DOCE pentágonos; las direcciones
    /// de sus caras son los doce vértices de un icosaedro — (0, ±1, ±φ) y sus
    /// permutaciones cíclicas, con φ el número áureo — y sus veinte vértices
    /// son los de las ocho esquinas (±1, ±1, ±1) junto con los de tres rectángulos
    /// áureos. Cada cara se escribe con SU PROPIO abanico de cinco esquinas,
    /// todas derivadas de esos veinte vértices comunes: el sólido cierra sin
    /// huecos porque las esquinas de las caras vecinas nacen del mismo punto.
    ///
    /// EL MODELO (la tubería de píxeles de la casa): x a la derecha, y hacia
    /// abajo (como la pantalla), z hacia el jugador. La cámara mira desde
    /// arriba y de frente (32°); la ventana frontal queda a 26,57° de su eje
    /// (coseno 2/√5), con su corona de cinco alrededor. Una unidad de modelo
    /// es un píxel en el plano del centro
    /// (la cámara está a la distancia de cámara y el divisor es esa misma
    /// distancia); la matriz del juego entra después, así el dodecaedro se ve
    /// igual a cualquier zoom y en su sitio junto a los sprites.
    ///
    /// LA CADENA (vectores renglón, v·M): modelo → vista → proyección propia
    /// → pantalla lógica → matriz del juego → ventana. La proyección propia
    /// es homogénea: x' = x·D + cx·w (w = −z de vista) y z' = 0,5·w; sin
    /// prueba de profundidad: el orden de pintado lo resuelve la CPU.
    /// </summary>
    public static class GeometriaDelDodecaedro
    {
        public const int Caras = 12;

        /// <summary>Las esquinas de una ventana: un pentágono.</summary>
        public const int EsquinasDeLaCara = 5;

        /// <summary>El pentágono en abanico son tres triángulos.</summary>
        public const int TriangulosDeLaCara = 3;

        /// <summary>Cada ventana pinta tres capas: la ventana al espacio, las estrellas y su arista.</summary>
        public const int CapasPorCara = 3;

        /// <summary>Vértices que ocupa una capa (tres triángulos sueltos).</summary>
        public const int VerticesPorCapa = TriangulosDeLaCara * 3;

        /// <summary>Vértices de las tres capas de una ventana.</summary>
        public const int VerticesPorCara = CapasPorCara * VerticesPorCapa;

        /// <summary>Radio del pentágono de cada ventana abierta (px de mundo):
        /// con doce ventanas de 52, el conjunto abierto ronda los 200 px de
        /// ancho — cuatro veces y media el jugador (42 px).</summary>
        public const float RadioPentagonal = 52f;

        /// <summary>El inradio de un dodecaedro regular, en radios de su
        /// pentágono: φ²/2 (la cuenta exacta del sólido: el pentágono de
        /// radio P cierra un dodecaedro cuyas caras quedan a 1,30902·P).</summary>
        public const float RazonDelInradio = 1.30902f;

        /// <summary>Distancia del centro a cada ventana abierta: el inradio
        /// (68) más 20 de separación — el conjunto «explotado» que enseña el
        /// sol por los huecos.</summary>
        public const float DespegueAbierto = 88f;

        /// <summary>Distancia del centro a cada ventana al cerrar: se pegan al
        /// sol (el sol las cubre con su brillo).</summary>
        public const float DespegueCerrado = 42f;

        /// <summary>Las ventanas encogen al cerrar.</summary>
        public const float EscalaAlCerrar = 0.55f;

        /// <summary>Radio del sol (100 px de diámetro): blanco-oro al centro,
        /// ámbar en el limbo, apenas menor que el inradio cerrado — al brillar
        /// lo desborda.</summary>
        public const float RadioDelSol = 50f;

        /// <summary>Distancia de la cámara al centro (px).</summary>
        public const float DistanciaDeLaCamara = 380f;

        /// <summary>LA INCLINACIÓN DE LA CASA (32°): la cámara mira desde
        /// arriba y de frente; la ventana frontal queda a 26,57° de su eje
        /// (coseno 2/√5, el número áureo del sólido) — la que más de cara
        /// se ve, con su corona de cinco alrededor.</summary>
        public const float InclinacionDeLaCamara = 0.55264f;

        /// <summary>Los píxeles lógicos que cubre una textura de espacio.</summary>
        public const float LadoDelEspacio = 230f;

        /// <summary>Los píxeles lógicos que cubre una textura de estrellas.</summary>
        public const float LadoDeLasEstrellas = 148f;

        /// <summary>El reposo del conjunto: un vaivén amplio alrededor de la ventana frontal.</summary>
        public const float GiroDeReposo = 0f;

        /// <summary>Lo que tarda el conjunto en cerrarse (ticks) y en brillar antes del estallido.</summary>
        public const int DuracionDelCierre = 30;

        public const int DuracionDelBrillo = 18;

        /// <summary>El sol gira sobre sí mismo (radianes por tick).</summary>
        public const float GiroDelSolPorTick = 0.05f;

        /// <summary>El espacio de las ventanas se corre una textura completa cada
        /// tantos píxeles de mundo (el paralaje).</summary>
        public const float RecorridoDeLaDeriva = 384f;

        // ── LOS ÍNDICES DE TEXTURA DE LA LISTA DE ÓRDENES ──────────────────
        public const int TexturaEspacio = 0;
        public const int TexturaEstrellas = 1;
        public const int TexturaArista = 2;

        /// <summary>Cuántas texturas maneja la lista de órdenes (el sol
        /// rúnico del mod y sus dos anillos no van por la malla).</summary>
        public const int Texturas = 3;

        /// <summary>La fracción de la textura de la arista que ocupa el radio
        /// del pentágono dibujado (56 px de radio en una hoja de 128).</summary>
        public const float PentagonoDeLaArista = 0.4375f;

        /// <summary>El número áureo.</summary>
        private const float Fi = 1.6180339887f;

        /// <summary>
        /// LAS DOCE DIRECCIONES DE LAS CARAS — los vértices de un icosaedro en
        /// el convenio (0, ±φ, ±1) y sus permutaciones cíclicas, en pares
        /// opuestos; la primera mira arriba y al frente: con la cámara de la
        /// casa queda a 26,57° del eje (coseno 2/√5) — la ventana que más de
        /// cara se ve.
        /// </summary>
        public static readonly Vector3[] Direcciones =
        {
            Normal(0f, -Fi, 1f),  Normal(0f, Fi, -1f),
            Normal(0f, Fi, 1f),   Normal(0f, -Fi, -1f),
            Normal(Fi, 1f, 0f),   Normal(-Fi, -1f, 0f),
            Normal(-Fi, 1f, 0f),  Normal(Fi, -1f, 0f),
            Normal(1f, 0f, Fi),   Normal(-1f, 0f, -Fi),
            Normal(-1f, 0f, Fi),  Normal(1f, 0f, -Fi),
        };

        /// <summary>
        /// v6.231 — LOS TINTES DE LAS DOCE VENTANAS, LA FAMILIA DEL CUBO (la
        /// carta: «las 3 figuras deben usar los mismos colores y patrones»):
        /// la frontal clara, su opuesta el hueco oscuro y las diez restantes
        /// el oro, el verde y el coral del cubo de la casa.
        /// </summary>
        public static readonly Color[] Tintes =
        {
            new Color(255, 222, 150), new Color(64, 48, 38),
            new Color(255, 214, 128), new Color(255, 176, 104),
            new Color(150, 236, 150), new Color(255, 150, 96),
            new Color(255, 236, 170), new Color(255, 188, 120),
            new Color(255, 204, 118), new Color(255, 160, 110),
            new Color(255, 226, 160), new Color(255, 170, 100),
        };

        /// <summary>El sol rúnico en el centro: BLANCO puro.</summary>
        public static readonly Color SolBlanco = new Color(255, 255, 255);

        /// <summary>El sol rúnico en el anillo intermedio: AZUL claro.</summary>
        public static readonly Color SolAzul = new Color(150, 190, 255);

        /// <summary>El sol rúnico en el limbo: MORADO.</summary>
        public static readonly Color SolMorado = new Color(165, 95, 235);

        /// <summary>LOS VEINTE VÉRTICES del dodecaedro, normalizados a la
        /// circunferencia unidad: los ocho de las esquinas y los doce de los
        /// rectángulos áureos.</summary>
        private static readonly Vector3[] VerticesUnitarios = CrearVerticesUnitarios();

        /// <summary>POR CARA: los índices de sus cinco vértices, en orden de abanico.</summary>
        private static readonly int[][] AbanicoDeCara = new int[Caras][];

        /// <summary>POR CARA: los ejes (u, v) del plano de su pentágono.</summary>
        private static readonly Vector3[] EjesU = new Vector3[Caras];
        private static readonly Vector3[] EjesV = new Vector3[Caras];

        /// <summary>POR CARA: las cinco coordenadas locales del pentágono
        /// (en radios pentagonales: un pentágono regular de radio 1).</summary>
        private static readonly Vector2[][] LocalesDeCara = new Vector2[Caras][];

        static GeometriaDelDodecaedro()
        {
            for (int i = 0; i < Caras; i++)
            {
                Vector3 n = Direcciones[i];
                // los cinco vértices de esta cara: los que más miran a su dirección
                int[] elegidos = new int[EsquinasDeLaCara];
                for (int s = 0; s < EsquinasDeLaCara; s++) elegidos[s] = -1;
                for (int s = 0; s < EsquinasDeLaCara; s++)
                {
                    int mejor = -1;
                    float mejorPunto = -2f;
                    for (int e = 0; e < VerticesUnitarios.Length; e++)
                    {
                        if (Array.IndexOf(elegidos, e) >= 0) continue;
                        float punto = Vector3.Dot(VerticesUnitarios[e], n);
                        if (punto > mejorPunto) { mejorPunto = punto; mejor = e; }
                    }
                    elegidos[s] = mejor;
                }

                // los ejes del plano de la cara
                Vector3 u = Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
                Vector3 v = Vector3.Cross(n, u);

                // el radio del pentágono en unidades del vértice unitario (el
                // mismo para las cinco esquinas: el sólido es regular)
                float radioUnitario = Vector3.Distance(VerticesUnitarios[elegidos[0]],
                    n * Vector3.Dot(VerticesUnitarios[elegidos[0]], n));

                // el abanico: las cinco esquinas por ángulo creciente en el plano
                int[] abanico = new int[EsquinasDeLaCara];
                float[] angulos = new float[EsquinasDeLaCara];
                for (int s = 0; s < EsquinasDeLaCara; s++)
                {
                    Vector3 relativo = VerticesUnitarios[elegidos[s]] - n * Vector3.Dot(VerticesUnitarios[elegidos[s]], n);
                    angulos[s] = MathF.Atan2(Vector3.Dot(relativo, v), Vector3.Dot(relativo, u));
                    abanico[s] = elegidos[s];
                }
                Array.Sort(angulos, abanico);

                // las coordenadas locales, normalizadas al radio del pentágono
                Vector2[] locales = new Vector2[EsquinasDeLaCara];
                for (int s = 0; s < EsquinasDeLaCara; s++)
                {
                    Vector3 e = VerticesUnitarios[abanico[s]];
                    Vector3 relativo = e - n * Vector3.Dot(e, n);
                    locales[s] = new Vector2(Vector3.Dot(relativo, u), Vector3.Dot(relativo, v)) / radioUnitario;
                }
                AbanicoDeCara[i] = abanico;
                EjesU[i] = u;
                EjesV[i] = v;
                LocalesDeCara[i] = locales;
            }
        }

        private static Vector3 Normal(float x, float y, float z) => Vector3.Normalize(new Vector3(x, y, z));

        private static Vector3[] CrearVerticesUnitarios()
        {
            var lista = new Vector3[20];
            int k = 0;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        lista[k++] = Vector3.Normalize(new Vector3(sx, sy, sz));
            for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    lista[k++] = Vector3.Normalize(new Vector3(0f, sy / Fi, sz * Fi));
                    lista[k++] = Vector3.Normalize(new Vector3(sy / Fi, sz * Fi, 0f));
                    lista[k++] = Vector3.Normalize(new Vector3(sz * Fi, 0f, sy / Fi));
                }
            return lista;
        }

        /// <summary>¿Es la ventana en sombra (la bronce, el hueco del conjunto)?</summary>
        public static bool EsUmbral(in CaraPentagonal cara) => cara.Tinte.R < 100 && cara.Tinte.G < 90;

        /// <summary>El color con sus canales rebajados a «f» y la alfa intacta.</summary>
        public static Color Disminuir(Color c, float f)
            => new Color((byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f), c.A);

        /// <summary>El color con otra alfa.</summary>
        public static Color ConAlfa(Color c, float alfa)
            => new Color(c.R, c.G, c.B, (byte)(MathHelper.Clamp(alfa, 0f, 1f) * 255f + 0.5f));

        /// <summary>
        /// LA POSTURA de un fotograma según la fase del proyectil (la misma
        /// fórmula en el juego y en el banco). v6.231, LA CARTA NUEVA: al
        /// CERRARSE el conjunto «el sol del centro debe hacerse más pequeño»
        /// (antes se hinchaba); las ventanas comienzan a brillar; y en el
        /// ESTALLIDO «se abren de repente explotando junto con el sol central
        /// creciendo aun más pero nunca sobrepasando las caras» — el
        /// dodecaedro se ABRE de golpe (6 ticks) y el sol crece hasta ROZAR
        /// las ventanas POR DENTRO. «fase»: 0 deriva, 1 cierre, 2 brillo,
        /// 3 estallido; «reloj» los ticks de la fase; «edad» los ticks
        /// totales; «cierreDeAi» el avance del cierre.
        /// </summary>
        public static PosturaDelDodecaedro Postura(float fase, float reloj, float edad, float cierreDeAi, Vector2 centroMundo)
        {
            float cierre = fase == 1f ? MathHelper.Clamp(cierreDeAi, 0f, 1f) : (fase >= 2f ? 1f : 0f);
            float brillo = fase == 2f ? MathHelper.Clamp(reloj / DuracionDelBrillo, 0f, 1f) : (fase >= 3f ? 1f : 0f);
            // LA APERTURA DEL ESTALLIDO: de golpe (6 ticks) y de par en par.
            float apertura = fase == 3f ? MathHelper.Clamp(reloj / 6f, 0f, 1f) : 0f;
            float pulso = 1f + MathF.Sin(edad * 0.22f) * 0.05f;
            PosturaDelDodecaedro p = default;
            p.Giro = GiroDeReposo + MathF.Sin(edad * 0.031f) * 0.38f * (1f - cierre);
            p.Cabeceo = MathF.Sin(edad * 0.019f + 0.7f) * 0.08f;
            p.Alabeo = MathF.Sin(edad * 0.013f + 2.1f) * 0.05f;
            p.Despegue = apertura > 0f
                ? MathHelper.Lerp(DespegueCerrado, DespegueAbierto, apertura)
                : MathHelper.Lerp(DespegueAbierto, DespegueCerrado, cierre);
            p.RadioPentagono = apertura > 0f
                ? MathHelper.Lerp(RadioPentagonal * EscalaAlCerrar, RadioPentagonal, apertura)
                : MathHelper.Lerp(RadioPentagonal, RadioPentagonal * EscalaAlCerrar, cierre);
            // EL SOL: late en la deriva, SE ENCOGE al cerrarse (la carta) y en
            // el estallido CRECE hasta rozar las ventanas por dentro — jamás
            // las sobrepasa (el radio se para en el 96 % del despegue).
            float solEncogido = RadioDelSol * 0.45f * pulso;
            float solDelEstallido = MathF.Min(p.Despegue * 0.96f, RadioDelSol * 1.9f);
            p.Radio = apertura > 0f
                ? MathHelper.Lerp(solEncogido, solDelEstallido, apertura)
                : RadioDelSol * pulso * (1f - 0.55f * cierre);
            p.Cierre = cierre;
            p.Brillo = brillo;
            p.GiroDelSol = edad * GiroDelSolPorTick;
            p.Deriva = centroMundo / RecorridoDeLaDeriva;
            return p;
        }

        /// <summary>El giro del modelo de una postura (alabeo, cabeceo y giro).</summary>
        public static Matrix GiroDe(in PosturaDelDodecaedro p)
            => Matrix.CreateFromYawPitchRoll(p.Giro, p.Cabeceo, p.Alabeo);

        /// <summary>Proyecta un punto del modelo a píxeles lógicos y devuelve
        /// su profundidad (distancia a lo largo del eje de la cámara).</summary>
        public static Vector2 Proyectar(Vector3 punto, Matrix vista, float distancia, Vector2 centro, out float profundidad)
        {
            Vector3 v = Vector3.Transform(punto, vista);
            profundidad = -v.Z;
            return centro + new Vector2(distancia * v.X / profundidad, -distancia * v.Y / profundidad);
        }

        /// <summary>
        /// Arma la escena de un fotograma: las doce ventanas giradas,
        /// proyectadas y ordenadas de lejos a cerca, la esfera, los ejes de la
        /// cámara y las matrices. «centro» es el centro del dodecaedro en
        /// píxeles lógicos; «matrizDelJuego» es Main.GameViewMatrix.TransformationMatrix;
        /// «ancho» y «alto» los del dispositivo.
        /// </summary>
        public static void Armar(in PosturaDelDodecaedro p, Vector2 centro, Matrix matrizDelJuego,
            int ancho, int alto, EscenaDelDodecaedro escena)
        {
            float seno = MathF.Sin(InclinacionDeLaCamara);
            float coseno = MathF.Cos(InclinacionDeLaCamara);
            // los ejes de la cámara en el espacio del modelo (y hacia abajo, z hacia el jugador)
            Vector3 derecha = new Vector3(1f, 0f, 0f);
            Vector3 arriba = new Vector3(0f, -coseno, -seno);
            Vector3 atras = new Vector3(0f, -seno, coseno);
            Vector3 ojo = atras * DistanciaDeLaCamara;

            // la vista a mano (renglones: derecha, arriba, hacia atrás): un punto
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

            // la proyección propia: w = −z de vista; z' = 0,5·w; x e y en píxeles lógicos
            Matrix perspectiva = Matrix.Identity;
            perspectiva.M33 = -0.5f;
            perspectiva.M34 = -1f;
            perspectiva.M44 = 0f;
            Matrix pantalla = Matrix.Identity;
            pantalla.M11 = DistanciaDeLaCamara;
            pantalla.M22 = -DistanciaDeLaCamara;
            pantalla.M41 = centro.X;
            pantalla.M42 = centro.Y;
            Matrix ventana = Matrix.CreateOrthographicOffCenter(0f, ancho, alto, 0f, 0f, -1f);

            escena.Vista = vista;
            escena.Proyeccion = Matrix.Multiply(Matrix.Multiply(Matrix.Multiply(perspectiva, pantalla), matrizDelJuego), ventana);
            escena.Ojo = ojo;
            escena.Derecha = derecha;
            escena.Arriba = arriba;
            escena.ProfundidadDelSol = DistanciaDeLaCamara;

            Matrix giro = GiroDe(in p);
            float minimoX = centro.X - p.Radio;
            float minimoY = centro.Y - p.Radio;
            float maximoX = centro.X + p.Radio;
            float maximoY = centro.Y + p.Radio;
            for (int i = 0; i < Caras; i++)
            {
                Vector3 n = Vector3.TransformNormal(Direcciones[i], giro);
                Vector3 u = Vector3.TransformNormal(EjesU[i], giro);
                Vector3 v = Vector3.TransformNormal(EjesV[i], giro);
                Vector3 c = n * p.Despegue;
                Vector2[] locales = LocalesDeCara[i];
                CaraPentagonal cara = default;
                cara.Indice = i;
                cara.Normal = n;
                cara.Centro = c;
                cara.Tinte = Tintes[i];
                Vector3[] esquinas = EsquinasDeTrabajo;   // el búfer del fotograma (reutilizado)
                for (int s = 0; s < EsquinasDeLaCara; s++)
                    esquinas[s] = c + (u * locales[s].X + v * locales[s].Y) * p.RadioPentagono;
                cara.Esquina0 = esquinas[0];
                cara.Esquina1 = esquinas[1];
                cara.Esquina2 = esquinas[2];
                cara.Esquina3 = esquinas[3];
                cara.Esquina4 = esquinas[4];
                float fondo;
                cara.Pantalla0 = Proyectar(esquinas[0], vista, DistanciaDeLaCamara, centro, out fondo);
                cara.Pantalla1 = Proyectar(esquinas[1], vista, DistanciaDeLaCamara, centro, out fondo);
                cara.Pantalla2 = Proyectar(esquinas[2], vista, DistanciaDeLaCamara, centro, out fondo);
                cara.Pantalla3 = Proyectar(esquinas[3], vista, DistanciaDeLaCamara, centro, out fondo);
                cara.Pantalla4 = Proyectar(esquinas[4], vista, DistanciaDeLaCamara, centro, out fondo);
                cara.Frontal = Vector3.Dot(n, ojo - c) > 0f;
                Vector3 centroVisto = Vector3.Transform(c, vista);
                cara.Profundidad = -centroVisto.Z;
                escena.Caras[i] = cara;

                minimoX = MathF.Min(minimoX, MathF.Min(cara.Pantalla0.X, MathF.Min(cara.Pantalla1.X, MathF.Min(cara.Pantalla2.X, MathF.Min(cara.Pantalla3.X, cara.Pantalla4.X)))));
                minimoY = MathF.Min(minimoY, MathF.Min(cara.Pantalla0.Y, MathF.Min(cara.Pantalla1.Y, MathF.Min(cara.Pantalla2.Y, MathF.Min(cara.Pantalla3.Y, cara.Pantalla4.Y)))));
                maximoX = MathF.Max(maximoX, MathF.Max(cara.Pantalla0.X, MathF.Max(cara.Pantalla1.X, MathF.Max(cara.Pantalla2.X, MathF.Max(cara.Pantalla3.X, cara.Pantalla4.X)))));
                maximoY = MathF.Max(maximoY, MathF.Max(cara.Pantalla0.Y, MathF.Max(cara.Pantalla1.Y, MathF.Max(cara.Pantalla2.Y, MathF.Max(cara.Pantalla3.Y, cara.Pantalla4.Y)))));
            }

            escena.Minimo = new Vector2(minimoX, minimoY);
            escena.Maximo = new Vector2(maximoX, maximoY);

            // el orden de lejos a cerca (el sol se intercala: las ventanas más
            // lejanas que él van detrás y las cercanas delante)
            int[] orden = escena.Orden;
            for (int i = 0; i < Caras; i++)
                orden[i] = i;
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
        /// espacio se queda quieto en pantalla (con su deriva) y la ventana
        /// pasa por delante — de ahí el paralaje.</summary>
        public static Vector2 UvDeVentana(Vector2 pantalla, Vector2 centro, Vector2 deriva, float lado)
            => new Vector2(0.5f + (pantalla.X - centro.X) / lado + deriva.X, 0.5f + (pantalla.Y - centro.Y) / lado + deriva.Y);

        /// <summary>Los búferes de trabajo del fotograma (reutilizados: nada
        /// de reservar memoria al pintar).</summary>
        private static readonly Vector3[] EsquinasDeTrabajo = new Vector3[EsquinasDeLaCara];
        private static readonly Vector2[] UvsDeTrabajo = new Vector2[EsquinasDeLaCara];

        /// <summary>
        /// Una capa de una ventana (nueve vértices: el abanico 0-1-2, 0-2-3 y
        /// 0-3-4): la ventana al espacio o las estrellas (UV por posición en
        /// pantalla, con paralaje) o su arista (UV plana del pentágono
        /// canónico, con la fase de la cara restada).
        /// </summary>
        public static void EscribirCapaDeCara(int indiceDeCara, in CaraPentagonal cara, Vector2 centro, Vector2 deriva, float lado,
            Color color, bool esLaArista, VertexPositionColorTexture[] destino, int desde)
        {
            Vector3[] esquinas = EsquinasDeTrabajo;
            esquinas[0] = cara.Esquina0;
            esquinas[1] = cara.Esquina1;
            esquinas[2] = cara.Esquina2;
            esquinas[3] = cara.Esquina3;
            esquinas[4] = cara.Esquina4;
            Vector2[] uvs = UvsDeTrabajo;
            if (esLaArista)
            {
                Vector2[] locales = LocalesDeCara[indiceDeCara];
                // LA FASE DE ESTA CARA: su primera esquina no cae siempre en
                // el mismo ángulo del plano, así que se resta — las doce
                // ventanas comparten UNA textura de arista con su pentágono
                // canónico empezando en el eje +x.
                float fase = MathF.Atan2(locales[0].Y, locales[0].X);
                float coseno = MathF.Cos(-fase);
                float seno = MathF.Sin(-fase);
                for (int s = 0; s < EsquinasDeLaCara; s++)
                {
                    float x = locales[s].X * coseno - locales[s].Y * seno;
                    float y = locales[s].X * seno + locales[s].Y * coseno;
                    uvs[s] = new Vector2(0.5f + x * PentagonoDeLaArista, 0.5f + y * PentagonoDeLaArista);
                }
            }
            else
            {
                uvs[0] = UvDeVentana(cara.Pantalla0, centro, deriva, lado);
                uvs[1] = UvDeVentana(cara.Pantalla1, centro, deriva, lado);
                uvs[2] = UvDeVentana(cara.Pantalla2, centro, deriva, lado);
                uvs[3] = UvDeVentana(cara.Pantalla3, centro, deriva, lado);
                uvs[4] = UvDeVentana(cara.Pantalla4, centro, deriva, lado);
            }
            destino[desde] = new VertexPositionColorTexture(esquinas[0], color, uvs[0]);
            destino[desde + 1] = new VertexPositionColorTexture(esquinas[1], color, uvs[1]);
            destino[desde + 2] = new VertexPositionColorTexture(esquinas[2], color, uvs[2]);
            destino[desde + 3] = new VertexPositionColorTexture(esquinas[0], color, uvs[0]);
            destino[desde + 4] = new VertexPositionColorTexture(esquinas[2], color, uvs[2]);
            destino[desde + 5] = new VertexPositionColorTexture(esquinas[3], color, uvs[3]);
            destino[desde + 6] = new VertexPositionColorTexture(esquinas[0], color, uvs[0]);
            destino[desde + 7] = new VertexPositionColorTexture(esquinas[3], color, uvs[3]);
            destino[desde + 8] = new VertexPositionColorTexture(esquinas[4], color, uvs[4]);
        }

        // ── LOS COLORES DE CADA CAPA ─────────────────────────────────────────

        /// <summary>La ventana al espacio: el tinte de la ventana sobre la
        /// nebulosa; al brillar todo tiende a blanco. La ventana en sombra no
        /// se lava con blanco: su hueco queda casi negro.</summary>
        public static Color ColorDeVentana(in CaraPentagonal cara, float encendido)
        {
            float lava = EsUmbral(in cara) ? 0.10f : 0.4f + 0.6f * encendido;
            return Color.Lerp(Disminuir(cara.Tinte, EsUmbral(in cara) ? 0.9f : LejosDe(in cara)), Color.White, lava);
        }

        /// <summary>Las estrellas: blancas; las de la ventana en sombra, a la mitad.</summary>
        public static Color ColorDeEstrellas(in CaraPentagonal cara)
            => ConAlfa(Color.White, LejosDe(in cara));

        /// <summary>La arista: su filete blanco-oro toma el matiz de la
        /// ventana; oscuro y blanco al brillar.</summary>
        public static Color ColorDeArista(in CaraPentagonal cara, float encendido)
            => Color.Lerp(Disminuir(Color.Lerp(Color.White, cara.Tinte, 0.35f), 0.6f + 0.4f * LejosDe(in cara)),
                Color.White, encendido);

        /// <summary>Cuánta luz le llega a una ventana: 1 a la que da a la cámara, 0,5 a la de atrás.</summary>
        public static float LejosDe(in CaraPentagonal cara) => cara.Frontal ? 1f : 0.5f;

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
        public static float EncendidoDeCara(Vector3 normal, in PosturaDelDodecaedro p)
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
        public static float EncendidoDe(in CaraPentagonal cara, in PosturaDelDodecaedro p, float comun)
            => Math.Max(comun, EncendidoDeCara(cara.Normal, in p));

        /// <summary>El resplandor de la brasa de una cara: el común más lo que
        /// la ola añade a esa cara.</summary>
        public static float ResplandorDe(in CaraPentagonal cara, in PosturaDelDodecaedro p, float comun)
        {
            float propio = EncendidoDeCara(cara.Normal, in p) - MathHelper.Clamp(p.Brillo, 0f, 1f);
            return propio <= 0f ? comun : MathHelper.Clamp(comun + propio * 0.55f, 0f, 1f);
        }

        /// <summary>El resplandor de las aristas al cerrar y al brillar (0 … 1).</summary>
        public static float EncendidoDeArista(in PosturaDelDodecaedro p)
            => MathHelper.Clamp(p.Cierre * 0.4f + p.Brillo * (0.45f + 0.35f * MathF.Sin(p.GiroDelSol * 9f)), 0f, 1f);

        /// <summary>La arista encendida: el tinte de la ventana hacia blanco,
        /// con la alfa del resplandor (se pinta aditiva).</summary>
        public static Color ColorDeBrasa(in CaraPentagonal cara, float encendido, float resplandor)
            => ConAlfa(Color.Lerp(cara.Tinte, Color.White, encendido), resplandor);


        // ── LA LISTA DE VÉRTICES Y EL ORDEN DE PINTADO ──────────────────────

        /// <summary>Vértices que necesita la lista: solo las ventanas y sus capas.</summary>
        public const int CapacidadDeVertices = Caras * VerticesPorCara;

        /// <summary>Órdenes que puede devolver «Ordenar»: ventanas × capas y
        /// la brasa de cada ventana (el sol rúnico y sus dos anillos van por
        /// el pintor, fuera de esta lista).</summary>
        public const int CapacidadDeOrdenes = Caras * CapasPorCara + Caras;

        /// <summary>
        /// LLENA el buffer de vértices y devuelve, en «orden», las órdenes de
        /// pintado — exactamente las que ejecuta el juego:
        /// 1) las ventanas LEJANAS de lejos a cerca (las que quedan más atrás
        ///    que el sol), cada una con su ventana al espacio, sus estrellas y
        ///    su arista (mezcla alfa);
        /// 2) si el cierre o el brillo encienden las aristas, su pasada de
        ///    brasa aditiva;
        /// 3) EL SOL RÚNICO DEL MOD va FUERA de esta lista: el pintor lo
        ///    dibuja (2D, su cuerpo de plasma) justo después de las lejanas
        ///    y antes de las cercanas — sigue viviendo DENTRO del
        ///    dodecaedro — y sus DOS ANILLOS RÚNICOS arden por fuera de la
        ///    geometría al final (v6.231, la carta);
        /// 4) las ventanas CERCANAS de lejos a cerca, con su brasa si toca.
        ///    «escena.LimiteDeLejos» queda dicho para el pintor. Devuelve
        ///    cuántas órdenes escribió.
        /// </summary>
        public static int Ordenar(in PosturaDelDodecaedro p, EscenaDelDodecaedro escena, Vector2 centro,
            VertexPositionColorTexture[] vertices, OrdenDodecaedro[] orden)
        {
            Vector2 deriva = p.Deriva;
            float encendido = MathHelper.Clamp(p.Brillo, 0f, 1f);
            int ordenes = 0;
            for (int k = 0; k < Caras; k++)
            {
                int desde = k * VerticesPorCara;
                CaraPentagonal cara = escena.Caras[escena.Orden[k]];
                EscribirCapaDeCara(escena.Orden[k], in cara, centro, deriva, LadoDelEspacio, ColorDeVentana(in cara, EncendidoDe(in cara, in p, encendido)), false, vertices, desde);
                EscribirCapaDeCara(escena.Orden[k], in cara, centro, deriva * 1.8f, LadoDeLasEstrellas, ColorDeEstrellas(in cara), false, vertices, desde + VerticesPorCapa);
                EscribirCapaDeCara(escena.Orden[k], in cara, centro, deriva, 0f, ColorDeArista(in cara, EncendidoDe(in cara, in p, encendido)), true, vertices, desde + VerticesPorCapa * 2);
            }

            // LA FRONTERA DEL SOL: las ventanas más lejanas que el centro del
            // dodecaedro van DETRÁS del sol; las demás, DELANTE.
            int lejanas = 0;
            while (lejanas < Caras && escena.Caras[escena.Orden[lejanas]].Profundidad > escena.ProfundidadDelSol)
                lejanas++;

            for (int k = 0; k < lejanas; k++)
            {
                int desde = k * VerticesPorCara;
                orden[ordenes++] = new OrdenDodecaedro(TexturaEspacio, false, desde, VerticesPorCapa);
                orden[ordenes++] = new OrdenDodecaedro(TexturaEstrellas, false, desde + VerticesPorCapa, VerticesPorCapa);
                orden[ordenes++] = new OrdenDodecaedro(TexturaArista, false, desde + VerticesPorCapa * 2, VerticesPorCapa);
            }

            float resplandor = EncendidoDeArista(in p);
            if (resplandor > 0.01f)
            {
                for (int k = 0; k < lejanas; k++)
                {
                    int desde = k * VerticesPorCara + VerticesPorCapa * 2;
                    CaraPentagonal cara = escena.Caras[escena.Orden[k]];
                    EscribirCapaDeCara(escena.Orden[k], in cara, centro, deriva, 0f, ColorDeBrasa(in cara, EncendidoDe(in cara, in p, encendido), ResplandorDe(in cara, in p, resplandor)), true, vertices, desde);
                    orden[ordenes++] = new OrdenDodecaedro(TexturaArista, true, desde, VerticesPorCapa);
                }
            }

            // EL SOL RÚNICO SE PINTA AQUÍ (entre las dos tandas): el límite
            // queda dicho al pintor, que intercala el sol del mod.
            escena.LimiteDeLejos = ordenes;

            for (int k = lejanas; k < Caras; k++)
            {
                int desde = k * VerticesPorCara;
                orden[ordenes++] = new OrdenDodecaedro(TexturaEspacio, false, desde, VerticesPorCapa);
                orden[ordenes++] = new OrdenDodecaedro(TexturaEstrellas, false, desde + VerticesPorCapa, VerticesPorCapa);
                orden[ordenes++] = new OrdenDodecaedro(TexturaArista, false, desde + VerticesPorCapa * 2, VerticesPorCapa);
            }

            if (resplandor > 0.01f)
            {
                for (int k = lejanas; k < Caras; k++)
                {
                    int desde = k * VerticesPorCara + VerticesPorCapa * 2;
                    CaraPentagonal cara = escena.Caras[escena.Orden[k]];
                    EscribirCapaDeCara(escena.Orden[k], in cara, centro, deriva, 0f, ColorDeBrasa(in cara, EncendidoDe(in cara, in p, encendido), ResplandorDe(in cara, in p, resplandor)), true, vertices, desde);
                    orden[ordenes++] = new OrdenDodecaedro(TexturaArista, true, desde, VerticesPorCapa);
                }
            }

            return ordenes;
        }

    }
}
