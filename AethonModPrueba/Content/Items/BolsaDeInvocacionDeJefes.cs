using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Items
{
    /// <summary>
    /// Bolsa de Invocadores (TEMPORAL) — item de testing.
    /// Al usarse, da 999 invocadores de cada jefe vanilla invocable por item.
    /// Útil para probar drops de jefes y progresión rápidamente.
    /// </summary>
    public class BolsaDeInvocacionDeJefes : ModItem
    {
        // Lista de invocadores de jefes vanilla (items que invocan un jefe al usarse).
        // Todos los IDs verificados en Terraria 1.4.4 / tModLoader 1.4.4.
        private static readonly int[] BossSummoners = new int[]
        {
            ItemID.SlimeCrown,            // King Slime
            ItemID.SuspiciousLookingEye,  // Eye of Cthulhu
            ItemID.WormFood,              // Eater of Worlds
            ItemID.BloodySpine,           // Brain of Cthulhu
            ItemID.Abeemination,          // Queen Bee
            ItemID.ClothierVoodooDoll,    // Skeletron (vía Sastre)
            ItemID.GuideVoodooDoll,       // Wall of Flesh
            ItemID.DeerThing,             // Deerclops
            ItemID.QueenSlimeCrystal,     // Queen Slime
            ItemID.MechanicalEye,         // The Twins
            ItemID.MechanicalWorm,        // The Destroyer
            ItemID.MechanicalSkull,       // Skeletron Prime
            ItemID.TruffleWorm,            // Duke Fishron
            ItemID.LihzahrdPowerCell,     // Golem
            ItemID.EmpressButterfly,      // Empress of Light
            ItemID.CelestialSigil,        // Moon Lord
            // v6.47 — EL LLAMADO DEL JEFE DEL MOD (v6.50.61 — LA PURGA:
            // solo queda Aethon, el grimorio mismo).
            ModContent.ItemType<Items.Llamados.NombreDeAethon>(),        // Aethon
        };

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.maxStack = 99;
            Item.consumable = true;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.UseSound = SoundID.Item4;
            Item.rare = ItemRarityID.Quest;
            Item.value = Item.buyPrice(0, 0, 0, 0);
        }

        public override bool? UseItem(Player player)
        {
            // v6.50 — LA RED: los items NACEN en el server (el cliente MP
            // solo ve cómo le caen — el drop fantasma client-side era el
            // patrón del Altar que la auditoría marcó); el texto es local.
            if (Main.netMode == NetmodeID.MultiplayerClient) return null;

            int given = 0;
            foreach (int summonerId in BossSummoners)
            {
                if (summonerId <= 0) continue;
                int idx = Item.NewItem(
                    player.GetSource_GiftOrReward(),
                    player.Center,
                    summonerId, 999);
                if (idx >= 0 && idx < Main.item.Length)
                {
                    Main.item[idx].noGrabDelay = 0;
                    given++;
                }
            }

            if (player.whoAmI == Main.myPlayer)
                Main.NewText(Language.GetTextValue("Mods.AethonModPrueba.Bolsa.Abierta", given),
                    new Microsoft.Xna.Framework.Color(245, 196, 81));
            return true;
        }
    }
}
