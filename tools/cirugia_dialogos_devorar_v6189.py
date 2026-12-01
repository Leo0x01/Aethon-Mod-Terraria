#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
cirugia_dialogos_devorar_v6189.py — TAREA T2 + T6 (v6.189).
Aplica TODAS las cirugías de una vez (C# y los 3 .hjson). Valida CADA ancla
antes de escribir nada (si un ancla no es único, aborta sin tocar disco) y
relee cada archivo justo antes de escribirlo (otros agentes editan a la vez).
Los textos viven en textos_voz_v6189.py y textos_t6_v6189.py.

  python3 tools/cirugia_dialogos_devorar_v6189.py           (aplica)
  python3 tools/cirugia_dialogos_devorar_v6189.py --check    (sólo valida)
"""
import json
import pathlib
import re
import sys

AQUI = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI))
from textos_voz_v6189 import VOZ, GUARDIAN_FLOTANTE, GUARDIAN_NIVEL  # noqa: E402
from textos_t6_v6189 import INQUIETUD, LORE  # noqa: E402

RAIZ = AQUI.parent / "AethonMod"
IDIOMAS = ["es-MX", "es-ES", "en-US"]
CHECK = "--check" in sys.argv


class Ancla(Exception):
    pass


def reemplazar(texto, viejo, nuevo, ruta):
    n = texto.count(viejo)
    if n != 1:
        raise Ancla(f"ancla {n}x (se esperaba 1) en {ruta}: {viejo[:70]!r}")
    return texto.replace(viejo, nuevo)


def insertar_tras(texto, patron, lineas, ruta):
    hallados = list(re.finditer(patron, texto, flags=re.M))
    if len(hallados) != 1:
        raise Ancla(f"patrón {len(hallados)}x (se esperaba 1) en {ruta}: {patron}")
    fin = hallados[0].end()
    return texto[:fin] + "\n" + "\n".join(lineas) + texto[fin:]


def q(texto):
    """Valor hjson seguro: cadena JSON entre comillas dobles (con \" y \\
    escapados). Es el formato que el hjson de la casa YA usa (78 valores en
    HEAD) — el '''texto''' de UNA línea no existía en la casa y no se pudo
    verificar contra el HjsonSharp de tML, así que no se estrena aquí."""
    return json.dumps(texto, ensure_ascii=False)


# =====================================================================
#  C# — T2: LA VOZ DEL GUARDIÁN FLOTA (EcoLib), NUNCA EL CHAT
# =====================================================================
LETRA_T2 = ("la letra del dueño: «cuando devoré al guardian de la mazmorra su\n"
            "                //     dialogo se escribio en el chat, eso esta mal, el dialogo\n"
            "                //     se debe escribir como el resto de dialogos, flotando en\n"
            "                //     pantalla, todos los dialogos del momento en el que el\n"
            "                //     grimorio del eterno devora a un jefe se deben escribi de\n"
            "                //     igual forma por algo existe la libreria ecolib».")


def cirugia_fauces(t):
    viejo = (
        "                // === LA VOZ DEL GRIMORIO («solo lo devorará una sola\n"
        "                //     vez ya que con eso es suficiente») ===\n"
        "                var color = new Color(196, 138, 255);\n"
        "                if (Main.netMode == NetmodeID.Server)\n"
        "                    EcoRed.AnunciarAlPortador(p, \"Mods.AethonMod.Armas.GuardianDetenido\", color);\n"
        "                else if (p.whoAmI == Main.myPlayer)\n"
        "                    Main.NewText(Language.GetTextValue(\"Mods.AethonMod.Armas.GuardianDetenido\"), color);\n")
    nuevo = (
        "                // === LA VOZ DEL GRIMORIO («solo lo devorará una sola\n"
        "                //     vez ya que con eso es suficiente») ===\n"
        "                // v6.189 — FLOTANDO, NUNCA EN EL CHAT (" + LETRA_T2 + "\n"
        "                //     LA CAUSA RAÍZ: esta rama era la ÚNICA del festín que\n"
        "                //     hablaba por el CHAT de vanilla (AnunciarAlPortador es\n"
        "                //     ChatHelper = chat; Main.NewText = chat) — y encima la\n"
        "                //     voz del guardián caía al fallback «Desconocido» porque\n"
        "                //     la tabla de EcoSistema no tenía su tipo. AHORA: la frase\n"
        "                //     del grimorio viaja por EcoRed.HablarAlPortador (EcoLib:\n"
        "                //     la voz que habla con la MENTE del portador, con\n"
        "                //     prioridad sobre la cola); el aviso de sistema del nivel\n"
        "                //     regalado queda aparte, en el chat — no es diálogo.\n"
        "                var color = new Color(196, 138, 255);\n"
        "                EcoRed.HablarAlPortador(p, \"Mods.AethonMod.Armas.GuardianDetenido\",\n"
        "                    color, rugido: true, escala: 0.62f, prioridad: true);\n"
        "                EcoRed.AnunciarAlPortador(p, \"Mods.AethonMod.Armas.GuardianNivel\", color);\n")
    return reemplazar(t, viejo, nuevo, "FaucesGlobalNPC.cs")


def cirugia_ecosistema(t):
    ruta = "EcoSistema.cs"
    # 1) LA VOZ DE LOS JEFES DEVORABLES QUE NO LA TENÍAN (R51: un jefe, una voz)
    t = reemplazar(
        t,
        "            if (type == NPCID.MoonLordCore) return \"MoonLord\";\n",
        "            if (type == NPCID.MoonLordCore) return \"MoonLord\";\n"
        "            // v6.189 — LOS JEFES DEVORABLES SIN VOZ PROPIA (la letra:\n"
        "            //     «todos los dialogos del momento en el que el grimorio del\n"
        "            //     eterno devora a un jefe se deben escribi de igual forma»):\n"
        "            //     FaucesGlobalNPC.EsJefe devora TODO lo que es jefe — y el\n"
        "            //     Guardián de la Mazmorra, el platillo marciano, el barco\n"
        "            //     pirata, Betsy, las torres lunares y el dios de las\n"
        "            //     antorchas caían al fallback genérico. Cada uno con SU voz.\n"
        "            if (type == NPCID.DungeonGuardian) return \"DungeonGuardian\";\n"
        "            if (type == NPCID.MartianSaucer || type == NPCID.MartianSaucerCore) return \"MartianSaucer\";\n"
        "            if (type == NPCID.PirateShip) return \"FlyingDutchman\";\n"
        "            if (type == NPCID.DD2Betsy) return \"Betsy\";\n"
        "            if (type == NPCID.LunarTowerSolar || type == NPCID.LunarTowerVortex ||\n"
        "                type == NPCID.LunarTowerNebula || type == NPCID.LunarTowerStardust) return \"LunarTower\";\n"
        "            if (type == NPCID.TorchGod) return \"TorchGod\";\n", ruta)
    t = reemplazar(
        t,
        "                    type == ModContent.NPCType<Content.NPCs.AethonBossFusionado>()) return \"Aethon\";\n",
        "                    type == ModContent.NPCType<Content.NPCs.AethonBossFusionado>() ||\n"
        "                    type == ModContent.NPCType<Content.NPCs.AethonSellado>()) return \"Aethon\";\n", ruta)
    # 2) EL COLOR de cada voz nueva
    t = reemplazar(
        t,
        "            if (type == NPCID.MoonLordCore) return new Color(200, 140, 255);  // luz lunar\n",
        "            if (type == NPCID.MoonLordCore) return new Color(200, 140, 255);  // luz lunar\n"
        "            if (type == NPCID.DungeonGuardian) return new Color(255, 70, 70);    // el golpe letal\n"
        "            if (type == NPCID.MartianSaucer || type == NPCID.MartianSaucerCore)\n"
        "                return new Color(120, 255, 140);                               // rayo marciano\n"
        "            if (type == NPCID.PirateShip) return new Color(230, 180, 110);   // madera pirata\n"
        "            if (type == NPCID.DD2Betsy) return new Color(255, 150, 120);      // fuego de dragón\n"
        "            if (type == NPCID.LunarTowerSolar || type == NPCID.LunarTowerVortex ||\n"
        "                type == NPCID.LunarTowerNebula || type == NPCID.LunarTowerStardust)\n"
        "                return new Color(180, 200, 255);                               // polvo de estrellas\n"
        "            if (type == NPCID.TorchGod) return new Color(255, 180, 60);      // lumbre de antorcha\n", ruta)
    t = reemplazar(
        t,
        "                    type == ModContent.NPCType<Content.NPCs.AethonBossFusionado>())\n"
        "                    return new Color(196, 150, 255);",
        "                    type == ModContent.NPCType<Content.NPCs.AethonBossFusionado>() ||\n"
        "                    type == ModContent.NPCType<Content.NPCs.AethonSellado>())\n"
        "                    return new Color(196, 150, 255);", ruta)
    # 3) LA VOZ TAMBIÉN PARA LO QUE EL JUEGO CUENTA COMO JEFE (torres, dios de
    #    las antorchas: boss=false pero ShouldBeCountedAsBoss — EsJefe los devora)
    t = reemplazar(
        t,
        "                    !(npc.boss || Globals.OleadaNPC.JefeVerdadero(npc))) return;\n",
        "                    !(npc.boss || Globals.OleadaNPC.JefeVerdadero(npc) ||\n"
        "                      NPCID.Sets.ShouldBeCountedAsBoss[npc.type])) return;   // v6.189: torres, dios de las antorchas\n", ruta)
    return t


# =====================================================================
#  C# — T6: EL CRONISTA ENTREGA LA PIEZA DEL 120 + EL LIBRO LA MUESTRA
# =====================================================================
def cirugia_cronista(t):
    ruta = "ElCronista.cs"
    t = reemplazar(
        t,
        "            110,    // [18] El Borrador Infinito\n        };\n",
        "            110,    // [18] El Borrador Infinito\n"
        "            // v6.189 — LA PIEZA DEL 120 (la letra del dueño: «al llegar al\n"
        "            //     despertar 120, se debe revelar una nueva pieza de lore,\n"
        "            //     esta pieza de lore se la da el cronista al jugador y habla\n"
        "            //     de como el jugador ya no se siente como un humano, es algo\n"
        "            //     mas, algo diferente a un humano, algo que provoca\n"
        "            //     inquietud a los vivos»): la ÚLTIMA puerta abre la ÚLTIMA\n"
        "            //     sección — y es el Cronista quien la DA (GetChat, una vez).\n"
        "            120,    // [19] Lo otro que lleva tu nombre\n        };\n", ruta)
    t = reemplazar(
        t,
        "                if (despertar >= 120)\n"
        "                    return Language.GetTextValue(\"Mods.AethonMod.Cronista.ChatUltimaPuerta\");\n",
        "                if (despertar >= 120)\n"
        "                {\n"
        "                    // v6.189 — LA ENTREGA (la letra: «esta pieza de lore se la da\n"
        "                    //     el cronista al jugador»): al llegar al 120 la PRIMERA\n"
        "                    //     charla con el Cronista ES la pieza — él la cuenta, la\n"
        "                    //     abre en el libro para siempre (el bit 18, el mismo sello\n"
        "                    //     del botón LORE) y después vuelve su línea de siempre.\n"
        "                    //     Sin repeticiones: una entrega por portador.\n"
        "                    try\n"
        "                    {\n"
        "                        var sp120 = Main.LocalPlayer.GetModPlayer\n"
        "                            <global::AethonMod.Content.Players.ShardPlayer>();\n"
        "                        if (sp120 != null && (sp120.LoreDesbloqueado & (1 << 18)) == 0)\n"
        "                        {\n"
        "                            sp120.LoreDesbloqueado |= 1 << 18;\n"
        "                            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item24, NPC.Center);\n"
        "                            return Language.GetTextValue(\"Mods.AethonMod.Cronista.LoreHabla19\");\n"
        "                        }\n"
        "                    }\n"
        "                    catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo(\"ElCronista\", exRegistro); }\n"
        "                    return Language.GetTextValue(\"Mods.AethonMod.Cronista.ChatUltimaPuerta\");\n"
        "                }\n", ruta)
    return t


def cirugia_libro(t):
    viejo = "// [18] El Borrador Infinito\n"
    nuevo = ("// [18] El Borrador Infinito\n"
             "                        // v6.189 — LA PIEZA DEL DESPERTAR 120 (la letra: «se debe\n"
             "                        //     revelar una nueva pieza de lore […] el jugador ya no\n"
             "                        //     se siente como un humano, es algo mas […] algo que\n"
             "                        //     provoca inquietud a los vivos»): la da el Cronista\n"
             "                        //     (UmbralesLore[19] = 120, bit 18) — 3 párrafos.\n"
             "                        new[] { \"LoreSecVI\", \"LoreEpigrafe5\", \"LoreVI_P1\", \"LoreVI_P2\", \"LoreVI_P3\" },   // [19] Lo otro que lleva tu nombre\n")
    return reemplazar(t, viejo, nuevo, "LibroDelEternoUI.cs")


def cirugia_chismes(t):
    viejo = "            // === 1. EL RECLAMO GARANTIZADO: si ESTE vecino acaba de ser\n"
    nuevo = (
        "            // v6.189 — LA INQUIETUD DEL PUEBLO (la letra del dueño: «algo que\n"
        "            //     provoca inquietud a los vivos y con esto los NPC del pueblo\n"
        "            //     deben tener un nuevo dialogo para el jugador que se activa\n"
        "            //     despues del Despertar 120»): con el 120 alcanzado, el vecino\n"
        "            //     HABLA DE TI antes que de tu mascota o de su pleito — y esa\n"
        "            //     línea la pone PuebloInquietudNPC (el mismo mapa, la misma\n"
        "            //     puerta). Aquí solo se CEDA el turno: así el orden de carga de\n"
        "            //     los GlobalNPC no decide quién habla.\n"
        "            if (PuebloInquietudNPC.Aplica(npc))\n"
        "                return;\n"
        "\n" + viejo)
    return reemplazar(t, viejo, nuevo, "PuebloChismesNPC.cs")


NUEVO_INQUIETUD = '''using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonMod.Content.Globals
{
    /// <summary>
    /// PuebloInquietudNPC — v6.189 — LA INQUIETUD DEL PUEBLO AL DESPERTAR 120.
    ///
    /// EL ESPÍRITU (la letra del dueño): «al llegar al despertar 120, se debe
    /// revelar una nueva pieza de lore, esta pieza de lore se la da el cronista
    /// al jugador y habla de como el jugador ya no se siente como un humano, es
    /// algo mas, algo diferente a un humano, algo que provoca inquietud a los
    /// vivos y con esto los NPC del pueblo deben tener un nuevo dialogo para el
    /// jugador que se activa despues del Despertar 120, que sean varios
    /// dialogos».
    ///
    /// LA MECÁNICA: cuando el portador local llegÓ al 120, cada vecino del mapa
    /// dice UNA de SUS líneas de inquietud (Pueblo.Inquietud.&lt;clave&gt;1..n en el
    /// hjson) en vez de su línea vanilla. Miedo respetuoso, desconfianza,
    /// ternura triste, asombro: nadie dice la palabra «monstruo», y todos
    /// bajan la voz. La elección es DETERMINISTA POR VECINO (su propio mapa, su
    /// propio pool) y VARIADA (con varias líneas, la que dijo la última vez no
    /// repite). El Grimorio Dormido y el Cronista no están en el mapa: sus
    /// repertorios son suyos.
    /// </summary>
    public class PuebloInquietudNPC : GlobalNPC
    {
        // === EL MAPA: npc.type → la clave del vecino en el hjson. Los nombres
        //     son los del NPCID de este tML (DD2Bartender = el Tabernero). ===
        private static readonly Dictionary<int, string> _claves = new()
        {
            { NPCID.Guide, "Guide" },
            { NPCID.Nurse, "Nurse" },
            { NPCID.Merchant, "Merchant" },
            { NPCID.ArmsDealer, "ArmsDealer" },
            { NPCID.Dryad, "Dryad" },
            { NPCID.GoblinTinkerer, "Goblin" },
            { NPCID.Mechanic, "Mechanic" },
            { NPCID.Cyborg, "Cyborg" },
            { NPCID.DD2Bartender, "Tavernkeep" },
            { NPCID.Princess, "Princess" },
        };

        // === CUÁNTAS LÍNEAS TIENE CADA VECINO (el sim de claves comprueba que
        //     las N existan en los 3 idiomas — tools/sim_dialogos_devorar_v6189.py) ===
        private const int LineasPorVecino = 2;

        // === LA ÚLTIMA LÍNEA DICHA POR CADA VECINO (anti-repetición: con dos
        //     líneas, la que salió la vez pasada no vuelve). ===
        private static readonly Dictionary<int, int> _ultima = new();

        /// <summary>LA PUERTA: ¿este vecino habla de inquietud AHORA? Solo con
        /// el Despertar 120 alcanzado (DespertarGrimorio.NivelDe — la Manifestación)
        /// y solo si el vecino tiene pool propio.</summary>
        public static bool Aplica(NPC npc)
        {
            if (npc == null || !npc.active || !npc.townNPC) return false;
            if (!_claves.ContainsKey(npc.type)) return false;
            try
            {
                return Systems.DespertarGrimorio.NivelDe(Main.LocalPlayer) >=
                    Systems.DespertarGrimorio.NivelManifestacion;
            }
            catch (System.Exception exRegistro) { Systems.RegistroSistema.Fallo("PuebloInquietudNPC", exRegistro); }
            return false;
        }

        public override void GetChat(NPC npc, ref string chat)
        {
            if (!Aplica(npc)) return;
            try
            {
                string clave = _claves[npc.type];
                // Determinista por vecino (SU pool) y variado (sin repetir la última)
                int indice = Main.rand.Next(LineasPorVecino);
                if (LineasPorVecino > 1 && _ultima.TryGetValue(npc.type, out int previa) && previa == indice)
                    indice = (indice + 1) % LineasPorVecino;
                _ultima[npc.type] = indice;
                string texto = Language.GetTextValue("Mods.AethonMod.Pueblo.Inquietud." + clave + (indice + 1));
                if (string.IsNullOrEmpty(texto) || texto.StartsWith("Mods.AethonMod")) return;   // clave ausente: que hable vanilla
                chat = texto;
            }
            catch (System.Exception exRegistro) { Systems.RegistroSistema.Fallo("PuebloInquietudNPC", exRegistro); }
        }
    }
}
'''

# =====================================================================
#  hjson — inserciones por ancla (misma clave en los 3 idiomas, R7)
# =====================================================================
COMENTARIO_VOZ = (
    "\t\t// v6.189 — LAS VOCES DE LOS JEFES DEVORABLES QUE NO LA TENÍAN (la letra:\n"
    "\t\t//     «todos los dialogos del momento en el que el grimorio del eterno\n"
    "\t\t//     devora a un jefe se deben escribi de igual forma»): EcoLib flotante,\n"
    "\t\t//     nunca el chat. Simétrico en es-MX / es-ES / en-US.\n")


def cirugia_hjson(texto, idioma):
    ruta = f"{idioma}_Mods.AethonMod.hjson"
    # 1) Eco.VozJefe.* — tras Desconocido3
    lineas = [COMENTARIO_VOZ.rstrip("\n")]
    for jefe, variantes in VOZ.items():
        for n in range(3):
            lineas.append(f"\t\t{jefe}{n + 1}: {q(variantes[idioma][n])}")
    texto = insertar_tras(texto, r"^[ \t]*Desconocido3:.*$", lineas, ruta)
    # 2) Armas.GuardianDetenido — la frase FLOTA; el aviso del nivel, aparte
    m = list(re.finditer(r"^([ \t]*)GuardianDetenido:.*$", texto, flags=re.M))
    if len(m) != 1:
        raise Ancla(f"GuardianDetenido {len(m)}x en {ruta}")
    sangria = m[0].group(1)
    nuevo = (f"{sangria}// v6.189 — LA VOZ DEL GRIMORIO AL DETENER AL GUARDIÁN FLOTA (EcoLib), NUNCA EL CHAT\n"
             f"{sangria}//     (la letra: «cuando devoré al guardian de la mazmorra su dialogo se escribio en el chat,\n"
             f"{sangria}//     eso esta mal, el dialogo se debe escribir como el resto de dialogos, flotando en pantalla»).\n"
             f"{sangria}//     GuardianDetenido = la frase del grimorio (flotante); GuardianNivel = aviso de sistema (chat).\n"
             f"{sangria}GuardianDetenido: {q(GUARDIAN_FLOTANTE[idioma])}\n"
             f"{sangria}GuardianNivel: {q(GUARDIAN_NIVEL[idioma])}\n")
    texto = texto[:m[0].start()] + nuevo + texto[m[0].end():]
    # 3) Cronista.LoreHabla19 — tras LoreHabla18
    texto = insertar_tras(
        texto, r"^[ \t]*LoreHabla18:.*$",
        ["\t// v6.189 — LA PIEZA DEL 120: el Cronista la DA en su primera charla tras la puerta (ElCronista.GetChat)",
         f"\tLoreHabla19: {q(LORE['LoreHabla19'][idioma])}"], ruta)
    # 4) El libro: la sección [19] — tras el último párrafo del Canon (mismo bloque)
    texto = insertar_tras(
        texto, r"^([ \t]*)LoreV_Larespuestafinal:.*$",
        ["\t// v6.189 — LA SECCIÓN [19] DEL COMPENDIO (UmbralesLore[19] = 120, sello del Cronista): la letra del dueño —",
         "\t//     «el jugador ya no se siente como un humano, es algo mas, algo diferente a un humano, algo que",
         "\t//     provoca inquietud a los vivos». Título · epígrafe (lo que se ve sellado) · TRES párrafos.",
         f"\tLoreSecVI: {q(LORE['LoreSecVI'][idioma])}",
         f"\tLoreEpigrafe5: {q(LORE['LoreEpigrafe5'][idioma])}",
         f"\tLoreVI_P1: {q(LORE['LoreVI_P1'][idioma])}",
         f"\tLoreVI_P2: {q(LORE['LoreVI_P2'][idioma])}",
         f"\tLoreVI_P3: {q(LORE['LoreVI_P3'][idioma])}"], ruta)
    # 5) Pueblo.Inquietud.* — sub-bloque nuevo dentro de Pueblo
    m = list(re.finditer(r"^([ \t]*)Pueblo: \{[ \t]*$", texto, flags=re.M))
    if len(m) != 1:
        raise Ancla(f"«Pueblo: {{» {len(m)}x en {ruta}")
    s1 = m[0].group(1) + "\t"
    s2 = s1 + "\t"
    lineas = [
        f"{s1}// v6.189 — LA INQUIETUD DEL PUEBLO AL DESPERTAR 120 (PuebloInquietudNPC). La letra del dueño:",
        f"{s1}//     «el jugador ya no se siente como un humano, es algo mas, algo diferente a un humano, algo que",
        f"{s1}//     provoca inquietud a los vivos y con esto los NPC del pueblo deben tener un nuevo dialogo para",
        f"{s1}//     el jugador que se activa despues del Despertar 120, que sean varios dialogos». Miedo",
        f"{s1}//     respetuoso, desconfianza, ternura triste y asombro: nadie dice «monstruo»; todos bajan la voz.",
        f"{s1}Inquietud: {{",
    ]
    for vecino, variantes in INQUIETUD.items():
        for n, texto_linea in enumerate(variantes[idioma]):
            lineas.append(f"{s2}{vecino}{n + 1}: {q(texto_linea)}")
    lineas.append(f"{s1}}}")
    texto = texto[:m[0].end()] + "\n" + "\n".join(lineas) + texto[m[0].end():]
    return texto


def main():
    pendientes = []   # (ruta, texto_nuevo)
    for ruta_relativa, cirujano in [
        ("Content/Globals/FaucesGlobalNPC.cs", cirugia_fauces),
        ("Content/Systems/EcoSistema.cs", cirugia_ecosistema),
        ("Content/NPCs/ElCronista.cs", cirugia_cronista),
        ("Content/UI/LibroDelEternoUI.cs", cirugia_libro),
        ("Content/Globals/PuebloChismesNPC.cs", cirugia_chismes),
    ]:
        ruta = RAIZ / ruta_relativa
        pendientes.append((ruta, cirujano(ruta.read_text(encoding="utf-8"))))
    for idioma in IDIOMAS:
        ruta = RAIZ / "Localization" / f"{idioma}_Mods.AethonMod.hjson"
        pendientes.append((ruta, cirugia_hjson(ruta.read_text(encoding="utf-8"), idioma)))
    pendientes.append((RAIZ / "Content/Globals/PuebloInquietudNPC.cs", NUEVO_INQUIETUD))

    if CHECK:
        for ruta, _ in pendientes:
            print(f"[cirugía] OK anclas: {ruta.relative_to(RAIZ)}")
        print("[cirugía] --check: todos los anclas válidos; nada escrito")
        return
    for ruta, texto in pendientes:
        ruta.write_text(texto, encoding="utf-8")
        print(f"[cirugía] escrito: {ruta.relative_to(RAIZ)}")
    print(f"[cirugía] LISTA: {len(pendientes)} archivos")


if __name__ == "__main__":
    try:
        main()
    except Ancla as a:
        print(f"[cirugía] ABORTA sin tocar disco — {a}")
        sys.exit(1)
