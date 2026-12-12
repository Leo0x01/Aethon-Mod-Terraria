using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// AgujaDelAlbaProyectil — v6.221 — LA AGUJA DEL ALBA.
    ///
    /// El proyectil más ligero de la familia: una aguja de luz cálida que vuela
    /// casi en línea recta con un vaivén mínimo, atraviesa hasta tres enemigos
    /// y deja LA ESTELA DELGADA DE BRILLO de la librería (receta registrada en
    /// SistemaDeEstelas: EstelaDeBrilloDelgada, color alba).
    /// </summary>
    public class AgujaDelAlbaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>El vaivén de la aguja (radianes por tick como máximo).</summary>
        private const float Vaiven = 0.012f;

        protected override Color Tinte => new Color(255, 236, 170);

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 3;           // atraviesa hasta tres enemigos
            Projectile.timeLeft = 150;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            // La aguja nace apuntando al cursor y luego solo ondula: la
            // estela del brillo delgado dibuja esa onda cerrada que hace
            // reconocible al arma (el rumbo general no cambia).
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.velocity = Projectile.velocity.RotatedBy(
                System.MathF.Sin(Projectile.timeLeft * 0.42f) * Vaiven);
            Iluminar(0.35f);
        }

        public override void OnKill(int timeLeft)
        {
            // El destello de la biblioteca en el punto donde muere la aguja.
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.25f, Tinte);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }
}
