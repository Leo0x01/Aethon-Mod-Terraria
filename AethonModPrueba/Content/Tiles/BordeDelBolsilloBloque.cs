using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Tiles
{
    // ======================================================================
    //  BordeDelBolsilloBloque — v6.249 — LA PARED INVISIBLE DEL BOLSILLO.
    //
    //  LA LETRA (multijugador): «todos puedan entrar al mismo mundo
    //  interior… mejor aplicar el bolsillo por jugador». Un servidor de
    //  Terraria tiene UN solo mundo: no se puede cambiar de mundo para
    //  cada jugador. El bolsillo es un PEDAZO del propio mundo del
    //  servidor — una caja de 400×150 tiles en la banda del cielo —
    //  que se estampa cuando alguien entra y se devuelve tal cual cuando
    //  sale. Esta es la PIEL de esa caja:
    //
    //  · SÓLIDA: es el techo y los dos costados — nadie sale del bolsillo
    //    caminando ni volando, y nadie de afuera entra.
    //  · INVISIBLE Y SIN TEXTURA: el tile no se dibuja (SpecialDraw
    //    vacío — la regla de la casa: nada de sprites cuadrados raros;
    //    aquí ni siquiera hay sprite). Afuera solo se ve el llano de
    //    obsidiana y el pilar, como una isla del cuerpo del dios.
    //  · DEJA PASAR LA LUZ (tileBlockLight en false): dentro el cielo
    //    del mundo sigue iluminando el llano.
    //  · IRROMPIBLE (MinPick 9999, CanKillTile en false): la piel del
    //    bolsillo es hueso del Eterno.
    // ======================================================================
    public class BordeDelBolsilloBloque : ModTile
    {
        // El ancla del motor (el ModTile exige una textura viva); NUNCA se
        // dibuja: el SpecialDraw de abajo no pinta nada.
        public override string Texture => "AethonModPrueba/Content/Tiles/PaginaDelEterno_Bloque";

        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = false;
            Main.tileMergeDirt[Type] = false;
            Main.tileLighted[Type] = false;
            MinPick = 9999;

            // EL MAPA: transparente — la piel no se cartografía.
            LocalizedText nombre = CreateMapEntryName();
            AddMapEntry(new Color(0, 0, 0, 0), nombre);

            DustType = DustID.Stone;
        }

        /// <summary>NADIE TALLA LA PIEL DEL BOLSILLO.</summary>
        public override bool CanKillTile(int i, int j, ref bool blockDamaged) => false;

        /// <summary>La piel no suelta nada.</summary>
        public override bool CanDrop(int i, int j) => false;

        /// <summary>Cada tile de la piel pide su turno de dibujo especial
        /// (sin este registro el sprite de ancla se vería).</summary>
        public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData)
        {
            Main.instance.TilesRenderer.AddSpecialPoint(i, j,
                Terraria.GameContent.Drawing.TileDrawing.TileCounterType.CustomSolid);
        }

        /// <summary>EL DIBUJO ESPECIAL: NADA — la piel es invisible.</summary>
        public override void SpecialDraw(int i, int j, SpriteBatch spriteBatch)
        {
        }
    }
}
