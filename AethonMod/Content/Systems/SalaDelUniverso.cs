using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using AethonMod.Content.NPCs;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Systems
{
    /// <summary>
    /// SalaDelUniverso — v6.236 — EL VELO FUERA DE LA SALA del ataque
    /// definitivo de Aethon Sellado.
    ///
    /// La carta: «la versión actual deja mucho que desear y los muros no se
    /// ven bien». Uno de los motivos era que fuera de los muros no había
    /// NADA distinto: el mundo seguía igual de claro a uno y otro lado y el
    /// cerco no se leía como un espacio cerrado. Los mods que encierran al
    /// jugador en una arena oscurecen o tiñen lo que queda fuera (la pantalla
    /// lee «aquí dentro») y su anillo respira. Aquí: mientras vive el cerco,
    /// el fondo y el terreno de FUERA del rectángulo se cubren con un velo
    /// de la tinta más oscura de la casa, con un degradado suave que nace en
    /// el eje del muro y llega a su tinte pleno 240 px más allá. El velo
    /// entra y sale fundido (la presencia) y sigue a los muros píxel a píxel
    /// con el zoom y el temblor de la cámara.
    ///
    /// Se pinta en PostDrawTiles — sobre las baldosas y los muros del mundo,
    /// debajo de las entidades — con el contrato de lote de la casa: el
    /// gancho llega con el lote de vanilla CERRADO, este sistema abre el
    /// suyo y sale SIEMPRE cerrado (CerrarLoteSiAbierto en el finally).
    /// </summary>
    public class SalaDelUniverso : ModSystem
    {
        /// <summary>La tinta del velo: la carne más oscura del vacío (la
        /// franja baja del cielo del mundo interior).</summary>
        private static readonly Color TintaDelVelo = new Color(12, 6, 22);

        /// <summary>Lo que oscurece el velo lejos del muro (0–1) y el ancho
        /// (px) del degradado que nace en el eje del muro.</summary>
        internal const float AlfaDelVelo = 0.62f;
        internal const float GradienteDelVelo = 240f;

        /// <summary>Las franjas del degradado: doce escalones de alfa por
        /// banda (paso de 0,05: el ojo no ve los peldaños).</summary>
        private const int EscalonesDelVelo = 12;

        /// <summary>La presencia del velo (0: nada; 1: entero): entra en
        /// unos diez ticks y sale fundido cuando el cerco se apaga.</summary>
        private float _presencia;

        public override void PostDrawTiles()
        {
            if (Main.gameMenu || Main.dedServ || Main.netMode == 2) return;
            try { DibujarElVelo(); }
            catch (Exception ex) { RegistroSistema.Fallo("SalaDelUniverso", ex); }
        }

        private void DibujarElVelo()
        {
            // ¿VIVE EL CERCO? (los semilados viajan por red dentro del dios)
            bool vivo = false;
            Vector2 ancla = Vector2.Zero, mitad = Vector2.Zero;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && AethonSellado.CercoDelDefinitivo(n, out ancla, out mitad))
                {
                    vivo = true;
                    break;
                }
            }
            _presencia = MathHelper.Lerp(_presencia, vivo ? 1f : 0f, vivo ? 0.10f : 0.04f);
            if (_presencia < 0.02f) return;

            // LA SALA EN PANTALLA: las dos esquinas opuestas pasan por la
            // matriz de la vista (zoom y temblor incluidos)
            Matrix vista = Main.GameViewMatrix.TransformationMatrix;
            Vector2 cerca = Vector2.Transform(ancla - mitad - Main.screenPosition, vista);
            Vector2 lejos = Vector2.Transform(ancla + mitad - Main.screenPosition, vista);
            Rectangle sala = new Rectangle(
                (int)MathF.Round(cerca.X), (int)MathF.Round(cerca.Y),
                (int)MathF.Round(lejos.X - cerca.X), (int)MathF.Round(lejos.Y - cerca.Y));
            if (sala.Width <= 0 || sala.Height <= 0) return;

            float alfa = AlfaDelVelo * _presencia;
            SpriteBatch sb = Main.spriteBatch;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                // LOTE PROPIO en coordenadas de pantalla (matriz identidad:
                // las franjas caen en píxeles exactos, sin costuras)
                sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp,
                    DepthStencilState.None, Main.Rasterizer, null, Matrix.Identity);
                Texture2D pixel = TextureAssets.MagicPixel.Value;
                int w = Main.screenWidth, h = Main.screenHeight;
                // el degradado mide 240 px o lo que haya hasta el borde de la
                // pantalla (en una ventana más pequeña que la sala, nada)
                int g = (int)MathF.Max(0f, MathF.Min(GradienteDelVelo, Math.Min(Math.Min(sala.Left, w - sala.Right),
                    Math.Min(sala.Top, h - sala.Bottom))));
                for (int i = 0; i < EscalonesDelVelo; i++)
                {
                    // el escalón «i» nace a i·g/12 del muro y es tanto más
                    // oscuro cuanto más lejos está de la sala
                    float a = alfa * (i + 1) / EscalonesDelVelo;
                    int d0 = g * i / EscalonesDelVelo, d1 = g * (i + 1) / EscalonesDelVelo;
                    if (d1 <= d0) continue;
                    Franja(sb, pixel, new Rectangle(sala.Left - d1, sala.Top, d1 - d0, sala.Height), a);
                    Franja(sb, pixel, new Rectangle(sala.Right + d0, sala.Top, d1 - d0, sala.Height), a);
                    Franja(sb, pixel, new Rectangle(0, sala.Top - d1, w, d1 - d0), a);
                    Franja(sb, pixel, new Rectangle(0, sala.Bottom + d0, w, d1 - d0), a);
                }
                // y desde el final del degradado hasta el borde: el tinte pleno
                Franja(sb, pixel, new Rectangle(0, sala.Top, sala.Left - g, sala.Height), alfa);
                Franja(sb, pixel, new Rectangle(sala.Right + g, sala.Top, w - sala.Right - g, sala.Height), alfa);
                Franja(sb, pixel, new Rectangle(0, 0, w, sala.Top - g), alfa);
                Franja(sb, pixel, new Rectangle(0, sala.Bottom + g, w, h - sala.Bottom - g), alfa);
            }
            finally
            {
                // el contrato de la casa: se sale con el lote CERRADO
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        /// <summary>Una franja del velo (las que quedan fuera de la pantalla
        /// no se dibujan: en un monitor pequeño la sala puede ser más ancha
        /// que la ventana).</summary>
        private static void Franja(SpriteBatch sb, Texture2D pixel, Rectangle rect, float alfa)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            sb.Draw(pixel, rect, new Color(TintaDelVelo.R, TintaDelVelo.G, TintaDelVelo.B, (int)(alfa * 255f)));
        }
    }
}
