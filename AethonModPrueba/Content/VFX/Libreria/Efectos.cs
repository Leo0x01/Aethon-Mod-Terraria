using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// EFECTOS — LA LIBRERÍA ÚNICA DE ESTELAS Y HACES DEL MOD (v6.222).
    ///
    /// LA LETRA: «investiga las librerías de estela y haz, o rayo concentrado
    /// y combinalas, modificalas o editalas para hacerlas mejor y convertirla
    /// en una unica libreria la cual sera usada para crear todas las estelas
    /// y hazes del mod».
    ///
    /// Hasta la v6.221 el mod repartía sus efectos en diez bibliotecas
    /// separadas (estelas sin textura, estelas pintadas, máscaras, curvas,
    /// recetas, haces por capas, haces del jefe, haces proyectados, soles
    /// rúnicos, rayos y cintas de rayo) más tres proyectiles de haz casi
    /// iguales (el arma de prueba, su copia y el rayo del jefe). Desde esta
    /// versión TODO vive aquí, bajo una sola puerta de entrada, y cada parte
    /// se llama por su oficio:
    ///
    ///   <c>Efectos.Mascaras</c>      el catálogo de texturas de efectos (374
    ///                                máscaras en 15 familias) y sus tratamientos;
    ///   <c>Efectos.Curvas</c>        las curvas de entrada y de salida con que
    ///                                nace y muere un efecto;
    ///   <c>Efectos.Recetas</c>        las recetas listas (estela de fuego, de
    ///                                lava, de rayo… y los haces por capas);
    ///   <c>Efectos.Estelas</c>        la cinta sin textura: el rastro que sigue
    ///                                a un proyectil (<see cref="RastroDeEstela"/>);
    ///   <see cref="EstelaPintada"/>   la cinta pintada con una máscara;
    ///   <c>Efectos.Haces</c>          el haz de dos emisores o de cono que usan
    ///                                los ataques del jefe Aethon;
    ///   <see cref="HazPorCapas"/>     el haz de máscaras apiladas (plasma,
    ///                                sol, escarcha);
    ///   <c>Efectos.HazProyectado</c>  el haz de plasma proyectado (tres colores);
    ///   <c>Efectos.Soles</c>          los soles rúnicos de 4 puntas (la carga
    ///                                y el estallido);
    ///   <c>Efectos.Rayos</c>          el rayo concentrado: el generador de
    ///                                troncos y horquillas con su recaída;
    ///   <c>Efectos.Cintas</c>         las cintas texturizadas y los filamentos
    ///                                con que se dibuja un rayo;
    ///   <c>Efectos.Recursos</c>       las texturas compartidas (ruido, bits,
    ///                                rampa, remolino) y las ayudas de siempre;
    ///   <c>Efectos.Conducto</c>       EL MOTOR DEL HAZ ÚNICO: un perfil (la
    ///                                receta del conducto) y una conducta (cómo
    ///                                se porta) bastan para engendrar cualquier
    ///                                haz del mod con <c>HazDeEfectosProyectil</c>.
    ///
    /// LO NUEVO DE LA FUSIÓN: el haz deja de ser un proyectil por arma. Un
    /// <c>PerfilDeHaz</c> dice cómo ES el conducto (paleta, capas,
    /// ancho, boca, polvo, arcos) y una <c>ConductaDeHaz</c> dice cómo
    /// SE PORTA (a quién mira, de dónde nace, qué hace al golpear). El mismo
    /// dibujo — la pila de capas del rayo de prueba, intacta — sirve para el
    /// arma de referencia «Ira de un Ser Exterior», para el haz del jefe Aethon
    /// Sellado (hostil) y para todas las armas nuevas de la librería. Y como
    /// estelas y haces comparten casa, un haz puede llevar estela pintada en
    /// su boca y arcos de rayo por sus márgenes sin salir de aquí.
    ///
    /// LOS CONTRATOS QUE NO CAMBIAN (la ley de la casa): TODO dibujo termina
    /// dejando el lote de vanilla ABIERTO (<see cref="VFXCore.RestaurarLoteVanilla"/>),
    /// nada de «new» por frame en los caminos calientes y un efecto que tire
    /// jamás puede arrastrar el frame (el blindaje de <c>RegistroSistema</c>).
    /// </summary>
    public static partial class Efectos
    {
        /// <summary>El color de un brillo multiplicado por su alfa — la
        /// convención de la casa para las capas (rgb premultiplicado).</summary>
        public static Color Alfa(Color color, float factor) => Recursos.Alfa(color, factor);

        /// <summary>Una textura del mod por su ruta (sin cachear dos veces:
        /// la pide el catálogo de recursos).</summary>
        public static Texture2D Textura(string ruta) => Recursos.Tex(ruta);
    }
}
