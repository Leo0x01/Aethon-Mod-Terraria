using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Items.Bolsas;

namespace AethonMod.Content.Players
{
    /// <summary>
    /// JugadorDePruebas — el kit de pruebas del arsenal.
    ///
    /// v6.56.1 — EL MODELO ACTUAL (la purga v6.55.0 retiró la investigación
    /// y su bolsa; v6.56.0 subió el arsenal): OnEnterWorld (SP + jugador
    /// local) entrega:
    ///
    ///   1. EL COFRE DEL ARSENAL (la Bolsa Maestra: dentro van las
    ///      VEINTICUATRO bolsas de categoría — la de las alas incluida
    ///      desde la v6.55.0; cada una con semántica de garantía: clic
    ///      derecho y solo entrega lo que falte),
    ///   2. LA BOLSA DE LAS ALAS aparte (las veintidós alas procedurales),
    ///   3. LA BOLSA DE LAS ARMAS DEFINITIVAS aparte (la escalera del rayo:
    ///      Alba/Veredicto/Juicio/Prisma/RC2 · las cuatro sentencias · y
    ///      las tres del grimorio v6.56.0: Índice/Pluma/Ojo),
    ///   4. LA LLAVE DEL DESPERTAR (EcoDelDespertar, el probador de la
    ///      progresión — va suelta) y
    ///   5. 99 DUMMIES DE PRUEBA (Target Dummy de vanilla).
    ///
    /// Histórico: v5.98 kit congelado + 40+ EnsureItem; v6.27 UNA bolsa
    /// (ArsenalBag); v6.29 una por categoría; v6.55.0 el cofre maestro.
    /// </summary>
    public class JugadorDePruebas : ModPlayer
    {
        public override void OnEnterWorld()
        {
            // ==============================================================
            //  v6.166 — LAS 9999 DE PRUEBA (la letra: «nunca le diste al
            //  jugador las 9999 esencias del eterno»): OnWorldLoad de
            //  EsenciasModSistema corría ANTES de que existiera jugador
            //  alguno — pagaba a NADIE. AQUÍ el jugador YA está en el
            //  mundo: top-up a 9999 Esencias del Eterno (cuenta lo que
            //  ya lleva y completa lo que falta). ES PRUEBA: en el mod
            //  final muere y las esencias se farmean (tasa de caída ×2
            //  tras el Muro de Carne).
            // ==============================================================
            try
            {
                int tipoEsencia = ModContent.ItemType
                    <global::AethonMod.Content.Items.Altar.ObjetoCorrupto>();
                int lleva = 0;
                for (int k = 0; k < 58; k++)
                {
                    Item it = Player.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoEsencia)
                        lleva += it.stack;
                }
                // v6.170 — EL CLICKER DEL UMBRAL MURIÓ (la letra: «el
                // arma que creaste el clicker umbral esta horrible, lo
                // puedes borrar»): la entrega de pruebas vuelve a ser
                // SOLO las esencias.

                int falta = 9999 - lleva;
                if (falta > 0)
                {
                    Player.QuickSpawnItem(Player.GetSource_FromThis(), tipoEsencia, falta);
                    if (Player.whoAmI == Main.myPlayer)
                        Main.NewText(Terraria.Localization.Language.GetTextValue(
                                "Mods.AethonMod.Esencia.PruebaEsencias"),
                            new Microsoft.Xna.Framework.Color(196, 150, 255));
                }
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("JugadorDePruebas", exRegistro); }

            // ==============================================================
            //  v6.175 — EL FARO DEL ECLIPSE, DIRECTO A LA MANO (la letra:
            //  «creaste un arma nueva, no olvides que debes darsela al
            //  jugador siempre de forma directa, ya que no pude probar
            //  esta arma»): el Faro nace en el inventario del portador
            //  en cuanto entra al mundo — SIEMPRE que no lo lleve (una
            //  por jugador; la receta de 5 maderas sigue de alternativa).
            // ==============================================================
            try
            {
                int tipoFaro = ModContent.ItemType
                    <global::AethonMod.Content.Weapons.Investigaciones.FaroDelEclipse>();
                bool llevaFaro = false;
                for (int k = 0; k < 58; k++)
                {
                    Item it = Player.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoFaro) { llevaFaro = true; break; }
                }
                if (!llevaFaro)
                {
                    Player.QuickSpawnItem(Player.GetSource_FromThis(), tipoFaro, 1);
                    if (Player.whoAmI == Main.myPlayer && !Main.dedServ)
                        Main.NewText(Terraria.Localization.Language.GetTextValue(
                                "Mods.AethonMod.Ira.FaroEntregado"),
                            new Microsoft.Xna.Framework.Color(255, 200, 120));
                }
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("JugadorDePruebas", exRegistro); }

            // ==============================================================
            //  v6.189 — EL SOL CORONADO, DIRECTO A LA MANO (R8: arma nueva →
            //  su archivo + el kit; la misma regla del Faro: «debes darsela al
            //  jugador siempre de forma directa»): nace en el inventario del
            //  portador al entrar al mundo, UNA por jugador si no lo lleva.
            // ==============================================================
            try
            {
                int tipoSol = ModContent.ItemType
                    <global::AethonMod.Content.Weapons.Cosmic.SolCoronado>();
                bool llevaSol = false;
                for (int k = 0; k < 58; k++)
                {
                    Item it = Player.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoSol) { llevaSol = true; break; }
                }
                if (!llevaSol)
                {
                    Player.QuickSpawnItem(Player.GetSource_FromThis(), tipoSol, 1);
                    if (Player.whoAmI == Main.myPlayer && !Main.dedServ)
                        Main.NewText(Terraria.Localization.Language.GetTextValue(
                                "Mods.AethonMod.Items.SolCoronado.Entregado"),
                            new Microsoft.Xna.Framework.Color(255, 200, 120));
                }
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("JugadorDePruebas", exRegistro); }

            // ==============================================================
            //  v6.189 — EL SUSPIRO DEL CRISTAL, DIRECTO A LA MANO (la letra:
            //  «crea una nueva arma simple que dispare el mismo proyectil
            //  basico que el grimorio del eterno…»): la misma regla del Faro y
            //  del Sol Coronado (R8) — nace en el inventario del portador al
            //  entrar al mundo, UNA por jugador si no lo lleva; el mismo
            //  blindaje (OnEnterWorld no envuelve el hook en try/catch).
            // ==============================================================
            try
            {
                int tipoSuspiro = ModContent.ItemType
                    <global::AethonMod.Content.Weapons.Suspiro.SuspiroDelCristal>();
                bool llevaSuspiro = false;
                for (int k = 0; k < 58; k++)
                {
                    Item it = Player.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoSuspiro) { llevaSuspiro = true; break; }
                }
                if (!llevaSuspiro)
                    Player.QuickSpawnItem(Player.GetSource_FromThis(), tipoSuspiro, 1);
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("JugadorDePruebas", exRegistro); }

            // ==============================================================
            //  v6.214 — LA FLOR DEL RECUERDO Y EL ANDAR ESTELAR, DIRECTO A
            //  LA MANO (la carta: «tambien elimina el arma sentencia del
            //  amanecer. al jugador debes darle el arma la flor del
            //  recuerdo»): LA SENTENCIA DEL AMANECER MURIÓ con esta versión
            //  y su puesto en la entrega lo toma LA FLOR DEL RECUERDO; el
            //  Andar Estelar sigue llegando como desde la v6.212. La misma
            //  regla del Faro y del Sol Coronado (R8) — nacen en el
            //  inventario del portador al entrar al mundo, UNA por
            //  jugador si no la lleva; el mismo blindaje de la casa.
            // ==============================================================
            try
            {
                int tipoFlor = ModContent.ItemType
                    <global::AethonMod.Content.Weapons.Cosmic.FlorDelRecuerdo>();
                bool llevaFlor = false;
                for (int k = 0; k < 58; k++)
                {
                    Item it = Player.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoFlor) { llevaFlor = true; break; }
                }
                if (!llevaFlor)
                {
                    Player.QuickSpawnItem(Player.GetSource_FromThis(), tipoFlor, 1);
                    if (Player.whoAmI == Main.myPlayer && !Main.dedServ)
                        Main.NewText(Terraria.Localization.Language.GetTextValue(
                                "Mods.AethonMod.Items.FlorDelRecuerdo.Entregado"),
                            new Microsoft.Xna.Framework.Color(255, 150, 196));
                }
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("JugadorDePruebas", exRegistro); }

            try
            {
                int tipoAndar = ModContent.ItemType
                    <global::AethonMod.Content.Mounts.AndarEstelar>();
                bool llevaAndar = false;
                for (int k = 0; k < 58; k++)
                {
                    Item it = Player.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoAndar) { llevaAndar = true; break; }
                }
                if (!llevaAndar)
                {
                    Player.QuickSpawnItem(Player.GetSource_FromThis(), tipoAndar, 1);
                    if (Player.whoAmI == Main.myPlayer && !Main.dedServ)
                        Main.NewText(Terraria.Localization.Language.GetTextValue(
                                "Mods.AethonMod.Items.AndarEstelar.Entregado"),
                            new Microsoft.Xna.Framework.Color(150, 200, 255));
                }
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("JugadorDePruebas", exRegistro); }

            // ==============================================================
            //  v6.221 — LA BOLSA DE LAS ARMAS DE EFECTOS, DIRECTO A LA MANO
            //  (la carta: «con lo nuevo crea nuevas armas, luego ponlas en
            //  una bolsa y dasela al jugador»): las armas de la librería
            //  viajan en SU bolsa y la bolsa nace en el inventario del
            //  portador al entrar al mundo — en cualquier modo de juego,
            //  UNA por jugador si no la lleva (la regla R8: ninguna arma
            //  nueva se queda sin llegar al jugador). El mismo blindaje de
            //  la casa que la Flor del Recuerdo y el Andar Estelar.
            //
            //  v6.222 — LA BOLSA RENOVADA (la carta: «todas las nuevas armas
            //  ponlas en la misma bolsa y dáselas al jugador»): la bolsa
            //  lleva ahora las veintiséis armas de la librería combinada.
            //  Quien ya tenía la bolsa de la v6.221 pero la guardó en un
            //  cofre recibe otra al entrar: la bolsa solo entrega lo que
            //  falte, así que nadie se queda sin las armas nuevas.
            //
            //  v6.223 — EL ARMA ÚNICA DE LA VERSIÓN VIAJA EN LA MISMA BOLSA:
            //  quien guardó la bolsa en un cofre y solo trae un arma vieja
            //  (de la v6.221 o de la v6.222) vuelve a recibirla al entrar;
            //  solo el Metrónomo Tardío en la mano cuenta como «ya trae
            //  lo nuevo» (LlevaElKit). La bolsa solo entrega lo que falte:
            //  ninguna arma llega duplicada.
            // ==============================================================
            try
            {
                int tipoEfectos = ModContent.ItemType<BolsaDeLasArmasDeEfectos>();
                if (!BolsaDeLasArmasDeEfectos.LlevaElKit(Player))
                {
                    Player.QuickSpawnItem(Player.GetSource_FromThis(), tipoEfectos, 1);
                    if (Player.whoAmI == Main.myPlayer && !Main.dedServ)
                        Main.NewText(Terraria.Localization.Language.GetTextValue(
                                "Mods.AethonMod.Items.BolsaDeLasArmasDeEfectos.Entregado"),
                            new Microsoft.Xna.Framework.Color(190, 200, 255));
                }
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("JugadorDePruebas", exRegistro); }


            // v6.50.10 — ARMADURA: PlayerLoader.OnEnterWorld NO envuelve el
            // hook en try/catch (IL-verificado contra el tML 2026.07.3.0 —
            // a diferencia de SaveData/LoadData) y este cuerpo muta el
            // INVENTARIO en cada entrada: una excepción aquí abortaría la
            // entrada al mundo. La armadura es gratis (mismo patrón que
            // SaveData/NetSend del FragmentoDeNivel).
            try
            {
            if (Main.netMode != Terraria.ID.NetmodeID.SinglePlayer) return;
            if (Player.whoAmI != Main.myPlayer) return;

            // === v6.55.0 — LA BOLSA DE LA INVESTIGACIÓN RETIRADA (la
            //     letra: «borra la bolsa de investigación con todas sus
            //     armas que ninguna sirve, deja la bolsa de definitiva y
            //     la bolsa de alas»): el kit entrega ahora —
            //       1. EL COFRE DEL ARSENAL (la Bolsa Maestra con TODAS
            //          las bolsas — incluida la Bolsa de las Alas desde
            //          esta versión),
            //       2. LA BOLSA DE LAS ALAS aparte (las quince alas
            //          procedurales — antes vivía dentro de la
            //          investigación retirada), y
            //       3. LA BOLSA DE LAS ARMAS DEFINITIVAS aparte (las cinco
            //          sentencias + EL RAYO CONCENTRADO II). ===
            int bolsas = 0;
            bolsas += Entregar(ModContent.ItemType<BolsaMaestra>());
            bolsas += Entregar(ModContent.ItemType<BolsaDeAlasPrisma>());
            // v6.54.6 — LA BOLSA DE LAS ARMAS DEFINITIVAS aparte (la
            // reforma: «El Veredicto de Aethon», las cinco sentencias
            // con sus siete capas + el rayo concentrado)
            bolsas += Entregar(ModContent.ItemType<BolsaDefinitivas>());
            // v6.85 — LA BOLSA DE LAS INVESTIGACIONES aparte (la letra de la
            // sesión: «todos los items creados con estas investigaciones
            // ponlos en una nueva bolsa y daselas al jugador» — también en
            // la entrega DIRECTA del kit, no solo dentro del cofre:
            // la lección v6.14.2 aplicada a la bolsa nueva).
            bolsas += Entregar(ModContent.ItemType<BolsaInvestigaciones>());
            // v6.104 — LA BOLSA DE LAS AURAS (la letra: «ademas todas
            // estas cosas nuevas ponlas en una nueva bolsa, esto sera
            // material de investigacion de auras»): el kit de estudio
            // de auras — el Aura de Juicio, el Estandarte y las Cinco
            // Formas — viaja también con el kit del probador.
            bolsas += Entregar(ModContent.ItemType<BolsaAuras>());
            // v6.100 — LA BOLSA DEL TALLER Y LA DE LAS TRES CASAS
            // MURIERON con sus armas (la letra: las armas creadas con
            // la herramienta — las de la bolsa del taller y las de las
            // tres casas — SE BORRAN). Sus dos favoritos (Coro y
            // Pluma) y la mascota del taller viajan ahora en la
            // ENTREGA DIRECTA del kit (JugadorDeFragmentos.EntregarSiNoTiene)
            // — la regla permanente: nada nuevo queda sin llegar al
            // jugador.

            // v6.51.0 — LA LLAVE DEL DESPERTAR sigue como entrega DIRECTA
            // (no es una bolsa — el probador de la progresión viaja suelto,
            // igual que las dummies: la letra de la reorganización habla de
            // LAS BOLSAS).
            bolsas += Entregar(ModContent.ItemType
                <global::AethonMod.Content.Items.Llamados.EcoDelDespertar>());

            // === LAS 99 DUMMIES DE PRUEBA (el campo de entrenamiento) ===
            int dummies = 0;
            if (!HasItem(ItemID.TargetDummy))
            {
                GiveItem(ItemID.TargetDummy, 99);
                dummies = 99;
            }

            // === v6.105 — LOS 30 MUÑECOS NEGROS (el banco de pruebas del
            //     grimorio: el mismo sprite del dummy de Terraria normal
            //     teñido de negro — y ESTOS SÍ reciben todos los ataques
            //     del grimorio; los dummies normales vuelven a comportarse
            //     como en el juego base) ===
            int tipoNegro = ModContent.ItemType
                <global::AethonMod.Content.Items.Llamados.MunecoNegro>();
            if (!HasItem(tipoNegro))
                GiveItem(tipoNegro, 30);

            if (bolsas > 0 && Player.whoAmI == Main.myPlayer)
            {
                // v6.50.2 — FIX (strings hardcodeados → hjson, regla de la
                // casa): los avisos del kit de pruebas viajan por clave.
                Terraria.Main.NewText(
                    Terraria.Localization.Language.GetTextValue("Mods.AethonMod.JugadorDePruebas.Bolsas"),
                    new Microsoft.Xna.Framework.Color(230, 196, 255));
                if (dummies > 0)
                    Terraria.Main.NewText(
                        Terraria.Localization.Language.GetTextValue("Mods.AethonMod.JugadorDePruebas.Dummies", dummies),
                        new Microsoft.Xna.Framework.Color(255, 216, 107));
            }
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("JugadorDePruebas", exRegistro); } // v6.50.10 — la armadura de arriba
        }

        /// <summary>Entrega el ítem si no se tiene; devuelve 1 si se entregó.</summary>
        private int Entregar(int itemType)
        {
            if (HasItem(itemType)) return 0;
            GiveItem(itemType, 1);
            return 1;
        }

        /// <summary>¿El jugador tiene este ítem? (incluido el slot del
        /// cursor — v6.56.1, la misma cura de BolsaCategoria.Tiene).</summary>
        private bool HasItem(int itemType)
        {
            for (int i = 0; i < Player.inventory.Length; i++)
            {
                if (Player.inventory[i] != null &&
                    Player.inventory[i].type == itemType)
                    return true;
            }
            return false;
        }

        private void GiveItem(int itemType, int stack)
        {
            for (int i = 0; i < 58; i++)
            {
                if (Player.inventory[i] == null ||
                    Player.inventory[i].type == Terraria.ID.ItemID.None)
                {
                    Player.inventory[i].SetDefaults(itemType);
                    Player.inventory[i].stack = stack;
                    return;
                }
            }
            int drop = Item.NewItem(Player.GetSource_GiftOrReward(), Player.Center, itemType, stack);
            if (drop >= 0 && drop < Main.item.Length)
                Main.item[drop].noGrabDelay = 0;
        }
    }
}
