using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// NacimientoDeProyectil — v6.220 — EL AVISO DE NACIMIENTO DE LOS PROYECTILES.
    ///
    /// El juego avisa aquí una vez por cada proyectil que nace (al final de
    /// <c>Projectile.NewProjectile</c>), sea del mod que sea. La librería lo
    /// aprovecha para contar cuántas veces ha nacido un proyectil en cada
    /// casilla: ese número es la única señal que cambia siempre que una casilla
    /// se reutiliza, porque <c>Projectile.identity</c> es el número de la casilla
    /// y no cambia nunca.
    /// </summary>
    public class NacimientoDeProyectil : GlobalProjectile
    {
        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            SistemaDeEstelas.AnunciarNacimiento(projectile);
        }
    }
}
