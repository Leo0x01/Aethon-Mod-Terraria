using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// IraDeUnSerExterior — v6.231 — EL ARMA DE LA IRA DE UN SER EXTERIOR.
    ///
    /// LA CARTA: «si hay armas de ese ataque yo no las tengo, recuerda
    /// todas las armas debes darsela al jugador». La conducta del arma
    /// (ConductaIraDelArma — la Ira sujeta en la mano) vivía registrada en
    /// el sistema de haces pero NINGÚN ítem la disparaba: este es su arma.
    ///
    /// AL USARLA: el conducto nace en la mano del portador y hace su propia
    /// carga (120 ticks — el círculo rúnico de la base se cierra) y después
    /// dispara el haz completo (600 ticks) siguiendo AL CURSOR, con el
    /// retroceso empujando al portador. Un solo conducto por portador: la
    /// ira de un Ser Exterior no se repite.
    ///
    /// La regla de la casa: toda arma nueva llega al jugador (la Bolsa de
    /// las Armas de Efectos la entrega).
    /// </summary>
    public class IraDeUnSerExterior : ModItem
    {
        public override string Texture => "AethonMod/Content/Weapons/Libreria/IraDeUnSerExterior";

        public override void SetDefaults()
        {
            Item.width = 40;
            Item.height = 40;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useTurn = false;
            Item.noMelee = true;
            Item.noUseGraphic = false;
            Item.autoReuse = false;          // un conducto a la vez: la ira no se repite
            Item.damage = 120;
            Item.DamageType = DamageClass.Magic;
            Item.knockBack = 4f;
            Item.mana = 50;
            Item.shootSpeed = 0f;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(0, 5, 0, 0);
        }

        public override bool CanUseItem(Player player)
        {
            // UN SOLO CONDUCTO VIVO por portador (la carga de 120 ticks no se
            // pisa con otra: el círculo se cierra una sola vez).
            return !HayConductoVivo(player);
        }

        public override bool? UseItem(Player player)
        {
            if (Main.netMode == NetmodeID.Server) return true;
            if (player.whoAmI != Main.myPlayer || HayConductoVivo(player)) return true;

            Vector2 boca = player.MountedCenter + new Vector2(13f * player.direction, -20f);
            Vector2 rumbo = Main.MouseWorld - boca;
            if (rumbo.LengthSquared() < 1f) rumbo = -Vector2.UnitY;
            int dano = player.GetWeaponDamage(Item);

            Projectile haz = HazDeEfectosProyectil.Nacer<HazDeEfectosProyectil>(
                player.GetSource_ItemUse(Item), boca, rumbo.ToRotation(),
                dano, Item.knockBack, player.whoAmI, new ConductaIraDelArma());
            if (haz != null)
            {
                haz.DamageType = DamageClass.Magic;   // «se considera ataque mágico»
                haz.netUpdate = true;
            }
            return true;
        }

        /// <summary>¿El portador ya sujeta un conducto de la Ira vivo?</summary>
        private static bool HayConductoVivo(Player player)
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.owner != player.whoAmI) continue;
                if (p.ModProjectile is HazDeEfectosProyectil haz && haz.Conducta is ConductaIraDelArma)
                    return true;
            }
            return false;
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa: madera de siempre, para probar gratis.
            CreateRecipe().AddIngredient(ItemID.Wood, 10).Register();
        }
    }
}
