using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// FarolDeLavaProyectil — v6.221 — EL FAROL DE LAVA.
    ///
    /// Una bola de lava que sale en parábola (gravedad suave, tope de caída),
    /// deja LA ESTELA DE LAVA de la librería (receta EstelaDeLava) y estalla al
    /// tocar un enemigo, un bloque o al acabársele el tiempo: todo enemigo
    /// dentro de 96 px recibe daño (mayor en el centro) y se PRENDE.
    /// </summary>
    public class FarolDeLavaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>El radio de la explosión (px).</summary>
        public const float RadioDeLaExplosion = 96f;

        /// <summary>Los ticks de «En llamas» que deja la explosión.</summary>
        public const int TicksDeFuego = 240;

        /// <summary>El daño en el borde de la explosión, como parte del daño del farol.</summary>
        public const float DanoEnElBorde = 0.5f;

        private bool _explotada;

        /// <summary>Si el farol ya estalló (lo lee el arnés: una sola vez).</summary>
        public bool Exploto => _explotada;

        protected override Color Tinte => new Color(255, 150, 60);

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 180;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            // LA PARÁBOLA: gravedad suave con tope de caída, y el farol
            // girando hacia donde va.
            Projectile.velocity.Y += 0.24f;
            if (Projectile.velocity.Y > 13f) Projectile.velocity.Y = 13f;
            Projectile.rotation += 0.09f * (Projectile.velocity.X >= 0f ? 1f : -1f);
            Iluminar(0.9f);

            // LAS CHISPAS que caen del farol (solo con pantalla).
            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                Dust chispa = Dust.NewDustPerfect(
                    Projectile.Center + Main.rand.NextVector2Circular(6f, 6f), DustID.Torch,
                    new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(-1.2f, -0.2f)),
                    0, new Color(255, 140, 40), 1.1f);
                chispa.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Explotar();
        }

        public override void OnKill(int timeLeft)
        {
            Explotar();
        }

        /// <summary>La explosión: una sola vez, en el sitio donde murió el farol.</summary>
        private void Explotar()
        {
            if (_explotada) return;
            _explotada = true;

            // LA COSECHA: todo enemigo dentro del radio; el daño cae del
            // centro (el daño del arma) al borde (la mitad).
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n)) continue;
                float alcance = RadioDeLaExplosion + System.Math.Max(n.width, n.height) * 0.5f;
                float distancia = Vector2.Distance(n.Center, Projectile.Center);
                if (distancia > alcance) continue;
                float cercania = 1f - System.Math.Clamp(distancia / alcance, 0f, 1f);
                Golpear(n, (int)System.Math.Round(Projectile.damage * (DanoEnElBorde + (1f - DanoEnElBorde) * cercania)),
                    4f, Projectile.Center);
                n.AddBuff(BuffID.OnFire, TicksDeFuego);
            }

            // EL ESTALLIDO: el golpe y el destello de la librería + la onda.
            LibreriaDeImpactos.Golpe(Projectile.Center, 1.1f, Tinte);
            LibreriaDeOndas.Flash(Tinte, 0.12f, 8, Projectile.Center);
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }
}
