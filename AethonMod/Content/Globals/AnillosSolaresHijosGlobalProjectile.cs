using System;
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
    /// nacer (TormentaNebularProyectil.OnKill).</summary>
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

            // ------------------------------------------------------------------
            //  v6.189 — LA GIGANTE ROJA (la letra: «el anillo de sol rúnico que
            //  tiene la gigante roja no está acomodado a la misma gigante roja,
            //  solo se queda en su centro con un tamaño diminuto; el anillo de
            //  sol rúnico tiene que rodear a la gigante roja, cambiar su tamaño
            //  y modificarse al mismo tiempo que la gigante roja»).
            //  Antes los anillos eran SIEMPRE de 24/31/38 px (el tamaño de las
            //  hijas) aunque la gigante midiera 156 px de radio: quedaban como
            //  una moneda en su centro. Ahora los tres anillos nacen de SU
            //  radio (39 → 156 → 39 → 273 px), la rodean por FUERA, sus runas
            //  crecen y se multiplican con el aro, su color sigue la paleta
            //  de la gigante (blanca al nacer → roja → incandescente al
            //  estallar) y su giro se acelera con el frenesí. Las hijas
            //  conservan SUS números (24/31/38, la v6.188 intacta).
            // ------------------------------------------------------------------
            float radio = 0f, giro = 1f;
            Color cuerpo = LibreriaDeSigilos.CuerpoOro, punta = LibreriaDeSigilos.PuntaOro;
            if (projectile.ModProjectile is global::AethonMod.Content.Projectiles.Grimorio.GiganteRojaProyectil gigante)
            {
                radio = MathHelper.Clamp(gigante.Radio, 10f, 400f);
                giro = MathHelper.Max(1f, gigante.GiroDeAnillos);
                Color deAhora = gigante.ColorDeAhora;
                cuerpo = Color.Lerp(LibreriaDeSigilos.CuerpoOro, deAhora, 0.5f);        // el oro de la casa con SU tinte
                punta = Color.Lerp(LibreriaDeSigilos.PuntaOro, Color.White, 0.25f);
            }

            VFXCore.CerrarLoteSiAbierto();
            try
            {
                VFXCore.Begin();
                if (radio > 0f)
                {
                    // LA GIGANTE: tres órbitas que la rodean — menos inclinadas
                    // que las de las hijas para que se lean como un anillo
                    // ENTERO alrededor del cuerpo (no una moneda en el centro).
                    AnilloGigante(c, radio * 1.22f, 0.55f, -0.55f, time * 0.26f * giro, time, 0, cuerpo, punta);
                    if (anillos >= 2)
                        AnilloGigante(c, radio * 1.50f, 0.70f, 0.35f, -time * 0.31f * giro, time, 2, cuerpo, punta);
                    if (anillos >= 3)
                        AnilloGigante(c, radio * 1.80f, 0.62f, -1.05f, time * 0.22f * giro, time, 4, cuerpo, punta);
                }
                else
                {
                    float r = 24f;
                    LibreriaDeSigilos.AnilloRunico(c, r, r * 0.34f, -0.55f, time * 0.26f, 8, 0.65f, time, 0,
                        LibreriaDeSigilos.CuerpoOro, LibreriaDeSigilos.PuntaOro, 0.85f);
                    if (anillos >= 2)
                    {
                        float r2 = 31f;
                        LibreriaDeSigilos.AnilloRunico(c, r2, r2 * 0.40f, 0.35f, -time * 0.31f, 8, 0.65f, time, 2,
                            LibreriaDeSigilos.CuerpoOro, LibreriaDeSigilos.PuntaOro, 0.85f);
                    }
                    if (anillos >= 3)
                    {
                        float r3 = 38f;
                        LibreriaDeSigilos.AnilloRunico(c, r3, r3 * 0.46f, -1.05f, time * 0.22f, 10, 0.65f, time, 4,
                            LibreriaDeSigilos.CuerpoOro, LibreriaDeSigilos.PuntaOro, 0.85f);
                    }
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AnillosSolaresHijos", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
        }

        /// <summary>UN anillo de la gigante: el aro y las runas escalan CON el
        /// semieje (las runas crecen con la raíz del aro y se multiplican hasta
        /// 28 para que el aro grande no quede despoblado).</summary>
        private static void AnilloGigante(Vector2 c, float a, float aplasta, float tilt, float spin,
            float time, int k, Color cuerpo, Color punta)
        {
            float proporcion = a / 24f;
            float escalaGlifo = 0.65f * MathF.Sqrt(proporcion);
            int runas = (int)MathHelper.Clamp(MathF.Round(8f * proporcion / 2.5f), 8f, 28f);
            LibreriaDeSigilos.AnilloRunico(c, a, a * aplasta, tilt, spin, runas, escalaGlifo, time, k, cuerpo, punta, 0.85f);
        }
    }
}
