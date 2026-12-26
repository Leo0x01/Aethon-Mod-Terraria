using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Localization;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  AltarUnicoSistema — v6.137 — LA LEY DEL ALTAR ÚNICO.
    //
    //  LA LETRA: «en el mundo solo puede haber un altar colocado en el
    //  mundo, cualquier altar extra queda desactivado con un texto que
    //  lo diga, y siempre marcar el altar que funciona en el mapa
    //  mientras que los desactivados no».
    //
    //  LA LEY: UN altar de consagración ACTIVO por mundo. Colocar un
    //  segundo NO se permite (el ítem rebota con el mensaje claro — más
    //  simple y más honesto que un mueble muerto: nunca hay altares
    //  zombie). Si el altar activo se PICA (se recoge), el sistema
    //  PROMUEVE automáticamente al primer altar vivo que quede en el
    //  mundo (si existe) y anuncia la promoción. La posición persiste
    //  con el mundo (SaveData/LoadData en el ModSystem — el patrón de
    //  la casa).
    //
    //  EL MAPA: el tML de esta era (2026.9.3.1, verificado contra el
    //  DLL) solo admite UNA MapEntry por tipo de tile — no hay entrada
    //  por-tile. La casa marca al ACTIVO como se debe: su nombre en el
    //  mapa dice «(ACTIVO)» mediante ModifyMapEntryName del tile (el
    //  hook que sí existe — verificado en el decompile: ModTile tiene
    //  ModifyMapEntryName(i, j, name, hoverColor)), y en el MUNDO el
    //  activo respira con su bruma de consagración (el apagado la
    //  pierde y su luz muere — la lectura visual inmediata).
    //
    //  v6.241 — corrección de lo anterior: el hook ModifyMapEntryName NO
    //  existe en esta era del tML. La marca «(ACTIVO)» del mapa la
    //  escribe la sobrecarga de AddMapEntry con nombre por celda (el
    //  nombre por celda que AltarDeOfrendasBloque declara en su
    //  SetStaticDefaults).
    // ======================================================================
    public class AltarUnicoSistema : ModSystem
    {
        /// <summary>La coordenada del ORIGEN (esquina superior
        /// izquierda) del altar ACTIVO. (-1, -1) = no hay altar vivo
        /// (aún no llegó el grimorio o lo recogieron).</summary>
        public static int ActivoX = -1;
        public static int ActivoY = -1;

        /// <summary>¿Hay un altar activo registrado?</summary>
        public static bool HayActivo => ActivoX >= 0 && ActivoY >= 0;

        /// <summary>¿El altar de la tile (i, j) es EL ACTIVO? (cualquier
        /// celda del mueble 2×3 cuenta: se comparan los rectángulos).</summary>
        public static bool EsElActivo(int i, int j)
            => HayActivo && i >= ActivoX && i < ActivoX + 2 && j >= ActivoY && j < ActivoY + 3;

        /// <summary>v6.241 — LA PROMOCIÓN DIFERIDA: «el altar ACTIVO acaba
        /// de picarse; promociona en el próximo PostUpdateTime». CanDrop
        /// del altar la enciende (PedirPromocion) en vez de re-escanear el
        /// mundo dentro de la propia picada: allí las otras celdas del
        /// mueble siguen puestas y el escaneo hallaba el MISMO altar.</summary>
        private static bool _promocionPendiente;

        /// <summary>v6.241 — la celda que se picó: al resolver se comprueba
        /// que el altar registrado sigue siendo ese (si entretanto se
        /// registró otro, no se le toca).</summary>
        private static int _picadoX = -1;
        private static int _picadoY = -1;

        /// <summary>v6.241 — CanDrop del altar apunta aquí las coordenadas
        /// de la celda picada y deja la promoción pendiente para el
        /// PostUpdateTime siguiente.</summary>
        public static void PedirPromocion(int i, int j)
        {
            _picadoX = i;
            _picadoY = j;
            _promocionPendiente = true;
        }

        /// <summary>v6.243 — LA COORDENADA QUE LLEGÓ POR RED: un cliente
        /// recibe las coordenadas del altar activo de la autoridad (su
        /// mundo local no las conocía: viven en el guardado del
        /// servidor).</summary>
        public static void RecibirAltarActivo(int x, int y)
        {
            ActivoX = x;
            ActivoY = y;
        }

        /// <summary>REGISTRA un altar recién colocado como EL ACTIVO (la
        /// colocación ya validó que no hubiera otro).</summary>
        /// <summary>v6.141 — EL FARO DEL ALTAR: repinta las 6 celdas del
        /// mueble en el mapa (la red de seguridad — cada 60 ticks, la
        /// luz del mapa es efímera si algo la apaga).</summary>
        public static void RepintarEnMapa()
        {
            try
            {
                if (ActivoX < 0 || ActivoY < 0) return;
                if (Main.netMode == NetmodeID.Server || Main.dedServ) return;
                for (int dx = 0; dx < 2; dx++)
                    for (int dy = 0; dy < 3; dy++)
                    {
                        int x = ActivoX + dx, y = ActivoY + dy;
                        if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY) continue;
                        Main.Map.UpdateLighting(x, y, Math.Max(Main.Map[x, y].Light, (byte)40));
                        Main.Map.UpdateType(x, y);
                    }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AltarUnicoSistema", exRegistro); }
        }

        public override void PostUpdateTime()
        {
            // v6.241 — LA PROMOCIÓN DIFERIDA: se resuelve aquí, con el
            // altar picado ya fuera del mundo. Si el registrado sigue
            // siendo el que se picó, se apaga; y si no queda ningún
            // activo, la autoridad promueve al primer altar vivo.
            if (_promocionPendiente)
            {
                _promocionPendiente = false;
                if (EsElActivo(_picadoX, _picadoY))
                {
                    ActivoX = -1;
                    ActivoY = -1;
                }
                if (!HayActivo) PromoverSiHaceFalta();
            }

            // v6.141 — EL LATIDO DEL FARO: una vez por segundo, el altar
            // reaprende el mapa (la cura de «no veo nada en el mapa»).
            if (++_tickFaro >= 60)
            {
                _tickFaro = 0;
                RepintarEnMapa();

                // v6.242 — EL ACTIVO TAMBIÉN MUERE SIN PICO: el altar
                // activo podía desaparecer sin que nadie lo picara (una
                // bomba, una edición del mundo, el propio devorador de
                // RandomUpdate) y las coordenadas seguían apuntando a
                // un altar FANTASMA: HayActivo seguía en true y TODOS
                // los altares vivos quedaban «inactivos», a merced del
                // devorador. Con el mismo latido se comprueban las seis
                // tiles del activo (barato); si ya no está, la autoridad
                // promueve al primer altar vivo.
                try
                {
                    if (HayActivo && Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        int tipoAltar = ModContent.TileType
                            <global::AethonModPrueba.Content.Tiles.AltarDeOfrendasBloque>();
                        bool coordsVivas = false;
                        for (int dx = 0; dx < 2 && !coordsVivas; dx++)
                            for (int dy = 0; dy < 3 && !coordsVivas; dy++)
                            {
                                Tile t = Framing.GetTileSafely(ActivoX + dx, ActivoY + dy);
                                if (t != null && t.HasTile &&
                                    t.TileType == (ushort)tipoAltar) coordsVivas = true;
                            }
                        if (!coordsVivas) PromoverSiHaceFalta();
                    }
                }
                catch (System.Exception exRegistro)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AltarUnicoSistema", exRegistro); }
            }
        }

        private int _tickFaro;

        public static void Registrar(int i, int j)
        {
            ActivoX = i;
            ActivoY = j;
            // v6.243 — LA COORDENADA CAMINA (hallazgo D4): la autoridad
            // le cuenta a todas las pantallas cuál es el altar activo —
            // cada máquina tenía coordenadas propias y el mapa del
            // cliente marcaba «(ACTIVO)» la copia equivocada.
            if (Main.netMode == NetmodeID.Server)
                EcoRed.EnviarAltarActivo();
            // v6.140 — EL MAPA APRENDE EL ALTAR YA (la letra: «el altar
            // activo no aparece en el mapa»): la cadena del minimapa
            // (verificada en el decompile — WorldGen.UpdateMapTile →
            // Map.UpdateType) SOLO pinta un tile cuya celda YA TIENE
            // luz en el mapa (Main.Map[i,j].Light > 0) — y la luz del
            // mapa solo la escribe el motor de luz en la franja de la
            // CÁMARA (LegacyLighting escribe mapMinX/MaxX). Un altar
            // registrado por LA LLEGADA (o tras el renacer del mapa de
            // la v6.138) que el jugador nunca ha MIRADO de cerca nace
            // INVISIBLE en el minimapa — para siempre. LA CURA: al
            // registrar, las 6 celdas del mueble reciben su luz mínima
            // (UpdateLighting con 40: visible sin quemar el fondo) y
            // su TIPO (UpdateType) — el mapa entero aprende al altar
            // en el mismo instante en que se convierte en EL ACTIVO.
            try
            {
                if (Main.netMode != NetmodeID.Server && !Main.dedServ)
                {
                    for (int dx = 0; dx < 2; dx++)
                        for (int dy = 0; dy < 3; dy++)
                        {
                            int x = i + dx, y = j + dy;
                            if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY) continue;
                            Main.Map.UpdateLighting(x, y, Math.Max(Main.Map[x, y].Light, (byte)40));
                            Main.Map.UpdateType(x, y);
                        }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AltarUnicoSistema", exRegistro); }
        }

        /// <summary>EL ALTAR ACTIVO MURIÓ (lo picaron): si queda otro
        /// altar vivo en el mundo, EL PRIMERO asciende — la puerta del
        /// Eterno nunca se queda sin su altar. Solo AUTORIDAD.</summary>
        public static void PromoverSiHaceFalta()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            int tipoAltar = ModContent.TileType
                <global::AethonModPrueba.Content.Tiles.AltarDeOfrendasBloque>();
            ActivoX = -1; ActivoY = -1;
            for (int x = 4; x < Main.maxTilesX - 4; x += 2)
            {
                for (int y = 8; y < Main.maxTilesY - 4; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t != null && t.HasTile && t.TileType == (ushort)tipoAltar)
                    {
                        // el ORIGEN del mueble: la tile más alta-izquierda
                        // (TileObjectData Origin (0,2): si esta celda es el
                        // ancla, la de arriba-izquierda es el origen)
                        int ox = x, oy = y;
                        Tile izq = Framing.GetTileSafely(x - 1, y);
                        Tile arriba = Framing.GetTileSafely(x, y - 1);
                        if (izq != null && izq.HasTile && izq.TileType == (ushort)tipoAltar) ox = x - 1;
                        if (arriba != null && arriba.HasTile && arriba.TileType == (ushort)tipoAltar) oy = y - 1;
                        Registrar(ox, oy);
                        if (Main.netMode == NetmodeID.Server)
                        {
                            EcoRed.AnunciarMundo("Mods.AethonModPrueba.Altar.Promovido",
                                new Microsoft.Xna.Framework.Color(120, 235, 190));
                        }
                        else if (Main.netMode == 0)
                        {
                            Main.NewText(Language.GetTextValue("Mods.AethonModPrueba.Altar.Promovido"),
                                new Microsoft.Xna.Framework.Color(120, 235, 190));
                        }
                        return;
                    }
                }
            }
        }

        public override void SaveWorldData(TagCompound tag)
        {
            if (HayActivo)
            {
                tag["altarUnicoX"] = ActivoX;
                tag["altarUnicoY"] = ActivoY;
            }
        }

        public override void LoadWorldData(TagCompound tag)
        {
            ActivoX = tag.ContainsKey("altarUnicoX") ? tag.GetInt("altarUnicoX") : -1;
            ActivoY = tag.ContainsKey("altarUnicoY") ? tag.GetInt("altarUnicoY") : -1;
        }

        /// <summary>v6.159 — LA CURA DE LA REGRESIÓN DEL MAPA (la
        /// letra: «sobre el altar, parece que no aparece en el mapa,
        /// esto es un error que ya había sido solucionado no entiendo
        /// porque regresa»). LA AUTOPSIA: el faro (RepintarEnMapa, cada
        /// 60 ticks — la cura v6.141) solo pinta si HayActivo; y el
        /// ESCALAFÓN de promoción (PromoverSiHaceFalta) solo corría
        /// desde CanDrop — AL PICAR el altar. Un mundo cuyo tag perdió
        /// las coords (o cuyo mapa RENACIÓ con las dimensiones del
        /// submundo — la cura del crash v6.138 borra TODAS las entradas
        /// del mapa, incluida la del altar) quedaba SIN FARO y SIN
        /// PROMOCIÓN: el altar existía en el mundo pero el mapa JAMÁS
        /// lo aprendía. LA CURA: al cargar el mundo, si el tag no trae
        /// coords, SE RE-ESCANEA el mundo (PromoverSiHaceFalta — el
        /// mismo escalafón de siempre) y el faro vuelve a encenderse;
        /// y si las coords TRAÍDAS apuntan a un altar MUERTO (recogido
        /// con el juego cerrado), también se re-escanea. El altar
        /// aprende al mapa OTRA VEZ, siempre.</summary>
        public override void OnWorldUnload()
        {
            // v6.237 — al salir del mundo la voz del Arsenal vacío vuelve a nacer.
            global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio.OlvidarElAvisoDeVacio();
            // v6.241 — una promoción pendiente no cruza de un mundo a otro.
            _promocionPendiente = false;
        }

        public override void OnWorldLoad()
        {
            try
            {
                // v6.241 — una promoción pendiente de otro mundo no se
                // resuelve en este.
                _promocionPendiente = false;
                // v6.237 — la voz del Arsenal vacío se oye UNA vez por
                // partida: al entrar al mundo el contador vuelve a cero (en
                // todos los modos de red: la voz es del jugador local).
                global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio.OlvidarElAvisoDeVacio();
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                bool coordsVivas = false;
                if (HayActivo)
                {
                    int tipoAltar = ModContent.TileType
                        <global::AethonModPrueba.Content.Tiles.AltarDeOfrendasBloque>();
                    for (int dx = 0; dx < 2 && !coordsVivas; dx++)
                        for (int dy = 0; dy < 3 && !coordsVivas; dy++)
                        {
                            Tile t = Framing.GetTileSafely(ActivoX + dx, ActivoY + dy);
                            if (t != null && t.HasTile &&
                                t.TileType == (ushort)tipoAltar) coordsVivas = true;
                        }
                }
                if (!coordsVivas) PromoverSiHaceFalta();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AltarUnicoSistema", exRegistro); }
        }
    }
}
