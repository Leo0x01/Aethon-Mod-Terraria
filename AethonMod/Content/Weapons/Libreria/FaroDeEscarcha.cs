using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// FaroDeEscarcha — v6.221 — EL FARO DE ESCARCHA (arma 7 de 7 de la Bolsa
    /// de las Armas de Efectos).
    ///
    /// La segunda arma sostenida de la familia: el mismo haz de cinco capas
    /// con el color frío de la escarcha (Efectos.Recetas.HazDeEscarcha). Golpea
    /// cada 10 ticks a todo lo que toca y les pone «Escarcha».
    ///
    /// EL DAÑO: 21 cada 10 ticks (126 por segundo) más la escarcha, con 3 de
    /// maná por uso (18 por segundo).
    /// </summary>
    public class FaroDeEscarcha : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 21;
            Item.DamageType = DamageClass.Magic;
            Item.width = 40;
            Item.height = 40;
            Item.useTime = FaroDePlasmaProyectil.CadaCuantoGolpea;
            Item.useAnimation = FaroDePlasmaProyectil.CadaCuantoGolpea;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.channel = true;                // LA CANALIZADA: mantén el clic
            Item.noMelee = true;
            Item.noUseGraphic = true;           // dibuja el proyectil sostenido
            Item.autoReuse = true;
            Item.mana = 3;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(0, 50, 0, 0);
            Item.shoot = ModContent.ProjectileType<FaroDePlasmaProyectil>();
            Item.shootSpeed = 1f;
            Item.UseSound = null;               // el haz no dispara: se sostiene
        }

        public override bool CanUseItem(Player player)
        {
            // UN solo faro de escarcha sostenido por portador.
            return !FaroDePlasma.TieneFaro(player, FaroDePlasmaProyectil.VarianteEscarcha);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type, damage,
                knockback, player.whoAmI, FaroDePlasmaProyectil.VarianteEscarcha, 0f);
            return false;
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa: madera de siempre.
            CreateRecipe().AddIngredient(ItemID.Wood, 10)
                .Register();
        }
    }
}
