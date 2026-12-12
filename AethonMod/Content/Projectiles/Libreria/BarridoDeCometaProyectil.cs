using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// BarridoDeCometaProyectil — v6.221 — EL BARRIDO DE COMETA.
    ///
    /// El bumerán de la familia (daño cuerpo a cuerpo): sale, frena con el
    /// aire, vuelve acelerando hacia la mano del dueño y atraviesa a todos los
    /// enemigos que encuentra en el viaje de ida y en el de vuelta. Deja EL
    /// BARRIDO ANCHO de la librería (receta EstelaBarrida), la estela más
    /// ancha del repertorio — de ahí el nombre del arma.
    ///
    /// La IA es propia y corta (sin estilo de vanilla): así el movimiento es
    /// igual en todas las versiones del motor y el arnés puede medirlo.
    /// </summary>
    public class BarridoDeCometaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Hasta dónde se aleja antes de volver (px).</summary>
        public const float DistanciaDeIda = 420f;

        /// <summary>La velocidad con la que sale.</summary>
        public const float VelocidadDeSalida = 20f;

        /// <summary>La velocidad máxima de la vuelta.</summary>
        public const float VelocidadDeVuelta = 26f;

        private bool _volviendo;

        /// <summary>Si el cometa ya emprendió la vuelta (lo lee el arnés).</summary>
        public bool Vuelve => _volviendo;

        protected override Color Tinte => new Color(205, 195, 255);

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;        // atraviesa a todos, ida y vuelta
            Projectile.timeLeft = 240;
            Projectile.tileCollide = false;   // el cometa no muere en las paredes: vuelve
        }

        public override void AI()
        {
            Player dueno = Main.player[Projectile.owner];
            if (dueno == null || !dueno.active || dueno.dead)
            {
                Projectile.Kill();
                return;
            }

            if (!_volviendo)
            {
                // LA IDA: el cometa frena con el aire; cuando pierde impulso
                // o llega a su distancia, emprende la vuelta.
                Projectile.velocity *= 0.965f;
                if (Projectile.velocity.Length() < VelocidadDeSalida * 0.4f
                    || Vector2.Distance(Projectile.Center, dueno.MountedCenter) >= DistanciaDeIda)
                {
                    _volviendo = true;
                }
            }
            else
            {
                // LA VUELTA: acelera hacia la mano del dueño, con tope.
                Vector2 hacia = dueno.MountedCenter - Projectile.Center;
                if (hacia.Length() < 28f)
                {
                    Projectile.Kill();
                    return;
                }
                Projectile.velocity += hacia.SafeNormalize(-Vector2.UnitY) * 1.3f;
                if (Projectile.velocity.Length() > VelocidadDeVuelta)
                    Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.Zero) * VelocidadDeVuelta;
            }

            // EL GIRO del cometa y su luz.
            Projectile.rotation += 0.36f;
            Iluminar(0.5f);
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }
}
