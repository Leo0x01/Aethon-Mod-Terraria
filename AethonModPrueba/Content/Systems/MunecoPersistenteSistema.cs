// ============================================================================
//  MunecoPersistenteSistema — v6.199 — EL BANCO DE PRUEBAS PERMANENTE
//  (la letra: «el muñeco de pruebas negro desaparece»).
//
//  LA CAUSA RAÍZ: el muñeco nace de un ÍTEM (NPC.NewNPC en
//  MunecoNegro.UseItem) — y los NPC comunes NO viajan en el archivo
//  del mundo: cada recarga (o cada vuelta del mundo interior, que
//  RECARGA el mundo real desde el disco) los borraba. El dummy vanilla
//  sobrevive porque es un TILE.
//
//  LA CURA: este sistema guarda la posición de cada muñeco vivo
//  (SaveWorldData) y los RENACE al cargar el mundo (v6.241 — en el
//  primer tick DESPUÉS de cargar la lista guardada, y solo en el mundo
//  real — en el interior no hay banco). El muñeco es una
//  CONSTRUCCIÓN: se queda hasta que el jugador lo guarde con el ítem
//  de retorno.
// ============================================================================

using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AethonModPrueba.Content.Systems
{
    public class MunecoPersistenteSistema : ModSystem
    {
        private static readonly List<TagCompound> _munecos = new();

        /// <summary>v6.241 — La lista guardada ya se cargó y sus muñecos
        /// todavía no renacieron: el renacer espera al primer tick del
        /// mundo vivo.</summary>
        private static bool _renacerPendiente;

        public override void SaveWorldData(TagCompound tag)
        {
            // la colecta va AQUÍ: SaveWorldData corre con el mundo vivo
            List<TagCompound> vivos = new();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active) continue;
                if (n.type != ModContent.NPCType
                    <global::AethonModPrueba.Content.NPCs.MunecoNegroNPC>()) continue;
                TagCompound m = new();
                m["x"] = (int)n.position.X;
                m["y"] = (int)n.position.Y;
                vivos.Add(m);
            }
            if (vivos.Count > 0)
                tag["munecos"] = vivos;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            _munecos.Clear();
            _renacerPendiente = false;
            if (!tag.ContainsKey("munecos")) return;
            foreach (TagCompound m in tag.GetList<TagCompound>("munecos"))
                _munecos.Add(m);
            // v6.241 — La lista guardada YA está cargada aquí: se deja
            // anotado el renacer pendiente para el primer tick.
            _renacerPendiente = _munecos.Count > 0;
        }

        public override void PostUpdateWorld()
        {
            // v6.241 — EL RENACER VIVE EN EL PRIMER TICK TRAS CARGAR LA
            // LISTA GUARDADA. Antes vivía en OnWorldLoad, que corre ANTES
            // de LoadWorldData: allí la lista estaba vacía al arrancar (el
            // muñeco no volvía) y en las cargas siguientes del mismo
            // proceso renacían las posiciones de la carga anterior.
            if (!_renacerPendiente) return;
            // solo en el mundo real (el interior no guarda ni carga)
            if (global::AethonModPrueba.Content.Systems.SubmundoGrimorio.Activo) return;
            // v6.241 — y solo en la máquina que crea los NPC (partida
            // individual, anfitrión o servidor); el cliente remoto los
            // recibe por la red.
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            _renacerPendiente = false;
            foreach (TagCompound m in _munecos)
            {
                int quien = NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(),
                    (int)m["x"], (int)m["y"],
                    ModContent.NPCType<global::AethonModPrueba.Content.NPCs.MunecoNegroNPC>());
                // NewNPC(x, y) posiciona el CENTRO del NPC: se calza la
                // esquina EXACTA que se guardó (position guardada = pos)
                if (quien >= 0 && quien < Main.maxNPCs && Main.npc[quien].active)
                {
                    Main.npc[quien].position = new Microsoft.Xna.Framework.Vector2(
                        (int)m["x"], (int)m["y"]);
                    Main.npc[quien].netUpdate = true;
                }
            }
            _munecos.Clear();
        }
    }
}
