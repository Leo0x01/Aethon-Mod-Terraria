using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Effects.Bruma;

namespace AethonModPrueba.Content.Projectiles.Grimorio
{
    /// <summary>
    /// ZonaEstallidoGiganteProyectil — v6.189 — EL ÁREA DE LA EXPLOSIÓN DE LA
    /// GIGANTE ROJA, SIN LA GIGANTE.
    ///
    /// LA LETRA (v6.186): «explota con una fuerte onda de choque y aberración
    /// cromática que hace daño por segundo en un área amplia dejando a todos
    /// los enemigos con quemadura del vacío que dura 10 segundos». LA LETRA
    /// (v6.189): «en la explosión final la gigante se queda unos segundos como
    /// gigante roja después de la explosión […] debería desaparecer».
    ///
    /// Antes el cuerpo de la estrella seguía vivo 96 ticks tras el estallido
    /// para cobrar ese daño por segundo (y su brillo formaba el cuadrado
    /// plano). Ahora la estrella MUERE al estallar y este proyectil — que no
    /// dibuja ninguna estrella — cobra la factura: un golpe de área al nacer y
    /// uno por segundo durante 3 s (T_ZONA), con la QUEMADURA DEL VACÍO de 10 s
    /// en cada golpe. Lo que se ve es solo el vacío ardiendo: un anillo tenue
    /// de bruma violeta (EfectoDeBruma) y las estrellitas de 7 puntas subiendo del
    /// suelo. Nace SOLO en la autoridad (el dueño resuelve los golpes).
    /// ai[0] = radio en px · ai[1] = vida en ticks · ai[2] = semilla.
    /// </summary>
    public class ZonaEstallidoGiganteProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const int INTERVALO = 30;          // un golpe por segundo
        private const int T_QUEMADURA = 600;       // 10 s
        private const float INTENSIDAD_QUEMADURA = 2.5f;
        private const int NUBE_ANILLO = 10;

        private float Radio => MathHelper.Clamp(Projectile.ai[0], 50f, 800f);
        private int Vida => Math.Max(1, (int)Projectile.ai[1]);

        public override void SetStaticDefaults() { Main.projFrames[Type] = 1; }

        public override void SetDefaults()
        {
            Projectile.width = 1;
            Projectile.height = 1;
            Projectile.friendly = false;            // daño manual (GolpeMotor)
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 96;
            Projectile.netImportant = false;        // solo vive en la máquina del dueño
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            Projectile.timeLeft = Vida;
            Projectile.velocity = Vector2.Zero;
        }

        public override void AI()
        {
            Projectile.velocity = Vector2.Zero;
            int edad = Vida - Projectile.timeLeft;
            float f = MathHelper.Clamp(edad / (float)Vida, 0f, 1f);

            // LA FACTURA: al nacer (el golpe de la explosión) y luego cada segundo.
            if (edad % INTERVALO == 0)
            {
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!EsGolpeable(npc)) continue;
                    if ((npc.Center - Projectile.Center).Length() > Radio) continue;
                    Content.Systems.GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 5f, true);
                    AplicarQuemadura(npc);
                }
            }

            if (Main.netMode == NetmodeID.Server) return;
            // LA LUZ DEL VACÍO ardiendo en el área.
            Lighting.AddLight(Projectile.Center, 0.32f * (1f - f), 0.16f * (1f - f), 0.55f * (1f - f));
            // LAS ESTRELLITAS DE 7 PUNTAS subiendo del suelo del área (la quemadura del vacío).
            if (Main.rand.NextBool(2) && f < 0.85f)
            {
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                float r = MathF.Sqrt(Main.rand.NextFloat()) * Radio;
                Dust d = Dust.NewDustPerfect(Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r,
                    ModContent.DustType<global::AethonModPrueba.Content.Dusts.PolvoEstrellaVacio>(),
                    new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -Main.rand.NextFloat(0.5f, 1.3f)), 0,
                    // v6.190 — LA LETRA: «cada particula individual es muy grande y
                    // deben ser mas pequeñas, al menos un 50% mas pequeñas» — la
                    // escala de nacimiento baja del rango 0.8-1.4 al 0.45-0.55.
                    global::AethonModPrueba.Content.Dusts.PolvoEstrellaVacio.Tono(), Main.rand.NextFloat(0.45f, 0.55f));
                d.noGravity = true;
            }
        }

        private static bool EsGolpeable(NPC npc)
        {
            if (npc == null || !npc.active) return false;
            if (VFXCore.EsObjetivo(npc)) return true;
            return npc.friendly && !npc.townNPC && npc.lifeMax > 5
                   && npc.chaseable && !npc.dontTakeDamage && !npc.immortal;
        }

        private void AplicarQuemadura(NPC npc)
        {
            if (npc == null || !npc.active) return;
            try
            {
                int q = ModContent.BuffType<global::AethonModPrueba.Content.Buffs.QuemaduraVacioExterior>();
                if (q <= 0) return;
                global::AethonModPrueba.Content.Globals.VacioGlobalNPC vacio = npc.GetGlobalNPC<global::AethonModPrueba.Content.Globals.VacioGlobalNPC>();
                vacio.DuenoVacio = Projectile.owner + 1;
                if (vacio.IntensidadQuemadura < INTENSIDAD_QUEMADURA) vacio.IntensidadQuemadura = INTENSIDAD_QUEMADURA;
                npc.AddBuff(q, T_QUEMADURA, false);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ZonaGigante.Quemadura", exRegistro); }
        }

        /// <summary>Lo que se ve del área: un anillo TENUE de bruma violeta (el
        /// vacío ardiendo) que se apaga con la zona — nunca una estrella.</summary>
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.Server) return false;
            float f = MathHelper.Clamp((Vida - Projectile.timeLeft) / (float)Vida, 0f, 1f);
            float fade = MathHelper.Clamp(1f - f, 0f, 1f) * MathHelper.Clamp(f * 12f, 0f, 1f);
            if (fade <= 0.03f) return false;
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                int semilla = (int)Projectile.ai[2] % 89 + 3;
                Vector2 centro = Projectile.Center - Main.screenPosition;
                Color masaVioleta = new Color(52, 24, 84);
                VFXCore.CerrarLoteSiAbierto();
                try
                {
                    EfectoDeBruma.BeginMass();
                    for (int k = 0; k < NUBE_ANILLO; k++)
                    {
                        float ang = k / (float)NUBE_ANILLO * MathHelper.TwoPi + t * 0.05f;
                        Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * Radio;
                        EfectoDeBruma.Cloud(pos, 150f * (0.8f + 0.4f * (Radio / 420f)), masaVioleta,
                            semilla + k * 13, t + k * 0.5f, 2, alpha: 0.22f * fade);
                    }
                }
                finally
                {
                    try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ZonaGigante", exRegistro); }
                    VFXCore.CerrarLoteSiAbierto();
                }
                VFXCore.Begin();
                for (int k = 0; k < NUBE_ANILLO; k++)
                {
                    float ang = k / (float)NUBE_ANILLO * MathHelper.TwoPi + t * 0.05f;
                    Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * Radio;
                    float late = 0.6f + 0.4f * MathF.Sin(t * 1.9f + k * 1.7f);
                    VFXCore.Quad(pos, new Color(170, 110, 255) * (0.07f * fade * late),
                        new Vector2(120f, 120f));
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            {
                VFXCore.CerrarLoteSiAbierto();
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ZonaGigante.Dibujo", exRegistro);
            }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }
    }
}
