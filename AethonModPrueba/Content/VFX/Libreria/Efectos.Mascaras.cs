using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// FichaMascara — v6.220 — LA FICHA DE UNA MÁSCARA DE EFECTOS.
    ///
    /// Cada textura de efectos del mod tiene una ficha en el catálogo generado
    /// (<see cref="Mascaras"/>): su nombre en español, su carpeta, el modelo con el
    /// que se generó, si es una hoja de cuadros, si se puede repetir sin costura
    /// y si su forma vive en el alfa. Con la ficha se sabe cómo PINTAR con la
    /// máscara sin mirar la imagen.
    /// </summary>
    public sealed class FichaMascara
    {
        public FichaMascara(string nombre, string carpeta, string modelo, int cuadros, bool enlosaX, bool enlosaY, bool conAlfa)
        {
            Nombre = nombre ?? "";
            Carpeta = carpeta ?? "";
            Modelo = modelo ?? "";
            Cuadros = Math.Max(1, cuadros);
            EnlosaX = enlosaX;
            EnlosaY = enlosaY;
            ConAlfa = conAlfa;
        }

        /// <summary>Nombre en español, sin ruta ni extensión.</summary>
        public string Nombre { get; }
        /// <summary>Carpeta dentro de Content/Effects/Mascaras («Estelas», «Orbes»…).</summary>
        public string Carpeta { get; }
        /// <summary>Modelo de la envolvente: separable, radial, rayo, ruido, degradado o punto.</summary>
        public string Modelo { get; }
        /// <summary>Cuadros de la hoja vertical (1 si no es hoja).</summary>
        public int Cuadros { get; }
        /// <summary>Se puede repetir a lo largo (X) sin costura.</summary>
        public bool EnlosaX { get; }
        /// <summary>Se puede repetir a lo ancho (Y) sin costura.</summary>
        public bool EnlosaY { get; }
        /// <summary>La forma vive en el alfa (las máscaras opacas la llevan en el brillo).</summary>
        public bool ConAlfa { get; }

        /// <summary>Ruta corta «carpeta/nombre»: la que guardan las constantes de <see cref="Mascaras"/>.</summary>
        public string Ruta => Carpeta + "/" + Nombre;
        /// <summary>Ruta completa del recurso para tModLoader.</summary>
        public string RutaCompleta => Efectos.Mascaras.Raiz + Ruta;
        /// <summary>True si es una hoja de animación.</summary>
        public bool EsHoja => Cuadros > 1;
    }

    /// <summary>Qué se hace con una máscara antes de pintar con ella.</summary>
    public enum Tratamiento
    {
        /// <summary>Tal cual está.</summary>
        Normal,
        /// <summary>Raíz del brillo: los tonos medios se aclaran (el fundido clásico de las estelas).</summary>
        Raiz,
        /// <summary>Solo queda lo que supera el umbral (0,40), llevado al blanco: el núcleo incandescente.</summary>
        Nucleo,
        /// <summary>Cada nivel de brillo toma el color de una rampa.</summary>
        MapaDeDegradado,
    }
    /// <summary>Efectos.Mascaras — la antigua MascarasLib, dentro de la librería única.</summary>
    public static partial class Efectos
    {

        /// <summary>
        /// Efectos.Mascaras — v6.220 — LA BIBLIOTECA DE LAS MÁSCARAS.
        ///
        /// Es el acceso único a las texturas de efectos del mod:
        ///
        ///   · CARGA PEREZOSA: una máscara se carga del disco la primera vez que se
        ///     pinta con ella, nunca al arrancar.
        ///   · EN SERVIDOR DEDICADO no hay tarjeta gráfica: ninguna máscara se carga
        ///     (HayGraficos es false y Textura devuelve null). La geometría y las
        ///     matemáticas de los tratamientos sí corren, porque no necesitan GPU.
        ///   · TRATAMIENTOS DERIVADOS EN MEMORIA: la raíz del brillo, el núcleo por
        ///     umbral y el mapa de degradado son texturas nuevas calculadas a partir
        ///     de la máscara original (así no hacen falta shaders).
        ///   · Descargar() libera las derivadas en el Unload del mod.
        ///
        /// Las reglas de pintado vienen del estudio de cómo se usan las máscaras de
        /// estelas: son brillos que se SUMAN (mezcla aditiva: el negro no aporta
        /// nada), se repiten a lo largo y se desplazan con el tiempo.
        /// </summary>
        public static partial class Mascaras
        {
            /// <summary>Carpeta del mod donde viven las máscaras.</summary>
            public const string Raiz = "AethonModPrueba/Content/Effects/Mascaras/";

            /// <summary>Brillo a partir del cual el núcleo se enciende.</summary>
            public const float UmbralNucleo = 0.4f;
            /// <summary>Cuánto se realza el brillo del núcleo.</summary>
            public const float RealceNucleo = 2.5f;

            private static Dictionary<string, FichaMascara> _fichas;
            private static Dictionary<string, Asset<Texture2D>> _activos;
            private static Dictionary<string, Texture2D> _derivadas;

            /// <summary>True si hay tarjeta gráfica (en servidor dedicado es false).</summary>
            public static bool HayGraficos
            {
                get
                {
                    try
                    {
                        return !Main.dedServ && Main.graphics != null && Main.graphics.GraphicsDevice != null;
                    }
                    catch
                    {
                        return false;
                    }
                }
            }

            private static void Asegurar()
            {
                if (_fichas != null) return;
                _fichas = new Dictionary<string, FichaMascara>(StringComparer.Ordinal);
                foreach (FichaMascara ficha in global::AethonModPrueba.Content.VFX.Mascaras.Todas)
                {
                    if (!string.IsNullOrEmpty(ficha.Ruta) && !_fichas.ContainsKey(ficha.Ruta))
                        _fichas.Add(ficha.Ruta, ficha);
                }
                _activos = new Dictionary<string, Asset<Texture2D>>(StringComparer.Ordinal);
                _derivadas = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
            }

            /// <summary>La ficha de una máscara por su ruta corta («Estelas/EstelaDeBrillo»), o null.</summary>
            public static FichaMascara Ficha(string ruta)
            {
                if (string.IsNullOrEmpty(ruta)) return null;
                Asegurar();
                FichaMascara ficha;
                return _fichas.TryGetValue(ruta, out ficha) ? ficha : null;
            }

            /// <summary>La máscara original (carga perezosa). Null en servidor dedicado o si no existe.</summary>
            public static Texture2D Textura(string ruta)
            {
                if (!HayGraficos || string.IsNullOrEmpty(ruta)) return null;
                Asegurar();
                if (!_fichas.ContainsKey(ruta)) return null;
                Asset<Texture2D> activo;
                if (!_activos.TryGetValue(ruta, out activo))
                {
                    try
                    {
                        activo = ModContent.Request<Texture2D>(Raiz + ruta, AssetRequestMode.ImmediateLoad);
                    }
                    catch (Exception ex)
                    {
                        RegistroSistema.Aviso("Efectos.Mascaras", "no se pudo cargar la máscara " + ruta + ": " + ex.Message);
                        return null;
                    }
                    _activos[ruta] = activo;
                }
                return activo.Value;
            }

            /// <summary>
            /// La máscara lista para pintar con luz: con un tratamiento aplicado, o
            /// en su forma canónica si su forma vive en el alfa (el color ya
            /// multiplicado por la cobertura y el alfa a 255, para que la mezcla
            /// aditiva la sume tal cual). Se calcula una sola vez y se guarda.
            /// </summary>
            public static Texture2D Tratada(string ruta, Tratamiento tratamiento, Color[] rampa = null)
            {
                Texture2D origen = Textura(ruta);
                if (origen == null) return null;
                FichaMascara ficha = Ficha(ruta);
                if (tratamiento == Tratamiento.Normal && (ficha == null || !ficha.ConAlfa)) return origen;
                Asegurar();
                string clave = ruta + "#" + tratamiento + "#" + ClaveDeRampa(rampa);
                Texture2D derivada;
                if (_derivadas.TryGetValue(clave, out derivada) && derivada != null && !derivada.IsDisposed) return derivada;
                Color[] pixeles = new Color[origen.Width * origen.Height];
                origen.GetData(pixeles);
                Aplicar(pixeles, tratamiento, rampa);
                try
                {
                    derivada = new Texture2D(origen.GraphicsDevice, origen.Width, origen.Height);
                    derivada.SetData(pixeles);
                }
                catch (Exception ex)
                {
                    RegistroSistema.Aviso("Efectos.Mascaras", "no se pudo derivar " + clave + ": " + ex.Message);
                    return origen;
                }
                _derivadas[clave] = derivada;
                return derivada;
            }

            /// <summary>Libera las texturas derivadas y olvida el catálogo (lo llama el Unload del mod).</summary>
            public static void Descargar()
            {
                if (_derivadas != null)
                {
                    foreach (Texture2D textura in _derivadas.Values)
                    {
                        if (textura != null && !textura.IsDisposed) textura.Dispose();
                    }
                }
                _fichas = null;
                _activos = null;
                _derivadas = null;
            }

            // ── MATEMÁTICAS DE PÍXEL (sin GPU: se pueden comprobar en el servidor) ──

            /// <summary>Brillo visible de un píxel premultiplicado (0..1): su mayor canal.</summary>
            public static float Brillo(Color c)
            {
                return Math.Max(c.R, Math.Max(c.G, c.B)) / 255f;
            }

            /// <summary>
            /// Pasa una máscara con alfa a su forma canónica: el color multiplicado
            /// por su cobertura y el alfa a 255. Así la suma aditiva no vuelve a
            /// multiplicar por el alfa y el brillo es lineal.
            ///
            /// Devuelve true si hubo que multiplicar. El criterio es exacto, no una
            /// suposición: en un color YA multiplicado ningún canal de color supera
            /// jamás su alfa (rojo × alfa ≤ alfa). Si algún píxel tiene más color
            /// que alfa, el color viene sin multiplicar. Da igual, pues, por qué
            /// camino llegue la textura: el resultado es el mismo.
            ///
            /// Dos casos con regla propia: un píxel de alfa 0 no aporta nada (su
            /// color, si lo tuviera escondido, se pone a 0) y un dibujo sin color
            /// alguno pero con alfa lleva su forma en el alfa (el alfa pasa a ser
            /// el brillo).
            /// </summary>
            public static bool Canonicalizar(Color[] pixeles)
            {
                if (pixeles == null || pixeles.Length == 0) return false;
                bool sinMultiplicar = false;
                bool conAlfa = false;
                int maximoDeColor = 0;
                foreach (Color c in pixeles)
                {
                    int claro = Math.Max(c.R, Math.Max(c.G, c.B));
                    if (claro > c.A) sinMultiplicar = true;
                    if (c.A > 0) conAlfa = true;
                    if (claro > maximoDeColor) maximoDeColor = claro;
                }
                bool brilloEnElAlfa = !sinMultiplicar && conAlfa && maximoDeColor == 0;
                for (int i = 0; i < pixeles.Length; i++)
                {
                    Color c = pixeles[i];
                    if (brilloEnElAlfa)
                    {
                        pixeles[i] = new Color(c.A, c.A, c.A, 255);
                        continue;
                    }
                    if (sinMultiplicar)
                    {
                        float f = c.A / 255f;
                        c = new Color((int)(c.R * f + 0.5f), (int)(c.G * f + 0.5f), (int)(c.B * f + 0.5f), c.A);
                    }
                    if (c.A == 0) c = new Color(0, 0, 0, 0);
                    if (c.A != 255) c = new Color(c.R, c.G, c.B, 255);
                    pixeles[i] = c;
                }
                return sinMultiplicar;
            }

            /// <summary>
            /// Aplica un tratamiento a una máscara (en su forma canónica: el color
            /// ya multiplicado por la cobertura y el alfa a 255). El brillo de un
            /// píxel es su mayor canal de color.
            /// </summary>
            public static void Aplicar(Color[] pixeles, Tratamiento tratamiento, Color[] rampa)
            {
                if (pixeles == null) return;
                Canonicalizar(pixeles);
                for (int i = 0; i < pixeles.Length; i++)
                {
                    Color c = pixeles[i];
                    float b = Brillo(c);
                    if (b <= 0f)
                    {
                        pixeles[i] = new Color(0, 0, 0, 255);
                        continue;
                    }
                    switch (tratamiento)
                    {
                        case Tratamiento.Raiz:
                            {
                                // el color conserva su tinte; su brillo pasa a ser la raíz del original
                                float k = (float)Math.Sqrt(b) / b;
                                pixeles[i] = new Color((byte)Math.Min(255f, c.R * k), (byte)Math.Min(255f, c.G * k),
                                    (byte)Math.Min(255f, c.B * k), c.A);
                                break;
                            }
                        case Tratamiento.Nucleo:
                            {
                                float f = b >= UmbralNucleo ? Math.Min(1f, b * RealceNucleo) : 0f;
                                byte v = (byte)(255f * f + 0.5f);
                                pixeles[i] = new Color(v, v, v, 255);
                                break;
                            }
                        case Tratamiento.MapaDeDegradado:
                            {
                                Color m = MuestraRampa(rampa, b);
                                float a = Math.Min(1f, b * (m.A / 255f));
                                pixeles[i] = new Color((byte)(m.R * a + 0.5f), (byte)(m.G * a + 0.5f), (byte)(m.B * a + 0.5f),
                                    (byte)255);
                                break;
                            }
                        default:
                            break;
                    }
                }
            }

            /// <summary>Color de una rampa en la posición t (0..1), interpolado entre paradas.</summary>
            public static Color MuestraRampa(Color[] rampa, float t)
            {
                if (rampa == null || rampa.Length == 0) return Color.White;
                if (rampa.Length == 1 || float.IsNaN(t)) return rampa[0];
                float x = MathHelper.Clamp(t, 0f, 1f) * (rampa.Length - 1);
                int i = (int)x;
                if (i >= rampa.Length - 1) i = rampa.Length - 2;
                float f = x - i;
                Color a = rampa[i], b = rampa[i + 1];
                return new Color(
                    (int)(a.R + (b.R - a.R) * f + 0.5f),
                    (int)(a.G + (b.G - a.G) * f + 0.5f),
                    (int)(a.B + (b.B - a.B) * f + 0.5f),
                    (int)(a.A + (b.A - a.A) * f + 0.5f));
            }

            /// <summary>Identificador de una rampa (para guardar las derivadas por rampa).</summary>
            public static string ClaveDeRampa(Color[] rampa)
            {
                if (rampa == null || rampa.Length == 0) return "0";
                System.Text.StringBuilder sb = new System.Text.StringBuilder(rampa.Length * 9);
                foreach (Color c in rampa) sb.Append(c.PackedValue.ToString("X8"));
                return sb.ToString();
            }

            // ── AYUDAS DE DIBUJO ──

            /// <summary>Rectángulo del cuadro «indice» de una hoja vertical de animación.</summary>
            public static Rectangle Cuadro(Texture2D hoja, int cuadros, int indice)
            {
                if (hoja == null) return Rectangle.Empty;
                if (cuadros <= 1) return new Rectangle(0, 0, hoja.Width, hoja.Height);
                int alto = hoja.Height / cuadros;
                int i = ((indice % cuadros) + cuadros) % cuadros;
                return new Rectangle(0, i * alto, hoja.Width, alto);
            }

            /// <summary>
            /// Dibuja el cuadro de una hoja según un progreso (0 = primer cuadro, 1 = último),
            /// centrado en «posicion». Para humo, estallidos y nieblas animadas.
            /// </summary>
            public static void DibujarHoja(SpriteBatch batch, string mascara, Vector2 posicion, float escala, Color color,
                float progreso, float rotacion)
            {
                FichaMascara ficha = Ficha(mascara);
                Texture2D hoja = Textura(mascara);
                if (ficha == null || hoja == null) return;
                int indice = (int)(MathHelper.Clamp(float.IsNaN(progreso) ? 0f : progreso, 0f, 0.999999f) * ficha.Cuadros);
                Rectangle rect = Cuadro(hoja, ficha.Cuadros, indice);
                batch.Draw(hoja, posicion, rect, color, rotacion, new Vector2(rect.Width, rect.Height) * 0.5f, escala,
                    SpriteEffects.None, 0f);
            }

            /// <summary>Dibuja una máscara centrada (orbes, destellos, anillos, polvo) con el tamaño pedido en píxeles.</summary>
            public static void DibujarMascara(SpriteBatch batch, string mascara, Vector2 posicion, float tamañoPx, Color color,
                float rotacion)
            {
                Texture2D textura = Textura(mascara);
                if (textura == null || tamañoPx <= 0f) return;
                float lado = Math.Max(textura.Width, textura.Height);
                batch.Draw(textura, posicion, null, color, rotacion, new Vector2(textura.Width, textura.Height) * 0.5f,
                    tamañoPx / lado, SpriteEffects.None, 0f);
            }
        }
    }
}
