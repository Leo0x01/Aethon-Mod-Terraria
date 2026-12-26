using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.NPCs;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Jefes
{
    // ======================================================================
    //  v6.250 — UNA PARTÍCULA QUE EL AGUJERO TRAGA… Y QUE PUEDE HERIR
    //  (la carta: «mientras el agujero está presente se tiene que ver como
    //  absorbe muchas partículas, y algunas de estas partículas pueden
    //  dañar al jugador»).
    //
    //  El agujero se traga un enjambre de motas doradas dibujadas por código
    //  (AethonSelladoDefinitivoFinalDibujo: no hieren). ENTRE ellas viajan
    //  estas, más claras y violáceas: son proyectiles de verdad, nacen en la
    //  máquina que manda y caen en espiral hasta la garganta del agujero.
    //  Quien las toca, se quema (con el techo de daño del aro, como todo).
    //
    //  ai[0] lleva al dios; ai[1] el ángulo donde nace; ai[2] a qué distancia
    //  del centro nace. Lo que cae en cada tick sale de esas tres cosas
    //  (Projectile.ai solo tiene tres ranuras). El reloj es su propia vida.
    // ======================================================================
    public class ParticulaAbsorbidaProyectil : ModProjectile
    {
        /// <summary>Lo que tarda en llegar a la garganta desde el borde.</summary>
        public const int Vida = AethonSellado.FINAL_PARTICULA_VIDA;

        /// <summary>El giro de la espiral (radianes por tick).</summary>
        internal const float Giro = 0.03f;

        // El cuerpo es TODO código: esta textura solo sirve de ancla al motor.
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Vida;
            Projectile.netImportant = true;
            Projectile.aiStyle = -1;
        }

        /// <summary>Lo que cae cada partícula en un tick: nace de SU ángulo y
        /// SU distancia (determinista: el arnés y todas las máquinas cuentan
        /// lo mismo sin viajar nada más por la red).</summary>
        internal static float VelocidadDe(int dios, float angulo, float radio)
            => MathHelper.Lerp(4.5f, 8f, VFXCore.Hash01(dios, (int)MathF.Round(angulo * 1000f), 17 + (int)MathF.Round(radio)));

        public override void AI()
        {
            int quien = (int)Projectile.ai[0];
            AethonSellado dios = null;
            if (quien >= 0 && quien < Main.npc.Length && Main.npc[quien] != null && Main.npc[quien].active)
                dios = Main.npc[quien].ModNPC as AethonSellado;

            // SIN AGUJERO NO HAY NADA QUE TRAGUE
            if (dios == null || !dios.DefinitivoActivo || !AethonSellado.ViveElAgujeroFinal(dios.DefinitivoFase))
            {
                Projectile.Kill();
                return;
            }

            int edad = Vida - Projectile.timeLeft;
            float angulo = Projectile.ai[1] + edad * Giro;
            float radio = Projectile.ai[2] - edad * VelocidadDe(quien, Projectile.ai[1], Projectile.ai[2]);
            if (radio <= AethonSellado.FINAL_LA_GARGANTA)
            {
                Projectile.Kill();   // ya está tragada
                return;
            }
            Vector2 destino = dios.DefinitivoAncla + angulo.ToRotationVector2() * radio;
            Projectile.velocity = destino - Projectile.Center;
            Projectile.Center = destino;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            Vector2 cabeza = Projectile.Center - Main.screenPosition;
            Vector2 dir = Projectile.velocity.LengthSquared() > 0.01f
                ? Projectile.velocity.SafeNormalize(Vector2.UnitX) : Vector2.UnitX;
            Vector2 cola = cabeza - dir * 46f;
            Terraria.Utils.DrawLine(Main.spriteBatch, cola, cabeza, new Color(150, 90, 230, 0), new Color(200, 160, 255, 190), 9f);
            Terraria.Utils.DrawLine(Main.spriteBatch, cola + dir * 8f, cabeza, new Color(190, 150, 255, 0), new Color(236, 226, 255, 235), 4.5f);
            Terraria.Utils.DrawLine(Main.spriteBatch, cabeza - dir * 16f, cabeza + dir * 5f, new Color(255, 255, 255, 200), Color.White, 1.8f);
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.MultiplayerClient) return;
            for (int i = 0; i < 3; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.PurpleTorch,
                    -Projectile.velocity * 0.3f + new Vector2(Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-1f, 1f)));
                d.noGravity = true;
                d.scale = 0.8f;
            }
        }

        /// <summary>Apaga las partículas del final ancladas a este dios (la
        /// máquina que manda, cuando el final acaba).</summary>
        internal static void ApagarLasDe(int dios)
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.ModProjectile is ParticulaAbsorbidaProyectil && (int)p.ai[0] == dios)
                    p.Kill();
            }
        }
    }
}
