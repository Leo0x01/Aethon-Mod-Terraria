using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// SilabaSueltaProyectil — v6.221 — LA SÍLABA SUELTA.
    ///
    /// Un glifo de tinta que persigue al enemigo más cercano (giro máximo por
    /// tick, sin teletransportarse) y tiembla como una letra recién escrita.
    /// Deja LA ESTELA DE TINTA de la librería (receta EstelaDeTinta, el mismo
    /// violeta de la palabra cortada) y al morir suelta una mancha de tinta.
    /// </summary>
    public class SilabaSueltaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Hasta dónde busca enemigo (px).</summary>
        public const float RadioDeBusca = 480f;

        /// <summary>El giro máximo por tick (radianes): persigue, no persigue perfecto.</summary>
        public const float Giro = 0.055f;

        /// <summary>Si la sílaba ya encontró a quién perseguir (lo lee el arnés).</summary>
        public bool Persigue { get; private set; }

        protected override Color Tinte => new Color(150, 110, 255);

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 120;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            // LA PERSECUCIÓN: gira hacia la presa como mucho «Giro» por tick.
            NPC presa = PresaMasCercana(RadioDeBusca);
            Persigue = presa != null;
            if (presa != null)
            {
                float deseado = (presa.Center - Projectile.Center).ToRotation();
                float diferencia = MathHelper.WrapAngle(deseado - Projectile.velocity.ToRotation());
                Projectile.velocity = Projectile.velocity.RotatedBy(
                    System.Math.Clamp(diferencia, -Giro, Giro));
            }

            // EL TEMBLOR de la letra recién escrita (el glifo va de pie).
            Projectile.rotation = System.MathF.Sin((120 - Projectile.timeLeft) * 0.3f) * 0.18f;
            Iluminar(0.4f);
        }

        public override void OnKill(int timeLeft)
        {
            // LA MANCHA: polvo violeta que se queda mirando.
            ImpactoLib.Golpe(Projectile.Center, 0.4f, Tinte);
            if (Main.dedServ) return;
            for (int i = 0; i < 14; i++)
            {
                Dust tinta = Dust.NewDustPerfect(Projectile.Center, DustID.PurpleTorch,
                    Main.rand.NextVector2Circular(2.6f, 2.6f), 0, new Color(126, 62, 200), 1.2f);
                tinta.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }
}
