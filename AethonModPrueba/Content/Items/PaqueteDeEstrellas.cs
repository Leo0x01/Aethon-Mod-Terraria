using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Items;

namespace AethonModPrueba.Content.Items
{
    /// <summary>v6.188 — LOS PAQUETES DE ESTRELLAS (la letra: «el comerciante
    /// solo vende 1 estrella fugaz consagrada en vez de vender las 10 y las 100
    /// como es correcto, ambas compras solo dan 1»). LA CAUSA (decompile
    /// ItemSlot.HandleShop): la tienda de vanilla vende UNA unidad por clic —
    /// `item.stack = 1` — cobrando el precio propio del slot entero: el slot
    /// «10 estrellas · 100 esencias» daba 1 estrella por 100 esencias. LA CURA:
    /// la estrella suelta se vende a 10 esencias (su precio de la letra) y los
    /// paquetes son ÍTEMS: un paquete de 10 (100 esencias) y un paquete de 100
    /// (1.000) que al abrirlos con clic derecho entregan sus estrellas.
    /// El dibujo del paquete: la estrella consagrada dentro de un saquito
    /// violeta con la cifra (tools/u5_paquetes_v6188.py).</summary>
    public abstract class PaqueteDeEstrellas : ModItem
    {
        protected abstract int Cuantas { get; }

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 99;
            Item.consumable = true;
            Item.rare = ItemRarityID.Quest;
            Item.value = 0;
        }

        public override bool CanRightClick() => true;

        public override void RightClick(Player player)
        {
            // RightClick corre en el cliente que clica: las estrellas van al
            // inventario (o al suelo si va lleno) — sin red (el ítem se consume
            // y las estrellas nacen en la máquina del jugador).
            int tipo = ModContent.ItemType<EstrellaFugazConsagrada>();
            player.QuickSpawnItem(player.GetSource_OpenItem(Item.type), tipo, Cuantas);
            if (!Main.dedServ)
            {
                for (int i = 0; i < 18; i++)
                {
                    float ang = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                    Dust d = Dust.NewDustPerfect(player.Center, DustID.GoldFlame,
                        new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * Main.rand.NextFloat(1.2f, 3.2f),
                        180, new Color(255, 214, 120), 0.8f);
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }
                Lighting.AddLight(player.Center, 0.9f, 0.7f, 0.4f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item4, player.Center);
            }
            Item.stack--;
            if (Item.stack <= 0) Item.SetDefaults();
        }
    }

    public class Paquete10Estrellas : PaqueteDeEstrellas { protected override int Cuantas => 10; }
    public class Paquete100Estrellas : PaqueteDeEstrellas { protected override int Cuantas => 100; }
}
