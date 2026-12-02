#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_partitura_sellado_v6191.py — N5: genera PartituraSellado.cs desde el JSON
de la banda (tools/musica_aethonsellado_v6191.json). Las secciones y los golpes
viajan al C# EN TICKS (1 t = 1/60 s · el pulso de 100 BPM = 36 t) — el sim
(tools/sim_coreografia_sellado_v6191.py) verifica la tabla C# contra el JSON 1:1.
"""
import json, os, sys

AQUI = os.path.dirname(os.path.abspath(__file__))
MOD = os.path.join(os.path.dirname(AQUI), "..", "mod")
JSON_IN = os.path.join(MOD, "tools", "musica_aethonsellado_v6191.json")
CS_OUT = os.path.join(MOD, "AethonMod", "Content", "NPCs", "PartituraSellado.cs")


def main():
    with open(JSON_IN, encoding="utf-8") as f:
        d = json.load(f)
    rej = d["rejilla"]
    secs = d["secciones"]
    golpes = d["golpes"]
    beat_ticks = rej["beat_ticks"]
    dur_ticks = rej["dur_ticks"]

    assert beat_ticks == 36, f"el pulso debe ser 36 ticks (hay {beat_ticks})"
    assert dur_ticks == 4608, f"la rejilla debe ser 4608 ticks (hay {dur_ticks})"

    L = []
    L.append("// =====================================================================")
    L.append("//  PartituraSellado.cs — v6.191 (N5): LA PARTITURA DE LA BANDA, EN C#.")
    L.append("//  Generado por tools/gen_partitura_sellado_v6191.py desde")
    L.append("//  tools/musica_aethonsellado_v6191.json (la fuente de la verdad).")
    L.append("//  NO EDITAR A MANO: cambiar la banda = regenerar este archivo.")
    L.append("//")
    L.append("//  LA IDEA: la coreografía del dios YA NO respira con su propio reloj")
    L.append("//  sino con EL PULSO DE LA MÚSICA. El reloj: el dios fija t0 el primer")
    L.append("//  tick en que Main.curMusic == su slot (verificado en el IL de")
    L.append("//  Main.UpdateAudio 2026.09.3.1: curMusic = newMusic y el Play() del")
    L.append("//  track ocurren EN EL MISMO TICK — scripts/reloj_musical_v6191.py);")
    L.append("//  en servidor dedicado UpdateAudio no corre y el reloj nace con el")
    L.append("//  dios. El pulso de 100 BPM = 36 ticks (0,6 s) y TODO lo coreográfico")
    L.append("//  se cuenta en pulsos: el telegrafo dura un número ENTERO de pulsos,")
    L.append("//  el impacto cae EN el pulso (el tiempo fuerte), el brío y el color")
    L.append("//  de los ataques siguen la SECCIÓN que suena.")
    L.append("// =====================================================================")
    L.append("")
    L.append("using Microsoft.Xna.Framework;")
    L.append("using Terraria.ModLoader;")
    L.append("")
    L.append("namespace AethonMod.Content.NPCs")
    L.append("{")
    L.append("    /// <summary>La banda «Aethon Sellado» v6.191 tal como la lee el dios:")
    L.append("    /// secciones con su color y su brío, y los golpes de la percusión")
    L.append("    /// en ticks. Es el ESPEJO C# del JSON de la banda (el sim lo")
    L.append("    /// verifica 1:1).</summary>")
    L.append("    public static class PartituraSellado")
    L.append("    {")
    L.append(f"        /// <summary>Los ticks por pulso ({rej['bpm']} BPM → {beat_ticks} t).</summary>")
    L.append(f"        public const int TickPorPulso = {beat_ticks};")
    L.append(f"        /// <summary>Los ticks del compás (4/4 → {rej['compas_ticks']} t).</summary>")
    L.append(f"        public const int TicksPorCompas = {rej['compas_ticks']};")
    L.append(f"        /// <summary>La vuelta entera de la pista ({rej['dur_ticks']} t = {rej['dur_s']} s).</summary>")
    L.append(f"        public const int TicksVuelta = {dur_ticks};")
    L.append("")
    L.append("        /// <summary>Las secciones de la banda (el orden ES el índice).</summary>")
    L.append("        public enum Seccion : byte")
    L.append("        {")
    L.append("            Ninguna = 0,   // sin música (o sin reloj)")
    claves = []
    for i, s in enumerate(secs):
        c = s["clave"].title()
        # v6.191: la sección «silencio» (la 5) NO puede llamarse igual que el 0
        if c == "Silencio":
            c = "SilencioFinal"
        claves.append(c)
        L.append(f"            {c} = {i + 1},   // {s['nombre']} · {s['tick0']}–{s['tick1']} t")
    L.append("        }")
    L.append("")
    # ── las tablas por sección ──
    L.append("        // ── LOS LÍMITES (en ticks, sobre la vuelta) ──")
    L.append("        public static readonly int[] SeccionDesde = { -1,")
    L.append("            " + ", ".join(str(s["tick0"]) for s in secs) + " };")
    L.append("        public static readonly int[] SeccionHasta = { -1,")
    L.append("            " + ", ".join(str(s["tick1"]) for s in secs) + " };")
    L.append("        // ── LOS COLORES (la sección pinta el cine del dios) ──")
    L.append("        public static readonly Color[] SeccionColor = { Color.White,")
    L.append("            " + ", ".join(f"new Color({s['color'][0]}, {s['color'][1]}, {s['color'][2]})" for s in secs) + " };")
    L.append("        // ── EL BRÍO (0 = quieta · 1 = clímax: mueve la frecuencia de los")
    L.append("        //    ataques y el ánimo del vuelo) ──")
    L.append("        public static readonly float[] SeccionBrio = { 0f,")
    L.append("            " + ", ".join(f"{s['animo']:.2f}f" for s in secs) + " };")
    L.append("")
    # ── los golpes de percusión, comprimidos: (tick, banco) ──
    perc = [g for g in golpes if g["bus"] == "bat"]
    perc.sort(key=lambda g: g["tick"])
    L.append(f"        /// <summary>Los {len(perc)} golpes de la percusión (tick → la")
    L.append("        /// sección/impacto que el dios acentúa). Banco «bat».</summary>")
    L.append("        public static readonly int[] GolpeTick = new int[]")
    L.append("        {")
    fila = []
    for g in perc:
        fila.append(str(g["tick"]))
        if len(fila) == 12:
            L.append("            " + ", ".join(fila) + ",")
            fila = []
    if fila:
        L.append("            " + ", ".join(fila) + ("," if len(fila) else ""))
    L.append("        };")
    L.append("")
    L.append("        /// <summary>La sección que suena en el tick t de la vuelta")
    L.append("        /// (mod TicksVuelta). Ninguna (0) si el reloj no arrancó.</summary>")
    L.append("        public static Seccion SeccionEn(int t)")
    L.append("        {")
    L.append("            int u = ((t % TicksVuelta) + TicksVuelta) % TicksVuelta;")
    L.append("            for (int i = 1; i < SeccionDesde.Length; i++)")
    L.append("            {")
    L.append("                if (u >= SeccionDesde[i] && u < SeccionHasta[i])")
    L.append("                    return (Seccion)i;")
    L.append("            }")
    L.append("            return Seccion.Ninguna;")
    L.append("        }")
    L.append("")
    L.append("        /// <summary>El brío de la sección que suena (0 si silencio).</summary>")
    L.append("        public static float BrioEn(int t)")
    L.append("        {")
    L.append("            int i = (int)SeccionEn(t);")
    L.append("            return i <= 0 ? 0f : SeccionBrio[i];")
    L.append("        }")
    L.append("")
    L.append("        /// <summary>El color de la sección que suena.</summary>")
    L.append("        public static Color ColorEn(int t)")
    L.append("        {")
    L.append("            int i = (int)SeccionEn(t);")
    L.append("            return i <= 0 ? Color.White : SeccionColor[i];")
    L.append("        }")
    L.append("")
    L.append("        /// <summary>¿El tick t ES un golpe de la percusión? (búsqueda")
    L.append("        /// lineal por ventana: los golpes están ordenados).</summary>")
    L.append("        public static bool EsGolpe(int t, int ventana = 3)")
    L.append("        {")
    L.append("            int u = ((t % TicksVuelta) + TicksVuelta) % TicksVuelta;")
    L.append("            for (int i = 0; i < GolpeTick.Length; i++)")
    L.append("            {")
    L.append("                int g = GolpeTick[i];")
    L.append("                if (g > u + ventana) return false;")
    L.append("                if (u >= g - ventana && u <= g + ventana) return true;")
    L.append("            }")
    L.append("            return false;")
    L.append("        }")
    L.append("")
    L.append("        /// <summary>El PRÓXIMO golpe en o después del tick t (para")
    L.append("        /// cuantizar un impacto al golpe más cercano).</summary>")
    L.append("        public static int ProximoGolpe(int t)")
    L.append("        {")
    L.append("            int u = ((t % TicksVuelta) + TicksVuelta) % TicksVuelta;")
    L.append("            foreach (int g in GolpeTick)")
    L.append("                if (g >= u) return g;")
    L.append("            return GolpeTick.Length > 0 ? GolpeTick[0] + TicksVuelta : u;")
    L.append("        }")
    L.append("    }")
    L.append("}")

    with open(CS_OUT, "w", encoding="utf-8") as f:
        f.write("\n".join(L) + "\n")
    print(f"escrito {CS_OUT}")
    print(f"secciones: {len(secs)} · golpes percusión: {len(perc)} · pulso: {beat_ticks} t")
    # verificación de ida
    with open(CS_OUT, encoding="utf-8") as f:
        cs = f.read()
    import re
    assert f"TickPorPulso = {beat_ticks};" in cs
    n_nums = len(re.findall(r"\d+", "[" + cs.split("GolpeTick = new int[]")[1].split("};")[0] + "]"))
    print(f"números en GolpeTick: {n_nums} (esperados {len(perc)})")
    return 0 if n_nums == len(perc) else 1


if __name__ == "__main__":
    sys.exit(main())
