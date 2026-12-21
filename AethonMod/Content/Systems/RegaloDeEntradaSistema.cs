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
    //  v6.239 — LA TINTA DEL PRIMER DÍA (la letra: «dale al jugador el
    //  item para llamar al grimorio por primera vez y hacer el evento de
    //  la llegada»): quien entra SIN SU GRIMORIO y SIN SU TINTA recibe
    //  LA TINTA DEL COMETA — el ítem que LLAMA a LA LLEGADA a cualquier
    //  hora (la primera noche sigue siendo el camino del cielo; la tinta
    //  es la mano del jugador). Una por mundo por jugador, jamás
    //  duplicada, jamás a quien ya carga el Eterno.
    // ======================================================================
    public class RegaloDeEntradaSistema : ModSystem
    {
        /// <summary>LOS NOMBRES que ya recibieron su Tomo en ESTE mundo.</summary>
        private static readonly HashSet<string> _tomoEntregado = new();

        /// <summary>v6.239 — LOS NOMBRES que ya recibieron SU Tinta en ESTE mundo.</summary>
        private static readonly HashSet<string> _tintaEntregada = new();

        public override void ClearWorld()
        {
            _tomoEntregado.Clear();
            _tintaEntregada.Clear();
        }

        public override void SaveWorldData(TagCompound tag)
        {
            try
            {
                tag["tomoDeEntrada"] = new List<string>(_tomoEntregado);
                tag["tintaDeEntrada"] = new List<string>(_tintaEntregada);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        public override void LoadWorldData(TagCompound tag)
        {
            try
            {
                _tomoEntregado.Clear();
                foreach (string nombre in tag.GetList<string>("tomoDeEntrada"))
                    if (!string.IsNullOrEmpty(nombre)) _tomoEntregado.Add(nombre);
                _tintaEntregada.Clear();
                foreach (string nombre in tag.GetList<string>("tintaDeEntrada"))
                    if (!string.IsNullOrEmpty(nombre)) _tintaEntregada.Add(nombre);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        /// <summary>LA ENTREGA (al entrar al mundo — solo el cliente local
        ///  decide, que es quien escribe SU inventario): el Tomo de Hechizos
        ///  (una vez por mundo por jugador) y el Bastón de la Gigante Roja
        ///  (si no lo lleva). Van al primer hueco libre; si no hay, al suelo
        ///  a los pies.</summary>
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

                if (dioTomo)
                    EcoRed.AnunciarAlPortador(p, "Mods.AethonMod.Entrada.Tomo",
                        new Microsoft.Xna.Framework.Color(196, 138, 255));

                // v6.239 — LA TINTA DEL PRIMER DÍA (la letra: «dale al
                // jugador el item para llamar al grimorio por primera vez»).
                EntregarTinta(p);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        // ================================================================
        //  v6.239 — LA TINTA DEL PRIMER DÍA
        // ================================================================

        /// <summary>ENTREGA LA TINTA DEL COMETA (la letra: «dale al jugador
        /// el item para llamar al grimorio por primera vez»): quien NO
        /// carga el Grimorio del Eterno y NO tiene su tinta recibe UNA —
        /// el ítem que llama a LA LLEGADA a cualquier hora (TintaDelCometa:
        /// ForzarCaida rompe horarios, jamás duplica). Una por mundo por
        /// jugador; público para el banco del arnés.</summary>
        public static void EntregarTinta(Player p)
        {
            try
            {
                if (p == null || !p.active || string.IsNullOrEmpty(p.name)) return;
                if (_tintaEntregada.Contains(p.name)) return;
                if (LlevaLaTinta(p)) return;
                // v6.185 (la regla de La Llegada): quien YA carga el Eterno
                // no la necesita — el cielo jamás le traería su libro.
                if (LaCaidaSistema.TieneGrimorio(p)) return;

                _tintaEntregada.Add(p.name);
                Dar(p, ModContent.ItemType<Content.Items.Llamados.TintaDelCometa>(), 1);
                EcoRed.AnunciarAlPortador(p, "Mods.AethonMod.Entrada.Tinta",
                    new Microsoft.Xna.Framework.Color(150, 60, 220));
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        /// <summary>¿Ya lleva una Tinta del Cometa en el inventario? (jamás dos).</summary>
        public static bool LlevaLaTinta(Player p)
        {
            if (p == null) return false;
            int tipo = ModContent.ItemType<Content.Items.Llamados.TintaDelCometa>();
            for (int k = 0; k < 58; k++)
            {
                Item it = p.inventory[k];
                if (it != null && !it.IsAir && it.type == tipo) return true;
            }
            return false;
        }

        /// <summary>LA PÁGINA EN BLANCO / el arnés: borra la marca de la
        /// tinta de este nombre (true si había algo que borrar — para
        /// re-estrenar la entrega en el mismo mundo).</summary>
        public static bool OlvidarTinta(string nombre)
        {
            try
            {
                if (string.IsNullOrEmpty(nombre)) return false;
                return _tintaEntregada.Remove(nombre);
            }
            catch { return false; }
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
