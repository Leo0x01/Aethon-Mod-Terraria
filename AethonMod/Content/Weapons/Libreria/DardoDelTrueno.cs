using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// DardoDelTrueno — v6.221 — EL DARDO DEL TRUENO (arma 2 de 7 de la Bolsa
    /// de las Armas de Efectos).
    ///
    /// Usa la receta ESTELA DE RAYO de la librería: el dardo tiembla en el
    /// aire y la estela dibuja ese temblor como un arco eléctrico. Al herir a
    /// un enemigo ENCADENA hasta con otros dos que estén a menos de 260 px
    /// (60 % del daño en cada salto).
    ///
    /// EL DAÑO: 31 cada 16 ticks (116 por segundo en un solo enemigo, hasta
    /// 208 con los dos saltos de la cadena).
    /// </summary>
    public class DardoDelTrueno : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 31;
            Item.DamageType = DamageClass.Magic;
            Item.width = 40;
            Item.height = 40;
            Item.useTime = 16;
            Item.useAnimation = 16;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 2.5f;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.mana = 6;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(0, 50, 0, 0);
            Item.shoot = ModContent.ProjectileType<DardoDelTruenoProyectil>();
            Item.shootSpeed = 21f;
            Item.UseSound = SoundID.Item122.WithPitchOffset(0.62f);
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa: madera de siempre.
            CreateRecipe().AddIngredient(ItemID.Wood, 10)
                .Register();
        }
    }
}
