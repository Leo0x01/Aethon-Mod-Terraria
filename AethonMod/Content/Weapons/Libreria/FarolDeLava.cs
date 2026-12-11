using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// FarolDeLava — v6.221 — EL FAROL DE LAVA (arma 3 de 7 de la Bolsa de las
    /// Armas de Efectos).
    ///
    /// Usa la receta ESTELA DE LAVA de la librería: una bola de lava que sale
    /// en parábola y deja el rastro florescido de lava de la carpeta Trails.
    /// Al tocar un enemigo, un bloque o al agotarse el tiempo ESTALLA: 96 px de
    /// radio, daño mayor en el centro (40) que en el borde (20) y «En llamas».
    ///
    /// EL DAÑO: hasta 40 de centro cada 26 ticks (92 por segundo si acierta
    /// de lleno), en zona.
    /// </summary>
    public class FarolDeLava : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 40;
            Item.DamageType = DamageClass.Magic;
            Item.width = 40;
            Item.height = 40;
            Item.useTime = 26;
            Item.useAnimation = 26;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 4f;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.mana = 9;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(0, 50, 0, 0);
            Item.shoot = ModContent.ProjectileType<FarolDeLavaProyectil>();
            Item.shootSpeed = 15f;
            Item.UseSound = SoundID.Item20;
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa: madera de siempre.
            CreateRecipe().AddIngredient(ItemID.Wood, 10)
                .Register();
        }
    }
}
