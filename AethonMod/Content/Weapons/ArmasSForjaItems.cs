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
        /// <summary>v6.206 — LA RECETA TEMÁTICA (lo que quedó a medias en
        /// la v6.205: «las recetas eran un placeholder»): cada arma se
        /// forja con SU fragmento lunar según su elemento + el alma de su
        /// naturaleza, sobre el yunque del momento lunar.</summary>
        protected virtual int Fragmento => ItemID.FragmentNebula;   // el aura base
        protected virtual int Almadel => ItemID.SoulofLight;        // la luz que la anima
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
            CreateRecipe()
                .AddIngredient(ItemID.FallenStar, 15)       // la estrella: el gatillo arcano común
                .AddIngredient(Fragmento, 10)               // SU fragmento lunar (el elemento)
                .AddIngredient(Almadel, 6)                  // SU alma (la naturaleza)
                .AddTile(TileID.LunarCraftingStation)       // el yunque del momento lunar
                .Register();
        }
    }

    public class RayoVelozItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<RayoVelozProjectile>(); protected override int Daño => 62; protected override int Mana => 6; protected override int Uso => 14; protected override float Velocidad => 26f;
      protected override int Fragmento => ItemID.FragmentVortex; protected override int Almadel => ItemID.SoulofFright; }   // el vértice: la velocidad del miedo

    public class BolaTormentaItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<BolaTormentaProjectile>(); protected override int Daño => 95; protected override int Mana => 14; protected override int Uso => 30; protected override float Velocidad => 9f;
      protected override int Fragmento => ItemID.FragmentVortex; protected override int Almadel => ItemID.SoulofMight; }   // la tormenta: el poder del rayo

    public class OndaDelAlbaItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<OndaDelAlbaProjectile>(); protected override int Daño => 140; protected override int Mana => 22; protected override int Uso => 38; protected override float Velocidad => 18f;
      protected override int Fragmento => ItemID.FragmentNebula; protected override int Almadel => ItemID.SoulofMight; }   // el aura: la masa del alba

    public class ClamorSeptimoItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<ClamorSeptimoProjectile>(); protected override int Daño => 120; protected override int Mana => 20; protected override int Uso => 40; protected override float Velocidad => 14f;
      protected override int Fragmento => ItemID.FragmentSolar; protected override int Almadel => ItemID.SoulofFright; }   // la trompeta: el fuego del juicio

    public class SelloDelEscribaItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<SelloDelEscribaProjectile>(); protected override int Daño => 70; protected override int Mana => 16; protected override int Uso => 34; protected override float Velocidad => 0f;
      protected override int Fragmento => ItemID.FragmentNebula; protected override int Almadel => ItemID.SoulofSight; }   // el escriba: la vista del sello

    public class FiloTreintaSolesItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<FiloTreintaSolesProjectile>(); protected override int Daño => 105; protected override int Mana => 12; protected override int Uso => 22; protected override float Velocidad => 20f;
      protected override int Fragmento => ItemID.FragmentSolar; protected override int Almadel => ItemID.SoulofMight; }    // excálibur: el sol del filo

    public class BovedaDelReyItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<BovedaDelReyProjectile>(); protected override int Daño => 55; protected override int Mana => 24; protected override int Uso => 50; protected override float Velocidad => 0f;
      protected override int Fragmento => ItemID.FragmentStardust; protected override int Almadel => ItemID.SoulofSight; } // la bóveda: el polvo de reyes

    public class EscaleraBethelItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<EscaleraBethelProjectile>(); protected override int Daño => 90; protected override int Mana => 18; protected override int Uso => 36; protected override float Velocidad => 0f;
      protected override int Fragmento => ItemID.FragmentStardust; protected override int Almadel => ItemID.SoulofLight; } // la escalera: la luz que sube

    public class LanzaDolorItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<LanzaDolorProjectile>(); protected override int Daño => 150; protected override int Mana => 15; protected override int Uso => 32; protected override float Velocidad => 15f;
      protected override int Fragmento => ItemID.FragmentVortex; protected override int Almadel => ItemID.SoulofFright; }  // la lanza: el dolor que cae

    public class PurpuraImposibleItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<PurpuraImposibleProjectile>(); protected override int Daño => 130; protected override int Mana => 26; protected override int Uso => 44; protected override float Velocidad => 7f;
      protected override int Fragmento => ItemID.FragmentNebula; protected override int Almadel => ItemID.SoulofFright; }  // el infinito: lo imposible

    public class BalanzaArcangelItem : ArmaSForja
    { protected override int Proyectil => ModContent.ProjectileType<BalanzaArcangelProjectile>(); protected override int Daño => 65; protected override int Mana => 13; protected override int Uso => 28; protected override float Velocidad => 0f;
      protected override int Fragmento => ItemID.FragmentSolar; protected override int Almadel => ItemID.SoulofLight; }    // la balanza: la luz del juicio
}
