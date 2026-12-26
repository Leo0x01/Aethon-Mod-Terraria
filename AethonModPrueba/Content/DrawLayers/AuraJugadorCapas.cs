using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using AethonModPrueba.Content.Players;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.DrawLayers
{
    /// <summary>
    /// AuraJugadorFrontal — v6.47 — EL VELO DEL HAMBRE SOBRE EL PORTADOR.
    ///
    /// La capa FRONTAL (AfterParent de FaceAcc — la altura de las coronas
    /// de la casa): la ceniza al 5% pisando el cuerpo. La criatura emite
    /// desde dentro.
    ///
    /// v6.48 — EL VELO DE TODAS LAS AURAS DEL JUGADOR: la CAPA TRASERA se
    /// mudó al PORTADOR (AureolaAuraPortador, el camino aditivo del
    /// halo-proyectil — el neón de verdad de los NPCs); ESTA capa queda
    /// para el VELO FRONTAL que PISA el sprite (los proyectiles dibujan
    /// antes que el jugador: no pueden pisarlo). El velo elige el perfil
    /// de la primera aura viva: la ceniza del hambre (solo el local), la
    /// FORMA ASCENDIDA (el drop cumplido de Aethon) o la CORONA RÚNICA.
    /// </summary>
    public class AuraJugadorFrontal : PlayerDrawLayer
    {
        public override Position GetDefaultPosition()
        {
            return new AfterParent(PlayerDrawLayers.FaceAcc);
        }

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
        {
            Player p = drawInfo.drawPlayer;
            if (p == null || p.dead || p.whoAmI < 0) return false;
            // v6.50.3 — FIX (las coronas delataban al SIGILOSO): el stealth de
            // vanilla (p.invis — champiñón, vorazine...) oculta el cuerpo; la
            // corona quedaba flotando ENORME delatándolo. Se esconde con él.
            if (p.invis) return false;
            return PerfilDe(p) != null;
        }

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            try
            {
                Player p = drawInfo.drawPlayer;
                if (p == null || p.dead) return;
                AuraPerfil perfil = PerfilDe(p);
                if (perfil == null) return;

                LibreriaDeAuras.DibujarJugador(ref drawInfo, perfil, frontal: true);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AuraJugadorCapas", exRegistro); }
        }

        /// <summary>
        /// El perfil del VELO: la primera aura viva del jugador (hambre
        /// → forma ascendida → forma 2 → forma 3 → brasa). La ceniza del
        /// hambre es solo del jugador LOCAL (el hambre es tuya); los
        /// cosméticos, de quien los lleve puesto.
        /// v6.50.49 — LOS PERFILES CACHEADOS (hallazgo del diagnóstico
        /// del parpadeo: esta vía creaba un AuraPerfil NUEVO cada frame
        /// — el cache del v6.49 cubría solo el portador; ahora también
        /// el velo) y las Formas 2 y 3 reconocidas aquí (si algún perfil
        /// divino enciende VeloFrontal, su velo ya vive; hoy todos son
        /// TODO-trasero por diseño — pero la detección ya no miente).
        /// </summary>
        internal static AuraPerfil PerfilDe(Player p)
        {
            if (p == null || p.dead) return null;
            if (p.whoAmI == Main.myPlayer)
            {
                var sp = p.GetModPlayer<JugadorDeFragmentos>();
                if (sp != null && sp.MomentosHambre > 0) return sp.AuraHambrePublica();
            }
            var cp = p.GetModPlayer<JugadorCosmetico>();
            if (cp != null)
            {
                if (cp.FormaAscendidaTres) return _veloTres ??= AuraPerfil.FormaAscendidaTres();
                if (cp.FormaAscendidaDos) return _veloDos ??= AuraPerfil.FormaAscendidaDos();
                if (cp.FormaAscendida) return _veloUno ??= AuraPerfil.FormaAscendida();
                if (cp.BrasaDelEclipse) return _veloBrasa ??= AuraPerfil.BrasaDelEclipse();
            }
            return null;
        }

        // v6.50.49 — el cache de los perfiles del velo (cero GC por frame).
        private static AuraPerfil _veloUno, _veloDos, _veloTres, _veloBrasa;
    }
}
