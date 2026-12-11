using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// SilabaSuelta — v6.221 — LA SÍLABA SUELTA (arma 4 de 7 de la Bolsa de las
    /// Armas de Efectos).
    ///
    /// Usa la receta ESTELA DE TINTA de la librería (el violeta de la palabra
    /// cortada): un glifo de tinta que persigue al enemigo más cercano dentro
    /// de 480 px, girando como mucho 0,055 radianes por tick — persigue, pero
    /// se le escapa a lo que se mueve rápido.
    ///
    /// EL DAÑO: 21 cada 18 ticks (70 por segundo): la más floja de la familia
    /// a cambio de no fallar casi nunca.
    /// </summary>
    public class SilabaSuelta : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 21;
            Item.DamageType = DamageClass.Magic;
            Item.width = 40;
            Item.height = 40;
            Item.useTime = 18;
            Item.useAnimation = 18;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 2f;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.mana = 5;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(0, 50, 0, 0);
            Item.shoot = ModContent.ProjectileType<SilabaSueltaProyectil>();
            Item.shootSpeed = 13f;
            Item.UseSound = SoundID.Item8;
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa: madera de siempre.
            CreateRecipe().AddIngredient(ItemID.Wood, 10)
                .Register();
        }
    }
}
