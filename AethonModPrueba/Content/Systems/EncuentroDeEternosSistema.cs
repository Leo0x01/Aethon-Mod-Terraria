using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AethonModPrueba.Content.Systems
{
    /// <summary>
    /// ENCUENTRODEETERNOSSISTEMA — v6.244 — DOS ETERNOS SE CRUZAN.
    ///
    /// La letra del usuario (v6.244): «ten en cuenta que en multijugador
    /// cada jugador tiene su propio avance independiente con su grimorio y
    /// estos nunca deben estar relacionados entre sí, mecánicamente; lo que
    /// sí puede pasar es que, como forma de inmersión, dos Eternos al estar
    /// cerca por primera vez tengan un pequeño diálogo en el chat normal de
    /// Terraria donde intercambien su avance con el jugador, cosas como el
    /// número de jefes que han matado, qué nivel tienen y cuántos han
    /// devorado, entre otras curiosidades».
    ///
    /// Qué es cada cosa aquí:
    ///  · «Eterno» = quien lleva un Grimorio Eterno en el inventario.
    ///  · «cerca» = a 40 tiles o menos el uno del otro.
    ///  · «por primera vez» = una vez por PAREJA de nombres en ESTE mundo
    ///    (la lista viaja en el guardado del mundo; en otro mundo vuelven a
    ///    saludarse).
    ///  · Quién mira: solo el SERVIDOR (en un jugador no hay dos Eternos, y
    ///    en los clientes no corre). El servidor es la autoridad de las
    ///    cuentas que recita cada Eterno: la crónica del Testigo, el festín
    ///    de las Fauces, la caza y el nivel del libro se pagan en SU copia de
    ///    cada jugador, y de ahí salen las cifras.
    /// NADA de esto cambia el avance de nadie: son líneas de chat. Los dos
    /// grimorios no se tocan, no se sincronizan ni se prestan nada.
    /// </summary>
    public class EncuentroDeEternosSistema : ModSystem
    {
        /// <summary>La distancia de «estar cerca», en tiles.</summary>
        public const float DistanciaTiles = 40f;

        /// <summary>Cada cuántos ticks mira el servidor (medio segundo).</summary>
        private const int CadaTicks = 30;

        /// <summary>Tope de parejas recordadas por mundo; al pasarlo se
        /// suelta la más vieja (la lista no crece para siempre).</summary>
        public const int TopeParejas = 500;

        private static readonly Color TintaSaludo = new Color(186, 128, 255);
        private static readonly Color TintaVoz = new Color(170, 110, 230);

        private readonly List<string> _saludados = new List<string>();
        private int _reloj;

        /// <summary>¿Cuántos Grimorios Eternos lleva este jugador en el
        /// inventario (las 58 ranuras)? 0 = no es un Eterno.</summary>
        public static int LlevaUnEterno(Player p)
        {
            if (p == null || !p.active || p.inventory == null) return 0;
            int libro = ModContent.ItemType<Content.Weapons.GrimorioEterno>();
            int cuantos = 0;
            for (int i = 0; i < 58 && i < p.inventory.Length; i++)
            {
                Item ranura = p.inventory[i];
                if (ranura != null && !ranura.IsAir && ranura.type == libro) cuantos++;
            }
            return cuantos;
        }

        /// <summary>La llave de una pareja: los dos nombres en orden fijo,
        /// para que «A con B» y «B con A» sean el mismo saludo.</summary>
        private static string Clave(string a, string b)
        {
            return string.CompareOrdinal(a, b) <= 0 ? a + "|" + b : b + "|" + a;
        }

        /// <summary>¿Estos dos Eternos ya se saludaron en este mundo?</summary>
        public static bool SeSaludaron(string nombreA, string nombreB)
        {
            var sistema = ModContent.GetInstance<EncuentroDeEternosSistema>();
            return sistema != null && sistema._saludados.Contains(Clave(nombreA, nombreB));
        }

        /// <summary>Anota el saludo de una pareja (una sola vez).</summary>
        public static void RegistrarSaludo(string nombreA, string nombreB)
        {
            var sistema = ModContent.GetInstance<EncuentroDeEternosSistema>();
            if (sistema == null) return;
            string clave = Clave(nombreA, nombreB);
            if (sistema._saludados.Contains(clave)) return;
            sistema._saludados.Add(clave);
            while (sistema._saludados.Count > TopeParejas) sistema._saludados.RemoveAt(0);
        }

        /// <summary>Cuántas parejas ha saludado ya este mundo.</summary>
        public static int ParejasSaludadas()
        {
            var sistema = ModContent.GetInstance<EncuentroDeEternosSistema>();
            return sistema != null ? sistema._saludados.Count : 0;
        }

        /// <summary>Las cuentas que cada Eterno recita de SU portador: los
        /// argumentos de la línea principal (nombre, jefes en la crónica,
        /// nivel de DESPERTAR del grimorio, recuerdos devorados). Se leen de
        /// la copia del jugador en quien las calcula — el servidor en el
        /// juego, la sonda en el banco de pruebas.</summary>
        public static object[] ArgumentosDeLaLinea(Player p)
        {
            var fragmentos = p.GetModPlayer<Players.JugadorDeFragmentos>();
            int cronica = fragmentos != null && fragmentos.CronicaJefes != null ? fragmentos.CronicaJefes.Count : 0;
            int nivel = 0;
            try { nivel = DespertarGrimorio.NivelDe(p); }   // el nivel vive EN EL LIBRO de este portador
            catch (Exception exRegistro) { RegistroSistema.Fallo("EncuentroDeEternos.Nivel", exRegistro); }
            int devorados = fragmentos != null && fragmentos.JefesDevorados != null ? fragmentos.JefesDevorados.Count : 0;
            return new object[] { p.name, cronica, nivel, devorados };
        }

        /// <summary>Las curiosidades: puertas de caza pagadas, derribos del
        /// dios sellado y hambre actual del libro (0-100).</summary>
        public static object[] ArgumentosDeLaCuriosidad(Player p)
        {
            var caza = p.GetModPlayer<Players.JugadorCazaJefes>();
            int puertas = caza != null && caza.PuertasPagas != null ? caza.PuertasPagas.Count : 0;
            int sellado = caza != null ? caza.VecesAethonSellado : 0;
            var fragmentos = p.GetModPlayer<Players.JugadorDeFragmentos>();
            int hambre = 0;
            try { hambre = fragmentos != null ? fragmentos.PorcientoHambreDelLibro() : 0; }
            catch (Exception exRegistro) { RegistroSistema.Fallo("EncuentroDeEternos.Hambre", exRegistro); }
            return new object[] { p.name, puertas, sellado, Math.Max(0, Math.Min(100, hambre)) };
        }

        /// <summary>El diálogo completo, ya con palabras (lo usa el banco de
        /// pruebas; el juego manda las CLAVES por red y cada cliente las
        /// traduce a su idioma): saludo, línea y curiosidad del primer
        /// Eterno, línea y curiosidad del segundo.</summary>
        public static string[] ComponerDialogo(Player a, Player b)
        {
            return new string[]
            {
                Language.GetTextValue("Mods.AethonModPrueba.EncuentroEterno.Saludo", a.name, b.name),
                Language.GetTextValue("Mods.AethonModPrueba.EncuentroEterno.Linea", ArgumentosDeLaLinea(a)),
                Language.GetTextValue("Mods.AethonModPrueba.EncuentroEterno.Curiosidad", ArgumentosDeLaCuriosidad(a)),
                Language.GetTextValue("Mods.AethonModPrueba.EncuentroEterno.Linea", ArgumentosDeLaLinea(b)),
                Language.GetTextValue("Mods.AethonModPrueba.EncuentroEterno.Curiosidad", ArgumentosDeLaCuriosidad(b)),
            };
        }

        /// <summary>El servidor, cada medio segundo: recorre las parejas de
        /// Eternos vivos y cercanos que aún no se saludaron y suelta su
        /// diálogo en el chat de todos.</summary>
        public override void PostUpdateWorld()
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return;
                if (++_reloj < CadaTicks) return;
                _reloj = 0;
                float alcance2 = DistanciaTiles * 16f * DistanciaTiles * 16f;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player a = Main.player[i];
                    if (a == null || !a.active || a.dead || LlevaUnEterno(a) == 0) continue;
                    for (int j = i + 1; j < Main.maxPlayers; j++)
                    {
                        Player b = Main.player[j];
                        if (b == null || !b.active || b.dead || LlevaUnEterno(b) == 0) continue;
                        if (Vector2.DistanceSquared(a.Center, b.Center) > alcance2) continue;
                        if (SeSaludaron(a.name, b.name)) continue;
                        RegistrarSaludo(a.name, b.name);
                        EcoRed.AnunciarMundo("Mods.AethonModPrueba.EncuentroEterno.Saludo", TintaSaludo, a.name, b.name);
                        EcoRed.AnunciarMundo("Mods.AethonModPrueba.EncuentroEterno.Linea", TintaVoz, ArgumentosDeLaLinea(a));
                        EcoRed.AnunciarMundo("Mods.AethonModPrueba.EncuentroEterno.Curiosidad", TintaVoz, ArgumentosDeLaCuriosidad(a));
                        EcoRed.AnunciarMundo("Mods.AethonModPrueba.EncuentroEterno.Linea", TintaVoz, ArgumentosDeLaLinea(b));
                        EcoRed.AnunciarMundo("Mods.AethonModPrueba.EncuentroEterno.Curiosidad", TintaVoz, ArgumentosDeLaCuriosidad(b));
                    }
                }
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("EncuentroDeEternos", exRegistro); }
        }

        // ── LA PERSISTENCIA (el guardado del MUNDO, no el del jugador:
        //    «ya se saludaron» es un hecho de este mundo, no un avance) ──
        public override void SaveWorldData(TagCompound tag)
        {
            try
            {
                if (_saludados.Count > 0)
                    tag["eternosSaludados"] = new List<string>(_saludados);
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("EncuentroDeEternos.Guardar", exRegistro); }
        }

        public override void LoadWorldData(TagCompound tag)
        {
            try
            {
                _saludados.Clear();
                foreach (string pareja in tag.GetList<string>("eternosSaludados"))
                {
                    if (string.IsNullOrEmpty(pareja) || _saludados.Contains(pareja)) continue;
                    _saludados.Add(pareja);
                    if (_saludados.Count >= TopeParejas) break;
                }
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("EncuentroDeEternos.Cargar", exRegistro); }
        }

        public override void ClearWorld()
        {
            _saludados.Clear();
            _reloj = 0;
        }
    }
}
