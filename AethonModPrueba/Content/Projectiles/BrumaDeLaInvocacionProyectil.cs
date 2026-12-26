using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Effects.Bruma;

namespace AethonModPrueba.Content.Projectiles
{
    // ======================================================================
    //  LA BRUMA DE LA INVOCACIÓN (v6.249) — EL DIOS LLEGA ENTRE NUBES (la
    //  letra: «Aethon Sellado será invocado entre nubes de bruma»).
    //
    //  La hermana de BrumaDeLlegadaProyectil (la llegada del libro
    //  dormido), al tamaño del dios: sobre el punto donde va a nacer,
    //  hace CRECER un MAR DE BRUMA violeta-negra (3 s: nadie ve cómo
    //  llega), se MANTIENE mientras el dios nace dentro (LlegadaDelDiosSistema
    //  lo engendra en su propio tic 180 — idéntico por construcción) y
    //  luego SE DISIPA sola dejando al dios en el cielo. NI UNA TILE del
    //  mundo se toca.
    //
    //  La escena es de todos los cables (netImportant); el punto viaja en
    //  ai[1]/ai[2] (X/1000, Y/1000 — la convención de la casa).
    // ======================================================================
    public class BrumaDeLaInvocacionProyectil : ModProjectile
    {
        /// <summary>La bruma crece durante 3 segundos (nadie ve nada) — el mismo pico que <see cref="Systems.LlegadaDelDiosSistema.BrumaListaEn"/>.</summary>
        private const int T_CRECE = 180;

        /// <summary>La bruma se mantiene mientras el dios nace dentro.</summary>
        private const int T_MANTIENE = 60;

        /// <summary>La bruma se disipa (~2,5 s: el dios queda a la vista).</summary>
        private const int T_DISIPA = 150;

        /// <summary>El pico de la nube (px de radio) — al tamaño del dios.</summary>
        private const float RADIO = 240f;

        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 220;
            Projectile.height = 220;
            Projectile.friendly = true;
            Projectile.damage = 0;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;      // la bruma lo atraviesa TODO
            Projectile.ignoreWater = true;
            Projectile.timeLeft = T_CRECE + T_MANTIENE + T_DISIPA + 10;
            Projectile.netImportant = true;      // la escena es de todos los cables
        }

        public override void AI()
        {
            // EL RELOJ DE LA ESCENA (localAI no viaja: cada pantalla la vive
            // a su tiempo — el dios lo engendra la AUTORIDAD con su propio
            // reloj, idéntico por construcción).
            Projectile.localAI[0] += 1f;
            float t = Projectile.localAI[0];

            // LA ESCENA NO SE MUEVE: flota sobre su punto (el destino en
            // ai[1]/ai[2] — nació ahí y ahí se queda).
            Projectile.velocity = Vector2.Zero;

            // LA LUZ DE LA BRUMA (violeta tenue: algo inmenso está naciendo).
            float pulso = 0.5f + 0.5f * MathF.Sin((float)Main.time * 0.06f);
            float intensidad = t < T_CRECE ? t / T_CRECE
                : t < T_CRECE + T_MANTIENE ? 1f
                : 1f - (t - T_CRECE - T_MANTIENE) / T_DISIPA;
            intensidad = MathHelper.Clamp(intensidad, 0f, 1f);
            Lighting.AddLight(Projectile.Center,
                0.22f * intensidad * (0.8f + 0.2f * pulso),
                0.13f * intensidad,
                0.38f * intensidad);

            // EL ALIENTO DEL NACIMIENTO (el mundo cambiando de página) — en
            // el pico, cuando el dios está naciendo dentro.
            if (t == T_CRECE && !Main.dedServ)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item123.WithPitchOffset(-0.55f), Projectile.Center);

            // === LOS POLVOS DE LA BRUMA (la nube respira motas). ===
            if (!Main.dedServ && Main.rand.NextBool(3))
            {
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                Dust d = Dust.NewDustPerfect(Projectile.Center +
                    new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.7f) *
                    Main.rand.NextFloat(30f, RADIO * 0.95f),
                    DustID.Shadowflame,
                    new Vector2(Main.rand.NextFloat(-0.5f, 0.5f),
                        Main.rand.NextFloat(-1.2f, -0.4f)),
                    140, new Color(110, 55, 170), 1f);
                d.noGravity = true;
            }

            // LA DESPEDIDA: la bruma murió y no queda rastro (solo el dios).
            if (t >= T_CRECE + T_MANTIENE + T_DISIPA)
                Projectile.Kill();
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            try
            {
                float t = Projectile.localAI[0];

                // LA INTENSIDAD DE LA ESCENA: crece hasta el pico (nadie ve
                // NADA de lo que pasa dentro), se mantiene mientras nace el
                // dios y luego se disipa (el dios queda entre jirones).
                float vida = t < T_CRECE
                    ? MathHelper.Clamp(t / T_CRECE, 0f, 1f)
                    : t < T_CRECE + T_MANTIENE
                        ? 1f
                        : MathHelper.Clamp(1f - (t - T_CRECE - T_MANTIENE) / T_DISIPA, 0f, 1f);
                // LA CURVA DEL CRECIMIENTO: primero LENTA (la sospecha),
                // luego VORAZ (el cielo se cierra de golpe).
                float crecimiento = t < T_CRECE
                    ? vida * vida * (3f - 2f * vida)
                    : 1f;
                if (vida <= 0.02f) return false;

                VFXCore.CerrarLoteSiAbierto();
                try
                {
                    float tiempo = Main.GlobalTimeWrappedHourly;
                    int semilla = Projectile.identity % 97 + 3;
                    Vector2 centro = Projectile.Center;
                    float alfa = 0.35f + 0.65f * crecimiento;

                    // EL CORAZÓN: la nube madre (gruesa, respirando).
                    LibreriaDeSombras.Bruma(centro, RADIO * (0.55f + 0.70f * crecimiento),
                        alfa, tiempo, semilla);

                    // LOS BRAZOS: siete nubes satélite en corro alrededor
                    // (cada una SU tamaño y SU deriva — el mar no es un
                    // círculo: es una MULTITUD).
                    for (int i = 0; i < 7; i++)
                    {
                        float ang = i / 7f * MathHelper.TwoPi + tiempo * 0.11f
                            + semilla * 0.13f;
                        float lejos = (0.55f + 0.35f * ((i * 37 + semilla * 11) % 10) / 10f)
                            * RADIO * crecimiento;
                        Vector2 pos = centro + new Vector2(
                            MathF.Cos(ang) * lejos,
                            MathF.Sin(ang) * lejos * 0.66f);
                        LibreriaDeSombras.Bruma(pos,
                            RADIO * (0.38f + 0.30f * ((i * 53) % 7) / 7f) * crecimiento,
                            alfa * 0.85f, tiempo * 0.9f, semilla + i * 7 + 11);
                    }

                    // LA CÚPULA: tres nubes ALTAS (el techo del evento — la
                    // bruma que SUBE, porque el dios no viene del suelo).
                    for (int i = 0; i < 3; i++)
                    {
                        LibreriaDeSombras.Bruma(
                            centro + new Vector2((i - 1f) * RADIO * 0.5f * crecimiento,
                                -RADIO * 0.45f * crecimiento),
                            RADIO * 0.5f * crecimiento, alfa * 0.7f,
                            tiempo * 1.1f, semilla + 31 + i * 13);
                    }

                    // EL CORAZÓN DE BRUMA: la oscuridad la pone el HUMO, no
                    // la geometría (la regla de la casa: nada de círculos
                    // planos).
                    try
                    {
                        VFXCore.CerrarLoteSiAbierto();
                        EfectoDeBruma.BeginMass();
                        EfectoDeBruma.Cloud(centro - Main.screenPosition,
                            RADIO * (0.62f + 0.55f * crecimiento),
                            LibreriaDeSombras.HumoNegro, semilla + 57, tiempo,
                            10, alpha: 0.82f * alfa);
                        EfectoDeBruma.Cloud(centro - Main.screenPosition +
                            new Vector2(0f, -RADIO * 0.1f * crecimiento),
                            RADIO * (0.40f + 0.35f * crecimiento),
                            LibreriaDeSombras.HumoVioleta, semilla + 79, tiempo * 1.15f,
                            6, alpha: 0.55f * alfa);
                    }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BrumaDeLaInvocacionProyectil", exRegistro); }
                    finally
                    {
                        VFXCore.CerrarLoteSiAbierto();
                        VFXCore.CerrarLoteSiAbierto();
                    }
                }
                catch { VFXCore.CerrarLoteSiAbierto(); }
                VFXCore.ReabrirLoteVanilla();

                return false;
            }
            catch { return false; }
            finally
            {
                // EL CONTRATO DEL LOTE (R21/R49): TODA salida del PreDraw
                // deja el lote de vanilla ABIERTO y válido.
                VFXCore.ReabrirLoteVanilla();
            }
        }
    }
}
