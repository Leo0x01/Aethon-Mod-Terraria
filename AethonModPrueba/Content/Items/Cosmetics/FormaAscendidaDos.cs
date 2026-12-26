using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Items.Cosmetics
{    // ======================================================================
    //  v6.50.48 — LA FORMA ASCENDIDA 2: UN ITEM NUEVO, NO UN CAMBIO.
    //
    //  La letra del usuario: «tenias que crear un nuevo item de la forma
    //  ascendida no cambiar la que ya estaba, aun sigue sin verse divino,
    //  ademas las alas de serafin no llegan a extenderse por completo de
    //  arriba hasta abajo se quedan solo a mitad, necesitan mas plumas,
    //  al menos el doble y crear un nuevo item de la forma ascendida 2
    //  donde lo hagas mas divino y sagrado y al mismo tiempo implementes
    //  los cambios como las alas con mas plumas y todos esos efectos del
    //  anterior. ademas la forma ascendida y la forma ascendida 2 deben
    //  dar vuelo infinito».
    //
    //  LA FORMA 1 QUEDO COMO ESTABA (su apoteosis de la .47 intacta);
    //  esta es SU HERMANA MAYOR: la apoteosis ABSOLUTA — las once capas
    //  de la .47 elevadas (mas grandes, mas blancas) + las cinco del
    //  arte sacro que faltaban (LA MANDORLA que enmarca al dios, LA
    //  CORONA DE DOCE ESTRELLAS, LOS SIETE CANDELEROS, EL RIO DE LUZ y
    //  las plumas dobladas) + LAS ALAS con VEINTIOCHO plumas por lado
    //  (el doble de la .47) y la extension COMPLETA de arriba abajo
    //  (por encima de la cabeza y por debajo de los pies).
    //  Y EL VUELO INFINITO en AMBAS (JugadorCosmetico.VueloDivino: la
    //  Insignia del Alba de vanilla prestada; sin alas puestas, la
    //  fisica de alas se inyecta y las plumas del aura SON las alas).
    // ======================================================================
    /// <summary>
    /// FormaAscendidaDos — LA FORMA ASCENDIDA 2 (la apoteosis absoluta).
    ///
    /// El drop de AETHON, LA SEGUNDA LUZ — y fabricable con madera (el
    /// mod es de pruebas: el divino se prueba cuando se quiere). Cosmético
    /// puro + VUELO INFINITO: la detección la hace JugadorCosmetico.
    /// </summary>
    public class FormaAscendidaDos : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.accessory = true;
            Item.rare = ItemRarityID.Quest;
            Item.value = Item.buyPrice(gold: 12);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // v6.50.49 — LA BANDERA EN VIVO (el fix del vuelo infinito:
            // UpdateEquips la enciende, PostUpdateEquips la ve en el
            // MISMO tick — en la .48 vivía solo en PostUpdate, tarde
            // por un hook, y el vuelo jamás corrió).
            player.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorCosmetico>().FormaAscendidaDos = true;
        }

        public override void UpdateVanity(Player player)
        {
            // En el hueco de vanidad también: un cosmético es un
            // cosmético viva donde lo pongas.
            player.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorCosmetico>().FormaAscendidaDos = true;
        }

        public override bool CanEquipAccessory(Player player, int slot, bool modded)
        {
            return true;
        }

        // v6.50.50 — SIN RECETA (la petición: «esos item nuevos no pongas
        // recetas, daselos directamente al jugador, recuerda que todo esto
        // es una prueba»): la Forma 2 se ENTREGA al entrar al mundo
        // (JugadorDeFragmentos.EntregarRegaloDePruebas).
    }
}
