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
    /// BrumaNovaGiganteProyectil — v6.189 — EL CÍRCULO DE BRUMA DE LA GIGANTE ROJA.
    ///
    /// LA LETRA: «no le diste la explosión real de los soles rúnicos, usaste
    /// una textura, y lo que debes usar es un círculo de bruma como los soles
    /// rúnicos». La explosión del sol rúnico (SolRunicoProyectil.OnKill, v6.51.9
    /// «LA NOVA ES SOLO BRUMA») es EfectoBrumaDeNacimiento en su modo 3: DOCE cúmulos
    /// de humo fBm que se expanden, se desgarran y se disuelven + el aliento
    /// aditivo + el fogonazo. Esta es LA MISMA RECETA a escala de gigante
    /// (radio 920 px en vez de 340) y «más masiva y cargada»:
    ///
    ///  · LA NUBE MADRE: el cuerpo de la gigante (273 px) disolviéndose en
    ///    humo ROJO con el corazón VIOLETA del vacío.
    ///  · EL CÍRCULO EXTERIOR: dieciséis cúmulos rojos que corren al borde
    ///    (easeOutCubic), crecen y derivan tangencialmente.
    ///  · EL CÍRCULO INTERIOR (el 55 % del radio, la nova densa de la
    ///    receta del sol): VIOLETA — la quemadura del vacío que deja.
    ///  · LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA (LibreriaDeOndas.Shock chromatic,
    ///    la firma de la casa): el frente corre al borde en 22 ticks.
    ///
    /// Sin una sola textura de anillo: EfectoDeBruma (humo de verdad) y los quads
    /// de luz de VFXCore. Es cosmético: cada pantalla crea el suyo.
    /// ai[0] = radio en px · ai[2] = semilla.
    /// </summary>
    public class BrumaNovaGiganteProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const int VIDA = 72;          // 1,2 s — la bruma de la gigante respira más que la del sol (44)
        private const int T_ONDA = 22;        // la onda de choque llega al borde en 22 ticks
        private const int CUMULOS = 16;
        private const int CUMULOS_VACIO = 10;

        private float RadioNova => MathHelper.Clamp(Projectile.ai[0], 200f, 1400f);

        public override void SetStaticDefaults() { Main.projFrames[Type] = 1; }

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = VIDA;
            Projectile.netImportant = false;      // cosmético: cada pantalla el suyo
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            Projectile.timeLeft = VIDA;
            Projectile.velocity = Vector2.Zero;
        }

        public override void AI()
        {
            if (Main.netMode == NetmodeID.Server) return;
            float f = MathHelper.Clamp((VIDA - Projectile.timeLeft) / (float)VIDA, 0f, 1f);
            float arde = (1f - f) * (f < 0.12f ? f / 0.12f : 1f);
            // el estallido es un sol entero apagándose: luz cálida al principio, violeta al final
            Lighting.AddLight(Projectile.Center,
                (0.95f * (1f - f) + 0.30f * f) * arde, (0.60f * (1f - f) + 0.15f * f) * arde,
                (0.30f * (1f - f) + 0.55f * f) * arde);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.Server) return false;
            try
            {
                DibujarNova();
            }
            catch (System.Exception exRegistro)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BrumaNovaGigante", exRegistro);
            }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        private void DibujarNova()
        {
            float t = Main.GlobalTimeWrappedHourly;
            float edad = VIDA - Projectile.timeLeft;
            float vida = MathHelper.Clamp(edad / VIDA, 0f, 1f);
            float fadeIn = MathHelper.Clamp(vida * 5f, 0f, 1f);
            float apagon = 1f - vida;                            // se muere disolviéndose
            if (apagon <= 0.03f) return;

            // EL RADIO DEL CÍRCULO: easeOutCubic — arranca EXPLOTA y frena.
            float abre = 1f - (1f - vida) * (1f - vida) * (1f - vida);
            float radioNova = MathHelper.Lerp(0.14f, 1f, abre) * RadioNova;
            float esc = RadioNova / 920f;
            int semilla = (int)Projectile.ai[2] % 97 + 11;

            Vector2 centro = Projectile.Center - Main.screenPosition;
            Color masaRoja = new Color(112, 38, 20);      // el humo ROJO de la gigante (oscuro: la luz la pone el estallido)
            Color masaClara = new Color(168, 84, 30);     // el naranja profundo del interior
            Color masaVioleta = new Color(52, 24, 84);    // la bruma del VACÍO (la quemadura que deja)

            VFXCore.CerrarLoteSiAbierto();
            try
            {
                EfectoDeBruma.BeginMass();
                // LA NUBE MADRE: el cuerpo de la gigante disolviéndose.
                if (vida < 0.35f)
                {
                    float corazon = 1f - vida / 0.35f;
                    EfectoDeBruma.Cloud(centro, 300f * esc * (0.6f + 0.4f * corazon), masaRoja,
                        semilla, t, 5, alpha: 0.55f * apagon * corazon);
                    EfectoDeBruma.Cloud(centro, 170f * esc * (0.6f + 0.4f * corazon), masaVioleta,
                        semilla + 7, t * 0.9f, 4, alpha: 0.40f * apagon * corazon);
                }
                // EL CÍRCULO EXTERIOR: se expande, SE DESGARRA (crece) y DERIVA tangencialmente.
                for (int k = 0; k < CUMULOS; k++)
                {
                    float ang = k / (float)CUMULOS * MathHelper.TwoPi
                        + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float tamano = (150f + 130f * vida) * esc;
                    EfectoDeBruma.Cloud(pos, tamano, masaRoja,
                        semilla + 17 + k * 31, t + k * 0.53f, 3,
                        alpha: 0.58f * apagon * fadeIn);
                    EfectoDeBruma.Cloud(pos, tamano * 0.55f, masaClara,
                        semilla + 53 + k * 31, t * 0.8f + k * 0.4f, 2,
                        alpha: 0.34f * apagon * fadeIn);
                }
                // EL CÍRCULO INTERIOR (el 55 % — la nova densa de la receta) EN VIOLETA: el vacío.
                for (int k = 0; k < CUMULOS_VACIO; k++)
                {
                    float ang = k / (float)CUMULOS_VACIO * MathHelper.TwoPi
                        + semilla * 0.31f - vida * 0.6f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova * 0.55f;
                    EfectoDeBruma.Cloud(pos, (110f + 80f * vida) * esc, masaVioleta,
                        semilla + 101 + k * 37, t + k * 0.61f, 3,
                        alpha: 0.46f * apagon * fadeIn);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BrumaNovaGigante", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BrumaNovaGigante", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // EL ALIENTO de la nova (la lectura nocturna — toda bruma oscura
            // necesita aliento aditivo para leerse de noche): cálido afuera, violeta adentro.
            try
            {
                VFXCore.Begin();
                Color aliento = new Color(255, 190, 110);
                Color alientoVacio = new Color(170, 110, 255);
                for (int k = 0; k < CUMULOS; k++)
                {
                    float ang = k / (float)CUMULOS * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 2.1f + k * 1.31f);
                    VFXCore.Quad(pos, aliento * (0.13f * apagon * fadeIn * late),
                        new Vector2(150f * esc, 150f * esc));
                }
                for (int k = 0; k < CUMULOS_VACIO; k++)
                {
                    float ang = k / (float)CUMULOS_VACIO * MathHelper.TwoPi + semilla * 0.31f - vida * 0.6f;
                    Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova * 0.55f;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 1.7f + k * 2.11f);
                    VFXCore.Quad(pos, alientoVacio * (0.10f * apagon * fadeIn * late),
                        new Vector2(120f * esc, 120f * esc));
                }
                // EL FOGONAZO INICIAL de la nova (la primera luz del círculo).
                if (edad < 12f)
                {
                    float fogonazo = 1f - edad / 12f;
                    VFXCore.Quad(Projectile.Center,
                        new Color(255, 246, 220) * (0.65f * fogonazo * fogonazo),
                        new Vector2(420f * fogonazo * esc + 40f, 420f * fogonazo * esc + 40f));
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro) { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BrumaNovaGigante.Aliento", exRegistro); }

            // LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA (la letra): el frente corre al borde.
            float frente = edad / (T_ONDA + 6f);
            if (frente < 1f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, centro, frente, RadioNova, new Color(255, 200, 150),
                        0.75f * (1f - frente), semilla, 14f, CaidaDeOnda.Quadratic, chromatic: true);
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BrumaNovaGigante.Onda", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }
    }
}
