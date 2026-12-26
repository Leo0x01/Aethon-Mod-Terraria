using Microsoft.Xna.Framework;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>Efectos.Recetas — la antigua RecetasVFX, dentro de la librería única.</summary>
    public static partial class Efectos
    {
        /// <summary>
        /// Efectos.Recetas — v6.220 — LAS RECETAS LISTAS PARA USAR.
        ///
        /// Cada método monta una <see cref="PinturaDeCinta"/> o un <see cref="HazPorCapas"/>
        /// con las máscaras del catálogo y los valores medidos en el estudio de cómo
        /// se pintan las estelas: qué máscara lleva, con qué tratamiento, cuántas
        /// veces se repite a lo largo y a qué velocidad corre el dibujo.
        ///
        /// Para inventar un efecto nuevo basta una línea:
        ///   var estela = new EstelaPintada(Efectos.Recetas.EstelaDeFuego(Color.Orange, 30f));
        /// </summary>
        public static partial class Recetas
        {
            /// <summary>El constructor general: cualquier máscara del catálogo, con los valores elegidos.</summary>
            public static PinturaDeCinta DeMascara(string mascara, Color color, float ancho,
                Tratamiento tratamiento = Tratamiento.Normal, float repeticiones = 1f, float desplazamiento = 0f,
                FundidoEstela fundido = FundidoEstela.Raiz, bool enrollar = false)
            {
                PinturaDeCinta p = PinturaDeCinta.Basica(mascara, color, ancho);
                p.Tratamiento = tratamiento;
                p.Repeticiones = repeticiones;
                p.Desplazamiento = desplazamiento;
                p.Fundido = fundido;
                p.Enrollar = enrollar;
                return p;
            }

            /// <summary>La estela suave y limpia: una línea de luz que se apaga hacia la cola.</summary>
            public static PinturaDeCinta EstelaDeBrillo(Color color, float ancho = 18f)
            {
                return DeMascara(global::AethonModPrueba.Content.VFX.Mascaras.EstelaDeBrillo, color, ancho);
            }

            /// <summary>La misma, fina (proyectiles pequeños y agujas de luz).</summary>
            public static PinturaDeCinta EstelaDeBrilloDelgada(Color color, float ancho = 8f)
            {
                return DeMascara(global::AethonModPrueba.Content.VFX.Mascaras.EstelaDeBrilloDelgada, color, ancho);
            }

            /// <summary>Fuego que corre por la estela: llamas aclaradas con la raíz, repetidas y en movimiento.</summary>
            public static PinturaDeCinta EstelaDeFuego(Color color, float ancho = 26f)
            {
                return DeMascara(global::AethonModPrueba.Content.VFX.Mascaras.LlamaDeEstela, color, ancho, Tratamiento.Raiz, 3f, 0.6f,
                    FundidoEstela.Raiz, true);
            }

            /// <summary>Lava: dibujo florecido que avanza despacio y se repite a lo ancho.</summary>
            public static PinturaDeCinta EstelaDeLava(Color color, float ancho = 30f)
            {
                return DeMascara(global::AethonModPrueba.Content.VFX.Mascaras.LavaFlorecida, color, ancho, Tratamiento.Raiz, 2f, 0.35f,
                    FundidoEstela.Raiz, true);
            }

            /// <summary>Rayo: solo el núcleo incandescente de la máscara, corriendo muy rápido.</summary>
            public static PinturaDeCinta EstelaDeRayo(Color color, float ancho = 14f)
            {
                return DeMascara(global::AethonModPrueba.Content.VFX.Mascaras.RayoReal2, color, ancho, Tratamiento.Nucleo, 2f, 2.5f,
                    FundidoEstela.Cuadrado);
            }

            /// <summary>Tinta: el rastro denso de una palabra cortada, sin movimiento.</summary>
            public static PinturaDeCinta EstelaDeTinta(Color color, float ancho = 20f)
            {
                return DeMascara(global::AethonModPrueba.Content.VFX.Mascaras.EstelaDeTinta, color, ancho, Tratamiento.Normal, 1f, 0f,
                    FundidoEstela.Lineal);
            }

            /// <summary>Humo: nube ancha y tenue que se deshace hacia la cola.</summary>
            public static PinturaDeCinta EstelaDeHumo(Color color, float ancho = 36f)
            {
                return DeMascara(global::AethonModPrueba.Content.VFX.Mascaras.HumoDeEstela, color, ancho, Tratamiento.Normal, 2f, 0.25f,
                    FundidoEstela.Lineal, true);
            }

            /// <summary>Barrido: el golpe ancho de un tajo (sin fundido: la máscara ya trae su forma).</summary>
            public static PinturaDeCinta EstelaBarrida(Color color, float ancho = 60f)
            {
                return DeMascara(global::AethonModPrueba.Content.VFX.Mascaras.Barrido, color, ancho, Tratamiento.Normal, 1f, 0f,
                    FundidoEstela.Ninguno);
            }

            /// <summary>Chispas: dibujo rugoso continuo (la máscara se repite sin costura).</summary>
            public static PinturaDeCinta EstelaDeChispas(Color color, float ancho = 10f)
            {
                return DeMascara(global::AethonModPrueba.Content.VFX.Mascaras.Chispa5Continua, color, ancho, Tratamiento.Raiz, 2f, 1.2f,
                    FundidoEstela.Raiz, true);
            }

            /// <summary>Una estela con los colores cambiando a lo largo (la punta «color punta», la cola «color cola»).</summary>
            public static PinturaDeCinta EstelaDegradada(Color colorCola, Color colorPunta, float ancho = 18f)
            {
                PinturaDeCinta p = EstelaDeBrillo(colorPunta, ancho);
                p.Degradado = new Color[] { colorCola, colorPunta };
                p.Fundido = FundidoEstela.Lineal;
                return p;
            }

            /// <summary>
            /// v6.233 — LA ESTELA DE RAMPAS: la misma idea con cualquier máscara del
            /// catálogo y todos los valores a la mano. «rampa» son los colores a lo
            /// largo (la primera parada en la cola, la última en la punta) e
            /// «intensidad» sube o baja la luz de toda la capa sin tocar sus colores.
            /// </summary>
            public static PinturaDeCinta EstelaDeRampa(Color[] rampa, string mascara, float ancho,
                float repeticiones = 1f, float desplazamiento = 0f, FundidoEstela fundido = FundidoEstela.Lineal,
                float intensidad = 1f, bool enrollar = false)
            {
                PinturaDeCinta p = DeMascara(mascara, Color.White, ancho, Tratamiento.Normal, repeticiones,
                    desplazamiento, fundido, enrollar);
                p.Degradado = rampa;
                p.Intensidad = intensidad;
                return p;
            }

            /// <summary>
            /// El haz de plasma: cinco capas sumadas (el resplandor ancho, la línea
            /// rugosa, las llamas, el brillo de fondo y el núcleo), cada una con su
            /// velocidad. «color» tiñe las capas intermedias.
            /// </summary>
            public static HazPorCapas HazDePlasma(Vector2 cola, Vector2 punta, Color color)
            {
                Color tenue = new Color(color.R / 2, color.G / 2, color.B / 2);
                HazPorCapas haz = new HazPorCapas(70f,
                    CapaDeHaz.De(global::AethonModPrueba.Content.VFX.Mascaras.HazAncho, tenue, 0.5f, 2f, 0.75f, 1f),
                    CapaDeHaz.De(global::AethonModPrueba.Content.VFX.Mascaras.LineaRugosa, color, 0.6f, 4f, 0.75f, 1f),
                    CapaDeHaz.De(global::AethonModPrueba.Content.VFX.Mascaras.LlamaDeEstela, color, 0.8f, 2f, 1.0f, 0.7f),
                    CapaDeHaz.De(global::AethonModPrueba.Content.VFX.Mascaras.GotaDeLuz, color, 0.5f, 3f, 1.25f, 0.45f),
                    CapaDeHaz.De(global::AethonModPrueba.Content.VFX.Mascaras.GotaDeLuz, Color.White, 0.9f, 6f, 1.5f, 0.25f));
                haz.Trazar(cola, punta);
                return haz;
            }

            /// <summary>El haz solar: el mismo cuerpo con el núcleo blanco al fondo y los tonos cálidos.</summary>
            public static HazPorCapas HazSolar(Vector2 cola, Vector2 punta)
            {
                return HazDePlasma(cola, punta, new Color(255, 170, 60));
            }

            /// <summary>El haz de escarcha: los mismos cinco pisos con el color frío del hielo.</summary>
            public static HazPorCapas HazDeEscarcha(Vector2 cola, Vector2 punta)
            {
                return HazDePlasma(cola, punta, new Color(120, 200, 255));
            }
        }
    }
}
