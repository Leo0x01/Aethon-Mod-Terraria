using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// FaroDePlasma — v6.221 — EL FARO DE PLASMA (arma 6 de 7 de la Bolsa de
    /// las Armas de Efectos).
    ///
    /// La primera de las dos ARMAS SOSTENIDAS de la familia: mientras el
    /// jugador mantiene el clic sale de su mano un haz de plasma de la
    /// librería — el mismo haz de cinco capas del jefe (Efectos.Recetas.HazSolar:
    /// resplandor ancho, línea rugosa, llamas, brillo de fondo y núcleo
    /// blanco), aquí a escala de arma: 720 px de largo, acortado por los
    /// bloques sólidos. El daño es manual: cada 10 ticks golpea a todos los
    /// enemigos que toca y les pone «En llamas».
    ///
    /// EL DAÑO: 24 cada 10 ticks (144 por segundo) más el fuego, con 3 de maná
    /// por uso (18 por segundo).
    /// </summary>
    public class FaroDePlasma : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 24;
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
            // UN solo faro de plasma sostenido por portador (el patrón del Primer Trazo).
            return !TieneFaro(player, FaroDePlasmaProyectil.VariantePlasma);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type, damage,
                knockback, player.whoAmI, FaroDePlasmaProyectil.VariantePlasma, 0f);
            return false;
        }

        /// <summary>¿El jugador ya sostiene un faro de esta variante?</summary>
        internal static bool TieneFaro(Player player, int variante)
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.owner == player.whoAmI
                    && p.type == ModContent.ProjectileType<FaroDePlasmaProyectil>()
                    && (int)p.ai[0] == variante)
                    return true;
            }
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
