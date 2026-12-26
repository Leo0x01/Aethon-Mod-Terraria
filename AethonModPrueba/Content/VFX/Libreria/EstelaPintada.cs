using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// Cómo se apaga la luz a lo largo de la estela. u = 0 en la cola (lo más viejo)
    /// y u = 1 en la punta (donde está el proyectil).
    /// </summary>
    public enum FundidoEstela
    {
        /// <summary>Brillo parejo de punta a cola.</summary>
        Ninguno,
        /// <summary>Se apaga en línea recta hacia la cola.</summary>
        Lineal,
        /// <summary>Se apaga con la raíz (el fundido clásico: la cola dura más antes de desaparecer).</summary>
        Raiz,
        /// <summary>Se apaga deprisa: solo brilla cerca de la punta.</summary>
        Cuadrado,
        /// <summary>Al revés: la cola es lo más brillante y la punta lo más tenue.</summary>
        InversoLineal,
        /// <summary>Al revés y con la raíz.</summary>
        InversoRaiz,
        /// <summary>Tenue en los dos extremos (la forma de los haces largos).</summary>
        EntradaYSalida,
    }

    /// <summary>
    /// PinturaDeCinta — v6.220 — CÓMO SE PINTA UNA ESTELA.
    ///
    /// Reúne todo lo que hace falta para pintar con una máscara del catálogo:
    /// qué máscara, con qué color y qué brillo, qué ancho tiene, cuántas veces
    /// cabe el dibujo a lo largo y a qué velocidad corre, cómo se cierra en los
    /// extremos y cómo se apaga. Es un dato inmutable: se puede guardar en una
    /// receta (<see cref="Efectos.Recetas"/>) o construir a mano.
    ///
    /// El ancho de la banda que se muestrea sale de dos números: «Ancho» es el
    /// ancho real de la estela en píxeles y «AnchoTextura» es el ancho con el que
    /// la máscara se ve entera por lo ancho (su mitad central). Una estela el
    /// doble de ancha que su AnchoTextura muestra toda la altura de la máscara.
    /// </summary>
    public struct PinturaDeCinta
    {
        /// <summary>Máscara del catálogo («Estelas/EstelaDeBrillo»…).</summary>
        public string Mascara;
        /// <summary>Tratamiento aplicado a la máscara antes de pintar.</summary>
        public Tratamiento Tratamiento;
        /// <summary>Color de la estela (si hay Degradado, se usa el degradado).</summary>
        public Color Color;
        /// <summary>Brillo global (1 = el color tal cual; 2 = el doble de luz).</summary>
        public float Intensidad;
        /// <summary>Ancho de la estela en píxeles.</summary>
        public float Ancho;
        /// <summary>Ancho (píxeles) con el que la máscara se ve entera por lo ancho.</summary>
        public float AnchoTextura;
        /// <summary>La banda puede ser más ancha que la máscara (la máscara se repite a lo ancho).</summary>
        public bool Enrollar;
        /// <summary>Cuántas veces cabe la máscara a lo largo de la estela.</summary>
        public float Repeticiones;
        /// <summary>Vueltas por segundo del dibujo (positivo: corre de la punta hacia la cola).</summary>
        public float Desplazamiento;
        /// <summary>0..1 — cuánto se cierra la estela en la cola.</summary>
        public float EstrechaCola;
        /// <summary>0..1 — cuánto se cierra la estela en la punta.</summary>
        public float EstrechaPunta;
        /// <summary>Fracción de la estela (0..0.5) que ocupa cada estrechamiento.</summary>
        public float ZonaEstrecha;
        /// <summary>Cómo se apaga la luz a lo largo.</summary>
        public FundidoEstela Fundido;
        /// <summary>Rampa de colores a lo largo de la estela (null = Color fijo).</summary>
        public Color[] Degradado;
        /// <summary>Mezcla de pantalla (la luz nunca se quema aunque se junten muchas estelas).</summary>
        public bool Pantalla;

        /// <summary>La estela más simple: una máscara, un color y un ancho, con el fundido clásico.</summary>
        public static PinturaDeCinta Basica(string mascara, Color color, float ancho)
        {
            return new PinturaDeCinta
            {
                Mascara = mascara,
                Color = color,
                Intensidad = 1f,
                Ancho = ancho,
                AnchoTextura = ancho,
                Repeticiones = 1f,
                ZonaEstrecha = 0.25f,
                Fundido = FundidoEstela.Raiz,
            };
        }
    }

    /// <summary>
    /// EstelaPintada — v6.220 — LA ESTELA PINTADA CON MÁSCARA.
    ///
    /// La estela guarda el camino que ha recorrido algo (un proyectil, un arma)
    /// y lo pinta con una máscara del catálogo:
    ///
    ///   1. EMPUJAR la posición en cada tick: <see cref="Empujar"/>. La estela
    ///      recuerda como mucho <see cref="MaxPuntos"/> posiciones y
    ///      <see cref="MaxLongitud"/> píxeles de camino; los saltos bruscos
    ///      (un teletransporte) la reinician para que no se dibuje una raya
    ///      cruzando la pantalla.
    ///   2. DIBUJAR: <see cref="Dibujar"/>. Se construye una cinta de dos
    ///      vértices por punto (el mismo relevo de triángulos con textura del
    ///      estudio) y se suma a la pantalla con mezcla aditiva.
    ///
    /// La geometría (<see cref="Construir"/>) y los colores son funciones puras:
    /// no necesitan tarjeta gráfica y se pueden comprobar en el servidor.
    /// El dibujo sí necesita la tarjeta y no hace nada en un servidor dedicado.
    ///
    /// v6.233 — EL ODÓMETRO Y EL RETROCESO: la estela cuenta cuánto ha
    /// recorrido (<see cref="Odometro"/>) y sabe decir qué punto de su camino
    /// queda a tantos píxeles detrás de la punta (<see cref="PuntoAlRetroceso"/>):
    /// con eso las figuras solares escriben sus runas clavadas en el mundo.
    /// </summary>
    public sealed class EstelaPintada
    {
        /// <summary>Posiciones recordadas como mucho.</summary>
        public const int MaxPuntos = 24;
        /// <summary>Largo recordado como mucho, en píxeles.</summary>
        public const float MaxLongitud = 420f;
        /// <summary>Un salto mayor que esto se toma por teletransporte (la estela se reinicia).</summary>
        public const float SaltoMaximo = 1000f;
        /// <summary>Un avance menor que esto no se apunta (evita puntos repetidos).</summary>
        public const float UmbralDeRepeticion = 0.05f;

        private readonly Vector2[] _puntos = new Vector2[MaxPuntos];

        /// <summary>Crea una estela con su pintura.</summary>
        public EstelaPintada(PinturaDeCinta pintura)
        {
            Pintura = pintura;
        }

        /// <summary>Cómo se pinta esta estela.</summary>
        public PinturaDeCinta Pintura;
        /// <summary>0..1 — cuánto se suaviza el camino (0 = esquinas tal cual, 1 = muy redondeado).</summary>
        public float Suavizado = 0.5f;
        /// <summary>Tic del último empuje (0 si nunca).</summary>
        public uint UltimoEmpuje { get; private set; }

        /// <summary>
        /// v6.233 — EL ODÓMETRO: cuántos píxeles ha recorrido la estela desde su
        /// último reinicio (el salto de un teletransporte lo pone a cero). Las
        /// runas del camino de las figuras solares lo leen para quedarse clavadas
        /// en el mundo mientras la figura avanza.
        /// </summary>
        public float Odometro { get; private set; }

        /// <summary>v6.233 — El tic en que el camino creció por última vez (0 si nunca): separa «parado» de «avanzando».</summary>
        public uint TickDelUltimoAvance { get; private set; }

        /// <summary>Posiciones recordadas.</summary>
        public int Cuenta { get; private set; }

        /// <summary>Largo del camino recordado, en píxeles.</summary>
        public float Longitud
        {
            get
            {
                float suma = 0f;
                for (int i = 1; i < Cuenta; i++) suma += Vector2.Distance(_puntos[i], _puntos[i - 1]);
                return suma;
            }
        }

        /// <summary>Borra el camino.</summary>
        public void Limpiar()
        {
            Cuenta = 0;
            Odometro = 0f;
        }

        /// <summary>
        /// Apunta una posición nueva (coordenadas de mundo). Devuelve true si la
        /// estela cambió. Las posiciones no válidas (NaN o infinito) se ignoran.
        /// </summary>
        public bool Empujar(Vector2 posicion, uint tick)
        {
            UltimoEmpuje = tick;
            if (!EsValida(posicion)) return false;
            if (Cuenta > 0)
            {
                float avance = Vector2.Distance(posicion, _puntos[0]);
                if (avance < UmbralDeRepeticion) return false;
                if (avance > SaltoMaximo) { Cuenta = 0; Odometro = 0f; }
                else Odometro += avance;
            }
            TickDelUltimoAvance = tick;
            if (Cuenta < MaxPuntos) Cuenta++;
            for (int i = Cuenta - 1; i > 0; i--) _puntos[i] = _puntos[i - 1];
            _puntos[0] = posicion;
            Recortar();
            return true;
        }

        /// <summary>
        /// Fija el camino de golpe, de la posición más vieja a la más nueva (para
        /// haces entre dos puntos o estelas de prueba). Las posiciones no válidas
        /// se saltan; devuelve cuántas se guardaron. El camino fijado se guarda
        /// tal cual (hasta <see cref="MaxPuntos"/> posiciones), sin el recorte de
        /// largo: un haz puede medir más de <see cref="MaxLongitud"/> píxeles.
        /// </summary>
        public int FijarCamino(Vector2[] camino)
        {
            Cuenta = 0;
            if (camino == null) return 0;
            int guardadas = 0;
            for (int i = camino.Length - 1; i >= 0 && Cuenta < MaxPuntos; i--)
            {
                if (!EsValida(camino[i])) continue;
                _puntos[Cuenta++] = camino[i];
                guardadas++;
            }
            return Cuenta;
        }

        /// <summary>
        /// v6.233 — El punto del camino que queda a «distancia» píxeles detrás de
        /// la punta (hacia la cola). «rumbo» es la dirección de avance en ese
        /// tramo (de la cola hacia la punta). Devuelve false si la estela no tiene
        /// camino o si el camino se acaba ANTES de la distancia pedida (entonces
        /// «posicion» es lo más atrás que se llegó).
        /// </summary>
        public bool PuntoAlRetroceso(float distancia, out Vector2 posicion, out Vector2 rumbo)
        {
            posicion = Vector2.Zero;
            rumbo = Vector2.UnitX;
            if (Cuenta == 0) return false;
            posicion = _puntos[0];
            float restante = distancia;
            if (float.IsNaN(restante) || restante <= 0f) return restante <= 0f;
            if (float.IsInfinity(restante)) return false;
            for (int i = 1; i < Cuenta && restante > 0f; i++)
            {
                Vector2 tramo = _puntos[i] - _puntos[i - 1];
                float largo = tramo.Length();
                if (largo <= 0.0001f) continue;
                Vector2 atras = tramo / largo;
                rumbo = -atras;
                if (largo >= restante)
                {
                    posicion = _puntos[i - 1] + atras * restante;
                    restante = 0f;
                }
                else
                {
                    posicion = _puntos[i];
                    restante -= largo;
                }
            }
            return restante <= 0f;
        }

        private static bool EsValida(Vector2 v)
        {
            return !float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsInfinity(v.X) && !float.IsInfinity(v.Y);
        }

        private void Recortar()
        {
            float recorrido = 0f;
            for (int i = 1; i < Cuenta; i++)
            {
                recorrido += Vector2.Distance(_puntos[i], _puntos[i - 1]);
                if (recorrido > MaxLongitud)
                {
                    Cuenta = i;
                    return;
                }
            }
        }

        /// <summary>
        /// Copia el camino a «destino», de la cola a la punta, con el suavizado
        /// aplicado (los dos extremos se conservan tal cual). Devuelve cuántos
        /// puntos copió (0 si la estela está vacía).
        /// </summary>
        public int Camino(Vector2[] destino)
        {
            if (destino == null || Cuenta == 0) return 0;
            int n = Math.Min(Cuenta, destino.Length);
            for (int k = 0; k < n; k++) destino[k] = _puntos[n - 1 - k];
            float s = MathHelper.Clamp(Suavizado, 0f, 1f);
            if (n < 3 || s <= 0f) return n;
            Vector2 anterior = destino[0];
            for (int k = 1; k < n - 1; k++)
            {
                Vector2 actual = destino[k];
                Vector2 suave = actual * 0.5f + (anterior + destino[k + 1]) * 0.25f;
                destino[k] = actual + (suave - actual) * s;
                anterior = actual;
            }
            return n;
        }

        /// <summary>Dibuja la estela (coordenadas de pantalla = mundo − «pantalla»). Devuelve true si pintó.</summary>
        public bool Dibujar(Vector2 pantalla, float tiempo)
        {
            return DibujarCamino(Pintura, pantalla, tiempo);
        }

        /// <summary>Dibuja esta estela con otra pintura (para las capas de un haz).</summary>
        public bool DibujarCon(PinturaDeCinta pintura, Vector2 pantalla, float tiempo)
        {
            return DibujarCamino(pintura, pantalla, tiempo);
        }

        private bool DibujarCamino(PinturaDeCinta pintura, Vector2 pantalla, float tiempo)
        {
            int n = Camino(_camino);
            return n >= 2 && DibujarCamino(pintura, _camino, n, pantalla, tiempo);
        }

        // ── LAS REGLAS DE LA PINTURA (funciones puras) ──

        /// <summary>Fracción de ancho en el punto u (0 cola → 1 punta): se cierra en los extremos, sin esquinas duras.</summary>
        public static float Estrechamiento(PinturaDeCinta p, float u)
        {
            if (float.IsNaN(u)) u = 0f;
            u = MathHelper.Clamp(u, 0f, 1f);
            float zona = MathHelper.Clamp(p.ZonaEstrecha, 0.01f, 0.5f);
            float factor = 1f;
            if (u < zona)
            {
                float t = u / zona;
                factor = 1f - (1f - t) * (1f - t) * MathHelper.Clamp(p.EstrechaCola, 0f, 1f);
            }
            else if (u > 1f - zona)
            {
                float t = (1f - u) / zona;
                factor = 1f - (1f - t) * (1f - t) * MathHelper.Clamp(p.EstrechaPunta, 0f, 1f);
            }
            return factor;
        }

        /// <summary>Brillo relativo en el punto u (0 cola → 1 punta), según el fundido.</summary>
        public static float FactorDeFundido(PinturaDeCinta p, float u)
        {
            if (float.IsNaN(u)) u = 0f;
            u = MathHelper.Clamp(u, 0f, 1f);
            switch (p.Fundido)
            {
                case FundidoEstela.Lineal:
                    return u;
                case FundidoEstela.Raiz:
                    return (float)Math.Sqrt(u);
                case FundidoEstela.Cuadrado:
                    return u * u;
                case FundidoEstela.InversoLineal:
                    return 1f - u;
                case FundidoEstela.InversoRaiz:
                    return (float)Math.Sqrt(1f - u);
                case FundidoEstela.EntradaYSalida:
                    {
                        float zona = MathHelper.Clamp(p.ZonaEstrecha, 0.01f, 0.5f);
                        return Math.Min(1f, Math.Min(u / zona, (1f - u) / zona));
                    }
                default:
                    return 1f;
            }
        }

        /// <summary>El color de la estela en el punto u: el fijo o el del degradado.</summary>
        public static Color ColorEn(PinturaDeCinta p, float u)
        {
            if (p.Degradado != null && p.Degradado.Length > 0) return Efectos.Mascaras.MuestraRampa(p.Degradado, u);
            return p.Color;
        }

        /// <summary>
        /// El color que lleva cada vértice: el tinte por el brillo, con el alfa
        /// igual al brillo (la familia premultiplicada de la casa). La mezcla
        /// aditiva de la estela suma el color tal cual, así el brillo 0.5 da
        /// exactamente la mitad de luz.
        /// </summary>
        public static Color ColorDeEstela(Color color, float brillo)
        {
            if (float.IsNaN(brillo) || brillo <= 0f) return new Color(0, 0, 0, 0);
            float r = color.R * brillo, g = color.G * brillo, b = color.B * brillo, a = 255f * brillo;
            return new Color((byte)Math.Min(255f, r), (byte)Math.Min(255f, g), (byte)Math.Min(255f, b),
                (byte)Math.Min(255f, a));
        }

        /// <summary>
        /// Construye la cinta de la estela: dos vértices por punto, a cada lado
        /// del camino. Devuelve cuántos vértices escribió (0 si no hay cinta).
        ///
        /// «pantalla» se resta a las posiciones (mundo → pantalla). «tiempo»
        /// desplaza el dibujo a lo largo. Los vértices van de la cola a la punta;
        /// su coordenada de textura U crece de la cola a la punta sin dar la
        /// vuelta (las repeticiones y el desplazamiento se le suman, y es el
        /// muestreo repetido de la tarjeta el que hace que el dibujo se repita:
        /// así ningún tramo se dibuja al revés) y la V abarca la banda central de
        /// la máscara, simétrica alrededor de 0.5.
        /// </summary>
        public static int Construir(PinturaDeCinta p, Vector2[] pts, int n, Vector2 pantalla, float tiempo,
            VertexPositionColorTexture[] vertices)
        {
            if (pts == null || vertices == null || n < 2 || n * 2 > vertices.Length) return 0;
            for (int k = 0; k < n; k++)
            {
                if (!EsValida(pts[k])) return 0;
            }
            if (float.IsNaN(tiempo) || float.IsInfinity(tiempo)) tiempo = 0f;

            float ancho = p.Ancho;
            if (float.IsNaN(ancho) || float.IsInfinity(ancho) || ancho < 0f) ancho = 0f;
            float banda = p.AnchoTextura > 0f ? ancho / p.AnchoTextura : 1f;
            if (float.IsNaN(banda) || float.IsInfinity(banda)) banda = 1f;
            banda = p.Enrollar ? Math.Max(0.02f, banda) : MathHelper.Clamp(banda, 0.02f, 2f);
            float repeticiones = p.Repeticiones;
            if (float.IsNaN(repeticiones) || repeticiones < 0f || float.IsInfinity(repeticiones)) repeticiones = 0f;
            float desplazamiento = float.IsNaN(p.Desplazamiento) || float.IsInfinity(p.Desplazamiento) ? 0f : p.Desplazamiento;

            for (int k = 0; k < n; k++)
            {
                int anterior = Math.Max(0, k - 1);
                int siguiente = Math.Min(n - 1, k + 1);
                Vector2 tangente = pts[siguiente] - pts[anterior];
                if (tangente.LengthSquared() < 1e-8f)
                {
                    tangente = k > 0 ? pts[k] - pts[k - 1] : (k + 1 < n ? pts[k + 1] - pts[k] : Vector2.UnitX);
                }
                if (tangente.LengthSquared() < 1e-8f) tangente = Vector2.UnitX;
                else tangente.Normalize();
                Vector2 normal = new Vector2(-tangente.Y, tangente.X);

                float u = k / (float)(n - 1);
                float medio = Math.Max(0.5f, ancho * 0.5f * Estrechamiento(p, u));
                float ut = u * repeticiones + desplazamiento * tiempo;
                if (float.IsNaN(ut) || float.IsInfinity(ut)) ut = u;
                Color color = ColorDeEstela(ColorEn(p, u), p.Intensidad * FactorDeFundido(p, u));
                Vector2 posicion = pts[k] - pantalla;

                vertices[2 * k] = new VertexPositionColorTexture(
                    new Vector3(posicion + normal * medio, 0f), color,
                    new Vector2(ut, 0.5f - banda * 0.25f));
                vertices[2 * k + 1] = new VertexPositionColorTexture(
                    new Vector3(posicion - normal * medio, 0f), color,
                    new Vector2(ut, 0.5f + banda * 0.25f));
            }
            return n * 2;
        }

        // ── EL DIBUJO (necesita tarjeta gráfica) ──

        private static VertexPositionColorTexture[] _vertices = new VertexPositionColorTexture[MaxPuntos * 2];
        private static Vector2[] _camino = new Vector2[MaxPuntos];
        private static BasicEffect _efecto;
        private static BlendState _aditiva;
        private static BlendState _pantalla;
        private static int _profundidad;

        /// <summary>True si la estela puede dibujarse en esta máquina (hay tarjeta gráfica).</summary>
        public static bool PuedeDibujar => Efectos.Mascaras.HayGraficos;

        /// <summary>
        /// Abre el lote de primitivas de las estelas: cierra el lote del juego si
        /// estaba abierto (la sonda de la casa). Se puede llamar varias veces
        /// seguidas; cada llamada se cierra con <see cref="CerrarLote"/>.
        /// </summary>
        public static void AbrirLote()
        {
            if (!PuedeDibujar) return;   // sin tarjeta gráfica no hay lote que abrir
            if (_profundidad == 0) VFXCore.CerrarLoteSiAbierto();
            _profundidad++;
        }

        /// <summary>
        /// Cierra el lote de primitivas y devuelve el lote aditivo de la casa
        /// (solo si lo teníamos que devolver nosotros).
        /// </summary>
        public static void CerrarLote()
        {
            if (_profundidad <= 0) return;   // par de guardia (también sin tarjeta gráfica)
            _profundidad--;
            if (_profundidad == 0 && !VFXCore.LoteAbierto)
            {
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            }
        }

        /// <summary>
        /// Dibuja un camino con una pintura. «pts» lleva «n» posiciones de mundo
        /// (de la cola a la punta); «pantalla» es lo que se resta a cada una.
        /// Devuelve true si pintó.
        /// </summary>
        public static bool DibujarCamino(PinturaDeCinta pintura, Vector2[] pts, int n, Vector2 pantalla, float tiempo)
        {
            if (!PuedeDibujar || pts == null || n < 2) return false;
            Texture2D textura = Efectos.Mascaras.Tratada(pintura.Mascara, pintura.Tratamiento, pintura.Degradado);
            if (textura == null || textura.IsDisposed) return false;
            int cantidad = Construir(pintura, pts, n, pantalla, tiempo, _vertices);
            if (cantidad < 4) return false;
            return Volcar(textura, pintura.Pantalla, cantidad);
        }

        private static bool Volcar(Texture2D textura, bool pantalla, int cantidad)
        {
            try
            {
                GraphicsDevice gd = Main.graphics.GraphicsDevice;
                if (_efecto == null)
                {
                    _efecto = new BasicEffect(gd)
                    {
                        LightingEnabled = false,
                        VertexColorEnabled = true,
                        TextureEnabled = true,
                        Alpha = 1f,
                    };
                }
                if (_aditiva == null)
                {
                    // suma directa: la máscara ya trae su color multiplicado por la cobertura
                    _aditiva = new BlendState
                    {
                        ColorSourceBlend = Blend.One,
                        ColorDestinationBlend = Blend.One,
                        AlphaSourceBlend = Blend.One,
                        AlphaDestinationBlend = Blend.One,
                    };
                    // la mezcla de pantalla de la casa: dst += rgb·(1−dst), nunca se quema
                    _pantalla = new BlendState
                    {
                        ColorSourceBlend = Blend.InverseDestinationColor,
                        ColorDestinationBlend = Blend.One,
                        AlphaSourceBlend = Blend.One,
                        AlphaDestinationBlend = Blend.One,
                    };
                }
                _efecto.Texture = textura;
                _efecto.World = Main.GameViewMatrix.TransformationMatrix;
                _efecto.View = Matrix.Identity;
                _efecto.Projection = Matrix.CreateOrthographicOffCenter(
                    0, Main.screenWidth, Main.screenHeight, 0, 0, -1);

                gd.BlendState = pantalla ? _pantalla : _aditiva;
                gd.DepthStencilState = DepthStencilState.None;
                gd.RasterizerState = RasterizerState.CullNone;
                // muestreo repetido en los dos ejes: el dibujo se repite a lo largo
                // (repeticiones y desplazamiento) y, si la banda es más ancha que la
                // máscara, también a lo ancho
                gd.SamplerStates[0] = SamplerState.LinearWrap;

                foreach (EffectPass pase in _efecto.CurrentTechnique.Passes)
                {
                    pase.Apply();
                    gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, _vertices, 0, cantidad - 2);
                }
                return true;
            }
            catch (Exception ex)
            {
                RegistroSistema.Fallo("EstelaPintada", ex);
                return false;
            }
        }

        /// <summary>Libera el efecto y los estados de mezcla (lo llama el Unload del mod).</summary>
        public static void Descargar()
        {
            if (_efecto != null && !_efecto.IsDisposed) _efecto.Dispose();
            if (_aditiva != null && !_aditiva.IsDisposed) _aditiva.Dispose();
            if (_pantalla != null && !_pantalla.IsDisposed) _pantalla.Dispose();
            _efecto = null;
            _aditiva = null;
            _pantalla = null;
            _profundidad = 0;
        }
    }
}
