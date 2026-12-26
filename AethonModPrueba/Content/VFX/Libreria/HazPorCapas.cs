using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// CapaDeHaz — v6.220 — UNA DE LAS CAPAS DE LUZ DE UN HAZ.
    ///
    /// Un haz de verdad no es una línea: son varias máscaras superpuestas, cada
    /// una con su tinte, su ancho y su velocidad de desplazamiento. Al sumarse
    /// (mezcla aditiva) las capas se trenzan y el haz parece vivo.
    /// </summary>
    public struct CapaDeHaz
    {
        /// <summary>Máscara del catálogo que dibuja esta capa.</summary>
        public string Mascara;
        /// <summary>Tratamiento aplicado a la máscara.</summary>
        public Tratamiento Tratamiento;
        /// <summary>Color de la capa.</summary>
        public Color Tinte;
        /// <summary>Brillo de la capa (1 = el color tal cual).</summary>
        public float Intensidad;
        /// <summary>Cuántas veces cabe la máscara a lo largo del haz.</summary>
        public float Repeticiones;
        /// <summary>Vueltas por segundo del dibujo (positivo: corre hacia la cola).</summary>
        public float Velocidad;
        /// <summary>Parte del ancho total del haz que ocupa esta capa (0..1).</summary>
        public float FraccionDeAncho;
        /// <summary>La capa es más ancha que su máscara (la máscara se repite a lo ancho).</summary>
        public bool Enrollar;

        /// <summary>Una capa con los valores habituales.</summary>
        public static CapaDeHaz De(string mascara, Color tinte, float intensidad, float repeticiones, float velocidad,
            float fraccionDeAncho)
        {
            return new CapaDeHaz
            {
                Mascara = mascara,
                Tinte = tinte,
                Intensidad = intensidad,
                Repeticiones = repeticiones,
                Velocidad = velocidad,
                FraccionDeAncho = fraccionDeAncho,
            };
        }
    }

    /// <summary>
    /// HazPorCapas — v6.220 — EL HAZ DE VARIAS CAPAS.
    ///
    /// Es un camino recto (o curvo) pintado varias veces, una por capa, con
    /// mezcla aditiva. Cada capa se enciende y se apaga en los extremos del haz
    /// (la forma de los haces del estudio: entran y salen suavemente), se
    /// desplaza a su propia velocidad y ocupa una parte del ancho total.
    ///
    /// Uso: se crea con sus capas (<see cref="Efectos.Recetas.HazDePlasma"/> da uno
    /// ya montado), se llama <see cref="Trazar"/> con los dos extremos y luego
    /// <see cref="Dibujar"/> en cada frame.
    /// </summary>
    public sealed class HazPorCapas
    {
        /// <summary>Camino del haz: de la cola a la punta.</summary>
        public EstelaPintada Camino { get; }

        /// <summary>Las capas de luz, de la más ancha a la más fina.</summary>
        public List<CapaDeHaz> Capas { get; } = new List<CapaDeHaz>();

        /// <summary>Ancho total del haz en píxeles.</summary>
        public float Ancho { get; set; }

        /// <summary>Fracción del haz (0..0.5) que tarda en encenderse por la cola.</summary>
        public float Entrada { get; set; }

        /// <summary>Fracción del haz (0..0.5) que tarda en apagarse por la punta.</summary>
        public float Salida { get; set; }

        /// <summary>Mezcla de pantalla (la luz nunca se quema).</summary>
        public bool Pantalla { get; set; }

        /// <summary>Crea el haz con su ancho y sus capas.</summary>
        public HazPorCapas(float ancho, params CapaDeHaz[] capas)
        {
            Ancho = ancho;
            Entrada = 0.25f;
            Salida = 0.25f;
            Camino = new EstelaPintada(PinturaDeCinta.Basica(global::AethonModPrueba.Content.VFX.Mascaras.EstelaDeBrillo, Color.White, ancho))
            {
                Suavizado = 0f,
            };
            if (capas != null) Capas.AddRange(capas);
        }

        /// <summary>Cuántas capas tiene el haz.</summary>
        public int NumeroDeCapas => Capas.Count;

        /// <summary>
        /// Pone el haz en línea recta entre dos puntos (coordenadas de mundo),
        /// de la cola a la punta, con el número de tramos pedido.
        /// </summary>
        public void Trazar(Vector2 cola, Vector2 punta, int tramos = 12)
        {
            if (tramos < 1) tramos = 1;
            if (tramos > EstelaPintada.MaxPuntos - 1) tramos = EstelaPintada.MaxPuntos - 1;
            Vector2[] puntos = new Vector2[tramos + 1];
            for (int i = 0; i <= tramos; i++)
            {
                float t = i / (float)tramos;
                puntos[i] = cola + (punta - cola) * t;
            }
            Camino.FijarCamino(puntos);
        }

        /// <summary>La pintura con la que se dibuja una capa.</summary>
        public PinturaDeCinta PinturaDeLaCapa(CapaDeHaz capa)
        {
            float parte = capa.FraccionDeAncho;
            if (parte <= 0f || float.IsNaN(parte) || float.IsInfinity(parte)) parte = 1f;
            if (parte > 1f) parte = 1f;
            float anchoCapa = System.Math.Max(0.5f, Ancho * parte);
            return new PinturaDeCinta
            {
                Mascara = capa.Mascara,
                Tratamiento = capa.Tratamiento,
                Color = capa.Tinte,
                Intensidad = capa.Intensidad,
                Ancho = anchoCapa,
                AnchoTextura = anchoCapa,
                Enrollar = capa.Enrollar,
                Repeticiones = capa.Repeticiones,
                Desplazamiento = capa.Velocidad,
                ZonaEstrecha = Microsoft.Xna.Framework.MathHelper.Clamp(
                    System.Math.Max(Entrada, Salida), 0.01f, 0.5f),
                Fundido = FundidoEstela.EntradaYSalida,
                Pantalla = Pantalla,
            };
        }

        /// <summary>Dibuja todas las capas. Devuelve cuántas pintaron.</summary>
        public int Dibujar(Vector2 pantalla, float tiempo)
        {
            int pintadas = 0;
            if (!EstelaPintada.PuedeDibujar || Camino.Cuenta < 2) return 0;   // sin tarjeta gráfica (servidor) no pinta
            EstelaPintada.AbrirLote();
            try
            {
                for (int i = 0; i < Capas.Count; i++)
                {
                    if (Camino.DibujarCon(PinturaDeLaCapa(Capas[i]), pantalla, tiempo)) pintadas++;
                }
            }
            finally
            {
                EstelaPintada.CerrarLote();
            }
            return pintadas;
        }
    }
}
