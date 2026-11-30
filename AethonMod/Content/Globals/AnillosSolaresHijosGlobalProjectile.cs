using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.VFX;
using AethonMod.Content.Systems;

namespace AethonMod.Content.Globals
{
    /// <summary>v6.188 — LOS ANILLOS RÚNICOS DE SOL DE LAS ESTRELLAS HIJAS (la
    /// letra: «a todos… al magnetar, la enana blanca y el sol muerto… y a la
    /// gigante roja, a todos ponles 1 anillo rúnico de sol, con una probabilidad
    /// del 20 % de tener 2, un 10 % de 3; cada anillo aumenta su daño en un
    /// 10 %, con esto tenemos variedad»). Se dibujan en PostDraw (encima de la
    /// estrella) con el anillo dorado de los soles de la casa — cada anillo
    /// con SU radio, SU inclinación y SU giro (el segundo contrario, el tercero
    /// inclinado al revés): variedad. El dado sale del identity
    /// (DespertarGrimorio.AnillosDeSolDe) — el mismo que multiplica su daño al
    /// nacer (TormentaNebularProjectile.OnKill).</summary>
    public class AnillosSolaresHijosGlobalProjectile : GlobalProjectile
    {
        public override bool AppliesToEntity(Projectile entity, bool lateInstantiation)
            => DespertarGrimorio.EsEstrellaHija(entity.type);

        public override void PostDraw(Projectile projectile, Color lightColor)
        {
            if (Main.dedServ || Main.netMode == Terraria.ID.NetmodeID.Server) return;
            int anillos = DespertarGrimorio.AnillosDeSolDe(projectile.identity + 1);
            if (anillos <= 0) return;
            float time = Main.GlobalTimeWrappedHourly;
            Vector2 c = projectile.Center;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                VFXCore.Begin();
                float r = 24f;
                SigiloLib.AnilloRunico(c, r, r * 0.34f, -0.55f, time * 0.26f, 8, 0.65f, time, 0,
                    SigiloLib.CuerpoOro, SigiloLib.PuntaOro, 0.85f);
                if (anillos >= 2)
                {
                    float r2 = 31f;
                    SigiloLib.AnilloRunico(c, r2, r2 * 0.40f, 0.35f, -time * 0.31f, 8, 0.65f, time, 2,
                        SigiloLib.CuerpoOro, SigiloLib.PuntaOro, 0.85f);
                }
                if (anillos >= 3)
                {
                    float r3 = 38f;
                    SigiloLib.AnilloRunico(c, r3, r3 * 0.46f, -1.05f, time * 0.22f, 10, 0.65f, time, 4,
                        SigiloLib.CuerpoOro, SigiloLib.PuntaOro, 0.85f);
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AnillosSolaresHijos", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
        }
    }
}
