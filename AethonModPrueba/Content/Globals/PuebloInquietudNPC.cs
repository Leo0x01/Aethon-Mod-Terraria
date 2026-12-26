using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Globals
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
                string texto = Language.GetTextValue("Mods.AethonModPrueba.Pueblo.Inquietud." + clave + (indice + 1));
                if (string.IsNullOrEmpty(texto) || texto.StartsWith("Mods.AethonModPrueba")) return;   // clave ausente: que hable vanilla
                chat = texto;
            }
            catch (System.Exception exRegistro) { Systems.RegistroSistema.Fallo("PuebloInquietudNPC", exRegistro); }
        }
    }
}
