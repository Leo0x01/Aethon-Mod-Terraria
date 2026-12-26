using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Jefes
{
    // ======================================================================
    //  DevoracionExteriorProyectil — v6.251 — LA DEVORACIÓN DEL JUEZ (la
    //  carta: «al que no se deja ajusticiar, las sombras de la página se
    //  lo comen»): tres columnas vivas de sombra nacen del cuerpo del
    //  dios, envuelven a la criatura y el Devorador se la traga entera
    //  (la desaparición la cuenta el juez — este proyectil es el trago).
    //
    //  NO ES UN ATAQUE: no daña, no choca, no deja botín — es el plato.
    //  La criatura viaja en ai[0], el dios en ai[1] y el reloj en ai[2];
    //  netImportant para que ningún cliente se pierda el trago.
    // ======================================================================
    public class DevoracionExteriorProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.hostile = false;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 106;
            Projectile.netImportant = true;
            Projectile.aiStyle = -1;
        }

        public override void AI()
        {
            NPC criatura = Criatura();
            NPC dios = Dios();
            if (criatura == null || !criatura.active || dios == null || !dios.active)
            {
                Projectile.Kill();
                return;
            }
            Projectile.ai[2] += 1f;
            Projectile.Center = criatura.Center;   // el plato no se mueve: la sombra lo cubre
            Projectile.velocity = Vector2.Zero;
            Projectile.rotation += 0.05f;
            if (Projectile.ai[2] >= 100f)
                Projectile.Kill();
        }

        private NPC Criatura()
        {
            int quien = (int)Projectile.ai[0];
            NPC n = quien >= 0 && quien < Main.maxNPCs ? Main.npc[quien] : null;
            return n != null && n.active ? n : null;
        }

        private NPC Dios()
        {
            int quien = (int)Projectile.ai[1];
            NPC n = quien >= 0 && quien < Main.maxNPCs ? Main.npc[quien] : null;
            return n != null && n.active ? n : null;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { DrawTodo(); }
            catch (Exception exRegistro) { RegistroSistema.Fallo("DevoracionExterior.Dibujo", exRegistro); }
            finally { VFXCore.ReabrirLoteVanilla(); }
            return false;
        }

        /// <summary>EL TRAGO DIBUJADO: tres columnas vivas de sombra desde
        /// el cuerpo del dios hasta la criatura, y el Devorador masticando
        /// (la intensidad sube, el trago tira de ella hacia la boca).</summary>
        private void DrawTodo()
        {
            NPC criatura = Criatura();
            NPC dios = Dios();
            if (criatura == null || dios == null) return;

            float reloj = Main.GlobalTimeWrappedHourly;
            int t = (int)Projectile.ai[2];
            int semilla = Projectile.whoAmI * 31 + 7;
            float alcanza = MathHelper.Clamp(t / 30f, 0f, 1f);
            float intensidad = MathHelper.Clamp((t - 30f) / 30f, 0f, 1f);
            float trago = MathHelper.Clamp((t - 60f) / 30f, 0f, 0.98f);

            for (int i = 0; i < 3; i++)
            {
                Vector2 punta = criatura.Center + new Vector2(
                    MathF.Sin((semilla * 0.37f) + i * 2.1f) * 60f,
                    MathF.Cos((semilla * 0.29f) + i * 1.7f) * 45f);
                Vector2 cabeza = Vector2.Lerp(dios.Center, punta, alcanza);
                Vector2[] columna = LibreriaDeSombras.ColumnaViva(
                    dios.Center, cabeza, reloj, semilla + i * 13, 14, 0.24f, 0.35f);
                LibreriaDeSombras.Masa(columna, 7f, 12f, 1f, semilla + i * 13, reloj, 34f, lisa: true);
                if (i == 0)
                    LibreriaDeSombras.Devorador(columna[^1], criatura, intensidad, 1f, reloj, semilla, columna, trago);
            }
        }
    }
}
