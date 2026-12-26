using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Projectiles.Libreria
{
    /// <summary>
    /// HazDeLaSentenciaFinalProyectil — v6.234 — LA IRA FINAL DEL ATAQUE
    /// DEFINITIVO. La carta: «el grimorio persigue al jugador y le lanza una
    /// Ira del ser exterior mientras lo aprisiona con sus tentáculos
    /// (sombras de la página), dejando al jugador en 1 de vida».
    ///
    /// Es el haz de la Ira del jefe, INTACTO en su dibujo (ConductaIraDelJefe:
    /// la carga, el cono y su encuadre), pero NO PUEDE HERIR: al jugador ya lo
    /// dejó en 1 de vida el encendido del haz (AethonSellado.DefDejarEnUnoDeVida)
    /// y un golpe de más lo mataría. Por eso el haz declara que no toca a
    /// ningún jugador: ni daño, ni empujón, ni cuadro de invulnerabilidad.
    /// La colisión del haz de la casa nace entera en Colliding (la silueta
    /// del conducto): al devolver siempre false, el haz atraviesa al jugador
    /// sin tocarlo, y CanHitPlayer cerró la otra puerta del motor.
    /// </summary>
    public class HazDeLaSentenciaFinalProyectil : HazHostilDeEfectosProyectil
    {
        public override bool CanHitPlayer(Player target) => false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => false;
    }
}
