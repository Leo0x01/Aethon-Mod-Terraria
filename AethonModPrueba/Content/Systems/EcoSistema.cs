using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Systems
{
    /// <summary>
    /// EcoSistema — EL ANFITRIÓN DE ECOLIB: registra la capa de interfaz
    /// de las voces (justo después de "Vanilla: Death Text", la zona del
    /// texto dramático de vanilla), actualiza la cola cada frame de UI y
    /// conoce LA TABLA DE JEFES: qué voz y qué COLOR tiene cada derrota.
    ///
    /// Los TEXTOS viven en el hjson (Eco.VozJefe.*): nada de diálogos
    /// hardcodeados — la casa localiza.
    /// El FORMATO (una línea personal por jefe, con su color propio) es
    /// el clásico de los mods de mensajes de estado: la voz del GRIMORIO
    /// devora la esencia del jefe caído y lo dice a pantalla completa.
    ///
    /// DISPARO: GlobalNPCDeExperiencia.OnKill → AnunciarJefeMuerto, para el
    /// PORTADOR que cobró la kill (v6.49: en SP habla directo; en MP el
    /// servidor empaqueta la clave y SOLO el cliente del portador la
    /// oye — EcoRed, el paquete de nivel 2). Una derrota, UNA voz: las
    /// partes en cascada no hablan (SistemaDeNivelDeFragmentos.EsParteDeJefe) y
    /// Los Gemelos (dos cuerpos, un jefe) hablan cuando cae el ÚLTIMO.
    /// </summary>
    public class EcoSistema : ModSystem
    {
        public override void UpdateUI(GameTime gameTime)
        {
            // Solo cliente: las voces viven en la pantalla del que mató.
            if (Main.gameMenu || Main.dedServ) return;
            LibreriaDeEcos.Update();
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int idx = layers.FindIndex(l => l.Name == "Vanilla: Death Text");
            if (idx != -1)
            {
                layers.Insert(idx + 1, new LegacyGameInterfaceLayer(
                    "AethonModPrueba: Voces del Grimorio",
                    () => { LibreriaDeEcos.Dibujar(Main.spriteBatch); return true; },
                    InterfaceScaleType.UI));
            }
        }

        public override void OnWorldUnload()
        {
            LibreriaDeEcos.Reiniciar();
            _ultimaClave = null;
            _tickUltimaClave = -10000;
        }

        public override void Unload()
        {
            LibreriaDeEcos.Reiniciar();
            _ultimaClave = null;
            _tickUltimaClave = -10000;
        }

        // ================================================================
        //  LA TABLA DE JEFES — derrota → (clave hjson, color de la voz)
        // ================================================================

        /// <summary>Anti-duplicado: la última clave hablada y cuándo.</summary>
        private static string _ultimaClave = null;
        private static long _tickUltimaClave = -10000;

        /// <summary>
        /// Anuncia la derrota de un jefe con la voz del Grimorio. Llamado
        /// desde GlobalNPCDeExperiencia.OnKill.
        /// v6.50 — EL DISEÑO MP DEL USUARIO, tal cual: "todos con sus
        /// grimorios, uno mata al Rey Gelatina — el mensaje se activa
        /// para TODOS… cada jugador verá su respectivo diálogo de su
        /// propio grimorio". La derrota es DEL MUNDO (el evento dispara
        /// para todos los portadores con libro visible), pero la VOZ es
        /// privada: EcoRed lleva a cada portador SU variante (elegida por
        /// la autoridad con reparto sin repetición — dos portadores en
        /// la misma kill oyen líneas DISTINTAS de sus propios libros, y
        /// nadie oye el libro del otro). La XP sigue siendo del que
        /// mató (la cocina de GlobalNPCDeExperiencia); la voz, del mundo.
        /// Una derrota, UNA voz por portador: las partes en cascada no
        /// hablan (SistemaDeNivelDeFragmentos.EsParteDeJefe) y Los Gemelos (dos
        /// cuerpos, un jefe) hablan cuando cae el ÚLTIMO.
        /// </summary>
        public static void AnunciarJefeMuerto(NPC npc, Player portador)
        {
            try
            {
                // v6.50.116 — EL SELLO VERDADERO: el jefe de oleada muere
                //     AISLADO de vanilla (boss=false, type=0 — la letra:
                //     «separados de los logros de sus versiones
                //     originales») pero LA VOZ es del grimorio — el
                //     festín derrotó a UN JEFE y el libro lo dice con
                //     SU especie y SU color verdaderos.
                if (npc == null ||
                    !(npc.boss || Globals.OleadaNPC.JefeVerdadero(npc) ||
                      NPCID.Sets.ShouldBeCountedAsBoss[npc.type])) return;   // v6.189: torres, dios de las antorchas
                // v6.124 — LA VOZ DEL JEFE NO CRUZA LA PUERTA (la letra:
                // «el grimorio tendra un nuevo set de dialogos solo dentro
                // del mundo interior, esto hara que los dialogos
                // anteriores no se activen y solo se activen los nuevos
                // dialogos exclusivos del mundo interior»): DENTRO, la
                // voz del festín NO se activa — habla SOLO el set
                // exclusivo del interior (Eco.Interior1..8).
                if (SubmundoGrimorio.VozInteriorDe(portador))
                {
                    for (int i = 0; i < Main.player.Length; i++)
                    {
                        Player dentro = Main.player[i];
                        if (dentro == null || !dentro.active) continue;
                        if (!TieneLibroVisible(dentro)) continue;
                        SubmundoGrimorio.HablarInterior(dentro);
                    }
                    return;
                }
                // v6.50.3 — LA DERROTA COMPLETA (un helper, dos consumidores):
                // la VOZ (aquí) y LA CRÓNICA del Testigo (GlobalNPCDeExperiencia) aplican
                // LAS MISMAS reglas — una derrota, una voz y UNA página. Antes
                // la crónica se fiaba solo de npc.boss: los SEGMENTOS con
                // boss=true (El Devorador: 80 cuerpos; el Señor de la Luna:
                // cabeza/manos; el Muro: el ojo; Golem: las cabezas) escribían
                // PÁGINAS FANTASMA por cada parte y disparaban un paquete
                // MsgCronica por cada segmento muerto.
                if (!EsDerrotaCompleta(npc)) return;

                string clave = ClaveDeVoz(Globals.OleadaNPC.TipoVerdadero(npc));

                // Anti-duplicado: si ambos gemelos caen en el MISMO tick,
                // OnKill dispara dos veces y los dos ven "no queda gemelo"
                // — la misma clave no repite dentro de 300 ticks.
                if (clave == _ultimaClave && Main.GameUpdateCount - _tickUltimaClave < 300)
                    return;
                _ultimaClave = clave;
                _tickUltimaClave = Main.GameUpdateCount;

                // v6.50 — LA CLAVE BASE con TRES VARIANTES por jefe (la
                // promesa del usuario: "deberían de haber varios diálogos
                // para cada jefe"). El fallback de la clave rota se
                // resuelve aquí, en la autoridad.
                string claveBase = "Mods.AethonModPrueba.Eco.VozJefe." + clave;
                string prueba = Language.GetTextValue(claveBase + "1");
                if (string.IsNullOrEmpty(prueba) || prueba.StartsWith("Mods.AethonModPrueba"))
                    claveBase = "Mods.AethonModPrueba.Eco.VozJefe.Desconocido";

                Color tinte = ColorDeVoz(Globals.OleadaNPC.TipoVerdadero(npc));

                // v6.50 — TODOS LOS PORTADORES CON LIBRO VISIBLE oyen a SU
                // propio libro: la variante la reparte la AUTORIDAD
                // (ElegirClave dentro de HablarVarianteAlPortador — dos
                // portadores en la misma kill oyen líneas distintas) y
                // EcoRed la entrega SOLO al destinatario (doble puerta).
                // En SP: el portador local (el único que hay).
                for (int i = 0; i < Main.player.Length; i++)
                {
                    Player oyente = Main.player[i];
                    if (oyente == null || !oyente.active) continue;
                    if (!TieneLibroVisible(oyente)) continue;
                    EcoRed.HablarVarianteAlPortador(oyente, claveBase, 3, tinte);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoSistema", exRegistro); }
        }

        /// <summary>
        /// v6.50.3 — ¿Es ESTA muerte la DERROTA COMPLETA del jefe? Las reglas
        /// que la voz ya aplicaba, ahora también para la CRÓNICA del Testigo
        /// (la llama GlobalNPCDeExperiencia antes de marcar página):
        /// · Los Gemelos son UN jefe con dos cuerpos: cuenta al caer el
        ///   ÚLTIMO (y solo el último escribe su página — ambos comparten la
        ///   clave "Twins" en ClaveDeVoz: una derrota, una página).
        /// · Partes en cascada (SistemaDeNivelDeFragmentos.EsParteDeJefe): NUNCA son
        ///   derrota — la cabeza y las manos del SEÑOR DE LA LUNA son
        ///   boss=true en vanilla y morían como fases ANTES del núcleo
        ///   (3 páginas fantasma + 3 paquetes por derrota, verificado al
        ///   IL); el cuerpo/cola del Devorador, el ojo del Muro y las
        ///   cabezas de Golem tienen boss=false (cubiertos igual por el
        ///   guard por si un mod externo los marca).
        /// </summary>
        public static bool EsDerrotaCompleta(NPC npc)
        {
            if (npc == null || !npc.active) return false;
            // Los Gemelos: solo cuando cae el último.
            if (npc.type == NPCID.Retinazer || npc.type == NPCID.Spazmatism)
            {
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC otro = Main.npc[i];
                    if (otro != null && otro.active && otro.whoAmI != npc.whoAmI &&
                        (otro.type == NPCID.Retinazer || otro.type == NPCID.Spazmatism))
                        return false; // aún vive un gemelo
                }
                return true;
            }
            // Partes en cascada (segmentos, ojos, manos, cabezas): no cuentan.
            return !SistemaDeNivelDeFragmentos.EsParteDeJefe(npc);
        }

        /// <summary>
        /// v6.50 — ¿Este jugador carga un Grimorio visible (barra rápida,
        /// slots 0–9)? El que OYE la voz del jefe caído es el libro que
        /// está A MANO — guardado en la hucha o el cofre, el libro duerme
        /// y la derrota pasa de largo para él.
        /// </summary>
        public static bool TieneLibroVisible(Player p)
        {
            try
            {
                if (p == null || !p.active) return false;
                int tipoLibro = ModContent.ItemType<Content.Weapons.GrimorioEterno>();
                for (int i = 0; i < 10; i++)
                {
                    Item inv = p.inventory[i];
                    if (inv != null && !inv.IsAir && inv.type == tipoLibro)
                        return true;
                }
                return false;
            }
            catch { return false; }
        }

        /// <summary>
        /// v6.48 — EL SABOR DEL BIOMA: la primer línea del hambre sabe a
        /// DÓNDE está el libro — cada bioma tiene SUS propias muestras de
        /// "carne de jungla", "sal del infierno"… (3 por bioma, repartidas
        /// por ElegirClave sin repetir). v6.49: devuelve LA CLAVE COMPLETA
        /// (para EcoRed — la autoridad reparte, el portador resuelve).
        /// El color y la escala los pone el llamador. Devuelve "" si algo
        /// falla (el llamador calla).
        /// </summary>
        public static string ClaveSusurroDelBioma(Player p)
        {
            try
            {
                if (p == null || !p.active) return "";
                string pool;
                if (p.ZoneUnderworldHeight) pool = "Infierno";
                else if (p.ZoneDungeon) pool = "Mazmorra";
                else if (p.ZoneCorrupt) pool = "Corrupcion";
                else if (p.ZoneCrimson) pool = "Carmesi";
                else if (p.ZoneSnow) pool = "Nieve";
                else if (p.ZoneJungle) pool = "Jungla";
                else if (p.ZoneDesert) pool = "Desierto";
                else if (p.ZoneBeach) pool = "Playa";
                else if (p.ZoneHallow) pool = "Sagrado";
                else if (p.ZoneRockLayerHeight || p.ZoneDirtLayerHeight) pool = "Subsuelo";
                else if (p.ZoneSkyHeight) pool = "Cielo";
                else pool = "Superficie";
                return LibreriaDeEcos.ElegirClave("Mods.AethonModPrueba.Eco.Bioma." + pool, 3);
            }
            catch { return ""; }
        }

        /// <summary>La clave hjson de la voz de cada derrota (pública:
        /// la crónica de JugadorDeFragmentos reutiliza la MISMA tabla — un
        /// narrador, un hecho).</summary>
        public static string ClaveDeVoz(int type)
        {
            if (type == NPCID.KingSlime) return "KingSlime";
            if (type == NPCID.EyeofCthulhu) return "EyeofCthulhu";
            if (type == NPCID.Deerclops) return "Deerclops";
            if (type == NPCID.EaterofWorldsHead) return "EaterofWorlds";
            if (type == NPCID.BrainofCthulhu) return "BrainofCthulhu";
            if (type == NPCID.QueenBee) return "QueenBee";
            if (type == NPCID.SkeletronHead) return "Skeletron";
            if (type == NPCID.WallofFlesh) return "WallofFlesh";
            if (type == NPCID.QueenSlimeBoss) return "QueenSlime";
            if (type == NPCID.Retinazer || type == NPCID.Spazmatism) return "Twins";
            if (type == NPCID.TheDestroyer) return "Destroyer";
            if (type == NPCID.SkeletronPrime) return "SkeletronPrime";
            if (type == NPCID.Plantera) return "Plantera";
            if (type == NPCID.Golem) return "Golem";
            if (type == NPCID.DukeFishron) return "DukeFishron";
            if (type == NPCID.HallowBoss) return "EmpressOfLight";
            if (type == NPCID.CultistBoss) return "LunaticCultist";
            if (type == NPCID.MoonLordCore) return "MoonLord";
            // v6.189 — LOS JEFES DEVORABLES SIN VOZ PROPIA (la letra:
            //     «todos los dialogos del momento en el que el grimorio del
            //     eterno devora a un jefe se deben escribi de igual forma»):
            //     FaucesGlobalNPC.EsJefe devora TODO lo que es jefe — y el
            //     Guardián de la Mazmorra, el platillo marciano, el barco
            //     pirata, Betsy, las torres lunares y el dios de las
            //     antorchas caían al fallback genérico. Cada uno con SU voz.
            if (type == NPCID.DungeonGuardian) return "DungeonGuardian";
            if (type == NPCID.MartianSaucer || type == NPCID.MartianSaucerCore) return "MartianSaucer";
            if (type == NPCID.PirateShip) return "FlyingDutchman";
            if (type == NPCID.DD2Betsy) return "Betsy";
            if (type == NPCID.LunarTowerSolar || type == NPCID.LunarTowerVortex ||
                type == NPCID.LunarTowerNebula || type == NPCID.LunarTowerStardust) return "LunarTower";
            if (type == NPCID.TorchGod) return "TorchGod";
            // v6.47 — EL JEFE DEL MOD (v6.50.61 — LA PURGA: solo queda
            // Aethon, el grimorio mismo — la prueba superada).
            try
            {
                // v6.50.117 — la voz habla por CUALQUIERA de los tres:
                // son el mismo recuerdo (la luz, su mitad oscura, el completo).
                if (type == ModContent.NPCType<Content.NPCs.AethonRecuerdo>() ||
                    type == ModContent.NPCType<Content.NPCs.AethonRecuerdoOscuro>() ||
                    type == ModContent.NPCType<Content.NPCs.AethonRecuerdoCompleto>() ||
                    type == ModContent.NPCType<Content.NPCs.AethonSellado>()) return "Aethon";
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoSistema", exRegistro); }
            return "Desconocido"; // jefes del mod desconocidos: la voz genérica
        }

        /// <summary>
        /// El color de la voz — uno por jefe, su temática. La paleta de
        /// la casa (sin azules planos de interfaz): tintes vivos sobre el
        /// fondo del juego, siempre legibles con la sombra del LibreriaDeEcos.
        /// </summary>
        private static Color ColorDeVoz(int type)
        {
            if (type == NPCID.KingSlime) return new Color(62, 219, 191);     // gelatina turquesa
            if (type == NPCID.EyeofCthulhu) return new Color(226, 64, 64);    // carmesí
            if (type == NPCID.Deerclops) return new Color(168, 220, 242);     // escarcha
            if (type == NPCID.EaterofWorldsHead) return new Color(170, 102, 235); // corruptela
            if (type == NPCID.BrainofCthulhu) return new Color(255, 102, 140);// carne carmesí
            if (type == NPCID.QueenBee) return new Color(255, 192, 55);       // miel
            if (type == NPCID.SkeletronHead) return new Color(216, 208, 180); // hueso pálido
            if (type == NPCID.WallofFlesh) return new Color(255, 120, 60);    // infierno
            if (type == NPCID.QueenSlimeBoss) return new Color(255, 140, 190);// azúcar rosa
            if (type == NPCID.Retinazer || type == NPCID.Spazmatism)
                return new Color(255, 105, 90);                              // fuego doble
            if (type == NPCID.TheDestroyer) return new Color(250, 130, 200);  // metal magenta
            if (type == NPCID.SkeletronPrime) return new Color(255, 170, 70); // óxido
            if (type == NPCID.Plantera) return new Color(110, 230, 90);       // clorofuria
            if (type == NPCID.Golem) return new Color(230, 160, 70);          // núcleo solar
            if (type == NPCID.DukeFishron) return new Color(150, 220, 255);   // sal y tormenta
            if (type == NPCID.HallowBoss) return new Color(255, 230, 120);    // destello prisma
            if (type == NPCID.CultistBoss) return new Color(100, 240, 255);   // teletransporte
            if (type == NPCID.MoonLordCore) return new Color(200, 140, 255);  // luz lunar
            if (type == NPCID.DungeonGuardian) return new Color(255, 70, 70);    // el golpe letal
            if (type == NPCID.MartianSaucer || type == NPCID.MartianSaucerCore)
                return new Color(120, 255, 140);                               // rayo marciano
            if (type == NPCID.PirateShip) return new Color(230, 180, 110);   // madera pirata
            if (type == NPCID.DD2Betsy) return new Color(255, 150, 120);      // fuego de dragón
            if (type == NPCID.LunarTowerSolar || type == NPCID.LunarTowerVortex ||
                type == NPCID.LunarTowerNebula || type == NPCID.LunarTowerStardust)
                return new Color(180, 200, 255);                               // polvo de estrellas
            if (type == NPCID.TorchGod) return new Color(255, 180, 60);      // lumbre de antorcha
            // v6.47 — el color del jefe del mod (v6.50.61 — LA PURGA:
            // solo Aethon, la luz del propio grimorio)
            try
            {
                if (type == ModContent.NPCType<Content.NPCs.AethonRecuerdo>() ||
                    type == ModContent.NPCType<Content.NPCs.AethonRecuerdoOscuro>() ||
                    type == ModContent.NPCType<Content.NPCs.AethonRecuerdoCompleto>() ||
                    type == ModContent.NPCType<Content.NPCs.AethonSellado>())
                    return new Color(196, 150, 255);   // la luz del grimorio mismo
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoSistema", exRegistro); }
            return new Color(245, 196, 81);                                   // el dorado del grimorio
        }

        /// <summary>
        /// v6.47 — LA PRIMERA 5★: la primera criatura 5 estrellas que el
        /// libro se come merece su LÍNEA propia. La llama GlobalNPCDeExperiencia al
        /// detectarla (una vez por libro). v6.49: viaja por EcoRed al
        /// portador que la comió.
        /// </summary>
        public static void SusurrarCincoEstrellas(Player portador)
        {
            try
            {
                EcoRed.HablarAlPortador(portador,
                    "Mods.AethonModPrueba.Eco.VozCincoEstrellas",
                    new Color(255, 122, 218),  // magenta raro
                    rugido: false, escala: 0.62f);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoSistema", exRegistro); }
        }
    }
}
