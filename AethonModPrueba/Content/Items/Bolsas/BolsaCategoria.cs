using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Items.Bolsas
{
    /// <summary>
    /// BolsaCategoria — v6.29 — LA BASE DE LAS BOLSAS POR CATEGORÍA.
    ///
    /// Petición del usuario: "crea varias bolsas para todas las armas que me
    /// tienes que dar no solo una y separalas por categorías, una categoría
    /// por bolsa".
    ///
    /// La bolsa única del Arsenal (v6.27) se retira: en su lugar, UNA BOLSA
    /// POR CATEGORÍA del arsenal. Todas comparten la semántica de la casa:
    ///
    ///   · PERMANENTES (no se consumen): reábrelas cuando pierdas un arma.
    ///   · GARANTÍA: solo entregan lo que FALTE (reabrir repone lo perdido
    ///     sin duplicar el resto).
    ///   · CLIC DERECHO para desplegar su categoría.
    ///
    /// La clase es abstracta (tML no la autoledea): cada categoría concreta
    /// declara su Contenido(), su color y sus líneas de tooltip.
    /// </summary>
    public abstract class BolsaCategoria : ModItem
    {
        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 1;
            Item.consumable = false;        // PERMANENTE: se reabre cuantas veces haga falta
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(0, 50, 0, 0);
            Item.expert = false;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "B",
                Language.GetTextValue("Mods.AethonModPrueba.Items.BolsaCategoria.Titulo",
                    ColorHex(ColorFiesta), Titulo.ToUpper())));
            tooltips.Add(new TooltipLine(Mod, "B2",
                Language.GetTextValue("Mods.AethonModPrueba.Items.BolsaCategoria.Linea1")));
            tooltips.Add(new TooltipLine(Mod, "B3",
                Language.GetTextValue("Mods.AethonModPrueba.Items.BolsaCategoria.Linea2")));
            if (!string.IsNullOrEmpty(Nota))
                tooltips.Add(new TooltipLine(Mod, "B4",
                    Language.GetTextValue("Mods.AethonModPrueba.Items.BolsaCategoria.Nota", Nota)));
        }

        public override bool CanRightClick() => true;

        public override void RightClick(Player player)
        {
            // v6.50.2 — FIX (las 16 bolsas NO entregaban NADA en MP):
            // RightClick corre SOLO en el cliente que clica (ItemSlot lo
            // llama desde la UI — el server JAMAS lo ejecuta), así que el
            // guard "MPClient → return" mataba la entrega en la ÚNICA
            // máquina que la hacía. El inventario ES client-authoritative
            // en vanilla (se sincroniza solo): Dar() escribe slots y el
            // juego los difunde. El guard server viejo cubría un caso que
            // no existe.
            int entregados = 0;
            foreach ((int tipo, int pila) in Contenido())
            {
                if (!Tiene(player, tipo))
                {
                    Dar(player, tipo, pila);
                    entregados++;
                }
            }

            // === LA APERTURA (el momento de la casa: FX + texto) ===
            // (host incluido: Main.dedServ es "sin pantalla", netMode 1
            // en listen server SÍ la tiene)
            if (!Main.dedServ)
            {
                // 24 chispas del color de la categoría alrededor del jugador.
                for (int i = 0; i < 24; i++)
                {
                    float ang = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                    Dust d = Dust.NewDustPerfect(player.Center,
                        i % 3 == 0 ? DustID.GoldFlame : DustID.Torch,
                        new Vector2(MathF.Cos(ang), MathF.Sin(ang)) *
                            Main.rand.NextFloat(1.5f, 4.0f),
                        180, new Color(ColorFiesta.R, ColorFiesta.G, ColorFiesta.B), 0.8f);
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }
                Lighting.AddLight(player.Center,
                    ColorFiesta.R / 255f * 0.9f, ColorFiesta.G / 255f * 0.7f,
                    ColorFiesta.B / 255f * 1.1f);
            }

            Terraria.Audio.SoundEngine.PlaySound(
                SoundID.Item4.WithPitchOffset(-0.25f), player.Center);

            if (player.whoAmI == Main.myPlayer)
            {
                // v6.50.3 — FIX (strings→hjson, la regla v6.50.2): los dos
                // mensajes de la apertura viajan por localización.
                Main.NewText(entregados > 0
                    ? Language.GetTextValue("Mods.AethonModPrueba.Items.BolsaCategoria.Abierta",
                        NombreCorto, entregados)
                    : Language.GetTextValue("Mods.AethonModPrueba.Items.BolsaCategoria.Completa",
                        NombreCorto),
                    new Color(230, 196, 255));
            }
        }

        // ==================================================================
        //  LO QUE CADA CATEGORÍA DECLARA
        // ==================================================================

        /// <summary>El título de la bolsa (línea destacada del tooltip).</summary>
        protected abstract string Titulo { get; }

        /// <summary>El nombre corto para los mensajes de apertura.</summary>
        protected abstract string NombreCorto { get; }

        /// <summary>El color de la fiesta de la apertura.</summary>
        protected abstract Color ColorFiesta { get; }

        /// <summary>La nota de la cuarta línea (opcional).</summary>
        protected virtual string Nota => "";

        /// <summary>EL CONTENIDO de la categoría — la lista de la verdad.</summary>
        protected abstract List<(int tipo, int pila)> Contenido();

        // ==================================================================
        //  LOS HELPERS (la semántica de "garantía" de la casa)
        // ==================================================================

        /// <summary>¿El jugador lleva este ítem? LA REGLA ÚNICA de «lo lleva»
        /// (la usan todas las bolsas y el kit de pruebas).
        /// v6.241 — TRES CURAS: (1) la ranura 58 del inventario NO es el
        /// cursor — es la PAPELERA; antes se contaba como «ya lo lleva» y
        /// un objeto cuya única copia estaba en la basura dejaba la bolsa
        /// en «ya está completa contigo». Ahora solo cuentan las 50 ranuras
        /// de objetos. (2) El objeto EN LA MANO (Main.mouseItem — el
        /// cursor de verdad) sí cuenta: si la única copia va en la mano, la
        /// garantía no debe duplicarla (v6.56.1). (3) Lo EQUIPADO también
        /// cuenta (player.armor: armadura, accesorios y sus versiones de
        /// vestir): unas alas o un sello puestos se llevan encima, y
        /// reabrir la bolsa no entrega otra copia.</summary>
        public static bool Tiene(Player player, int itemType)
        {
            if (player == null || player.inventory == null) return false;
            for (int i = 0; i < 50 && i < player.inventory.Length; i++)
            {
                Item ranura = player.inventory[i];
                if (ranura != null && !ranura.IsAir && ranura.type == itemType)
                    return true;
            }
            Item mano = Main.mouseItem;
            if (mano != null && !mano.IsAir && mano.type == itemType)
                return true;
            Item[] equipado = player.armor;
            if (equipado != null)
            {
                for (int i = 0; i < equipado.Length; i++)
                {
                    Item puesta = equipado[i];
                    if (puesta != null && !puesta.IsAir && puesta.type == itemType)
                        return true;
                }
            }
            return false;
        }

        /// <summary>Entrega el ítem en la primera ranura libre (o al suelo).
        /// v6.241 — solo en las 50 ranuras de objetos: con el límite antiguo
        /// (58), un inventario lleno mandaba la bolsa a las ranuras de
        /// MONEDAS (50-53) o de MUNICIÓN (54-57), donde ni las búsquedas
        /// correctas ni la recogida del juego la ven.</summary>
        protected static void Dar(Player player, int itemType, int stack)
        {
            for (int i = 0; i < 50 && i < player.inventory.Length; i++)
            {
                if (player.inventory[i] == null ||
                    player.inventory[i].type == ItemID.None)
                {
                    player.inventory[i].SetDefaults(itemType);
                    player.inventory[i].stack = stack;
                    return;
                }
            }
            // v6.50.2 — nota honesta: inventario LLENO → el ítem cae al
            // suelo. En SP/server el drop es real; en un cliente MP es
            // un fallback local (Item.NewItem no difunde desde clientes —
            // caso raro: la bolsa solo entrega lo que FALTA).
            int drop = Item.NewItem(player.GetSource_GiftOrReward(),
                player.Center, itemType, stack);
            if (drop >= 0 && drop < Main.item.Length)
                Main.item[drop].noGrabDelay = 0;
        }

        /// <summary>Color → "RRGGBB" para las etiquetas de tooltip.</summary>
        protected static string ColorHex(Color c)
            => $"{c.R:X2}{c.G:X2}{c.B:X2}";
    }
}
