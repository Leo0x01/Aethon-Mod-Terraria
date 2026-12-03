#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""persiste_muneco_v6199.py — EL MUÑECO QUE NO SE VA DEL MUNDO (la letra:
«el muñeco de pruebas negro desaparece, debes darle 9999999 hp...»).

LA CAUSA RAÍZ de la desaparición: el muñeco nace de un ÍTEM (NPC.NewNPC),
no de un TILE como el dummy vanilla — y los NPC comunes NO se guardan en
el archivo del mundo: al recargar (o al volver del mundo interior, que
RECARGA el mundo del disco), el muñeco se esfuma.

LA CURA (sin tocar el ítem, que funciona): un ModSystem que
  · guarda la posición de TODO DummyNegroNPC vivo en SaveWorldData
  · los RENACE en OnWorldLoad (mundo real, no interior)
La recarga desde disco ya no lo borra: el banco de pruebas es PERMANENTE
como una construcción.
"""
import re

RUTA = "AethonMod/Content/Systems/MunecoPersistenteSistema.cs"

codigo = """// ============================================================================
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

        public override void PreSaveWorldData()
        {
            _munecos.Clear();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active) continue;
                if (n.type != ModContent.NPCType
                    <global::AethonMod.Content.NPCs.DummyNegroNPC>()) continue;
                TagCompound tag = new();
                tag["x"] = (int)n.position.X;
                tag["y"] = (int)n.position.Y;
                _munecos.Add(tag);
            }
        }

        public override void SaveWorldData(TagCompound tag)
        {
            if (_munecos.Count > 0)
                tag["munecos"] = _munecos;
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
                int quien = NPC.NewNPC(Main.tileSize / 2, Main.tileSize / 2,
                    ModContent.NPCType<global::AethonMod.Content.NPCs.DummyNegroNPC>(),
                    0, (int)m["x"], (int)m["y"]);
                // NewNPC(x, y) manda el CENTRO: se reposiciona exacto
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
"""

open(RUTA, "w", encoding="utf-8").write(codigo)
print(f"[ok] {RUTA}")

# ── el registro en AethonMod.cs (si el mod no usa autoload manual) ──
# tML autologea ModSystem por defecto: SOLO verificar que no haya
# cargas manuales que lo excluyan.
principal = open("AethonMod/AethonMod.cs", encoding="utf-8").read()
if "MunecoPersistenteSistema" not in principal:
    print("[info] autoload de tML lo registrará (AethonMod.cs no lo nombra — OK)")
else:
    print("[info] ya referenciado en AethonMod.cs")
