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
    /// dasela al jugador».
    ///
    /// v6.225 — LA BOLSA DE SOLO EL METRÓNOMO (la carta: «puedes borrar las
    /// nuevas armas todas se ven horrible»): las DIEZ armas de estela de la
    /// v6.224 se retiraron enteras. La bolsa entrega ahora el METRÓNOMO
    /// TARDÍO (la esfera solar grande dentro de su cubo de seis caras
    /// espaciales) — el arma única de la casa. La
    /// bolsa solo entrega lo que FALTE: quien ya la tenía recibe las armas
    /// nuevas sin duplicar nada.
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
        protected override string Nota => "Los soles encerrados en sus figuras y la Ira de un Ser Exterior en la mano (v6.231)";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();


            // ── EL ARMA ÚNICA (v6.223, REHECHA EN LA v6.224) ──
            l.Add((ModContent.ItemType<CuboSolar>(), 1));    // la esfera solar en su cubo de caras espaciales
            // ── LA FORMA NUEVA DEL SOL (v6.230): doce ventanas pentagonales ──
            l.Add((ModContent.ItemType<DodecaedroSolar>(), 1));    // el sol rúnico en su dodecaedro
            // ── LA TERCERA FIGURA (v6.231): veinte ventanas triangulares ──
            l.Add((ModContent.ItemType<IcosaedroSolar>(), 1));    // el sol rúnico en su icosaedro
            // ── EL ARMA DE LA IRA (v6.231): la conducta del arma por fin dispara ──
            l.Add((ModContent.ItemType<IraDeUnSerExterior>(), 1)); // el conducto en la mano del portador
            return l;
        }

        /// <summary>
        /// v6.225 — ¿El jugador ya lleva el kit de la versión? Devuelve
        /// verdadero si lleva LA BOLSA o el CUBO SOLAR (las diez
        /// armas de estela se retiraron). Quien guardó la bolsa en un
        /// cofre y solo trae el Cubo Solar vuelve a recibirla al entrar al
        /// mundo; como solo entrega lo que falte, nadie duplica.
        /// </summary>
        public static bool LlevaElKit(Player jugador)
        {
            int bolsa = ModContent.ItemType<BolsaDeLasArmasDeEfectos>();
            for (int k = 0; k < 58; k++)
            {
                Item it = jugador.inventory[k];
                if (it == null || it.IsAir) continue;
                if (it.type == bolsa) return true;
                if (EsDelSetV6224(it.type)) return true;
            }
            return false;
        }

        /// <summary>Las armas de la casa: el Cubo Solar y el Dodecaedro Solar.</summary>
        public static bool EsDelSetV6224(int tipo)
        {
            // v6.225 — las diez armas de estela de la v6.224 se retiraron (la
            // carta: «puedes borrar las nuevas armas todas se ven horrible»):
            // el kit quedó en el Cubo Solar.
            // v6.230 — el Dodecaedro Solar se suma al kit.
            return tipo == ModContent.ItemType<CuboSolar>()
                || tipo == ModContent.ItemType<DodecaedroSolar>()
                || tipo == ModContent.ItemType<IcosaedroSolar>()
                || tipo == ModContent.ItemType<IraDeUnSerExterior>();
        }
    }
}
