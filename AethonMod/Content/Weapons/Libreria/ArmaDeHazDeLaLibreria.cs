using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// ArmaDeHazDeLaLibreria — v6.222 — LA BASE DE LAS ARMAS DE HAZ DE LA
    /// LIBRERÍA COMBINADA.
    ///
    /// LA LETRA: «conviértela en una única librería la cual será usada para
    /// crear todas las estelas y haces del mod, incluyendo el ataque Ira de un
    /// Ser Exterior […] crea nuevas armas al menos 20 con esta nueva librería
    /// combinada».
    ///
    /// Un arma de haz NO dispara proyectiles comunes: al usarse, nace UN haz
    /// de la librería (<see cref="HazDeLaLibreria.Nacer"/>) con la conducta
    /// propia del arma, y ese haz vive mientras su conducta lo mantenga vivo.
    /// Mientras el haz anterior sigue vivo el arma no puede volver a
    /// dispararse: así cada arma tiene su ritmo (la Ira dura su carga y sus
    /// diez segundos; la Aguja del Cometa vuelve a nacer en cuanto muere la
    /// novena aguja).
    ///
    /// Cada arma hija dice CUATRO cosas: qué haz nace, qué conducta lo
    /// gobierna y sus números de daño, ritmo, retroceso y maná.
    /// </summary>
    public abstract class ArmaDeHazDeLaLibreria : ModItem
    {
        /// <summary>El proyectil de la casa que sostiene el haz.</summary>
        protected abstract int TipoDeHaz { get; }

        /// <summary>La conducta con la que nace el haz (una nueva, cada vez).</summary>
        protected abstract ConductaDeHaz CrearConducta();

        /// <summary>El daño de cada golpe del haz.</summary>
        protected abstract int Daño { get; }

        /// <summary>Los ticks de la animación de uso.</summary>
        protected abstract int Uso { get; }

        /// <summary>El retroceso de cada golpe.</summary>
        protected abstract float Retroceso { get; }

        /// <summary>El maná que cuesta encender el haz (0 = gratis, como los
        /// bastones cósmicos de la casa).</summary>
        protected virtual int Mana => 4;

        public override void SetDefaults()
        {
            Item.width = 40;
            Item.height = 40;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = Uso;
            Item.useAnimation = Uso;
            Item.shoot = TipoDeHaz;
            Item.shootSpeed = 0f;
            Item.damage = Daño;
            Item.knockBack = Retroceso;
            Item.mana = Mana;
            Item.DamageType = DamageClass.Magic;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(0, 1, 0, 0);
            Item.UseSound = null;   // el haz trae sus propios sonidos
        }

        /// <summary>Mientras el haz anterior de este arma siga vivo, no nace otro.</summary>
        public override bool CanUseItem(Player player)
        {
            int tipo = Item.shoot;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.owner == player.whoAmI && p.type == tipo) return false;
            }
            return base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockBack)
        {
            Vector2 boca = BocaDel(player);
            float rumbo = (Main.MouseWorld - boca).ToRotation();
            Disparar(source, boca, rumbo, damage, knockBack, player);
            return false;
        }

        /// <summary>Dónde nace el haz: la mano del jugador, mirando al cursor.</summary>
        protected virtual Vector2 BocaDel(Player player)
            => player.MountedCenter + new Vector2(13f * player.direction, -20f);

        /// <summary>El nacimiento del haz (las armas de varios haces lo repiten).</summary>
        protected virtual void Disparar(IEntitySource fuente, Vector2 boca, float rumbo,
            int daño, float retroceso, Player jugador)
        {
            Projectile haz = HazDeLaLibreria.Nacer(fuente, TipoDeHaz, boca, rumbo, daño, retroceso,
                jugador.whoAmI, CrearConducta());
            // LA CLASE DE DAÑO: el motor del haz no la fija; aquí se hereda la del arma.
            if (haz != null) haz.DamageType = Item.DamageType;
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa: madera de siempre, para practicar gratis.
            CreateRecipe().AddIngredient(ItemID.Wood, 10).Register();
        }
    }
}
