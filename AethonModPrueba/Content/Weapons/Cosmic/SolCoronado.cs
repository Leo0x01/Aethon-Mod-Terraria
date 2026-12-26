using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Cosmic;

namespace AethonModPrueba.Content.Weapons.Cosmic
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
    /// dorada que gira pegada al limbo (EfectoDeBruma) y los lazos de plasma que
    /// suben y caen (SolCoronadoProyectil). El ítem es la misma idea en 32×32
    /// (el disco dorado de limbo naranja con seis lazos). 95 de daño, 34 ticks
    /// de uso, 8 de maná. Receta: 5 madera + 10 estrellas fugaces + 12 Fragmento
    /// Solar en el yunque de mitril (el Fragmento Solar es del pilar lunar: el
    /// arma vive en la liga de la Last Prism).
    ///
    /// v6.191 — LA LETRA: «que sea mas grande y que no se mueva para poder verlo
    /// ademas de que su tiempo de vida sea al menos 10 segundos». El sol YA NO
    /// vuela: nace EN LA MIRA (a lo sumo SolCoronadoProyectil.AlcanceMira px del
    /// jugador, sacado de los tiles sólidos), se queda quieto 10 s, y hay un
    /// tope de SolCoronadoProyectil.MaximoSoles por jugador — el cuarto apaga
    /// al más viejo en silencio (sin nova: el OnKill del sol lo sabe).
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
            Item.shoot = ModContent.ProjectileType<SolCoronadoProyectil>();
            Item.shootSpeed = 0f;                       // v6.191 — quieto: el sol no viaja
            Item.mana = 8;
            Item.noMelee = true;
            Item.rare = ItemRarityID.Red;               // liga lunar (Fragmento Solar)
            Item.value = Item.buyPrice(0, 10, 0, 0);
            // EL SONIDO DE LA CASA: soplo cálido + campana grave de 330 Hz (la forja v6.189)
            Item.UseSound = new SoundStyle("AethonModPrueba/Content/Sounds/SolCoronadoDisparo", SoundType.Sound)
            {
                Volume = 0.9f,
                PitchVariance = 0.04f,
                MaxInstances = 3,
            };
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // v6.191 — EL SOL NACE EN LA MIRA Y SE QUEDA: «que no se mueva para
            // poder verlo». La mira, como el resto del mod (Main.MouseWorld),
            // a lo sumo AlcanceMira px del jugador y fuera de los tiles sólidos.
            Vector2 centro = SitioLibre(player, Main.MouseWorld);
            // EL TOPE: el sol nuevo apaga al más viejo si ya hay MaximoSoles.
            RetirarSobrante(player);
            // ai[0] = la SEMILLA de la corona de ESTE sol (viaja por el cable con el proyectil):
            // la disposición de la bruma y de los lazos nace aquí, en el disparo — el
            // dibujo jamás tira dados (R5: Hash01 determinista en Draw, cero Main.rand).
            // OJO: NewProjectile pide la ESQUINA de la hitbox — el CENTRO va en la mira.
            Projectile.NewProjectile(source, centro - new Vector2(SolCoronadoProyectil.Radio, SolCoronadoProyectil.Radio),
                Vector2.Zero, type, damage, knockback, player.whoAmI, Main.rand.Next(1, 9973), 0f, 0f);
            return false;
        }

        /// <summary>EL SITIO DEL SOL: la mira, sin pasarse del alcance y sin
        /// clavarse en una pared — si el disco cae en tiles sólidos, se acerca
        /// al jugador por pasos hasta hallar hueco (60 pasos: siempre lo halla
        /// en el jugador, que está de pie en alguno).</summary>
        public static Vector2 SitioLibre(Player player, Vector2 mira)
        {
            Vector2 desde = player.MountedCenter;
            Vector2 delta = mira - desde;
            float alcance = SolCoronadoProyectil.AlcanceMira;
            if (delta.Length() > alcance)
                delta = delta.SafeNormalize(Vector2.UnitX) * alcance;
            int tamaño = (int)(SolCoronadoProyectil.Radio * 2f);
            Vector2 esquina = new Vector2(SolCoronadoProyectil.Radio, SolCoronadoProyectil.Radio);
            for (int paso = 0; paso <= 60; paso++)
            {
                Vector2 sitio = desde + delta * (1f - paso / 61f);
                if (!Collision.SolidCollision(sitio - esquina, tamaño, tamaño))
                    return sitio;
            }
            return desde;
        }

        /// <summary>EL TOPE de soles por jugador: si ya hay MaximoSoles vivos,
        /// apaga al MÁS VIEJO (el que menos tiempo le queda). Es un Kill() a
        /// propósito: ese sol muere con tiempo por delante y su OnKill lo
        /// reconoce — sin nova, sin daño, sin sonido.</summary>
        private static void RetirarSobrante(Player player)
        {
            int tipo = ModContent.ProjectileType<SolCoronadoProyectil>();
            int viejo = -1;
            int menosTiempo = int.MaxValue;
            int vivos = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo || p.owner != player.whoAmI) continue;
                vivos++;
                if (p.timeLeft < menosTiempo) { menosTiempo = p.timeLeft; viejo = i; }
            }
            if (vivos >= SolCoronadoProyectil.MaximoSoles && viejo >= 0)
                Main.projectile[viejo].Kill();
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
