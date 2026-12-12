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

        /// <summary>El giro máximo por tick (radianes) con la presa lejos: persigue, no persigue perfecto.</summary>
        public const float Giro = 0.055f;

        /// <summary>Cuánto puede crecer ese giro al acercarse a la presa (la tinta se cuela hasta la letra).</summary>
        public const float GiroCerca = 8f;

        /// <summary>La distancia a la que la sílaba empieza a frenar (px).</summary>
        public const float FrenaDesde = 140f;

        /// <summary>Lo menos que corre cerca de la presa, como parte de su velocidad de crucero.</summary>
        public const float LoMenosQueCorre = 0.45f;

        private float _crucero = -1f;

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
                float distancia = Vector2.Distance(presa.Center, Projectile.Center);
                // CERCA DE LA PRESA la tinta gira más y frena. Sin esto, la sílaba
                // que sale en perpendicular describía círculos de 13 / 0,055 = 236 px
                // de radio alrededor del enemigo, sin llegar a tocarlo jamás.
                float giro = Giro * MathHelper.Clamp(1f + 220f / System.Math.Max(distancia, 1f), 1f, GiroCerca);
                float deseado = (presa.Center - Projectile.Center).ToRotation();
                float diferencia = MathHelper.WrapAngle(deseado - Projectile.velocity.ToRotation());
                Projectile.velocity = Projectile.velocity.RotatedBy(
                    System.Math.Clamp(diferencia, -giro, giro));
                // Y frena al acercarse: la tinta se posa sobre la letra.
                if (_crucero < 0f) _crucero = Projectile.velocity.Length();
                float corre = MathHelper.Clamp(distancia / FrenaDesde, LoMenosQueCorre, 1f);
                Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitY) * (_crucero * corre);
            }

            // EL TEMBLOR de la letra recién escrita (el glifo va de pie).
            Projectile.rotation = System.MathF.Sin((120 - Projectile.timeLeft) * 0.3f) * 0.18f;
            Iluminar(0.4f);
        }

        public override void OnKill(int timeLeft)
        {
            // LA MANCHA: polvo violeta que se queda mirando.
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.4f, Tinte);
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
