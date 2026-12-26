using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Grimorio;

namespace AethonModPrueba.Content.Weapons.Definitivas
{
    // ======================================================================
    //  v6.186 — BASTÓN DE LA GIGANTE ROJA — EL ARMA DE PRUEBA (la letra:
    //  «crea un arma que solo lance esa estrella para comprobarla»). Lanza
    //  la GIGANTE ROJA del despertar 120 con su secuencia entera (implosión ·
    //  frenesí de colores · ondas · crecimiento · la explosión de aberración
    //  cromática). El daño del frenesí: el del disparo + la invocación final
    //  del grimorio del portador (si lo lleva) + 500 — la letra. Receta de
    //  pruebas: 5 maderas.
    // ======================================================================
    public class BastonDeLaGiganteRoja : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 60;
            Item.DamageType = DamageClass.Magic;
            Item.width = 36;
            Item.height = 36;
            Item.useTime = 45;
            Item.useAnimation = 45;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.autoReuse = false;
            Item.shoot = ModContent.ProjectileType<GiganteRojaProyectil>();
            Item.shootSpeed = 1f;
            Item.mana = 0;
            Item.rare = ItemRarityID.Red;
            Item.value = 0;
            Item.UseSound = SoundID.Item12;
        }

        public override bool CanUseItem(Player player)
        {
            // una gigante a la vez (es de pruebas — y llena la pantalla)
            int tipo = ModContent.ProjectileType<GiganteRojaProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.owner == player.whoAmI && p.type == tipo) return false;
            }
            return true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // ai[1] = el daño del frenesí (mágico final + invocación final + 500)
            int frenesi = Systems.DespertarGrimorio.DanoDelFrenesi(player, damage);
            Vector2 rumbo = (Main.MouseWorld - player.MountedCenter).SafeNormalize(-Vector2.UnitY);
            int idx = Projectile.NewProjectile(source, player.MountedCenter + rumbo * 60f, rumbo * 2f,
                type, damage, knockback, player.whoAmI, 0f, frenesi, 0f);
            if (idx >= 0)
            {
                Main.projectile[idx].timeLeft = 3600;
                Main.projectile[idx].netUpdate = true;
            }
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient(ItemID.Wood, 5).Register();
        }
    }
}
