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
    /// v6.224 — LA BOLSA RENOVADA (la carta: «las nuevas armas se ven
    /// horribles borralas todas […] y crea un nuevo set de armas»): las
    /// veintisiete armas de la v6.221–v6.223 SE RETIRARON; el set NUEVO de
    /// la v6.224 — DIEZ armas de estela con texturas del proyecto que
    /// NADIE HABÍA USADO (Weapons/Libreria y los dibujos guardados de
    /// Projectiles) y una conducta distinta cada uno — y el
    /// METRÓNOMO TARDÍO (reh echo en esta versión: la esfera solar grande
    /// dentro de su cubo de seis caras espaciales) viajan ahora aquí. La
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
        protected override string Nota => "El set nuevo de armas de estela de la v6.224 (diez armas de texturas nunca usadas) y el Metrónomo Tardío rehecho";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();

            // ── EL SET NUEVO DE LA v6.224: DIEZ ARMAS DE ESTELA ──
            // (texturas del proyecto que ninguna clase usaba; cada arma se
            // comporta distinto — la carta: «asegurate de usar texturas
            // diferentes siempre usas las mismas»)
            l.Add((ModContent.ItemType<VeredictoDelAlba>(), 1));           // el anillo que orbita a su presa
            l.Add((ModContent.ItemType<TruenoDelEco>(), 1));              // el dardo que atraviesa y vuelve a herir
            l.Add((ModContent.ItemType<ColumnaDelCielo>(), 1));           // los tres rayos que caen del cielo
            l.Add((ModContent.ItemType<OjosDelEspejo>(), 1));             // el ojo que renace detrás
            l.Add((ModContent.ItemType<VelaDelAlba>(), 1));               // la llama que persigue
            l.Add((ModContent.ItemType<CuernoDeLaMarea>(), 1));           // la onda que empuja
            l.Add((ModContent.ItemType<RelojDeLasDosLunas>(), 1));        // la pesa que oscila
            l.Add((ModContent.ItemType<AbanicoDePlumas>(), 1));           // la pluma que marea en S
            l.Add((ModContent.ItemType<PrismaDeLosSieteAngulos>(), 1));    // la nube que hiere por roce
            l.Add((ModContent.ItemType<ArpaDeEstrellas>(), 1));           // la nota que rebota

            // ── EL ARMA ÚNICA (v6.223, REHECHA EN LA v6.224) ──
            l.Add((ModContent.ItemType<MetronomoTardio>(), 1));    // la esfera solar en su cubo de caras espaciales
            return l;
        }

        /// <summary>
        /// v6.224 — ¿El jugador ya lleva el kit de la versión? Devuelve
        /// verdadero si lleva LA BOLSA o CUALQUIERA de las armas de esta
        /// versión (el set nuevo o el Metrónomo rehecho). Quien trae solo
        /// un arma y guardó la bolsa en un cofre vuelve a recibirla al
        /// entrar al mundo; como solo entrega lo que falte, nadie duplica.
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

        /// <summary>Las armas de la v6.224: el set nuevo y el Metrónomo.</summary>
        public static bool EsDelSetV6224(int tipo)
        {
            if (tipo != ModContent.ItemType<VeredictoDelAlba>() && tipo != ModContent.ItemType<TruenoDelEco>()
                && tipo != ModContent.ItemType<ColumnaDelCielo>() && tipo != ModContent.ItemType<OjosDelEspejo>()
                && tipo != ModContent.ItemType<VelaDelAlba>() && tipo != ModContent.ItemType<CuernoDeLaMarea>()
                && tipo != ModContent.ItemType<RelojDeLasDosLunas>() && tipo != ModContent.ItemType<AbanicoDePlumas>()
                && tipo != ModContent.ItemType<PrismaDeLosSieteAngulos>() && tipo != ModContent.ItemType<ArpaDeEstrellas>())
            {
                return tipo == ModContent.ItemType<MetronomoTardio>();
            }
            return true;
        }
    }
}
