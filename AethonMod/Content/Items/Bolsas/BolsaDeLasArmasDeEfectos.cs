using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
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
    /// v6.222 — LA BOLSA RENOVADA (la carta: «todas las nuevas armas ponlas
    /// en la misma bolsa y dáselas al jugador»): se suman LAS VEINTISÉIS
    /// ARMAS DE LA LIBRERÍA COMBINADA — la Ira de un Ser Exterior de
    /// referencia (el haz del jefe y del grimorio), sus tres versiones con
    /// los efectos nuevos (Alba, Eclipse, Marea), doce haces propios de la
    /// librería y diez armas de estela con los polvos nuevos.
    ///
    /// v6.223 — EL ARMA ÚNICA DE LA VERSIÓN VIAJA AQUÍ (la carta: «quiero
    /// que crees una nueva arma única, esta debes dársela al jugador» y
    /// «toda arma nueva va en una bolsa y debes dársela al jugador»): EL
    /// METRÓNOMO TARDÍO entra en el Contenido(), y la regla R8 se aprieta:
    /// la bolsa nace al entrar al mundo salvo que el jugador ya lleve LA
    /// BOLSA o EL ARMA DE ESTA VERSIÓN. Quien guarda la bolsa en un cofre y
    /// solo trae un arma vieja vuelve a recibirla (y como solo entrega lo
    /// que falte, nadie se queda sin el arma nueva).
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
        protected override string Nota => "Las armas de la librería combinada de efectos: las siete de la v6.221, las veintiséis de la v6.222 y el Metrónomo Tardío de la v6.223";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();

            // ── LAS SIETE DE LA v6.221 ──
            l.Add((ModContent.ItemType<AgujaDelAlba>(), 1));       // la estela de brillo delgada
            l.Add((ModContent.ItemType<DardoDelTrueno>(), 1));     // la estela de rayo, con cadena
            l.Add((ModContent.ItemType<FarolDeLava>(), 1));        // la estela de lava, que estalla
            l.Add((ModContent.ItemType<SilabaSuelta>(), 1));       // la estela de tinta, que persigue
            l.Add((ModContent.ItemType<BarridoDeCometa>(), 1));    // el barrido ancho
            l.Add((ModContent.ItemType<FaroDePlasma>(), 1));       // el haz de plasma sostenido
            l.Add((ModContent.ItemType<FaroDeEscarcha>(), 1));     // el haz de escarcha sostenido

            // ── LAS VEINTISÉIS DE LA v6.222 (la librería combinada) ──
            // la referencia y sus tres versiones
            l.Add((ModContent.ItemType<IraDeUnSerExterior>(), 1));         // el haz de referencia del jefe y del grimorio
            l.Add((ModContent.ItemType<IraDeUnSerExteriorAlba>(), 1));     // la Ira del alba
            l.Add((ModContent.ItemType<IraDeUnSerExteriorEclipse>(), 1));  // la Ira del eclipse
            l.Add((ModContent.ItemType<IraDeUnSerExteriorMarea>(), 1));    // la Ira de la marea
            // los doce haces propios
            l.Add((ModContent.ItemType<AgujaDelCometa>(), 1));
            l.Add((ModContent.ItemType<PrismaDeLosSieteAngulos>(), 1));
            l.Add((ModContent.ItemType<SerpienteDeTinta>(), 1));
            l.Add((ModContent.ItemType<LatigoDeCometa>(), 1));
            l.Add((ModContent.ItemType<OjosDelEspejo>(), 1));
            l.Add((ModContent.ItemType<ColumnaDelCielo>(), 1));
            l.Add((ModContent.ItemType<VeredictoDelAlba>(), 1));
            l.Add((ModContent.ItemType<HiloQueCose>(), 1));
            l.Add((ModContent.ItemType<TruenoDelEco>(), 1));
            l.Add((ModContent.ItemType<PenduloEmpapado>(), 1));
            l.Add((ModContent.ItemType<BrujulaQueFija>(), 1));
            l.Add((ModContent.ItemType<RelojDeLasDosLunas>(), 1));
            // las diez armas de estela
            l.Add((ModContent.ItemType<ChispaRunica>(), 1));
            l.Add((ModContent.ItemType<FuegoFatuo>(), 1));
            l.Add((ModContent.ItemType<AbanicoDePlumas>(), 1));
            l.Add((ModContent.ItemType<JabalinaDeEscarcha>(), 1));
            l.Add((ModContent.ItemType<RelampagoEncadenado>(), 1));
            l.Add((ModContent.ItemType<CometaDeTinta>(), 1));
            l.Add((ModContent.ItemType<AnillosDelVacio>(), 1));
            l.Add((ModContent.ItemType<VelaDelAlba>(), 1));
            l.Add((ModContent.ItemType<CuernoDeLaMarea>(), 1));
            l.Add((ModContent.ItemType<ArpaDeEstrellas>(), 1));
            // ── EL ARMA ÚNICA DE LA v6.223 ──
            l.Add((ModContent.ItemType<MetronomoTardio>(), 1));    // la esfera solar en su cubo de caras espaciales
            return l;
        }

        /// <summary>
        /// v6.223 — ¿El jugador ya lleva el kit de la versión? Devuelve
        /// verdadero si lleva LA BOLSA o EL ARMA DE ESTA VERSIÓN (el
        /// Metrónomo Tardío). Con las armas viejas de la v6.221 y de la
        /// v6.222 NO basta: quien las trae en la mano y guardó la bolsa en
        /// un cofre vuelve a recibir la bolsa al entrar al mundo, y como
        /// solo entrega lo que falte, el arma nueva le llega sin duplicar
        /// ninguna otra (la regla R8: toda arma nueva llega al jugador).
        /// </summary>
        public static bool LlevaElKit(Player jugador)
        {
            int bolsa = ModContent.ItemType<BolsaDeLasArmasDeEfectos>();
            for (int k = 0; k < 58; k++)
            {
                Item it = jugador.inventory[k];
                if (it == null || it.IsAir) continue;
                if (it.type == bolsa) return true;
                if (EsElArmaDeLaV6223(it.type)) return true;
            }
            return false;
        }

        /// <summary>El arma única de la v6.223: el Metrónomo Tardío.</summary>
        public static bool EsElArmaDeLaV6223(int tipo)
            => tipo == ModContent.ItemType<MetronomoTardio>();

        /// <summary>Si el tipo es una de las veintiséis armas nuevas de la v6.222.</summary>
        public static bool EsNuevaDeLaV6222(int tipo)
        {
            return tipo == ModContent.ItemType<IraDeUnSerExterior>()
                || tipo == ModContent.ItemType<IraDeUnSerExteriorAlba>()
                || tipo == ModContent.ItemType<IraDeUnSerExteriorEclipse>()
                || tipo == ModContent.ItemType<IraDeUnSerExteriorMarea>()
                || tipo == ModContent.ItemType<AgujaDelCometa>()
                || tipo == ModContent.ItemType<PrismaDeLosSieteAngulos>()
                || tipo == ModContent.ItemType<SerpienteDeTinta>()
                || tipo == ModContent.ItemType<LatigoDeCometa>()
                || tipo == ModContent.ItemType<OjosDelEspejo>()
                || tipo == ModContent.ItemType<ColumnaDelCielo>()
                || tipo == ModContent.ItemType<VeredictoDelAlba>()
                || tipo == ModContent.ItemType<HiloQueCose>()
                || tipo == ModContent.ItemType<TruenoDelEco>()
                || tipo == ModContent.ItemType<PenduloEmpapado>()
                || tipo == ModContent.ItemType<BrujulaQueFija>()
                || tipo == ModContent.ItemType<RelojDeLasDosLunas>()
                || tipo == ModContent.ItemType<ChispaRunica>()
                || tipo == ModContent.ItemType<FuegoFatuo>()
                || tipo == ModContent.ItemType<AbanicoDePlumas>()
                || tipo == ModContent.ItemType<JabalinaDeEscarcha>()
                || tipo == ModContent.ItemType<RelampagoEncadenado>()
                || tipo == ModContent.ItemType<CometaDeTinta>()
                || tipo == ModContent.ItemType<AnillosDelVacio>()
                || tipo == ModContent.ItemType<VelaDelAlba>()
                || tipo == ModContent.ItemType<CuernoDeLaMarea>()
                || tipo == ModContent.ItemType<ArpaDeEstrellas>();
        }
    }
}
