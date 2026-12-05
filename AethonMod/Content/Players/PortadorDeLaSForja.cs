// ============================================================================
//  PortadorDeLaSForja.cs — v6.207 — LA BOLSA QUE LLEGA AL ENTRAR.
//
//  Petición del usuario (v6.207): «las 11 armas deben ser entregadas al
//  jugador en un bolsa apenas entra al mundo».
//
//  LA CASA YA TENÍA LA SEMÁNTICA (v6.29): las bolsas por categoría son
//  PERMANENTES y con GARANTÍA (solo entregan lo que falta). Lo que
//  faltaba era LA LLEGADA: que la bolsa de las armas de la SForja se
//  ponga sola en el inventario APENAS el jugador entra al mundo.
//
//  CÓMO FUNCIONA:
//   · OnEnterWorld (el momento exacto): si el jugador NO tiene la bolsa
//     y NO la recibió nunca (flag persistente en el .plr), la bolsa
//     cae a sus pies con el destello de la casa.
//   · UNA VEZ POR PERSONAJE (no por entrada al mundo): el flag viaja en
//     SaveData/LoadData — reentrar no re-regala, y un personaje nuevo
//     sí la recibe.
//   · Si la bolsa se pierde (se tiró, se vendió, un zorro se la llevó):
//     el flag se comprueba contra el INVENTARIO REAL — si no está ni en
//     el inventario ni en el cofre del cerdito, vuelve a caer al
//     reentrar. La garantía de la casa: nadie se queda sin su arsenal.
//   · El ARNÉS (dedicado server): el muñeco también es un jugador —
//     OnEnterWorld corre en el server para él, así que la entrega se
//     verifica en el arnés sin tocar el arnés.
// ============================================================================
using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using AethonMod.Content.Items.Bolsas;

namespace AethonMod.Content.Players
{
    public class PortadorDeLaSForja : ModPlayer
    {
        /// <summary>¿Este personaje ya recibió SU bolsa de la SForja?
        /// Persiste en el .plr (una vez por personaje).</summary>
        public bool RecibioLaBolsa;

        public override void OnEnterWorld()
        {
            // el server NO decide (el inventario es client-authoritative):
            // cada cliente se regala SU bolsa al entrar
            if (Main.netMode == NetmodeID.Server) return;
            if (Player.whoAmI != Main.myPlayer) return;
            EntregarSiFalta();
        }

        /// <summary>LA RED DE SEGURIDAD: si el flag dice «entregada» pero
        /// la bolsa no está en ninguna parte (se perdió), vuelve a caer.
        /// Corre poco (una vez por segundo).</summary>
        private int _cadaSegundo = 60;

        public override void PostUpdate()
        {
            if (Main.netMode == NetmodeID.Server) return;
            if (Player.whoAmI != Main.myPlayer) return;
            if (--_cadaSegundo > 0) return;
            _cadaSegundo = 60;
            EntregarSiFalta();
        }

        /// <summary>LA ENTREGA: la bolsa cae al inventario del jugador si
        /// no la tiene y no la recibió nunca (o la recibió pero la perdió).
        /// DIRECTO AL HUECO (el patrón Dar de las bolsas de la casa, no
        /// QuickSpawnItem: al suelo solo si el inventario está LLENO —
        /// así ni el muñeco del arnés ni un jugador descuidado la pierden).
        /// PÚBLICO y sin magia: el arnés lo llama para su muñeco (en un
        /// server dedicado nadie dispara OnEnterWorld para un jugador
        /// sintético) — mismo camino que un jugador real.</summary>
        public void EntregarSiFalta()
        {
            int bolsa = ModContent.ItemType<BolsaArmasSForja>();
            if (LlevaLaBolsa()) return;                                // ya la lleva
            if (RecibioLaBolsa && LaBolsaViveEnAlgunLado()) return;   // la dio a un cofre
            RecibioLaBolsa = true;
            // EL HUECO: directo al inventario (los primeros 58 huecos)
            bool colocada = false;
            for (int i = 0; i < 58; i++)
            {
                if (Player.inventory[i] == null || Player.inventory[i].type == ItemID.None)
                {
                    Player.inventory[i].SetDefaults(bolsa);
                    Player.inventory[i].stack = 1;
                    colocada = true;
                    break;
                }
            }
            if (!colocada)   // inventario lleno: al suelo, agarrable ya
            {
                int drop = Item.NewItem(Player.GetSource_GiftOrReward(),
                    Player.Center, bolsa, 1);
                if (drop >= 0 && drop < Main.item.Length)
                    Main.item[drop].noGrabDelay = 0;
            }
            if (!Main.dedServ)
            {
                for (int i = 0; i < 16; i++)
                {
                    float ang = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                    Dust d = Dust.NewDustPerfect(Player.Center, DustID.GoldFlame,
                        new Vector2(MathF.Cos(ang), MathF.Sin(ang)) *
                        Main.rand.NextFloat(1.2f, 3.2f), 180, new Color(255, 220, 130), 0.9f);
                    d.noGravity = true;
                }
                Lighting.AddLight(Player.Center, 0.9f, 0.7f, 0.3f);
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item4.WithPitchOffset(-0.3f),
                Player.Center);
        }

        /// <summary>¿El jugador lleva la bolsa en el inventario? (el
        /// escáner de la casa — BolsaCategoria.Tiene, pero de instancia:
        /// recorre TODO el inventario, no solo los primeros 10 huecos).</summary>
        private bool LlevaLaBolsa()
        {
            int bolsa = ModContent.ItemType<BolsaArmasSForja>();
            for (int i = 0; i < Player.inventory.Length; i++)
                if (Player.inventory[i] != null && !Player.inventory[i].IsAir
                    && Player.inventory[i].type == bolsa) return true;
            return false;
        }

        /// <summary>¿La bolsa vive en un cofre del mundo o en el banco?
        /// (si el jugador la guardó, NO se re-regala — solo si se perdió
        /// de verdad). Buscar cofres es caro: solo se mira al reentrar y
        /// una vez por segundo, y solo si el flag está puesto.</summary>
        private bool LaBolsaViveEnAlgunLado()
        {
            int bolsa = ModContent.ItemType<BolsaArmasSForja>();
            // el banco personal y el del cerdito
            for (int i = 0; i < Player.bank.item.Length; i++)
                if (!Player.bank.item[i].IsAir && Player.bank.item[i].type == bolsa) return true;
            for (int i = 0; i < Player.bank2.item.Length; i++)
                if (!Player.bank2.item[i].IsAir && Player.bank2.item[i].type == bolsa) return true;
            for (int i = 0; i < Player.bank3.item.Length; i++)
                if (!Player.bank3.item[i].IsAir && Player.bank3.item[i].type == bolsa) return true;
            for (int i = 0; i < Player.bank4.item.Length; i++)
                if (!Player.bank4.item[i].IsAir && Player.bank4.item[i].type == bolsa) return true;
            // los cofres del mundo (esto ya no corre cada tick: solo en la
            // ventana de un segundo, y el mundo tiene cientos de cofres)
            for (int i = 0; i < Main.maxChests; i++)
            {
                Chest c = Main.chest[i];
                if (c == null) continue;
                for (int s = 0; s < Chest.maxItems; s++)
                    if (c.item[s] != null && !c.item[s].IsAir && c.item[s].type == bolsa)
                        return true;
            }
            return false;
        }

        public override void SaveData(Terraria.ModLoader.IO.TagCompound tag)
        {
            if (RecibioLaBolsa) tag["bolsa"] = true;
        }

        public override void LoadData(Terraria.ModLoader.IO.TagCompound tag)
        {
            RecibioLaBolsa = tag.ContainsKey("bolsa");
        }
    }
}
