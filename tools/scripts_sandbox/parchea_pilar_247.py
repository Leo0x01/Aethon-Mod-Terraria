#!/usr/bin/env python3
"""parchea_pilar_247.py — dos arreglos del banco de eventos: un pilar solar de verdad y la luna de calabaza apagada
antes de la segunda luna de sangre (el juego apaga la de sangre en cada tic mientras dura la de calabaza)."""
from pathlib import Path
for p in ['tools/arnes_v6224/V6247.cs', '/home/z/my-project/scripts/parchea_v6247.py']:
    t = Path(p).read_text(encoding='utf-8')
    a = "                    NPC.TowerActiveSolar = true;\n                    NPC.LunarApocalypseIsUp = true;\n"
    b = ("                    NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(), (int)Main.player[_v247Presa].Center.X, (int)Main.player[_v247Presa].Center.Y - 320, NPCID.LunarTowerSolar);\n" + a)
    c = "                    NPC.TowerActiveSolar = false;\n                    NPC.LunarApocalypseIsUp = false;\n"
    d = ("                    for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == NPCID.LunarTowerSolar) Main.npc[i].active = false;\n" + c)
    e = "                    Main.bloodMoon = true;\n                    Etapa247(19);"
    f = "                    Main.pumpkinMoon = false;\n" + e
    assert a in t and c in t and e in t, p
    Path(p).write_text(t.replace(a, b).replace(c, d).replace(e, f), encoding='utf-8')
print('ok')
