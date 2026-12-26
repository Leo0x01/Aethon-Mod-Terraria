using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Items.Cosmetics
{
    /// <summary>
    /// CoronaRunica — v6.03 — LA CORONA RÚNICA ESTELAR.
    ///
    /// Diseño NUEVO DESDE CERO sobre la referencia del usuario: un arco de
    /// OCHO GLIFOS RÚNICOS que flota sobre la cabeza — la lanza, el cáliz,
    /// la puerta, la estrella, el rayo, el arco, la espiral y el trono —
    /// cada uno con su perla rosa pálido en la punta. Los glifos flotan,
    /// pulsan su brillo con fase propia y emiten chispas ascendentes.
    ///
    /// No tiene nada que ver con la corona de arcos del agujero negro:
    /// esta es ESCRITURA MÁGICA, no líneas de campo.
    ///
    /// Puro adorno: cualquier hueco de accesorio, cero estadísticas.
    /// </summary>
    public class CoronaRunica : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.accessory = true;     // funciona en huecos funcionales Y de vanidad
            Item.rare = ItemRarityID.Quest;
            Item.value = Item.buyPrice(gold: 5);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // Puro cosmético: la detección la hace JugadorCosmetico escaneando
            // los huecos de accesorio — nada que aplicar aquí.
        }

        public override void UpdateVanity(Player player)
        {
            // Vanidad pura: nada que aplicar.
        }

        public override bool CanEquipAccessory(Player player, int slot, bool modded)
        {
            return true; // siempre equipable: es un adorno
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "C", Language.GetTextValue("Mods.AethonModPrueba.Items.CoronaRunica.Titulo")));
            tooltips.Add(new TooltipLine(Mod, "D", Language.GetTextValue("Mods.AethonModPrueba.Items.CoronaRunica.Linea1")));
            tooltips.Add(new TooltipLine(Mod, "D2", Language.GetTextValue("Mods.AethonModPrueba.Items.CoronaRunica.Linea2")));
            tooltips.Add(new TooltipLine(Mod, "D3", Language.GetTextValue("Mods.AethonModPrueba.Items.CoronaRunica.Linea3")));
        }

        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient(ItemID.Wood, 5).Register();
        }
    }
}
