using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// AgujaDelAlba — v6.221 — LA AGUJA DEL ALBA (arma 1 de 7 de la Bolsa de
    /// las Armas de Efectos).
    ///
    /// LA LETRA: «con lo nuevo crea nuevas armas, luego ponlas en una bolsa y
    /// dasela al jugador». Lo nuevo = la librería de estelas de la v6.220. Esta
    /// arma usa la receta ESTELA DE BRILLO DELGADA (la estela fina y luminosa
    /// de la carpeta Trails): una aguja de luz cálida muy rápida que atraviesa
    /// hasta tres enemigos. La estela se registra en EstelasPintadasSystem.
    ///
    /// EL DAÑO: 26 cada 9 ticks (173 por segundo si todo llega), el rango de un
    /// arma mágica de pre-hardmode rápida (Báculo de Agua: 17 cada 8, que
    /// atraviesa) con maná bajo (4 por disparo).
    /// </summary>
    public class AgujaDelAlba : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 26;
            Item.DamageType = DamageClass.Magic;
            Item.width = 40;
            Item.height = 40;
            Item.useTime = 9;
            Item.useAnimation = 9;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 1.5f;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.mana = 4;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(0, 50, 0, 0);
            Item.shoot = ModContent.ProjectileType<AgujaDelAlbaProyectil>();
            Item.shootSpeed = 26f;
            Item.UseSound = SoundID.Item122.WithPitchOffset(0.35f);
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa (la tradición de las armas de
            // prueba): madera de siempre — las armas de efectos se practican gratis.
            CreateRecipe().AddIngredient(ItemID.Wood, 10)
                .Register();
        }
    }
}
