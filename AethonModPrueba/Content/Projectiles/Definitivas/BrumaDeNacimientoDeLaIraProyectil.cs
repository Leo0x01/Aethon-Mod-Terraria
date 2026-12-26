using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Effects.Bruma;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.Projectiles.Definitivas
{
    /// <summary>
    /// BrumaDeNacimientoDeLaIraProyectil — v6.187 — LA PEQUEÑA BRUMA DEL NACIMIENTO
    /// DE LA IRA (la letra: «la explosión de luz en la ira se ve mal, mejor
    /// quítalo y solo usa una pequeña bruma justo sobre el punto de nacimiento
    /// para cubrir el pequeño corte de nacimiento del haz en el centro del
    /// círculo»).
    ///
    /// Nace en LA CEREMONIA al lanzarse el haz — en el centro del círculo de
    /// los minions — y SIGUE al haz (localAI[0] lleva el whoAmI del haz de
    /// ESTA pantalla: la ceremonia corre en todas las máquinas y el slot es
    /// local) mientras el ataque viva; al morir el haz, se disipa en 30 t.
    /// Dibujo: la receta de la bruma de la casa (EfectoDeBruma.BeginMass → Cloud
    /// → End → el lote vanilla restaurado): una masa pequeña, violeta y
    /// blanca, respirando — 50 px de radio.
    /// </summary>
    public class BrumaDeNacimientoDeLaIraProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private int _edad;

        public override void SetStaticDefaults() { Main.projFrames[Projectile.type] = 1; }

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 30;            // lo refresca mientras el haz viva
            Projectile.netImportant = true;
        }

        public override void AI()
        {
            _edad++;
            int idx = (int)Projectile.localAI[0];
            Projectile haz = idx >= 0 && idx < Main.maxProjectiles ? Main.projectile[idx] : null;
            // v6.232 — el haz de la Ira del grimorio es su proyectil propio
            // (el de la v6.188); los demás haces siguen siendo de la librería.
            bool vivo = haz != null && haz.active
                && (haz.ModProjectile is HazDeLaLibreria
                    || haz.ModProjectile is HazDeLaIraDeUnSerExteriorProyectil);
            if (vivo)
            {
                Projectile.Center = haz.Center;   // el centro del círculo de los minions
                Projectile.velocity = Vector2.Zero;
                Projectile.timeLeft = 30;          // vive mientras el ataque viva (y +30 t)
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float tiempo = Main.GlobalTimeWrappedHourly;
                int semilla = (int)Projectile.ai[0];
                float alfa = MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f);
                Vector2 centro = Projectile.Center - Main.screenPosition;
                float respirar = 1f + 0.08f * MathF.Sin(tiempo * 1.3f);
                try
                {
                    EfectoDeBruma.BeginMass();
                    EfectoDeBruma.Cloud(centro, 46f * respirar, LibreriaDeSombras.HumoVioleta,
                        semilla + 11, tiempo, 5, alpha: 0.62f * alfa);
                    EfectoDeBruma.Cloud(centro + new Vector2(0f, -8f), 26f * respirar,
                        new Color(236, 224, 255), semilla + 23, tiempo * 1.15f,
                        3, alpha: 0.42f * alfa);
                }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BrumaNacimientoIra", exRegistro); }
                    VFXCore.CerrarLoteSiAbierto();
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BrumaNacimientoIra", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }
}
