using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.NPCs;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Systems
{
    /// <summary>
    /// SalaDelUniverso — v6.237 — EL VELO FUERA DEL ARO del ataque definitivo
    /// de Aethon Sellado.
    ///
    /// La carta: «es esta onda de bruma densa la que creara los limites
    /// circulares … pero con el shader de universo que tenemos». Hasta la
    /// v6.236 el límite era un rectángulo de cuatro muros y el velo cubría
    /// lo que quedaba fuera con franjas rectas. Ahora el límite es UN ARO
    /// de 2000 px de radio (AroDelUniverso.DibujarElAro, pintado desde el
    /// jefe) y este sistema cubre con la tinta más oscura de la casa todo
    /// lo que queda POR FUERA del círculo: degradado que nace en el eje del
    /// aro y llega a su tinte pleno 240 px más allá. El velo entra fundido
    /// cuando el grito pare el aro y sale fundido cuando el estallido lo
    /// apaga (la presencia).
    ///
    /// Se pinta en PostDrawTiles — sobre las baldosas y los muros del mundo,
    /// debajo de las entidades — con el contrato de lote de la casa: el
    /// gancho llega con el lote de vanilla CERRADO y este sistema sale
    /// SIEMPRE cerrado.
    /// </summary>
    public class SalaDelUniverso : ModSystem
    {
        /// <summary>La presencia del velo (0: nada; 1: entero): entra en
        /// unos diez ticks y sale fundida cuando el aro se apaga.</summary>
        private float _presencia;

        public override void PostDrawTiles()
        {
            if (Main.gameMenu || Main.dedServ) return;
            try { DibujarElAroYElVelo(); }
            catch (Exception ex) { RegistroSistema.Fallo("SalaDelUniverso", ex); }
        }

        public override void OnModUnload()
        {
            // el pintor guarda un shader compilado de la tarjeta
            AroDelUniverso.Unload();
        }

        /// <summary>El aro primero (debajo de todo: la ola de bruma del grito,
        /// que se dibuja con el dios, lo va revelando al pasar por su radio)
        /// y el velo después.</summary>
        private void DibujarElAroYElVelo()
        {
            // ¿VIVE EL ARO? (el ancla viaja por red dentro del dios; el reloj
            // de las fases corre en cada máquina)
            bool vivo = false;
            Vector2 ancla = Vector2.Zero;
            float radio = 0f, alfa = 0f;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && AethonSellado.AroDelDefinitivo(n, out ancla, out radio, out alfa))
                {
                    vivo = true;
                    break;
                }
            }

            // EL ARO (ya nace y muere fundido: su presencia es la de su fase;
            // sus bordes arden mientras alguien anda fuera)
            if (vivo)
                AroDelUniverso.DibujarElAro(ancla, radio, alfa, Main.GlobalTimeWrappedHourly,
                    Players.JugadorPresoDelDefinitivo.AlguienFueraDelAro ? 1f : 0f);

            // EL VELO
            _presencia = MathHelper.Lerp(_presencia, vivo ? alfa : 0f, vivo ? 0.10f : 0.04f);
            if (_presencia < 0.02f) return;

            AroDelUniverso.DibujarElVelo(ancla, radio, _presencia);
        }
    }
}
