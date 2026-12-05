// ============================================================================
//  ArmasSForjaItems.cs — v6.205 — LOS TRECE ITEMS DE LA GALERÍA PIXELFX.
//  (Los proyectiles viven en Projectiles/ArmasSForja.cs; el arte de TODAS
//  nace de la SForja con pixelfx — tools/armas_sforja_v6205.py)
//  El Sol Coronado NO se toca: su arma de la casa vive en Weapons/Cosmic.
// ============================================================================
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.ArmasSForja;

namespace AethonMod.Content.Weapons.ArmasSForja
{
    public abstract class ArmaSForja : ModItem
    {
        protected abstract int Proyectil { get; }
        protected virtual int Daño => 80;
        protected virtual int Mana => 10;
        protected virtual int Uso => 24;
        protected virtual float Velocidad => 12f;
        protected virtual int Rareza => ItemRarityID.Purple;
        public override void SetDefaults()
        {
            Item.damage = Daño;
            Item.DamageType = DamageClass.Magic;
            Item.width = 30; Item.height = 30;
            Item.useTime = Uso; Item.useAnimation = Uso;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.autoReuse = true;
            Item.shoot = Proyectil;
            Item.shootSpeed = Velocidad;
            Item.mana = Mana;
            Item.noMelee = true;
            Item.rare = Rareza;
            Item.value = Item.buyPrice(0, 12, 0, 0);
            Item.UseSound = SoundID.Item122;
        }
        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient(ItemID.Wood, 8)
                .AddIngredient(ItemID.FallenStar, 12)
                .AddIngredient(ItemID.SoulofLight, 8)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }

    public class RayoVelozItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<RayoVelozProjectile>(); protected override int Daño => 62; protected override int Mana => 6; protected override int Uso => 14; protected override float Velocidad => 26f; }

    public class BolaTormentaItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<BolaTormentaProjectile>(); protected override int Daño => 95; protected override int Mana => 14; protected override int Uso => 30; protected override float Velocidad => 9f; }

    public class OndaDelAlbaItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<OndaDelAlbaProjectile>(); protected override int Daño => 140; protected override int Mana => 22; protected override int Uso => 38; protected override float Velocidad => 18f; }

    public class ClamorSeptimoItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<ClamorSeptimoProjectile>(); protected override int Daño => 120; protected override int Mana => 20; protected override int Uso => 40; protected override float Velocidad => 14f; }

    public class SelloDelEscribaItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<SelloDelEscribaProjectile>(); protected override int Daño => 70; protected override int Mana => 16; protected override int Uso => 34; protected override float Velocidad => 0f; }

    public class FiloTreintaSolesItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<FiloTreintaSolesProjectile>(); protected override int Daño => 105; protected override int Mana => 12; protected override int Uso => 22; protected override float Velocidad => 20f; }

    public class BovedaDelReyItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<BovedaDelReyProjectile>(); protected override int Daño => 55; protected override int Mana => 24; protected override int Uso => 50; protected override float Velocidad => 0f; }

    public class EscaleraBethelItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<EscaleraBethelProjectile>(); protected override int Daño => 90; protected override int Mana => 18; protected override int Uso => 36; protected override float Velocidad => 0f; }

    public class LanzaDolorItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<LanzaDolorProjectile>(); protected override int Daño => 150; protected override int Mana => 15; protected override int Uso => 32; protected override float Velocidad => 15f; }

    public class PurpuraImposibleItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<PurpuraImposibleProjectile>(); protected override int Daño => 130; protected override int Mana => 26; protected override int Uso => 44; protected override float Velocidad => 7f; }

    public class BalanzaArcangelItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<BalanzaArcangelProjectile>(); protected override int Daño => 65; protected override int Mana => 13; protected override int Uso => 28; protected override float Velocidad => 0f; }
}
