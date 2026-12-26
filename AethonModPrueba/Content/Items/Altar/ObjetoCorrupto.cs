using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Items.Altar
{
    /// <summary>
    /// LA ESENCIA CORRUPTA (v6.50.128) — lo que queda de un item tras
    /// pasar por EL HAZ DEL ALTAR DE LA CAÍDA.
    ///
    /// v6.51.11 — LA COMIDA DE DOS BOCALES (la letra del usuario):
    /// «sobre las esencia corrupta estas si las consume el jugador
    /// aumentan su ataque siguen aumentando hasta un maximo de 100 % en
    /// esencia consumidas por el jugador independientemente de lo que
    /// consuma el grimorio, las esencias consumidas por el grimorio no
    /// cuentan para el aumento general de daño, solo cuentan para su
    /// despertar, cuando el jugador cumpla con el limite de esencias
    /// consumida y llegue al tope que es 100% de daño o sea que el
    /// jugador consuma 1000 esencias corruptas, entonces las esencias
    /// se convierten en monedas de oro, 1 esencia 1 de oro».
    ///
    /// EL CIRCUITO NUEVO:
    ///  · EL PORTADOR LA COME (clic, como cualquier consumible): +0,1 %
    ///    de daño en TODO lo suyo, PERMANENTE — tope +100 % con 1000
    ///    (JugadorDeFragmentos.EsenciasConsumidas). Al llegar al tope, cada
    ///    esencia comida se convierte en 1 MONEDA DE ORO.
    ///  · EL GRIMORIO LA DEVORA DEL SUELO: con el Eterno SELECCIONADO,
    ///    suelta la pila DELANTE del libro — come SOLO las que le faltan
    ///    del peldaño de despertar (contadores parciales: la .51.11) y
    ///    las demás se quedan en el suelo. Lo que come el libro SOLO
    ///    despierta: NO sube el daño de nadie.
    /// </summary>
    public class ObjetoCorrupto : ModItem
    {
        public override string Texture => "AethonModPrueba/Content/Items/Altar/ObjetoCorrupto";

        public override void SetStaticDefaults()
        {
            // El DisplayName y el Tooltip viven en la localización
            // (Items.ObjetoCorrupto) — la regla de la casa.
        }

        public override void SetDefaults()
        {
            Item.width = 22;
            Item.height = 22;
            // v6.120 — LA PILA DE LAS MIL (la letra: «las esencias del
            // eterno solo llegan hasta pilas de 999, por lo tanto nunca
            // se cumplen las 1000, para eso hacer que puedan acumularse
            // hasta 9999»): la pila crece a 9999 — las MIL de la puerta
            // del altar (EsenciasPuerta) y las MIL del ítem
            // (MundoInteriorEterno pide 1000 EN UNA SOLA PILA: con
            // el tope 999 la receta no podía pagarse nunca) caben enteras
            // en UNA pila de la bolsa. (El tope del festín del portador
            // sigue siendo SU cuenta — JugadorDeFragmentos.EsenciasTope: 1000
            // comidas, sin cambio alguno; y la mesa de drops intacta:
            // EsenciaCorruptaDrops y OleadaNPC NO se tocan — «si
            // funciona, no se toca».)
            Item.maxStack = 9999;
            Item.rare = ItemRarityID.LightPurple;
            Item.value = 0;                 // no vale nada: vale lo que el Eterno pague
            // v6.51.11 — SE COME (la letra): un consumible de verdad.
            Item.consumable = true;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = 12;
            Item.useAnimation = 12;
            Item.UseSound = SoundID.Item4;
            Item.autoReuse = true;          // mantener clic = comer la pila

            // v6.159 — LA ESENCIA EN LA SECCIÓN DE MUNICIÓN (la letra:
            // «tambien debes permitir colocar las esencias del eterno
            // en la seccion de monedas y en la seccion de municiones»):
            // FitsAmmoSlot (el decompile) acepta cualquier item con
            // ammo > 0 y sin notAmmo. La esencia lleva una CATEGORÍA
            // PROPIA (9159 — el número de la casa): NINGUNA arma de
            // vanilla ni de los mods la pide, así que puede VIVIR en
            // el cartucho sin que nadie la gaste (cosmético de
            // organización: las armas que la exigen la leen del
            // inventario entero, como siempre).
            Item.ammo = 9159;               // la categoría propia de la casa
            Item.notAmmo = false;
        }

        /// <summary>El portador PUEDE comerla siempre (el festín es
        /// suyo — el grimorio come aparte, del suelo).</summary>
        public override bool CanUseItem(Player player) => true;

        /// <summary>EL FESTÍN DEL PORTADOR (la letra): +0,1 % de daño en
        /// TODO por esencia (tope +100 % con 1000 — JugadorDeFragmentos).
        /// v6.50 — EL PATRÓN DE LAS ESENCIAS (EsenciasJefes): en MP el
        /// cliente solo avisa (uso sincronizado); el server hace el
        /// trabajo y EcoRed.MsgDevoracion lleva el número a la máquina
        /// del portador (el daño se calcula allí).</summary>
        public override bool? UseItem(Player player)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return true;

            var sp = player.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorDeFragmentos>();
            if (sp == null) return false;

            if (sp.EsenciasConsumidas < global::AethonModPrueba.Content.Players.JugadorDeFragmentos.EsenciasTope)
            {
                sp.EsenciasConsumidas++;

                // EL AVISO DEL TOPE (una sola vez — desde ahora es oro).
                if (sp.EsenciasConsumidas ==
                    global::AethonModPrueba.Content.Players.JugadorDeFragmentos.EsenciasTope)
                {
                    global::AethonModPrueba.Content.Systems.EcoRed.AnunciarAlPortador(player,
                        "Mods.AethonModPrueba.Despertar.TopeEsencias",
                        new Color(255, 215, 120), 100f.ToString("0"));
                }
            }
            else
            {
                // AL TOPE: 1 esencia = 1 MONEDA DE ORO (la letra).
                player.QuickSpawnItem(player.GetSource_ItemUse(Item),
                    ItemID.GoldCoin, 1);
            }

            // LAS CHISPAS DEL TRAGO (la máquina con pantalla).
            if (!Main.dedServ)
            {
                for (int i = 0; i < 6; i++)
                {
                    Dust d = Dust.NewDustPerfect(player.Center, DustID.Shadowflame,
                        new Microsoft.Xna.Framework.Vector2(
                            Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-3f, 0.3f)),
                        140, new Color(150, 70, 220), 0.9f);
                    d.noGravity = true;
                }
            }

            // EL FESTÍN CAMINA (el daño del portador se calcula en SU
            // máquina: el número tiene que llegar).
            sp.SyncAhoraDevoracion();
            return true;
        }

        /// <summary>LA VENTANA NUEVA (la letra: «la informacion que
        /// aparece en la esencia corrupta en su ventana de informacion,
        /// debes cambiarla ya que ahora es diferente»): el festín ya NO
        /// es del jugador a secas — es del PORTADOR CON EL LIBRO: la
        /// LIGADURA (qué tanto del festín está activo AHORA: en la mano
        /// el 100 %, en la bolsa el 25 %, guardado NADA), el PROGRESO
        /// vivo (X/1000 comidas y su porcentaje REAL vestido por la
        /// ligadura) y al tope, EL ORO (cada esencia comida = 1 moneda).</summary>
        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            try
            {
                Player portador = Main.LocalPlayer;
                var sp = portador.GetModPlayer
                    <global::AethonModPrueba.Content.Players.JugadorDeFragmentos>();
                int n = sp == null ? 0 : sp.EsenciasConsumidas;
                int vistos = System.Math.Min(n,
                    global::AethonModPrueba.Content.Players.JugadorDeFragmentos.EsenciasTope);

                // === LA LIGADURA (qué parte del festín vive AHORA) ===
                float factor = global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem
                    .FactorDelLibro(portador);
                string claveLigadura = factor >= 0.99f
                    ? "Mods.AethonModPrueba.Despertar.EsenciaLigadaMano"
                    : factor > 0.01f
                        ? "Mods.AethonModPrueba.Despertar.EsenciaLigadaBolsa"
                        : "Mods.AethonModPrueba.Despertar.EsenciaLigadaNada";
                tooltips.Add(new TooltipLine(Mod, "EsenciaLigadura",
                    Language.GetTextValue(claveLigadura)));

                // === EL PROGRESO VIVO (o el ORO del tope) ===
                if (n >= global::AethonModPrueba.Content.Players.JugadorDeFragmentos.EsenciasTope)
                {
                    tooltips.Add(new TooltipLine(Mod, "EsenciaTope",
                        Language.GetTextValue("Mods.AethonModPrueba.Despertar.EsenciaTopeTooltip")));
                }
                else
                {
                    // el porcentaje REAL: el festín vestido por la ligadura
                    // (con el libro en la mano, el +34,2 % entero; en la
                    // bolsa, su cuarta parte — la ventana cuenta la verdad)
                    string pct = (vistos * 0.1f).ToString("0.#",
                        System.Globalization.CultureInfo.InvariantCulture);
                    string pctReal = (vistos * 0.1f * factor).ToString("0.#",
                        System.Globalization.CultureInfo.InvariantCulture);
                    tooltips.Add(new TooltipLine(Mod, "EsenciaProgreso",
                        Language.GetTextValue("Mods.AethonModPrueba.Despertar.EsenciaProgresoTooltip",
                            vistos,
                            global::AethonModPrueba.Content.Players.JugadorDeFragmentos.EsenciasTope,
                            pct, pctReal)));
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ObjetoCorrupto", exRegistro); }
        }
    }
}
