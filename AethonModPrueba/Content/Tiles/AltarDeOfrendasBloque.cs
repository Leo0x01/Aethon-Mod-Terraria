using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.ObjectInteractions;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace AethonModPrueba.Content.Tiles
{
    // ======================================================================
    //  AltarDeOfrendasBloque — v6.86 — EL ALTAR DE OFRENDAS (la letra del
    //  usuario: «investiga el altar del mod de referencia, investiga
    //  todas sus mecanicas, este es el tipo de altar que necesitamos
    //  para que el grimorio pueda consumir cosas que no sean las que
    //  necesita y no esten corruptas»).
    //
    //  EL INFORME R5 (r5_heroic_altar.md, fuentes extraídas de los
    //  .tmod oficiales): el Arsenal Altar de la referencia es un TILE
    //  COLOCADO (Style2xX, 2×3) que NO usa TileEntity — clic-derecho
    //  abre una UI propia con slots y botones que validan, aplican y
    //  CONSUMEN (stack--→TurnToAir). ESTE es su calco en el idioma de
    //  la casa: el mismo cuerpo (2×3, sin attach, lava death), el mismo
    //  gesto (RightClick → panel + inventario), la misma economía de
    //  devorar relleno — pero el botón Ofrendar suma PUNTOS al ALMA DEL
    //  LIBRO (ProgresoOfrendas) en vez de perks.
    // ======================================================================
    public class AltarDeOfrendasBloque : ModTile
    {
        public override string Texture => "AethonModPrueba/Content/Tiles/AltarDeOfrendasBloque";

        // ================================================================
        //  v6.97 — LA ANIMACIÓN DEL ALTAR (la letra: «creo que se veria
        //  bien que el altar tuviera alguna animacion y que en el altar
        //  no se vea ningun libro despues de todo es el grimorio quien
        //  va ahi»): la lámina del sprite trae CUATRO marcos apilados en
        //  vertical (36×216 — cada marco el altar entero 2×3 con su
        //  brasa de runas latiendo distinto y SU chispa subiendo) — LA
        //  PROPIEDAD AnimationFrameHeight de esta era del tML aplica el
        //  marco vivo SOLA (MainFrameY += AnimationFrameHeight ×
        //  Main.tileFrame) y AnimateTile camina los marcos: el altar
        //  VIVE, las runas respiran y una chispa de consagración sube.
        //  Y SIN LIBRO: la cima queda LIMPIA — el único libro que llega
        //  al altar es el GRIMORIO MISMO (LA LLEGADA lo trae flotando
        //  encima).
        // ================================================================

        // ================================================================
        //  v6.100 — EL ALTAR ASENTADO + LAS DOS VELAS VIVAS (la letra
        //  del usuario: «el altar esta unos pixeles por encima del
        //  suelo, asi que al colocarlo es como si estuviera flotando,
        //  me gustaria que mejoraras la animacion ya que en el sprite
        //  parece que hay 2 velas y estas dos no estan animadas»).
        //
        //  LA CURA DOBLE: (1) el sprite fue REGENERADO con
        //  transparencia NATIVA (la regla permanente de la casa: la
        //  transparencia vive en la GENERACIÓN, jamás en el
        //  post-proceso) a 34×200 — CUATRO marcos de 50 px cuyo ARTE
        //  LLEGA HASTA LA ÚLTIMA FILA (la v6.99 dejaba 4 px vacíos
        //  bajo el pedestal: el altar FLOTABA); (2) LAS DOS VELAS del
        //  pedestal ahora ARDEN en la animación — sus llamas laten y
        //  se estiran marco a marco, alternando como velas de verdad,
        //  además del latido de runas y la chispa de consagración.
        //
        //  EL MAPEO DE LA LÁMINA: con CoordinatePadding = 0 y
        //  CoordinateWidth = 17, los 34 px de ancho del marco son DOS
        //  celdas exactas del tile sheet — el recorte vertical del
        //  sprite nuevo queda PERFECTO sin costuras.
        // ================================================================

        /// <summary>La altura de CADA marco de la animación (px — el
        /// altar mide 2×3 tiles: 34×50, arte hasta el suelo).</summary>
        private const int ALTO_MARCO = 50;

        /// <summary>CUÁNTOS marcos tiene la lámina (v6.101 — EL ALTAR
        /// NUEVO: la tira creció de 4 a 6 marcos para el ciclo completo
        /// del vórtice girando 60° por marco + el ciclo parejo de las
        /// llamas + la chispa que sube).</summary>
        private const int MARCOS = 6;

        /// <summary>v6.97 — EL MARCO VIVO: la propiedad de la era 2026
        /// (0 = sin animación; 54 = los CUATRO marcos de la lámina — el
        /// tML aplica el solo el offset del marco que AnimateTile
        /// diga) — se VISTE en el SetStaticDefaults (la regla de esta
        /// era: las propiedades del ModTile se ponen, no se sobreponen).
        /// </summary>
        public override void AnimateTile(ref int frame, ref int frameCounter)
        {
            // EL LATIDO: 7 ticks por marco — lento, ritual, de altar.
            if (++frameCounter >= 7)
            {
                frameCounter = 0;
                if (++frame >= MARCOS) frame = 0;
            }
        }

        public override void DrawEffects(int i, int j, SpriteBatch spriteBatch,
            ref Terraria.DataStructures.TileDrawInfo drawData)
        {
            // LA CHISPA DE CONSAGRACIÓN: de vez en cuando, una brasa
            // sube de las runas (el polvo del alma de la casa — la
            // animación misma ya la pone el AnimationFrameHeight).
            if (Main.tileFrame[Type] == 2 && (i + j) % 3 == 0 &&
                Main.rand.NextBool(90) && !Main.gameMenu)
            {
                Dust d = Dust.NewDustPerfect(
                    new Vector2(i * 16f + Main.rand.Next(4, 30), j * 16f - Main.rand.Next(0, 8)),
                    DustID.Enchanted_Gold, new Vector2(0f, -0.45f), 150,
                    new Color(150, 90, 220), 0.5f);
                d.noGravity = true;
                d.fadeIn = 0.6f;
            }
        }

        public override void SetStaticDefaults()
        {
            // EL CUERPO DEL ALTAR (el calco de ArsenalAltarTile §3.1):
            // un mueble de 2×3 que no estorba el paso.
            Main.tileNoAttach[Type] = true;
            Main.tileFrameImportant[Type] = true;
            Main.tileLavaDeath[Type] = true;
            Main.tileLighted[Type] = true;
            Main.tileSolid[Type] = false;
            Main.tileBlockLight[Type] = false;
            TileID.Sets.HasOutlines[Type] = true;
            // v6.97 — EL ALTAR ANIMADO: cuatro marcos en la lámina (la
            // propiedad AnimationFrameHeight de la era 2026 — el offset
            // del marco vivo lo aplica el tML SOLO).
            AnimationFrameHeight = ALTO_MARCO;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style2xX);
            TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 18 };
            // v6.100 — EL MAPEO SIN COSTURAS del sprite 34×200: sin
            // padding y con celda de 17 px, cada marco de 34 px de ancho
            // son DOS celdas exactas del tile sheet (el recorte del
            // sprite asentado queda byte-perfecto en el mundo).
            TileObjectData.newTile.CoordinatePadding = 0;
            TileObjectData.newTile.CoordinateWidth = 17;
            TileObjectData.newTile.Origin = new Point16(0, 2);
            TileObjectData.addTile(Type);

            // EL MAPA: el teal de las investigaciones. v6.137 — EL
            // NOMBRE DEL ACTIVO: el hook ModifyMapEntryName de esta era
            // del tML (verificado en el decompile) escribe «(ACTIVO)»
            // SOBRE el altar que funciona — el mapa siempre dice cuál
            // es el que sirve.
            // v6.139 — EL MAPA DICE CUÁL SIRVE (la letra: «el altar
            // principal no se muestra en el mapa»): la sobrecarga con
            // nameFunc (verificada en el decompile — esta era del tML
            // no tiene ModifyMapEntryName) escribe «(ACTIVO)» sobre el
            // que funciona y «(devorado por el grimorio)» sobre los
            // muertos — el mapa siempre dice la verdad.
            // v6.173 — LA TINTA DEL LIBRO TAMBIÉN EN EL MAPA (la
            // letra: «los colores de la tipografia en el altar y en el
            // pilar siguen siendo incorrectos, no son iguales a los
            // colores del libro de informacion»): el TEAL 90,220,180 era
            // el ÚLTIMO teal vivo de la casa — muere; el nombre del
            // altar viste el VIOLETA DEL TÍTULO del libro (148,72,178).
            LocalizedText nombre = CreateMapEntryName();
            AddMapEntry(new Color(148, 72, 178), nombre, (n, i, j) =>
            {
                try
                {
                    if (global::AethonModPrueba.Content.Systems.AltarUnicoSistema.HayActivo &&
                        !global::AethonModPrueba.Content.Systems.AltarUnicoSistema.EsElActivo(i, j))
                        return n + " " + Terraria.Localization.Language.GetTextValue(
                            "Mods.AethonModPrueba.Altar.DevoradoSufijo");
                    return n + " " + Terraria.Localization.Language.GetTextValue(
                        "Mods.AethonModPrueba.Altar.ActivoSufijo");
                }
                catch { return n; }
            });

            // EL POLVO AL PICARLO: el brillo de las estrellas fugaces.
            DustType = DustID.Enchanted_Gold;
        }

        /// <summary>v6.241 — LA ESQUINA REAL DEL ALTAR: la celda superior
        /// izquierda del mueble 2×3, medida desde cualquiera de sus celdas.
        /// La colocación entrega a PlaceInWorld la celda DEL ANCLA (Origin
        /// (0,2): la fila BAJA del mueble — PlaceTile y PlaceInWorld reciben
        /// la misma celda), así que la esquina queda DOS filas más arriba;
        /// el cálculo antiguo subía UNA sola y registraba la fila del medio
        /// (la cima dejaba de ser «activa»: el clic en la parte alta
        /// respondía «desactivado»). Sube hasta dos filas mientras la celda
        /// de arriba sea del mismo altar — la misma fila superior que mide
        /// la llegada al registrar el altar que levanta. Es estático: el
        /// tipo del tile se pide a ModContent.</summary>
        private static void EsquinaReal(int i, int j, out int ox, out int oy)
        {
            ushort tipo = (ushort)ModContent.TileType<AltarDeOfrendasBloque>();
            ox = i;
            oy = j;
            Tile izq = Framing.GetTileSafely(ox - 1, oy);
            if (izq != null && izq.HasTile && izq.TileType == tipo) ox--;
            for (int sube = 0; sube < 2; sube++)
            {
                Tile arriba = Framing.GetTileSafely(ox, oy - 1);
                if (arriba == null || !arriba.HasTile || arriba.TileType != tipo) break;
                oy--;
            }
        }

        /// <summary>EL GESTO DEL ALTAR (el calco de §3.1): clic-derecho
        /// abre el panel de ofrendas Y el inventario (para que las manos
        /// puedan trabajar).
        /// v6.115 — LA PUERTA NUEVA (la letra: «para que el altar nos
        /// lleve a otro mundo crea un nuevo item que se fabrica con
        /// esencia del eterno en el altar»): la puerta al interior YA NO
        /// es el grimorio en la mano — es EL ÍTEM «Mundo Interior del
        /// Eterno» (1000 esencias, fabricado AQUÍ en el altar). El
        /// altar de dentro (la salida) es ahora EL PRISMA.</summary>
        public override void PlaceInWorld(int i, int j, Item item)
        {
            // v6.137 — EL REGISTRO DEL ALTAR ÚNICO: recién colocado, es
            // EL ACTIVO del mundo (el ítem ya validó que no había otro).
            // v6.241 — LA FILA DE ARRIBA: la celda que llega es la del
            // ANCLA (la fila BAJA del 2×3), así que el origen — la esquina
            // superior izquierda — queda DOS filas más arriba. Antes solo
            // subía UNA: quedaba registrada la fila del medio y la cima no
            // era «activa». Lo mide EsquinaReal.
            try
            {
                EsquinaReal(i, j, out int ox, out int oy);
                Systems.AltarUnicoSistema.Registrar(ox, oy);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AltarDeOfrendasBloque", exRegistro); }
        }

        /// <summary>v6.137 — EL ALTAR APAGADO: si NO es el activo, su
        /// luz muere (la lectura visual del mundo) — solo el que sirve
        /// alumbra el camino de la consagración.</summary>
        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            if (!Systems.AltarUnicoSistema.EsElActivo(i, j)) { r = 0f; g = 0f; b = 0f; }
        }

        public override bool RightClick(int i, int j)
        {
            if (Main.LocalPlayer == null || !Main.LocalPlayer.active) return false;

            // v6.137 — EL AVISO DEL ALTAR DESACTIVADO (la letra:
            // «cualquier altar extra queda desactivado con un texto que
            // lo diga»): un altar que NO es el activo no abre su
            // ventana — solo explica por qué está apagado. (La
            // colocación ya rebota los duplicados: esto alcanza a los
            // altares que quedaron atrás cuando el activo se recogió y
            // otro fue promovido.)
            if (global::AethonModPrueba.Content.Systems.AltarUnicoSistema.HayActivo &&
                !global::AethonModPrueba.Content.Systems.AltarUnicoSistema.EsElActivo(i, j))
            {
                // v6.173 — LA FAMILIA CLARA DEL CHAT (la ley de los
                // dos fondos de la casa): el lavanda 190,160,220 ajeno
                // muere — el VIOLETA CLARO del libro (196,110,228).
                Main.NewText(Terraria.Localization.Language.GetTextValue(
                    "Mods.AethonModPrueba.Altar.Desactivado"), new Microsoft.Xna.Framework.Color(196, 110, 228));
                Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuClose, new Vector2(i * 16f, j * 16f));
                return true;
            }

            // DENTRO DEL LIBRO: cualquier altar de la casa sigue siendo
            // salida (la red de seguridad — el prisma es la puerta buena).
            if (Systems.SubmundoGrimorio.Aqui)
            {
                Systems.SubmundoGrimorio.Salir(Main.LocalPlayer);
                return true;
            }

            // v6.163 — EL ALTAR ABRE EL LIBRO (la letra: «puedes usar
            // la misma ventana que usas para el libro de informacion
            // en el altar, para que todo encaje mejor con el tema de
            // que todo se hace en el mismo grimorio»): el panel
            // flotante murió — el clic en el altar abre EL LIBRO DEL
            // ETERNO directo en SU pestaña (la ofrenda a la izquierda,
            // el trío a la derecha). El motor del altar queda vivo
            // (ley de distancia + slot + clics): el libro es la
            // VENTANA, el altar es el ALTAR.
            UI.IUAltarDeOfrendas.Alternar(i, j);
            if (UI.IUAltarDeOfrendas.Abierta)
                UI.IULibroDelEterno.AbrirEn(1);   // pestaña 1 = EL ALTAR
            return true;
        }

        public override void MouseOver(int i, int j)
        {
            // v6.137 — EL CURSOR DICE CUÁL SIRVE (la letra: «siempre
            // marcar el altar que funciona en el mapa»): el ACTIVO
            // muestra su ítem como siempre; un altar DESACTIVADO
            // escribe su estado con el texto del cursor (la técnica del
            // Pilar Prisma — el mapa de esta era del tML solo admite
            // UNA entrada por tipo, pero el cursor siempre dice la
            // verdad).
            if (global::AethonModPrueba.Content.Systems.AltarUnicoSistema.HayActivo &&
                !global::AethonModPrueba.Content.Systems.AltarUnicoSistema.EsElActivo(i, j))
            {
                Main.LocalPlayer.cursorItemIconEnabled = true;
                Main.LocalPlayer.cursorItemIconText = Terraria.Localization.Language.GetTextValue(
                    "Mods.AethonModPrueba.Altar.DesactivadoCorto");
            }
            else
            {
                Main.LocalPlayer.cursorItemIconEnabled = true;
                Main.LocalPlayer.cursorItemIconID = ModContent.ItemType
                    <Items.Altar.AltarDeOfrendas>();
            }
        }

        public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings)
            => true;

        /// <summary>AL PICARLO suelta su item (el altar viaja). v6.137 —
        /// si era EL ACTIVO, el sistema PROMUEVE al primero que quede
        /// vivo (la puerta del Eterno nunca se queda sin altar).</summary>
        /// <summary>v6.139 — EL GRIMORIO DEVORA LOS ALTARES INACTIVOS
        /// (la letra: «los altares inactivos sean devorados por el
        /// grimorio»): un altar de ofrendas que NO es el activo del
        /// mundo es una CORTEZA MUERTA — el libro la reclama. En el
        /// latido de RandomUpdate, la bruma del festín lo traga (sin
        /// botín: lo devorado no se recoge, se digiere) y queda solo
        /// la voluta violeta en el suelo.</summary>
        public override void RandomUpdate(int i, int j)
        {
            try
            {
                // DENTRO DEL LIBRO no se devora: allí cualquier altar
                // es la red de seguridad de salida.
                if (Systems.SubmundoGrimorio.Activo) return;
                // EL ACTIVO (o un mundo sin altar registrado) vive.
                if (!global::AethonModPrueba.Content.Systems.AltarUnicoSistema.HayActivo) return;
                if (global::AethonModPrueba.Content.Systems.AltarUnicoSistema.EsElActivo(i, j)) return;

                // LA BOCA SE ABRE: bruma del festín + el altar desaparece
                // (WorldGen.KillTile sin item — lo devorado no se pica).
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                Vector2 centro = new Vector2(i * 16f + 16f, j * 16f + 24f);
                for (int k = 0; k < 14; k++)
                {
                    Dust d = Dust.NewDustPerfect(centro + new Vector2(
                        Main.rand.NextFloat(-26f, 26f), Main.rand.NextFloat(-30f, 8f)),
                        DustID.Shadowflame, new Vector2(0f, -0.8f), 128,
                        new Color(96, 58, 148), 0.9f);
                    d.noGravity = true;
                }
                if (Main.netMode != NetmodeID.Server)
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.25f), centro);
                    Main.NewText(Terraria.Localization.Language.GetTextValue(
                        "Mods.AethonModPrueba.Altar.DevoradoAnuncio"),
                        new Color(196, 110, 228));   // v6.173 — la familia clara del libro
                }
                // matar TODAS las tiles del mueble 2×3 (el pico de
                // vanilla mataría una; la boca se lleva el cuerpo entero).
                // v6.140 — EL ÍTEM TAMBIÉN ES DEVORADO (la letra: «el
                // item debe ser devorado no solo quitados del suelo
                // para que el jugador los recoja»): KillTile con
                // noItem=true — el altar devorado NO suelta NADA (lo
                // devorado se digiere, no se recoge).
                // v6.241 — EL RECTÁNGULO DE VERDAD: la esquina la mide
                // EsquinaReal. El cálculo antiguo subía una sola fila, así
                // que desde la fila BAJA del mueble mataba el SUELO de
                // debajo y dejaba viva la fila superior del altar.
                EsquinaReal(i, j, out int ox, out int oy);
                for (int dx = 0; dx < 2; dx++)
                    for (int dy = 0; dy < 3; dy++)
                        WorldGen.KillTile(ox + dx, oy + dy, false, false, true);
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendTileSquare(-1, ox, oy, 3, 4);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AltarDeOfrendasBloque", exRegistro); }
        }

        public override bool CanDrop(int i, int j)
        {
            // v6.241 — LA PROMOCIÓN DIFERIDA: este método corre ANTES del
            // bucle que mata las seis celdas del mueble, así que volver a
            // escanear el mundo AQUÍ hallaba el PROPIO altar que se está
            // picando (sus otras celdas seguían puestas) y lo registraba
            // otra vez como activo: al terminar de romperlo, el activo
            // apuntaba a aire y los demás altares quedaban «desactivados».
            // Ahora solo se apunta qué altar se picó; la promoción se
            // resuelve en el PostUpdateTime siguiente, con el altar ya
            // fuera del mundo.
            if (global::AethonModPrueba.Content.Systems.AltarUnicoSistema.EsElActivo(i, j))
                global::AethonModPrueba.Content.Systems.AltarUnicoSistema.PedirPromocion(i, j);
            return true;
        }
    }
}
