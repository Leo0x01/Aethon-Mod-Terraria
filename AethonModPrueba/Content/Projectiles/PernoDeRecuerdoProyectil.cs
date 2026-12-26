using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Projectiles
{
    // ======================================================================
    //  v6.246 — EL PERNO DEL RECUERDO: la munición de Aethon Recuerdo. Vuela
    //  recta, acelera muy despacio (hasta 13 px/t), vive 240 t y se apaga si
    //  su recuerdo ya no vive. ai[0] lleva al recuerdo que lo lanzó.
    //
    //  v6.250 — EL MODO QUE PERSIGUE (la carta: «lanzando también proyectiles
    //  que persiguen al jugador»). Con ai[2] en 1 el perno NO va recto:
    //  vira hacia el jugador que trae en ai[1] (un giro limitado por tick,
    //  así se puede esquivar rodeándolo de cerca). Su velocidad es fija.
    //  (Projectile.ai solo tiene TRES ranuras: amo, presa y modo.)
    // ======================================================================
    public class PernoDeRecuerdoProyectil : ModProjectile
    {
        /// <summary>El giro máximo del perno que persigue, en radianes por
        /// tick (2,6°: media vuelta le cuesta 70 ticks).</summary>
        internal const float GiroDelQuePersigue = 0.045f;

        /// <summary>El valor de ai[2] que enciende el modo que persigue.</summary>
        internal const float ModoQuePersigue = 1f;

        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 240;
            Projectile.netImportant = true;
        }

        public override void AI()
        {
            int amo = (int)Projectile.ai[0];
            if (amo < 0 || amo >= Main.npc.Length || !Main.npc[amo].active) { Projectile.Kill(); return; }

            if (Projectile.ai[2] == ModoQuePersigue)
            {
                // EL QUE PERSIGUE: vira hacia su presa, sin pasar de su giro
                Vector2 hacia = PuntoAlQueVuela() - Projectile.Center;
                if (hacia.LengthSquared() > 16f)
                {
                    float deseado = hacia.ToRotation();
                    float actual = Projectile.velocity.LengthSquared() > 0.01f
                        ? Projectile.velocity.ToRotation() : deseado;
                    float nuevo = actual + MathHelper.Clamp(MathHelper.WrapAngle(deseado - actual),
                        -GiroDelQuePersigue, GiroDelQuePersigue);
                    Projectile.velocity = nuevo.ToRotationVector2() * Projectile.velocity.Length();
                }
                return;
            }

            Projectile.velocity *= 1.004f;
            if (Projectile.velocity.Length() > 13f) Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * 13f;
        }

        /// <summary>El índice del jugador que persigue (−1 si su presa se
        /// fue: entonces sigue recto).</summary>
        private int PresaAlQueVuela()
        {
            int objetivo = (int)Projectile.ai[1];
            if (objetivo < 0 || objetivo >= Main.maxPlayers || Main.player[objetivo] == null) return -1;
            Player presa = Main.player[objetivo];
            return presa.active && !presa.dead ? objetivo : -1;
        }

        /// <summary>Hacia dónde vuela el perno que persigue: el centro de su
        /// presa (si murió o se fue, sigue recto hacia donde iba).</summary>
        private Vector2 PuntoAlQueVuela()
        {
            int objetivo = PresaAlQueVuela();
            return objetivo < 0 ? Projectile.Center + Projectile.velocity : Main.player[objetivo].Center;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            Vector2 cabeza = Projectile.Center - Main.screenPosition;
            Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 cola = cabeza - dir * 34f;
            Terraria.Utils.DrawLine(Main.spriteBatch, cola, cabeza, new Color(255, 170, 60, 0), new Color(255, 210, 120, 200), 7f);
            Terraria.Utils.DrawLine(Main.spriteBatch, cola + dir * 6f, cabeza, new Color(255, 220, 150, 0), new Color(255, 245, 220, 235), 3.5f);
            Terraria.Utils.DrawLine(Main.spriteBatch, cabeza - dir * 12f, cabeza + dir * 4f, new Color(255, 255, 255, 180), Color.White, 1.4f);
            return false;
        }
    }
}
