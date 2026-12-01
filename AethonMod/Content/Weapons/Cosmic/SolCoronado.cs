using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Cosmic;

namespace AethonMod.Content.Weapons.Cosmic
{
    /// <summary>
    /// SolCoronado — v6.189 — EL SOL RÚNICO CON CORONA SOLAR (arma nueva).
    ///
    /// LA LETRA: «crea una nueva arma, sera un sol runico pero intenta ponerle
    /// una corona solar, arcos solares como un sol real, o sea eso seria una
    /// bruma detras del sol con una turbulencia suave y muy concentrada».
    ///
    /// Es la familia de los soles rúnicos (RuneSunStaves: daño Generic, HoldUp,
    /// autoReuse, sin melee) con UN sol que lleva puesta su corona: la bruma
    /// dorada que gira pegada al limbo (BrumaFX) y los SEIS lazos de plasma que
    /// suben y caen (SolCoronadoProjectile). El ítem es la misma idea en 32×32
    /// (el disco dorado de limbo naranja con seis lazos). 95 de daño, 34 ticks
    /// de uso, 9 px/t, 8 de maná. Receta: 5 madera + 10 estrellas fugaces +
    /// 12 Fragmento Solar en el yunque de mitril (el Fragmento Solar es del
    /// pilar lunar: el arma vive en la liga de la Last Prism).
    /// </summary>
    public class SolCoronado : ModItem
    {
        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Item.damage = 95;
            Item.DamageType = DamageClass.Generic;      // la familia de los soles: daño genérico
            Item.width = 30; Item.height = 30;
            Item.useTime = 34; Item.useAnimation = 34;
            Item.useStyle = ItemUseStyleID.HoldUp;      // se alza el sol, como los bastones rúnicos
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<SolCoronadoProjectile>();
            Item.shootSpeed = 9f;
            Item.mana = 8;
            Item.noMelee = true;
            Item.rare = ItemRarityID.Red;               // liga lunar (Fragmento Solar)
            Item.value = Item.buyPrice(0, 10, 0, 0);
            // EL SONIDO DE LA CASA: soplo cálido + campana grave de 330 Hz (la forja v6.189)
            Item.UseSound = new SoundStyle("AethonMod/Content/Sounds/SolCoronadoDisparo", SoundType.Sound)
            {
                Volume = 0.9f,
                PitchVariance = 0.04f,
                MaxInstances = 3,
            };
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // ai[0] = la SEMILLA de la corona de ESTE sol (viaja por el cable con el proyectil):
            // la disposición de la bruma y de los lazos nace aquí, en el disparo — el
            // dibujo jamás tira dados (R5: Hash01 determinista en Draw, cero Main.rand).
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback,
                player.whoAmI, Main.rand.Next(1, 9973), 0f, 0f);
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient(ItemID.Wood, 5)
                .AddIngredient(ItemID.FallenStar, 10)
                .AddIngredient(ItemID.FragmentSolar, 12)   // el Fragmento Solar de vanilla (ID 3458)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
}
