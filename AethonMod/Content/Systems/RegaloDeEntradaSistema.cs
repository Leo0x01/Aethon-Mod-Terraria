using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using AethonMod.Content.Weapons.Definitivas;

namespace AethonMod.Content.Systems
{
    // ======================================================================
    //  RegaloDeEntradaSistema — v6.187 — LO QUE EL JUGADOR LLEVA AL ENTRAR
    //  (la letra: «dale al jugador un tomo de hechizo al entrar al mundo» +
    //  «el bastón de la gigante roja debes dárselo al jugador desde el
    //  inicio»). La marca de «ya recibió SU tomo en ESTE mundo» viaja en el
    //  guardado del mundo (una vez por mundo por jugador — como La Llegada);
    //  el bastón se entrega si NO lo lleva encima (al entrar o al crear un
    //  personaje nuevo: nunca se queda sin su arma de pruebas).
    // ======================================================================
    public class RegaloDeEntradaSistema : ModSystem
    {
        /// <summary>LOS NOMBRES que ya recibieron su Tomo en ESTE mundo.</summary>
        private static readonly HashSet<string> _tomoEntregado = new();

        public override void ClearWorld()
        {
            _tomoEntregado.Clear();
        }

        public override void SaveWorldData(TagCompound tag)
        {
            try { tag["tomoDeEntrada"] = new List<string>(_tomoEntregado); }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        public override void LoadWorldData(TagCompound tag)
        {
            try
            {
                _tomoEntregado.Clear();
                foreach (string nombre in tag.GetList<string>("tomoDeEntrada"))
                    if (!string.IsNullOrEmpty(nombre)) _tomoEntregado.Add(nombre);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        /// <summary>LA ENTREGA (al entrar al mundo — solo el cliente local
        ///  decide, que es quien escribe SU inventario): el Tomo de Hechizos
        ///  (una vez por mundo por jugador), el Bastón de la Gigante Roja y
        ///  la Tinta de la Llegada (si no los lleva). Van al primer hueco
        ///  libre; si no hay, al suelo a los pies.</summary>
        public static void Entregar(Player p)
        {
            try
            {
                if (p == null || !p.active || p.whoAmI != Main.myPlayer || Main.dedServ) return;
                if (string.IsNullOrEmpty(p.name)) return;

                bool dioTomo = false;
                if (!_tomoEntregado.Contains(p.name))
                {
                    dioTomo = true;
                    _tomoEntregado.Add(p.name);
                    Dar(p, ItemID.SpellTome, 1);
                }

                int tipoBaston = ModContent.ItemType<BastonDeLaGiganteRoja>();
                bool llevaBaston = false;
                for (int k = 0; k < 58; k++)
                {
                    Item it = p.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoBaston) { llevaBaston = true; break; }
                }
                if (!llevaBaston) Dar(p, tipoBaston, 1);

                // v6.240 — LA TINTA DE LA LLEGADA a la mano del que entra
                // sin ella: el activador manual del evento (la Bolsa de la
                // Cría la traía, pero solo llega con el kit de pruebas de
                // la partida individual). La misma regla del bastón: una
                // por jugador si no la lleva encima.
                int tipoTinta = ModContent.ItemType<Items.Llamados.TintaDelCometa>();
                bool llevaTinta = false;
                for (int k = 0; k < 58; k++)
                {
                    Item it = p.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoTinta) { llevaTinta = true; break; }
                }
                if (!llevaTinta) Dar(p, tipoTinta, 1);

                if (dioTomo)
                    EcoRed.AnunciarAlPortador(p, "Mods.AethonMod.Entrada.Tomo",
                        new Microsoft.Xna.Framework.Color(196, 138, 255));
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        private static void Dar(Player p, int tipo, int pila)
        {
            for (int k = 0; k < 50; k++)
            {
                Item slot = p.inventory[k];
                if (slot != null && !slot.IsAir) continue;
                p.inventory[k].SetDefaults(tipo);
                p.inventory[k].stack = pila;
                return;
            }
            p.QuickSpawnItem(p.GetSource_GiftOrReward(), tipo, pila);
        }
    }
}
