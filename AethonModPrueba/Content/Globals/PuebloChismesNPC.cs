using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonModPrueba.Content.Buffs;
using AethonModPrueba.Content.Projectiles.Cosmetic;
using AethonModPrueba.Content.Weapons;

namespace AethonModPrueba.Content.Globals
{
    /// <summary>
    /// PuebloChismesNPC — v6.50.117 — LOS CHISMES DEL PUEBLO.
    ///
    /// EL ESPÍRITU (la letra del usuario): «MUCHOS diálogos únicos y
    /// divertidos para cada NPC». Cuando el jugador pasea por el
    /// pueblo con la MASCOTA puesta (el Aethon Menor y su gemelo), los
    /// vecinos comentan sus TRAVESURAS con gracia — «ayer vi los
    /// pequeños ojos de tu mascota mirándome a través de mi ventana».
    /// Cuando carga el GRIMORIO, los vecinos sueltan comentarios
    /// OSCUROS, de terror, PERTURBADORES: susurros, páginas que se
    /// voltean solas, cosas que se movieron de noche, SOMBRAS con
    /// ojos... al pueblo LE TIENE MIEDO al libro, y ya no lo disimula.
    ///
    /// Además, EL RECLAMO GARANTIZADO: el mini grimorio registra
    /// cada golpe de sus travesuras en ParejaCerebro.TicksMolestado
    /// (npcIndex → tick del último mordisco). El vecino molestado le
    /// reclama al jugador en su próxima charla, con cara de pocos
    /// amigos — UNA vez por pleito, sin repetir.
    /// </summary>
    public class PuebloChismesNPC : GlobalNPC
    {
        // === EL MAPA DEL PUEBLO: npc.type → la clave del vecino en el
        //     hjson (Pueblo.Chismes.<clave>.<Mascota|Grimorio><1-4> y
        //     Pueblo.Reclamos.<clave>). Los 25 vecinos vanilla con
        //     nombre y oficio; el town NPC que no esté en el mapa
        //     (otros mods) habla del pool «Genericos». Todos los
        //     nombres verificados contra el NPCID de este tML 2026.08
        //     (el Tavernkeep es DD2Bartender, la Zoólogo BestiaryGirl).
        private static readonly Dictionary<int, string> _claves = new()
        {
            { NPCID.Guide, "Guide" },
            { NPCID.Merchant, "Merchant" },
            { NPCID.Nurse, "Nurse" },
            { NPCID.ArmsDealer, "ArmsDealer" },
            { NPCID.Dryad, "Dryad" },
            { NPCID.Demolitionist, "Demolitionist" },
            { NPCID.Clothier, "Clothier" },
            { NPCID.GoblinTinkerer, "Goblin" },
            { NPCID.Wizard, "Wizard" },
            { NPCID.Mechanic, "Mechanic" },
            { NPCID.SantaClaus, "Santa" },
            { NPCID.Truffle, "Truffle" },
            { NPCID.Steampunker, "Steampunker" },
            { NPCID.DyeTrader, "DyeTrader" },
            { NPCID.PartyGirl, "PartyGirl" },
            { NPCID.Cyborg, "Cyborg" },
            { NPCID.Painter, "Painter" },
            { NPCID.WitchDoctor, "WitchDoctor" },
            { NPCID.Pirate, "Pirate" },
            { NPCID.Stylist, "Stylist" },
            { NPCID.Angler, "Angler" },
            { NPCID.DD2Bartender, "Tavernkeep" },
            { NPCID.Golfer, "Golfer" },
            { NPCID.BestiaryGirl, "Zoologist" },
            { NPCID.Princess, "Princess" },
        };

        // === LOS PLEITOS YA COBRADOS: vecinos que YA reclamaron su
        //     mordisco (un reclamo por pleito — el vecino molesto no
        //     repite la queja toda la noche). El perdón llega solo:
        //     si pasan 3600 ticks sin un solo golpe nuevo, el pueblo
        //     olvida y la próxima ronda de travesuras vuelve a tener
        //     derecho a reclamo.
        private static readonly HashSet<int> _reclamados = new();

        // === v6.50.129 — ¿LLEVA UN ARMA CORROMPIDA? (para la disculpa
        //     del duende: la estadística de la bruma viaja con el item). ===
        private static bool LlevaArmaCorrompida(Player p)
        {
            try
            {
                for (int i = 0; i < p.inventory.Length; i++)
                {
                    Item it = p.inventory[i];
                    if (it == null || it.IsAir) continue;
                    var sello = it.GetGlobalItem<global::AethonModPrueba.Content.Globals.CorruptoGlobalItem>();
                    if (sello != null && sello.Corrompido) return true;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("PuebloChismesNPC", exRegistro); }
            return false;
        }

        // ================================================================
        //  v6.51.10 — LA BURLA DEL ETERNO (la letra del usuario: «el
        //  grimorio del eterno se burla de ello en ese momento y lo
        //  menosprecia jajajaja»): cuando el duende chapucero se
        //  aterroriza ante el libro (hablarle con él en la mano — su
        //  GetChat — o intentar REFORJARLO — AlmaEternoGlobalItem
        //  .CanReforge), el ETERNO responde AHORA MISMO: su risa en el
        //  chat del portador (violeta, la voz de siempre) + el trago de
        //  tinta + los polvos morados sobre el libro. Con valla de 5 s:
        //  una burla por momento (el libro es cruel, no repetitivo).
        // ================================================================
        private static ulong _ultimaBurla = 0;

        public static void LaBurlaDelEterno()
        {
            try
            {
                if (Main.gameMenu || Main.netMode == NetmodeID.Server || Main.dedServ) return;
                if (Main.GameUpdateCount - _ultimaBurla < 300ul) return;   // 5 s de teatro
                _ultimaBurla = Main.GameUpdateCount;

                string burla = Language.GetTextValue(
                    "Mods.AethonModPrueba.Duende.Burla" + Main.rand.Next(1, 4));
                Main.NewText(burla, new Color(178, 110, 236));

                var p = Main.LocalPlayer;
                if (p != null && p.active)
                {
                    Terraria.Audio.SoundEngine.PlaySound(
                        SoundID.Item113.WithPitchOffset(-0.55f), p.Center);
                    for (int k = 0; k < 10; k++)
                    {
                        Dust d = Dust.NewDustPerfect(
                            p.Center + new Vector2(Main.rand.NextFloat(-14f, 14f),
                                Main.rand.NextFloat(-18f, 4f)),
                            DustID.Shadowflame,
                            new Vector2(Main.rand.NextFloat(-1f, 1f),
                                Main.rand.NextFloat(-2f, 0.2f)), 150,
                            new Color(140, 60, 210), 0.9f);
                        d.noGravity = true;
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("PuebloChismesNPC", exRegistro); }
        }

        public override void GetChat(NPC npc, ref string chat)
        {
            // Solo los vecinos del pueblo chismean aquí
            if (!npc.townNPC)
                return;

            // === v6.51.3 — LA INTIMIDAD DEL DORMIDO (la letra del playtest:
            //     «los dialogos del grimorio dormido deben ser unicos y
            //     deben estar separados de los dialogos de los NPC, ya que
            //     vi un dialogo de un NPC en el grimorio dormido»): el
            //     Grimorio Dormido ES townNPC (la ventana de diálogo de
            //     vanilla lo exige) — y este GlobalNPC le robaba SU línea
            //     exclusiva del sueño (Caida.Dormido1..8) para ponerle un
            //     CHISME O UN RECLAMO DEL PUEBLO. La cura: los vecinos de
            //     vanilla chismean; los libros del mod NUNCA (su repertorio
            //     es SUYO — GetChat del ModNPC manda). ===
            if (npc.type == ModContent.NPCType<global::AethonModPrueba.Content.NPCs.GrimorioDormido>())
                return;

            // === v6.51.10 — EL DUENDE Y EL ETERNO (la letra del
            //     usuario: «El Duende Chapucero no puede reforjar el
            //     grimorio, cuando intentas darselo el debe tener un
            //     dialogo en donde se asusta y no quiere ni tocarlo, le
            //     da miedo a un nivel indescriptible y el grimorio del
            //     eterno se burla de ello en ese momento y lo
            //     menosprecia jajajaja»): hablarle con EL LIBRO EN LA
            //     MANO es intentar dárselo — el duende se ASUSTA (no
            //     quiere NI tocarlo) y el Eterno SE BURLA en el acto
            //     (LaBurlaDelEterno). Esto es ANTES que todo lo demás
            //     del duende: el pánico manda sobre los chismes y sobre
            //     la disculpa de las armas corrompidas. ===
            if (npc.type == NPCID.GoblinTinkerer && Main.LocalPlayer != null &&
                Main.LocalPlayer.active)
            {
                var manoEterno = Main.LocalPlayer.HeldItem;
                if (manoEterno != null && !manoEterno.IsAir && manoEterno.type ==
                    ModContent.ItemType<GrimorioEterno>())
                {
                    chat = Language.GetTextValue(
                        "Mods.AethonModPrueba.Duende.Miedo" + Main.rand.Next(1, 5));
                    LaBurlaDelEterno();
                    return;
                }
            }

            // === v6.50.129 — EL DUENDE Y LA CORRUPCIÓN (la letra: «y el
            //     duende debe decir algo como esta arma esta corrompida
            //     no puedo hacer nada con ella»): si el jugador que habla
            //     lleva un ARMA CORROMPIDA (la estadística de la bruma del
            //     cráter — sin prefijo y con el yunque cerrado), el duende
            //     chapucero lo PRIMERO que suelta es la disculpa: no hay
            //     reforge que valga contra lo que cayó en LA CAÍDA.
            if (npc.type == NPCID.GoblinTinkerer && Main.LocalPlayer != null &&
                Main.LocalPlayer.active && LlevaArmaCorrompida(Main.LocalPlayer))
            {
                chat = Language.GetTextValue("Mods.AethonModPrueba.Duende.ArmaCorrompida");
                return;
            }

            // v6.189 — LA INQUIETUD DEL PUEBLO (la letra del dueño: «algo que
            //     provoca inquietud a los vivos y con esto los NPC del pueblo
            //     deben tener un nuevo dialogo para el jugador que se activa
            //     despues del Despertar 120»): con el 120 alcanzado, el vecino
            //     HABLA DE TI antes que de tu mascota o de su pleito — y esa
            //     línea la pone PuebloInquietudNPC (el mismo mapa, la misma
            //     puerta). Aquí solo se CEDA el turno: así el orden de carga de
            //     los GlobalNPC no decide quién habla.
            if (PuebloInquietudNPC.Aplica(npc))
                return;

            // === 1. EL RECLAMO GARANTIZADO: si ESTE vecino acaba de ser
            //     molestado por el mini grimorio (menos de 5400 ticks =
            //     minuto y medio de rencor), le suelta su reclamo al
            //     jugador. _reclamados.Add devuelve true solo la PRIMERA vez
            //     de este pleito — después, el vecino se guarda la queja.
            //     (Antes de mirar nada: la limpieza del perdón.)
            LimpiarReclamosSiHayPerdon();
            if (ParejaCerebro.TicksMolestado.TryGetValue(npc.whoAmI, out int tickGolpe))
            {
                long edad = (long)Main.GameUpdateCount - tickGolpe;
                if (edad >= 0L && edad < 5400L && _reclamados.Add(npc.whoAmI))
                {
                    chat = Language.GetTextValue($"Mods.AethonModPrueba.Pueblo.Reclamos.{ClaveNPC(npc)}");
                    return;
                }
            }

            // === 2. LOS CHISMES: si el jugador lleva la mascota de luz,
            //     el Grimorio Menor o el grimorio eterno, 45% de que el
            //     vecino suelte un chisme en vez de su línea vanilla.
            //     De la CRÍA DE LUZ: travesuras con gracia. Del GRIMORIO
            //     MENOR (v6.50.127 — la letra: los diálogos sobre el
            //     Grimorio Menor se refieren SIEMPRE al Grimorio Menor y
            //     SOLO se activan cuando se usa como mascota): su propio
            //     repertorio, con su nombre puesto. Del ETERNO (el libro
            //     grande): terror puro. Con varios puestos: la moneda al
            //     aire entre los temas disponibles.
            bool luz = TieneMascotaLuz();
            bool menor = TieneGrimorioMenor();
            bool eterno = TieneGrimorio();
            if (!luz && !menor && !eterno)
                return;
            if (Main.rand.Next(100) >= 45)
                return;

            string[] temas = luz
                ? (menor ? (eterno ? new[] { "Mascota", "GrimorioMenor", "Grimorio" }
                                   : new[] { "Mascota", "GrimorioMenor" })
                         : (eterno ? new[] { "Mascota", "Grimorio" }
                                   : new[] { "Mascota" }))
                : (menor ? (eterno ? new[] { "GrimorioMenor", "Grimorio" }
                                   : new[] { "GrimorioMenor" })
                         : new[] { "Grimorio" });
            string prefijo = temas[Main.rand.Next(temas.Length)];
            chat = Language.GetTextValue($"Mods.AethonModPrueba.Pueblo.Chismes.{ClaveNPC(npc)}.{prefijo}{Main.rand.Next(1, 5)}");
        }

        /// <summary>La clave de chismes del vecino — o «Genericos» si
        /// no tiene bloque propio en el hjson (otros mods, el viejo
        /// del cementerio, quien sea).</summary>
        private static string ClaveNPC(NPC npc)
        {
            return _claves.TryGetValue(npc.type, out string clave) ? clave : "Genericos";
        }

        /// <summary>¿El jugador local lleva puesta la CRÍA DE LUZ (el
        /// Aethon Menor, la pareja luz+oscuridad)? Sus chismes son los
        /// del prefijo «Mascota» (la lucecita del pueblo).</summary>
        private static bool TieneMascotaLuz()
        {
            return Main.LocalPlayer.HasBuff(ModContent.BuffType<EstadoAethonMenor>());
        }

        /// <summary>v6.50.127 — ¿El jugador local lleva puesto el GRIMORIO
        /// MENOR como mascota? La letra: sus diálogos SOLO se activan
        /// cuando el mini libro está siendo usado de mascota — y siempre
        /// hablan de ÉL (prefijo «GrimorioMenor»), jamás de la cría de
        /// luz ni del grande.</summary>
        private static bool TieneGrimorioMenor()
        {
            return Main.LocalPlayer.HasBuff(ModContent.BuffType<EstadoGrimorioMenor>());
        }

        /// <summary>¿El jugador local carga el GRIMORIO? Con que esté
        /// en cualquier slot 0..58 del inventario basta — llevarlo
        /// ENCIMA asusta al pueblo igual que blandirlo.</summary>
        private static bool TieneGrimorio()
        {
            int eterno = ModContent.ItemType<GrimorioEterno>();
            Item[] inv = Main.LocalPlayer.inventory;
            for (int i = 0; i < 59 && i < inv.Length; i++)
            {
                Item slot = inv[i];
                if (slot != null && slot.type == eterno)
                    return true;
            }
            return false;
        }

        /// <summary>PostUpdate del mundo entero no existe para un
        /// GlobalNPC de charla — la limpieza del perdón se hace aquí,
        /// perezosa y barata: si llevamos 3600 ticks (un minuto) sin
        /// un solo golpe nuevo de la pareja, se borran TODOS los
        /// pleitos cobrados. La mascota se portó bien un rato largo:
        /// el pueblo olvida.</summary>
        private static void LimpiarReclamosSiHayPerdon()
        {
            if (_reclamados.Count == 0)
                return;
            uint golpeMasReciente = 0u;
            foreach (int t in ParejaCerebro.TicksMolestado.Values)
            {
                if ((uint)t > golpeMasReciente)
                    golpeMasReciente = (uint)t;
            }
            if (golpeMasReciente == 0u || (long)Main.GameUpdateCount - golpeMasReciente >= 3600L)
                _reclamados.Clear();
        }
    }
}
