using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Items.Accessories
{
    /// <summary>
    /// v6.195 (T10) — LA AUDITORÍA DE LA FORMA ETERNA (la letra: «La Forma
    /// Eterna es el único accesorio del mod, se obtiene al completar el
    /// despertar 120»). El mod NO tiene un solo ítem con accesorio: tiene
    /// LA FORMA ETERNA (la definitiva: los dos sellos + el aura + las
    /// alas), los DOS SELLOS originales que ella fusiona, el Aura del
    /// Vacío original, los cosméticos y las alas. Lo que la hace «la
    /// única» en juego es que NADA SE ACUMULA CON ELLA: sus stats ya
    /// traen los de los dos sellos (FormaEterna.UpdateAccessory), así
    /// que un sello puesto A LA VEZ que la Forma Eterna se apaga —
    /// vestirlo sólo tiene sentido sin ella (la bolsa de la Forma Eterna
    /// los trae «por si el portador quiere vestirlos por separado»).
    /// El aura del vacío ya no se acumulaba (un solo ancla por jugador).
    /// </summary>
    internal static class SellosDeLaCasa
    {
        /// <summary>¿El portador lleva LA FORMA ETERNA puesta en un hueco
        /// funcional? (armor[3..9]: los siete huecos de accesorio; los de
        /// vanidad van detrás y no cuentan).</summary>
        internal static bool LlevaLaFormaEterna(Player player)
        {
            if (player == null) return false;
            int forma = ModContent.ItemType<Cosmetics.FormaEterna>();
            for (int i = 3; i < 10 && i < player.armor.Length; i++)
            {
                Item it = player.armor[i];
                if (it != null && !it.IsAir && it.type == forma) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// SelloGenesis — EL SELLO DEL GÉNESIS (v6.35).
    ///
    /// EL PRIMER ACCESORIO DE LOS SIGNOS MÁGICOS: los sellos de
    /// LibreriaDeSigilos RODEAN AL JUGADOR — el aro doble con las ocho runas de
    /// pie gira lento alrededor del cuerpo mientras un segundo sello
    /// interior azul-estelar contrarrotando (con el glifo del ASTRO en
    /// el centro) respira dentro del primero. La escritura solar te
    /// abraza: cada runa cabalga la tangente con su gradiente y su
    /// perla, y el polvo rúnico orbita el conjunto.
    ///
    /// MECÁNICA: el favorecido del sol — +40 de maná máximo, +8% de
    /// daño mágico y +4% de crítico mágico. Los sellos viven en huecos
    /// funcionales Y de vanidad (un signo es un signo viva donde lo
    /// lleves).
    /// </summary>
    public class SelloGenesis : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.accessory = true;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.buyPrice(gold: 12);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // v6.195 (T10): sus stats ya viven DENTRO de La Forma Eterna —
            // puestos juntos no se suman (la Forma es el accesorio único).
            if (SellosDeLaCasa.LlevaLaFormaEterna(player)) return;
            player.statManaMax2 += 40;
            player.GetDamage(DamageClass.Magic) += 0.08f;
            player.GetCritChance(DamageClass.Magic) += 4f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "S",
                Language.GetTextValue("Mods.AethonModPrueba.Items.SelloGenesis.Titulo")));
            tooltips.Add(new TooltipLine(Mod, "S2",
                Language.GetTextValue("Mods.AethonModPrueba.Items.SelloGenesis.Linea1")));
            tooltips.Add(new TooltipLine(Mod, "S3",
                Language.GetTextValue("Mods.AethonModPrueba.Items.SelloGenesis.Linea2")));
            tooltips.Add(new TooltipLine(Mod, "S4",
                Language.GetTextValue("Mods.AethonModPrueba.Items.SelloGenesis.Linea3")));
        }

        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient(ItemID.GoldBar, 20)
                .AddIngredient(ItemID.SoulofLight, 20)
                .AddIngredient(ItemID.FallenStar, 10)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }

    /// <summary>
    /// AnillosSolRunico — LOS ANILLOS DEL SOL RÚNICO (v6.35).
    ///
    /// EL ACCESORIO DE LA LIBRERÍA DEL SOL: el SISTEMA COMPLETO de
    /// anillos orbitales de los soles rúnicos RODEA AL JUGADOR — siete
    /// aros elípticos cada uno en SU plano (empaquetados, achatados,
    /// precesando vivo), con GIRO ALTERNO (par horario, impar
    /// antihorario) y las runas cabalgando cada tangente; cada tercer
    /// aro viste el azul-estelar frío de los tier altos. El jugador se
    /// convierte en el corazón de su propia constelación.
    ///
    /// MECÁNICA: la vitalidad del sol — +2 de regeneración de vida,
    /// +8% de daño melé, +3% de crítico melé y +3 de defensa.
    /// </summary>
    public class AnillosSolRunico : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.accessory = true;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.buyPrice(gold: 12);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // v6.195 (T10): sus stats ya viven DENTRO de La Forma Eterna —
            // puestos juntos no se suman (la Forma es el accesorio único).
            if (SellosDeLaCasa.LlevaLaFormaEterna(player)) return;
            player.lifeRegen += 2;
            player.GetDamage(DamageClass.Melee) += 0.08f;
            player.GetCritChance(DamageClass.Melee) += 3f;
            player.statDefense += 3;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "S",
                Language.GetTextValue("Mods.AethonModPrueba.Items.AnillosSolRunico.Titulo")));
            tooltips.Add(new TooltipLine(Mod, "S2",
                Language.GetTextValue("Mods.AethonModPrueba.Items.AnillosSolRunico.Linea1")));
            tooltips.Add(new TooltipLine(Mod, "S3",
                Language.GetTextValue("Mods.AethonModPrueba.Items.AnillosSolRunico.Linea2")));
            tooltips.Add(new TooltipLine(Mod, "S4",
                Language.GetTextValue("Mods.AethonModPrueba.Items.AnillosSolRunico.Linea3")));
        }

        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient(ItemID.HallowedBar, 20)
                .AddIngredient(ItemID.SoulofSight, 15)
                .AddIngredient(ItemID.Amber, 8)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
}
