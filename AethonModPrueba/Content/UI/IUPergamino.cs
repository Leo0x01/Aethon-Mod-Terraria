using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace AethonModPrueba.Content.UI
{
    /// <summary>
    /// IUPergamino — v6.141 — EL PERGAMINO MURIÓ (la letra: «de hecho
    /// que no sea un pergamino, que sea un libro creado por la sforza
    /// en fullhd»): TODO su contenido y SU VIDA pasaron a
    /// IULibroDelEterno — EL LIBRO ABIERTO con el icono del grimorio
    /// junto al botón de logros del inventario. Esta clase queda como
    /// REDIRECTOR para los caminos viejos (la tecla P del altar y
    /// cualquier llamada): abrir el pergamino ES abrir EL LIBRO.
    /// </summary>
    public class IUPergamino : ModSystem
    {
        internal static bool Abierto => IULibroDelEterno.Abierto;

        public static void Abrir() => IULibroDelEterno.Abrir();

        public static void Cerrar() => IULibroDelEterno.Cerrar();
    }
}
