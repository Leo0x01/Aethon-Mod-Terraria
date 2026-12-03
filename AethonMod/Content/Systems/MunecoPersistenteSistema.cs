// ============================================================================
//  MunecoPersistenteSistema — v6.199 — EL BANCO DE PRUEBAS PERMANENTE
//  (la letra: «el muñeco de pruebas negro desaparece»).
//
//  LA CAUSA RAÍZ: el muñeco nace de un ÍTEM (NPC.NewNPC en
//  DummyNegroItem.UseItem) — y los NPC comunes NO viajan en el archivo
//  del mundo: cada recarga (o cada vuelta del mundo interior, que
//  RECARGA el mundo real desde el disco) los borraba. El dummy vanilla
//  sobrevive porque es un TILE.
//
//  LA CURA: este sistema guarda la posición de cada muñeco vivo
//  (SaveWorldData) y los RENACE al cargar el mundo (OnWorldLoad, solo
//  en el mundo real — en el interior no hay banco). El muñeco es una
//  CONSTRUCCIÓN: se queda hasta que el jugador lo guarde con el ítem
//  de retorno.
// ============================================================================

using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AethonMod.Content.Systems
{
    public class MunecoPersistenteSistema : ModSystem
    {
        private static readonly List<TagCompound> _munecos = new();

        public override void SaveWorldData(TagCompound tag)
        {
            // la colecta va AQUÍ: SaveWorldData corre con el mundo vivo
            List<TagCompound> vivos = new();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active) continue;
                if (n.type != ModContent.NPCType
                    <global::AethonMod.Content.NPCs.DummyNegroNPC>()) continue;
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
            if (!tag.ContainsKey("munecos")) return;
            foreach (TagCompound m in tag.GetList<TagCompound>("munecos"))
                _munecos.Add(m);
        }

        public override void OnWorldLoad()
        {
            // solo en el mundo real (el interior no guarda ni carga)
            if (global::AethonMod.Content.Systems.SubmundoGrimorio.Activo) return;
            foreach (TagCompound m in _munecos)
            {
                int quien = NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(),
                    (int)m["x"], (int)m["y"],
                    ModContent.NPCType<global::AethonMod.Content.NPCs.DummyNegroNPC>());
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
