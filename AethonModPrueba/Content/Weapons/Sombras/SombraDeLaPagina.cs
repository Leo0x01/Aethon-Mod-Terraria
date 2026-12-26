using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Sombras;

namespace AethonModPrueba.Content.Weapons.Sombras
{
    /// <summary>
    /// SOMBRADELAPAGINA — v6.50.62 — ARMA 3: LA SOMBRA DE LA PÁGINA (la prueba).
    ///
    /// «La misma fauce, pero 100% ESCRITA POR CÓDIGO — ni un sprite:
    /// la masa, los ojos, los colmillos y la garganta, TODO dibujado
    /// con los pinceles del motor. Nace de la SOMBRA DEL SUELO del
    /// portador (donde hay sombra, la página mira) y devora igual:
    /// a 1 HP la muerte se detiene y la sombra se lo come.»
    ///
    /// ARMA DE PRUEBA (no toca el grimorio): se entrega en LA BOLSA DE
    /// LAS SOMBRAS del kit de pruebas (v6.50.63 — la .62 la dejó fuera
    /// del kit: "te olvidaste darle las armas al jugador"); la receta de
    /// 5 madera queda como vía alternativa (protocolo v6.14.2).
    /// </summary>
    public class SombraDeLaPagina : ModItem
    {
        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Item.damage = 160;
            Item.DamageType = DamageClass.Generic;
            Item.width = 30;
            Item.height = 30;
            Item.useTime = 44;
            Item.useAnimation = 44;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<SombraPaginaProyectil>();
            Item.shootSpeed = 14f;
            Item.mana = 0;
            Item.noMelee = true;
            Item.rare = ItemRarityID.Quest;
            Item.value = Item.buyPrice(0, 0, 0, 0);
            Item.UseSound = SoundID.Item122;
        }

        public override bool CanUseItem(Player player)
        {
            // UNA sola fauce viva por portador (el festín es un arte individual)
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.owner == player.whoAmI &&
                    p.type == ModContent.ProjectileType<SombraPaginaProyectil>())
                    return false;
            }
            return true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // LA PRESA: el jefe más cercano (a CUALQUIER distancia); sin
            // jefes, el enemigo más cercano en 1800 px (la chusma también cena)
            NPC presa = BuscarPresa(player.Center, true) ?? BuscarPresa(player.Center, false);
            Vector2 rumbo = presa != null
                ? (presa.Center - player.MountedCenter).SafeNormalize(velocity.LengthSquared() > 0.1f ? velocity : Vector2.UnitX)
                : velocity.LengthSquared() > 0.1f ? velocity.SafeNormalize(Vector2.UnitX) : Vector2.UnitX;

            // ============================================================
            //  v6.153 — LA CONCENTRACIÓN (la letra: «o aumentar el daño
            //  que le hace a un solo enemigo si usa todas las sombras de
            //  la pagina que posea en ese momento»): al disparar CON EL
            //  GRIMORIO DEL ETERNO en el inventario, TODAS las sombras
            //  libres del libro SE GASTAN sobre esta presa (el drenaje
            //  de la mordida ×(1+n) — el proyectil las dibuja orbitando).
            //  Sin Eterno o sin sombras: el disparo de siempre.
            // ============================================================
            int sombrasUsadas = 0;
            try
            {
                Item eterno = null;
                for (int i = 0; i < 58 && eterno == null; i++)
                {
                    Item it = player.inventory[i];
                    if (it != null && !it.IsAir &&
                        it.type == ModContent.ItemType
                            <global::AethonModPrueba.Content.Weapons.GrimorioEterno>())
                        eterno = it;
                }
                if (eterno != null && presa != null)
                {
                    var alma = eterno.GetGlobalItem
                        <global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem>();
                    if (alma != null && alma.SombrasLibres > 0)
                    {
                        sombrasUsadas = alma.SombrasLibres;
                        alma.SombrasGastadas += sombrasUsadas;   // TODAS se gastan
                        if (player.whoAmI == Main.myPlayer && !Main.dedServ)
                            Terraria.Main.NewText(Terraria.Localization.Language.GetTextValue(
                                    "Mods.AethonModPrueba.Ira.SombrasConcentradas", sombrasUsadas, sombrasUsadas + 1),
                                new Microsoft.Xna.Framework.Color(150, 90, 220));
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SombraDeLaPagina", exRegistro); }

            int idxP = Projectile.NewProjectile(source, player.MountedCenter, rumbo * 14f, type, damage, knockback,
                player.whoAmI, presa != null ? presa.whoAmI + 1 : 0, 0);
            if (idxP >= 0 && idxP < Main.maxProjectiles && sombrasUsadas > 0)
                Main.projectile[idxP].localAI[0] = sombrasUsadas;   // viajan con la mordida
            return false;
        }

        /// <summary>El buscador de presas compartido por las tres armas.
        /// v6.105 — LOS DUMMIES COMO EN TERRARIA NORMAL (la letra: los
        /// dummies normales ya NO son presa — CanBeChasedBy los excluye,
        /// como en el juego base; EL DUMMY NEGRO declara
        /// CanBeChasedBy[Type]=true y por aquí SÍ entra: las sombras del
        /// grimorio lo cazan, lo muerden y drenan).</summary>
        internal static NPC BuscarPresa(Vector2 desde, bool soloJefes)
        {
            NPC mejor = null;
            float mejorD = soloJefes ? float.MaxValue : 1800f * 1800f;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || n.life <= 0 || n.dontTakeDamage) continue;
                if (n.friendly || n.townNPC) continue;
                if (!n.CanBeChasedBy()) continue;   // v6.105: la puerta vanilla (dummy fuera, dummy negro dentro)
                if (soloJefes && !(n.boss || NPCID.Sets.ShouldBeCountedAsBoss[n.type])) continue;
                if (!soloJefes && (n.boss || NPCID.Sets.ShouldBeCountedAsBoss[n.type])) continue;
                float d = Vector2.DistanceSquared(n.Center, desde);
                if (d < mejorD) { mejorD = d; mejor = n; }
            }
            return mejor;
        }

        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient(ItemID.Wood, 5).Register();
        }
    }
}
