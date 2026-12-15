using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// ArmaDeEstelaDeLaLibreria — v6.222 — LA BASE DE LAS ARMAS DE ESTELA de
    /// la librería combinada.
    ///
    /// A diferencia de las armas de haz (que nacen una sola vez y viven
    /// mientras su conducta las mantenga), estas disparan un proyectil de la
    /// casa en cada uso, y cada proyectil lleva la estela que la librería le
    /// tiene registrada en SistemaDeEstelas. Cada arma hija dice qué dispara
    /// y sus números; las que disparan de una forma especial lo hacen en su
    /// Shoot.
    ///
    /// v6.224 — LA BOLSA SE RENOVÓ (la carta: «las nuevas armas se ven
    /// horribles borralas todas […] y crea un nuevo set de armas»): las
    /// veintisiete armas de la v6.221–v6.223 se retiraron; esta base
    /// queda porque el METRÓNOMO TARDÍO (rehacho en esta versión) y el set
    /// NUEVO de armas de estela cuelgan de ella.
    /// </summary>
    public abstract class ArmaDeEstelaDeLaLibreria : ModItem
    {
        /// <summary>El proyectil de la casa que dispara.</summary>
        protected abstract int TipoDeProyectil { get; }

        /// <summary>El daño de cada golpe.</summary>
        protected abstract int Daño { get; }

        /// <summary>Los ticks de la animación de uso.</summary>
        protected abstract int Uso { get; }

        /// <summary>El retroceso de cada golpe.</summary>
        protected abstract float Retroceso { get; }

        /// <summary>La velocidad de salida (px por tick).</summary>
        protected abstract float Velocidad { get; }

        /// <summary>El maná que cuesta cada uso.</summary>
        protected virtual int Mana => 5;

        /// <summary>El sonido de cada uso.</summary>
        protected virtual SoundStyle Sonido => SoundID.Item122.WithPitchOffset(0.35f);

        public override void SetDefaults()
        {
            Item.width = 40;
            Item.height = 40;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = Uso;
            Item.useAnimation = Uso;
            Item.shoot = TipoDeProyectil;
            Item.shootSpeed = Velocidad;
            Item.damage = Daño;
            Item.knockBack = Retroceso;
            Item.mana = Mana;
            Item.DamageType = DamageClass.Magic;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.rare = ItemRarityID.Blue;
            // 1 PLATA de verdad: buyPrice(plat, oro, plata, cobre) — la versión
            // anterior decía (0, 1, 0, 0) = 1 ORO (10 000 de cobre).
            Item.value = Item.buyPrice(0, 0, 1, 0);
            Item.UseSound = Sonido;
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa: madera de siempre, para practicar gratis.
            CreateRecipe().AddIngredient(ItemID.Wood, 10).Register();
        }
    }

    /// <summary>
    /// MetronomoTardio — v6.223, REHECHO en la v6.224 — EL METRÓNOMO
    /// TARDÍO: el arma única basada en el Delayed Tardus Metron de Asuka
    /// R♯ (R. Kreutz) de Guilty Gear Strive. La varita-reloj dispara la
    /// ESFERA SOLAR grande (casi del doble del jugador) dentro de su cubo
    /// de SEIS CARAS ESPACIALES despegadas y abiertas; al herir a alguien
    /// la esfera queda colgada de su presa y la golpea hasta tres veces
    /// (una cada 22 ticks), luego las caras se cierran sobre la esfera, el
    /// conjunto BRILLA y ESTALLA en área sobre ella.
    ///
    /// La regla R8 de la casa: toda arma nueva llega al jugador (la bolsa
    /// de los efectos y el regalo al entrar al mundo).
    /// </summary>
    public class MetronomoTardio : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<MetronomoTardioProyectil>();
        protected override int Daño => 26;
        protected override int Uso => 22;               // el compás del metrónomo
        protected override float Retroceso => 2.5f;
        protected override float Velocidad => 5f;       // LENTA: la deriva del original
        protected override int Mana => 8;
        /// <summary>v6.229 — el sonido de la casa (lo sintetizó
        /// tools/gen_sonidos_metronomo_v6229.py): el tictac del reloj que
        /// lanza el cubo, con su campana.</summary>
        protected override SoundStyle Sonido => new SoundStyle("AethonMod/Content/Sounds/MetronomoTardio_Uso", SoundType.Sound)
        {
            Pitch = 0.1f,
            MaxInstances = 1,
        };

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.rare = ItemRarityID.LightRed;          // el arma única de la versión
            Item.value = Item.buyPrice(0, 2, 0, 0);
        }
    }
}
