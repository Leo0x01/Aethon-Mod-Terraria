using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// BarridoDeCometa — v6.221 — EL BARRIDO DE COMETA (arma 5 de 7 de la Bolsa
    /// de las Armas de Efectos).
    ///
    /// Usa la receta BARRIDO ANCHO de la librería — la estela más ancha del
    /// repertorio, la de los cometas. Es el bumerán de la familia (daño cuerpo
    /// a cuerpo): sale hasta 420 px, atraviesa a todos los enemigos a la ida y
    /// a la vuelta y regresa a la mano del dueño.
    ///
    /// EL DAÑO: 34 cada 20 ticks (102 por segundo), y hasta el doble en un
    /// enemigo si la ida y la vuelta lo tocan.
    /// </summary>
    public class BarridoDeCometa : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 34;
            Item.DamageType = DamageClass.Melee;
            Item.width = 40;
            Item.height = 40;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 5f;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(0, 50, 0, 0);
            Item.shoot = ModContent.ProjectileType<BarridoDeCometaProyectil>();
            Item.shootSpeed = BarridoDeCometaProyectil.VelocidadDeSalida;
            Item.UseSound = SoundID.Item1;
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa: madera de siempre.
            CreateRecipe().AddIngredient(ItemID.Wood, 10)
                .Register();
        }
    }
}
