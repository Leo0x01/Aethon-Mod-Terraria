using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.NPCs;

namespace AethonMod.Content.Players
{
    /// <summary>
    /// JugadorPresoDelDefinitivo — v6.234 — EL JUGADOR DENTRO DEL ATAQUE
    /// DEFINITIVO DE AETHON SELLADO. Dos cosas que la carta pide y que el
    /// dios NO puede hacer desde su IA:
    ///
    ///  · «en los bordes de la pantalla sale un haz que impide que el
    ///    jugador escape»: mientras vive el cerco, el jugador no sale del
    ///    rectángulo de los cuatro haces (los haces hieren y empujan; esto
    ///    es el muro de verdad, aunque el jugador vuele rápido);
    ///  · «lo aprisiona con sus tentáculos (sombras de la página)»: en la
    ///    ventana del aprisionamiento el jugador queda casi frenado;
    ///  · v6.235 — «sus sombras de la página para atraer al jugador justo
    ///    debajo de él»: en la atracción que abre el definitivo, las
    ///    sombras ARRASTRAN al jugador hasta debajo del dios.
    ///
    /// Mover a un jugador es cosa de SU máquina (el precedente de la casa es
    /// JugadorDeTraccionDelRecuerdo): por eso vive aquí y no en el NPC, y
    /// corre en PreUpdateMovement, antes del movimiento del tick.
    /// </summary>
    public class JugadorPresoDelDefinitivo : ModPlayer
    {
        /// <summary>El muro queda POR DENTRO del haz del borde (píxeles): el
        /// jugador ve el haz fuera de su alcance y no lo atraviesa.</summary>
        private const float RespiroDelCerco = 56f;

        public override void PreUpdateMovement()
        {
            if (Main.gameMenu || Player.dead || !Player.active) return;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || n.ModNPC is not AethonSellado dios) continue;

                if (AethonSellado.CercoDelDefinitivo(n, out Vector2 ancla, out Vector2 mitad))
                {
                    Vector2 min = ancla - mitad + new Vector2(RespiroDelCerco);
                    Vector2 max = ancla + mitad - new Vector2(RespiroDelCerco);
                    Vector2 centro = Player.Center;
                    Vector2 clavado = new Vector2(
                        MathHelper.Clamp(centro.X, min.X, max.X),
                        MathHelper.Clamp(centro.Y, min.Y, max.Y));
                    if (clavado != centro)
                    {
                        Player.position += clavado - centro;
                        // y la velocidad que lo llevaba contra el muro muere ahí
                        if (centro.X < min.X && Player.velocity.X < 0f) Player.velocity.X = 0f;
                        if (centro.X > max.X && Player.velocity.X > 0f) Player.velocity.X = 0f;
                        if (centro.Y < min.Y && Player.velocity.Y < 0f) Player.velocity.Y = 0f;
                        if (centro.Y > max.Y && Player.velocity.Y > 0f) Player.velocity.Y = 0f;
                    }
                }

                if (dios.DefinitivoAtrae)
                {
                    // v6.235 — LAS SOMBRAS LO ARRASTRAN (la carta: «justo antes
                    // de iniciar el ataque cinematográfico el jefe debe usar
                    // sus sombras de la página para atraer al jugador justo
                    // debajo de él»): tiran de la posición hacia debajo del
                    // dios y le roban la velocidad de fuga. El arrastre es más
                    // fuerte cuanto más lejos está, y al llegar lo sujetan.
                    Vector2 hacia = dios.MetaDeLaAtraccion - Player.Center;
                    float lejos = hacia.Length();
                    if (lejos > 4f)
                    {
                        float paso = MathHelper.Min(lejos * 0.09f + 4f, 24f);
                        Player.position += hacia / lejos * paso;
                        Player.velocity *= 0.4f;
                    }
                    else
                    {
                        Player.velocity *= 0.10f;
                    }
                }

                if (dios.DefinitivoAprisiona)
                {
                    // LAS SOMBRAS LO SUJETAN: el jugador se mueve apenas
                    Player.velocity *= 0.08f;
                    if (Player.velocity.Length() > 2.5f) Player.velocity = Player.velocity.SafeNormalize(Vector2.Zero) * 2.5f;
                }
            }
        }
    }
}
