using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonMod.Content.Projectiles
{
    // ======================================================================
    //  v6.246 — EL PERNO DEL RECUERDO: la munición del minion del dios. Vuela
    //  recta, acelera muy despacio (hasta 13 px/t), vive 240 t y se apaga si
    //  su recuerdo ya no vive. ai[0] lleva al recuerdo que lo lanzó.
    // ======================================================================
    public class PernoDeRecuerdoProyectil : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/ResplandorSuave";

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
            Projectile.velocity *= 1.004f;
            if (Projectile.velocity.Length() > 13f) Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * 13f;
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
