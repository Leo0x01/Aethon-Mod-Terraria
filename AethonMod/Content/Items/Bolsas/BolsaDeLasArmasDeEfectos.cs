using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria.ModLoader;
using AethonMod.Content.Weapons.Libreria;

namespace AethonMod.Content.Items.Bolsas
{
    /// <summary>
    /// BolsaDeLasArmasDeEfectos — v6.221 — LA BOLSA DE LAS ARMAS DE LA LIBRERÍA
    /// DE EFECTOS (bolsa 30 del cofre).
    ///
    /// LA LETRA: «con lo nuevo crea nuevas armas, luego ponlas en una bolsa y
    /// dasela al jugador». Las siete armas nacidas de la librería de estelas de
    /// la v6.220 viajan juntas aquí; cada una usa una receta distinta de la
    /// librería:
    ///
    ///   1. LA AGUJA DEL ALBA      — estela de brillo delgada
    ///   2. EL DARDO DEL TRUENO    — estela de rayo (con cadena)
    ///   3. EL FAROL DE LAVA       — estela de lava (estalla y prende)
    ///   4. LA SÍLABA SUELTA       — estela de tinta (persigue)
    ///   5. EL BARRIDO DE COMETA   — barrido ancho (bumerán cuerpo a cuerpo)
    ///   6. EL FARO DE PLASMA      — el haz de plasma sostenido
    ///   7. EL FARO DE ESCARCHA    — el haz de escarcha sostenido
    ///
    /// La misma semántica de la casa: bolsa permanente, clic derecho y solo
    /// entrega lo que FALTE. Además de entrar en el cofre maestro, la bolsa
    /// llega DIRECTO a la mano del jugador al entrar al mundo (la regla R8:
    /// nunca un arma nueva sin llegar al jugador).
    /// </summary>
    public class BolsaDeLasArmasDeEfectos : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Armas de Efectos";
        protected override string NombreCorto => "Bolsa de los Efectos";
        protected override Color ColorFiesta => new(150, 170, 255);
        protected override string Nota => "Las siete armas nacidas de la librería de estelas de la v6.220";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<AgujaDelAlba>(), 1));       // la estela de brillo delgada
            l.Add((ModContent.ItemType<DardoDelTrueno>(), 1));     // la estela de rayo, con cadena
            l.Add((ModContent.ItemType<FarolDeLava>(), 1));        // la estela de lava, que estalla
            l.Add((ModContent.ItemType<SilabaSuelta>(), 1));       // la estela de tinta, que persigue
            l.Add((ModContent.ItemType<BarridoDeCometa>(), 1));    // el barrido ancho
            l.Add((ModContent.ItemType<FaroDePlasma>(), 1));       // el haz de plasma sostenido
            l.Add((ModContent.ItemType<FaroDeEscarcha>(), 1));     // el haz de escarcha sostenido
            return l;
        }
    }
}
