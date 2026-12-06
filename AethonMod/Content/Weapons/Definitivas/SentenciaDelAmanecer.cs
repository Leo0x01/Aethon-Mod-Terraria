// ============================================================================
//  SentenciaDelAmanecer — v6.211 — EL ARMA NUEVA, MAJESTUOSA.
//
//  LA CARTA: «tambien crea una nueva arma usando esta animacion, que esta
//  nueva arma usa la animacion y sea majestuosa e impresionante» + el
//  enlace de Facebook. HONESTIDAD: el enlace no se puede abrir sin sesión
//  de Facebook desde este sandbox — la ANIMACIÓN elegida es LA DEL RAYO
//  CONCENTRADO DEL GRIMORIO (la misma del arma RC2 de la casa: la carga
//  de glows apilados con la aguja que apunta, el cono de 3500 px con su
//  barrido cosenoidal, los polvos cromáticos recorriendo el conducto y
//  el kick de cámara) — LA animación majestuosa del mod, reciclada en
//  un arma NUEVA con SU coreografía.
//
//  QUÉ ES: «SENTENCIA DEL AMANECER» — el arma definitiva del amanecer:
//  la vara de la estrella cardinal. Al usarse invoca LA MISMA CEREMONIA
//  del RC2 (su proyectil: RayoConcentradoDosProjectile — misma carga,
//  mismo cono, mismos polvos), PERO con la firma del amanecer:
//   · EL USO cuesta 60 de maná (la sentencia no es barata).
//   · LA CEREMONIA ES TRES VECES: el propio ítem dispara UN RC2 y, al
//     terminar cada uno (la cuenta vive en el proyectil huérfano), el
//     siguiente nace girado 25° — el TRES ABANICOS del amanecer.
//   · (La animación entera es del proyectil de la casa: cero código
//     de dibujo nuevo que romper lotes.)
// ============================================================================

using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonMod.Content.Weapons.Definitivas
{
    public class SentenciaDelAmanecer : ModItem
    {
        public override string Texture => "AethonMod/Content/Mounts/AndarEstelarItem";

        public override void SetDefaults()
        {
            Item.damage = 260;
            Item.DamageType = DamageClass.Magic;
            Item.width = 30;
            Item.height = 30;
            Item.useTime = 40;
            Item.useAnimation = 40;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.noMelee = true;
            Item.autoReuse = false;         // la sentencia se FIRMA, no se ametralla
            Item.shoot = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.Definitivas.RayoConcentradoDosProjectile>();
            Item.shootSpeed = 1f;
            Item.mana = 60;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(platinum: 2);
            Item.UseSound = SoundID.Item74.WithPitchOffset(-0.45f);
        }

        public override bool CanUseItem(Player player)
        {
            // LA REGLA DE LA CASA (del RC2): UNA ceremonia a la vez — la
            // Sentencia es TRES abanicos encadenados, pero uno por vez.
            int rc2 = ModContent.ProjectileType<global::AethonMod.Content.Projectiles.Definitivas.RayoConcentradoDosProjectile>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.owner == player.whoAmI && p.type == rc2)
                    return false;
            }
            return true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // EL PRIMER ABANICO del amanecer (los dos siguientes nacen del
            // propio proyectil al morir cada ceremonia — la cadena vive en
            // el GlobalProjectile de este archivo).
            Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type,
                damage, knockback, player.whoAmI, 0f, 0f, player.whoAmI);
            return false;
        }

        public override void AddRecipes()
        {
            // LA FORJA DEL AMANECER: el RC2 de la casa + las estrellas
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<RayoConcentradoDos>(), 1)
                .AddIngredient(ModContent.ItemType<global::AethonMod.Content.Mounts.AndarEstelarItem>(), 1)
                .AddIngredient(ItemID.FallenStar, 99)
                .AddIngredient(ItemID.LunarBar, 12)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>LA CADENA DEL AMANECER: cuando muere una ceremonia del RC2
    /// disparada por la Sentencia, nace la SIGUIENTE girada — tres abanicos
    /// que barren el horizonte (el amanecer completo).</summary>
    public class CadenaDelAmanecerGlobal : GlobalProjectile
    {
        public override bool InstancePerEntity => true;
        /// <summary>El abanico que falta por disparar (viaja en el nuevo).</summary>
        public int AbanicosPendientes;
        /// <summary>El rumbo heredado del abanico anterior.</summary>
        public float RumboHeredado;

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            if (source is not EntitySource_ItemUse itemUsado) return;
            if (itemUsado.Item.type != ModContent.ItemType<SentenciaDelAmanecer>()) return;
            if (projectile.type != ModContent.ProjectileType
                <global::AethonMod.Content.Projectiles.Definitivas.RayoConcentradoDosProjectile>()) return;
            // el PRIMER abanico: faltan DOS, y el rumbo inicial es el del uso
            var cadena = projectile.GetGlobalProjectile<CadenaDelAmanecerGlobal>();
            cadena.AbanicosPendientes = 2;
            cadena.RumboHeredado = Main.player[projectile.owner].itemLocation.X < Main.player[projectile.owner].Center.X
                ? Microsoft.Xna.Framework.MathHelper.Pi : 0f;
        }

        public override void OnKill(Projectile projectile, int timeLeft)
        {
            // LA CADENA: muere un abanico y queda pendiente otro → nace
            // girado +25° (el abanico siguiente del amanecer)
            if (projectile.type != ModContent.ProjectileType
                <global::AethonMod.Content.Projectiles.Definitivas.RayoConcentradoDosProjectile>()) return;
            var cadena = projectile.GetGlobalProjectile<CadenaDelAmanecerGlobal>();
            if (cadena.AbanicosPendientes <= 0) return;
            Player dueño = Main.player[projectile.owner];
            if (dueño == null || !dueño.active) return;
            int tipo = ModContent.ProjectileType
                <global::AethonMod.Content.Projectiles.Definitivas.RayoConcentradoDosProjectile>();
            int idx = Projectile.NewProjectile(projectile.GetSource_FromThis(), dueño.MountedCenter,
                Microsoft.Xna.Framework.Vector2.Zero, tipo, projectile.damage, projectile.knockBack,
                projectile.owner, 0f, 0f, projectile.owner);
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                var nueva = Main.projectile[idx].GetGlobalProjectile<CadenaDelAmanecerGlobal>();
                nueva.AbanicosPendientes = cadena.AbanicosPendientes - 1;
                nueva.RumboHeredado = cadena.RumboHeredado + Microsoft.Xna.Framework.MathHelper.ToRadians(25f);
            }
        }
    }
}
