using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// DardoDelTruenoProyectil — v6.221 — EL DARDO DEL TRUENO.
    ///
    /// Un dardo eléctrico que tiembla en el aire (la estela de rayo de la
    /// librería convierte ese temblor en el arco) y que ENCADENA: al herir a
    /// un enemigo salta hasta a otros dos que estén a menos de 260 px.
    /// Receta registrada: EstelaDeRayo, color trueno.
    /// </summary>
    public class DardoDelTruenoProyectil : ProyectilDeLaLibreria
    {
        /// <summary>El alcance del salto de la cadena (px).</summary>
        public const int AlcanceDeLaCadena = 260;

        /// <summary>Cuántos enemigos más toca el dardo tras el primero.</summary>
        public const int SaltosDeLaCadena = 2;

        /// <summary>El daño de cada salto, como parte del daño del dardo.</summary>
        public const float DanoDelSalto = 0.6f;

        /// <summary>Los saltos que dio este dardo (lo lee el arnés).</summary>
        public int SaltosDados { get; private set; }

        protected override Color Tinte => new Color(190, 230, 255);

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 90;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            // El temblor del dardo: pequeño, acumulativo y sin rumbo — el
            // proyectil «cruje» en el aire y la estela lo dibuja como arco.
            Projectile.velocity = Projectile.velocity.RotatedBy((Main.rand.NextFloat() - 0.5f) * 0.06f);
            Projectile.rotation = Projectile.velocity.ToRotation();
            Iluminar(0.55f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Cadena(target);
        }

        /// <summary>La cadena: hasta dos enemigos cercanos al herido.</summary>
        private void Cadena(NPC herido)
        {
            for (int i = 0; i < Main.maxNPCs && SaltosDados < SaltosDeLaCadena; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n) || n.whoAmI == herido.whoAmI) continue;
                if (Vector2.Distance(n.Center, herido.Center) > AlcanceDeLaCadena) continue;
                if (!Collision.CanHit(herido.Center, 1, 1, n.Center, 1, 1)) continue;
                Golpear(n, (int)(Projectile.damage * DanoDelSalto), 2f, Projectile.Center);
                LibreriaDeImpactos.Golpe(n.Center, 0.5f, Tinte);
                SaltosDados++;
            }
        }
        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }
}
